using UnityEngine;

// §113 거대 괴물의 세운 마법진(사용자 그림 "혼합된 괴물 마법진"). 사용자 결정(2026-11-26):
// - 세운다(문 같은 틀 없이 마법진만). 3초 동안 눈 → 가시 → 금 → 구체 → 흘러내리는 액체 순서로 그려진다.
// - 흘러내리는 것은 거대 괴물이 걸을 때 떨어뜨리는 시럽(GiantSettingsSO.SyrupColors). 바닥에 닿으면 작은 웅덩이.
// - 괴물은 마법진을 통과해 걸어 나오고(등장·층 이동 도착), 층 이동 출발은 마법진으로 걸어 들어간다.

// 마법진(추상화) — 거대 괴물 쪽은 어떻게 그려지는지 모른다.
public interface ISummonPortal
{
    void Place(Vector3 ground, float yaw);   // ground = 마법진 바로 아래 땅, yaw = 앞(보이는 쪽 — 괴물이 나오는 쪽)
    void Set(float draw, float alpha);        // draw 0~1(그려진 정도), alpha 0~1(사라질 때)
    Vector4 ClipPlane { get; }                // 지나가는 면(앞쪽만 남긴다): dot(p, xyz) + w >= 0
}

// 그리기 단계(다형성). 맡은 구간에서만 움직인다.
public interface IPortalStage
{
    void Apply(MixedSummonPortal portal, float draw);
}

// 공통 뼈대(상속): 구간 → 지역 진행값. 보이는 일은 하위가.
public abstract class PortalStageBase : IPortalStage
{
    public float From { get; }
    public float To { get; }
    protected PortalStageBase(float from, float to) { From = from; To = to; }
    public float Local(float draw) => Mathf.Clamp01(Mathf.InverseLerp(From, To, draw));
    public void Apply(MixedSummonPortal portal, float draw) => Show(portal, Local(draw));
    protected abstract void Show(MixedSummonPortal portal, float local);
}

// 그림 속 순서(MixedPortal_Order.png와 같은 값)
public static class PortalDraw
{
    public const float EyeEnd = 0.15f, SpikeEnd = 0.40f, CrackEnd = 0.65f, OrbEnd = 0.85f;
}

// 눈: 가운데 빛이 켜지고 맥박처럼 밝아졌다 어두워진다
public sealed class PortalEyeStage : PortalStageBase
{
    public PortalEyeStage() : base(0f, PortalDraw.EyeEnd) { }
    protected override void Show(MixedSummonPortal p, float k) => p.SetEye(k);
}

// 가시: 눈에서 바깥으로 뻗고, 다 뻗으면 가로 가시 끝에서 번쩍
public sealed class PortalSpikeStage : PortalStageBase
{
    public PortalSpikeStage() : base(PortalDraw.EyeEnd, PortalDraw.SpikeEnd) { }
    protected override void Show(MixedSummonPortal p, float k) => p.SetSpikeTips(k);
}

// 금: 퍼지는 동안 작은 붉은 불씨
public sealed class PortalCrackStage : PortalStageBase
{
    public PortalCrackStage() : base(PortalDraw.SpikeEnd, PortalDraw.CrackEnd) { }
    protected override void Show(MixedSummonPortal p, float k) => p.SetEmbers(k > 0f && k < 1f ? 1f : 0f);
}

// 구체: 채워지며 둘레에 붉은 연기
public sealed class PortalOrbStage : PortalStageBase
{
    public PortalOrbStage() : base(PortalDraw.CrackEnd, PortalDraw.OrbEnd) { }
    protected override void Show(MixedSummonPortal p, float k) => p.SetSmoke(k);
}

// 시럽: 아래 가장자리에서 늘어졌다가 뚝뚝
public sealed class PortalSyrupStage : PortalStageBase
{
    public PortalSyrupStage() : base(PortalDraw.OrbEnd, 1f) { }
    protected override void Show(MixedSummonPortal p, float k) => p.SetSyrup(k);
}

// 마법진을 지나가는 몸 위치(순수 계산 — 시험). 몸 길이는 MixedMonster ×5 실측(앞 4.76, 뒤 4.83, 폭 6.6, 키 7.9 m).
public static class PortalPassage
{
    public const float DiscRadius = GiantRules.Height * 0.65f;   // 6.6 m(예전 바닥 원과 같은 크기)
    public const float CenterHeight = 4.2f;      // 마법진 가운데 높이 — 위 10.8 m까지 덮고, 땅에서 폭 10.2 m(발까지 원 안)
    public const float BodyFront = 4.9f, BodyBack = 4.9f, Margin = 0.3f;
    public const float Travel = BodyFront + BodyBack + 2f * Margin;   // 다 숨은 자리 → 다 나온 자리

    public static Vector3 Forward(float yaw) => GiantRules.Forward(yaw);

    // 걸어 나오기: end = 다 나온 뒤 몸 자리. 마법진은 그 뒤(몸 뒤쪽 + 여유)에 앞을 보고 선다.
    public static Vector3 ExitPortal(Vector3 end, float yaw) => end - Forward(yaw) * (BodyBack + Margin);
    public static Vector3 Exiting(Vector3 end, float yaw, float k) => end - Forward(yaw) * (Travel * (1f - Mathf.Clamp01(k)));

    // 걸어 들어가기: start = 지금 몸 자리. 마법진은 몸 앞(앞쪽 + 여유)에 몸 쪽을 보고 선다(yaw + 180).
    public static Vector3 EnterPortal(Vector3 start, float yaw) => start + Forward(yaw) * (BodyFront + Margin);
    public static float EnterPortalYaw(float yaw) => yaw + 180f;
    public static Vector3 Entering(Vector3 start, float yaw, float k) => start + Forward(yaw) * (Travel * Mathf.Clamp01(k));

    // 지나가는 속도(Walk 동작 빠르기 맞춤)
    public static float Speed(float seconds) => seconds > 0f ? Travel / seconds : 0f;

    // 면(앞쪽만 남김): 땅 자리·앞 방향 → (법선, w)
    public static Vector4 Plane(Vector3 ground, float yaw)
    {
        Vector3 n = Forward(yaw);
        return new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, ground));
    }

    public static bool Visible(Vector4 plane, Vector3 p) => p.x * plane.x + p.y * plane.y + p.z * plane.z + plane.w >= 0f;
}
