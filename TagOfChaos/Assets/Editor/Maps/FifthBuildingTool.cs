using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 맵마다 5번째 재료 건물(Building_Q5)을 놓는다(Request1009Plan.md §99.5·§99.17·§100.4·§100.11 M5·§100.14 — 다시 실행해도 같은 결과).
// 건물 종류(IFifthBuildingKind, 다형성): 사탕 숲 = 그 맵 Q1 건물 복사(CopyQ1Kind), 진저브레드 = 룬 건물 프리팹(PrefabKind), 초콜릿·카니발(·빵집) = Meshy 건물 프리팹(PrefabKind).
// 공통: 뿌리가 맵 가운데를 본다(Q1~Q4와 같음), QuadrantBuilding은 Q1에서 본뜸, 술래 벽장 복사, 자리 안 작은 소품 치우기, 건물 목록 5번째, NavMesh 다시 굽기.
// 4명 판에서는 쉬는 건물(BuildingRules.ActiveCount) — 목록 맨 뒤라서 저절로 쉰다. 재료 받침은 MaterialAltarSetup이 따로 놓는다(§100.18).
public interface IFifthBuildingKind
{
    float HalfSize { get; }                                   // 소품을 치울 반폭(m)
    GameObject Build(Transform root, QuadrantBuilding q1);   // root(Building_Q5) 아래에 건물을 만들고 돌려준다
}

// 그 맵 Building_Q1의 건물 모델(첫 자식 프리팹)을 그대로 하나 더(사탕 숲 — 재료 건물이 모두 같다)
public sealed class CopyQ1Kind : IFifthBuildingKind
{
    public float HalfSize => 17f;
    public GameObject Build(Transform root, QuadrantBuilding q1)
    {
        Transform model = null;
        foreach (Transform c in q1.transform) if (!c.name.StartsWith("MonsterCloset")) { model = c; break; }
        if (model == null) return null;
        var src = PrefabUtility.GetCorrespondingObjectFromSource(model.gameObject);
        var g = src != null ? (GameObject)PrefabUtility.InstantiatePrefab(src, root) : Object.Instantiate(model.gameObject, root);
        g.name = model.name;   // 같은 이름 = 같은 조각 모델(거대 괴물이 똑같이 부순다)
        g.transform.localPosition = model.localPosition; g.transform.localRotation = model.localRotation; g.transform.localScale = model.localScale;
        return g;
    }
}

// 프리팹 하나를 그대로(진저브레드 룬 건물, Meshy 건물 3채)
public sealed class PrefabKind : IFifthBuildingKind
{
    private readonly string path; public float HalfSize { get; }
    public PrefabKind(string prefabPath, float halfSize) { path = prefabPath; HalfSize = halfSize; }
    public GameObject Build(Transform root, QuadrantBuilding q1)
    {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (asset == null) return null;
        var g = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
        g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity;
        return g;
    }
}

public static class FifthBuildingTool
{
    public const string BuildingName = "Building_Q5";
    public const string RunePrefab = "Assets/04. Prefabs/Environment/GingerbreadBuildings/GIN_RuneBuilding.prefab";

    // 맵 하나의 자리(데이터 — 캡슐화). §100.7·§100.14 결정.
    public readonly struct Spec
    {
        public readonly string Map; public readonly Vector2 XZ; public readonly float GroundHint; public readonly IFifthBuildingKind Kind;
        public Spec(string map, float x, float z, IFifthBuildingKind kind, float groundHint = 0f) { Map = map; XZ = new Vector2(x, z); Kind = kind; GroundHint = groundHint; }
        public string ScenePath => "Assets/Scenes/Maps/" + Map + ".unity";
    }

    public static readonly Spec[] Specs =
    {
        new Spec("CandyForest", -25f, -32f, new CopyQ1Kind()),
        new Spec("GingerbreadVillage", -76f, -10f, new PrefabKind(RunePrefab, 23f), -36f),          // 지하 서쪽(룬 건물 44 m)
        new Spec("ChocolateFactory", 0f, -90f, new PrefabKind(MeshyBuildingSetup.PrefabPath("ChocolateFactory"), 16f)),
        new Spec("CursedCandyCarnival", -70f, -12f, new PrefabKind(MeshyBuildingSetup.PrefabPath("CursedCandyCarnival"), 16f)),
        // 천상의 빵집은 새 하늘 섬(SubMap_Butter) 안에 놓는다 — HobButterIsland(H5)
    };

