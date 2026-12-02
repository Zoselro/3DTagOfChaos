using System.Collections.Generic;
// using Photon.Pun; // AgentPlan.md 4.5: 오프라인 모드는 계약(OfflineRooms)으로 — 구현은 TagOfChaos.Photon
using UnityEngine;
using TagOfChaos.Networking;

// 오프라인 개발 부트스트랩. 자동 시작 기능은 일단 방 생성까지만 남겨뒀다 — 게임 룰(가마솥→준비→추격)
// 자동 시작은 §14.3 범위 밖의 별도 결정 사항.
// public class OfflineModeBootstrap : MonoBehaviourPunCallbacks
public class OfflineModeBootstrap : NetBehaviour
{
    private static IOfflineRoom Offline => OfflineRooms.Current;

    [SerializeField] private string testRoomName = "OfflineTestRoom";
    [SerializeField] private bool autoCreateRoom = false;
    [SerializeField] private bool spawnAsMonster = false;
    [Tooltip("혼자 테스트할 때 스파이로 시작한다(방에 들어가면 자기를 스파이 목록에 넣고 탈출 배치를 다시 짠다 — 스파이 상자·로켓 칸이 생긴다).")]
    [SerializeField] private bool spawnAsSpy = false;
    [Header("Giant monster test (Request1009Plan.md §64)")]
    [Tooltip("On: the giant monster always appears when the witch timer starts. Off: it never appears (offline room only — online uses GiantSettings.spawnChance, now 100%).")]
    [SerializeField] private bool spawnGiant = true;
    [Tooltip("Witch time (time attack) in seconds for the offline room. The giant's speed steps up every (this / 10) seconds.")]
    [SerializeField, Min(10)] private int witchTimeSeconds = 60;
    [Tooltip("Start the witch timer as soon as the hunt begins (normally it starts on the first escape), so the giant can be tested right away.")]
    [SerializeField] private bool startWitchTimerOnHunt = true;

    // 아이템 시험(오프라인 방에서만 — 방장 판정을 그대로 거친다): 사냥이 시작되면 시작 아이템을 칸 1~4에 쥐여 주고,
    // 키로 선택한 칸의 아이템을 바꾸거나(전체 아이템 순서대로) 횟수를 다시 채우거나 비운다. 무한 사용을 켜면 다 쓴 아이템이 그 칸에 다시 생긴다.
    [Header("Item test (offline room only)")]
    [Tooltip("Give items and enable the item test keys below.")]
    [SerializeField] private bool itemTest = true;
    [Tooltip("Item IDs put in slots 1-4 when the hunt starts (empty = leave the slot). IDs: ColaCannon, Pumpkin, Flashbang, GumTrap, Paraglider, Skates, Recorder, HeliHat, StunGun, Hammer, WaterBalloon, Dismantle, RepairKit, ...")]
    // [SerializeField] private string[] startItems = { "ColaCannon", "Pumpkin", "Flashbang", "BoxingGlove" }; // §90 G6 글러브 폐기
    [SerializeField] private string[] startItems = { "ColaCannon", "Pumpkin", "Flashbang", "GumTrap" };
    [Tooltip("A used-up item comes back in the same slot after a moment (endless testing).")]
    [SerializeField] private bool infiniteItems = true;
    [SerializeField] private KeyCode nextItemKey = KeyCode.F5;    // 선택한 칸 → 다음 아이템
    [SerializeField] private KeyCode previousItemKey = KeyCode.F6; // 선택한 칸 → 이전 아이템
    [SerializeField] private KeyCode refillKey = KeyCode.F7;      // 횟수·쿨타임 다시 채우기
    [SerializeField] private KeyCode clearKey = KeyCode.F8;       // 들고 있는 것 모두 비우기
    [Tooltip("Show the item test keys and the selected item at the top-left of the game view.")]
    [SerializeField] private bool showItemHelp = true;

