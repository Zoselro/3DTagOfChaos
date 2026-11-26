using UnityEngine;

// §113 세운 마법진 하나(캡슐화). 그림 판(셰이더 TagOfChaos/MixedPortal — 순서 맵으로 그려짐) + 눈 빛·가시 끝 번쩍임·금 불씨·구체 연기·시럽 방울.
// 밖에서는 Place와 Set(draw, alpha)만 부른다. 진행값은 부르는 쪽이 공통 시계로 넣으므로 모든 화면이 같다.
public class MixedSummonPortal : MonoBehaviour, ISummonPortal
{
    // 그림(1254 px) 속 자리: 구체 가운데 (627, 523), 반지름 365 px, 눈 (624, 499), 가로 가시 끝 x 33·1216
    private const float ImagePixels = 1254f, DiscPixels = 365f, DiscCenterAbove = 627f - 523f;
    private static readonly Vector2 EyeOffset = new Vector2(0f, 24f / DiscPixels);   // 구체 반지름 단위(오른쪽 +, 위 +)
    private static readonly Vector2[] SpikeTips = { new Vector2(-1.63f, 0f), new Vector2(1.61f, 0f) };

    // 흘러내림이 그려져 있던 자리(그림에서 뽑음, 반지름 단위) — 여기서 시럽이 늘어져 떨어진다. z = 그림 속 흐른 길이(방울 크기에)
    public static readonly Vector3[] DripPoints =
    {
        new Vector3(-1.170f, -0.148f, 0.06f), new Vector3(-0.901f, -0.633f, 0.27f), new Vector3(-0.849f, -0.260f, 0.26f),
        new Vector3(-0.685f, -0.515f, 0.41f), new Vector3(-0.595f, -1.003f, 0.12f), new Vector3(-0.545f, -0.079f, 0.08f),
        new Vector3(-0.490f, -0.093f, 0.14f), new Vector3(-0.438f, -0.967f, 0.61f), new Vector3(-0.367f, -0.205f, 0.08f),
        new Vector3(-0.110f, -1.129f, 0.09f), new Vector3(0.101f, -1.099f, 0.23f), new Vector3(0.175f, -1.055f, 0.58f),
        new Vector3(0.384f, -0.356f, 0.11f), new Vector3(0.490f, -0.942f, 0.39f), new Vector3(0.619f, -0.208f, 0.11f),
        new Vector3(0.715f, -0.523f, 0.40f), new Vector3(0.860f, -0.863f, 0.42f), new Vector3(1.008f, -0.405f, 0.12f),
        new Vector3(1.173f, -0.263f, 0.06f),
    };

    private static readonly IPortalStage[] Stages = { new PortalEyeStage(), new PortalSpikeStage(), new PortalCrackStage(), new PortalOrbStage(), new PortalSyrupStage() };
    private static readonly int DrawId = Shader.PropertyToID("_Draw"), AlphaId = Shader.PropertyToID("_Alpha");

    private Renderer quad;
    private Material material;
    private ParticleSystem eye, tips, embers, smoke;
    private SyrupDripEmitter syrup;
    private float alpha;
    private bool tipsFlashed;
    private Vector3 ground;
    private float yaw;

    public float Draw { get; private set; }
    public float Alpha => alpha;
    public SyrupDripEmitter Syrup => syrup;
    public Vector4 ClipPlane => PortalPassage.Plane(ground, yaw);
    public static float Radius => PortalPassage.DiscRadius;

    public static MixedSummonPortal Create(Transform parent, Material template, Color[] syrupColors)
    {
        var go = new GameObject("MixedSummonPortal");
        go.transform.SetParent(parent, false);
        var p = go.AddComponent<MixedSummonPortal>();
        p.Build(template, syrupColors);
        return p;
    }

    // 구체 반지름 단위 (오른쪽, 위) → 이 마법진 기준 자리. 앞(+Z)에서 보면 그림과 같은 방향(오른쪽 = -X).
    public static Vector3 LocalPoint(Vector2 unit) =>
        new Vector3(-unit.x * Radius, PortalPassage.CenterHeight + unit.y * Radius, 0f);

