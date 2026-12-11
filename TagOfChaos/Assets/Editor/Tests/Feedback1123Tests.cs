using NUnit.Framework;
using UnityEditor;

// Request1009Plan.md §99 — 플레이 피드백 12건(2026-11-23).
public class Feedback1123Tests
{
    private static GameSettingsSO Settings
    {
        get
        {
            foreach (string g in AssetDatabase.FindAssets("t:GameSettingsSO"))
                return AssetDatabase.LoadAssetAtPath<GameSettingsSO>(AssetDatabase.GUIDToAssetPath(g));
            return null;
        }
    }

    // §99.4 스파이는 늘 1명(4명: 술래 1·스파이 1·쿠키 2, 5명: 쿠키 3)
    [Test]
    public void Spies_AreAlwaysOne()
    {
        GameSettingsSO s = Settings;
        Assert.AreEqual(1, GameSettingsSO.FixedSpies);
        Assert.AreEqual(1, s.SpiesFor(4));
        Assert.AreEqual(1, s.SpiesFor(5));
        Assert.AreEqual(0, s.SpiesFor(1), "offline test room has no spy");
    }

    private static EscapeState Buildings(int buildings, int active, int required, int inserted)
    {
        var s = new EscapeState { RequiredBuildings = required };
        for (int i = 0; i < buildings; i++) s.Buildings.Add(new EscapeState.Building { MaterialId = "M" + i, Active = i < active, ItemIndex = i < inserted ? i : -1 });
        return s;
    }

    // §99.5 4명: 4곳 중 아무 3곳, 5명: 5곳 중 4곳. 쉬는 건물(5번째, 4명 판)은 세지 않는다.
    [Test]
    public void BuildingRules_RequiredAndActive()
    {
        Assert.AreEqual(3, BuildingRules.Required(2, 4));
        Assert.AreEqual(4, BuildingRules.Required(3, 5));
        Assert.AreEqual(4, BuildingRules.ActiveCount(3, 4));
        Assert.AreEqual(4, BuildingRules.ActiveCount(3, 5), "4 players on a 5-building map: the 5th rests");
        Assert.AreEqual(5, BuildingRules.ActiveCount(4, 5));
        Assert.IsFalse(BuildingRules.ExitsShouldOpen(Buildings(4, 4, 3, 2)));
        Assert.IsTrue(BuildingRules.ReachedLastOne(Buildings(4, 4, 3, 2)), "one left");
        Assert.IsFalse(BuildingRules.ReachedLastOne(Buildings(4, 4, 3, 1)));
        Assert.IsTrue(BuildingRules.ExitsShouldOpen(Buildings(4, 4, 3, 3)), "any 3 of 4");
        Assert.IsTrue(BuildingRules.ExitsShouldOpen(Buildings(5, 5, 4, 4)), "any 4 of 5");
        var resting = Buildings(5, 4, 3, 2);
        var b = resting.Buildings[4]; b.ItemIndex = 9; resting.Buildings[4] = b;   // 쉬는 건물에 들어간 것은 세지 않는다
        Assert.AreEqual(2, resting.RepairedCount);
    }

    [Test]
    public void State_KeepsNewFields()
    {
        var s = Buildings(4, 4, 3, 2); s.MaxRepairedCount = 2; s.RageSince = 123.5;
        EscapeState c = s.Clone();
        Assert.AreEqual(3, c.RequiredBuildings); Assert.AreEqual(2, c.MaxRepairedCount); Assert.AreEqual(123.5, c.RageSince, 1e-9);
    }

    // §99.5 마지막 재료 강화: 이동 +15%, 쿨타임 −30%, 한 번 켜지면 유지(RageSince)
    [Test]
    public void Rage_ScalesSpeedAndCooldown()
    {
        var calm = Buildings(4, 4, 3, 1);
        var rage = Buildings(4, 4, 3, 1); rage.RageSince = 10;   // 재료가 빠져도 RageSince가 남아 있으면 그대로
        Assert.AreEqual(10f, MonsterModifiers.Cooldown(10f, calm), 1e-4f);
        Assert.AreEqual(7f, MonsterModifiers.Cooldown(10f, rage), 1e-4f);
        Assert.AreEqual(1.15f, new LastIngredientRage().SpeedFactor(null, rage, 0), 1e-4f);
        Assert.AreEqual(1f, new LastIngredientRage().SpeedFactor(null, calm, 0), 1e-4f);
        Assert.AreEqual(14f, EscapeAuthority.BombCooldownFor(rage), 1e-4f);
    }

