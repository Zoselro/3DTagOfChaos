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
        Assert.AreEqual(100.5, MonsterWarpRules.GoneAt(w), 1e-9);
        Assert.AreEqual(MonsterWarpRules.Phase.Depart, MonsterWarpRules.PhaseAt(w, 100.4));
        Assert.IsFalse(MonsterWarpRules.BodyHidden(w, 100.4, false), "visible while the departure door opens");
        Assert.IsTrue(MonsterWarpRules.BodyHidden(w, 100.5, false), "gone in the smoke");
        Assert.AreEqual(102.5, MonsterWarpRules.OpenAt(w), 1e-9, "knock wait stays 2 s");
        Assert.AreEqual(MonsterWarpRules.DoneAt(w), MonsterWarpRules.LockUntil(w, false), 1e-9);
        Assert.AreEqual(0, MonsterWarpRules.KnocksDue(w, 100.6));
        Assert.AreEqual(1, MonsterWarpRules.KnocksDue(w, 100.8));
        Assert.AreEqual(MonsterWarpRules.KnockCount, MonsterWarpRules.KnocksDue(w, 102.4));
        for (int i = 0; i < MonsterWarpRules.KnockCount; i++)
            Assert.LessOrEqual(MonsterWarpRules.KnockOffset(i) + MonsterWarpRules.KnockSeconds, MonsterWarpRules.RattleSeconds, "each knock ends before the door opens");
        Assert.AreEqual(1f, MonsterWarpRules.KnockShake(w, 100.8));
        Assert.AreEqual(0f, MonsterWarpRules.KnockShake(w, 101.4), "quiet between knocks");
        Assert.AreEqual(0f, MonsterWarpRules.KnockShake(w, 100.4), "no shake before vanishing");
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
}
