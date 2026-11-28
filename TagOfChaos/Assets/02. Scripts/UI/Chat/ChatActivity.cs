using UnityEngine;

// 채팅 칸 바탕의 보임(Request1127 12부 O3, 순수 클래스 — EditMode 시험). 마지막 활동(새 줄·입력 중) 뒤 HoldSeconds 동안 다 보이고
// FadeSeconds 동안 흐려진다. 글자는 이 값과 상관없이 늘 보인다(사용자 결정: 회색 상자만 숨김).
public sealed class ChatActivity
{
    public const float HoldSeconds = 10f;
    public const float FadeSeconds = 1.5f;

    private float lastActive = float.NegativeInfinity;

    public void Touch(float now) => lastActive = now;

    public float AlphaAt(float now, bool typing) =>
        typing ? 1f : 1f - Mathf.Clamp01((now - lastActive - HoldSeconds) / FadeSeconds);
}
