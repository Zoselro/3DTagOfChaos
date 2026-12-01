using System.Collections.Generic;
// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using UnityEngine;
using TagOfChaos.Networking;

// 탈출 모드의 방장 전용 규칙(EscapePlan.md §5.2~§5.6, Request1009Plan.md §25). 모든 요청을 검증해 EscapeState를 바꾸고 Room Prop으로 쓴다.
// 방장이 바뀌면 새 방장이 Room Prop의 상태를 이어받는다(Adopt). EscapeManager가 소유하는 순수 C# 클래스다.
// 개편(§25): 사분면 건물 4곳(재료는 판마다 섞음, 활성 = 쿠키 수 + 1, 최대 4) → 모두 가동되면 동서남북 탈출구 중 2개가 열린다.
// 첫 탈출(탈출구·로켓)부터 마녀 타이머, 타이머가 흐르기 시작하면 무지개 상자(헬리콥터 모자). 괴물 소음폭탄, 맵에 깔린 AI.
public sealed class EscapeAuthority : IChestRoom, IEscapeHost
{
    public const int InventorySlots = 4;
    public const float ChestShowHeight = 1.1f; // 연 상자 위로 아이템이 떠 있는 높이(§69 B2)
    public const float PickUpReach = 3.5f;        // 바닥 아이템을 줍는 최대 거리(m, 요청 검증)
    public const float InteractReach = 6f;        // 상자·로켓·무지개 상자 요청 검증 거리(m, 여유 포함)
    private const float RepairReach = 5.5f;       // 건물 수리 자리까지(건물 반 크기 7 m 안쪽)
    private const float ExitReach = 7f;           // 탈출구 트리거까지
    private const float RepairFinishTolerance = 0.1f; // 누르는 사람 화면과 방장 계산의 차이(요청 왕복 지연)
    private const float HoldTolerance = 0.5f;          // 해체 20초 검사 여유
    public const int DecoysPerPlayer = 10;             // 쿠키·스파이 1인당 맵에 깔리는 AI(§25.5 L)
    public const int BombMaxCharges = 3;               // 사이렌 함정은 세 개까지(§69 F5 — 예전 하나) — 하나씩 치우거나 풀린 뒤 BombCooldown
    public const float BombCooldown = 20f;
    public float BombCooldownNow => MonsterModifiers.Cooldown(BombCooldown, State);   // §99.5 마지막 재료 강화 −30%
    public static float BombCooldownFor(EscapeState s) => MonsterModifiers.Cooldown(BombCooldown, s);
    public const float BombBuildingRadius = 12f;       // 폭탄이 이 거리 안 건물에 붙는다(수리 시작 때 터짐)
    public const float SearchCooldown = 3f;            // 술래 수색 폭탄(§68 GP5, §69 F6 — 예전 25초)
    public const float SearchThrowRange = 10f;
    public const float HatRiseSeconds = HatFlight.CruiseHeight / HatFlight.RiseSpeed; // 모자: 40 m까지 떠오르는 시간(§25.3.1 R6, §69 B7 — 속도와 같은 값에서)
    private const float DecoyPlaceAttempts = 40;
    public const float DecoyCatchSeconds = 2.63f;      // 괴물 잡는 동작(GrabKill 클립 길이) 뒤 AI를 지운다(§26 R10)
    private const float MaterialCheckSeconds = 2f;      // D 안전장치 검사 간격(§26 R1)

    private readonly EscapeManager manager;
    private readonly EscapeCatalogSO catalog;
    private readonly EscapeRecipeSO recipe;
    private readonly System.Random rng = new System.Random();
    private readonly Dictionary<int, float> toolReadyAt = new Dictionary<int, float>();
    // private readonly GloveCombo gloveCombo = new GloveCombo();                  // 권투 글러브 연타(§68 GP3) — §90 G6 폐기 뒤에도 옛 요청 판정에 남겨 둔다
    private readonly Dictionary<int, float> searchReadyAt = new Dictionary<int, float>(); // 수색 폭탄 쿨타임(§68 GP5)
    private readonly Dictionary<int, float> bazookaReadyAt = new Dictionary<int, float>(); // §90 B3 바주카포 쿨타임
    // §108 C4: 던지기 쿨타임도 던진 사람 화면 시각(r.Stamp)끼리의 간격으로 잰다 — 방장이 처리한 시각(Time.time)으로 재면 앞 던지기가 늦게 처리됐을 때
    // 다음 던지기가 너무 빠른 것으로 보여 거절됐고(바주카 Cooldown 14번 연속), 던진 화면은 거절 때마다 쿨타임을 돌려받아 계속 쏘았다.
    // 기록이 없을 때(방장이 막 바뀜)만 예전 readyAt(Time.time)으로 본다.
    private readonly GrabIntervalClock bazookaInterval = new GrabIntervalClock(), searchInterval = new GrabIntervalClock(), toolInterval = new GrabIntervalClock();
    private readonly Dictionary<int, float> warpReadyAt = new Dictionary<int, float>();    // §90 T2 순간이동 쿨타임
    private readonly Dictionary<int, float> mashAt = new Dictionary<int, float>();       // 사이렌 철창 연타 간격(§68 GP5)
    private readonly Dictionary<int, Vector3> lastPositions = new Dictionary<int, Vector3>();
    private readonly Dictionary<int, HoldStart> dismantleStarts = new Dictionary<int, HoldStart>();
    private readonly Dictionary<int, int> repairSlots = new Dictionary<int, int>(); // 수리 중인 사람이 든 인벤토리 칸
    private readonly Dictionary<int, Vector3> takeoffPositions = new Dictionary<int, Vector3>(); // 모자 이륙 자리(탈출하면 그 자리에 아이템을 둔다, §26 A)
    private float nextMaterialCheck;
    private bool launchRequested; // 로켓 발사는 한 번만 쓴다 — 응답 전에 다시 불려 두 번 쓰이던 문제(F-05)
    private bool witchTimerRequested;
    private readonly Dictionary<int, float> lastPositionAt = new Dictionary<int, float>();
    private readonly Dictionary<int, float> suspectUntil = new Dictionary<int, float>();
    private readonly Dictionary<int, StaminaWatch> staminaWatch = new Dictionary<int, StaminaWatch>(); // §46.3 ST4
    private readonly Dictionary<int, float> moveExemptUntil = new Dictionary<int, float>(); // 호박마차 순간이동 직후(이동 검사 제외)
    private const float SuspectSeconds = 1f;          // 불가능한 이동을 본 뒤 그 사람의 위치가 중요한 요청을 거부하는 시간(S-15, §26 H2: 3초 → 1초)
    private const float PlausibleSpeedFactor = 1.5f;

    private struct HoldStart
    {
        public int Target;
        public float At; // 방장 시계(Time.realtimeSinceStartup)
    }

    public EscapeState State { get; private set; }

    public EscapeAuthority(EscapeManager manager, EscapeCatalogSO catalog, EscapeRecipeSO recipe)
    {
        this.manager = manager;
        this.catalog = catalog;
        this.recipe = recipe;
        dropper = new ItemDropper(() => State, new DropContext(this), pos => manager.SafeGroundPoint(pos, rng.Next()));
        BuildLoot();
        // 처리기 설치(AgentPlan.md 4.1·10.2 ①): 담당자별 설치기를 먼저, 그다음 아직 처리기가 없는 요청만 임시 처리기로 채운다.
        EscapeCoreHandlers.Install(this, this);
        EscapeItemHandlers.Install(this, this);
        InstallLegacyHandlers();
    }

    // ---------------- §103.2 상자 보상 미리 배정 ----------------

    private ChestDealer dealer;
    private IFillerTable cookieFiller, spyFiller;
    private ILootReach reach;

    private sealed class LootReach : ILootReach
    {
        private readonly EscapeAuthority a;
        public LootReach(EscapeAuthority authority) => a = authority;
        public int Reachable(string itemId, bool forSpy) => a.CountReachable(itemId, forSpy);
        public bool SpyPlaying => a.SpyStillPlaying();
        public int ActiveSpies
        {
            get
            {
                if (!RoomState.TryGetIntArray(NetKeys.SpyActorNumbers, out int[] spies)) return 0;
                int n = 0;
                foreach (int spy in spies) if (a.IsActiveEscaper(spy)) n++;
                return n;
            }
        }
    }

    private void BuildLoot()
    {
        reach = new LootReach(this);
        var sources = new List<ILootDemandSource>
        {
            new CookieMaterialDemand(),
            new SpyRocketDemand(),
            new SpyToolDemand(catalog.DismantleTool != null ? catalog.DismantleTool.ItemId : null, catalog.RepairKit != null ? catalog.RepairKit.ItemId : null),
        };
        dealer = new ChestDealer(sources, id => catalog.Find(id) is ItemSO def ? NewItem(def) : default,
            c => manager.ChestPosition(State.Chests[c].Anchor), c => manager.ChestRegion(State.Chests[c].Anchor));
        int kinds = 0;
        foreach (ItemSO it in catalog.CookieItems) if (it != null) kinds++;
        cookieFiller = new CookieFillerTable(() => PickWeighted(catalog.CookieItems, catalog.CookieItemWeights, recipe) is ItemSO x ? x.ItemId : null, kinds);
        var tools = new List<string>();
        foreach (ItemSO t in catalog.SpyRandomTools) if (t != null) tools.Add(t.ItemId);
        spyFiller = new SpyFillerTable(tools);
    }

    // 판 시작·리셋: 필요한 것(도구 포함)을 닫힌 빈 상자에 무작위로. 안전장치: 탈출에 필요한 것만, 새로 만든 쿠키 재료는 알린다.
    // 상자가 모자라 못 넣은 것은 바닥에(쿠키 재료 = 건물 옆, 스파이 것 = 빈 상자 → 바닥) — 실패는 없다.
    private bool DealChests(bool essentialOnly, bool notify)
    {
        if (State == null || dealer == null) return false;
        ChestDealer.Result r = dealer.Deal(State, reach, rng, essentialOnly);
        foreach (LootDemand d in r.Leftovers) CreateMaterial(d.ItemId, d.Pool == ChestPool.Spy, notify);
        if (notify)
            foreach (ChestDealer.Placement p in r.Placed)
                if (p.Demand.Pool == ChestPool.Normal && BuildingOf(p.Demand.ItemId) >= 0)
                    SendDelayedNoticeToCookies(new object[] { (byte)EscapeNoticeKind.MaterialRestored, p.Demand.ItemId, State.ItemInChest(p.Chest), Net.Clock.Time });
        if (r.Placed.Count + r.Leftovers.Count > 0)
            Debug.Log($"[EscapeAuthority] Dealt {r.Placed.Count} into chests ({string.Join(", ", r.Placed.ConvertAll(p => p.Demand.ItemId + "@" + p.Chest))}), {r.Leftovers.Count} on the ground.");
        return r.Placed.Count + r.Leftovers.Count > 0;
    }

    // ---------------- item drops (§101.1 ItemDropper) ----------------

    private readonly IItemDropper dropper;

    // 떨어뜨릴 자리를 정하는 데 쓰는 방장 정보(이 클래스의 비공개 기록을 읽기 전용으로만 내준다).
    private sealed class DropContext : IDropContext
    {
        private readonly EscapeAuthority a;
        public DropContext(EscapeAuthority authority) => a = authority;
        public bool TryLastPosition(int actor, out Vector3 at) => a.lastPositions.TryGetValue(actor, out at);
        public bool TryTakeoff(int actor, out Vector3 at) => a.takeoffPositions.TryGetValue(actor, out at);
        public Vector3 Fallback() => a.manager.FallbackDropPoint(a.rng.Next());
        public float Reach => PickUpReach;
    }

    // ---------------- setup ----------------

    // 판이 시작될 때 한 번(방장). 건물 재료·활성 건물·로켓 자리·상자·아이템·AI를 정한다.
    public void Initialize(int chestAnchorCount)
    {
        var s = new EscapeState();
        int players = Net.Session.InRoom ? NetPlayer.Count : 1;
        int monsters = Mathf.Max(0, RoomState.PresentMonsterCount()); // §105 M4: 방에 있는 술래만(나간 번호를 세면 쿠키 수가 줄었다)
        int spies = RoomState.TryGetIntArray(NetKeys.SpyActorNumbers, out int[] spyActors) ? spyActors.Length : 0;
        int cookies = Mathf.Max(1, players - monsters - spies);

        // 건물: 재료 4종을 판마다 섞어 4곳에 하나씩(레시피가 고정이면 순서대로), 활성 = 쿠키 수 + 1(최대 4, §25.3 Q3)
        var materials = new List<ItemSO>();
        foreach (ItemSO m in recipe.BuildingMaterials) if (m != null) materials.Add(m);
        if (!recipe.FixedBuildingOrder) Shuffle(materials); // 간판이 재료를 말하는 건물(놀이공원)은 순서 그대로(§36)
        // §99.5 필요 = 쿠키 + 1, 재료를 받는 건물 = 필요 + 1(앞에서부터 — 맵의 5번째 건물은 4명 판에서 쉰다)
        int buildingSlots = Mathf.Min(EscapeState.BuildingCount, Mathf.Min(materials.Count, manager.BuildingCount));   // 씬에 있는 건물만
        s.RequiredBuildings = BuildingRules.Required(cookies, buildingSlots);
        int activeCount = BuildingRules.ActiveCount(s.RequiredBuildings, buildingSlots);
        var active = new HashSet<int>();
        for (int i = 0; i < activeCount; i++) active.Add(i);
        for (int i = 0; i < buildingSlots; i++)
        {
            string id = i < materials.Count ? materials[i].ItemId : string.Empty;
            s.Buildings.Add(new EscapeState.Building { MaterialId = id, Active = active.Contains(i) && id.Length > 0, ItemIndex = -1 });
        }

        // 스파이 로켓(§26.3.3): 칸마다 맵별로 정한 재료(레시피 rocketSlots). 수리키트는 칸을 50%씩 채운다. 자리는 후보 중 무작위.
        var activeIds = new HashSet<string>();
        foreach (EscapeState.Building b in s.Buildings) if (b.Active) activeIds.Add(b.MaterialId);
        // §74 P3: 칸마다 재료 하나로 확정한다 — 예전에는 칸이 레시피의 후보(사탕 숲·진저브레드 4색)를 모두 받아 다른 색이 끼워졌다.
        var takenRocket = new HashSet<string>();
        foreach (EscapeRecipeSO.RocketSlot r in recipe.RocketSlots)
        {
            var options = new List<string>();
            if (r.accepts != null)
                foreach (ItemSO a in r.accepts)
                    if (a != null && !options.Contains(a.ItemId)) options.Add(a.ItemId);
            if (options.Count == 0) continue;
            string pick = EscapeRules.PickRocketMaterial(options, takenRocket, activeIds, rng.Next());
            takenRocket.Add(pick);
            s.RocketSlots.Add(new EscapeState.Slot { Label = string.Empty, Accepts = new[] { pick }, ItemIndex = -1, Anchor = s.RocketSlots.Count });
        }
        s.RocketAnchor = manager.RocketAnchorCount > 0 ? rng.Next(manager.RocketAnchorCount) : -1;

        // §90 C8: 상자는 비어서 시작하고 여는 순간 내용을 정한다(ChestRules). 일반 = 쿠키 × 8, 스파이 = 스파이 × 8(하나에 하나씩).
        // 수리키트·해체 도구는 스파이 상자 차례로 옮겼고, 로켓 재료도 스파이 상자에서 필요한 만큼 나온다(§90.13 Q8·§90.14).
        // §103.4 구역(빵집 섬)이 있으면 구역마다 고르게 돌아가며, 없으면 예전처럼 섞기
        var regions = new List<int>();
        for (int i = 0; i < chestAnchorCount; i++) regions.Add(manager.ChestRegion(i));
        List<int> anchors = ChestRules.RoundRobinAnchors(regions, rng);
        int spyChests = Mathf.Min(spies * ChestRules.SpyChestsPerSpy, anchors.Count);
        int normalChests = Mathf.Min(cookies * ChestRules.NormalChestsPerCookie, anchors.Count - spyChests);
        for (int i = 0; i < normalChests; i++) s.Chests.Add(new EscapeState.Chest { Anchor = anchors[i], Spy = false });
        for (int i = 0; i < spyChests; i++) s.Chests.Add(new EscapeState.Chest { Anchor = anchors[normalChests + i], Spy = true });

        // AI: 쿠키·스파이 1인당 10마리를 맵에 흩어 놓는다(§25.5 L)
        foreach (NetPlayer p in RoomState.Players)
        {
            if (RoomState.IsMonster(p.ActorNumber)) continue;
            for (int k = 0; k < DecoysPerPlayer; k++)
            {
                if (!TryDecoySpot(out Vector3 at)) break;
                s.Decoys.Add(new EscapeState.Decoy { Id = s.NextId++, Owner = p.ActorNumber, Pos = at, Yaw = (float)(rng.NextDouble() * 360.0) });
            }
        }

        State = s;
        DealChests(essentialOnly: false, notify: false);   // §103.2 필요한 재료·부품·도구를 무작위 상자에 미리
        Commit();
        Debug.Log($"[EscapeAuthority] Initialized {recipe.MapName}: cookies={cookies} spies={spies} buildings={Summary(s)} chests={s.Chests.Count} " +
                  $"items={s.Items.Count} rocketSpot={s.RocketAnchor} decoys={s.Decoys.Count}");
    }

    // 활성 건물 수(순수 계산, §25.3 Q3): 쿠키 수 + 1, 최대 buildings.
    public static int ActiveBuildingsFor(int cookies, int buildings) => Mathf.Clamp(cookies + 1, 1, Mathf.Max(1, buildings));

    private bool TryDecoySpot(out Vector3 at)
    {
        for (int i = 0; i < DecoyPlaceAttempts; i++)
            if (manager.TryRandomMapPoint(rng, out at)) return true;
        at = default;
        return false;
    }

    private static string Summary(EscapeState s)
    {
        var parts = new List<string>();
        foreach (EscapeState.Building b in s.Buildings) parts.Add((b.Active ? "" : "-") + b.MaterialId);
        return string.Join(",", parts);
    }

    private EscapeState.Item NewItem(ItemSO item) => new EscapeState.Item { Id = item.ItemId, Charges = item.IsTool ? item.Tool.Charges : 0 };

