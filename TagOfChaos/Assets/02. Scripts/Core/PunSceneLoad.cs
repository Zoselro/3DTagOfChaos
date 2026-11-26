using TagOfChaos.Networking;
using UnityEngine;

// PUN 씬 로드 상태(Request1009Plan.md §46 후속 — 방장만 대기실에 남는 문제).
// PUN LoadLevel은 방장이 다른 씬을 부르면 진행 중이던 로드를 allowSceneActivation = false로 "취소"하고 참조를 버린다
// (PhotonNetworkPart.SetLevelInPropsIfSynced). Unity에서 그렇게 멈춘 비동기 로드는 90 %에서 영원히 기다리며 그 뒤의 모든 씬 로드를
// 막는다 — 방장만 대기실에 갇혔다. 그래서: 로드 중에는 다른 씬을 부르지 않게(IsBusy) 하고, 그래도 취소된 로드가 생기면 되살린다(Rescue).
// §115 S5: 씬 로드의 실제 처리는 감싸는 층 ISceneSync(Net.Scenes)로 옮겼다 — Photon은 PhotonSceneSync(아래 예전 코드 그대로), Steam·Local은
// ReplicatedSceneSync. 이 이름은 부르는 곳(RoomSceneFollower·RoomSceneTransition·시험)을 그대로 두려고 남긴 창구다.
public static class PunSceneLoad
{
    public static int RescueCount => Net.Scenes.Recoveries;
    public static int QueueHoldCount => Net.Scenes.Holds;
    public static bool HoldingQueue => Net.Scenes.HoldingForLoad;
    public static bool IsBusy => Net.Scenes.IsLoading;
    public static float Progress => Net.Scenes.Progress; // 0~1 — 예전 Current(AsyncOperation).progress / 0.9

    public static void Load(string sceneName) => Net.Scenes.LoadLocal(sceneName);
    public static bool RescueCancelled(bool inRoom) => Net.Scenes.RecoverStalledLoad(inRoom);
    public static void HoldQueueForNewestLoad() => Net.Scenes.HoldForNewestLoad();
    public static void Reset() => Net.Scenes.ResetTracking();
}

