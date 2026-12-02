using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Request1009Plan.md §103 — 술래 재료 체크 · 상자 보상 미리 배정 · 빵집 상자 배분·경사로·타일.
public class Request103Tests
{
    private static EscapeCatalogSO Catalog
    {
        get
        {
            foreach (string g in AssetDatabase.FindAssets("t:EscapeCatalogSO"))
            {
                var c = AssetDatabase.LoadAssetAtPath<EscapeCatalogSO>(AssetDatabase.GUIDToAssetPath(g));
                if (c != null) return c;
            }
            return null;
        }
    }

    private static EscapeState TwoBuildings(EscapeCatalogSO cat, bool firstRepaired)
    {
        var mats = cat.Items.Where(i => i != null && !i.IsTool).Take(2).ToList();
        var s = new EscapeState { RequiredBuildings = 2 };
        s.Buildings.Add(new EscapeState.Building { MaterialId = mats[0].ItemId, Active = true, ItemIndex = firstRepaired ? 0 : -1 });
        s.Buildings.Add(new EscapeState.Building { MaterialId = mats[1].ItemId, Active = true, ItemIndex = -1 });
        return s;
    }

    // ---------------- §103.1 ----------------

    [Test]
    public void MonsterView_ChecksInsertedMaterialsOnly()
    {
        EscapeCatalogSO cat = Catalog;
        Assert.NotNull(cat);
        EscapeState s = TwoBuildings(cat, firstRepaired: true);
        Assert.IsTrue(s.Buildings[0].Repaired, "ItemIndex >= 0 = repaired");
        var rows = new List<RequirementEntry>();
        new MonsterRequirementView(cat, EscapeTextsSO.Current, null).Fill(s, 0, rows);
        Assert.AreEqual(3, rows.Count, "header + 2 materials");
        Assert.IsTrue(rows[1].Label.EndsWith(RequirementViewBase.Check) && rows[1].Done, "inserted = ✓ and green");
        Assert.IsFalse(rows[2].Label.Contains(RequirementViewBase.Check) || rows[2].Done, "not inserted = no ✓");
        Assert.IsFalse(rows[2].Label.Contains("%"), "monster never sees progress");
    }

    [Test]
    public void CookieView_KeepsPercentAndOk()
    {
        EscapeCatalogSO cat = Catalog;
        EscapeState s = TwoBuildings(cat, firstRepaired: true);
        var rows = new List<RequirementEntry>();
        new CookieRequirementView(cat, EscapeTextsSO.Current, null).Fill(s, 0, rows);
        StringAssert.EndsWith("OK", rows[1].Label);
        StringAssert.EndsWith("0%", rows[2].Label);
    }

    // ---------------- §103.2 상자 보상 미리 배정 ----------------

    // 가짜 "닿는 곳": 상태만 보고 센다(EscapeAuthority.CountReachable과 같은 규칙 — 바닥은 모두 닿음, 손은 같은 편만).
    private sealed class FakeReach : ILootReach
    {
        private readonly System.Func<EscapeState> s; private readonly HashSet<int> spies;
        public FakeReach(System.Func<EscapeState> state, params int[] spyActors) { s = state; spies = new HashSet<int>(spyActors); }
        public bool SpyPlaying => spies.Count > 0;
        public int ActiveSpies => spies.Count;
        public int Reachable(string id, bool forSpy)
        {
            int n = 0; EscapeState st = s();
            foreach (EscapeState.Item it in st.Items)
            {
                if (it.Id != id) continue;
                if (it.Loc == ItemLocation.Chest && (forSpy || !st.Chests[it.A].Spy)) n++;
                else if (it.Loc == ItemLocation.Ground) n++;
                else if (it.Loc == ItemLocation.Held && spies.Contains(it.A) == forSpy) n++;
            }
            return n;
        }
    }

    private const int Spy = 9;

