using System;
using System.Collections.Generic;

// Request1127 16부: 대기실 준비 규칙(순수 계산 — EditMode로 시험). 방장(호스트)은 준비하지 않고, 나머지는 모두 "준비 완료"여야 시작한다.
// 모두 준비했는데 가마솥에 들어간 사람이 모자라면 남은 자리를 무작위로 채운다(사용자 결정 Q2 — 방장도 후보).
// 캡슐화: 무엇을 "모두 준비"로 볼지, 누구를 뽑을지는 이 클래스만 안다. 부르는 쪽은 사람 번호와 준비 여부만 넘긴다(네트워크 무관).
public static class ReadyRules
{
    // 방장 외 준비한 사람 수 / 준비해야 할 사람 수
    public static void Count(IEnumerable<int> slots, int hostSlot, Func<int, bool> isReady, out int ready, out int needed)
    {
        ready = 0; needed = 0;
        if (slots == null || isReady == null) return;
        foreach (int s in slots)
        {
            if (s == hostSlot) continue;
            needed++;
            if (isReady(s)) ready++;
        }
    }

    // 방장 외 모두 준비 완료(방장 혼자면 0명 = 통과 — 정원 조건은 따로 막는다)
    public static bool AllReady(IEnumerable<int> slots, int hostSlot, Func<int, bool> isReady)
    {
        Count(slots, hostSlot, isReady, out int ready, out int needed);
        return ready >= needed;
    }

    // 무작위로 술래 자리를 채울 때인가: 정원이 찼고, 방 전체가 대기실에 왔고, 모두 준비했고, 술래가 모자라고, 판이 아직 시작 전이고,
    // 가마솥 신청을 모으는 중이 아니다(가마솥에 들어간 사람이 먼저다).
    // 준비해야 할 사람(방장 외)이 한 명도 없으면(혼자 시험하는 방) 무작위로 뽑지 않는다 — 누구도 "준비"를 누르지 않았는데 방장이 바로 술래가 되지 않게.
    public static bool ShouldPickRandom(bool roomFull, bool arrived, int readyCount, int readyNeeded, bool monstersComplete, bool started, bool claimsPending) =>
        roomFull && arrived && readyNeeded > 0 && readyCount >= readyNeeded && !monstersComplete && !started && !claimsPending;

    // 지금 목록에 무작위로 사람을 더해 capacity를 채운 새 목록. 더할 사람이 없거나 이미 찼으면 roster 그대로.
    public static int[] FillRandom(int[] roster, IReadOnlyList<int> slots, int capacity, Random rng)
    {
        roster = roster ?? new int[0];
        if (slots == null || rng == null || roster.Length >= capacity) return roster;
        var pool = new List<int>(slots.Count);
        foreach (int s in slots)
            if (s > 0 && Array.IndexOf(roster, s) < 0 && !pool.Contains(s)) pool.Add(s);
        var next = new List<int>(roster);
        while (next.Count < capacity && pool.Count > 0)
        {
            int i = rng.Next(pool.Count);
            next.Add(pool[i]);
            pool.RemoveAt(i);
        }
        return next.ToArray();
    }
}
