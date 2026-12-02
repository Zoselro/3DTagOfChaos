using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// Request1202Plan.md 2.6 묶음 ② escape-core 단계 — #14 AI 되살아남 시각, #15 분신(Decoy.Clone·상태 형식 v17), #16 대포 가장 먼 방향 고르기.
public class Request1202Bundle2Tests
{
    private static EscapeState.Decoy CaughtAt(double at, bool clone = false) =>
        new EscapeState.Decoy { Id = 5, Owner = 3, Pos = new Vector3(1, 0, 2), Yaw = 30f, VoiceAt = 40, Seed = 77, CaughtBy = 9, CaughtAt = at, Clone = clone };

    // ---------------- #14 되살아남 ----------------

    [Test]
    public void Respawn_TenSecondsAfterCatchAnimation()
    {
        EscapeState.Decoy d = CaughtAt(100);
        double gone = 100.0 + EscapeAuthority.DecoyCatchSeconds;   // double, as DecoyRespawnRules.GoneAt (int + float would round to float)
        Assert.AreEqual(10f, DecoyRespawnRules.RespawnDelaySeconds);
        Assert.IsFalse(DecoyRespawnRules.IsGone(d, gone - 0.01), "still playing the catch");
        Assert.IsTrue(DecoyRespawnRules.IsGone(d, gone));
        Assert.IsFalse(DecoyRespawnRules.RespawnDue(d, gone + 9.99));
        Assert.IsTrue(DecoyRespawnRules.RespawnDue(d, gone + 10));
        Assert.IsFalse(DecoyRespawnRules.RemoveDue(d, gone + 100), "normal AI is never removed by the tick");
    }

    [Test]
    public void Respawn_BazookaKillCountsFromNow()
    {
        const double now = 50;
        EscapeState.Decoy d = CaughtAt(now - EscapeAuthority.DecoyCatchSeconds);
        d.CaughtBy = -9;
        Assert.IsTrue(DecoyRespawnRules.IsGone(d, now), "blast: gone at once");
        Assert.IsFalse(DecoyRespawnRules.RespawnDue(d, now + 9.9));
        Assert.IsTrue(DecoyRespawnRules.RespawnDue(d, now + 10));
    }

    [Test]
    public void Respawn_NotCaughtIsNeitherGoneNorDue()
    {
        var d = new EscapeState.Decoy { Id = 1, Owner = 2 };
        Assert.IsFalse(DecoyRespawnRules.IsGone(d, 1e6));
        Assert.IsFalse(DecoyRespawnRules.RespawnDue(d, 1e6));
        Assert.IsFalse(DecoyRespawnRules.RemoveDue(d, 1e6));
    }

    [Test]
    public void Respawned_KeepsOwner_NewId_ClearsCatchAndRecorder()
    {
        EscapeState.Decoy r = DecoyRespawnRules.Respawned(CaughtAt(100), 42, new Vector3(7, 1, 8), 200f);
        Assert.AreEqual(42, r.Id);
        Assert.AreEqual(3, r.Owner);
        Assert.AreEqual(new Vector3(7, 1, 8), r.Pos);
        Assert.AreEqual(200f, r.Yaw);
        Assert.IsFalse(r.Caught);
        Assert.AreEqual(0.0, r.CaughtAt);
        Assert.AreEqual(0.0, r.VoiceAt, "recorder falls off");
        Assert.AreEqual(0, r.Seed);
        Assert.IsFalse(r.Clone);
    }

    [Test]
    public void FarFromAll_UsesFlatDistance()
    {
        var people = new List<Vector3> { new Vector3(0, 0, 0), new Vector3(100, 0, 0) };
        Assert.IsFalse(DecoyRespawnRules.FarFromAll(new Vector3(10, 50, 0), people, 15f), "height does not count");
        Assert.IsTrue(DecoyRespawnRules.FarFromAll(new Vector3(50, 0, 0), people, 15f));
        Assert.IsTrue(DecoyRespawnRules.FarFromAll(Vector3.zero, new List<Vector3>(), 15f));
    }

    // ---------------- #15 분신 ----------------

    [Test]
    public void Clone_NeverRespawns_RemovedWhenGone()
    {
        EscapeState.Decoy d = CaughtAt(100, clone: true);
        double gone = 100.0 + EscapeAuthority.DecoyCatchSeconds;   // double, as DecoyRespawnRules.GoneAt (int + float would round to float)
        Assert.IsFalse(DecoyRespawnRules.RemoveDue(d, gone - 0.01));
        Assert.IsTrue(DecoyRespawnRules.RemoveDue(d, gone));
        Assert.IsFalse(DecoyRespawnRules.RespawnDue(d, gone + 1000));
    }

