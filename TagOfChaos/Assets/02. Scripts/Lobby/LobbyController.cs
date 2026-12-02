using System.Collections.Generic;
// using Photon.Pun; // AgentPlan.md 4.5: Photon 지역 접속은 지역 접속 계약(RegionServices)이 한다 — 구현은 TagOfChaos.Photon
// using Photon.Realtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TagOfChaos.Networking;

// public class LobbyController : MonoBehaviourPunCallbacks
public class LobbyController : MonoBehaviour, IRegionListener
{
    // 빌드 버전(Player Settings → Version, Application.version)이 다르면 Photon이 매치메이킹을 나눠 서로의 방이 보이지 않고 들어갈 수 없다(§71 Q4).
    // 새 빌드를 만들 때마다 Player Settings의 Version을 올린다. 예전 수동 번호의 마지막 값은 "6"이었다.
    private static string GameVersion => Application.version; // 빌드가 바뀌면 올려서 이전 버전 클라이언트와 매치메이킹이 섞이지 않게 함(2: 채팅·들기 RPC 서명 변경, AuditFixPlan.md P4 / 3: 대기실 문 이벤트·다시 생김 알림, Request1009Plan.md §22 / 4: 마녀 연출 시각표, §23 / 5: 마녀 도착 3테이크·3배, §24 / 6: 게임 구성 개편, §25)

    // [SerializeField] private TMP_InputField userIdInput; // Request1127 6부 G2: 닉네임 칸 없앰(Steam 프로필 이름 / Photon 자동 이름)
    [SerializeField] private TMP_InputField roomNameInput;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private Transform roomListContent;
    [SerializeField] private RoomListItem roomListItemPrefab;
    [SerializeField] private TMP_Text emptyListText; // Request1127 12부 L3: 방 목록이 비었을 때 안내(문구는 프리팹 값)
    [SerializeField] private Button refreshButton;

    [Header("Room Settings (Request1009Plan.md §25.5 A)")]
    [SerializeField] private RoomSettingField playersField;
    [UnityEngine.Serialization.FormerlySerializedAs("timeLimitField")]
    // [SerializeField] private RoomSettingField spyCountField; // Request1127 6부 G2: 스파이 칸 없앰(늘 1명, §99.4)

    // 서버 지역(EscapeVisualPlan.md §1.1, 2026-10-03 다시 살림 — Request1003Plan.md §1). 방은 한 지역 서버 안에만 있으므로
    // 지역을 고르지 않고 접속하면 PC마다 핑이 좋은 지역에 따로 붙어 서로의 방이 보이지 않는다 — 늘 고른 지역으로 접속한다.
    [Header("Region")]
    [Tooltip("로비에서 볼 지역 — 고르면 그 지역으로 다시 접속해 그 지역의 방 목록을 보여준다")]
    [SerializeField] private RegionSelector viewRegion;
    [Tooltip("방을 만들 지역(타임어택 칸 밑) — 지금 접속한 지역과 다르면 다시 접속한 뒤 방을 만든다")]
    [SerializeField] private RegionSelector createRegion;

    [Header("Feedback Messages (set in inspector)")] // 코드에 한글을 넣지 않는 프로젝트 규칙 — 표시 문구는 프리팹에서 입력
    [SerializeField] private string enterRoomNameMessage = "Enter a room name.";
    // [SerializeField] private string enterUserIdMessage = "Enter a user ID."; // Request1127 6부 G2: 닉네임 칸이 없어 쓰지 않는다
    [SerializeField] private string roomNameExistsMessage = "A room with this name already exists.";
    [SerializeField] private string noRoomAvailableMessage = "No room is available to join.";
    [SerializeField] private string cannotJoinRoomMessage = "Cannot join this room.";
    [SerializeField] private string kickedMessage = "You were kicked by the host."; // Request1009Plan.md §19.6
    [SerializeField] private string regionMoveFailedMessage = "Could not follow the room to the new region.";

