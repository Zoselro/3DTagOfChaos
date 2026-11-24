using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// 부서진 건물 자리 바닥 구멍 메우기(Request1009Plan.md §102 F2~F4). 빌더는 제 바닥이 있는 건물 아래 타일 칸을 비웠다(겹쳐 깜빡이지 않게) —
// 건물이 부서져 숨으면 타일 밑판(초콜릿 GroundUnder −0.3 m · 카니발 Floor · 사탕 숲 GrassDisc)이 구멍처럼 드러난다.
// 이 도구는 맵을 다시 만들지 않고, 부서지는 물체마다 "물체를 숨기면 타일이 아니라 밑판이 보이는 칸"을 찾아 그 맵 타일로 채운 꺼진 조각(FloorPatch)을 붙인다.
// - 추상화: IPatchTiles — 맵마다 타일 격자·타일 모양·만드는 법
// - 상속: PatchTilesBase(격자 칸 나열·메시 저장) → ChocolatePatchTiles / CarnivalPatchTiles / CandyMossPatchTiles
// - 다형성: Apply는 맵 종류를 모르고 IPatchTiles만 부른다
// - 캡슐화: 구멍 판정(숨긴 뒤 보이는 맨 윗면)은 HoleFinder 안
public interface IPatchTiles
{
    string ScenePath { get; }
    IEnumerable<Vector2> Cells(Bounds footprint);              // 발자국 안 타일 칸 가운데(x, z)
    bool IsTile(Transform t);                                 // 이미 깔린 맵 타일인가
    Renderer[] Build(Transform patch, List<Vector2> cells, int seed);   // 칸에 타일을 깔고 렌더러를 돌려준다(충돌 없음)
}

public abstract class PatchTilesBase : IPatchTiles
{
    public const string MeshFolder = "Assets/09. Environment/FloorPatches";
    public abstract string ScenePath { get; }
    protected abstract float Cell { get; }
    protected abstract Vector2 Origin { get; }                 // 칸 가운데 = Origin + Cell·(i, j)
    protected abstract string[] TilePrefixes { get; }

    public IEnumerable<Vector2> Cells(Bounds b)
    {
        int i0 = Mathf.CeilToInt((b.min.x - Origin.x) / Cell), i1 = Mathf.FloorToInt((b.max.x - Origin.x) / Cell);
        int j0 = Mathf.CeilToInt((b.min.z - Origin.y) / Cell), j1 = Mathf.FloorToInt((b.max.z - Origin.y) / Cell);
        for (int i = i0; i <= i1; i++)
            for (int j = j0; j <= j1; j++)
                yield return Origin + new Vector2(i, j) * Cell;
    }

    public bool IsTile(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            if (p.name == BrokenGroundFill.ObjectName) return false;
            MeshFilter mf = p.GetComponent<MeshFilter>();
            string mesh = mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "";
            if (TilePrefixes.Any(x => p.name.StartsWith(x) || mesh.StartsWith(x))) return true;
        }
        return false;
    }

    public abstract Renderer[] Build(Transform patch, List<Vector2> cells, int seed);

    protected static Mesh Save(Mesh mesh, string scene, string name)
    {
        string folder = $"{MeshFolder}/{scene}";
        if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/09. Environment", "FloorPatches");
        if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(MeshFolder, scene);
        string path = $"{folder}/{name}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    protected static Renderer Attach(Transform patch, Mesh mesh, Material[] mats)
    {
        var go = new GameObject("Tiles");
        go.transform.SetParent(patch, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterials = mats;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return mr;
    }
}

// 초콜릿 공장: 1 m 타일(CHO_FL_Basic, 90° 무작위), 칸 가운데 (i + 0.5, j + 0.5), 높이 0.06 m — 빌더 BuildTiles와 같다
public sealed class ChocolatePatchTiles : PatchTilesBase
{
    public override string ScenePath => "Assets/Scenes/Maps/ChocolateFactory.unity";
    protected override float Cell => 1f;
    protected override Vector2 Origin => new Vector2(0.5f, 0.5f);
    protected override string[] TilePrefixes => new[] { "Floor_CHO_FL_", "Tiles_CHO_FL_" };
    public const float TileY = 0.06f;

    public override Renderer[] Build(Transform patch, List<Vector2> cells, int seed)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ChocolateFactoryAssets.FloorFolder}/CHO_FL_Basic.fbx");
        MeshFilter mf = model != null ? model.GetComponentInChildren<MeshFilter>() : null;
        if (mf == null) return new Renderer[0];
        Mesh src = mf.sharedMesh;
        var rng = new System.Random(seed);
        var parts = new CombineInstance[src.subMeshCount];
        var temps = new List<Mesh>();
        for (int s = 0; s < parts.Length; s++)
        {
            var list = cells.Select(c => new CombineInstance
            {
                mesh = src, subMeshIndex = s,
                transform = patch.worldToLocalMatrix * Matrix4x4.TRS(new Vector3(c.x, TileY, c.y), Quaternion.Euler(0f, rng.Next(4) * 90f, 0f), Vector3.one),
            }).ToArray();
            var part = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            part.CombineMeshes(list, true, true);
            temps.Add(part);
            parts[s] = new CombineInstance { mesh = part, transform = Matrix4x4.identity };
        }
        var mesh = new Mesh { name = "FloorPatch_" + patch.parent.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.CombineMeshes(parts, false, false);
        mesh.RecalculateBounds();
        foreach (Mesh t in temps) Object.DestroyImmediate(t);
        Save(mesh, "ChocolateFactory", $"FloorPatch_{seed:X8}");
        return new[] { Attach(patch, mesh, mf.GetComponent<MeshRenderer>().sharedMaterials) };
    }
}

