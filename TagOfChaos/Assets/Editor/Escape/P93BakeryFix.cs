using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Request1009Plan.md §93-3 재료 건물 4채(잼·아몬드·초콜릿 공장, 밀 방앗간) 고치기.
// 1) 계단 옆 틈: 충돌체(COL_*_Shell, 줄인 껍데기 메시)에 계단 옆 볼(벽)의 안쪽 면이 빠져 땅 높이에 폭 0.5~1 m 틈이 건물 뒤까지 뚫려 있었다.
//    술래 몸 충돌체(반지름 0.31 m)가 그 틈으로 지나가 건물을 뚫었다. → 방 바닥 아래(받침)를 채우는 상자 + 바깥에서 받침까지 이어진 틈을 막는 상자.
// 2) 잼 공장 문 가운데 떠 있는 문고리 조각 2개(원래 문을 오려낸 뒤 남은 것)를 모습 메시에서 지운다.
// 3) 방 바닥 아래로 비치는 껍데기 면: 덧붙인 방(_Interior) 바닥 바로 아래·위(−5~+25 cm)에 있는 껍데기의 윗면이 군데군데 비쳐 깜빡였다(z-fighting) → 지운다.
// 원본 FBX는 건드리지 않는다(메시를 복사해 고친 것을 프리팹에 넣는다).
public static class P93BakeryFix
{
    public const string MeshFolder = "Assets/09. Environment/HeavenOfBakery/Bakery/P93";
    public const string FillName = "P93_SolidFill";
    public static readonly string[] Buildings = { "JamFactory", "AlmondFactory", "ChocoFactory", "WheatMill" };
    public const float FloorBelow = 0.06f, FloorAbove = 0.25f;   // 방 바닥 높이 기준 지울 껍데기 윗면 범위(m)
    public const float ScanStep = 0.25f, ScanRise = 0.35f;       // 틈 찾기 격자(m)

    public static string PrefabPath(string n) => $"Assets/04. Prefabs/Environment/HeavenOfBakery/Bakery/HOB_BLD_{n}.prefab";

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/§93 Fix Material Buildings")]
    public static void Menu()
    {
        if (EditorApplication.isPlaying) { Debug.LogWarning("[P93BakeryFix] Stop Play Mode first."); return; }
        Debug.Log(Apply(true));
    }

    public static string Apply(bool saveScene)
    {
        var sb = new StringBuilder("[P93BakeryFix]");
        if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/09. Environment/HeavenOfBakery/Bakery", "P93");
        foreach (string n in Buildings) sb.Append(" | ").Append(FixMeshes(n));
        AssetDatabase.SaveAssets();
        Physics.SyncTransforms();
        foreach (string n in Buildings) sb.Append(" | ").Append(FillGaps(n));
        AssetDatabase.SaveAssets();
        var scene = EditorSceneManager.GetActiveScene();
        Physics.SyncTransforms();
        if (scene.name == "HeavenOfBakery")
        {
            sb.Append(" | ").Append(DecoyNavMeshBaker.BakeScene(scene)).Append(" | ").Append(GiantNavMeshBaker.BakeScene(scene, null));
            EditorSceneManager.MarkSceneDirty(scene);
            if (saveScene) EditorSceneManager.SaveScene(scene);
        }
        return sb.ToString();
    }

    // ---------------- 방 바닥(_Interior) ----------------

    public struct FloorTri { public Vector2 A, B, C; public float Y; }

