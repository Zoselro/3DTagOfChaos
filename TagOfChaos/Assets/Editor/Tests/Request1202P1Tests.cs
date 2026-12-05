using NUnit.Framework;
using UnityEngine;

// Request1202Plan.md 2장 P1 묶음 ① escape-core 단계 — 술래 효과(느려짐·봉인)·상태 형식 v16·잡기 시간·철창 부수기 판정·스파이 지붕 표시·녹음기 거리.
public class Request1202P1Tests
{
    private static EscapeState WithEffect(int actor, double at, MonsterEffectKind kind)
    {
        var s = new EscapeState();
        s.Slows.Add(new EscapeState.Slow { Actor = actor, At = at, Kind = kind });
        return s;
    }

    // ---------------- #9·#18 술래 효과 ----------------

    [Test]
    public void GumHit_SlowsThreeAndHalfSeconds_SealsFiveSeconds()
    {
        EscapeState s = WithEffect(2, 10, MonsterEffectKind.GumHit);
        Assert.AreEqual(0.5f, MonsterEffectRules.SlowFactor(s, 2, 12));
        Assert.AreEqual(1f, MonsterEffectRules.SlowFactor(s, 2, 13.6));
        Assert.IsTrue(MonsterEffectRules.IsSealed(s, 2, 14.9));
        Assert.IsFalse(MonsterEffectRules.IsSealed(s, 2, 15.1));
        Assert.IsFalse(MonsterEffectRules.IsSealed(s, 3, 12), "other monster");
        Assert.IsFalse(MonsterEffectRules.IsSealed(s, 2, 9.9), "before the hit");
        Assert.AreEqual(3f, MonsterEffectRules.SealRemaining(s, 2, 12), 1e-4);
    }

    [Test]
    public void GumPuddle_SlowsOnly()
    {
        EscapeState s = WithEffect(2, 10, MonsterEffectKind.GumPuddle);
        Assert.AreEqual(0.5f, MonsterEffectRules.SlowFactor(s, 2, 13));
        Assert.AreEqual(1f, MonsterEffectRules.SlowFactor(s, 2, 13.6));
        Assert.IsFalse(MonsterEffectRules.IsSealed(s, 2, 11));
    }

    [Test]
    public void DecoyCatch_SlowsFiveSeconds_NoSeal()
    {
        EscapeState s = WithEffect(2, 10, MonsterEffectKind.DecoyCatch);
        Assert.AreEqual(0.5f, MonsterEffectRules.SlowFactor(s, 2, 14.9));
        Assert.AreEqual(1f, MonsterEffectRules.SlowFactor(s, 2, 15.1));
        Assert.IsFalse(MonsterEffectRules.IsSealed(s, 2, 11));
    }

    [Test]
    public void Overlap_DoesNotMultiply_LongerWins()
    {
        EscapeState s = WithEffect(2, 10, MonsterEffectKind.GumHit);
        s.Slows.Add(new EscapeState.Slow { Actor = 2, At = 12, Kind = MonsterEffectKind.DecoyCatch });
        Assert.AreEqual(0.5f, MonsterEffectRules.SlowFactor(s, 2, 13), "0.5, not 0.25");
        Assert.AreEqual(0.5f, MonsterEffectRules.SlowFactor(s, 2, 16.9), "decoy catch lasts longer than gum");
        Assert.AreEqual(1f, MonsterEffectRules.SlowFactor(s, 2, 17.1));
        Assert.AreEqual(4f, MonsterEffectRules.SlowRemaining(s, 2, 13), 1e-4);
    }

