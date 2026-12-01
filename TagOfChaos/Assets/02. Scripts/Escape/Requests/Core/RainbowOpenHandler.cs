// 무지개 상자 열기(EscapeOp.RainbowOpen, §25.5 H): 헬리콥터 모자를 연 사람 손에 준다. 주인: escape-core.
// 예전 EscapeAuthority.RainbowOpen을 그대로 옮겼다(상자 상태 검사가 맨 앞이라 RequiresActiveEscaper는 쓰지 않는다).
public sealed class RainbowOpenHandler : EscapeRequestHandler
{
    private readonly EscapeAuthority authority;

    public RainbowOpenHandler(EscapeAuthority authority, IEscapeHost host) : base(host) { this.authority = authority; }

    public override EscapeOp Op => EscapeOp.RainbowOpen;

    protected override bool Validate(in EscapeRequest request)
    {
        IEscapeStateView state = Host.View;
        int actor = request.Sender;
        if (state.Rainbow != RainbowState.Closed || !Host.IsActiveEscaper(actor) || state.FlightIndex(actor) >= 0) return false;
        return Host.IsNear(actor, authority.Manager.RainbowPosition(state.RainbowAnchor), EscapeAuthority.InteractReach) && Host.Catalog.HeliHat != null;
    }

    protected override bool Apply(in EscapeRequest request)
    {
        IEscapeStateView state = Host.View;
        Writer.SetRainbow(RainbowState.Opened);
        var hat = authority.NewItem(Host.Catalog.HeliHat);
        hat.Loc = ItemLocation.Ground;
        hat.Pos = authority.Manager.RainbowPosition(state.RainbowAnchor);
        Writer.AddItem(hat);
        Host.Give(request.Sender, state.Items.Count - 1, hat.Pos);
        return true;
    }
}
