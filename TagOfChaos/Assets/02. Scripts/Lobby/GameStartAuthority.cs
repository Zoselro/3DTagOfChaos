// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using UnityEngine;
using TagOfChaos.Networking;
using System.Collections.Generic;

// 판 시작 절차의 단일 실행 지점(Bug-fix-plan.md §33 A안). 시작 버튼은 호스트(RoomState.HostActor — 괴물 여부와
// 무관하게 가장 먼저 들어온 사람)에게 보이지만, 실제 시작은 게임 진행 권한을 가진 Photon 방장(괴물이 아닌 사람,
// MasterClientPolicy)이 실행한다. 호스트가 방장이 아니면 시작 요청 이벤트(NetEventCodes.StartGameRequest)를 방장에게
// 보내고, 방장이 이 클래스로 요청자·조건을 다시 확인해 실행한다.
//
// 예전에는 시작 버튼 주인과 Photon 방장이 같은 개념이라, 방을 만든 사람이 괴물이 되면(괴물은 진행 권한을 가질 수
// 없음) 시작 버튼까지 두 번째 입장자에게 넘어갔다(㉙).
public static class GameStartAuthority
{
    public enum Result { Started, NotMaster, NotHost, NotReady, AlreadyStarted, Settling }

    // 방장이 시작을 연달아 처리하지 않도록 막는 간격 — PrepareEndTime은 서버 응답 후에야 로컬에 보이므로
    // (Room Props 반영 지연) 그 사이 도착한 중복 요청을 이 시간으로 거른다.
    private const float DuplicateGuardSeconds = 3f;
    private static float lastStartTime = float.NegativeInfinity;

    // 방장 교체 직후 이 시간 동안은 시작하지 않는다(Request1009Plan.md §43 F4) — 교체와 씬 변경이 서버에서 엇갈리면
    // 새 방장(대기실에 남은 괴물 호스트)이 씬 동기화에서 빠졌다. 그 사이 온 요청은 기억해 두었다가 방장이 다시 시도한다.
    private const float SettleSeconds = 1f;
    private const float PendingRetrySeconds = 4f;
    private static int pendingRequester = -1;
    private static float pendingUntil = float.NegativeInfinity;

    // §115 S7: 예전 PUN 콜백(IMatchmakingCallbacks) 대신 감싸는 층 "방을 나감" 알림 — 방식이 바뀌면 새 방식에 다시 붙는다
    private static INetBackend leaveWatched;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void WatchRoomLeave()
    {
        Net.BackendReady -= AttachLeave;
        Net.BackendReady += AttachLeave;
        AttachLeave(Net.Backend);
    }

    private static void AttachLeave(INetBackend backend)
    {
        if (leaveWatched == backend) return;
        if (leaveWatched != null) leaveWatched.Left -= OnLeftRoom;
        leaveWatched = backend;
        if (leaveWatched != null) leaveWatched.Left += OnLeftRoom;
    }

    // 방을 나가면 이 방의 시작 기록을 버린다(research.md V-19). 같은 맵 피하기(lastMap)는 그대로 둔다(V11FixPlan.md Q3).
    private static void OnLeftRoom()
    {
        lastStartTime = float.NegativeInfinity;
        pendingRequester = -1;
        pendingUntil = float.NegativeInfinity;
    }

    // private static void WatchRoomLeave() => PhotonNetwork.AddCallbackTarget(new RoomLeaveWatcher());
    //
    // // 방을 나가면 이 방의 시작 기록을 버린다(research.md V-19). 같은 맵 피하기(lastMap)는 그대로 둔다(V11FixPlan.md Q3).
    // private sealed class RoomLeaveWatcher : IMatchmakingCallbacks
    // {
    //     public void OnLeftRoom()
    //     {
    //         lastStartTime = float.NegativeInfinity;
    //         pendingRequester = -1;
    //         pendingUntil = float.NegativeInfinity;
    //     }
    //     public void OnFriendListUpdate(System.Collections.Generic.List<FriendInfo> friendList) { }
    //     public void OnCreatedRoom() { }
    //     public void OnCreateRoomFailed(short returnCode, string message) { }
    //     public void OnJoinedRoom() { }
    //     public void OnJoinRoomFailed(short returnCode, string message) { }
    //     public void OnJoinRandomFailed(short returnCode, string message) { }
    // }

    // 시작 조건: 정원이 모두 찼고(사용자 결정 D1), 이번 판에 필요한 괴물이 모두 정해졌고(괴물 선정은 GameLobbyScene에만
    // 있으므로, 괴물 없이 시작하면 GameScene에서 괴물이 영영 정해지지 않는다), 모두 대기실에 들어와 있다(§43 — 막 재입장해
    // 대기실을 불러오는 중인 사람이 있으면 기다린다).
    // public static bool IsReady() =>
    //     StartReadiness.IsReady(RoomState.IsRoomFull(), RoomState.IsMonsterSelectionComplete(), RoomState.AllPlayersInScene(SceneNames.GameLobby));
    // Request1127 16부: + 방장 외 모두 준비 완료 — 호스트 버튼과 진행 방장의 TryStart가 같은 조건을 쓴다(화면만 속여 요청해도 막힘)
    public static bool IsReady() =>
        StartReadiness.IsReady(RoomState.IsRoomFull(), RoomState.IsMonsterSelectionComplete(), RoomState.AllPlayersInScene(SceneNames.GameLobby), RoomState.AllNonHostReady());