    // private ItemSO PickWeighted(IReadOnlyList<ItemSO> items, IReadOnlyList<int> weights)
    // {
    //     if (items == null || items.Count == 0) return null;
    //     int total = 0;
    //     for (int i = 0; i < items.Count; i++) total += WeightAt(weights, i);
    //     if (total <= 0) return items[rng.Next(items.Count)];
    //     int roll = rng.Next(total);
    //     for (int i = 0; i < items.Count; i++)
    //     {
    //         roll -= WeightAt(weights, i);
    //         if (roll < 0) return items[i];
    //     }
    //     return items[items.Count - 1];
    // }
    // §89.25 except(레시피)가 뺀 아이템은 무게 0으로 본다. 남은 무게가 없으면 아무것도 고르지 않는다(예전처럼 아무거나 고르면 뺀 아이템이 나올 수 있다).
    private ItemSO PickWeighted(IReadOnlyList<ItemSO> items, IReadOnlyList<int> weights, EscapeRecipeSO except = null)
    {
        if (items == null || items.Count == 0) return null;
        int total = 0;
        for (int i = 0; i < items.Count; i++) total += WeightOf(items, weights, i, except);
        if (total <= 0) return except == null ? items[rng.Next(items.Count)] : null;
        int roll = rng.Next(total);
        for (int i = 0; i < items.Count; i++)
        {
            roll -= WeightOf(items, weights, i, except);
            if (roll < 0) return items[i];
        }
        return null;
    }

    // private static int WeightOf(IReadOnlyList<ItemSO> items, IReadOnlyList<int> weights, int i, EscapeRecipeSO except) =>
    //     except != null && except.Excludes(items[i]) ? 0 : WeightAt(weights, i);
    // §90 P5 다른 맵 전용 아이템(패러글라이더 = Heaven Of Bakery)도 무게 0.
    private static int WeightOf(IReadOnlyList<ItemSO> items, IReadOnlyList<int> weights, int i, EscapeRecipeSO except) =>
        except != null && (except.Excludes(items[i]) || (EscapeCatalogSO.Current != null && EscapeCatalogSO.Current.IsExclusiveElsewhere(items[i], except))) ? 0 : WeightAt(weights, i);

    // §89.25 이 맵(레시피)에서 뺀 아이템인지 — 개발용 아이템 주기(OfflineModeBootstrap)가 건너뛴다.
    public bool ExcludesItem(string itemId) => recipe != null && recipe.Excludes(itemId);

    private static int WeightAt(IReadOnlyList<int> weights, int i) => weights != null && i < weights.Count ? Mathf.Max(0, weights[i]) : 1;

    // 방장이 바뀌었을 때 Room Prop의 상태를 이어받는다.
    public void Adopt(EscapeState current)
    {
        State = current?.Clone();
        launchRequested = RoomState.TryGetDouble(NetKeys.SpyEscapedAt, out _);
        witchTimerRequested = RoomState.TryGetDouble(NetKeys.TimeAttackEndTime, out _);
    }

    // 모든 클라이언트가 일정 간격으로(EscapeManager): 요청 거리 검사와 나간 사람의 아이템을 떨어뜨릴 위치를 기억해 둔다.
    // 방장이 아닐 때도 기록해 두어, 방장이 된 첫 순간에 "위치를 모르면 통과"하는 틈이 없다(F-10).
    // 방장은 쿠키의 이동이 가능한 속도인지도 본다(S-15) — 호박마차 순간이동·모자 비행은 제외.
    public void TrackPositions()
    {
        float now = Time.realtimeSinceStartup;
        bool judge = Net.Session.IsHost;
        foreach (IGameCharacter c in CharacterRegistry.All)
        {
            if (!CharacterRegistry.IsAlive(c) || c.View == null || c.View.Owner == null) continue;
            int actor = c.View.Owner.ActorNumber;
            Vector3 pos = c.gameObject.transform.position;
            bool exempt = (moveExemptUntil.TryGetValue(actor, out float until) && now < until) || (State != null && State.FlightIndex(actor) >= 0);
            if (judge && !exempt && lastPositions.TryGetValue(actor, out Vector3 prev) && lastPositionAt.TryGetValue(actor, out float prevAt))
            {
                var cookie = c as HideOrSeekPlayer;
                if (cookie != null && cookie.CurrentCarrierViewId < 0
                    && !NetSecurityRules.IsPlausibleMove(prev, pos, now - prevAt, cookie.MaxMoveSpeed * PlausibleSpeedFactor)
                    && !manager.IsNearCookieSpawn(pos) // 맵 밖으로 떨어져 스폰 자리로 돌아온 것은 정상(§26 H2)
                    && !manager.IsRoomEjectMove(prev, pos)) // 술래방에서 문 밖으로 내보내진 것도 정상(§28.15 E1)
                {
                    suspectUntil[actor] = now + SuspectSeconds;
                    Debug.LogWarning($"[NetGuard] Actor {actor} moved {Vector3.Distance(prev, pos):F1} m in {now - prevAt:F2}s — escape requests ignored for {SuspectSeconds}s.");
                }
            }
            if (judge && c is HideOrSeekPlayer runner && lastPositions.TryGetValue(actor, out Vector3 before) && lastPositionAt.TryGetValue(actor, out float beforeAt))
                WatchStamina(actor, runner, before, pos, now - beforeAt, exempt);
            if (judge && c is HideOrSeekPlayer faller) JudgeSkyFall(actor, faller, pos, now, exempt);   // §90 P5
            lastPositions[actor] = pos;
            lastPositionAt[actor] = now;
        }
    }

    // 방장 추정 검사(§46.3 ST4): 수평 속도로 달렸는지 추정해 같은 스태미나 규칙을 돌리고, 지쳤어야 할 때 계속 달리면 경고 로그만 남긴다.
    private void WatchStamina(int actor, HideOrSeekPlayer cookie, Vector3 from, Vector3 to, float dt, bool exempt)
    {
        if (dt <= 0.05f || dt > 1f) return;
        if (!staminaWatch.TryGetValue(actor, out StaminaWatch watch)) staminaWatch[actor] = watch = new StaminaWatch(GameSettings.Current.Stamina);
        Vector3 d = to - from;
        d.y = 0f;
        float speed = d.magnitude / dt;
        bool skip = exempt || cookie.CurrentCarrierViewId >= 0 || cookie.IsMovementLocked;
        if (watch.Observe(dt, skip ? 0f : speed, cookie.WalkSpeed * cookie.SpeedBoost, Time.realtimeSinceStartup))
            Debug.LogWarning($"[NetGuard] Actor {actor} kept running {watch.OverrunSeconds:F1}s past the stamina limit (speed {speed:F1} m/s).");
    }

    // ---------------- §90 P5 하늘 섬 낙하·패러글라이더 ----------------

    private readonly Dictionary<int, float> groundY = new Dictionary<int, float>();
    private readonly Dictionary<int, Vector3> groundPos = new Dictionary<int, Vector3>();
    private readonly Dictionary<int, float> fallSampleY = new Dictionary<int, float>();
    private readonly Dictionary<int, float> fallSampleAt = new Dictionary<int, float>();
    private readonly HashSet<int> fallJudged = new HashSet<int>();

    private bool MapHasSkyFall => recipe != null && SkyFallRules.MapHasSkyFall(recipe.MapName);

    private void JudgeSkyFall(int actor, HideOrSeekPlayer cookie, Vector3 pos, float now, bool exempt)
    {
        if (!MapHasSkyFall || State == null || RoomState.IsMonster(actor)) return;
        float vy = 0f;
        if (fallSampleY.TryGetValue(actor, out float py) && fallSampleAt.TryGetValue(actor, out float pt) && now - pt > 0.01f) vy = (pos.y - py) / (now - pt);
        fallSampleY[actor] = pos.y;
        fallSampleAt[actor] = now;
        bool gliding = State.GlideIndex(actor) >= 0;
        bool skip = exempt || gliding || cookie.CurrentCarrierViewId >= 0 || EscapeManager.IsRidingVehicle(actor) || manager.IsNearCookieSpawn(pos)
                    || State.HasLeftMap(actor) || cookie.IsBroken;
        float last = groundY.TryGetValue(actor, out float g) ? g : pos.y;
        float next = SkyFallRules.UpdateGroundY(last, pos.y, vy, skip);
        if (next == pos.y && !skip && vy > -SkyFallRules.FallSpeed && OnGround(pos)) groundPos[actor] = pos;   // R2 마지막으로 디딘 자리(§104: 발밑에 땅이 있을 때만 — 가장자리에서 막 떨어지기 시작한 허공 자리를 적으면 아이템이 공중에 떴다)
        groundY[actor] = next;
        if (skip || fallJudged.Contains(actor)) return;
        if (!SkyFallRules.Dies(true, next, pos.y, gliding)) return;
        NetPlayer p = FindPlayer(actor);
        if (p == null || RoomState.IsBroken(p)) return;
        fallJudged.Add(actor);
        AuthorityProps.SetPlayer(p.ActorNumber, new NetProps { { NetKeys.HitCount, 2 }, { NetKeys.DeathCause, (int)DeathCause.Fall } });
        Debug.Log($"[EscapeAuthority] Actor {actor} fell {next - pos.y:F1} m without a paraglider — broken (Fall).");
    }

