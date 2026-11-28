using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Request1009Plan.md §109 — 로비 스크롤·Alt 안내·업힌 채 버둥·대기실 접착 녹음기·기어 표시·달리기 소리·캐릭터별 기침·헬리 모자 Idle·
// 스파이 출구 막기·멀티 파편·바주카 뒤 처형·키 설정 탭
public class Request109Tests
{
    // ---------------- B 술래 행동 잠금 ----------------

    [Test]
    public void ActionGate_RocketInFlightBlocksGrab_UntilResultPlusGrace()
    {
        var g = new MonsterActionGate();
        Assert.IsTrue(g.TryEnter(MonsterActionKind.BazookaFire, 10f, 2.5f));
        Assert.IsFalse(g.TryEnter(MonsterActionKind.Grab, 10.5f, 3f), "로켓이 날아가는 동안 처형 불가");
        g.Leave(MonsterActionKind.BazookaFire, 11f);                       // 폭발 결과 도착
        Assert.IsFalse(g.TryEnter(MonsterActionKind.Grab, 11.2f, 3f), "결과 뒤 0.3초는 막음");
        Assert.IsTrue(g.TryEnter(MonsterActionKind.Grab, 11.31f, 3f));
    }

    [Test]
    public void ActionGate_GrabBlocksFire_AndTimesOutIfNoResult()
    {
        var g = new MonsterActionGate();
        Assert.IsTrue(g.TryEnter(MonsterActionKind.Grab, 0f, 3f));
        Assert.IsFalse(g.TryEnter(MonsterActionKind.BazookaFire, 1f, 2.5f), "처형 중 발사 불가");
        g.Leave(MonsterActionKind.BazookaFire, 1f);                          // 다른 종류 Leave는 무시
        Assert.AreEqual(MonsterActionKind.Grab, g.Busy);
        Assert.IsFalse(g.IsIdle(3.1f), "시한이 지나도 Grace 동안은 막음");
        Assert.IsTrue(g.IsIdle(3.31f));
    }

    [Test]
    public void BlastCaughtDecoy_UsesNegativeActor()
    {
        var d = new EscapeState.Decoy { CaughtBy = -7 };
        Assert.IsTrue(d.Caught); Assert.IsTrue(d.CaughtByBlast); Assert.AreEqual(7, d.Catcher);
        var g = new EscapeState.Decoy { CaughtBy = 7 };
        Assert.IsTrue(g.Caught); Assert.IsFalse(g.CaughtByBlast); Assert.AreEqual(7, g.Catcher);
    }

    // ---------------- C 캐릭터별 기침 ----------------

    [Test]
    public void CoughVoice_PerCharacter_FallsBackToOldCough()
    {
        Assert.AreEqual(SoundId.CoughCookie, CharacterCoughVoice.ForCharacter(0));
        Assert.AreEqual(SoundId.CoughMacaron, CharacterCoughVoice.ForCharacter(1));
        Assert.AreEqual(SoundId.CoughMontBlanc, CharacterCoughVoice.ForCharacter(2));
        Assert.AreEqual(SoundId.CoughAde, CharacterCoughVoice.ForCharacter(3));
        Assert.AreEqual(SoundId.CoughBungeo, CharacterCoughVoice.ForCharacter(4));
        Assert.AreEqual(SoundId.Cough, CharacterCoughVoice.ForCharacter(9));
        Assert.AreEqual(SoundId.Cough, CharacterCoughVoice.ForCharacter(-1));
    }

    [Test]
    public void SoundCatalog_HasCoughsAndSixRunSteps()
    {
        var cat = Resources.Load<SoundCatalogSO>("Audio/SoundCatalog");
        Assert.IsNotNull(cat);
        foreach (SoundId id in new[] { SoundId.CoughCookie, SoundId.CoughMacaron, SoundId.CoughMontBlanc, SoundId.CoughAde, SoundId.CoughBungeo })
        {
            var e = cat.Entries.FirstOrDefault(x => x != null && x.id == id);
            Assert.IsNotNull(e, id.ToString());
            Assert.AreEqual(1, e.clips.Length, id.ToString());
        }
        var step = cat.Entries.First(x => x != null && x.id == SoundId.CookieStep);
        Assert.AreEqual(6, step.clips.Length, "달리기 sfx.mp3에서 자른 발소리 6개");
    }

    // ---------------- G 기어 표시 ----------------

    [Test]
    public void IconBackdrop_DarkIconGetsLightBack()
    {
        var dark = Enumerable.Repeat(new Color(0.2f, 0.2f, 0.2f, 1f), 16).Concat(Enumerable.Repeat(new Color(1f, 1f, 1f, 0f), 16)).ToArray();
        Assert.Less(IconLuminanceCache.AverageLuminance(dark), ContrastBackdropPolicy.DarkIcon);
        var bright = Enumerable.Repeat(new Color(0.9f, 0.8f, 0.3f, 1f), 16).ToArray();
        Assert.Greater(IconLuminanceCache.AverageLuminance(bright), ContrastBackdropPolicy.DarkIcon);
        var gear = AssetDatabase.LoadAssetAtPath<ItemSO>("Assets/03. SO/Escape/Items/Item_Gear.asset");
        if (gear != null && gear.Icon != null)
            Assert.AreEqual(ContrastBackdropPolicy.LightBack, new ContrastBackdropPolicy().BackColor(gear.Icon), "기어 아이콘은 밝은 뒤판");
    }

