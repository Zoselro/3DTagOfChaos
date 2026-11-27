using UnityEngine;

// 껌에 맞은 동안 몸 전체를 보라로 물들인다(Request1127 6부 G3) — 3.5초 동안 점점 옅어진다. 공유 재질은 건드리지 않고
// 렌더러마다 MaterialPropertyBlock의 색만 바꾼다(다른 효과가 쓰는 블록 값은 그대로 둔다). 모든 화면에서 같다(맞은 상태는 방장이 복제).
public sealed class GumBodyTint
{
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private const float MaxBlend = 0.75f;
    // 캐릭터 모델 기준 키(루트 크기 1일 때 m). 실행 중 스킨 경계가 작게 잡힐 때의 하한
    private const float UnitHeight = 2.06f;

    private readonly Renderer[] renderers;
    private readonly Color[] baseColors;
    private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    private readonly Color tint;
    private float applied = -1f;

    public GumBodyTint(GameObject character, Color tint)
    {
        this.tint = tint;
        renderers = character.GetComponentsInChildren<SkinnedMeshRenderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            Material m = renderers[i].sharedMaterial;
            baseColors[i] = m != null && m.HasProperty(ColorId) ? m.GetColor(ColorId) : Color.white;
        }
    }

    // k: 붙은 정도(1 → 0, GumTrapRules.StickAmount). 값이 거의 같으면 다시 쓰지 않는다.
    public void Set(float k)
    {
        k = Mathf.Clamp01(k);
        if (Mathf.Abs(k - applied) < 0.01f) return;
        applied = k;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor(ColorId, Color.Lerp(baseColors[i], tint, MaxBlend * k));
            r.SetPropertyBlock(block);
        }
    }

    public void Clear() => Set(0f);

    // 캐릭터 키(m) — 스킨 메시 경계 높이와 루트 크기 어림 중 큰 값(실행 중 스킨 경계는 자세·컬링에 따라 작게 잡힐 수 있다)
    public static float HeightOf(GameObject character)
    {
        bool any = false;
        Bounds b = default;
        foreach (SkinnedMeshRenderer r in character.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        float byScale = UnitHeight * Mathf.Max(0.5f, character.transform.lossyScale.y);
        // return any ? b.size.y : 2f * Mathf.Max(1f, character.transform.lossyScale.y);
        return any ? Mathf.Max(b.size.y, byScale) : byScale;
    }
}
