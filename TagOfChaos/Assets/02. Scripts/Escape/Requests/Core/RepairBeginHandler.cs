using TagOfChaos.Networking;
using UnityEngine;

// 건물 수리 시작(EscapeOp.RepairBegin, §25.5 E). 주인: escape-core.
// 예전 EscapeAuthority.RepairBegin·RejectRepair를 그대로 옮겼다. 거절 이유를 로그로 남기므로 IsActiveEscaper도 여기서 본다
// (부모의 RequiresActiveEscaper로 보내면 "not playing" 로그가 빠진다).
public sealed class RepairBeginHandler : EscapeRequestHandler
{
    private readonly EscapeAuthority authority;

    public RepairBeginHandler(EscapeAuthority authority, IEscapeHost host) : base(host) { this.authority = authority; }

    public override EscapeOp Op => EscapeOp.RepairBegin;

    protected override bool Validate(in EscapeRequest request)
    {
        IEscapeStateView state = Host.View;
        int actor = request.Sender, b = request.A, invSlot = request.B;
        if (!Host.IsActiveEscaper(actor) || b < 0 || b >= state.Buildings.Count) return RejectRepair(actor, b, "not playing");
        if (!BuildingRules.RepairOpen(WitchTimeline.Mode)) return RejectRepair(actor, b, "witch time");   // Request1202 P2 #19
        EscapeState.Building building = state.Buildings[b];
        if (!building.Active || building.Repaired) return RejectRepair(actor, b, "already running");
        if (building.Repairer != 0 && building.Repairer != actor) return RejectRepair(actor, b, "busy"); // 한 건물에 한 사람
        if (!Host.IsNear(actor, authority.Manager.BuildingRepairPoint(b), EscapeAuthority.RepairReach)) return RejectRepair(actor, b, "too far");
        int item = state.HeldItemAt(actor, invSlot);
        if (item < 0 || state.Items[item].Id != building.MaterialId) return RejectRepair(actor, b, "wrong item"); // 맞지 않는 재료는 넣을 수 없다(스파이 포함, §25 결정 2)
        return true;
    }

    protected override bool Apply(in EscapeRequest request)
    {
        IEscapeStateView state = Host.View;
        int actor = request.Sender, b = request.A, invSlot = request.B;
        EscapeState.Building building = state.Buildings[b];
        double now = Net.Clock.Time;
        building.Progress = building.ProgressAtTime(now);
        building.ProgressAt = now;
        building.Repairer = actor;
        Writer.SetBuilding(b, building);
        authority.RememberRepairSlot(actor, invSlot);
        authority.DetonateBombsAt(b, actor, now);
        return true;
    }

    // 수리 시작을 받지 않은 이유를 남긴다(§26 H2 — "게이지가 안 찬다" 원인 확인용).
    private static bool RejectRepair(int actor, int b, string reason)
    {
        Debug.Log($"[EscapeAuthority] RepairBegin from actor {actor} on building {b} rejected: {reason}.");
        return false;
    }
}
