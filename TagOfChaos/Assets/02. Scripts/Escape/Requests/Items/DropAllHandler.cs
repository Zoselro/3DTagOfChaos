// 든 것 모두 떨어뜨리기(EscapeOp.DropAll). 예전 EscapeAuthority.DropAll(trusted: false)과 같다. 주인: escape-items
// 끝내는 요청이라 이동이 의심스러워도 받는다(NeedsTrustedPosition = false).
public sealed class DropAllHandler : EscapeRequestHandler
{
    public DropAllHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.DropAll;
    public override bool NeedsTrustedPosition => false;

    protected override bool Apply(in EscapeRequest request) =>
        Host.Dropper.DropAll(request.Sender, DropSites.Requested(request.Pos)) > 0;
}