    [Test]
    public void DecoyCatchOverGumHit_SlowsOnce_GumSealKeepsItsOwnClock()
    {
        EscapeCatalogSO catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        try
        {
            var authority = new EscapeAuthority(null, catalog, null);
            authority.Adopt(new EscapeState());
            authority.AddMonsterEffect(2, MonsterEffectKind.GumHit, 10);
            authority.AddMonsterEffect(2, MonsterEffectKind.DecoyCatch, 11);
            EscapeState s = authority.State;
            Assert.AreEqual(0.5f, MonsterEffectRules.SlowFactor(s, 2, 12), "0.5 once, not 0.25");
            Assert.IsFalse(MonsterEffectRules.ShouldRemove(s.Slows[0], 14.9), "GumHit record still there at 4.9 s");
            Assert.AreEqual(MonsterEffectKind.GumHit, s.Slows[0].Kind);
            Assert.IsTrue(MonsterEffectRules.IsSealed(s, 2, 14.9));
            Assert.IsFalse(MonsterEffectRules.IsSealed(s, 2, 15.1));
            Assert.AreEqual(0.5f, MonsterEffectRules.SlowFactor(s, 2, 15.1), "decoy catch slow runs to 16 s");
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void LifeOf_IsLongerOfSlowAndSeal()
    {
        Assert.AreEqual(5f, MonsterEffectRules.LifeOf(MonsterEffectKind.GumHit));
        Assert.AreEqual(GumTrapRules.SlowSeconds, MonsterEffectRules.LifeOf(MonsterEffectKind.GumPuddle));
        Assert.AreEqual(5f, MonsterEffectRules.LifeOf(MonsterEffectKind.DecoyCatch));
        var x = new EscapeState.Slow { Actor = 1, At = 10, Kind = MonsterEffectKind.GumHit };
        Assert.IsFalse(MonsterEffectRules.ShouldRemove(x, 15.4));
        Assert.IsTrue(MonsterEffectRules.ShouldRemove(x, 15.5));
    }

    [Test]
    public void AddMonsterEffect_SameKindRestarts_OtherKindStays()
    {
        EscapeCatalogSO catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        try
        {
            var authority = new EscapeAuthority(null, catalog, null);
            authority.Adopt(new EscapeState());
            authority.AddMonsterEffect(2, MonsterEffectKind.GumHit, 10);
            authority.AddMonsterEffect(2, MonsterEffectKind.DecoyCatch, 11);
            authority.AddMonsterEffect(2, MonsterEffectKind.GumHit, 12);
            authority.AddMonsterEffect(3, MonsterEffectKind.GumHit, 12);
            Assert.AreEqual(3, authority.State.Slows.Count);
            Assert.IsTrue(MonsterEffectRules.IsSealed(authority.State, 2, 16.9), "re-hit restarts the 5 s seal");
            Assert.IsFalse(MonsterEffectRules.IsSealed(authority.State, 2, 17.1));
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void State_v16_RoundTripsEffectKind()
    {
        Assert.GreaterOrEqual(EscapeState.FormatVersion, 16, "v16 added Slow.Kind (v17 Decoy.Clone)");
        EscapeState s = WithEffect(4, 123.5, MonsterEffectKind.DecoyCatch);
        s.Slows.Add(new EscapeState.Slow { Actor = 5, At = 7, Kind = MonsterEffectKind.GumPuddle });
        EscapeState d = EscapeState.Decode(s.Encode());
        Assert.AreEqual(2, d.Slows.Count);
        Assert.AreEqual(4, d.Slows[0].Actor);
        Assert.AreEqual(123.5, d.Slows[0].At, 1e-6);
        Assert.AreEqual(MonsterEffectKind.DecoyCatch, d.Slows[0].Kind);
        Assert.AreEqual(MonsterEffectKind.GumPuddle, d.Slows[1].Kind);
    }

    // ---------------- #8 잡기 시간 ----------------

    [Test]
    public void GrabTiming_DerivesTotalAndStrike()
    {
        Assert.AreEqual(0.3f + 2.63f + 0.5f, GrabTiming.TotalSeconds, 1e-4);
        Assert.AreEqual(GrabTiming.WindupSeconds, GrabTiming.StrikeAt);
        Assert.AreEqual(GrabTiming.TotalSeconds - GrabTiming.StrikeAt, GrabTiming.AfterStrikeSeconds, 1e-4);
        Assert.AreEqual(GrabTiming.AfterStrikeSeconds, EscapeAuthority.DecoyCatchSeconds, "AI CaughtAt is stamped at the strike");
    }

    // ---------------- #10 철창 부수기 ----------------

    [Test]
    public void CageBreak_IsANewResendSafeOp()
    {
        Assert.AreEqual(35, (int)EscapeOp.CageBreak);
        Assert.IsTrue(EscapeRequest.IsResendSafe(EscapeOp.CageBreak));
        Assert.IsTrue(EscapeRequest.NotifyOnFailure(EscapeOp.CageBreak));
    }

    [Test]
    public void CageBreakAccepted_NeedsMonsterStandingCageAndReach()
    {
        var caged = new EscapeState.Bomb { Id = 1, Building = 0, CagedAt = 5 };
        float near = EscapeAuthority.InteractReach - 0.1f;
        Assert.IsTrue(EscapeAuthority.CageBreakAccepted(caged, true, false, true, near));
        Assert.IsFalse(EscapeAuthority.CageBreakAccepted(caged, false, false, true, near), "cookie");
        Assert.IsFalse(EscapeAuthority.CageBreakAccepted(caged, true, true, true, near), "sealed by gum");
        Assert.IsFalse(EscapeAuthority.CageBreakAccepted(caged, true, false, false, near), "monster far from the slam");
        Assert.IsFalse(EscapeAuthority.CageBreakAccepted(caged, true, false, true, EscapeAuthority.InteractReach + 0.1f), "slam far from the cage");
        var waiting = new EscapeState.Bomb { Id = 1, Building = -1 };
        Assert.IsFalse(EscapeAuthority.CageBreakAccepted(waiting, true, false, true, near), "not caged yet");
        var spent = caged; spent.Spent = true;
        Assert.IsFalse(EscapeAuthority.CageBreakAccepted(spent, true, false, true, near), "already released");
    }

    [Test]
    public void TryBreakCage_RejectsUnknownOrIdleTrap()
    {
        EscapeCatalogSO catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        try
        {
            var authority = new EscapeAuthority(null, catalog, null);
            Assert.IsFalse(authority.TryBreakCage(2, 1, Vector3.zero), "no state");
            var s = new EscapeState();
            s.Bombs.Add(new EscapeState.Bomb { Id = 1, Owner = 2, Building = -1, Site = -1 });
            authority.Adopt(s);
            Assert.IsFalse(authority.TryBreakCage(2, 9, Vector3.zero), "unknown trap");
            Assert.IsFalse(authority.TryBreakCage(2, 1, Vector3.zero), "trap not caged");
            Assert.IsFalse(authority.State.Bombs[0].Spent);
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void RainbowHit_RejectedWhileSealed()
    {
        EscapeCatalogSO catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        try
        {
            var authority = new EscapeAuthority(null, catalog, null);
            var s = new EscapeState();
            s.Rainbows[0] = new EscapeState.RainbowBox { Anchor = 0, State = RainbowState.Closed };
            const double now = 100.0;   // fixed clock: the PUN clock throws outside a room in EditMode
            authority.UseClock(() => now);
            s.Slows.Add(new EscapeState.Slow { Actor = 2, At = now, Kind = MonsterEffectKind.GumHit });
            authority.Adopt(s);
            var handler = new RainbowHitHandler(authority, authority);
            // The seal check runs before the reach check (which needs the scene), so a sealed monster is turned away here.
            Assert.IsFalse(handler.Handle(new EscapeRequest { Op = EscapeOp.RainbowHit, Sender = 2 }));
            Assert.AreEqual(0, authority.State.RainbowHits);
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }

    // ---------------- #13·#17 ----------------

    [Test]
    public void RecorderReach_CoversFortyMetreAim()
    {
        Assert.GreaterOrEqual(EscapeAuthority.RecorderReach, 40f);
    }

    [Test]
    public void SpyKnowledge_SpyDoesNotKnowBuildingProgress()
    {
        Assert.IsFalse(SpyKnowledge.KnowsProgress(true));
        Assert.IsTrue(SpyKnowledge.KnowsProgress(false));
        Assert.IsFalse(SpyKnowledge.KnowsWhereNeeded(true, false), "unchanged: spy still does not know which building needs what");
    }
}
