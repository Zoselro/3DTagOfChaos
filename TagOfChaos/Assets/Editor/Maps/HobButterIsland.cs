using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// 천상의 빵집 네 번째 하늘 섬 = 버터 서브 맵(Request1009Plan.md §100.14·§100.15·§100.16 H1~H6). 맵 전체를 다시 만들지 않고(그동안 손으로 고친 것 보존)
// 이 섬만 더한다 — 섬·경사로·대포는 HeavenOfBakeryMapBuilder의 섬 하나 함수(BuildSlot·BuildRamp·BuildSkyCannon)를 그대로 쓴다.
// 내용(SubMap_Butter): 크림 바닥 + 버터 타일, 버터 공장(Building_Q5, FifthBuildingTool), 사용자 그림을 따른 소품 배치(ButterIslandAssets 27종),
// 상자 8·로켓 1·무지개 2 자리, 섬 몸체 테마(SubMapTheme). 판마다 네 섬이 섞인다(MapLayout 24가지).
public static class HobButterIsland
{
    public const int Slot = 3;
    public const string ContentName = "SubMap_Butter";
    public static readonly Vector3 BuildingLocal = new Vector3(0f, 0f, 9f);   // 다른 섬과 같다(−Z = 맵 가운데·경사로 쪽이 앞마당)

