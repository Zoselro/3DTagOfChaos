using UnityEngine;

// HeavenOfBakery 지옥 정도(Request1009Plan.md §99.3·§99.18·§101.4, 순수 계산 — 시험). 0 = 하늘 빵집, 1 = 완전한 지옥.
// 원천(IHellTrigger) 여럿 중 가장 큰 값을 쓴다(캡슐화 — 목록과 고르기는 여기만):
//   쿠키 재료: 넣을 때마다 한 단계(4명: 0 → ½ → 1, 5명: 0 → ⅓ → ⅔ → 1), 마지막 재료 하나 남은 순간 1. 한 단계 12초.
//     그 판에서 가장 많이 넣었던 수(MaxRepairedCount)를 쓰므로 재료가 빠져도 내려가지 않는다.
//   스파이 로켓: 완성되는 순간 바로 1(§101.4 사용자 결정), 4초에 걸쳐. 로켓 칸은 비워지지 않으므로 내려가지 않는다.
public static class HellShift
{
    public const string MapName = "HeavenOfBakery";
    private static readonly IHellTrigger[] Triggers = { new CookieBuildingTrigger(), new RocketCompleteTrigger() };

    public static bool MapHasHell(string mapName) => mapName == MapName;

    public static float Level(int inserted, int required)
    {
        if (required <= 1) return inserted >= required ? 1f : 0f;
        return Mathf.Clamp01((float)inserted / (required - 1));
    }

    // 지금 목표(가장 큰 원천의 정도와 그 원천의 전환 빠르기)
    public static HellTarget Evaluate(IEscapeStateView s)
    {
        if (s == null) return new HellTarget(0f, CookieBuildingTrigger.StepSeconds);
        HellTarget best = Triggers[0].Evaluate(s);
        for (int i = 1; i < Triggers.Length; i++)
        {
            HellTarget t = Triggers[i].Evaluate(s);   // 다형성
            if (t.Level > best.Level) best = t;
        }
        return best;
    }

    public static float Level(IEscapeStateView s) => Evaluate(s).Level;
}

// 지옥 목표: 정도(0~1)와 0 → 1을 가는 데 걸리는 시간(전환 빠르기).
public readonly struct HellTarget
{
    public readonly float Level;
    public readonly float SecondsPerUnit;
    public HellTarget(float level, float secondsPerUnit) { Level = Mathf.Clamp01(level); SecondsPerUnit = Mathf.Max(0.01f, secondsPerUnit); }
}

// 지옥 정도를 정하는 원천(추상화). 새 원천이 생겨도 HellShift.Evaluate는 고치지 않는다.
public interface IHellTrigger
{
    HellTarget Evaluate(IEscapeStateView s);
}

// 쿠키가 건물에 넣은 재료(예전 규칙, §99.18 한 단계 12초).
public sealed class CookieBuildingTrigger : IHellTrigger
{
    public const float StepSeconds = 12f;
    public HellTarget Evaluate(IEscapeStateView s) =>
        new HellTarget(HellShift.Level(s.MaxRepairedCount, s.RequiredBuildings), StepSeconds * Mathf.Max(1, s.RequiredBuildings - 1));
}

// 스파이 로켓 완성 = 바로 완전한 지옥(§101.4).
public sealed class RocketCompleteTrigger : IHellTrigger
{
    public const float RushSeconds = 4f;
    public HellTarget Evaluate(IEscapeStateView s) => new HellTarget(s.RocketComplete ? 1f : 0f, RushSeconds);
}

// 지옥 색(상수). 화면을 보며 정한 값.
public static class HellPalette
{
    public static readonly Color SkyTint = new Color(0.62f, 0.07f, 0.03f);
    public static readonly Color SkyGround = new Color(0.25f, 0.04f, 0.02f);
    public static readonly Color Fog = new Color(0.42f, 0.09f, 0.04f);
    public static readonly Color AmbientSky = new Color(0.75f, 0.22f, 0.12f);
    public static readonly Color AmbientEquator = new Color(0.55f, 0.16f, 0.08f);
    public static readonly Color AmbientGround = new Color(0.35f, 0.08f, 0.04f);
    public static readonly Color Sun = new Color(1f, 0.45f, 0.25f);
    public const float SunIntensity = 1.3f;
    public const float SkyExposure = 0.9f;
    public static readonly Color CloudCharred = new Color(0.45f, 0.18f, 0.14f);
    public static readonly Color LavaGlow = new Color(0.9f, 0.25f, 0.03f);
}
