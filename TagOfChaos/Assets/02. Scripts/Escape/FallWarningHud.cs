// using Photon.Pun; // §115 S7
using UnityEngine;

// §90 W2·W3 Heaven Of Bakery 낙하 경고(쿠키·스파이 본인 화면, 이 맵만). EscapeHud가 붙인다.
// Request1202 #29: 본인이 계단 입구(StairEntryMarker)에 처음 들어올 때 판당 한 번만 알림판 경고 줄에 안내(StairNoticeSeconds 뒤 해제).
//     패러글라이더를 들고 있으면 "패러글라이더를 펴면 안전합니다"로 바뀐다. 예전 가장자리 0.2초 연속 경고는 없앴다.
// W3: 준비 시간 중 한 번 안내.
public class FallWarningHud : MonoBehaviour
{
    private EscapeManager manager;
    private bool introShown, stairShown, posted;
    private float clearAt;
    private string postedText;

    // 글 상자는 만들지 않는다 — 알림판의 경고 줄(HudNoticeBoard, §101.3)에 켜고 끈다(예전에는 알림과 같은 −170 자리에 따로 만들어 겹쳤다).
    public void Init(EscapeManager owner, Transform canvas) => manager = owner;

    private bool MapOn => manager != null && manager.Recipe != null && SkyFallRules.MapHasSkyFall(manager.Recipe.MapName);

    private void OnEnable() => StairEntryMarker.Entered += OnStairEntered;

    private void OnDisable()
    {
        StairEntryMarker.Entered -= OnStairEntered;
        if (posted && HudNoticeBoard.Current != null && OwnsWarningLane(HudNoticeBoard.Current)) HudNoticeBoard.Current.Clear(NoticeLaneKind.Warning, instant: true);
        posted = false;
    }

    private void Update()
    {
        INoticeSink board = HudNoticeBoard.Current;
        if (!MapOn || board == null) return;
        if (!introShown && GamePhaseState.Current == GamePhase.Prepare && LocalCookie() != null)
        {
            introShown = true;
            EscapeHud.Toast(EscapeTextsSO.Current.fallIntro, alert: true);   // W3
        }
        if (posted && Time.unscaledTime >= clearAt)
        {
            posted = false;
            if (OwnsWarningLane(HudNoticeBoard.Current)) board.Clear(NoticeLaneKind.Warning);   // 녹음기 등 다른 경고가 덮어썼으면 지우지 않는다
        }
    }

    private bool OwnsWarningLane(HudNoticeBoard board)
    {
        StickyLane lane = board.LaneOf(NoticeLaneKind.Warning) as StickyLane;
        return lane != null && SkyFallRules.StairNoticeOwnsLane(lane.IsOn, lane.Row.Message, postedText);
    }

    private void OnStairEntered(GameObject body)
    {
        if (body == null || !body.TryGetComponent(out HideOrSeekPlayer me)) return;
        bool local = me.IsMine && CharacterRegistry.IsAlive(me) && !me.IsBroken;
        if (!SkyFallRules.StairNoticeDue(MapOn, local, stairShown)) return;
        INoticeSink board = HudNoticeBoard.Current;
        if (board == null) return;
        stairShown = true;
        string text = HoldsGlider(me) ? EscapeTextsSO.Current.fallWarningGlider : EscapeTextsSO.Current.fallWarning;
        board.Post(NoticeLaneKind.Warning, new HudNotice(text, alert: true));   // 0.3초 서서히(StickyLane)
        posted = true;
        postedText = text;
        clearAt = Time.unscaledTime + SkyFallRules.StairNoticeSeconds;
    }

    private bool HoldsGlider(HideOrSeekPlayer me)
    {
        IEscapeStateView s = manager.State;
        if (s == null || me.View == null || me.View.Owner == null) return false;
        int actor = me.View.Owner.ActorNumber;
        for (int itIndex = 0; itIndex < s.Items.Count; itIndex++)
        {
            EscapeState.Item it = s.Items[itIndex];
            if (it.Loc != ItemLocation.Held || it.A != actor) continue;
            ItemSO def = manager.Catalog.Find(it.Id);
            if (def != null && def.IsTool && def.Tool.Behavior.SavesFromFall) return true; // 패러글라이더
        }
        return false;
    }

    private static HideOrSeekPlayer LocalCookie()
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (c is HideOrSeekPlayer h && h.IsMine && CharacterRegistry.IsAlive(c)) return h;
        return null;
    }
}
