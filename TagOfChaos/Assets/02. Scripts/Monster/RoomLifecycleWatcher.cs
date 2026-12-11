using System.Collections.Generic;
using System.Linq;
// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using UnityEngine;
using UnityEngine.SceneManagement;
using TagOfChaos.Networking;

// GameScene 배치 — 다중 괴물 이탈 감지 + 경고(GameRule.md §7.1). 남은 괴물이 0명일 때만 경고(GameSettings, 기본 5초) 후
// GameLobbyScene으로 복귀한다. (대기실에서의 괴물 이탈은 MonsterAssignmentAuthority가 처리한다.)
// 맵 도착 감시(Request1009Plan.md §43 F2): 괴물이 방에는 남아 있는데 맵에 들어오지 않으면(시작 때 대기실에 남음) 나간 것과
// 같게 본다 — 준비 유예 + MonsterArrivalTimeout 뒤에도 괴물이 한 명도 도착하지 않았으면 같은 경고 후 대기실로 돌아간다.
public class RoomLifecycleWatcher : NetBehaviour /* §115 S7: 예전 MonoBehaviourPunCallbacks */
{
    // §73 L4: 로딩이 느린 PC(한 PC에 여러 창·네트워크 폴더에서 실행)를 기다린다 — 시작 때 PrepareEndTime을 기다림만큼 넉넉히 쓰고
    // (GameStartAuthority), 방장이 모두 맵에 들어온 것을 보면 "지금 + 준비 시간"으로 당긴다. 방장이 가장 늦게 와도, 로드 중에 방장이
    // 바뀌어도 새 방장이 같은 일을 한다. 괴물 도착 확인도 MaxArrivalWait까지 미룬다. 예전에는 방장 로드 뒤 13초에 괴물이
    // 아직 로딩 중이면 "괴물이 오지 않음"으로 보고 모두 대기실로 돌려보냈다(방이 터진 것처럼 보임).
    public const float MaxArrivalWait = 120f; // §74 P6: 모든 사람이 들어올 때까지 — 방에 남아 있는데 2분 넘게 못 들어오는 사람만 빼고 시작
    private const float ArrivalPollSeconds = 1f;

    private double? monstersGoneAt;
    private bool arrivalChecked;
    private bool everyoneArrived;
    private float nextArrivalPoll;
    private float nextMonsterCheck;
    private float nextPresenceCheck;
    private bool returnRequested; // 대기실로 옮기기 시작함 — 맵이 내려가는 동안 다시 세어 두 번 옮기지 않게
    public const float PresenceCheckSeconds = 1f; // §105 M3 놓친 이탈 점검 간격
    // 재현 도구(§105 M5): 오프라인 한 대에서도 술래 확인을 돌린다(평소 오프라인 개발 방은 술래가 없어 건너뛴다). 에디터 시험에서만 켠다.
    public static bool DebugCheckOffline;
    private readonly Dictionary<int, string> loadedScenes = new Dictionary<int, string>();

    public override void OnPlayerLeftRoom(NetPlayer otherPlayer)
    {
        // 떠난 사람이 방장이었어도 PUN은 방장 교체 후 이 콜백을 부른다. 쿠키가 나간 건 이 경로와 무관(쿠키는 파괴되면 관전만 함).
        if (!MonsterRoster.Current().Contains(otherPlayer.ActorNumber)) return;
        CheckMonsterPresence($"monster actor {otherPlayer.ActorNumber} left");
    }

