using UnityEngine;

// 스턴건 감전(Request1009Plan.md §99.8·§99.18): 몸 둘레 번개(지지직) + 파란 불꽃 + 감전 소리, 쿠키·AI는 쓰러졌다가(0.5 s) 누워(1.5 s) 일어난다(1.0 s) = 3초.
// 술래는 전기만(§99.14 Q6). 쓰러져 누워 있는 동안에도 몸이 부르르 떤다(§104). StunReceiver가 모든 화면에서 부른다 — 동작은 Animator의 덮어쓰기 레이어 "Shock"(ShockLayerSetup)으로 고른다.
public class ShockFx : MonoBehaviour
{
    public const string LayerName = "Shock", EmptyState = "Empty", FallState = "ShockFall", GetUpState = "ShockGetUp";
    public const float GetUpSeconds = 1.0f;
    private const int Bolts = 7;
    private const float BoltRefresh = 0.06f;
    private static readonly Color BoltColor = new Color(0.55f, 0.85f, 1f, 1f);

    private Animator animator;
    private int layer = -1;
    private float until, getUpAt, height = 1.6f, nextBolt;
    private bool knockdown, gotUp;
    private LineRenderer[] bolts;
    // §104 쓰러져 누워 있는 동안에도 부르르(사용자 요청): 애니메이션이 정한 자세 위에 매 프레임 작은 흔들림을 얹는다(LateUpdate).
    // 사람형이면 엉덩이 뼈(애니메이션이 매 프레임 다시 쓰므로 쌓이지 않는다), 아니면 모델 뿌리(처음 자세를 기억해 되돌린다).
    // public const float ShiverDegrees = 5f, ShiverMeters = 0.025f, ShiverHz = 28f; // §110 Z1 요란했다(매 프레임 무작위 위치 + 28 Hz)
    public const float ShiverDegrees = CalmShiver.Degrees, ShiverMeters = CalmShiver.Meters, ShiverHz = CalmShiver.Hz;
    private static readonly IShiverProfile profile = new CalmShiver();
    private float fellAt;
    private Transform shiverBone; private bool boneAnimated; private Vector3 shiverBasePos; private Quaternion shiverBaseRot; private bool shivering;
    private ParticleSystem sparks;
    private Material boltMaterial;

    public bool Active => Time.time < until;

    public static ShockFx On(GameObject target, float height)
    {
        var fx = target.GetComponent<ShockFx>();
        if (fx == null) fx = target.AddComponent<ShockFx>();
        fx.height = height;
        return fx;
    }

    public void Begin(float seconds, bool fall)
    {
        if (seconds <= 0f) return;
        EnsureParts();
        until = Time.time + seconds;
        knockdown = fall && FindLayer();
        getUpAt = until - GetUpSeconds;
        gotUp = false;
        if (knockdown)
        {
            animator.SetLayerWeight(layer, 1f);
            animator.Play(FallState, layer, 0f);
            FindShiverBone();
            fellAt = Time.time;
        }
        foreach (LineRenderer b in bolts) b.enabled = true;
        sparks.Play();
        if (TryGetComponent(out IGameCharacter character)) GameAudio.PlayCharacter(SoundId.StunShock, character);
        else GameAudio.PlayAt(SoundId.StunShock, transform.position);
    }

    private void FindShiverBone()
    {
        if (shiverBone != null || animator == null) return;
        shiverBone = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
        boneAnimated = shiverBone != null;
        if (shiverBone == null) shiverBone = animator.transform;
        shiverBasePos = shiverBone.localPosition;
        shiverBaseRot = shiverBone.localRotation;
    }

    // 감전이 센 동안(쓰러짐 ~ 일어나기 전) 흔든다 — 순수 계산(시험): 시간 t에서 흔들림 각(도)·거리(m)
    public static Vector3 ShiverAngles(float t, int seed) => profile.Angles(t, seed, 1f);

    // §110 Z1 세기: 쓰러진 직후 1 → 일어나기 직전 0.4로 줄어든다(순수 — 시험)
    public static float ShiverStrength(float sinceFall, float span)
    {
        if (span <= 0f) return 1f;
        return Mathf.Lerp(1f, 0.4f, Mathf.Clamp01(sinceFall / span));
    }

    private void LateUpdate()
    {
        bool want = knockdown && Active && !gotUp && shiverBone != null;
        if (want)
        {
            if (!boneAnimated && !shivering) { shiverBasePos = shiverBone.localPosition; shiverBaseRot = shiverBone.localRotation; }
            Quaternion rot = boneAnimated ? shiverBone.localRotation : shiverBaseRot;
            Vector3 pos = boneAnimated ? shiverBone.localPosition : shiverBasePos;
            int seed = GetInstanceID() & 7;
            float k = ShiverStrength(Time.time - fellAt, getUpAt - fellAt);
            shiverBone.localRotation = rot * Quaternion.Euler(profile.Angles(Time.time, seed, k));
            shiverBone.localPosition = pos + profile.Offset(Time.time, seed, k);   // §110 Z1 무작위 대신 부드러운 사인(프레임마다 튀지 않음)
            shivering = true;
        }
        else if (shivering)
        {
            if (!boneAnimated) { shiverBone.localPosition = shiverBasePos; shiverBone.localRotation = shiverBaseRot; }
            shivering = false;
        }
    }

