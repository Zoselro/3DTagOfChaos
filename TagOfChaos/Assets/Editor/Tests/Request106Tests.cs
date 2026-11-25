using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Request1009Plan.md §106 — 술래 돌진이 작은 소품을 뚫음(D1~D6) · T 순간이동 지도를 미니맵으로(W1~W5)
public class Request106Tests
{
    // ---------------- 돌진 통과 ----------------

    [Test]
    public void DashPassable_RulesExcludeBuildingsAndEdge()
    {
        string Why(string path, string name, string parent = "Roads", bool building = false, float w = 2f, float h = 4f) =>
            DashPassableRules.BlockReason(path, name, parent, building, w, h);
        Assert.IsNull(Why("/Map/Roads/CF_Lamp (3)", "CF_Lamp (3)"), "street lamp");
        Assert.IsNull(Why("/Map/Roads/CF_Arch", "CF_Arch", w: 18f, h: 11f), "arch (Q1)");
        Assert.IsNull(Why("/Map/Roads/CF_FenceGate", "CF_FenceGate", w: 6f), "road fence gate (Q1)");
        Assert.IsNull(Why("/Map/Quadrant_Q1/CF_PurpleTree", "CF_PurpleTree", "Quadrant_Q1", w: 10f, h: 9f), "tree (Q1)");
        Assert.IsNotNull(Why("/Map/Edge/CF_Tent (2)", "CF_Tent (2)", "Edge"), "tent");
        Assert.IsNotNull(Why("/Map/Edge/CF_MonsterHouse", "CF_MonsterHouse", "Edge"), "monster house");
        Assert.IsNotNull(Why("/Map/Fence/Colliders", "Colliders", "Fence"), "map edge fence");
        Assert.IsNotNull(Why("/Map/Buildings/Building_Q1/CF_Bld_Q1", "CF_Bld_Q1", "Building_Q1"), "material building");
        Assert.IsNotNull(Why("/Map/Buildings/Building_Q1/MaterialAltar", "MaterialAltar", "Building_Q1"), "altar (Q2)");
        Assert.IsNotNull(Why("/EscapeSetup/CHEST_Slot_03", "CHEST_Slot_03", "EscapeSetup"), "chest (Q2)");
        Assert.IsNotNull(Why("/Map/Quadrant_Q1/CHO_Shed", "CHO_Shed", "Quadrant_Q1"), "shed");
        Assert.IsNotNull(Why("/Map/Quadrant_Q1/CF_Shop", "CF_Shop", "Quadrant_Q1"), "shop");
        Assert.IsNotNull(Why("/Map/MonsterRoom/Model", "Model", "MonsterRoom"), "monster room shell");
        Assert.IsNull(Why("/Map/MonsterRoom/CHO_StreetLamp", "CHO_StreetLamp", "MonsterRoom"), "lamp in the monster room");
        Assert.IsNotNull(Why("/Map/Quadrant_Q1/Big", "Big", "Quadrant_Q1", w: 25f), "too big");
        Assert.IsNull(Why("/Map/Buildings/Building_Q1/Interior_Props/HOB_Barrel", "HOB_Barrel", "Interior_Props", building: true), "small prop inside a building");
        Assert.AreEqual("Roads/CF_Lamp", DashPassableRules.Group("Roads", "CF_Lamp (12)"));
    }

    [Test]
    public void DashPassThrough_RestoresWhenOutOrGone()
    {
        Assert.IsTrue(DashPassThrough.ShouldRestore(false, true, 0f), "prop destroyed");
        Assert.IsTrue(DashPassThrough.ShouldRestore(true, false, 0f), "walked out");
        Assert.IsFalse(DashPassThrough.ShouldRestore(true, true, 1f), "still inside → keep passing (Q3)");
        Assert.IsTrue(DashPassThrough.ShouldRestore(true, true, DashPassThrough.MaxHoldSeconds), "safety cap");
    }

