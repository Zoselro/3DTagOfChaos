using UnityEngine;

// 판마다 바뀌는 맵 배치(Request1009Plan.md §89 L1). 방장이 시작 버튼 때 한 번 뽑아 방 속성 NetKeys.MapLayout에 넣는다 —
// 씬보다 먼저 모두에게 도착하고 늦게 들어온 사람도 같은 값을 읽는다. 배치가 없는 맵은 값을 쓰지 않는다.
public static class MapLayout
{
    // 슬롯(SW, N, SE, S)마다 들어갈 서브 맵 묶음(0 아몬드, 1 초콜릿, 2 밀가루, 3 버터) — 4! = 24가지(§100.14 버터 섬). 0번 = 기본 배치.
    // public static readonly int[][] Permutations = { { 0, 1, 2 }, { 0, 2, 1 }, { 1, 0, 2 }, { 1, 2, 0 }, { 2, 0, 1 }, { 2, 1, 0 } };   // 예전 세 섬
    public const int SubMapCount = 4;
    public static readonly int[][] Permutations = AllOrders(SubMapCount);

    // 사전 순 모든 순서(0번 = 0,1,2,…)
    public static int[][] AllOrders(int n)
    {
        var list = new System.Collections.Generic.List<int[]>();
        void Walk(int[] cur, bool[] used, int depth)
        {
            if (depth == n) { list.Add((int[])cur.Clone()); return; }
            for (int i = 0; i < n; i++)
            {
                if (used[i]) continue;
                used[i] = true; cur[depth] = i; Walk(cur, used, depth + 1); used[i] = false;
            }
        }
        Walk(new int[n], new bool[n], 0);
        return list.ToArray();
    }

    // public const int LotCount = 4; // 과일 밭 자리: 재료 건물 1 + 일반 건물 3
    public const int LotCount = 1; // §89.24 1층 과일 밭 자리는 재료 건물 하나만(일반 건물 3채는 두지 않음)

    public struct Layout
    {
        public int SubMapOrder;   // Permutations 번호
        public int MaterialLot;   // 재료 건물이 들어갈 과일 밭 자리
    }

    public static int[] Roll(System.Random rng) => new[] { rng.Next(Permutations.Length), rng.Next(LotCount) };

    public static Layout Decode(int[] v) => v != null && v.Length >= 2
        ? new Layout { SubMapOrder = Mathf.Clamp(v[0], 0, Permutations.Length - 1), MaterialLot = Mathf.Clamp(v[1], 0, LotCount - 1) }
        : default;

    // 방 밖(에디터 테스트 모드)·오프라인 방에서만 쓴다: 값이 없으면 이 기계에서 뽑는다.
    public static Layout FromRoom() =>
        TryFromRoom(out Layout l) ? l : Decode(Roll(new System.Random()));

    // §108 L1: 방장은 자기가 방금 쓴 값을 먼저(서버 응답 전에도), 그 밖에는 방 캐시. 없으면 false — 온라인에서는 올 때까지 기다린다(MapLayoutRandomizer).
    public static bool TryFromRoom(out Layout layout)
    {
        layout = default;
        if (!RoundStartValues.TryGetIntArray(NetKeys.MapLayout, out int[] v) || v.Length < 2) return false;
        layout = Decode(v);
        return true;
    }
}