    // 쿠키 3(일반 상자 24) · 스파이 1(스파이 상자 8), 재료 4(필요 4), 로켓 2칸
    private static EscapeState LootState(int normal = 24, int spyChests = 8)
    {
        var s = new EscapeState { RequiredBuildings = 4 };
        foreach (string m in new[] { "M0", "M1", "M2", "M3" }) s.Buildings.Add(new EscapeState.Building { MaterialId = m, Active = true, ItemIndex = -1 });
        s.RocketSlots.Add(new EscapeState.Slot { Accepts = new[] { "R0" }, ItemIndex = -1 });
        s.RocketSlots.Add(new EscapeState.Slot { Accepts = new[] { "R1" }, ItemIndex = -1 });
        for (int i = 0; i < normal; i++) s.Chests.Add(new EscapeState.Chest { Anchor = i });
        for (int i = 0; i < spyChests; i++) s.Chests.Add(new EscapeState.Chest { Anchor = normal + i, Spy = true });
        return s;
    }

    // 쓰기 창구(EscapeStateWriter)는 게임 어셈블리 안에서만 만든다 — 시험은 internal 생성자를 리플렉션으로 부른다(EscapeStateViewTests와 같다).
    private static EscapeStateWriter W(EscapeState s) =>
        (EscapeStateWriter)System.Activator.CreateInstance(typeof(EscapeStateWriter),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, new object[] { s }, null);

    private static ChestDealer Dealer(System.Func<EscapeState> s) => new ChestDealer(
        new ILootDemandSource[] { new CookieMaterialDemand(), new SpyRocketDemand(), new SpyToolDemand("Dismantle", "Kit") },
        id => new EscapeState.Item { Id = id }, c => new Vector3(c * 20f, 0f, 0f));

    private static int CountIn(EscapeState s, string id, bool spyChest) =>
        s.Items.Count(it => it.Id == id && it.Loc == ItemLocation.Chest && s.Chests[it.A].Spy == spyChest);

    [Test]
    public void Deal_PutsEveryNeedIntoDistinctRandomChests()
    {
        EscapeState s = LootState();
        var reach = new FakeReach(() => s, Spy);
        ChestDealer.Result r = Dealer(() => s).Deal(W(s), reach, new System.Random(3), essentialOnly: false);
        foreach (string m in new[] { "M0", "M1", "M2", "M3" }) Assert.AreEqual(1, CountIn(s, m, false), m + " once, normal chest");
        Assert.AreEqual(1, CountIn(s, "R0", true), "rocket part A in a spy chest");
        Assert.AreEqual(1, CountIn(s, "R1", false), "rocket part B in a normal chest");
        Assert.AreEqual(1, CountIn(s, "Dismantle", true));
        Assert.AreEqual(1, CountIn(s, "Kit", true));
        var chests = s.Items.Where(it => it.Loc == ItemLocation.Chest).Select(it => it.A).ToList();
        Assert.AreEqual(chests.Count, chests.Distinct().Count(), "one item per chest");
        Assert.IsTrue(chests.All(c => s.Chests[c].Filled && !s.Chests[c].Opened), "closed and decided");
        Assert.AreEqual(0, r.Leftovers.Count);
        Assert.AreEqual(0, Dealer(() => s).Deal(W(s), reach, new System.Random(4), false).Placed.Count, "no duplicates: everything already reachable");
    }

    [Test]
    public void Deal_FirstFourChestsRarelyHoldAllMaterials()
    {
        int allFour = 0, games = 1000;
        for (int g = 0; g < games; g++)
        {
            EscapeState s = LootState();
            var rng = new System.Random(1000 + g);
            Dealer(() => s).Deal(W(s), new FakeReach(() => s, Spy), rng, essentialOnly: false);
            var normal = Enumerable.Range(0, s.Chests.Count).Where(c => !s.Chests[c].Spy).OrderBy(_ => rng.Next()).Take(4);   // 쿠키가 무작위 순서로 연 첫 4개
            var got = new HashSet<string>(normal.Select(c => s.ItemInChest(c)).Where(i => i >= 0).Select(i => s.Items[i].Id).Where(id => id.StartsWith("M")));
            if (got.Count == 4) allFour++;
        }
        Assert.LessOrEqual(allFour / (float)games, 0.05f, $"before §103.2 this was 100 % ({allFour}/{games})");
    }

