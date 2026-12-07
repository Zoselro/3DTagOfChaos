using NUnit.Framework;

// Request1207 #1·#2 아이템 쪽: AI 잡기의 받는 시각 범위(선딜레이 시작 시각 기준)와 분신 잡힘 알림 규칙.
public class Request1207ItemTests
{
    [Test]
    public void DecoyCatch_AcceptsAWindupStartStampArrivingAfterTheWindupAndLatency()
    {
        float latency = 0.15f;
        Assert.IsTrue(DecoyCatchHandler.ClaimFresh(GrabTiming.WindupSeconds + latency), "windup + latency");
        Assert.IsTrue(DecoyCatchHandler.ClaimFresh(GrabTiming.WindupSeconds + NetSecurityRules.GrabClaimMaxAge - 0.01f), "just inside windup + max age");
        Assert.IsTrue(DecoyCatchHandler.ClaimFresh(0.1f), "contact grab sent at once");
        Assert.IsTrue(DecoyCatchHandler.ClaimFresh(-0.05f), "small clock skew into the future");
    }

    [Test]
    public void DecoyCatch_RejectsStampsOlderThanWindupPlusMaxAgeOrFarInTheFuture()
    {
        Assert.IsFalse(DecoyCatchHandler.ClaimFresh(GrabTiming.WindupSeconds + NetSecurityRules.GrabClaimMaxAge + 0.05f), "too old");
        Assert.IsFalse(DecoyCatchHandler.ClaimFresh(-0.2f), "too far in the future");
    }

    [Test]
    public void CloneCaughtNotice_ShowsOnlyToTheCatcherRightAfterTheCatch()
    {
        const int me = 3, other = 5;
        var clone = new EscapeState.Decoy { Clone = true, CaughtBy = me, CaughtAt = 100.0 };
        Assert.IsTrue(DecoyView.ShowsCloneCaught(clone, me, 100.2), "catcher, just caught");
        Assert.IsFalse(DecoyView.ShowsCloneCaught(clone, other, 100.2), "other screens");
        Assert.IsFalse(DecoyView.ShowsCloneCaught(clone, -1, 100.2), "no local player");
        Assert.IsFalse(DecoyView.ShowsCloneCaught(clone, me, 100.0 + DecoyView.CloneNoticeWindow + 0.5), "old catch seen for the first time");

        var normal = new EscapeState.Decoy { Clone = false, CaughtBy = me, CaughtAt = 100.0 };
        Assert.IsFalse(DecoyView.ShowsCloneCaught(normal, me, 100.2), "ordinary AI");
        var blasted = new EscapeState.Decoy { Clone = true, CaughtBy = -me, CaughtAt = 100.0 };
        Assert.IsFalse(DecoyView.ShowsCloneCaught(blasted, me, 100.2), "bazooka blast is not a grab");
        var free = new EscapeState.Decoy { Clone = true };
        Assert.IsFalse(DecoyView.ShowsCloneCaught(free, me, 100.2), "not caught");
    }
}