    // private readonly Dictionary<string, RoomInfo> cachedRoomList = new Dictionary<string, RoomInfo>();
    private readonly Dictionary<string, RoomListing> cachedRoomList = new Dictionary<string, RoomListing>(); // §115 S3: 감싸는 층 방 목록
    private readonly Dictionary<string, RoomListItem> roomListItems = new Dictionary<string, RoomListItem>();

    // 방 목록 새로고침(GameFixPlan.md F3). OnRoomListUpdate는 변경분만 주므로 한 번 놓치면 그 방이 다음 변경 때까지
    // 보이지 않는다. Photon은 로비에 새로 들어올 때 전체 목록을 다시 보내므로, 로비를 나갔다 다시 들어간다.
    // 연타로 로비를 계속 드나들지 않도록 잠시 버튼을 막는다.
    private const float RefreshCooldown = 2f;
    private float refreshReadyTime;
    private bool rejoinLobbyAfterLeave;

    // 지역 바꾸기: 끊고(OnDisconnected) → targetRegion으로 다시 접속. 다른 지역에 방을 만들거나(로비) 옮겨 간 방에 들어갈 때(대기실의
    // 지역 변경, RegionMove)는 접속 뒤 바로 만든다/들어간다.
    private string targetRegion;
    private bool reconnectAfterDisconnect;
    private string pendingRoomName;
    // private RoomOptions pendingRoomOptions; // 지역 옮기기(RegionMove — Photon만)용
    private int pendingMaxPlayers;          // 지역 옮기기(RegionMove — Photon만)용
    private NetProps pendingInitialState;
    private RoomSpec pendingRoomSpec;       // §115 S3: 다른 지역에 방 만들기(감싸는 층으로 만든다)
    private bool pendingJoinOrCreate; // true = 지역 옮기기(같은 이름의 방에 들어가거나 먼저 도착했으면 만든다)

    private static IRegionService Regions => RegionServices.Current;
    private IRegionService listeningRegions; // OnEnable에서 알림을 받으려고 붙은 지역 접속 구현
    private static string CurrentRegion => RegionCodes.Current;

    // §115 S3: 지역 고르기·옮기기는 Photon만 가진 기능이다(Steam은 Valve 중계가 길을 고른다)
    // AgentPlan.md 4.5: 지역 접속 구현(Photon 전용 어셈블리)이 없는 빌드에서도 지역 칸을 숨긴다
    private static bool HasRegions => (Net.Session.Capabilities & NetCapabilities.RegionSelect) != 0 && Regions.Available;

    // §115 S3: 방 목록·입장·실패는 감싸는 층(Net.Lobby)의 알림으로 받는다
    // 지역 접속 알림(예전 PUN 콜백 OnConnectedToMaster·OnDisconnected·OnJoinedLobby·OnLeftLobby)도 켜져 있는 동안만 받는다
    private void OnEnable()
    {
        listeningRegions = Regions;
        listeningRegions.AddListener(this);
        Net.Lobby.RoomListUpdated += OnRoomList;
        Net.Lobby.Joined += OnLobbyJoined;
        Net.Lobby.JoinFailed += OnLobbyFailed;
    }

    private void OnDisable()
    {
        listeningRegions?.RemoveListener(this); // 켤 때 붙은 그 서비스에서 뗀다(그 사이 등록이 바뀌어도 남지 않게)
        listeningRegions = null;
        Net.Lobby.RoomListUpdated -= OnRoomList;
        Net.Lobby.Joined -= OnLobbyJoined;
        Net.Lobby.JoinFailed -= OnLobbyFailed;
    }

    private void Awake()
    {
        // #Critical: LoadLevel()이 방 전체에 씬 전환을 자동 동기화하게 함 (PunBasics-Tutorial 관례)
        // PhotonNetwork.AutomaticallySyncScene = true;
        // PhotonNetwork.GameVersion = GameVersion;
        Regions.Prepare(GameVersion); // AgentPlan.md 4.5: 위 두 줄은 지역 접속 구현이 한다
        // 마녀 타이머 줄은 없앴다(§79 — 10분 고정, RoomState.WitchTimerMinutes)
        // if (spyCountField != null) spyCountField.gameObject.SetActive(false); // §99.4 스파이는 늘 1명 — 고르는 칸을 숨긴다
        // §109 S1 방 목록 휠 스크롤이 느렸다(유니티 기본 1) — 설정 창과 같은 빠르기로
        ScrollRect roomScroll = roomListContent != null ? roomListContent.GetComponentInParent<ScrollRect>(true) : null;
        if (roomScroll != null) ScrollSensitivityApplier.Apply(roomScroll, new FixedScrollSpeed(UiScrollTuning.RoomList));
        // Request1127 R6: Steam도 빌드 버전(로비 데이터 proto)으로 방 목록을 나눈다
        Debug.Log($"[Lobby] Game version {GameVersion} ({Net.Mode}) — only players with the same build version can see and join each other's rooms.");
    }


