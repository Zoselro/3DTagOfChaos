using System.Collections.Generic;
using UnityEngine;

// 통과성 검사에서 "건물 안"으로 보는 바닥(건물 뿌리 기준 XZ) — 방(벽 안쪽 + RoomMargin)과 문 복도(문 가운데 ± CorridorHalfWidth,
// 방 벽에서 문 끝까지 + CorridorOverrun). 초콜릿 공장 재료 건물(CHO_Bld_ 메타)과 5번째 Meshy 건물(B5_, 실내 메시·문·경사로)이 같이 쓴다.
// 방 바닥 높이(FloorY)를 주면 방 XZ 안에서는 바닥 BelowFloor m 아래보다 낮은 곳(땅에서 떠 있는 방 아래 땅)을 건물 안으로 보지 않는다.
// 순수 자료(씬 없음) — 시험은 BuildingFootprintTests.
public sealed class BuildingFootprint
{
    public const float RoomMargin = 0.5f;
    public const float CorridorHalfWidth = 2.9f;
    public const float CorridorOverrun = 1f;
    public const float BelowFloor = 1f;

    private readonly struct Corridor
    {
        public readonly float X, ZMin, ZMax;
        public Corridor(float x, float zMin, float zMax) { X = x; ZMin = zMin; ZMax = zMax; }
    }

    public readonly Vector2 RoomMin, RoomMax;   // x = 로컬 x, y = 로컬 z
    public readonly float FloorY;               // 방 바닥 로컬 높이(없으면 음의 무한 — 높이를 보지 않는다)
    private readonly List<Corridor> corridors = new List<Corridor>();

    public BuildingFootprint(Vector2 roomMin, Vector2 roomMax, float floorY = float.NegativeInfinity)
    {
        RoomMin = Vector2.Min(roomMin, roomMax);
        RoomMax = Vector2.Max(roomMin, roomMax);
        FloorY = floorY;
    }

    public Vector2 RoomCentre => (RoomMin + RoomMax) * 0.5f;
    public int CorridorCount => corridors.Count;

    // 문 끝(doorZ)이 방 가운데보다 앞이면 앞벽, 뒤면 뒷벽에서 문 끝까지
    public void AddCorridor(float centreX, float doorZ)
    {
        float wall = doorZ > RoomCentre.y ? RoomMax.y : RoomMin.y;
        corridors.Add(new Corridor(centreX, Mathf.Min(doorZ, wall) - CorridorOverrun, Mathf.Max(doorZ, wall) + CorridorOverrun));
    }

    public bool Contains(Vector3 local)
    {
        if (local.x > RoomMin.x - RoomMargin && local.x < RoomMax.x + RoomMargin && local.z > RoomMin.y - RoomMargin && local.z < RoomMax.y + RoomMargin)
            return local.y > FloorY - BelowFloor;   // 방 아래 땅은 복도가 겹쳐도 건물 밖
        foreach (Corridor c in corridors)
            if (Mathf.Abs(local.x - c.X) < CorridorHalfWidth && local.z > c.ZMin && local.z < c.ZMax) return true;
        return false;
    }

    // 쿠키가 재료를 꽂으며 서는 자리: 받침(repair)에서 방 가운데 쪽 standOff m(가운데가 더 가까우면 가운데까지).
    // 받침이 방 가운데(CentreTolerance m 안)에 있으면(5번째 건물) fallback 방향(문 쪽)으로 standOff m. fallback이 0이면 받침 자리 그대로.
    public const float CentreTolerance = 0.25f;

    public static Vector3 StandPoint(Vector3 repair, Vector3 centre, Vector3 fallback, float standOff)
    {
        Vector3 toCentre = Vector3.ProjectOnPlane(centre - repair, Vector3.up);
        if (toCentre.sqrMagnitude < CentreTolerance * CentreTolerance) return repair + Vector3.ProjectOnPlane(fallback, Vector3.up).normalized * standOff;
        return repair + toCentre.normalized * Mathf.Min(standOff, toCentre.magnitude);
    }

    // 방 가운데에 받침이 있으면 괴물 출발점이 받침 속이 되므로, 가운데와 문 쪽 벽 사이 가운데로 옮긴다
    public Vector2 SeedXZ(Vector2 obstacleXZ, float doorZ, float clear)
    {
        Vector2 c = RoomCentre;
        if ((obstacleXZ - c).magnitude >= clear) return c;
        float wall = doorZ > c.y ? RoomMax.y : RoomMin.y;
        return new Vector2(c.x, (c.y + wall) * 0.5f);
    }
}
