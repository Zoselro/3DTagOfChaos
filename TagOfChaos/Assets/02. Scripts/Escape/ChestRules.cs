using System.Collections.Generic;

// §90 C8 상자 아이템 규칙(순수 계산 — 시험). §103.2부터 필요한 재료는 열 때 고르지 않고 미리 배정한다(Escape/Loot/ChestLoot.cs) — NormalPick·SpyPick은 예전 규칙(시험 보존용)으로만 남는다. 상자는 판 시작 때 비어 있고, 여는 순간 지금 게임 상태를 보고 내용을 정한다.
// 일반 상자: 수리 안 된 건물의 재료 중 쿠키가 닿는 곳(상자 위·바닥·쿠키 손)에 2개 미만인 것 → 가장 모자란 것, 없으면 쿠키 아이템.
// 스파이 상자(하나에 하나): 그 스파이의 첫 상자 = 해체 도구, 그 뒤 로켓 부품 2 : 수리키트 1, 둘 다 필요 없으면 스파이 무작위 도구.
// 리셋: 상자가 모두 열렸을 때마다 + 사냥 시작 8분에 한 번 — 모든 상자가 닫히고 비며, 그 뒤에는 수리 끝난 재료도 다시 나온다.
public static class ChestRules
{
    public const int NeedThreshold = 2;        // 쿠키가 닿는 곳에 이보다 적으면 "필요한 재료"(사용자 결정)
    public const float ResetSeconds = 480f;    // 사냥 시작(준비 끝) 8분 뒤 한 번
    public const int NormalChestsPerCookie = 8;
    public const int SpyChestsPerSpy = 8;      // §90.13 Q8 스파이 × 5 → × 8(하나에 하나씩)

    public const string RegionPrefix = "SubMap_";   // §103.4 빵집 섬(서브 맵) — 상자 구역

    // 빈 칸(씬에서 지워진 상자)을 뺀 자리 목록 — 순서 그대로(모든 화면이 같은 번호)
    public static UnityEngine.Transform[] Compact(UnityEngine.Transform[] anchors) => anchors == null ? new UnityEngine.Transform[0] : System.Array.FindAll(anchors, a => a != null);

    // 상자 자리 Transform → 구역 번호(조상 SubMap_* 이름의 안정된 번호, 없으면 0).
    public static int RegionOf(UnityEngine.Transform slot)
    {
        for (UnityEngine.Transform t = slot; t != null; t = t.parent)
            if (t.name.StartsWith(RegionPrefix)) return 1 + StableHash(t.name) % 1000;
        return 0;
    }

    private static int StableHash(string s) { unchecked { int h = 17; foreach (char c in s) h = h * 31 + c; return h & int.MaxValue; } }

    // 판 시작 때 앵커 고르기(§103.4): 구역이 여럿이면 구역마다 섞은 뒤 구역을 돌아가며 하나씩 → 구역마다 같은 수. 구역이 하나면 그냥 섞기(예전과 같음).
    public static List<int> RoundRobinAnchors(IReadOnlyList<int> regions, System.Random rng)
    {
        var byRegion = new SortedDictionary<int, List<int>>();
        for (int i = 0; i < regions.Count; i++)
        {
            if (!byRegion.TryGetValue(regions[i], out var list)) byRegion[regions[i]] = list = new List<int>();
            list.Add(i);
        }
        var lists = new List<List<int>>(byRegion.Values);
        foreach (var l in lists)
            for (int i = l.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (l[i], l[j]) = (l[j], l[i]); }
        for (int i = lists.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (lists[i], lists[j]) = (lists[j], lists[i]); }   // 어느 구역부터 시작할지도 무작위
        var order = new List<int>(regions.Count);
        for (int k = 0; order.Count < regions.Count; k++)
            foreach (var l in lists) if (k < l.Count) order.Add(l[k]);
        return order;
    }