    // 돌진 잡기 판정 재현(Request1009Plan.md §70.2.6): 혼자서도 "방장이 아닌 술래"처럼 판정받는다 — 방장 기록에 내 실제 위치 대신
    // 지연 + 초당 10번 패킷으로 받은 위치가 들어간다. Ignore Dash Intent를 켜면 돌진 예고를 쓰지 않는 예전 판정이 된다.
    [Header("Grab judgment test (offline room only)")]
    [Tooltip("Judge my monster as if it were a remote client: the master's position record gets 10 Hz packets delayed by the latency below.")]
    [SerializeField] private bool simulateRemoteMonster = false;
    [SerializeField, Range(0, 300)] private int simulatedLatencyMs = 80;
    [Tooltip("Ignore the dash intent (old judgment) to reproduce the rejected dash grabs.")]
    [SerializeField] private bool ignoreDashIntent = false;

    // 캐릭터 시험(Request1009Plan.md §85): 대기실을 거치지 않는 오프라인 방에서도 캐릭터를 고른다. 실제 게임과 같은 경로
    // (본인 Player Prop SkinIndex → PlayerSkinApplier가 모델을 바꿈)로 바꾸므로 부스러기 색·에이드공주 슬라임 같은 캐릭터별 효과도 그대로다.
    [Header("Character test (offline room only)")]
    [Tooltip("Character to start with: 0 = Cookie, 1 = Macaron, 2 = Montblanc, 3 = Lemonade, 4 = Bungeo (SkinCatalog order).")]
    [SerializeField, Min(0)] private int startCharacter = 0;
    [Tooltip("Switch to the next character while playing (hold Shift for the previous one).")]
    [SerializeField] private KeyCode nextCharacterKey = KeyCode.F9;

    private const float RefillDelay = 1f;
    private bool witchTimerStarted, itemsGiven, itemsCleared;
    private readonly string[] slotItems = new string[EscapeAuthority.InventorySlots]; // 무한 사용: 칸마다 마지막으로 준 아이템
    private readonly float[] emptySince = new float[EscapeAuthority.InventorySlots];
    private List<ItemSO> itemCycle;
    private GUIStyle helpStyle;

    // PlayerSpawner/MonsterTestSpawner가 참조하는 개발용 플래그 — 씬 배치 순서에 의존하지 않도록 static.
    public static bool SpawnAsMonster { get; private set; }
    // 오프라인 방에서 거대 괴물이 나올지(체크박스). 이 부트스트랩이 없는 씬·온라인에서는 null(확률로 정한다).
    public static bool? GiantOverride { get; private set; }

    private void Awake()
    {
        Offline.Active = true; // 예전 PhotonNetwork.OfflineMode = true
        SpawnAsMonster = spawnAsMonster;
        GiantOverride = spawnGiant;
    }

    // 혼자 스파이로 시험할 때: 방에 들어가면 자기를 스파이 목록에 넣는다.
    // 마녀 시간(초)은 늘 이 값으로 정한다(§64 — 거대 괴물 속도 단계 = 마녀 시간 ÷ 10).
    public override void OnJoinedRoom()
    {
        if (!Offline.Active) return;
        SetCharacter(startCharacter);
        var props = new NetProps { [NetKeys.TimeAttackDuration] = witchTimeSeconds };
        // if (spawnAsSpy && !spawnAsMonster)
        // {
        //     props[NetKeys.SpyActorNumbers] = new[] { Net.Session.LocalSlot() };
        //     props[NetKeys.EscapeState] = null; // 스파이가 있는 판으로 탈출 배치를 다시 짠다
        // }
        // 혼자 술래로 시험(§90): 몸만 술래로 낳으면 방의 술래 목록이 비어 방장이 쿠키로 본다 — 바주카포(던지기 거절)·순간이동(T 무반응)·수색 폭탄이 막힌다.
        // 술래 목록에 자기를 넣고 탈출 배치를 다시 짜며, 남은 쿠키가 없어도 판이 끝나지 않게 한다(에디터 전용).
        // if (spawnAsMonster)
        // {
        //     props[NetKeys.MonsterActorNumbers] = new[] { Net.Session.LocalSlot() };
        //     props[NetKeys.EscapeState] = null;
        AddRoleProps(props, spawnAsSpy, spawnAsMonster, Net.Session.LocalSlot()); // Request1127 10부: 러너도 역할 값을 쓴다(시작할 때 역할 카드)
        if (spawnAsMonster)
        {
#if UNITY_EDITOR
            EscapeRules.EditorKeepAlive = true;
#endif
        }
        Net.State.SetRoom(props);
    }

