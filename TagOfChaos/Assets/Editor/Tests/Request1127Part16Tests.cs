using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Request1127 part 16: ready button in the waiting room (+ random monster when everyone is ready) and a 30 % brighter waiting room.
public class Request1127Part16Tests
{
    private static readonly int[] Slots = { 1, 2, 3, 4 };

    [Test]
    public void Ready_EveryoneButTheHost()
    {
        var ready = new HashSet<int> { 2, 3 };
        ReadyRules.Count(Slots, 1, s => ready.Contains(s), out int r, out int n);
        Assert.AreEqual(2, r); Assert.AreEqual(3, n, "the host does not ready");
        Assert.IsFalse(ReadyRules.AllReady(Slots, 1, s => ready.Contains(s)));
        ready.Add(4);
        Assert.IsTrue(ReadyRules.AllReady(Slots, 1, s => ready.Contains(s)));
        Assert.IsTrue(ReadyRules.AllReady(new[] { 1 }, 1, s => false), "host alone: nobody to wait for (room-full rule still applies)");
    }

    [Test]
    public void Start_NeedsEveryoneReady()
    {
        Assert.IsFalse(StartReadiness.IsReady(true, true, true, false), "not everyone ready");
        Assert.IsTrue(StartReadiness.IsReady(true, true, true, true));
        Assert.IsFalse(StartReadiness.IsReady(false, true, true, true), "room not full");
        Assert.IsFalse(StartReadiness.IsReady(true, false, true, true), "no monster yet");
    }

    [Test]
    public void RandomMonster_OnlyWhenEveryoneReadyAndNobodyChosen()
    {
        Assert.IsTrue(ReadyRules.ShouldPickRandom(true, true, 3, 3, false, false, false));
        Assert.IsFalse(ReadyRules.ShouldPickRandom(true, true, 2, 3, false, false, false), "someone not ready");
        Assert.IsFalse(ReadyRules.ShouldPickRandom(true, true, 3, 3, true, false, false), "cauldron already chose");
        Assert.IsFalse(ReadyRules.ShouldPickRandom(true, true, 3, 3, false, false, true), "cauldron claims being collected");
        Assert.IsFalse(ReadyRules.ShouldPickRandom(false, true, 3, 3, false, false, false), "room not full");
        Assert.IsFalse(ReadyRules.ShouldPickRandom(true, true, 0, 0, false, false, false), "alone: nobody pressed ready");
        Assert.IsFalse(ReadyRules.ShouldPickRandom(true, true, 3, 3, false, true, false), "already started");

        var rng = new System.Random(7);
        int[] one = ReadyRules.FillRandom(new int[0], Slots, 1, rng);
        Assert.AreEqual(1, one.Length);
        CollectionAssert.Contains(Slots, one[0], "anyone, the host included");
        int[] two = ReadyRules.FillRandom(new[] { 3 }, Slots, 2, rng);
        Assert.AreEqual(3, two[0], "the cauldron volunteer keeps the seat");
        Assert.AreEqual(2, two.Distinct().Count());
        Assert.AreSame(two, ReadyRules.FillRandom(two, Slots, 2, rng), "full: unchanged");
        var seen = new HashSet<int>();
        for (int i = 0; i < 200; i++) seen.Add(ReadyRules.FillRandom(new int[0], Slots, 1, rng)[0]);
        Assert.AreEqual(4, seen.Count, "every player can be picked");
    }

    [Test]
    public void ReadyKey_IsPlayerOwned_AndClearedEachRound()
    {
        CollectionAssert.Contains(NetKeys.RoundSelfPlayerKeys, NetKeys.Ready, "each player clears it when back in the waiting room");
        Assert.IsTrue(NetKeys.IsSelfKey(NetKeys.Ready));
    }

    [Test]
    public void Actions_ByRole()
    {
        bool can = false; int started = 0;
        var start = new StartGameAction(() => "S", () => can, () => started++);
        Assert.IsFalse(start.Interactable);
        start.Press(); Assert.AreEqual(0, started, "locked until everyone is ready");
        can = true; Assert.IsTrue(start.Interactable); start.Press(); Assert.AreEqual(1, started);
        Assert.IsTrue(start.Highlighted);
        var ready = new ReadyToggleAction(() => "R", () => "D", () => false);
        Assert.AreEqual("R", ready.Label, "not in a room: shows Ready");
        Assert.IsTrue(ready.Interactable);
        Assert.IsFalse(ready.Highlighted);
    }

