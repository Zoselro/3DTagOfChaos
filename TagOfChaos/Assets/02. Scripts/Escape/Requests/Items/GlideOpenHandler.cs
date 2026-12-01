using TagOfChaos.Networking;

// 패러글라이더 펴기(EscapeOp.GlideOpen, §90 P5). 예전 EscapeAuthority.GlideOpen과 같다. 주인: escape-items
public sealed class GlideOpenHandler : EscapeRequestHandler
{
    public GlideOpenHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.GlideOpen;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        IEscapeStateView state = Host.View;
        if (state.GlideIndex(actor) >= 0 || state.FlightIndex(actor) >= 0) return false;
        int item = state.HeldItemAt(actor, request.A);
        ItemSO def = item >= 0 ? Host.Catalog.Find(state.Items[item].Id) : null;
        if (def == null || !def.IsTool || def.Tool.Kind != ToolKind.Paraglider) return false;
        Host.UseUpTool(item);   // 1회용(펴면 없어진다)
        Writer.AddGlide(new EscapeState.Glide { Actor = actor, At = Net.Clock.Time });
        return true;
    }
}