    // Request1202 #26 술래 벽장 자리(건물 뿌리 기준, 앞 +Z = 앞문 쪽): 앞문 바깥 땅, 문 축에서 옆으로 비켜 문을 본다. 에디터에서 맵마다 맞춘 값.
    private static readonly Dictionary<string, (Vector3 local, float yaw)> ClosetSpots = new Dictionary<string, (Vector3, float)>
    {
        { "CandyForest", (new Vector3(6f, 0.01f, 15.5f), 233.13f) },
        { "CursedCandyCarnival", (new Vector3(-3.4f, 0.01f, 15.083f), 149.04f) },
        { "ChocolateFactory", (new Vector3(8.6f, 0.01f, 15.244f), 218.66f) },
        { "GingerbreadVillage", (new Vector3(-2.74f, 0.01f, 15.245f), 146.31f) },
        { "HeavenOfBakery", (new Vector3(8.6f, 0.01f, 17.109f), 207.55f) },
    };

    [MenuItem("Tools/TagOfChaos/Maps/Add Fifth Building (All Maps)")]
    public static void AddAllMenu() => Debug.Log(AddAll());

    public static string AddAll()
    {
        var sb = new StringBuilder();
        foreach (Spec s in Specs) sb.AppendLine(AddToScenePath(s));
        return sb.ToString();
    }

    public static string AddToScenePath(Spec s)
    {
        Scene scene = EditorSceneManager.OpenScene(s.ScenePath, OpenSceneMode.Single);
        string line = Add(scene, s);
        line += " | decoy " + DecoyNavMeshBaker.BakeScene(scene);
        line += " | giant " + GiantNavMeshBaker.BakeScene(scene, null);
        EditorSceneManager.SaveScene(scene);
        return line;
    }

    public static string Add(Scene scene, Spec s) => Add(scene, s.Map, s.XZ, s.GroundHint, s.Kind, null);

