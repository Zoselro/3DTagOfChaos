using System.Collections.Generic;
using System.IO;
using UnityEngine;

// 아이템이 지금 어디 있는지(EscapePlan.md §5.2).
public enum ItemLocation : byte
{
    Chest,  // A = 상자 번호
    Held,   // A = 액터 번호, B = 인벤토리 칸(0~3)
    Ground, // Pos = 바닥 위치
    Device, // A = 건물 번호(0~3) — 건물에 넣은 재료(Request1009Plan.md §25.5 E)
    Gone,   // 없어짐(도구 횟수 소진·모자를 씀 등)
}

// 무지개 상자 상태(§25.5 H).
public enum RainbowState : byte { None = 0, Closed = 1, Opened = 2, Broken = 3 }

// 탈출 모드 한 판의 상태. 방장이 가진 원본을 Room Prop(NetKeys.EscapeState, byte[])로 통째로 쓰고, 모두가 읽는다.
// 문(DoorStates)과 같은 "방장만 쓴다" 방식이다. 재료·상자·AI·폭탄에는 PhotonView가 없다(최적화, §5.2).
// v5(Request1009Plan.md §25): 탈출 장치 1개 → 사분면 건물 4곳(수리 게이지), 탈것 → 동서남북 탈출구 4개(그중 2개 열림),
// 스파이 로켓 자리, 무지개 상자·헬리콥터 모자 비행, 괴물 소음폭탄, AI(미끼) 추가.
// v6(§26): 로켓 칸의 수리키트 50%(KitHalf), 괴물에게 잡히는 중인 AI(CaughtBy·CaughtAt).
// v7(§68 GP5): 소음폭탄 → 사이렌 함정 — 갇힌 건물(Building)·갇힌 시각(CagedAt)·연타 수(Mash).
// v8(§68.7): 호박 마차 탈것(Carriages) — 소환 자리·방향·시각, 탄 시각, 도착 지점.
// v9(§68.9): 콜라 대포 탈것(Cannons) — 설치 자리·방향·시각, 탄 시각·겨눈 방향, 착지 지점·비행 시간.
// v10(§69 E3): 대포 비행 천장(Ceiling — 지하처럼 위가 막힌 곳에서 포물선이 천장을 넘지 않게).
public sealed class EscapeState : IEscapeStateView
{
    // public const byte FormatVersion = 11; // §74 P12: 사이렌 함정에 놓은 건물(Site)
    // public const byte FormatVersion = 12; // §89.24 하늘 대포 탑승(Cannon.Sky)
    // public const byte FormatVersion = 13; // §90
    // public const byte FormatVersion = 14;
    // public const byte FormatVersion = 15; // §110 R 아이템이 바닥·상자 위에 놓인 시각(Item.GroundAt — 1분 뒤 상자로)·W 무지개 상자 맞은 횟수(RainbowHits)
    // public const byte FormatVersion = 16; // Request1202 P1 #9·#18 술래 효과 종류(Slow.Kind — 껌 적중·껌 웅덩이·AI 잡기)
    // public const byte FormatVersion = 17; // Request1202 P1 #15 분신 AI(Decoy.Clone — 잡히면 되살아나지 않음)
    public const byte FormatVersion = 18; // Request1202 P2 #19 무지개 상자 2개(Rainbows — 칸마다 자리·상태·맞은 횟수)
    // was 14: // §99.5 필요한 재료 수·넣은 최대 수·마지막 재료 강화 시각 // §90 상자 내용 지연(Chest.Filled)·껌 웅덩이(Puddles)·술래 순간이동(Warps)·껌 맞음(Slows)·패러글라이더(Glides)·스파이 상자 차례(SpyGifts)·상자 리셋
    public const int BuildingCount = 5;   // §99.5 맵마다 재료 건물 최대 5곳(5번째는 4명 판에서 쉰다). 실제 수 = 씬의 건물 수(EscapeManager.BuildingCount)
    public const int ExitCount = 4;
    public const float RepairSeconds = 10f;      // 재료 넣기(수리) 게이지가 다 차는 시간(§25.5 E)
    public const float RepairDecayPerSecond = 0.01f; // 멈추면 초당 1%씩 줄어든다(10초 게이지가 0이 되려면 100초 — "매우 천천히")
    public const float DismantleSeconds = 20f;   // 스파이 해체 도구(§25.3 Q8)
    public const int RainbowCount = 2;           // Request1202 P2 #19 마녀 시간에 나타나는 무지개 상자 수(칸 번호 = 요청 A)

    public struct Item
    {
        public string Id;
        public ItemLocation Loc;
        public int A;
        public int B;
        public Vector3 Pos;
        public int Charges;
        public double GroundAt;   // §110 R 바닥·열린 상자 위에 놓인 시각(0 = 아님) — 1분 동안 아무도 안 주우면 상자로
    }

