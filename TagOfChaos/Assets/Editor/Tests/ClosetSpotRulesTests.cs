using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Request1202 #26 술래 벽장 앞문 바깥 자리 계산(ClosetSpotRules) — 씬 없이 계산만.
public class ClosetSpotRulesTests
{
    private static readonly Vector2 Half = new Vector2(4.3f, 1.5f);

    [Test]
    public void FrontReach_IsFarthestForwardCorner()
    {
        Assert.AreEqual(11f, ClosetSpotRules.FrontReach(new[] { new Vector2(-8f, -11f), new Vector2(8f, 11f), new Vector2(3f, 4f) }), 1e-5f);
        Assert.AreEqual(0f, ClosetSpotRules.FrontReach(new List<Vector2>()), 1e-5f);
        Assert.AreEqual(0f, ClosetSpotRules.FrontReach(new[] { new Vector2(0f, -3f) }), 1e-5f);
    }

    [Test]
    public void YawToward_MatchesEditorSpot()
    {
        // CandyForest fifth building spot (6, 15.5) yaw 233.13 faces the door centre at (0, 11).
        Assert.AreEqual(233.13f, ClosetSpotRules.YawToward(new Vector2(6f, 15.5f), new Vector2(0f, 11f)), 0.01f);
        Assert.AreEqual(0f, ClosetSpotRules.YawToward(Vector2.zero, new Vector2(0f, 5f)), 1e-4f);
        Assert.AreEqual(90f, ClosetSpotRules.YawToward(Vector2.zero, new Vector2(5f, 0f)), 1e-4f);
        Assert.AreEqual(270f, ClosetSpotRules.YawToward(Vector2.zero, new Vector2(-5f, 0f)), 1e-4f);
    }

    [Test]
    public void Footprint_RotatesWithYaw()
    {
        var four = new Vector2[4];
        ClosetSpotRules.Footprint(new Vector2(10f, 0f), 90f, Half, four);
        // Facing +X: width runs along Z, depth along X.
        foreach (Vector2 c in four)
        {
            Assert.AreEqual(1.5f, Mathf.Abs(c.x - 10f), 1e-4f);
            Assert.AreEqual(4.3f, Mathf.Abs(c.y), 1e-4f);
        }
    }

    [Test]
    public void ClearOfCorridor_RejectsBodyAcrossDoorAxis()
    {
        Assert.IsFalse(ClosetSpotRules.ClearOfCorridor(new Vector2(0f, 15f), 180f, Half, 0f, ClosetSpotRules.CorridorHalf), "straddles the door axis");
        Assert.IsFalse(ClosetSpotRules.ClearOfCorridor(new Vector2(3f, 15f), 180f, Half, 0f, ClosetSpotRules.CorridorHalf), "facing the building but too close to the axis");
        Assert.IsTrue(ClosetSpotRules.ClearOfCorridor(new Vector2(6f, 15.5f), 233.13f, Half, 0f, ClosetSpotRules.CorridorHalf), "editor spot leaves the corridor open");
        Assert.IsTrue(ClosetSpotRules.ClearOfCorridor(new Vector2(-6f, 15.5f), 126.87f, Half, 0f, ClosetSpotRules.CorridorHalf), "mirror side");
    }

    [Test]
    public void FarFromMarkers_UsesFlatDistance()
    {
        var markers = new List<Vector3> { new Vector3(0f, 50f, 0f) };
        Assert.IsFalse(ClosetSpotRules.FarFromMarkers(new Vector3(3f, 0f, 3f), markers, 5f), "height is ignored");
        Assert.IsFalse(ClosetSpotRules.FarFromMarkers(new Vector3(5f, 0f, 0f), markers, 5f), "exactly the gap is too close");
        Assert.IsTrue(ClosetSpotRules.FarFromMarkers(new Vector3(5.1f, 0f, 0f), markers, 5f));
        Assert.IsTrue(ClosetSpotRules.FarFromMarkers(Vector3.zero, null, 5f));
    }

    [Test]
    public void Candidates_OutsideFrontBesideAxisFacingDoor()
    {
        const float front = 11f;
        List<ClosetSpotRules.Spot> spots = ClosetSpotRules.Candidates(front, 0f, Half);
        Assert.Greater(spots.Count, 0);
        var door = new Vector2(0f, front);
        for (int i = 0; i < spots.Count; i++)
        {
            ClosetSpotRules.Spot s = spots[i];
            Assert.GreaterOrEqual(s.Local.y, front + ClosetSpotRules.MinGap - 1e-4f, "outside the front face");
            Assert.LessOrEqual(s.Local.y, front + ClosetSpotRules.MaxGap + 1e-4f);
            Assert.AreEqual(ClosetSpotRules.YawToward(s.Local, door), s.Yaw, 1e-4f, "faces the door");
            Assert.IsTrue(ClosetSpotRules.ClearOfCorridor(s.Local, s.Yaw, Half, 0f, ClosetSpotRules.CorridorHalf), "corridor open");
            if (i > 0) Assert.GreaterOrEqual(s.Score, spots[i - 1].Score, "best first");
        }
        Assert.AreEqual(ClosetSpotRules.SideOffset, Mathf.Abs(spots[0].Local.x), 1e-4f, "best spot is about 6 m to the side");
    }

    [Test]
    public void Candidates_TiedScoresKeepSidesOrder()
    {
        const float front = 11f;
        List<ClosetSpotRules.Spot> spots = ClosetSpotRules.Candidates(front, 0f, Half);
        Assert.GreaterOrEqual(spots.Count, 2);
        Assert.AreEqual(spots[0].Score, spots[1].Score, 1e-5f, "mirrored best spots tie");
        Assert.AreEqual(ClosetSpotRules.SideOffset, spots[0].Local.x, 1e-4f, "right side listed first in Sides");
        Assert.AreEqual(-ClosetSpotRules.SideOffset, spots[1].Local.x, 1e-4f, "left side follows");
        Assert.AreEqual(front + ClosetSpotRules.MinGap, spots[0].Local.y, 1e-4f);
        Assert.AreEqual(front + ClosetSpotRules.MinGap, spots[1].Local.y, 1e-4f);
    }

    [Test]
    public void Candidates_FollowDoorAxisOffset()
    {
        List<ClosetSpotRules.Spot> spots = ClosetSpotRules.Candidates(8f, 2f, Half);
        Assert.Greater(spots.Count, 0);
        foreach (ClosetSpotRules.Spot s in spots)
            Assert.IsTrue(ClosetSpotRules.ClearOfCorridor(s.Local, s.Yaw, Half, 2f, ClosetSpotRules.CorridorHalf));
        Assert.AreEqual(ClosetSpotRules.SideOffset, Mathf.Abs(spots[0].Local.x - 2f), 1e-4f);
    }
}
