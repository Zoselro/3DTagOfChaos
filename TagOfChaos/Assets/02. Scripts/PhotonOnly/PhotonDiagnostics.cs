using ExitGames.Client.Photon;
using Photon.Pun;
using UnityEngine;

// 진단 계약(INetDiagnostics)의 Photon 구현(AgentPlan.md 4.5) — 예전 NetJumpProbe의 PUN 네트워크 시뮬레이션·핑.
// 화면 멈춤 감시(StallWatch)에 받은 Photon 이벤트를 알려 준다(예전 StallWatch.Bootstrap이 직접 구독하던 것).
internal sealed class PhotonDiagnostics : INetDiagnostics
{
    private static bool countingEvents;

    public bool SimulationEnabled => PhotonNetwork.NetworkingClient.LoadBalancingPeer.IsSimulationEnabled;

    public void SetSimulation(bool on, int latencyMs, int jitterMs, int lossPercent)
    {
        var peer = PhotonNetwork.NetworkingClient.LoadBalancingPeer;
        var s = peer.NetworkSimulationSettings;
        s.IncomingLag = s.OutgoingLag = latencyMs / 2;
        s.IncomingJitter = s.OutgoingJitter = jitterMs / 2;
        s.IncomingLossPercentage = s.OutgoingLossPercentage = lossPercent;
        peer.IsSimulationEnabled = on;
    }

    public int PingMs => PhotonNetwork.GetPing();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CountEventsForStallWatch()
    {
        if (countingEvents) return;
        countingEvents = true;
        PhotonNetwork.NetworkingClient.EventReceived += OnEvent;
        Application.quitting += () =>
        {
            countingEvents = false;
            PhotonNetwork.NetworkingClient.EventReceived -= OnEvent;
        }; // 에디터 Play 끝
    }

    private static void OnEvent(EventData e) => StallWatch.CountEvent(e.Code);
}
