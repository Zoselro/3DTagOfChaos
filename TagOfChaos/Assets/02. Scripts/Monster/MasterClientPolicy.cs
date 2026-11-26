// using ExitGames.Client.Photon; // §115 S7
// using Photon.Pun; // §115 S7
// using Photon.Realtime; // §115 S7
using UnityEngine;
using TagOfChaos.Networking;
using System.Collections.Generic;

// GameLobbyScene·GameScene 배치. 방장을 항상 "괴물이 아닌 사람 중 입장 순서가 가장 빠른 사람"으로 맞춘다
// (사용자 결정, Bug-fix-plan.md §26.8 — 방 생성자 → 두 번째 입장자 → 세 번째 입장자 …, RoomState.DesiredMasterActor).
//
// - 괴물은 색칠 페이즈 동안 대기실에 남아 게임 진행 로직(방장 전용)을 돌릴 수 없으므로 방장이 될 수 없다(§23.3).
// - 판이 끝나 대기실로 돌아오면 괴물 확정이 초기화돼 방장이 자동으로 방 생성자(최소 ActorNumber)에게 돌아온다.
// - 방장이 나가면 서버가 새 방장을 정하는데, 누가 되든 이 정책으로 다시 수렴시킨다.
// 정책 적용은 현재 방장이 한다(정상 경로). 그런데 Photon Cloud에서는 아무 클라이언트나 SetMasterClient로 스스로 방장이 될 수 있다
// (Room.SetMasterClient는 "지금 방장 번호가 이것이면 바꿔라"만 보낸다). 그래서 모든 클라이언트가 방장 교체를 지켜보고, 정책상 자격자가
// 나인데 다른 사람이 방장이면 내가 되찾는다(AuditFixPlan.md §7.1, S-01). 정책대로 넘긴 교체는 새 방장 = 자격자라 되찾지 않는다.
// (예전 이름 MasterHandoffGuard — "방장이 괴물이면 넘긴다"만 하던 것을 일반화했다. .meta GUID는 유지해 씬 참조 보존.)
//
// Request1009Plan.md §43 F3: 교체 요청은 시간 제한(서버가 거절하면 콜백이 오지 않아 영영 다시 보내지 않았다)과 반환값 확인,
// 되찾기는 0.5초 뒤 다시 판단(캐시 응답이 따라올 시간)하고 방의 씬에 없는 사람은 되찾지 않는다. 진행 중인 교체·마지막 교체 시각은
// 시작 절차(GameStartAuthority)가 읽는다 — 교체가 엇갈리는 동안 시작하지 않는다.
// §115 S5: 방장 자격 정책을 감싸는 층(Net.Session)과 분리 — 정책(누가 방장이어야 하나)은 게임 층, 실행(넘기기·되찾기)은 Net.Session.
public interface IHostPolicy
{
    int DesiredHostSlot(); // 방장이어야 하는 사람의 번호(없으면 -1)
}

// 괴물이 아닌 사람 중 입장 순서가 가장 빠른 사람(RoomState.DesiredMasterActor)
public sealed class EarliestNonMonsterHostPolicy : IHostPolicy
{
    public int DesiredHostSlot() => RoomState.DesiredMasterActor();
}

public class MasterClientPolicy : MonoBehaviour // §115 S5: 예전 MonoBehaviourPunCallbacks — 감싸는 층 세션 알림을 받는다
{
    public static IHostPolicy Policy { get; set; } = new EarliestNonMonsterHostPolicy();
    private INetSession session;

    // 서버 응답(OnMasterClientSwitched) 전 같은 요청을 반복하지 않기 위한 기록. 씬이 바뀌어도 요청은 살아 있으므로 정적으로 둔다.
    private static int requestedActor = -1;
    private static float requestedAt = -100f;
    private const float RequestTimeout = 2f;

    public static bool SwitchPending => requestedActor > 0 && Time.realtimeSinceStartup - requestedAt < RequestTimeout;
    public static float LastSwitchAt { get; private set; } = -100f; // Time.realtimeSinceStartup

    private bool appliedOnEnter;
    private float nextEnforceAt;
    private const float EnforceInterval = 1f; // 시간 제한이 지난 요청을 다시 보내는 안전망

    private float reclaimCheckAt = -1f;
    private const float ReclaimDelay = 0.5f;

    // 되찾기가 짧은 시간에 반복되면(방장 다툼) 기록만 남기고 잠시 멈춘다(결정 Q8: 로그 + 되돌리기). 씬마다 새로 센다.
    private const int MaxReclaimsPerWindow = 3;
    private const float ReclaimWindowSeconds = 10f;
    private int reclaimCount;
    private float reclaimWindowStart = -100f;

    private void Update()
    {
        // 씬 로드 직후 InRoom이 아직 false일 수 있어(Bug-fix-plan.md §12) 방에 들어온 첫 프레임에 한 번 적용한다.
        if (!RoomState.IsInRoom()) return;
        float now = Time.realtimeSinceStartup;
        if (!appliedOnEnter || now >= nextEnforceAt)
        {
            appliedOnEnter = true;
            nextEnforceAt = now + EnforceInterval;
            EnforcePolicy();
        }
        if (reclaimCheckAt >= 0f && now >= reclaimCheckAt)
        {
            reclaimCheckAt = -1f;
            ReclaimIfTaken();
        }
    }