    [Test]
    public void SafetyNet_RecreatesWhatTheOtherSideHolds_AndLeftoversWhenNoChest()
    {
        EscapeState s = LootState(normal: 6, spyChests: 2);
        var reach = new FakeReach(() => s, Spy);
        ChestDealer d = Dealer(() => s);
        d.Deal(W(s), reach, new System.Random(5), false);
        // 스파이가 쿠키 재료 M0을, 쿠키(1)가 스파이 부품 R1을 들고 감
        int m0 = s.Items.FindIndex(it => it.Id == "M0"), r1 = s.Items.FindIndex(it => it.Id == "R1");
        var a = s.Items[m0]; a.Loc = ItemLocation.Held; a.A = Spy; s.Items[m0] = a;
        var b = s.Items[r1]; b.Loc = ItemLocation.Held; b.A = 1; s.Items[r1] = b;
        ChestDealer.Result r = d.Deal(W(s), reach, new System.Random(6), essentialOnly: true);
        Assert.IsTrue(r.Placed.Any(p => p.Demand.ItemId == "M0") || r.Leftovers.Any(l => l.ItemId == "M0"), "M0 again for cookies");
        Assert.IsTrue(r.Placed.Any(p => p.Demand.ItemId == "R1") || r.Leftovers.Any(l => l.ItemId == "R1"), "R1 again for the spy");
        Assert.IsFalse(r.Placed.Any(p => !p.Demand.Essential), "safety net makes only essentials");
        // 모든 상자를 열어 버림 → 새 필요는 바닥으로(누락 없음)
        for (int c = 0; c < s.Chests.Count; c++) { var ch = s.Chests[c]; ch.Opened = true; s.Chests[c] = ch; }
        int m1 = s.Items.FindIndex(it => it.Id == "M1"); var x = s.Items[m1]; x.Loc = ItemLocation.Gone; s.Items[m1] = x;
        r = d.Deal(W(s), reach, new System.Random(7), true);
        Assert.AreEqual(1, r.Leftovers.Count(l => l.ItemId == "M1"), "no closed chest -> leftover (caller puts it on the ground)");
    }

    [Test]
    public void Reset_RedealsAndSurvivesSerialization()
    {
        EscapeState s = LootState();
        var reach = new FakeReach(() => s, Spy);
        Dealer(() => s).Deal(W(s), reach, new System.Random(8), false);
        // 리셋: 닫힌 상자 안 아이템 없앰 + 상자 닫힘·빔 → 다시 배정
        for (int i = 0; i < s.Items.Count; i++) if (s.Items[i].Loc == ItemLocation.Chest) { var it = s.Items[i]; it.Loc = ItemLocation.Gone; s.Items[i] = it; }
        for (int c = 0; c < s.Chests.Count; c++) { var ch = s.Chests[c]; ch.Opened = false; ch.Filled = false; s.Chests[c] = ch; }
        s.ChestResets++;
        Dealer(() => s).Deal(W(s), reach, new System.Random(9), false);
        foreach (string m in new[] { "M0", "M1", "M2", "M3" }) Assert.AreEqual(1, reach.Reachable(m, false), m);
        foreach (string r in new[] { "R0", "R1" }) Assert.AreEqual(1, reach.Reachable(r, true), r);
        EscapeState copy = s.Clone();   // 방장이 바뀌어도 같은 배정(방 속성)
        Assert.AreEqual(s.Items.Count(it => it.Loc == ItemLocation.Chest), copy.Items.Count(it => it.Loc == ItemLocation.Chest));
        for (int c = 0; c < s.Chests.Count; c++) Assert.AreEqual(s.ItemInChest(c) >= 0 ? s.Items[s.ItemInChest(c)].Id : null, copy.ItemInChest(c) >= 0 ? copy.Items[copy.ItemInChest(c)].Id : null);
    }

    [Test]
    public void Fillers_NeverGiveNeededMaterials()
    {
        EscapeState s = LootState();
        var cookie = new CookieFillerTable(() => "CookieItem", 6);
        var rng = new System.Random(10);
        for (int i = 0; i < 200; i++) Assert.AreEqual("CookieItem", cookie.Pick(s, rng), "before a reset: only cookie items");
        var b = s.Buildings[0]; b.ItemIndex = 0; s.Buildings[0] = b; s.ChestResets = 1;   // M0 수리 끝 + 리셋 뒤
        int m0 = 0; for (int i = 0; i < 2000; i++) if (cookie.Pick(s, rng) == "M0") m0++;
        Assert.That(m0, Is.InRange(150, 450), "repaired material can return after a reset (~1/7), never guaranteed");
        Assert.AreEqual("T", new SpyFillerTable(new[] { "T" }).Pick(s, rng));
    }

