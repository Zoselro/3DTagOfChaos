// 든 것 하나 떨어뜨리기(EscapeOp.Drop). 예전 EscapeAuthority.Drop과 같다. 주인: escape-items
// 끝내는 요청이라 이동이 의심스러워도 받는다(NeedsTrustedPosition = false).
public sealed class DropHandler : EscapeRequestHandler
{
    public DropHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.Drop;
    public override bool NeedsTrustedPosition => false;

    protected override bool Apply(in EscapeRequest request) =>
        Host.Dropper.DropOne(request.Sender, request.A, DropSites.Requested(request.Pos));
}
