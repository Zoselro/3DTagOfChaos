using System.Collections.Generic;

// Request1202 P2 #19 무지개 상자 규칙(순수 계산 — 시험). 주인: escape-core.
// - 마녀 시간이 흐르면 상자 EscapeState.RainbowCount(2)개가 서로 다른 후보 자리(RainbowSpawn_nn)에 나타난다. 후보가 하나뿐인 맵이면 하나만.
// - 상자마다 헬리콥터 모자 1개 — 이미 모자를 든 사람은 다른 상자를 열지 못한다(최대 2명 모자 탈출).
// - 크기는 예전의 SizeScale배, 여는 거리도 같은 비율.
public static class RainbowRules
{
    public const float SizeScale = 1.3f;
    public const float BaseInteractionRange = 2.6f;
    public const float InteractionRange = BaseInteractionRange * SizeScale;

    // 후보 candidates곳 중 서로 다른 자리를 min(count, candidates)개 고른다(부분 Fisher-Yates — 모든 자리가 같은 확률).
    public static int[] PickAnchors(int candidates, int count, System.Random rng)
    {
        int n = System.Math.Max(0, System.Math.Min(count, candidates));
        var pool = new List<int>(System.Math.Max(0, candidates));
        for (int i = 0; i < candidates; i++) pool.Add(i);
        var picked = new int[n];
        for (int i = 0; i < n; i++)
        {
            int j = i + rng.Next(pool.Count - i);
            (pool[i], pool[j]) = (pool[j], pool[i]);
            picked[i] = pool[i];
        }
        return picked;
    }

    public static bool ValidBox(IEscapeStateView s, int box) => s != null && box >= 0 && box < s.Rainbows.Count && s.Rainbows[box].Placed;

    // 이 사람이 이미 헬리콥터 모자를 들고 있는지(상자마다 모자 하나 — 한 사람이 둘을 가져가지 않게).
    public static bool HoldsHat(IEscapeStateView s, int actor, string hatId)
    {
        if (s == null || string.IsNullOrEmpty(hatId)) return false;
        foreach (EscapeState.Item it in s.Items)
            if (it.Loc == ItemLocation.Held && it.A == actor && it.Id == hatId) return true;
        return false;
    }
}