    [Test]
    public void ListMark_AndKoreanLabels()
    {
        var root = PrefabUtility.LoadPrefabContents(WoodSkinInstaller.PlayerItemPrefab);
        try
        {
            var item = root.GetComponent<PlayerListItem>();
            StringAssert.Contains("준비 완료", new SerializedObject(item).FindProperty("readyMark").stringValue);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    [Test]
    public void WaitingRoom_Is30PercentBrighter()
    {
        string text = System.IO.File.ReadAllText(SceneBrightnessTool.LobbyScene);
        StringAssert.Contains("factor: 1.3", text, "SceneBrightness factor saved in the scene");
        StringAssert.Contains("captured: 1", text);
        Assert.AreEqual(1.3f, SceneBrightnessTool.LobbyFactor, 1e-4f);
        Color c = SceneBrightness.Scale(new Color(0.2f, 0.1f, 0.4f, 1f), 1.3f);
        Assert.AreEqual(0.26f, c.r, 1e-4f); Assert.AreEqual(1f, c.a, 1e-4f);
    }

    // Request1202Plan.md 11장 Q12: 밝기 도구가 하늘(TagOfChaos/Sky)의 _Brightness도 같은 배율로 쓴다. _Brightness가 없는 하늘은 건너뛴다.
    [Test]
    public void SceneBrightness_ScalesSkyBrightnessOnly()
    {
        Material saved = RenderSettings.skybox;
        var sky = new Material(Shader.Find(SkyProfile.ShaderName));
        var other = new Material(Shader.Find("Skybox/Procedural"));
        try
        {
            RenderSettings.skybox = sky;
            Assert.IsTrue(SceneBrightness.ApplySky(1.3f));
            Assert.AreEqual(1.3f, sky.GetFloat(SceneBrightness.SkyBrightnessProperty), 1e-4f);
            RenderSettings.skybox = other;
            Assert.IsFalse(SceneBrightness.ApplySky(1.3f), "sky without _Brightness is skipped");
            RenderSettings.skybox = null;
            Assert.IsFalse(SceneBrightness.ApplySky(1.3f), "no skybox is skipped");
        }
        finally
        {
            RenderSettings.skybox = saved;
            Object.DestroyImmediate(sky);
            Object.DestroyImmediate(other);
        }
    }

    // 대기실 하늘만 1.3배이고 맵 하늘 5개는 1(머티리얼이 씬마다 따로). 하늘 적용 메뉴를 돌린 뒤에 통과한다.
    [Test]
    public void SkyBrightness_OnlyWaitingRoomIsScaled()
    {
        var profile = AssetDatabase.LoadAssetAtPath<SkyProfile>(SkyProfile.AssetPath);
        Assert.NotNull(profile);
        foreach (SkyProfile.Entry e in profile.entries)
        {
            float expected = e.SceneName == SceneNames.GameLobby ? SceneBrightnessTool.LobbyFactor : 1f;
            Assert.AreEqual(expected, e.material.GetFloat(SkyProfile.BrightnessProperty), 1e-4f, e.SceneName);
        }
        Assert.AreEqual(profile.entries.Count, profile.entries.Select(e => e.material).Distinct().Count(), "one sky material per scene");
    }

    // ---------------- Request1202Plan.md 11.8 random monsters stay hidden ----------------

    [Test]
    public void RandomMonsterKey_WrittenWithTheFill()
    {
        CollectionAssert.AreEqual(new[] { 2 }, MonsterRoster.RandomAfterFill(null, new[] { 3 }, new[] { 3, 2 }), "cauldron volunteer is not random");
        CollectionAssert.AreEqual(new[] { 4, 1 }, MonsterRoster.RandomAfterFill(new int[0], new int[0], new[] { 4, 1 }), "all random");
        CollectionAssert.AreEqual(new[] { 4, 1 }, MonsterRoster.RandomAfterFill(new[] { 4 }, new[] { 3, 4 }, new[] { 3, 4, 1 }), "earlier random pick kept");
        CollectionAssert.IsEmpty(MonsterRoster.RandomAfterFill(new[] { 9 }, new[] { 3 }, new[] { 3 }), "left random dropped, nothing new");
        CollectionAssert.IsEmpty(MonsterRoster.RandomAfterFill(null, null, null));
    }

    [Test]
    public void RandomMonsterKey_TrimmedWithTheRoster()
    {
        CollectionAssert.AreEqual(new[] { 2 }, MonsterRoster.TrimRandom(new[] { 2, 4 }, new[] { 3, 2 }));
        Assert.IsNull(MonsterRoster.TrimRandom(new[] { 4 }, new[] { 3 }), "no random monster left: clear the key");
        Assert.IsNull(MonsterRoster.TrimRandom(new[] { 4 }, new int[0]));
        Assert.IsNull(MonsterRoster.TrimRandom(null, new[] { 3 }));
    }

    [Test]
    public void RevealText_HidesRandomMonsters()
    {
        const string format = "{0} M", local = "L", unknown = "U";
        Assert.AreEqual("L", MonsterRevealController.Choose(true, "Me", format, local, unknown), "cauldron monster sees the own text");
        Assert.AreEqual("U", MonsterRevealController.Choose(false, "", format, local, unknown), "random monster itself: nothing revealed");
        Assert.AreEqual("A M", MonsterRevealController.Choose(false, "A", format, local, unknown), "partly random: only the cauldron name");
        Assert.AreEqual("U", MonsterRevealController.Choose(false, null, format, local, unknown), "all random: no names");

        int[] visible = RoomState.VisibleMonsters(new[] { 3, 5 }, new[] { 5 });
        Assert.IsFalse(System.Array.IndexOf(visible, 5) >= 0, "random pick 5 is not a visible monster");
        Assert.IsTrue(System.Array.IndexOf(visible, 3) >= 0);
    }

    // Request1202Plan.md 11.8: 대기실 상태 문구 — 보이는 술래 이름이 없으면 이름 없는 문구(방장 / 다른 사람)
    [Test]
    public void LobbyReadyStatus_HidesRandomMonsterNames()
    {
        const string master = "M {0}", others = "O {0} {1}", masterHidden = "MH", othersHidden = "OH {0}";
        Assert.AreEqual("M A", GameLobbyController.ReadyStatusText(true, "A", "", master, others, masterHidden, othersHidden), "host, visible name");
        Assert.AreEqual("O A Host", GameLobbyController.ReadyStatusText(false, "A", "Host", master, others, masterHidden, othersHidden), "guest, visible name");
        Assert.AreEqual("MH", GameLobbyController.ReadyStatusText(true, "", "", master, others, masterHidden, othersHidden), "host, all random");
        Assert.AreEqual("OH Host", GameLobbyController.ReadyStatusText(false, "", "Host", master, others, masterHidden, othersHidden), "guest, all random");
        Assert.AreEqual("OH Host", GameLobbyController.ReadyStatusText(false, null, "Host", master, others, masterHidden, othersHidden), "null names count as hidden");
    }

    // 11.8: 대기실 패널 프리팹에 이름 없는 문구가 들어 있고 인자 수가 맞다(방장: 인자 없음, 다른 사람: {0} = 방장)
    [Test]
    public void LobbyReadyStatus_HiddenTextsSetInPanelPrefab()
    {
        var panel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/Scene/GameLobbyPanel/GameLobbyPanel.prefab");
        Assert.IsNotNull(panel);
        var controller = panel.GetComponentInChildren<GameLobbyController>(true);
        Assert.IsNotNull(controller);
        var so = new SerializedObject(controller);
        string master = so.FindProperty("readyForMasterHiddenFormat").stringValue;
        string others = so.FindProperty("readyForOthersHiddenFormat").stringValue;
        Assert.IsFalse(string.IsNullOrEmpty(master));
        Assert.IsFalse(string.IsNullOrEmpty(others));
        Assert.IsFalse(master.Contains("{"), "host text takes no argument");
        Assert.IsTrue(others.Contains("{0}") && !others.Contains("{1}"), "guest text takes the host name only");
        Assert.DoesNotThrow(() => string.Format(others, "Host"));
    }
}