// 저주 카니발: 2 m 사각 타일(FL_Basic 재질, UV 90° 무작위), 칸 = 2 m 격자, 높이 0.06 m — 빌더 TileMesh와 같다
public sealed class CarnivalPatchTiles : PatchTilesBase
{
    public override string ScenePath => "Assets/Scenes/Maps/CursedCandyCarnival.unity";
    protected override float Cell => 2f;
    protected override Vector2 Origin => new Vector2(1f, 1f);
    protected override string[] TilePrefixes => new[] { "Floor_FL_", "Tiles_FL_" };
    public const float TileY = 0.06f;

    public override Renderer[] Build(Transform patch, List<Vector2> cells, int seed)
    {
        var rng = new System.Random(seed);
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
        Vector2[] corners = { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        foreach (Vector2 c in cells)
        {
            int rot = rng.Next(4), i0 = v.Count;
            for (int k = 0; k < 4; k++)
            {
                Vector2 p = c - Vector2.one + corners[k] * Cell;
                v.Add(patch.InverseTransformPoint(new Vector3(p.x, TileY, p.y)));
                uv.Add(corners[(k + rot) % 4]);
            }
            tri.AddRange(new[] { i0, i0 + 1, i0 + 2, i0, i0 + 2, i0 + 3 });
        }
        var mesh = new Mesh { name = "FloorPatch_" + patch.parent.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0);
        mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
        Save(mesh, "CursedCandyCarnival", $"FloorPatch_{seed:X8}");
        var mat = AssetDatabase.LoadAssetAtPath<Material>($"{CarnivalMapAssets.ModelRoot}/Floor/Materials/M_FL_Basic.mat");
        return new[] { Attach(patch, mesh, new[] { mat }) };
    }
}

// 사탕 숲: 풀밭 타일(CF_Tile_Moss × 1.4, 0/180° 무작위), 격자 12.32 × 11.06 m(−MapRadius − 4에서) — 빌더 BuildTiles와 같다
public sealed class CandyMossPatchTiles : PatchTilesBase
{
    public override string ScenePath => "Assets/Scenes/Maps/CandyForest.unity";
    private const float MossScale = 1.4f;
    protected override float Cell => 8.8f * MossScale;          // x 간격(아래 Cells에서 z는 따로)
    protected override Vector2 Origin => new Vector2(-(CandyForestLayout.MapRadius + 4f), -(CandyForestLayout.MapRadius + 4f));
    protected override string[] TilePrefixes => new[] { "CF_Tile_Moss", "CF_Tile_Path" };

    public new IEnumerable<Vector2> Cells(Bounds b)
    {
        float sx = 8.8f * MossScale, sz = 7.9f * MossScale;
        for (float x = Origin.x; x <= -Origin.x; x += sx)
            for (float z = Origin.y; z <= -Origin.y; z += sz)
                if (x >= b.min.x && x <= b.max.x && z >= b.min.z && z <= b.max.z) yield return new Vector2(x, z);
    }

