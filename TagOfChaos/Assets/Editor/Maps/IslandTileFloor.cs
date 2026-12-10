using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// 천상의 빵집 섬 바닥 타일(Request1009Plan.md §103.5). 사용자 지정: 아몬드 = HOB_Tile_AlmondPlain, 밀 = HOB_Tile_FlourPlain,
// 버터 = HOB_Tile_ButterPlain 으로 섬 전체(초콜릿 섬 제외). 예전 BuildTileFloor는 3 m 타일을 ±30 m(섬 r 68 중 가운데)만 깔았고 밀 섬은 6장뿐.
// - 추상화·다형성: ITilePattern(칸마다 어떤 타일) — 지금은 PlainPattern 하나, 무늬가 필요하면 새 구현만 더한다
// - 캡슐화: 칸 고르기(섬 r ≤ TopRadius, 재료 건물 밑 비움)·높이·32 m 조각 메시 묶기는 이 클래스 안
// 타일은 겉모습만(충돌체 없음) — 걷는 면·NavMesh는 그대로. 섬(SubMap_*) 로컬 좌표라 섬 순서를 섞어도 따라간다.
public interface ITilePattern
{
    string TileFor(int i, int j);
}

public sealed class PlainPattern : ITilePattern
{
    private readonly string prefab;
    public PlainPattern(string theme) => prefab = $"HOB_Tile_{theme}Plain";
    public string TileFor(int i, int j) => prefab;
}

public static class IslandTileFloor
{
    public const float Tile = 3f, TopRadius = 66f, Lift = 0.03f, Chunk = 32f;
    public const string GroupName = "GroundTiles";
    public const string PrefabFolder = "Assets/04. Prefabs/Environment/HeavenOfBakery";
    public const string MeshFolder = "Assets/09. Environment/HeavenOfBakery/HQ/Generated/IslandTiles";
    public static readonly (string subMap, string theme)[] Themes = { ("SubMap_Almond", "Almond"), ("SubMap_Flour", "Flour"), ("SubMap_Butter", "Butter") };   // 초콜릿 제외(사용자)

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/§103 Island Plain Tiles (Almond·Flour·Butter)")]
    public static void Menu() => Debug.Log(ApplyAll());

    public static string ApplyAll()
    {
        var report = new List<string>();
        foreach (var (sub, theme) in Themes)
        {
            GameObject island = GameObject.Find(sub);
            if (island == null) { report.Add(sub + " missing"); continue; }
            report.Add($"{theme} {Build(island.transform, new PlainPattern(theme), theme)}");
        }
        report.Add($"hatch cut {HatchTileClear.Apply(EditorSceneManager.GetActiveScene())} tris");   // Request1206: 술래 해치 자리 타일 비우기
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        return "[IslandTileFloor] " + string.Join(", ", report);
    }

    // 칸이 섬 안쪽인지(순수 계산 — 시험): 네 모서리가 모두 TopRadius 안
    public static bool InsideIsland(float x, float z) => new Vector2(Mathf.Abs(x) + Tile / 2f, Mathf.Abs(z) + Tile / 2f).magnitude <= TopRadius;

