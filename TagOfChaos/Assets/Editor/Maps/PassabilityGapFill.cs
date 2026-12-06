using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

// Request1202 4.7: 통행 검사(MapPassabilityCheck)가 찾은 쿠키 전용 틈(괴물이 4 m 통로 규칙으로 들어가지 못하는 좁은 곳 — 장식 사이·껍데기 틈·처마 밑 골목)을
// 보이지 않는 충돌 상자(BoxCollider만, 이름 COL_GapFill)로 메운다(HobPlinthFill과 같은 방식 — 겉모습은 그대로, 몸만 못 들어간다).
// 칸(0.5 m)마다 바닥에서 Height까지(위에 천장이 있으면 천장 바로 아래까지) 기둥을 세우고, 같은 높이 띠의 이웃 칸은 직사각형 상자 하나로 묶는다.
// 상자는 parentOf가 고른 부모 아래에 둔다(판마다 옮겨지는 묶음·부서지는 건물 아래에 두면 함께 움직이고 함께 꺼진다).
public static class PassabilityGapFill
{
    public const string GroupName = "COL_GapFill";
    // 천장이 없는 칸의 기둥 높이: 상자 윗면이 새 발판이 되지 않게 쿠키가 오를 수 있는 높이(옆 울타리·바위 위 + 1.8 m)보다 훨씬 높게.
    // 천장 밑 기둥은 천장 바로 아래까지라 윗면에 설 자리가 없다.
    public const float Height = 6f;
    public const float MinHeight = 0.3f;     // 이보다 낮은 틈(천장이 바로 위)은 몸이 못 들어가므로 메우지 않는다
    private const float CeilingGap = 0.05f, FloorSink = 0.1f, Band = 0.25f, RaiseReach = 40f, RingOut = 1f, RiseClear = 2f, StepUp = 0.3f, PlateSkin = 0.02f;