    [Test]
    public void RoundRobinAnchors_SpreadEvenlyAcrossRegions()
    {
        var regions = new List<int>();   // Request1202 #20: main island (region 0) 8 + 4 sky islands x 10
        for (int r = 0; r < HobChestSpots.Islands.Length; r++) for (int k = 0; k < HobChestSpots.Islands[r].count; k++) regions.Add(r);
        List<int> order = ChestRules.RoundRobinAnchors(regions, new System.Random(11));
        Assert.AreEqual(48, order.Distinct().Count());
        var first32 = order.Take(32).GroupBy(a => regions[a]).ToDictionary(g => g.Key, g => g.Count());
        Assert.AreEqual(5, first32.Count, "every island gets chests");
        Assert.IsTrue(first32.Values.All(n => n == 6 || n == 7), "3 cookies + 1 spy = 32 chests -> 6~7 per island");
        var first40 = order.Take(40).GroupBy(a => regions[a]).ToDictionary(g => g.Key, g => g.Count());
        Assert.IsTrue(first40.Values.All(n => n == 8), "40 chests -> 8 per island (main island used up)");
    }

    [Test]
    public void HobChestSpots_MainIsland8_SkyIslands10_Total48()
    {
        Assert.AreEqual(48, HobChestSpots.Total);
        Assert.AreEqual(5, HobChestSpots.Islands.Length);
        Assert.AreEqual((HobChestSpots.MainIsland, 8), HobChestSpots.Islands[0]);
        CollectionAssert.AreEquivalent(HeavenOfBakeryMapBuilder.SubMapNames, HobChestSpots.Islands.Skip(1).Select(i => i.island));
        Assert.IsTrue(HobChestSpots.Islands.Skip(1).All(i => i.count == 10), "10 per sky island");
        Assert.Less(HobChestSpots.MainMaxR, HeavenOfBakeryMapBuilder.FieldRadius - 8f, "main island chests stay inside the exits");
        // main island chests have no SubMap_ ancestor -> region 0; each sky island its own region
        var root = new GameObject(EscapeMapSetup.RootName);
        try
        {
            var main = new GameObject("CHEST_Slot_00").transform; main.SetParent(root.transform);
            Assert.AreEqual(0, ChestRules.RegionOf(main));
            var regions = new HashSet<int>();
            foreach (string n in HeavenOfBakeryMapBuilder.SubMapNames)
            {
                var island = new GameObject(n).transform; island.SetParent(root.transform);
                var group = new GameObject("Chests").transform; group.SetParent(island);
                var chest = new GameObject("CHEST_Slot_X").transform; chest.SetParent(group);
                int r = ChestRules.RegionOf(chest);
                Assert.AreNotEqual(0, r, n);
                regions.Add(r);
            }
            Assert.AreEqual(4, regions.Count, "sky islands are distinct regions");
        }
        finally { Object.DestroyImmediate(root); }
    }

    // ---------------- §103.3 빵집 경사로 입구·z-fighting ----------------

