using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

// Request1009Plan.md §102 F1~F4 — 부서진 건물 자리 바닥(FloorPatch)
public class BrokenFloorTests
{
    [Test]
    public void FloorPatch_OffUntilBroken_AndBackOnReset()
    {
        var root = new GameObject("Building_Test");
        try
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube); body.transform.SetParent(root.transform);
            var patch = new GameObject(BrokenGroundFill.ObjectName); patch.transform.SetParent(root.transform);
            var tile = GameObject.CreatePrimitive(PrimitiveType.Quad); tile.transform.SetParent(patch.transform);
            Object.DestroyImmediate(tile.GetComponent<Collider>());
            var fill = patch.AddComponent<TileFloorPatch>();
            fill.EditorInit(new Renderer[] { tile.GetComponent<Renderer>() });
            Assert.IsFalse(tile.GetComponent<Renderer>().enabled, "off while the building stands");

            var unit = new DestructibleUnit
            {
                Root = root.transform,
                Renderers = new Renderer[] { body.GetComponent<Renderer>() },
                Colliders = new Collider[] { body.GetComponent<Collider>() },
                Lights = new Light[0],
                GroundFills = root.GetComponentsInChildren<BrokenGroundFill>(true),
            };
            DestructionNet.SetBroken(unit, true);
            Assert.IsFalse(body.GetComponent<Renderer>().enabled);
            Assert.IsTrue(tile.GetComponent<Renderer>().enabled, "patch fills the floor when broken");
            DestructionNet.SetBroken(unit, false);
            Assert.IsFalse(tile.GetComponent<Renderer>().enabled, "patch hides again on reset");
        }
        finally { Object.DestroyImmediate(root); }
    }

    [Test]
    public void KeepParts_IncludeFloorPatchAltarAndRoofMarker()
    {
        string[] keep = DestructionRulesSO.Current.KeepParts;
        foreach (string k in new[] { BrokenGroundFill.ObjectName, "MaterialAltar", "RoofMarker", "Socket_" })
            Assert.Contains(k, keep);
        Assert.IsTrue(GiantFractureKeep.Prefixes.Contains("FloorPatch"));
    }

    // 맵마다: 구멍이 있던 물체 수 이상에 패치, 패치는 평소 꺼짐·충돌 없음·숨김 목록 밖, 패치를 켜면 남은 구멍 0
    [TestCase(0, 56)]
    [TestCase(1, 4)]
    [TestCase(2, 4)]
    public void Maps_PatchesCoverEveryHole(int map, int minUnits)
    {
        IPatchTiles tiles = BrokenFloorPatches.Maps[map];
        var scene = EditorSceneManager.OpenScene(tiles.ScenePath, OpenSceneMode.Single);
        var catalog = DestructibleCatalog.Build(DestructibleCatalog.FindMap(scene), DestructionRulesSO.Current);
        var patched = catalog.Units.Where(u => u.GroundFills.OfType<BrokenGroundFill>().Any()).ToList();   // §110.13 제단 내려앉기(AltarSettle)는 빼고
        Assert.GreaterOrEqual(patched.Count, minUnits, scene.name);
        foreach (DestructibleUnit u in patched)
        {
            var fill = u.GroundFills.OfType<BrokenGroundFill>().First();
            Assert.IsTrue(fill.Parts.Length > 0 && fill.Parts.All(r => r != null && !r.enabled), u.Root.name + " patch off by default");
            Assert.IsEmpty(fill.GetComponentsInChildren<Collider>(true), u.Root.name + " visual only");
            Assert.IsFalse(u.Renderers.Intersect(fill.Parts).Any(), u.Root.name + " patch is not hidden on break");
        }
        foreach (DestructibleUnit u in catalog.Units) foreach (IBrokenGroundFill f in u.GroundFills) f.Show(true);
        var finder = new HoleFinder(scene, catalog);
        try
        {
            int left = catalog.Units.Where(u => u.Grade != DestructibleGrade.Prop).Sum(u => finder.Holes(u, tiles).Count);
            Assert.AreEqual(0, left, scene.name + " holes left after patches");
        }
        finally
        {
            finder.Dispose();
            foreach (DestructibleUnit u in catalog.Units) foreach (IBrokenGroundFill f in u.GroundFills) f.Show(false);
        }
    }

    [Test]
    public void RubbleDisc_SmallerLighterAndFadedEdge()
    {
        Assert.AreEqual(12f, RubbleDisc.RadiusFor(new Bounds(Vector3.zero, new Vector3(52f, 30f, 52f))), 0.01f, "capped (was 52 × 0.42 = 21.8 m)");
        Assert.AreEqual(3.6f, RubbleDisc.RadiusFor(new Bounds(Vector3.zero, new Vector3(12f, 5f, 8f))), 0.01f);
        Color dark = new Color(0.25f, 0.12f, 0.06f);
        Assert.Greater(RubbleDisc.Tint(dark).grayscale, dark.grayscale + 0.15f, "brighter than the inner material");
        Assert.AreEqual(1f, RubbleDisc.EdgeAlpha(0.3f));
        Assert.AreEqual(0f, RubbleDisc.EdgeAlpha(1f), "edge fades out");
        Assert.IsNotNull(RubbleDisc.FadeTexture());
    }
}
