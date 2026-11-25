using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Request1009Plan.md §106 D2 — 술래 돌진이 뚫는 작은 소품에 표시(DashPassable)를 붙인다. 맵 5개 + 사탕 숲 풀밭 타일 프리팹(수풀 COL_Decor).
// 소품은 프리팹 단위(바깥 프리팹 뿌리)로 가른다 — 텐트·술래의 집처럼 큰 건물도 작은 조각 콜라이더로 되어 있어 콜라이더 하나의 크기로는 가를 수 없다.
public static class DashPassableRules
{
    public const float MaxFootprint = 20f;   // §106 Q1: 아치(18 m)·나무(최대 10 m)·울타리 문까지 뚫는다
    public const float MaxHeight = 12f;

    // 막는 위치(경로에 들어 있으면): 재료 건물·탈출구·술래 방 고리·맵 가장자리 울타리·땅·랜드마크·숨는 건물·지하 동굴·놀이기구·상자 자리
    public static readonly string[] BlockedPaths =
    {
        "/Buildings/", "/Exits/", "/RoomRings", "/Fence/", "/Ground", "/Landmarks/", "/HideBuildings/", "/FieldBuildings/",
        "/Underground/Cave", "/Underground/Helix", "/Underground/Exits", "/Underground/ExitAlcoves", "/Underground/Buildings",
        "/Rides/", "/EscapeSetup", "/Background", "/SkyCannons/", "/Ramps/", "/Slots/", "/RimFence",
    };

    // 막는 이름(소품 뿌리 이름에 들어 있으면): 텐트·창고·집·건물류, 상호작용 물건(§106 Q2), 바닥·계단·벽
    public static readonly string[] BlockedNames =
    {
        "Tent", "Shed", "House", "Cottage", "Mill", "Tower", "Building", "Shop", "Greenhouse", "Closet", "Altar", "Chest", "Rocket",
        "Terrain", "Ground", "Floor", "Island", "Plaza", "Bridge", "Stair", "Ramp", "Wall", "Coaster", "MonsterRoom", "PlinthFill",
        "CrownFence",   // §107 섬 둘레 울타리(채운 것은 충돌이 있다 — 돌진으로 섬 밖에 떨어지지 않게)
    };

    // 건물 안 작은 소품(§106 — 작은 구조물)은 위치가 건물 아래여도 뚫는다.
    public const string InteriorProps = "/Interior_Props/";

    // 뚫으면 null, 막으면 이유.
    public static string BlockReason(string path, string name, string parentName, bool underBuildingComponent, float footprint, float height)
    {
        bool interior = path.Contains(InteriorProps);
        if (!interior)
        {
            foreach (string p in BlockedPaths) if (path.Contains(p)) return "path " + p;
            if (underBuildingComponent) return "building";
        }
        foreach (string n in BlockedNames) if (name.Contains(n)) return "name " + n;
        if (parentName == "MonsterRoom" && !name.Contains("Lamp")) return "monster room";
        if (footprint > MaxFootprint || height > MaxHeight) return $"size {footprint:F0}x{height:F0}";
        return null;
    }

    public static string Group(string parentName, string name) =>
        Regex.Replace(parentName + "/" + Regex.Replace(name, @"[ _]?\(?\d+\)?$", ""), @"Q\d", "Q*");
}

public static class DashPassableMarker
{
    public static readonly string[] Maps = { "CandyForest", "CursedCandyCarnival", "ChocolateFactory", "GingerbreadVillage", "HeavenOfBakery" };

    [MenuItem("Tools/Maps/§106 Dash Passable (all maps)")]
    public static void MenuAll() => Debug.Log(ApplyAll());

    public static string ApplyAll()
    {
        var sb = new StringBuilder();
        sb.AppendLine(MarkMossTile());
        foreach (string map in Maps)
        {
            Scene sc = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
            sb.AppendLine(Apply(sc, out _));
            EditorSceneManager.SaveScene(sc);
        }
        return sb.ToString();
    }

    // 사탕 숲 풀밭 타일 프리팹의 수풀 묶음(COL_Decor, 층 13)에 표시.
    public static string MarkMossTile()
    {
        string path = CandyForestAssets.PrefabPath("CF_Tile_Moss");
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            int n = 0;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == CandyMossDecorCollider.ChildName))
                if (t.GetComponent<DashPassable>() == null) { t.gameObject.AddComponent<DashPassable>(); n++; }
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return $"[DashPassable] CF_Tile_Moss: bushes marked ({n} added)";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // 씬 하나: 예전 표시를 지우고 다시 붙인다(다시 돌려도 같음). passGroups = 뚫는 묶음 → 개수.
    public static string Apply(Scene scene, out SortedDictionary<string, int> passGroups)
    {
        foreach (DashPassable old in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DashPassable>(true)).ToList())
            if (!IsMossDecor(old.transform)) Object.DestroyImmediate(old);

        var roots = new Dictionary<GameObject, Bounds>();
        foreach (GameObject g in scene.GetRootGameObjects())
            foreach (Collider c in g.GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger || c.gameObject.layer != 0) continue;   // 층 13·14(아이템 받침·수풀)는 프리팹이 따로 표시
                GameObject r = PrefabUtility.GetOutermostPrefabInstanceRoot(c.gameObject);
                if (r == null) r = c.transform.parent != null ? c.transform.parent.gameObject : c.gameObject;
                if (roots.TryGetValue(r, out Bounds b)) { b.Encapsulate(c.bounds); roots[r] = b; } else roots[r] = c.bounds;
            }

        passGroups = new SortedDictionary<string, int>();
        var blocked = new SortedDictionary<string, int>();
        foreach (KeyValuePair<GameObject, Bounds> kv in roots)
        {
            Transform t = kv.Key.transform;
            string parent = t.parent != null ? t.parent.name : "-";
            string why = DashPassableRules.BlockReason(PathOf(t), t.name, parent, t.GetComponentInParent<QuadrantBuilding>(true) != null,
                Mathf.Max(kv.Value.size.x, kv.Value.size.z), kv.Value.size.y);
            string group = DashPassableRules.Group(parent, t.name);
            if (why == null)
            {
                kv.Key.AddComponent<DashPassable>();
                passGroups[group] = passGroups.TryGetValue(group, out int n) ? n + 1 : 1;
            }
            else blocked[group] = blocked.TryGetValue(group, out int m) ? m + 1 : 1;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        return $"[DashPassable] {scene.name}: {passGroups.Values.Sum()} props pass in {passGroups.Count} groups ({string.Join(", ", passGroups.Select(p => $"{p.Key} {p.Value}"))}); {blocked.Values.Sum()} block";
    }

    private static bool IsMossDecor(Transform t) => t.name == CandyMossDecorCollider.ChildName;

    private static string PathOf(Transform t)
    {
        var parts = new List<string>();
        for (Transform x = t; x != null; x = x.parent) parts.Insert(0, x.name);
        return "/" + string.Join("/", parts);
    }
}
