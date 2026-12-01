using System.Collections.Generic;
using UnityEngine;

// 상자 보상 미리 배정(Request1009Plan.md §103.2 — 「상자 보상 시스템 개선안」).
// 예전: 상자를 여는 순간 "아직 필요한 재료"를 먼저 줘서 처음 여는 상자들에서 재료가 확정으로 나왔다(ChestRules.NormalPick·SpyPick).
// 지금: 판 시작·상자 리셋 때 필요한 재료를 "닫힌 빈 상자 중 무작위"에 미리 넣어 두고, 여는 순간에는 새로 뽑지 않는다(배정이 없으면 채우기 표).
// 탈출 보장: 필요한 것이 닿는 곳(닫힌 상자 포함) 어디에도 없으면 안전장치가 즉시 다시 배정, 상자가 모자라면 부른 쪽이 바닥에 놓는다.
//
// 객체지향:
//  - 추상화: ILootDemandSource(무엇이 몇 개, 어느 상자 종류), ILootReach(닿는 곳의 수), IFillerTable(배정 없는 상자 내용)
//  - 상속: LootDemandSourceBase(공통: 이미 닿는 곳에 있으면 빼기)
//  - 다형성: ChestDealer는 원천 목록의 Demands만 부르고, 각 원천이 상자 종류를 정한다
//  - 캡슐화: 상자 고르기·상태 쓰기는 ChestDealer 안(순수 계산 — EditMode 시험)
public enum ChestPool { Normal, Spy }

public readonly struct LootDemand
{
    public readonly string ItemId;
    public readonly ChestPool Pool;
    public readonly bool Essential;   // 탈출에 꼭 필요(쿠키 재료·로켓 부품) — 안전장치는 이것만 다시 만든다
    public LootDemand(string id, ChestPool pool, bool essential = true) { ItemId = id; Pool = pool; Essential = essential; }
}

public interface ILootReach
{
    int Reachable(string itemId, bool forSpy);   // 그 편이 닿는 곳(닫힌 상자 포함·바닥·그 편 손)에 있는 수
    bool SpyPlaying { get; }
    int ActiveSpies { get; }
}

public interface ILootDemandSource
{
    IEnumerable<LootDemand> Demands(IEscapeStateView s, ILootReach reach);
}

public abstract class LootDemandSourceBase : ILootDemandSource
{
    public abstract IEnumerable<LootDemand> Demands(IEscapeStateView s, ILootReach reach);
    protected static bool AlreadyReachable(ILootReach reach, string id, bool forSpy) => reach.Reachable(id, forSpy) > 0;
}

// 쿠키: 활성·미수리 건물 재료마다 하나(이미 닿는 곳에 있으면 빼기), 일반 상자
public sealed class CookieMaterialDemand : LootDemandSourceBase
{
    public override IEnumerable<LootDemand> Demands(IEscapeStateView s, ILootReach reach)
    {
        var seen = new HashSet<string>();
        for (int i = 0; i < s.Buildings.Count; i++)
        {
            EscapeState.Building b = s.Buildings[i];
            if (b.Active && !b.Repaired && !string.IsNullOrEmpty(b.MaterialId) && seen.Add(b.MaterialId) && !AlreadyReachable(reach, b.MaterialId, false))
                yield return new LootDemand(b.MaterialId, ChestPool.Normal);
        }
    }
}

// 스파이 로켓 빈 칸 부품 — 스파이 상자·일반 상자에 번갈아(개선안 §4.2: 부품 A = 스파이 상자, B = 일반 상자)
public sealed class SpyRocketDemand : LootDemandSourceBase
{
    public override IEnumerable<LootDemand> Demands(IEscapeStateView s, ILootReach reach)
    {
        if (!reach.SpyPlaying) yield break;
        int k = 0;
        for (int i = 0; i < s.RocketSlots.Count; i++)
        {
            EscapeState.Slot slot = s.RocketSlots[i];
            if (slot.Filled || slot.Accepts == null || slot.Accepts.Length == 0) continue;
            int found = 0;
            foreach (string id in slot.Accepts) found += reach.Reachable(id, true);
            ChestPool pool = k++ % 2 == 0 ? ChestPool.Spy : ChestPool.Normal;
            if (found == 0) yield return new LootDemand(slot.Accepts[0], pool);
        }
    }
}