    // 소품 배치(서브 맵 로컬 x, z, 돌림) — 사용자 그림: 가운데 공장, 앞마당 길 양옆 판매대·통·포대·우유 통·수레·소, 공장 옆 탱크·풍차 탑·관,
    // 둘레 나무·꽃·깃발·가로등. 모두 섬 중심 44 m 안(밖은 섬마다 대포·착지 자리).
    private static readonly (string p, float x, float z, float yaw)[] Props =
    {
        ("BTR_BannerBlue", -4.6f, -8f, 180f), ("BTR_BannerYellow", 4.6f, -8f, 180f), ("BTR_BannerYellow", -4.6f, -40f, 180f), ("BTR_BannerBlue", 4.6f, -40f, 180f),
        ("BTR_LampGold", -4.3f, -16f, 0f), ("BTR_LampSilver", 4.3f, -16f, 0f), ("BTR_LampSilver", -4.3f, -28f, 0f), ("BTR_LampGold", 4.3f, -28f, 0f),
        ("BTR_LampGold", -4.3f, -50f, 0f), ("BTR_LampGold", 4.3f, -50f, 0f),
        ("BTR_MarketStall", -11f, -14f, 90f), ("BTR_MarketStall", 11f, -14f, -90f),
        ("BTR_ButterTub", -11.5f, -19.5f, 30f), ("BTR_Barrel", -13.5f, -10f, 0f), ("BTR_ButterBarrel", 12.5f, -19.5f, 0f), ("BTR_MilkCrate", 13.5f, -10f, -90f),
        ("BTR_CowSack", -16f, -16f, 70f), ("BTR_CowSack", -17.3f, -14.2f, 110f), ("BTR_CowSack", 16.5f, -15.5f, -80f),
        ("BTR_MilkCan", -9f, -24f, 0f), ("BTR_MilkCan", -8f, -25.6f, 40f), ("BTR_MilkCan", 9.5f, -24f, 0f),
        ("BTR_ButterCart", 8.5f, -31f, -60f), ("BTR_Cow", -18f, -31f, 40f), ("BTR_Cow", 20f, -34f, -150f),
        ("BTR_ButterPedestal", -10f, -46f, 90f), ("BTR_ButterSplash", 7f, -44f, 0f), ("BTR_ButterSplash", -7.5f, -53f, 60f),
        ("BTR_MilkCarton", 10f, -46f, -30f), ("BTR_MilkCarton", 11f, -47f, 10f), ("BTR_MilkCarton", -12.5f, -27f, 60f),
        ("BTR_Tank", -23f, 6f, 90f), ("BTR_Tank", 23f, 8f, -90f), ("BTR_WindmillTower", 24f, -6f, 180f),
        ("BTR_PipeElbow", -19.5f, 13f, 90f), ("BTR_PipeStraight", -18.5f, 0f, 0f), ("BTR_PipeT", 18.5f, 14f, -90f),
        ("BTR_ValveWheel", -17f, -3.5f, 90f), ("BTR_Gauge", 17f, -2f, -90f),
        ("BTR_FlowerPlanter", -9f, -5f, 180f), ("BTR_FlowerPlanter", 9f, -5f, 180f),
        ("BTR_FlowerBush", -7f, -34f, 0f), ("BTR_FlowerBush", 7f, -36f, 0f), ("BTR_FlowerBush", -14f, -40f, 0f), ("BTR_FlowerBush", 14f, -40f, 0f),
        ("BTR_FlowerBush", -25f, -15f, 0f), ("BTR_FlowerBush", 26f, -18f, 0f), ("BTR_FlowerBush", -28f, 18f, 0f), ("BTR_FlowerBush", 28f, 20f, 0f),
        ("BTR_FenceWheel", -5.6f, -58f, 0f), ("BTR_FenceWheel", 5.6f, -58f, 0f),
        ("BTR_FenceWood", -21.2f, -27.6f, 0f), ("BTR_FenceWood", -23.4f, -29.8f, 90f), ("BTR_FenceWood", -23.4f, -32.0f, 90f), ("BTR_FenceWood", -21.2f, -34.2f, 0f),
        ("BTR_FenceWood", 22.8f, -30.2f, 0f), ("BTR_FenceWood", 25.0f, -32.4f, 90f), ("BTR_FenceWood", 25.0f, -34.6f, 90f), ("BTR_FenceWood", 22.8f, -36.8f, 0f),
        ("HOB_Tree_Round", -30f, -8f, 0f), ("HOB_Tree_Round", 30f, -10f, 40f), ("HOB_Tree_Round", -26f, 26f, 80f), ("HOB_Tree_Round", 26f, 28f, 120f),
        ("HOB_Tree_Round", 0f, 34f, 160f), ("HOB_Tree_Round", -33f, 10f, 200f), ("HOB_Tree_Round", 33f, 12f, 240f),
    };
    private static readonly Vector2[] Chests = { new Vector2(-20f, -22f), new Vector2(20f, -22f), new Vector2(-30f, 0f), new Vector2(31f, -2f), new Vector2(-14f, 25f), new Vector2(14f, 26f), new Vector2(-7f, -36f), new Vector2(7f, -21f) };
    private static readonly Vector2 Rocket = new Vector2(-22f, -38f);
    private static readonly Vector2[] Rainbows = { new Vector2(24f, -28f), new Vector2(-28f, 30f) };
    // 섬 몸체(HOB_Plateau_Sky68 부분 메시) 테마: 버터·크림
    private static readonly Dictionary<string, string> Theme = new Dictionary<string, string> {
        { "RockDark", "Wafer" }, { "Grass", "Cream" }, { "Rock", "Cream" }, { "Moss", "Icing" }, { "Foliage", "Cream" },
        { "Frosting", "White" }, { "Seed", "Wafer" }, { "Glaze", "Glaze" }, { "Sprinkle1", "Sprinkle2" } };

    [MenuItem("Tools/TagOfChaos/Maps/Heaven Of Bakery/Butter Island/2. Add Butter Island To Scene")]
    public static void Menu()
    {
        Scene scene = EditorSceneManager.OpenScene("Assets/Scenes/Maps/HeavenOfBakery.unity", OpenSceneMode.Single);
        Debug.Log(AddToScene(scene));
        EditorSceneManager.SaveScene(scene);
    }

