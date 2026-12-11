using System.Collections.Generic;
using UnityEngine;

// 맵 분위기 한 겹(Request1009Plan.md §99.3 — 추상화). 지옥 정도(0~1)를 받아 자기 것만 바꾼다.
// 원래 값 기억·되돌리기는 각 층이 숨긴다(캡슐화). HellShiftPresenter는 목록을 돌며 Apply만 부른다(다형성).
public interface IMoodLayer
{
    void Capture();
    void Apply(float level);
    void Restore();
}

// 공통 틀(상속): 부드러운 섞기 함수만 공통.
public abstract class MoodLayer : IMoodLayer
{
    public abstract void Capture();
    public abstract void Apply(float level);
    public abstract void Restore();
    protected static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
    protected static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, Ease(t));
}

// 하늘(스카이박스 복사본)·안개·주변광·태양 → 점점 빨갛게.
// TagOfChaos/Sky(_Hell 있음): 소용돌이(_Hell)만 움직인다. _Exposure는 맵별 노출, _Brightness는 밝기 설정이라 건드리지 않는다.
// 예전 Procedural(_SkyTint·_GroundColor·_Exposure): 색과 노출을 섞는다.
public sealed class SkyMoodLayer : MoodLayer
{
    public const string HellProperty = "_Hell";
    private Material original, copy;
    private Color tint0, ground0, fog0, ambSky0, ambEq0, ambGround0, sun0;
    private float exposure0, hell0, sunI0;
    private bool hasHell;
    private Light sun;

    public Material Copy => copy;

    public override void Capture()
    {
        original = RenderSettings.skybox;
        if (original != null) { copy = new Material(original) { name = original.name + "_Hell" }; RenderSettings.skybox = copy; }
        hasHell = copy != null && copy.HasProperty(HellProperty);
        if (hasHell) hell0 = copy.GetFloat(HellProperty);
        if (copy != null && copy.HasProperty("_SkyTint")) tint0 = copy.GetColor("_SkyTint");
        if (copy != null && copy.HasProperty("_GroundColor")) ground0 = copy.GetColor("_GroundColor");
        if (copy != null && copy.HasProperty("_Exposure")) exposure0 = copy.GetFloat("_Exposure");
        fog0 = RenderSettings.fogColor;
        ambSky0 = RenderSettings.ambientSkyColor; ambEq0 = RenderSettings.ambientEquatorColor; ambGround0 = RenderSettings.ambientGroundColor;
        sun = RenderSettings.sun;
        if (sun != null) { sun0 = sun.color; sunI0 = sun.intensity; }
    }

    public override void Apply(float k)
    {
        if (copy != null)
        {
            if (hasHell) copy.SetFloat(HellProperty, Mathf.Lerp(hell0, 1f, Ease(k)));
            else
            {
                if (copy.HasProperty("_SkyTint")) copy.SetColor("_SkyTint", Mix(tint0, HellPalette.SkyTint, k));
                if (copy.HasProperty("_GroundColor")) copy.SetColor("_GroundColor", Mix(ground0, HellPalette.SkyGround, k));
                if (copy.HasProperty("_Exposure")) copy.SetFloat("_Exposure", Mathf.Lerp(exposure0, HellPalette.SkyExposure, Ease(k)));
            }
        }
        RenderSettings.fogColor = Mix(fog0, HellPalette.Fog, k);
        RenderSettings.ambientSkyColor = Mix(ambSky0, HellPalette.AmbientSky, k);
        RenderSettings.ambientEquatorColor = Mix(ambEq0, HellPalette.AmbientEquator, k);
        RenderSettings.ambientGroundColor = Mix(ambGround0, HellPalette.AmbientGround, k);
        if (sun != null) { sun.color = Mix(sun0, HellPalette.Sun, k); sun.intensity = Mathf.Lerp(sunI0, HellPalette.SunIntensity, Ease(k)); }
    }

    public override void Restore()
    {
        if (copy != null && hasHell) copy.SetFloat(HellProperty, hell0);
        if (original != null) RenderSettings.skybox = original;
        if (copy != null)
        {
            if (Application.isPlaying) Object.Destroy(copy);
            else Object.DestroyImmediate(copy);
            copy = null;
        }
        RenderSettings.fogColor = fog0;
        RenderSettings.ambientSkyColor = ambSky0; RenderSettings.ambientEquatorColor = ambEq0; RenderSettings.ambientGroundColor = ambGround0;
        if (sun != null) { sun.color = sun0; sun.intensity = sunI0; }
    }
}

// 구름 → 불구덩이: 구름 재질(M_HQ_CloudPink, 렌더러 140여 개가 공유)을 복사본 하나로 바꿔 끼우고, 위를 보는 면에
// 용암 껍질 겉면(셰이더의 두 번째 겉면 칸 _MossTex)을 섞고, 그을린 색 + 용암 빛을 낸다. 원본 에셋은 건드리지 않는다.
public sealed class CloudMoodLayer : MoodLayer
{
    public const string CloudMaterial = "M_HQ_CloudPink";
    private readonly List<Renderer> renderers = new List<Renderer>();
    private Material original, copy;
    private Color color0;

    public int RendererCount => renderers.Count;

