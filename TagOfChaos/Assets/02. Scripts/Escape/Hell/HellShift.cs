using UnityEngine;

// HeavenOfBakery 지옥 정도(Request1009Plan.md §99.3·§99.18, 순수 계산 — 시험). 0 = 하늘 빵집, 1 = 완전한 지옥.
// 재료를 넣을 때마다 한 단계씩(4명: 0 → ½ → 1, 5명: 0 → ⅓ → ⅔ → 1), 마지막 재료 하나 남은 순간 1.
// 그 판에서 가장 많이 넣었던 수(MaxRepairedCount)를 쓰므로 재료가 빠져도 내려가지 않는다.
public static class HellShift
{
    public const string MapName = "HeavenOfBakery";

    public static bool MapHasHell(string mapName) => mapName == MapName;

    public static float Level(int inserted, int required)
    {
        if (required <= 1) return inserted >= required ? 1f : 0f;
        return Mathf.Clamp01((float)inserted / (required - 1));
    }

    public static float Level(EscapeState s) => s == null ? 0f : Level(s.MaxRepairedCount, s.RequiredBuildings);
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
