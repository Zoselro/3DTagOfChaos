using TagOfChaos.Networking;
using UnityEngine;

// 스파이 해체 끝(EscapeOp.Dismantle, §25.3 Q8·§26 R15): 같은 건물을 DismantleSeconds 이상 눌렀으면 재료를 빼 스파이 손에 준다. 주인: escape-core.
// 예전 EscapeAuthority.Dismantle을 그대로 옮겼다(스파이 검사가 맨 앞이라 RequiresActiveEscaper는 쓰지 않는다).
public sealed class DismantleHandler : EscapeRequestHandler
{
    private readonly EscapeAuthority authority;
    private readonly DismantleTracker tracker;

    public DismantleHandler(EscapeAuthority authority, IEscapeHost host, DismantleTracker tracker) : base(host)
    {
        this.authority = authority;
        this.tracker = tracker;
    }

    public override EscapeOp Op => EscapeOp.Dismantle;

    protected override bool Validate(in EscapeRequest request)
    {
        int actor = request.Sender, b = request.A;
        if (!DismantleBeginHandler.CanDismantle(authority, Host, actor, b)) return false;
        return tracker.HeldLongEnough(actor, b, Time.realtimeSinceStartup, EscapeState.DismantleSeconds);
    }

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender, b = request.A;
        tracker.Forget(actor);

        IEscapeStateView state = Host.View;
        EscapeState.Building building = state.Buildings[b];
        int item = building.ItemIndex;
        building.ItemIndex = -1;
        building.Progress = 0f;
        building.ProgressAt = Net.Clock.Time;
        Writer.SetBuilding(b, building);
        Host.UseUpTool(Host.HeldTool(actor, ToolKind.Dismantle)); // 먼저 도구를 써서 칸을 비운다
        EscapeManager manager = authority.Manager;
        Host.Give(actor, item, manager.DropPointNear(manager.BuildingRepairPoint(b), Host.NextRandom())); // 뺀 재료는 스파이 손으로(§26 R15)
        authority.AnnounceStolen(item);
        return true;
    }
}
