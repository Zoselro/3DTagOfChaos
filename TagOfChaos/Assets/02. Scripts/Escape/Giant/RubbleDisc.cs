using UnityEngine;

// 무너진 자리 흙먼지 자국(Request1009Plan.md §102 F5). 예전 RubbleGround는 경계 상자(지붕 빛기둥까지) × 0.42의 어두운 속 재질 원판을
// 물리 바닥 + 0.04 m에 깔아 "구멍"처럼 보였다(초콜릿 Q2 반지름 31.5 m). 이제:
// - 크기 = 남는 부분을 뺀 건물 폭 × Scale, 최대 MaxRadius
// - 높이 = 바닥 + Lift(맵 타일 0.06 m 위)
// - 재질 = 속 재질 색을 바닥 흙빛 쪽으로 Brighten만큼 밝힌 Standard Fade 복사본 + 가장자리가 투명해지는 원형 그라데이션
// BrokenGroundFill이라 SetBroken(false)(되돌리기)에서 함께 꺼진다.
public sealed class RubbleDisc : BrokenGroundFill
{
    public const float Scale = 0.3f, MaxRadius = 12f, MinRadius = 2f, Lift = 0.1f, Brighten = 0.5f;
    public static readonly Color DustColor = new Color(0.66f, 0.58f, 0.5f, 1f);
    private static Texture2D fadeTexture;

    public static float RadiusFor(Bounds b) => Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) * Scale, MinRadius, MaxRadius);

    public static Color Tint(Color inner) => Color.Lerp(inner, DustColor, Brighten) * new Color(1f, 1f, 1f, 0.9f);

    public static RubbleDisc Create(Transform parent, Vector3 at, float radius, Material inner, Mesh disc)
    {
        var go = new GameObject("RubbleDisc");
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        go.AddComponent<MeshFilter>().sharedMesh = disc;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = FadeMaterial(inner);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = true;
        var fill = go.AddComponent<RubbleDisc>();
        fill.parts = new Renderer[] { mr };
        fill.Show(true);
        return fill;
    }

    private static Material FadeMaterial(Material inner)
    {
        var m = new Material(inner) { name = inner.name + "_Rubble" };
        if (m.shader != null && m.shader.name == "Standard")
        {
            m.SetFloat("_Mode", 2f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            m.EnableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_NORMALMAP");   // FragmentFader와 같은 변형(빌드에 들어 있는 조합)
            m.renderQueue = 2990;            // 타일(불투명) 뒤, 다른 투명보다 먼저
            m.mainTexture = FadeTexture();
        }
        Color c = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.gray;
        if (m.HasProperty("_Color")) m.SetColor("_Color", Tint(c));
        return m;
    }

    // 가운데 불투명 → 가장자리 투명(반지름 0.6부터 줄어 1에서 0). r = 가운데에서 거리 / 반지름
    public static float EdgeAlpha(float r) => Mathf.Clamp01(1f - Mathf.InverseLerp(0.6f, 1f, r));

    public static Texture2D FadeTexture()
    {
        if (fadeTexture != null) return fadeTexture;
        const int N = 64;
        fadeTexture = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "RubbleFade", wrapMode = TextureWrapMode.Clamp };
        var px = new Color[N * N];
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float r = new Vector2((x + 0.5f) / N - 0.5f, (y + 0.5f) / N - 0.5f).magnitude * 2f;
                px[y * N + x] = new Color(1f, 1f, 1f, EdgeAlpha(r));
            }
        fadeTexture.SetPixels(px);
        fadeTexture.Apply(false, true);
        return fadeTexture;
    }
}