    private void Start()
    {
        // userIdInput.text = !string.IsNullOrEmpty(PhotonNetwork.NickName) ? PhotonNetwork.NickName : "Player" + Random.Range(1000, 10000);
        // string nick = Net.Lobby.Nickname;
        // userIdInput.text = !string.IsNullOrEmpty(nick) ? nick : "Player" + Random.Range(1000, 10000); // 기본값, 직접 수정 가능
        LobbyNickname.Apply(); // Request1127 6부 G2
        if (LobbyKick.ConsumeKickedNotice()) ShowError(kickedMessage); // 대기실에서 강퇴되어 돌아왔다

        if (!HasRegions)
        {
            // §115 S3: 지역이 없는 방식(Steam): 지역 칸을 숨기고 방 목록만 받는다
            if (viewRegion != null) viewRegion.gameObject.SetActive(false);
            if (createRegion != null) createRegion.gameObject.SetActive(false);
            Net.Lobby.Connect();
            return;
        }

        string region = CurrentRegion ?? RegionCodes.Saved;
        if (RegionMove.HasPending) // 대기실에서 호스트가 지역을 바꿔 방을 옮기는 중
        {
            region = RegionMove.PendingRegion;
            pendingRoomName = RegionMove.PendingRoomName;
            // pendingRoomOptions = RegionMove.PendingOptions;
            pendingMaxPlayers = RegionMove.PendingMaxPlayers;
            pendingInitialState = RegionMove.PendingInitialState;
            pendingJoinOrCreate = true;
        }
        if (viewRegion != null)
        {
            viewRegion.SetCode(region);
            viewRegion.Changed += OnViewRegionChanged;
        }
        if (createRegion != null) createRegion.SetCode(region);
        SwitchRegion(region);
    }

    private void OnDestroy()
    {
        if (viewRegion != null) viewRegion.Changed -= OnViewRegionChanged;
    }

    private void OnViewRegionChanged(string code)
    {
        RegionCodes.Saved = code;
        if (createRegion != null) createRegion.SetCode(code);
        SwitchRegion(code);
    }

    // 이미 그 지역에 붙어 있으면 로비만 들어가고(또는 기다리던 방 만들기·들어가기), 아니면 끊고 다시 접속한다.
    private void SwitchRegion(string region)
    {
        Debug.Log($"[Lobby] Switch region {CurrentRegion ?? "-"} -> {region}" + (pendingRoomName != null ? $" (then room '{pendingRoomName}')" : ""));
        targetRegion = region;
        if (Regions.Connected && CurrentRegion == region)
        {
            if (Regions.Ready && !Regions.InLobby && !Net.Session.InRoom)
            {
                if (!RunPendingRoom()) Regions.JoinLobby();
            }
            return; // 아직 마스터 서버로 돌아가는 중이면 OnConnectedToMaster가 이어서 한다
        }
        cachedRoomList.Clear();
        ClearRoomListView();
        if (Regions.Connected)
        {
            reconnectAfterDisconnect = true;
            Regions.Disconnect();
        }
        else
        {
            Regions.Connect(region);
        }
    }

    // 설정 에셋은 건드리지 않고 사본에 지역만 넣어 접속한다(ConnectToRegion은 PUN에서 사용 중단 예정).
    // private static void ConnectToRegion(string region) — AgentPlan.md 4.5: 지역 접속 구현(IRegionService.Connect)으로 옮겼다

