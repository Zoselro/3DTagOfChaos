using System.Collections.Generic;
using UnityEngine;

// 화면 위 가운데 알림판(Request1009Plan.md §101.3). 예전에는 알림(−170)·낙하 경고(−170)·마녀 타이머(−110)·ScreenToast(−90~−146)가
// 서로 겹치는 자리에 따로 글 상자를 만들었고, 알림은 한 칸이라 새 알림이 앞 알림을 바로 지웠다.
// 줄을 나눠(위에서) 타이머 −30 · 알림 3줄 −100부터 64씩 · 경고 −310에 둔다(1920×1080 기준, 위 기준 위쪽 변).
// 캡슐화: 줄 자리·풀·합치기는 이 클래스와 줄(NoticeLane)만 안다. 부르는 쪽은 INoticeSink(Post·Clear)만 쓴다.
public sealed class HudNoticeBoard : MonoBehaviour, INoticeSink
{
    public const float Width = 1100f;
    public const float TimerTop = -30f, ToastTop = -100f, WarningTop = -310f;

    public static HudNoticeBoard Current { get; private set; }

    private readonly Dictionary<NoticeLaneKind, NoticeLane> lanes = new Dictionary<NoticeLaneKind, NoticeLane>();

    public static HudNoticeBoard Create(Transform hudCanvas)
    {
        var board = hudCanvas.gameObject.AddComponent<HudNoticeBoard>();
        board.lanes[NoticeLaneKind.Timer] = new ValueLane(Lane(hudCanvas, "TimerLane", TimerTop, 60f), 400f, 44f, new Color(1f, 0.25f, 0.25f));
        board.lanes[NoticeLaneKind.Toast] = new StackLane(Lane(hudCanvas, "ToastLane", ToastTop, StackLane.RowStep * StackLane.Rows), Width);
        board.lanes[NoticeLaneKind.Warning] = new StickyLane(Lane(hudCanvas, "WarningLane", WarningTop, 60f), 900f, new Color(1f, 0.86f, 0.2f));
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

    private static RectTransform Lane(Transform parent, string name, float top, float height)
    {
        RectTransform rt = EscapeHud.NewRect(name, parent, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, top), new Vector2(Width, height));
        rt.pivot = new Vector2(0.5f, 1f);
        return rt;
    }
}
