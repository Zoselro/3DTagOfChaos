using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TagOfChaos.Networking
{
    // 방 전체가 같은 씬에 있게(§115 S5 ISceneSync). 방장이 "방의 씬"을 기록하면 모두 그 씬을 불러오고, 로드 동안 받은 메시지는 보류한다.
    // Photon: PhotonNetwork.LoadLevel + curScn + IsMessageQueueRunning(PhotonSceneSync). Steam·Local: 공유 상태 키 + SceneManager(ReplicatedSceneSync).
    public interface ISceneSync
    {
        string RoomScene { get; }          // 방이 가리키는 씬(없으면 null)
        bool IsLoading { get; }            // 씬을 불러오는 중(대기 포함)
        float Progress { get; }            // 0~1(로딩 화면 퍼센트)
        bool MessagesPaused { get; set; }  // 로드 중 받은 메시지 보류(예전 !IsMessageQueueRunning)
        bool AutoFollow { get; }           // 방의 씬이 바뀌면 따라가는가(예전 AutomaticallySyncScene)

        void LoadForRoom(string sceneName); // 방장: 방의 씬을 기록하고 불러온다
        void LoadLocal(string sceneName);   // 나만 불러온다(방의 씬을 따라가기)

        // Request1127 6부 G9: 나만 다른 씬으로 먼저 간다(방의 씬은 그대로). 방의 씬이 바뀔 때까지 따라가지 않는다(판이 끝난 뒤 혼자 먼저 대기실로).
        void LoadAway(string sceneName);
        bool IsAway { get; }                // 먼저 가 있는 중 — 방의 씬이 떠날 때 그대로인 동안

        // Request1127 R2: 방에 막 들어왔다 — 방장은 방의 씬을 정해 기록하고 불러오며, 손님은 방의 씬을 따라간다(그때까지 메시지 보류).
        // 예전 게임 코드는 "인원이 1명이면 로드, 나머지는 자동 동기화"였는데 자동 동기화는 Photon에만 있었다.
        void EnterRoom(string defaultScene);
        bool AwaitingRoomScene { get; }     // 손님: 방의 씬을 아직 몰라 기다리는 중

        // 매 프레임(RoomSceneFollower): 방식별 로드 보정. 멈춘 로드를 되살렸으면 true(Photon만 해당).
        bool RecoverStalledLoad(bool inRoom);
        void HoldForNewestLoad();
        void ResetTracking();

        int Recoveries { get; }   // 시험·로그용
        int Holds { get; }
        bool HoldingForLoad { get; }
    }

    // 씬을 실제로 불러오는 곳(의존성 역전 — 시험은 가짜로 바꿔 씬 없이 돌린다)
    public interface ISceneLoader
    {
        string ActiveScene { get; }
        bool Begin(string sceneName);
        bool IsDone { get; }
        float Progress { get; }
    }

    public sealed class UnitySceneLoader : ISceneLoader
    {
        private AsyncOperation op;

        public string ActiveScene => SceneManager.GetActiveScene().name;
        public bool IsDone => op == null || op.isDone;
        public float Progress => op != null ? Mathf.Clamp01(op.progress / 0.9f) : 0f;

        public bool Begin(string sceneName)
        {
            op = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            return op != null;
        }
    }

    // 서버가 없는 방식(Steam·Local): 방장이 공유 상태에 씬 이름을 쓰고, 모두 SceneManager로 불러온다. 로드 동안 Holding = true.
    // Request1127: 방장은 로비 데이터에도 씬을 적는다 — 새로 들어온 손님은 입장 확정 순간 로비 데이터로 방의 씬을 안다
    // (보류 중에는 공유 상태 스냅숏도 묶이므로 스냅숏을 기다리면 서로 막힌다).
    public sealed class ReplicatedSceneSync : ISceneSync, INetTickable
    {
        public const string RoomSceneKey = "curScn"; // Photon이 쓰던 이름 그대로(게임 코드·시험 호환)
        public const double AwaitRoomSceneSeconds = 10.0;

        private readonly INetBackend net;
        private readonly ISceneLoader loader;
        private readonly System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        private string loadingScene;
        private double awaitingSince = -1.0;
        private string awayFrom;            // Request1127 6부 G9: 먼저 떠날 때의 방의 씬

        public ReplicatedSceneSync(INetBackend net, ISceneLoader loader = null)
        {
            this.net = net ?? throw new ArgumentNullException(nameof(net));
            this.loader = loader ?? new UnitySceneLoader();
            net.State.RoomChanged += OnRoomChanged;
            net.Left += OnLeft;
        }

        // public string RoomScene => net.InRoom && net.State.TryGetRoom(RoomSceneKey, out object v) ? v as string : null;
        public string RoomScene
        {
            get
            {
                if (!net.InRoom) return null;
                if (net.State.TryGetRoom(RoomSceneKey, out object v) && v is string s && s.Length > 0) return s;
                string lobbyValue = net.GetLobbyValue(RoomSceneKey); // 입장 직후(스냅숏 전)에도 아는 값
                return string.IsNullOrEmpty(lobbyValue) ? null : lobbyValue;
            }
        }

        public bool AwaitingRoomScene => awaitingSince >= 0.0;
        public bool IsLoading => loadingScene != null && !loader.IsDone;
        public float Progress => loadingScene != null ? loader.Progress : 0f;
        public bool MessagesPaused { get => net.Holding; set => net.Holding = value; }
        public bool AutoFollow => true;
        public int Recoveries => 0;
        public int Holds { get; private set; }
        public bool HoldingForLoad => IsLoading && net.Holding;

        public void LoadForRoom(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            // if (net.IsHost) net.State.SetRoom(new NetProps { [RoomSceneKey] = sceneName });
            if (net.IsHost)
            {
                net.State.SetRoom(new NetProps { [RoomSceneKey] = sceneName });
                net.SetLobbyValue(RoomSceneKey, sceneName); // Request1127: 새로 들어오는 사람이 바로 읽는다
            }
            // Request1127 6부 G9: 이미 그 씬이면(먼저 대기실에 와 있던 방장) 다시 불러오지 않고 방의 씬만 기록한다
            if (sceneName == loader.ActiveScene && !IsLoading) { awayFrom = null; return; }
            LoadLocal(sceneName);
        }

        public bool IsAway => awayFrom != null && RoomScene == awayFrom;

        public void LoadAway(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || sceneName == loader.ActiveScene) return;
            awayFrom = RoomScene;
            LoadLocal(sceneName);
        }

        public void EnterRoom(string defaultScene)
        {
            awaitingSince = -1.0;
            if (net.IsHost)
            {
                LoadForRoom(RoomScene ?? defaultScene);
                return;
            }
            string scene = RoomScene;
            if (!string.IsNullOrEmpty(scene))
            {
                Follow(scene);
                return;
            }
            net.Holding = true; // 방의 씬을 아직 모른다 — 알 때까지 보류
            awaitingSince = watch.Elapsed.TotalSeconds;
            SceneSyncLog.Note("Joined without a room scene yet — holding messages until the host publishes it.");
        }

        // 방의 씬으로: 다르면 불러오고(LoadLocal이 보류를 걸고 열리면 푼다), 이미 그 씬이면 보류를 푼다
        private void Follow(string scene)
        {
            if (scene != loader.ActiveScene) LoadLocal(scene);
            else if (!IsLoading) net.Holding = false;
        }

        public void LoadLocal(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || (IsLoading && loadingScene == sceneName)) return;
            if (IsLoading) { Debug.LogWarning($"[SceneSync] Still loading '{loadingScene}' — '{sceneName}' will follow when it finishes."); return; }
            net.Holding = true; // 새 씬의 개체가 생기기 전에 온 메시지를 보류
            Holds++;
            loadingScene = sceneName;
            if (!loader.Begin(sceneName)) { net.Holding = false; loadingScene = null; }
        }

        public void Tick()
        {
            if (AwaitingRoomScene) TickAwaiting();
            if (awayFrom != null && RoomScene != awayFrom) awayFrom = null; // 방의 씬이 바뀌었다 — 먼저 감 끝(다시 따라간다)
            if (loadingScene == null || !loader.IsDone) return;
            loadingScene = null;
            net.Holding = false; // 새 씬이 열렸다 — 보류한 메시지를 순서대로 푼다
            string room = RoomScene; // 로드하는 사이 방의 씬이 또 바뀌었으면 이어서 따라간다
            // if (!string.IsNullOrEmpty(room) && room != loader.ActiveScene) LoadLocal(room);
            if (!string.IsNullOrEmpty(room) && room != loader.ActiveScene && !IsAway) LoadLocal(room); // Request1127 6부 G9: 먼저 간 사람은 끌려가지 않는다
        }

        // 손님: 방의 씬이 정해지면 따라가고, 제한 시간이 지나면 보류를 푼다
        private void TickAwaiting()
        {
            string room = RoomScene;
            if (!string.IsNullOrEmpty(room))
            {
                awaitingSince = -1.0;
                Follow(room);
                return;
            }
            if (!net.InRoom || watch.Elapsed.TotalSeconds - awaitingSince > AwaitRoomSceneSeconds)
            {
                awaitingSince = -1.0;
                if (!IsLoading) net.Holding = false;
                SceneSyncLog.Note("No room scene from the host in time — messages released.");
            }
        }

        public bool RecoverStalledLoad(bool inRoom) => false;
        public void HoldForNewestLoad() { }

        public void ResetTracking()
        {
            awaitingSince = -1.0;
            if (loadingScene == null) return;
            loadingScene = null;
            net.Holding = false;
        }

        // private void OnLeft() => awaitingSince = -1.0;
        private void OnLeft() { awaitingSince = -1.0; awayFrom = null; }

        private void OnRoomChanged(IReadOnlyDictionary<string, object> changed)
        {
            if (net.IsHost || !changed.TryGetValue(RoomSceneKey, out object v) || !(v is string scene)) return;
            if (scene != loader.ActiveScene) LoadLocal(scene);
        }
    }
}

namespace TagOfChaos.Networking
{
    // 씬 동기화 기록 한 줄(게임의 RoomSyncLog가 받아 적는다 — 감싸는 층은 게임 코드를 모른다)
    public static class SceneSyncLog
    {
        public static event System.Action<string> Noted;

        public static void Note(string message)
        {
            if (Noted != null) Noted(message);
            else UnityEngine.Debug.Log("[RoomSync] " + message);
        }
    }
}
