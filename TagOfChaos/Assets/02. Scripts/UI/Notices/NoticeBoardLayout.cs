// 화면 위 가운데 알림판의 줄 자리(Request1127 12부 O1, 1920×1080 기준, 위 기준 위쪽 변). 값 묶음(불변).
// 맵(Map)은 예전 HudNoticeBoard 상수 그대로다. 대기실(Lobby)은 위쪽에 캐릭터 버튼(−10~−120)이, 오른쪽에 대기실 창(x 1300부터)이
// 있어서 알림 줄을 버튼 아래로 내리고 조금 왼쪽에 둔다. 대기실은 알림(Toast) 줄만 쓴다(HudBoardAlertOutput).
public readonly struct NoticeBoardLayout
{
    public readonly float TimerTop, ToastTop, WarningTop, Width, OffsetX;

    public NoticeBoardLayout(float timerTop, float toastTop, float warningTop, float width, float offsetX)
    {
        TimerTop = timerTop;
        ToastTop = toastTop;
        WarningTop = warningTop;
        Width = width;
        OffsetX = offsetX;
    }

    // Request1202 #28: toasts moved down from -100 to -150 (clear of the timer -30..-90), warning from -310 to -350 (below the 3 toast rows -150..-342)
    public static readonly NoticeBoardLayout Map = new NoticeBoardLayout(-30f, -150f, -350f, 1100f, 0f);
    public static readonly NoticeBoardLayout Lobby = new NoticeBoardLayout(-380f, -140f, -440f, 860f, -170f);

    // 줄의 화면 가로 범위(기준 해상도 폭 1920, 가운데 기준) — 시험·점검용
    public float Left(float referenceWidth) => referenceWidth * 0.5f + OffsetX - Width * 0.5f;
    public float Right(float referenceWidth) => referenceWidth * 0.5f + OffsetX + Width * 0.5f;
}
