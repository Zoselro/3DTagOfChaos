using UnityEngine;
using UnityEngine.UI;

// §109 S1 스크롤 빠르기 값은 여기 한 곳에 둔다(씬마다 흩어진 숫자 대신).
public static class UiScrollTuning
{
    public const float RoomList = 30f;   // 로비 방 목록(예전 1 — 휠 한 칸에 거의 안 움직였다)
    public const float Settings = 30f;   // 설정 창(지금 값)
    public const float Chat = RoomList;  // 채팅 칸(Request1127 12부 — 예전 1, 로비 방 목록과 같은 빠르기로)
}

// 스크롤 빠르기를 주는 쪽 — 나중에 설정 창 옵션으로 바꾸면 이것만 바꾼다.
public abstract class ScrollSpeedSource
{
    public abstract float Sensitivity { get; }
}

public sealed class FixedScrollSpeed : ScrollSpeedSource
{
    private readonly float value;
    public FixedScrollSpeed(float value) { this.value = value; }
    public override float Sensitivity => value;
}

public static class ScrollSensitivityApplier
{
    public static void Apply(ScrollRect scroll, ScrollSpeedSource source)
    {
        if (scroll == null || source == null) return;
        scroll.scrollSensitivity = source.Sensitivity;
    }
}
