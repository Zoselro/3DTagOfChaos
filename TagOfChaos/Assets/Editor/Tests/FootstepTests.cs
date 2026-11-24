using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;

// Plan.md/FootstepPlan.md — 발이 땅에 닿을 때마다 발소리(쿠키·AI 미끼·술래·거대 괴물): FootstepClock 셈과 FootGaits 표가 동작 클립과 맞는지.
public class FootstepTests
{
    private static readonly FootGait TwoFeet = new FootGait("Run", 1, new[] { "L", "R" }, new[] { 0.25f, 0.75f });

    [Test]
    public void Crossings_CountsEachBeatOnce()
    {
        Assert.AreEqual(0, FootstepClock.Crossings(0.1f, 0.2f, 0.25f));
        Assert.AreEqual(1, FootstepClock.Crossings(0.2f, 0.3f, 0.25f));
        Assert.AreEqual(0, FootstepClock.Crossings(0.25f, 0.3f, 0.25f), "the start is exclusive (no double count)");
        Assert.AreEqual(1, FootstepClock.Crossings(0.9f, 1.1f, 0.007f), "wraps across the loop seam");
        Assert.AreEqual(3, FootstepClock.Crossings(0.1f, 3.0f, 0.25f), "several loops in one step");
        Assert.AreEqual(0, FootstepClock.Crossings(0.5f, 0.4f, 0.25f), "going backwards never counts");
    }

    [Test]
    public void Advance_ReportsFeetInOrder_AndStartsFresh()
    {
        var clock = new FootstepClock(TwoFeet);
        var feet = new List<int>();
        System.Action<int> onStep = feet.Add;
        Assert.AreEqual(0, clock.Advance(0.6f, onStep), "first value only sets the start (no burst on entering the state)");
        Assert.AreEqual(1, clock.Advance(0.8f, onStep));
        Assert.AreEqual(1, clock.Advance(1.3f, onStep));
        CollectionAssert.AreEqual(new[] { 1, 0 }, feet, "right foot at 0.75, then left foot at 1.25");

        feet.Clear();
        Assert.AreEqual(4, clock.Advance(3.3f, onStep), "a long frame passes four beats");
        CollectionAssert.AreEqual(new[] { 0, 1 }, feet, "but each foot sounds once per frame");

        clock.Reset();
        Assert.AreEqual(0, clock.Advance(0.3f, onStep), "after Reset it counts from the next value");
        Assert.AreEqual(0, clock.Advance(0.2f, onStep), "a lower value (state replayed from the start) restarts quietly");
        Assert.AreEqual(1, clock.Advance(0.3f, null), "null callback still counts (giant passes beats while stomping)");
    }

    [Test]
    public void Gaits_MatchAnimationClips()
    {
        foreach (FootGait gait in new[] { FootGaits.CookieRun, FootGaits.MonsterWalk, FootGaits.WitchWalk, FootGaits.GiantWalk })
        {
            Assert.IsTrue(FootContactMeasure.TrySource(gait, out GameObject source, out AnimationClip clip), "model and clip for " + gait.Feet[0]);
            List<float>[] contacts = FootContactMeasure.Measure(source, clip, gait.Feet);
            Assert.AreEqual(gait.Feet.Length, gait.Phases.Length);
            for (int i = 0; i < gait.Feet.Length; i++)
            {
                string who = clip.name + " " + gait.Feet[i];
                // 이음매에서 한 걸음 빠질 수 있다(거대 괴물 뒤 왼발) — 박자로 채우므로 걸음 수 - 1까지 허용.
                Assert.That(contacts[i].Count, Is.InRange(Mathf.Max(1, gait.StepsPerLoop - 1), gait.StepsPerLoop), who + " contacts per loop");
                foreach (float at in contacts[i])
                {
                    float beat = at * gait.StepsPerLoop - Mathf.Floor(at * gait.StepsPerLoop);
                    Assert.That(Mathf.Abs(FootContactMeasure.PhaseDelta(beat, gait.Phases[i])), Is.LessThan(0.06f),
                        who + " lands at " + at.ToString("F3") + " — re-measure with Tools/TagOfChaos/Audio/Measure Foot Contacts");
                }
            }
        }
    }

    [Test]
    public void Controllers_UseMeasuredClips()
    {
        AnimationClip run = FootContactMeasure.StateClip(FootContactMeasure.CookieController, FootGaits.CookieRun.StateName);
        AnimationClip walk = FootContactMeasure.StateClip(FootContactMeasure.MonsterController, FootGaits.MonsterWalk.StateName);
        Assert.IsNotNull(run, "PlayerAnimator has the Run state");
        Assert.IsNotNull(walk, "MonsterAnimator has the Walk state");
        Assert.AreEqual("Cookie_Run", run.name);
        Assert.AreEqual(0.533f, run.length, 0.01f);
        Assert.AreEqual(1.6f, walk.length, 0.01f);
        var giant = UnityEditor.AssetDatabase.LoadAssetAtPath<GiantSettingsSO>(FootContactMeasure.GiantSettingsPath);
        Assert.AreEqual(5.967f, giant.WalkClip.length, 0.01f);
    }

    [Test]
    public void FootstepSources_UseTheClock()
    {
        string root = Path.Combine(Application.dataPath, "02. Scripts");
        foreach (string rel in new[] { "Audio/CookieAudio.cs", "Audio/MonsterAudio.cs", "Escape/DecoyView.cs", "Escape/Giant/GiantPresenter.cs", "Escape/WitchPresenter.cs" })
        {
            string src = File.ReadAllText(Path.Combine(root, rel));
            StringAssert.Contains("FootstepClock", src, rel);
            if (!rel.Contains("Witch")) StringAssert.DoesNotContain("StepInterval", src, rel + " no longer plays steps on a fixed timer");
        }
        StringAssert.DoesNotContain("FootUpHeight", File.ReadAllText(Path.Combine(root, "Escape/Giant/GiantPresenter.cs")), "giant no longer reads foot heights");
    }
}