    // public override void OnDisconnected(DisconnectCause cause)
    public void OnRegionDisconnected()
    {
        if (!reconnectAfterDisconnect) return;
        reconnectAfterDisconnect = false;
        Regions.Connect(targetRegion);
    }

    // 기다리던 방 만들기·들어가기가 있으면 실행하고 true.
    private bool RunPendingRoom()
    {
        if (pendingRoomName == null) return false;
        string name = pendingRoomName;
        // RoomOptions options = pendingRoomOptions;
        int maxPlayers = pendingMaxPlayers;
        NetProps initialState = pendingInitialState;
        bool joinOrCreate = pendingJoinOrCreate;
        pendingRoomName = null;
        // pendingRoomOptions = null;
        pendingMaxPlayers = 0;
        pendingInitialState = null;
        pendingJoinOrCreate = false;
        RoomSpec spec = pendingRoomSpec;
        pendingRoomSpec = null;
        // if (joinOrCreate) PhotonNetwork.JoinOrCreateRoom(name, options, TypedLobby.Default); // 지역 옮기기(Photon만)
        if (joinOrCreate) Regions.JoinOrCreate(name, maxPlayers, initialState); // 지역 옮기기(Photon만)
        // else PhotonNetwork.CreateRoom(name, options, TypedLobby.Default);
        else if (spec != null) Net.Lobby.CreateRoom(spec); // §115 S3
        return true;
    }

    private void Update()
    {
        // bool connected = PhotonNetwork.IsConnectedAndReady && !reconnectAfterDisconnect;
        // Request1127: Steam·Local은 Photon에 접속하지 않는다 — 감싸는 층 로비 접속으로 새로고침 버튼을 켠다
        bool connected = HasRegions ? Regions.Ready && !reconnectAfterDisconnect : Net.Lobby.IsConnected;
        if (viewRegion != null) viewRegion.SetInteractable(connected && pendingRoomName == null && !RegionMove.HasPending);
        if (refreshButton == null) return;
        bool ready = Time.unscaledTime >= refreshReadyTime && connected && !rejoinLobbyAfterLeave;
        if (refreshButton.interactable != ready) refreshButton.interactable = ready;
    }

    public void OnRefreshButtonClicked()
    {
        if (!HasRegions)
        {
            // §115 S3: Steam은 목록을 다시 요청하면 된다
            if (Time.unscaledTime < refreshReadyTime) return;
            refreshReadyTime = Time.unscaledTime + RefreshCooldown;
            Net.Lobby.Connect();
            return;
        }
        if (Time.unscaledTime < refreshReadyTime || !Regions.Ready || rejoinLobbyAfterLeave) return;
        refreshReadyTime = Time.unscaledTime + RefreshCooldown;

        if (Regions.InLobby)
        {
            rejoinLobbyAfterLeave = true;
            Regions.LeaveLobby(); // OnRegionLobbyLeft에서 다시 들어간다
        }
        else
        {
            Regions.JoinLobby();
        }
    }

    // public override void OnLeftLobby()
    public void OnRegionLobbyLeft()
    {
        if (!rejoinLobbyAfterLeave) return;
        rejoinLobbyAfterLeave = false;
        Regions.JoinLobby(); // OnRegionLobbyJoined가 목록을 비우고, 곧 전체 목록이 OnRoomList로 온다
    }

    // public override void OnConnectedToMaster()
    public void OnRegionConnected(string serverRegion)
    {
        Debug.Log($"[Lobby] Connected to region {serverRegion}.");
        if (!RunPendingRoom()) Regions.JoinLobby();
    }

    // public override void OnJoinedLobby()
    public void OnRegionLobbyJoined()
    {
        cachedRoomList.Clear();
        ClearRoomListView();
    }

    // public override void OnRoomListUpdate(List<RoomInfo> roomList) … (§115 S3: 감싸는 층이 바뀐 것을 모아 전체 목록으로 준다)
    private void OnRoomList(IReadOnlyList<RoomListing> rooms)
    {
        cachedRoomList.Clear();
        for (int i = 0; i < rooms.Count; i++) cachedRoomList[rooms[i].Key] = rooms[i]; // IsOpen==false여도 목록에는 남겨둔다 (0.1-5)
        RefreshRoomListView();
    }