// 스파이 도구(필수 아님): 해체 도구 스파이 수만큼, 로켓이 비어 있으면 수리키트 하나 — 스파이 상자
public sealed class SpyToolDemand : LootDemandSourceBase
{
    private readonly string dismantleId, kitId;
    public SpyToolDemand(string dismantleId, string kitId) { this.dismantleId = dismantleId; this.kitId = kitId; }

    public override IEnumerable<LootDemand> Demands(IEscapeStateView s, ILootReach reach)
    {
        if (!reach.SpyPlaying) yield break;
        if (!string.IsNullOrEmpty(dismantleId))
            for (int n = reach.Reachable(dismantleId, true); n < reach.ActiveSpies; n++) yield return new LootDemand(dismantleId, ChestPool.Spy, essential: false);
        if (!string.IsNullOrEmpty(kitId) && ChestRules.RocketNeedsKit(s) && !AlreadyReachable(reach, kitId, true))
            yield return new LootDemand(kitId, ChestPool.Spy, essential: false);
    }
}

public sealed class ChestDealer
{
    public const float SpreadMeters = 12f;   // 같은 배정에서 고른 상자끼리 이보다 가까우면 뒤로 미룬다(되도록 — 보장이 먼저)

    public struct Placement { public LootDemand Demand; public int Chest; }
    public sealed class Result
    {
        public readonly List<Placement> Placed = new List<Placement>();
        public readonly List<LootDemand> Leftovers = new List<LootDemand>();   // 닫힌 빈 상자가 모자라 못 넣은 것 — 부른 쪽이 바닥에
    }

    private readonly IReadOnlyList<ILootDemandSource> sources;
    private readonly System.Func<string, EscapeState.Item> newItem;
    private readonly System.Func<int, Vector3> chestPosition;   // 상자 번호 → 세계 위치(퍼뜨리기)
    private readonly System.Func<int, int> chestRegion;         // 상자 번호 → 구역(빵집 섬 등, 없으면 0)

    public ChestDealer(IReadOnlyList<ILootDemandSource> sources, System.Func<string, EscapeState.Item> newItem,
        System.Func<int, Vector3> chestPosition, System.Func<int, int> chestRegion = null)
    {
        this.sources = sources;
        this.newItem = newItem;
        this.chestPosition = chestPosition;
        this.chestRegion = chestRegion;
    }

    // essentialOnly: 안전장치(탈출에 필요한 것만). 판 시작·리셋 때는 도구까지.
    // 쓰기는 부를 때마다 받는 창구로만 한다(AgentPlan.md 4.3) — 방장이 바뀌어(Adopt) 상태가 새로 생겨도 그 상태에 쓴다.
    public Result Deal(EscapeStateWriter writer, ILootReach reach, System.Random rng, bool essentialOnly)
    {
        IEscapeStateView s = writer.View;
        var result = new Result();
        var used = new List<int>();
        foreach (ILootDemandSource src in sources)
            foreach (LootDemand d in new List<LootDemand>(src.Demands(s, reach)))   // 목록을 먼저 다 만든다(배정 중 상태가 바뀌어도 같은 것을 두 번 세지 않게)
            {
                if (essentialOnly && !d.Essential) continue;
                EscapeState.Item it = newItem(d.ItemId);
                if (it.Id == null) continue;
                int chest = PickClosedEmpty(s, d.Pool, used, rng);
                if (chest < 0) { result.Leftovers.Add(d); continue; }
                it.Loc = ItemLocation.Chest;
                it.A = chest;
                writer.AddItem(it);
                EscapeState.Chest c = s.Chests[chest];
                c.Filled = true;
                c.Opened = false;
                writer.SetChest(chest, c);
                used.Add(chest);
                result.Placed.Add(new Placement { Demand = d, Chest = chest });
            }
        return result;
    }

