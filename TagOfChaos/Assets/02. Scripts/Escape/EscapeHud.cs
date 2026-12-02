using System.Collections;
using System.Collections.Generic;
// using Photon.Pun; // §115 S7
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TagOfChaos.Networking;

// 탈출 모드 화면 표시(EscapePlan.md §1.9, §1.11). 프리팹 없이 코드로 만든다(맵 씬마다 EscapeManager가 하나 만든다).
// - 오른쪽 위: 건물 4곳 상태(Request1009Plan.md §25.5 P) — 쿠키: 재료 그림·이름·게이지, 스파이: "?"·가동 여부(+ 로켓 수리), 괴물: 가동 여부.
//   괴물은 소음폭탄 남은 칸도 본다.
// - 아래 가운데: 인벤토리 4칸(고른 칸 강조, 도구 남은 횟수).
// - 가운데 위: 알림(떴다가 서서히 사라짐) — 스파이 잡힘, 로켓에 끼움 등.
// - 스파이 본인: 시작 때 "당신은 스파이" 알림과 작은 표시.
// - 타임어택 타이머(빨강). 문구는 모두 EscapeTextsSO에서 읽는다(코드에 한글 금지).
public class EscapeHud : MonoBehaviour
{
    private const int MaxRequirementRows = 7;
    private static EscapeHud instance;
    private readonly List<StolenNotice> pendingStolen = new List<StolenNotice>();

    private EscapeManager manager;
    private EscapeTextsSO texts;
    private readonly List<RequirementRow> rows = new List<RequirementRow>();
    private readonly SlotView[] slots = new SlotView[PlayerInventory.SlotCount];
    private Canvas hudCanvas;
    private RectTransform hotbar;
    private CanvasGroup hotbarGroup;
    private const float HotbarY = 150f;
    private const float HotbarHeight = 90f;
    public const float HotbarWidth = 4 * 96f - 10f; // 칸 4개(86)와 사이 3개(10)
    public const float HotbarTop = HotbarY + HotbarHeight * 0.5f; // 인벤토리 칸 윗변(스태미나 막대가 그 위에 놓인다)
    private HudNoticeBoard board;   // §101.3 알림·타이머·낙하 경고 줄
    private GameObject spyBadge;
    private bool timeAttackShown;
    private TMP_Text bombText;
    private float nextRequirementRefresh;
    private const float RequirementRefreshSeconds = 0.25f; // 수리 게이지 %
    private PlayerInventory boundInventory;
    private bool spyNoticeShown;
    private RoleCardPresenter roleCard; // Request1127 10부 시작할 때 역할 카드
    private static readonly Vector2 SpyBadgePos = new Vector2(210f, -60f);
    public static readonly Vector2 RoleCardDockMargin = new Vector2(24f, -24f); // 15부: 남는 역할 카드의 왼쪽 위 모서리(화면 왼쪽 위에서)
    private int lastTimeAttackSeconds = -1;
    private static Sprite whiteSprite;

    private struct RequirementRow { public GameObject Root; public Image Icon; public TMP_Text Label; }
    private struct SlotView { public Image Frame; public Image Icon; public TMP_Text Name; public TMP_Text Charges; }

