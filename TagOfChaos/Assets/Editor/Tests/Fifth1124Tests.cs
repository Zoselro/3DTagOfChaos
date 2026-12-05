using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Request1009Plan.md §100 — 5번째 재료 건물(맵마다 종류), 재료 제단, 보라 룬, 버터 섬·하늘 대포 12, 거대 괴물 규칙.
public class Fifth1124Tests
{
    private static readonly string[] Maps = { "CandyForest", "GingerbreadVillage", "ChocolateFactory", "CursedCandyCarnival", "HeavenOfBakery" };

    [TestCaseSource(nameof(Maps))]
    public void EveryMaterialBuilding_HasAnAltarAndNoOldSocket(string map)
    {
        EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
        var buildings = Object.FindObjectsByType<QuadrantBuilding>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Assert.AreEqual(5, buildings.Length, map);
        foreach (QuadrantBuilding q in buildings)
        {
            Transform altar = q.transform.Find(MaterialAltarSetup.AltarName);
            Assert.NotNull(altar, q.name + " altar");
            // QuadrantBuilding이 칠하는 첫 Socket_ = 제단의 칠하는 부분
            Transform first = q.GetComponentsInChildren<Transform>(true).First(t => t.name.StartsWith("Socket_"));
            Assert.AreEqual("Socket_" + map, first.name, q.name);
            Assert.IsTrue(first.IsChildOf(altar), q.name + " socket inside altar");
            Transform item = altar.Find(QuadrantBuilding.ItemPointName);
            Assert.NotNull(item, q.name + " item point on the altar");
            Assert.AreEqual(altar.position.y + MaterialAltarSetup.TopHeight + 0.05f, item.position.y, 0.05f, q.name + " item point = altar top");
            Assert.LessOrEqual(Vector2.Distance(new Vector2(item.position.x, item.position.z), new Vector2(q.RepairPoint.x, q.RepairPoint.z)), 0.05f, q.name + " repair point above the altar");
        }
    }

    [Test]
    public void FifthBuilding_KindsPerMap()
    {
        Assert.AreEqual(typeof(CopyQ1Kind), FifthBuildingTool.Specs.First(s => s.Map == "CandyForest").Kind.GetType());
        foreach (string m in new[] { "GingerbreadVillage", "ChocolateFactory", "CursedCandyCarnival" })
            Assert.AreEqual(typeof(PrefabKind), FifthBuildingTool.Specs.First(s => s.Map == m).Kind.GetType(), m);
        Assert.AreEqual(-36f, FifthBuildingTool.Specs.First(s => s.Map == "GingerbreadVillage").GroundHint, 0.01f, "rune building underground west");
    }