    // 오프라인 방의 역할 값 — 실제 판에서 시작 버튼이 쓰는 것과 같게 한다(Request1127 10부 역할 카드가 이 값을 기다린다).
    // 스파이: 스파이 목록에 나 + 탈출 배치 다시 짜기. 술래: 술래 목록에 나 + 탈출 배치 다시 짜기.
    // 러너: 빈 스파이 목록(실제 판의 "스파이 0명"과 같다 — 스파이 목록을 읽는 곳은 모두 빈 목록과 없음을 똑같이 0명으로 본다).
    public static void AddRoleProps(NetProps props, bool asSpy, bool asMonster, int localSlot)
    {
        if (asMonster)
        {
            props[NetKeys.MonsterActorNumbers] = new[] { localSlot };
            props[NetKeys.EscapeState] = null;
            return;
        }
        if (asSpy)
        {
            props[NetKeys.SpyActorNumbers] = new[] { localSlot };
            props[NetKeys.EscapeState] = null; // 스파이가 있는 판으로 탈출 배치를 다시 짠다
            return;
        }
        props[NetKeys.SpyActorNumbers] = new int[0];
    }

    // PhotonNetwork.OfflineMode와 SpawnAsMonster는 static이라 씬이 바뀌어도 남는다. 에디터에서 이 테스트 씬 다음에
    // 다른 씬을 실행할 때 오프라인 상태가 이어지지 않도록 되돌린다(research.md §8.23).
    private void OnDestroy()
    {
        SpawnAsMonster = false;
        GiantOverride = null;
#if UNITY_EDITOR
        EscapeRules.EditorKeepAlive = false;
#endif
        PositionHistory.DebugRemoteLatency = -1f;
        MonsterDashLedger.DebugIgnore = false;
        if (Offline.Active && !Net.Session.InRoom) Offline.Active = false;
    }

    // 사냥이 시작되면 마녀 타이머를 바로 시작한다(시험용 — 원래는 첫 탈출 때). 쿠키 자리를 앞 샷으로.
    private void Update()
    {
        PositionHistory.DebugRemoteLatency = simulateRemoteMonster ? simulatedLatencyMs / 1000f : -1f;
        MonsterDashLedger.DebugIgnore = simulateRemoteMonster && ignoreDashIntent;
        if (itemTest) UpdateItemTest();
        UpdateCharacterTest();
        if (!startWitchTimerOnHunt || witchTimerStarted || !Offline.Active || !Net.Session.IsHost) return;
        if (GamePhaseState.Current != GamePhase.Hunt || EscapeManager.Instance == null || EscapeManager.Instance.State == null) return;
        witchTimerStarted = true;
        HideOrSeekPlayer cookie = FindFirstObjectByType<HideOrSeekPlayer>();
        EscapeManager.Instance.StartWitchTimer(cookie != null ? cookie.transform.position : Vector3.zero);
    }

    // ---------------- 캐릭터 시험 ----------------

    private static int CharacterCount()
    {
        SkinCatalogSO catalog = GameSettings.Current != null ? GameSettings.Current.CharacterCatalog : null;
        return catalog != null ? catalog.Count : 0;
    }

    // 다음(step = +1)·이전(-1) 캐릭터 번호 — 끝에서 처음으로 돈다.
    public static int NextCharacter(int current, int step, int count)
    {
        if (count <= 0) return 0;
        return ((current + step) % count + count) % count;
    }

