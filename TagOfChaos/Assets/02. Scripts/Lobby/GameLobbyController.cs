using System.Linq;
using System.Text;
// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TagOfChaos.Networking;
using System.Collections.Generic;

// 대기실 패널: 참가자 목록, 상태 문구(대기 사유), 호스트 전용 시작 버튼.
// 시작 버튼 주인(호스트 = 가장 먼저 들어온 사람, 괴물 여부 무관)과 게임 진행 권한(Photon 방장 = 괴물이 아닌 사람)을
// 분리했다(Bug-fix-plan.md §33 A안). 실제 시작 절차는 GameStartAuthority가 방장 쪽에서 실행한다.
// public class GameLobbyController : MonoBehaviourPunCallbacks, IOnEventCallback
public class GameLobbyController : NetBehaviour /* §115 S7: 예전 MonoBehaviourPunCallbacks */
{
    [SerializeField] private Transform playerListContent;
    [SerializeField] private PlayerListItem playerListItemPrefab;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Button startGameButton;

    // 상태 문구는 상황별로 인스펙터에서 입력한다(코드에 한글 금지). 예전에는 "4 / 4 대기 중" 하나뿐이라, 정원이
    // 찼는데도 시작 버튼이 꺼져 있는 이유(괴물 선정 대기)를 알 수 없었다(Bug-fix-plan.md §26.4 S1).
    [Header("Status Messages (set in inspector)")]
    [SerializeField] private string waitingPlayersFormat = "{0} / {1} waiting for players";          // {0}=인원, {1}=정원
    [SerializeField] private string selectingMonsterNoTimerText = "Choosing the monster... enter the cauldron";
    [Tooltip("괴물이 여럿 필요할 때. {0} = 필요한 괴물 수, {1} = 정해진 수, {2} = 가마솥에 더 들어가야 할 사람 수")]
    [SerializeField] private string selectingMonstersFormat = "Choosing {0} monsters ({1}/{0}) - {2} more must enter the cauldron";
    [SerializeField] private string readyForMasterFormat = "Monster: {0} - you can start the game";   // {0}=괴물 닉네임 목록
    [SerializeField] private string readyForOthersFormat = "Monster: {0} - waiting for host {1} to start"; // {1}=방장 닉네임
    // Request1202Plan.md 11.8: 무작위로 뽑힌 술래는 이름을 알리지 않는다 — 보이는 술래 이름이 하나도 없을 때 쓰는 문구
    [Tooltip("방장 화면: 보이는 술래 이름이 없을 때(모두 무작위 술래). 인자 없음")]
    [SerializeField] private string readyForMasterHiddenFormat = "The monster is ready - you can start the game";
    [Tooltip("방장이 아닌 사람 화면: 보이는 술래 이름이 없을 때. {0} = 시작할 사람(방장) 닉네임")]
    [SerializeField] private string readyForOthersHiddenFormat = "The monster is ready - waiting for host {0} to start";
    // 정원·괴물은 정해졌는데 아직 대기실을 불러오는 사람이 있을 때(Request1009Plan.md §43 — 막 재입장한 사람). {0} = 기다리는 사람 수
    [SerializeField] private string waitingArrivalFormat = "Waiting for {0} player(s) to enter the lobby...";
    [Tooltip("시작을 눌러 맵으로 옮겨 가는 중(버튼 잠김, §46 후속).")]
    [SerializeField] private string startingText = "Starting the game...";
    [Tooltip("강퇴 확인 문구. {0} = 대상 닉네임(Request1009Plan.md §19.6)")]
    [SerializeField] private string kickConfirmFormat = "Kick {0}?";
    [Tooltip("녹음하지 않은 사람이 있을 때 시작 확인 문구(§26 H11)")]
    [SerializeField] private string unrecordedConfirmText = "Some players have not recorded. Start anyway?";

    // Request1127 16부: 준비 버튼(방장이 아닌 사람)·시작 버튼 글자와 준비 상태 문구
    [Header("Ready (Request1127 part 16, set in inspector)")]
    [SerializeField] private string startLabel = "Start Game";
    [SerializeField] private string readyLabel = "Ready";
    [SerializeField] private string readyDoneLabel = "Ready!";
    [Tooltip("방장 화면: 아직 준비하지 않은 사람이 있을 때. {0} = 준비한 사람, {1} = 준비해야 할 사람")]
    [SerializeField] private string readyWaitFormat = "Ready {0} / {1}";
    [Tooltip("방장이 아닌 사람이 아직 준비하지 않았을 때")]
    [SerializeField] private string pressReadyText = "Press Ready (or enter the cauldron to be the monster)";

