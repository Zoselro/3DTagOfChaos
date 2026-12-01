// 상자 열기(EscapeOp.OpenChest, §90 C8·§110 C). 주인: escape-core.
// 예전 EscapeAuthority.OpenChest를 그대로 옮겼다 — 맨 앞의 IsActiveEscaper 검사는 부모(RequiresActiveEscaper)가 한다.
public sealed class OpenChestHandler : EscapeRequestHandler
{
    private readonly EscapeAuthority authority;

    public OpenChestHandler(EscapeAuthority authority, IEscapeHost host) : base(host) { this.authority = authority; }

    public override EscapeOp Op => EscapeOp.OpenChest;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Validate(in EscapeRequest request)
    {
        IEscapeStateView state = Host.View;
        int actor = request.Sender, chest = request.A;
        if (chest < 0 || chest >= state.Chests.Count) return false;
        if (state.FlightIndex(actor) >= 0) return false;                 // 모자로 나는 중에는 줍지 못한다(§26 A)
        if (GamePhaseState.Current == GamePhase.Prepare) return false;   // 준비 시간에는 상자가 없다(§26 R2)
        EscapeState.Chest c = state.Chests[chest];
        if (c.Opened) return false;
        if (c.Spy && !RoomState.IsSpy(actor)) return false; // 쿠키는 스파이 상자를 열 수 없다(D7)
        return Host.IsNear(actor, Host.World.ChestPosition(c.Anchor), EscapeAuthority.InteractReach);
    }

    protected override bool Apply(in EscapeRequest request)
    {
        IEscapeStateView state = Host.View;
        int actor = request.Sender, chest = request.A;
        EscapeState.Chest c = state.Chests[chest];
        // §90 C8 열 때 내용을 정한다(이미 정했거나 다시 생긴 재료가 들어 있으면 그대로)
        if (!c.Filled && state.ItemInChest(chest) < 0) authority.FillChest(chest, actor);
        c = state.Chests[chest];
        c.Opened = true;
        c.Filled = true;
        Writer.SetChest(chest, c);
        int item = state.ItemInChest(chest);
        if (item < 0) return true;
        // 일반·스파이 상자 모두(§110 C): 열린 상자 위에 떠서 무엇인지 보이고, 원하면 E로 줍고 아니면 그대로 둔다 — 누구나 주울 수 있다(§69 B2, 사용자 확정)
        authority.ShowOnChest(item, chest);
        return true;
    }
}