    private static int LocalCharacter() =>
        Offline.HasLocalPlayer ? PlayerSkinApplier.CharacterIndexOf(NetPlayer.Local) : 0;

    // 내 캐릭터를 바꾼다: SkinIndex(본인 Player Prop). 오프라인 방에 판의 배정(CharacterAssignments)이 있으면 그 안의 내 칸도 같이 바꾼다.
    private void SetCharacter(int index)
    {
        if (!Offline.Active || !Offline.HasLocalPlayer) return;
        int count = CharacterCount();
        if (count > 0) index = Mathf.Clamp(index, 0, count - 1);
        Net.State.SetPlayer(Net.Session.Local, new NetProps { { NetKeys.SkinIndex, index }, { NetKeys.SkinPickedAt, Net.Clock.Time } }); // Request1202 #7: 고른 시각도 함께
        if (Net.Session.InRoom && RoomState.TryGetIntArray(NetKeys.CharacterAssignments, out int[] assigned))
        {
            int[] copy = (int[])assigned.Clone();
            for (int i = 0; i + 1 < copy.Length; i += 2)
                if (copy[i] == Net.Session.LocalSlot()) copy[i + 1] = index;
            Net.State.SetRoom(new NetProps { { NetKeys.CharacterAssignments, copy } });
        }
    }

    private void UpdateCharacterTest()
    {
        if (!Offline.Active || !Net.Session.InRoom || SpawnAsMonster || !Input.GetKeyDown(nextCharacterKey)) return;
        bool back = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        SetCharacter(NextCharacter(LocalCharacter(), back ? -1 : 1, CharacterCount()));
    }

    // ---------------- 아이템 시험 ----------------

    private void UpdateItemTest()
    {
        if (!TryItemContext(out EscapeAuthority auth, out int actor)) return;
        if (!itemsGiven)
        {
            itemsGiven = true;
            for (int slot = 0; slot < slotItems.Length && slot < startItems.Length; slot++)
                if (!string.IsNullOrEmpty(startItems[slot]) && auth.DevGive(actor, startItems[slot], slot)) slotItems[slot] = startItems[slot];
        }
        int selected = PlayerInventory.Local != null ? PlayerInventory.Local.Selected : 0;
        if (Input.GetKeyDown(nextItemKey)) GiveCycled(auth, actor, selected, +1);
        if (Input.GetKeyDown(previousItemKey)) GiveCycled(auth, actor, selected, -1);
        if (Input.GetKeyDown(refillKey)) auth.DevRefill(actor);
        if (Input.GetKeyDown(clearKey))
        {
            auth.DevClear(actor);
            for (int i = 0; i < slotItems.Length; i++) slotItems[i] = null; // 비운 칸은 무한 사용으로 다시 채우지 않는다
        }
        if (infiniteItems) RefillUsedUp(auth, actor);
    }

    // 오프라인 방에서 사냥 중이고 내 캐릭터가 쿠키·스파이일 때만.
    private bool TryItemContext(out EscapeAuthority auth, out int actor)
    {
        auth = null;
        actor = -1;
        if (SpawnAsMonster || EscapeManager.Instance == null || EscapeManager.Instance.State == null || !Offline.HasLocalPlayer) return false;
        GamePhase phase = GamePhaseState.Current;
        if (phase != GamePhase.Hunt && phase != GamePhase.TimeAttack) return false;
        auth = EscapeManager.Instance.OfflineAuthority;
        actor = Net.Session.LocalSlot();
        return auth != null && !RoomState.IsMonster(actor);
    }