    // 호스트 화면에서 호출: 내가 진행 권한을 가진 방장이면 바로 실행하고, 아니면 방장에게 요청을 보낸다.
    public static void RequestStart()
    {
        if (!RoomState.IsInRoom() || NetPlayer.Local == null) return;

        if (IsIntendedMaster())
        {
            Result result = TryStart(Net.Session.LocalSlot());
            RoomSyncLog.Note($"Local start: {result}");
            return;
        }

        MasterRequestResend.Send(NetEventCodes.StartGameRequest, null); // 방장이 바뀌면 새 방장에게 다시 보낸다(§72 E3)
        RoomSyncLog.Note($"Start requested to master (actor {Net.Session.HostSlot()})");
    }

    // 방장 쪽 실행. 요청자가 호스트인지, 조건을 만족하는지 다시 확인한다.
    public static Result TryStart(int requesterActor)
    {
        // 방장이 괴물로 정해져 진행 권한이 곧 넘어갈 순간(서버 응답 전)에는 실행하지 않는다 — 괴물 클라이언트가 씬을
        // 넘기면 괴물이 대기실에 남지 못한다(§26.8.3 ②). 호스트 화면의 버튼은 잠시 뒤 다시 눌러 새 방장에게 보낸다.
        if (!IsIntendedMaster()) return Result.NotMaster;
        if (requesterActor != RoomState.HostActor()) return Result.NotHost;
        if (RoomState.TryGetDouble(NetKeys.PrepareEndTime, out _) || Time.unscaledTime - lastStartTime < DuplicateGuardSeconds)
            return Result.AlreadyStarted;
        // 방이 이미 맵으로 옮겨지는 중이면(방 씬이 대기실이 아님·씬 로드 중) 다시 시작하지 않는다(§46 후속). 예전에는 첫 맵을 불러오는 동안
        // 시작이 한 번 더 처리되어 다른 맵을 골랐고, PUN이 첫 로드를 취소해 방장만 대기실에 갇혔다.
        if (StartReadiness.IsRoomMoving(RoomSceneFollower.RoomScene(), SceneNames.GameLobby, PunSceneLoad.IsBusy))
            return Result.AlreadyStarted;
        if (StartReadiness.IsSettling(MasterClientPolicy.SwitchPending, Time.realtimeSinceStartup - MasterClientPolicy.LastSwitchAt, SettleSeconds))
        {
            RememberPending(requesterActor);
            return Result.Settling;
        }
        if (!IsReady()) return Result.NotReady;

        GameSettingsSO settings = GameSettings.Current;
        string map = settings.PickGameMap(lastMap);
        if (string.IsNullOrEmpty(map))
        {
            Debug.LogError("[GameStart] GameSettings.gameMapScenes is empty. The game cannot start.");
            return Result.NotReady;
        }

        lastStartTime = Time.unscaledTime;
        pendingRequester = -1;

        // 준비 끝 시각(시작 신호)을 맵이 아니라 여기서 먼저 기록한다 — 아래 LoadLevel(= curScn 변경)보다 먼저 보내야 한다
        // (같은 클라이언트의 Props 변경은 보낸 순서대로 도착). 괴물도 이제 모두와 함께 맵으로 가서 술래방에서 시작한다(Request1009Plan.md §25.5 C).
        // 판마다 새 값을 쓰므로 이전 판의 값이 남아 판이 시작되지 않던 문제도 함께 막는다.
        lastMap = map;
        int[] spies = PickSpies(settings.SpiesFor(NetPlayer.Count));   // §99.4 늘 1명(방 설정 값은 쓰지 않음)
        AuthorityProps.SetRoom(new NetProps
        {
            // §74 P6: 준비 시간은 모두 맵에 들어왔을 때부터 센다. 그 전까지는 최대 대기(MaxArrivalWait)를 더한 임시 값이고, 모두 도착하면
            // (또는 2분이 지나면) 방장(RoomLifecycleWatcher)이 "지금 + 준비 시간"으로 맞춘다. 임시 값인 동안 카운트다운은 숨긴다.
            // (§73.10의 첫 프레임 멈춤은 조각 모델 동기 로드가 원인이었고 §73 L5에서 고쳤다.)
            { NetKeys.PrepareEndTime, Net.Clock.Time + settings.SceneLoadGrace + RoomLifecycleWatcher.MaxArrivalWait + settings.PrepareSeconds },
            { NetKeys.GameMapScene, map },
            { NetKeys.MapLayout, global::MapLayout.Roll(new System.Random()) },   // 판마다 바뀌는 맵 배치(§89 — 배치가 없는 맵은 쓰지 않는다)
            { NetKeys.SpyActorNumbers, spies },
            { NetKeys.CharacterAssignments, AssignCharacters() },
        });

        Net.Lobby.RoomOpen = false; // 씬 전환 도중 새로 입장하는 걸 방지(대기실 복귀 시 RoundStateResetter가 다시 연다)
        LoadTiming.Begin("start pressed, map " + map); // §73 L7
        RoomSceneTransition.LoadLevelForRoom(map); // 방장만 호출, 나머지는 AutomaticallySyncScene으로 함께 이동
        RoomSyncLog.Note($"Start by actor {requesterActor}. Map: {map}");
        return Result.Started;
    }