    public const float GroundProbe = 0.8f;
    private static bool OnGround(Vector3 pos) => Physics.Raycast(pos + Vector3.up * 0.3f, Vector3.down, 0.3f + GroundProbe, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

    // R2: 떨어져 부서졌거나 활공 중 잡히면 들고 있던 것은 마지막으로 디딘 땅에(없으면 지금 자리 → SafeGroundPoint).
    private Vector3 DropPointFor(NetPlayer player, Vector3 fallback)
    {
        int actor = player.ActorNumber;
        bool fell = RoomState.TryGetPlayerInt(player, NetKeys.DeathCause, out int cause) && cause == (int)DeathCause.Fall;
        bool glided = State != null && State.GlideIndex(actor) >= 0;
        return (fell || glided) && groundPos.TryGetValue(actor, out Vector3 g) ? g : fallback;
    }

    // §91 본인 화면이 "허공으로 떨어졌다"고 알렸다 — 방장의 위치 기록도 1층 바닥보다 12 m 넘게 아래면 부서짐(DeathCause.Fall).
    private void FellFromSky(int actor)
    {
        if (!MapHasSkyFall || State == null || RoomState.IsMonster(actor) || !IsActiveEscaper(actor) || fallJudged.Contains(actor)) return;
        if (State.GlideIndex(actor) >= 0) return;
        if (!lastPositions.TryGetValue(actor, out Vector3 at) || at.y > SkyFallRules.FloorY - SkyFallRules.LethalDrop) return;
        NetPlayer p = FindPlayer(actor);
        if (p == null || RoomState.IsBroken(p)) return;
        fallJudged.Add(actor);
        AuthorityProps.SetPlayer(p.ActorNumber, new NetProps { { NetKeys.HitCount, 2 }, { NetKeys.DeathCause, (int)DeathCause.Fall } });
        Debug.Log($"[EscapeAuthority] Actor {actor} fell into the void at y={at.y:F1} — broken (Fall).");
    }

    private bool GlideOpen(int actor, int invSlot)
    {
        if (!IsActiveEscaper(actor) || State.GlideIndex(actor) >= 0 || State.FlightIndex(actor) >= 0) return false;
        int item = State.HeldItemAt(actor, invSlot);
        ItemSO def = item >= 0 ? catalog.Find(State.Items[item].Id) : null;
        if (def == null || !def.IsTool || def.Tool.Kind != ToolKind.Paraglider) return false;
        UseUpTool(item);   // 1회용(펴면 없어진다)
        State.Glides.Add(new EscapeState.Glide { Actor = actor, At = Net.Clock.Time });
        return true;
    }

    private bool GlideClose(int actor)
    {
        int g = State.GlideIndex(actor);
        if (g < 0) return false;
        State.Glides.RemoveAt(g);
        if (lastPositions.TryGetValue(actor, out Vector3 at)) { groundY[actor] = at.y; fallSampleY[actor] = at.y; }   // 내려선 높이부터 다시 잰다
        return true;
    }

    private bool IsSuspect(int actor) => suspectUntil.TryGetValue(actor, out float until) && Time.realtimeSinceStartup < until;

    // ---------------- master tick ----------------

    // 방장 화면에서 매 프레임(EscapeManager): 다 찬 수리 마무리, 수리하던 사람이 사라진 건물 정리, 무지개 상자 등장, 지난 폭탄 정리, 녹음기 AI 걷기 끝.
    public void Tick()
    {
        if (State == null) return;
        double now = Net.Clock.Time;
        bool changed = false;

        for (int b = 0; b < State.Buildings.Count; b++)
        {
            EscapeState.Building building = State.Buildings[b];
            if (building.Repairer == 0 || building.Repaired) continue;
            int actor = building.Repairer;
            bool stillThere = IsActiveEscaper(actor) && HeldMaterialFor(actor, b) >= 0;
            if (!stillThere) { StopRepair(b, now); changed = true; continue; }
            if (building.ProgressAtTime(now) >= 1f) { CompleteRepair(b, now); changed = true; }
        }

        if (State.RainbowAnchor < 0 && manager.RainbowAnchorCount > 0 && WitchTimerFlowing(now))
        {
            State.RainbowAnchor = rng.Next(manager.RainbowAnchorCount);
            State.Rainbow = RainbowState.Closed;
            State.RainbowHits = 0;   // §110 W 새 상자는 금 없음
            Notice(EscapeNoticeKind.RainbowAppeared, null);
            changed = true;
        }

        for (int i = State.Bombs.Count - 1; i >= 0; i--)
        {
            EscapeState.Bomb bomb = State.Bombs[i];
            if (bomb.Caged && SirenCage.ShouldRelease(bomb.Mash, bomb.CagedAt, now)) // 사이렌 철창: 시간이 다 되면 저절로 풀림(§68 GP5)
            {
                bomb.Spent = true;
                bomb.SpentAt = now;
                State.Bombs[i] = bomb;
                changed = true;
                continue;
            }
            if (bomb.Spent && now >= bomb.SpentAt + BombCooldownNow) { State.Bombs.RemoveAt(i); changed = true; }
        }

        // 호박 마차(§68.7): 타지 않고 IdleSeconds가 지났거나, 탄 뒤 도착이 끝났거나, 주인이 더는 뛰지 않으면 지운다
        for (int i = State.Carriages.Count - 1; i >= 0; i--)
        {
            EscapeState.Carriage c = State.Carriages[i];
            bool done = c.Boarded ? now >= c.BoardAt + PumpkinCarriageRules.RemoveAt : now >= c.SummonedAt + PumpkinCarriageRules.IdleSeconds;
            if (done || (!IsActiveEscaper(c.Owner) && !(c.Boarded && now < c.BoardAt + PumpkinCarriageRules.TeleportAt))) { State.Carriages.RemoveAt(i); changed = true; }
        }

        // 콜라 대포(§68.9): 타지 않고 IdleSeconds가 지났거나, 착지가 끝났거나, 주인이 타기 전에 더는 뛰지 않으면 지운다
        for (int i = State.Cannons.Count - 1; i >= 0; i--)
        {
            EscapeState.Cannon c = State.Cannons[i];
            if (c.IsSky) { if (now >= SkyCannonRules.ReleaseAt(c)) { State.Cannons.RemoveAt(i); changed = true; } continue; } // §89.24 하늘 대포: 착지 + 쿨다운 2초까지 남긴다(Busy)
            bool done = c.Boarded ? now >= c.BoardAt + ColaCannonRules.LandAt(c.Flight) + ColaCannonRules.LandGrace : now >= c.SummonedAt + ColaCannonRules.IdleSeconds;
            if (done || (!IsActiveEscaper(c.Owner) && !(c.Boarded && now < c.BoardAt + ColaCannonRules.LandAt(c.Flight)))) { State.Cannons.RemoveAt(i); changed = true; }
        }

        changed |= TickGum(now);   // §90 G6
        changed |= State.Warps.RemoveAll(w => now >= MonsterWarpRules.RemoveAt(w)) > 0;   // §90 T2

        // 괴물에게 잡힌 AI: 잡는 동작이 끝나면 지운다(§26 R10)
        for (int i = State.Decoys.Count - 1; i >= 0; i--)
            if (State.Decoys[i].Caught && now >= State.Decoys[i].CaughtAt + DecoyCatchSeconds) { State.Decoys.RemoveAt(i); changed = true; }

        if (Time.realtimeSinceStartup >= nextMaterialCheck)
        {
            nextMaterialCheck = Time.realtimeSinceStartup + MaterialCheckSeconds;
            changed |= TickChestReset(now);   // §90 C8
            changed |= idleReturner.Tick(State, this, Net.Clock.Time); // §110 R 1분 동안 안 주운 것은 상자로(먼저 — 그 뒤 안전장치)
            changed |= RestoreMissingMaterials();
        }

        if (changed) Commit();
    }

    // 마녀 타이머가 흐르기 시작했는지(등장 연출이 끝난 뒤, §25 결정 1).
    private static bool WitchTimerFlowing(double now) =>
        WitchTimeline.Mode == WitchMode.TimeAttack && WitchTimeline.TryGetAppearAt(out double appearAt)
        && now >= WitchTimeline.WalkStart(appearAt);

    // ---------------- D: 재료 안전장치(§26 R1·§26.3.3) ----------------

    // 수리 안 된 건물의 재료가 쿠키 손이 닿는 곳(일반 상자·바닥·쿠키 손)에 하나도 없으면, 그리고 로켓에 아직 필요한 재료가
    // 스파이 손이 닿는 곳(상자·바닥·스파이 손)에 하나도 없으면 빈 상자에 새로 만든다. 건물·로켓에 들어간 것, 없어진 것은 세지 않는다.
    // §103.2 기다리지 않고 즉시: 탈출에 필요한 것이 닿는 곳(닫힌 상자 포함) 어디에도 없으면 닫힌 빈 상자 중 무작위에(없으면 바닥).
    private bool RestoreMissingMaterials() => DealChests(essentialOnly: true, notify: true);

    private int CountReachable(string itemId, bool forSpy)
    {
        int n = 0;
        foreach (EscapeState.Item it in State.Items)
        {
            if (it.Id != itemId) continue;
            switch (it.Loc)
            {
                case ItemLocation.Chest:
                    if (it.A >= 0 && it.A < State.Chests.Count && (forSpy || !State.Chests[it.A].Spy)) n++;
                    break;
                case ItemLocation.Ground:
                    // if (manager.IsReachableGround(it.Pos)) n++;
                    n++;   // §110 R 닿지 않는 곳에 있어도 1분 뒤 상자로 돌아온다 — 새로 만들지 않는다
                    break;
                case ItemLocation.Held:
                    // if (IsActiveEscaper(it.A) && RoomState.IsSpy(it.A) == forSpy) n++; // 상대 편이 든 것은 세지 않는다(§26.3.3)
                    if (holderRule.Counts(it.A, forSpy)) n++;   // §110 M 판에 남은 사람이 든 것은 편과 상관없이 "있음"(쥐고 버티기 = 의도)
                    break;
            }
        }
        return n;
    }

    private IMaterialHolderRule holderRuleField;
    private IMaterialHolderRule holderRule => holderRuleField ??= new AnyActivePlayer(IsActiveEscaper);

    private bool SpyStillPlaying()
    {
        if (!RoomState.TryGetIntArray(NetKeys.SpyActorNumbers, out int[] spies)) return false;
        foreach (int spy in spies) if (IsActiveEscaper(spy)) return true;
        return false;
    }

    private bool CreateMaterial(string itemId, bool spyChest, bool notify = true)
    {
        ItemSO def = catalog.Find(itemId);
        if (def == null) return false;
        State.Items.Add(NewItem(def));
        int item = State.Items.Count - 1;
        int chest = spyChest ? PickEmptyChest(spy: true) : -1;
        if (chest >= 0)
        {
            EscapeState.Chest ch = State.Chests[chest];
            ch.Opened = false;
            ch.Filled = true;   // §90 C8 이 재료가 내용
            State.Chests[chest] = ch;
            EscapeState.Item it = State.Items[item];
            it.Loc = ItemLocation.Chest;
            it.A = chest;
            State.Items[item] = it;
        }
        else if (!spyChest)
        {
            // RespawnInEmptyChest(item);
            // §90.14 R1 닫힌 상자가 없으면(모두 열림) 그 건물 옆 바닥에 바로 놓는다
            int b = BuildingOf(itemId);
            EscapeState.Item it = State.Items[item];
            it.Loc = ItemLocation.Ground;
            it.Pos = manager.DropPointNear(manager.BuildingRepairPoint(b >= 0 ? b : rng.Next(Mathf.Max(1, State.Buildings.Count))), rng.Next());
            State.Items[item] = it;
        }
        else
        {
            RespawnInEmptyChest(item);
        }
        if (!spyChest && notify && BuildingOf(itemId) >= 0) SendDelayedNoticeToCookies(new object[] { (byte)EscapeNoticeKind.MaterialRestored, itemId, item, Net.Clock.Time });
        Debug.Log($"[EscapeAuthority] Material safety net: {itemId} was nowhere reachable — created again ({(spyChest ? "spy" : "cookie")}).");
        return true;
    }

    private int BuildingOf(string materialId)
    {
        for (int b = 0; b < State.Buildings.Count; b++) if (State.Buildings[b].MaterialId == materialId) return b;
        return -1;
    }

    // ---------------- §110 R IChestRoom(1분 규칙·탈출 즉시) ----------------
    private IdleItemReturner idleReturnerField;
    private IdleItemReturner idleReturner => idleReturnerField ??= new IdleItemReturner(IsSpySideItem,
        id => catalog.HeliHat != null && id == catalog.HeliHat.ItemId);   // 헬리콥터 모자는 그 자리에(사용자 결정)

    // 스파이 쪽 아이템: 로켓 재료·수리키트·해체 도구·스파이 도구
    public bool IsSpySideItem(string id)
    {
        if (string.IsNullOrEmpty(id) || State == null) return false;
        if (catalog.RepairKit != null && id == catalog.RepairKit.ItemId) return true;
        if (catalog.DismantleTool != null && id == catalog.DismantleTool.ItemId) return true;
        foreach (ItemSO t in catalog.SpyRandomTools) if (t != null && t.ItemId == id) return true;
        foreach (EscapeState.Slot slot in State.RocketSlots) if (slot.Allows(id)) return true;
        return false;
    }

    // ---------------- §110 R 상자 위 쌓기 + IChestRoom ----------------
    public const float StackStep = 0.9f;        // 한 상자 위에 여러 개가 뜨면 이 간격으로 위로 쌓는다
    private const float StackColumnRadius = 0.6f;
    private const int MaxStack = 12;

    // 이 자리가 어떤 상자 위 쌓는 기둥 안이면 그 상자(뚜껑 위 ChestShowHeight부터 위로)
    public int ChestUnder(Vector3 pos)
    {
        for (int c = 0; c < State.Chests.Count; c++)
        {
            Vector3 d = pos - manager.ChestPosition(State.Chests[c].Anchor);
            float dy = d.y; d.y = 0f;
            if (d.magnitude <= StackColumnRadius && dy > ChestShowHeight - 0.4f && dy < ChestShowHeight + StackStep * MaxStack) return c;
        }
        return -1;
    }

    public bool IsOpened(int chest) => chest >= 0 && chest < State.Chests.Count && State.Chests[chest].Opened;

    // 상자 위에 떠 있는 물품들(아래부터)
    public List<int> ItemsOnChest(int chest)
    {
        var list = new List<int>();
        for (int i = 0; i < State.Items.Count; i++)
            if (State.Items[i].Loc == ItemLocation.Ground && ChestUnder(State.Items[i].Pos) == chest) list.Add(i);
        list.Sort((a, b) => State.Items[a].Pos.y.CompareTo(State.Items[b].Pos.y));
        return list;
    }

    public bool CanTakeIn(int chest, int exceptItem)
    {
        if (!IsOpened(chest) || State.ItemInChest(chest) >= 0) return false;
        foreach (int i in ItemsOnChest(chest)) if (i != exceptItem) return false;   // 자기 물품이 위에 떠 있으면 차 있음
        return true;
    }

    public int NearestOpenChest(bool spy, Vector3 from, int exceptItem)
    {
        int best = -1; float bestD = float.MaxValue;
        for (int c = 0; c < State.Chests.Count; c++)
        {
            if (State.Chests[c].Spy != spy || !CanTakeIn(c, exceptItem)) continue;
            float d = (manager.ChestPosition(State.Chests[c].Anchor) - from).sqrMagnitude;
            if (d < bestD) { bestD = d; best = c; }
        }
        return best;
    }

    // 띄울 닫힌 상자: 위가 빈 것 중 무작위 → 없으면 가장 적게 쌓인 닫힌 상자 → 닫힌 상자가 없으면 가장 적게 쌓인 같은 종류 상자
    public int PickClosedChest(bool spy)
    {
        var empty = new List<int>(); int least = -1, leastN = int.MaxValue, anyLeast = -1, anyN = int.MaxValue;
        for (int c = 0; c < State.Chests.Count; c++)
        {
            if (State.Chests[c].Spy != spy) continue;
            int n = ItemsOnChest(c).Count;
            if (n < anyN) { anyN = n; anyLeast = c; }
            if (State.Chests[c].Opened) continue;
            if (n == 0) empty.Add(c);
            if (n < leastN) { leastN = n; least = c; }
        }
        if (empty.Count > 0) return empty[rng.Next(empty.Count)];
        return least >= 0 ? least : anyLeast;
    }

    // 위에 쌓는다(맨 위). 닫힌 상자 위면 주울 때까지 그대로(시간 0).
    public void ParkOnChest(int item, int chest)
    {
        int from = State.Items[item].Loc == ItemLocation.Ground ? ChestUnder(State.Items[item].Pos) : -1;
        int n = ItemsOnChest(chest).Count;
        EscapeState.Item it = State.Items[item];
        it.Loc = ItemLocation.Ground;
        it.Pos = StackPoint(chest, n);
        it.GroundAt = 0;
        State.Items[item] = it;
        if (from >= 0 && from != chest) LayoutChest(from);
    }

    private Vector3 StackPoint(int chest, int level) =>
        manager.ChestPosition(State.Chests[chest].Anchor) + Vector3.up * (ChestShowHeight + level * StackStep);

    // 상자 위를 아래부터 다시 줄 세운다(빈칸이 없게). bottomItem이 있으면 맨 아래로(방금 연 상자의 내용물).
    public void LayoutChest(int chest, int bottomItem = -1)
    {
        if (chest < 0 || chest >= State.Chests.Count) return;
        List<int> stack = ItemsOnChest(chest);
        if (bottomItem >= 0 && stack.Remove(bottomItem)) stack.Insert(0, bottomItem);
        for (int k = 0; k < stack.Count; k++)
        {
            EscapeState.Item it = State.Items[stack[k]];
            it.Pos = StackPoint(chest, k);
            State.Items[stack[k]] = it;
        }
    }

    public void PutInChest(int item, int chest)
    {
        int from = State.Items[item].Loc == ItemLocation.Ground ? ChestUnder(State.Items[item].Pos) : -1;
        EscapeState.Chest ch = State.Chests[chest];
        ch.Opened = false;
        ch.Filled = true;   // 이 아이템이 내용(열 때 새로 정하지 않음)
        State.Chests[chest] = ch;
        EscapeState.Item it = State.Items[item];
        it.Loc = ItemLocation.Chest;
        it.A = chest;
        it.GroundAt = 0;
        State.Items[item] = it;
        if (from >= 0) LayoutChest(from);   // 다른 상자 위 쌓임에서 빠졌으면 위가 내려온다
    }

    // 탈출하는 사람이 든 것을 모두 바로 상자로(§110 R — 탈출 자리는 맵 밖이라 바닥에 두면 못 줍는다)
    private void ReturnHeldToChests(int actor)
    {
        for (int i = 0; i < State.Items.Count; i++)
        {
            EscapeState.Item it = State.Items[i];
            if (it.Loc != ItemLocation.Held || it.A != actor) continue;
            if (catalog.HeliHat != null && it.Id == catalog.HeliHat.ItemId) { DropOne(i, manager.FallbackDropPoint(rng.Next())); continue; }
            if (lastPositions.TryGetValue(actor, out Vector3 at)) { it.Pos = at; State.Items[i] = it; }   // 가까운 열린 상자를 고르는 기준
            idleReturner.ReturnNow(this, i, State.Items[i]);
        }
    }

    private void DropOne(int item, Vector3 at)
    {
        EscapeState.Item it = State.Items[item];
        it.Loc = ItemLocation.Ground;
        it.Pos = manager.SafeGroundPoint(at, rng.Next());
        it.GroundAt = Net.Clock.Time;
        State.Items[item] = it;
    }

    private int PickEmptyChest(bool spy)
    {
        var pool = new List<int>();
        for (int c = 0; c < State.Chests.Count; c++)
            if (State.Chests[c].Spy == spy && State.ItemInChest(c) < 0) pool.Add(c);
        return pool.Count > 0 ? pool[rng.Next(pool.Count)] : -1;
    }

    // ---------------- requests ----------------

    // 요청별 처리기 표(AgentPlan.md 4.1). EscapeOp 하나에 처리기 하나 — Handle은 표에서 골라 넘기기만 한다.
    private readonly Dictionary<EscapeOp, IEscapeRequestHandler> handlers = new Dictionary<EscapeOp, IEscapeRequestHandler>();
    private readonly List<IPlayerScoped> playerScoped = new List<IPlayerScoped>(); // 1b·1c에서 사람별 표를 가진 처리기가 들어온다

    // 설치는 생성자에서만 한다(EscapeCoreHandlers·EscapeItemHandlers.Install → InstallLegacyHandlers). 판 도중에 더하지 않는다.
    public void Register(IEscapeRequestHandler handler)
    {
        if (handler == null) throw new System.ArgumentNullException(nameof(handler));
        if (handlers.ContainsKey(handler.Op))
            throw new System.InvalidOperationException("[EscapeAuthority] Duplicate handler for " + handler.Op);
        handlers.Add(handler.Op, handler);
        if (handler is IPlayerScoped scoped) playerScoped.Add(scoped);
    }

    public bool HasHandler(EscapeOp op) => handlers.ContainsKey(op);

    // 이 요청이 "방금 불가능한 이동을 한 사람"에게서 오면 막는지(Handle의 의심 이동 검사와 같은 값). 처리기가 없으면 true(예전 표의 default).
    public bool NeedsTrusted(EscapeOp op) => !handlers.TryGetValue(op, out IEscapeRequestHandler handler) || handler.NeedsTrustedPosition;

    // 임시 처리기 전용: 설치기(1b·1c)가 이미 맡은 요청은 건너뛴다 — 진짜 처리기를 더하면 그 요청의 임시 처리기가 저절로 빠진다.
    private void RegisterIfMissing(IEscapeRequestHandler handler)
    {
        if (!handlers.ContainsKey(handler.Op)) Register(handler);
    }

    // 나간 사람의 사람별 표를 처리기마다 비운다(AgentPlan.md 10.1 0b — OnPlayerLeft에서만. 잡힘·방장 교체 때는 그대로 둔다).
    private void ForgetPlayer(int actor)
    {
        for (int i = 0; i < playerScoped.Count; i++) playerScoped[i].Forget(actor);
    }

    // 1a단계: 예전 switch의 갈래를 그대로 임시 처리기로 감싼다(동작 변화 없음). 1b·1c에서 진짜 처리기로 하나씩 바꾼다.
    // 설치기가 먼저 돌므로 여기서는 아직 처리기가 없는 요청만 채운다(RegisterIfMissing).
    // 끝내는 요청(떼기·떨어뜨리기·폭탄 치우기)은 이동이 의심스러워도 받는다(needsTrustedPosition = false) — 받지 않으면 수리가 끝나지 않는 등 화면과 방장이 어긋난다.
    private void InstallLegacyHandlers()
    {
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.OpenChest, true, r => OpenChest(r.Sender, r.A)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.PickUp, true, r => PickUp(r.Sender, r.A)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.Drop, false, r => Drop(r.Sender, r.A, r.Pos)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.DropAll, false, r => DropAll(r.Sender, r.Pos)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.RocketInsert, true, r => RocketInsert(r.Sender, r.A)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.RocketBoard, true, r => RocketBoard(r.Sender)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.Exit, true, r => Exit(r.Sender, r.A)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.ToolUse, true, r => ToolUse(r)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.RepairBegin, true, r => RepairBegin(r.Sender, r.A, r.B)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.RepairStop, false, r => RepairStop(r.Sender, r.A, finish: false)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.RepairFinish, false, r => RepairStop(r.Sender, r.A, finish: true)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.DismantleBegin, true, r => { DismantleBegin(r.Sender, r.A); return false; }));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.Dismantle, true, r => Dismantle(r.Sender, r.A)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.RainbowOpen, true, r => RainbowOpen(r.Sender)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.RainbowBreak, true, r => RainbowBreak(r.Sender)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.RainbowHit, true, r => RainbowHit(r.Sender)));   // §110 W
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.HatFly, false, r => HatFly(r.Sender, r.A)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.HatEscape, true, r => HatEscape(r.Sender)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.PlaceBomb, true, r => PlaceBomb(r.Sender, r.Pos)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.RemoveBomb, false, r => RemoveBomb(r.Sender, r.A)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.DecoyCatch, true, r => DecoyCatch(r.Sender, r.A, r.Pos, r.B)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.SearchBomb, true, r => false)); // 옛 즉시 수색 폭탄 — 이제 던진다(EscapeOp.Throw, §70.3)
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.Throw, true, r => Throw(r)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.CageMash, true, r => CageMash(r.Sender, r.A)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.CarriageBoard, true, r => CarriageBoard(r.Sender, r.A)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.CannonBoard, true, r => CannonBoard(r.Sender, r.A, r.B)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.SkyCannonBoard, true, r => SkyCannonBoard(r.Sender, r.A)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.MonsterWarp, true, r => MonsterWarp(r.Sender, r.A)));   // §90 T2
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.GlideOpen, true, r => GlideOpen(r.Sender, r.A)));       // §90 P5
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.GlideClose, true, r => GlideClose(r.Sender)));
        RegisterIfMissing(new LegacyRequestHandler(EscapeOp.FellFromSky, true, r => { FellFromSky(r.Sender); return false; })); // §91 허공으로 떨어짐(되돌리지 않고 부서짐)
    }

    public void Handle(EscapeRequest r)
    {
        if (State == null) return;
        if (!EscapeManager.ActionsAllowed) return; // 결과가 나온 뒤 늦게 도착한 요청은 받지 않는다
        handlers.TryGetValue(r.Op, out IEscapeRequestHandler handler);
        bool needsTrusted = handler == null || handler.NeedsTrustedPosition; // NeedsTrusted(op)와 같은 값 — 이미 찾은 처리기로 한 번만 조회
        if (IsSuspect(r.Sender) && needsTrusted) // 방금 불가능한 이동을 했다(S-15) — 위치가 중요한 요청만 막는다(§26 H2)
        {
            Debug.Log($"[EscapeAuthority] {r.Op} from actor {r.Sender} ignored: suspicious move just now.");
            return;
        }
        if (handler == null) return; // 예전 switch의 default: 바뀐 것 없음
        if (handler.Handle(r)) Commit();
    }

    // ---------------- IEscapeHost (처리기가 빌려 쓰는 방장 기능 — 비공개 도우미에 그대로 넘긴다) ----------------

    EscapeCatalogSO IEscapeHost.Catalog => catalog;
    IEscapeWorld IEscapeHost.World => manager;
    bool IEscapeHost.IsActiveEscaper(int actor) => IsActiveEscaper(actor);
    bool IEscapeHost.IsNear(int actor, Vector3 target, float reach) => IsNear(actor, target, reach);
    bool IEscapeHost.TryLastPosition(int actor, out Vector3 at) => lastPositions.TryGetValue(actor, out at);
    int IEscapeHost.HeldTool(int actor, ToolKind kind) => HeldTool(actor, kind);
    void IEscapeHost.UseUpTool(int item) => UseUpTool(item);
    void IEscapeHost.Give(int actor, int item, Vector3 fallbackGround) => Give(actor, item, fallbackGround);
    EscapeRecipeSO IEscapeHost.Recipe => recipe;
    NetPlayer IEscapeHost.FindPlayer(int actor) => FindPlayer(actor);
    int IEscapeHost.NextRandom() => rng.Next();
    void IEscapeHost.NoticeTo(int actor, EscapeNoticeKind kind, string text) => NoticeTo(actor, kind, text);
    IItemDropper IEscapeHost.Dropper => dropper;
    void IEscapeHost.RememberTakeoff(int actor, Vector3 at) => takeoffPositions[actor] = at;
    bool IEscapeHost.TryTakeoff(int actor, out Vector3 at) => takeoffPositions.TryGetValue(actor, out at);
    void IEscapeHost.ForgetTakeoff(int actor) => takeoffPositions.Remove(actor);
    void IEscapeHost.ExemptMoveUntil(int actor, float realtimeUntil) => moveExemptUntil[actor] = realtimeUntil;
    bool IEscapeHost.IsMoveExempt(int actor) => moveExemptUntil.TryGetValue(actor, out float until) && Time.realtimeSinceStartup < until;
    bool IEscapeHost.ToolCoolingDown(int actor) => toolReadyAt.TryGetValue(actor, out float ready) && Time.time < ready;
    bool IEscapeHost.ToolThrowTooSoon(in EscapeRequest request, float cooldown) => ThrowTooSoon(toolInterval, toolReadyAt, request, cooldown);
    void IEscapeHost.RecordToolThrow(in EscapeRequest request)
    {
        if (request.Stamp != 0) toolInterval.Record(request.Sender, ThrowStamp(request));
    }
    void IEscapeHost.StartToolCooldown(int actor, float seconds) => toolReadyAt[actor] = Time.time + seconds;
    bool IEscapeHost.TryDecoyJailedUntil(int decoyId, out double until) => decoyJailedUntil.TryGetValue(decoyId, out until);
    void IEscapeHost.StartWitchTimerIfOthersLeft(Vector3 point) => StartWitchTimerIfOthersLeft(point);
    bool IEscapeHost.MapHasSkyFall => MapHasSkyFall;
    bool IEscapeHost.IsFallJudged(int actor) => fallJudged.Contains(actor);
    void IEscapeHost.MarkFallJudged(int actor) => fallJudged.Add(actor);
    void IEscapeHost.ResetFallSample(int actor, float y) { groundY[actor] = y; fallSampleY[actor] = y; }
    bool IEscapeHost.TryBoardSky(SkyCannonView gun, int owner, out float flight) => TryBoardSky(gun, owner, out flight);
    // ChestUnder·ItemsOnChest·LayoutChest·ApplyDecoyHits·BombCooldownNow는 원래 공개 멤버가 그대로 구현한다.

    private bool OpenChest(int actor, int chest)
    {
        if (!IsActiveEscaper(actor) || chest < 0 || chest >= State.Chests.Count) return false;
        if (State.FlightIndex(actor) >= 0) return false;                 // 모자로 나는 중에는 줍지 못한다(§26 A)
        if (GamePhaseState.Current == GamePhase.Prepare) return false;   // 준비 시간에는 상자가 없다(§26 R2)
        EscapeState.Chest c = State.Chests[chest];
        if (c.Opened) return false;
        if (c.Spy && !RoomState.IsSpy(actor)) return false; // 쿠키는 스파이 상자를 열 수 없다(D7)
        if (!IsNear(actor, manager.ChestPosition(c.Anchor), InteractReach)) return false;

        // §90 C8 열 때 내용을 정한다(이미 정했거나 다시 생긴 재료가 들어 있으면 그대로)
        if (!c.Filled && State.ItemInChest(chest) < 0) FillChest(chest, actor);
        c = State.Chests[chest];
        c.Opened = true;
        c.Filled = true;
        State.Chests[chest] = c;
        int item = State.ItemInChest(chest);
        if (item < 0) return true;
        // if (c.Spy) { Give(actor, item, manager.ChestFront(c.Anchor)); return true; } // 예전: 스파이 상자 재료는 스파이 손에 바로
        // 일반·스파이 상자 모두(§110 C): 열린 상자 위에 떠서 무엇인지 보이고, 원하면 E로 줍고 아니면 그대로 둔다 — 누구나 주울 수 있다(§69 B2, 사용자 확정)
        ShowOnChest(item, chest);
        return true;
    }

    // 열린 상자 위에 띄워 놓는다(줍기 전까지 바닥 아이템). 1분 규칙(§110 R)의 시작 시각도 여기서.
    public void ShowOnChest(int item, int chest)
    {
        EscapeState.Chest c = State.Chests[chest];
        EscapeState.Item shown = State.Items[item];
        shown.Loc = ItemLocation.Ground;
        shown.Pos = manager.ChestPosition(c.Anchor) + Vector3.up * (ChestShowHeight - 0.1f);   // 맨 아래(LayoutChest가 줄 세움)
        shown.GroundAt = Net.Clock.Time;
        State.Items[item] = shown;
        LayoutChest(chest, item);   // §110 R 사용자: 상자의 내용물은 맨 아래, 위에 맡겨져 있던 물품은 위로
    }

    // ---------------- §90 G6 껌 수류탄 ----------------

    // 방장: 껌 투사체가 터졌다(ProjectileSystem). 맞은 술래가 있으면 느려지고, 없으면 그 아래 바닥에 웅덩이(주인별 최대 4개).
    public void GumLanded(int owner, Vector3 at, int[] monsterViews)
    {
        if (State == null) return;
        double now = Net.Clock.Time;
        bool hit = false;
        foreach (int viewId in monsterViews ?? new int[0])
        {
            NetEntity v = NetEntity.Find(viewId);
            if (v == null || v.Owner == null || !RoomState.IsMonster(v.Owner.ActorNumber)) continue;
            AddSlow(v.Owner.ActorNumber, now);
            hit = true;
        }
        if (!hit)
        {
            int old = GumTrapRules.OldestToRemove(State, owner);
            if (old >= 0) State.Puddles.RemoveAt(old);
            State.Puddles.Add(new EscapeState.Puddle { Id = State.NextId++, Owner = owner, Pos = manager.SnapToGround(at + Vector3.up * 0.2f), PlacedAt = now });
        }
        Debug.Log($"[EscapeAuthority] Gum by {owner} at {at}: {(hit ? "hit monster" : "puddle")} — puddles {State.Puddles.Count}.");
        Commit();
    }

    private void AddSlow(int monster, double now)
    {
        State.Slows.RemoveAll(x => x.Actor == monster);
        State.Slows.Add(new EscapeState.Slow { Actor = monster, At = now });
    }

    // 웅덩이 밟기(술래 발 위치, 방장 화면 기준)·다 줄어든 웅덩이와 끝난 느려짐 지우기.
    private bool TickGum(double now)
    {
        bool changed = State.Slows.RemoveAll(x => now >= x.At + GumTrapRules.SlowSeconds + 0.5) > 0;
        for (int i = State.Puddles.Count - 1; i >= 0; i--)
        {
            EscapeState.Puddle p = State.Puddles[i];
            if (p.Triggered) { if (now >= p.TriggeredAt + GumTrapRules.SlowSeconds) { State.Puddles.RemoveAt(i); changed = true; } continue; }
            foreach (IGameCharacter c in CharacterRegistry.All)
            {
                if (c.Role != CharacterRole.Monster || !CharacterRegistry.IsAlive(c) || c.View == null || c.View.Owner == null) continue;
                if (!GumTrapRules.Steps(p.Pos, c.gameObject.transform.position, BodyRadius(c))) continue;
                p.TriggeredAt = now;
                p.Victim = c.View.Owner.ActorNumber;
                State.Puddles[i] = p;
                AddSlow(p.Victim, now);
                changed = true;
                break;
            }
        }
        return changed;
    }

    public static float BodyRadius(IGameCharacter c)
    {
        if (c == null) return 0.5f;
        var cap = c.gameObject.GetComponent<CapsuleCollider>();
        if (cap != null) return cap.radius * Mathf.Max(c.gameObject.transform.lossyScale.x, c.gameObject.transform.lossyScale.z);
        var cc = c.gameObject.GetComponent<CharacterController>();
        return cc != null ? cc.radius * c.gameObject.transform.lossyScale.x : 0.5f;
    }

    public static float BodyHeight(IGameCharacter c)
    {
        if (c == null) return 2f;
        var cap = c.gameObject.GetComponent<CapsuleCollider>();
        return cap != null ? cap.height * c.gameObject.transform.lossyScale.y : 2f;
    }

    // ---------------- §90 T2 술래 순간이동 ----------------

    private bool MonsterWarp(int actor, int building)
    {
        float ready = warpReadyAt.TryGetValue(actor, out float r) ? r - CooldownSlack : 0f;
        if (!MonsterWarpRules.Allows(State, actor, building, RoomState.IsMonster(actor), MonsterElevator.PhaseAllows(GamePhaseState.Current), Time.time, ready)) return false;
        warpReadyAt[actor] = Time.time + MonsterModifiers.Cooldown(MonsterWarpRules.Cooldown, State);   // §99.5
        State.Warps.Add(new EscapeState.Warp { Actor = actor, Building = (byte)building, At = Net.Clock.Time + MonsterWarpRules.Lead });
        Debug.Log($"[EscapeAuthority] Monster {actor} warps to building {building}.");
        return true;
    }

    // ---------------- §90 B3 바주카포 ----------------

    private readonly List<DestructibleUnit> blastUnits = new List<DestructibleUnit>();
    private readonly List<IGameCharacter> blastPeople = new List<IGameCharacter>();

    // 방장: 로켓이 터졌다(ProjectileSystem). 물체를 먼저 부수고(무너진 벽은 막지 않는다), 사람·AI를 판정한다. 기절 대상(ViewID)을 돌려준다(ToolHit로 별 효과).
    public int[] BazookaExplode(int monster, Vector3 at, Collider touched)
    {
        var stunned = new List<int>();
        if (State == null) return stunned.ToArray();
        double now = Net.Clock.Time;
        blastUnits.Clear();
        DestructionNet net = DestructionNet.Instance;
        if (net != null && net.Catalog != null)
        {
            if (touched != null && net.Catalog.TryGet(touched, out DestructibleUnit hitUnit) && BazookaRules.CanBreak(hitUnit)) blastUnits.Add(hitUnit);
            foreach (DestructibleUnit u in net.Catalog.Units)
                if (!blastUnits.Contains(u) && BazookaRules.PropInBlast(u, at) && BazookaRules.CanBreak(u)) blastUnits.Add(u);
            foreach (DestructibleUnit u in blastUnits) net.Break(u.Id);
        }

        GiantBrain.CollectTargets(blastPeople);
        int kills = 0;
        foreach (IGameCharacter c in blastPeople)
        {
            if (c.Role == CharacterRole.Monster || KillRules.IsShielded(c)) continue; // 보호 중이면 처치도 기절도 없음(V-04)
            Vector3 body = c.gameObject.transform.position + Vector3.up * 0.9f;
            BazookaRules.Effect e = BazookaRules.EffectAt(Vector3.Distance(at, body), Blocked(at, body));
            if (e == BazookaRules.Effect.Kill)
            {
                AuthorityProps.SetPlayer(c.View.Owner.ActorNumber, new NetProps { { NetKeys.HitCount, 2 }, { NetKeys.DeathCause, (int)DeathCause.Bazooka } });
                kills++;
            }
            else if (e == BazookaRules.Effect.Stun) stunned.Add(c.View.ViewID);
        }
        int decoys = 0;
        for (int i = State.Decoys.Count - 1; i >= 0; i--)
        {
            EscapeState.Decoy d = State.Decoys[i];
            if (d.Caught || KillRules.IsDecoyShielded(manager, d.Id, now)) continue; // 하늘 대포 비행 중인 AI도 보호(V-04)
            Vector3 body = manager.Routes.PositionOf(d, now) + Vector3.up * 0.9f;
            BazookaRules.Effect e = BazookaRules.EffectAt(Vector3.Distance(at, body), Blocked(at, body));
            if (e == BazookaRules.Effect.Kill) { d.CaughtBy = -monster; d.CaughtAt = now - DecoyCatchSeconds; State.Decoys[i] = d; decoys++; }   // 잡힌 AI처럼 바로 사라진다(다음 Tick) — §109 B1 음수 = 폭발(처형 동작 없음)
            else if (e == BazookaRules.Effect.Stun) stunned.Add(DecoyHit.ToTarget(d.Id));
        }
        Debug.Log($"[Bazooka] Actor {monster} rocket at {at}: broke {blastUnits.Count}, caught {kills} player(s) + {decoys} AI, stunned {stunned.Count}.");
        if (decoys > 0) Commit();
        return stunned.ToArray();
    }

    // 폭발 중심 → 몸 사이를 막는 것(캐릭터·AI·트리거·방금 부순 물체 제외)이 있는지.
    private bool Blocked(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        float len = d.magnitude;
        if (len < 0.3f) return false;
        foreach (RaycastHit h in Physics.RaycastAll(from, d / len, len - 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.GetComponentInParent<IGameCharacter>() != null || h.collider.GetComponentInParent<DecoyView>() != null) continue;
            if (BrokenNow(h.collider)) continue;
            return true;
        }
        return false;
    }

    private bool BrokenNow(Collider c)
    {
        DestructionNet net = DestructionNet.Instance;
        return net != null && net.Catalog != null && net.Catalog.TryGet(c, out DestructibleUnit u) && (u.Broken || blastUnits.Contains(u));
    }

    // ---------------- §90 C8 상자 내용·리셋 ----------------

    // §103.2 배정이 없는 상자만 여기로 온다 — 필요한 재료는 열 때 나오지 않는다(미리 배정됨). 일반 = 쿠키 아이템(가중치), 스파이 = 스파이 도구.
    private void FillChest(int chest, int opener)
    {
        EscapeState.Chest c = State.Chests[chest];
        string id = (c.Spy ? spyFiller : cookieFiller).Pick(State, rng);
        ItemSO def = id != null ? catalog.Find(id) : null;
        if (def == null) return;
        var e = NewItem(def);
        e.Loc = ItemLocation.Chest;
        e.A = chest;
        State.Items.Add(e);
        Debug.Log($"[EscapeAuthority] Chest {chest} ({(c.Spy ? "spy" : "normal")}) opened by {opener}: {id} (filler)");
    }

    // 상자 리셋(규칙 7): 모든 상자가 닫히고 비며, 닫힌 채 들어 있던 아이템은 없어진다 — 바로 다시 배정한다(§103.2).
    // 열린 상자 위에 떠 있던 아이템(바닥 아이템)은 그대로 둔다(§90 C8).
    private void ResetChests(string why)
    {
        for (int i = 0; i < State.Items.Count; i++)
        {
            if (State.Items[i].Loc != ItemLocation.Chest) continue;
            EscapeState.Item it = State.Items[i];
            it.Loc = ItemLocation.Gone;
            State.Items[i] = it;
        }
        for (int c = 0; c < State.Chests.Count; c++)
        {
            EscapeState.Chest ch = State.Chests[c];
            ch.Opened = false;
            ch.Filled = false;
            State.Chests[c] = ch;
        }
        State.ChestResets++;
        DealChests(essentialOnly: false, notify: false);   // §103.2 같은 순간에 다시 배정(재료가 아무 데도 없는 순간이 없다)
        SendDelayedNoticeToCookies(new object[] { (byte)EscapeNoticeKind.ChestsRefilled, string.Empty });
        Debug.Log($"[EscapeAuthority] Chests reset ({why}) — {State.Chests.Count} chests closed and empty, reset #{State.ChestResets}.");
    }

    private bool TickChestReset(double now)
    {
        bool hasHunt = RoomState.TryGetDouble(NetKeys.PrepareEndTime, out double huntStart);
        if (ChestRules.Reset8Due(State, hasHunt, huntStart, now)) { State.ChestReset8Done = true; ResetChests("8 minutes"); return true; }
        if (ChestRules.AllOpened(State, SpyStillPlaying())) { ResetChests("all opened"); return true; }
        return false;
    }

    private bool PickUp(int actor, int item)
    {
        if (!IsActiveEscaper(actor) || item < 0 || item >= State.Items.Count) return false;
        EscapeState.Item it = State.Items[item];
        if (it.Loc != ItemLocation.Ground || !IsNear(actor, it.Pos, PickUpReach) || State.FlightIndex(actor) >= 0) return false;
        int stackChest = ChestUnder(it.Pos);
        if (stackChest >= 0)
        {
            List<int> stack = ItemsOnChest(stackChest);
            if (stack.Count > 0 && stack[0] != item) { item = stack[0]; it = State.Items[item]; }   // 쌓임은 맨 아래부터 줍는다
        }
        Give(actor, item, it.Pos);
        if (stackChest >= 0) LayoutChest(stackChest);   // §110 R 아래 것을 주우면 위가 한 칸씩 내려온다
        return true;
    }

    private bool Drop(int actor, int slot, Vector3 pos) => dropper.DropOne(actor, slot, DropSites.Requested(pos));

    private bool DropAll(int actor, Vector3 pos, bool trusted = false) =>
        dropper.DropAll(actor, trusted ? DropSites.Fixed(pos) : DropSites.Requested(pos)) > 0;

    // ---------------- buildings (§25.5 E) ----------------

    // 그 건물 재료(또는 수리키트를 받는 건물이면 수리키트)를 지금 들고 있는 칸 → 아이템 번호. 없으면 -1.
    private int HeldMaterialFor(int actor, int building)
    {
        string want = State.Buildings[building].MaterialId;
        if (repairSlots.TryGetValue(actor, out int slot))
        {
            int item = State.HeldItemAt(actor, slot);
            return item >= 0 && State.Items[item].Id == want ? item : -1;
        }
        // 방장이 바뀌어 칸 기록이 없으면 그 사람이 든 맞는 재료를 찾는다(§26 H2)
        for (int s = 0; s < InventorySlots; s++)
        {
            int item = State.HeldItemAt(actor, s);
            if (item >= 0 && State.Items[item].Id == want) { repairSlots[actor] = s; return item; }
        }
        return -1;
    }

    private bool RepairBegin(int actor, int b, int invSlot)
    {
        if (!IsActiveEscaper(actor) || b < 0 || b >= State.Buildings.Count) return RejectRepair(actor, b, "not playing");
        EscapeState.Building building = State.Buildings[b];
        if (!building.Active || building.Repaired) return RejectRepair(actor, b, "already running");
        if (building.Repairer != 0 && building.Repairer != actor) return RejectRepair(actor, b, "busy"); // 한 건물에 한 사람
        if (!IsNear(actor, manager.BuildingRepairPoint(b), RepairReach)) return RejectRepair(actor, b, "too far");
        int item = State.HeldItemAt(actor, invSlot);
        if (item < 0 || State.Items[item].Id != building.MaterialId) return RejectRepair(actor, b, "wrong item"); // 맞지 않는 재료는 넣을 수 없다(스파이 포함, §25 결정 2)

        double now = Net.Clock.Time;
        building.Progress = building.ProgressAtTime(now);
        building.ProgressAt = now;
        building.Repairer = actor;
        State.Buildings[b] = building;
        repairSlots[actor] = invSlot;
        DetonateBombsAt(b, actor, now);
        return true;
    }

    // 수리 시작을 받지 않은 이유를 남긴다(§26 H2 — "게이지가 안 찬다" 원인 확인용).
    private static bool RejectRepair(int actor, int b, string reason)
    {
        Debug.Log($"[EscapeAuthority] RepairBegin from actor {actor} on building {b} rejected: {reason}.");
        return false;
    }

    private bool RepairStop(int actor, int b, bool finish)
    {
        if (b < 0 || b >= State.Buildings.Count) return false;
        EscapeState.Building building = State.Buildings[b];
        if (building.Repairer != actor || building.Repaired) return false;
        double now = Net.Clock.Time;
        float progress = building.ProgressAtTime(now);
        // 누르는 사람 화면에서 다 찼다(finish) — 방장 계산이 왕복 지연만큼 늦을 수 있어 여유를 둔다. 떼기만 했으면 지금 값에서 멈춘다.
        if (progress >= 1f - (finish ? RepairFinishTolerance : 0f) && HeldMaterialFor(actor, b) >= 0)
        {
            CompleteRepair(b, now);
            return true;
        }
        StopRepair(b, now);
        return true;
    }

    private void StopRepair(int b, double now)
    {
        EscapeState.Building building = State.Buildings[b];
        building.Progress = building.ProgressAtTime(now);
        building.ProgressAt = now;
        repairSlots.Remove(building.Repairer);
        building.Repairer = 0;
        State.Buildings[b] = building;
    }

    private void CompleteRepair(int b, double now)
    {
        EscapeState.Building building = State.Buildings[b];
        int actor = building.Repairer;
        int item = HeldMaterialFor(actor, b);
        repairSlots.Remove(actor);
        building.Repairer = 0;
        building.Progress = 1f;
        building.ProgressAt = now;
        if (item >= 0)
        {
            EscapeState.Item it = State.Items[item];
            it.Loc = ItemLocation.Device;
            it.A = b;
            State.Items[item] = it;
            building.ItemIndex = item;
        }
        State.Buildings[b] = building;
        if (item < 0) { StopRepair(b, now); return; }
        Notice(EscapeNoticeKind.BuildingRepaired, building.MaterialId);
        State.MaxRepairedCount = Mathf.Max(State.MaxRepairedCount, State.RepairedCount);   // §99.3 지옥 정도(내려가지 않음)
        if (State.RageSince <= 0 && BuildingRules.ReachedLastOne(State))                     // §99.5 마지막 재료 하나 남음 — 술래 강화(그 판 끝까지)
        {
            State.RageSince = now;
            Notice(EscapeNoticeKind.MonsterRage, null);
        }
        if (BuildingRules.ExitsShouldOpen(State) && !State.AnyExitOpen) OpenExits(now);   // §99.5 필요한 수만 넣으면 열림
    }

    // 모든 건물이 가동됐다: 탈출구 4개 중 2개를 무작위로 연다. 맵의 AI는 이 순간 모두 사라진다(§25.3 Q1).
    private void OpenExits(double now)
    {
        var exits = new List<int>();
        for (int i = 0; i < Mathf.Min(EscapeState.ExitCount, manager.ExitCount); i++) exits.Add(i);
        Shuffle(exits);
        byte mask = 0;
        for (int i = 0; i < 2 && i < exits.Count; i++) mask |= (byte)(1 << exits[i]);
        State.OpenExits = mask;
        State.ExitsOpenedAt = now;
        State.Decoys.Clear();
        Notice(EscapeNoticeKind.ExitsOpened, null);
        Debug.Log($"[EscapeAuthority] All buildings running: exits {mask} open, decoys cleared.");
    }

    // 스파이 해체 도구(§25.3 Q8): 누르기 시작한 건물·시각을 기억해 둔다.
    private void DismantleBegin(int actor, int b)
    {
        if (!CanDismantle(actor, b)) return;
        dismantleStarts[actor] = new HoldStart { Target = b, At = Time.realtimeSinceStartup };
    }

    private bool CanDismantle(int actor, int b)
    {
        if (!RoomState.IsSpy(actor) || !IsActiveEscaper(actor) || b < 0 || b >= State.Buildings.Count) return false;
        EscapeState.Building building = State.Buildings[b];
        if (!building.Active || building.ItemIndex < 0 || State.AnyExitOpen) return false; // 탈출구가 열린 뒤에는 뺄 수 없다
        if (HoldsTwoHanded(actor)) return false; // 두 손으로 무언가를 들고 있으면 해체할 수 없다(뺀 재료를 받을 손이 없다, §26 R15)
        return HeldTool(actor, ToolKind.Dismantle) >= 0 && IsNear(actor, manager.BuildingRepairPoint(b), RepairReach);
    }

    // 같은 건물을 DismantleSeconds(여유 포함) 이상 누르고 있었는지(순수 계산, 시험용).
    public static bool HeldLongEnough(float startedAt, float now, float seconds) => now - startedAt >= seconds - HoldTolerance;

    private bool Dismantle(int actor, int b)
    {
        if (!CanDismantle(actor, b)) return false;
        if (!dismantleStarts.TryGetValue(actor, out HoldStart started) || started.Target != b
            || !HeldLongEnough(started.At, Time.realtimeSinceStartup, EscapeState.DismantleSeconds)) return false;
        dismantleStarts.Remove(actor);

        EscapeState.Building building = State.Buildings[b];
        int item = building.ItemIndex;
        building.ItemIndex = -1;
        building.Progress = 0f;
        building.ProgressAt = Net.Clock.Time;
        State.Buildings[b] = building;
        UseUpTool(HeldTool(actor, ToolKind.Dismantle)); // 먼저 도구를 써서 칸을 비운다
        Give(actor, item, manager.DropPointNear(manager.BuildingRepairPoint(b), rng.Next())); // 뺀 재료는 스파이 손으로(§26 R15)
        AnnounceStolen(item);
        return true;
    }

    // ---------------- exits & rocket ----------------

    // 쿠키가 열린 탈출구로 걸어 나갔다(§25.5 F). 스파이는 탈출구로 나갈 수 없다(§25.3.1 R10).
    private bool Exit(int actor, int exit)
    {
        if (RoomState.IsSpy(actor) || RoomState.IsMonster(actor) || !IsActiveEscaper(actor)) return false;
        if (!State.ExitOpen(exit) || exit >= manager.ExitCount) return false;
        Vector3 at = manager.ExitPosition(exit);
        if (!IsNear(actor, at, ExitReach)) return false;
        // DropAll(actor, at);
        ReturnHeldToChests(actor);   // §110 R 탈출하면 든 것은 바로 상자로
        State.Escaped.Add(actor);
        Debug.Log($"[EscapeAuthority] Actor {actor} escaped through exit {exit}.");
        StartWitchTimerIfOthersLeft(at);
        return true;
    }

    private bool RocketInsert(int actor, int invSlot)
    {
        if (!RoomState.IsSpy(actor) || !IsActiveEscaper(actor) || !IsNear(actor, manager.RocketPosition, InteractReach)) return false;
        int item = State.HeldItemAt(actor, invSlot);
        if (item < 0) return false;
        EscapeState.Item it = State.Items[item];
        if (catalog.RepairKit != null && it.Id == catalog.RepairKit.ItemId)
        {
            // 수리키트: 칸을 50%씩 채우고 없어진다(다시 생기지 않음, §26.3.3)
            if (!EscapeState.ApplyRepairKit(State.RocketSlots, slot => SpyHoldsAny(actor, slot.Accepts))) return false;
            it.Loc = ItemLocation.Gone;
            State.Items[item] = it;
            return true;
        }
        int rocketSlot = FindRocketSlotFor(it.Id);
        if (rocketSlot < 0) return false;

        EscapeState.Slot filled = State.RocketSlots[rocketSlot];
        filled.RocketFilled = true;
        State.RocketSlots[rocketSlot] = filled;

        // 로켓에 넣은 재료는 다른 상자에 다시 생긴다(§25.3.1 R4 — 쿠키 재료가 모자라지 않게). 같은 지연 뒤 알린다.
        bool onGround = RespawnInEmptyChest(item);
        AnnounceRespawn(item, onGround);
        return true;
    }

    private bool SpyHoldsAny(int actor, string[] ids)
    {
        if (ids == null) return false;
        for (int s = 0; s < InventorySlots; s++)
        {
            int item = State.HeldItemAt(actor, s);
            if (item >= 0 && System.Array.IndexOf(ids, State.Items[item].Id) >= 0) return true;
        }
        return false;
    }

    private bool RocketBoard(int actor)
    {
        if (!RoomState.IsSpy(actor) || !IsActiveEscaper(actor) || !State.RocketComplete) return false;
        if (!IsNear(actor, manager.RocketPosition, InteractReach) || HoldsTwoHanded(actor)) return false;
        // DropAll(actor, manager.RocketPosition);
        ReturnHeldToChests(actor);   // §110 R 로켓에 타면(탈출) 든 것은 바로 상자로
        State.Boarded.Add(actor);
        TryLaunchRocket();
        return true;
    }

    // 남아 있는 스파이가 모두 탔으면 로켓이 떠난다(D21). 남은 사람이 있으면 마녀 타이머가 시작된다(첫 탈출, §25.5 G).
    public void TryLaunchRocket()
    {
        if (launchRequested || State == null || State.Boarded.Count == 0 || RoomState.TryGetDouble(NetKeys.SpyEscapedAt, out _)) return;
        if (!RoomState.TryGetIntArray(NetKeys.SpyActorNumbers, out int[] spies)) return;
        foreach (int spy in spies)
        {
            NetPlayer p = FindPlayer(spy);
            if (p == null || RoomState.IsBroken(p)) continue; // 나갔거나 잡힌 스파이는 뺀다
            if (!State.Boarded.Contains(spy)) return;
        }
        launchRequested = true;
        AuthorityProps.SetRoom(new NetProps { { NetKeys.SpyEscapedAt, Net.Clock.Time } }); // 로켓 발사(연출 기준) — 늘 기록한다
        StartWitchTimerIfOthersLeft(manager.RocketPosition);
        Debug.Log("[EscapeAuthority] Rocket launched.");
    }

    private void StartWitchTimerIfOthersLeft(Vector3 point)
    {
        if (AnyoneStillPlaying()) StartWitchTimer(point);
    }

    // 마녀 타이머 시작(방장, 한 번만, §25.5 G): 앞 샷(첫 탈출 지점) 3초 → 마녀 등장 연출 10초 → 그때부터 타이머가 흐른다.
    // 안전 상한(GameRuleController)도 이것을 부른다.
    public void StartWitchTimer(Vector3 point)
    {
        if (witchTimerRequested || RoomState.TryGetDouble(NetKeys.TimeAttackEndTime, out _) || RoomState.TryGetInt(NetKeys.GameResult, out _)) return;
        witchTimerRequested = true;
        double now = Net.Clock.Time;
        double appearAt = WitchTimeline.RocketAppearAt(now);
        // 거대 괴물(§64): 이때 한 번 정한다(오프라인 개발 방은 OfflineModeBootstrap 체크박스, 그 밖에는 GiantSettings 확률 — 지금 100 %). 나오면 시작 연출이 GiantRules.IntroSeconds(마법진 3 + 걸어 나옴 2 + 포효 5.4초)만큼 길다.
        var rng = new System.Random(unchecked((int)(now * 1000)));
        GiantState giantState = default;
        bool giant = GiantBrain.RollSpawn(rng) && GiantBrain.TryPickSpawn(manager, rng, out giantState);
        var props = new NetProps
        {
            { NetKeys.FirstEscapeAt, now },
            { NetKeys.FirstEscapePoint, point },
            { NetKeys.WitchMode, (int)WitchMode.TimeAttack },
            { NetKeys.WitchAppearAt, appearAt },
            { NetKeys.TimeAttackEndTime, WitchTimeline.TimeAttackEnd(appearAt, RoomState.TimeAttackSeconds(), giant) },
        };
        if (giant)
        {
            props[NetKeys.Giant] = giantState.Encode();
            Debug.Log($"[EscapeAuthority] Giant monster will appear at {giantState.Spawn}.");
        }
        AuthorityProps.SetRoom(props);
        // 마녀 시간에는 AI가 모두 사라진다(등장 연출 전, §26 R13·Q16)
        if (State != null && State.Decoys.Count > 0)
        {
            State.Decoys.Clear();
            Notice(EscapeNoticeKind.AllDecoysGone, null);
            Commit();
        }
        Debug.Log($"[EscapeAuthority] Witch timer started at {point}.");
    }

    // ---------------- rainbow chest & hat (§25.5 H) ----------------

    private bool RainbowOpen(int actor)
    {
        if (State.Rainbow != RainbowState.Closed || !IsActiveEscaper(actor) || State.FlightIndex(actor) >= 0) return false;
        if (!IsNear(actor, manager.RainbowPosition(State.RainbowAnchor), InteractReach) || catalog.HeliHat == null) return false;
        State.Rainbow = RainbowState.Opened;
        var hat = NewItem(catalog.HeliHat);
        hat.Loc = ItemLocation.Ground;
        hat.Pos = manager.RainbowPosition(State.RainbowAnchor);
        State.Items.Add(hat);
        Give(actor, State.Items.Count - 1, hat.Pos);
        return true;
    }

    // §110 W 술래 내려찍기: 간격을 지키면 맞은 횟수 +1, RainbowHitsToBreak번이면 부서진다(금은 남음 — 술래가 바뀌어도).
    public const int RainbowHitsToBreak = 3;
    public const float RainbowHitInterval = 1.5f;   // 동작 2초 — 같은 동작의 요청이 두 번 와도 한 번만
    private double rainbowHitReadyAt;

    public static bool RainbowHitAccepted(RainbowState state, bool isMonster, bool near, double now, double readyAt) =>
        state == RainbowState.Closed && isMonster && near && now >= readyAt;

    private bool RainbowHit(int actor)
    {
        double now = Net.Clock.Time;
        if (!RainbowHitAccepted(State.Rainbow, RoomState.IsMonster(actor), IsNear(actor, manager.RainbowPosition(State.RainbowAnchor), InteractReach), now, rainbowHitReadyAt)) return false;
        rainbowHitReadyAt = now + RainbowHitInterval;
        State.RainbowHits++;
        Debug.Log($"[EscapeAuthority] Rainbow chest hit {State.RainbowHits}/{RainbowHitsToBreak} by actor {actor}.");
        if (State.RainbowHits >= RainbowHitsToBreak)
        {
            State.Rainbow = RainbowState.Broken;
            Notice(EscapeNoticeKind.RainbowBroken, null);
        }
        return true;
    }

    private bool RainbowBreak(int actor)
    {
        return false;   // §110 W 술래 E 3초 부수기는 없앴다 — 내려찍기 3번(RainbowHit)으로만 부순다
#pragma warning disable CS0162
        if (State.Rainbow != RainbowState.Closed || !RoomState.IsMonster(actor)) return false;
        if (!IsNear(actor, manager.RainbowPosition(State.RainbowAnchor), InteractReach)) return false;
        State.Rainbow = RainbowState.Broken;
        Notice(EscapeNoticeKind.RainbowBroken, null);
        return true;
#pragma warning restore CS0162
    }

    private bool HatFly(int actor, int invSlot)
    {
        if (!IsActiveEscaper(actor) || State.FlightIndex(actor) >= 0) return false;
        int item = State.HeldItemAt(actor, invSlot);
        ItemSO def = item >= 0 ? catalog.Find(State.Items[item].Id) : null;
        if (def == null || !def.IsTool || def.Tool.Kind != ToolKind.HeliHat) return false;
        if (!HatFlyRules.Allow(actor, out string why)) { Debug.Log($"[EscapeAuthority] HatFly rejected for actor {actor}: {why}."); return false; } // §110 H
        UseUpTool(item);
        if (lastPositions.TryGetValue(actor, out Vector3 takeoff)) takeoffPositions[actor] = takeoff;
        State.Flights.Add(new EscapeState.Flight { Actor = actor, StartAt = Net.Clock.Time });
        dropper.DropAll(actor, DropSites.Takeoff);   // §101.1 모자를 쓰면 들고 있던 것(재료·도구)을 모두 이륙 자리에
        return true;
    }

    // 모자로 맵 밖에 나갔다: 떠오르는 시간이 지났고, 방장 화면에서도 그 사람이 맵 경계 밖에 있어야 한다.
    private bool HatEscape(int actor)
    {
        int f = State.FlightIndex(actor);
        if (f < 0 || !IsActiveEscaper(actor)) return false;
        if (Net.Clock.Time - State.Flights[f].StartAt < HatRiseSeconds - 1f) return false;
        if (lastPositions.TryGetValue(actor, out Vector3 at) && !manager.IsOutsideMap(at, HatFlight.EscapeMargin * 0.5f)) return false;
        State.Flights.RemoveAt(f);
        State.Escaped.Add(actor);
        // 들고 있던 것은 맵 밖(40 m 위)이 아니라 이륙한 자리에 둔다(§26 A)
        DropAll(actor, takeoffPositions.TryGetValue(actor, out Vector3 takeoff) ? takeoff : manager.FallbackDropPoint(rng.Next()), trusted: true);
        takeoffPositions.Remove(actor);
        StartWitchTimerIfOthersLeft(at);
        return true;
    }

    // ---------------- monster: noise bombs, decoys (§25.5 K·L) ----------------

    private bool PlaceBomb(int actor, Vector3 pos)
    {
        if (!RoomState.IsMonster(actor) || !IsNear(actor, pos, 4f)) return false;
        if (State.BombChargesLeft(actor, BombMaxCharges, Net.Clock.Time, BombCooldownNow) <= 0) return false;
        // 재료 건물 둘레에서만(§69 F5), 이번 판에 쓰는 건물에, 재료가 꽂히지 않은 건물에, 건물당 하나(§74 P12)
        int site = manager.MaterialBuildingAt(pos, BombBuildingRadius);
        EscapeRules.BombPlace verdict = EscapeRules.CanPlaceBomb(State, site);
        if (verdict != EscapeRules.BombPlace.Ok)
        {
            NoticeTo(actor, EscapeNoticeKind.BombRejected, ((byte)verdict).ToString());
            return false;
        }
        State.Bombs.Add(new EscapeState.Bomb { Id = State.NextId++, Owner = actor, Pos = manager.SnapToGround(pos), Building = -1, Site = site });
        return true;
    }

    private bool RemoveBomb(int actor, int id)
    {
        int i = State.BombIndex(id);
        if (i < 0 || State.Bombs[i].Owner != actor || State.Bombs[i].Spent || State.Bombs[i].Caged || !IsNear(actor, State.Bombs[i].Pos, InteractReach)) return false;
        EscapeState.Bomb bomb = State.Bombs[i];
        bomb.Spent = true;
        bomb.SpentAt = Net.Clock.Time; // 치워도 같은 쿨타임(§25.3.1 R7)
        State.Bombs[i] = bomb;
        return true;
    }

    // 누군가 이 건물 수리를 시작했다: 근처에 놓인 사이렌 함정이 걸린다(§68 GP5 — 옛 소음폭탄의 기절 대신) — 사이렌·비상벨,
    // 건물 둘레가 빼빼로 철창에 갇히고(안의 사람은 연타로 부숨, SirenCage), 괴물 화면에 위치 표시.
    private void DetonateBombsAt(int building, int repairer, double now)
    {
        Vector3 point = manager.BuildingRepairPoint(building);
        for (int i = 0; i < State.Bombs.Count; i++)
        {
            EscapeState.Bomb bomb = State.Bombs[i];
            if (bomb.Spent || bomb.Caged) continue;
            if (bomb.Site >= 0 ? bomb.Site != building : Flat(bomb.Pos - point) > BombBuildingRadius) continue; // 놓은 건물로(§74 P12)
            bomb.Building = building;
            bomb.CagedAt = now;
            bomb.Mash = 0;
            State.Bombs[i] = bomb;
            Notice(EscapeNoticeKind.NoiseBomb, building.ToString());
            Debug.Log($"[EscapeAuthority] Siren trap {bomb.Id} caged building {building} (repair by actor {repairer}).");
            break; // 한 건물에 철창 하나
        }
    }

    // 사이렌 철창 안의 사람이 점프 키를 눌렀다(§68 GP5): 철창 안(방장 기록 위치)이고 너무 빠르지 않으면 한 번 센다. 다 차면 부서진다.
    private bool CageMash(int actor, int id)
    {
        int i = State.BombIndex(id);
        if (i < 0 || !State.Bombs[i].Caged || RoomState.IsMonster(actor) || !IsActiveEscaper(actor)) return false;
        if (!lastPositions.TryGetValue(actor, out Vector3 at)) return false;
        EscapeState.Bomb bomb = State.Bombs[i];
        if (!SirenCage.Ring(manager.BuildingTransform(bomb.Building), out Vector3 c, out float r) || !SirenCage.Inside(at, c, r + 1f)) return false;
        if (mashAt.TryGetValue(actor, out float last) && Time.time - last < SirenCage.MashMinInterval) return false;
        mashAt[actor] = Time.time;
        bomb.Mash++;
        bool broken = SirenCage.ShouldRelease(bomb.Mash, bomb.CagedAt, Net.Clock.Time);
        if (broken) { bomb.Spent = true; bomb.SpentAt = Net.Clock.Time; }
        State.Bombs[i] = bomb;
        return broken || bomb.Mash % 3 == 0; // 게이지는 3번마다 보낸다(상태 전송 줄이기)
    }

    // ---------------- 호박 마차(§68.7) ----------------

    // 소환할 수 있는지: 뛰는 중인 쿠키·스파이, 이미 소환한 마차가 없고, 쓴 사람 가까이, 맵 안·술래방 밖·빈 바닥.
    private bool CanSummonCarriage(int actor, Vector3 pos)
    {
        if (!IsActiveEscaper(actor) || RoomState.IsMonster(actor)) return false;
        foreach (EscapeState.Carriage c in State.Carriages) if (c.Owner == actor) return false;
        return IsNear(actor, pos, PumpkinCarriageRules.SummonReach) && manager.IsValidTeleport(pos);
    }

    // 주인이 문 앞에서 E: 문이 열리고 들어가 닫힌 뒤 도착 지점(방장이 정함, 지금 호박마차 규칙 — 맵 안 무작위·걸어 갈 수 있는 곳)으로 간다.
    private bool CarriageBoard(int actor, int id)
    {
        int i = State.CarriageIndex(id);
        if (i < 0) return false;
        EscapeState.Carriage c = State.Carriages[i];
        double now = Net.Clock.Time;
        if (c.Owner != actor || c.Boarded || !IsActiveEscaper(actor)) return false;
        if (PumpkinCarriageRules.StageAt(c.SummonedAt, 0, now) != PumpkinCarriageRules.Stage.Waiting) return false;
        if (!IsNear(actor, PumpkinCarriageRules.DoorPoint(c.Pos, c.Yaw), PumpkinCarriageRules.BoardReach + 1f)) return false;
        // 같은 층으로(§78 P3): 진저브레드 지하에서 부르면 지하의 무작위 자리(지하 건물 안 포함·마차 자리에서 걸어서 이어지는 곳), 그 밖은 맵 안 무작위
        bool lower = manager.IsLowerLevel(c.Pos);
        var pick = new System.Random(rng.Next());
        // bool found = lower ? manager.TryRandomPointOnLevel(pick, c.Pos, out Vector3 dest) : manager.TryRandomMapPoint(pick, out dest);
        bool found = lower ? manager.TryRandomPointOnLevel(pick, c.Pos, out Vector3 dest) : manager.TryRandomPointAnyFloor(pick, out dest);   // §93-5 본섬 + 하늘 섬 3개 중 하나
        if (!found)
        {
            Debug.LogWarning($"[EscapeAuthority] Pumpkin carriage {id}: no destination on the {(lower ? "lower" : "main")} level.");
            return false;
        }
        c.BoardAt = now;
        c.Dest = dest;
        State.Carriages[i] = c;
        moveExemptUntil[actor] = Time.realtimeSinceStartup + PumpkinCarriageRules.TeleportAt + 3f; // 들어감·순간이동은 이동 검사에서 뺀다
        Debug.Log($"[EscapeAuthority] Actor {actor} boarded pumpkin carriage {id} -> {dest}.");
        return true;
    }

    // ---------------- 개발용: 오프라인 아이템 시험(OfflineModeBootstrap) ----------------
    // EscapeManager.OfflineAuthority로만 닿는다(오프라인 방 방장 = 혼자). 온라인 판에서는 쓰이지 않는다.

    // 그 칸에 아이템을 새로 쥐여 준다(칸에 있던 것은 없앤다). 도구면 횟수를 가득, 쿨타임은 초기화.
    public bool DevGive(int actor, string itemId, int slot)
    {
        ItemSO def = catalog.Find(itemId);
        if (State == null || def == null || slot < 0 || slot >= InventorySlots) return false;
        if (recipe != null && recipe.Excludes(def)) return false;   // §89.25 이 맵에서 뺀 아이템(Heaven Of Bakery 콜라 대포)은 개발용으로도 주지 않는다
        int old = State.HeldItemAt(actor, slot);
        if (old >= 0) { EscapeState.Item gone = State.Items[old]; gone.Loc = ItemLocation.Gone; State.Items[old] = gone; }
        State.Items.Add(new EscapeState.Item { Id = def.ItemId, Loc = ItemLocation.Held, A = actor, B = slot, Charges = def.IsTool ? def.Tool.Charges : 0 });
        toolReadyAt.Remove(actor);
        Commit();
        return true;
    }

    // 들고 있는 도구의 횟수를 가득 채우고 쿨타임을 없앤다.
    public bool DevRefill(int actor)
    {
        if (State == null) return false;
        for (int i = 0; i < State.Items.Count; i++)
        {
            EscapeState.Item it = State.Items[i];
            if (it.Loc != ItemLocation.Held || it.A != actor) continue;
            ItemSO def = catalog.Find(it.Id);
            if (def != null && def.IsTool) { it.Charges = def.Tool.Charges; State.Items[i] = it; }
        }
        toolReadyAt.Remove(actor);
        Commit();
        return true;
    }

    // 들고 있는 것을 모두 없앤다.
    public bool DevClear(int actor)
    {
        if (State == null) return false;
        for (int i = 0; i < State.Items.Count; i++)
        {
            EscapeState.Item it = State.Items[i];
            if (it.Loc != ItemLocation.Held || it.A != actor) continue;
            it.Loc = ItemLocation.Gone;
            State.Items[i] = it;
        }
        Commit();
        return true;
    }

    // ---------------- 콜라 대포(§68.9) ----------------

    private bool CanSummonCannon(int actor, Vector3 pos)
    {
        if (!IsActiveEscaper(actor) || RoomState.IsMonster(actor)) return false;
        if (recipe != null && recipe.Excludes(ToolKind.ColaCannon)) return false;   // §89.25 Heaven Of Bakery: 섬 사이 하늘 대포가 대신한다
        // foreach (EscapeState.Cannon c in State.Cannons) if (c.Owner == actor) return false;
        foreach (EscapeState.Cannon c in State.Cannons) if (c.Owner == actor && !c.IsSky) return false;   // §89.24 하늘 대포 탑승은 세지 않는다
        return IsNear(actor, pos, ColaCannonRules.SummonReach) && manager.IsValidTeleport(pos);
    }

    // 주인이 뒤 계단에서 E: 그 순간 보던 방향(aimYaw)으로 맵 끝까지 — 끝에서 가장 가까운 내릴 수 있는 곳을 방장이 정한다(도망용 — 맵 밖으로는 안 감).
    private bool CannonBoard(int actor, int id, int aimYaw)
    {
        int i = State.CannonIndex(id);
        if (i < 0) return false;
        EscapeState.Cannon c = State.Cannons[i];
        double now = Net.Clock.Time;
        if (c.Owner != actor || c.Boarded || !IsActiveEscaper(actor)) return false;
        if (c.IsSky) return false; // §89.24 하늘 대포는 SkyCannonBoard
        if (ColaCannonRules.StageAt(c.SummonedAt, 0, 0f, now) != ColaCannonRules.Stage.Waiting) return false;
        if (!IsNear(actor, ColaCannonRules.StepsPoint(c.Pos, c.Yaw), ColaCannonRules.BoardReach + 1f)) return false;
        if (!TryCannonLanding(c.Pos, aimYaw, out Vector3 dest, out float flight, out float ceiling)) return false;
        c.BoardAt = now;
        c.AimYaw = aimYaw;
        c.Dest = dest;
        c.Flight = flight;
        c.Ceiling = ceiling;
        State.Cannons[i] = c;
        moveExemptUntil[actor] = Time.realtimeSinceStartup + ColaCannonRules.LandAt(flight) + 3f; // 들어감·비행은 이동 검사에서 뺀다
        Debug.Log($"[EscapeAuthority] Actor {actor} fired cola cannon {id} toward {aimYaw}° -> {dest} ({flight:F1}s).");
        return true;
    }

    // ---------------- 하늘 대포(§89.24·§89.25) ----------------

    // 쿠키가 하늘 대포 뒤 계단에서 E: 쿠키만(술래 거절 — 술래는 나중에 텔레포트 스킬), 한 대 한 명(앞 사람 착지 + 2초 뒤).
    private bool SkyCannonBoard(int actor, int index)
    {
        if (!IsActiveEscaper(actor) || RoomState.IsMonster(actor)) return false;
        if (EscapeManager.IsRidingVehicle(actor)) return false;
        SkyCannonView gun = SkyCannonView.Find(index);
        if (gun == null || !IsNear(actor, gun.StepsPoint, SkyCannonRules.AuthorityReach)) return false;
        if (!TryBoardSky(gun, actor, out float flight)) return false;
        moveExemptUntil[actor] = Time.realtimeSinceStartup + ColaCannonRules.LandAt(flight) + 3f; // 들어감·비행은 이동 검사에서 뺀다
        Debug.Log($"[EscapeAuthority] Actor {actor} rode sky cannon {index} -> {gun.Landing} ({flight:F1}s).");
        return true;
    }

    // 방장의 DecoyBrain: AI가 계단 앞에 왔다 — 탈 수 있으면 기록을 넣고 바로 커밋한다(Owner = −AI 번호).
    public bool DecoySkyCannonBoard(int decoyId, int index, out EscapeState.Cannon ride)
    {
        ride = default;
        if (State == null || !EscapeManager.ActionsAllowed) return false;
        int d = State.DecoyIndex(decoyId);
        SkyCannonView gun = SkyCannonView.Find(index);
        if (d < 0 || State.Decoys[d].Caught || gun == null) return false;
        if (!TryBoardSky(gun, -decoyId, out _)) return false;
        ride = State.Cannons[State.Cannons.Count - 1];
        Commit();
        return true;
    }

    private bool TryBoardSky(SkyCannonView gun, int owner, out float flight)
    {
        flight = 0f;
        double now = Net.Clock.Time;
        if (SkyCannonRules.Busy(State, gun.Index, now)) return false;
        Vector3 dest = gun.Landing;
        flight = SkyCannonRules.FlightSeconds(gun.Pos, gun.Yaw, dest);
        State.Cannons.Add(new EscapeState.Cannon
        {
            Id = State.NextId++, Owner = owner, Pos = gun.Pos, Yaw = gun.Yaw, SummonedAt = now, BoardAt = now, AimYaw = gun.Yaw,
            Dest = dest, Flight = flight, Ceiling = ColaCannonRules.NoCeiling, Sky = (sbyte)(gun.Index + 1),
        });
        return true;
    }

    // 입구에서 보는 방향으로 맵 끝(경계에서 EdgeMargin 안쪽)을 찾고, 그 끝에서부터 RangeStep씩 안쪽으로:
    // 바닥이 있고, 맵 안·술래방 밖·빈 곳이고, 걸어서 이어진 첫 곳.
    // 위가 막힌 곳(진저브레드 지하 동굴)에서는 입구 위 천장을 재어 그 아래에서만 바닥을 찾는다 — 예전에는 40 m 위(= 지상층)에서 찾아
    // 지상 바닥이 잡혀 모두 걸러지고 탑승이 거절됐다(§69 E3).
    private bool TryCannonLanding(Vector3 pos, float aimYaw, out Vector3 dest, out float flight, out float ceiling)
    {
        Vector3 mouth = ColaCannonRules.Mouth(pos, aimYaw, ColaCannonRules.FirePitch);
        Vector3 dir = ColaCannonRules.Rotation(aimYaw) * Vector3.forward;
        if (!manager.TryCeilingAbove(mouth, 80f, out ceiling)) ceiling = ColaCannonRules.NoCeiling; // 천장 y 0도 천장이다(§78 C2)
        float edge = ColaCannonRules.MinRange;
        for (float d = ColaCannonRules.MinRange; d <= ColaCannonRules.MaxRange; d += ColaCannonRules.EdgeStep)
        {
            if (manager.IsOutsideMap(mouth + dir * d, -ColaCannonRules.EdgeMargin)) break;
            edge = d;
        }
        for (float d = edge; d >= ColaCannonRules.MinRange; d -= ColaCannonRules.RangeStep)
        {
            Vector3 probe = mouth + dir * d;
            probe.y = ColaCannonRules.HasCeiling(ceiling) ? Mathf.Min(mouth.y + 40f, ceiling - 0.6f) : mouth.y + 40f;
            if (!manager.TryGroundBelow(probe, 100f, out Vector3 ground) || ground.y > mouth.y + 20f) continue; // 바닥 없음·너무 높은 곳
            if (!manager.IsValidTeleport(ground) || !manager.IsWalkableFromSpawn(ground)) continue;
            dest = ground;
            flight = ColaCannonRules.FlightSeconds(Flat(ground - mouth));
            return true;
        }
        dest = default;
        flight = 0f;
        return false;
    }

    // seen·seenStamp: 괴물 화면이 잡은 순간의 AI 위치와 PhotonNetwork.ServerTimestamp(§46.2 GK4, 0이면 옛 클라이언트).
    private bool DecoyCatch(int actor, int id, Vector3 seen, int seenStamp)
    {
        int i = State.DecoyIndex(id);
        bool testSameActor = GrabKillAuthority.DebugJudgeSameActor && !RoomState.IsMonster(actor); // 재현 도구(§70.2.6): 위치 판정만 로그로
        if (i < 0 || (!RoomState.IsMonster(actor) && !testSameActor)) return false;
        EscapeState.Decoy d = State.Decoys[i];
        double now = Net.Clock.Time;
        if (testSameActor) { DecoyWithinReach(actor, d, manager.Routes.PoseOf(d, now), seen, seenStamp, now, out _); return false; }
        // 움직이는 AI는 경로 위치로 잰다(모든 화면이 같은 경로로 그린다, Request1009Plan.md §44.6).
        DecoyRoute.Pose pose = manager.Routes.PoseOf(d, now);
        if (d.Caught) return false; // 이미 잡히는 중(같은 요청이 겹침) — 진행 중인 잡기를 끊지 않게 거절 알림도 보내지 않는다
        if (manager.Routes.TryActive(id, now, out DecoyRoute flying) && flying.Gait == DecoyGait.Fly && now < flying.EndsAt)
        {
            NoticeTo(actor, EscapeNoticeKind.DecoyCatchRejected, DecoyRejectText(id, "Protected")); // §89.24 대포 안·비행 중인 AI는 잡지 못한다(진짜 쿠키 IsCannonProtected와 같게)
            return false;
        }
        if (decoyJailedUntil.TryGetValue(id, out double jailed) && now < jailed)
        {
            NoticeTo(actor, EscapeNoticeKind.DecoyCatchRejected, DecoyRejectText(id, "Trapped")); // 물풍선에 갇힌 AI는 진짜 쿠키처럼 잡지 못한다(§76 A8)
            return false;
        }
        if (!DecoyWithinReach(actor, d, pose, seen, seenStamp, now, out string why))
        {
            NoticeTo(actor, EscapeNoticeKind.DecoyCatchRejected, DecoyRejectText(id, why)); // 술래 화면이 빈손 잡기 동작을 바로 끊는다(§70.2.5 D5) — §108 C3 이유도
            return false;
        }
        // 바로 지우지 않고 잡는 동작(GrabKill) 동안 괴물 손에 들려 있게 한다 — 끝나면 Tick이 지운다(§26 R10)
        d.Pos = pose.Position; // 마지막으로 확정한 자리(방장이 바뀌어도 여기서 시작)
        d.Yaw = pose.Yaw;
        d.CaughtBy = actor;
        d.CaughtAt = now;
        State.Decoys[i] = d;
        return true;
    }

    // 괴물 화면이 본 순간으로 되돌려 잰다(§46.2 GK4): 그 화면이 본 AI 위치가 [본 시각 − 0.5초, 지금] 동안의 경로에서 2 m 안이고,
    // 괴물이 그 위치에 손이 닿으면 잡힌다. 경로가 바뀐 직후에는 직전 경로로도 재고, 서 있는 AI(경로 없음)는 그 자리로 잰다(§70.2.5 D5).
    // AI 잡기 거절 알림 내용: "AI 번호|이유"(§108 C3 — 옛 클라이언트는 이유를 읽지 않고 그대로 동작한다).
    public static string DecoyRejectText(int id, string why) => string.IsNullOrEmpty(why) ? id.ToString() : $"{id}|{why}";

    private bool DecoyWithinReach(int actor, EscapeState.Decoy d, DecoyRoute.Pose pose, Vector3 seen, int seenStamp, double now, out string why)
    {
        why = null;
        if (seenStamp == 0) { bool near = IsNear(actor, pose.Position, InteractReach); if (!near) why = "OutOfReach"; return near; } // 옛 클라이언트
        float age = NetAuthority.AgeOf(seenStamp);
        float claimAge = GrabKillAuthority.Clock.ClaimAge(actor, seenStamp);   // §108 C2 받는 범위는 보낸 쪽 시계 차이를 지운 값으로
        double seenAt = now - Mathf.Max(0f, age);
        double from = seenAt - NetSecurityRules.GrabRewindWindow;
        float error = manager.Routes.TryGet(d.Id, out _) ? manager.Routes.MinDistance(d.Id, seen, from, now) : Vector3.Distance(seen, pose.Position);
        bool reach = MonsterCouldReach(actor, seen, from, now, seenAt, out float monsterGap, out string dashNote);
        bool fresh = claimAge <= NetSecurityRules.GrabClaimMaxAge && claimAge >= -0.1f;
        bool ok = fresh && error <= NetSecurityRules.GrabClaimPathTolerance && reach;
        why = ok ? null : !fresh ? nameof(NetSecurityRules.GrabVerdict.ClaimTooOld) : error > NetSecurityRules.GrabClaimPathTolerance ? nameof(NetSecurityRules.GrabVerdict.CookieMismatch) : nameof(NetSecurityRules.GrabVerdict.OutOfReach);
        Debug.Log($"[GrabKill] Decoy {d.Id} {(ok ? "caught" : "rejected")}: path error {error:F1} m, now {Vector3.Distance(seen, pose.Position):F1} m apart, " +
                  $"monster gap {monsterGap:F1} m{dashNote}, age {age * 1000f:F0} ms (clock-corrected {claimAge * 1000f:F0} ms).");
        return ok;
    }

    // 괴물이 본 AI 자리에 손이 닿았는지: 방장 기록의 괴물 길(마지막 패킷에서 앞으로 늘림)이 그 자리에서 InteractReach 안을 지났는지(§46 후속),
    // 또는 예고된 돌진 길이 그 안을 지났는지(§70.2.5 D2 — 돌진은 위치 패킷으로 따라갈 수 없다).
    private bool MonsterCouldReach(int actor, Vector3 seen, double from, double now, double seenAt, out float gap, out string dashNote)
    {
        gap = -1f;
        dashNote = string.Empty;
        IGameCharacter monster = MonsterOf(actor);
        if (monster == null || monster.View == null) return IsNear(actor, seen, InteractReach);
        bool known = false;
        if (PositionHistory.TryGet(monster.View.ViewID, out PositionTrack track))
        {
            bool remote = PositionHistory.IsRemote(monster.View);
            Vector3 current = remote ? track.NewestPoint : monster.gameObject.transform.position;
            float lead = remote ? NetSecurityRules.PacketLead(seenAt, track.NewestTime) : 0f;
            known = track.TryMinDistanceLeading(seen, from, now, current, lead, out gap);
        }
        if (MonsterDashLedger.TryGet(monster.View.ViewID, seenAt, out DashWindow dash))
        {
            float dashGap = dash.PathError(seen, seenAt, MonsterDashLedger.ClaimTimeSlack);
            dashNote = $" (dash path {dashGap:F1} m)";
            gap = known ? Mathf.Min(gap, dashGap) : dashGap;
            known = true;
        }
        else dashNote = $" ({MonsterDashLedger.Describe(monster.View.ViewID, seenAt)})";
        if (!known) return IsNear(actor, seen, InteractReach);
        return gap <= InteractReach;
    }

    // 그 사람의 술래 캐릭터(없으면 그 사람의 아무 캐릭터).
    private static IGameCharacter MonsterOf(int actor)
    {
        foreach (IGameCharacter c in CharacterRegistry.All)
            if (c.Role == CharacterRole.Monster && c.View != null && c.View.Owner != null && c.View.Owner.ActorNumber == actor) return c;
        return CharacterRegistry.FindByOwner(actor);
    }

    // ---------------- tools ----------------

    private bool ToolUse(EscapeRequest r)
    {
        int item = State.HeldItemAt(r.Sender, r.A);
        if (item < 0 || !IsActiveEscaper(r.Sender)) return false;
        EscapeState.Item it = State.Items[item];
        ItemSO def = catalog.Find(it.Id);
        if (def == null || !def.IsTool || it.Charges <= 0 || !def.Tool.UsedByClick) return false;
        if (def.Tool.Projectile != null) return false; // 던지는 도구는 EscapeOp.Throw로만(자동 조준 요청은 받지 않는다, §70.3)
        if (toolReadyAt.TryGetValue(r.Sender, out float ready) && Time.time < ready) return false;

        int[] targets;
        switch (def.Tool.Kind)
        {
            case ToolKind.Skates:
                targets = SelfView(r.Sender);
                break;
            case ToolKind.Pumpkin:
                // 호박 마차 소환(§68.7): 쓴 사람 앞 자리(Pos)에 Yaw(B) 방향으로. 순간이동은 E로 탄 뒤(CarriageBoard)
                if (!CanSummonCarriage(r.Sender, r.Pos)) return false;
                State.Carriages.Add(new EscapeState.Carriage { Id = State.NextId++, Owner = r.Sender, Pos = r.Pos, Yaw = r.B, SummonedAt = Net.Clock.Time });
                targets = new int[0];
                break;
            case ToolKind.ColaCannon:
                // 콜라 대포 설치(§68.9): 쓴 사람 앞 자리(Pos)에 Yaw(B) 방향으로. 발사는 E로 탄 뒤(CannonBoard)
                if (!CanSummonCannon(r.Sender, r.Pos)) return false;
                State.Cannons.Add(new EscapeState.Cannon { Id = State.NextId++, Owner = r.Sender, Pos = r.Pos, Yaw = r.B, SummonedAt = Net.Clock.Time });
                targets = new int[0];
                break;
            case ToolKind.Recorder:
                // 좌클릭으로 고른 내 AI(Targets[0] = AI 번호, §69 B3 — 사용자: 내 AI만)
                if (!AttachRecorder(r.Sender, r.Targets != null && r.Targets.Length > 0 ? r.Targets[0] : -1)) return false;
                targets = new int[0];
                break;
            default:
                targets = ValidTargets(r.Sender, def.Tool, r.Pos, r.Targets);
                break;
        }

        toolReadyAt[r.Sender] = Time.time + def.Tool.CooldownSeconds;
        it.Charges--;
        if (it.Charges <= 0) it.Loc = ItemLocation.Gone;
        State.Items[item] = it;

        double hitAt = Net.Clock.Time; // 던지는 도구(물풍선·섬광탄)는 위에서 막았다 — 투사체가 닿을 때 따로 알린다(§70.3)
        ApplyDecoyHits(r.Sender, def.Tool, targets); // AI도 맞는다(§76 A3) — 스턴건
        // bool knock = def.Tool.Kind == ToolKind.BoxingGlove && targets.Length > 0 && gloveCombo.Register(targets[0], PhotonNetwork.Time); // 3초 안 3대 = 쓰러짐(§68 GP3)
        bool knock = false; // §91 권투 글러브 완전 삭제
        var payload = new object[] { it.Id, r.Sender, targets, r.Pos, r.B, hitAt, knock };
        // PhotonNetwork.RaiseEvent(NetEventCodes.ToolHit, payload, new RaiseEventOptions { Receivers = ReceiverGroup.All }, SendOptions.SendReliable);
        NetEvents.ToAll(NetEventCodes.ToolHit, payload); // §115 S1
        return true;
    }

    // ---------------- 던지기(§70.3) ----------------

    public const float ThrowOriginReach = 4f; // 손(시작점)이 그 사람 기록 위치에서 벗어나도 되는 거리(달리기 + 동기화 여유)
    public const float ThrowMaxAge = 0.5f;    // 손을 떠난 시각이 이보다 오래됐거나 앞서면 지금으로 본다

    // 물풍선·섬광탄(쿠키·스파이 인벤토리 칸) 또는 수색 폭탄(술래, A = -1). 횟수·쿨타임·시작점·속도를 확인하고 투사체를 출발시킨다.
    // 누가 맞는지는 날아가 닿거나 터질 때 방장이 정한다(ProjectileSystem) — 던질 때 고른 대상은 받지 않는다.
    private bool Throw(EscapeRequest r)
    {
        ProjectileSystem projectiles = ProjectileSystem.Instance;
        if (projectiles == null) return false;
        ItemSO def;
        int item = -1;
        bool bazooka = r.A == BazookaRules.ThrowSlot;   // §90 B3 A = -2 바주카포(A = -1 수색 폭탄)
        if (r.A < 0)
        {
            // def = catalog.SearchBomb;
            def = bazooka ? catalog.Bazooka : catalog.SearchBomb;
            if (def == null || !def.IsTool || !RoomState.IsMonster(r.Sender)) return RejectThrow(r, ThrowReject.NotAllowed);
            // if (searchReadyAt.TryGetValue(r.Sender, out float searchReady) && Time.time < searchReady - CooldownSlack) return RejectThrow(r, ThrowReject.Cooldown);
            Dictionary<int, float> readyMap = bazooka ? bazookaReadyAt : searchReadyAt;
            float cooldown = bazooka ? MonsterModifiers.Cooldown(BazookaRules.Cooldown, State) : SearchCooldown;
            if (ThrowTooSoon(bazooka ? bazookaInterval : searchInterval, readyMap, r, cooldown)) return RejectThrow(r, ThrowReject.Cooldown);
            if (bazooka && !MonsterElevator.PhaseAllows(GamePhaseState.Current)) return RejectThrow(r, ThrowReject.NotAllowed);
        }
        else
        {
            item = State.HeldItemAt(r.Sender, r.A);
            if (item < 0) return RejectThrow(r, ThrowReject.NotHolding);
            if (!IsActiveEscaper(r.Sender)) return RejectThrow(r, ThrowReject.NotAllowed);
            def = catalog.Find(State.Items[item].Id);
            if (def == null || !def.IsTool) return RejectThrow(r, ThrowReject.NotHolding);
            if (State.Items[item].Charges <= 0) return RejectThrow(r, ThrowReject.NoCharges);
            if (ThrowTooSoon(toolInterval, toolReadyAt, r, def.Tool.CooldownSeconds)) return RejectThrow(r, ThrowReject.Cooldown);
        }
        ProjectileConfigSO cfg = def.Tool.Projectile;
        if (cfg == null) return RejectThrow(r, ThrowReject.NotAllowed);
        // if (!ThrowOriginOk(r.Sender, r.Pos, r.Stamp, bazooka ? BazookaRules.MuzzleReach : ThrowOriginReach)) return RejectThrow(r, ThrowReject.FarFromHand); // 손이 그 사람 근처
        if (!ThrowOriginOk(r.Sender, r.Pos, r.Stamp, bazooka ? BazookaRules.MuzzleReach : ThrowOriginReach))   // 손이 그 사람 근처
        {
            IGameCharacter who = r.A < 0 ? MonsterOf(r.Sender) : CharacterRegistry.FindByOwner(r.Sender);
            Debug.LogWarning($"[Projectile] FarFromHand: actor {r.Sender} origin {r.Pos:F1} body {(who != null ? who.gameObject.transform.position.ToString("F1") : "?")} age {NetAuthority.AgeOf(r.Stamp):F2}s");
            return RejectThrow(r, ThrowReject.FarFromHand);
        }
        // Vector3 velocity = Vector3.ClampMagnitude(r.Dir, ThrowSolver.MaxSpeed(cfg));
        Vector3 velocity = Vector3.ClampMagnitude(r.Dir, bazooka ? BazookaRules.Speed * 1.05f : ThrowSolver.MaxSpeed(cfg));   // §90 B3 로켓은 곧게 45 m/s
        if (velocity.sqrMagnitude < 0.01f) return RejectThrow(r, ThrowReject.BadVelocity);
        float age = NetAuthority.AgeOf(r.Stamp);
        if (r.Stamp == 0 || age < -0.1f || age > ThrowMaxAge) age = 0f;

        GrabIntervalClock usedClock = item >= 0 ? toolInterval : bazooka ? bazookaInterval : searchInterval;
        if (r.Stamp != 0) usedClock.Record(r.Sender, ThrowStamp(r));
        if (item >= 0)
        {
            toolReadyAt[r.Sender] = Time.time + def.Tool.CooldownSeconds;
            EscapeState.Item it = State.Items[item];
            it.Charges--;
            if (it.Charges <= 0) it.Loc = ItemLocation.Gone;
            State.Items[item] = it;
        }
        // else searchReadyAt[r.Sender] = Time.time + SearchCooldown;
        else if (bazooka) bazookaReadyAt[r.Sender] = Time.time + MonsterModifiers.Cooldown(BazookaRules.Cooldown, State);   // §99.5
        else searchReadyAt[r.Sender] = Time.time + SearchCooldown;

        int localKey = r.Targets != null && r.Targets.Length > 0 ? r.Targets[0] : 0;
        projectiles.AuthorizeSpawn(def, r.Sender, r.Pos, velocity, NetAuthority.Time - Mathf.Max(0f, age), Mathf.Clamp(r.B, 0, 9), localKey);
        return item >= 0; // 횟수가 바뀌었을 때만 상태를 다시 쓴다
    }

    // 쿨타임 판정 여유(§71 T3): 던진 사람 화면과 방장의 시계·프레임 차이로 딱 맞춰 누른 던지기가 거절되지 않게.
    public const float CooldownSlack = 0.25f;

    // §108 C4: 던진 사람 화면 시각(미래로 꾸민 시각은 그 사람 시계의 '지금'으로 자름).
    private static int ThrowStamp(EscapeRequest r) =>
        GrabIntervalClock.EffectiveStamp(r.Stamp, unchecked(GrabKillAuthority.Clock.SenderNowStamp(r.Sender) + GrabKillAuthority.FutureSlackMs));

    // 쿨타임이 아직인가: 던진 사람 시각 기록이 있으면 그 간격으로, 없으면(방장이 막 바뀜·옛 클라이언트) 예전 readyAt(방장 Time.time)으로.
    private static bool ThrowTooSoon(GrabIntervalClock clock, Dictionary<int, float> readyAt, EscapeRequest r, float cooldown)
    {
        float since = r.Stamp != 0 ? clock.SecondsSinceLast(r.Sender, ThrowStamp(r)) : float.MaxValue;
        if (since != float.MaxValue) return CooldownRules.TooSoon(since, cooldown, CooldownSlack);
        return readyAt.TryGetValue(r.Sender, out float ready) && Time.time < ready - CooldownSlack;
    }

    // 던지기를 받지 않았다(§71 T1): 던진 사람에게만 이유를 알린다 — 그 화면은 예측 투사체를 바로 지우고 쿨타임을 돌려준다.
    private bool RejectThrow(EscapeRequest r, ThrowReject why)
    {
        int key = r.Targets != null && r.Targets.Length > 0 ? r.Targets[0] : 0;
        NoticeTo(r.Sender, EscapeNoticeKind.ThrowRejected, key + "|" + (byte)why);
        Debug.Log($"[Projectile] Throw from actor {r.Sender} rejected: {why}.");
        return false;
    }

    // 손(시작점)이 그 사람 근처인지(§71 T2): 받은 위치 기록(최근 0.5초 + 던진 시각) 또는 예고된 돌진 길에서 수평으로 ThrowOriginReach 안.
    // 예전에는 0.2초마다 잰 방장 화면의 보간된 위치(lastPositions)로만 재서 돌진·엘리베이터 직후 거절됐다. 순간이동 예외(탈것·엘리베이터)는 막지 않는다.
    // private bool ThrowOriginOk(int actor, Vector3 origin, int stamp)
    private bool ThrowOriginOk(int actor, Vector3 origin, int stamp, float reach = ThrowOriginReach)   // §90 B3 바주카 포구는 몸에서 더 멀다
    {
        IGameCharacter c = MonsterOf(actor);
        if (c == null || c.View == null) return IsNear(actor, origin, reach);
        if (moveExemptUntil.TryGetValue(actor, out float until) && Time.realtimeSinceStartup < until) return true;
        double now = NetAuthority.Time;
        double at = now - Mathf.Clamp(NetAuthority.AgeOf(stamp), 0f, ThrowMaxAge);
        Vector3 flat = new Vector3(origin.x, c.gameObject.transform.position.y, origin.z);
        if (PositionHistory.TryGet(c.View.ViewID, out PositionTrack track))
        {
            Vector3 newest = track.NewestPoint;
            Vector3 probe = new Vector3(origin.x, newest.y, origin.z);
            if (track.TryMinDistance(probe, at - 0.5, now, newest, out float off) && off <= reach) return true;
        }
        if (MonsterDashLedger.TryGet(c.View.ViewID, at, out DashWindow dash) && dash.PathError(origin, at, MonsterDashLedger.ClaimTimeSlack) <= reach) return true;
        Vector3 d = c.gameObject.transform.position - flat;
        d.y = 0f;
        return d.magnitude <= reach || IsNear(actor, origin, reach);
    }

    // 녹음기: 그 사람의 AI 중 무작위 하나가 목소리를 내며 걷기 시작한다.
    public const float RecorderReach = 25f; // 녹음기를 붙일 AI까지 거리(쓴 사람 화면 조준 20 m + 동기화 여유)

    private bool AttachRecorder(int actor, int decoyId)
    {
        NetPlayer owner = FindPlayer(actor);
        if (owner == null || !RoomState.TryGetPlayerBool(owner, NetKeys.HasVoice, out bool hasVoice) || !hasVoice) return false; // 녹음하지 않은 사람은 쓸 수 없다(§26 Q11)
        int pick = State.DecoyIndex(decoyId);
        if (pick < 0) return false;
        EscapeState.Decoy target = State.Decoys[pick];
        if (target.Owner != actor || target.VoiceAt > 0 || target.Caught) return false; // 내 AI이고, 아직 녹음기가 없고, 안 잡힘
        if (lastPositions.TryGetValue(actor, out Vector3 at) && Flat(manager.Routes.PoseOf(target, Net.Clock.Time).Position - at) > RecorderReach) return false;
        EscapeState.Decoy d = State.Decoys[pick];
        d.VoiceAt = Net.Clock.Time;
        d.Seed = rng.Next();
        State.Decoys[pick] = d;
        return true;
    }

    private static int[] SelfView(int actor)
    {
        IGameCharacter c = CharacterRegistry.FindByOwner(actor);
        return c != null && c.View != null ? new[] { c.View.ViewID } : new int[0];
    }

    // 쓴 사람이 고른 명중 대상 중 실제로 닿을 수 있는 것만 남긴다(research.md R4.10-8). 거리는 방장 화면의 위치로 재고,
    // 동기화 지연·몸 크기(괴물 몸 앞면 약 1.9 m)를 여유로 둔다. 물풍선·감옥 풍선은 떨어진 지점이 사거리 안이고 대상이 그 둘레에 있어야 한다.
    private int[] ValidTargets(int sender, ToolSO tool, Vector3 point, int[] targets)
    {
        if (targets == null || targets.Length == 0) return new int[0];
        if (!tool.CanHitMonster) targets = WithoutMonsters(targets); // 스턴건만 괴물을 맞힌다(§59 AT3 — 조작된 요청도 여기서 막힌다)
        if (!lastPositions.TryGetValue(sender, out Vector3 from)) return targets; // 위치를 아직 모르면 막지 않는다(입장 직후)

        bool area = tool.IsThrown; // 물풍선·섬광탄: 떨어진 자리 둘레
        if (area && Flat(point - from) > tool.Range + ToolReachSlack) return new int[0];

        // int max = tool.HitsArea ? targets.Length : area || tool.Kind == ToolKind.Hammer || tool.Kind == ToolKind.BoxingGlove ? 1 : targets.Length; // 물풍선·뿅망치·글러브는 한 명, 섬광탄은 둘레 모두
        int max = tool.HitsArea ? targets.Length : area || tool.Kind == ToolKind.Hammer ? 1 : targets.Length; // 물풍선·뿅망치는 한 명, 섬광탄은 둘레 모두
        var kept = new List<int>(targets.Length);
        foreach (int viewId in targets)
        {
            if (kept.Count >= max) break;
            if (kept.Contains(viewId)) continue;
            if (DecoyHit.IsDecoy(viewId))
            {
                // AI(§76 A3): 도구가 AI를 맞히는 종류이고, 아직 있고 잡히는 중이 아니며, 경로 위치가 사거리 안
                IGameCharacter shooter = CharacterRegistry.FindByOwner(sender); // 쓴 사람의 지금 몸 위치(기록이 늦을 수 있다)
                Vector3 origin = area ? point : shooter != null ? shooter.gameObject.transform.position : from;
                if (!DecoyHit.CanHit(tool.Kind) || !DecoyReachable(DecoyHit.DecoyId(viewId), origin, (area ? tool.HitRadius : tool.Range) + ToolReachSlack)) continue;
                kept.Add(viewId);
                continue;
            }
            NetEntity view = NetEntity.Find(viewId);
            if (view == null) continue;
            if (view.TryGetComponent(out HideOrSeekPlayer dodger) && dodger.IsDodgeInvulnerable) continue; // 구르는 중(§69 C3)
            Vector3 at = view.transform.position;
            float distance = area ? Vector3.Distance(at, point) : Vector3.Distance(at, from);
            float limit = (area ? tool.HitRadius : tool.Range) + ToolReachSlack;
            if (distance <= limit) kept.Add(viewId);
            else Debug.LogWarning($"[EscapeAuthority] Tool {tool.Kind} from actor {sender}: target view {viewId} is out of reach ({distance:F1} m > {limit:F1} m).");
        }
        return kept.ToArray();
    }

    private const float ToolReachSlack = 3f;

    // ---------------- AI도 맞음(§76 A3·A6) ----------------

    private readonly Dictionary<int, double> decoyJailedUntil = new Dictionary<int, double>(); // AI 번호 → 갇힘이 풀리는 시각(PhotonNetwork.Time)

    private bool DecoyReachable(int decoyId, Vector3 center, float limit)
    {
        int i = State.DecoyIndex(decoyId);
        if (i < 0 || State.Decoys[i].Caught) return false;
        Vector3 at = manager.Routes.PositionOf(State.Decoys[i], Net.Clock.Time);
        return Vector3.Distance(at + Vector3.up * 0.95f, center) <= limit + 1f || Flat(at - center) <= limit;
    }

    // 방장이 보낼 ToolHit 대상 중 AI(음수 번호)에게: 맞은 동안 제자리 → 끝나면 쓴 사람 반대쪽으로 도망(DecoyBrain.OnHit), 물풍선이면 갇힘 기록.
    // 시간은 진짜 쿠키와 같다(스턴건 2초·물풍선 5초 + 떨어짐·섬광탄 3초).
    public void ApplyDecoyHits(int sender, ToolSO tool, int[] targets)
    {
        if (targets == null || tool == null || !DecoyHit.CanHit(tool.Kind)) return;
        DecoyBrain brain = DecoyBrain.Instance; // 씬마다 하나(EscapeManager에 붙음) — 매번 GetComponent하지 않는다(V-14)
        Vector3 from = lastPositions.TryGetValue(sender, out Vector3 p) ? p : Vector3.zero;
        IGameCharacter user = CharacterRegistry.FindByOwner(sender);
        if (user != null) from = user.gameObject.transform.position;
        double now = Net.Clock.Time;
        float seconds = DecoyHit.HoldSeconds(tool);
        foreach (int t in targets)
        {
            if (!DecoyHit.IsDecoy(t)) continue;
            int id = DecoyHit.DecoyId(t);
            if (tool.Kind == ToolKind.WaterBalloon) decoyJailedUntil[id] = now + tool.StunSecondsCookie;
            if (brain != null) brain.OnHit(id, from, seconds);
        }
    }

    private static int[] WithoutMonsters(int[] targets)
    {
        var kept = new List<int>(targets.Length);
        foreach (int viewId in targets)
        {
            NetEntity view = NetEntity.Find(viewId);
            IGameCharacter c = view != null ? view.GetComponent<IGameCharacter>() : null;
            if (c == null || c.Role != CharacterRole.Monster) kept.Add(viewId);
        }
        return kept.ToArray();
    }

    private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

    private int HeldTool(int actor, ToolKind kind)
    {
        for (int i = 0; i < State.Items.Count; i++)
        {
            EscapeState.Item it = State.Items[i];
            if (it.Loc != ItemLocation.Held || it.A != actor) continue;
            ItemSO def = catalog.Find(it.Id);
            if (def != null && def.IsTool && def.Tool.Kind == kind) return i;
        }
        return -1;
    }

    private void UseUpTool(int item)
    {
        if (item < 0) return;
        EscapeState.Item it = State.Items[item];
        it.Charges = Mathf.Max(0, it.Charges - 1);
        if (it.Charges <= 0) it.Loc = ItemLocation.Gone;
        State.Items[item] = it;
    }

    // ---------------- room events ----------------

    public void OnPlayerLeft(NetPlayer player)
    {
        if (State == null || player == null) return;
        Vector3 pos = lastPositions.TryGetValue(player.ActorNumber, out Vector3 p) ? p : manager.FallbackDropPoint(rng.Next()); // 원점 = 술래방이라 쓰지 않는다(§26 B)
        bool changed = DropAll(player.ActorNumber, pos); // 나간 쿠키·스파이의 모든 아이템을 그 자리에(D28)
        changed |= ClearPersonal(player.ActorNumber);
        changed |= RemoveDecoysOf(player.ActorNumber); // 나간 사람(끊김·강제 종료·나가기)의 AI도 지운다(§74 P17 — 잡혔을 때와 같게)
        ForgetPlayer(player.ActorNumber); // 처리기의 사람별 표(AgentPlan.md 10.1 0b — 나간 사람만)
        if (changed) Commit();
        TryLaunchRocket();
    }

    // 잡히면(괴물·마녀) 그 사람의 아이템을 마지막 위치에 떨어뜨리고(D11), 수리·비행을 멈추고, 스파이였으면 모두에게 알린다(D34).
    public void OnPlayerBroken(NetPlayer player)
    {
        if (player == null) return;
        if (State != null)
        {
            Vector3 at = lastPositions.TryGetValue(player.ActorNumber, out Vector3 p) ? p : manager.FallbackDropPoint(rng.Next());
            at = DropPointFor(player, at);   // §90.14 R2
            bool changed = DropAll(player.ActorNumber, at);
            changed |= ClearPersonal(player.ActorNumber);
            changed |= RemoveDecoysOf(player.ActorNumber); // 부서진 쿠키의 AI는 모두 사라진다(§26 후속)
            if (changed) Commit();
        }
        // 괴물에게 잡혔으면 모두에게 "'닉네임'이(가) 잡혔습니다!"(마녀 처단은 판 끝 연출이라 알리지 않는다)
        if (RoomState.TryGetPlayerInt(player, NetKeys.DeathCause, out int cause) && cause == (int)DeathCause.Monster)
            Notice(EscapeNoticeKind.CookieCaught, player.ActorNumber.ToString());
        if (RoomState.IsSpy(player.ActorNumber)) Notice(EscapeNoticeKind.SpyCaught, null);
        Reevaluate();
    }

    // 방 안에 없는 주인의 AI를 지운다(§74 P17) — 방장이 나가며 그 사람의 AI를 지우지 못했을 때 새 방장이 이어받으며 정리한다.
    public bool RemoveDecoysOfAbsentPlayers()
    {
        if (State == null || !RoomState.IsInRoom()) return false;
        var owners = new HashSet<int>();
        foreach (EscapeState.Decoy d in State.Decoys) owners.Add(d.Owner);
        bool changed = false;
        foreach (int owner in owners)
            if (NetPlayer.Find(owner) == null) changed |= RemoveDecoysOf(owner);
        if (changed) Commit();
        return changed;
    }

    // 그 사람의 AI 중 아직 잡히지 않은 것을 모두 지운다(잡히는 중인 AI는 동작을 끝까지 보여 준 뒤 Tick이 지운다).
    private bool RemoveDecoysOf(int actor)
    {
        int removed = State.Decoys.RemoveAll(d => d.Owner == actor && !d.Caught);
        if (removed > 0) Debug.Log($"[EscapeAuthority] Actor {actor} broken: {removed} AIs removed.");
        return removed > 0;
    }

    // 그 사람의 수리·비행을 멈춘다(잡힘·나감).
    private bool ClearPersonal(int actor)
    {
        bool changed = false;
        double now = Net.Clock.Time;
        for (int b = 0; b < State.Buildings.Count; b++)
            if (State.Buildings[b].Repairer == actor) { StopRepair(b, now); changed = true; }
        int f = State.FlightIndex(actor);
        if (f >= 0) { State.Flights.RemoveAt(f); changed = true; }
        int gl = State.GlideIndex(actor);   // §90 P5
        if (gl >= 0) { State.Glides.RemoveAt(gl); changed = true; }
        dismantleStarts.Remove(actor);
        takeoffPositions.Remove(actor);
        return changed;
    }

    // 로켓 조건을 다시 본다(알림 없음). 잡힘 처리와 방장 교체 직후에 쓴다.
    public void Reevaluate() => TryLaunchRocket();

    // ---------------- helpers ----------------

    private bool AnyoneStillPlaying()
    {
        foreach (NetPlayer p in RoomState.Players)
            if (IsActiveEscaper(p.ActorNumber)) return true;
        return false;
    }

    // 괴물이 아니고, 탈출·탑승하지 않았고, 잡히지 않은 참가자.
    private bool IsActiveEscaper(int actor)
    {
        if (RoomState.IsMonster(actor) || State.HasLeftMap(actor)) return false;
        NetPlayer p = FindPlayer(actor);
        return p != null && !RoomState.IsBroken(p);
    }

    // 받을 수 없으면(칸이 가득 참 등) 그 자리 바닥에 놓는다 — 실패는 없다(F-19).
    private void Give(int actor, int item, Vector3 fallbackGround)
    {
        if (!CanPickUp(actor, item))
        {
            PutOnGround(item, fallbackGround);
            return;
        }
        int slot = ChooseSlot(actor);
        EscapeState.Item it = State.Items[item];
        it.Loc = ItemLocation.Held;
        it.A = actor;
        it.B = slot;
        State.Items[item] = it;
    }

    // 두 손 아이템을 든 동안은 줍지 못하고, 칸이 가득 차면 줍지 못한다(§1.9).
    public bool CanPickUp(int actor, int item)
    {
        if (State.HeldCount(actor) >= InventorySlots || HoldsTwoHanded(actor)) return false;
        ItemSO def = catalog.Find(State.Items[item].Id);
        return def != null;
    }

    private bool HoldsTwoHanded(int actor)
    {
        foreach (EscapeState.Item it in State.Items)
        {
            if (it.Loc != ItemLocation.Held || it.A != actor) continue;
            ItemSO def = catalog.Find(it.Id);
            if (def != null && def.LocksSlotSwitch) return true;
        }
        return false;
    }

    // 지금 고른 칸이 비었으면 그 칸, 아니면 첫 빈 칸.
    private int ChooseSlot(int actor)
    {
        NetPlayer p = FindPlayer(actor);
        int selected = p != null && RoomState.TryGetPlayerInt(p, NetKeys.SelectedSlot, out int sel) ? sel : 0;
        if (selected >= 0 && selected < InventorySlots && State.HeldItemAt(actor, selected) < 0) return selected;
        for (int i = 0; i < InventorySlots; i++) if (State.HeldItemAt(actor, i) < 0) return i;
        return 0;
    }

    private int FindRocketSlotFor(string itemId)
    {
        ItemSO def = catalog.Find(itemId);
        for (int i = 0; i < State.RocketSlots.Count; i++)
        {
            EscapeState.Slot slot = State.RocketSlots[i];
            if (slot.Filled) continue;
            if (slot.Allows(itemId)) return i; // 수리키트는 RocketInsert에서 따로(50%) 처리한다
        }
        return -1;
    }

    // 로켓에 넣거나 해체로 뺀 재료는 열려 있던 빈 일반 상자 하나에 닫힌 모습으로 다시 생긴다(§1.4, Request1009Plan.md §18.3).
    // 빈 상자가 없으면 건물 옆 바닥에 놓는다. 바닥이면 true.
    private bool RespawnInEmptyChest(int item)
    {
        int chest = PickRespawnChest(State, rng.Next());
        EscapeState.Item it = State.Items[item];
        if (chest < 0)
        {
            it.Loc = ItemLocation.Ground;
            it.Pos = manager.DropPointNear(manager.BuildingRepairPoint(rng.Next(Mathf.Max(1, State.Buildings.Count))), rng.Next());
            State.Items[item] = it;
            return true;
        }
        EscapeState.Chest ch = State.Chests[chest];
        ch.Opened = false;
        ch.Filled = true;   // §90 C8 다시 생긴 재료가 내용(열 때 새로 정하지 않는다)
        State.Chests[chest] = ch;
        it.Loc = ItemLocation.Chest;
        it.A = chest;
        State.Items[item] = it;
        return false;
    }

    // 다시 생길 상자(순수 계산): 열려 있고 빈 일반 상자 중 하나 → 없으면 빈 일반 상자(처음부터 비어 닫힌 것) 중 하나 → 없으면 -1(바닥).
    // 스파이 상자는 빼고, roll로 후보 중 하나를 고른다.
    public static int PickRespawnChest(EscapeState state, int roll)
    {
        var opened = new List<int>();
        var empty = new List<int>();
        for (int c = 0; c < state.Chests.Count; c++)
        {
            if (state.Chests[c].Spy || state.ItemInChest(c) >= 0) continue;
            empty.Add(c);
            if (state.Chests[c].Opened) opened.Add(c);
        }
        List<int> pool = opened.Count > 0 ? opened : empty;
        return pool.Count > 0 ? pool[(roll & int.MaxValue) % pool.Count] : -1;
    }

    private void PutOnGround(int item, Vector3 pos) => dropper.PutOnGround(item, pos); // 술래방 안·맵 밖·닿지 않는 높이면 가까운 건물 옆으로(§26 C)

    private const float MaxReachHeight = 4f; // 다른 층(지붕 위 등)에서는 닿지 않는다

    private bool IsNear(int actor, Vector3 target, float reach)
    {
        if (!lastPositions.TryGetValue(actor, out Vector3 at)) return true; // 위치를 아직 모르면 막지 않는다(입장 직후)
        Vector3 d = at - target;
        if (Mathf.Abs(d.y) > MaxReachHeight) return false;
        d.y = 0f;
        return d.magnitude <= reach;
    }

    private static NetPlayer FindPlayer(int actor)
    {
        if (!RoomState.IsInRoom()) return null;
        return NetPlayer.Find(actor);
    }

    // §72 E5: 방장이 아닌 화면도 방장이 승인한 던지기·도구 사용(모두에게 오는 ProjectileSpawn·ToolHit)을 보고 쿨타임을 적어 둔다 —
    // 예전에는 방장만 들고 있어, 방장이 바뀌면 쿨타임이 사라져 바로 다시 던질 수 있었다. 방장 자신은 승인할 때 이미 적었다.
    public void NoteApprovedUse(int actor, ItemSO def)
    {
        if (Net.Session.IsHost || def == null || !def.IsTool || actor <= 0) return;
        if (def == catalog.SearchBomb) searchReadyAt[actor] = Time.time + SearchCooldown;
        else if (def == catalog.Bazooka) bazookaReadyAt[actor] = Time.time + MonsterModifiers.Cooldown(BazookaRules.Cooldown, State);   // §90 B3
        else toolReadyAt[actor] = Time.time + def.Tool.CooldownSeconds;
    }

    // 한 사람에게만 보내는 알림.
    public static void NoticeTo(int actor, EscapeNoticeKind kind, string text)
    {
        // 오프라인 방은 대상 지정(TargetActors)을 무시하고 아무에게도 보내지 않으므로 모두에게(혼자뿐)
        // var options = PhotonNetwork.OfflineMode ? new RaiseEventOptions { Receivers = ReceiverGroup.All } : new RaiseEventOptions { TargetActors = new[] { actor } };
        // PhotonNetwork.RaiseEvent(NetEventCodes.EscapeNotice, new object[] { (byte)kind, text ?? string.Empty }, options, SendOptions.SendReliable);
        // §115 S1: 감싸는 층은 나에게 보내는 것을 직접 전달하므로 오프라인 예외가 필요 없다
        NetEvents.ToPlayer(actor, NetEventCodes.EscapeNotice, new object[] { (byte)kind, text ?? string.Empty });
    }

    private void Notice(EscapeNoticeKind kind, string itemId)
    {
        // PhotonNetwork.RaiseEvent(NetEventCodes.EscapeNotice, new object[] { (byte)kind, itemId ?? string.Empty },
        //     new RaiseEventOptions { Receivers = ReceiverGroup.All }, SendOptions.SendReliable);
        NetEvents.ToAll(NetEventCodes.EscapeNotice, new object[] { (byte)kind, itemId ?? string.Empty }); // §115 S1
    }

    // 스파이가 건물에서 재료를 뺐다는 알림(Request1003bPlan.md §2): 괴물이 아닌 사람에게만, 설정한 초 뒤에 띄우도록 "보여 줄 시각"을 담아
    // 지금 보낸다. 그사이 재료가 다시 건물에 들어갔으면 받은 쪽이 띄우지 않는다.
    private void AnnounceStolen(int item) =>
        SendDelayedNoticeToCookies(new object[] { (byte)EscapeNoticeKind.StolenFromDevice, State.Items[item].Id, item, StealNoticeTime() });

    private void AnnounceRespawn(int item, bool onGround) =>
        SendDelayedNoticeToCookies(new object[] { (byte)EscapeNoticeKind.Respawned, State.Items[item].Id, item, StealNoticeTime(), onGround });

    private static double StealNoticeTime() => Net.Clock.Time + GameSettings.Current.StealNoticeDelaySeconds;

    // 괴물이 아닌 사람(쿠키·스파이)에게만 보낸다.
    private static void SendDelayedNoticeToCookies(object[] content)
    {
        var targets = new List<int>();
        foreach (NetPlayer p in RoomState.Players) if (!RoomState.IsMonster(p.ActorNumber)) targets.Add(p.ActorNumber);
        if (targets.Count == 0) return;
        // 오프라인 방은 대상 지정(TargetActors)을 무시하고 아무에게도 보내지 않으므로 모두에게(혼자뿐)
        // var options = PhotonNetwork.OfflineMode ? new RaiseEventOptions { Receivers = ReceiverGroup.All } : new RaiseEventOptions { TargetActors = targets.ToArray() };
        // PhotonNetwork.RaiseEvent(NetEventCodes.EscapeNotice, content, options, SendOptions.SendReliable);
        NetEvents.ToPlayers(targets, NetEventCodes.EscapeNotice, content); // §115 S1
    }

    public void Commit()
    {
        if (State == null || !RoomState.IsInRoom()) return;
        State.Revision++;
        AuthorityProps.SetRoom(new NetProps { { NetKeys.EscapeState, State.Encode() } });
        manager.ApplyLocalState(State.Clone()); // 방장 화면은 서버 응답을 기다리지 않고 바로 맞춘다
    }

    private void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
