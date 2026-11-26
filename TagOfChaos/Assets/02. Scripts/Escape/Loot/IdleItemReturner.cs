using System.Collections.Generic;
using UnityEngine;

// §110 R "1분 동안 아무도 줍지 않은 아이템은 상자로"(모든 맵, 하늘 빵집 포함 — 사용자 결정 2026-11-26).
// - 바닥·열린 상자 위에 놓인 재료·도구가 IdleSeconds 동안 그대로면 닫힌 빈 상자 안으로(쿠키 것 = 일반 상자, 스파이 것 = 스파이 상자).
//   닫힌 빈 상자가 모자라면 같은 종류의 무작위 상자 위에 띄운다. 헬리콥터 모자는 빼고 그 자리에 둔다.
// - 탈출한 사람이 든 것은 기다리지 않고 바로(ReturnNow).
// - 지붕 위·닿지 않는 곳에 떨어진 것도 1분 뒤 돌아오므로 "영영 못 줍는 재료"가 없어진다(§110.11).
// 방장만 쓴다. 시각은 네트워크 시각이라 방장이 바뀌어도 이어진다.
public interface IItemHome
{
    // 아이템을 이 집(상자)으로 돌려보낸다.
    void Return(IChestRoom room, int item);
}

// 집이 쓰는 상자 조작(추상화 — EscapeAuthority가 구현, 시험에서는 가짜)
public interface IChestRoom
{
    int PickClosedEmptyChest(bool spy);   // 닫힌 빈 상자(없으면 -1)
    int PickAnyChest(bool spy);           // 그 종류의 아무 상자(없으면 -1)
    void PutInChest(int item, int chest); // 안에 넣고 닫힌 채
    void ShowOnChest(int item, int chest);// 상자 위에 띄움
}

public abstract class ChestHomeBase : IItemHome
{
    protected abstract bool Spy { get; }

    public void Return(IChestRoom room, int item)
    {
        int chest = room.PickClosedEmptyChest(Spy);
        if (chest >= 0) { room.PutInChest(item, chest); return; }
        chest = room.PickAnyChest(Spy);
        if (chest >= 0) room.ShowOnChest(item, chest);   // 상자가 모자라면 무작위 상자 위
    }
}

public sealed class NormalChestHome : ChestHomeBase { protected override bool Spy => false; }
public sealed class SpyChestHome : ChestHomeBase { protected override bool Spy => true; }

public sealed class IdleItemReturner
{
    public const double IdleSeconds = 60.0;

    private readonly IItemHome normal = new NormalChestHome(), spy = new SpyChestHome();
    private readonly System.Func<string, bool> isSpyItem;
    private readonly System.Func<string, bool> isExempt;

    // isSpyItem: 스파이 쪽 아이템(로켓 재료·수리키트·해체 도구·스파이 도구), isExempt: 규칙에서 빼는 것(헬리콥터 모자)
    public IdleItemReturner(System.Func<string, bool> isSpyItem, System.Func<string, bool> isExempt)
    {
        this.isSpyItem = isSpyItem;
        this.isExempt = isExempt;
    }

    public IItemHome HomeFor(string itemId) => isSpyItem(itemId) ? spy : normal;

    // 순수 판정(시험): 바닥에 놓인 지 1분이 지났는가
    public static bool IsIdle(in EscapeState.Item it, double now) =>
        it.Loc == ItemLocation.Ground && it.GroundAt > 0 && now - it.GroundAt >= IdleSeconds;

    // 방장 Tick: 놓인 시각을 맞추고(처음 바닥에 놓인 순간 = 지금, 바닥을 떠나면 0), 1분 지난 것을 상자로. 바뀌었으면 true.
    public bool Tick(EscapeState s, IChestRoom room, double now, List<Vector3> returnedAt = null)
    {
        bool changed = false;
        for (int i = 0; i < s.Items.Count; i++)
        {
            EscapeState.Item it = s.Items[i];
            if (it.Loc != ItemLocation.Ground)
            {
                if (it.GroundAt != 0) { it.GroundAt = 0; s.Items[i] = it; changed = true; }
                continue;
            }
            if (isExempt(it.Id)) continue;
            if (it.GroundAt <= 0) { it.GroundAt = now; s.Items[i] = it; changed = true; continue; }
            if (!IsIdle(it, now)) continue;
            returnedAt?.Add(it.Pos);
            HomeFor(it.Id).Return(room, i);
            changed = true;
        }
        return changed;
    }

    // 탈출한 사람이 든 것: 기다리지 않고 바로 상자로
    public void ReturnNow(IChestRoom room, int item, string itemId) => HomeFor(itemId).Return(room, item);
}

// §110 M 누가 든 재료를 "아직 판에 있음"으로 볼지(추상화). 예전(§26.3.3) = 같은 편 손만 → 스파이가 쿠키 재료를 꺼내는 순간
// 다른 상자에 다시 생기고 알림까지 떠 스파이 정체 단서가 됐다. 사용자 결정: 판에 남은 사람이 들고 있으면 편과 상관없이 센다.
public interface IMaterialHolderRule
{
    bool Counts(int holder, bool forSpy);
}

public sealed class AnyActivePlayer : IMaterialHolderRule
{
    private readonly System.Func<int, bool> isActive;
    public AnyActivePlayer(System.Func<int, bool> isActive) { this.isActive = isActive; }
    public bool Counts(int holder, bool forSpy) => isActive(holder);
}