    // §99.3 지옥 정도: 재료마다 한 단계, 마지막 하나 남으면 1, 가장 많이 넣었던 수 기준(내려가지 않음)
    [Test]
    public void Hell_LevelSteps()
    {
        Assert.AreEqual(0f, HellShift.Level(0, 3), 1e-4f);
        Assert.AreEqual(0.5f, HellShift.Level(1, 3), 1e-4f);
        Assert.AreEqual(1f, HellShift.Level(2, 3), 1e-4f, "4 players: last one left = full hell");
        Assert.AreEqual(1f / 3f, HellShift.Level(1, 4), 1e-4f);
        Assert.AreEqual(2f / 3f, HellShift.Level(2, 4), 1e-4f);
        Assert.AreEqual(1f, HellShift.Level(3, 4), 1e-4f);
        var s = Buildings(4, 4, 3, 0); s.MaxRepairedCount = 2;
        Assert.AreEqual(1f, HellShift.Level(s), 1e-4f, "stays after a spy removes a material");
        Assert.IsTrue(HellShift.MapHasHell("HeavenOfBakery"));
        Assert.IsFalse(HellShift.MapHasHell("CandyForest"));
    }

    // Request1202Plan.md 11장: TagOfChaos/Sky 하늘은 SkyMoodLayer가 복사본의 _Hell만 움직이고(노출·밝기는 그대로), 되돌리면 원래 하늘로 돌아간다.
    [Test]
    public void Hell_SkyLayerDrivesHellSwirl()
    {
        UnityEngine.Shader shader = UnityEngine.Shader.Find("TagOfChaos/Sky");
        if (shader == null) Assert.Inconclusive("TagOfChaos/Sky shader not found");
        var sky = new UnityEngine.Material(shader);
        sky.SetFloat("_Exposure", 0.7f);
        sky.SetFloat("_Brightness", 1.3f);
        UnityEngine.Material sky0 = UnityEngine.RenderSettings.skybox;
        UnityEngine.Color fog0 = UnityEngine.RenderSettings.fogColor;
        UnityEngine.Color amb0 = UnityEngine.RenderSettings.ambientSkyColor;
        UnityEngine.Color eq0 = UnityEngine.RenderSettings.ambientEquatorColor;
        UnityEngine.Color gr0 = UnityEngine.RenderSettings.ambientGroundColor;
        var layer = new SkyMoodLayer();
        try
        {
            UnityEngine.RenderSettings.skybox = sky;
            layer.Capture();
            UnityEngine.Material copy = layer.Copy;
            Assert.IsNotNull(copy);
            Assert.AreSame(copy, UnityEngine.RenderSettings.skybox, "copy is the live skybox");
            Assert.AreEqual(1.3f, copy.GetFloat("_Brightness"), 1e-4f, "copy carries the brightness at capture");
            layer.Apply(0f);
            Assert.AreEqual(0f, copy.GetFloat(SkyMoodLayer.HellProperty), 1e-4f);
            layer.Apply(0.5f);
            Assert.AreEqual(0.5f, copy.GetFloat(SkyMoodLayer.HellProperty), 1e-4f, "same smooth curve as the other layers");
            layer.Apply(1f);
            Assert.AreEqual(1f, copy.GetFloat(SkyMoodLayer.HellProperty), 1e-4f);
            Assert.AreEqual(0.7f, copy.GetFloat("_Exposure"), 1e-4f, "map exposure untouched");
            Assert.AreEqual(1.3f, copy.GetFloat("_Brightness"), 1e-4f, "brightness untouched");
            Assert.AreEqual(0f, sky.GetFloat(SkyMoodLayer.HellProperty), 1e-4f, "original asset untouched");
            layer.Restore();
            Assert.AreSame(sky, UnityEngine.RenderSettings.skybox, "restored to the original skybox");
        }
        finally
        {
            layer.Restore();
            UnityEngine.RenderSettings.skybox = sky0;
            UnityEngine.RenderSettings.fogColor = fog0;
            UnityEngine.RenderSettings.ambientSkyColor = amb0;
            UnityEngine.RenderSettings.ambientEquatorColor = eq0;
            UnityEngine.RenderSettings.ambientGroundColor = gr0;
            UnityEngine.Object.DestroyImmediate(sky);
        }
    }

