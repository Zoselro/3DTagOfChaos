using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Request1127 part 14: release prep, the giant's roar, bone/NetJump cleanup, last UI skins and removal of the old cookie-painting rule.
public class Request1127Part14Tests
{
    private static string ProjectFolder => Path.GetDirectoryName(Application.dataPath);

    // ---------------- B: roar ----------------

    [Test]
    public void Roar_IsANewShotAfterTheGiantWalksOut()
    {
        Assert.AreEqual(5.4f, GiantRules.RoarSeconds, 1e-4f);
        Assert.AreEqual(GiantRules.CircleSeconds + GiantRules.RevealSeconds + GiantRules.RoarSeconds, GiantRules.IntroSeconds, 1e-4f);
        const double appear = 100.0;
        Assert.AreEqual(GiantRules.RevealEnd(appear), GiantRules.RoarStart(appear), 1e-9);
        Assert.AreEqual(GiantRules.RoarStart(appear) + 5.4, GiantRules.RoarEnd(appear), 1e-4);

        double roar = GiantRules.RoarStart(appear);
        WitchShot At(double now, bool giant) => WitchTimeline.ShotAt(WitchMode.TimeAttack, now, false, 0, appear, 10000, false, giant);
        Assert.AreEqual(WitchShot.GiantReveal, At(roar - 0.01, true));
        Assert.AreEqual(WitchShot.GiantRoar, At(roar + 0.01, true));
        Assert.AreEqual(WitchShot.GiantRoar, At(roar + 5.39, true));
        Assert.AreEqual(WitchShot.Return, At(roar + 5.41, true), "camera returns after the roar");
        Assert.AreNotEqual(WitchShot.GiantRoar, At(roar + 0.01, false), "no giant, no roar");
        Assert.AreEqual(GiantRules.IntroSeconds, WitchTimeline.WalkStart(appear, true) - WitchTimeline.WalkStart(appear, false), 1e-4,
            "the chase starts later by the whole giant intro (roar included); the witch time itself is unchanged");
    }

    [Test]
    public void Roar_ClipAndSoundAreWired()
    {
        var settings = AssetDatabase.LoadAssetAtPath<GiantSettingsSO>("Assets/Resources/Escape/GiantSettings.asset");
        Assert.NotNull(settings.RoarClip, "GiantSettings.roarClip");
        Assert.AreEqual(5.4f, settings.RoarClip.length, 0.05f);
        Assert.AreEqual(1f, settings.SpawnChance, 1e-4f, "Q13: the giant always comes");

        Assert.AreEqual(227, (int)SoundId.GiantRoar);
        Assert.AreEqual(1, Enum.GetValues(typeof(SoundId)).Cast<SoundId>().Count(x => x == SoundId.GiantRoar), "no other sound shares 227");
        var catalog = AssetDatabase.LoadAssetAtPath<SoundCatalogSO>("Assets/Resources/Audio/SoundCatalog.asset");
        SoundCatalogSO.Entry e = catalog.Entries.First(x => x != null && x.id == SoundId.GiantRoar);
        Assert.AreEqual(SoundSpace.Flat2D, e.space, "Q7: everyone hears it at the same volume");
        Assert.AreEqual(1, e.clips.Length);
        Assert.AreEqual(5.4f, e.clips[0].length, 0.05f);
        SoundCatalogSO.Entry cough = catalog.Entries.First(x => x != null && x.id == SoundId.CoughCookie);
        Assert.AreEqual("CoughCookie", cough.clips[0].name, "the cookie cough keeps its own clip");
    }

    [Test]
    public void RoarCue_PlaysOncePerAppearance_NotForLateJoiners()
    {
        Assert.IsFalse(GiantRoarCue.ShouldPlay(9.9, 10, double.NaN), "before");
        Assert.IsTrue(GiantRoarCue.ShouldPlay(10.1, 10, double.NaN));
        Assert.IsFalse(GiantRoarCue.ShouldPlay(10.6, 10, double.NaN), "joined late: no half sound");
        var cue = new GiantRoarCue();
        Assert.IsTrue(cue.Tick(10.05, 10));
        Assert.IsFalse(cue.Tick(10.1, 10), "only once");
        Assert.IsTrue(cue.Tick(50.0, 50), "next appearance");
    }

