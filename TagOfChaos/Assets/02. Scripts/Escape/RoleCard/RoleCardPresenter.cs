using UnityEngine;
using UnityEngine.UI;

// Request1127 10부: 맵에 들어오면 화면 가운데에 카드 뒷면 → 2초 → 뒤집혀 스파이/러너 앞면 + 반짝임 → 스파이는 왼쪽 위 배지로, 러너는 사라짐.
// Request1127 15부: 스파이·러너 모두 왼쪽 위로 날아가 작은 카드(높이 DockHeight)로 판 내내 남는다. 마녀 장면에는 HUD와 함께 흐려지고(부모 CanvasGroup),
// 결과 화면이 나오면 끈다.
// 술래 화면에는 없다. 내 화면에만 보여 주는 표시라 아무것도 보내지 않고 공유 상태(RoomState)만 읽는다 — Photon·Steam·Local이 같다.
// 값이 늦게 와도 "로딩 화면이 걷혔고 역할이 확정됐을 때 한 번 시작"이라 도착 순서와 상관없다.
// 최적화: 맵마다 한 번만 만들고, 끝나면 GameObject를 꺼서 Update 비용이 0이 된다.
public sealed class RoleCardPresenter : MonoBehaviour
{
    private const int SortingOrder = 450;      // HUD(40) 위, 로딩 화면(580)·알림(600) 아래
    // private const float BadgeScale = 0.12f;
    public const float DockHeight = 160f; // 15부 Q1: 그림 속 Spy/Runner 글자가 읽히는 정도(120px이면 글자 약 12px로 읽기 어렵다)
    private const float FadeScale = 0.8f;

    private RoleCardStyleSO style;
    private RoleCardTimeline timeline;
    private RoleCardFace face;
    private RectTransform root, card;
    private Image back, front;
    private Vector2 backSize, frontSize;
    private CanvasGroup group;
    private ICardSparkle sparkle;
    private Vector2 badgeAt;
    private float startedAt = -1f;
    private bool swapped, sparkleStopped;

    public bool Finished { get; private set; }
    public bool Docked { get; private set; }   // 15부: 왼쪽 위에 작은 카드로 남아 있다(Finished도 true)
    public bool Started => startedAt >= 0f;
    public RoleCardKind Kind => face != null ? face.Kind : RoleCardKind.None;
    public RoleCardStage Stage => Started ? timeline.Sample(Time.unscaledTime - startedAt).Stage : RoleCardStage.Enter;
    public Image Back => back;          // 시험용
    public Image Front => front;        // 시험용
    public RectTransform Card => card;  // 시험용
    public ICardSparkle Sparkle => sparkle;

