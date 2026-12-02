using UnityEngine;

// 하늘 대포 타기(EscapeOp.SkyCannonBoard, §89.24·§89.25). 예전 EscapeAuthority.SkyCannonBoard와 같다. 주인: escape-items
// 쿠키만(술래 거절), 한 대 한 명(앞 사람 착지 + 2초 뒤). 탑승 기록은 방장 AI와 함께 쓰는 Host.TryBoardSky가 넣는다.
public sealed class SkyCannonBoardHandler : EscapeRequestHandler
{
    public SkyCannonBoardHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.SkyCannonBoard;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        int index = request.A;
        if (RoomState.IsMonster(actor)) return false;
        if (EscapeManager.IsRidingVehicle(actor)) return false;
        SkyCannonView gun = SkyCannonView.Find(index);
        if (gun == null || !Host.IsNear(actor, gun.StepsPoint, SkyCannonRules.AuthorityReach)) return false;
        if (!Host.TryBoardSky(gun, actor, out float flight)) return false;
        Host.ExemptMoveUntil(actor, Time.realtimeSinceStartup + ColaCannonRules.LandAt(flight) + 3f); // 들어감·비행은 이동 검사에서 뺀다
        Debug.Log($"[EscapeAuthority] Actor {actor} rode sky cannon {index} -> {gun.Landing} ({flight:F1}s).");
        return true;
    }
}