    public override Renderer[] Build(Transform patch, List<Vector2> cells, int seed)
    {
        GameObject prefab = CandyForestAssets.LoadPrefab("CF_Tile_Moss");
        if (prefab == null) return new Renderer[0];
        var rng = new System.Random(seed);
        var rs = new List<Renderer>();
        foreach (Vector2 c in cells)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, patch);
            go.transform.SetPositionAndRotation(new Vector3(c.x, 0f, c.y), Quaternion.Euler(0f, rng.Next(2) * 180f, 0f));
            go.transform.localScale = Vector3.one * MossScale;
            foreach (Collider col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            rs.AddRange(go.GetComponentsInChildren<Renderer>(true));
        }
        return rs.ToArray();
    }
}

public static class BrokenFloorPatches
{
    public static readonly IPatchTiles[] Maps = { new ChocolatePatchTiles(), new CarnivalPatchTiles(), new CandyMossPatchTiles() };
    public const int ProbeLayer = 31;   // 임시 "보이는 면" 충돌체(이 층만 쏜다)

    [MenuItem("Tools/TagOfChaos/Maps/Build Broken Floor Patches (§102)")]
    public static void Menu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Debug.Log(ApplyAll());
    }

    public static string ApplyAll()
    {
        var report = new List<string>();
        foreach (IPatchTiles map in Maps)
        {
            var scene = EditorSceneManager.OpenScene(map.ScenePath, OpenSceneMode.Single);
            report.Add(Apply(scene, map));
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "[BrokenFloorPatches] " + string.Join(" | ", report);
    }

    // 열린 맵 하나: 부서지는 물체(소품 빼고)마다 구멍 칸 → FloorPatch
    public static string Apply(UnityEngine.SceneManagement.Scene scene, IPatchTiles map)
    {
        Transform root = DestructibleCatalog.FindMap(scene);
        var catalog = DestructibleCatalog.Build(root, DestructionRulesSO.Current);
        foreach (DestructibleUnit u in catalog.Units)
        {
            Transform old = u.Root.Find(BrokenGroundFill.ObjectName);
            if (old != null) Object.DestroyImmediate(old.gameObject);
        }
        catalog = DestructibleCatalog.Build(root, DestructionRulesSO.Current);
        var finder = new HoleFinder(scene, catalog);
        int units = 0, cells = 0;
        try
        {
            foreach (DestructibleUnit u in catalog.Units)
            {
                if (u.Grade == DestructibleGrade.Prop) continue;
                List<Vector2> holes = finder.Holes(u, map);
                if (holes.Count == 0) continue;
                var patch = new GameObject(BrokenGroundFill.ObjectName).transform;
                patch.SetParent(u.Root, false);
                patch.SetPositionAndRotation(u.Root.position, u.Root.rotation);
                int seed = Hash(Path(u.Root));
                Renderer[] rs = map.Build(patch, holes, seed);
                patch.gameObject.AddComponent<TileFloorPatch>().EditorInit(rs);
                units++; cells += holes.Count;
            }
        }
        finally { finder.Dispose(); }
        EditorSceneManager.MarkSceneDirty(scene);
        return $"{scene.name}: {units} objects, {cells} cells";
    }

    public static string Path(Transform t) => t.parent == null ? t.name : Path(t.parent) + "/" + t.name + "#" + t.GetSiblingIndex();
    private static int Hash(string s) { unchecked { int h = 23; foreach (char c in s) h = h * 31 + c; return h; } }
}

// 구멍 판정(§102.1 검사와 같은 규칙): 보이는 메시마다 임시 충돌체(ProbeLayer) → 물체를 숨긴 셈 치고 칸 가운데를 위에서 쏴
// 땅 높이(둘레 3 m 고리의 가운데 값) + 1.5 m 아래에서 맨 윗면을 본다. 타일이거나, 다른 물체·이 물체의 남기는 부분이면 그대로,
// 그 아래 어디에도 맵 타일이 없고, 아무것도 없거나 맵 밑판(어느 물체에도 속하지 않은 낮은 면)이면 구멍.
public sealed class HoleFinder : System.IDisposable
{
    private readonly List<GameObject> temps = new List<GameObject>();
    private readonly Dictionary<Collider, Renderer> owner = new Dictionary<Collider, Renderer>();
    private readonly Dictionary<Renderer, DestructibleUnit> unitOf = new Dictionary<Renderer, DestructibleUnit>();
    private readonly Dictionary<Transform, DestructibleUnit> rootOf = new Dictionary<Transform, DestructibleUnit>();
    private const int Mask = 1 << BrokenFloorPatches.ProbeLayer;

