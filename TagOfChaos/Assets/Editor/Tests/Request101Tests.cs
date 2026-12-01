using NUnit.Framework;
using UnityEngine;

// Request1009Plan.md §101 — 모자 비행 아이템 떨어뜨리기 · 거대 괴물 가로막기 추격 · 알림판 · 로켓 완성 지옥.
public class Request101Tests
{
    private static EscapeState State(int required, int maxRepaired, int rocketSlots, int rocketFilled, bool kitHalfOnRest = false)
    {
        var s = new EscapeState { RequiredBuildings = required, MaxRepairedCount = maxRepaired };
        for (int i = 0; i < rocketSlots; i++)
            s.RocketSlots.Add(new EscapeState.Slot { Accepts = new[] { "R" + i }, ItemIndex = -1, RocketFilled = i < rocketFilled, KitHalf = i >= rocketFilled && kitHalfOnRest });
        return s;
    }

    // ---------------- §101.4 로켓 완성 = 바로 지옥 ----------------

    [Test]
    public void Hell_RocketIncomplete_KeepsCookieRule()
    {
        Assert.AreEqual(0f, HellShift.Level(State(3, 0, 3, 0)), 1e-4f);
        Assert.AreEqual(0f, HellShift.Level(State(3, 0, 3, 2)), 1e-4f, "rocket slots alone do nothing");
        Assert.AreEqual(0f, HellShift.Level(State(3, 0, 3, 2, kitHalfOnRest: true)), 1e-4f, "half kit is not complete");
        Assert.AreEqual(0.5f, HellShift.Level(State(3, 1, 3, 2)), 1e-4f);
        HellTarget t = HellShift.Evaluate(State(3, 1, 3, 0));
        Assert.AreEqual(CookieBuildingTrigger.StepSeconds * 2f, t.SecondsPerUnit, 1e-3f, "one cookie step = 12 s");
    }

    [Test]
    public void Hell_RocketComplete_FullHellFast()
    {
        HellTarget t = HellShift.Evaluate(State(3, 0, 3, 3));
        Assert.AreEqual(1f, t.Level, 1e-4f);
        Assert.AreEqual(RocketCompleteTrigger.RushSeconds, t.SecondsPerUnit, 1e-4f);
        HellTarget cookie = HellShift.Evaluate(State(3, 2, 3, 3));
        Assert.AreEqual(1f, cookie.Level, 1e-4f, "already full from cookies");
        Assert.AreEqual(0f, HellShift.Level(State(3, 0, 0, 0)), 1e-4f, "no rocket slots = not complete");
        Assert.AreEqual(0f, HellShift.Level((EscapeState)null), 1e-4f);
    }

    // ---------------- §101.1 모자 → 들고 있던 것 모두 떨어뜨리기(ItemDropper) ----------------

    private sealed class FakeDropContext : IDropContext
    {
        public Vector3? Last, Takeoff;
        public bool TryLastPosition(int actor, out Vector3 at) { at = Last ?? default; return Last.HasValue; }
        public bool TryTakeoff(int actor, out Vector3 at) { at = Takeoff ?? default; return Takeoff.HasValue; }
        public Vector3 Fallback() => new Vector3(-99f, 0f, -99f);
        public float Reach => 3.5f;
    }

    private static EscapeState Held(int actor, params string[] ids)
    {
        var s = new EscapeState();
        for (int i = 0; i < ids.Length; i++) s.Items.Add(new EscapeState.Item { Id = ids[i], Loc = ItemLocation.Held, A = actor, B = i });
        s.Items.Add(new EscapeState.Item { Id = "other", Loc = ItemLocation.Held, A = actor + 1, B = 0 });
        return s;
    }