    [Test]
    public void DashPassThrough_IgnoresOnlyMarkedPropsOnThePath()
    {
        var made = new List<GameObject>();
        try
        {
            var body = new GameObject("Body"); made.Add(body);
            var capsule = body.AddComponent<CapsuleCollider>(); capsule.radius = 0.5f; capsule.height = 2f; capsule.center = Vector3.up;
            GameObject Box(string n, Vector3 at, bool mark)
            {
                var g = new GameObject(n); made.Add(g); g.transform.position = at;
                var child = new GameObject("Col"); child.transform.SetParent(g.transform, false); child.AddComponent<BoxCollider>().size = new Vector3(1f, 2f, 1f);
                if (mark) g.AddComponent<DashPassable>();
                return child;
            }
            var lamp = Box("Lamp", new Vector3(0f, 1f, 5f), true).GetComponent<Collider>();
            var wall = Box("Wall", new Vector3(0f, 1f, 8f), false).GetComponent<Collider>();
            var side = Box("SideLamp", new Vector3(6f, 1f, 5f), true).GetComponent<Collider>();
            Physics.SyncTransforms();
            var filter = new MarkedPropFilter();
            Assert.IsTrue(filter.PassThrough(lamp)); Assert.IsFalse(filter.PassThrough(wall));
            var pt = new DashPassThrough(capsule, filter, ~0);
            pt.Begin(Vector3.zero, Vector3.forward, 20f, 0.5f, 2f);
            Assert.IsTrue(pt.IsIgnored(lamp), "marked prop on the path");
            Assert.IsFalse(pt.IsIgnored(wall), "unmarked wall still blocks");
            Assert.IsFalse(pt.IsIgnored(side), "marked prop off the path is untouched");
            pt.Tick(true, 0f);
            Assert.AreEqual(1, pt.IgnoredCount, "kept while dashing");
            pt.Tick(false, 0.1f);
            Assert.AreEqual(0, pt.IgnoredCount, "restored right after the dash when the body is not inside");
            body.transform.position = new Vector3(0f, 0f, 5f); Physics.SyncTransforms();
            pt.Begin(body.transform.position, Vector3.forward, 1f, 0.5f, 2f);
            pt.Tick(false, 1f); pt.Tick(false, 2f);
            Assert.IsTrue(pt.IsIgnored(lamp), "ended inside the prop → keeps passing until out (Q3)");
            pt.RestoreAll();
            Assert.AreEqual(0, pt.IgnoredCount);
        }
        finally { foreach (var g in made) Object.DestroyImmediate(g); }
    }