    private LobbyAction startAction, readyAction;
    private LobbyAction CurrentAction
    {
        get
        {
            if (startAction == null) startAction = new StartGameAction(() => startLabel, CanStartGame, OnStartGameButtonClicked);
            if (readyAction == null) readyAction = new ReadyToggleAction(() => readyLabel, () => readyDoneLabel, IsStarting);
            return RoomState.IsLocalHost() ? startAction : readyAction;
        }
    }

    // 시작 요청 후 방장 응답(씬 전환)을 기다리는 동안 버튼을 잠시 막는다 — 방장 교체 순간에 요청이 무시됐으면 다시 누를 수 있다.
    private const float StartRequestCooldown = 5f; // 시작 요청 뒤 방 씬이 바뀔 때까지 버튼을 잠근다(그 뒤는 IsStarting이 잠근다)
    private float startRequestPendingUntil = float.NegativeInfinity;
    private bool wasStartRequestPending;

    private int lastKnownPlayerCount = -1;
    private int lastKnownHostActor = -1;
    // 강퇴 버튼을 보여 줄 수 있는 상태(내가 호스트 + 대기실 단계)가 바뀌면 목록을 다시 그린다. 판이 끝나 대기실로 돌아오면
    // 이전 판 방 속성(준비 끝 시각·결과)이 RoundStateResetter가 지울 때까지 잠깐 남아 단계가 대기실이 아니다 — 예전에는 그때 그린 목록이
    // 남아 강퇴 버튼이 사람이 새로 들어올 때까지 안 보였다.
    private bool lastKickable;
    private readonly StringBuilder nameBuilder = new StringBuilder();

    // 강퇴: 응답하지 않는 대상은 방장이 연결을 끊는다 — PUN 2.55는 보내는 쪽·받는 쪽 모두 켜 두어야 한다.
    // private void Awake() => PhotonNetwork.EnableCloseConnection = true; — §115 S7: PhotonBackend.ForceDisconnect가 켠다

    // 게임 씬에서는 끈다(F-17): 켜 둔 채 넘어가면 방장이 아닌 사람이 방장이 된 뒤 보낸 연결 끊기 요청에 게임 중에도 응한다.
    // private void OnDestroy() => PhotonNetwork.EnableCloseConnection = false;

    private void Start()
    {
        if (!Net.Session.InRoom || !Net.Session.InRoom) return; // 방에 들어오지 않은 채 씬만 단독 실행된 경우 방어

        RefreshPlayerList();
        RefreshStartButton();
    }

    // AutomaticallySyncScene으로 뒤따라 입장하는 클라이언트는 Start() 시점에 룸 상태(인원수/방장 여부)를
    // 아직 완전히 따라잡지 못했을 수 있다 — 화면 값이 실제 값과 달라지면 다음 프레임에 스스로 바로잡는
    // 안전망. 괴물 선정 남은 시간은 초가 바뀔 때만 문구를 갱신한다.
    private bool regionMovePending;

    private void Update()
    {
        if (!Net.Session.InRoom || !Net.Session.InRoom) return;
        if (regionMovePending) ApplyRegionMove();

        int currentCount = NetPlayer.Count;
        int currentHost = RoomState.HostActor();

        bool kickable = RoomState.IsLocalHost() && GamePhaseState.Current == GamePhase.Lobby;
        if (currentCount != lastKnownPlayerCount || currentHost != lastKnownHostActor || kickable != lastKickable)
        {
            lastKickable = kickable;
            if (lastKnownHostActor > 0 && currentHost > 0 && currentHost != lastKnownHostActor) AnnounceHost(currentHost);
            lastKnownPlayerCount = currentCount;
            lastKnownHostActor = currentHost;
            RefreshPlayerList();
            RefreshStartButton();
        }

        bool isPending = IsStartRequestPending() || IsStarting();
        if (isPending != wasStartRequestPending)
        {
            wasStartRequestPending = isPending;
            RefreshStartButton(); // 요청 대기·맵 이동이 끝나면 버튼을 다시 활성화
        }

        GameStartAuthority.TickPending(); // 방장 교체가 가라앉기를 기다리던 시작 요청을 다시 시도(§43)
    }

