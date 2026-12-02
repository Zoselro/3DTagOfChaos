using System.Collections.Generic;
using UnityEngine;

// §110 R "1분 동안 아무도 줍지 않은 물품"(모든 맵). 사용자 결정 2026-11-26(두 번째 — 처음 규칙 "닫힌 빈 상자"는 안 연 상자까지
// 비었다고 세어 엉뚱한 상자로 보냈다):
// - 일반 물품 → 일반 상자, 스파이 물품(로켓 재료·수리키트·해체 도구·스파이 도구) → 스파이 상자.
// - 열린 상자가 있으면 그 안에 넣고 닫는다 — 그 물품이 나온 상자가 열려 있으면 그 상자, 아니면 가장 가까운 열린 상자.
//   열린 상자 하나에 하나씩. 자기 물품이 위에 떠 있는 열린 상자는 "차 있음".
// - 열린 상자가 없거나 모자라면 같은 종류 닫힌 상자 위에 띄운다(물품마다 되도록 다른 상자). 닫힌 상자 위 물품은 주울 때까지 그대로(시간 안 잼).
// - 한 상자 위에 여러 개면 위로 쌓고, 아래 것을 주우면 위가 한 칸씩 내려온다(EscapeAuthority.LayoutChest).
// - 플레이어가 버린 물품도 같은 규칙. 헬리콥터 모자는 빼고 그 자리에. 탈출하는 사람이 든 것은 기다리지 않고 바로(ReturnNow).
// 방장만 쓴다. 시각은 네트워크 시각이라 방장이 바뀌어도 이어진다.

// 상자 조작(추상화 — EscapeAuthority가 구현, 시험에서는 가짜)
public interface IChestRoom
{
    int ChestUnder(Vector3 pos);                           // 이 자리가 어떤 상자 "위에 쌓인 자리"면 그 상자(없으면 -1)
    bool IsOpened(int chest);
    bool CanTakeIn(int chest, int exceptItem);             // 열려 있고, 안에 든 것이 없고, 위에 뜬 것도 없다(exceptItem은 빼고 센다)
    int NearestOpenChest(bool spy, Vector3 from, int exceptItem);   // 받을 수 있는 열린 상자 중 가장 가까운 것(없으면 -1)
    int PickClosedChest(bool spy);                         // 띄울 닫힌 상자(위가 비어 있는 것 먼저, 없으면 아무거나, 없으면 -1)
    void PutInChest(int item, int chest);                  // 안에 넣고 닫는다
    void ParkOnChest(int item, int chest);                 // 위에 쌓는다(맨 위)
}

// 반환 규칙(추상화). 앞에서부터 처음 받아 준 규칙이 처리한다(다형성).
public interface IReturnRule
{
    bool TryReturn(IChestRoom room, int item, in EscapeState.Item it, bool spy);
}

// 1) 나온 상자: 그 상자 위에 떠 있고, 상자가 열린 채 (이 물품 말고는) 비어 있으면 그 안으로
public sealed class OriginChestRule : IReturnRule
{
    public bool TryReturn(IChestRoom room, int item, in EscapeState.Item it, bool spy)
    {
        if (it.Loc != ItemLocation.Ground) return false;
        int origin = room.ChestUnder(it.Pos);
        if (origin < 0 || !room.IsOpened(origin) || !room.CanTakeIn(origin, item)) return false;
        room.PutInChest(item, origin);
        return true;
    }
}

// 2) 가장 가까운 열린 같은 종류 상자 안으로(바닥에 버린 것·다른 상자 위에서 온 것)
public sealed class NearestOpenChestRule : IReturnRule
{
    public bool TryReturn(IChestRoom room, int item, in EscapeState.Item it, bool spy)
    {
        int chest = room.NearestOpenChest(spy, it.Pos, item);
        if (chest < 0) return false;
        room.PutInChest(item, chest);
        return true;
    }
}

// 3) 열린 상자가 없으면 닫힌 같은 종류 상자 위에 띄운다(주울 때까지 그대로)
public sealed class ParkOnClosedChestRule : IReturnRule
{
    public bool TryReturn(IChestRoom room, int item, in EscapeState.Item it, bool spy)
    {
        int chest = room.PickClosedChest(spy);
        if (chest < 0) return false;
        room.ParkOnChest(item, chest);
        return true;
    }
}

public sealed class IdleItemReturner
{
    public const double IdleSeconds = 60.0;

    private readonly IReturnRule[] rules = { new OriginChestRule(), new NearestOpenChestRule(), new ParkOnClosedChestRule() };
    private readonly System.Func<string, bool> isSpyItem;
    private readonly System.Func<string, bool> isExempt;

    // isSpyItem: 스파이 쪽 물품, isExempt: 규칙에서 빼는 것(헬리콥터 모자)
    public IdleItemReturner(System.Func<string, bool> isSpyItem, System.Func<string, bool> isExempt)
    {
        this.isSpyItem = isSpyItem;
        this.isExempt = isExempt;
    }

    // 순수 판정(시험): 바닥에 놓인 지 1분이 지났는가
    public static bool IsIdle(in EscapeState.Item it, double now) =>
        it.Loc == ItemLocation.Ground && it.GroundAt > 0 && now - it.GroundAt >= IdleSeconds;

    // 닫힌 상자 위에 쌓여 있다 — 주울 때까지 그대로(시간을 재지 않는다)
    public static bool IsParked(IChestRoom room, in EscapeState.Item it)
    {
        if (it.Loc != ItemLocation.Ground) return false;
        int chest = room.ChestUnder(it.Pos);
        return chest >= 0 && !room.IsOpened(chest);
    }

    // 방장 Tick: 놓인 시각을 맞추고(처음 바닥에 놓인 순간 = 지금, 바닥을 떠나거나 닫힌 상자 위면 0), 1분 지난 것을 규칙대로. 바뀌었으면 true.
    // 쓰기는 부를 때마다 받는 창구로만 한다(AgentPlan.md 4.3) — 방장이 바뀌어(Adopt) 상태가 새로 생겨도 그 상태에 쓴다.
    public bool Tick(EscapeStateWriter writer, IChestRoom room, double now, List<Vector3> returnedAt = null)
    {
        IEscapeStateView s = writer.View;
        bool changed = false;
        for (int i = 0; i < s.Items.Count; i++)
        {
            EscapeState.Item it = s.Items[i];
            if (it.Loc != ItemLocation.Ground || isExempt(it.Id) || IsParked(room, it))
            {
                if (it.GroundAt != 0) { it.GroundAt = 0; writer.SetItem(i, it); changed = true; }
                continue;
            }
            if (it.GroundAt <= 0) { it.GroundAt = now; writer.SetItem(i, it); changed = true; continue; }
            if (!IsIdle(it, now)) continue;
            Vector3 from = it.Pos;
            if (Return(room, i, it)) { returnedAt?.Add(from); changed = true; }
        }
        return changed;
    }

    // 탈출한 사람이 든 것: 기다리지 않고 바로(나온 상자는 없으니 가까운 열린 상자 → 닫힌 상자 위)
    public bool ReturnNow(IChestRoom room, int item, in EscapeState.Item it) => Return(room, item, it);

    private bool Return(IChestRoom room, int item, in EscapeState.Item it)
    {
        bool spy = isSpyItem(it.Id);
        foreach (IReturnRule r in rules) if (r.TryReturn(room, item, it, spy)) return true;
        return false;
    }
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
