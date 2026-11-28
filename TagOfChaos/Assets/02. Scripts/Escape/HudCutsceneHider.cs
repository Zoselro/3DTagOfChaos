using UnityEngine;

// 마녀 장면처럼 조작이 멈추는 장면 동안(PlayerInput.CutsceneActive) HUD를 서서히 숨기고, 알림 줄만 남긴다(Request1127 12부 O5).
// 남길 것은 Init에 넘긴 줄들 — 그 줄은 부모의 흐림을 따르지 않는다(ignoreParentGroups).
// 최적화: 목표에 닿으면 매 프레임 값을 쓰지 않는다. 내 화면 표시만 바꾼다(네트워크 무관).
public sealed class HudCutsceneHider : MonoBehaviour
{
    private const float FadePerSecond = 4f;
    private CanvasGroup group;

    public float Alpha => group != null ? group.alpha : 1f;

    public void Init(params RectTransform[] keep)
    {
        if (!TryGetComponent(out group)) group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = true;
        foreach (RectTransform k in keep)
        {
            if (k == null) continue;
            if (!k.TryGetComponent(out CanvasGroup g)) g = k.gameObject.AddComponent<CanvasGroup>();
            g.ignoreParentGroups = true;
            g.blocksRaycasts = false;
        }
    }

    // 장면이면 0, 아니면 1(시험용으로도 부른다)
    public static float TargetFor(bool cutscene) => cutscene ? 0f : 1f;

    private void Update()
    {
        if (group == null) return;
        float target = TargetFor(PlayerInput.CutsceneActive);
        if (Mathf.Approximately(group.alpha, target)) return;
        group.alpha = Mathf.MoveTowards(group.alpha, target, FadePerSecond * Time.unscaledDeltaTime);
    }
}
