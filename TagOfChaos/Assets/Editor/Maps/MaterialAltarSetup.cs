using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 재료 꽂는 전용 오브젝트 = 재료 제단(Request1009Plan.md §100.18). 맵마다 테마가 다른 ALT_<맵>(Blender bl_altar.py).
// - 옛 받침(Socket_*: 원기둥·원판·톱니 판 등)은 모두 없앤다: 이름 Old_Socket_… + 끔(프리팹 안 것은 덮어쓰기). QuadrantBuilding은 이름이 Socket_로
//   시작하는 첫 오브젝트를 칠하므로, 제단에서는 칠할 부분(쟁반 안 고리·가운데 판·기둥 빛 줄)만 Socket_<맵>이고 장식 몸은 따로다.
// - 수리 자리 바로 아래 바닥에 제단을 두고, 수리 자리는 제단 윗면 + 0.15 m로(넣은 재료가 제단 위, 힌트는 그 위에서 돈다).
public static class MaterialAltarSetup
{
    public const string ModelFolder = "Assets/09. Environment/Escape/Models/Altars";
    public const string PrefabFolder = "Assets/04. Prefabs/Environment/Altars";
    public const string AltarName = "MaterialAltar";
    public const float TopHeight = 1.12f;
    public const float RepairAboveTop = 0.15f;      // (예전) 수리 자리를 윗면 위로 — 이제는 ItemPoint가 윗면, 수리 자리는 손 높이
    public const float RepairAboveFloor = 1.27f;    // 쿠키 손 높이(예전 수리 자리와 같다)
    public const float RepairAboveDais = 0.1f;      // 초콜릿 공장 재료 건물은 가운데 단(1.2 m) 위 — 예전처럼 단 바로 위(미끼 AI 길에서 닿게)
    public static readonly string[] Maps = { "CandyForest", "GingerbreadVillage", "ChocolateFactory", "CursedCandyCarnival", "HeavenOfBakery" };

    // 맵 색(Main, Accent, Trim, Deco) — Blender 미리보기와 같다
    private static readonly Dictionary<string, Color[]> Colors = new Dictionary<string, Color[]>
    {
        { "CandyForest", new[] { new Color(0.92f, 0.18f, 0.25f), new Color(0.98f, 0.96f, 0.94f), new Color(1f, 0.72f, 0.82f), new Color(0.55f, 0.85f, 0.45f) } },
        { "GingerbreadVillage", new[] { new Color(0.62f, 0.36f, 0.17f), new Color(0.98f, 0.97f, 0.95f), new Color(0.85f, 0.15f, 0.18f), new Color(0.35f, 0.7f, 0.35f) } },
        { "ChocolateFactory", new[] { new Color(0.25f, 0.13f, 0.07f), new Color(0.55f, 0.33f, 0.18f), new Color(0.95f, 0.72f, 0.25f), new Color(0.85f, 0.55f, 0.3f) } },
        { "CursedCandyCarnival", new[] { new Color(0.33f, 0.17f, 0.45f), new Color(0.12f, 0.11f, 0.14f), new Color(0.95f, 0.75f, 0.25f), new Color(1f, 0.9f, 0.5f) } },
        { "HeavenOfBakery", new[] { new Color(0.97f, 0.93f, 0.86f), new Color(1f, 0.99f, 0.96f), new Color(0.95f, 0.72f, 0.22f), new Color(0.98f, 0.85f, 0.4f) } },
    };
    private static readonly string[] Slots = { "Main", "Accent", "Trim", "Deco", "Glow" };
    private static bool Metallic(string map, string slot) => slot == "Trim" && map != "CandyForest" && map != "GingerbreadVillage";

    public static string PrefabPath(string map) => $"{PrefabFolder}/ALT_{map}.prefab";

    [MenuItem("Tools/TagOfChaos/Maps/Material Altars/1. Build Altar Prefabs")]
    public static void BuildMenu() => Debug.Log(BuildPrefabs());

    [MenuItem("Tools/TagOfChaos/Maps/Material Altars/2. Place Altars In All Map Scenes")]
    public static void PlaceMenu() => Debug.Log(PlaceAll());

    public static string BuildPrefabs() => string.Join(" | ", Maps.Select(BuildPrefab));