    // ---------------- H 헬리 모자 · S 스크롤 ----------------

    [Test]
    public void HatFlight_OverridesToIdle_AndRoomListScrollIsFast()
    {
        Assert.AreEqual(PlayerMoveState.Idle, new FlightIdleOverride().State);
        Assert.AreEqual(30f, new FixedScrollSpeed(UiScrollTuning.RoomList).Sensitivity);
    }

    // ---------------- K 버둥·녹음기 동작 ----------------

    [Test]
    public void StruggleWeight_RisesHoldsAndFades()
    {
        Assert.AreEqual(0f, StruggleFx.WeightAt(-0.1f));
        Assert.AreEqual(0.5f, StruggleFx.WeightAt(StruggleFx.FadeIn * 0.5f), 1e-4f);
        Assert.AreEqual(1f, StruggleFx.WeightAt(0.2f));
        Assert.AreEqual(0f, StruggleFx.WeightAt(StruggleFx.Seconds + StruggleFx.FadeOut + 0.01f));
    }

    [Test]
    public void Animator_HasStruggleAndRecorderLayersWithBlenderClips()
    {
        var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(Request109AnimSetup.ControllerPath);
        foreach (var (layer, states) in new[] { (StruggleFx.LayerName, new[] { StruggleFx.LeftState, StruggleFx.RightState }), (LobbyToolPresenter.LayerName, new[] { LobbyToolPresenter.HoldState, LobbyToolPresenter.MouthState }) })
        {
            var l = c.layers.FirstOrDefault(x => x.name == layer);
            Assert.IsNotNull(l, layer);
            foreach (string s in states)
            {
                var st = l.stateMachine.states.FirstOrDefault(x => x.state.name == s).state;
                Assert.IsNotNull(st, s);
                Assert.IsNotNull(st.motion, s + " clip");
                Assert.IsTrue(((AnimationClip)st.motion).isHumanMotion, s + " humanoid");
            }
        }
        Assert.AreEqual("CarryUpperBody", c.layers.First(x => x.name == LobbyToolPresenter.LayerName).avatarMask.name, "녹음기는 위 몸만(걸으면서 녹음)");
    }

    // ---------------- R 대기실 녹음기 ----------------

    [Test]
    public void LobbyToolProps_ReadToolAndRecording()
    {
        var p = new TagOfChaos.Networking.NetProps { { LobbyToolPresenter.ToolProp, (byte)1 }, { LobbyToolPresenter.RecProp, true } };
        LobbyToolPresenter.Read(p, out byte tool, out bool rec);
        Assert.AreEqual(1, tool); Assert.IsTrue(rec);
        LobbyToolPresenter.Read(new TagOfChaos.Networking.NetProps { { LobbyToolPresenter.RecProp, true } }, out tool, out rec);
        Assert.AreEqual(0, tool); Assert.IsFalse(rec, "도구가 없으면 입에 대지 않음");
    }

    [Test]
    public void RecordingSession_CancelKeepsPreviousVoice()
    {
        var samples = new float[VoiceStore.SampleRate];
        VoiceStore.SetLocal(samples);
        VoiceRecordingSession s = VoiceRecordingSession.Current;
        bool cancelled = false;
        System.Action onCancel = () => cancelled = true;
        s.Cancelled += onCancel;
        try
        {
            s.EditorForceStateForTest(true, 3f);
            Assert.IsTrue(VoiceRecordingSession.IsRecording);
            s.Cancel();
            Assert.IsTrue(cancelled);
            Assert.IsFalse(VoiceRecordingSession.IsRecording);
            Assert.IsTrue(VoiceStore.HasLocal, "취소해도 이전 녹음은 그대로");
        }
        finally { s.Cancelled -= onCancel; VoiceStore.ClearLocal(); }
    }

    [Test]
    public void RecorderTool_ReleaseCancels_PressNeedsRelease()
    {
        var holderGo = new GameObject("t");
        try
        {
            var tool = new LobbyRecorderTool(holderGo.AddComponent<LobbyToolHolder>());
            VoiceRecordingSession.Current.EditorForceStateForTest(true, 3f);
            tool.Release();
            Assert.IsFalse(VoiceRecordingSession.IsRecording, "녹음 도중 떼면 취소");
        }
        finally { VoiceRecordingSession.Current.EditorForceStateForTest(false, 0f); Object.DestroyImmediate(holderGo); }
    }