    [Test]
    public void State_v17_RoundTripsClone()
    {
        Assert.GreaterOrEqual(EscapeState.FormatVersion, 17, "v17 added Decoy.Clone (v18 two rainbow chests)");
        var s = new EscapeState();
        s.Decoys.Add(CaughtAt(81.5, clone: true));
        s.Decoys.Add(new EscapeState.Decoy { Id = 6, Owner = 4, Pos = new Vector3(-1, 0, 3), Yaw = 10f });
        EscapeState d = EscapeState.Decode(s.Encode());
        Assert.NotNull(d);
        Assert.AreEqual(2, d.Decoys.Count);
        Assert.IsTrue(d.Decoys[0].Clone);
        Assert.AreEqual(81.5, d.Decoys[0].CaughtAt, 1e-9);
        Assert.AreEqual(9, d.Decoys[0].CaughtBy);
        Assert.IsFalse(d.Decoys[1].Clone);
        Assert.AreEqual(6, d.Decoys[1].Id);
    }

    [Test]
    public void CloneScatter_ThreeDirections120Apart()
    {
        Assert.AreEqual(3, CloneBombRules.Count);
        float a = CloneBombRules.ScatterYaw(300f, 0), b = CloneBombRules.ScatterYaw(300f, 1), c = CloneBombRules.ScatterYaw(300f, 2);
        Assert.AreEqual(300f, a, 1e-4f);
        Assert.AreEqual(60f, b, 1e-4f);
        Assert.AreEqual(180f, c, 1e-4f);
        Vector3 p = CloneBombRules.ScatterPoint(Vector3.zero, 90f);
        Assert.AreEqual(CloneBombRules.ScatterDistance, p.x, 1e-3f);
        Assert.AreEqual(0f, p.z, 1e-3f);
    }

    [Test]
    public void CloneBomb_Accepted_OnlyForActiveCookieNearby_BeforeDecoysCleared()
    {
        Assert.IsTrue(CloneBombRules.Accepted(true, true, false, false));
        Assert.IsFalse(CloneBombRules.Accepted(false, true, false, false), "monster or not running");
        Assert.IsFalse(CloneBombRules.Accepted(true, false, false, false), "too far from the user");
        Assert.IsFalse(CloneBombRules.Accepted(true, true, true, false), "exits open: AIs were cleared");
        Assert.IsFalse(CloneBombRules.Accepted(true, true, false, true), "witch time: AIs were cleared");
    }

    // ---------------- #16 대포 자동 조준 ----------------

    [Test]
    public void PickFarthest_ChoosesLongestLanding()
    {
        var edges = new[] { 50f, 100f, 80f };
        var landing = new[] { 40f, 60f, 75f };
        Assert.AreEqual(2, CannonAimRules.PickFarthest(edges, k => landing[k]));
    }

    [Test]
    public void PickFarthest_StopsWhenEdgeBoundCannotBeatBest()
    {
        var edges = new[] { 30f, 100f, 90f, 20f };
        var landing = new[] { 30f, 95f, 90f, 20f };
        var measured = new List<int>();
        int best = CannonAimRules.PickFarthest(edges, k => { measured.Add(k); return landing[k]; });
        Assert.AreEqual(1, best);
        CollectionAssert.AreEqual(new[] { 1 }, measured, "90 m edge cannot beat a 95 m landing");
    }

    [Test]
    public void PickFarthest_NoLanding_ReturnsMinusOne()
    {
        Assert.AreEqual(-1, CannonAimRules.PickFarthest(new[] { 10f, 20f }, k => -1f));
        Assert.AreEqual(-1, CannonAimRules.PickFarthest(new float[0], k => 5f));
    }

    [Test]
    public void BoardYaw_UsesPreAimedDirection_OtherwiseRequest()
    {
        var aimed = new EscapeState.Cannon { Id = 1, Yaw = 250f, AimYaw = 250f, Dest = new Vector3(5, 0, 5) };
        Assert.IsTrue(CannonAimRules.IsPreAimed(aimed));
        Assert.AreEqual(250, CannonAimRules.BoardYaw(aimed, 10));
        var plain = new EscapeState.Cannon { Id = 2, Yaw = 30f };
        Assert.AreEqual(10, CannonAimRules.BoardYaw(plain, 10), "no landing found at summon: camera direction as before");
        var sky = aimed;
        sky.Sky = 1;
        Assert.IsFalse(CannonAimRules.IsPreAimed(sky));
        var boarded = aimed;
        boarded.BoardAt = 5;
        Assert.IsFalse(CannonAimRules.IsPreAimed(boarded));
        Assert.AreEqual(36, CannonAimRules.Directions);
        Assert.AreEqual(350f, CannonAimRules.YawOf(35), 1e-4f);
    }

    [Test]
    public void Authority_CannonBoardYaw_And_AimCannonWithoutScene()
    {
        EscapeCatalogSO catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        try
        {
            var authority = new EscapeAuthority(null, catalog, null);
            var s = new EscapeState();
            s.Cannons.Add(new EscapeState.Cannon { Id = 7, Yaw = 120f, AimYaw = 120f, Dest = new Vector3(1, 0, 1) });
            authority.Adopt(s);
            Assert.AreEqual(120, authority.CannonBoardYaw(7, 45));
            Assert.AreEqual(45, authority.CannonBoardYaw(99, 45), "unknown cannon: request direction");
            var c = new EscapeState.Cannon { Id = 8, Yaw = 15f };
            EscapeState.Cannon same = authority.AimCannon(c);
            Assert.AreEqual(15f, same.Yaw, "no scene: summon direction kept");
            Assert.AreEqual(Vector3.zero, same.Dest);
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }
}