    public static void Create(EscapeManager owner)
    {
        if (instance != null) Destroy(instance.gameObject);
        var go = new GameObject(nameof(EscapeHud), typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        instance = go.AddComponent<EscapeHud>();
        instance.hudCanvas = canvas;
        instance.manager = owner;
        instance.texts = EscapeTextsSO.Current;
        instance.Build();
        instance.board = HudNoticeBoard.Create(go.transform);   // §101.3 위 가운데 줄(타이머·알림 3줄·경고) — Build 뒤에 만들어 맨 위에 그린다
        go.AddComponent<HudCutsceneHider>().Init(instance.board.LaneRoots); // Request1127 12부 O5: 마녀 장면 동안 알림 줄만 남기고 숨김
        // instance.roleCard = RoleCardPresenter.Create(go.transform, SpyBadgePos); // §84 HUD 위(정렬 450) — 끝나면 SPY 배지가 켜진다
        instance.roleCard = RoleCardPresenter.Create(go.transform, RoleCardDockMargin); // Request1127 15부: 끝나면 왼쪽 위에 작은 카드로 남는다
        owner.StateChanged += instance.RefreshRequirements;
        PlayerListHud.Create(); // Tab 참가자 목록(§59 PL) — 게임 맵에만 생긴다
        go.AddComponent<FallWarningHud>().Init(owner, go.transform);   // §90 W2·W3 Heaven Of Bakery 낙하 경고
    }

    private void OnDestroy()
    {
        if (manager != null) manager.StateChanged -= RefreshRequirements;
        if (instance == this) instance = null;
    }

    // ---------------- static API ----------------

    // alert = 모두가 주목할 알림(스파이 잡힘·마녀) — 소리가 다르다(SoundPlan.md S2).
    public static void Toast(string message, bool alert = false)
    {
        if (instance == null || string.IsNullOrEmpty(message)) return;
        instance.ShowToast(message, HudNotice.DefaultHold, alert);
        UiSoundCues.Toast(alert);
    }

    // 스파이가 장치에서 뺀 재료 알림(Request1003bPlan.md §2): 방장이 정한 시각이 되면 띄운다. 괴물 화면에는 띄우지 않는다.
    public static void ScheduleStolen(string itemId, int itemIndex, double showAt)
    {
        if (instance == null || RoomState.IsLocalMonster()) return;
        instance.pendingStolen.Add(new StolenNotice { ItemId = itemId, ItemIndex = itemIndex, ShowAt = showAt });
    }

    // 로켓에 넣은 재료가 다른 상자(또는 장치 옆 바닥)에 다시 생김(Request1009Plan.md §22.6 M4) — 훔침 알림과 같은 규칙으로 기다렸다 띄운다.
    public static void ScheduleRespawned(string itemId, int itemIndex, double showAt, bool onGround)
    {
        if (instance == null || RoomState.IsLocalMonster()) return;
        instance.pendingStolen.Add(new StolenNotice { ItemId = itemId, ItemIndex = itemIndex, ShowAt = showAt, Respawned = true, OnGround = onGround });
    }

    private void TickStolenNotices()
    {
        for (int i = pendingStolen.Count - 1; i >= 0; i--)
        {
            StolenNotice n = pendingStolen[i];
            IEscapeStateView state = manager.State;
            StolenNotice.Decision d = n.Decide(Net.Clock.Time, state != null && n.ItemIndex >= 0 && n.ItemIndex < state.Items.Count ? state.Items[n.ItemIndex].Loc : ItemLocation.Held);
            if (d == StolenNotice.Decision.Wait) continue;
            pendingStolen.RemoveAt(i);
            if (d == StolenNotice.Decision.Cancel) continue;
            ItemSO item = manager.Catalog.Find(n.ItemId);
            string name = item != null ? item.DisplayName : n.ItemId;
            Toast(string.Format(n.Template(texts, KoreanText.HasFinalConsonant(name)), name), alert: true);
        }
    }

    public static void Notice(EscapeNoticeKind kind, string itemId)
    {
        if (instance == null) return;
        EscapeTextsSO t = instance.texts;
        switch (kind)
        {
            // 같은 순간에 오는 "잡혔습니다" 알림이 먼저 보이도록 스파이 알림은 조금 뒤에 띄운다.
            case EscapeNoticeKind.SpyCaught: instance.StartCoroutine(instance.ToastLater(t.spyCaught, SpyCaughtToastDelay)); break;
            case EscapeNoticeKind.CookieCaught:
                Toast(CookieCaughtText(t, itemId), alert: true);
                break;
            case EscapeNoticeKind.DeviceComplete: Toast(t.deviceComplete); break;
            case EscapeNoticeKind.BuildingRepaired: Toast(t.buildingRepaired); break;
            case EscapeNoticeKind.ExitsOpened: Toast(t.exitsOpened, alert: true); break;
            case EscapeNoticeKind.MonsterRage: Toast(t.monsterRage, alert: true); break;   // §99.5 모두에게
            case EscapeNoticeKind.RainbowAppeared: Toast(t.rainbowAppeared, alert: true); break;
            // case EscapeNoticeKind.RainbowBroken: Toast(t.rainbowBroken, alert: true); break;
            case EscapeNoticeKind.RainbowBroken:   // Request1202 P2 #19 모두에게 글자 알림 + 경보음(사이렌 함정의 두 음 사이렌 한 바퀴, 2D)
                Toast(t.rainbowBroken, alert: true);
                GameAudio.Play(SoundId.SirenAlarm);
                break;
            case EscapeNoticeKind.AllDecoysGone: instance.StartCoroutine(instance.ToastLater(t.allDecoysGone, DecoysGoneToastDelay)); break;
            case EscapeNoticeKind.MaterialRestored:
                ItemSO restored = instance.manager.Catalog.Find(itemId);
                string restoredName = restored == null ? itemId : instance.IsUnknownToLocal(restored) ? t.unknownMaterial : restored.DisplayName;
                Toast(string.Format(t.materialRestored, restoredName));
                break;
            case EscapeNoticeKind.ChestsRefilled:   // §90 C8 쿠키·스파이 화면만(방장이 술래에게는 보내지 않는다)
                if (RoomState.IsLocalMonster()) break;
                Toast(t.chestsRefilled);
                GameAudio.Play(SoundId.ChestRefill);
                break;
            case EscapeNoticeKind.NoiseBomb:
                Toast(t.noiseBombAlarm, alert: true);
                // 빛기둥은 철창이 서 있는 동안 SirenTrapPresenter가 보인다(§74 P12)
                break;
        }
    }

    // ---------------- build ----------------

    private void Build()
    {
        // 오른쪽 위 필요한 재료
        var reqRoot = NewRect("Requirements", transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -120f), new Vector2(300f, 40f * MaxRequirementRows));
        reqRoot.pivot = new Vector2(1f, 1f);
        for (int i = 0; i < MaxRequirementRows; i++)
        {
            var row = NewRect("Row" + i, reqRoot, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -i * 40f), new Vector2(0f, 36f));
            row.pivot = new Vector2(0.5f, 1f);
            var bg = row.gameObject.AddComponent<Image>();
            bg.sprite = WhiteSprite(); bg.color = new Color(0f, 0f, 0f, 0.45f); bg.raycastTarget = false;
            HudWood.Frame(bg, 0.75f); // 14부 D2: 나무 칸(반투명), 스킨이 없으면 위 단색 그대로
            var icon = NewImage("Icon", row, new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(28f, 28f));
            var label = NewText("Label", row, 22f, TextAlignmentOptions.MidlineLeft);
            label.rectTransform.anchorMin = new Vector2(0f, 0f); label.rectTransform.anchorMax = new Vector2(1f, 1f);
            label.rectTransform.offsetMin = new Vector2(40f, 0f); label.rectTransform.offsetMax = new Vector2(-8f, 0f);
            HudWood.Text(label);
            rows.Add(new RequirementRow { Root = row.gameObject, Icon = icon, Label = label });
            row.gameObject.SetActive(false);
        }