    [Test]
    public void Dropper_TakeoffDropsEverythingAroundTakeoff()
    {
        EscapeState s = Held(7, "Mat", "Balloon", "Stun");
        var ctx = new FakeDropContext { Last = new Vector3(50f, 40f, 0f), Takeoff = new Vector3(10f, 0f, 5f) };
        var w = new EscapeStateWriter(s);
        var d = new ItemDropper(() => w, ctx, p => p);
        Assert.AreEqual(3, d.DropAll(7, DropSites.Takeoff));
        for (int i = 0; i < 3; i++)
        {
            Assert.AreEqual(ItemLocation.Ground, s.Items[i].Loc);
            Assert.AreEqual(ItemDropper.Spread, Vector3.Distance(s.Items[i].Pos, ctx.Takeoff.Value), 1e-3f, "around takeoff, not 40 m up");
        }
        Assert.AreEqual(ItemLocation.Held, s.Items[3].Loc, "someone else's item stays");
        Assert.AreEqual(0, d.DropAll(7, DropSites.Takeoff), "nothing left");
    }

    [Test]
    public void DropSites_ResolveLikeBefore()
    {
        var ctx = new FakeDropContext { Last = new Vector3(0f, 0f, 0f) };
        Assert.AreEqual(new Vector3(1f, 0f, 1f), DropSites.Requested(new Vector3(1f, 0f, 1f)).Resolve(ctx, 1), "near request kept");
        Assert.AreEqual(Vector3.zero, DropSites.Requested(new Vector3(20f, 0f, 0f)).Resolve(ctx, 1), "far request → feet");
        Assert.AreEqual(new Vector3(20f, 0f, 0f), DropSites.Fixed(new Vector3(20f, 0f, 0f)).Resolve(ctx, 1), "trusted");
        Assert.AreEqual(Vector3.zero, DropSites.Takeoff.Resolve(ctx, 1), "no takeoff → last position");
        Assert.AreEqual(new Vector3(-99f, 0f, -99f), DropSites.Takeoff.Resolve(new FakeDropContext(), 1), "nothing known → fallback");
    }

    // ---------------- §101.3 알림판 ----------------

    private static int TextCount(GameObject root) => System.Linq.Enumerable.Count(root.GetComponentsInChildren<Component>(true), c => c != null && c.GetType().Name == "TextMeshProUGUI");

    private static HudNoticeBoard NewBoard(out GameObject root)
    {
        root = new GameObject("TestHud", typeof(RectTransform), typeof(Canvas));
        return HudNoticeBoard.Create(root.transform);
    }

    [Test]
    public void NoticeBoard_StacksThreeAndReusesRows()
    {
        HudNoticeBoard board = NewBoard(out GameObject root);
        try
        {
            int texts = TextCount(root);
            var lane = (StackLane)board.LaneOf(NoticeLaneKind.Toast);
            board.Post(NoticeLaneKind.Toast, new HudNotice("witch", alert: true));
            board.Post(NoticeLaneKind.Toast, new HudNotice("chests"));
            Assert.AreEqual(2, lane.VisibleCount, "both visible (before: the second wiped the first)");
            Assert.AreEqual("chests", lane.TextAt(0), "newest on top");
            Assert.AreEqual("witch", lane.TextAt(1));
            board.Post(NoticeLaneKind.Toast, new HudNotice("a"));
            board.Post(NoticeLaneKind.Toast, new HudNotice("b"));
            Assert.AreEqual(StackLane.Rows, lane.VisibleCount);
            Assert.AreEqual("b", lane.TextAt(0));
            Assert.AreEqual("chests", lane.TextAt(2), "oldest (witch) row reused");
            Assert.AreEqual(texts, TextCount(root), "no new text objects");
            board.Post(NoticeLaneKind.Toast, new HudNotice("b"));
            Assert.AreEqual(StackLane.Rows, lane.VisibleCount, "same text merged");
            StringAssert.Contains("×2", lane.TextAt(0));
        }
        finally { Object.DestroyImmediate(root); }
    }

