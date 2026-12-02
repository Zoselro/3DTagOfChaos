// 옛 술래 E 3초 부수기(EscapeOp.RainbowBreak). 주인: escape-core.
// §110 W에서 없앴다 — 내려찍기 3번(RainbowHit)으로만 부순다. 옛 빌드가 보내도 받지 않는다(늘 false). 예전 EscapeAuthority.RainbowBreak의 남긴 본문도 그대로 옮겼다.
public sealed class RainbowBreakHandler : EscapeRequestHandler
{
    private readonly EscapeAuthority authority;

    public RainbowBreakHandler(EscapeAuthority authority, IEscapeHost host) : base(host) { this.authority = authority; }

    public override EscapeOp Op => EscapeOp.RainbowBreak;

    protected override bool Apply(in EscapeRequest request)
    {
        return false;   // §110 W 술래 E 3초 부수기는 없앴다 — 내려찍기 3번(RainbowHit)으로만 부순다
#pragma warning disable CS0162
        IEscapeStateView state = Host.View;
        int actor = request.Sender, box = request.A;   // Request1202 P2 #19 상자 칸 번호
        if (!RainbowRules.ValidBox(state, box) || state.Rainbows[box].State != RainbowState.Closed || !RoomState.IsMonster(actor)) return false;
        if (!Host.IsNear(actor, authority.Manager.RainbowPosition(state.Rainbows[box].Anchor), EscapeAuthority.InteractReach)) return false;
        Writer.SetRainbow(box, RainbowState.Broken);
        authority.Notice(EscapeNoticeKind.RainbowBroken, null);
        return true;
#pragma warning restore CS0162
    }
}
