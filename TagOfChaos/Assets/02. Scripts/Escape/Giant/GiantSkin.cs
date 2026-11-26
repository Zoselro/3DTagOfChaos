using UnityEngine;

// 거대 괴물 몸의 재질 묶음(캡슐화 — GiantPresenter에서 떼어 냄). 세 가지 중 하나를 렌더러에 건다.
// - Opaque: 원래 재질(그림자 있음).
// - Fade: 서서히 사라질 때(마녀 도착) — 알파.
// - Clip: §113 세운 마법진을 지나가는 동안 — 마법진 면 뒤는 그리지 않는다(TagOfChaos/GiantPortalClip, 그림자도 잘림).
public sealed class GiantSkin
{
    public enum Mode { Opaque, Fade, Clip }

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int PlaneId = Shader.PropertyToID("_PortalPlane");

    private readonly Renderer[] renderers;
    private readonly Material[][] opaque, fade, clip;
    private readonly Color[][] baseColors;

    public Mode Current { get; private set; } = Mode.Opaque;

    public GiantSkin(Renderer[] renderers, Material clipTemplate)
    {
        this.renderers = renderers;
        opaque = new Material[renderers.Length][];
        fade = new Material[renderers.Length][];
        clip = new Material[renderers.Length][];
        baseColors = new Color[renderers.Length][];
        Shader clipShader = clipTemplate != null ? clipTemplate.shader : null;
        for (int i = 0; i < renderers.Length; i++)
        {
            opaque[i] = renderers[i].sharedMaterials;
            int n = opaque[i].Length;
            fade[i] = new Material[n];
            clip[i] = new Material[n];
            baseColors[i] = new Color[n];
            for (int k = 0; k < n; k++)
            {
                Material src = opaque[i][k];
                var f = src != null ? new Material(src) : EscapeVisuals.NewMaterial(Color.white, 0f, fade: true);
                EscapeVisuals.ApplyFade(f);
                f.SetInt("_ZWrite", 1); // 반투명한 동안에도 몸 뒤쪽이 앞을 뚫고 보이지 않게
                fade[i][k] = f;
                baseColors[i][k] = f.HasProperty(ColorId) ? f.GetColor(ColorId) : Color.white;
                Material c = src != null ? new Material(src) : new Material(f);
                if (clipShader != null) c.shader = clipShader;   // 같은 이름 값(색·맵)은 그대로 넘어간다
                clip[i][k] = c;
            }
        }
    }

    // 지나가는 중이면 Clip(면 뒤를 자름), 아니면 알파가 1보다 작으면 Fade, 아니면 원래.
    public void Apply(float alpha, bool clipping, Vector4 plane)
    {
        Mode want = clipping ? Mode.Clip : alpha < 0.999f ? Mode.Fade : Mode.Opaque;
        if (want != Current)
        {
            Current = want;
            Material[][] set = want == Mode.Clip ? clip : want == Mode.Fade ? fade : opaque;
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterials = set[i];
                renderers[i].shadowCastingMode = want == Mode.Fade ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }
        if (want == Mode.Clip)
        {
            foreach (Material[] set in clip) foreach (Material m in set) if (m != null) m.SetVector(PlaneId, plane);
        }
        else if (want == Mode.Fade)
        {
            for (int i = 0; i < fade.Length; i++)
                for (int k = 0; k < fade[i].Length; k++)
                {
                    Color c = baseColors[i][k];
                    c.a *= Mathf.Clamp01(alpha);
                    fade[i][k].SetColor(ColorId, c);
                }
        }
    }

    public void Destroy()
    {
        DestroyAll(fade);
        DestroyAll(clip);
    }

    private static void DestroyAll(Material[][] sets)
    {
        if (sets == null) return;
        foreach (Material[] set in sets) foreach (Material m in set) if (m != null) Object.Destroy(m);
    }
}
