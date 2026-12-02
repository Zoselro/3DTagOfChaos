using UnityEngine;
using TagOfChaos.Networking;

// §91 본인 화면이 "허공으로 떨어졌다"고 알렸다(EscapeOp.FellFromSky). 예전 EscapeAuthority.FellFromSky와 같다. 주인: escape-items
// 방장의 위치 기록도 1층 바닥보다 12 m 넘게 아래면 부서짐(DeathCause.Fall). 부서짐은 플레이어 속성으로 쓰므로 언제나 false(Commit 없음 — 예전 그대로).
// 예전 첫 검사 줄의 IsActiveEscaper는 부모(RequiresActiveEscaper)가 먼저 본다 — 그 줄의 다른 검사는 모두 부작용이 없어 결과가 같다.
public sealed class FellFromSkyHandler : EscapeRequestHandler
{
    public FellFromSkyHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.FellFromSky;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        IEscapeStateView state = Host.View;
        if (!Host.MapHasSkyFall || state == null || RoomState.IsMonster(actor) || Host.IsFallJudged(actor)) return false;
        if (state.GlideIndex(actor) >= 0) return false;
        if (!Host.TryLastPosition(actor, out Vector3 at) || at.y > SkyFallRules.FloorY - SkyFallRules.LethalDrop) return false;
        NetPlayer p = Host.FindPlayer(actor);
        if (p == null || RoomState.IsBroken(p)) return false;
        Host.MarkFallJudged(actor);
        AuthorityProps.SetPlayer(p.ActorNumber, new NetProps { { NetKeys.HitCount, 2 }, { NetKeys.DeathCause, (int)DeathCause.Fall } });
        Debug.Log($"[EscapeAuthority] Actor {actor} fell into the void at y={at.y:F1} — broken (Fall).");
        return false;
    }
}