    // Request1202 P2 #19 무지개 상자 한 칸(§25.5 H). Anchor = 씬의 RainbowSpawn 번호(-1 = 놓지 않음 — 후보가 모자란 맵의 빈 칸).
    public struct RainbowBox
    {
        public int Anchor;
        public RainbowState State;
        public byte Hits;   // §110 W 술래가 내려찍은 횟수(3이면 부서짐, 금은 남음)

        public bool Placed => Anchor >= 0;
        public static RainbowBox Empty => new RainbowBox { Anchor = -1 };
    }

    public struct Chest
    {
        public int Anchor;  // 씬의 CHEST_Slot 번호
        public bool Spy;
        public bool Opened;
        public bool Filled; // §90 C8 열 때 내용을 정했다(연 뒤에도 내용 유지, 리셋 때 false)
    }

    // 사분면 건물 하나. 재료는 판마다 섞어 정한다(§25 결정).
    public struct Building
    {
        public string MaterialId;
        public bool Active;      // 이번 판에 수리해야 하는 건물(쓰지 않는 건물은 처음부터 가동)
        public int ItemIndex;    // 넣은 재료(-1 = 아직)
        public float Progress;   // ProgressAt 시각의 게이지(0~1)
        public double ProgressAt;
        public int Repairer;     // 지금 수리 중인 사람(0 = 없음) — 수리 중이면 차오르고, 아니면 줄어든다

        public bool Repaired => !Active || ItemIndex >= 0;

        // 지금 시각의 게이지(순수 계산): 수리 중이면 RepairSeconds에 걸쳐 차오르고, 아니면 천천히 줄어든다.
        public float ProgressAtTime(double now)
        {
            if (Repaired) return 1f;
            float dt = (float)System.Math.Max(0, now - ProgressAt);
            float value = Repairer != 0 ? Progress + dt / RepairSeconds : Progress - dt * RepairDecayPerSecond;
            return Mathf.Clamp01(value);
        }
    }

    // 스파이 로켓 칸(§25.5 J, §26.3.3): 맵별로 정한 재료(Accepts 중 하나). 수리키트는 칸을 50%씩 채운다(KitHalf).
    public struct Slot
    {
        public string Label;
        public string[] Accepts;
        public bool Prefilled;
        public int ItemIndex;
        public bool RocketFilled;
        public int Anchor;
        public bool KitHalf; // 수리키트로 50% 찼다

        public bool Filled => Prefilled || ItemIndex >= 0 || RocketFilled;
        public bool Allows(string itemId) => Accepts != null && System.Array.IndexOf(Accepts, itemId) >= 0;
        public float Progress => Filled ? 1f : KitHalf ? 0.5f : 0f;
    }