    // §105 M3: 방에 실제로 있는 술래를 그때그때 센다(술래가 나간 순간·맵 도착 직후·방장을 넘겨받은 직후·1초마다 — 매 프레임 아님).
    // 방장이 로딩 중이라 나가는 순간을 놓쳐 목록에 나간 번호만 남아도 여기서 잡는다. 규칙은 그대로: 0명이면 마녀 타임 전 = 경고 후 GameLobbyScene,
    // 마녀 타임 뒤(또는 결과 뒤) = 판 계속(§21). 목록 갱신과 남은 수 판단은 방금 계산한 배열로 한다 — SetCustomProperties 직후 캐시는
    // 서버 응답 전까지 옛 값이라 "괴물 1명 남음"으로 보였다(Bug-fix-plan.md §24.4 ⑱).
    private void CheckMonsterPresence(string trigger)
    {
        if (monstersGoneAt.HasValue || returnRequested || (Net.Session.IsOffline && !DebugCheckOffline) || !Net.Session.IsHost || !RoomState.IsInRoom()) return;
        IMonsterRoomView room = NetMonsterRoomView.Instance;
        int[] monsters = room.MonsterList; // 방장이 마지막으로 보낸 목록 — 응답 전에 두 번째 괴물이 나가도 이어서 계산(F-04)
        int[] remaining = MonsterRoster.Remaining(monsters, room.PresentActors);
        bool listChanged = remaining.Length != monsters.Length;
        MonsterPresenceOutcome outcome = MonsterPresence.Evaluate(room);
        if (outcome == MonsterPresenceOutcome.Present && !listChanged) return;

        var props = new NetProps { { NetKeys.MonsterActorNumbers, remaining } };
        int[] random = MonsterRoster.CurrentRandom();
        if (random.Length > 0) props[NetKeys.RandomMonsterActors] = MonsterRoster.TrimRandom(random, remaining); // 11.8: 남은 술래 기준
        if (outcome == MonsterPresenceOutcome.ReturnToLobby)
            BeginMonstersGoneReturn(props, $"All monsters left ({trigger}, list [{string.Join(",", monsters)}])"); // 목록 갱신과 한 번에 보낸다
        else if (outcome == MonsterPresenceOutcome.ContinueWithout)
            Debug.Log($"[RoomLifecycle] All monsters left ({trigger}) — the round continues (witch time: {room.WitchTimeStarted}, result: {room.ResultDecided}).");
        else
            Debug.Log($"[RoomLifecycle] A monster left ({trigger}) — {remaining.Length} remain, the round continues.");
        // 괴물 없이 이어 가도 목록은 갱신한다(빈 배열) — 마녀 사망·결과 화면·추격 음악이 "괴물 없음"을 본다.
        AuthorityProps.SetRoom(props);
    }

    private void Start() => CheckMonsterPresence("map arrival");

    // 괴물이 모두 떠났다: 떠난 시각을 기록해 경고 배너(MonsterDepartureBanner)를 띄우고 정해진 시간 뒤 대기실로 돌아간다.
    // props는 호출한 쪽이 보낸다(괴물 목록 갱신과 한 번에 보내기 위해).
    private void BeginMonstersGoneReturn(NetProps props, string reason)
    {
        monstersGoneAt = Net.Clock.Time;
        props[NetKeys.MonsterDepartedAt] = monstersGoneAt.Value;
        Debug.Log($"[RoomLifecycle] {reason}. Returning to lobby in {GameSettings.Current.MonsterDepartureReturnDelay}s.");
    }

    // 준비 유예 + 도착 대기 시간이 지나면 한 번 확인해 기록만 남긴다. 그 사이 늦은 괴물은 RoomSceneFollower가 맵으로 끌어온다.
    // §74 P6: 시간이 지났다고 대기실로 돌려보내지 않는다 — 괴물이 방을 나갔을 때(OnPlayerLeftRoom)만 돌아간다.
    private void CheckMonsterArrival(bool final)
    {
        int[] monsters = MonsterRoster.Remaining(MonsterRoster.Current(), NetPlayer.Slots);
        if (monsters.Length == 0) { arrivalChecked = true; return; } // 괴물 없는 시험 방·이미 모두 나감(복귀는 CheckMonsterPresence가 한다 — §105)

        ReadLoadedScenes();
        string map = SceneManager.GetActiveScene().name;
        int arrived = MonsterArrival.Arrived(monsters, loadedScenes, map);
        if (arrived == 0 && !final) return; // 아직 로딩 중일 수 있다 — MaxArrivalWait까지 기다린다(§73 L4)
        arrivalChecked = true;
        RoomSyncLog.Note($"Monster arrival check: {arrived}/{monsters.Length} in {map}");
        if (MonsterArrival.ShouldReturn(monsters.Length, arrived))
            Debug.LogWarning($"[RoomLifecycle] No monster in {map} yet (monsters: {string.Join(",", monsters)}) — waiting while they stay in the room.");
    }