    private void RefreshRoomListView()
    {
        foreach (var kv in cachedRoomList)
        {
            if (!roomListItems.TryGetValue(kv.Key, out RoomListItem item))
            {
                item = Instantiate(roomListItemPrefab, roomListContent);
                roomListItems.Add(kv.Key, item);
            }
            item.Refresh(kv.Value, this); // 이름 / "N / 정원" / 입장 버튼 interactable 갱신
        }

        // 목록에서 사라진 방의 UI 항목 정리
        var toRemove = new List<string>();
        foreach (var kv in roomListItems)
        {
            if (!cachedRoomList.ContainsKey(kv.Key)) toRemove.Add(kv.Key);
        }
        foreach (string name in toRemove)
        {
            Destroy(roomListItems[name].gameObject);
            roomListItems.Remove(name);
        }
        ShowEmptyHint();
    }

    // 방이 하나도 없으면 안내 글자를 보인다(Request1127 12부 L3).
    private void ShowEmptyHint()
    {
        bool empty = roomListItems.Count == 0;
        if (emptyListText != null && emptyListText.gameObject.activeSelf != empty) emptyListText.gameObject.SetActive(empty);
    }

    public bool EmptyHintShown => emptyListText != null && emptyListText.gameObject.activeSelf; // 시험·점검용

    private void ClearRoomListView()
    {
        foreach (var kv in roomListItems)
            Destroy(kv.Value.gameObject);
        roomListItems.Clear();
        ShowEmptyHint();
    }

    public void OnMakeRoomButtonClicked()
    {
        if (!TryApplyNickname()) return;

        string roomName = roomNameInput.text.Trim();
        if (string.IsNullOrEmpty(roomName))
        {
            ShowError(enterRoomNameMessage);
            return;
        }

        // 방장이 고른 인원·스파이 수·마녀 타이머(Request1009Plan.md §25.5 A). 입력칸 값은 RoomSettingField가 이미 허용 범위로 맞춰 둔다.
        // 스파이 수와 마녀 타이머는 판이 바뀌어도 유지되는 Room Prop으로 넣는다.
        GameSettingsSO settings = GameSettings.Current;
        int players = playersField != null ? playersField.Value : settings.DefaultPlayers;
        int spies = settings.SpiesFor(players); // §99.4
        // var options = new RoomOptions { MaxPlayers = players, CustomRoomProperties = new Hashtable { { NetKeys.RoomSpyCount, spies } } };
        // §115 S3: 방식과 무관한 방 만들기 설정 — 스파이 수는 처음 게임 값(공유 상태)으로 넣는다(마녀 타이머는 10분 고정, §74 P8)
        var spec = new RoomSpec { Name = roomName, MaxPlayers = players };
        spec.InitialState[NetKeys.RoomSpyCount] = spies;
        // string region = createRegion != null ? createRegion.Code : CurrentRegion;
        // Request1127: 지역은 Photon만 가진 기능 — Steam·Local에서는 Photon 지역으로 다시 접속하지 않고 바로 만든다
        string region = !HasRegions ? null : createRegion != null ? createRegion.Code : CurrentRegion;
        if (region != null && region != CurrentRegion)
        {
            // 다른 지역에 만든다: 그 지역으로 다시 접속한 뒤(OnConnectedToMaster) 만든다. 로비의 볼 지역도 그 지역으로 맞춘다.
            pendingRoomName = roomName;
            // pendingRoomOptions = options;
            pendingRoomSpec = spec;
            pendingJoinOrCreate = false;
            RegionCodes.Saved = region;
            if (viewRegion != null) viewRegion.SetCode(region);
            SwitchRegion(region);
            return;
        }
        // PhotonNetwork.CreateRoom(roomName, options, TypedLobby.Default);
        Net.Lobby.CreateRoom(spec);
    }

    public void OnRandomJoinButtonClicked()
    {
        if (!TryApplyNickname()) return;
        // PhotonNetwork.JoinRandomRoom(null, 0, MatchmakingMode.RandomMatching, null, null);
        Net.Lobby.QuickJoin(); // §115 S3
    }

