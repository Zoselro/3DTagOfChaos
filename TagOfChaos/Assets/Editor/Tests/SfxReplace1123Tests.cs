using NUnit.Framework;
using UnityEditor;

// Plan.md/SfxReplacePlan.md — 효과음 13개 교체(2026-11-23): 공유하던 소리 ID 분리와 새 ID의 재생 규칙.
public class SfxReplace1123Tests
{
    private static SoundCatalogSO Catalog => AssetDatabase.LoadAssetAtPath<SoundCatalogSO>("Assets/Resources/Audio/SoundCatalog.asset");

    private static SoundCatalogSO.Entry Entry(SoundId id)
    {
        Assert.IsTrue(Catalog.TryGet(id, out SoundCatalogSO.Entry e), id + " has a catalog entry");
        Assert.IsTrue(e.HasClip, id + " has a clip");
        return e;
    }

    [Test]
    public void NewSounds_HaveClipsAndSpatialRules()
    {
        var giantStep = Entry(SoundId.GiantStep);
        Assert.AreEqual(SoundSpace.World3D, giantStep.space);
        Assert.AreEqual(3, giantStep.clips.Length, "three giant steps cut from one file");
        var attack = Entry(SoundId.GiantAttack);
        Assert.AreEqual(SoundSpace.World3D, attack.space, "giant attack fades with distance (Q3)");
        Assert.AreEqual(120f, attack.maxDistance, 0.01f);
        Assert.AreEqual(SoundSpace.World3D, Entry(SoundId.HeliHatRotor).space);
        Assert.AreEqual(SoundSpace.World3D, Entry(SoundId.ColaCannonFire).space);
        Assert.AreEqual(SoundSpace.World3D, Entry(SoundId.SkyCannonFire).space);
        Assert.AreEqual(SoundSpace.World3D, Entry(SoundId.GumBurst).space);
        Assert.AreEqual(2, Entry(SoundId.MonsterStep).clips.Length, "two monster steps cut from one file");
    }

    // Request1202 #25·#27: warp arrival knock and bazooka charge beeps — 3D, numbers fixed (escape-items plays them by these ids).
    [Test]
    public void WarpKnockAndBazookaBeep_Are3DWithClips()
    {
        Assert.AreEqual(526, (int)SoundId.MonsterWarpKnock);
        Assert.AreEqual(527, (int)SoundId.BazookaChargeBeep);
        var knock = Entry(SoundId.MonsterWarpKnock);
        var beep = Entry(SoundId.BazookaChargeBeep);
        Assert.AreEqual(SoundSpace.World3D, knock.space);
        Assert.AreEqual(SoundSpace.World3D, beep.space);
        Assert.AreEqual(2f, beep.clips[0].length, 0.05f, "four ticks over 2 s, played once");
        Assert.Less(knock.clips[0].length, 1f, "three short knocks");
    }

    // Request1202 9.4: held tone after the warning — same 3D settings as the beep, short seamless loop clip.
    [Test]
    public void BazookaChargeHold_MatchesBeepAndLoopsShort()
    {
        Assert.AreEqual(528, (int)SoundId.BazookaChargeHold);
        var beep = Entry(SoundId.BazookaChargeBeep);
        var hold = Entry(SoundId.BazookaChargeHold);
        Assert.IsTrue(hold.HasClip);
        Assert.AreEqual(beep.space, hold.space);
        Assert.AreEqual(beep.bus, hold.bus);
        Assert.AreEqual(beep.volume, hold.volume, 1e-4f);
        Assert.AreEqual(beep.maxDistance, hold.maxDistance, 1e-4f);
        Assert.AreEqual(0.5f, hold.clips[0].length, 0.01f, "650 whole 1.3 kHz cycles");
    }

    // 공유하던 ID를 나눴다: 대포는 섬광탄·물풍선 소리를, 거인은 술래·마녀 발소리를, 껌 수류탄은 슬라임 '철퍽'을 더 쓰지 않는다.
    [Test]
    public void SharedSounds_AreSplit()
    {
        string Src(string p) => System.IO.File.ReadAllText("Assets/02. Scripts/" + p);
        string cola = Src("Escape/ColaCannonView.cs"), sky = Src("Escape/SkyCannonView.cs");
        StringAssert.Contains("SoundId.ColaCannonFire", cola);
        StringAssert.Contains("SoundId.SkyCannonFire", sky);
        foreach (string s in new[] { cola, sky })
        {
            StringAssert.DoesNotContain("SoundId.FlashBang", s);
            StringAssert.DoesNotContain("SoundId.BalloonSplash", s);
        }
        string giant = Src("Escape/Giant/GiantPresenter.cs");
        StringAssert.Contains("SoundId.GiantStep", giant);
        StringAssert.Contains("SoundId.GiantAttack", giant);
        StringAssert.DoesNotContain("SoundId.MonsterStep", giant);
        StringAssert.DoesNotContain("SoundId.WitchStep", giant);
        // StringAssert.Contains("SoundId.GumBurst", Src("Escape/ToolHitReceiver.cs"));
        StringAssert.Contains("SoundId.GumBurst", Src("Escape/Tools/GumTrapBehavior.cs"));   // AgentPlan.md 4.2: gum hit effect moved to its tool behavior
        StringAssert.Contains("SoundId.GumSplat", Src("Unit/CookieLifeStatePresenter.cs"), "slime splat keeps its sound (Q4)");
        StringAssert.Contains("SoundId.HeliHatRotor", Src("Escape/HatFlight.cs"));
    }
}
