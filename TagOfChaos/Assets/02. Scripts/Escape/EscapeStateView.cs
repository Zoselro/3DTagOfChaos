using System;
using System.Collections.Generic;

// 탈출 모드 상태의 읽기 전용 보기(AgentPlan.md 4.3, 3단계). 주인: escape-core.
// 화면 코드와 처리기의 읽기는 이것만 본다. 목록은 IReadOnlyList라 Add·Remove·칸 덮어쓰기가 컴파일되지 않는다.
// EscapeState가 구현한다 — 같은 객체를 그대로 보여 주므로 복사·할당이 없다. 직렬화 형식(FormatVersion)과 무관하다.
public interface IEscapeStateView
{
    // 목록 17개
    IReadOnlyList<EscapeState.Item> Items { get; }
    IReadOnlyList<EscapeState.Chest> Chests { get; }
    IReadOnlyList<EscapeState.Building> Buildings { get; }
    IReadOnlyList<EscapeState.Slot> RocketSlots { get; }
    IReadOnlyList<int> Escaped { get; }
    IReadOnlyList<int> Boarded { get; }
    IReadOnlyList<EscapeState.Flight> Flights { get; }
    IReadOnlyList<EscapeState.Bomb> Bombs { get; }
    IReadOnlyList<EscapeState.Decoy> Decoys { get; }
    IReadOnlyList<EscapeState.Carriage> Carriages { get; }
    IReadOnlyList<EscapeState.Cannon> Cannons { get; }
    IReadOnlyList<EscapeState.Warp> Warps { get; }
    IReadOnlyList<EscapeState.Puddle> Puddles { get; }
    IReadOnlyList<EscapeState.Slow> Slows { get; }
    IReadOnlyList<EscapeState.Glide> Glides { get; }
    IReadOnlyList<EscapeState.SpyGift> SpyGifts { get; }
    IReadOnlyList<EscapeState.RainbowBox> Rainbows { get; }   // Request1202 P2 #19 무지개 상자 칸(늘 EscapeState.RainbowCount개)

    // 값 칸
    int Revision { get; }
    int RocketAnchor { get; }
    byte OpenExits { get; }
    double ExitsOpenedAt { get; }
    int RequiredBuildings { get; }
    int MaxRepairedCount { get; }
    double RageSince { get; }
    // int RainbowAnchor { get; }
    // RainbowState Rainbow { get; }
    // byte RainbowHits { get; }
    int NextId { get; }
    int ChestResets { get; }
    bool ChestReset8Done { get; }

    // 계산 값
    int ActiveBuildingCount { get; }
    int RepairedCount { get; }
    bool AllBuildingsRepaired { get; }
    bool RocketComplete { get; }
    bool AnyExitOpen { get; }
    bool ExitOpen(int exit);

    // 조회(없으면 -1)
    int HeldItemAt(int actor, int slot);
    int HeldCount(int actor);
    int ItemInChest(int chest);
    int FlightIndex(int actor);
    int GlideIndex(int actor);
    int WarpIndex(int actor);
    int SpyGiftIndex(int actor);
    int DecoyIndex(int id);
    int CarriageIndex(int id);
    int RiddenCarriageOf(int actor);
    int CannonIndex(int id);
    int RiddenCannonOf(int actor);
    int BombIndex(int id);
    int BombChargesLeft(int owner, int maxCharges, double now, float cooldown);
    bool HasEscaped(int actor);
    bool HasLeftMap(int actor);
}

// 탈출 모드 상태의 쓰기 창구(AgentPlan.md 4.3, 3단계). 주인: escape-core.
// 방장(EscapeAuthority)과 처리기만 IEscapeHost.Writer로 받는다 — 화면 코드에 넘기지 않는다.
// EscapeAuthority·Requests/Core·Requests/Items가 실제로 하는 쓰기만 둔다(목록마다 필요한 것만). 모두 예전 직접 쓰기를 한 줄로 옮긴 것이라 동작은 같다.
// 3c(AgentPlan.md 10.6 #2)에 EscapeState 목록을 internal로 닫았다 — 게임 코드의 쓰기는 이 창구만 남는다(AgentBoundaryTests가 지킨다).
public sealed class EscapeStateWriter
{
    private readonly EscapeState state;

    internal EscapeStateWriter(EscapeState state)
    {
        this.state = state ?? throw new ArgumentNullException(nameof(state));
    }

    // 이 창구가 쓰는 상태의 읽기 보기(같은 객체).
    public IEscapeStateView View => state;

    // ---------------- 번호·값 칸 ----------------

    // 폭탄·AI·마차·대포·웅덩이 번호(NextId++와 같다 — 지금 값을 주고 1 올린다).
    public int TakeId() => state.NextId++;
    public void BumpRevision() => state.Revision++;
    public void SetRequiredBuildings(int count) => state.RequiredBuildings = count;
    public void SetRocketAnchor(int anchor) => state.RocketAnchor = anchor;
    public void SetMaxRepairedCount(int count) => state.MaxRepairedCount = count;
    public void SetRageSince(double at) => state.RageSince = at;