    // 일반 상자에서 줄 재료(없으면 null → 쿠키 아이템). reachable = 쿠키가 닿는 곳에 있는 수.
    public static string NormalPick(IEscapeStateView s, System.Func<string, int> reachable, System.Random rng)
    {
        if (s == null) return null;
        bool afterReset = s.ChestResets > 0;
        string best = null;
        int bestCount = int.MaxValue;
        bool bestRepaired = true;
        int ties = 0;
        var seen = new HashSet<string>();
        for (int i = 0; i < s.Buildings.Count; i++)
        {
            EscapeState.Building b = s.Buildings[i];
            if (!b.Active || string.IsNullOrEmpty(b.MaterialId) || !seen.Add(b.MaterialId)) continue;
            bool repaired = b.Repaired;
            if (repaired && !afterReset) continue;                       // 수리 끝난 재료는 더 나오지 않는다(리셋 전)
            int n = reachable != null ? reachable(b.MaterialId) : 0;
            if (n >= NeedThreshold) continue;
            // 수리 안 된 것 먼저, 그다음 가장 모자란 것, 같으면 무작위
            bool better = best == null || (bestRepaired && !repaired) || (bestRepaired == repaired && n < bestCount);
            bool same = best != null && bestRepaired == repaired && n == bestCount;
            if (better && !same) { best = b.MaterialId; bestCount = n; bestRepaired = repaired; ties = 1; }
            else if (same && rng != null && rng.Next(++ties) == 0) best = b.MaterialId;
        }
        return best;
    }

    // 로켓 빈 칸 재료 중 스파이가 닿는 곳(상자·바닥·스파이 손)에 없는 것. 없으면 null.
    public static string MissingRocketPart(IEscapeStateView s, System.Func<string, int> reachableForSpy)
    {
        if (s == null) return null;
        for (int i = 0; i < s.RocketSlots.Count; i++)
        {
            EscapeState.Slot slot = s.RocketSlots[i];
            if (slot.Filled || slot.Accepts == null || slot.Accepts.Length == 0) continue;
            int found = 0;
            foreach (string id in slot.Accepts) found += reachableForSpy != null ? reachableForSpy(id) : 0;
            if (found == 0) return slot.Accepts[0];
        }
        return null;
    }

    public static bool RocketNeedsKit(IEscapeStateView s)
    {
        if (s == null) return false;
        for (int i = 0; i < s.RocketSlots.Count; i++) if (!s.RocketSlots[i].Filled) return true;
        return false;
    }

    // 스파이 상자 하나 = 아이템 하나(§90.13 Q8). gift는 그 스파이의 차례 기록(바뀐 값을 돌려준다).
    public static string SpyPick(ref EscapeState.SpyGift gift, string missingPart, bool rocketNeedsKit, string kitId, string dismantleId,
        IReadOnlyList<string> randomTools, System.Random rng)
    {
        if (!gift.Dismantle && !string.IsNullOrEmpty(dismantleId)) { gift.Dismantle = true; return dismantleId; }   // 그 스파이의 첫 상자
        bool kitTurn = gift.Kits * 2 < gift.Parts;                                                                       // 부품 2 : 수리키트 1
        if (missingPart != null && !kitTurn) { gift.Parts++; return missingPart; }
        if (!string.IsNullOrEmpty(kitId) && rocketNeedsKit) { gift.Kits++; return kitId; }
        if (missingPart != null) { gift.Parts++; return missingPart; }
        if (randomTools != null && randomTools.Count > 0) return randomTools[rng != null ? rng.Next(randomTools.Count) : 0];
        return null;
    }

    // 상자가 모두 열렸는지 — 스파이 상자는 스파이가 아직 뛸 때만 센다(스파이가 없으면 열 수 없으니까).
    public static bool AllOpened(IEscapeStateView s, bool spyPlaying)
    {
        if (s == null || s.Chests.Count == 0) return false;
        bool any = false;
        for (int i = 0; i < s.Chests.Count; i++)
        {
            EscapeState.Chest c = s.Chests[i];
            if (c.Spy && !spyPlaying) continue;
            any = true;
            if (!c.Opened) return false;
        }
        return any;
    }

    public static bool Reset8Due(IEscapeStateView s, bool hasHuntStart, double huntStart, double now) =>
        s != null && !s.ChestReset8Done && hasHuntStart && now >= huntStart + ResetSeconds;

    // 닫혀 있고 내용을 아직 정하지 않은 상자가 있는지(안전장치: 있으면 다음에 열리는 상자에서 필요한 재료가 먼저 나온다 — §90.14 R1).
    public static bool HasClosedUnfilled(IEscapeStateView s, bool spy)
    {
        if (s == null) return false;
        for (int c = 0; c < s.Chests.Count; c++)
            if (s.Chests[c].Spy == spy && !s.Chests[c].Opened && !s.Chests[c].Filled && s.ItemInChest(c) < 0) return true;
        return false;
    }
}
