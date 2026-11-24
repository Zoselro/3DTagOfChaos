using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 5번째 재료 건물(사용자 Meshy 모델 → Blender 재작업, Request1009Plan.md §100.8~§100.13) 3채의 프리팹.
// Blender(bl_b5m_build.py)가 내보낸 B5_<맵>.fbx 안의 이름 규칙:
//  B5_<맵>(겉, M_B5_<맵>_Exterior + 문 통로 INT_Wall) · B5_<맵>_Interior(방, INT_*) · B5_<맵>_Door_FL/FR(문짝, 원점 = 경첩, B5_<맵>_Door)
//  COL_B5_<맵>_Shell(겉 충돌, 줄인 사본) · COL_BOX_*(상자 충돌) · LIGHT_*(방 빛 자리) · Repair_Point · Socket_Pos
//  STAIRS_Pos(빵집 2층 계단 앞끝) · Spin_Pinwheel(빵집 바람개비, 원점 = 축) · FX_BulbGlow(카니발 전구 가운데)
// 다시 쓰는 것: 재질 = P91CannonSetup.TexturedStandard, 문 = GingerbreadBuildingSetup.MakeDoorPair(InteractableDoor + MapDoor),
// 도는 부품 = SpinPart, 전구 빛 = ParticleFxKit + BulbGlowFx. 빵집 2층 계단은 Blender 실내 나무 계단(B5_HeavenOfBakery_Stairs, §100.18) — 옛 STAIRS_Pos + HOB_Stairs_6m도 남아 있으면 놓는다.
public static class MeshyBuildingSetup
{
    public const string Root = "Assets/09. Environment/Escape/Models/Buildings";
    public const string PrefabFolder = "Assets/04. Prefabs/Environment/FifthBuildings";
    public const string StairsPrefab = "Assets/04. Prefabs/Environment/HeavenOfBakery/HOB_Stairs_6m.prefab";
    public static readonly string[] Maps = { "HeavenOfBakery", "CursedCandyCarnival", "ChocolateFactory" };
    public const float PinwheelSpeed = 40f;
    public const float BulbRadius = 4.2f;

    // 실내 기본 재질(맵 배치표 단계 S5에서 맵 재질로 바꿀 수 있게 맵마다 따로 둔다)
    private static readonly Dictionary<string, (Color color, float metal, float gloss)> InteriorDefaults = new Dictionary<string, (Color, float, float)>
    {
        { "INT_Wall", (new Color(0.93f, 0.86f, 0.74f), 0f, 0.2f) },
        { "INT_Floor", (new Color(0.62f, 0.42f, 0.26f), 0f, 0.35f) },
        { "INT_Ceiling", (new Color(0.96f, 0.92f, 0.84f), 0f, 0.15f) },
        { "INT_Trim", (new Color(0.85f, 0.6f, 0.25f), 0.5f, 0.6f) },
        { "INT_Wood", (new Color(0.55f, 0.33f, 0.17f), 0f, 0.3f) },
        { "PW_Sail", (new Color(0.98f, 0.93f, 0.80f), 0f, 0.3f) },
        { "PW_Gold", (new Color(0.95f, 0.70f, 0.20f), 0.8f, 0.7f) },
        { "PW_Wood", (new Color(0.72f, 0.45f, 0.22f), 0f, 0.3f) },
    };

    // 실내 재질 = 그 맵 재료 건물 실내에 이미 쓰는 재질(§100 S5) — 없으면 기본 단색
    private static readonly Dictionary<string, Dictionary<string, string>> MapInterior = new Dictionary<string, Dictionary<string, string>>
    {
        { "HeavenOfBakery", new Dictionary<string, string> { { "INT_Wall", "M_HQ_Cream" }, { "INT_Floor", "M_HQ_Plank" }, { "INT_Ceiling", "M_HQ_Wood" }, { "INT_Trim", "M_HQ_Gold" }, { "INT_Wood", "M_HQ_Wood" } } },
        { "ChocolateFactory", new Dictionary<string, string> { { "INT_Wall", "M_CHO_RoomWall" }, { "INT_Floor", "M_CHO_FloorBasic" }, { "INT_Ceiling", "M_CHO_RedWoodPanel" }, { "INT_Trim", "M_CHO_Gold" } } },
        { "CursedCandyCarnival", new Dictionary<string, string> { { "INT_Wall", "M_MB_WallWood" }, { "INT_Floor", "M_MB_FloorTiles" }, { "INT_Ceiling", "M_MB_Canvas" }, { "INT_Trim", "M_MB_Gold" } } },
    };