// ---- 예전 코드(§115 S5 이전) — Net/Photon/PhotonSceneSync.cs로 옮김 ----
// public static class PunSceneLoad
// {
//     private static readonly FieldInfo OperationField =
//         typeof(PhotonNetwork).GetField("_AsyncLevelLoadingOperation", BindingFlags.NonPublic | BindingFlags.Static);
//
//     private static AsyncOperation watched;
//
//     // 되살린 옛 로드가 먼저 열리면 PUN(NewSceneLoaded)이 메시지 큐를 켜고 새 로드 참조를 버린다(research.md V-05).
//     // 그래서 새 로드를 우리가 들고 있다가, 끝날 때까지 큐를 멈춰 둔다.
//     private static AsyncOperation newest;   // 되살리기와 함께 시작된 새 로드
//     private static AsyncOperation rescued;  // 되살린 옛 로드
//     private static bool holdingQueue;
//     private static float holdingSince;
//     private const float MaxHoldSeconds = 30f; // 새 로드가 끝나지 않는 예외 경로의 안전 해제
//
//     public static int RescueCount { get; private set; } // 시험·로그용
//     public static int QueueHoldCount { get; private set; } // 시험·로그용
//     public static bool HoldingQueue => holdingQueue;
//
//     // PUN이 지금 들고 있는 로드(없으면 null).
//     public static AsyncOperation Current => OperationField != null ? OperationField.GetValue(null) as AsyncOperation : null;
//
//     // PUN LoadLevel이 아직 끝나지 않았는지(대기열에서 기다리는 중 = 진행도 0도 포함).
//     public static bool IsBusy
//     {
//         get
//         {
//             if (newest != null && !newest.isDone) return true; // PUN이 참조를 버린 새 로드도 진행 중이면 바쁘다(V-05)
//             if (OperationField == null)
//             {
//                 float p = PhotonNetwork.LevelLoadingProgress;
//                 return p > 0f && p < 1f;
//             }
//             AsyncOperation op = Current;
//             return op != null && !op.isDone;
//         }
//     }
//
//     // PhotonNetwork.LoadLevel 대신 쓴다: 부른 순간 PUN이 끝나지 않은 로드를 취소했으면 바로 다시 허용한다.
//     public static void Load(string sceneName)
//     {
//         AsyncOperation before = Current;
//         Application.backgroundLoadingPriority = ThreadPriority.High; // 로드하는 동안만 높임 — RoomSceneFollower가 끝나면 되돌린다(§73 L3)
//         PhotonNetwork.LoadLevel(sceneName);
//         if (before != null && !before.isDone && !before.allowSceneActivation)
//         {
//             before.allowSceneActivation = true;
//             Track(before, Current);
//             RescueCount++;
//             Debug.LogWarning($"[RoomSync] PUN cancelled an unfinished scene load while loading '{sceneName}' — let it finish so later loads are not blocked.");
//         }
//     }
//
//     // 주기적으로(RoomSceneFollower): PUN이 끝나지 않은 로드를 취소하고 새 로드로 바꿨으면 옛 로드를 다시 허용해 대기열을 푼다.
//     // 옛 씬이 잠깐 열린 뒤 새 로드가 이어서 열린다. 방을 나갈 때 PUN이 일부러 멈춘 로드는 건드리지 않는다.
//     public static bool RescueCancelled(bool inRoom)
//     {
//         AsyncOperation op = Current;
//         bool didRescue = false;
//         if (inRoom && watched != null && !ReferenceEquals(watched, op) && !watched.isDone && !watched.allowSceneActivation)
//         {
//             watched.allowSceneActivation = true;
//             Track(watched, op);
//             RescueCount++;
//             didRescue = true;
//         }
//         watched = inRoom ? op : null;
//         return didRescue;
//     }
//
//     private static void Track(AsyncOperation old, AsyncOperation next)
//     {
//         rescued = old;
//         newest = next;
//     }
//
//     // 매 프레임(RoomSceneFollower, 씬의 Start 뒤·PUN이 메시지를 처리하는 LateUpdate 전): 되살린 옛 씬이 먼저 열렸는데 새 로드가
//     // 아직이면 큐를 다시 멈춘다. 새 로드가 끝나면 켠다 — 그때는 PUN이 스스로 켜지 않는다(옛 씬이 열릴 때 플래그를 이미 썼다).
//     public static void HoldQueueForNewestLoad()
//     {
//         if (newest == null) return;
//         bool timedOut = holdingQueue && Time.realtimeSinceStartup - holdingSince > MaxHoldSeconds;
//         if (newest.isDone || timedOut)
//         {
//             if (timedOut) Debug.LogWarning("[RoomSync] The newest scene load did not finish in time — message queue resumed anyway.");
//             bool wasHolding = holdingQueue;
//             Reset();
//             if (wasHolding)
//             {
//                 PhotonNetwork.IsMessageQueueRunning = true;
//                 RoomSyncLog.Note("Newest scene load finished — message queue resumed.");
//             }
//             return;
//         }
//         if (rescued == null || !rescued.isDone || !PhotonNetwork.IsMessageQueueRunning) return;
//         PhotonNetwork.IsMessageQueueRunning = false;
//         if (holdingQueue) return;
//         holdingQueue = true;
//         holdingSince = Time.realtimeSinceStartup;
//         QueueHoldCount++;
//         RoomSyncLog.Note("A rescued old scene opened first — holding the message queue until the newest load finishes.");
//     }
//
//     // 방을 나가면 추적을 버린다(큐는 나가는 쪽이 켠다 — RoomExitController).
//     public static void Reset()
//     {
//         newest = null;
//         rescued = null;
//         holdingQueue = false;
//     }
// }
