using System.Collections.Generic;

// 캐릭터 배정(Request1009Plan.md §25.5 B, Request1202Plan.md #7). 대기실에서는 남이 고른 캐릭터도 고를 수 있으므로(겹침 표시만),
// 판이 시작될 때 방장이 고른 시각(SkinPickedAt)이 빠른 사람부터(같으면 액터 번호 순) 고른 캐릭터를 인정하고, 고르지 않았거나
// 밀린 사람에게는 남은 캐릭터 중 하나를 무작위로 준다(시드는 방장이 정한다 — 결과는 방 값이라 모두 같다). 괴물은 대상이 아니다.
// 결과는 Room Prop CharacterAssignments([액터, 캐릭터, …])로 쓰고 모든 화면이 같은 값을 읽는다. 네트워크와 분리한 순수 계산.
public static class CharacterAssignment
{
    public const int Unselected = -1;

    // actors: 배정할 사람(괴물 제외). preferences: 액터 → 고른 캐릭터(없으면 Unselected). pickedAt: 액터 → 고른 시각
    // (없으면 고르지 않은 것으로 본다). count: 캐릭터 수. seed: 남은 캐릭터를 나눌 난수 시드(같은 시드 → 같은 결과).
    // 캐릭터보다 사람이 많으면 남는 사람은 아무 캐릭터나 무작위로 받는다(정원 5명·캐릭터 4종이라 괴물을 빼면 생기지 않는다).
    public static int[] Assign(IList<int> actors, IReadOnlyDictionary<int, int> preferences, IReadOnlyDictionary<int, double> pickedAt, int count, int seed)
    {
        var sorted = new List<int>(actors);
        sorted.Sort();
        var result = new Dictionary<int, int>();
        if (count <= 0) return new int[0];

        var pickers = new List<int>();
        foreach (int actor in sorted)
        {
            if (preferences == null || !preferences.TryGetValue(actor, out int want) || want < 0 || want >= count) continue;
            if (pickedAt == null || !pickedAt.ContainsKey(actor)) continue;
            pickers.Add(actor);
        }
        pickers.Sort((a, b) =>
        {
            int byTime = pickedAt[a].CompareTo(pickedAt[b]);
            return byTime != 0 ? byTime : a.CompareTo(b);
        });

        var taken = new HashSet<int>();
        foreach (int actor in pickers)
        {
            int want = preferences[actor];
            if (taken.Contains(want)) continue;
            taken.Add(want);
            result[actor] = want;
        }

        var free = new List<int>(count);
        for (int c = 0; c < count; c++) if (!taken.Contains(c)) free.Add(c);
        var rng = new System.Random(seed);
        foreach (int actor in sorted)
        {
            if (result.ContainsKey(actor)) continue;
            if (free.Count == 0)
            {
                result[actor] = rng.Next(count);
                continue;
            }
            int slot = rng.Next(free.Count);
            result[actor] = free[slot];
            free.RemoveAt(slot);
        }

        var flat = new int[result.Count * 2];
        int i = 0;
        foreach (int actor in sorted)
        {
            if (!result.TryGetValue(actor, out int c)) continue;
            flat[i++] = actor;
            flat[i++] = c;
        }
        return flat;
    }

    // 배정 결과에서 그 사람의 캐릭터(없으면 false).
    public static bool TryGet(int[] assignments, int actor, out int character)
    {
        character = Unselected;
        if (assignments == null) return false;
        for (int i = 0; i + 1 < assignments.Length; i += 2)
        {
            if (assignments[i] != actor) continue;
            character = assignments[i + 1];
            return true;
        }
        return false;
    }

    // 지금 그 사람에게 보일 캐릭터: 판의 배정이 있으면 그것, 없으면 본인이 고른 값(고르지 않았으면 0).
    public static int Current(int actor, int selected)
    {
        if (RoomState.TryGetIntArray(NetKeys.CharacterAssignments, out int[] assigned) && TryGet(assigned, actor, out int c)) return c;
        return selected >= 0 ? selected : 0;
    }
}
