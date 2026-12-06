using System.Collections.Generic;
using UnityEngine;

// 화면 위 가운데 알림판(Request1009Plan.md §101.3). 예전에는 알림(−170)·낙하 경고(−170)·마녀 타이머(−110)·ScreenToast(−90~−146)가
// 서로 겹치는 자리에 따로 글 상자를 만들었고, 알림은 한 칸이라 새 알림이 앞 알림을 바로 지웠다.
// 줄을 나눠(위에서) 타이머 −30 · 알림 3줄 −150부터 64씩 · 경고 −350에 둔다(1920×1080 기준, 위 기준 위쪽 변 — Request1202 #28에서 −100·−310을 내림).
// 캡슐화: 줄 자리·풀·합치기는 이 클래스와 줄(NoticeLane)만 안다. 부르는 쪽은 INoticeSink(Post·Clear)만 쓴다.
public sealed class HudNoticeBoard : MonoBehaviour, INoticeSink
{
    public const float Width = 1100f;
    public const float TimerTop = -30f, ToastTop = -150f, WarningTop = -350f; // same as NoticeBoardLayout.Map (Request1202 #28)

    public static HudNoticeBoard Current { get; private set; }

    private readonly Dictionary<NoticeLaneKind, NoticeLane> lanes = new Dictionary<NoticeLaneKind, NoticeLane>();
    private readonly List<RectTransform> laneRoots = new List<RectTransform>(3);

    public NoticeBoardLayout Layout { get; private set; }
    public RectTransform[] LaneRoots => laneRoots.ToArray(); // HudCutsceneHider가 남길 줄(Request1127 12부 O5)

    // public static HudNoticeBoard Create(Transform hudCanvas)
    // {
    //     var board = hudCanvas.gameObject.AddComponent<HudNoticeBoard>();
    //     board.lanes[NoticeLaneKind.Timer] = new ValueLane(Lane(hudCanvas, "TimerLane", TimerTop, 60f), 400f, 44f, new Color(1f, 0.25f, 0.25f));
    //     board.lanes[NoticeLaneKind.Toast] = new StackLane(Lane(hudCanvas, "ToastLane", ToastTop, StackLane.RowStep * StackLane.Rows), Width);
    //     board.lanes[NoticeLaneKind.Warning] = new StickyLane(Lane(hudCanvas, "WarningLane", WarningTop, 60f), 900f, new Color(1f, 0.86f, 0.2f));
    //     Current = board;
    //     return board;
    // }
    public static HudNoticeBoard Create(Transform hudCanvas) => Create(hudCanvas, NoticeBoardLayout.Map);

    // Request1127 12부 O1: 화면마다 줄 자리를 다르게(맵 = 예전 자리, 대기실 = 캐릭터 버튼 아래)
    public static HudNoticeBoard Create(Transform hudCanvas, NoticeBoardLayout layout)
    {
        var board = hudCanvas.gameObject.AddComponent<HudNoticeBoard>();
        board.Layout = layout;
        board.lanes[NoticeLaneKind.Timer] = new ValueLane(board.Lane(hudCanvas, "TimerLane", layout, layout.TimerTop, 60f), 400f, 44f, new Color(1f, 0.25f, 0.25f));
        board.lanes[NoticeLaneKind.Toast] = new StackLane(board.Lane(hudCanvas, "ToastLane", layout, layout.ToastTop, StackLane.RowStep * StackLane.Rows), layout.Width);
        board.lanes[NoticeLaneKind.Warning] = new StickyLane(board.Lane(hudCanvas, "WarningLane", layout, layout.WarningTop, 60f), Mathf.Min(900f, layout.Width), NoticeRow.WarmText); // A안: soft orange instead of saturated yellow
        Current = board;
        return board;
    }

    public NoticeLane LaneOf(NoticeLaneKind kind) => lanes[kind];

    public void Post(NoticeLaneKind lane, HudNotice notice)
    {
        if (string.IsNullOrEmpty(notice.Text)) return;
        lanes[lane].Show(notice);
    }

    public void Clear(NoticeLaneKind lane, bool instant = false) => lanes[lane].Hide(instant);

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        foreach (NoticeLane l in lanes.Values) l.Tick(dt);
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    // private static RectTransform Lane(Transform parent, string name, float top, float height)
    // {
    //     RectTransform rt = EscapeHud.NewRect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(Width, height));
    //     rt.pivot = new Vector2(0.5f, 1f);
    //     return rt;
    // }
    private RectTransform Lane(Transform parent, string name, NoticeBoardLayout layout, float top, float height)
    {
        RectTransform rt = EscapeHud.NewRect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(layout.OffsetX, top), new Vector2(layout.Width, height));
        rt.pivot = new Vector2(0.5f, 1f);
        laneRoots.Add(rt);
        return rt;
    }
}