    private static Material FindMaterial(string name)
    {
        foreach (string g in AssetDatabase.FindAssets(name + " t:Material"))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<Material>(p);
        }
        return null;
    }

    [MenuItem("Tools/TagOfChaos/Maps/Fifth Buildings/Build Meshy Building Prefabs")]
    public static void Menu() => Debug.Log(BuildAll());

    public static string BuildAll() => string.Join(" | ", Maps.Select(Build));
    public static string PrefabPath(string map) => $"{PrefabFolder}/B5_{map}.prefab";

    public static string Build(string map)
    {
        string dir = $"{Root}/{map}", fbx = $"{dir}/B5_{map}.fbx";
        if (AssetImporter.GetAtPath(fbx) == null) return map + ": no fbx";
        EnsureFolder(PrefabFolder);
        var remap = new Dictionary<string, Material>
        {
            { $"M_B5_{map}_Exterior", P91CannonSetup.TexturedStandard($"{dir}/M_B5_{map}_Exterior.mat", $"{dir}/B5_{map}_albedo.png", $"{dir}/B5_{map}_normal.png", $"{dir}/B5_{map}_ms.png") },
            { $"B5_{map}_Door", P91CannonSetup.TexturedStandard($"{dir}/M_B5_{map}_Door.mat", $"{dir}/B5_{map}_door.png", null, null) },
        };
        if (map == "CursedCandyCarnival")   // §100.13 전구 유리: 겉 텍스처를 그대로 발광 맵으로(스스로 빛남)
        {
            Material glass = P91CannonSetup.TexturedStandard($"{dir}/M_B5_{map}_BulbGlass.mat", $"{dir}/B5_{map}_albedo.png", $"{dir}/B5_{map}_normal.png", null);
            glass.EnableKeyword("_EMISSION");
            glass.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/B5_{map}_albedo.png"));
            glass.SetColor("_EmissionColor", BulbGlowFx.GlassIdle);
            glass.SetFloat("_Glossiness", 0.85f);
            glass.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(glass);
            remap[$"B5_{map}_BulbGlass"] = glass;
        }
        foreach (var kv in InteriorDefaults)
        {
            Material mapMat = MapInterior.TryGetValue(map, out var table) && table.TryGetValue(kv.Key, out string mn) ? FindMaterial(mn) : null;
            remap[kv.Key] = mapMat != null ? mapMat : Plain($"{dir}/M_B5_{map}_{kv.Key}.mat", kv.Value.color, kv.Value.metal, kv.Value.gloss);
        }

        var imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
        imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        foreach (var k in imp.GetExternalObjectMap().Keys.ToArray()) if (k.type == typeof(Material)) imp.RemoveRemap(k);
        foreach (var kv in remap) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
        imp.importAnimation = false; imp.animationType = ModelImporterAnimationType.None;
        imp.importCameras = false; imp.importLights = false; imp.globalScale = 1f; imp.useFileScale = true;
        imp.isReadable = true;   // 빵집은 판 시작 때 NavMesh를 굽는다(RuntimeNavMeshBuilder가 충돌 메시를 읽는다)
        imp.SaveAndReimport();

        var root = new GameObject("B5_" + map);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), root.transform);
        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        model.name = "Model";
        int boxes = 0, lights = 0;
        Transform repair = null, stairsPos = null, fx = null, spin = null, fl = null, fr = null;
        foreach (Transform t in model.GetComponentsInChildren<Transform>(true).ToArray())
        {
            string n = t.name;
            if (n.StartsWith("COL_BOX_")) { ToBox(t); boxes++; }
            else if (n.StartsWith("COL_")) ToMeshCollider(t);
            else if (n.StartsWith("LIGHT_")) { AddRoomLight(t); lights++; }
            else if (n.StartsWith("Repair_Point")) repair = t;
            else if (n.StartsWith("STAIRS_Pos")) stairsPos = t;
            else if (n.StartsWith("FX_BulbGlow")) fx = t;
            else if (n.StartsWith("Spin_Pinwheel")) spin = t;
            else if (n.EndsWith("_Door_FL")) fl = t;
            else if (n.EndsWith("_Door_FR")) fr = t;
            else if (t.GetComponent<MeshRenderer>() != null && (n == "B5_" + map || n.EndsWith("_Interior") || n.EndsWith("_WindmillPole") || n.EndsWith("_Stairs")))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }
        string notes = $"boxes {boxes}, lights {lights}";
        if (fl != null && fr != null)
        {
            Vector3 centre = repair != null ? repair.position : root.transform.position;
            GingerbreadBuildingSetup.MakeDoorPair(model.transform, fl, fr, $"B5_{map}_Front", "Front", centre);
            notes += ", door";
        }
        if (spin != null) { spin.gameObject.AddComponent<SpinPart>().EditorSetup(spin.InverseTransformDirection(root.transform.forward), PinwheelSpeed); notes += ", pinwheel"; }
        if (fx != null) { BuildBulbGlow(fx, dir); notes += ", bulb glow"; }
        if (stairsPos != null) notes += ", " + PlaceStairs(stairsPos, root.transform);
        string path = PrefabPath(map);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return $"{map}: {path} ({notes})";
    }

    private static Material Plain(string path, Color c, float metal, float gloss)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;   // 이미 있으면(S5에서 맵 재질로 바꿨을 수 있다) 그대로
        m = new Material(Shader.Find("Standard")) { color = c };
        m.SetFloat("_Metallic", metal); m.SetFloat("_Glossiness", gloss);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    private static void ToBox(Transform t)
    {
        var mf = t.GetComponent<MeshFilter>();
        Bounds b = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
        var box = t.gameObject.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size;
        Strip(t);
    }

    private static void ToMeshCollider(Transform t)
    {
        var mf = t.GetComponent<MeshFilter>();
        if (mf != null) t.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        Strip(t);
    }

    private static void Strip(Transform t)
    {
        var r = t.GetComponent<MeshRenderer>(); if (r != null) Object.DestroyImmediate(r);
        var f = t.GetComponent<MeshFilter>(); if (f != null) Object.DestroyImmediate(f);
        GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
    }

    private static void AddRoomLight(Transform t)
    {
        var l = t.gameObject.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, 0.86f, 0.66f); l.range = 11f; l.intensity = 1.4f; l.shadows = LightShadows.None;
    }

    // 전구: 빛무리(큰 부드러운 점, 숨 쉬듯) + 떠오르는 빛 알갱이 + Point Light. 항상 켜져 있고 가동되면 BulbGlowFx가 더 밝힌다.
    private static void BuildBulbGlow(Transform at, string dir)
    {
        var tex = ParticleFxKit.RadialTexture($"{dir}/FX_BulbDot.png", ParticleFxKit.Puff);
        var mat = ParticleFxKit.FadeMaterial($"{dir}/M_FX_BulbGlow.mat", tex);
        mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);   // 가산 혼합(빛)
        EditorUtility.SetDirty(mat);

        var halo = ParticleFxKit.NewSystem(at, "Halo", Vector3.zero, mat, 8);
        var m = halo.main; m.startLifetime = 2.4f; m.startSpeed = 0f; m.startSize = BulbRadius * 2.6f; m.startColor = new Color(1f, 0.86f, 0.45f, 0.35f);
        var e = halo.emission; e.rateOverTime = 2.5f;
        ParticleFxKit.FadeOut(halo, 1f, 0.6f);
        var sz = halo.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.85f, 1f, 1.1f));

        var motes = ParticleFxKit.NewSystem(at, "Motes", Vector3.zero, mat, 60);
        var mm = motes.main; mm.startLifetime = 3f; mm.startSpeed = 0.5f; mm.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.45f); mm.startColor = new Color(1f, 0.93f, 0.6f, 0.9f);
        mm.gravityModifier = -0.04f;
        var me = motes.emission; me.rateOverTime = 10f;
        var sh = motes.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = BulbRadius; sh.radiusThickness = 0.05f;
        ParticleFxKit.FadeOut(motes, 1f, 0.5f);

        var lgo = new GameObject("BulbLight"); lgo.transform.SetParent(at, false);
        var light = lgo.AddComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, 0.88f, 0.55f); light.range = 32f; light.intensity = 2.2f; light.shadows = LightShadows.None;

        Renderer glass = at.root.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name.EndsWith("_BulbGlass"));
        at.gameObject.AddComponent<BulbGlowFx>().EditorBind(halo, motes, light, glass);
    }

    // 계단: STAIRS_Pos(앞끝 가운데)에서 건물 뒤쪽으로 오르게. 프리팹은 로컬 0 → −Z 14.3 m로 뻗는다 — 높은 쪽이 뒤로 가게 돌린다.
    private static string PlaceStairs(Transform at, Transform root)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StairsPrefab);
        if (prefab == null) return "no stairs prefab";
        var s = (GameObject)PrefabUtility.InstantiatePrefab(prefab, at);
        s.transform.localPosition = Vector3.zero;
        s.transform.rotation = root.rotation;   // 앞 = 건물 정면(+Z)
        Vector3 back = -root.forward;
        // 높은 끝이 어느 쪽인지: 렌더러 꼭짓점 중 가장 높은 곳
        float best = float.MinValue; Vector3 top = s.transform.position;
        foreach (var mf in s.GetComponentsInChildren<MeshFilter>())
            foreach (var v in mf.sharedMesh.vertices) { Vector3 w = mf.transform.TransformPoint(v); if (w.y > best) { best = w.y; top = w; } }
        Vector3 along = top - at.position; along.y = 0f;
        if (Vector3.Dot(along, back) < 0f) { s.transform.Rotate(0f, 180f, 0f, Space.World); }
        // 앞끝이 STAIRS_Pos에 오게(돌리면 몸이 앞쪽으로 넘어가므로 뒤로 민다)
        Bounds b = new Bounds(s.transform.position, Vector3.zero); bool any = false;
        foreach (var r in s.GetComponentsInChildren<Renderer>()) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
        float frontEdge = Vector3.Dot(b.center - at.position, root.forward) + Vector3.Dot(b.extents, new Vector3(Mathf.Abs(root.forward.x), Mathf.Abs(root.forward.y), Mathf.Abs(root.forward.z)));
        s.transform.position -= root.forward * frontEdge;
        return $"stairs top {best - at.position.y:F2} m";
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