    // ---------------- A: release prep ----------------

    [Test]
    public void SteamAppId_DevelopmentOnly_WarnsWhileStillSpacewar()
    {
        Assert.AreEqual(SteamAppIdAction.Copy, SteamAppIdRules.Decide(true, 480));
        Assert.AreEqual(SteamAppIdAction.RemoveAndWarn, SteamAppIdRules.Decide(false, 480));
        Assert.AreEqual(SteamAppIdAction.Remove, SteamAppIdRules.Decide(false, 123456));
        Assert.AreEqual(480u, SteamAppIdRules.Parse(" 480\r\n"));
        Assert.AreEqual(0u, SteamAppIdRules.Parse("x"));

        string root = Path.Combine(Path.GetTempPath(), "toc_part14_" + Guid.NewGuid().ToString("N"));
        string project = Path.Combine(root, "p"), output = Path.Combine(root, "o");
        Directory.CreateDirectory(project); Directory.CreateDirectory(output);
        try
        {
            File.WriteAllText(Path.Combine(project, SteamAppIdRules.FileName), "480");
            var rule = new SteamAppIdRule();
            Assert.IsFalse(rule.Apply(new BuildFileContext(output, project, true)).IsWarning);
            Assert.IsTrue(File.Exists(Path.Combine(output, SteamAppIdRules.FileName)), "development build gets it");
            BuildFileResult release = rule.Apply(new BuildFileContext(output, project, false));
            Assert.IsTrue(release.IsWarning, "still 480");
            Assert.IsFalse(File.Exists(Path.Combine(output, SteamAppIdRules.FileName)), "release build: left out");
        }
        finally { Directory.Delete(root, true); }
    }