    public override void Capture()
    {
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            Material m = r.sharedMaterial;
            if (m == null || m.name != CloudMaterial) continue;
            if (original == null) original = m;
            renderers.Add(r);
        }
        if (original == null) return;
        copy = new Material(original) { name = CloudMaterial + "_Hell" };
        var lava = Resources.Load<Texture2D>("Escape/Hell/HOB_LavaCrust_Albedo");
        var lavaN = Resources.Load<Texture2D>("Escape/Hell/HOB_LavaCrust_Normal");
        if (lava != null) copy.SetTexture("_MossTex", lava);
        if (lavaN != null) copy.SetTexture("_MossBump", lavaN);
        copy.SetFloat("_MossTile", 6f);
        copy.SetFloat("_MossEdge", 6f);
        copy.SetFloat("_MossAmount", 0f);
        color0 = copy.GetColor("_Color");
        copy.EnableKeyword("_EMISSION");
        foreach (Renderer r in renderers) r.sharedMaterial = copy;   // 하나를 모두가 공유(배칭 유지)
    }

    public override void Apply(float k)
    {
        if (copy == null) return;
        float e = Ease(k);
        copy.SetFloat("_MossAmount", Mathf.Lerp(0f, 0.95f, e));
        copy.SetColor("_Color", Mix(color0, HellPalette.CloudCharred, k));
        copy.SetColor("_EmissionColor", HellPalette.LavaGlow * (e * e * 1.4f));
    }

    public override void Restore()
    {
        foreach (Renderer r in renderers) if (r != null) r.sharedMaterial = original;
        if (copy != null) Object.Destroy(copy);
    }
}

// 구름 위 불길·불씨: 고르게 고른 구름 위에 불길을 미리 만들어 두고(꺼짐), 지옥 정도만큼 켠다.
public sealed class FireVfxMoodLayer : MoodLayer
{
    private const int MaxFires = 28;
    private readonly Transform parent;
    private readonly List<ParticleSystem> flames = new List<ParticleSystem>();
    private readonly List<ParticleSystem> embers = new List<ParticleSystem>();

    public FireVfxMoodLayer(Transform parent) { this.parent = parent; }

    public override void Capture()
    {
        var clouds = new List<Renderer>();
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            if (r.sharedMaterial != null && r.sharedMaterial.name.StartsWith(CloudMoodLayer.CloudMaterial) && r.bounds.size.x < 200f) clouds.Add(r);
        clouds.Sort((a, b) => a.bounds.center.x.CompareTo(b.bounds.center.x));
        int step = Mathf.Max(1, clouds.Count / MaxFires);
        for (int i = 0; i < clouds.Count && flames.Count < MaxFires; i += step)
        {
            Bounds b = clouds[i].bounds;
            float w = Mathf.Clamp(Mathf.Min(b.size.x, b.size.z) * 0.3f, 2f, 10f);
            var root = new GameObject("HellFire").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(b.center.x, b.max.y - 0.3f, b.center.z);
            ParticleSystem flame = EscapeVisuals.CreateParticles("Flame", root, new EscapeVisuals.ParticleStyle
            {
                Lifetime = new Vector2(0.6f, 1.2f), Speed = new Vector2(2f, 5f), Size = new Vector2(w * 0.35f, w * 0.7f),
                Color = new Color(1f, 0.45f, 0.08f, 0.85f), MaxParticles = 60, Rate = 0f,
                Shape = ParticleSystemShapeType.Circle, Radius = w * 0.5f, ShapeRotation = new Vector3(-90f, 0f, 0f),
                GrowTo = 0.2f, FadeFrom = new Color(1f, 0.8f, 0.3f), FadeTo = new Color(0.6f, 0.08f, 0.02f), AlphaFrom = 0.9f, Gravity = -0.2f,
            });
            ParticleSystem ember = EscapeVisuals.CreateParticles("Embers", root, new EscapeVisuals.ParticleStyle
            {
                Lifetime = new Vector2(1.5f, 3f), Speed = new Vector2(3f, 7f), Size = new Vector2(0.15f, 0.35f),
                Color = new Color(1f, 0.6f, 0.15f, 1f), MaxParticles = 40, Rate = 0f,
                Shape = ParticleSystemShapeType.Circle, Radius = w * 0.6f, ShapeRotation = new Vector3(-90f, 0f, 0f),
                FadeFrom = new Color(1f, 0.85f, 0.4f), FadeTo = new Color(1f, 0.2f, 0.05f), AlphaFrom = 1f, Gravity = -0.05f,
            });
            flames.Add(flame);
            embers.Add(ember);
        }
    }

    public override void Apply(float k)
    {
        float e = Ease(k);
        for (int i = 0; i < flames.Count; i++)
        {
            // 정도가 오를수록 더 많은 구름이 차례로 불붙는다
            float local = Mathf.Clamp01(e * flames.Count - i * 0.6f);
            var fe = flames[i].emission; fe.rateOverTime = 18f * local;
            var ee = embers[i].emission; ee.rateOverTime = 6f * local;
        }
    }

    public override void Restore()
    {
        foreach (ParticleSystem p in flames) if (p != null) Object.Destroy(p.transform.parent.gameObject);
        flames.Clear(); embers.Clear();
    }
}
