using NUnit.Framework;
using UnityEngine;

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

    // 흩어지며 달리는 분신(초속 5.85 m): 선딜레이를 시작한 순간 본 위치·시각을 0.3 s + 지연 뒤 받아도 경로와 맞는다.
    private static DecoyRouteBook RunningClone(int id, double startAt)
    {
        var book = new DecoyRouteBook(null);
        var route = new DecoyRoute
        {
            StartAt = startAt, Gait = DecoyGait.Run, Speed = 5.85f, FaceYaw = float.NaN,
            Points = new[] { Vector3.zero, new Vector3(60f, 0f, 0f) },
        };
        route.HoldUntil = route.TravelSeconds;
        book.SetLocal(id, route);
        return book;
    }

    [Test]
    public void DecoyCatch_RunningCloneSeenAtTheWindupStartMatchesTheRoute()
    {
        const int id = 1;
        DecoyRouteBook book = RunningClone(id, 8.0);
        Assert.IsTrue(book.TryGet(id, out DecoyRoute route));
        double windupStart = 11.0, now = windupStart + GrabTiming.WindupSeconds + 0.1;
        Vector3 seen = DecoyRoute.Sample(route, windupStart).Position;
        float age = (float)(now - windupStart);
        Assert.IsTrue(DecoyCatchHandler.ClaimFresh(age));
        Assert.Less(DecoyCatchHandler.PathError(book, id, seen, now - age, now), 0.3f);
        Assert.Greater(Vector3.Distance(seen, DecoyRoute.Sample(route, now).Position), 2f, "the clone ran on during the windup");
    }

    [Test]
    public void DecoyCatch_PositionDrawnLongBeforeTheStampDoesNotMatch()
    {
        // 위치는 1.5 s 전에 그린 것인데 시각은 지금 찍었다(긴 프레임) — 경로 대조가 거절한다. 그래서 DecoyView.RouteStamp를 위치와 짝으로 싣는다.
        const int id = 1;
        DecoyRouteBook book = RunningClone(id, 8.0);
        book.TryGet(id, out DecoyRoute route);
        double stamp = 11.0, now = stamp + GrabTiming.WindupSeconds;
        Vector3 stale = DecoyRoute.Sample(route, stamp - 1.5).Position;
        Assert.Greater(DecoyCatchHandler.PathError(book, id, stale, stamp, now), NetSecurityRules.GrabClaimPathTolerance);
    }
}