    public void JoinRoom(string roomName) // RoomListItem에서 호출
    {
        if (!TryApplyNickname()) return;
        // PhotonNetwork.JoinRoom(roomName);
        Net.Lobby.JoinRoom(roomName); // §115 S3: Photon은 방 이름, Steam은 로비 번호
    }

    // 예전(입력칸)
    // private bool TryApplyNickname()
    // {
    //     string nickname = userIdInput.text.Trim();
    //     if (string.IsNullOrEmpty(nickname))
    //     {
    //         ShowError(enterUserIdMessage);
    //         return false;
    //     }
    //     // PhotonNetwork.NickName = nickname;
    //     Net.Lobby.Nickname = nickname; // §115 S3
    //     return true;
    // }

    // Request1127 6부 G2: 입력칸 없이 방식별 이름(Steam 프로필 / Photon·Local 자동 이름)
    private bool TryApplyNickname()
    {
        LobbyNickname.Apply();
        return true;
    }

    // §115 S3: Photon 실패 콜백 3개(OnCreateRoomFailed·OnJoinRandomFailed·OnJoinRoomFailed) → 감싸는 층 실패 알림 하나
    private void OnLobbyFailed(LobbyFailure kind, string reason)
    {
        switch (kind)
        {
            case LobbyFailure.CreateFailed:
                Debug.LogWarning($"[Lobby] Create room failed: {reason}");
                if (FailRegionMove()) return;
                ShowError(roomNameExistsMessage); // 대부분 이 케이스 (ErrorCode.GameIdAlreadyExists)
                break;
            case LobbyFailure.NoRoomAvailable:
                ShowError(noRoomAvailableMessage);
                break;
            default:
                Debug.LogWarning($"[Lobby] Join room failed: {reason}");
                if (FailRegionMove()) return;
                ShowError(cannotJoinRoomMessage); // 방금 꽉 찼거나 방장이 이미 게임을 시작한 경우 등
                break;
        }
    }

    // 지역 옮기기 중 실패: 옮기기를 끝내고 그 지역의 로비에 남는다.
    private bool FailRegionMove()
    {
        if (!RegionMove.HasPending) return false;
        RegionMove.Clear();
        ShowError(regionMoveFailedMessage);
        return true;
    }

    // 실패 안내: 문구 + 경고음(SoundPlan.md S2).
    private void ShowError(string message)
    {
        feedbackText.text = message;
        UiSoundCues.Error();
    }

    // public override void OnJoinedRoom()
    private void OnLobbyJoined() // §115 S3
    {
        if (RegionMove.HasPending && HasRegions)
        {
            // 옮겨 간 방이 맞는지(같은 이름의 남의 방이 아닌지) 표로 확인한다.
            // bool expected = RegionMove.IsExpectedRoom(PhotonNetwork.CurrentRoom);
            bool expected = RegionMove.IsExpectedRoom();
            RegionMove.Clear();
            if (!expected)
            {
                // PhotonNetwork.LeaveRoom(); // 마스터 서버로 돌아가면 OnConnectedToMaster가 로비에 다시 들어간다
                Net.Lobby.LeaveRoom(); // 마스터 서버로 돌아가면 OnRegionConnected가 로비에 다시 들어간다
                ShowError(regionMoveFailedMessage);
                return;
            }
        }
        // if (PhotonNetwork.CurrentRoom.PlayerCount == 1)
        // if (Net.Session.Players.Count == 1)
        //     PunSceneLoad.Load(SceneNames.GameLobby); // 방을 새로 만든 최초 1인만 로드, 나머지는 자동 동기화
        // Request1127 R2: 인원 수가 아니라 방장/손님으로 — 자동 동기화는 Photon에만 있었다. 방식마다 알맞게 한다
        // (Photon: 방을 만든 1인만 LoadLevel — 예전과 같음, Steam·Local: 방장은 방의 씬을 기록하고 손님은 그 씬을 따라감)
        Net.Scenes.EnterRoom(SceneNames.GameLobby);
    }
}
