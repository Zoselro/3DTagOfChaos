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
        notes += ", " + FifthBuildingReshape.Apply(root.transform, map);   // Request1206: 문 통로 끝 판·문지방, 계단 뒤로·실내 동쪽(계단 있는 B5)
        string path = PrefabPath(map);
        notes += KeepGeneratedShell(root.transform, path);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        return $"{map}: {path} ({notes})";
    }

    // 겉 충돌(COL_B5_*_Shell)은 FBX에서 다시 만들면 원본 메시가 된다. 예전 프리팹이 Generated의 손본 사본(문 구멍 _DoorCut·_DoorOpen, 카니발 _StairsOff 등
    // — 그때그때 메뉴·일회성 작업으로 만든 것)을 쓰고 있었으면 그 사본을 그대로 이어 쓴다(Request1206 에디터 단계: 다시 만들기로 사본이 빠져
    // 초콜릿 B5에 쿠키가 못 들어갔다).
    private static string KeepGeneratedShell(Transform root, string prefabPath)
    {
        var old = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (old == null) return "";
        int kept = 0;
        foreach (MeshCollider prev in old.GetComponentsInChildren<MeshCollider>(true))
        {
            if (!prev.name.StartsWith("COL_B5_") || !prev.name.EndsWith("_Shell") || prev.sharedMesh == null) continue;
            if (!AssetDatabase.GetAssetPath(prev.sharedMesh).StartsWith(ShellCutFolder + "/")) continue;
            MeshCollider now = root.GetComponentsInChildren<MeshCollider>(true).FirstOrDefault(c => c.name == prev.name);
            if (now == null) continue;
            now.sharedMesh = prev.sharedMesh;
            kept++;
        }
        return kept > 0 ? $", kept generated shell collider x{kept}" : "";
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

    // 겉 충돌(COL_B5_*_Shell, 줄인 사본)의 문 구멍이 실제 문보다 훨씬 낮아(문지방 위 1.44 m) 키 2 m 캡슐 머리가 문틀에 걸렸다(사용자 보고, 버터 공장).
    // 닫힌 문짝 충돌체(Leaf_L·R)가 차지하는 부피를 문 앞뒤로 DoorDepth만큼 늘린 상자 안에 무게중심이 있는 껍데기 삼각형을 지운 사본을 쓴다(원본 메시는 그대로).
    public const float DoorDepth = 1.2f;
    public const string ShellCutFolder = "Assets/09. Environment/Escape/Models/Buildings/Generated";

    public static int CutShellDoorway(MeshCollider shell, Bounds doorWorld)
    {
        Mesh src = shell.sharedMesh;
        if (src == null) return 0;
        string basePath = AssetDatabase.GetAssetPath(src);
        if (src.name.EndsWith("_DoorCut"))
        {
            var orig = AssetDatabase.LoadAllAssetsAtPath(basePath).OfType<Mesh>().FirstOrDefault(m => m.name == src.name.Replace("_DoorCut", ""));
            if (orig == null)
                foreach (string g in AssetDatabase.FindAssets(src.name.Replace("_DoorCut", "") + " t:Mesh"))
                {
                    orig = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)).OfType<Mesh>().FirstOrDefault(m => m.name == src.name.Replace("_DoorCut", ""));
                    if (orig != null) break;
                }
            if (orig != null) src = orig;
        }
        Matrix4x4 m2w = shell.transform.localToWorldMatrix;
        Vector3[] v = src.vertices;
        Mesh cut = Object.Instantiate(src);
        cut.name = src.name + "_DoorCut";
        int removed = 0;
        for (int sub = 0; sub < src.subMeshCount; sub++)
        {
            int[] t = src.GetTriangles(sub);
            var keep = new List<int>(t.Length);
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 c = (m2w.MultiplyPoint3x4(v[t[i]]) + m2w.MultiplyPoint3x4(v[t[i + 1]]) + m2w.MultiplyPoint3x4(v[t[i + 2]])) / 3f;
                if (doorWorld.Contains(c)) { removed++; continue; }
                keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]);
            }
            cut.SetTriangles(keep, sub);
        }
        cut.RecalculateBounds();
        if (!AssetDatabase.IsValidFolder(ShellCutFolder)) AssetDatabase.CreateFolder("Assets/09. Environment/Escape/Models/Buildings", "Generated");
        string path = $"{ShellCutFolder}/{cut.name}.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(cut, path);
        shell.sharedMesh = cut;
        return removed;
    }

    // 문짝(InteractableDoor 아래 Leaf_*) 닫힌 자세의 충돌체 경계 → 문 구멍 상자(문지방 바로 위부터, 앞뒤 DoorDepth)
    public static bool DoorwayBounds(Transform building, out Bounds b)
    {
        b = default; bool any = false;
        foreach (InteractableDoor d in building.GetComponentsInChildren<InteractableDoor>(true))
            foreach (Collider c in d.GetComponentsInChildren<Collider>(true))
                if (c.name.StartsWith("Leaf_")) { if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds); }
        if (!any) return false;
        Vector3 e = b.extents;
        // 얇은 축(문 두께 방향)만 늘린다
        if (e.x < e.z) e.x = DoorDepth; else e.z = DoorDepth;
        b.extents = e + new Vector3(0f, 0.05f, 0f);
        return true;
    }

    [MenuItem("Tools/TagOfChaos/Maps/Fifth Buildings: Ramp Meets Door Sill")]
    public static void MeetLandingMenu() => Debug.Log(MeetLandingAll());

    // 세 맵 씬의 5번째 건물(맵에 풀어 놓은 사본)마다 경사판 끝을 문지방에 맞춘다
    public static string MeetLandingAll()
    {
        var report = new List<string>();
        foreach (string map in Maps)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            Physics.SyncTransforms();
            foreach (BoxCollider box in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BoxCollider>(true)).Where(c => c.name.StartsWith("COL_BOX_") && c.name.EndsWith("_Ramp")))
            {
                float extra = TrimSillLip(box);
                report.Add($"{map}/{box.name} −{extra:F2} m");
                if (extra > 0f) EditorUtility.SetDirty(box);
            }
            foreach (MeshCollider shell in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MeshCollider>(true)).Where(c => c.name.StartsWith("COL_B5_") && c.name.EndsWith("_Shell")))
            {
                Transform building = shell.transform.parent;
                while (building != null && building.GetComponentInChildren<InteractableDoor>(true) == null) building = building.parent;
                if (building != null && DoorwayBounds(building, out Bounds door))
                    report.Add($"{map}/{shell.name} door cut {CutShellDoorway(shell, door)} tris");
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        return "[MeshyBuildingSetup] sill lip trimmed: " + string.Join(", ", report);
    }

    // 5번째 건물 문 앞 경사판(COL_BOX_*_Ramp)과 문지방 상자: 경사판은 문지방 윗면 높이에 닿지만, 문지방 상자 앞면이 그 만나는 곳보다
    // 0.5 m 바깥(경사판 위)으로 나와 경사판 위에 0.2 m 턱이 생겨 캡슐이 걸려 못 들어갔다(사용자 보고, 버터 공장).
    // 경사판 높은 끝(= 문지방 높이에 닿는 곳)보다 바깥으로 나온 같은 높이(±5 cm)의 상자 앞면을 그 자리까지 당긴다. 돌려준 값 = 줄인 길이 합(m).
    public static float TrimSillLip(BoxCollider ramp)
    {
        Transform t = ramp.transform;
        float half = ramp.size.z / 2f;
        Vector3 a = t.TransformPoint(ramp.center + new Vector3(0f, ramp.size.y / 2f, half)), b = t.TransformPoint(ramp.center + new Vector3(0f, ramp.size.y / 2f, -half));
        Vector3 high = a.y >= b.y ? a : b, low = a.y >= b.y ? b : a;
        Vector3 down = new Vector3(low.x - high.x, 0f, low.z - high.z).normalized;   // 경사판 아래쪽(바깥) 방향
        float width = ramp.size.x * t.lossyScale.x / 2f;
        Vector3 side = Vector3.Cross(Vector3.up, down);
        float total = 0f;
        Transform root = t.root;
        foreach (BoxCollider box in root.GetComponentsInChildren<BoxCollider>(true))
        {
            if (box == ramp) continue;
            Bounds wb = box.bounds;
            if (Mathf.Abs(wb.max.y - high.y) > 0.05f) continue;                         // 문지방(경사판 끝 높이와 같은 윗면)
            if (Mathf.Abs(Vector3.Dot(wb.center - high, side)) > width + wb.extents.magnitude) continue;
            // 상자 축 중 아래쪽 방향과 가장 나란한 축
            Transform bt = box.transform;
            Vector3[] axes = { bt.right, bt.up, bt.forward };
            int k = 0; float best = 0f;
            for (int i = 0; i < 3; i++) { float d = Mathf.Abs(Vector3.Dot(axes[i], down)); if (d > best) { best = d; k = i; } }
            if (best < 0.95f) continue;
            float sgn = Mathf.Sign(Vector3.Dot(axes[k], down));
            float scale = k == 0 ? bt.lossyScale.x : k == 1 ? bt.lossyScale.y : bt.lossyScale.z;
            float halfLen = box.size[k] * scale / 2f;
            Vector3 faceWorld = bt.TransformPoint(box.center) + axes[k] * sgn * halfLen;       // 바깥쪽 앞면
            float over = Vector3.Dot(faceWorld - high, down);                                   // 만나는 곳보다 바깥으로 나온 길이
            if (over <= 0.01f || over > 2f * halfLen) continue;
            Vector3 size = box.size, center = box.center;
            size[k] -= over / scale;
            center[k] -= sgn * over / 2f / scale;
            box.size = size; box.center = center;
            total += over;
        }
        return total;
    }

    // 5번째 건물 문 앞 경사판 두 가지(초콜릿 공장 통과성 검사, Request1202):
    //  (1) 셸 계단 턱 모서리가 경사판 윗면보다 0.1~0.2 m 솟아 넓은 몸(반경 0.6 m)·괴물이 걸렸다 → 그런 건물만 경사판 윗면을 RampLift m 올린다(LiftRamp).
    //  (2) 경사판 양옆 셸 난간 윗면(경사판보다 0.6~1.8 m 위, 폭 1.5 m)에 쿠키가 올라서 괴물 손을 피했다 → 난간 윗면을 덮는
    //      보이지 않는 막이(COL_RampSideGuard_L·R, 난간 꼭대기 + SideGuardHeight m — ClimbableStairs 난간과 같은 높이)를 세운다. 다시 돌리면 지우고 다시 만든다.
    //  빵집(HeavenOfBakery)은 이 메뉴 뒤에 5번째 건물(Building_Q5)의 받침대 채움(HobPlinthFill)을 다시 만든다 — 올린 경사판 옆 막이와의 좁은 홈·문지방 채움 판 밑 칸이
    //  RampFlanks·Sunk로 잡힌다(Request103Tests.HobPlinths_NoSunkCellsLeft_AndGapsClosed).
    public const float RampLift = 0.2f;
    public const float SideGuardHeight = 4f;
    public const string SideGuardPrefix = "COL_RampSideGuard_";
    private const float CheekMinRise = 0.3f;   // 경사판 면보다 이만큼 높은 걷는 면 = 난간 윗면
    private const float CheekScan = 3f;        // 경사판 가장자리에서 바깥으로 훑는 폭(m)
    private const float CheekStart = 2f;       // 난간은 가장자리에서 이 안에서 시작해야 한다
    private const float CheekStep = 0.25f;

    [MenuItem("Tools/TagOfChaos/Maps/Fifth Buildings: Ramp Lift & Side Guards")]
    public static void RampGuardMenu() => Debug.Log(RampGuardAll());

    public static string RampGuardAll()
    {
        var report = new List<string>();
        foreach (string map in Maps)
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            Physics.SyncTransforms();
            foreach (BoxCollider ramp in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BoxCollider>(true)).Where(c => c.name.StartsWith("COL_BOX_") && c.name.EndsWith("_Ramp")).ToArray())
            {
                int guards = GuardRampSides(ramp);   // 이미 올린 경사판은 올리기 전 자리 기준으로 잰다(첫 실행과 같은 막이)
                float lift = LiftRamp(ramp);
                report.Add($"{map}/{ramp.name} lift {lift:F2} m, side guards {guards}");
            }
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }
        return "[MeshyBuildingSetup] ramp: " + string.Join(", ", report);
    }

    // 경사판 윗면의 높은 끝·낮은 끝(가운데 줄)
    private static void RampEnds(BoxCollider ramp, out Vector3 high, out Vector3 low)
    {
        Transform t = ramp.transform;
        Vector3 a = t.TransformPoint(ramp.center + new Vector3(0f, ramp.size.y / 2f, ramp.size.z / 2f));
        Vector3 b = t.TransformPoint(ramp.center + new Vector3(0f, ramp.size.y / 2f, -ramp.size.z / 2f));
        high = a.y >= b.y ? a : b;
        low = a.y >= b.y ? b : a;
    }

    // 돌려준 값 = 올린 높이(m). 셸이 경사판 윗면 위 ShellProbeLow~ShellProbeHigh m 사이로 솟아 있을 때만 올린다(다시 돌리면 이미 덮여 그대로).
    // 경사판을 바깥(낮은 쪽)으로 RampLift / tan(경사) m 옮긴다 = 윗면이 RampLift m 올라가고, 높은 끝은 문지방 높이 그대로, 발은 땅에 닿는다.
    // 높은 끝과 문지방 앞면 사이에 생기는 틈(0.3~0.5 m, 아래는 1 m 가까운 홈)은 문지방 높이의 채움 판(COL_RampSillFill)으로 메운다. 문 구멍 안으로는 들어가지 않는다.
    private const float ShellProbeLow = 0.05f, ShellProbeHigh = 0.15f, ShellProbeEnd = 0.3f, ShellProbeSide = 0.2f;
    public const string SillFillName = "COL_RampSillFill";
    private const float SillFillThickness = 0.3f, SillFillOverlap = 0.05f;

    public static float LiftRamp(BoxCollider ramp)
    {
        if (LiftedGap(ramp) > 0f) return 0f;   // 이미 올렸다(채움 판이 있다) — 두 번 올리지 않는다
        RampEnds(ramp, out Vector3 high, out Vector3 low);
        float rise = high.y - low.y;
        Vector3 down = new Vector3(low.x - high.x, 0f, low.z - high.z);
        float run = down.magnitude;
        if (rise < 0.1f || run < 0.1f || !ShellAboveRamp(ramp)) return 0f;
        Transform t = ramp.transform;
        down /= run;
        float gap = RampLift * run / rise;
        ramp.center += t.InverseTransformVector(down * gap);
        EditorUtility.SetDirty(ramp);
        Transform old = t.parent.Find(SillFillName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var fill = new GameObject(SillFillName);
        fill.layer = ramp.gameObject.layer;
        fill.transform.SetParent(t.parent, false);
        fill.transform.position = high + down * ((gap - SillFillOverlap) / 2f) - Vector3.up * (SillFillThickness / 2f);
        fill.transform.rotation = Quaternion.LookRotation(-down, Vector3.up);
        Vector3 ls = fill.transform.lossyScale;
        fill.AddComponent<BoxCollider>().size = new Vector3(ramp.size.x * t.lossyScale.x / ls.x, SillFillThickness / ls.y, (gap + SillFillOverlap) / ls.z);
        GameObjectUtility.SetStaticEditorFlags(fill, StaticEditorFlags.BatchingStatic);
        Physics.SyncTransforms();
        return RampLift;
    }

    // 이미 올린 경사판이면 바깥으로 옮긴 거리(m) = 채움 판 길이 − 겹침, 아니면 0
    public static float LiftedGap(BoxCollider ramp)
    {
        Transform fill = ramp.transform.parent != null ? ramp.transform.parent.Find(SillFillName) : null;
        BoxCollider box = fill != null ? fill.GetComponent<BoxCollider>() : null;
        return box != null ? Mathf.Max(0f, box.size.z * fill.lossyScale.z - SillFillOverlap) : 0f;
    }

    // 경사판 윗면 바로 위 얇은 판 안에 셸(COL_B5_*_Shell) 충돌체가 있는지(계단 턱 모서리가 경사판 위로 솟음)
    public static bool ShellAboveRamp(BoxCollider ramp)
    {
        Transform t = ramp.transform;
        Vector3 ls = t.lossyScale;
        float thick = (ShellProbeHigh - ShellProbeLow) / 2f;
        Vector3 centre = t.TransformPoint(ramp.center + new Vector3(0f, ramp.size.y / 2f, 0f)) + t.up * (ShellProbeLow + thick);
        var half = new Vector3(ramp.size.x * ls.x / 2f - ShellProbeSide, thick, ramp.size.z * ls.z / 2f - ShellProbeEnd);
        if (half.x <= 0f || half.z <= 0f) return false;
        foreach (Collider c in Physics.OverlapBox(centre, half, t.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (c != ramp && c.name.StartsWith("COL_B5_") && c.name.EndsWith("_Shell")) return true;
        return false;
    }

    // 양옆 난간 윗면을 덮는 막이를 다시 만든다. 돌려준 값 = 만든 막이 수.
    public static int GuardRampSides(BoxCollider ramp)
    {
        Transform parent = ramp.transform.parent;
        foreach (Transform old in parent.Cast<Transform>().Where(c => c.name.StartsWith(SideGuardPrefix)).ToArray()) Object.DestroyImmediate(old.gameObject);
        Physics.SyncTransforms();
        RampEnds(ramp, out Vector3 high, out Vector3 low);
        Vector3 down = new Vector3(low.x - high.x, 0f, low.z - high.z);
        float run = down.magnitude;
        if (run < 0.5f) return 0;
        down /= run;
        float gap = LiftedGap(ramp);   // 올리기는 수평으로 바깥 이동이라 되돌리면 올리기 전 높은 끝(문지방)·낮은 끝이 된다
        high -= down * gap; low -= down * gap;
        Vector3 side = Vector3.Cross(Vector3.up, down);
        float half = ramp.size.x * ramp.transform.lossyScale.x / 2f;
        int made = 0;
        foreach (float sign in new[] { -1f, 1f })
        {
            float sMin = float.MaxValue, sMax = float.MinValue, uMin = float.MaxValue, uMax = float.MinValue, top = float.MinValue;
            for (float u = 0f; u <= run; u += CheekStep)
            {
                float plane = Mathf.Lerp(high.y, low.y, u / run);
                bool inBand = false;
                for (float s = half + CheekStep / 2f; s <= half + CheekScan; s += CheekStep)
                {
                    Vector3 p = high + down * u + side * (sign * s);
                    float y = TopWalkable(p, high.y + 2.5f, ramp);
                    bool cheek = y > plane + CheekMinRise && y > low.y + 0.5f;
                    if (!cheek) { if (inBand || s > half + CheekStart) break; continue; }
                    inBand = true;
                    sMin = Mathf.Min(sMin, s); sMax = Mathf.Max(sMax, s);
                    uMin = Mathf.Min(uMin, u); uMax = Mathf.Max(uMax, u);
                    top = Mathf.Max(top, y);
                }
            }
            if (sMax < sMin) continue;
            float inner = Mathf.Max(half, sMin - CheekStep / 2f), outer = sMax + CheekStep / 2f;
            float near = uMin - CheekStep / 2f, far = uMax + CheekStep / 2f;
            float bottom = low.y, height = top + SideGuardHeight - bottom;
            var g = new GameObject(SideGuardPrefix + (sign < 0f ? "L" : "R"));
            g.layer = ramp.gameObject.layer;
            g.transform.SetParent(parent, false);
            g.transform.position = high + down * ((near + far) / 2f) + side * (sign * (inner + outer) / 2f) + Vector3.up * (bottom - high.y + height / 2f);
            g.transform.rotation = Quaternion.LookRotation(-down, Vector3.up);
            Vector3 ls = g.transform.lossyScale;
            g.AddComponent<BoxCollider>().size = new Vector3((outer - inner) / ls.x, height / ls.y, (far - near) / ls.z);
            GameObjectUtility.SetStaticEditorFlags(g, StaticEditorFlags.BatchingStatic);
            made++;
            int open = 0;   // 막이 사각형 안의 낮은 빈 땅(난간이 아닌 곳) — 막이가 길을 막는지 사람이 보게 알린다
            for (float u = near; u <= far; u += CheekStep)
                for (float s = inner; s <= outer; s += CheekStep)
                    if (TopWalkable(high + down * u + side * (sign * s), high.y + 2.5f, ramp) <= low.y + 0.5f) open++;
            if (open > 0) Debug.LogWarning($"[MeshyBuildingSetup] {g.name} on {ramp.name}: {open} low open ground samples inside the guard box");
        }
        return made;
    }

    // 위에서 내려 쏴 limit 아래에서 가장 높은 걷는 면(경사판 자신·막이 제외), 없으면 음의 무한
    private static float TopWalkable(Vector3 p, float limit, Collider ignore)
    {
        float best = float.NegativeInfinity;
        foreach (RaycastHit h in Physics.RaycastAll(new Vector3(p.x, limit + 5f, p.z), Vector3.down, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (h.collider != ignore && !h.collider.name.StartsWith(SideGuardPrefix) && h.normal.y >= 0.7f && h.point.y < limit && h.point.y > best) best = h.point.y;
        return best;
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
