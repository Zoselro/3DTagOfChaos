using System.Collections.Generic;
using UnityEngine;

// Request1009Plan.md §106 W2 — 세계 좌표 → 지도 위 자리(0~1, 왼쪽 아래 = 0, 북 = 위).
// - 추상화: IMapProjection
// - 다형성: 구운 지도(BakedMinimapProjection) / 구운 지도가 없을 때 예전처럼 건물 + 나를 담는 사각형(FitBoundsProjection)
// - 캡슐화: 사각형 계산은 각 구현 안에만
public interface IMapProjection
{
    Vector2 ToMap01(Vector3 world);
}

public sealed class BakedMinimapProjection : IMapProjection
{
    private readonly Vector2 min;
    private readonly float size;
    public BakedMinimapProjection(Vector2 worldMin, float worldSize) { min = worldMin; size = Mathf.Max(1f, worldSize); }
    public Vector2 ToMap01(Vector3 world) => new Vector2((world.x - min.x) / size, (world.z - min.y) / size);
}

public sealed class FitBoundsProjection : IMapProjection
{
    public const float MinSpan = 20f;
    public const float Margin = 0.12f;   // 가장자리 표시가 잘리지 않게
    private readonly Vector2 center;
    private readonly float span;

    public FitBoundsProjection(IEnumerable<Vector3> points)
    {
        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        foreach (Vector3 p in points) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z); }
        if (minX > maxX) { minX = maxX = minZ = maxZ = 0f; }
        center = new Vector2((minX + maxX) * 0.5f, (minZ + maxZ) * 0.5f);
        span = Mathf.Max(MinSpan, Mathf.Max(maxX - minX, maxZ - minZ)) / (1f - 2f * Margin);
    }

    public Vector2 ToMap01(Vector3 world) => new Vector2((world.x - center.x) / span + 0.5f, (world.z - center.y) / span + 0.5f);
}
