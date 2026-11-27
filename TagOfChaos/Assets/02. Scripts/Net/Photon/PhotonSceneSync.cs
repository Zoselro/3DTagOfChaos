using System.Reflection;
using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TagOfChaos.Networking
{
    // Photon 방식의 씬 동기화(§115 S5 ISceneSync). 예전 게임 코드 PunSceneLoad의 내용을 그대로 옮겼다(Request1009Plan.md §46 후속):
    // PUN LoadLevel은 방장이 다른 씬을 부르면 진행 중이던 로드를 allowSceneActivation = false로 "취소"하고 참조를 버린다.
    // 그렇게 멈춘 비동기 로드는 90 %에서 영원히 기다리며 그 뒤의 모든 씬 로드를 막는다 — 로드 중에는 다른 씬을 부르지 않게(IsLoading) 하고,
    // 그래도 취소된 로드가 생기면 되살린다. 되살린 옛 씬이 먼저 열리면 새 로드가 끝날 때까지 메시지 큐를 멈춰 둔다(research.md V-05).
    internal sealed class PhotonSceneSync : ISceneSync
    {
        public const string RoomSceneKey = "curScn"; // PUN 내부 키(PhotonNetwork.CurrentSceneProperty는 internal)
        private const float MaxHoldSeconds = 30f;    // 새 로드가 끝나지 않는 예외 경로의 안전 해제

        private static readonly FieldInfo OperationField =
            typeof(PhotonNetwork).GetField("_AsyncLevelLoadingOperation", BindingFlags.NonPublic | BindingFlags.Static);

        private AsyncOperation watched;
        private AsyncOperation newest;   // 되살리기와 함께 시작된 새 로드
        private AsyncOperation rescued;  // 되살린 옛 로드
        private bool holdingQueue;
        private float holdingSince;
        private string awayFrom;        // Request1127 6부 G9: 먼저 떠날 때의 curScn
        private AsyncOperation awayOp;  // 나만 여는 로드(PUN LoadLevel을 쓰지 않는다 — 방장이면 curScn을 바꿔 모두를 옮긴다)

        public int Recoveries { get; private set; }
        public int Holds { get; private set; }
        public bool HoldingForLoad => holdingQueue;

        private static AsyncOperation Current => OperationField != null ? OperationField.GetValue(null) as AsyncOperation : null;

        public string RoomScene
        {
            get
            {
                var room = PhotonNetwork.CurrentRoom;
                return room != null && room.CustomProperties != null && room.CustomProperties.TryGetValue(RoomSceneKey, out object v) ? v as string : null;
            }
        }

        public bool IsLoading
        {
            get
            {
                if (newest != null && !newest.isDone) return true; // PUN이 참조를 버린 새 로드도 진행 중이면 바쁘다(V-05)
                if (awayOp != null && !awayOp.isDone) return true; // Request1127 6부 G9
                if (OperationField == null)
                {
                    float p = PhotonNetwork.LevelLoadingProgress;
                    return p > 0f && p < 1f;
                }
                AsyncOperation op = Current;
                return op != null && !op.isDone;
            }
        }

        public float Progress
        {
            get
            {
                AsyncOperation op = awayOp != null && !awayOp.isDone ? awayOp : newest != null && !newest.isDone ? newest : Current;
                return op != null ? Mathf.Clamp01(op.progress / 0.9f) : 0f;
            }
        }

        public bool MessagesPaused
        {
            get => !PhotonNetwork.IsMessageQueueRunning;
            set => PhotonNetwork.IsMessageQueueRunning = !value;
        }

        public bool AutoFollow => PhotonNetwork.AutomaticallySyncScene;

        // 서버의 방 이벤트 캐시를 비운 뒤 옮긴다 — 같은 클라이언트의 명령은 순서대로 처리된다(캐시 삭제 → curScn 변경).
        public void LoadForRoom(string sceneName)
        {
            PhotonNetwork.OpRemoveCompleteCache();
            // Request1127 6부 G9: 이미 그 씬이면(먼저 대기실에 와 있던 방장) 다시 불러오지 않고 curScn만 쓴다 — 다른 사람은 PUN 자동 동기화로 따라온다
            if (sceneName == SceneManager.GetActiveScene().name && !IsLoading && PhotonNetwork.CurrentRoom != null)
            {
                awayFrom = null;
                PhotonNetwork.CurrentRoom.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { RoomSceneKey, sceneName } });
                return;
            }
            LoadLocal(sceneName);
        }

        public bool IsAway
        {
            get
            {
                if (awayFrom == null) return false;
                if (RoomScene == awayFrom) return true;
                awayFrom = null; // 방의 씬이 바뀌었다 — 먼저 감 끝
                return false;
            }
        }

        public void LoadAway(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || sceneName == SceneManager.GetActiveScene().name || IsLoading) return;
            awayFrom = RoomScene;
            Application.backgroundLoadingPriority = ThreadPriority.High;
            awayOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }

        // Request1127: 예전 게임 코드(LobbyController — 인원이 1명이면 LoadLevel, 나머지는 PUN 자동 동기화)와 같은 결과.
        // 방을 만든 1인 = 마스터만 불러오고(AutomaticallySyncScene이 curScn을 쓴다), 손님은 PUN이 따라가게 둔다.
        public void EnterRoom(string defaultScene)
        {
            if (PhotonNetwork.IsMasterClient && PhotonNetwork.CurrentRoom != null && PhotonNetwork.CurrentRoom.PlayerCount == 1)
                LoadLocal(defaultScene);
        }

        public bool AwaitingRoomScene => false;

        // PhotonNetwork.LoadLevel 대신: 부른 순간 PUN이 끝나지 않은 로드를 취소했으면 바로 다시 허용한다.
        public void LoadLocal(string sceneName)
        {
            AsyncOperation before = Current;
            Application.backgroundLoadingPriority = ThreadPriority.High; // 로드하는 동안만 높임(§73 L3)
            PhotonNetwork.LoadLevel(sceneName);
            if (before != null && !before.isDone && !before.allowSceneActivation)
            {
                before.allowSceneActivation = true;
                Track(before, Current);
                Recoveries++;
                Debug.LogWarning($"[RoomSync] PUN cancelled an unfinished scene load while loading '{sceneName}' — let it finish so later loads are not blocked.");
            }
        }

        public bool RecoverStalledLoad(bool inRoom)
        {
            AsyncOperation op = Current;
            bool didRescue = false;
            if (inRoom && watched != null && !ReferenceEquals(watched, op) && !watched.isDone && !watched.allowSceneActivation)
            {
                watched.allowSceneActivation = true;
                Track(watched, op);
                Recoveries++;
                didRescue = true;
            }
            watched = inRoom ? op : null;
            return didRescue;
        }

        private void Track(AsyncOperation old, AsyncOperation next)
        {
            rescued = old;
            newest = next;
        }

        public void HoldForNewestLoad()
        {
            if (newest == null) return;
            bool timedOut = holdingQueue && Time.realtimeSinceStartup - holdingSince > MaxHoldSeconds;
            if (newest.isDone || timedOut)
            {
                if (timedOut) Debug.LogWarning("[RoomSync] The newest scene load did not finish in time — message queue resumed anyway.");
                bool wasHolding = holdingQueue;
                ResetTracking();
                if (wasHolding)
                {
                    PhotonNetwork.IsMessageQueueRunning = true;
                    SceneSyncLog.Note("Newest scene load finished — message queue resumed.");
                }
                return;
            }
            if (rescued == null || !rescued.isDone || !PhotonNetwork.IsMessageQueueRunning) return;
            PhotonNetwork.IsMessageQueueRunning = false;
            if (holdingQueue) return;
            holdingQueue = true;
            holdingSince = Time.realtimeSinceStartup;
            Holds++;
            SceneSyncLog.Note("A rescued old scene opened first — holding the message queue until the newest load finishes.");
        }

        public void ResetTracking()
        {
            newest = null;
            rescued = null;
            holdingQueue = false;
        }
    }
}