    public override void OnPlayerEnteredRoom(NetPlayer newPlayer)
    {
        RefreshPlayerList();
        RefreshStartButton();
    }

    // 누가 목소리를 녹음하면 목록의 녹음 표시를 바꾼다.
    // public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    private void OnPlayerStateChanged(PlayerId targetPlayerId, IReadOnlyDictionary<string, object> changedProps)
    {
        NetPlayer targetPlayer = RoomState.PlayerOf(targetPlayerId); // §115 S2: 감싸는 층 번호 → Photon Player(PhotonView 비교용, S4에서 정리)
        if (changedProps == null) return;
        if (changedProps.ContainsKey(NetKeys.HasVoice)) RefreshPlayerList();
        if (changedProps.ContainsKey(NetKeys.LoadedScene)) RefreshStartButton(); // 누가 대기실에 들어오면 시작 조건이 바뀐다(§43)
        if (changedProps.ContainsKey(NetKeys.Ready)) { RefreshPlayerList(); RefreshStartButton(); } // 16부: 준비 표시·시작 조건
    }

    public override void OnPlayerLeftRoom(NetPlayer otherPlayer)
    {
        RefreshPlayerList();
        RefreshStartButton();
    }

    // 진행 권한(Photon 방장)이 바뀌어도 시작 버튼 주인(호스트)은 그대로다. 상태 문구만 갱신한다.
    public override void OnMasterClientSwitched(NetPlayer newMasterClient)
    {
        RefreshStartButton();
    }

    // 방장 쪽: 호스트의 시작·방 설정 요청을 받아 각 Authority로 실행한다(요청자·조건은 그 안에서 다시 확인).
    // §115 S1: 예전 IOnEventCallback.OnEvent 자리 — 감싸는 층(Net)으로 받는다
    private NetEventListener netEvents;

    public override void OnEnable()
    {
        base.OnEnable();
        Net.State.PlayerChanged += OnPlayerStateChanged; // §115 S2
        Net.State.RoomChanged += OnRoomStateChanged; // §115 S2
        if (netEvents == null) netEvents = new NetEventListener(OnNetEvent, NetEventCodes.Kicked, NetEventCodes.KickRequest, NetEventCodes.StartGameRequest, NetEventCodes.RoomSettingsRequest);
        netEvents.Enable();
    }

    public override void OnDisable()
    {
        base.OnDisable();
        Net.State.PlayerChanged -= OnPlayerStateChanged; // §115 S2
        Net.State.RoomChanged -= OnRoomStateChanged; // §115 S2
        if (netEvents != null) netEvents.Disable();
    }

    // public void OnEvent(EventData photonEvent)
    private void OnNetEvent(NetEvent netEvent)
    {
        if (netEvent.Code == NetEventCodes.Kicked)
        {
            if (LobbyKick.IsForMe(netEvent.Sender, netEvent.Data)) LeaveKicked();
            return;
        }
        if (!Net.Session.IsHost) return;
        if (netEvent.Code == NetEventCodes.KickRequest)
        {
            if (netEvent.Data is int target) KickAsMaster(netEvent.Sender, target);
            return;
        }
        if (netEvent.Code == NetEventCodes.StartGameRequest)
        {
            GameStartAuthority.Result result = GameStartAuthority.TryStart(netEvent.Sender);
            Debug.Log($"[GameStart] Start request from actor {netEvent.Sender}: {result}");
        }
        else if (netEvent.Code == NetEventCodes.RoomSettingsRequest)
        {
            if (!LobbyGate.RoomArrivedNow()) return; // Request1127 6부 G9: 방 전체가 대기실에 온 뒤에만
            RoomSettingsAuthority.HandleRequest(netEvent.Sender, netEvent.Data);
        }
    }