    // 선택한 칸의 아이템을 전체 아이템 목록에서 다음(이전) 것으로 바꾼다. 도구가 먼저, 그다음 재료.
    private void GiveCycled(EscapeAuthority auth, int actor, int slot, int step)
    {
        List<ItemSO> cycle = ItemCycle();
        if (cycle.Count == 0) return;
        int current = cycle.FindIndex(i => i.ItemId == slotItems[slot]);
        int next = current < 0 ? (step > 0 ? 0 : cycle.Count - 1) : (current + step + cycle.Count) % cycle.Count;
        for (int k = 0; k < cycle.Count && auth.ExcludesItem(cycle[next].ItemId); k++) next = (next + (step >= 0 ? 1 : -1) + cycle.Count) % cycle.Count;   // §89.25 이 맵에서 뺀 아이템은 건너뜀
        if (auth.DevGive(actor, cycle[next].ItemId, slot)) slotItems[slot] = cycle[next].ItemId;
    }

    // 무한 사용: 내가 준 아이템이 다 쓰여 칸이 비면 RefillDelay 뒤 다시 준다.
    private void RefillUsedUp(EscapeAuthority auth, int actor)
    {
        EscapeState s = EscapeManager.Instance.State;
        for (int slot = 0; slot < slotItems.Length; slot++)
        {
            if (string.IsNullOrEmpty(slotItems[slot])) continue;
            int held = s.HeldItemAt(actor, slot);
            if (held >= 0)
            {
                emptySince[slot] = 0f;
                if (s.Items[held].Id != slotItems[slot]) slotItems[slot] = s.Items[held].Id; // 주운 것으로 바뀌었으면 그것을 기억
                continue;
            }
            if (emptySince[slot] <= 0f) { emptySince[slot] = Time.time; continue; }
            if (Time.time - emptySince[slot] < RefillDelay) continue;
            emptySince[slot] = 0f;
            auth.DevGive(actor, slotItems[slot], slot);
        }
    }

    private List<ItemSO> ItemCycle()
    {
        if (itemCycle != null) return itemCycle;
        itemCycle = new List<ItemSO>();
        EscapeCatalogSO catalog = EscapeManager.Instance != null ? EscapeManager.Instance.Catalog : null;
        if (catalog == null) return itemCycle;
        foreach (ItemSO item in catalog.Items)
        {
            if (item == null) continue;
            // 괴물 스킬(사이렌 함정·수색 폭탄)은 손에 드는 아이템이 아니다
            if (item.IsTool && (item.Tool.Kind == ToolKind.NoiseBomb || item.Tool.Kind == ToolKind.SearchBomb)) continue;
            itemCycle.Add(item);
        }
        itemCycle.Sort((a, b) => b.IsTool.CompareTo(a.IsTool));
        return itemCycle;
    }

    private void OnGUI()
    {
        if (helpStyle == null) helpStyle = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 13, richText = true };
        if (showItemHelp && Offline.Active && Net.Session.InRoom && !SpawnAsMonster)
        {
            SkinCatalogSO catalog = GameSettings.Current != null ? GameSettings.Current.CharacterCatalog : null;
            int c = LocalCharacter();
            string label = catalog != null ? catalog.GetLabel(c) : string.Empty;
            GUI.Box(new Rect(10f, 58f, 520f, 24f), "<b>Character</b>  " + c + " " + label + "   " + nextCharacterKey + " next (Shift = prev)", helpStyle);
        }
        if (!itemTest || !showItemHelp || !TryItemContext(out _, out int actor)) return;
        int selected = PlayerInventory.Local != null ? PlayerInventory.Local.Selected : 0;
        ItemSO item = PlayerInventory.Local != null ? PlayerInventory.Local.ItemAt(selected) : null;
        string text = "<b>Item test</b>  slot " + (selected + 1) + ": " + (item != null ? item.ItemId : "(empty)")
            + "\n" + nextItemKey + "/" + previousItemKey + " next/prev item   " + refillKey + " refill   " + clearKey + " clear"
            + (infiniteItems ? "   (infinite)" : "");
        GUI.Box(new Rect(10f, 10f, 520f, 44f), text, helpStyle);
    }

    private void Start()
    {
        if (!autoCreateRoom) return;
        if (!Offline.Active) return;

        Offline.CreateRoom(testRoomName);
    }
}