    // parent가 있으면 그 아래에(빵집 하늘 섬 SubMap_Butter), 없으면 Q1과 같은 부모(섞는 맵이면 씬 맨 위).
    public static string Add(Scene scene, string map, Vector2 xz, float groundHint, IFifthBuildingKind kind, Transform parent)
    {
        EscapeManager manager = null;
        foreach (GameObject r in scene.GetRootGameObjects()) if (manager == null) manager = r.GetComponentInChildren<EscapeManager>(true);
        if (manager == null) return map + ": no EscapeManager";
        QuadrantBuilding q1 = null;
        foreach (GameObject r in scene.GetRootGameObjects()) foreach (QuadrantBuilding q in r.GetComponentsInChildren<QuadrantBuilding>(true))
        {
            if (q.name == "Building_Q1") q1 = q;
            if (q.name == BuildingName) Object.DestroyImmediate(q.gameObject);   // 다시 실행
        }
        if (q1 == null) return map + ": no Building_Q1";

        PhysicsScene ps = scene.GetPhysicsScene();
        float groundY = groundHint;
        float start = groundHint < -5f ? groundHint + 12f : groundHint + 40f;   // 지하는 동굴 천장 아래에서 쏜다
        if (ps.Raycast(new Vector3(xz.x, start, xz.y), Vector3.down, out RaycastHit hit, 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) groundY = hit.point.y;
        var pos = new Vector3(xz.x, groundY, xz.y);
        int removed = ClearProps(scene, ps, pos, kind.HalfSize);

        var root = new GameObject(BuildingName);
        SceneManager.MoveGameObjectToScene(root, scene);
        bool shuffled = false;
        foreach (GameObject r in scene.GetRootGameObjects()) if (r.GetComponentInChildren<MapLayoutRandomizer>(true) != null) shuffled = true;
        root.transform.SetParent(parent != null ? parent : shuffled ? null : q1.transform.parent, true);
        root.transform.position = pos;
        Vector3 toCenter = manager.transform.position - pos; toCenter.y = 0f;
        root.transform.rotation = toCenter.sqrMagnitude > 1f ? Quaternion.LookRotation(toCenter.normalized) : Quaternion.identity;
        var qb = root.AddComponent<QuadrantBuilding>();
        EditorUtility.CopySerialized(q1, qb);
        GameObject model = kind.Build(root.transform, q1);
        if (model == null) { Object.DestroyImmediate(root); return map + ": building model missing"; }

        // 술래 벽장(순간이동해 나오는 곳): Building_Q1의 것을 복사해 앞문 바깥 옆 땅(Request1202 #26 — 문 축에서 비켜 통로를 막지 않고 문을 본다)
        MonsterCloset closet = MonsterCloset.For(q1.transform);
        if (closet != null)
        {
            Transform c = Object.Instantiate(closet.gameObject, root.transform).transform;
            c.name = "MonsterCloset_Q5";
            if (ClosetSpots.TryGetValue(map, out (Vector3 local, float yaw) spot))
            {
                c.localPosition = spot.local;
                c.localRotation = Quaternion.Euler(0f, spot.yaw, 0f);
            }
            else
            {
                c.localPosition = new Vector3(kind.HalfSize + 1.5f, closet.transform.position.y - q1.transform.position.y, 0f);
                c.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }
        }

        var so = new SerializedObject(manager);
        SerializedProperty list = so.FindProperty("buildings");
        for (int i = list.arraySize - 1; i >= 0; i--) if (list.GetArrayElementAtIndex(i).objectReferenceValue == null) list.DeleteArrayElementAtIndex(i);
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = qb;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        return $"{map}: {BuildingName} ({kind.GetType().Name}) at {pos} facing center, props removed {removed}, buildings {list.arraySize}";
    }

    private static readonly string[] Protected = { "CHEST_", "Exit", "Building_", "MonsterRoom", "Spawn", "RocketSpawn", "RainbowSpawn", "WITCH", "EscapeSetup", "Ground", "Tiles", "Floor" };

    // 건물 자리 안의 작은 소품(경계 대각선 < 7 m)과, 중심이 건물 바닥 안에 있는 30 m 미만 구조물(텐트·숨는 집 등, §100 S8)을 치운다. 땅·큰 구조물·게임 자리는 그대로.
    private static int ClearProps(Scene scene, PhysicsScene ps, Vector3 pos, float half)
    {
        var hits = new Collider[512];
        int n = ps.OverlapBox(pos + Vector3.up * 6f, new Vector3(half, 5.5f, half), hits, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        var roots = new HashSet<GameObject>();
        for (int i = 0; i < n; i++)
        {
            Bounds b = hits[i].bounds;
            if (b.max.y < pos.y + 0.4f) continue;
            bool small = b.size.magnitude < 7f;
            bool inside = b.size.magnitude < 30f && Mathf.Abs(b.center.x - pos.x) < half * 0.85f && Mathf.Abs(b.center.z - pos.z) < half * 0.85f;
            if (!small && !inside) continue;
            bool guarded = false;
            for (Transform p = hits[i].transform; p != null; p = p.parent) if (Protected.Any(x => p.name.StartsWith(x))) { guarded = true; break; }
            if (guarded) continue;
            Transform t = hits[i].transform;
            while (t.parent != null && t.parent.GetComponentsInChildren<Collider>().Length == t.GetComponentsInChildren<Collider>().Length && t.parent.GetComponent<EscapeManager>() == null) t = t.parent;
            roots.Add(t.gameObject);
        }
        // 충돌체가 없는 구조물(숨는 텐트 등)도: 렌더러 중심이 건물 바닥 안이면
        foreach (GameObject r0 in scene.GetRootGameObjects())
            foreach (Renderer rd in r0.GetComponentsInChildren<Renderer>(true))
            {
                Bounds b = rd.bounds;
                if (b.size.magnitude >= 30f || b.max.y < pos.y + 0.4f || b.min.y > pos.y + 11f) continue;
                if (Mathf.Abs(b.center.x - pos.x) >= half * 0.85f || Mathf.Abs(b.center.z - pos.z) >= half * 0.85f) continue;
                if (rd.GetComponentInParent<QuadrantBuilding>() != null) continue;
                bool guarded = false;
                for (Transform p = rd.transform; p != null; p = p.parent) if (Protected.Any(x => p.name.StartsWith(x))) { guarded = true; break; }
                if (guarded) continue;
                Transform t = rd.transform;
                while (t.parent != null && t.parent.GetComponentsInChildren<Renderer>(true).Length == t.GetComponentsInChildren<Renderer>(true).Length && t.parent.GetComponent<EscapeManager>() == null) t = t.parent;
                roots.Add(t.gameObject);
            }
        foreach (GameObject g in roots)
        {
            if (g == null) continue;
            if (g.GetComponentInChildren<DecoyHideSpot>(true) != null) { MoveOut(g.transform, pos, half); continue; }   // 숨는 텐트·집은 지우지 않고 건물 밖으로(맵 규칙 개수 유지)
            Object.DestroyImmediate(g);
        }
        return roots.Count;
    }

    // 건물 가운데 → 그 물체 방향으로 건물 반폭 + 5 m 밖에 둔다
    public static void MoveOut(Transform t, Vector3 center, float half)
    {
        Vector3 d = t.position - center; d.y = 0f;
        if (d.sqrMagnitude < 0.01f) d = Vector3.right;
        Vector3 p = center + d.normalized * (half + 5f);
        t.position = new Vector3(p.x, t.position.y, p.z);
    }

    private static Transform FindPrefix(Transform root, string prefix)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith(prefix)) return t;
        return null;
    }
}