    // 괴물 확정 여부와 선정 기준 시각이 시작 조건·상태 문구에 들어가므로 바뀌는 순간 갱신한다 — Update()의
    // 안전망은 인원수/방장 여부만 감시해 Room Props 변화는 잡지 못한다.
    // public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    private void OnRoomStateChanged(IReadOnlyDictionary<string, object> propertiesThatChanged)
    {
        // 호스트가 서버 지역을 바꿨다: 모두 새 지역의 같은 방으로 옮겨 간다(RegionMove). 받는 즉시 모두 방을 나가므로 방장이 쓴 값인지
        // 확인한 뒤(쓴 사람 기록은 이 콜백 직후 도착 — 다음 프레임) 옮긴다. 조작된 클라이언트 하나가 대기실 전원을 내보낼 수 있었다(S-12).
        if (propertiesThatChanged.ContainsKey(NetKeys.RegionMove))
        {
            regionMovePending = true;
            return;
        }

        // 괴물 선정뿐 아니라 방장이 방 설정으로 최대 인원을 바꿔도(Photon 기본 속성 MaxPlayers) 정원 판단이 바뀐다 —
        // 예전에는 괴물 키만 봐서 인원을 줄여 정원이 차도 "인원 부족" 문구가 그대로 남았다(2026-10-03). 어떤 방 속성이든 다시 그린다.
        RefreshStartButton();
    }

    private void ApplyRegionMove()
    {
        regionMovePending = false;
        if (!Net.State.TryGetRoom(NetKeys.RegionMove, out object move)
            || !RegionMove.TryDecode(move, out string region, out string token)) return;
        if (!RoomPropertyGuard.WrittenByMaster(NetKeys.RegionMove))
        {
            Debug.LogWarning("[GameLobby] Ignored a region move that was not written by the master client.");
            return;
        }
        RegionMove.Begin(region, token);
    }

    private void RefreshPlayerList()
    {
        foreach (Transform child in playerListContent) Destroy(child.gameObject);

        foreach (NetPlayer p in NetPlayer.All.OrderBy(pl => pl.ActorNumber)) // 입장 순서대로 표시
        {
            var item = Instantiate(playerListItemPrefab, playerListContent);
            // item.SetNickname(p.NickName, RoomState.HasVoice(p));
            item.SetNickname(p.NickName, RoomState.HasVoice(p), p.ActorNumber != RoomState.HostActor() && RoomState.IsReady(p)); // 16부: 준비 완료 표시
            NetPlayer target = p;
            item.SetKick(LobbyKick.LocalCanKick(target), () => ConfirmKick(target));
            item.SetVolume(target, p.IsLocal); // 사람별 목소리 음량(§69 A3)
        }
    }

    // ---------------- 강퇴(Request1009Plan.md §19.6) ----------------

    private void ConfirmKick(NetPlayer target)
    {
        ConfirmDialog dialog = FindFirstObjectByType<RoomExitController>()?.Dialog;
        string message = string.Format(kickConfirmFormat, DisplayName(target));
        if (dialog != null) dialog.Show(message, () => Kick(target));
        else Kick(target);
    }

    private void Kick(NetPlayer target)
    {
        if (!LobbyKick.LocalCanKick(target)) return; // 확인하는 사이 나갔거나 판이 시작됐다
        if (Net.Session.IsHost) KickAsMaster(Net.Session.LocalSlot(), target.ActorNumber);
        else LobbyKick.SendRequest(target.ActorNumber);
    }

    private void KickAsMaster(int sender, int target)
    {
        if (LobbyKick.Handle(sender, target)) StartCoroutine(CloseIfStillHere(target));
    }

    // 대상이 정해진 시간 뒤에도 방에 남아 있으면(응답하지 않음) 연결을 끊는다.
    private System.Collections.IEnumerator CloseIfStillHere(int target)
    {
        yield return new WaitForSecondsRealtime(LobbyKick.CloseConnectionDelay);
        if (!Net.Session.IsHost || !RoomState.IsInRoom()) yield break;
        NetPlayer player = NetPlayer.Find(target);
        // if (player != null) PhotonNetwork.CloseConnection(player);
        if (player != null) Net.Session.ForceDisconnect(player.Id); // §115 S7: Photon만 끊을 수 있다(Steam은 강퇴 알림으로 스스로 나간다)
    }

    // 강퇴됐다: 로비 화면이 알려 주도록 남기고 평소 나가기 경로로 나간다.
    private void LeaveKicked()
    {
        Debug.Log("[LobbyKick] Kicked by the host. Leaving the room.");
        LobbyKick.MarkKicked();
        RoomExitController exit = FindFirstObjectByType<RoomExitController>();
        if (exit != null) exit.OnClickBackBtn();
        else Net.Lobby.LeaveRoom();
    }