    [Test]
    public void LobbyNotices_TextsAndOrder()
    {
        EscapeTextsSO t = EscapeTextsSO.Current;
        StringAssert.Contains("{0}", t.cursorKeyHint);
        // Assert.AreEqual("게임에서 '접착 녹음기' 아이템을 사용하면 미리 녹음한 목소리를 분신에게 부착 시킬 수 있습니다.", t.lobbyRecorderHint1);
        Assert.AreEqual("게임에서 '접착 녹음기' 아이템을 사용하면 미리 녹음한 목소리를 분신에게 붙일 수 있어요.", t.lobbyRecorderHint1); // Request1127 11부 문구 정리
        Assert.AreEqual("실제 게임에서 사용할 목소리를 지금 녹음해 주세요!", t.lobbyRecorderHint2);
        var key = new KeyHintNotice(KeyAction.ShowCursor, t.cursorKeyHint, 5f);
        StringAssert.Contains(KeyBindings.DisplayName(KeyBindings.Get(KeyAction.ShowCursor)), key.Text);
        Assert.AreEqual(5f, LobbyNoticeSequencer.StartDelay); Assert.AreEqual(5f, LobbyNoticeSequencer.EachSeconds);
        SessionShownOnce.ResetForTest();
        var once = new SessionShownOnce();
        Assert.IsFalse(once.Shown); once.Mark(); Assert.IsTrue(new SessionShownOnce().Shown, "처음 한 번만");
        SessionShownOnce.ResetForTest();
    }

    // ---------------- KB 키 설정 탭 ----------------

    [Test]
    public void KeyLayout_EveryActionInExactlyOneTab_AndMonsterAimSeparate()
    {
        var all = KeyLayout.Common.Concat(KeyLayout.Survivor).Concat(KeyLayout.Monster).ToList();
        foreach (KeyAction a in KeyBindings.All) Assert.AreEqual(1, all.Count(x => x == a), a.ToString());
        Assert.AreEqual(KeyCategory.Monster, KeyLayout.CategoryOf(KeyAction.MonsterAim));
        Assert.AreEqual(KeyCategory.Survivor, KeyLayout.CategoryOf(KeyAction.CameraRotate));
        Assert.AreEqual(KeyCategory.Common, KeyLayout.CategoryOf(KeyAction.Jump));
        Assert.AreEqual(KeyBindings.Default(KeyAction.CameraRotate), KeyBindings.Default(KeyAction.MonsterAim), "기본은 둘 다 우클릭");
        Assert.AreEqual(0, (int)(KeyBindings.GroupOf(KeyAction.CameraRotate) & KeyBindings.GroupOf(KeyAction.MonsterAim)), "같은 키여도 겹침 경고 없음");
    }

    // ---------------- X 스파이 출구 · D 파편 ----------------

    [Test]
    public void ExitBarrier_OnlyWhenOpenAndCannotPass()
    {
        var gate = new GameObject("gate");
        try
        {
            var block = ExitBarrier.Create(gate.transform, Vector3.zero, Vector3.forward, 2f, new FixedRule(false));
            block.SetOpen(false); Assert.IsFalse(block.WallOn);
            block.SetOpen(true); Assert.IsTrue(block.WallOn, "열린 문 + 지나갈 수 없음(스파이) → 벽");
            var pass = ExitBarrier.Create(gate.transform, Vector3.zero, Vector3.forward, 2f, new FixedRule(true));
            pass.SetOpen(true); Assert.IsFalse(pass.WallOn, "쿠키·괴물 화면에는 벽 없음");
            Assert.AreEqual(2, block.gameObject.layer, "조준·투사체에 걸리지 않게 Ignore Raycast");
        }
        finally { Object.DestroyImmediate(gate); }
    }

    private sealed class FixedRule : IExitPassRule { private readonly bool v; public FixedRule(bool v) { this.v = v; } public bool CanPass() => v; }

    [Test]
    public void FracturePreload_CollectsUniqueNames_AndFingerprintIsStable()
    {
        var a = new DestructibleUnit { FractureName = "Tent" };
        var b = new DestructibleUnit { FractureName = "Tent" };
        var c = new DestructibleUnit { FractureName = "Barrel" };
        var step = new FracturePreloadStep(new[] { a, b, c });
        Assert.AreEqual(2, step.Count);
        var r1 = new GameObject("A"); var r2 = new GameObject("B");
        try
        {
            var u1 = new DestructibleUnit { Root = r1.transform, Grade = DestructibleGrade.Prop };
            var u2 = new DestructibleUnit { Root = r2.transform, Grade = DestructibleGrade.Prop };
            Assert.AreEqual(CatalogFingerprint.Of(new[] { u1, u2 }), CatalogFingerprint.Of(new[] { u1, u2 }));
            Assert.AreNotEqual(CatalogFingerprint.Of(new[] { u1, u2 }), CatalogFingerprint.Of(new[] { u1 }), "목록이 다르면 지문도 다름");
        }
        finally { Object.DestroyImmediate(r1); Object.DestroyImmediate(r2); }
    }
}