    [Test]
    public void Maps_SmallPropsMarked_BigOnesNot()
    {
        foreach (string map in DashPassableMarker.Maps)
        {
            var sc = EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", OpenSceneMode.Single);
            var marks = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<DashPassable>(true)).ToList();
            Assert.Greater(marks.Count, 100, map);
            foreach (DashPassable d in marks)
            {
                string path = string.Join("/", d.GetComponentsInParent<Transform>(true).Reverse().Select(t => t.name));
                if (d.name == CandyMossDecorCollider.ChildName) continue;
                StringAssert.DoesNotContain("/Fence/", "/" + path + "/", map + " " + path);
                StringAssert.DoesNotContain("/Exits/", "/" + path + "/", map + " " + path);
                Assert.IsTrue(!path.Contains("/Buildings/") || path.Contains("/Interior_Props/"), map + " " + path);
                Assert.IsNull(d.GetComponent<QuadrantBuilding>(), path);
                StringAssert.DoesNotContain("Tent", d.name, path);
            }
        }
        var tile = AssetDatabase.LoadAssetAtPath<GameObject>(CandyForestAssets.PrefabPath("CF_Tile_Moss"));
        Assert.IsTrue(tile.GetComponentsInChildren<DashPassable>(true).Any(d => d.name == CandyMossDecorCollider.ChildName), "candy forest bushes");
    }

    [Test]
    public void Sources_DashUsesPassThroughAndSkipsPropTopsAsGround()
    {
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        string mc = File.ReadAllText(Path.Combine(root, "Monster/MonsterController.cs"));
        StringAssert.Contains("passThrough.Begin(rb.position, dashWindupForward", mc);
        StringAssert.Contains("passThrough.Tick(tentacleDash.IsDashing, Time.time)", mc);
        StringAssert.Contains("startClearance + snapDistance, skip, out RaycastHit hit", mc);
        StringAssert.Contains("passThrough.RestoreAll()", mc);
        string ledger = File.ReadAllText(Path.Combine(root, "Monster/MonsterDashLedger.cs"));
        StringAssert.DoesNotContain("Collider", ledger, "master dash check is path/time only — not affected (D5)");
    }

    // ---------------- 미니맵 ----------------

    [Test]
    public void Minimap_CatalogHasAllMaps_GingerbreadTwoLayers()
    {
        var cat = Resources.Load<MinimapCatalogSO>(MinimapCatalogSO.ResourcePath);
        Assert.IsNotNull(cat);
        foreach (string map in DashPassableMarker.Maps)
        {
            MinimapCatalogSO.Entry e = cat.For(map);
            Assert.IsNotNull(e, map);
            Assert.Greater(e.WorldSize, 150f, map);
            foreach (var l in e.Layers) Assert.IsNotNull(l.Image, map);
        }
        var gin = cat.For("GingerbreadVillage");
        Assert.AreEqual(2, gin.Layers.Count);
        Assert.AreEqual(1, gin.LayerOf(-34f), "underground building");
        Assert.AreEqual(0, gin.LayerOf(2f), "surface building");
        Assert.AreEqual(1, cat.For("CandyForest").Layers.Count);
    }

    [Test]
    public void Minimap_ProjectionsAndArea()
    {
        var baked = new BakedMinimapProjection(new Vector2(-100f, -100f), 200f);
        Assert.AreEqual(new Vector2(0f, 0f), baked.ToMap01(new Vector3(-100f, 5f, -100f)));
        Assert.AreEqual(new Vector2(0.5f, 1f), baked.ToMap01(new Vector3(0f, 0f, 100f)), "north = up");
        var pts = new[] { new Vector3(-80f, 0f, 80f), new Vector3(80f, 0f, -80f), new Vector3(10f, 0f, 0f) };
        var fit = new FitBoundsProjection(pts);
        foreach (Vector3 p in pts)
        {
            Vector2 uv = fit.ToMap01(p);
            Assert.That(uv.x, Is.InRange(FitBoundsProjection.Margin - 1e-4f, 1f - FitBoundsProjection.Margin + 1e-4f));
            Assert.That(uv.y, Is.InRange(FitBoundsProjection.Margin - 1e-4f, 1f - FitBoundsProjection.Margin + 1e-4f));
        }
        Rect sq = MinimapBaker.SquareAround(new[] { new Vector2(-155f, -155f), new Vector2(155f, 155f), new Vector2(0f, 166f) }, 12f);
        Assert.AreEqual(sq.width, sq.height, 1e-3f);
        Assert.IsTrue(sq.Contains(new Vector2(0f, 166f)));
        Assert.AreEqual(Vector2.zero, MonsterWarpMapView.ToPanel(baked, Vector3.zero));
    }

    [Test]
    public void Warp_RepairedBuildingCanStillBePicked()
    {
        var s = new EscapeState();
        s.Buildings.Add(new EscapeState.Building { MaterialId = "A", Active = true, ItemIndex = 3 });   // 재료를 넣음(✓)
        s.Buildings.Add(new EscapeState.Building { MaterialId = "B", Active = false, ItemIndex = -1 });
        Assert.IsTrue(s.Buildings[0].Repaired);
        Assert.IsTrue(MonsterWarpRules.CanPick(s, 0), "§106 Q9: a ✓ building can be warped to");
        Assert.IsFalse(MonsterWarpRules.CanPick(s, 1), "inactive building");
    }
}
