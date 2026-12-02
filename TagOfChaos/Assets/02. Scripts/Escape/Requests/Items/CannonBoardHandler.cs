using UnityEngine;
using TagOfChaos.Networking;

// 콜라 대포 타기(EscapeOp.CannonBoard, §68.9). 예전 EscapeAuthority.CannonBoard·TryCannonLanding과 같다. 주인: escape-items
// 주인이 뒤 계단에서 E: 그 순간 보던 방향(aimYaw)으로 맵 끝까지 — 끝에서 가장 가까운 내릴 수 있는 곳을 방장이 정한다.
public sealed class CannonBoardHandler : EscapeRequestHandler
{
    public CannonBoardHandler(IEscapeHost host) : base(host) { }

    public override EscapeOp Op => EscapeOp.CannonBoard;
    protected override bool RequiresActiveEscaper => true;

    protected override bool Apply(in EscapeRequest request)
    {
        int actor = request.Sender;
        int id = request.A;
        int aimYaw = Host.CannonBoardYaw(id, request.B); // Request1202 P1 #16 소환 때 정한 방향(요청의 카메라 방향은 무시)
        IEscapeStateView state = Host.View;
        int i = state.CannonIndex(id);
        if (i < 0) return false;
        EscapeState.Cannon c = state.Cannons[i];
        double now = Net.Clock.Time;
        if (c.Owner != actor || c.Boarded) return false;
        if (c.IsSky) return false; // §89.24 하늘 대포는 SkyCannonBoard
        if (ColaCannonRules.StageAt(c.SummonedAt, 0, 0f, now) != ColaCannonRules.Stage.Waiting) return false;
        if (!Host.IsNear(actor, ColaCannonRules.StepsPoint(c.Pos, c.Yaw), ColaCannonRules.BoardReach + 1f)) return false;
        if (!TryCannonLanding(c.Pos, aimYaw, out Vector3 dest, out float flight, out float ceiling)) return false;
        c.BoardAt = now;
        c.AimYaw = aimYaw;
        c.Dest = dest;
        c.Flight = flight;
        c.Ceiling = ceiling;
        Writer.SetCannon(i, c);
        Host.ExemptMoveUntil(actor, Time.realtimeSinceStartup + ColaCannonRules.LandAt(flight) + 3f); // 들어감·비행은 이동 검사에서 뺀다
        Debug.Log($"[EscapeAuthority] Actor {actor} fired cola cannon {id} toward {aimYaw}° -> {dest} ({flight:F1}s).");
        return true;
    }

    // 입구에서 보는 방향으로 맵 끝(경계에서 EdgeMargin 안쪽)을 찾고, 그 끝에서부터 RangeStep씩 안쪽으로:
    // 바닥이 있고, 맵 안·술래방 밖·빈 곳이고, 걸어서 이어진 첫 곳.
    // 위가 막힌 곳(진저브레드 지하 동굴)에서는 입구 위 천장을 재어 그 아래에서만 바닥을 찾는다(§69 E3).
    private bool TryCannonLanding(Vector3 pos, float aimYaw, out Vector3 dest, out float flight, out float ceiling)
    {
        IEscapeWorld world = Host.World;
        Vector3 mouth = ColaCannonRules.Mouth(pos, aimYaw, ColaCannonRules.FirePitch);
        Vector3 dir = ColaCannonRules.Rotation(aimYaw) * Vector3.forward;
        if (!world.TryCeilingAbove(mouth, 80f, out ceiling)) ceiling = ColaCannonRules.NoCeiling; // 천장 y 0도 천장이다(§78 C2)
        float edge = ColaCannonRules.MinRange;
        for (float d = ColaCannonRules.MinRange; d <= ColaCannonRules.MaxRange; d += ColaCannonRules.EdgeStep)
        {
            if (world.IsOutsideMap(mouth + dir * d, -ColaCannonRules.EdgeMargin)) break;
            edge = d;
        }
        for (float d = edge; d >= ColaCannonRules.MinRange; d -= ColaCannonRules.RangeStep)
        {
            Vector3 probe = mouth + dir * d;
            probe.y = ColaCannonRules.HasCeiling(ceiling) ? Mathf.Min(mouth.y + 40f, ceiling - 0.6f) : mouth.y + 40f;
            if (!world.TryGroundBelow(probe, 100f, out Vector3 ground) || ground.y > mouth.y + 20f) continue; // 바닥 없음·너무 높은 곳
            if (!world.IsValidTeleport(ground) || !world.IsWalkableFromSpawn(ground)) continue;
            dest = ground;
            flight = ColaCannonRules.FlightSeconds(ItemRequestRules.Flat(ground - mouth));
            return true;
        }
        dest = default;
        flight = 0f;
        return false;
    }
}
