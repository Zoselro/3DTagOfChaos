// 스파이가 다 채운 로켓에 탄다(EscapeOp.RocketBoard, D21). 주인: escape-core.
// 예전 EscapeAuthority.RocketBoard를 그대로 옮겼다(스파이 검사가 맨 앞이라 RequiresActiveEscaper는 쓰지 않는다).
public sealed class RocketBoardHandler : EscapeRequestHandler
{
    private readonly EscapeAuthority authority;

    public RocketBoardHandler(EscapeAuthority authority, IEscapeHost host) : base(host) { this.authority = authority; }

    public override EscapeOp Op => EscapeOp.RocketBoard;

    protected override bool Validate(in EscapeRequest request)
    {
        int actor = request.Sender;
        if (!RoomState.IsSpy(actor) || !Host.IsActiveEscaper(actor) || !Host.State.RocketComplete) return false;
        return Host.IsNear(actor, authority.Manager.RocketPosition, EscapeAuthority.InteractReach) && !authority.HoldsTwoHanded(actor);
    }

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        authority.ReturnHeldToChests(actor);   // §110 R 로켓에 타면(탈출) 든 것은 바로 상자로
        Host.State.Boarded.Add(actor);
        authority.TryLaunchRocket();
        return true;
    }
}
