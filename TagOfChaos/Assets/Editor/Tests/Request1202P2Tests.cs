using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Request1202Plan.md 3장 P2 묶음 ① escape-core 단계 — #19 마녀 시간 수리 정지·무지개 상자 2개(상태 v18)·크기, #21 상자 반짝임·크기·여는 거리, #22 스파이 도구에서 망치 제거.
public class Request1202P2Tests
{
    // ---------------- #19 마녀 시간 수리 ----------------

    [Test]
    public void WitchTime_StopsRepair()
    {
        Assert.IsTrue(BuildingRules.RepairOpen(WitchMode.None));
        Assert.IsFalse(BuildingRules.RepairOpen(WitchMode.TimeAttack), "no new repair and running repairs stop in witch time");
    }

    // ---------------- #19 무지개 상자 2개 ----------------

    [Test]
    public void State_v18_RoundTripsTwoRainbows()
    {
        Assert.AreEqual(18, EscapeState.FormatVersion);
        Assert.AreEqual(2, EscapeState.RainbowCount);
        var s = new EscapeState();
        Assert.IsFalse(s.AnyRainbowPlaced);
        s.Rainbows[0] = new EscapeState.RainbowBox { Anchor = 3, State = RainbowState.Opened, Hits = 1 };
        s.Rainbows[1] = new EscapeState.RainbowBox { Anchor = 5, State = RainbowState.Broken, Hits = 3 };
        EscapeState d = EscapeState.Decode(s.Encode());
        Assert.NotNull(d);
        Assert.IsTrue(d.AnyRainbowPlaced);
        Assert.AreEqual(3, d.Rainbows[0].Anchor);
        Assert.AreEqual(RainbowState.Opened, d.Rainbows[0].State);
        Assert.AreEqual(1, d.Rainbows[0].Hits);
        Assert.AreEqual(5, d.Rainbows[1].Anchor);
        Assert.AreEqual(RainbowState.Broken, d.Rainbows[1].State);
        Assert.AreEqual(3, d.Rainbows[1].Hits);
    }

    [Test]
    public void State_EmptyRainbowsStayUnplaced_AndOldFormatIsRejected()
    {
        EscapeState d = EscapeState.Decode(new EscapeState().Encode());
        Assert.NotNull(d);
        Assert.IsFalse(d.Rainbows[0].Placed);
        Assert.IsFalse(d.Rainbows[1].Placed);
        Assert.AreEqual(-1, d.RainbowAnchor, "slot 0 alias");
        byte[] data = new EscapeState().Encode();
        data[0] = 17;
        Assert.IsNull(EscapeState.Decode(data), "v17 data is not read as v18");
    }

    [Test]
    public void PickAnchors_TwoDifferentSpots_OneWhenOnlyOneCandidate()
    {
        for (int seed = 0; seed < 200; seed++)
        {
            int[] two = RainbowRules.PickAnchors(6, 2, new System.Random(seed));
            Assert.AreEqual(2, two.Length);
            Assert.AreNotEqual(two[0], two[1], "seed " + seed);
            Assert.IsTrue(two.All(a => a >= 0 && a < 6));
        }
        CollectionAssert.AreEqual(new[] { 0 }, RainbowRules.PickAnchors(1, 2, new System.Random(1)));
        Assert.AreEqual(0, RainbowRules.PickAnchors(0, 2, new System.Random(1)).Length);
        int[] both = RainbowRules.PickAnchors(2, 2, new System.Random(7));
        CollectionAssert.AreEquivalent(new[] { 0, 1 }, both);
    }

    [Test]
    public void ValidBox_AndHatHolder()
    {
        var s = new EscapeState();
        s.Rainbows[1] = new EscapeState.RainbowBox { Anchor = 2, State = RainbowState.Closed };
        Assert.IsFalse(RainbowRules.ValidBox(s, 0), "not placed");
        Assert.IsTrue(RainbowRules.ValidBox(s, 1));
        Assert.IsFalse(RainbowRules.ValidBox(s, 2));
        Assert.IsFalse(RainbowRules.ValidBox(s, -1));
        s.Items.Add(new EscapeState.Item { Id = "HeliHat", Loc = ItemLocation.Held, A = 4, B = 0 });
        s.Items.Add(new EscapeState.Item { Id = "HeliHat", Loc = ItemLocation.Ground, A = 5 });
        Assert.IsTrue(RainbowRules.HoldsHat(s, 4, "HeliHat"), "one hat per person — cannot open the other chest");
        Assert.IsFalse(RainbowRules.HoldsHat(s, 5, "HeliHat"), "hat on the ground does not count");
        Assert.IsFalse(RainbowRules.HoldsHat(s, 4, null));
    }

