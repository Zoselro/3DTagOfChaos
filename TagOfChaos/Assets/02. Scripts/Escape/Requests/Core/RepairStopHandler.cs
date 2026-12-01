using TagOfChaos.Networking;

// 수리 떼기(EscapeOp.RepairStop)·다 참(EscapeOp.RepairFinish). 같은 판정에 여유만 다르다 — 설치기가 finish를 달리해 두 번 등록한다. 주인: escape-core.
// 예전 EscapeAuthority.RepairStop을 그대로 옮겼다. 끝내는 요청이라 이동이 의심스러워도 받는다(NeedsTrustedPosition = false).
public sealed class RepairStopHandler : EscapeRequestHandler
{
    private const float RepairFinishTolerance = 0.1f; // 누르는 사람 화면과 방장 계산의 차이(요청 왕복 지연)

    private readonly EscapeAuthority authority;
    private readonly bool finish;

    public RepairStopHandler(EscapeAuthority authority, IEscapeHost host, bool finish) : base(host)
    {
        this.authority = authority;
        this.finish = finish;
    }

    public override EscapeOp Op => finish ? EscapeOp.RepairFinish : EscapeOp.RepairStop;
    public override bool NeedsTrustedPosition => false;

    protected override bool Validate(in EscapeRequest request)
    {
        IEscapeStateView state = Host.View;
        int b = request.A;
        if (b < 0 || b >= state.Buildings.Count) return false;
        EscapeState.Building building = state.Buildings[b];
        return building.Repairer == request.Sender && !building.Repaired;
    }

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender, b = request.A;
        EscapeState.Building building = Host.View.Buildings[b];
        double now = Net.Clock.Time;
        float progress = building.ProgressAtTime(now);
        // 누르는 사람 화면에서 다 찼다(finish) — 방장 계산이 왕복 지연만큼 늦을 수 있어 여유를 둔다. 떼기만 했으면 지금 값에서 멈춘다.
        if (progress >= 1f - (finish ? RepairFinishTolerance : 0f) && authority.HeldMaterialFor(actor, b) >= 0)
        {
            authority.CompleteRepair(b, now);
            return true;
        }
        authority.StopRepair(b, now);
        return true;
    }
}