    // 씬에서 이 도구가 만든 상자를 모두 지운다(다시 돌리기 전에). 지운 수.
    public static int Clear(IEnumerable<Transform> roots)
    {
        raised.Clear();
        var old = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).Where(t => t.name == GroupName).Select(t => t.gameObject).Distinct().ToList();
        foreach (GameObject go in old) Object.DestroyImmediate(go);
        return old.Count;
    }

    // points: 칸 발 자리(cell 격자). keepClear: 이 자리에서 반경 안은 메우지 않는다(괴물·쿠키 출발점, 상자·수리 자리 같은 목표 — 기본 KeepRadius = 괴물 반경 이상).
    // skip: 메우지 않는 곳(건물 방 안 — 방을 막지 않는다). 경사로(Ramp_*·입구 경사판) 위와 문(InteractableDoor·탈출구 Door_) 둘레 DoorClear m도 메우지 않는다. 만든(높인) 상자 수.
    // 한 번 높인 상자는 다음 Clear 전까지 다시 높이지 않는다(Clear 없이 Fill만 거듭 불러도 높이가 쌓이지 않는다).
    public const float KeepRadius = 2f, DoorClear = 2.5f;
    public static int Fill(IEnumerable<Vector3> points, float cell, System.Func<Vector3, Transform> parentOf, IEnumerable<Vector3> keepClear = null, float keepRadius = KeepRadius, System.Func<Vector3, bool> skip = null)
    {
        List<Vector3> keep = keepClear?.ToList() ?? new List<Vector3>();
        List<Bounds> doors = DoorBounds();
        var columns = new Dictionary<(Transform parent, int floor, int top), Dictionary<(int, int), (float floor, float top)>>();
        var raise = new HashSet<BoxCollider>();
        foreach (Vector3 cellFeet in points.Distinct())
        {
            Vector3 p = cellFeet;
            if (skip != null && skip(p)) continue;
            if (keep.Any(k => Mathf.Abs(k.y - p.y) < 3f && new Vector2(k.x - p.x, k.z - p.z).magnitude < keepRadius)) continue;
            if (doors.Any(d => d.SqrDistance(p) < DoorClear * DoorClear)) continue;
            if (OnRamp(p)) continue;
            // 이미 놓은 상자 윗면에 선 칸(옆 경사로·턱에서 올라섬): 새 상자를 쌓지 않고(계단이 된다) 그 상자를 Height만큼 더 높인다
            if (Physics.Raycast(p + Vector3.up * 0.2f, Vector3.down, out RaycastHit under, 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && under.collider.name == GroupName)
            {
                if (under.collider is BoxCollider raised) raise.Add(raised);
                continue;
            }
            float top = Top(p);
            // 바닥 바로 위(StepUp m 안)에 얇은 판이 떠 있으면(검사 몸 아래 끝 0.15 m보다 낮다 — 진저브레드 지하 오두막 치마 판, 아랫면만 있다) 그 판 위를 기둥 바닥으로 삼는다
            if (top - p.y < MinHeight && top + CeilingGap - p.y < StepUp)
            {
                p = new Vector3(p.x, top + CeilingGap + PlateSkin, p.z);
                top = Top(p);
            }
            if (top - p.y < MinHeight) continue;
            Transform parent = parentOf(p);
            if (parent == null) continue;
            var key = (parent, Mathf.FloorToInt(p.y / Band), Mathf.FloorToInt(top / Band));
            if (!columns.TryGetValue(key, out var set)) columns[key] = set = new Dictionary<(int, int), (float, float)>();
            set[(Mathf.RoundToInt(p.x / cell), Mathf.RoundToInt(p.z / cell))] = (p.y, top);
        }
        raise.RemoveWhere(b => !raised.Add(b));
        int boxes = raise.Count;
        foreach (BoxCollider b in raise) Raise(b);
        foreach (var group in columns)
            boxes += Merge(group.Key.parent, group.Value, cell);
        Physics.SyncTransforms();
        return boxes;
    }

    private static readonly HashSet<BoxCollider> raised = new HashSet<BoxCollider>();

    // 문 자리: 열고 닫는 문(InteractableDoor, 꺼진 것도)과 탈출구 문(EscapeGate 아래 Door_*)의 충돌체·렌더러 경계 상자.
    // 칸과의 거리는 3차원 경계 상자 거리라 다른 층의 문(위·아래로 DoorClear m 넘게 떨어짐)은 막지 않고, 같은 층 문은 피벗이 어디든 잡는다.
    private static List<Bounds> DoorBounds()
    {
        var roots = Object.FindObjectsByType<InteractableDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(d => d.transform).ToList();
        foreach (EscapeGate g in Object.FindObjectsByType<EscapeGate>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            roots.AddRange(g.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Door_")));
        var list = new List<Bounds>();
        foreach (Transform door in roots)
        {
            var b = new Bounds(door.position, Vector3.zero);
            // 꺼진 충돌체·렌더러의 bounds는 원점 크기 0이라 쓰지 않는다 — 켜진 충돌체 bounds와 메시 경계(꺼져 있어도 됨)를 쓴다
            foreach (Collider c in door.GetComponentsInChildren<Collider>(true)) if (c.enabled && c.gameObject.activeInHierarchy) b.Encapsulate(c.bounds);
            foreach (MeshFilter m in door.GetComponentsInChildren<MeshFilter>(true)) if (m.sharedMesh != null) Encapsulate(ref b, m.transform, m.sharedMesh.bounds);
            list.Add(b);
        }
        return list;
    }

    private static void Encapsulate(ref Bounds b, Transform t, Bounds local)
    {
        for (int i = 0; i < 8; i++)
            b.Encapsulate(t.TransformPoint(local.center + Vector3.Scale(local.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f))));
    }

    // 경사로 위 칸: 밟은 충돌체나 그 조상이 경사로(Ramp_* 모델·입구 경사판)
    private static bool OnRamp(Vector3 p)
    {
        if (!Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out RaycastHit floor, 0.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        if (HobPlinthFill.IsRamp(floor.collider)) return true;
        for (Transform t = floor.collider.transform; t != null; t = t.parent)
            if (t.name.StartsWith("Ramp_")) return true;
        return false;
    }

    // 칸 기둥 윗면: 바닥 + Height, 위에 천장이 있으면 천장 바로 아래
    private static float Top(Vector3 p)
    {
        float top = p.y + Height;
        if (Physics.Raycast(p + Vector3.up * 0.1f, Vector3.up, out RaycastHit ceiling, Height, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            top = Mathf.Min(top, ceiling.point.y - CeilingGap);
        return top;
    }

    // 상자 부모: 칸 바닥이나 옆(1 m 안) 충돌체가 재료 건물(QuadrantBuilding) 것이면 그 건물(부서지면 함께 꺼진다),
    // 판마다 옮겨지는 묶음(movingGroups 이름의 부모 바로 아래)이면 그 묶음, 아니면 fallback.
    public static Transform ParentFor(Vector3 p, Transform fallback, params string[] movingGroups)
    {
        var candidates = new List<Collider>();
        if (Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out RaycastHit floor, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) candidates.Add(floor.collider);
        candidates.AddRange(Physics.OverlapSphere(p + Vector3.up * 1f, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore));
        foreach (Collider c in candidates)
        {
            QuadrantBuilding q = c.GetComponentInParent<QuadrantBuilding>();
            if (q != null) return q.transform;
        }
        foreach (Collider c in candidates)
            for (Transform t = c.transform; t != null && t.parent != null; t = t.parent)
                if (movingGroups.Contains(t.parent.name)) return t;
        return fallback;
    }

    // 상자 윗면을 올린다: 위 RaiseReach m 안에 천장(경사로 밑면 등)이 있으면 천장 바로 아래까지, 없으면 Height만큼 —
    // 그리고 상자 둘레 RingOut m 밖 걷는 면(옆 경사로 등)보다 RiseClear m는 높게(옆에서 올라서지 못하게).
    private static void Raise(BoxCollider box)
    {
        float top = box.bounds.max.y, bottom = box.bounds.min.y;
        float newTop = top + Height, cap = float.MaxValue;
        Vector3 c = box.bounds.center;
        if (Physics.Raycast(new Vector3(c.x, top + 0.05f, c.z), Vector3.up, out RaycastHit ceiling, RaiseReach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            newTop = cap = ceiling.point.y - CeilingGap;
        Bounds bb = box.bounds;
        float ex = bb.extents.x + RingOut, ez = bb.extents.z + RingOut;
        for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                if (i == 0 && j == 0) continue;
                Vector3 o = new Vector3(c.x + i * ex, newTop + RaiseReach, c.z + j * ez);
                foreach (RaycastHit h in Physics.RaycastAll(o, Vector3.down, RaiseReach + newTop - bottom, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (h.normal.y >= 0.7f && h.collider.name != GroupName && h.point.y > top - RiseClear && h.point.y < newTop + RaiseReach)
                        newTop = Mathf.Max(newTop, Mathf.Min(h.point.y + RiseClear, top + RaiseReach));
            }
        newTop = Mathf.Min(newTop, cap);
        if (newTop <= top) return;
        Transform t = box.transform;
        t.position = new Vector3(t.position.x, (bottom + newTop) / 2f, t.position.z);
        box.size = new Vector3(box.size.x, (newTop - bottom) / t.lossyScale.y, box.size.z);
    }

    // 같은 띠의 칸을 x로 길게, 그다음 z로 같은 폭만큼 넓혀 직사각형 상자로 묶는다.
    private static int Merge(Transform parent, Dictionary<(int x, int z), (float floor, float top)> cells, float cell)
    {
        Transform group = parent.Find(GroupName);
        if (group == null)
        {
            group = new GameObject(GroupName).transform;
            group.SetParent(parent, false);
        }
        var left = new HashSet<(int, int)>(cells.Keys);
        int n = 0;
        foreach ((int x, int z) start in cells.Keys.OrderBy(c => c.z).ThenBy(c => c.x))
        {
            if (!left.Contains(start)) continue;
            int x1 = start.x;
            while (left.Contains((x1 + 1, start.z))) x1++;
            int z1 = start.z;
            while (Enumerable.Range(start.x, x1 - start.x + 1).All(x => left.Contains((x, z1 + 1)))) z1++;
            float floor = float.MaxValue, top = float.MaxValue;
            for (int x = start.x; x <= x1; x++)
                for (int z = start.z; z <= z1; z++)
                {
                    left.Remove((x, z));
                    floor = Mathf.Min(floor, cells[(x, z)].floor);
                    top = Mathf.Min(top, cells[(x, z)].top);
                }
            floor -= FloorSink;
            var box = new GameObject(GroupName).transform;
            box.SetParent(group, false);
            box.SetPositionAndRotation(new Vector3((start.x + x1) * cell / 2f, (floor + top) / 2f, (start.z + z1) * cell / 2f), Quaternion.identity);
            Vector3 lossy = box.lossyScale;
            var col = box.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3((x1 - start.x + 1) * cell / lossy.x, (top - floor) / lossy.y, (z1 - start.z + 1) * cell / lossy.z);
            n++;
        }
        return n;
    }
}