    [Test]
    public void PurpleRune_VariantInRuneBuilding()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FifthBuildingTool.RunePrefab);
        Transform v = prefab.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Var_Rune_Purple");
        Assert.NotNull(v, "Var_Rune_Purple");
        Assert.IsFalse(v.gameObject.activeSelf, "off until the round picks it");
        Assert.IsTrue(v.GetComponentsInChildren<Renderer>(true).Any(r => r.sharedMaterials.Any(m => m != null && m.name == "M_GIN_RUNE_Purple_Exterior")));
    }

    [Test]
    public void SkyCannons_TwelveVariantsAndIds()
    {
        Assert.AreEqual(12, SkyCannonSkin.VariantCount);
        var names = Enumerable.Range(0, 12).Select(SkyCannonSkin.VariantName).ToArray();
        Assert.AreEqual(12, names.Distinct().Count());
        Assert.AreEqual("WheatToAlmond", names[0]); Assert.AreEqual("ChocoToAlmond", names[7]); Assert.AreEqual("ButterToChoco", names[11]);
        for (int f = 0; f < 4; f++)
            for (int t = 0; t < 4; t++)
                if (f != t) Assert.AreEqual(((SkyCannonSkin.Theme)f).ToString().Replace("Choco", "Choco"), names[SkyCannonSkin.VariantIndex((SkyCannonSkin.Theme)f, (SkyCannonSkin.Theme)t)].Split(new[] { "To" }, System.StringSplitOptions.None)[0]);
        // 옛 대포 번호 0~5는 그대로
        Assert.AreEqual(0, HeavenOfBakeryMapBuilder.CannonId(0, 1)); Assert.AreEqual(5, HeavenOfBakeryMapBuilder.CannonId(2, 1));
        Assert.AreEqual(6, HeavenOfBakeryMapBuilder.CannonId(0, 3)); Assert.AreEqual(11, HeavenOfBakeryMapBuilder.CannonId(3, 2));
        Assert.IsTrue(SkyCannonSkin.TryTheme("SubMap_Butter", out SkyCannonSkin.Theme th) && th == SkyCannonSkin.Theme.Butter);
        foreach (string n in names) Assert.NotNull(AssetDatabase.LoadAssetAtPath<GameObject>($"{P91CannonSetup.PrefabFolder}/HOB_SkyCannon_{n}.prefab"), n);
    }

    [Test]
    public void ButterIsland_InSceneAndShuffled()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Maps/HeavenOfBakery.unity", OpenSceneMode.Single);
        GameObject content = GameObject.Find(HobButterIsland.ContentName);
        Assert.NotNull(content);
        Assert.NotNull(content.GetComponent<SubMapTheme>());
        QuadrantBuilding q5 = content.GetComponentInChildren<QuadrantBuilding>(true);
        Assert.NotNull(q5); Assert.AreEqual("Building_Q5", q5.name);
        Assert.Greater(content.GetComponentsInChildren<MaterialChest>(true).Length, 7, "8 chests");
        Assert.NotNull(content.GetComponentsInChildren<SpinPart>(true).FirstOrDefault(s => s.name.StartsWith("Spin_WindmillRotor")), "windmill tower spins");
        var mlr = Object.FindFirstObjectByType<MapLayoutRandomizer>();
        Assert.AreEqual(4, mlr.EditorSubSlots.Length); Assert.IsTrue(mlr.EditorSubContents.Contains(content.transform));
        Assert.AreEqual(12, Object.FindObjectsByType<SkyCannonView>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length);
    }

    [Test]
    public void ButterFactory_WindmillAndStairs_BulbGlows()
    {
        var hob = AssetDatabase.LoadAssetAtPath<GameObject>(MeshyBuildingSetup.PrefabPath("HeavenOfBakery"));
        Assert.NotNull(hob.GetComponentsInChildren<SpinPart>(true).FirstOrDefault(s => s.name.StartsWith("Spin_Pinwheel")), "windmill spins");
        Assert.NotNull(hob.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name.EndsWith("_Stairs")), "indoor wooden stairs");
        Assert.AreEqual(1, hob.GetComponentsInChildren<InteractableDoor>(true).Length, "front double door");
        var cur = AssetDatabase.LoadAssetAtPath<GameObject>(MeshyBuildingSetup.PrefabPath("CursedCandyCarnival"));
        var glow = cur.GetComponentInChildren<BulbGlowFx>(true);
        Assert.NotNull(glow); Assert.Greater(glow.GetComponentsInChildren<ParticleSystem>(true).Length, 1); Assert.NotNull(glow.GetComponentInChildren<Light>(true));
        Assert.AreEqual(1f + BulbGlowFx.BreathAmount, BulbGlowFx.Breath(Mathf.PI / 2f / BulbGlowFx.BreathSpeed), 1e-4f);
    }

    [Test]
    public void Destruction_SkipsBuildingsWithoutFracture()
    {
        foreach (var (map, breaks) in new[] { ("CandyForest", true), ("GingerbreadVillage", true), ("ChocolateFactory", false), ("CursedCandyCarnival", false) })
        {
            var scene = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
            var cat = DestructibleCatalog.Build(DestructibleCatalog.FindMap(scene), DestructionRulesSO.Current);
            bool found = cat.Units.Any(u => { Transform t = u.Root; while (t != null && !t.name.StartsWith("Building_")) t = t.parent; return t != null && t.name == "Building_Q5"; });
            Assert.AreEqual(breaks, found, map);
        }
    }

    // §100.20 초콜릿 공장 가마솥 건물 바깥 철 계단: 쿠키·술래가 땅에서 덱(9.6 m)까지 오른다
    [TestCase("Cauldron")]
    [TestCase("Gear")]   // §101 사용자 추가: 톱니 건물 앞 계단
    public void CauldronStairs_AreClimbableFromGroundToDeck(string key)
    {
        Assert.IsTrue(ClimbableStairs.TryGet(key, out ClimbableStairs.Spec s));
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChocolateFactoryAssets.PrefabPath(key));
        Transform ramp = prefab.transform.Find(ClimbableStairs.GroupName + "/" + ClimbableStairs.RampName);
        Assert.NotNull(ramp, "ramp");
        Assert.NotNull(ramp.GetComponent<StairRampExit>(), "no launch at the top");
        Assert.NotNull(prefab.transform.Find(ClimbableStairs.GroupName + "/" + ClimbableStairs.DeckName), "deck");
        Assert.GreaterOrEqual(prefab.GetComponentsInChildren<BoxCollider>(true).Count(b => b.name.StartsWith(ClimbableStairs.GuardPrefix)), 8, "guards");
        Assert.Less(s.SlopeDegrees, 55f);

        Scene scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            PhysicsScene ps = scene.GetPhysicsScene();
            Physics.SyncTransforms();
            // 가운데 줄과 양옆(폭의 40 %)에서 위에서 쏘면 경사판이 걷는 면 — 덱·채움 상자가 경사판 위로 턱을 만들지 않는다
            foreach (float lat in new[] { -0.4f, 0f, 0.4f })
                for (float f = 0f; f <= 1.001f; f += 0.05f)
                {
                    Vector3 p = Vector3.Lerp(s.Foot, s.Top, f) + s.Side * (lat * s.Width);
                    Assert.IsTrue(ps.Raycast(new Vector3(p.x, 30f, p.z), Vector3.down, out RaycastHit hit, 60f), "f=" + f);
                    Assert.AreEqual(p.y, hit.point.y, 0.05f, $"walk surface lat={lat} f={f:F2} hit {hit.collider.name}");
                }
            // 계단 발 앞 4 m는 비었다(9 m 채움 상자가 막지 않는다)
            Vector3 from = s.Foot - s.Uphill * 5f + Vector3.up * 0.6f;
            Assert.IsTrue(ps.Raycast(from, s.Uphill, out RaycastHit first, 12f));
            Assert.AreEqual(ClimbableStairs.RampName, first.collider.name, "approach clear");
            // 덱 위는 덱 높이
            Vector2 c = (s.DeckMin + s.DeckMax) / 2f;
            Assert.IsTrue(ps.Raycast(new Vector3(c.x, 30f, c.y), Vector3.down, out RaycastHit deck, 60f));
            Assert.AreEqual(s.DeckTop, deck.point.y, 0.05f);
            Object.DestroyImmediate(inst);
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    [Test]
    public void StairRampExit_DropsOnlyRiseAtTheTop()
    {
        Assert.AreEqual(new Vector3(3f, 0f, 1f), StairRampExit.WithoutRise(new Vector3(3f, 6f, 1f)));
        Assert.AreEqual(new Vector3(3f, -2f, 1f), StairRampExit.WithoutRise(new Vector3(3f, -2f, 1f)));
        Assert.IsTrue(StairRampExit.IsAtTop(9.3f, 9.6f));
        Assert.IsFalse(StairRampExit.IsAtTop(5f, 9.6f));
    }

    // Request1202 #29: stair entry trigger built by the HOB builder (one per stair, rerun-safe)
    [Test]
    public void HobStairEntry_IsSingleTriggerAtTheBottom()
    {
        var stairs = new GameObject("Stairs_Test");
        try
        {
            stairs.transform.SetPositionAndRotation(new Vector3(10f, 2f, 5f), Quaternion.Euler(0f, 180f, 0f));
            Vector3 bottom = new Vector3(10f, 2f, 5f);
            HeavenOfBakeryMapBuilder.StairEntry(stairs.transform, bottom, Vector3.forward, 4.6f);
            Transform entry = HeavenOfBakeryMapBuilder.StairEntry(stairs.transform, bottom, Vector3.forward, 4.6f);
            Physics.SyncTransforms();
            Assert.AreEqual(1, stairs.transform.Cast<Transform>().Count(t => t.name == HeavenOfBakeryMapBuilder.StairEntryName), "rerun keeps one");
            Assert.AreSame(stairs.transform, entry.parent);
            Assert.IsNotNull(entry.GetComponent<StairEntryMarker>());
            var box = entry.GetComponent<BoxCollider>();
            Assert.IsNotNull(box);
            Assert.IsTrue(box.isTrigger);
            Assert.AreEqual(StairEntryMarker.TriggerLayer, entry.gameObject.layer);
            Assert.AreEqual(4.6f, box.bounds.size.x, 0.05f, "stair width");
            Assert.AreEqual(HeavenOfBakeryMapBuilder.StairEntryHeight, box.bounds.size.y, 0.05f);
            Assert.AreEqual(HeavenOfBakeryMapBuilder.StairEntryDepth, box.bounds.size.z, 0.05f);
            Assert.AreEqual(bottom.y, box.bounds.min.y, 0.05f, "box stands on the floor");
            Assert.Greater(entry.position.z, bottom.z, "leans into the climb");
        }
        finally { Object.DestroyImmediate(stairs); }
    }
}
