using System.Collections.Generic;
using UnityEngine;

// Request1202 #26 술래 벽장(순간이동 도착) 자리 계산 — 씬 없이 계산만 한다(물리 검사는 P90MapSetup이 한다).
// 좌표는 건물 평면 틀: 원점 = 건물 뿌리, +Z = 건물 앞(앞문 쪽), +X = 오른쪽, 단위 m(건물 크기 비율과 상관없음).
// 자리: 앞문 바깥 땅, 문 축에서 옆으로 약 6 m 비켜 통로를 막지 않고 문을 본다(FifthBuildingTool.ClosetSpots와 같은 기준).
public static class ClosetSpotRules
{
    public const float SideOffset = 6f;      // 문 축에서 옆으로 비키는 거리(가장 좋은 값)
    public const float CorridorHalf = 2f;    // 문 앞 통로 반폭 — 벽장 몸이 이 안으로 들어오면 안 된다
    public const float MarkerGap = 5f;       // 상자·로켓·스폰 표시에서 이보다 멀어야 한다(평면 거리)
    public const float MinGap = 1.5f;        // 앞면에서 벽장 뿌리까지(가장 가까이)
    public const float MaxGap = 8f;
    public const float GapStep = 0.5f;
    private static readonly float[] Sides = { 6f, -6f, 5f, -5f, 7f, -7f, 8f, -8f, 4.5f, -4.5f, 9f, -9f };

    public struct Spot
    {
        public Vector2 Local;   // 건물 평면 틀의 (x, z)
        public float Yaw;       // 건물 평면 틀 기준 벽장 앞(+Z)의 방향(도, 0~360)
        public float Score;     // 작을수록 좋다
    }

    // 건물 앞면까지의 거리: 건물 모양 꼭짓점(평면 틀) 가운데 가장 앞(+Z)인 것. 꼭짓점이 없거나 모두 뒤면 0.
    public static float FrontReach(IEnumerable<Vector2> corners)
    {
        float front = 0f;
        foreach (Vector2 c in corners) if (c.y > front) front = c.y;
        return front;
    }

    // from에서 to를 보는 방향(도, 0~360, +Z = 0, +X = 90).
    public static float YawToward(Vector2 from, Vector2 to)
    {
        Vector2 d = to - from;
        if (d.sqrMagnitude < 1e-8f) return 0f;
        float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
        return yaw < 0f ? yaw + 360f : yaw;
    }

    // 벽장 바닥 네 모서리(평면 틀). half = (옆 반폭, 앞뒤 반깊이).
    public static void Footprint(Vector2 center, float yaw, Vector2 half, Vector2[] four)
    {
        float r = yaw * Mathf.Deg2Rad;
        var fwd = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
        var right = new Vector2(fwd.y, -fwd.x);
        four[0] = center + right * half.x + fwd * half.y;
        four[1] = center - right * half.x + fwd * half.y;
        four[2] = center - right * half.x - fwd * half.y;
        four[3] = center + right * half.x - fwd * half.y;
    }

    // 벽장 몸이 문 앞 통로(문 축 doorX ± corridorHalf, 앞면 앞쪽)를 막지 않는가 — 네 모서리가 모두 통로 한쪽 바깥.
    public static bool ClearOfCorridor(Vector2 center, float yaw, Vector2 half, float doorX, float corridorHalf)
    {
        var four = new Vector2[4];
        Footprint(center, yaw, half, four);
        bool right = four[0].x > doorX;
        for (int i = 0; i < 4; i++)
        {
            float off = four[i].x - doorX;
            if ((off > 0f) != right || Mathf.Abs(off) < corridorHalf) return false;
        }
        return true;
    }

    // 표시(상자·로켓·스폰)에서 평면 거리로 gap보다 멀다.
    public static bool FarFromMarkers(Vector3 spot, IReadOnlyList<Vector3> markers, float gap)
    {
        if (markers == null) return true;
        float g2 = gap * gap;
        for (int i = 0; i < markers.Count; i++)
        {
            float dx = markers[i].x - spot.x, dz = markers[i].z - spot.z;
            if (dx * dx + dz * dz <= g2) return false;
        }
        return true;
    }

    // 앞문 바깥 후보(좋은 순서): 문 축 doorX에서 옆으로 비키고, 앞면(front)에서 MinGap~MaxGap 바깥, 문 앞면 가운데를 본다.
    // 통로를 막는 후보는 뺀다. 점수 = 옆 거리가 SideOffset에서 벗어난 정도 × 2 + 앞면에서 떨어진 거리.
    public static List<Spot> Candidates(float front, float doorX, Vector2 half)
    {
        var ordered = new List<(Spot spot, int order)>();
        var door = new Vector2(doorX, front);
        for (float gap = MinGap; gap <= MaxGap + 1e-4f; gap += GapStep)
            foreach (float side in Sides)
            {
                var at = new Vector2(doorX + side, front + gap);
                float yaw = YawToward(at, door);
                if (!ClearOfCorridor(at, yaw, half, doorX, CorridorHalf)) continue;
                ordered.Add((new Spot { Local = at, Yaw = yaw, Score = Mathf.Abs(Mathf.Abs(side) - SideOffset) * 2f + gap }, ordered.Count));
            }
        // 점수가 같으면 넣은 순서(gap 다음 Sides 순서)를 지킨다 — List.Sort는 안정 정렬이 아니다.
        ordered.Sort((a, b) =>
        {
            int c = a.spot.Score.CompareTo(b.spot.Score);
            return c != 0 ? c : a.order.CompareTo(b.order);
        });
        var list = new List<Spot>(ordered.Count);
        for (int i = 0; i < ordered.Count; i++) list.Add(ordered[i].spot);
        return list;
    }
}
