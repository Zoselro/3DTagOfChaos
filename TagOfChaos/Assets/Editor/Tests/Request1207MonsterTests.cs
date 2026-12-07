using System.IO;
using NUnit.Framework;
using UnityEngine;

// Request1207 #1: 잡기 동작이 시작됐으면 잡힌 것 — 술래 화면은 시작 순간의 위치·시각으로 요청하고, 방장은 그 순간 기준으로 판정한다.
public class Request1207MonsterTests
{
    private const float Reach = 3.87f, MaxHeight = 6f;

    [Test]
    public void WindupAdjustedAge_LeavesTheOldLatencyBudgetAfterTheWindup()
    {
        Assert.AreEqual(0f, GrabKillAuthority.WindupAdjustedAge(0.1f), 1e-6f, "contact grab sent at once");
        Assert.AreEqual(0f, GrabKillAuthority.WindupAdjustedAge(GrabTiming.WindupSeconds), 1e-6f);
        Assert.AreEqual(0.15f, GrabKillAuthority.WindupAdjustedAge(GrabTiming.WindupSeconds + 0.15f), 1e-5f);
        Assert.AreEqual(-0.05f, GrabKillAuthority.WindupAdjustedAge(-0.05f), 1e-6f, "future stamps stay negative");
    }

    [Test]
    public void MasterJudge_AcceptsTheWindupStartEvenIfTheCookieRanAway()
    {
        Vector3 monsterAtStart = Vector3.zero;
        Vector3 cookieAtStart = new Vector3(3f, 0f, 0f);   // in reach when the windup started
        // The request arrives 0.3 s windup + 0.15 s latency after the start; the cookie is now 2.3 m further away (not used by the judge).
        float age = GrabKillAuthority.WindupAdjustedAge(GrabTiming.WindupSeconds + 0.15f);
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed,
            NetSecurityRules.JudgeGrabClaim(monsterAtStart, cookieAtStart, Reach, MaxHeight, age, 0.2f, 0.2f));
        // Slow link: 0.3 s windup + 0.55 s latency is still fresh.
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed,
            NetSecurityRules.JudgeGrabClaim(monsterAtStart, cookieAtStart, Reach, MaxHeight, GrabKillAuthority.WindupAdjustedAge(0.85f), 0.2f, 0.2f));
    }

    [Test]
    public void MasterJudge_StillRejectsStaleFutureFarOrFakeClaims()
    {
        Vector3 cookie = new Vector3(3f, 0f, 0f);
        Assert.AreEqual(NetSecurityRules.GrabVerdict.ClaimTooOld,
            NetSecurityRules.JudgeGrabClaim(Vector3.zero, cookie, Reach, MaxHeight, GrabKillAuthority.WindupAdjustedAge(0.95f), 0f, 0f), "older than windup + 0.6 s");
        Assert.AreEqual(NetSecurityRules.GrabVerdict.ClaimTooOld,
            NetSecurityRules.JudgeGrabClaim(Vector3.zero, cookie, Reach, MaxHeight, GrabKillAuthority.WindupAdjustedAge(-0.2f), 0f, 0f), "stamp from the future");
        Assert.AreEqual(NetSecurityRules.GrabVerdict.OutOfReach,
            NetSecurityRules.JudgeGrabClaim(Vector3.zero, new Vector3(5f, 0f, 0f), Reach, MaxHeight, GrabKillAuthority.WindupAdjustedAge(0.4f), 0f, 0f), "out of reach at the start");
        Assert.AreEqual(NetSecurityRules.GrabVerdict.CookieMismatch,
            NetSecurityRules.JudgeGrabClaim(Vector3.zero, cookie, Reach, MaxHeight, GrabKillAuthority.WindupAdjustedAge(0.4f), 3f, 0f), "cookie never was there");
    }

    [Test]
    public void DodgeSpans_RollStartedDuringTheWindupDoesNotSave()
    {
        var spans = new DodgeSpans();
        spans.Observe(7, false, 10.0);
        spans.Observe(7, true, 10.2);   // rolled 0.2 s after the grab started at 10.0
        Assert.IsFalse(spans.WasDodgingAt(7, true, 10.0), "roll started after the windup start");
        Assert.IsTrue(spans.WasDodgingAt(7, true, 10.3), "already rolling when the grab started");
        spans.Observe(7, false, 10.8);
        Assert.IsFalse(spans.WasDodgingAt(7, false, 10.3), "not rolling now: never rejected for rolling (old rule)");
    }

    [Test]
    public void DodgeSpans_UnknownHistoryFallsBackToTheCurrentState()
    {
        var spans = new DodgeSpans();
        Assert.IsTrue(spans.WasDodgingAt(1, true, 5.0), "never observed");
        Assert.IsFalse(spans.WasDodgingAt(1, false, 5.0));
        spans.Observe(2, true, 9.0);   // first seen while already rolling
        Assert.IsTrue(spans.WasDodgingAt(2, true, 5.0), "start unknown -> rejected as before");
        spans.Observe(3, false, 1.0);  // ledger has not seen this frame's roll start yet
        Assert.IsTrue(spans.WasDodgingAt(3, true, 5.0));
        spans.Clear();
        Assert.IsTrue(spans.WasDodgingAt(3, true, 5.0));
    }

    [Test]
    public void Sources_StrikeUsesTheWindupSnapshot_RejectionsMatchTheTarget()
    {
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        string trigger = File.ReadAllText(Path.Combine(root, "Monster/MonsterGrabKillTrigger.cs"));
        StringAssert.DoesNotContain("Whiffed", trigger, "no reach check at the windup end");
        StringAssert.DoesNotContain("ShouldStrike", trigger);
        StringAssert.Contains("pendingStamp = decoy != null ? decoy.RouteStamp : Net.Clock.Stamp;", trigger, "the decoy route position and its stamp come from the same moment");
        StringAssert.Contains("SendGrabKill(cookie, pendingMonsterAt, pendingTargetAt, pendingStamp)", trigger);
        StringAssert.Contains("decoy.RequestCatch(pendingTargetAt, pendingStamp)", trigger);
        StringAssert.Contains("decoy.RoutePosition", trigger);

        string authority = File.ReadAllText(Path.Combine(root, "Monster/GrabKillAuthority.cs"));
        StringAssert.Contains("GrabDodgeLedger.WasDodgingAt(cookie, SeenAt(claim))", authority);
        StringAssert.Contains("float claimAge = WindupAdjustedAge(rawClaimAge);", authority);
        StringAssert.DoesNotContain("onMap && cookie.IsDodgeInvulnerable", authority, "dodge is judged at the grab start");

        string mc = File.ReadAllText(Path.Combine(root, "Monster/MonsterController.cs"));
        StringAssert.Contains("public void CancelGrabKillForCookie(int cookieViewId, string reason = null)", mc);
        StringAssert.Contains("public void CancelGrabKillForDecoy(int decoyId, string reason = null)", mc);
        StringAssert.Contains("public void CancelGrabKill(string reason = null)", mc, "kept for callers not yet moved");
    }
}
