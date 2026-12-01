// 옛 즉시 수색 폭탄(EscapeOp.SearchBomb) — 이제 던진다(EscapeOp.Throw, §70.3). 언제나 받지 않는다. 주인: escape-items
public sealed class SearchBombHandler : EscapeRequestHandler
{
    public SearchBombHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.SearchBomb;

    protected override bool Apply(in EscapeRequest request) => false;
}
