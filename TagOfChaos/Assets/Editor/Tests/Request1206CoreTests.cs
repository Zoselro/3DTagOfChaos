using NUnit.Framework;
using UnityEngine;

// Request1202Plan.md 5.4 Q11·Q13 escape-core 단계 — 순간이동 중 맞은 껌(무시·미루기), 스킬 칸 "사용 중" 텍스트 칸.
public class Request1206CoreTests
{
    private const int Monster = 2;
    private const double WarpAt = 100;

    private static EscapeState WithWarp()
    {
        var s = new EscapeState();
        s.Warps.Add(new EscapeState.Warp { Actor = Monster, Building = 0, At = WarpAt });
        return s;
    }

    private static readonly float Life = MonsterEffectRules.LifeOf(MonsterEffectKind.GumHit);

    private static EscapeState.Warp Warp => new EscapeState.Warp { Actor = Monster, Building = 0, At = WarpAt };

    [Test]
    public void EffectAt_NoWarp_IsHitTime()
    {
        Assert.AreEqual(50.0, MonsterEffectRules.EffectAt(new EscapeState(), Monster, 50, Life));
        Assert.AreEqual(50.0, MonsterEffectRules.EffectAt(null, Monster, 50, Life));
        Assert.AreEqual(WarpAt + 0.5, MonsterEffectRules.EffectAt(WithWarp(), 3, WarpAt + 0.5, Life), "other monster");
    }

    [Test]
    public void EffectAt_WhileGone_IsIgnored()
    {
        EscapeState s = WithWarp();
        Assert.IsNull(MonsterEffectRules.EffectAt(s, Monster, MonsterWarpRules.GoneAt(Warp), Life));
        Assert.IsNull(MonsterEffectRules.EffectAt(s, Monster, MonsterWarpRules.OpenAt(Warp) - 0.01, Life));
        Assert.IsTrue(MonsterEffectRules.Untouchable(s, Monster, WarpAt + 2));
    }

    [Test]
    public void EffectAt_WhileDeparting_PushedPastShow()
    {
        EscapeState s = WithWarp();
        double shift = MonsterWarpRules.EndAt(Warp) - MonsterWarpRules.GoneAt(Warp);
        Assert.AreEqual(WarpAt + shift, (double)MonsterEffectRules.EffectAt(s, Monster, WarpAt, Life), 1e-9);
        Assert.AreEqual(WarpAt + 1 + shift, (double)MonsterEffectRules.EffectAt(s, Monster, WarpAt + 1, Life), 1e-9);
    }

    [Test]
    public void EffectAt_BeforeOrAfterWarp_Unchanged()
    {
        EscapeState s = WithWarp();
        Assert.AreEqual(WarpAt - 0.1, MonsterEffectRules.EffectAt(s, Monster, WarpAt - 0.1, Life));
        double opening = MonsterWarpRules.OpenAt(Warp) + 0.1;
        Assert.AreEqual(opening, MonsterEffectRules.EffectAt(s, Monster, opening, Life), "visible again while walking out");
        double after = MonsterWarpRules.EndAt(Warp) + 1;
        Assert.AreEqual(after, MonsterEffectRules.EffectAt(s, Monster, after, Life));
    }

    // PR #5 리뷰: 끝나는 시각은 DeferredEffectEnd 하나 — 사라지기 전에 끝나는 짧은 효과는 미루지 않는다(기절 StunTiming과 같은 기준).
    [Test]
    public void EffectAt_ShortEffect_EndsBeforeVanishing_NotDeferred()
    {
        EscapeState s = WithWarp();
        double hit = WarpAt + 0.5;
        float shortDuration = (float)(MonsterWarpRules.GoneAt(Warp) - hit) - 0.1f;
        Assert.AreEqual(hit, (double)MonsterEffectRules.EffectAt(s, Monster, hit, shortDuration), 1e-9);
        Assert.AreEqual(MonsterWarpRules.DeferredEffectEnd(Warp, hit, shortDuration), hit + shortDuration, 1e-6);
        Assert.AreEqual(MonsterWarpRules.HitTiming.Now, MonsterWarpRules.StunTiming(s, Monster, hit, shortDuration, out _, out _));
    }

    [Test]
    public void EffectAt_LongEffect_Deferred_SameEndAsStun()
    {
        EscapeState s = WithWarp();
        double hit = WarpAt + 0.5;
        const float longDuration = 3f;
        double at = (double)MonsterEffectRules.EffectAt(s, Monster, hit, longDuration);
        Assert.AreEqual(MonsterWarpRules.DeferredEffectEnd(Warp, hit, longDuration), at + longDuration, 1e-6);
        Assert.AreEqual(MonsterWarpRules.HitTiming.Deferred, MonsterWarpRules.StunTiming(s, Monster, hit, longDuration, out double start, out float left));
        Assert.AreEqual(start + left, at + longDuration, 1e-4);
    }

