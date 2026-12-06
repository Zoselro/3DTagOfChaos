using System.Collections.Generic;
using UnityEngine;
using TagOfChaos.Networking;

// 술래 순간이동(EscapeOp.MonsterWarp, §90 T2). 예전 EscapeAuthority.MonsterWarp와 같다. 주인: escape-items
// 쿨타임 표(warpReadyAt)는 이 처리기 안에 둔다.
public sealed class MonsterWarpHandler : EscapeRequestHandler, IPlayerScoped
{
    private readonly Dictionary<int, float> warpReadyAt = new Dictionary<int, float>();

    public MonsterWarpHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.MonsterWarp;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        int building = request.A;
        IEscapeStateView state = Host.View;
        if (MonsterWarpRules.HostRejectsInProgress(state, actor, Net.Clock.Time)) return false;   // PR #5 리뷰 4 방장이 바뀌어도 연출 중 재요청 거절
        float ready = warpReadyAt.TryGetValue(actor, out float r) ? r - EscapeAuthority.CooldownSlack : 0f;
        if (!MonsterWarpRules.AllowsUnsealed(state, actor, building, RoomState.IsMonster(actor), MonsterElevator.PhaseAllows(GamePhaseState.Current), Time.time, ready, Net.Clock.Time)) return false;   // Request1202 P1 #9 봉인 중 거절
        // warpReadyAt[actor] = Time.time + MonsterModifiers.Cooldown(MonsterWarpRules.Cooldown, Host.View);   // §99.5
        warpReadyAt[actor] = Time.time + MonsterWarpRules.ReadyDelayFromRequest(MonsterModifiers.Cooldown(MonsterWarpRules.Cooldown, Host.View));   // Request1206 Q12 연출 끝(At + 3.8)부터 쿨타임
        Writer.AddWarp(new EscapeState.Warp { Actor = actor, Building = (byte)building, At = Net.Clock.Time + MonsterWarpRules.Lead });
        Debug.Log($"[EscapeAuthority] Monster {actor} warps to building {building}.");
        return true;
    }

    public void Forget(int actor) => warpReadyAt.Remove(actor);
    public void ForgetAll() => warpReadyAt.Clear();
}