    // public override void OnMasterClientSwitched(Player newMasterClient)
    private void OnHostChanged(PlayerId previous, PlayerId current) // §115 S5
    {
        requestedActor = -1;
        LastSwitchAt = Time.realtimeSinceStartup;
        EnforcePolicy();
        reclaimCheckAt = Time.realtimeSinceStartup + ReclaimDelay;
    }

    // 자격자가 나인데 방장이 아니면 되찾는다. 방장이 나간 뒤 서버가 아무나 고른 경우에도 같은 결과(자격자에게 감)라 정상 흐름과 충돌하지 않는다.
    private void ReclaimIfTaken()
    {
        // if (!RoomState.IsInRoom() || PhotonNetwork.OfflineMode || PhotonNetwork.LocalPlayer == null) return;
        // Player master = PhotonNetwork.CurrentRoom.GetPlayer(Net.Session.HostSlot());
        // §115 S5: 되찾기는 누구나 방장이 될 수 있는 방식(Photon)만. Steam은 방장만 넘길 수 있어 새 방장이 EnforcePolicy로 넘긴다.
        if (!RoomState.IsInRoom() || (Net.Session.Capabilities & NetCapabilities.HostReclaim) == 0 || Net.Session.Players.Count < 2) return;
        int masterSlot = Net.Session.HostSlot();
        if (masterSlot <= 0) return;
        int desired = Policy.DesiredHostSlot();
        if (!NetSecurityRules.ShouldReclaimMaster(masterSlot, desired, Net.Session.LocalSlot(), RoomSceneFollower.InRoomScene())) return;

        float now = Time.realtimeSinceStartup;
        if (now - reclaimWindowStart > ReclaimWindowSeconds) { reclaimWindowStart = now; reclaimCount = 0; }
        if (++reclaimCount > MaxReclaimsPerWindow)
        {
            Debug.LogWarning($"[MasterClientPolicy] Master keeps moving to actor {masterSlot}; not reclaiming again for a while.");
            return;
        }
        Debug.LogWarning($"[MasterClientPolicy] Actor {masterSlot} became master against the policy. Reclaiming as actor {desired}.");
        RoomSyncLog.Note("Reclaiming master");
        // PhotonNetwork.SetMasterClient(PhotonNetwork.LocalPlayer);
        Net.Session.ClaimHost(); // §115 S5
    }

    // public override void OnPlayerLeftRoom(Player otherPlayer)
    private void OnPlayerLeft(PlayerId player) // §115 S5
    {
        EnforcePolicy();
    }

    // 새 입장자는 항상 가장 큰 번호라 방장이 바뀌지 않지만, 괴물 혼자 방에 있던 상태에서 첫 쿠키가 들어온 경우
    // (방장이 괴물) 넘겨줘야 한다.
    // public override void OnPlayerEnteredRoom(Player newPlayer)
    private void OnPlayerJoined(PlayerId player) // §115 S5
    {
        EnforcePolicy();
    }

    // §115 S2: 예전 Photon 속성 콜백 자리 — 감싸는 층 공유 상태(Net.State)의 바뀜 알림을 받는다
    private void OnEnable()
    {
        Net.State.RoomChanged += OnRoomStateChanged; // §115 S2
        session = Net.Session; // §115 S5: 예전 PUN 콜백(방장 교체·입장·퇴장) 자리
        session.HostChanged += OnHostChanged;
        session.PlayerJoined += OnPlayerJoined;
        session.PlayerLeft += OnPlayerLeft;
    }

    // §115 S2: 예전 Photon 속성 콜백 자리 — 감싸는 층 공유 상태(Net.State)의 바뀜 알림을 받는다
    private void OnDisable()
    {
        Net.State.RoomChanged -= OnRoomStateChanged; // §115 S2
        if (session == null) return;
        session.HostChanged -= OnHostChanged;
        session.PlayerJoined -= OnPlayerJoined;
        session.PlayerLeft -= OnPlayerLeft;
        session = null;
    }

    // public override void OnRoomPropertiesUpdate(Hashtable propertiesThatChanged)
    private void OnRoomStateChanged(IReadOnlyDictionary<string, object> propertiesThatChanged)
    {
        if (propertiesThatChanged.ContainsKey(NetKeys.MonsterActorNumbers)) EnforcePolicy();
    }

    private static void EnforcePolicy()
    {
        if (!Net.Session.IsHost || !RoomState.IsInRoom()) return;

        int desired = Policy.DesiredHostSlot(); // §115 S5
        if (desired < 0 || desired == Net.Session.LocalSlot()) return;
        if (desired == requestedActor && SwitchPending) return;

        // Player target = PhotonNetwork.CurrentRoom.GetPlayer(desired);
        // if (!PhotonNetwork.SetMasterClient(target))
        PlayerId target = Net.Session.FromSlot(desired);
        if (!target.IsValid) return;

        if (!Net.Session.RequestHostTransfer(target)) // §115 S5
        {
            requestedActor = -1;
            Debug.LogWarning($"[MasterClientPolicy] Host transfer to {desired} was not sent. Will retry.");
            return;
        }
        requestedActor = desired;
        requestedAt = Time.realtimeSinceStartup;
        Debug.Log($"[MasterClientPolicy] Master {Net.Session.LocalSlot()} -> {desired} (earliest joined non-monster).");
        RoomSyncLog.Note("Handing master to " + desired);
    }
}
