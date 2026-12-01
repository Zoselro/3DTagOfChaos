using UnityEngine;
using TagOfChaos.Networking;

// 술래 사이렌 함정 놓기(EscapeOp.PlaceBomb). 예전 EscapeAuthority.PlaceBomb과 같다. 주인: escape-items
public sealed class PlaceBombHandler : EscapeRequestHandler
{
    public PlaceBombHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.PlaceBomb;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        Vector3 pos = request.Pos;
        IEscapeStateView state = Host.View;
        if (!RoomState.IsMonster(actor) || !Host.IsNear(actor, pos, 4f)) return false;
        if (state.BombChargesLeft(actor, EscapeAuthority.BombMaxCharges, Net.Clock.Time, Host.BombCooldownNow) <= 0) return false;
        // 재료 건물 둘레에서만(§69 F5), 이번 판에 쓰는 건물에, 재료가 꽂히지 않은 건물에, 건물당 하나(§74 P12)
        int site = Host.World.MaterialBuildingAt(pos, EscapeAuthority.BombBuildingRadius);
        EscapeRules.BombPlace verdict = EscapeRules.CanPlaceBomb(Host.State, site);
        if (verdict != EscapeRules.BombPlace.Ok)
        {
            Host.NoticeTo(actor, EscapeNoticeKind.BombRejected, ((byte)verdict).ToString());
            return false;
        }
        Writer.AddBomb(new EscapeState.Bomb { Id = Writer.TakeId(), Owner = actor, Pos = Host.World.SnapToGround(pos), Building = -1, Site = site });
        return true;
    }
}
