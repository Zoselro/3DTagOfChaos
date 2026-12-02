// 무지개 상자 열기(EscapeOp.RainbowOpen, §25.5 H, A = 상자 칸 번호 — Request1202 P2 #19): 헬리콥터 모자를 연 사람 손에 준다. 주인: escape-core.
// 예전 EscapeAuthority.RainbowOpen을 그대로 옮겼다(상자 상태 검사가 맨 앞이라 RequiresActiveEscaper는 쓰지 않는다).
public sealed class RainbowOpenHandler : EscapeRequestHandler
{
    private readonly EscapeAuthority authority;

    public RainbowOpenHandler(EscapeAuthority authority, IEscapeHost host) : base(host) { this.authority = authority; }

    public override EscapeOp Op => EscapeOp.RainbowOpen;

    protected override bool Validate(in EscapeRequest request)
    {
        IEscapeStateView state = Host.View;
        int actor = request.Sender, box = request.A;
        // if (state.Rainbow != RainbowState.Closed || !Host.IsActiveEscaper(actor) || state.FlightIndex(actor) >= 0) return false;
        // return Host.IsNear(actor, authority.Manager.RainbowPosition(state.RainbowAnchor), EscapeAuthority.InteractReach) && Host.Catalog.HeliHat != null;
        // Request1202 P2 #19: 상자 2개 — A = 칸 번호. 상자마다 모자 하나라 이미 모자를 든 사람은 다른 상자를 열지 못한다.
        if (!RainbowRules.ValidBox(state, box) || state.Rainbows[box].State != RainbowState.Closed) return false;
        if (!Host.IsActiveEscaper(actor) || state.FlightIndex(actor) >= 0 || Host.Catalog.HeliHat == null) return false;
        if (RainbowRules.HoldsHat(state, actor, Host.Catalog.HeliHat.ItemId)) return false;
        return Host.IsNear(actor, authority.Manager.RainbowPosition(state.Rainbows[box].Anchor), EscapeAuthority.InteractReach);
    }

    protected override bool Apply(in EscapeRequest request)
    {
        IEscapeStateView state = Host.View;
        int box = request.A;
        Writer.SetRainbow(box, RainbowState.Opened);
        var hat = authority.NewItem(Host.Catalog.HeliHat);
        hat.Loc = ItemLocation.Ground;
        hat.Pos = authority.Manager.RainbowPosition(state.Rainbows[box].Anchor);
        Writer.AddItem(hat);
        Host.Give(request.Sender, state.Items.Count - 1, hat.Pos);
        return true;
    }
}
