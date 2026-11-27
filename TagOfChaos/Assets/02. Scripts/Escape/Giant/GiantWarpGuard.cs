using System.Collections.Generic;
using UnityEngine;

// 거대 괴물 마법진 이동의 안전망(Request1127 6부 G7). 부순 비닐하우스 안 대상처럼 "부서지는 물체 구역 안"에 있는 사람에게,
// 길 찾기가 실패했다고 바로 순간이동하지 말고 그 구역 가장자리까지 걸어간다(가까이 가면 몸통 밟기 TryBodyStomp가 맡는다).
// 판단은 순수 규칙이라 EditMode로 시험한다. 거대 괴물 생각은 방장 화면에서만 돌고 결과는 공유 상태로 복제된다(Photon·Steam 같음).
public static class GiantWarpGuard
{
    public const float EdgeOut = GiantNavMesh.AgentRadius + 1f; // 구역 경계 바깥 이만큼(거대 괴물 몸 반지름 + 여유)

    public static bool ShouldWarp(bool reachable, bool sameFloor, bool targetInZone, bool zoneEdgeReachable) =>
        !reachable && !(sameFloor && targetInZone && zoneEdgeReachable);

    // p가 들어 있는 부서지는 물체 구역(부서졌든 아니든). 계단은 따로 다룬다(StairsOf).
    public static DestructibleUnit ZoneOf(Vector3 p, IReadOnlyList<DestructibleUnit> units)
    {
        if (units == null) return null;
        DestructibleUnit best = null;
        float bestSize = float.MaxValue;
        foreach (DestructibleUnit u in units)
        {
            if (u == null || u.Grade == DestructibleGrade.Stairs) continue;
            Bounds z = u.Zone;
            if (p.x < z.min.x || p.x > z.max.x || p.z < z.min.z || p.z > z.max.z || p.y < z.min.y - 2f || p.y > z.max.y + 2f) continue;
            float size = z.size.x * z.size.z;
            if (size < bestSize) { bestSize = size; best = u; }
        }
        return best;
    }

    // 구역 둘레의 걸어갈 후보 점(바깥으로 EdgeOut, 8곳) — 대상에 가까운 순서
    public static List<Vector3> EdgeCandidates(Bounds zone, Vector3 target)
    {
        var list = new List<Vector3>(8);
        float x0 = zone.min.x - EdgeOut, x1 = zone.max.x + EdgeOut, z0 = zone.min.z - EdgeOut, z1 = zone.max.z + EdgeOut;
        float cx = zone.center.x, cz = zone.center.z, y = target.y;
        list.Add(new Vector3(x0, y, cz)); list.Add(new Vector3(x1, y, cz)); list.Add(new Vector3(cx, y, z0)); list.Add(new Vector3(cx, y, z1));
        list.Add(new Vector3(x0, y, z0)); list.Add(new Vector3(x0, y, z1)); list.Add(new Vector3(x1, y, z0)); list.Add(new Vector3(x1, y, z1));
        list.Sort((a, b) => (a - target).sqrMagnitude.CompareTo((b - target).sqrMagnitude));
        return list;
    }
}
