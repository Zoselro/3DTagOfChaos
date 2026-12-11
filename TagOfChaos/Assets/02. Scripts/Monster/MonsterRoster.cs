using System.Collections.Generic;

// 괴물 목록 계산(AuditFixPlan.md F-03·F-04). 방장이 서버 응답 전에 다음 요청을 받아도 이어서 계산할 수 있도록
// "방장이 마지막으로 보낸 목록"(AuthorityProps)을 기준으로 하고, 방에 실제로 남은 사람과 교집합을 낸다. 순수 계산이라 EditMode로 시험한다.
public static class MonsterRoster
{
    // 방장 기준 현재 괴물 목록: (이번 임기에) 마지막으로 보낸 값 → 없으면 방 캐시.
    // Request1127 4부: 기댓값은 방장·같은 임기·서버 응답을 기다리는 방식(Photon)일 때만 나온다 — 다시 방장이 된 PC의 옛 목록은 쓰지 않는다.
    public static int[] Current()
    {
        if (AuthorityProps.TryGetExpectedRoom(NetKeys.MonsterActorNumbers, out object sent))
            return sent as int[] ?? new int[0];
        return RoomState.TryGetIntArray(NetKeys.MonsterActorNumbers, out int[] cached) ? cached : new int[0];
    }

    // 방장 기준 무작위로 뽑힌 괴물 번호(Request1202Plan.md 11.8): Current()와 같은 규칙(마지막으로 보낸 값 → 방 캐시). 없으면 빈 배열.
    public static int[] CurrentRandom()
    {
        if (AuthorityProps.TryGetExpectedRoom(NetKeys.RandomMonsterActors, out object sent))
            return sent as int[] ?? new int[0];
        return RoomState.RandomMonsters();
    }

    // 무작위로 채운 뒤의 RandomMonsterActors 값(11.8): 이전 무작위 번호 중 next에 남은 것 + before에 없던(새로 채운) 번호. 순서 유지·중복 없음.
    public static int[] RandomAfterFill(int[] previousRandom, int[] before, int[] next)
    {
        if (next == null || next.Length == 0) return new int[0];
        before = before ?? new int[0];
        var list = new List<int>(next.Length);
        foreach (int a in next)
        {
            bool fresh = System.Array.IndexOf(before, a) < 0;
            bool kept = previousRandom != null && System.Array.IndexOf(previousRandom, a) >= 0;
            if ((fresh || kept) && !list.Contains(a)) list.Add(a);
        }
        return list.ToArray();
    }

    // 술래 목록을 줄일 때 맞춰 줄인 RandomMonsterActors 값(11.8): 남은 술래에 든 무작위 번호만. 남는 것이 없으면 null(키 지움).
    public static int[] TrimRandom(int[] random, int[] remainingMonsters)
    {
        if (random == null || random.Length == 0 || remainingMonsters == null || remainingMonsters.Length == 0) return null;
        int[] kept = Remaining(random, remainingMonsters);
        return kept.Length > 0 ? kept : null;
    }

    // 방에 남아 있는 괴물만(퇴장한 사람이 여럿이어도 한 번에 정확한 목록).
    public static int[] Remaining(int[] monsters, ICollection<int> present)
    {
        if (monsters == null || monsters.Length == 0) return new int[0];
        var list = new List<int>(monsters.Length);
        foreach (int a in monsters)
            if (present.Contains(a) && !list.Contains(a)) list.Add(a);
        return list.ToArray();
    }

    // 괴물이 모두 나갔을 때 대기실로 돌려보낼지(2026-10-12 요청, Request1009Plan.md §21). 결과가 났으면 결과 화면이 처리하고,
    // 첫 탈출로 마녀 타이머가 켜진 뒤면 괴물 없이도 판을 끝까지 진행한다. 그 전(사냥 중)이면 돌려보낸다.
    public static bool ReturnWhenMonstersGone(bool spyRocketLaunched, bool resultDecided) =>
        !resultDecided && !spyRocketLaunched;

    // 지원자를 덧붙인 목록. 이미 괴물이거나 자리가 없으면 null.
    public static int[] TryAppend(int[] monsters, int claimant, int capacity)
    {
        monsters = monsters ?? new int[0];
        if (claimant <= 0 || monsters.Length >= capacity || System.Array.IndexOf(monsters, claimant) >= 0) return null;
        var next = new int[monsters.Length + 1];
        monsters.CopyTo(next, 0);
        next[monsters.Length] = claimant;
        return next;
    }
}