    public HoleFinder(UnityEngine.SceneManagement.Scene scene, DestructibleCatalog catalog)
    {
        foreach (DestructibleUnit u in catalog.Units)
        {
            rootOf[u.Root] = u;
            foreach (Renderer r in u.Renderers) if (r != null) unitOf[r] = u;
        }
        foreach (GameObject g in scene.GetRootGameObjects())
            foreach (MeshRenderer mr in g.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!mr.enabled) continue;
                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var go = new GameObject("TMP_PROBE") { layer = BrokenFloorPatches.ProbeLayer, hideFlags = HideFlags.DontSave };
                go.transform.SetParent(mr.transform, false);
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                owner[mc] = mr;
                temps.Add(go);
            }
        Physics.SyncTransforms();
    }

    public void Dispose() { foreach (GameObject g in temps) if (g != null) Object.DestroyImmediate(g); temps.Clear(); }

    public List<Vector2> Holes(DestructibleUnit u, IPatchTiles map)
    {
        var hide = new HashSet<Renderer>(u.Renderers);
        Bounds b = u.Bounds;
        var ring = new List<float>();
        for (int k = 0; k < 24; k++)
        {
            float a = k * 15f * Mathf.Deg2Rad;
            if (Top(new Vector3(b.center.x + Mathf.Sin(a) * (b.extents.x + 3f), 0f, b.center.z + Mathf.Cos(a) * (b.extents.z + 3f)), b.min.y + 4f, hide, out float y, out _)) ring.Add(y);
        }
        var holes = new List<Vector2>();
        if (ring.Count == 0) return holes;
        ring.Sort();
        float ground = ring[ring.Count / 2];
        IEnumerable<Vector2> cells = map is CandyMossPatchTiles moss ? moss.Cells(b) : map.Cells(b);
        foreach (Vector2 c in cells)
        {
            var at = new Vector3(c.x, 0f, c.y);
            if (!Covers(at, b.max.y + 1f, hide)) continue;   // 이 물체가 덮는 칸만
            if (!Top(at, ground + 1.5f, hide, out float y, out Renderer top)) { holes.Add(c); continue; }
            if (AnyTile(at, ground + 1.5f, hide, map)) continue;   // 소품(잎·뚜껑 등) 아래에 이미 타일이 있으면 겹쳐 깔지 않는다
            if (unitOf.ContainsKey(top) || IsUnder(top.transform, u.Root) || OtherUnitPart(top.transform)) continue;   // 다른 물체 바닥·남기는 부분(제단 등)
            if (y < ground + 0.3f) holes.Add(c);   // 맵 밑판(낮은 면)
        }
        return holes;
    }

    private bool AnyTile(Vector3 at, float from, HashSet<Renderer> hide, IPatchTiles map)
    {
        foreach (RaycastHit h in Physics.RaycastAll(new Vector3(at.x, from, at.z), Vector3.down, 200f, Mask, QueryTriggerInteraction.Collide))
            if (owner.TryGetValue(h.collider, out Renderer r) && !hide.Contains(r) && map.IsTile(r.transform)) return true;
        return false;
    }

    private bool OtherUnitPart(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent) if (rootOf.ContainsKey(p)) return true;
        return false;
    }

    private static bool IsUnder(Transform t, Transform root) => t == root || t.IsChildOf(root);

    private bool Covers(Vector3 at, float from, HashSet<Renderer> hide)
    {
        foreach (RaycastHit h in Physics.RaycastAll(new Vector3(at.x, from, at.z), Vector3.down, from + 60f, Mask, QueryTriggerInteraction.Collide))
            if (owner.TryGetValue(h.collider, out Renderer r) && hide.Contains(r)) return true;
        return false;
    }

    private bool Top(Vector3 at, float from, HashSet<Renderer> hide, out float y, out Renderer top)
    {
        y = float.MinValue; top = null;
        foreach (RaycastHit h in Physics.RaycastAll(new Vector3(at.x, from, at.z), Vector3.down, 200f, Mask, QueryTriggerInteraction.Collide))
        {
            if (!owner.TryGetValue(h.collider, out Renderer r) || hide.Contains(r)) continue;
            if (h.point.y > y) { y = h.point.y; top = r; }
        }
        return top != null;
    }
}