    // badgeAnchoredPos: 왼쪽 위 기준 SPY 배지 가운데(EscapeHud와 같은 값)
    // 15부: 왼쪽 위 기준 남는 카드의 왼쪽 위 모서리(여백)
    public static RoleCardPresenter Create(Transform hudRoot, Vector2 badgeAnchoredPos, RoleCardStyleSO styleOverride = null)
    {
        var go = new GameObject(nameof(RoleCardPresenter), typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
        var rt = (RectTransform)go.transform;
        rt.SetParent(hudRoot, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var canvas = go.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = SortingOrder;

        var p = go.AddComponent<RoleCardPresenter>();
        p.root = rt;
        p.style = styleOverride != null ? styleOverride : RoleCardStyleSO.Current;
        p.badgeAt = badgeAnchoredPos;
        p.group = go.GetComponent<CanvasGroup>();
        p.group.blocksRaycasts = false;
        p.group.interactable = false;
        p.group.alpha = 0f;
        if (p.style == null || !p.style.Complete)
        {
            p.Finished = true; // 그림이 없으면 카드 없이 끝 — EscapeHud가 예전 알림을 띄운다
            Debug.LogWarning("[RoleCard] Resources/" + RoleCardStyleSO.ResourcePath + " missing or incomplete; using the old spy notice.");
        }
        return p;
    }

    private void Update()
    {
        if (Docked)
        {
            if (GamePhaseState.Current == GamePhase.Result) gameObject.SetActive(false); // 15부 Q3: 결과 화면에서 사라짐
            return;
        }
        if (Finished) { gameObject.SetActive(false); return; }
        if (!Started)
        {
            if (RoleCardRules.NeverForLocal()) { Finished = true; return; } // 술래: 이번 맵에서는 카드 없음
            RoleCardKind kind = RoleCardRules.LocalKind();
            if (RoleCardRules.CanStart(LoadingOverlay.Showing, RoundStartGate.Waiting(), GamePhaseState.Current == GamePhase.Result, kind))
                Begin(kind, Time.unscaledTime);
            return;
        }
        Tick(Time.unscaledTime - startedAt);
    }

    // 시험에서도 부른다(조건 검사 없이 바로 시작).
    public void Begin(RoleCardKind kind, float now)
    {
        if (Started || Finished || style == null) return;
        face = RoleCardFace.For(kind);
        if (face == null) { Finished = true; return; }
        timeline = style.Timeline;
        Build();
        startedAt = now;
        UiSoundCues.RoleCardAppeared();
    }

    // t = 시작 뒤 지난 시간(초). 시험에서도 부른다.
    public void Tick(float t)
    {
        if (!Started || Finished) return;
        RoleCardPose pose = timeline.Sample(t);
        if (!swapped && pose.ShowFront)
        {
            swapped = true;
            back.enabled = false;
            front.enabled = true;
            sparkle.Play(face.SparkleColor(style));
            UiSoundCues.RoleCardRevealed(face.RevealSound);
        }
        if (!sparkleStopped && pose.Stage >= RoleCardStage.Exit)
        {
            sparkleStopped = true;
            sparkle.Stop();
        }
        Apply(pose);
        // if (pose.Stage == RoleCardStage.Done) Finished = true;
        if (pose.Stage == RoleCardStage.Docked || pose.Stage == RoleCardStage.Done)
        {
            Finished = true;
            Docked = pose.Stage == RoleCardStage.Docked && face.FlyToBadge; // 날아가지 않는 얼굴은 남지 않고 꺼진다
        }
    }

    private void Build()
    {
        float h = style.height;
        Sprite backSprite = style.BackSprite, frontSprite = face.Sprite(style);
        backSize = new Vector2(h * RoleCardArt.Aspect(backSprite), h);
        frontSize = new Vector2(h * RoleCardArt.Aspect(frontSprite), h); // 같은 높이, 비율은 그림마다(폭 차이는 뒤집는 동안 바뀐다)
        Vector2 center = new Vector2(0.5f, 0.5f);
        card = EscapeHud.NewRect("Card", transform, center, center, Vector2.zero, backSize);
        back = NewFace("Back", backSprite, backSize);
        front = NewFace("Front", frontSprite, frontSize);
        front.enabled = false;
        sparkle = new ParticleCardSparkle(transform, frontSize); // 카드의 자식이 아니다 — 뒤집기(가로 배율)에 별이 찌그러지지 않게
    }

    private Image NewFace(string name, Sprite sprite, Vector2 size)
    {
        Image img = EscapeHud.NewImage(name, card, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        img.sprite = sprite;
        img.color = Color.white;
        img.preserveAspect = false; // 크기를 이미 그림 비율로 잡았다
        return img;
    }

    private void Apply(RoleCardPose pose)
    {
        float scale = pose.Scale;
        float alpha = pose.Alpha;
        Vector2 at = Vector2.zero;
        if (pose.Stage >= RoleCardStage.Exit)
        {
            if (face.FlyToBadge)
            {
                // at = Vector2.Lerp(Vector2.zero, BadgeInRootSpace(), pose.ExitT);
                // scale = Mathf.Lerp(1f, BadgeScale, pose.ExitT);
                // alpha = Mathf.Lerp(1f, 0.6f, pose.ExitT);
                at = Vector2.Lerp(Vector2.zero, DockInRootSpace(), pose.ExitT);
                scale = Mathf.Lerp(1f, DockScale, pose.ExitT);
                alpha = 1f; // 15부: 흐려지지 않고 그대로 남는다
            }
            else scale = Mathf.Lerp(1f, FadeScale, pose.ExitT);
        }
        group.alpha = alpha;
        card.anchoredPosition = at;
        card.localScale = new Vector3(scale * pose.Width, scale, 1f);
        sparkle.Root.anchoredPosition = at;
        sparkle.Root.localScale = new Vector3(scale, scale, 1f);
    }

    // 15부: 남는 카드 배율(그림 높이 style.height → DockHeight)
    public float DockScale => style != null && style.height > 0f ? DockHeight / style.height : 0.25f;

    // 15부: 남는 카드 가운데 — 왼쪽 위 모서리에서 badgeAt(여백)만큼 떨어진 곳에 카드의 왼쪽 위 모서리가 온다. 카드는 화면 가운데 기준.
    private Vector2 DockInRootSpace()
    {
        Vector2 size = root.rect.size;
        Vector2 half = frontSize * DockScale * 0.5f;
        return new Vector2(-size.x * 0.5f + badgeAt.x + half.x, size.y * 0.5f + badgeAt.y - half.y);
    }

    // 배지는 왼쪽 위 모서리에서 badgeAt만큼(가운데 기준) — 카드는 화면 가운데 기준
    private Vector2 BadgeInRootSpace()
    {
        Vector2 size = root.rect.size;
        return new Vector2(-size.x * 0.5f + badgeAt.x, size.y * 0.5f + badgeAt.y);
    }
}