    [Test]
    public void HobRamps_EntriesOpenAndDecksDoNotOverlapIslands()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Maps/HeavenOfBakery.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        Physics.SyncTransforms();
        foreach (string n in new[] { "Plateau_N", "Plateau_S", "Plateau_SW", "Plateau_SE" })
            StringAssert.EndsWith("_RampClear", GameObject.Find(n).GetComponentInChildren<MeshFilter>().sharedMesh.name, n + " rocks at the ramp mouth cleared");
        foreach (var (rn, sn) in new[] { ("Ramp_N", "SubSlot_N"), ("Ramp_S", "SubSlot_S"), ("Ramp_SW", "SubSlot_SW"), ("Ramp_SE", "SubSlot_SE") })
        {
            Transform ramp = GameObject.Find(rn).transform, slot = GameObject.Find(sn).transform;
            MeshFilter mf = ramp.GetComponentInChildren<MeshFilter>();
            StringAssert.EndsWith("_Trim", mf.sharedMesh.name, rn);
            // 섬 위 겹침 삼각형 0
            Matrix4x4 m = mf.transform.localToWorldMatrix; Vector3[] v = mf.sharedMesh.vertices; int[] t = mf.sharedMesh.triangles; int overlap = 0;
            float maxY = float.MinValue; Vector3 sum = Vector3.zero; int n = 0;
            foreach (Vector3 p in v) maxY = Mathf.Max(maxY, m.MultiplyPoint3x4(p).y);
            foreach (Vector3 p in v) { Vector3 w = m.MultiplyPoint3x4(p); if (w.y > maxY - 2.5f) { sum += w; n++; } }
            for (int i = 0; i < t.Length; i += 3)
                if (HobRampDeckTrim.OnIsland((m.MultiplyPoint3x4(v[t[i]]) + m.MultiplyPoint3x4(v[t[i + 1]]) + m.MultiplyPoint3x4(v[t[i + 2]])) / 3f, slot.position, slot.position.y)) overlap++;
            Assert.AreEqual(0, overlap, rn + " deck triangles lying on the island (z-fighting)");
            // 꼭대기에서 섬 안쪽 6 m까지 가운데·양옆 2 m 쿠키 캡슐이 막히지 않는다
            Vector3 top = sum / n, inward = slot.position - top; inward.y = 0f; inward.Normalize(); Vector3 side = Vector3.Cross(Vector3.up, inward);
            foreach (float lat in new[] { -2f, 0f, 2f })
                for (float d = -3f; d <= 6f; d += 0.5f)
                {
                    Vector3 q = top + inward * d + side * lat;
                    Assert.IsTrue(Physics.Raycast(new Vector3(q.x, 60f, q.z), Vector3.down, out RaycastHit g, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), $"{rn} ground at {d}");
                    Vector3 foot = g.point + Vector3.up * 0.45f;
                    var blockers = Physics.OverlapCapsule(foot, foot + Vector3.up, 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(c => !c.transform.IsChildOf(ramp)).Select(c => c.name).ToList();
                    Assert.IsEmpty(blockers, $"{rn} lat {lat} d {d}");
                }
        }
    }

    // ---------------- §103.5 빵집 섬 Plain 타일 ----------------

