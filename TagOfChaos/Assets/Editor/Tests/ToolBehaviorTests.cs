using System;
using System.Linq;
using NUnit.Framework;

// AgentPlan.md 4.2 guard: every ToolKind has exactly one behavior, and the rules that moved out of ToolSO/ToolUser/DecoyHit
// keep the exact values of the old kind comparisons.
public class ToolBehaviorTests
{
    // Live kinds only — RemovedHammer (0) keeps its number but has no behavior (Request1202 P2 #22).
    private static ToolKind[] AllKinds => ((ToolKind[])Enum.GetValues(typeof(ToolKind))).Where(k => k != ToolKind.RemovedHammer).ToArray();

    [Test]
    public void EveryToolKind_HasExactlyOneBehavior()
    {
        ToolBehaviors table = ToolBehaviors.Default;
        foreach (ToolKind kind in AllKinds)
        {
            Assert.AreEqual(1, table.All.Count(b => b.Kind == kind), kind.ToString());
            Assert.IsTrue(table.Has(kind), kind.ToString());
            Assert.AreEqual(kind, table.For(kind).Kind, kind.ToString());
        }
        Assert.AreEqual(AllKinds.Length, table.All.Count, "no behavior for a kind that is not in ToolKind");
        Assert.IsTrue(table.All.All(b => b.GetType().IsSealed), "behaviors are sealed (one-level inheritance)");
    }

    [Test]
    public void DuplicateBehavior_IsRejected()
    {
        Assert.Throws<ArgumentException>(() => new ToolBehaviors(new StunGunBehavior(), new StunGunBehavior()));
    }

    [Test]
    public void UnlistedKind_FallsBackToDefaultBranch()
    {
        // 0 = removed hammer (name kept as RemovedHammer), 3 = removed jail balloon, 11 = removed boxing glove (numbers stay reserved in ToolKind)
        foreach (int removed in new[] { 0, 3, 11 })
        {
            var kind = (ToolKind)removed;
            string n = removed.ToString();
            Assert.AreEqual(removed == 0, Enum.IsDefined(typeof(ToolKind), kind), n);
            IToolBehavior b = ToolBehaviors.Default.For(kind);
            Assert.IsFalse(ToolBehaviors.Default.Has(kind), n);
            Assert.IsFalse(b.IsThrown || b.HitsArea || b.CanHitMonster || b.CanHitDecoy || b.UsesAimView, n);
            Assert.IsTrue(b.UsedByClick, n);
            Assert.AreEqual(SoundId.BalloonThrow, b.UseSound, n);
        }
    }

    [Test]
    public void Rules_MatchTheOldKindComparisons()
    {
        foreach (ToolKind k in AllKinds)
        {
            IToolBehavior b = ToolBehaviors.Default.For(k);
            string n = k.ToString();
            Assert.AreEqual(k == ToolKind.WaterBalloon || k == ToolKind.Flashbang || k == ToolKind.GumTrap, b.IsThrown, n);
            Assert.AreEqual(k == ToolKind.Flashbang || k == ToolKind.WaterBalloon, b.HitsArea, n);
            bool oldOne = !b.HitsArea && b.IsThrown;
            Assert.AreEqual(oldOne, b.HitsOneTarget, n);
            Assert.AreEqual(k == ToolKind.StunGun || k == ToolKind.Flashbang, b.CanHitMonster, n);
            Assert.AreEqual(k == ToolKind.StunGun || k == ToolKind.WaterBalloon || k == ToolKind.Flashbang || k == ToolKind.Bazooka, b.CanHitDecoy, n);
            Assert.AreEqual(k != ToolKind.Dismantle && k != ToolKind.HeliHat && k != ToolKind.NoiseBomb && k != ToolKind.SearchBomb
                            && k != ToolKind.Bazooka && k != ToolKind.Paraglider, b.UsedByClick, n);
            Assert.AreEqual(k == ToolKind.StunGun || k == ToolKind.WaterBalloon || k == ToolKind.Flashbang || k == ToolKind.GumTrap, b.UsesAimView, n);
            Assert.AreEqual(k == ToolKind.StunGun, b.FiresFromAim, n);
            Assert.AreEqual(k == ToolKind.Recorder, b.AimsOwnDecoy, n);
            Assert.AreEqual(k != ToolKind.SearchBomb, b.RefundsToolCooldown, n);
            Assert.AreEqual(k == ToolKind.WaterBalloon, b.TrapsInBubble, n);
            Assert.AreEqual(k == ToolKind.SearchBomb, b.HitsThrower, n);
            Assert.AreEqual(k == ToolKind.SearchBomb, b.SearchesPeople, n);
            Assert.AreEqual(k == ToolKind.Bazooka, b.HandlesOwnDecoyHits, n);
            Assert.AreEqual(k == ToolKind.Bazooka, b.FacesVelocity, n);
            Assert.AreEqual(k == ToolKind.Paraglider, b.SavesFromFall, n);
            Assert.AreEqual(OldUseSound(k), b.UseSound, n);
            Assert.AreEqual(b.UseSound, ToolUser.UseSound(k), n);
            Assert.AreEqual(b.UsesAimView, ToolUser.IsAimTool(k), n);
            Assert.AreEqual(b.CanHitDecoy, DecoyHit.CanHit(k), n);
            Assert.AreEqual(b.CanHitMonster, ToolSO.CanHitMonsterKind(k), n);
        }
    }

    [Test]
    public void ToolSO_DelegatesToItsBehavior()
    {
        var tool = UnityEngine.ScriptableObject.CreateInstance<ToolSO>();
        try
        {
            foreach (ToolKind k in AllKinds)
            {
                tool.EditorSetup(k, 1, 2f, 0.6f, 1f, 1f, 1f);
                IToolBehavior b = ToolBehaviors.Default.For(k);
                Assert.AreSame(b, tool.Behavior, k.ToString());
                Assert.AreEqual(b.IsThrown, tool.IsThrown, k.ToString());
                Assert.AreEqual(b.HitsArea, tool.HitsArea, k.ToString());
                Assert.AreEqual(b.CanHitMonster, tool.CanHitMonster, k.ToString());
                Assert.AreEqual(b.UsedByClick, tool.UsedByClick, k.ToString());
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(tool); }
    }

    private static SoundId OldUseSound(ToolKind kind)
    {
        switch (kind)
        {
            case ToolKind.StunGun: return SoundId.StunFire;
            case ToolKind.Skates: return SoundId.CookieDodge;
            case ToolKind.Pumpkin: return SoundId.PortalOpen;
            case ToolKind.ColaCannon: return SoundId.PortalOpen;
            case ToolKind.Recorder: return SoundId.UiConfirm;
            case ToolKind.NoiseBomb: return SoundId.UiToastAlert;
            case ToolKind.Bazooka: return SoundId.BazookaFire;
            default: return SoundId.BalloonThrow;
        }
    }
}