    private bool FindLayer()
    {
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null) return false;
        layer = animator.GetLayerIndex(LayerName);
        return layer >= 0;
    }

    private void Update()
    {
        if (bolts == null) return;
        bool on = Active;
        if (knockdown && on && !gotUp && Time.time >= getUpAt) { gotUp = true; animator.Play(GetUpState, layer, 0f); }
        if (!on)
        {
            if (knockdown) { animator.Play(EmptyState, layer, 0f); animator.SetLayerWeight(layer, 0f); knockdown = false; }
            foreach (LineRenderer b in bolts) if (b.enabled) b.enabled = false;
            if (sparks.isPlaying) sparks.Stop();
            return;
        }
        // 감전은 처음 2초 동안 세게, 일어나는 동안 잦아든다
        bool strong = Time.time < getUpAt;
        if (Time.time >= nextBolt) { nextBolt = Time.time + BoltRefresh; RedrawBolts(strong ? 1f : 0.4f); }
    }

    private void RedrawBolts(float strength)
    {
        Bounds b = BodyBounds();
        for (int i = 0; i < bolts.Length; i++)
        {
            LineRenderer lr = bolts[i];
            bool show = Random.value < 0.55f + 0.4f * strength;
            lr.enabled = show;
            if (!show) continue;
            Vector3 a = RandomOn(b), c = RandomOn(b);
            int n = lr.positionCount;
            for (int k = 0; k < n; k++)
            {
                float t = k / (float)(n - 1);
                Vector3 p = Vector3.Lerp(a, c, t) + (k == 0 || k == n - 1 ? Vector3.zero : Random.insideUnitSphere * 0.18f);
                lr.SetPosition(k, p);
            }
            lr.widthMultiplier = 0.035f * (0.6f + Random.value) * (0.5f + 0.5f * strength);
        }
    }

    private Bounds BodyBounds()
    {
        Bounds b = new Bounds(transform.position + Vector3.up * height * 0.5f, new Vector3(0.8f, height, 0.8f));
        foreach (Renderer r in GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.enabled) { b = r.bounds; break; }
        return b;
    }

    private static Vector3 RandomOn(Bounds b) =>
        b.center + Vector3.Scale(b.extents, new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(-0.9f, 0.9f), Random.Range(-0.9f, 0.9f)));

    private void EnsureParts()
    {
        if (bolts != null) return;
        boltMaterial = new Material(Shader.Find("Sprites/Default"));
        bolts = new LineRenderer[Bolts];
        for (int i = 0; i < Bolts; i++)
        {
            var lr = new GameObject("ShockBolt").AddComponent<LineRenderer>();
            lr.transform.SetParent(transform, false);
            lr.useWorldSpace = true;
            lr.positionCount = 6;
            lr.sharedMaterial = boltMaterial;
            lr.startColor = Color.white; lr.endColor = BoltColor;
            lr.numCapVertices = 2;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.enabled = false;
            bolts[i] = lr;
        }
        sparks = EscapeVisuals.CreateParticles("ShockSparks", transform, new EscapeVisuals.ParticleStyle
        {
            Lifetime = new Vector2(0.15f, 0.35f), Speed = new Vector2(1.5f, 4f), Size = new Vector2(0.04f, 0.09f),
            Color = BoltColor, MaxParticles = 80, Rate = 45f, Manual = true,
            Shape = ParticleSystemShapeType.Box, BoxScale = new Vector3(0.7f, height, 0.7f),
            FadeFrom = Color.white, FadeTo = BoltColor, AlphaFrom = 1f,
        });
        sparks.transform.localPosition = Vector3.up * height * 0.5f;
    }

    private void OnDestroy()
    {
        if (boltMaterial != null) Destroy(boltMaterial);
    }
}

// §110 Z1 감전 떨림의 세기·빠르기(추상화) — ShockFx는 이 값만 쓴다.
public interface IShiverProfile
{
    Vector3 Angles(float t, int seed, float strength);
    Vector3 Offset(float t, int seed, float strength);
}

// 기본: 작고 부드러운 떨림(사용자: 스턴건에 맞은 사람이 요란하게 흔들렸다). 2°·12 Hz, 위치는 0.8 cm 사인.
public sealed class CalmShiver : IShiverProfile
{
    public const float Degrees = 2f, Hz = 12f, Meters = 0.008f;
    public Vector3 Angles(float t, int seed, float k) =>
        new Vector3(Mathf.Sin(t * Hz * 6.283f + seed), Mathf.Sin(t * Hz * 1.37f * 6.283f + seed * 2.1f), Mathf.Sin(t * Hz * 0.83f * 6.283f + seed * 3.7f)) * Degrees * k;
    public Vector3 Offset(float t, int seed, float k) =>
        new Vector3(Mathf.Sin(t * Hz * 0.9f * 6.283f + seed * 1.3f), 0f, Mathf.Sin(t * Hz * 1.1f * 6.283f + seed * 0.7f)) * Meters * k;
}