    // 수리키트 한 번(순수 계산, §26.3.3 Q7 사용자 제안): 0%인 칸이 있으면 0%인 칸 모두 50%, 없으면(남은 칸이 모두 50%) 한 칸을 100%로.
    // 그 한 칸 = 스파이가 그 재료를 들고 있지 않은 칸, 그런 칸이 없으면 첫 칸. 바뀐 칸이 없으면 false(로켓이 이미 완성).
    public static bool ApplyRepairKit(List<Slot> slots, System.Func<Slot, bool> heldBySpy)
    {
        bool anyEmpty = false;
        for (int i = 0; i < slots.Count; i++) if (!slots[i].Filled && !slots[i].KitHalf) { anyEmpty = true; break; }
        if (anyEmpty)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].Filled || slots[i].KitHalf) continue;
                Slot s = slots[i];
                s.KitHalf = true;
                slots[i] = s;
            }
            return true;
        }
        int pick = -1;
        for (int i = 0; i < slots.Count && pick < 0; i++) if (!slots[i].Filled && (heldBySpy == null || !heldBySpy(slots[i]))) pick = i;
        for (int i = 0; i < slots.Count && pick < 0; i++) if (!slots[i].Filled) pick = i;
        if (pick < 0) return false;
        Slot chosen = slots[pick];
        chosen.RocketFilled = true;
        slots[pick] = chosen;
        return true;
    }

    // 헬리콥터 모자 비행(§25.5 H): 쓴 사람과 쓴 시각. 모든 화면이 시각으로 같은 높이를 그린다.
    public struct Flight
    {
        public int Actor;
        public double StartAt;
    }

    // 괴물 사이렌 함정(옛 소음폭탄, §25.5 K·§68 GP5): 놓인 자리. 누가 근처 건물 수리를 시작하면 그 건물이 철창에 갇히고(CagedAt·Building),
    // 안의 사람들이 연타(Mash)로 부수거나 시간이 지나면 Spent, 그 뒤 쿨타임이 지나면 목록에서 빠진다. 치워도 Spent.
    public struct Bomb
    {
        public int Id;
        public int Owner;
        public Vector3 Pos;
        public bool Spent;
        public double SpentAt;
        public int Building;     // 갇힌 건물(-1 = 아직)
        public int Site;         // 놓은 재료 건물(§74 P12 — 건물당 하나). -1 = 모름
        public double CagedAt;   // 철창이 선 시각(0 = 아직)
        public int Mash;         // 철창 연타 수

        public bool Caged => CagedAt > 0 && !Spent;
    }

    // 맵에 깔린 AI(미끼, §25.5 L): 그 사람 모습으로 서 있다. 녹음기가 붙으면 VoiceAt부터 5~20초마다 주인의 녹음 목소리를 낸다(간격 = Seed, §26).
    // 괴물이 잡으면 CaughtBy·CaughtAt이 기록되고, 잡는 동작(GrabKill)이 끝나면 사라진다. Request1202 P1 #14: 사라진 뒤에도 기록은 남고
    // 10초 뒤 방장이 새 번호로 다시 깐다(DecoyRespawnRules). 분신(Clone, #15)은 되살아나지 않고 사라질 때 지운다.
    public struct Decoy
    {
        public int Id;
        public int Owner;
        public Vector3 Pos;
        public float Yaw;
        public double VoiceAt;
        public int Seed;
        public int CaughtBy;   // 잡은 괴물 액터(0 = 아직)
        public double CaughtAt;
        public bool Clone;     // Request1202 P1 #15 분신술 폭탄으로 생긴 AI(잡히면 되살아나지 않음)

        public bool Caught => CaughtBy != 0;
        // §109 B1 바주카 폭발로 잡힘은 CaughtBy를 음수(-괴물)로 쓴다(형식 그대로) — 손에 붙는 처형 연출 없이 그 자리에서 부서진다.
        public bool CaughtByBlast => CaughtBy < 0;
        public int Catcher => CaughtBy < 0 ? -CaughtBy : CaughtBy;
    }

    // 호박 마차 탈것(§68.7): 주인이 쓰면 Pos에 Yaw 방향으로 소환된다. 주인이 E를 누르면 BoardAt, 그때 방장이 도착 지점(Dest)을 정한다.
    // 시간표는 PumpkinCarriageRules(문 열림 → 들어감 → 닫힘 → 사라짐·도착). 타지 않으면 IdleSeconds 뒤, 탔으면 RemoveAt 뒤 방장이 지운다.
    public struct Carriage
    {
        public int Id;
        public int Owner;
        public Vector3 Pos;
        public float Yaw;
        public double SummonedAt;
        public double BoardAt;   // 0 = 아직 안 탐
        public Vector3 Dest;

        public bool Boarded => BoardAt > 0;
    }

    // 콜라 대포 탈것(§68.9): 주인이 쓰면 Pos에 Yaw 방향으로 설치된다. 주인이 E를 누르면 BoardAt·AimYaw(그때 보던 방향),
    // 방장이 착지 지점(Dest)과 비행 시간(Flight)을 정한다. 시간표는 ColaCannonRules.
    // Request1202 P1 #16: 소환 때 방장이 가장 먼 착지 방향을 골라 Yaw·AimYaw·Dest를 미리 채울 수 있다(CannonAimRules — 형식 그대로).
    public struct Cannon
    {
        public int Id;
        public int Owner;
        public Vector3 Pos;
        public float Yaw;
        public double SummonedAt;
        public double BoardAt;   // 0 = 아직 안 탐
        public float AimYaw;
        public Vector3 Dest;
        public float Flight;
        public float Ceiling;    // 비행 꼭대기 한계(월드 y, 0 = 위가 열림)
        // §89.24 하늘 대포(Heaven Of Bakery 섬 사이에 박힌 대포): 0 = 콜라 대포 아이템, n = 씬의 하늘 대포 n − 1번에 탄 기록.
        // 기본값 0이 콜라 대포라 예전 코드(콜라 대포 추가)는 그대로 맞다. Owner는 쿠키 액터 번호 또는 −AI 번호.
        public sbyte Sky;

        public bool Boarded => BoardAt > 0;
        public bool IsSky => Sky > 0;
        public int SkyIndex => Sky - 1;
    }

    public int Revision; // 방장이 커밋할 때마다 1씩 오른다 — 방장 화면은 늦게 도착한 옛 상태를 무시한다(F-18)
    internal readonly List<Item> Items = new List<Item>();
    internal readonly List<Chest> Chests = new List<Chest>();
    internal readonly List<Building> Buildings = new List<Building>();
    internal readonly List<Slot> RocketSlots = new List<Slot>();
    public int RocketAnchor = -1;   // 씬의 RocketSpawn 번호(-1 = 정하지 않음)
    public byte OpenExits;           // 열린 탈출구(비트 0~3 = 북·동·남·서)
    public double ExitsOpenedAt;
    public int RequiredBuildings;    // §99.5 탈출구가 열리는 재료 수(쿠키 + 1)
    public int MaxRepairedCount;     // §99.3 이 판에서 가장 많이 넣었던 재료 수(지옥 정도 — 내려가지 않음)
    public double RageSince;         // §99.5 마지막 재료 하나 남음이 처음 된 시각(0 = 아직) — 술래 강화, 그 판 끝까지
    internal readonly List<int> Escaped = new List<int>(); // 탈출구·모자로 나간 쿠키·스파이
    internal readonly List<int> Boarded = new List<int>(); // 로켓에 탄 스파이
    // public int RainbowAnchor = -1;
    // public RainbowState Rainbow;
    // public byte RainbowHits;   // §110 W 술래가 내려찍은 횟수(3이면 부서짐, 금은 남음)
    internal readonly RainbowBox[] Rainbows = NewRainbows();   // Request1202 P2 #19 칸 RainbowCount개(고정 — 직렬화도 이 수)
    // 0번 칸만 읽는 예전 이름 — EscapeAudioPresenter(ui-audio)가 Rainbows를 돌게 바뀔 때까지 남긴다. 새 코드는 Rainbows를 쓴다.
    public int RainbowAnchor => Rainbows[0].Anchor;
    public RainbowState Rainbow => Rainbows[0].State;
    public byte RainbowHits => Rainbows[0].Hits;
    private static RainbowBox[] NewRainbows()
    {
        var boxes = new RainbowBox[RainbowCount];
        for (int i = 0; i < boxes.Length; i++) boxes[i] = RainbowBox.Empty;
        return boxes;
    }

    public bool AnyRainbowPlaced
    {
        get
        {
            for (int i = 0; i < Rainbows.Length; i++) if (Rainbows[i].Placed) return true;
            return false;
        }
    }
    internal readonly List<Flight> Flights = new List<Flight>();
    internal readonly List<Bomb> Bombs = new List<Bomb>();
    internal readonly List<Decoy> Decoys = new List<Decoy>();
    internal readonly List<Carriage> Carriages = new List<Carriage>();
    internal readonly List<Cannon> Cannons = new List<Cannon>();
    public int NextId = 1; // 폭탄·AI·마차·대포 번호(지워져도 요청이 엉뚱한 것을 가리키지 않게)

    // §90 T2 monster warp (Request1202 #25): at At a door-open sound plays at the departure spot and the monster freezes (DepartSeconds);
    // at GoneAt it vanishes in smoke into that building's closet, knocks twice inside (RattleSeconds), then the door opens and it steps out.
    // All phase times derive from At (MonsterWarpRules).
    public struct Warp { public int Actor; public byte Building; public double At; }
    // §90 G6 껌 웅덩이(빗나간 껌 수류탄): 사라지지 않고, 주인별 최대 4개(가장 오래된 것부터 지움). 술래가 밟으면 TriggeredAt부터 3.5초 동안 줄며 사라진다.
    // 사이렌 함정(Bombs)과 따로 둔다 — 사이렌 규칙(칸 수·철창·건물)이 껌을 세지 않게.
    public struct Puddle { public int Id; public int Owner; public Vector3 Pos; public double PlacedAt; public double TriggeredAt; public int Victim; public bool Triggered => TriggeredAt > 0; }
    // §90 G6 껌에 맞은(또는 웅덩이를 밟은) 술래: At부터 GumTrapRules.SlowSeconds 동안 이동속도 50%.
    // Request1202 P1 #9·#18: 종류(Kind)에 따라 느려짐·스킬 봉인 길이가 다르다(MonsterEffectRules). 같은 술래·같은 종류는 하나만.
    public struct Slow { public int Actor; public double At; public MonsterEffectKind Kind; }
    // §90 P5 패러글라이더를 편 사람과 시각(펴는 동안 낙하 사망 없음, 6.5 m 아래에서만 잡힘).
    public struct Glide { public int Actor; public double At; }
    // §90 C8 스파이 상자 차례(스파이마다): 첫 상자 = 해체 도구, 그 뒤 로켓 부품 2 : 수리키트 1.
    public struct SpyGift { public int Actor; public bool Dismantle; public int Parts; public int Kits; }
    internal readonly List<Warp> Warps = new List<Warp>();
    internal readonly List<Puddle> Puddles = new List<Puddle>();
    internal readonly List<Slow> Slows = new List<Slow>();
    internal readonly List<Glide> Glides = new List<Glide>();
    internal readonly List<SpyGift> SpyGifts = new List<SpyGift>();
    public int ChestResets;      // §90 C8 상자를 되돌린 횟수(한 번이라도 되돌린 뒤에는 수리 끝난 재료도 다시 나온다)
    public bool ChestReset8Done; // §90 C8 8분 리셋은 한 번만

    public int GlideIndex(int actor)
    {
        for (int i = 0; i < Glides.Count; i++) if (Glides[i].Actor == actor) return i;
        return -1;
    }

    public int WarpIndex(int actor)
    {
        for (int i = 0; i < Warps.Count; i++) if (Warps[i].Actor == actor) return i;
        return -1;
    }

    public int SpyGiftIndex(int actor)
    {
        for (int i = 0; i < SpyGifts.Count; i++) if (SpyGifts[i].Actor == actor) return i;
        return -1;
    }

    public int ActiveBuildingCount
    {
        get
        {
            int n = 0;
            foreach (Building b in Buildings) if (b.Active) n++;
            return n;
        }
    }

    // §99.5 재료가 들어간 활성 건물 수(쉬는 건물은 세지 않는다)
    public int RepairedCount
    {
        get
        {
            int n = 0;
            foreach (Building b in Buildings) if (b.Active && b.ItemIndex >= 0) n++;
            return n;
        }
    }

    public bool AllBuildingsRepaired
    {
        get
        {
            if (Buildings.Count == 0) return false;
            foreach (Building b in Buildings) if (!b.Repaired) return false;
            return true;
        }
    }

    public bool RocketComplete
    {
        get
        {
            if (RocketSlots.Count == 0) return false;
            foreach (Slot s in RocketSlots) if (!s.Filled) return false;
            return true;
        }
    }

    public bool ExitOpen(int exit) => exit >= 0 && exit < ExitCount && (OpenExits & (1 << exit)) != 0;
    public bool AnyExitOpen => OpenExits != 0;

    // ---------------- read-only view (AgentPlan.md 4.3) ----------------
    // IEscapeStateView: same lists and values without copying. Fields keep their names, so these are explicit implementations.

    IReadOnlyList<Item> IEscapeStateView.Items => Items;
    IReadOnlyList<Chest> IEscapeStateView.Chests => Chests;
    IReadOnlyList<Building> IEscapeStateView.Buildings => Buildings;
    IReadOnlyList<Slot> IEscapeStateView.RocketSlots => RocketSlots;
    IReadOnlyList<int> IEscapeStateView.Escaped => Escaped;
    IReadOnlyList<int> IEscapeStateView.Boarded => Boarded;
    IReadOnlyList<Flight> IEscapeStateView.Flights => Flights;
    IReadOnlyList<Bomb> IEscapeStateView.Bombs => Bombs;
    IReadOnlyList<Decoy> IEscapeStateView.Decoys => Decoys;
    IReadOnlyList<Carriage> IEscapeStateView.Carriages => Carriages;
    IReadOnlyList<Cannon> IEscapeStateView.Cannons => Cannons;
    IReadOnlyList<Warp> IEscapeStateView.Warps => Warps;
    IReadOnlyList<Puddle> IEscapeStateView.Puddles => Puddles;
    IReadOnlyList<Slow> IEscapeStateView.Slows => Slows;
    IReadOnlyList<Glide> IEscapeStateView.Glides => Glides;
    IReadOnlyList<SpyGift> IEscapeStateView.SpyGifts => SpyGifts;
    int IEscapeStateView.Revision => Revision;
    int IEscapeStateView.RocketAnchor => RocketAnchor;
    byte IEscapeStateView.OpenExits => OpenExits;
    double IEscapeStateView.ExitsOpenedAt => ExitsOpenedAt;
    int IEscapeStateView.RequiredBuildings => RequiredBuildings;
    int IEscapeStateView.MaxRepairedCount => MaxRepairedCount;
    double IEscapeStateView.RageSince => RageSince;
    IReadOnlyList<RainbowBox> IEscapeStateView.Rainbows => Rainbows;
    int IEscapeStateView.NextId => NextId;
    int IEscapeStateView.ChestResets => ChestResets;
    bool IEscapeStateView.ChestReset8Done => ChestReset8Done;

    // ---------------- queries ----------------

    public int HeldItemAt(int actor, int slot)
    {
        for (int i = 0; i < Items.Count; i++)
            if (Items[i].Loc == ItemLocation.Held && Items[i].A == actor && Items[i].B == slot) return i;
        return -1;
    }

    public int HeldCount(int actor)
    {
        int n = 0;
        foreach (Item it in Items) if (it.Loc == ItemLocation.Held && it.A == actor) n++;
        return n;
    }

    public int ItemInChest(int chest)
    {
        for (int i = 0; i < Items.Count; i++)
            if (Items[i].Loc == ItemLocation.Chest && Items[i].A == chest) return i;
        return -1;
    }

    public int FlightIndex(int actor)
    {
        for (int i = 0; i < Flights.Count; i++) if (Flights[i].Actor == actor) return i;
        return -1;
    }

    public int DecoyIndex(int id)
    {
        for (int i = 0; i < Decoys.Count; i++) if (Decoys[i].Id == id) return i;
        return -1;
    }

    public int CarriageIndex(int id)
    {
        for (int i = 0; i < Carriages.Count; i++) if (Carriages[i].Id == id) return i;
        return -1;
    }

    // 이 사람이 탄 마차(BoardAt이 있는 것) 번호, 없으면 -1. 가장 최근 것부터(Request1202 #5: 옛 기록이 3초 남아 다시 탄 마차를 가리지 않게).
    public int RiddenCarriageOf(int actor)
    {
        for (int i = Carriages.Count - 1; i >= 0; i--) if (Carriages[i].Owner == actor && Carriages[i].Boarded) return i;
        return -1;
    }

    public int CannonIndex(int id)
    {
        for (int i = 0; i < Cannons.Count; i++) if (Cannons[i].Id == id) return i;
        return -1;
    }

    // 이 사람이 탄 대포(BoardAt이 있는 것) 번호, 없으면 -1.
    public int RiddenCannonOf(int actor)
    {
        // for (int i = 0; i < Cannons.Count; i++) if (Cannons[i].Owner == actor && Cannons[i].Boarded) return i;
        for (int i = Cannons.Count - 1; i >= 0; i--) if (Cannons[i].Owner == actor && Cannons[i].Boarded) return i;   // §89.24 가장 최근 것(하늘 대포 착지 뒤 쿨다운 동안 남은 옛 기록보다 새 탑승)
        return -1;
    }

    public int BombIndex(int id)
    {
        for (int i = 0; i < Bombs.Count; i++) if (Bombs[i].Id == id) return i;
        return -1;
    }

    // 괴물의 남은 소음폭탄 칸(순수 계산, §25.3 R7): 놓인 것과 터지거나 치운 지 cooldown이 안 지난 것이 칸을 차지한다.
    public int BombChargesLeft(int owner, int maxCharges, double now, float cooldown)
    {
        int used = 0;
        foreach (Bomb b in Bombs)
            if (b.Owner == owner && (!b.Spent || now < b.SpentAt + cooldown)) used++;
        return Mathf.Max(0, maxCharges - used);
    }

    // 탈출 판정의 단일 기준(방장이 쓴 상태만 — 본인이 쓰는 속성은 믿지 않는다, AuditFixPlan.md §8.2).
    // 탈출 = 탈출구·모자로 나갔거나 스파이 로켓에 탔다. 맵을 떠남 = 탈출과 같다(탈것 대기는 없어졌다).
    public bool HasEscaped(int actor) => Escaped.Contains(actor) || Boarded.Contains(actor);
    public bool HasLeftMap(int actor) => HasEscaped(actor);

    // ---------------- serialization ----------------

    public byte[] Encode()
    {
        using (var ms = new MemoryStream())
        using (var w = new BinaryWriter(ms))
        {
            w.Write(FormatVersion);
            w.Write(Revision);
            w.Write(NextId);
            w.Write(Items.Count);
            foreach (Item it in Items)
            {
                w.Write(it.Id ?? string.Empty);
                w.Write((byte)it.Loc);
                w.Write(it.A);
                w.Write(it.B);
                WriteVector(w, it.Pos);
                w.Write((byte)Mathf.Clamp(it.Charges, 0, 255));
                w.Write(it.GroundAt);
            }
            w.Write(Chests.Count);
            foreach (Chest c in Chests)
            {
                w.Write((byte)c.Anchor);
                w.Write(c.Spy);
                w.Write(c.Opened);
                w.Write(c.Filled);
            }
            w.Write(Buildings.Count);
            foreach (Building b in Buildings)
            {
                w.Write(b.MaterialId ?? string.Empty);
                w.Write(b.Active);
                w.Write(b.ItemIndex);
                w.Write(b.Progress);
                w.Write(b.ProgressAt);
                w.Write(b.Repairer);
            }
            WriteSlots(w, RocketSlots);
            w.Write(RocketAnchor);
            w.Write(OpenExits);
            w.Write(ExitsOpenedAt);
            WriteInts(w, Escaped);
            WriteInts(w, Boarded);
            w.Write((byte)Rainbows.Length);
            foreach (RainbowBox x in Rainbows) { w.Write(x.Anchor); w.Write((byte)x.State); w.Write(x.Hits); }
            w.Write(Flights.Count);
            foreach (Flight f in Flights) { w.Write(f.Actor); w.Write(f.StartAt); }
            w.Write(Bombs.Count);
            foreach (Bomb b in Bombs) { w.Write(b.Id); w.Write(b.Owner); WriteVector(w, b.Pos); w.Write(b.Spent); w.Write(b.SpentAt); w.Write(b.Building); w.Write(b.CagedAt); w.Write(b.Mash); w.Write(b.Site); }
            w.Write(Decoys.Count);
            foreach (Decoy d in Decoys) { w.Write(d.Id); w.Write(d.Owner); WriteVector(w, d.Pos); w.Write(d.Yaw); w.Write(d.VoiceAt); w.Write(d.Seed); w.Write(d.CaughtBy); w.Write(d.CaughtAt); w.Write(d.Clone); }
            w.Write(Carriages.Count);
            foreach (Carriage c in Carriages) { w.Write(c.Id); w.Write(c.Owner); WriteVector(w, c.Pos); w.Write(c.Yaw); w.Write(c.SummonedAt); w.Write(c.BoardAt); WriteVector(w, c.Dest); }
            w.Write(Cannons.Count);
            // foreach (Cannon c in Cannons) { w.Write(c.Id); w.Write(c.Owner); WriteVector(w, c.Pos); w.Write(c.Yaw); w.Write(c.SummonedAt); w.Write(c.BoardAt); w.Write(c.AimYaw); WriteVector(w, c.Dest); w.Write(c.Flight); w.Write(c.Ceiling); }
            foreach (Cannon c in Cannons) { w.Write(c.Id); w.Write(c.Owner); WriteVector(w, c.Pos); w.Write(c.Yaw); w.Write(c.SummonedAt); w.Write(c.BoardAt); w.Write(c.AimYaw); WriteVector(w, c.Dest); w.Write(c.Flight); w.Write(c.Ceiling); w.Write(c.Sky); }
            w.Write(Warps.Count);
            foreach (Warp x in Warps) { w.Write(x.Actor); w.Write(x.Building); w.Write(x.At); }
            w.Write(Puddles.Count);
            foreach (Puddle x in Puddles) { w.Write(x.Id); w.Write(x.Owner); WriteVector(w, x.Pos); w.Write(x.PlacedAt); w.Write(x.TriggeredAt); w.Write(x.Victim); }
            w.Write(Slows.Count);
            foreach (Slow x in Slows) { w.Write(x.Actor); w.Write(x.At); w.Write((byte)x.Kind); }
            w.Write(Glides.Count);
            foreach (Glide x in Glides) { w.Write(x.Actor); w.Write(x.At); }
            w.Write(SpyGifts.Count);
            foreach (SpyGift x in SpyGifts) { w.Write(x.Actor); w.Write(x.Dismantle); w.Write(x.Parts); w.Write(x.Kits); }
            w.Write(ChestResets);
            w.Write(ChestReset8Done);
            w.Write(RequiredBuildings);
            w.Write(MaxRepairedCount);
            w.Write(RageSince);
            w.Flush();
            return ms.ToArray();
        }
    }

    public static EscapeState Decode(byte[] data)
    {
        if (data == null || data.Length == 0) return null;
        try
        {
            using (var ms = new MemoryStream(data))
            using (var r = new BinaryReader(ms))
            {
                if (r.ReadByte() != FormatVersion) return null;
                var s = new EscapeState { Revision = r.ReadInt32(), NextId = r.ReadInt32() };
                int items = r.ReadInt32();
                for (int i = 0; i < items; i++)
                {
                    s.Items.Add(new Item
                    {
                        Id = r.ReadString(),
                        Loc = (ItemLocation)r.ReadByte(),
                        A = r.ReadInt32(),
                        B = r.ReadInt32(),
                        Pos = ReadVector(r),
                        Charges = r.ReadByte(),
                        GroundAt = r.ReadDouble(),
                    });
                }
                int chests = r.ReadInt32();
                for (int i = 0; i < chests; i++)
                    s.Chests.Add(new Chest { Anchor = r.ReadByte(), Spy = r.ReadBoolean(), Opened = r.ReadBoolean(), Filled = r.ReadBoolean() });
                int buildings = r.ReadInt32();
                for (int i = 0; i < buildings; i++)
                {
                    s.Buildings.Add(new Building
                    {
                        MaterialId = r.ReadString(),
                        Active = r.ReadBoolean(),
                        ItemIndex = r.ReadInt32(),
                        Progress = r.ReadSingle(),
                        ProgressAt = r.ReadDouble(),
                        Repairer = r.ReadInt32(),
                    });
                }
                ReadSlots(r, s.RocketSlots);
                s.RocketAnchor = r.ReadInt32();
                s.OpenExits = r.ReadByte();
                s.ExitsOpenedAt = r.ReadDouble();
                ReadInts(r, s.Escaped);
                ReadInts(r, s.Boarded);
                int rainbows = r.ReadByte();
                for (int i = 0; i < rainbows; i++)
                {
                    var x = new RainbowBox { Anchor = r.ReadInt32(), State = (RainbowState)r.ReadByte(), Hits = r.ReadByte() };
                    if (i < s.Rainbows.Length) s.Rainbows[i] = x;
                }
                int flights = r.ReadInt32();
                for (int i = 0; i < flights; i++) s.Flights.Add(new Flight { Actor = r.ReadInt32(), StartAt = r.ReadDouble() });
                int bombs = r.ReadInt32();
                for (int i = 0; i < bombs; i++)
                    s.Bombs.Add(new Bomb { Id = r.ReadInt32(), Owner = r.ReadInt32(), Pos = ReadVector(r), Spent = r.ReadBoolean(), SpentAt = r.ReadDouble(), Building = r.ReadInt32(), CagedAt = r.ReadDouble(), Mash = r.ReadInt32(), Site = r.ReadInt32() });
                int decoys = r.ReadInt32();
                for (int i = 0; i < decoys; i++)
                    s.Decoys.Add(new Decoy { Id = r.ReadInt32(), Owner = r.ReadInt32(), Pos = ReadVector(r), Yaw = r.ReadSingle(), VoiceAt = r.ReadDouble(), Seed = r.ReadInt32(), CaughtBy = r.ReadInt32(), CaughtAt = r.ReadDouble(), Clone = r.ReadBoolean() });
                int carriages = r.ReadInt32();
                for (int i = 0; i < carriages; i++)
                    s.Carriages.Add(new Carriage { Id = r.ReadInt32(), Owner = r.ReadInt32(), Pos = ReadVector(r), Yaw = r.ReadSingle(), SummonedAt = r.ReadDouble(), BoardAt = r.ReadDouble(), Dest = ReadVector(r) });
                int cannons = r.ReadInt32();
                for (int i = 0; i < cannons; i++)
                    // s.Cannons.Add(new Cannon { Id = r.ReadInt32(), Owner = r.ReadInt32(), Pos = ReadVector(r), Yaw = r.ReadSingle(), SummonedAt = r.ReadDouble(), BoardAt = r.ReadDouble(), AimYaw = r.ReadSingle(), Dest = ReadVector(r), Flight = r.ReadSingle(), Ceiling = r.ReadSingle() });
                    s.Cannons.Add(new Cannon { Id = r.ReadInt32(), Owner = r.ReadInt32(), Pos = ReadVector(r), Yaw = r.ReadSingle(), SummonedAt = r.ReadDouble(), BoardAt = r.ReadDouble(), AimYaw = r.ReadSingle(), Dest = ReadVector(r), Flight = r.ReadSingle(), Ceiling = r.ReadSingle(), Sky = r.ReadSByte() });
                int warps = r.ReadInt32();
                for (int i = 0; i < warps; i++) s.Warps.Add(new Warp { Actor = r.ReadInt32(), Building = r.ReadByte(), At = r.ReadDouble() });
                int puddles = r.ReadInt32();
                for (int i = 0; i < puddles; i++) s.Puddles.Add(new Puddle { Id = r.ReadInt32(), Owner = r.ReadInt32(), Pos = ReadVector(r), PlacedAt = r.ReadDouble(), TriggeredAt = r.ReadDouble(), Victim = r.ReadInt32() });
                int slows = r.ReadInt32();
                for (int i = 0; i < slows; i++) s.Slows.Add(new Slow { Actor = r.ReadInt32(), At = r.ReadDouble(), Kind = (MonsterEffectKind)r.ReadByte() });
                int glides = r.ReadInt32();
                for (int i = 0; i < glides; i++) s.Glides.Add(new Glide { Actor = r.ReadInt32(), At = r.ReadDouble() });
                int gifts = r.ReadInt32();
                for (int i = 0; i < gifts; i++) s.SpyGifts.Add(new SpyGift { Actor = r.ReadInt32(), Dismantle = r.ReadBoolean(), Parts = r.ReadInt32(), Kits = r.ReadInt32() });
                s.ChestResets = r.ReadInt32();
                s.ChestReset8Done = r.ReadBoolean();
                s.RequiredBuildings = r.ReadInt32();
                s.MaxRepairedCount = r.ReadInt32();
                s.RageSince = r.ReadDouble();
                return s;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[EscapeState] Decode failed: {e.Message}");
            return null;
        }
    }

    public EscapeState Clone() => Decode(Encode());

    private static void WriteVector(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
    private static Vector3 ReadVector(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());

    private static void WriteSlots(BinaryWriter w, List<Slot> slots)
    {
        w.Write(slots.Count);
        foreach (Slot s in slots)
        {
            w.Write(s.Label ?? string.Empty);
            string[] accepts = s.Accepts ?? new string[0];
            w.Write(accepts.Length);
            foreach (string a in accepts) w.Write(a ?? string.Empty);
            w.Write(s.Prefilled);
            w.Write(s.ItemIndex);
            w.Write(s.RocketFilled);
            w.Write((byte)Mathf.Clamp(s.Anchor, 0, 255));
            w.Write(s.KitHalf);
        }
    }

    private static void ReadSlots(BinaryReader r, List<Slot> slots)
    {
        int n = r.ReadInt32();
        for (int i = 0; i < n; i++)
        {
            var s = new Slot { Label = r.ReadString() };
            int a = r.ReadInt32();
            s.Accepts = new string[a];
            for (int k = 0; k < a; k++) s.Accepts[k] = r.ReadString();
            s.Prefilled = r.ReadBoolean();
            s.ItemIndex = r.ReadInt32();
            s.RocketFilled = r.ReadBoolean();
            s.Anchor = r.ReadByte();
            s.KitHalf = r.ReadBoolean();
            slots.Add(s);
        }
    }

    private static void WriteInts(BinaryWriter w, List<int> values)
    {
        w.Write(values.Count);
        foreach (int v in values) w.Write(v);
    }

    private static void ReadInts(BinaryReader r, List<int> values)
    {
        int n = r.ReadInt32();
        for (int i = 0; i < n; i++) values.Add(r.ReadInt32());
    }
}
