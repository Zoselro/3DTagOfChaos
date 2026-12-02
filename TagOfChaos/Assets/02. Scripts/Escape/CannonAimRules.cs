using System;
using System.Collections.Generic;
using UnityEngine;

// Request1202 P1 #16 콜라 대포 자동 조준: 대포가 나타날 때 방장이 설치 자리에서 36방향으로 착지점을 찾아 가장 먼 쪽을 고른다.
// 고른 방향은 Cannon.Yaw·AimYaw, 착지점은 Cannon.Dest에 미리 적는다(탑승 전이라 화면에 착지 표시는 없다, QC).
// 탑승(CannonBoard) 때는 요청의 카메라 방향 대신 미리 정한 방향(BoardYaw)으로 같은 착지 계산을 다시 한다.
public static class CannonAimRules
{
    public const int Directions = 36;
    public const float StepDegrees = 360f / Directions;

    public static float YawOf(int k) => k * StepDegrees;

    // 소환 때 방향을 정해 둔 대포인지(탑승 전·하늘 대포 아님·착지점이 있음)
    public static bool IsPreAimed(in EscapeState.Cannon c) => !c.Boarded && !c.IsSky && c.Dest != Vector3.zero;

    // 탑승 요청의 방향: 미리 정한 대포면 그 방향, 아니면 요청 방향(예전 그대로)
    public static int BoardYaw(in EscapeState.Cannon c, int requestedYaw) => IsPreAimed(c) ? Mathf.RoundToInt(c.AimYaw) : requestedYaw;

    // 순수 선택(시험): edges[k] = k번 방향의 맵 끝 거리(착지 거리의 상한), landing(k) = 실제 착지 거리(없으면 음수).
    // 맵 끝이 먼 방향부터 재고, 남은 방향의 상한이 지금 가장 먼 착지보다 짧으면 멈춘다(착지 계산은 NavMesh 경로 검사가 들어가 비싸다).
    // 가장 먼 방향 번호, 하나도 없으면 -1. 같은 거리면 먼저 잰 방향.
    public static int PickFarthest(IReadOnlyList<float> edges, Func<int, float> landing)
    {
        int n = edges.Count;
        var order = new int[n];
        for (int i = 0; i < n; i++) order[i] = i;
        Array.Sort(order, (a, b) => edges[a] != edges[b] ? edges[b].CompareTo(edges[a]) : a.CompareTo(b));
        int best = -1;
        float bestDistance = -1f;
        foreach (int k in order)
        {
            if (edges[k] <= bestDistance) break;
            float d = landing(k);
            if (d > bestDistance) { best = k; bestDistance = d; }
        }
        return best;
    }

    // 방장: 가장 먼 착지 방향. 없으면 false(부르는 쪽이 소환 방향을 그대로 쓴다).
    public static bool TryAim(IEscapeWorld world, Vector3 pos, out float yaw, out Vector3 dest)
    {
        yaw = 0f;
        dest = default;
        if (world == null) return false;
        var edges = new float[Directions];
        var dests = new Vector3[Directions];
        for (int k = 0; k < Directions; k++) edges[k] = EdgeDistance(world, pos, YawOf(k));
        int best = PickFarthest(edges, k =>
        {
            if (!TryLanding(world, pos, YawOf(k), edges[k], out dests[k], out _, out _)) return -1f;
            return Flat(dests[k] - ColaCannonRules.Mouth(pos, YawOf(k), ColaCannonRules.FirePitch));
        });
        if (best < 0) return false;
        yaw = YawOf(best);
        dest = dests[best];
        return true;
    }

    // 입구에서 그 방향으로 맵 끝(경계에서 EdgeMargin 안쪽)까지의 거리(CannonBoardHandler.TryCannonLanding과 같은 계산).
    public static float EdgeDistance(IEscapeWorld world, Vector3 pos, float aimYaw)
    {
        Vector3 mouth = ColaCannonRules.Mouth(pos, aimYaw, ColaCannonRules.FirePitch);
        Vector3 dir = ColaCannonRules.Rotation(aimYaw) * Vector3.forward;
        float edge = ColaCannonRules.MinRange;
        for (float d = ColaCannonRules.MinRange; d <= ColaCannonRules.MaxRange; d += ColaCannonRules.EdgeStep)
        {
            if (world.IsOutsideMap(mouth + dir * d, -ColaCannonRules.EdgeMargin)) break;
            edge = d;
        }
        return edge;
    }

    // 맵 끝에서 RangeStep씩 안쪽으로: 바닥이 있고, 맵 안·술래방 밖·빈 곳이고, 걸어서 이어진 첫 곳(CannonBoardHandler.TryCannonLanding과 같은 계산).
    public static bool TryLanding(IEscapeWorld world, Vector3 pos, float aimYaw, float edge, out Vector3 dest, out float flight, out float ceiling)
    {
        Vector3 mouth = ColaCannonRules.Mouth(pos, aimYaw, ColaCannonRules.FirePitch);
        Vector3 dir = ColaCannonRules.Rotation(aimYaw) * Vector3.forward;
        if (!world.TryCeilingAbove(mouth, 80f, out ceiling)) ceiling = ColaCannonRules.NoCeiling;
        for (float d = edge; d >= ColaCannonRules.MinRange; d -= ColaCannonRules.RangeStep)
        {
            Vector3 probe = mouth + dir * d;
            probe.y = ColaCannonRules.HasCeiling(ceiling) ? Mathf.Min(mouth.y + 40f, ceiling - 0.6f) : mouth.y + 40f;
            if (!world.TryGroundBelow(probe, 100f, out Vector3 ground) || ground.y > mouth.y + 20f) continue;
            if (!world.IsValidTeleport(ground) || !world.IsWalkableFromSpawn(ground)) continue;
            dest = ground;
            flight = ColaCannonRules.FlightSeconds(Flat(ground - mouth));
            return true;
        }
        dest = default;
        flight = 0f;
        return false;
    }

    private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
}
