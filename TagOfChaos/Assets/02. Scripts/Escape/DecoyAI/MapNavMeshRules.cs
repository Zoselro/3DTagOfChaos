using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// NavMesh 굽기 규칙(Request1009Plan.md §89 L4) — 에디터 굽기(DecoyNavMeshBaker·GiantNavMeshBaker)와 판 시작 때 다시 굽기(RuntimeNavMeshBaker)가
// 같은 값·같은 빼기 규칙을 쓰게 한 곳에 모았다.
public static class MapNavMeshRules
{
    public const int NotWalkableArea = 1;

    public static NavMeshBuildSettings DecoySettings()
    {
        NavMeshBuildSettings s = NavMesh.GetSettingsByID(0);
        s.agentRadius = DecoyNavMesh.AgentRadius;
        s.agentHeight = DecoyNavMesh.AgentHeight;
        s.agentClimb = DecoyNavMesh.AgentClimb;
        s.agentSlope = DecoyNavMesh.AgentSlope;
        s.minRegionArea = 4f;
        return s;
    }

    public static NavMeshBuildSettings GiantSettings()
    {
        NavMeshBuildSettings s = NavMesh.GetSettingsByID(GiantNavMesh.AgentTypeId);
        s.agentRadius = GiantNavMesh.AgentRadius;
        s.agentHeight = GiantNavMesh.AgentHeight;
        s.agentClimb = GiantNavMesh.AgentClimb;
        s.agentSlope = GiantNavMesh.AgentSlope;
        s.minRegionArea = 30f;
        return s;
    }

    // 쿠키 AI: 문 잎(열린 것처럼)·트리거·캐릭터 몸은 길을 막지 않는다.
    public static bool DecoyExcluded(NavMeshBuildSource s)
    {
        var c = s.component as Collider;
        if (c == null) return false;
        if (c.isTrigger) return true;
        if (c.name == AltarName) return true;   // §100.18 재료 제단은 수리 자리 바로 아래 — 길을 끊지 않게(AI는 상호작용 거리에서 멈춘다)
        // §104 풀밭 수풀·버섯 충돌체(COL_Decor)는 사람과 부딪히므로 AI 길에도 넣는다(AI도 사람처럼 피해 간다). 낮은 풀 혹(COL_DecorLow)은 빼낸다
        if (c.gameObject.layer == GameLayers.ItemOnly) return true;
        return c.GetComponentInParent<InteractableDoor>() != null || c.GetComponentInParent<IGameCharacter>() != null;
    }

    public const string AltarName = "MaterialAltar";
    public const string DecorColliderName = "COL_Decor", DecorBushPrefix = "COL_Bush_";   // CandyMossDecorCollider.ChildName/BushPrefix

    // 거대 괴물: 문 잎·트리거·캐릭터 몸, 작은 소품, 부서지는 술래방 벽·지붕은 막지 않는다.
    public static bool GiantPassable(NavMeshBuildSource s)
    {
        var c = s.component as Collider;
        if (c == null) return false;
        if (c.isTrigger || c.GetComponentInParent<InteractableDoor>() != null || c.GetComponentInParent<IGameCharacter>() != null) return true;
        if (c.name == DecorColliderName || c.name.StartsWith(DecorBushPrefix) || c.gameObject.layer == GameLayers.ItemOnly) return true;   // §104 풀밭 장식은 거대 괴물 길에 넣지 않는다
        Transform room = MonsterRoomOf(c.transform);
        if (room != null && !MonsterRoomBreak.Keep(c, c.bounds, room.position.y)) return true;
        Vector3 size = c.bounds.size;
        return size.x < GiantNavMesh.PropFootprint && size.z < GiantNavMesh.PropFootprint && size.y < GiantNavMesh.PropHeight;
    }

    public static Transform MonsterRoomOf(Transform t)
    {
        for (; t != null; t = t.parent) if (t.name == "MonsterRoom") return t;
        return null;
    }

    // 맵 넓이 기준 굽기 범위: 땅 위 65 m ~ 땅 아래 80 m.
    public static Bounds BoundsFor(MapArea area) =>
        new Bounds(new Vector3(area.Center.x, -7.5f, area.Center.y), new Vector3(area.Rect.width + 8f, 145f, area.Rect.height + 8f));

    // 쿠키 AI 굽기 재료: 물리 충돌체 + 술래방 못 걷는 상자.
    public static List<NavMeshBuildSource> DecoySources(Bounds bounds, Transform room, float roomHalf)
    {
        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(bounds, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
        sources.RemoveAll(DecoyExcluded);
        if (room != null)
            sources.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.ModifierBox,
                transform = Matrix4x4.TRS(room.position, Quaternion.identity, Vector3.one),
                size = new Vector3(roomHalf * 2f + 1f, 60f, roomHalf * 2f + 1f),
                area = NotWalkableArea,
            });
        return sources;
    }

    // 거대 괴물 굽기 재료: 물리 충돌체 − 지나가는 것 − 부서지는 물체(계단 빼고).
    public static List<NavMeshBuildSource> GiantSources(Bounds bounds, UnityEngine.SceneManagement.Scene scene)
    {
        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(bounds, Physics.DefaultRaycastLayers, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), sources);
        sources.RemoveAll(s => s.component != null && s.component.gameObject.scene != scene);
        var destructible = new HashSet<Collider>();
        Transform map = DestructibleCatalog.FindMap(scene);
        if (map != null && DestructionRulesSO.Current != null)
            foreach (DestructibleUnit u in DestructibleCatalog.Build(map, DestructionRulesSO.Current).Units)
                if (u.Grade != DestructibleGrade.Stairs) foreach (Collider c in u.Colliders) destructible.Add(c);
        sources.RemoveAll(s => GiantPassable(s) || (s.component is Collider col && destructible.Contains(col)));
        // §89.24 거대 괴물은 1층만: 하늘 섬으로 오르는 나선 경사로 윗면은 못 걷는 곳(경사로 아래 1층 땅은 막힌 채)
        for (int i = 0; i < sources.Count; i++)
            if (sources[i].component != null && IsRamp(sources[i].component.transform))
            {
                NavMeshBuildSource s = sources[i];
                s.area = NotWalkableArea;
                sources[i] = s;
            }
        return sources;
    }

    public static bool IsRamp(Transform t)
    {
        for (; t != null; t = t.parent) if (t.name == "Ramps") return true;
        return false;
    }
}