    // SkyMoodLayer는 하늘이 없어도(skybox null) 오류 없이 돈다.
    [Test]
    public void Hell_SkyLayerWithoutSkybox()
    {
        UnityEngine.Material sky0 = UnityEngine.RenderSettings.skybox;
        UnityEngine.Color fog0 = UnityEngine.RenderSettings.fogColor;
        UnityEngine.Color amb0 = UnityEngine.RenderSettings.ambientSkyColor;
        UnityEngine.Color eq0 = UnityEngine.RenderSettings.ambientEquatorColor;
        UnityEngine.Color gr0 = UnityEngine.RenderSettings.ambientGroundColor;
        var layer = new SkyMoodLayer();
        try
        {
            UnityEngine.RenderSettings.skybox = null;
            layer.Capture();
            Assert.IsNull(layer.Copy);
            Assert.DoesNotThrow(() => { layer.Apply(0.5f); layer.Apply(1f); layer.Restore(); });
        }
        finally
        {
            layer.Restore();
            UnityEngine.RenderSettings.skybox = sky0;
            UnityEngine.RenderSettings.fogColor = fog0;
            UnityEngine.RenderSettings.ambientSkyColor = amb0;
            UnityEngine.RenderSettings.ambientEquatorColor = eq0;
            UnityEngine.RenderSettings.ambientGroundColor = gr0;
        }
    }

    // §99.3·Q3 완전한 지옥이면 추격·타임어택에 모두(술래 포함) 락 곡, 준비 단계·다른 맵은 그대로
    [Test]
    public void Hell_PlaysRockForEveryone()
    {
        var c = new MusicContext { Scene = MusicScene.Bakery, Phase = GamePhase.Hunt, Hell = 1f };
        Assert.AreEqual(MusicId.BakeryHellRock, MusicRules.Select(c));
        c.LocalIsMonster = true; Assert.AreEqual(MusicId.BakeryHellRock, MusicRules.Select(c));
        c.Phase = GamePhase.TimeAttack; Assert.AreEqual(MusicId.BakeryHellRock, MusicRules.Select(c));
        c.Hell = 0.6f; Assert.AreEqual(MusicId.None, MusicRules.Select(c), "not until full hell");
        c = new MusicContext { Scene = MusicScene.Bakery, Phase = GamePhase.Prepare, Hell = 1f };
        Assert.AreEqual(MusicId.BakeryPrepare, MusicRules.Select(c));
        c = new MusicContext { Scene = MusicScene.CandyForest, Phase = GamePhase.Hunt, Hell = 1f };
        Assert.AreEqual(MusicId.None, MusicRules.Select(c));
        var cat = UnityEngine.Resources.Load<MusicCatalogSO>("Audio/MusicCatalog");
        Assert.IsTrue(cat.TryGet(MusicId.BakeryHellRock, out MusicCatalogSO.Entry e) && e.clip != null && e.loop);
        Assert.AreEqual(0.25f, e.volume, 1e-4f);
    }

    // §99.8 스턴건: 쿠키 3초(쓰러짐 0.5 → 누움 → 일어남 1.0), 술래 1.5초 전기만. 쓰러짐은 Blender 클립 + Animator 덮어쓰기 레이어
    [Test]
    public void StunGun_ShockKnockdown()
    {
        ToolSO gun = null;
        foreach (string g in AssetDatabase.FindAssets("t:ToolSO Tool_StunGun")) gun = AssetDatabase.LoadAssetAtPath<ToolSO>(AssetDatabase.GUIDToAssetPath(g));
        Assert.AreEqual(3f, gun.StunSecondsCookie, 1e-4f);
        Assert.AreEqual(1.5f, gun.StunSecondsMonster, 1e-4f);
        var c = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(ShockLayerSetup.ControllerPath);
        UnityEditor.Animations.AnimatorControllerLayer layer = null;
        foreach (var l in c.layers) if (l.name == ShockFx.LayerName) layer = l;
        Assert.IsNotNull(layer, "Shock layer");
        Assert.AreEqual(0f, layer.defaultWeight);
        var names = new System.Collections.Generic.Dictionary<string, UnityEngine.Motion>();
        foreach (var s in layer.stateMachine.states) names[s.state.name] = s.state.motion;
        Assert.IsTrue(names.ContainsKey(ShockFx.EmptyState));
        Assert.AreEqual("Cookie_ShockFall", names[ShockFx.FallState].name);
        Assert.AreEqual("Cookie_ShockGetUp", names[ShockFx.GetUpState].name);
        Assert.AreEqual(ShockFx.GetUpSeconds, ((UnityEngine.AnimationClip)names[ShockFx.GetUpState]).length, 0.05f);
        var cat = AssetDatabase.LoadAssetAtPath<SoundCatalogSO>("Assets/Resources/Audio/SoundCatalog.asset");
        Assert.IsTrue(cat.TryGet(SoundId.StunShock, out SoundCatalogSO.Entry e) && e.HasClip);
        Assert.AreEqual(SoundSpace.World3D, e.space);
    }
}