    // 프리팹 뿌리 좌표의 방 바닥 삼각형(위를 보는 면, 넓은 층만).
    public static List<FloorTri> InteriorFloors(Transform root, out float mainFloor, out Rect mainRect)
    {
        var tris = new List<FloorTri>();
        var area = new Dictionary<int, float>();
        Matrix4x4 w2l = root.worldToLocalMatrix;
        Transform inter = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.EndsWith("_Interior"));
        mainFloor = 0f;
        mainRect = default;
        if (inter == null) return tris;
        foreach (MeshFilter mf in inter.GetComponentsInChildren<MeshFilter>(true))
        {
            Mesh m = mf.sharedMesh;
            if (m == null) continue;
            Vector3[] v = m.vertices;
            int[] t = m.triangles;
            Matrix4x4 M = w2l * mf.transform.localToWorldMatrix;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i + 1]]), c = M.MultiplyPoint3x4(v[t[i + 2]]);
                Vector3 n = Vector3.Cross(b - a, c - a);
                float ar = n.magnitude * 0.5f;
                if (ar < 1e-5f || n.y / (ar * 2f) < 0.95f) continue;
                float y = (a.y + b.y + c.y) / 3f;
                tris.Add(new FloorTri { A = new Vector2(a.x, a.z), B = new Vector2(b.x, b.z), C = new Vector2(c.x, c.z), Y = y });
                int key = Mathf.RoundToInt(y * 100f);
                area.TryGetValue(key, out float cur);
                area[key] = cur + ar;
            }
        }
        // 넓은 층(20 m² 넘게)만 — 소품 윗면은 뺀다
        var big = new HashSet<int>(area.Where(kv => kv.Value > 20f).Select(kv => kv.Key));
        tris.RemoveAll(f => !big.Contains(Mathf.RoundToInt(f.Y * 100f)));
        if (big.Count == 0) return tris;
        int mainKey = big.Min();
        mainFloor = mainKey / 100f;
        bool set = false;
        foreach (FloorTri f in tris)
        {
            if (Mathf.RoundToInt(f.Y * 100f) != mainKey) continue;
            foreach (Vector2 p in new[] { f.A, f.B, f.C })
            {
                if (!set) { mainRect = new Rect(p, Vector2.zero); set = true; }
                else mainRect = Rect.MinMaxRect(Mathf.Min(mainRect.xMin, p.x), Mathf.Min(mainRect.yMin, p.y), Mathf.Max(mainRect.xMax, p.x), Mathf.Max(mainRect.yMax, p.y));
            }
        }
        return tris;
    }

    public static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
        float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
        float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(neg && pos);
    }

    // ---------------- 1단계: 모습 메시(문고리·바닥 아래 비침) ----------------

    private static string FixMeshes(string n)
    {
        string path = PrefabPath(n);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            List<FloorTri> floors = InteriorFloors(root.transform, out float mainFloor, out Rect rect);
            Transform model = root.transform.Find("Model");
            MeshFilter shell = model != null ? model.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(m => m.name == "HOB_BLD_" + n) : null;
            if (shell == null || shell.sharedMesh == null) return n + ": no shell mesh";
            Mesh src = SourceMesh(shell.sharedMesh);
            Matrix4x4 M = root.transform.worldToLocalMatrix * shell.transform.localToWorldMatrix;
            Vector3[] v = src.vertices;
            var drop = new HashSet<int>(); // 지울 삼각형 번호(전체 순서)
            int under = 0, handles = 0;
            // (a) 방 바닥 아래·위로 비치는 껍데기 윗면
            int baseIndex = 0;
            var subTris = new List<int[]>();
            for (int s = 0; s < src.subMeshCount; s++) subTris.Add(src.GetTriangles(s));
            for (int s = 0; s < subTris.Count; s++)
            {
                int[] t = subTris[s];
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i + 1]]), c = M.MultiplyPoint3x4(v[t[i + 2]]);
                    Vector3 nn = Vector3.Cross(b - a, c - a);
                    float ar = nn.magnitude;
                    if (ar < 1e-7f || nn.y / ar < 0.9f) continue;
                    Vector3 ce = (a + b + c) / 3f;
                    var p = new Vector2(ce.x, ce.z);
                    foreach (FloorTri f in floors)
                    {
                        float dy = ce.y - f.Y;
                        if (dy < -FloorBelow || dy > FloorAbove || !InTri(p, f.A, f.B, f.C)) continue;
                        drop.Add(baseIndex + i / 3);
                        under++;
                        break;
                    }
                }
                baseIndex += t.Length / 3;
            }
            // (b) 문 가운데 떠 있는 문고리 조각(따로 떨어진 작은 덩어리) — 잼 공장(사용자 요청), 아몬드·밀에도 같은 조각이 있었다
            // if (n == "JamFactory")
                foreach (int tri in DoorHandleTris(src, subTris, M, mainFloor, rect)) if (drop.Add(tri)) handles++;
            if (drop.Count == 0) return n + ": nothing to clear";
            Mesh mesh = Object.Instantiate(src);
            mesh.name = src.name + "_P93";
            baseIndex = 0;
            for (int s = 0; s < subTris.Count; s++)
            {
                int[] t = subTris[s];
                var keep = new List<int>(t.Length);
                for (int i = 0; i < t.Length; i += 3)
                {
                    if (drop.Contains(baseIndex + i / 3)) continue;
                    keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]);
                }
                mesh.SetTriangles(keep, s, false);
                baseIndex += t.Length / 3;
            }
            mesh.RecalculateBounds();
            string meshPath = $"{MeshFolder}/{mesh.name}.asset";
            AssetDatabase.DeleteAsset(meshPath);
            AssetDatabase.CreateAsset(mesh, meshPath);
            shell.sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return $"{n}: floor {mainFloor:F2}, cleared {under} under-floor + {handles} handle tris";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // 고친 메시를 다시 고칠 때는 원본(FBX 안 메시)에서 시작한다.
    private static Mesh SourceMesh(Mesh m)
    {
        if (!m.name.EndsWith("_P93")) return m;
        string want = m.name.Substring(0, m.name.Length - 4);
        foreach (string guid in AssetDatabase.FindAssets(want + " t:Model"))
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                if (o is Mesh fm && fm.name == want) return fm;
        return m;
    }

    // 문 자리(방 앞 가장자리 둘레, 방 바닥 위 0.5~5 m)에 따로 떠 있는 작은 덩어리(1.5 m 미만)의 삼각형.
    public static List<int> DoorHandleTris(Mesh m, List<int[]> subTris, Matrix4x4 M, float floor, Rect room)
    {
        Vector3[] v = m.vertices;
        var weld = new Dictionary<Vector3Int, int>();
        var rootOf = new int[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            var k = new Vector3Int(Mathf.RoundToInt(v[i].x * 1e4f), Mathf.RoundToInt(v[i].y * 1e4f), Mathf.RoundToInt(v[i].z * 1e4f));
            if (!weld.TryGetValue(k, out int w)) weld[k] = w = i;
            rootOf[i] = w;
        }
        var parent = Enumerable.Range(0, v.Length).ToArray();
        int Find(int a) { while (parent[a] != a) { parent[a] = parent[parent[a]]; a = parent[a]; } return a; }
        foreach (int[] t in subTris)
            for (int i = 0; i < t.Length; i += 3)
            {
                int a = Find(rootOf[t[i]]), b = Find(rootOf[t[i + 1]]);
                if (a != b) parent[a] = b;
                int c = Find(rootOf[t[i + 2]]); b = Find(b);
                if (c != b) parent[c] = b;
            }
        var bounds = new Dictionary<int, Bounds>();
        for (int i = 0; i < v.Length; i++)
        {
            int c = Find(rootOf[i]);
            Vector3 w = M.MultiplyPoint3x4(v[i]);
            if (bounds.TryGetValue(c, out Bounds b)) { b.Encapsulate(w); bounds[c] = b; }
            else bounds[c] = new Bounds(w, Vector3.zero);
        }
        var bad = new HashSet<int>(bounds.Where(kv =>
        {
            Bounds b = kv.Value;
            return b.size.magnitude < 1.5f && b.center.y > floor + 0.5f && b.center.y < floor + 5f
                   && b.center.x > room.xMin && b.center.x < room.xMax && Mathf.Abs(b.center.z - room.yMax) < 3f;
        }).Select(kv => kv.Key));
        var result = new List<int>();
        int baseIndex = 0;
        foreach (int[] t in subTris)
        {
            for (int i = 0; i < t.Length; i += 3) if (bad.Contains(Find(rootOf[t[i]]))) result.Add(baseIndex + i / 3);
            baseIndex += t.Length / 3;
        }
        return result;
    }

    // ---------------- 2단계: 받침 채우기 상자 ----------------

    public struct Fill { public Vector3 Center, Size; public string Why; }

    private static string FillGaps(string n)
    {
        Transform inst = SceneInstance(n);
        if (inst == null) return n + ": no instance in scene";
        // 예전 상자는 빼고 잰다
        Transform oldFill = inst.Find("Model/" + FillName);
        if (oldFill != null) oldFill.gameObject.SetActive(false);
        Physics.SyncTransforms();
        List<Fill> fills = ComputeFills(inst, out string info);
        if (oldFill != null) oldFill.gameObject.SetActive(true);

        string path = PrefabPath(n);
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            Transform model = root.transform.Find("Model");
            Transform old = model.Find(FillName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var go = new GameObject(FillName);
            go.transform.SetParent(model, false);
            go.layer = model.gameObject.layer;
            foreach (Fill f in fills)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = f.Center;
                box.size = f.Size;
            }
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        Physics.SyncTransforms();
        return $"{n}: {fills.Count} fill boxes ({info}), leaks after: {CountLeaks(SceneInstance(n))}";
    }

    public static Transform SceneInstance(string n)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            if (t.name != "HOB_BLD_" + n) continue;
            GameObject src = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
            if (src != null && AssetDatabase.GetAssetPath(src) == PrefabPath(n) && PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject) == t.gameObject) return t;
        }
        return null;
    }

    // 뿌리(Model 기준이 아닌 건물 뿌리) 좌표의 상자들. Model의 자식으로 넣으므로 Model 좌표로 바꿔 돌려준다(보통 같다).
    public static List<Fill> ComputeFills(Transform inst, out string info)
    {
        var fills = new List<Fill>();
        InteriorFloors(inst, out float floor, out Rect room);
        Transform model = inst.Find("Model");
        Matrix4x4 rootToModel = model.worldToLocalMatrix * inst.localToWorldMatrix;
        info = $"floor {floor:F2}";
        if (floor <= 0.5f) return fills;
        // (a) 방 바닥 아래 받침
        Rect inner = Rect.MinMaxRect(room.xMin + 0.05f, room.yMin + 0.05f, room.xMax - 0.05f, room.yMax - 0.05f);
        AddBox(fills, rootToModel, new Vector3(inner.xMin, -0.5f, inner.yMin), new Vector3(inner.xMax, floor - 0.08f, inner.yMax), "under room");
        // (b) 바깥에서 받침(방 아래)까지 이어진 틈: 네 방향에서 수평으로 쏘아, 방 아래까지 들어가는 광선 묶음마다 상자 하나
        Bounds shell = ShellBounds(inst);
        int leaks = 0;
        for (int side = 0; side < 4; side++)
        {
            List<Leak> found = ScanSide(inst, shell, room, floor, side);
            leaks += found.Count;
            foreach (List<Leak> run in Group(found))
            {
                // 벽 밑 낮은 띠(한 높이만)는 몸이 못 지나간다 — 0.6 m 넘게 위아래로 뚫린 틈만 막는다
                if (run.Max(l => l.Y) - run.Min(l => l.Y) < 0.6f) continue;
                // float u0 = run.Min(l => l.U) - ScanStep * 0.6f, u1 = run.Max(l => l.U) + ScanStep * 0.6f;
                // float top = Mathf.Min(run.Max(l => l.Y) + ScanRise, floor - 0.08f);
                // float entry = run.Min(l => l.Entry);       // 바깥 면(이웃 광선이 처음 맞은 깊이) 중 가장 바깥
                // float inside = RoomEdge(room, side, shell) + 0.1f; // 받침 상자와 겹치게
                // Vector3 a = SidePoint(side, shell, u0, -0.5f, entry), b = SidePoint(side, shell, u1, top, inside);
                // AddBox(fills, rootToModel, Vector3.Min(a, b), Vector3.Max(a, b), $"gap side{side}");
                // 높이 층(ScanRise)마다 상자 하나 — 층마다 틈의 폭·바깥 면 깊이가 달라서(계단 옆 볼은 앞이 낮다), 한 상자로 막으면
                // 낮은 볼 위로 보이지 않는 벽이 솟는다. 맨 아래 층은 땅 밑(−0.5 m)부터.
                float inside = RoomEdge(room, side, shell) + 0.1f; // 받침 상자와 겹치게
                float lowest = run.Min(l => l.Y);
                foreach (IGrouping<int, Leak> layer in run.GroupBy(l => Mathf.RoundToInt(l.Y * 100f)).OrderBy(g => g.Key))
                {
                    float y = layer.Key / 100f;
                    float u0 = layer.Min(l => l.U) - ScanStep * 0.6f, u1 = layer.Max(l => l.U) + ScanStep * 0.6f;
                    float y0 = Mathf.Approximately(y, lowest) ? -0.5f : y - ScanRise * 0.5f;
                    float y1 = Mathf.Min(y + ScanRise * 0.5f + 0.05f, floor - 0.08f);
                    float entry = layer.Min(l => l.Entry);
                    Vector3 a = SidePoint(side, shell, u0, y0, entry), b = SidePoint(side, shell, u1, y1, inside);
                    AddBox(fills, rootToModel, Vector3.Min(a, b), Vector3.Max(a, b), $"gap side{side} y{y:F2}");
                }
            }
        }
        info += $", leaking rays {leaks}";
        return fills;
    }

    public struct Leak { public float U, Y, Entry; }

    // 방향 side(0:+z 앞에서 −z로, 1:−z에서 +z로, 2:+x에서 −x로, 3:−x에서 +x로)로 쏜 광선 중 방 아래(방 사각형 0.2 m 안쪽)까지 들어간 것.
    // Entry = 그 광선 옆(±0.75 m) 막힌 광선들이 맞은 깊이(바깥 면) 중 가장 얕은 것.
    public static List<Leak> ScanSide(Transform inst, Bounds shell, Rect room, float floor, int side)
    {
        var leaks = new List<Leak>();
        bool alongX = side < 2;            // 앞·뒤에서 쏘면 옆 방향 = x
        float uMin = alongX ? shell.min.x : shell.min.z, uMax = alongX ? shell.max.x : shell.max.z;
        float depth = (alongX ? shell.size.z : shell.size.x) + 6f;
        for (float y = 0.2f; y < floor - 0.3f; y += ScanRise)
        {
            var hits = new List<(float u, float d, bool leak)>();
            for (float u = uMin; u <= uMax; u += ScanStep)
            {
                Vector3 o = SidePoint(side, shell, u, y, 0f) , dir = SideDir(side);
                Vector3 wo = inst.TransformPoint(o), wd = inst.TransformDirection(dir);
                bool hit = Physics.Raycast(wo, wd, out RaycastHit h, depth, ~0, QueryTriggerInteraction.Ignore);
                float d = hit ? h.distance / inst.lossyScale.x : depth;
                // 방 아래(옆 방향으로 방 폭 안, 깊이로 방 가장자리 0.2 m 넘게)까지 들어가면 틈
                bool acrossRoom = alongX ? (u > room.xMin + 0.2f && u < room.xMax - 0.2f) : (u > room.yMin + 0.2f && u < room.yMax - 0.2f);
                bool leak = acrossRoom && d > RoomEdge(room, side, shell) + 0.2f;
                hits.Add((u, d, leak));
            }
            for (int i = 0; i < hits.Count; i++)
            {
                if (!hits[i].leak) continue;
                float entry = float.MaxValue;
                for (int j = Mathf.Max(0, i - 3); j <= Mathf.Min(hits.Count - 1, i + 3); j++)
                    if (!hits[j].leak) entry = Mathf.Min(entry, hits[j].d);
                if (entry == float.MaxValue) entry = 2f;   // 옆이 모두 뚫림 — 껍데기 바깥 경계부터
                leaks.Add(new Leak { U = hits[i].u, Y = y, Entry = entry });
            }
        }
        return leaks;
    }

    // 옆 방향으로 붙어 있는 광선끼리(0.6 m 안) 한 묶음.
    public static List<List<Leak>> Group(List<Leak> leaks)
    {
        var groups = new List<List<Leak>>();
        foreach (Leak l in leaks.OrderBy(x => x.U))
        {
            List<Leak> g = groups.FirstOrDefault(x => x.Any(o => Mathf.Abs(o.U - l.U) <= 0.6f));
            if (g == null) groups.Add(new List<Leak> { l });
            else g.Add(l);
        }
        return groups;
    }

    private static Vector3 SideDir(int side) => side == 0 ? Vector3.back : side == 1 ? Vector3.forward : side == 2 ? Vector3.left : Vector3.right;

    // 껍데기 경계 2 m 바깥에서 출발해 안쪽으로 d만큼 들어간 점.
    private static Vector3 SidePoint(int side, Bounds s, float u, float y, float d)
    {
        switch (side)
        {
            case 0: return new Vector3(u, y, s.max.z + 2f - d);
            case 1: return new Vector3(u, y, s.min.z - 2f + d);
            case 2: return new Vector3(s.max.x + 2f - d, y, u);
            default: return new Vector3(s.min.x - 2f + d, y, u);
        }
    }

    // 그 방향에서 본 방 가장자리까지의 깊이(SidePoint의 d).
    private static float RoomEdge(Rect room, int side, Bounds s) => side switch
    {
        0 => s.max.z + 2f - room.yMax,
        1 => room.yMin - (s.min.z - 2f),
        2 => s.max.x + 2f - room.xMax,
        _ => room.xMin - (s.min.x - 2f),
    };

    private static Bounds ShellBounds(Transform inst)
    {
        Matrix4x4 w2l = inst.worldToLocalMatrix;
        Bounds b = default;
        bool set = false;
        foreach (MeshCollider mc in inst.GetComponentsInChildren<MeshCollider>(true))
        {
            if (mc.sharedMesh == null) continue;
            foreach (Vector3 v in mc.sharedMesh.vertices)
            {
                Vector3 p = w2l.MultiplyPoint3x4(mc.transform.TransformPoint(v));
                if (!set) { b = new Bounds(p, Vector3.zero); set = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    private static void AddBox(List<Fill> fills, Matrix4x4 rootToModel, Vector3 min, Vector3 max, string why)
    {
        Vector3 c = rootToModel.MultiplyPoint3x4((min + max) * 0.5f);
        Vector3 size = max - min;
        if (size.x < 0.05f || size.y < 0.05f || size.z < 0.05f) return;
        fills.Add(new Fill { Center = c, Size = size, Why = why });
    }

    // 지금 충돌체로 다시 재서 방 아래까지 들어가는 광선 수(0이어야 한다).
    public static int CountLeaks(Transform inst)
    {
        if (inst == null) return -1;
        InteriorFloors(inst, out float floor, out Rect room);
        Bounds shell = ShellBounds(inst);
        int n = 0;
        for (int side = 0; side < 4; side++) n += ScanSide(inst, shell, room, floor, side).Count;
        return n;
    }
}
