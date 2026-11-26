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
    public sealed class ReplicatedSceneSync : ISceneSync, INetTickable
    {
        public const string RoomSceneKey = "curScn"; // Photon이 쓰던 이름 그대로(게임 코드·시험 호환)

        private readonly INetBackend net;
        private readonly ISceneLoader loader;
        private string loadingScene;

        public ReplicatedSceneSync(INetBackend net, ISceneLoader loader = null)
        {
            this.net = net ?? throw new ArgumentNullException(nameof(net));
            this.loader = loader ?? new UnitySceneLoader();
            net.State.RoomChanged += OnRoomChanged;
        }

        public string RoomScene => net.InRoom && net.State.TryGetRoom(RoomSceneKey, out object v) ? v as string : null;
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
            if (net.IsHost) net.State.SetRoom(new NetProps { [RoomSceneKey] = sceneName });
            LoadLocal(sceneName);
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
            if (loadingScene == null || !loader.IsDone) return;
            loadingScene = null;
            net.Holding = false; // 새 씬이 열렸다 — 보류한 메시지를 순서대로 푼다
            string room = RoomScene; // 로드하는 사이 방의 씬이 또 바뀌었으면 이어서 따라간다
            if (!string.IsNullOrEmpty(room) && room != loader.ActiveScene) LoadLocal(room);
        }

        public bool RecoverStalledLoad(bool inRoom) => false;
        public void HoldForNewestLoad() { }

        public void ResetTracking()
        {
            if (loadingScene == null) return;
            loadingScene = null;
            net.Holding = false;
        }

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
