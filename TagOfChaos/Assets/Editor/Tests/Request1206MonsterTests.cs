using System.IO;
using NUnit.Framework;
using UnityEngine;

// Request1206 Q8 순간이동 연출 중 술래 행동 막기(괴물 화면 입구·방장 잡기 거절)와 잠금 중 걷는 동작.
public class Request1206MonsterTests
{
    private static EscapeState StateWithWarp(int actor, double at)
    {
        var s = new EscapeState();
        s.Warps.Add(new EscapeState.Warp { Actor = actor, Building = 1, At = at });
        return s;
    }

    [Test]
    public void MasterGrab_WarpLockedIsRejected_OtherVerdictsKept()
    {
        Assert.AreEqual(NetSecurityRules.GrabVerdict.WrongPhase, GrabKillAuthority.WarpLockedVerdict(NetSecurityRules.GrabVerdict.Confirmed, true));
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed, GrabKillAuthority.WarpLockedVerdict(NetSecurityRules.GrabVerdict.Confirmed, false));
        Assert.AreEqual(NetSecurityRules.GrabVerdict.TooSoon, GrabKillAuthority.WarpLockedVerdict(NetSecurityRules.GrabVerdict.TooSoon, true));
    }

    [Test]
    public void MasterGrab_RejectedOnlyDuringTheShow()
    {
        EscapeState s = StateWithWarp(3, 100);
        NetSecurityRules.GrabVerdict At(double now) =>
            GrabKillAuthority.WarpLockedVerdict(NetSecurityRules.GrabVerdict.Confirmed, MonsterWarpRules.Locked(s, 3, now));
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed, At(99.9), "before the door rises");
        Assert.AreEqual(NetSecurityRules.GrabVerdict.WrongPhase, At(100.0), "door rising");
        Assert.AreEqual(NetSecurityRules.GrabVerdict.WrongPhase, At(101.0), "walking in");
        Assert.AreEqual(NetSecurityRules.GrabVerdict.WrongPhase, At(103.6), "walking out");
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed, At(100 + MonsterWarpRules.TotalSeconds + 0.01), "free after 3.8 s");
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed,
            GrabKillAuthority.WarpLockedVerdict(NetSecurityRules.GrabVerdict.Confirmed, MonsterWarpRules.Locked(s, 2, 101)), "other monster");
    }

    [Test]
    public void LockedAnimation_WalkOnlyWhileTheShowWalks()
    {
        var w = new EscapeState.Warp { Actor = 3, Building = 1, At = 100 };
        MonsterMoveState At(double now, bool hatch) => MonsterController.WarpLockedState(MonsterWarpRules.WalkingAt(w, now, hatch));
        Assert.AreEqual(MonsterMoveState.Idle, At(100.2, false), "door rising");
        Assert.AreEqual(MonsterMoveState.Walk, At(101.0, false), "walking into the departure door");
        Assert.AreEqual(MonsterMoveState.Idle, At(102.0, false), "hidden inside");
        Assert.AreEqual(MonsterMoveState.Walk, At(103.6, false), "walking out of the closet");
        Assert.AreEqual(MonsterMoveState.Idle, At(103.6, true), "hatch rises instead of walking");
    }

    [Test]
    public void Sources_EveryActionEntranceAsksWarpLock()
    {
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        string mc = File.ReadAllText(Path.Combine(root, "Monster/MonsterController.cs"));
        StringAssert.Contains("MonsterWarpRules.Locked(EscapeSessions.Current.State, pv.Owner.ActorNumber, Net.Clock.Time)", mc);
        StringAssert.Contains("&& !IsSlamming && !IsWarpLocked;", mc, "CanInteract gates grab, slam, bazooka, noise bomb and interactions");
        StringAssert.Contains("!IsWarpLocked && !IsStunned && !IsSkillSealed && tentacleDash.TryStartDash(dashWindupForward)", mc);
        StringAssert.Contains("ChangeState(WarpLockedState(MonsterWarpPresenter.LocalWalking));", mc);
        StringAssert.DoesNotContain("Net.Clock.Time < WarpLockedUntil", mc, "one lock question (MonsterWarpRules.Locked)");

        string trigger = File.ReadAllText(Path.Combine(root, "Monster/MonsterGrabKillTrigger.cs"));
        StringAssert.Contains("monsterController.IsSkillSealed || monsterController.IsWarpLocked", trigger);
        StringAssert.Contains("!monsterController.IsStunned && !monsterController.IsWarpLocked", trigger);

        string authority = File.ReadAllText(Path.Combine(root, "Monster/GrabKillAuthority.cs"));
        StringAssert.Contains("verdict = WarpLockedVerdict(verdict, warpLocked);", authority);
    }

    [Test]
    public void WarpLock_CutsRunningDashOrSlamOnly()
    {
        Assert.IsTrue(MonsterController.CutsForWarp(true, true), "dash or slam already running when the lock starts");
        Assert.IsFalse(MonsterController.CutsForWarp(false, true), "nothing running");
        Assert.IsFalse(MonsterController.CutsForWarp(true, false), "no lock");
        Assert.IsFalse(MonsterController.CutsForWarp(false, false));

        var s = StateWithWarp(3, 100);
        bool busy = true;
        Assert.IsFalse(MonsterController.CutsForWarp(busy, MonsterWarpRules.Locked(s, 3, 99.8)), "dash started during the 0.3 s lead keeps going until At");
        Assert.IsTrue(MonsterController.CutsForWarp(busy, MonsterWarpRules.Locked(s, 3, 100.1)), "cut once the show starts");
    }

    [Test]
    public void Sources_WarpCutUsesStunCancelPaths()
    {
        string mc = File.ReadAllText(Path.Combine(Application.dataPath, "02. Scripts", "Monster/MonsterController.cs"));
        int cut = mc.IndexOf("if (CutsForWarp(actionBusy, actionBusy && IsWarpLocked))", System.StringComparison.Ordinal);
        int end = mc.IndexOf("NetRpc.ToOthers(pv.ViewID, OpDashEnd, rb.position);", System.StringComparison.Ordinal);
        Assert.Greater(cut, 0, "Update asks CutsForWarp");
        Assert.Greater(end, cut, "the dash end message is sent right after the cut, in the same frame");
        StringAssert.Contains("if (IsSlamming) Slam.Cancel(Time.time);\n            StopDashForGrab();", mc.Replace("\r\n", "\n"));
    }
}