    private void Build(Material template, Color[] syrupColors)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());
        q.name = "Picture";
        q.transform.SetParent(transform, false);
        float metersPerPixel = Radius / DiscPixels;
        q.transform.localPosition = new Vector3(0f, PortalPassage.CenterHeight - DiscCenterAbove * metersPerPixel, 0f);
        q.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // Quad 앞면은 -Z — 돌려서 그림 오른쪽이 앞에서 본 오른쪽
        q.transform.localScale = Vector3.one * (ImagePixels * metersPerPixel);
        quad = q.GetComponent<Renderer>();
        material = template != null ? new Material(template) : null;
        quad.sharedMaterial = material;
        quad.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        quad.receiveShadows = false;

        Color red = new Color(1f, 0.18f, 0.12f);
        eye = Particles("Eye", new EscapeVisuals.ParticleStyle
        {
            Lifetime = new Vector2(0.35f, 0.6f), Speed = new Vector2(0f, 0.3f), Size = new Vector2(1.2f, 2.2f), Color = red,
            MaxParticles = 40, Rate = 0f, Shape = ParticleSystemShapeType.Sphere, Radius = 0.25f,
            FadeFrom = new Color(1f, 0.85f, 0.8f), FadeTo = red, AlphaFrom = 0.9f, GrowTo = 1.3f,
        }, LocalPoint(EyeOffset));
        tips = Particles("SpikeTips", new EscapeVisuals.ParticleStyle
        {
            Lifetime = new Vector2(0.25f, 0.5f), Speed = new Vector2(0.5f, 2.5f), Size = new Vector2(0.8f, 1.8f), Color = red,
            MaxParticles = 60, EmissionOff = true, Shape = ParticleSystemShapeType.Sphere, Radius = 0.3f,
            FadeFrom = new Color(1f, 0.9f, 0.6f), FadeTo = red, AlphaFrom = 1f, GrowTo = 1.6f,
        }, Vector3.zero);
        embers = Particles("Embers", new EscapeVisuals.ParticleStyle
        {
            Lifetime = new Vector2(0.6f, 1.2f), Speed = new Vector2(0.2f, 1.2f), Size = new Vector2(0.08f, 0.2f), Color = red,
            MaxParticles = 120, Rate = 0f, Shape = ParticleSystemShapeType.Circle, Radius = Radius * 0.95f,
            FadeFrom = new Color(1f, 0.6f, 0.3f), FadeTo = red, AlphaFrom = 1f,
        }, LocalPoint(Vector2.zero));
        smoke = Particles("Smoke", new EscapeVisuals.ParticleStyle
        {
            Lifetime = new Vector2(1.2f, 2f), Speed = new Vector2(0.3f, 1f), Size = new Vector2(2.5f, 4.5f), Color = new Color(0.45f, 0.03f, 0.03f),
            MaxParticles = 60, Rate = 0f, Shape = ParticleSystemShapeType.Circle, Radius = Radius * 1.05f,
            FadeFrom = new Color(0.7f, 0.08f, 0.06f), FadeTo = new Color(0.25f, 0.02f, 0.02f), AlphaFrom = 0.35f, GrowTo = 1.5f,
        }, LocalPoint(Vector2.zero));
        var shapeE = embers.shape; shapeE.radiusThickness = 1f; shapeE.rotation = Vector3.zero;   // 마법진 면(XY)에 맞춤
        var shapeS = smoke.shape; shapeS.radiusThickness = 0.15f; shapeS.rotation = Vector3.zero;

        syrup = SyrupDripEmitter.Create(transform, syrupColors);
        Set(0f, 0f);
    }

    private ParticleSystem Particles(string name, EscapeVisuals.ParticleStyle style, Vector3 local)
    {
        ParticleSystem ps = EscapeVisuals.CreateParticles(name, transform, style);
        ps.transform.localPosition = local;
        ps.transform.localRotation = Quaternion.identity;
        return ps;
    }

    public void Place(Vector3 groundPoint, float facingYaw)
    {
        ground = groundPoint;
        yaw = facingYaw;
        transform.SetPositionAndRotation(groundPoint, Quaternion.Euler(0f, facingYaw, 0f));
    }

    public void Set(float draw, float a)
    {
        Draw = Mathf.Clamp01(draw);
        alpha = Mathf.Clamp01(a);
        bool shown = alpha > 0.001f && Draw > 0f;
        if (quad.enabled != shown) quad.enabled = shown;
        if (material != null)
        {
            material.SetFloat(DrawId, Draw);
            material.SetFloat(AlphaId, alpha);
        }
        if (!shown) tipsFlashed = false;
        foreach (IPortalStage s in Stages) s.Apply(this, shown ? Draw : 0f);
    }

    // ---- 단계가 부르는 것(밖에서는 쓰지 않음) ----

    public void SetEye(float k)
    {
        var e = eye.emission;
        float pulse = 0.65f + 0.35f * Mathf.Sin(Time.time * 7f);
        e.rateOverTime = k > 0f ? 26f * pulse * alpha : 0f;
    }

    public void SetSpikeTips(float k)
    {
        if (k >= 1f && !tipsFlashed && alpha > 0.5f)
        {
            tipsFlashed = true;
            foreach (Vector2 tip in SpikeTips)
            {
                tips.transform.localPosition = LocalPoint(tip);
                tips.Emit(14);
            }
        }
    }

    public void SetEmbers(float on)
    {
        var e = embers.emission;
        e.rateOverTime = 45f * on * alpha;
    }

    public void SetSmoke(float k)
    {
        var e = smoke.emission;
        e.rateOverTime = k > 0f ? 10f * alpha : 0f;
    }

    public void SetSyrup(float k) => syrup.Rate = k * alpha;

    private void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}