    [Test]
    public void RainbowHit_RejectsUnplacedOrOutOfRangeBox()
    {
        EscapeCatalogSO catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        try
        {
            var authority = new EscapeAuthority(null, catalog, null);
            var s = new EscapeState();
            s.Rainbows[1] = new EscapeState.RainbowBox { Anchor = 0, State = RainbowState.Closed };
            authority.Adopt(s);
            var handler = new RainbowHitHandler(authority, authority);
            Assert.IsFalse(handler.Handle(new EscapeRequest { Op = EscapeOp.RainbowHit, Sender = 2, A = 0 }), "box 0 not placed");
            Assert.IsFalse(handler.Handle(new EscapeRequest { Op = EscapeOp.RainbowHit, Sender = 2, A = 5 }), "no box 5");
            Assert.AreEqual(0, authority.State.Rainbows[1].Hits);
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void RainbowChest_ThirtyPercentBigger_ReachScales()
    {
        Assert.AreEqual(1.3f, RainbowRules.SizeScale, 1e-6f);
        Assert.AreEqual(2.6f * 1.3f, RainbowRules.InteractionRange, 1e-4f);
        Assert.Less(RainbowRules.InteractionRange, EscapeAuthority.InteractReach, "host reach still covers the bigger chest");
    }

    // ---------------- #21 일반 상자 ----------------

    [Test]
    public void MaterialChest_SizeAndOpenRange()
    {
        Assert.AreEqual(1.3f, MaterialChest.SizeScale, 1e-6f);
        Assert.AreEqual(2.9f, MaterialChest.OpenRange, 1e-6f);
        Assert.Less(MaterialChest.OpenRange, EscapeAuthority.InteractReach);
        Assert.AreEqual(1.1f * 1.3f, EscapeAuthority.ChestShowHeight, 1e-4f, "items float above the bigger lid");
    }

    [Test]
    public void ChestSparkle_OnlyClosedChestsInUse()
    {
        Assert.IsTrue(ChestSparkle.ShouldShow(true, false), "closed chest sparkles");
        Assert.IsFalse(ChestSparkle.ShouldShow(true, true), "opened chest stops");
        Assert.IsFalse(ChestSparkle.ShouldShow(false, false), "hidden chest");
        Assert.IsTrue(ChestSparkle.LightNear(10f * 10f));
        Assert.IsFalse(ChestSparkle.LightNear((ChestSparkle.LightCutDistance + 1f) * (ChestSparkle.LightCutDistance + 1f)), "far chests keep the light off");
        Assert.LessOrEqual(ChestSparkle.MaxParticles, 8, "dozens of chests — few particles each");
    }

    [Test]
    public void ChestSparkle_LightsOnlyNearestFew()
    {
        Assert.LessOrEqual(ChestSparkle.MaxLights, 4);
        float[] d = { 50f, 4f, 900f, 1f, 9f, 16f, 2f };
        var result = new int[ChestSparkle.MaxLights];
        int n = ChestSparkle.SelectNearest(d, d.Length, ChestSparkle.MaxLights, 100f, result);
        Assert.AreEqual(4, n);
        CollectionAssert.AreEqual(new[] { 3, 6, 1, 4 }, result, "nearest first: 1, 2, 4, 9");
        Assert.AreEqual(2, ChestSparkle.SelectNearest(d, d.Length, ChestSparkle.MaxLights, 3f, result), "only within the cut distance");
        Assert.AreEqual(0, ChestSparkle.SelectNearest(d, 0, ChestSparkle.MaxLights, 100f, result));
    }

    // ---------------- #22 망치 제거 ----------------

    [Test]
    public void SpyRandomTools_StunGunAndWaterBalloon()
    {
        EscapeCatalogSO c = EscapeCatalogSO.Current;
        CollectionAssert.AreEquivalent(new[] { "StunGun", "WaterBalloon" }, c.SpyRandomTools.Select(t => t.ItemId).ToArray());
        Assert.IsNull(c.Find("Hammer"), "hammer is gone from the catalog");
    }
}
