using UnityEngine;

// §102 빌더가 비웠던 타일 칸(그 맵 타일 메시·재질 그대로, 평소 꺼짐, 충돌 없음 — 걷는 면·NavMesh는 그대로)
public sealed class TileFloorPatch : BrokenGroundFill
{
    public void EditorInit(Renderer[] renderers)
    {
        parts = renderers ?? new Renderer[0];
        Show(false);
    }
}