    // 방장(호스트)이 바뀌었다 — 먼저 들어온 사람이 나가 다음 사람이 이어받음(§69 A4). 모두의 화면에 같은 문구.
    private static void AnnounceHost(int actor)
    {
        NetPlayer host = Net.Session.InRoom ? NetPlayer.Find(actor) : null;
        if (host == null) return;
        ScreenToast.Show(string.Format(EscapeTextsSO.Current.hostChanged, host.NickName));
    }

    // 시작 버튼은 호스트에게만 보이고(사용자 요구: "시작 버튼이 보이는 사람은 항상 방장(방을 만든 사람)"), 시작 조건을
    // 만족할 때만 눌린다(회색/흰색 전환은 Button 컴포넌트가 자동 처리). 호스트가 괴물이어도 버튼은 그대로다(§33).
    private void RefreshStartButton()
    {
        // bool isHost = RoomState.IsLocalHost();
        // startGameButton.gameObject.SetActive(isHost);
        // if (isHost) startGameButton.interactable = CanStartGame();
        // Request1127 16부: 모두에게 보인다 — 방장은 "게임 시작"(모두 준비 완료일 때 눌림), 그 밖은 "준비 ↔ 준비 완료"
        LobbyAction action = CurrentAction;
        startGameButton.gameObject.SetActive(true);
        startGameButton.interactable = action.Interactable;
        TMP_Text label = startGameButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = action.Label;
        if (startGameButton.targetGraphic != null) TabStyle.For(WoodSkinSO.Current, Color.white, Color.white).Apply(startGameButton.targetGraphic, action.Highlighted);
        RefreshStatus();
    }

    private static bool IsRoomFull() => RoomState.IsRoomFull();

    private bool IsStartRequestPending() => Time.unscaledTime < startRequestPendingUntil;

    private bool CanStartGame() => GameStartAuthority.IsReady() && !IsStartRequestPending() && !IsStarting();

    // 이미 시작돼 맵으로 옮겨 가는 중(방 씬이 대기실이 아님·씬 로드 중). 맵 로드가 몇 초 걸려 화면이 안 바뀐 것처럼 보여 시작을 한 번 더
    // 누르면 다른 맵으로 시작이 다시 처리돼 방장만 대기실에 갇혔다(2026-10-31 멀티) — 그동안 버튼을 잠그고 "시작 중"을 보여 준다.
    private static bool IsStarting() => StartReadiness.IsRoomMoving(RoomSceneFollower.RoomScene(), SceneNames.GameLobby, PunSceneLoad.IsBusy);

    private void RefreshStatus()
    {
        if (statusText == null || !RoomState.IsInRoom()) return;
        // Room room = PhotonNetwork.CurrentRoom; — §115 S7: 감싸는 층 방 정보

        if (IsStarting())
        {
            statusText.text = startingText;
            return;
        }

        if (!IsRoomFull())
        {
            statusText.text = string.Format(waitingPlayersFormat, NetPlayer.Count, Net.Lobby.RoomMaxPlayers);
            return;
        }

        // Request1127 16부: 준비 — 방장은 몇 명이 준비했는지, 아직 준비하지 않은 사람은 준비(또는 가마솥) 안내
        RoomState.ReadyCount(out int readyCount, out int readyNeeded);
        if (!RoomState.IsLocalHost() && !RoomState.IsReady(NetPlayer.Local))
        {
            statusText.text = pressReadyText;
            return;
        }
        if (RoomState.IsLocalHost() && readyCount < readyNeeded)
        {
            statusText.text = string.Format(readyWaitFormat, readyCount, readyNeeded);
            return;
        }

        if (!RoomState.IsMonsterSelectionComplete())
        {
            // 괴물은 가마솥에 들어간 사람만 된다(늘 1명, Request1009Plan.md §25). 여럿이 필요한 설정이면 몇 명이 더 들어가야 하는지 보여 준다.
            int required = GameSettings.Current.MonsterCountFor(NetPlayer.Count);
            int chosen = RoomState.PresentMonsterCount();
            statusText.text = required > 1
                ? string.Format(selectingMonstersFormat, required, chosen, required - chosen)
                : selectingMonsterNoTimerText;
            return;
        }

        int arriving = PlayersNotInLobby();
        if (arriving > 0)
        {
            statusText.text = string.Format(waitingArrivalFormat, arriving);
            return;
        }

        bool isHost = RoomState.IsLocalHost();
        // 시작할 사람 = 호스트(가장 먼저 들어온 사람). 방장 화면에서는 쓰지 않으므로 찾지 않는다.
        string hostName = isHost ? string.Empty : DisplayName(NetPlayer.Find(RoomState.HostActor()));
        statusText.text = ReadyStatusText(isHost, BuildMonsterNames(), hostName,
            readyForMasterFormat, readyForOthersFormat, readyForMasterHiddenFormat, readyForOthersHiddenFormat);
    }

