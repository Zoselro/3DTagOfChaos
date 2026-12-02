using System.IO;
using NUnit.Framework;
using UnityEngine;

// Request1202 P1 #8 술래 잡기 선·후딜레이, #9 껌 적중 봉인(괴물 화면 입구·방장 잡기 거절).
public class Request1202MonsterTests
{
    private const float Reach = 3.87f, MaxHeight = 6f;

    [Test]
    public void GrabClock_WindupThenStrikeThenRecover()
    {
        var clock = new GrabActionClock();
        clock.BeginWithWindup();
        Assert.IsTrue(clock.IsActive);
        Assert.IsTrue(clock.IsWindingUp);
        Assert.AreEqual(GrabTiming.TotalSeconds, clock.Remaining, 1e-5f);

        Assert.AreEqual(GrabActionClock.Step.None, clock.Tick(GrabTiming.WindupSeconds - 0.05f));
        Assert.IsTrue(clock.IsWindingUp, "still winding up before 0.3 s");
        Assert.AreEqual(GrabActionClock.Step.Struck, clock.Tick(0.1f), "strike once when the windup ends");
        Assert.IsFalse(clock.IsWindingUp);
        Assert.AreEqual(GrabActionClock.Step.None, clock.Tick(GrabTiming.ClipSeconds), "clip plays, then the recover hold");
        Assert.IsTrue(clock.IsActive, "recover 0.5 s keeps the action locked");
        Assert.AreEqual(GrabActionClock.Step.Ended, clock.Tick(GrabTiming.RecoverSeconds));
        Assert.IsFalse(clock.IsActive);
        Assert.AreEqual(GrabActionClock.Step.None, clock.Tick(1f));
    }

    [Test]
    public void GrabClock_LongFrameStrikesAndEnds_AtStrikeStartSkipsWindup_StopCancels()
    {
        var clock = new GrabActionClock();
        clock.BeginWithWindup();
        Assert.AreEqual(GrabActionClock.Step.Struck | GrabActionClock.Step.Ended, clock.Tick(GrabTiming.TotalSeconds + 1f));

        clock.BeginAtStrike();
        Assert.IsTrue(clock.IsActive);
        Assert.IsFalse(clock.IsWindingUp, "contact grabs start at the clip");
        Assert.AreEqual(GrabTiming.AfterStrikeSeconds, clock.Remaining, 1e-5f);

        clock.Stop();
        Assert.IsFalse(clock.IsActive);
        Assert.AreEqual(GrabActionClock.Step.None, clock.Tick(0.1f));
    }

    [Test]
    public void GrabTiming_TotalIsWindupClipRecover()
    {
        Assert.AreEqual(0.3f + 2.63f + 0.5f, GrabTiming.TotalSeconds, 1e-5f);
        Assert.AreEqual(GrabTiming.WindupSeconds, GrabTiming.StrikeAt, 1e-6f);
    }

    [Test]
    public void ShouldStrike_ChecksReachCatchableAndSealAtWindupEnd()
    {
        Vector3 m = Vector3.zero;
        Assert.IsTrue(GrabActionClock.ShouldStrike(true, false, m, new Vector3(3f, 0f, 0f), Reach, MaxHeight));
        Assert.IsFalse(GrabActionClock.ShouldStrike(true, false, m, new Vector3(4.5f, 0f, 0f), Reach, MaxHeight), "ran out of reach during the windup");
        Assert.IsFalse(GrabActionClock.ShouldStrike(true, false, m, new Vector3(0f, 7f, 1f), Reach, MaxHeight), "too high");
        Assert.IsFalse(GrabActionClock.ShouldStrike(false, false, m, new Vector3(1f, 0f, 0f), Reach, MaxHeight), "rolled or jailed");
        Assert.IsFalse(GrabActionClock.ShouldStrike(true, true, m, new Vector3(1f, 0f, 0f), Reach, MaxHeight), "sealed during the windup");
    }

    [Test]
    public void MasterInterval_UsesGrabTimingTotal()
    {
        Assert.AreEqual(GrabTiming.TotalSeconds * 0.8f, GrabKillAuthority.MinGrabInterval, 1e-5f);
        // 좌클릭 두 번의 잡힘 판정 사이는 동작 전체 길이 — 간격 검사를 통과한다.
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed,
            NetSecurityRules.GrabPreconditions(true, true, true, true, GrabTiming.TotalSeconds, GrabKillAuthority.MinGrabInterval));
        // 돌진 접촉 잡기(바로 판정) 뒤 좌클릭(선딜레이 뒤 판정)도 통과한다.
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed,
            NetSecurityRules.GrabPreconditions(true, true, true, true, GrabTiming.AfterStrikeSeconds + GrabTiming.StrikeAt, GrabKillAuthority.MinGrabInterval));
        Assert.AreEqual(NetSecurityRules.GrabVerdict.TooSoon,
            NetSecurityRules.GrabPreconditions(true, true, true, true, 1f, GrabKillAuthority.MinGrabInterval));
    }

    [Test]
    public void MasterGrab_SealedIsRejected_OtherVerdictsKept()
    {
        Assert.AreEqual(NetSecurityRules.GrabVerdict.WrongPhase, GrabKillAuthority.SealedVerdict(NetSecurityRules.GrabVerdict.Confirmed, true));
        Assert.AreEqual(NetSecurityRules.GrabVerdict.Confirmed, GrabKillAuthority.SealedVerdict(NetSecurityRules.GrabVerdict.Confirmed, false));
        Assert.AreEqual(NetSecurityRules.GrabVerdict.TooSoon, GrabKillAuthority.SealedVerdict(NetSecurityRules.GrabVerdict.TooSoon, true));
    }

    [Test]
    public void Sources_SkillEntrancesAskSeal_GrabLengthIsConstant()
    {
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        string mc = File.ReadAllText(Path.Combine(root, "Monster/MonsterController.cs"));
        StringAssert.Contains("MonsterEffectRules.IsSealed(EscapeSessions.Current.State", mc);
        StringAssert.Contains("!IsStunned && !IsSkillSealed && tentacleDash.TryStartDash(dashWindupForward)", mc);
        StringAssert.Contains("!tentacleDash.IsDashing && !IsSkillSealed)", mc);
        StringAssert.Contains("public float GrabKillDuration => GrabTiming.TotalSeconds;", mc);
        StringAssert.DoesNotContain("FindClipLength(GrabKillClipKeyword", mc, "grab length must be the same constant on every screen");

        string trigger = File.ReadAllText(Path.Combine(root, "Monster/MonsterGrabKillTrigger.cs"));
        StringAssert.Contains("!monsterController.IsSkillSealed && monsterController.Slam.TryBegin(Time.time)", trigger);
        StringAssert.Contains("monsterController.BeginGrabWindup();", trigger);

        string authority = File.ReadAllText(Path.Combine(root, "Monster/GrabKillAuthority.cs"));
        StringAssert.Contains("since, MinGrabInterval)", authority);
        StringAssert.Contains("verdict = SealedVerdict(verdict, sealedNow);", authority);
    }
}
