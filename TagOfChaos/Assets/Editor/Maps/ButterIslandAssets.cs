using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 천상의 빵집 버터 섬 소품(Request1009Plan.md §100.16 B1) — Blender(bl_butter_props.py)가 만든 BTR_<이름>.fbx 27종 → 프리팹.
// 재질은 공용 팔레트(BTR_<색>, Standard 단색 — 텍스처가 없어 깨질 것이 없다). 상자 충돌 하나(평평한 웅덩이·꽃 덤불은 없음),
// 풍차 탑 날개(Spin_*)는 SpinPart, 가로등 유리는 빛. 버터 바닥 타일(HOB_Tile_Butter/ButterPlain)은 밀가루 타일 프리팹을 버터 색으로 본뜬다.
public static class ButterIslandAssets
{
    public const string ModelFolder = "Assets/09. Environment/HeavenOfBakery/ButterIsland/Models";
    public const string MaterialFolder = "Assets/09. Environment/HeavenOfBakery/ButterIsland/Materials";
    public const string PrefabFolder = HobPrefabBuilder.PrefabDir + "/ButterIsland";
    public static readonly Color ButterTint = new Color(1f, 0.9f, 0.62f);

    private static readonly Dictionary<string, (Color c, float metal, float gloss, float emit)> Palette = new Dictionary<string, (Color, float, float, float)>
    {
        { "Wood", (new Color(0.62f, 0.38f, 0.2f), 0f, 0.35f, 0f) }, { "WoodDark", (new Color(0.38f, 0.22f, 0.12f), 0f, 0.3f, 0f) },
        { "Stone", (new Color(0.93f, 0.88f, 0.8f), 0f, 0.25f, 0f) }, { "Cream", (new Color(0.98f, 0.95f, 0.88f), 0f, 0.45f, 0f) },
        { "Butter", (new Color(1f, 0.84f, 0.32f), 0f, 0.65f, 0f) }, { "Gold", (new Color(0.95f, 0.68f, 0.22f), 0.85f, 0.7f, 0f) },
        { "Blue", (new Color(0.52f, 0.56f, 0.86f), 0f, 0.45f, 0f) }, { "White", (new Color(0.97f, 0.97f, 0.98f), 0f, 0.6f, 0f) },
        { "Silver", (new Color(0.8f, 0.82f, 0.86f), 0.8f, 0.7f, 0f) }, { "CowBrown", (new Color(0.38f, 0.24f, 0.18f), 0f, 0.35f, 0f) },
        { "Pink", (new Color(1f, 0.7f, 0.72f), 0f, 0.45f, 0f) }, { "Leaf", (new Color(0.36f, 0.62f, 0.3f), 0f, 0.25f, 0f) },
        { "Flower", (new Color(0.99f, 0.98f, 0.95f), 0f, 0.35f, 0f) }, { "Yellow", (new Color(1f, 0.86f, 0.3f), 0f, 0.45f, 0f) },
        { "Glass", (new Color(1f, 0.92f, 0.6f), 0f, 0.8f, 1.6f) }, { "Black", (new Color(0.08f, 0.07f, 0.07f), 0f, 0.5f, 0f) },
        { "Iron", (new Color(0.3f, 0.3f, 0.34f), 0.7f, 0.5f, 0f) },
    };
    private static readonly HashSet<string> NoCollider = new HashSet<string> { "ButterSplash", "FlowerBush" };

    public static string PrefabPath(string name) => $"{PrefabFolder}/BTR_{name}.prefab";

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/Butter Island/1. Build Prop Prefabs")]
    public static void Menu() => Debug.Log(Build());

    public static string Build()
    {
        EnsureFolder(MaterialFolder); EnsureFolder(PrefabFolder);
        var mats = Palette.ToDictionary(kv => "BTR_" + kv.Key, kv => Mat(kv.Key, kv.Value.c, kv.Value.metal, kv.Value.gloss, kv.Value.emit));
        int n = 0;
        foreach (string fbx in Directory.GetFiles(ModelFolder, "BTR_*.fbx"))
        {
            string path = fbx.Replace('\\', '/'), name = Path.GetFileNameWithoutExtension(path).Substring(4);
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            foreach (var k in imp.GetExternalObjectMap().Keys.ToArray()) if (k.type == typeof(Material)) imp.RemoveRemap(k);
            foreach (var kv in mats) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None; imp.importCameras = false; imp.importLights = false;
            imp.SaveAndReimport();
            var root = new GameObject("BTR_" + name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
            Bounds b = Bounds(root);
            if (!NoCollider.Contains(name))
            {
                var box = root.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size;
            }
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Spin_")) t.gameObject.AddComponent<SpinPart>().EditorSetup(t.InverseTransformDirection(root.transform.forward), 55f);
                else if (t.GetComponent<Renderer>() != null) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }
            if (name.StartsWith("Lamp"))
            {
                var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(root.transform, false); l.transform.localPosition = new Vector3(0f, 3.25f, 0f);
                l.type = LightType.Point; l.range = 9f; l.intensity = 1.2f; l.color = new Color(1f, 0.85f, 0.55f); l.shadows = LightShadows.None;
            }
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(name));
            Object.DestroyImmediate(root);
            n++;
        }
        string tiles = ButterTiles();
        AssetDatabase.SaveAssets();
        return $"[ButterIsland] prefabs {n}, {tiles}";
    }

    // 밀가루 타일 2종 → 버터 색 타일(재질 색만 곱해 새 재질)
    public static string ButterTiles()
    {
        int made = 0;
        foreach (string suffix in new[] { "", "Plain" })
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{HobPrefabBuilder.PrefabDir}/HOB_Tile_Flour{suffix}.prefab");
            if (src == null) continue;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            g.name = $"HOB_Tile_Butter{suffix}";
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>(true))
            {
                Material[] ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    if (ms[i] == null) continue;
                    string p = $"{MaterialFolder}/{ms[i].name}_Butter.mat";
                    var m = AssetDatabase.LoadAssetAtPath<Material>(p);
                    if (m == null) { m = new Material(ms[i]); AssetDatabase.CreateAsset(m, p); }
                    m.CopyPropertiesFromMaterial(ms[i]); m.color = ms[i].color * ButterTint;
                    EditorUtility.SetDirty(m);
                    ms[i] = m;
                }
                r.sharedMaterials = ms;
            }
            PrefabUtility.SaveAsPrefabAsset(g, $"{HobPrefabBuilder.PrefabDir}/HOB_Tile_Butter{suffix}.prefab");
            Object.DestroyImmediate(g);
            made++;
        }
        return $"butter tiles {made}";
    }

    private static Material Mat(string name, Color c, float metal, float gloss, float emit)
    {
        string p = $"{MaterialFolder}/M_BTR_{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, p); }
        m.color = c; m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", gloss);
        if (emit > 0f) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * emit); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Bounds Bounds(GameObject root)
    {
        bool any = false; var b = new Bounds();
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
        {
            Bounds w = r.bounds;
            Vector3 lmin = root.transform.InverseTransformPoint(w.min), lmax = root.transform.InverseTransformPoint(w.max);
            var lb = new Bounds((lmin + lmax) / 2f, new Vector3(Mathf.Abs(lmax.x - lmin.x), Mathf.Abs(lmax.y - lmin.y), Mathf.Abs(lmax.z - lmin.z)));
            if (!any) { b = lb; any = true; } else b.Encapsulate(lb);
        }
        return b;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