    // 준비가 끝났을 때의 상태 문구를 고른다(순수 함수 — 시험용). monsterNames가 비면(보이는 술래가 없으면,
    // Request1202Plan.md 11.8) 이름 없는 문구를 쓴다. 방장: {0}=술래 이름 / 인자 없음. 다른 사람: {0}=술래 이름, {1}=방장 / {0}=방장.
    public static string ReadyStatusText(bool isHost, string monsterNames, string hostName,
        string masterFormat, string othersFormat, string masterHiddenFormat, string othersHiddenFormat)
    {
        bool hidden = string.IsNullOrEmpty(monsterNames);
        if (isHost)
            return hidden ? masterHiddenFormat : string.Format(masterFormat, monsterNames);
        return hidden ? string.Format(othersHiddenFormat, hostName) : string.Format(othersFormat, monsterNames, hostName);
    }

    private static int PlayersNotInLobby()
    {
        int count = 0;
        foreach (NetPlayer p in NetPlayer.All)
            if (RoomState.LoadedScene(p) != SceneNames.GameLobby) count++;
        return count;
    }

    // 닉네임이 비어 있으면(오프라인 테스트 등) 입장 번호로 대신 표시한다.
    private static string DisplayName(NetPlayer player)
    {
        if (player == null) return "-";
        return string.IsNullOrEmpty(player.NickName) ? "#" + player.ActorNumber : player.NickName;
    }

    // 화면에 드러내도 되는 술래(가마솥으로 정해진 술래)의 이름만 — 무작위로 뽑힌 술래는 빼 둔다(Request1202Plan.md 11.8).
    private string BuildMonsterNames()
    {
        nameBuilder.Clear();
        if (!RoomState.TryGetIntArray(NetKeys.MonsterActorNumbers, out int[] monsters)) return string.Empty;
        foreach (int actor in RoomState.VisibleMonsters(monsters, RoomState.RandomMonsters()))
        {
            NetPlayer p = NetPlayer.Find(actor);
            if (p == null) continue;
            if (nameBuilder.Length > 0) nameBuilder.Append(", ");
            nameBuilder.Append(DisplayName(p));
        }
        return nameBuilder.ToString();
    }

    // 호스트가 "게임 시작" 버튼을 눌렀을 때 (UI Button.onClick에 연결). 진행 권한을 가진 방장이면 바로 시작하고,
    // 아니면 방장에게 요청한다(GameStartAuthority).
    public void OnStartGameButtonClicked()
    {
        if (!RoomState.IsLocalHost()) { CurrentAction.Press(); return; } // 16부: 방장이 아니면 같은 버튼이 준비 토글
        if (!RoomState.IsLocalHost() || !CanStartGame()) return; // 방어적 재확인

        // 녹음하지 않은 사람이 있으면 한 번 묻는다(§26 H11 — 예: 시작, 아니오: 그대로)
        ConfirmDialog dialog = FindFirstObjectByType<RoomExitController>()?.Dialog;
        if (AnyoneUnrecorded() && dialog != null) { dialog.Show(unrecordedConfirmText, StartGame); return; }
        StartGame();
    }

    private static bool AnyoneUnrecorded()
    {
        foreach (NetPlayer p in NetPlayer.All) if (!RoomState.HasVoice(p)) return true;
        return false;
    }

    private void StartGame()
    {
        if (!RoomState.IsLocalHost() || !CanStartGame()) return; // 확인하는 사이 조건이 바뀌었을 수 있다

        startRequestPendingUntil = Time.unscaledTime + StartRequestCooldown;
        RefreshStartButton();
        GameStartAuthority.RequestStart();
    }
}
