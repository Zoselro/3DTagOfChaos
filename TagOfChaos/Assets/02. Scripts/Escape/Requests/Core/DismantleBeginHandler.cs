using UnityEngine;

// 스파이 해체 도구(EscapeOp.DismantleBegin, §25.3 Q8): 누르기 시작한 건물·시각을 기억해 둔다. 주인: escape-core.
// 예전 EscapeAuthority.DismantleBegin·CanDismantle을 그대로 옮겼다. 공유 상태는 바꾸지 않으므로 늘 false(Commit 없음)다.
public sealed class DismantleBeginHandler : EscapeRequestHandler
{
    private readonly EscapeAuthority authority;
    private readonly DismantleTracker tracker;

    public DismantleBeginHandler(EscapeAuthority authority, IEscapeHost host, DismantleTracker tracker) : base(host)
    {
        this.authority = authority;
        this.tracker = tracker;
    }

    public override EscapeOp Op => EscapeOp.DismantleBegin;

    protected override bool Validate(in EscapeRequest request) => CanDismantle(authority, Host, request.Sender, request.A);

    protected override bool Apply(in EscapeRequest request)
    {
        tracker.Begin(request.Sender, request.A, Time.realtimeSinceStartup);
        return false;
    }

    // 해체 자격(DismantleBegin·Dismantle가 같은 판정을 쓴다): 스파이, 재료가 든 가동 건물, 탈출구가 아직 닫힘, 두 손이 비어 있음, 해체 도구, 수리 자리 근처.
    internal static bool CanDismantle(EscapeAuthority authority, IEscapeHost host, int actor, int b)
    {
        IEscapeStateView state = host.View;
        if (!RoomState.IsSpy(actor) || !host.IsActiveEscaper(actor) || b < 0 || b >= state.Buildings.Count) return false;
        EscapeState.Building building = state.Buildings[b];
        if (!building.Active || building.ItemIndex < 0 || state.AnyExitOpen) return false; // 탈출구가 열린 뒤에는 뺄 수 없다
        if (authority.HoldsTwoHanded(actor)) return false; // 두 손으로 무언가를 들고 있으면 해체할 수 없다(뺀 재료를 받을 손이 없다, §26 R15)
        return host.HeldTool(actor, ToolKind.Dismantle) >= 0 && host.IsNear(actor, authority.Manager.BuildingRepairPoint(b), EscapeAuthority.RepairReach);
    }
}
