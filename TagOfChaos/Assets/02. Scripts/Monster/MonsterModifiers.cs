// using Photon.Pun; // §115 S7
using UnityEngine;
using TagOfChaos.Networking;

// 술래 능력치를 바꾸는 것 하나(Request1009Plan.md §99.5 — 추상화). 바주카 조준·껌·마지막 재료가 같은 틀을 따른다.
public interface IMonsterModifier
{
    float SpeedFactor(MonsterController m, IEscapeStateView s, double now);
    float CooldownFactor(IEscapeStateView s);
}

// 바주카 조준 중 느리게(§90 B3).
public sealed class AimSlowModifier : IMonsterModifier
{
    public float SpeedFactor(MonsterController m, IEscapeStateView s, double now) => m != null ? m.AimSpeedScale : 1f;
    public float CooldownFactor(IEscapeStateView s) => 1f;
}

// 껌에 맞아 느리게(§90 G6, 방장 상태 Slows).
public sealed class GumSlowModifier : IMonsterModifier
{
    public float SpeedFactor(MonsterController m, IEscapeStateView s, double now) =>
        s != null && m != null && m.View != null && m.View.Owner != null ? MonsterEffectRules.SlowFactor(s, m.View.Owner.ActorNumber, now) : 1f;   // Request1202 P1 #18 껌·AI 잡기 느려짐(겹쳐도 곱하지 않음)
    public float CooldownFactor(IEscapeStateView s) => 1f;
}

// 마지막 재료 하나 남음 → 이동 +15%, 스킬 쿨타임 −30%(§99.5, 한 번 켜지면 그 판 끝까지).
public sealed class LastIngredientRage : IMonsterModifier
{
    public const float Speed = 1.15f;
    public const float Cooldown = 0.7f;
    public float SpeedFactor(MonsterController m, IEscapeStateView s, double now) => BuildingRules.RageActive(s) ? Speed : 1f;
    public float CooldownFactor(IEscapeStateView s) => BuildingRules.RageActive(s) ? Cooldown : 1f;
}

// 다형성: 목록을 돌며 곱한다 — 새 효과는 클래스 하나만 더하면 된다. 본인 화면과 방장이 같은 방장 상태로 계산한다.
public static class MonsterModifiers
{
    private static readonly IMonsterModifier[] All = { new AimSlowModifier(), new GumSlowModifier(), new LastIngredientRage() };

    private static IEscapeStateView CurrentState => EscapeSessions.Current.State;

    public static float Speed(MonsterController m) => Speed(m, CurrentState, Net.Clock.Time);
    public static float Speed(MonsterController m, IEscapeStateView s, double now)
    {
        float f = 1f;
        foreach (IMonsterModifier x in All) f *= x.SpeedFactor(m, s, now);
        return f;
    }

    public static float Cooldown(float baseSeconds) => Cooldown(baseSeconds, CurrentState);
    public static float Cooldown(float baseSeconds, IEscapeStateView s)
    {
        float f = 1f;
        foreach (IMonsterModifier x in All) f *= x.CooldownFactor(s);
        return baseSeconds * f;
    }
}