    // 닫히고 빈 그 종류 상자 중 무작위 — 이번 배정에서 이미 고른 상자가 적은 구역, 그 상자들에서 SpreadMeters 넘게 떨어진 것을 먼저.
    public int PickClosedEmpty(IEscapeStateView s, ChestPool pool, List<int> used, System.Random rng)
    {
        var all = new List<int>();
        for (int c = 0; c < s.Chests.Count; c++)
            if (s.Chests[c].Spy == (pool == ChestPool.Spy) && !s.Chests[c].Opened && s.ItemInChest(c) < 0) all.Add(c);
        if (all.Count == 0) return -1;

        // 구역마다 이번에 고른 수가 가장 적은 구역의 상자만
        if (chestRegion != null)
        {
            var count = new Dictionary<int, int>();
            foreach (int u in used) { int r = chestRegion(u); count[r] = (count.TryGetValue(r, out int n) ? n : 0) + 1; }
            int best = int.MaxValue;
            foreach (int c in all) best = Mathf.Min(best, count.TryGetValue(chestRegion(c), out int n) ? n : 0);
            all = all.FindAll(c => (count.TryGetValue(chestRegion(c), out int n) ? n : 0) == best);
        }
        // 이미 고른 상자에서 떨어진 것
        if (chestPosition != null && used.Count > 0)
        {
            var far = all.FindAll(c =>
            {
                Vector3 p = chestPosition(c);
                foreach (int u in used) if ((chestPosition(u) - p).sqrMagnitude < SpreadMeters * SpreadMeters) return false;
                return true;
            });
            if (far.Count > 0) all = far;
        }
        return all[rng.Next(all.Count)];
    }
}

// 배정이 없는 상자를 열 때 나오는 것(다형성)
public interface IFillerTable
{
    string Pick(IEscapeStateView s, System.Random rng);
}

// 일반 상자: 쿠키 아이템(가중치 — 지금 그대로). 리셋 뒤에는 수리 끝난 재료도 쿠키 아이템 한 종류와 같은 무게로(사용자가 말한 "다시 나올 수 있음", 확정 아님).
public sealed class CookieFillerTable : IFillerTable
{
    private readonly System.Func<string> weightedCookieItem;
    private readonly int cookieKinds;

    public CookieFillerTable(System.Func<string> weightedCookieItem, int cookieKinds)
    {
        this.weightedCookieItem = weightedCookieItem;
        this.cookieKinds = Mathf.Max(1, cookieKinds);
    }

    public static List<string> RepairedMaterials(IEscapeStateView s)
    {
        var list = new List<string>();
        if (s == null || s.ChestResets <= 0) return list;
        for (int i = 0; i < s.Buildings.Count; i++)
        {
            EscapeState.Building b = s.Buildings[i];
            if (b.Active && b.Repaired && !string.IsNullOrEmpty(b.MaterialId) && !list.Contains(b.MaterialId)) list.Add(b.MaterialId);
        }
        return list;
    }

    public string Pick(IEscapeStateView s, System.Random rng)
    {
        List<string> repaired = RepairedMaterials(s);
        if (repaired.Count > 0 && rng.Next(cookieKinds + repaired.Count) < repaired.Count) return repaired[rng.Next(repaired.Count)];
        return weightedCookieItem();
    }
}

// 스파이 상자: 스파이 무작위 도구
public sealed class SpyFillerTable : IFillerTable
{
    private readonly IReadOnlyList<string> tools;
    public SpyFillerTable(IReadOnlyList<string> tools) { this.tools = tools; }
    public string Pick(IEscapeStateView s, System.Random rng) => tools != null && tools.Count > 0 ? tools[rng.Next(tools.Count)] : null;
}