    [Test]
    public void NoticeBoard_LanesDoNotOverlap()
    {
        HudNoticeBoard board = NewBoard(out GameObject root);
        try
        {
            float Top(NoticeLaneKind k) => board.LaneOf(k).Area.anchoredPosition.y;
            float Bottom(NoticeLaneKind k) => Top(k) - board.LaneOf(k).Area.sizeDelta.y;
            Assert.LessOrEqual(Bottom(NoticeLaneKind.Timer), 0f);
            Assert.GreaterOrEqual(Bottom(NoticeLaneKind.Timer), Top(NoticeLaneKind.Toast), "timer above toasts");
            Assert.GreaterOrEqual(Bottom(NoticeLaneKind.Toast), Top(NoticeLaneKind.Warning), "toasts above fall warning");
            board.Post(NoticeLaneKind.Warning, new HudNotice("fall"));
            Assert.IsTrue(((StickyLane)board.LaneOf(NoticeLaneKind.Warning)).IsOn);
            board.Clear(NoticeLaneKind.Warning, instant: true);
            Assert.IsFalse(((StickyLane)board.LaneOf(NoticeLaneKind.Warning)).IsOn);
            board.Post(NoticeLaneKind.Timer, new HudNotice("1:00"));
            board.Post(NoticeLaneKind.Timer, new HudNotice("0:59"));
            Assert.AreEqual("0:59", ((ValueLane)board.LaneOf(NoticeLaneKind.Timer)).Text);
        }
        finally { Object.DestroyImmediate(root); }
    }

    // ---------------- §101.2 거대 괴물 가로막기 추격 ----------------

    [Test]
    public void GiantChase_EntersAt30_HoldsTo40()
    {
        var c = new GiantChase();
        Vector3 g = Vector3.zero;
        Assert.IsFalse(c.Decide(g, new Vector3(31f, 0f, 0f), true, true).Intercepts, "31 m: not yet");
        Assert.IsTrue(c.Decide(g, new Vector3(29f, 0f, 0f), true, true).Intercepts, "29 m: chase");
        Assert.IsTrue(c.Decide(g, new Vector3(35f, 0f, 0f), true, true).Intercepts, "35 m: still chasing");
        Assert.IsFalse(c.Decide(g, new Vector3(41f, 0f, 0f), true, true).Intercepts, "41 m: released");
        Assert.IsFalse(c.Decide(g, new Vector3(5f, 0f, 0f), false, true).Intercepts, "other floor");
        Assert.IsFalse(c.Decide(g, new Vector3(5f, 0f, 0f), true, false).Intercepts, "indoors / on a ramp");
        Assert.AreEqual(FollowPursuit.Retarget, c.Decide(g, new Vector3(50f, 0f, 0f), true, true).RetargetDistance);
    }

    [Test]
    public void InterceptPursuit_LeadsAheadOfTheRunner()
    {
        Vector3 t = new Vector3(10f, 0f, 0f);
        Assert.AreEqual(0f, Vector3.Distance(new Vector3(10f, 0f, 3.6f), InterceptPursuit.LeadPoint(t, new Vector3(0f, 2f, 6f))), 1e-4f, "6 m/s walk × 0.6 s, height ignored");
        Assert.AreEqual(InterceptPursuit.MaxLead, Vector3.Distance(t, InterceptPursuit.LeadPoint(t, new Vector3(30f, 0f, 0f))), 1e-4f, "capped");
        Assert.AreEqual(t, new FollowPursuit().Goal(Vector3.zero, t, new Vector3(6f, 0f, 0f)), "old behaviour: current spot");
    }

    [Test]
    public void GiantChase_ObservesVelocity()
    {
        var c = new GiantChase();
        Assert.AreEqual(Vector3.zero, c.Observe(1, Vector3.zero, 0f));
        Vector3 v = c.Observe(1, new Vector3(1.5f, 3f, 0f), 0.25f);   // 6 m/s → 반만 반영(부드럽게)
        Assert.AreEqual(3f, v.x, 1e-3f);
        Assert.AreEqual(0f, v.y, 1e-4f);
        v = c.Observe(1, new Vector3(3f, 0f, 0f), 0.5f);
        Assert.AreEqual(4.5f, v.x, 1e-3f);
        Assert.AreEqual(Vector3.zero, c.Observe(1, new Vector3(100f, 0f, 0f), 0.75f), "teleport ignored");
        Assert.AreEqual(Vector3.zero, c.Observe(1, new Vector3(101f, 0f, 0f), 5f), "stale gap resets");
    }
}