    [Test]
    public void FontLicense_ShipsWithTheGame_AndIsCreditedInSettings()
    {
        string ofl = File.ReadAllText(Path.Combine(ProjectFolder, "Assets/Fonts/OFL.txt"));
        StringAssert.Contains("Copyright © 2014, 2015 Adobe Systems Incorporated", ofl);
        StringAssert.Contains("SIL OPEN FONT LICENSE Version 1.1", ofl);
        string notices = ThirdPartyNoticesRule.Compose(ProjectFolder, out int missing);
        Assert.AreEqual(0, missing);
        StringAssert.Contains("Adobe", notices);
        StringAssert.Contains("LiberationSans", notices);

        var settings = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.SettingsPrefab);
        Transform credit = settings.transform.Find("Box/" + SettingsMenuSkin.FontCreditName);
        Assert.NotNull(credit);
        Assert.AreEqual(SettingsMenuSkin.FontCreditText, Text(credit));
    }

    // ---------------- C: cleanup ----------------

    [Test]
    public void Bones_AnnounceChanges()
    {
        var go = new GameObject("Bones", typeof(Animator));
        try
        {
            var bones = new CharacterBones(go.GetComponent<Animator>());
            int changed = 0;
            bones.Changed += () => changed++;
            Assert.IsTrue(bones.Refresh());
            Assert.IsFalse(bones.Refresh(), "same avatar");
            Assert.AreEqual(1, changed);
            Assert.IsFalse(bones.BothArms, "no humanoid avatar → no arms");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
        Assert.IsFalse(new CharacterBones(null).Refresh());
    }

    [Test]
    public void NetJumpProbe_TreatsMonsterWarpsAsLegit()
    {
        var s = new EscapeState();
        s.Warps.Add(new EscapeState.Warp { Actor = 3, Building = 1, At = 100 });
        Assert.IsTrue(MonsterWarpRules.Warping(s, 3, 100.5));
        Assert.IsTrue(MonsterWarpRules.Warping(s, 3, MonsterWarpRules.DoneAt(s.Warps[0]) + 0.5));
        Assert.IsFalse(MonsterWarpRules.Warping(s, 3, 90));
        Assert.IsFalse(MonsterWarpRules.Warping(s, 2, 100.5), "other actor");
        Assert.GreaterOrEqual(NetJumpProbe.LoadGrace, 5f, "late arrivals after a scene load are placed within ~5 s");
    }

    // ---------------- D: UI ----------------

    [Test]
    public void DropdownList_AndHud_AreWood()
    {
        WoodSkinSO skin = Resources.Load<WoodSkinSO>(WoodSkinSO.ResourcePath);
        var settings = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.SettingsPrefab);
        Transform template = settings.GetComponentsInChildren<Transform>(true).First(t => t.name == "Template" && t.parent.name == "OutputDropdown");
        Assert.AreSame(skin.subPanel, template.GetComponent<Image>().sprite, "open list background");
        var item = template.GetComponentInChildren<Toggle>(true);
        Assert.AreEqual(0f, item.colors.normalColor.a, 1e-4f, "rows have no box until hovered");
        Assert.Greater(item.colors.highlightedColor.b, 0.9f, "purple when hovered");

        var go = new GameObject("Slot", typeof(RectTransform), typeof(Image));
        try
        {
            Assert.IsTrue(HudWood.Frame(go.GetComponent<Image>()));
            Assert.AreSame(skin.subPanel, go.GetComponent<Image>().sprite);
            Assert.Less(go.GetComponent<Image>().color.a, 1f, "Q11: translucent");
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }

        var core = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.CorePrefab);
        Transform chat = core.GetComponentsInChildren<Transform>(true).First(t => t.name == "PanelLogMsg");
        Assert.AreSame(skin.subPanel, chat.GetComponent<Image>().sprite);
        Assert.Less(chat.GetComponent<Image>().color.a, 1f);
        Transform input = core.GetComponentsInChildren<Transform>(true).First(t => t.name == "InputFieldChat");
        Assert.AreSame(skin.field, input.GetComponent<Image>().sprite);
        Transform placeholder = input.GetComponentsInChildren<Transform>(true).First(t => t.name == "Placeholder");
        Assert.AreEqual(HudChatSkin.Placeholder, Text(placeholder), "no English hint");
    }

    // ---------------- E: no cookie painting left ----------------

    private static readonly Regex PaintTrace = new Regex(
        @"색칠|칠한 색|칠하기|PaintCanvas|PaintStroke|PaintPhase|paintsTarget|PaintsTarget|PaintReset|PaintPick|PaintSlot|MapPaint|Paint other cookie|(CandyForest|Gingerbread|Factory|Carnival|Bakery)Paint|ColorTag");

    [Test]
    public void CookiePainting_IsGoneEverywhere()
    {
        var hits = new System.Collections.Generic.List<string>();
        foreach (string root in new[] { "Assets/02. Scripts", "Assets/Editor" })
            foreach (string path in Directory.GetFiles(Path.Combine(ProjectFolder, root), "*.cs", SearchOption.AllDirectories))
            {
                if (path.EndsWith("Request1127Part14Tests.cs")) continue; // this file names the patterns
                string[] lines = File.ReadAllLines(path);
                for (int i = 0; i < lines.Length; i++) if (PaintTrace.IsMatch(lines[i])) hits.Add($"{Path.GetFileName(path)}:{i + 1}");
            }
        CollectionAssert.IsEmpty(hits, string.Join(", ", hits.Take(20)));

        Assert.IsNull(typeof(ToolSO).GetField("paintsTarget", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance));
        Assert.IsFalse(AssetDatabase.IsValidFolder("Assets/10. Audio/SFX/Paint"));
        Assert.IsFalse(AssetDatabase.IsValidFolder("Assets/02. Scripts/ColorTag"));
        Assert.NotNull(AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/10. Audio/SFX/UI/UiReset.wav"));
        Assert.IsFalse(Enum.GetNames(typeof(MusicId)).Any(n => n.EndsWith("Paint")));
        foreach (string m in new[] { "CandyForest", "Gingerbread", "Factory", "Carnival", "Bakery" })
            Assert.NotNull(AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/10. Audio/BGM/{m}Prepare.ogg"), m);
    }

    private static string Text(Transform t)
    {
        foreach (Component c in t.GetComponents<Component>())
            if (c.GetType().Name == "TextMeshProUGUI") return new SerializedObject(c).FindProperty("m_text").stringValue;
        return null;
    }
}
