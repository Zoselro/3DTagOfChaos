// 네트워크 진단 계약(AgentPlan.md 4.5, 12차 X-01). 지연 흉내(핫스팟 흉내)와 왕복 시간은 지금 Photon 클라이언트만 줄 수 있어
// 구현은 Photon 전용 어셈블리(TagOfChaos.Photon)에 있고 스스로 등록한다. 등록이 없으면 흉내는 꺼진 채로 남고 왕복 시간은 -1이다.
public interface INetDiagnostics
{
    bool SimulationEnabled { get; }
    void SetSimulation(bool on, int latencyMs, int jitterMs, int lossPercent);
    int PingMs { get; }
}

public static class NetDiagnostics
{
    private static INetDiagnostics current = new None();

    public static INetDiagnostics Current => current;

    public static void Register(INetDiagnostics diagnostics) => current = diagnostics ?? new None();

    private sealed class None : INetDiagnostics
    {
        public bool SimulationEnabled => false;
        public void SetSimulation(bool on, int latencyMs, int jitterMs, int lossPercent) { }
        public int PingMs => -1;
    }
}
