using UnityEngine;

// Request1202 P2 #21 닫힌 상자의 반짝임 — 작은 빛 입자가 상자 위에서 반짝이고, 은은하게 숨 쉬는 빛(BulbGlowFx.Breath). 주인: escape-core.
// 겉모습만(네트워크와 무관): MaterialChest가 상태(Chest.Opened)를 받을 때마다 켜고 끈다 — 늦게 들어온 사람도 같은 상태를 본다. 모두에게 보인다.
// 닫힌 상자 = 열면 무언가 나오는 상자(상자 내용은 여는 순간 정해진다, §90 C8). 아이템이 상자로 돌아가 다시 닫히면 다시 켜진다.
// 프레임 비용(상자 수십 개): 입자는 적게(최대 MaxParticles). 빛은 켜진 상자 전체에서 카메라에 가장 가까운 MaxLights개(LightCutDistance 안)만 —
// CheckInterval마다 한 번 정적 목록에서 고른다(프레임마다 할당 없음). 나머지 상자는 입자만.
public sealed class ChestSparkle : MonoBehaviour
{
    public const int MaxParticles = 6;
    public const float Rate = 3f;
    public const float LightRange = 2.6f;
    public const float LightIntensity = 0.9f;
    public const float LightCutDistance = 22f;
    public const float CheckInterval = 0.5f;
    public const int MaxLights = 4;
    public static readonly Color SparkleColor = new Color(1f, 0.92f, 0.6f);

    private ParticleSystem stars;
    private Light glow;
    private bool on;
    private float phase;

    private static readonly System.Collections.Generic.List<ChestSparkle> live = new System.Collections.Generic.List<ChestSparkle>();
    private static float[] sqrDistances = new float[64];
    private static readonly int[] picked = new int[MaxLights];
    private static float nextPick;

    // 켜짐 조건(순수 계산, 시험): 보이는(판에 쓰는) 상자이고 닫혀 있다.
    public static bool ShouldShow(bool inUse, bool opened) => inUse && !opened;

    // 빛을 켤 거리(순수 계산, 시험).
    public static bool LightNear(float sqrDistance) => sqrDistance <= LightCutDistance * LightCutDistance;

    // 가까운 순으로 최대 max개 고르기(순수 계산, 시험): sqr[0..count) 중 maxSqr 이하인 것의 번호를 result 앞에 넣고 고른 수를 돌려준다. 할당 없음.
    public static int SelectNearest(float[] sqr, int count, int max, float maxSqr, int[] result)
    {
        int n = 0;
        max = System.Math.Min(max, result.Length);
        while (n < max)
        {
            int best = -1;
            for (int i = 0; i < count; i++)
            {
                if (sqr[i] > maxSqr || (best >= 0 && sqr[i] >= sqr[best])) continue;
                bool taken = false;
                for (int k = 0; k < n && !taken; k++) taken = result[k] == i;
                if (!taken) best = i;
            }
            if (best < 0) break;
            result[n++] = best;
        }
        return n;
    }

    public static ChestSparkle Attach(Transform chest, Vector3 localTop)
    {
        var go = new GameObject("Sparkle");
        go.transform.SetParent(chest, false);
        go.transform.localPosition = localTop;
        var s = go.AddComponent<ChestSparkle>();
        s.Build(chest);
        return s;
    }

    private void Build(Transform chest)
    {
        stars = EscapeVisuals.CreateParticles("Stars", transform, new EscapeVisuals.ParticleStyle
        {
            Lifetime = new Vector2(0.6f, 1.1f), Speed = new Vector2(0.05f, 0.2f), Size = new Vector2(0.08f, 0.16f),
            Color = SparkleColor, Gravity = -0.02f, MaxParticles = MaxParticles, Rate = Rate,
            Shape = ParticleSystemShapeType.Sphere, Radius = 0.55f,
            FadeFrom = Color.white, FadeTo = Color.white, AlphaFrom = 1f,
        });
        stars.GetComponent<ParticleSystemRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        glow = new GameObject("Glow").AddComponent<Light>();
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = Vector3.up * 0.3f;
        glow.type = LightType.Point; glow.range = LightRange; glow.intensity = LightIntensity; glow.color = SparkleColor;
        glow.shadows = LightShadows.None;
        glow.enabled = false;
        phase = Mathf.Abs(chest.position.x * 0.37f + chest.position.z * 0.61f) % 6.283f;
        Apply(false);
    }

    public void SetOn(bool value)
    {
        if (on == value) return;
        Apply(value);
    }

    private void Apply(bool value)
    {
        on = value;
        if (stars != null)
        {
            if (value && !stars.isPlaying) stars.Play();
            else if (!value && stars.isPlaying) stars.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if (!value && glow != null) glow.enabled = false;
        Track(value && isActiveAndEnabled);
    }

    private void Track(bool add)
    {
        int at = live.IndexOf(this);
        if (add && at < 0) { live.Add(this); nextPick = 0f; }
        else if (!add && at >= 0) { live.RemoveAt(at); nextPick = 0f; }
    }

    private void OnEnable() => Track(on);

    private void OnDisable()
    {
        if (glow != null) glow.enabled = false;
        Track(false);
    }

    // 켜진 상자 중 카메라에 가장 가까운 MaxLights개만 빛을 켠다(CheckInterval마다 한 번, 처음 Update를 도는 상자가 모두를 대신 고른다).
    private static void PickLights()
    {
        nextPick = Time.time + CheckInterval;
        Camera cam = Camera.main;
        int count = live.Count;
        if (sqrDistances.Length < count) sqrDistances = new float[Mathf.NextPowerOfTwo(count)];
        Vector3 eye = cam != null ? cam.transform.position : Vector3.zero;
        for (int i = 0; i < count; i++) sqrDistances[i] = cam != null ? (live[i].transform.position - eye).sqrMagnitude : float.MaxValue;
        int n = SelectNearest(sqrDistances, count, MaxLights, LightCutDistance * LightCutDistance, picked);
        for (int i = 0; i < count; i++)
        {
            bool lit = false;
            for (int k = 0; k < n && !lit; k++) lit = picked[k] == i;
            if (live[i].glow != null && live[i].glow.enabled != lit) live[i].glow.enabled = lit;
        }
    }

    private void Update()
    {
        if (!on || glow == null) return;
        if (Time.time >= nextPick) PickLights();
        if (glow.enabled) glow.intensity = LightIntensity * BulbGlowFx.Breath(Time.time + phase);
    }
}
