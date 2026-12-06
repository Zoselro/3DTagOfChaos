using TagOfChaos.Networking;
using UnityEngine;

// §110 W 술래 내려찍기(EscapeOp.RainbowHit): 간격을 지키면 맞은 횟수 +1, RainbowHitsToBreak번이면 부서진다(금은 남음 — 술래가 바뀌어도). 주인: escape-core.
// 예전 EscapeAuthority.RainbowHit과 rainbowHitReadyAt을 그대로 옮겼다. 다음 내려찍기를 받는 시각은 판에 하나(사람별 아님)라 이 처리기가 갖는다.
// 예전처럼 Adopt·나감 때 건드리지 않는다.
public sealed class RainbowHitHandler : EscapeRequestHandler
{
    private readonly EscapeAuthority authority;
    // private double readyAt;
    private readonly double[] readyAt = new double[EscapeState.RainbowCount];   // Request1202 P2 #19 상자마다

    public RainbowHitHandler(EscapeAuthority authority, IEscapeHost host) : base(host) { this.authority = authority; }

    public override EscapeOp Op => EscapeOp.RainbowHit;

    protected override bool Apply(in EscapeRequest request)
    {
        IEscapeStateView state = Host.View;
        int actor = request.Sender;
        double now = Host.Now;   // 방장 공용 시계(Net.Clock.Time) — 시험은 고정 시각을 넣는다
        if (MonsterEffectRules.IsSealed(state, actor, now)) return false;   // Request1202 P1 #9 껌 봉인 중에는 내려찍기도 받지 않는다
        int box = request.A;   // Request1202 P2 #19 상자 칸 번호
        if (!RainbowRules.ValidBox(state, box)) return false;
        EscapeState.RainbowBox target = state.Rainbows[box];
        if (!EscapeAuthority.RainbowHitAccepted(target.State, RoomState.IsMonster(actor), Host.IsNear(actor, authority.Manager.RainbowPosition(target.Anchor), EscapeAuthority.InteractReach), now, readyAt[box])) return false;
        readyAt[box] = now + EscapeAuthority.RainbowHitInterval;
        byte hits = Writer.AddRainbowHit(box);
        Debug.Log($"[EscapeAuthority] Rainbow chest {box} hit {hits}/{EscapeAuthority.RainbowHitsToBreak} by actor {actor}.");
        if (hits >= EscapeAuthority.RainbowHitsToBreak)
        {
            Writer.SetRainbow(box, RainbowState.Broken);
            authority.Notice(EscapeNoticeKind.RainbowBroken, null);
        }
        return true;
    }
}