    public void SetOpenExits(byte mask, double at)
    {
        state.OpenExits = mask;
        state.ExitsOpenedAt = at;
    }

    // 무지개 상자 box번 칸이 그 자리에 나타난다(닫힘, 맞은 횟수 0). Request1202 P2 #19: 칸이 2개라 칸 번호를 받는다.
    public void PlaceRainbow(int box, int anchor) => state.Rainbows[box] = new EscapeState.RainbowBox { Anchor = anchor, State = RainbowState.Closed };

    public void SetRainbow(int box, RainbowState rainbow) => state.Rainbows[box].State = rainbow;

    // box번 칸의 맞은 횟수를 1 올리고 새 값을 돌려준다.
    public byte AddRainbowHit(int box) => ++state.Rainbows[box].Hits;

    public void CountChestReset() => state.ChestResets++;
    public void MarkChestReset8Done() => state.ChestReset8Done = true;

    // ---------------- 목록 ----------------

    // 아이템: 더한 칸 번호를 돌려준다.
    public int AddItem(EscapeState.Item item)
    {
        state.Items.Add(item);
        return state.Items.Count - 1;
    }
    public void SetItem(int index, EscapeState.Item item) => state.Items[index] = item;

    public void AddChest(EscapeState.Chest chest) => state.Chests.Add(chest);
    public void SetChest(int index, EscapeState.Chest chest) => state.Chests[index] = chest;

    public void AddBuilding(EscapeState.Building building) => state.Buildings.Add(building);
    public void SetBuilding(int index, EscapeState.Building building) => state.Buildings[index] = building;

    public void AddRocketSlot(EscapeState.Slot slot) => state.RocketSlots.Add(slot);
    public void SetRocketSlot(int index, EscapeState.Slot slot) => state.RocketSlots[index] = slot;
    // 수리키트를 로켓 칸에 쓴다(EscapeState.ApplyRepairKit 규칙 그대로).
    public bool ApplyRepairKit(Func<EscapeState.Slot, bool> heldBySpy) => EscapeState.ApplyRepairKit(state.RocketSlots, heldBySpy);

    public void AddEscaped(int actor) => state.Escaped.Add(actor);
    public void AddBoarded(int actor) => state.Boarded.Add(actor);

    public void AddFlight(EscapeState.Flight flight) => state.Flights.Add(flight);
    public void RemoveFlightAt(int index) => state.Flights.RemoveAt(index);

    public void AddBomb(EscapeState.Bomb bomb) => state.Bombs.Add(bomb);
    public void SetBomb(int index, EscapeState.Bomb bomb) => state.Bombs[index] = bomb;
    public void RemoveBombAt(int index) => state.Bombs.RemoveAt(index);

    public void AddDecoy(EscapeState.Decoy decoy) => state.Decoys.Add(decoy);
    public void SetDecoy(int index, EscapeState.Decoy decoy) => state.Decoys[index] = decoy;
    public void RemoveDecoyAt(int index) => state.Decoys.RemoveAt(index);
    public int RemoveAllDecoys(Predicate<EscapeState.Decoy> match) => state.Decoys.RemoveAll(match);
    public void ClearDecoys() => state.Decoys.Clear();

    public void AddCarriage(EscapeState.Carriage carriage) => state.Carriages.Add(carriage);
    public void SetCarriage(int index, EscapeState.Carriage carriage) => state.Carriages[index] = carriage;
    public void RemoveCarriageAt(int index) => state.Carriages.RemoveAt(index);

    public void AddCannon(EscapeState.Cannon cannon) => state.Cannons.Add(cannon);
    public void SetCannon(int index, EscapeState.Cannon cannon) => state.Cannons[index] = cannon;
    public void RemoveCannonAt(int index) => state.Cannons.RemoveAt(index);

    public void AddWarp(EscapeState.Warp warp) => state.Warps.Add(warp);
    public int RemoveAllWarps(Predicate<EscapeState.Warp> match) => state.Warps.RemoveAll(match);

    public void AddPuddle(EscapeState.Puddle puddle) => state.Puddles.Add(puddle);
    public void SetPuddle(int index, EscapeState.Puddle puddle) => state.Puddles[index] = puddle;
    public void RemovePuddleAt(int index) => state.Puddles.RemoveAt(index);

    public void AddSlow(EscapeState.Slow slow) => state.Slows.Add(slow);
    public int RemoveAllSlows(Predicate<EscapeState.Slow> match) => state.Slows.RemoveAll(match);

    public void AddGlide(EscapeState.Glide glide) => state.Glides.Add(glide);
    public void RemoveGlideAt(int index) => state.Glides.RemoveAt(index);
}
