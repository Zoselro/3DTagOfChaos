using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
            Assert.AreEqual(altar.position.y + MaterialAltarSetup.TopHeight + MaterialAltarSetup.RepairAboveTop, q.RepairPoint.y, 0.05f, q.name + " repair on altar");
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
}
