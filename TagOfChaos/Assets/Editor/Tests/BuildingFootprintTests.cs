using NUnit.Framework;
using UnityEngine;

// 통과성 검사의 "건물 안" 바닥(BuildingFootprint) — 씬 없이. 초콜릿 공장 5번째 건물(B5)의 실제 치수(방 x -4.2..4.0, z -6.8..3.5,
// 앞문 z 7.74, 경사로 끝 z 12.88)를 쓴다.
public class BuildingFootprintTests
{
    private static BuildingFootprint Fifth()
    {
        var f = new BuildingFootprint(new Vector2(-4.2f, -6.8f), new Vector2(4f, 3.5f));
        f.AddCorridor(0f, 12.88f);
        return f;
    }

    [Test]
    public void Room_IncludesMargin_ExcludesOutside()
    {
        BuildingFootprint f = Fifth();
        Assert.IsTrue(f.Contains(new Vector3(-0.1f, 3.1f, -1.65f)), "room centre");
        Assert.IsTrue(f.Contains(new Vector3(4.4f, 3.1f, -6f)), "inside the 0.5 m wall margin");
        Assert.IsFalse(f.Contains(new Vector3(4.6f, 3.1f, -6f)), "past the margin");
        Assert.IsFalse(f.Contains(new Vector3(0f, 0f, -7.4f)), "behind the back wall");
    }

    [Test]
    public void Corridor_RunsFromWallToRampFootPlusOverrun()
    {
        BuildingFootprint f = Fifth();
        Assert.AreEqual(1, f.CorridorCount);
        Assert.IsTrue(f.Contains(new Vector3(0f, 3.1f, 7.7f)), "porch at the door");
        Assert.IsTrue(f.Contains(new Vector3(2.5f, 1.5f, 10.4f)), "ramp middle, near its side");
        Assert.IsTrue(f.Contains(new Vector3(0f, 0f, 13.8f)), "ramp foot + overrun");
        Assert.IsFalse(f.Contains(new Vector3(0f, 0f, 14f)), "past the overrun");
        Assert.IsFalse(f.Contains(new Vector3(3f, 0f, 10f)), "beside the corridor");
    }

    [Test]
    public void RaisedRoom_GroundBelowIsOutside_RampStaysInside()
    {
        var f = new BuildingFootprint(new Vector2(-4.2f, -6.8f), new Vector2(4f, 3.5f), 3.1f);
        f.AddCorridor(0f, 12.88f);
        Assert.IsTrue(f.Contains(new Vector3(-0.1f, 3.1f, -1.65f)), "room floor");
        Assert.IsTrue(f.Contains(new Vector3(-0.1f, 2.2f, -1.65f)), "within BelowFloor of the floor");
        Assert.IsFalse(f.Contains(new Vector3(-0.1f, 0f, -1.65f)), "ground under the raised room");
        Assert.IsFalse(f.Contains(new Vector3(0f, 0f, 3.2f)), "ground under the room where the corridor overlaps it");
        Assert.IsTrue(f.Contains(new Vector3(2.5f, 1.5f, 10.4f)), "ramp middle");
        Assert.IsTrue(f.Contains(new Vector3(0f, 0f, 13.8f)), "ramp foot + overrun");
        Assert.IsTrue(Fifth().Contains(new Vector3(-0.1f, 0f, -1.65f)), "no floor height given: height is not checked");
    }

    [Test]
    public void Corridor_OnBackSide_StartsAtBackWall()
    {
        var f = new BuildingFootprint(new Vector2(7f, 3f), new Vector2(-7f, -9f));   // corners in any order
        f.AddCorridor(1f, -14f);
        Assert.IsTrue(f.Contains(new Vector3(1f, 0f, -14.9f)));
        Assert.IsFalse(f.Contains(new Vector3(1f, 0f, -15.1f)));
        Assert.IsFalse(f.Contains(new Vector3(1f, 0f, 4.5f)), "no corridor in front");
    }

    [Test]
    public void StandPoint_MovesTowardCentre_OrAlongFallbackWhenAtCentre()
    {
        Vector3 s = BuildingFootprint.StandPoint(new Vector3(0f, 1.3f, -8f), new Vector3(0f, 0.1f, -3f), Vector3.forward, 1.5f);
        Assert.AreEqual(-6.5f, s.z, 1e-4f); Assert.AreEqual(1.3f, s.y, 1e-4f);
        s = BuildingFootprint.StandPoint(new Vector3(0f, 1.3f, -3.5f), new Vector3(0f, 0.1f, -3f), Vector3.forward, 1.5f);
        Assert.AreEqual(-3f, s.z, 1e-4f, "centre closer than the stand-off");
        s = BuildingFootprint.StandPoint(new Vector3(0f, 4.4f, -1.65f), new Vector3(-0.1f, 3.2f, -1.65f), Vector3.forward, 1.5f);
        Assert.AreEqual(-0.15f, s.z, 1e-4f, "repair at the room centre: step toward the door");
        s = BuildingFootprint.StandPoint(new Vector3(0f, 4.4f, -1.65f), new Vector3(-0.1f, 3.2f, -1.65f), Vector3.zero, 1.5f);
        Assert.AreEqual(-1.65f, s.z, 1e-4f, "no fallback: stay on the repair point");
    }

    [Test]
    public void Seed_AvoidsAltarAtCentre()
    {
        BuildingFootprint f = Fifth();
        Vector2 seed = f.SeedXZ(new Vector2(0f, -1.65f), 12.88f, 1.5f);
        Assert.AreEqual(-0.1f, seed.x, 1e-4f);
        Assert.AreEqual(0.925f, seed.y, 1e-4f, "halfway between centre and the front wall");
        Assert.AreEqual(f.RoomCentre, f.SeedXZ(new Vector2(0f, -6f), 12.88f, 1.5f), "altar away from centre: keep the centre");
        Assert.IsTrue(f.Contains(new Vector3(seed.x, 3.1f, seed.y)));
    }
}