    // 방장 교체가 가라앉기를 기다리는 시작 요청(같은 요청자는 처음 마감을 유지한다).
    private static void RememberPending(int requesterActor)
    {
        if (pendingRequester == requesterActor && Time.unscaledTime < pendingUntil) return;
        pendingRequester = requesterActor;
        pendingUntil = Time.unscaledTime + PendingRetrySeconds;
        RoomSyncLog.Note($"Start by actor {requesterActor} waits for the master switch to settle");
    }

    // 대기실(GameLobbyController.Update)에서 매 프레임: 기다리던 요청을 방장이 다시 시도한다. 방장이 바뀌었거나 마감이 지나면 버린다.
    public static void TickPending()
    {
        if (pendingRequester < 0) return;
        if (!Net.Session.IsHost || Time.unscaledTime >= pendingUntil)
        {
            pendingRequester = -1;
            return;
        }
        int requester = pendingRequester;
        Result result = TryStart(requester);
        if (result == Result.Settling) return;
        pendingRequester = -1;
        RoomSyncLog.Note($"Pending start by actor {requester}: {result}");
    }

    // 직전 판 맵(이 클라이언트가 방장으로 시작한 판). 판이 끝나면 Room의 맵 키는 지워지므로 여기서 기억한다.
    private static string lastMap;

    // 괴물이 아닌 사람 중에서 스파이를 무작위로 뽑는다(EscapePlan.md §1.1). 수는 방 설정(RoomSpyCount, §25.5 A), 0명이면 빈 배열.

    // 쿠키·스파이 캐릭터 배정(§25.5 B, Request1202Plan.md #7): 먼저 고른 사람(SkinPickedAt)이 그 캐릭터, 밀리거나 고르지 않은
    // 사람은 남은 캐릭터 중 무작위(시드는 방장이 정한다). 결과는 방 값 CharacterAssignments라 모두·늦게 온 사람·새 방장이 같은 값을 읽는다.
    private static int[] AssignCharacters()
    {
        var actors = new System.Collections.Generic.List<int>();
        var preferences = new System.Collections.Generic.Dictionary<int, int>();
        var pickedAt = new System.Collections.Generic.Dictionary<int, double>();
        foreach (NetPlayer p in RoomState.Players)
        {
            if (RoomState.IsMonster(p.ActorNumber)) continue;
            actors.Add(p.ActorNumber);
            preferences[p.ActorNumber] = RoomState.TryGetPlayerInt(p, NetKeys.SkinIndex, out int s) ? s : CharacterAssignment.Unselected;
            if (Net.State.TryGetPlayer(RoomState.IdOf(p), NetKeys.SkinPickedAt, out object raw) && raw is double at) pickedAt[p.ActorNumber] = at;
        }
        return CharacterAssignment.Assign(actors, preferences, pickedAt, CharacterCount, new System.Random().Next());
    }

    // 캐릭터 수(대기실 선택 목록과 같은 SkinCatalog — 전역 설정이 가리킨다). 없으면 4.
    private static int CharacterCount
    {
        get
        {
            SkinCatalogSO catalog = GameSettings.Current.CharacterCatalog;
            return catalog != null && catalog.Count > 0 ? catalog.Count : 4;
        }
    }
    private static int[] PickSpies(int count)
    {
        var candidates = new System.Collections.Generic.List<int>();
        foreach (NetPlayer p in NetPlayer.All)
            if (!RoomState.IsMonster(p.ActorNumber)) candidates.Add(p.ActorNumber);
        var spies = new System.Collections.Generic.List<int>();
        for (int i = 0; i < count && candidates.Count > 1; i++) // 쿠키가 최소 1명은 남는다
        {
            int pick = Random.Range(0, candidates.Count);
            spies.Add(candidates[pick]);
            candidates.RemoveAt(pick);
        }
        return spies.ToArray();
    }

    // 지금 Photon 방장이고, 방장 정책상 진행 권한을 가져야 하는 사람(괴물이 아닌 최선 입장자)도 나인지.
    // 괴물 목록은 캐시가 아니라 방장이 마지막으로 보낸 목록으로 본다(§43 — 방금 확정한 괴물이 캐시에 아직 없을 때 시작하지 않도록).
    private static bool IsIntendedMaster()
    {
        if (!Net.Session.IsHost || !RoomState.IsInRoom()) return false;
        var actors = NetPlayer.Slots;
        int[] present = new int[actors.Count];
        actors.CopyTo(present, 0);
        return RoomState.DesiredMasterActor(present, MonsterRoster.Current()) == Net.Session.LocalSlot();
    }
}
