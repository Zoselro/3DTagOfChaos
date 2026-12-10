using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// Request1202Plan.md 2장 P1 escape-items 단계 — 껌 표시 종류 거르기(#18), 철창 부수기 처리기(#10), 봉인 중 순간이동·바주카 거절(#9),
// 사이렌 철창 방향 표시(#11), 수색 폭탄 값(#12), 녹음기 조준(#13).
public class Request1202ItemTests
{
    private static EscapeState WithEffect(int actor, double at, MonsterEffectKind kind)
    {
        var s = new EscapeState();
        s.Slows.Add(new EscapeState.Slow { Actor = actor, At = at, Kind = kind });
        return s;
    }

    // ---------------- 껌 표시(GumTrapPresenter가 쓰는 LatestHit) ----------------

    [Test]
    public void GumLatestHit_IgnoresDecoyCatch()
    {
        EscapeState s = WithEffect(2, 10, MonsterEffectKind.DecoyCatch);
        Assert.IsNull(GumTrapRules.LatestHit(s, 2), "AI catch is not gum");
        Assert.IsFalse(GumTrapRules.IsGum(MonsterEffectKind.DecoyCatch));
        Assert.IsTrue(GumTrapRules.IsGum(MonsterEffectKind.GumHit));
        Assert.IsTrue(GumTrapRules.IsGum(MonsterEffectKind.GumPuddle));
    }

    [Test]
    public void GumLatestHit_PicksNewestGumRecord()
    {
        EscapeState s = WithEffect(2, 10, MonsterEffectKind.GumHit);
        s.Slows.Add(new EscapeState.Slow { Actor = 2, At = 11, Kind = MonsterEffectKind.GumPuddle });
        s.Slows.Add(new EscapeState.Slow { Actor = 2, At = 12, Kind = MonsterEffectKind.DecoyCatch });
        s.Slows.Add(new EscapeState.Slow { Actor = 3, At = 13, Kind = MonsterEffectKind.GumHit });
        Assert.AreEqual(11.0, GumTrapRules.LatestHit(s, 2));
        Assert.AreEqual(13.0, GumTrapRules.LatestHit(s, 3));
    }

    // ---------------- #10 철창 부수기 처리기 ----------------