    // 순간이동 항목은 쿨타임이 끝날 때까지 남는다(MonsterWarpRules.RemoveAt) — 연출 창(At~EndAt) 밖의 남은 항목은 효과에 끼어들지 않는다.
    [Test]
    public void EffectAt_LeftoverWarpDuringCooldown_Ignored()
    {
        EscapeState s = WithWarp();
        double during = MonsterWarpRules.EndAt(Warp) + MonsterWarpRules.Cooldown * 0.5;
        Assert.Less(during, MonsterWarpRules.RemoveAt(Warp, MonsterWarpRules.Cooldown));
        Assert.AreEqual(during, (double)MonsterEffectRules.EffectAt(s, Monster, during, Life), 1e-9);
        Assert.IsFalse(MonsterEffectRules.Untouchable(s, Monster, during));
    }

    // 출발 중 맞으면 느려짐·봉인이 연출이 끝난 뒤(EndAt) 정확히 남은 만큼 흐른다(MonsterWarpRules.DeferredEffectEnd와 같은 끝).
    [Test]
    public void DepartHit_RemainingRunsAfterShow()
    {
        double hit = WarpAt + 0.5;
        var s = WithWarp();
        double at = (double)MonsterEffectRules.EffectAt(s, Monster, hit, Life);
        s.Slows.Add(new EscapeState.Slow { Actor = Monster, At = at, Kind = MonsterEffectKind.GumHit });
        double end = MonsterWarpRules.EndAt(Warp);
        double elapsed = MonsterWarpRules.GoneAt(Warp) - hit;
        Assert.AreEqual(MonsterEffectRules.GumSlowSeconds - elapsed, MonsterEffectRules.SlowRemaining(s, Monster, end), 1e-4);
        Assert.AreEqual(MonsterEffectRules.GumSealSeconds - elapsed, MonsterEffectRules.SealRemaining(s, Monster, end), 1e-4);
        Assert.AreEqual(MonsterWarpRules.DeferredEffectEnd(Warp, hit, MonsterEffectRules.GumSealSeconds), at + MonsterEffectRules.GumSealSeconds, 1e-9);
        Assert.AreEqual(MonsterWarpRules.DeferredEffectEnd(Warp, hit, MonsterEffectRules.GumSlowSeconds), at + MonsterEffectRules.GumSlowSeconds, 1e-9);
        var x = s.Slows[0];
        Assert.IsFalse(MonsterEffectRules.ShouldRemove(x, at + MonsterEffectRules.GumSealSeconds), "TickGum keeps it until the deferred end");
        Assert.IsTrue(MonsterEffectRules.ShouldRemove(x, at + MonsterEffectRules.GumSealSeconds + MonsterEffectRules.RemoveGrace));
    }

    [Test]
    public void AddMonsterEffect_IgnoredWhileGone_DeferredWhileDeparting()
    {
        EscapeCatalogSO catalog = ScriptableObject.CreateInstance<EscapeCatalogSO>();
        try
        {
            var authority = new EscapeAuthority(null, catalog, null);
            authority.Adopt(WithWarp());
            Assert.IsFalse(authority.AddMonsterEffect(Monster, MonsterEffectKind.GumHit, WarpAt + 2));
            Assert.AreEqual(0, authority.State.Slows.Count);
            Assert.IsTrue(authority.AddMonsterEffect(Monster, MonsterEffectKind.GumHit, WarpAt + 0.5));
            Assert.AreEqual(1, authority.State.Slows.Count);
            Assert.AreEqual(WarpAt + 0.5 + (MonsterWarpRules.EndAt(Warp) - MonsterWarpRules.GoneAt(Warp)), authority.State.Slows[0].At, 1e-9);
            Assert.IsFalse(authority.AddMonsterEffect(Monster, MonsterEffectKind.GumHit, WarpAt + 2), "gone: keeps the earlier record");
            Assert.AreEqual(1, authority.State.Slows.Count);

            // 방장 교체: 새 방장은 같은 상태(Slows·Warps)를 이어받아 같은 값을 본다.
            byte[] bytes = authority.State.Encode();
            var next = new EscapeAuthority(null, catalog, null);
            next.Adopt(EscapeState.Decode(bytes));
            Assert.AreEqual(authority.State.Slows[0].At, next.State.Slows[0].At, 1e-9);
            Assert.AreEqual(MonsterEffectRules.SealRemaining(authority.State, Monster, WarpAt + 4), MonsterEffectRules.SealRemaining(next.State, Monster, WarpAt + 4), 1e-6);
        }
        finally
        {
            Object.DestroyImmediate(catalog);
        }
    }

    [Test]
    public void Texts_SkillWarpBusy_HasEnglishDefault()
    {
        EscapeTextsSO texts = ScriptableObject.CreateInstance<EscapeTextsSO>();
        try { Assert.AreEqual("In use", texts.skillWarpBusy); }
        finally { Object.DestroyImmediate(texts); }
    }

    [Test]
    public void Texts_CloneCaught_HasEnglishDefault()
    {
        EscapeTextsSO texts = ScriptableObject.CreateInstance<EscapeTextsSO>();
        try { Assert.AreEqual("It was a clone!", texts.cloneCaught); }
        finally { Object.DestroyImmediate(texts); }
    }
}