    public static string AddToScene(Scene scene)
    {
        Transform map = scene.GetRootGameObjects().First(g => g.name == "Map").transform;
        Transform ground = map.Find("Ground");
        Transform slots = ground.Find("Slots"), ramps = ground.Find("Ramps"), cannons = ground.Find("SkyCannons"), subMaps = map.Find("SubMaps");
        string sName = HeavenOfBakeryMapBuilder.Slots[Slot].name.Substring(8);   // "S"
        // 다시 실행: 이 섬 것만 지운다
        foreach (Transform t in new[] { slots.Find("SubSlot_" + sName), slots.Find("Plateau_" + sName), ramps.Find("Ramp_" + sName), subMaps.Find(ContentName) }) if (t != null) Object.DestroyImmediate(t.gameObject);
        foreach (Transform t in cannons.Cast<Transform>().Where(t => CannonIdOf(t.name) >= 6).ToList()) Object.DestroyImmediate(t.gameObject);   // 버터 섬이 낀 대포·착지(6~11)
        RemoveChests(scene);

        // H1·H2: 섬·경사로·대포(섬 하나 함수 재사용)
        Transform slot = HeavenOfBakeryMapBuilder.BuildSlot(slots, Slot);
        HeavenOfBakeryMapBuilder.BuildRamp(ramps, Slot);
        int guns = 0;
        for (int t = 0; t < 3; t++) { if (HeavenOfBakeryMapBuilder.BuildSkyCannon(cannons, Slot, t) != null) guns++; if (HeavenOfBakeryMapBuilder.BuildSkyCannon(cannons, t, Slot) != null) guns++; }

        // H3: 내용
        var content = new GameObject(ContentName).transform;
        content.SetParent(subMaps, false);
        content.SetPositionAndRotation(slot.position, slot.rotation);
        HeavenOfBakeryMapBuilder.SubGround(content, "Butter", "Cream", 0f);
        Physics.SyncTransforms();
        Vector3 b = content.TransformPoint(BuildingLocal);
        string building = FifthBuildingTool.Add(scene, "HeavenOfBakery", new Vector2(b.x, b.z), slot.position.y, new PrefabKind(MeshyBuildingSetup.PrefabPath("HeavenOfBakery"), 16f), HeavenOfBakeryMapBuilder.Group(content, "Buildings"));
        Transform q5 = content.GetComponentsInChildren<QuadrantBuilding>(true).FirstOrDefault()?.transform;
        if (q5 != null) HeavenOfBakeryMapBuilder.UpdateBuildingRect(content, q5.gameObject, true);
        HeavenOfBakeryMapBuilder.BuildingRect = Rect.MinMaxRect(-16f, -4f, 16f, 23f);
        int tiles = HeavenOfBakeryMapBuilder.BuildTileFloor(content, "Butter");
        int props = PlaceProps(content);
        string markers = PlaceMarkers(scene, content);
        Theme_(content);

        // H4: 섞기 4자리
        string layout = BindLayout(slots, subMaps);
        // 대포 모습 12종
        GameObject[] skins = P91CannonSetup.LoadPrefabs();
        string skin = skins.All(x => x != null) ? P91CannonSetup.AttachSkins(skins) : "cannon skins missing";
        // 마녀: 6시에 섬이 생겨 30°(밀·초콜릿 사이)로
        Transform witch = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).FirstOrDefault(t => t.name == "WITCH_Anchor");
        if (witch != null) { float r = new Vector2(witch.position.x, witch.position.z).magnitude; witch.position = RoundMapKit.Polar(r, HeavenOfBakeryMapBuilder.WitchDeg) + Vector3.up * witch.position.y; }
        int cleared = witch != null ? ClearWitchPath(scene, map, witch.position) : 0;
        // 재료 제단(§100.18)
        string altar = MaterialAltarSetup.Place(scene, "HeavenOfBakery");
        string mouth = HobRampMouth.Open(scene); // Request1127 6부 G6: 이 섬 경사로가 본섬에 닿는 입구의 울타리 충돌을 연다
        string nav = "decoy " + DecoyNavMeshBaker.BakeScene(scene) + " | giant " + GiantNavMeshBaker.BakeScene(scene, null);
        EditorSceneManager.MarkSceneDirty(scene);
        return $"[ButterIsland] slot {slot.position}, witch path cleared {cleared}, cannons +{guns}, tiles {tiles}, props {props}, {markers}, {layout}, {skin}, {altar} | {building} | {mouth} | {nav}";
    }

    // 마녀가 걸어오는 길(새 방향) 위의 먼 배경 소품(구름 등)을 길 밖으로 비켜 놓는다(맵 가운데 둘레로 15°씩 돌림)
    public static int ClearWitchPath(Scene scene, Transform map, Vector3 witchPos)
    {
        if (!WitchPath.TryGetGroundRect(scene, out Rect ground)) return 0;
        var center = new Vector3(ground.center.x, 0f, ground.center.y);
        Vector3 outward = WitchPath.OutwardDirection(center, witchPos);
        Transform backdrop = map.Find(WitchBackdropBuilder.RootName);
        if (backdrop == null) return 0;
        int n = 0;
        foreach (Transform prop in backdrop.Cast<Transform>().Where(t => t.name != "FarGround"))
        {
            int k = 0;
            while (WitchBackdropBuilder.OnWitchPath(prop.position, center, outward, WitchBackdropBuilder.PathHalfWidth) && k++ < 24)
                prop.position = center + Quaternion.Euler(0f, 15f, 0f) * (prop.position - center);
            if (k > 0) n++;
        }
        return n;
    }

    private static int CannonIdOf(string name)
    {
        string[] parts = name.Split('_');
        return parts.Length > 1 && (parts[0] == "SkyCannon" || parts[0] == "SkyLanding") && int.TryParse(parts[1], out int id) ? id : -1;
    }

    private static int PlaceProps(Transform content)
    {
        Transform env = HeavenOfBakeryMapBuilder.Group(HeavenOfBakeryMapBuilder.Group(content, "Environment"), "Butter_Decor");
        int n = 0;
        foreach (var (p, x, z, yaw) in Props)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p.StartsWith("BTR_") ? ButterIslandAssets.PrefabPath(p.Substring(4)) : $"{HobPrefabBuilder.PrefabDir}/{p}.prefab");
            if (asset == null) continue;
            var g = (GameObject)PrefabUtility.InstantiatePrefab(asset, env);
            g.transform.SetPositionAndRotation(content.TransformPoint(new Vector3(x, HeavenOfBakeryMapBuilder.SubGroundLift, z)), content.rotation * Quaternion.Euler(0f, yaw, 0f));
            n++;
        }
        return n;
    }

    // 상자 8(다른 섬 상자를 본떠서)·로켓 1·무지개 2 — EscapeManager 목록 끝에 붙인다
    private static string PlaceMarkers(Scene scene, Transform content)
    {
        var manager = Object.FindFirstObjectByType<EscapeManager>();
        var so = new SerializedObject(manager);
        SerializedProperty chests = so.FindProperty("chestAnchors"), rockets = so.FindProperty("rocketAnchors"), rainbows = so.FindProperty("rainbowAnchors");
        Transform sample = Object.FindObjectsByType<MaterialChest>(FindObjectsInactive.Include, FindObjectsSortMode.None).Select(c => c.transform).FirstOrDefault(t => t.name.StartsWith("CHEST_Slot_"));
        Transform chestGroup = HeavenOfBakeryMapBuilder.Group(content, "Chests"), markerGroup = HeavenOfBakeryMapBuilder.Group(content, "Markers");
        Vector3 center = Vector3.zero;
        int start = chests.arraySize;
        for (int i = 0; i < Chests.Length && sample != null; i++)
        {
            Vector3 p = content.TransformPoint(new Vector3(Chests[i].x, HeavenOfBakeryMapBuilder.SubGroundLift, Chests[i].y));
            var c = Object.Instantiate(sample.gameObject, chestGroup).transform;
            c.name = $"CHEST_Slot_{start + i:00}";
            Vector3 face = center - p; face.y = 0f;
            c.SetPositionAndRotation(p, Quaternion.LookRotation(face.normalized));
            chests.arraySize++; chests.GetArrayElementAtIndex(chests.arraySize - 1).objectReferenceValue = c;
        }
        Transform AddSpot(string name, Vector2 l)
        {
            var t = new GameObject(name).transform; t.SetParent(markerGroup, false);
            Vector3 p = content.TransformPoint(new Vector3(l.x, HeavenOfBakeryMapBuilder.SubGroundLift, l.y));
            Vector3 face = center - p; face.y = 0f;
            t.SetPositionAndRotation(p, Quaternion.LookRotation(face.normalized));
            return t;
        }
        rockets.arraySize++; rockets.GetArrayElementAtIndex(rockets.arraySize - 1).objectReferenceValue = AddSpot($"RocketSpawn_{rockets.arraySize - 1:00}", Rocket);
        foreach (Vector2 r in Rainbows) { rainbows.arraySize++; rainbows.GetArrayElementAtIndex(rainbows.arraySize - 1).objectReferenceValue = AddSpot($"RainbowSpawn_{rainbows.arraySize - 1:00}", r); }
        so.ApplyModifiedPropertiesWithoutUndo();
        return $"chests {chests.arraySize} (+{Chests.Length}), rockets {rockets.arraySize}, rainbows {rainbows.arraySize}";
    }

    // 다시 실행할 때: 이 섬 상자·자리를 목록에서 빼고 지운다(SubMap_Butter는 이미 지워졌으므로 빈 칸만 정리)
    private static void RemoveChests(Scene scene)
    {
        var manager = Object.FindFirstObjectByType<EscapeManager>();
        if (manager == null) return;
        var so = new SerializedObject(manager);
        foreach (string pn in new[] { "chestAnchors", "rocketAnchors", "rainbowAnchors" })
        {
            SerializedProperty list = so.FindProperty(pn);
            for (int i = list.arraySize - 1; i >= 0; i--)
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == null) list.DeleteArrayElementAtIndex(i);
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void Theme_(Transform content)
    {
        var plateau = GameObject.Find("Plateau_" + HeavenOfBakeryMapBuilder.Slots[Slot].name.Substring(8));
        Renderer pr = plateau != null ? plateau.GetComponentInChildren<Renderer>() : null;
        if (pr == null) return;
        string[] slotsNames = pr.sharedMaterials.Select(m => m != null ? m.name.Replace("HOBHQ_", "") : "").ToArray();
        var theme = content.gameObject.AddComponent<SubMapTheme>();
        theme.EditorSetMaterials(slotsNames.Select(n => HobHQBuilder.MaterialFor(Theme.TryGetValue(n, out string m) ? m : n)).ToArray());
        theme.ApplyTo(plateau.transform.Find("Model") ?? plateau.transform);
    }

    private static string BindLayout(Transform slots, Transform subMaps)
    {
        var mlr = Object.FindFirstObjectByType<MapLayoutRandomizer>();
        if (mlr == null) return "no MapLayoutRandomizer";
        var so = new SerializedObject(mlr);
        string[] slotNames = HeavenOfBakeryMapBuilder.Slots.Select(s => s.name).ToArray();
        void Fill(string prop, System.Func<int, Transform> get)
        {
            SerializedProperty p = so.FindProperty(prop); p.arraySize = slotNames.Length;
            for (int i = 0; i < slotNames.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = get(i);
        }
        Fill("subSlots", i => slots.Find(slotNames[i]));
        Fill("subContents", i => subMaps.Find(HeavenOfBakeryMapBuilder.SubMapNames[i]));
        Fill("plateauModels", i => { Transform p = slots.Find(slotNames[i].Replace("SubSlot_", "Plateau_")); return p != null ? (p.Find("Model") ?? p) : null; });
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(mlr);
        return $"layout slots {so.FindProperty("subSlots").arraySize}";
    }
}