    // content = SubMap_<테마>. 예전 GroundTiles 묶음(타일 프리팹·마당 타일)을 지우고 새로 깐다. 깐 칸 수를 돌려준다.
    public static int Build(Transform content, ITilePattern pattern, string key)
    {
        Transform env = content.Find("Environment") ?? content;
        Transform old = env.Find(GroupName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        foreach (Transform t in content.GetComponentsInChildren<Transform>(true).Where(t => t != null && t.name.StartsWith("HOB_Tile_")).ToList())
            if (t != null) Object.DestroyImmediate(t.gameObject);   // 다른 묶음에 남은 마당 타일(밀가루 공장 앞 등)
        var group = new GameObject(GroupName).transform;
        group.SetParent(env, false);
        Physics.SyncTransforms();

        int n = Mathf.CeilToInt(TopRadius / Tile);
        var cells = new Dictionary<(string prefab, int cx, int cz), List<Vector3>>();
        int count = 0;
        for (int i = -n; i <= n; i++)
            for (int j = -n; j <= n; j++)
            {
                float x = i * Tile, z = j * Tile;
                if (!InsideIsland(x, z) || UnderBuilding(content, x, z)) continue;
                string prefab = pattern.TileFor(i, j);
                var k = (prefab, Mathf.FloorToInt(x / Chunk), Mathf.FloorToInt(z / Chunk));
                if (!cells.TryGetValue(k, out var list)) cells[k] = list = new List<Vector3>();
                list.Add(new Vector3(x, Lift, z));
                count++;
            }

        if (!AssetDatabase.IsValidFolder(MeshFolder)) Directory(MeshFolder);
        foreach (var kv in cells)
        {
            (Mesh src, Material[] mats) = Source(kv.Key.prefab);
            if (src == null) continue;
            mats = HobFlourIsland.GroundSkin(key, mats);   // 2026-12-10 사용자: 밀가루 섬 타일은 큰 섬 들판 잔디 재질(메시·해치 자르기는 그대로)
            string name = $"{kv.Key.prefab}_{key}_{kv.Key.cx}_{kv.Key.cz}";
            Mesh mesh = Combine(src, kv.Value, name);
            string path = $"{MeshFolder}/{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            var go = new GameObject("Tiles_" + kv.Key.cx + "_" + kv.Key.cz);
            go.transform.SetParent(group, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = mats;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }
        return count;
    }

    // 재료 건물(QuadrantBuilding) 충돌체가 그 칸 위(섬 윗면 + 0.1~1 m)에 있으면 비운다 — 건물 바닥과 겹쳐 깜빡이지 않게
    private static bool UnderBuilding(Transform content, float x, float z)
    {
        Vector3 c = content.TransformPoint(new Vector3(x, 0.55f, z));
        foreach (Collider col in Physics.OverlapBox(c, new Vector3(Tile * 0.45f, 0.45f, Tile * 0.45f), content.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (col.GetComponentInParent<QuadrantBuilding>() != null) return true;
        return false;
    }

    private static (Mesh, Material[]) Source(string prefab)
    {
        var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabFolder}/{prefab}.prefab");
        MeshFilter mf = go != null ? go.GetComponentInChildren<MeshFilter>() : null;
        if (mf == null) { Debug.LogWarning($"[IslandTileFloor] {prefab} missing"); return (null, null); }
        // 프리팹 안 자식의 위치·회전·크기를 그대로(프리팹 뿌리 기준)
        return (BakeLocal(mf, go.transform), mf.GetComponent<MeshRenderer>().sharedMaterials);
    }

    public const float TopNormalY = 0.3f;   // 이보다 위를 보는 삼각형만 남긴다

    // 프리팹 뿌리 기준으로 굽고, 위를 보는 면만 남긴다 — 타일은 땅 위에 빈틈없이 붙어 깔려 밑면·옆면이 보이지 않는다(2,456 → 408 삼각형).
    // 셰이더가 삼면 투영(HOB_TriPBR)이라 UV는 상관없다.
    private static Mesh BakeLocal(MeshFilter mf, Transform root)
    {
        Matrix4x4 m = root.worldToLocalMatrix * mf.transform.localToWorldMatrix;
        Mesh src = mf.sharedMesh;
        var parts = new CombineInstance[src.subMeshCount];
        for (int s = 0; s < parts.Length; s++) parts[s] = new CombineInstance { mesh = src, subMeshIndex = s, transform = m };
        var baked = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        baked.CombineMeshes(parts, false, true);
        Vector3[] v = baked.vertices;
        for (int s = 0; s < baked.subMeshCount; s++)
        {
            int[] t = baked.GetTriangles(s);
            var keep = new List<int>(t.Length);
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (n.sqrMagnitude > 1e-12f && n.normalized.y >= TopNormalY) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
            }
            baked.SetTriangles(keep, s);
        }
        baked.RecalculateBounds();
        return baked;
    }

    private static Mesh Combine(Mesh src, List<Vector3> at, string name)
    {
        int subs = src.subMeshCount;
        var perSub = new CombineInstance[subs];
        var temps = new List<Mesh>();
        for (int s = 0; s < subs; s++)
        {
            var list = at.Select(p => new CombineInstance { mesh = src, subMeshIndex = s, transform = Matrix4x4.Translate(p) }).ToArray();
            var part = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            part.CombineMeshes(list, true, true);
            temps.Add(part);
            perSub[s] = new CombineInstance { mesh = part, transform = Matrix4x4.identity };
        }
        var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.CombineMeshes(perSub, false, false);
        mesh.RecalculateBounds();
        foreach (Mesh t in temps) Object.DestroyImmediate(t);
        return mesh;
    }

    private static void Directory(string folder)
    {
        string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
        if (!AssetDatabase.IsValidFolder(parent)) Directory(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
    }
}