    [Test]
    public void HobIslands_FullPlainTilesExceptChocolate()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Maps/HeavenOfBakery.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        Assert.IsTrue(IslandTileFloor.InsideIsland(63f, 0f) && !IslandTileFloor.InsideIsland(66f, 0f));
        foreach (var (sub, theme) in IslandTileFloor.Themes)
        {
            Transform island = GameObject.Find(sub).transform;
            Transform tiles = island.GetComponentsInChildren<Transform>(true).First(t => t.name == IslandTileFloor.GroupName);
            var mfs = tiles.GetComponentsInChildren<MeshFilter>();
            Assert.Greater(mfs.Length, 4, sub);
            Assert.IsTrue(mfs.All(m => m.sharedMesh.name.StartsWith($"HOB_Tile_{theme}Plain")), sub + " plain tiles of its theme only");
            Assert.IsEmpty(island.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("HOB_Tile_")), sub + " old tile prefabs removed");
            Bounds b = mfs[0].GetComponent<Renderer>().bounds; foreach (MeshFilter m in mfs) b.Encapsulate(m.GetComponent<Renderer>().bounds);
            Assert.Greater(b.size.x, 120f, sub + " covers the whole island (r 66)");
            Assert.Less(mfs.Sum(m => m.sharedMesh.triangles.Length / 3), 700000, sub + " top faces only");
        }
        Transform choco = GameObject.Find("SubMap_Chocolate").transform;
        Assert.IsFalse(choco.GetComponentsInChildren<MeshFilter>(true).Any(m => m.sharedMesh != null && m.sharedMesh.name.Contains("Plain_Chocolate")), "chocolate island untouched");
    }

    // ---------------- §103 추가: 빵집 재료 건물 입구 계단 묻힘 ----------------

    [Test]
    public void HobEntryStairs_NotBuriedAndBreakWithBuilding()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Maps/HeavenOfBakery.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var buildings = Object.FindObjectsByType<QuadrantBuilding>(FindObjectsSortMode.None);
        Assert.AreEqual(5, buildings.Length);
        int ramps = 0;
        foreach (QuadrantBuilding q in buildings)
        {
            Transform ramp = q.transform.Find(HobEntryRamps.RampName);
            if (ramp != null)
            {
                ramps++;
                Assert.IsNotNull(ramp.GetComponent<BoxCollider>(), q.name);
                Assert.IsNull(ramp.GetComponent<Renderer>(), q.name + " invisible");
                float slope = Vector3.Angle(ramp.forward, new Vector3(ramp.forward.x, 0f, ramp.forward.z));
                Assert.That(slope, Is.InRange(HobEntryRamps.MinSlope, HobEntryRamps.MaxSlope), q.name + " walkable slope");
            }
            Assert.Less(HobEntryRamps.BuriedAfter(q), 0.3f, q.name + " feet stay on the visible steps");
        }
        Assert.GreaterOrEqual(ramps, 3, "Almond, Chocolate, Jam entrances had buried steps");
    }

    [Test]
    public void HobEntryRamps_EvaluateRejectsFlatAndKeepsBuriedStairs()
    {
        var stairs = new List<HobEntryRamps.Profile>();
        for (float d = 12f; d >= 3f; d -= 0.25f)
        {
            float vis = d > 9f ? 0f : Mathf.Min(2.0f, Mathf.Floor((9f - d) / 1.0f + 1f) * 0.4f);   // 1 m마다 0.4 m 턱, 2 m 층계참
            stairs.Add(new HobEntryRamps.Profile { D = d, Vis = vis, Phys = Mathf.Clamp((12f - d) * 0.2f, 0f, 2f) });   // 완만한 충돌 경사
        }
        var c = HobEntryRamps.Evaluate(stairs, Vector3.forward, 0f);
        Assert.IsNotNull(c);
        Assert.GreaterOrEqual(c.Steps, 3);
        Assert.Greater(c.Buried, HobEntryRamps.MinBuried);
        var matched = stairs.Select(p => new HobEntryRamps.Profile { D = p.D, Vis = p.Vis, Phys = p.Vis }).ToList();
        Assert.IsNull(HobEntryRamps.Evaluate(matched, Vector3.forward, 0f), "collider already follows the steps → no ramp");
        Assert.IsTrue(HobEntryRamps.SameStair(c, c));
        // 충돌 바닥이 층계참 안쪽 3 m에서야 층계참 높이에 닿으면 꼭대기 평판이 거기까지 덮는다
        var landing = new List<HobEntryRamps.Profile>();
        for (float d = 8f; d >= 0f; d -= 0.25f) landing.Add(new HobEntryRamps.Profile { D = d, Vis = 2f, Phys = d > 5f ? 1f : 2f });
        Assert.AreEqual(3.3f, HobEntryRamps.LandingLength(landing, 8f, 2f), 0.01f);
    }

    // 상자 자리 목록에 빈 칸이 없다(빈 칸을 고르면 상자 배분이 예외 — 초콜릿·사탕 숲·진저에 하나씩 있었다). 런타임은 ChestRules.Compact로도 막는다.
    [TestCase("ChocolateFactory")]
    [TestCase("CandyForest")]
    [TestCase("GingerbreadVillage")]
    [TestCase("CursedCandyCarnival")]
    [TestCase("HeavenOfBakery")]
    public void ChestAnchors_NoEmptySlots(string map)
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        var so = new SerializedObject(Object.FindFirstObjectByType<EscapeManager>());
        SerializedProperty a = so.FindProperty("chestAnchors");
        Assert.Greater(a.arraySize, 0);
        for (int i = 0; i < a.arraySize; i++) Assert.IsNotNull(a.GetArrayElementAtIndex(i).objectReferenceValue, $"{map} slot {i}");
        var x = new GameObject("tmp_a"); var y = new GameObject("tmp_b");
        try { Assert.AreEqual(2, ChestRules.Compact(new Transform[] { null, x.transform, null, y.transform }).Length); }
        finally { Object.DestroyImmediate(x); Object.DestroyImmediate(y); }
    }

    // §103.8 받침대·턱 묻힘 + 버터 공장 문(사용자 보고)
    [Test]
    public void HobPlinths_NoSunkCellsLeft_AndGapsClosed()
    {
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Maps/HeavenOfBakery.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
        foreach (QuadrantBuilding q in Object.FindObjectsByType<QuadrantBuilding>(FindObjectsSortMode.None))
        {
            Assert.IsNotNull(q.transform.Find(HobPlinthFill.GroupName), q.name + " fill");
            Assert.AreEqual(0, HobPlinthFill.Sunk(q).Count, q.name + " no sunk cells");
            Assert.AreEqual(0, HobPlinthFill.RampFlanks(q).Count, q.name + " no pits beside entry ramps");
        }
        var filled = new List<HobPlinthFill.Column> { new HobPlinthFill.Column { I = 0, J = 0, Top = 1.8f }, new HobPlinthFill.Column { I = 3, J = 0, Top = 1.9f }, new HobPlinthFill.Column { I = 0, J = 5, Top = 1.8f }, new HobPlinthFill.Column { I = 10, J = 5, Top = 1.8f } };
        var empty = new HashSet<(int, int)> { (1, 0), (2, 0) };
        for (int i = 1; i < 10; i++) empty.Add((i, 5));
        var add = HobPlinthFill.CloseGaps(filled, empty);
        Assert.AreEqual(2, add.Count, "1 m slot between ledges closed, 4.5 m passage left open");
        Assert.IsTrue(add.All(c => c.J == 0 && Mathf.Approximately(c.Top, 1.8f)));
    }

    // 1202 #2 버터 공장 문 앞: 경사판 옆이 벽으로 둘러싸인 구덩이면 경사판 높이로 채우고, 바깥으로 열린 쪽은 두다
    [Test]
    public void HobPlinthFill_FlankPits_FillsEnclosedOnly()
    {
        var cells = new Dictionary<(int, int), HobPlinthFill.FlankCell>();
        for (int j = 0; j < 2; j++)
            for (int i = 1; i <= 10; i++)
            {
                float lateral = (i - 0.5f) * HobPlinthFill.Cell;
                cells[(i, j)] = new HobPlinthFill.FlankCell { Ramp = 2.5f, Floor = i == 5 ? 3.2f : 0f, Lateral = lateral };   // 한쪽: 2 m 밖에 받침대 벽
                cells[(-i, j)] = new HobPlinthFill.FlankCell { Ramp = 2.5f, Floor = 0f, Lateral = lateral };                // 다른 쪽: 열린 땅
            }
        var add = HobPlinthFill.FlankPits(cells);
        Assert.AreEqual(8, add.Count, "enclosed side filled up to the wall, open side left");
        Assert.IsTrue(add.All(c => c.I >= 1 && c.I <= 4 && Mathf.Approximately(c.Top, 2.5f)));
    }

    [Test]
    public void FifthBuildings_DoorwayClearForCapsule()
    {
        foreach (string map in MeshyBuildingSetup.Maps)
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene($"Assets/Scenes/Maps/{map}.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            InteractableDoor door = Object.FindObjectsByType<InteractableDoor>(FindObjectsSortMode.None).FirstOrDefault(d => d.GetComponentsInChildren<Collider>().Any(c => c.name.StartsWith("Leaf_")) && d.transform.root.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("COL_B5_")));
            Assert.IsNotNull(door, map);
            Transform building = door.transform; while (building.parent != null && building.GetComponentsInChildren<MeshCollider>(true).All(c => !c.name.StartsWith("COL_B5_"))) building = building.parent;
            Assert.IsTrue(MeshyBuildingSetup.DoorwayBounds(building, out Bounds b), map);
            // 문을 연 셈 치고 문짝 충돌체를 끄고, 문 구멍 가운데 줄을 키 2 m·반지름 0.46 m 캡슐로 앞뒤 훑기
            var leaves = door.GetComponentsInChildren<Collider>().Where(c => c.name.StartsWith("Leaf_")).ToList();
            foreach (Collider c in leaves) c.enabled = false;
            try
            {
                Physics.SyncTransforms();
                float floor = b.min.y + 0.05f;
                Vector3 c0 = new Vector3(b.center.x, floor + 0.5f, b.center.z), c1 = c0 + Vector3.up * 1.0f;
                Vector3 thin = b.extents.x < b.extents.z ? Vector3.right : Vector3.forward;
                foreach (Collider hit in Physics.OverlapCapsule(c0, c1, 0.46f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    Assert.Fail($"{map}: {hit.name} blocks the doorway");
            }
            finally { foreach (Collider c in leaves) c.enabled = true; }
            foreach (InteriorItem it in FifthInteriorLayout.For(map).Items) Assert.AreNotEqual(Wall.FrontWest, map == "HeavenOfBakery" ? it.Wall : Wall.Back, "butter: nothing at the doorway (stairs side)");
        }
    }
}
