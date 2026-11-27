using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 보이는 계단에 맞춘 보이지 않는 경사판(Request1127 6부 G5). 계단 구역을 위에서 격자로 쏘아 보이는 디딤판 높이와 지금 충돌 높이를 비교하고,
// 보이는 면보다 충돌이 낮은(발이 묻히는) 계단 칸에 평면(StairPlane)을 맞춰 두꺼운 경사판(BoxCollider)을 만든다. 예전 충돌체는 그대로 둔다
// (경사판이 그 위를 덮는다 — 술래가 계단을 뚫고 지나가지 않게 한 §93-3 채움 상자도 유지). 결과는 건물 자식("COL_FIT_<이름>")이라 배치가 바뀌어도 따라간다.
public static class StairCollisionFitter
{
    public const string Prefix = "COL_FIT_";
    private const int VisLayer = 31;           // 잠시 쓰는 층(보이는 메시를 맞히는 임시 충돌체)
    private const float Cell = 0.25f;
    private const float SinkTolerance = 0.12f; // 이보다 더 묻히는 칸만 계단으로 본다
    private const float Thickness = 1.5f;      // 두꺼운 판(얇으면 경사에 멈췄다 걸을 때 파고든다 — ClimbableStairs와 같은 이유)

    public sealed class Region
    {
        public string Name;
        public Rect XZ;          // 계단을 감싸는 수평 구역(세계)
        public float Low, High;  // 계단 아래 땅·위 바닥 높이(이 사이의 디딤판만)
        public float GroundLevel, FloorLevel; // 계단 발 앞 땅·계단 위 바닥(이 높이 근처에서 묻히는 칸은 평평한 판으로 채운다, 0 = 안 함)
        // 경사로(첫 디딤판 턱이 높은 계단): 땅 높이 FootGround에서 계단 발보다 LeadIn m 앞부터 위 바닥(FloorLevel)까지 곧게 오른다. 0 = 예전 맞춤 평면
        public float FootGround;
        public float LeadIn = 0.6f;
        public Vector2 FootA, FootB; // 계단 발 선(첫 디딤판이 시작하는 곳) 양 끝(세계 x,z) — 경사로 폭과 방향
        public float Run;            // 계단 발 선에서 위 바닥이 시작하는 선까지 수평 거리
    }

    // 하늘 빵집 밀농장 재료 건물 입구 계단(2026-11-27 실측: 땅 48.05 m, 첫 디딤판 49.08 m(턱 1 m), 위 바닥 50.74 m, 충돌이 최대 1.2 m 낮음)
    // 예전 값은 49.1 m를 땅으로 보아 첫 디딤판 높이에 평평한 판을 깔아 땅에서 1 m 턱이 생겼다(전체 EditMode 통행 시험이 잡음).
    // public static readonly Region[] WheatMill =
    // {
    //     new Region { Name = "WheatMill_Entry", XZ = Rect.MinMaxRect(162.5f, -92.5f, 172.5f, -84.5f), Low = 49.2f, High = 50.62f, GroundLevel = 49.1f, FloorLevel = 50.7f },
    // };
    public static readonly Region[] WheatMill =
    {
        new Region { Name = "WheatMill_Entry", XZ = Rect.MinMaxRect(162.5f, -92.5f, 172.5f, -84.5f), Low = 48.6f, High = 50.62f, GroundLevel = 0f, FloorLevel = 50.74f,
                     FootGround = 48.05f, LeadIn = 1.0f, FootA = new Vector2(166.3f, -83.4f), FootB = new Vector2(163.0f, -89.6f), Run = 3.15f },
    };

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/Request1127 Fit Stair Collision (Wheat Mill)")]
    public static void Menu() => Debug.Log(Apply(SceneManager.GetActiveScene(), "HOB_BLD_WheatMill", WheatMill));

