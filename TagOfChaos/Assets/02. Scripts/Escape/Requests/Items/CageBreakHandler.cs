// 술래가 사이렌 철창을 내려찍어 부순다(EscapeOp.CageBreak, Request1202 P1 #10). 주인: escape-items
// A = 함정 번호, Pos = 내려찍은 자리. 판정(술래·봉인 아님·철창이 서 있음·거리)과 Spent 처리는 방장 Host.TryBreakCage가 한다 —
// 받으면 상태가 바뀌었으므로 true(라우터가 Commit). 1회로 부서지고, 화면은 철창이 풀린 것과 같은 연출(SirenTrapPresenter.BreakCage)을 한다.
public sealed class CageBreakHandler : EscapeRequestHandler
{
    public CageBreakHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.CageBreak;

    protected override bool Apply(in EscapeRequest request) => Host.TryBreakCage(request.Sender, request.A, request.Pos);
}
