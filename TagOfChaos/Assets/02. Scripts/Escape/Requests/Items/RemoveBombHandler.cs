using TagOfChaos.Networking;

// 술래가 자기 사이렌 함정 치우기(EscapeOp.RemoveBomb). 예전 EscapeAuthority.RemoveBomb과 같다. 주인: escape-items
// 끝내는 요청이라 이동이 의심스러워도 받는다(NeedsTrustedPosition = false).
public sealed class RemoveBombHandler : EscapeRequestHandler
{
    public RemoveBombHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.RemoveBomb;
    public override bool NeedsTrustedPosition => false;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        IEscapeStateView state = Host.View;
        int i = state.BombIndex(request.A);
        if (i < 0 || state.Bombs[i].Owner != actor || state.Bombs[i].Spent || state.Bombs[i].Caged || !Host.IsNear(actor, state.Bombs[i].Pos, EscapeAuthority.InteractReach)) return false;
        EscapeState.Bomb bomb = state.Bombs[i];
        bomb.Spent = true;
        bomb.SpentAt = Net.Clock.Time; // 치워도 같은 쿨타임(§25.3.1 R7)
        Writer.SetBomb(i, bomb);
        return true;
    }
}
