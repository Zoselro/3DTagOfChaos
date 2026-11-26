using System.Collections.Generic;
using UnityEngine;

// §113 마법진 아래 가장자리에서 시럽이 늘어졌다가 뚝뚝 떨어진다(캡슐화). 색은 거대 괴물 시럽(GiantSettingsSO.SyrupColors) 무작위.
// - 방울은 처음 HangFraction 동안 그 자리에서 맺혀 커지고(힘 0), 그 뒤 떨어진다(힘 아래로) — 떨어질 때 길게 늘어난다(Stretch).
// - 땅에 닿으면 사라지고, 가끔 작은 시럽 웅덩이(GiantDeathFx.SyrupDrip — 괴물이 걸을 때와 같은 것).
[RequireComponent(typeof(ParticleSystem))]
public class SyrupDripEmitter : MonoBehaviour
{
    public const float HangFraction = 0.3f;     // 수명 중 맺혀 있는 비율
    public const float Lifetime = 2.4f;
    public const float FallForce = 16f;          // 떨어질 때 힘(m/s²)
    public const float MinInterval = 0.45f, MaxInterval = 1.3f;   // 한 자리에서 다음 방울까지(Rate 1일 때)
    public const float PuddleChance = 0.4f, PuddleCooldown = 0.35f;

    private ParticleSystem ps;
    private Color[] colors;
    private float[] next;
    private float lastPuddle;
    private readonly List<ParticleCollisionEvent> hits = new List<ParticleCollisionEvent>();

    public float Rate { get; set; }   // 0 = 멈춤, 1 = 다
    public int Alive => ps != null ? ps.particleCount : 0;

    public static SyrupDripEmitter Create(Transform portal, Color[] colors)
    {
        var go = new GameObject("SyrupDrips");
        go.transform.SetParent(portal, false);
        go.AddComponent<ParticleSystem>();
        var e = go.AddComponent<SyrupDripEmitter>();
        e.Build(colors);
        return e;
    }

    // 맺혀 있는 동안 힘 0 → 그 뒤 아래로(순수 — 시험)
    public static float ForceAt(float normalizedAge) => normalizedAge < HangFraction ? 0f : -FallForce;

    private void Build(Color[] palette)
    {
        colors = palette != null && palette.Length > 0 ? palette : new[] { new Color(0.45f, 0.22f, 0.08f) };
        ps = GetComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = Lifetime;
        main.startSpeed = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 48;
        var emission = ps.emission; emission.enabled = false;
        var shape = ps.shape; shape.enabled = false;

        var force = ps.forceOverLifetime;
        force.enabled = true;
        force.space = ParticleSystemSimulationSpace.World;
        var curve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(HangFraction - 0.01f, 0f), new Keyframe(HangFraction, -FallForce), new Keyframe(1f, -FallForce));
        for (int i = 0; i < curve.length; i++) { AnimationUtilityLinear(curve, i); }
        force.x = new ParticleSystem.MinMaxCurve(0f);
        force.z = new ParticleSystem.MinMaxCurve(0f);
        force.y = new ParticleSystem.MinMaxCurve(1f, curve);

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(HangFraction, 1f), new Keyframe(1f, 0.85f)));

        var collision = ps.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.lifetimeLoss = 1f;
        collision.bounce = 0f;
        collision.radiusScale = 0.5f;
        collision.quality = ParticleSystemCollisionQuality.Medium;
        collision.collidesWith = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Ignore Raycast");
        collision.sendCollisionMessages = true;

        var r = GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.09f;
        r.lengthScale = 1.6f;
        r.material = EscapeVisuals.SoftParticleMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        next = new float[MixedSummonPortal.DripPoints.Length];
        for (int i = 0; i < next.Length; i++) next[i] = Random.Range(0f, MaxInterval);
        ps.Play();
    }

    private static void AnimationUtilityLinear(AnimationCurve c, int i)
    {
        Keyframe k = c[i];
        k.inTangent = 0f; k.outTangent = 0f;   // 계단(맺힘 → 떨어짐)
        c.MoveKey(i, k);
    }

    private void Update()
    {
        if (Rate <= 0.001f || ps == null) return;
        float dt = Time.deltaTime;
        for (int i = 0; i < next.Length; i++)
        {
            next[i] -= dt * Rate;
            if (next[i] > 0f) continue;
            next[i] = Random.Range(MinInterval, MaxInterval);
            Vector3 p = MixedSummonPortal.DripPoints[i];
            var emit = new ParticleSystem.EmitParams
            {
                position = transform.parent.TransformPoint(MixedSummonPortal.LocalPoint(new Vector2(p.x, p.y)) + Vector3.forward * 0.15f),
                startColor = colors[Random.Range(0, colors.Length)],
                startSize = Mathf.Lerp(0.35f, 0.7f, Mathf.Clamp01(p.z / 0.6f)) * Random.Range(0.85f, 1.15f),
                applyShapeToPosition = false,
            };
            ps.Emit(emit, 1);
        }
    }

    private void OnParticleCollision(GameObject other)
    {
        int n = ps.GetCollisionEvents(other, hits);
        for (int i = 0; i < n; i++)
        {
            if (Time.time - lastPuddle < PuddleCooldown || Random.value > PuddleChance) continue;
            if (Vector3.Dot(hits[i].normal, Vector3.up) < 0.6f) continue;   // 바닥에 닿은 것만
            lastPuddle = Time.time;
            GiantDeathFx.SyrupDrip(hits[i].intersection, colors[Random.Range(0, colors.Length)]);
        }
    }
}