    [Test]
    public void CageBreak_IsHandledByCageBreakHandler()
    {
        EscapeCatalogSO catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        try
        {
            var authority = new EscapeAuthority(null, catalog, null);
            FieldInfo field = typeof(EscapeAuthority).GetField("handlers", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            var table = (Dictionary<EscapeOp, IEscapeRequestHandler>)field.GetValue(authority);
            Assert.IsTrue(table.TryGetValue(EscapeOp.CageBreak, out IEscapeRequestHandler handler));
            Assert.IsInstanceOf<CageBreakHandler>(handler);
            Assert.IsTrue(handler.NeedsTrustedPosition, "a monster that just teleported impossibly cannot break a cage");
            // 상태가 없으면(판 시작 전) 받지 않는다 — Host.TryBreakCage가 false
            Assert.IsFalse(handler.Handle(new EscapeRequest { Op = EscapeOp.CageBreak, Sender = 1, A = 1, Pos = Vector3.zero }));
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void CageSlamPoint_IsOnTheRingTowardTheMonster()
    {
        Vector3 center = new Vector3(10f, 2f, 0f);
        Vector3 p = SirenCageSlamTarget.RingPoint(center, 8f, new Vector3(30f, 0f, 0f));
        Assert.AreEqual(18f, p.x, 1e-4f);
        Assert.AreEqual(0f, p.z, 1e-4f);
        Assert.AreEqual(2f + SlamRules.HighHand, p.y, 1e-4f, "waist-high slam");
        Vector3 same = SirenCageSlamTarget.RingPoint(center, 8f, center);
        Assert.AreEqual(8f, Vector2.Distance(new Vector2(same.x, same.z), new Vector2(center.x, center.z)), 1e-4f, "monster at the centre still gets a ring point");
    }

    // ---------------- #9 봉인 중 순간이동·바주카 거절 ----------------

    [Test]
    public void Warp_RefusedWhileSealedByGum()
    {
        EscapeState s = WithEffect(1, 100, MonsterEffectKind.GumHit);
        s.Buildings.Add(new EscapeState.Building { MaterialId = "Oil", Active = true, ItemIndex = 0 });
        Assert.IsFalse(MonsterWarpRules.AllowsUnsealed(s, 1, 0, true, true, 20f, 10f, 104.9), "sealed for 5 s");
        Assert.IsTrue(MonsterWarpRules.AllowsUnsealed(s, 1, 0, true, true, 20f, 10f, 105.1), "seal over");
        Assert.IsTrue(MonsterWarpRules.AllowsUnsealed(s, 2, 0, true, true, 20f, 10f, 102), "other monster");
        s.Slows[0] = new EscapeState.Slow { Actor = 1, At = 100, Kind = MonsterEffectKind.GumPuddle };
        Assert.IsTrue(MonsterWarpRules.AllowsUnsealed(s, 1, 0, true, true, 20f, 10f, 101), "a puddle only slows");
    }

    [Test]
    public void Bazooka_RefusedWhileSealedByGum()
    {
        EscapeState s = WithEffect(1, 100, MonsterEffectKind.GumHit);
        Assert.IsTrue(BazookaRules.SealBlocksFire(s, 1, 103));
        Assert.IsFalse(BazookaRules.SealBlocksFire(s, 1, 105.1));
        Assert.IsFalse(BazookaRules.SealBlocksFire(WithEffect(1, 100, MonsterEffectKind.DecoyCatch), 1, 101), "AI catch only slows");
        Assert.IsFalse(BazookaRules.SealBlocksFire(null, 1, 101));
    }

    // ---------------- #11 사이렌 철창 방향 표시 ----------------

    [Test]
    public void SirenMarker_OnlyWhenOffScreen()
    {
        Assert.IsTrue(SirenTrapPresenter.IsOnScreen(new Vector3(0.5f, 0.5f, 10f)));
        Assert.IsFalse(SirenTrapPresenter.IsOnScreen(new Vector3(1.2f, 0.5f, 10f)), "right of the screen");
        Assert.IsFalse(SirenTrapPresenter.IsOnScreen(new Vector3(0.5f, 0.5f, -3f)), "behind the camera");
        Assert.Greater(SirenTrapPresenter.BeaconXRayFill, 0.25f, "stronger than the material default");
        Assert.Greater(SirenTrapPresenter.BeaconWidthScale, 1f);
    }

    // ---------------- #12 수색 폭탄 ----------------

    [Test]
    public void SearchBomb_SixteenMetres_BurstsOnTouch()
    {
        var tool = UnityEditor.AssetDatabase.LoadAssetAtPath<ToolSO>("Assets/03. SO/Escape/Tools/Tool_SearchBomb.asset");
        var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<ProjectileConfigSO>("Assets/03. SO/Escape/Projectiles/Projectile_SearchBomb.asset");
        Assert.IsNotNull(tool);
        Assert.IsNotNull(cfg);
        Assert.AreEqual(16f, tool.HitRadius, 1e-4f);
        Assert.AreEqual(16f, cfg.maxRange, 1e-4f);
        Assert.AreEqual(16f * 10f / 12f, cfg.baseRange, 1e-3f, "sky aim keeps the old 10:12 ratio");
        Assert.AreEqual(0f, cfg.fuseAfterImpact, 1e-4f);
        Assert.IsFalse(cfg.burstOnImpact, "burstOnImpact stays off (it is the water balloon rule)");
    }

    // ---------------- #13 녹음기 조준 ----------------

    [Test]
    public void RecorderAim_TwentyDegreesFortyMetres_WithinHostReach()
    {
        Assert.AreEqual(20f, ToolUser.RecorderAimAngle);
        Assert.AreEqual(40f, ToolUser.RecorderAimRange);
        Assert.GreaterOrEqual(EscapeAuthority.RecorderReach, ToolUser.RecorderAimRange);
    }

    // ---------------- 4장 P3 A2: #25 순간이동 출발 문·노크, #27 바주카 충전, #29 계단 입구 안내 ----------------

    [Test]
    public void Warp_DepartDoorThenKnocks_AllDerivedFromAt()
    {
        var w = new EscapeState.Warp { Actor = 1, Building = 0, At = 100 };
        Assert.AreEqual(101.3, MonsterWarpRules.GoneAt(w), 1e-4, "Request1206 door rises, opens, monster walks in: 1.3 s");
        Assert.AreEqual(MonsterWarpRules.Phase.Depart, MonsterWarpRules.PhaseAt(w, 100.4));
        Assert.IsFalse(MonsterWarpRules.BodyHidden(w, 101.2, false), "visible while walking into the departure door");
        Assert.IsTrue(MonsterWarpRules.BodyHidden(w, 101.31, false), "gone in the smoke");
        Assert.AreEqual(103.3, MonsterWarpRules.OpenAt(w), 1e-4, "knock wait stays 2 s");
        Assert.AreEqual(MonsterWarpRules.DoneAt(w), MonsterWarpRules.LockUntil(w, false), 1e-9);
        Assert.AreEqual(0, MonsterWarpRules.KnocksDue(w, 101.4));
        Assert.AreEqual(1, MonsterWarpRules.KnocksDue(w, 101.6));
        Assert.AreEqual(MonsterWarpRules.KnockCount, MonsterWarpRules.KnocksDue(w, 103.2));
        for (int i = 0; i < MonsterWarpRules.KnockCount; i++)
            Assert.LessOrEqual(MonsterWarpRules.KnockOffset(i) + MonsterWarpRules.KnockSeconds, MonsterWarpRules.RattleSeconds, "each knock ends before the door opens");
        Assert.AreEqual(1f, MonsterWarpRules.KnockShake(w, 101.6));
        Assert.AreEqual(0f, MonsterWarpRules.KnockShake(w, 102.2), "quiet between knocks");
        Assert.AreEqual(0f, MonsterWarpRules.KnockShake(w, 100.4), "no shake before vanishing");
    }

    // ---------------- Request1206 순간이동 출발 문·행동 막기·쿨타임(Request1202Plan §5.4) ----------------

    [Test]
    public void Warp1206_TimelineFromAt()
    {
        var w = new EscapeState.Warp { Actor = 1, Building = 0, At = 100 };
        Assert.AreEqual(100.4, MonsterWarpRules.DoorOpenAt(w), 1e-4);
        Assert.AreEqual(100.7, MonsterWarpRules.WalkInAt(w), 1e-4);
        Assert.AreEqual(101.9, MonsterWarpRules.DoorGoneAt(w), 1e-4);
        Assert.AreEqual(103.8, MonsterWarpRules.EndAt(w), 1e-4);
        Assert.AreEqual(3.8f, MonsterWarpRules.TotalSeconds, 1e-4f);
        Assert.AreEqual(MonsterWarpRules.DoneAt(w), MonsterWarpRules.LockUntil(w, true), 1e-9, "hatch rise also ends at 3.8 s");
        Assert.AreEqual(0f, MonsterWarpRules.DepartDoorRise01(w, 100.0), 1e-6f);
        Assert.AreEqual(1f, MonsterWarpRules.DepartDoorRise01(w, 100.45), 1e-6f);
        Assert.AreEqual(1f, MonsterWarpRules.DepartDoorRise01(w, 101.5), 1e-6f, "stays up while closing");
        Assert.AreEqual(0f, MonsterWarpRules.DepartDoorRise01(w, 101.95), 1e-6f, "sunk after 1.9 s");
        Assert.AreEqual(0f, MonsterWarpRules.DepartDoorOpen01(w, 100.35), 1e-6f, "closed while rising");
        Assert.AreEqual(1f, MonsterWarpRules.DepartDoorOpen01(w, 101.0), 1e-6f);
        Assert.AreEqual(0f, MonsterWarpRules.DepartDoorOpen01(w, 101.65), 1e-6f, "closed after vanishing");
        Assert.IsTrue(MonsterWarpRules.DepartDoorVisible(w, 101.8));
        Assert.IsFalse(MonsterWarpRules.DepartDoorVisible(w, 102.0));
        Assert.AreEqual(0f, MonsterWarpRules.WalkIn01(w, 100.65), 1e-6f);
        Assert.AreEqual(1f, MonsterWarpRules.WalkIn01(w, 101.31), 1e-6f);
        Assert.IsTrue(MonsterWarpRules.WalkingAt(w, 100.8, false));
        Assert.IsFalse(MonsterWarpRules.WalkingAt(w, 100.5, false), "door still opening");
        Assert.IsTrue(MonsterWarpRules.WalkingAt(w, 103.6, false), "walking out of the closet");
        Assert.IsFalse(MonsterWarpRules.WalkingAt(w, 103.6, true), "hatch rises instead");
        Assert.AreEqual(0f, MonsterWarpRules.WalkOut01(w, 103.4), 1e-6f);
        Assert.AreEqual(1f, MonsterWarpRules.WalkOut01(w, 103.81), 1e-6f);
        Assert.AreEqual(1f, MonsterWarpRules.Fade01(w, MonsterWarpRules.GoneAt(w)), 1e-4f);
        Assert.AreEqual(0f, MonsterWarpRules.Fade01(w, 101.0), 1e-6f);
        Assert.AreEqual(0f, MonsterWarpRules.Fade01(w, 101.6), 1e-6f);
    }

    [Test]
    public void Warp1206_LockedOnlyDuringTheShow()
    {
        var s = new EscapeState();
        s.Warps.Add(new EscapeState.Warp { Actor = 3, Building = 1, At = 100 });
        Assert.IsFalse(MonsterWarpRules.Locked(s, 3, 99.99));
        Assert.IsTrue(MonsterWarpRules.Locked(s, 3, 100.0));
        Assert.IsTrue(MonsterWarpRules.Locked(s, 3, 103.79));
        Assert.IsFalse(MonsterWarpRules.Locked(s, 3, 103.81), "free at 3.8 s");
        Assert.IsFalse(MonsterWarpRules.Locked(s, 2, 101), "other actor");
        Assert.IsFalse(MonsterWarpRules.Locked(null, 3, 101));
    }

    [Test]
    public void Warp1206_DepartDoorInFrontOrOnTheSpotWhenBlocked()
    {
        var at = new Vector3(5f, 1f, 5f);
        var forward = new Vector3(0f, 0.5f, 2f);
        Vector3 open = MonsterWarpRules.DepartDoorRoot(at, forward, false);
        Assert.AreEqual(5f, open.x, 1e-4f);
        Assert.AreEqual(1f, open.y, 1e-4f, "door stands on the monster's ground");
        Assert.AreEqual(5f + MonsterWarpRules.DoorAhead, open.z, 1e-4f);
        Assert.AreEqual(at, MonsterWarpRules.DepartDoorRoot(at, forward, true), "blocked: on the spot");
        Vector3 face = MonsterWarpRules.DepartDoorFacing(forward) * Vector3.forward;
        Assert.AreEqual(-1f, face.z, 1e-4f, "door front faces the monster");
        Assert.AreEqual(MonsterWarpRules.DoorShrink, MonsterWarpRules.DepartDoorScale(4f), 1e-6f);
        Assert.AreEqual(1f, MonsterWarpRules.DepartDoorScale(2.5f), 1e-6f);
    }

    [Test]
    public void Warp1206_CooldownStartsAfterTheShow()
    {
        var w = new EscapeState.Warp { Actor = 1, Building = 0, At = 100 };
        Assert.AreEqual(113.8, MonsterWarpRules.ReadyClock(w, 10f), 1e-4, "At + 3.8 + 10");
        Assert.AreEqual(MonsterWarpRules.Lead + 3.8f + 10f, MonsterWarpRules.ReadyDelayFromRequest(10f), 1e-4f, "request time + Lead + 3.8 + 10");
        Assert.AreEqual(MonsterWarpRules.Lead + 3.8f, MonsterWarpRules.BusyFromRequest, 1e-4f);
    }

    [Test]
    public void Warp1206_HiddenMonsterIsUntouchable_DepartHitsResumeAfterExit()
    {
        var w = new EscapeState.Warp { Actor = 1, Building = 0, At = 100 };
        Assert.IsFalse(MonsterWarpRules.Untouchable(w, 101.0), "visible while walking in");
        Assert.IsTrue(MonsterWarpRules.Untouchable(w, 102.0));
        Assert.IsFalse(MonsterWarpRules.Untouchable(w, 103.5), "door is opening");
        Assert.AreEqual(105.8, MonsterWarpRules.DeferredEffectEnd(w, 100.3, 3f), 1e-4, "1 s passed before vanishing, 2 s left after 103.8");
        Assert.AreEqual(101.0, MonsterWarpRules.DeferredEffectEnd(w, 100.5, 0.5f), 1e-4, "ends before vanishing");
        Assert.AreEqual(102.0, MonsterWarpRules.DeferredEffectEnd(w, 99.0, 3f), 1e-4, "not warping");
    }

    [Test]
    public void BazookaCharge_FiresAfterTwoSeconds_CancelsWhenAimLost()
    {
        Assert.AreEqual(2f, BazookaRules.ChargeSeconds);
        Assert.AreEqual(BazookaRules.Charge.Idle, BazookaRules.ChargeStep(false, 0, 50, true));
        Assert.AreEqual(BazookaRules.Charge.Charging, BazookaRules.ChargeStep(true, 10, 11.9, true));
        Assert.AreEqual(BazookaRules.Charge.Fire, BazookaRules.ChargeStep(true, 10, 12, true));
        Assert.AreEqual(BazookaRules.Charge.Cancel, BazookaRules.ChargeStep(true, 10, 11, false), "aim released or cannot fire");
        Assert.AreEqual(BazookaRules.Charge.Cancel, BazookaRules.ChargeStep(true, 10, 12.5, false), "cancel wins over fire");
        Assert.IsTrue(BazookaRules.ChargeAudible(10, 10.5));
        Assert.IsFalse(BazookaRules.ChargeAudible(10, 12), "charge over");
        Assert.IsFalse(BazookaRules.ChargeAudible(0, 0.5), "0 = not charging");
    }

    [Test]
    public void BazookaChargeHold_StartsOnceAfterBeep_WhileStillCharging()
    {
        Assert.AreEqual(1.98f, BazookaRules.HoldStartSeconds);
        Assert.IsFalse(BazookaRules.ShouldStartHold(true, 1.97f, false), "beep still playing");
        Assert.IsTrue(BazookaRules.ShouldStartHold(true, BazookaRules.HoldStartSeconds, false), "boundary starts the hold");
        Assert.IsTrue(BazookaRules.ShouldStartHold(true, 3.5f, false), "late clock keeps holding instead of rewinding the beep");
        Assert.IsFalse(BazookaRules.ShouldStartHold(true, 2.5f, true), "already holding");
        Assert.IsFalse(BazookaRules.ShouldStartHold(false, 2.5f, false), "fired or cancelled");
    }

    [Test]
    public void BazookaRemoteCharge_LivesUntilZeroOrGraceEnds()
    {
        Assert.AreEqual(3f, BazookaRules.RemoteHoldGraceSeconds);
        Assert.IsTrue(BazookaRules.RemoteChargeLive(10, 12.0), "past ChargeSeconds the hold continues until 0 arrives");
        Assert.IsTrue(BazookaRules.RemoteChargeLive(10, 14.9));
        Assert.IsFalse(BazookaRules.RemoteChargeLive(10, 15.0), "stale charge capped");
        Assert.IsFalse(BazookaRules.RemoteChargeLive(0, 0.5), "0 = not charging");
    }

    [Test]
    public void StairNotice_OncePerRound_LocalSurvivorOnHeavenOnly()
    {
        Assert.IsTrue(SkyFallRules.StairNoticeDue(true, true, false));
        Assert.IsFalse(SkyFallRules.StairNoticeDue(true, true, true), "only the first time");
        Assert.IsFalse(SkyFallRules.StairNoticeDue(true, false, false), "other bodies (remote players, items)");
        Assert.IsFalse(SkyFallRules.StairNoticeDue(false, true, false), "other maps");
        Assert.Greater(SkyFallRules.StairNoticeSeconds, 0f);
        Assert.IsTrue(SkyFallRules.StairNoticeOwnsLane(true, "fall", "fall"));
        Assert.IsFalse(SkyFallRules.StairNoticeOwnsLane(true, "recorder", "fall"), "another warning took the lane: keep it");
        Assert.IsFalse(SkyFallRules.StairNoticeOwnsLane(false, "fall", "fall"), "lane already off");
        Assert.IsFalse(SkyFallRules.StairNoticeOwnsLane(true, "fall", null), "never posted");
    }
    [Test]
    public void Warp1206_StunWhileHiddenIgnored_DepartStunAfterTheShow()
    {
        var s = new EscapeState();
        s.Warps.Add(new EscapeState.Warp { Actor = 3, Building = 0, At = 100 });
        Assert.AreEqual(MonsterWarpRules.HitTiming.Ignore, MonsterWarpRules.StunTiming(s, 3, 102.0, 3f, out _, out _), "hidden: not hit");
        Assert.AreEqual(MonsterWarpRules.HitTiming.Deferred, MonsterWarpRules.StunTiming(s, 3, 100.3, 3f, out double start, out float left));
        Assert.AreEqual(103.8, start, 1e-4, "starts when the show ends");
        Assert.AreEqual(2f, left, 1e-4f, "1 s passed before vanishing");
        Assert.AreEqual(MonsterWarpRules.DeferredEffectEnd(s.Warps[0], 100.3, 3f), start + left, 1e-4);
        Assert.AreEqual(MonsterWarpRules.HitTiming.Now, MonsterWarpRules.StunTiming(s, 3, 100.5, 0.5f, out _, out float whole), "ends before vanishing");
        Assert.AreEqual(0.5f, whole, 1e-6f);
        Assert.AreEqual(MonsterWarpRules.HitTiming.Now, MonsterWarpRules.StunTiming(s, 3, 103.5, 3f, out _, out _), "door opening: normal");
        Assert.AreEqual(MonsterWarpRules.HitTiming.Now, MonsterWarpRules.StunTiming(s, 2, 102.0, 3f, out _, out _), "other actor");
        Assert.AreEqual(MonsterWarpRules.HitTiming.Now, MonsterWarpRules.StunTiming(null, 3, 102.0, 3f, out _, out _));
    }

    [Test]
    public void Warp1206_StunReceiverDefersUntilCalled()
    {
        var go = new GameObject("StunDeferTest");
        try
        {
            StunReceiver stun = go.AddComponent<StunReceiver>();
            Assert.IsFalse(stun.HasDeferred);
            stun.Defer(Time.time + 10f, () => { });
            Assert.IsTrue(stun.HasDeferred);
            Assert.IsFalse(stun.IsStunned, "nothing applied before the show ends");
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void Gum1206_StuckGumStaysDrawnWhileADeferredHitWaits()
    {
        var s = new EscapeState();
        s.Slows.Add(new EscapeState.Slow { Actor = 3, At = 99, Kind = MonsterEffectKind.GumPuddle });
        s.Slows.Add(new EscapeState.Slow { Actor = 3, At = 102.5, Kind = MonsterEffectKind.GumHit });   // departing hit pushed past the show
        Assert.AreEqual(99.0, GumTrapRules.LatestStartedHit(s, 3, 100.5).Value, 1e-9, "the stuck puddle gum keeps showing");
        Assert.AreEqual(102.5, GumTrapRules.LatestStartedHit(s, 3, 102.5).Value, 1e-9, "the deferred hit shows once it starts");
        Assert.AreEqual(102.5, GumTrapRules.LatestHit(s, 3).Value, 1e-9, "movement rules unchanged");
        Assert.IsNull(GumTrapRules.LatestStartedHit(s, 3, 98));
        Assert.IsNull(GumTrapRules.LatestStartedHit(s, 4, 100));
    }
}