    public static string BuildPrefab(string map)
    {
        string fbx = $"{ModelFolder}/ALT_{map}.fbx";
        var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (imp == null) return map + ": no fbx";
        EnsureFolder(PrefabFolder);
        Color[] c = Colors[map];
        foreach (var k in imp.GetExternalObjectMap().Keys.ToArray()) if (k.type == typeof(Material)) imp.RemoveRemap(k);
        for (int i = 0; i < Slots.Length; i++)
        {
            string slot = Slots[i];
            Color col = i < 4 ? c[i] : c[3];
            string path = $"{ModelFolder}/M_ALT_{map}_{slot}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
            m.color = col; m.SetFloat("_Metallic", Metallic(map, slot) ? 0.75f : 0.05f); m.SetFloat("_Glossiness", Metallic(map, slot) ? 0.7f : 0.45f);
            if (slot == "Deco" && map == "CursedCandyCarnival" || slot == "Glow") { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", col * 1.2f); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            EditorUtility.SetDirty(m);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), $"ALT_{map}_{slot}"), m);
        }
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.importCameras = false; imp.importLights = false;
        imp.SaveAndReimport();

        var root = new GameObject("ALT_" + map);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), root.transform);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        var box = root.AddComponent<BoxCollider>(); box.center = new Vector3(0f, TopHeight / 2f, 0f); box.size = new Vector3(1.7f, TopHeight, 1.7f);
        var item = new GameObject(QuadrantBuilding.ItemPointName).transform; item.SetParent(root.transform, false); item.localPosition = new Vector3(0f, TopHeight + 0.05f, 0f);
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) if (!r.name.StartsWith("Socket_")) GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.BatchingStatic);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(map));
        Object.DestroyImmediate(root);
        return map + ": ok";
    }

    public static string PlaceAll()
    {
        var log = new List<string>();
        foreach (string map in Maps)
        {
            Scene scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
            log.Add(Place(scene, map));
            EditorSceneManager.SaveScene(scene);
        }
        return string.Join(" | ", log);
    }

    public static string Place(Scene scene, string map)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(map));
        if (prefab == null) return map + ": no altar prefab";
        int placed = 0, removed = 0;
        foreach (GameObject r in scene.GetRootGameObjects())
            foreach (QuadrantBuilding q in r.GetComponentsInChildren<QuadrantBuilding>(true))
            {
                removed += RemoveOldSockets(q.transform);
                Transform old = q.transform.Find(AltarName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                Transform repair = FindPrefix(q.transform, "Repair_Point");
                if (repair == null) continue;
                Physics.SyncTransforms();
                Vector3 from = repair.position + Vector3.up * 0.3f;
                float floor = repair.position.y - 1.3f;
                foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.down, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance))
                    if (!h.collider.transform.IsChildOf(q.transform) || h.collider.GetComponentInParent<InteractableDoor>() == null) { floor = h.point.y; break; }
                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, q.transform);
                g.name = AltarName;
                g.transform.position = new Vector3(repair.position.x, floor, repair.position.z);
                g.transform.rotation = q.transform.rotation;
                Undo.RecordObject(repair, "repair height");
                bool dais = map == "ChocolateFactory" && q.name != "Building_Q5" && floor - q.transform.position.y > 0.6f;
                repair.position = new Vector3(repair.position.x, floor + (dais ? RepairAboveDais : RepairAboveFloor), repair.position.z);
                PrefabUtility.RecordPrefabInstancePropertyModifications(repair);
                placed++;
            }
        EditorSceneManager.MarkSceneDirty(scene);
        return $"{map}: altars {placed}, old sockets removed {removed}";
    }

    // 옛 받침: Socket_로 시작하고 제단 안이 아닌 것 — 프리팹 안이면 이름을 바꾸고 끈다(덮어쓰기), 아니면 지운다.
    private static int RemoveOldSockets(Transform building)
    {
        int n = 0;
        foreach (Transform t in building.GetComponentsInChildren<Transform>(true).ToArray())
        {
            if (t == null || !t.name.StartsWith("Socket_")) continue;
            if (IsInsideAltar(t)) continue;
            if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject))
            {
                t.name = "Old_" + t.name; t.gameObject.SetActive(false);
                PrefabUtility.RecordPrefabInstancePropertyModifications(t.gameObject);
            }
            else Object.DestroyImmediate(t.gameObject);
            n++;
        }
        return n;
    }

    private static bool IsInsideAltar(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent) if (p.name == AltarName || p.name.StartsWith("ALT_")) return true;
        return false;
    }

    private static Transform FindPrefix(Transform root, string prefix)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name.StartsWith(prefix)) return t;
        return null;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