        // 아래 가운데 인벤토리 4칸
        var bar = NewRect("Hotbar", transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, HotbarY), new Vector2(4 * 96f, HotbarHeight));
        hotbar = bar;
        hotbarGroup = bar.gameObject.AddComponent<CanvasGroup>();
        hotbarGroup.blocksRaycasts = false;
        for (int i = 0; i < slots.Length; i++)
        {
            var cell = NewRect("Slot" + (i + 1), bar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f + i * 96f, 0f), new Vector2(86f, 86f));
            var frame = cell.gameObject.AddComponent<Image>();
            frame.sprite = WhiteSprite(); frame.raycastTarget = false;
            HudWood.Frame(frame);
            var icon = NewImage("Icon", cell, new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(50f, 50f));
            var name = NewText("Name", cell, 15f, TextAlignmentOptions.Bottom);
            name.rectTransform.anchorMin = Vector2.zero; name.rectTransform.anchorMax = Vector2.one;
            name.rectTransform.offsetMin = new Vector2(2f, 2f); name.rectTransform.offsetMax = new Vector2(-2f, -2f);
            var number = NewText("Key", cell, 16f, TextAlignmentOptions.TopLeft);
            number.rectTransform.anchorMin = Vector2.zero; number.rectTransform.anchorMax = Vector2.one;
            number.rectTransform.offsetMin = new Vector2(6f, 2f); number.rectTransform.offsetMax = new Vector2(-4f, -4f);
            number.text = (i + 1).ToString();
            var charges = NewText("Charges", cell, 18f, TextAlignmentOptions.TopRight);
            charges.rectTransform.anchorMin = Vector2.zero; charges.rectTransform.anchorMax = Vector2.one;
            charges.rectTransform.offsetMin = new Vector2(2f, 2f); charges.rectTransform.offsetMax = new Vector2(-6f, -4f);
            HudWood.Text(name); HudWood.Text(number); HudWood.Text(charges);
            slots[i] = new SlotView { Frame = frame, Icon = icon, Name = name, Charges = charges };
        }

        // 가운데 위 알림·마녀 타이머·낙하 경고는 HudNoticeBoard(§101.3)

        // 스파이 표시(왼쪽 위, 본인에게만)
        // var badge = NewRect("SpyBadge", transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210f, -60f), new Vector2(140f, 44f));
        var badge = NewRect("SpyBadge", transform, new Vector2(0f, 1f), new Vector2(0f, 1f), SpyBadgePos, new Vector2(140f, 44f)); // 역할 카드가 같은 자리로 날아온다
        var badgeBg = badge.gameObject.AddComponent<Image>();
        badgeBg.sprite = WhiteSprite(); badgeBg.color = new Color(0.55f, 0f, 0.1f, 0.85f); badgeBg.raycastTarget = false;
        var badgeText = NewText("Text", badge, 26f, TextAlignmentOptions.Center);
        badgeText.rectTransform.anchorMin = Vector2.zero; badgeText.rectTransform.anchorMax = Vector2.one;
        badgeText.rectTransform.offsetMin = Vector2.zero; badgeText.rectTransform.offsetMax = Vector2.zero;
        badgeText.text = texts.spyBadge;
        spyBadge = badge.gameObject;
        spyBadge.SetActive(false);

        // 괴물 소음폭탄 남은 칸(아래 가운데, 괴물에게만)
        bombText = NewText("Bombs", transform, 28f, TextAlignmentOptions.Center);
        bombText.rectTransform.anchorMin = new Vector2(0.5f, 0f); bombText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        bombText.rectTransform.anchoredPosition = new Vector2(0f, 60f); bombText.rectTransform.sizeDelta = new Vector2(400f, 44f);
        bombText.color = new Color(1f, 0.55f, 0.5f);
        bombText.gameObject.SetActive(false);

        // 오른쪽 아래 스킬 칸(§26 H9)
        gameObject.AddComponent<SkillHud>().Init(manager, texts);
        gameObject.AddComponent<StaminaHud>().Init(HotbarWidth, HotbarTop); // 인벤토리 1~4칸 바로 위 스태미나 막대(§46.3)
        gameObject.AddComponent<SpeedBoostHud>().Init(HotbarWidth, HotbarTop); // 그 위 스케이트 남은 시간(§69 B4)
        gameObject.AddComponent<CarryStruggleHud>().Init(); // 들렸을 때 좌우 연타 안내(§69 C2)

    }

    // ---------------- update ----------------

    private void Update()
    {
        // 결과 화면이 뜨면 HUD(가방·필요 재료·알림)는 결과 위를 가리지 않도록 숨긴다.
        bool showHud = GamePhaseState.Current != GamePhase.Result;
        if (hudCanvas.enabled != showHud) hudCanvas.enabled = showHud;
        if (!showHud) return;
        TickStolenNotices();
        if (!Mathf.Approximately(hotbar.anchoredPosition.y, HotbarY)) hotbar.anchoredPosition = new Vector2(0f, HotbarY);
        if (!Mathf.Approximately(hotbarGroup.alpha, 1f)) hotbarGroup.alpha = 1f;
        if (Time.unscaledTime >= nextRequirementRefresh) { nextRequirementRefresh = Time.unscaledTime + RequirementRefreshSeconds; RefreshRequirements(); }
        // RefreshBombs();   // Request1127 12부 O4: 스킬 칸 "사이렌 함정 3/3"과 같은 정보라 아래 글자는 쓰지 않는다
        if (bombText.gameObject.activeSelf) bombText.gameObject.SetActive(false);

        if (boundInventory != PlayerInventory.Local)
        {
            if (boundInventory != null) boundInventory.Changed -= RefreshHotbar;
            boundInventory = PlayerInventory.Local;
            if (boundInventory != null) boundInventory.Changed += RefreshHotbar;
            RefreshHotbar();
            RefreshRequirements();
        }

        bool spy = RoomState.IsLocalSpy();
        // if (spyBadge.activeSelf != spy) spyBadge.SetActive(spy);
        // if (spy && !spyNoticeShown)
        // Request1127 10부: 역할 카드가 끝난 뒤 배지를 켠다(카드가 배지 자리로 날아와 들어간다). "당신은 스파이" 알림은 카드가 대신하고,
        // 카드 그림이 없을 때(카드 없이 끝남)만 예전처럼 띄운다.
        bool cardDone = roleCard == null || roleCard.Finished;
        // bool showBadge = spy && cardDone;
        bool showBadge = spy && cardDone && (roleCard == null || !roleCard.Docked); // 15부: 카드가 남아 있으면 빨간 글자 상자 대신 카드
        if (spyBadge.activeSelf != showBadge) spyBadge.SetActive(showBadge);
        if (spy && !spyNoticeShown && cardDone && (roleCard == null || roleCard.Kind == RoleCardKind.None))
        {
            spyNoticeShown = true;
            ShowToast(texts.youAreSpy, 4f, false);
            UiSoundCues.Toast(alert: false);
        }

        // 마녀 타이머는 등장 연출이 끝난 뒤부터 보인다 — 그 순간 정확히 타이머 값부터 센다(§25 결정 1)
        bool timeAttack = RoomState.TryGetDouble(NetKeys.TimeAttackEndTime, out double end) && GamePhaseState.Current == GamePhase.TimeAttack
                          && WitchTimeline.TryGetAppearAt(out double appearAt) && Net.Clock.Time >= WitchTimeline.WalkStart(appearAt);
        if (timeAttackShown && !timeAttack) { board.Clear(NoticeLaneKind.Timer, instant: true); lastTimeAttackSeconds = -1; }
        timeAttackShown = timeAttack;
        if (timeAttack)
        {
            int seconds = Mathf.Max(0, Mathf.CeilToInt((float)(end - Net.Clock.Time)));
            if (seconds != lastTimeAttackSeconds)
            {
                if (lastTimeAttackSeconds >= 0) UiSoundCues.CountdownTick(seconds); // 타임어택 마지막 10초
                lastTimeAttackSeconds = seconds;
                board.Post(NoticeLaneKind.Timer, new HudNotice(string.Format(texts.timeAttackFormat, seconds / 60, seconds % 60)));
            }
        }
    }

    private int lastBombs = -1;

    // 괴물: 소음폭탄 남은 칸(Request1009Plan.md §25.5 K).
    private void RefreshBombs()
    {
        bool monster = RoomState.IsLocalMonster();
        if (bombText.gameObject.activeSelf != monster) bombText.gameObject.SetActive(monster);
        if (!monster) return;
        int left = NoiseBombPresenter.LocalChargesLeft(manager);
        if (left == lastBombs) return;
        lastBombs = left;
        bombText.text = string.Format(texts.noiseBombCharges, left, EscapeAuthority.BombMaxCharges);
    }

    private void RefreshHotbar()
    {
        PlayerInventory inv = boundInventory;
        for (int i = 0; i < slots.Length; i++)
        {
            ItemSO item = inv != null ? inv.ItemAt(i) : null;
            bool selected = inv != null && inv.Selected == i;
            // slots[i].Frame.color = selected ? new Color(1f, 0.85f, 0.3f, 0.9f) : new Color(0f, 0f, 0f, 0.5f);
            slots[i].Frame.color = HudWood.Available ? HudWood.SlotColor(selected) : selected ? new Color(1f, 0.85f, 0.3f, 0.9f) : new Color(0f, 0f, 0f, 0.5f);
            slots[i].Icon.enabled = item != null;
            bool unknown = item != null && IsUnknownToLocal(item);
            if (item != null)
            {
                slots[i].Icon.sprite = item.Icon != null && !unknown ? item.Icon : WhiteSprite();
                slots[i].Icon.color = unknown ? new Color(0.5f, 0.5f, 0.55f) : item.Icon != null ? Color.white : item.Tint;
            }
            slots[i].Name.text = item == null ? string.Empty : unknown ? texts.unknownMaterial : item.DisplayName;
            int index = inv != null && item != null ? inv.HeldItemIndexAt(i) : -1;
            slots[i].Charges.text = item != null && item.IsTool && index >= 0 && manager.State != null ? manager.State.Items[index].Charges.ToString() : string.Empty;
        }
    }

    // §110 S 스파이도 물건 그림·이름은 안다(어느 건물에 필요한지만 모름 — SpyKnowledge). 예전: 스파이 화면 재료는 "?"·회색 칸.
    private bool IsUnknownToLocal(ItemSO item) => !SpyKnowledge.KnowsItem(item);

    private static bool RocketAccepts(IEscapeStateView s, string itemId)
    {
        if (s == null) return false;
        for (int i = 0; i < s.RocketSlots.Count; i++) if (s.RocketSlots[i].Allows(itemId)) return true;   // 인덱스로 돈다(IReadOnlyList foreach는 열거자 할당)
        return false;
    }

    // 건물 4곳(활성만): 쿠키 = 재료 그림·이름·게이지 %, 괴물 = "?"·가동 여부.
    // 스파이는 건물 대신 "스파이 로켓" 제목 + 칸마다 재료 그림·이름·%(✓) + 넣은 수리키트 수(§26 H4).
    private readonly List<RequirementEntry> entries = new List<RequirementEntry>();
    private IRequirementView cookieView, monsterView, spyView;

    // 역할마다 줄 규칙(§103.1 IRequirementView) — 쿠키: 이름 + %, 술래: 이름 + 넣었으면 ✓, 스파이: 로켓 칸
    private IRequirementView ViewForLocal()
    {
        if (cookieView == null)
        {
            cookieView = new CookieRequirementView(manager.Catalog, texts, WhiteSprite());
            monsterView = new MonsterRequirementView(manager.Catalog, texts, WhiteSprite());
            spyView = new SpyRequirementView(manager.Catalog, texts, WhiteSprite(), MaxRequirementRows);
        }
        return RoomState.IsLocalSpy() ? spyView : RoomState.IsLocalMonster() ? monsterView : cookieView;
    }

    private void RefreshRequirements()
    {
        RefreshHotbar();
        EscapeState s = manager.State;
        entries.Clear();
        if (s != null) ViewForLocal().Fill(s, Net.Clock.Time, entries);
        for (int i = 0; i < rows.Count; i++)
        {
            bool show = i < entries.Count;
            if (rows[i].Root.activeSelf != show) rows[i].Root.SetActive(show);
            if (!show) continue;
            RequirementEntry e = entries[i];
            rows[i].Icon.sprite = e.Icon;
            rows[i].Icon.color = e.Color;
            rows[i].Label.text = e.Label;
            // rows[i].Label.color = e.Done ? new Color(0.5f, 1f, 0.5f) : Color.white;
            rows[i].Label.color = e.Done ? new Color(0.5f, 1f, 0.5f) : HudWood.TextColor;
        }
    }

    // 마녀 타이머 알림과 같은 순간에 오므로 그 알림이 지나간 뒤 띄운다.
    private const float DecoysGoneToastDelay = 4f;
    private const float SpyCaughtToastDelay = 2.5f;

    // "'닉네임'이(가) 잡혔습니다!" — 닉네임 끝 글자로 조사를 고른다.
    public static string CookieCaughtText(EscapeTextsSO t, string actorText)
    {
        string name = actorText;
        if (int.TryParse(actorText, out int actor) && Net.Session.InRoom)
        {
            NetPlayer p = NetPlayer.Find(actor);
            if (p != null) name = string.IsNullOrEmpty(p.NickName) ? "#" + actor : p.NickName;
        }
        string format = !KoreanText.EndsWithHangul(name) ? t.cookieCaughtOther
            : KoreanText.HasFinalConsonant(name) ? t.cookieCaughtWithFinal : t.cookieCaughtNoFinal;
        return string.Format(format, name);
    }

    private IEnumerator ToastLater(string message, float delay)
    {
        yield return new WaitForSeconds(delay);
        Toast(message, alert: true);
    }

    private void ShowToast(string message, float hold, bool alert) => board.Post(NoticeLaneKind.Toast, new HudNotice(message, alert, hold));

    // ---------------- ui helpers ----------------

    internal static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    internal static Image NewImage(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        RectTransform rt = NewRect(name, parent, anchor, anchor, pos, size);
        var image = rt.gameObject.AddComponent<Image>();
        image.sprite = WhiteSprite();
        image.raycastTarget = false;
        return image;
    }

    internal static TMP_Text NewText(string name, Transform parent, float size, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = align;
        text.color = Color.white;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    internal static Sprite WhiteSprite()
    {
        if (whiteSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }
        return whiteSprite;
    }
}