    // building: 계단이 속한 건물 이름(경사판을 그 아래 Model에 둔다)
    public static string Apply(Scene scene, string building, Region[] regions)
    {
        Transform root = Find(scene, building);
        if (root == null) return $"[StairFit] {building} not found";
        Transform parent = root.Find("Model") ?? root;
        var temps = new List<GameObject>();
        var report = new List<string>();
        try
        {
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled || mf.sharedMesh == null || mf.name.Contains("LOD1")) continue;
                var go = new GameObject("VIS_TMP") { layer = VisLayer, hideFlags = HideFlags.HideAndDontSave };
                go.transform.SetPositionAndRotation(mf.transform.position, mf.transform.rotation);
                go.transform.localScale = mf.transform.lossyScale;
                go.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                temps.Add(go);
            }
            Physics.SyncTransforms();
            PhysicsScene ph = scene.GetPhysicsScene();
            foreach (Region r in regions)
            {
                foreach (string suffix in new[] { "", "_Ground", "_Floor" })
                {
                    Transform old = parent.Find(Prefix + r.Name + suffix);
                    if (old != null) Object.DestroyImmediate(old.gameObject); // 다시 실행해도 같은 결과
                }
                Physics.SyncTransforms();
                var ground = new List<Vector3>();
                var floor = new List<Vector3>();
                var pts = new List<Vector3>();
                var treads = new List<Vector3>(); // 묻히는지와 상관없이 보이는 디딤판 전체(경사로 범위)
                for (float x = r.XZ.xMin; x <= r.XZ.xMax; x += Cell)
                    for (float z = r.XZ.yMin; z <= r.XZ.yMax; z += Cell)
                    {
                        var o = new Vector3(x, r.High + 2.5f, z);
                        if (!ph.Raycast(o, Vector3.down, out RaycastHit hv, 6f, 1 << VisLayer)) continue;
                        if (hv.point.y > r.Low && hv.point.y < r.High) treads.Add(hv.point);
                        bool hasPhys = ph.Raycast(o, Vector3.down, out RaycastHit hp, 6f, ~(1 << VisLayer), QueryTriggerInteraction.Ignore);
                        if (hasPhys && hv.point.y - hp.point.y <= SinkTolerance) continue;
                        if (r.GroundLevel > 0f && Mathf.Abs(hv.point.y - r.GroundLevel) <= BandTolerance) { ground.Add(hv.point); continue; }
                        if (r.FloorLevel > 0f && Mathf.Abs(hv.point.y - r.FloorLevel) <= BandTolerance) { floor.Add(hv.point); continue; }
                        if (hv.point.y <= r.Low || hv.point.y >= r.High) continue;
                        pts.Add(hv.point);
                    }
                if (!StairPlane.TryFit(pts, out StairPlane plane)) { report.Add($"{r.Name}: no sinking stair cells ({pts.Count})"); continue; }
                // GameObject plate = BuildPlate(parent, r.Name, plane, pts);
                // report.Add($"{r.Name}: {pts.Count} cells, slope {plane.SlopeDegrees:F0}°, plate {plate.transform.position}");
                // 디딤판에서 자동으로 고른 범위는 벽·방 바닥까지 섞여 방향이 틀어졌다 → 계단 발 선을 실측 값으로 받는다
                GameObject plate = r.FootGround > 0f ? BuildRamp(parent, r) : BuildPlate(parent, r.Name, plane, pts);
                report.Add($"{r.Name}: {pts.Count} sinking / {treads.Count} tread cells, plate {plate.transform.position} rot {plate.transform.eulerAngles}");
                // if (ground.Count > 0) { BuildPatch(parent, r.Name + "_Ground", ground); report.Add($"ground patch {ground.Count}"); }
                // if (floor.Count > 0) { BuildPatch(parent, r.Name + "_Floor", floor); report.Add($"floor patch {floor.Count}"); }
                // 판 윗면 = 정한 높이(가장 높은 칸에 맞추면 문턱 칸 때문에 바닥보다 0.12 m 떠서 경사판 끝에 턱이 생겼다)
                if (ground.Count > 0) { BuildPatch(parent, r.Name + "_Ground", ground, r.GroundLevel); report.Add($"ground patch {ground.Count}"); }
                if (floor.Count > 0) { BuildPatch(parent, r.Name + "_Floor", floor, r.FloorLevel); report.Add($"floor patch {floor.Count}"); }
            }
        }
        finally
        {
            foreach (GameObject g in temps) Object.DestroyImmediate(g);
            Physics.SyncTransforms();
        }
        EditorSceneManager.MarkSceneDirty(scene);
        return "[StairFit] " + string.Join(" | ", report);
    }

    private const float BandTolerance = 0.12f;

    // 평평한 땅·바닥에서 묻히는 칸들만 덮는다 — 같은 z 줄에서 이어진 칸을 한 상자로(큰 사각형 하나로 덮으면 계단까지 덮어 떠 보였다)
    private static GameObject BuildPatch(Transform parent, string name, List<Vector3> cells, float level)
    {
        var group = new GameObject(Prefix + name);
        group.transform.SetParent(parent, true);
        group.transform.SetPositionAndRotation(cells[0], Quaternion.identity);
        float top = float.MinValue;
        // foreach (Vector3 c in cells) top = Mathf.Max(top, c.y);
        top = level;
        var rows = new SortedDictionary<int, List<int>>();
        foreach (Vector3 c in cells)
        {
            int zi = Mathf.RoundToInt(c.z / Cell), xi = Mathf.RoundToInt(c.x / Cell);
            if (!rows.TryGetValue(zi, out List<int> xs)) rows[zi] = xs = new List<int>();
            if (!xs.Contains(xi)) xs.Add(xi);
        }
        int n = 0;
        foreach (KeyValuePair<int, List<int>> row in rows)
        {
            row.Value.Sort();
            int start = row.Value[0], prev = start;
            for (int k = 1; k <= row.Value.Count; k++)
            {
                bool end = k == row.Value.Count || row.Value[k] != prev + 1;
                if (!end) { prev = row.Value[k]; continue; }
                float x0 = (start - 0.5f) * Cell, x1 = (prev + 0.5f) * Cell, z = row.Key * Cell;
                var piece = new GameObject("Row_" + n++);
                piece.transform.SetParent(group.transform, true);
                piece.transform.SetPositionAndRotation(new Vector3((x0 + x1) / 2f, top - 0.5f, z), Quaternion.identity);
                piece.transform.localScale = Vector3.one;
                piece.AddComponent<BoxCollider>().size = new Vector3(x1 - x0, 1f, Cell);
                if (k < row.Value.Count) { start = prev = row.Value[k]; }
            }
        }
        return group;
    }

    private static GameObject BuildPlate(Transform parent, string name, StairPlane plane, List<Vector3> pts)
    {
        Vector3 up = plane.Normal;
        Vector3 uphill = plane.Uphill;
        Vector3 side = Vector3.Cross(Vector3.up, uphill).normalized;
        Vector3 forward = Vector3.Cross(side, up).normalized; // 면을 따라 오르는 방향
        float minA = float.MaxValue, maxA = float.MinValue, minS = float.MaxValue, maxS = float.MinValue;
        Vector3 origin = pts[0];
        foreach (Vector3 p in pts)
        {
            Vector3 d = p - origin;
            float a = Vector3.Dot(d, uphill), s = Vector3.Dot(d, side);
            minA = Mathf.Min(minA, a); maxA = Mathf.Max(maxA, a); minS = Mathf.Min(minS, s); maxS = Mathf.Max(maxS, s);
        }
        float midA = (minA + maxA) / 2f, midS = (minS + maxS) / 2f;
        Vector3 flat = origin + uphill * midA + side * midS;
        Vector3 onPlane = new Vector3(flat.x, plane.HeightAt(flat.x, flat.z), flat.z);
        float run = (maxA - minA + 0.5f) / Mathf.Cos(plane.SlopeDegrees * Mathf.Deg2Rad);
        var go = new GameObject(Prefix + name);
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation(onPlane - up * (Thickness / 2f), Quaternion.LookRotation(forward, up));
        go.transform.localScale = Vector3.one;
        var box = go.AddComponent<BoxCollider>();
        Vector3 ls = go.transform.lossyScale;
        box.size = new Vector3((maxS - minS + 0.5f) / ls.x, Thickness / ls.y, run / ls.z);
        // GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.NavigationStatic); // 유니티 6에서 사용 중지 — 길 굽기는 물리 충돌체에서 모은다
        return go;
    }

    // 땅(FootGround)에서 위 바닥(FloorLevel)까지 곧은 경사판. 첫 디딤판 턱이 높아(1 m) 디딤판 끝을 잇는 평면은 계단 앞에서 떠 버리므로,
    // 계단 발 선보다 LeadIn m 앞에서 시작해 어긋남(앞쪽은 뜨고 디딤판에서는 묻힘)을 고르게 나눈다.
    private static GameObject BuildRamp(Transform parent, Region r)
    {
        Vector3 a = new Vector3(r.FootA.x, 0f, r.FootA.y), b = new Vector3(r.FootB.x, 0f, r.FootB.y);
        Vector3 side = (b - a).normalized;
        Vector3 uphill = Vector3.Cross(side, Vector3.up).normalized;
        Vector3 mid = (a + b) / 2f;
        if (Vector3.Dot(uphill, r.XZ.center.x * Vector3.right + r.XZ.center.y * Vector3.forward - mid) < 0f) uphill = -uphill; // 건물(구역 가운데) 쪽이 오르막
        Vector3 bottom = mid - uphill * r.LeadIn + Vector3.up * r.FootGround;
        Vector3 top = mid + uphill * r.Run + Vector3.up * r.FloorLevel;
        Vector3 forward = (top - bottom).normalized;
        Vector3 up = Vector3.Cross(forward, Vector3.Cross(Vector3.up, forward)).normalized;
        var go = new GameObject(Prefix + r.Name);
        go.transform.SetParent(parent, true);
        go.transform.SetPositionAndRotation((bottom + top) / 2f - up * (Thickness / 2f), Quaternion.LookRotation(forward, up));
        go.transform.localScale = Vector3.one;
        var box = go.AddComponent<BoxCollider>();
        Vector3 ls = go.transform.lossyScale;
        box.size = new Vector3(Vector3.Distance(a, b) / ls.x, Thickness / ls.y, Vector3.Distance(bottom, top) / ls.z);
        return go;
    }

    private static Transform Find(Scene scene, string name)
    {
        foreach (GameObject g in scene.GetRootGameObjects())
            foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                if (t.name == name && t.parent != null && t.parent.name.StartsWith("Building_")) return t;
        return null;
    }
}