    // 경고 도중 방장이 바뀌면 새 방장이 복귀를 이어받는다 — 시각은 Room Prop에 남아 있다.
    public override void OnMasterClientSwitched(NetPlayer newMasterClient)
    {
        if (!Net.Session.IsHost || monstersGoneAt.HasValue) return;
        if (RoomState.TryGetDouble(NetKeys.MonsterDepartedAt, out double departedAt)) monstersGoneAt = departedAt;
        else CheckMonsterPresence("took over as master"); // 이전 방장이 놓친 이탈도 바로 본다(§105 M3)
    }

    private void ReadLoadedScenes()
    {
        loadedScenes.Clear();
        foreach (NetPlayer p in NetPlayer.All) loadedScenes[p.ActorNumber] = RoomState.LoadedScene(p);
    }

    // 모두 맵에 들어오면(또는 MaxArrivalWait가 지나면) 준비 시간을 지금부터 PrepareSeconds로 맞춘다(§74 P6).
    // 방을 나간 사람은 Players에서 빠지므로 자연히 셈에서 빠진다.
    private void StartPrepareWhenEveryoneArrives()
    {
        if (everyoneArrived || Time.unscaledTime < nextArrivalPoll) return;
        nextArrivalPoll = Time.unscaledTime + ArrivalPollSeconds;
        if (GamePhaseState.Current != GamePhase.Prepare || !RoomState.TryGetDouble(NetKeys.PrepareEndTime, out double prepareEnd)) return;
        ReadLoadedScenes();
        string map = SceneManager.GetActiveScene().name;
        int arrived = MonsterArrival.ArrivedPlayers(NetPlayer.Slots, loadedScenes, map, out int total);
        if (arrived < total && Time.timeSinceLevelLoad < MaxArrivalWait) return;
        everyoneArrived = true;
        LoadTiming.Mark($"players in the map {arrived}/{total}" + (arrived < total ? " (stopped waiting)" : string.Empty));
        float prepare = GameSettings.Current.PrepareSeconds;
        if (MonsterArrival.ShouldShortenPrepare(prepareEnd, Net.Clock.Time, prepare))
            AuthorityProps.SetRoom(new NetProps { { NetKeys.PrepareEndTime, Net.Clock.Time + prepare } });
    }

    private void Update()
    {
        if (!Net.Session.IsHost) return;
        if (Time.unscaledTime >= nextPresenceCheck) // 1초에 한 번만 센다(시간 비교 외에는 매 프레임 하는 일 없음)
        {
            nextPresenceCheck = Time.unscaledTime + PresenceCheckSeconds;
            CheckMonsterPresence("periodic check");
        }
        if (RoomState.IsInRoom() && !monstersGoneAt.HasValue) StartPrepareWhenEveryoneArrives();
        if (!arrivalChecked && !monstersGoneAt.HasValue && RoomState.IsInRoom()
            && Time.timeSinceLevelLoad >= GameSettings.Current.SceneLoadGrace + GameSettings.Current.MonsterArrivalTimeout
            && Time.unscaledTime >= nextMonsterCheck)
        {
            nextMonsterCheck = Time.unscaledTime + ArrivalPollSeconds;
            CheckMonsterArrival(final: Time.timeSinceLevelLoad >= MaxArrivalWait);
        }
        if (!monstersGoneAt.HasValue) return;
        if (Net.Clock.Time < monstersGoneAt.Value + GameSettings.Current.MonsterDepartureReturnDelay) return;

        monstersGoneAt = null;
        returnRequested = true;
        ReturnToGameLobby();
    }

    // 방은 나가지 않고, 같은 방을 그대로 유지한 채 대기실로 되돌아간다. 판 상태 초기화와 방 재개방은 대기실의
    // RoundStateResetter가 두 복귀 경로(결과 화면·괴물 이탈) 공통으로 한다(Bug-fix-plan.md §24.5, §26.3).
    private void ReturnToGameLobby()
    {
        RoomSceneTransition.LoadLevelForRoom(SceneNames.GameLobby); // AutomaticallySyncScene으로 전원 함께 이동
    }

    // OnLeftRoom → LobbyScene 로드는 같은 씬의 RoomExitController가 담당한다. 여기서도 로드하면 씬을 두 번
    // 불러왔다(research.md §8.20).
}
