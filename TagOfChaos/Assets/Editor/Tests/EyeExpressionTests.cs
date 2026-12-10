using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Request1202Plan.md 8장: 캐릭터 눈 표정과 C 표정 바퀴 — 5초 만료·연장·쿨다운·늦게 들어온 사람, 바퀴 열기 조건, 키 기본값, 캐릭터 목록 연결, 눈 붙이기.
public class EyeExpressionTests
{
    private const string PlayerPrefab = "Assets/04. Prefabs/Resources/HideOrSeekPlayer.prefab";
    private const int Angry = (int)EyeExpression.Angry;
    private const int Sad = (int)EyeExpression.Sad;
    private const int Happy = (int)EyeExpression.Happy;
    private const int Default = (int)EyeExpression.Default;

    private static int Ms(float seconds) => Mathf.RoundToInt(seconds * 1000f);

    // ---------------- 표정 상태(EyeExpressionState) ----------------

    [Test]
    public void State_PickedExpression_LastsFiveSecondsThenDefault()
    {
        var s = new EyeExpressionState();
        int t0 = 10000;
        Assert.IsTrue(s.TryPick(Happy, t0));
        Assert.AreEqual(Happy, s.ExpressionAt(t0));
        Assert.AreEqual(Happy, s.ExpressionAt(t0 + Ms(4.99f)));
        Assert.AreEqual(Default, s.ExpressionAt(t0 + Ms(5f)), "expires at 5 s");
        Assert.AreEqual(Default, s.ExpressionAt(t0 + Ms(60f)));
        Assert.AreEqual(0f, s.RemainingAt(t0 + Ms(6f)));
    }

    [Test]
    public void State_PickingAgain_RestartsFiveSeconds()
    {
        var s = new EyeExpressionState();
        int t0 = 0;
        Assert.IsTrue(s.TryPick(Angry, t0));
        Assert.IsTrue(s.TryPick(Sad, t0 + Ms(4f)));
        Assert.AreEqual(Sad, s.ExpressionAt(t0 + Ms(8.5f)), "counted again from the second pick");
        Assert.AreEqual(Default, s.ExpressionAt(t0 + Ms(9f)));
        Assert.IsTrue(s.TryPick(Sad, t0 + Ms(8f)), "same expression also restarts");
        Assert.AreEqual(Sad, s.ExpressionAt(t0 + Ms(12.9f)));
    }

    [Test]
    public void State_Cooldown_HalfSecondBetweenPicks()
    {
        var s = new EyeExpressionState();
        Assert.IsTrue(s.TryPick(Angry, 1000));
        Assert.IsFalse(s.TryPick(Happy, 1000 + Ms(0.49f)), "cooldown");
        Assert.AreEqual(Angry, s.Expression, "rejected pick changes nothing");
        Assert.IsTrue(s.TryPick(Happy, 1000 + Ms(0.5f)));
        Assert.IsFalse(s.TryPick(Default, 1000 + Ms(0.7f)), "picking the default also waits");
        Assert.IsTrue(s.TryPick(Default, 1000 + Ms(1f)));
        Assert.AreEqual(Default, s.ExpressionAt(1000 + Ms(1f)));
        Assert.IsFalse(s.TryPick(7, 1000 + Ms(3f)), "out of range");
    }

    [Test]
    public void State_LateJoiner_SeesOnlyRemainingTime()
    {
        var s = new EyeExpressionState();
        int pickedAt = 50000;
        s.SetShared(Happy, pickedAt);
        int joinedAt = pickedAt + Ms(3f);
        Assert.AreEqual(Happy, s.ExpressionAt(joinedAt));
        Assert.AreEqual(2f, s.RemainingAt(joinedAt), 0.01f);
        Assert.AreEqual(Default, s.ExpressionAt(pickedAt + Ms(5f)));

        var late = new EyeExpressionState();
        late.SetShared(Happy, pickedAt);
        Assert.AreEqual(Default, late.ExpressionAt(pickedAt + Ms(7f)), "joined after it expired");
        Assert.IsTrue(late.CanPick(pickedAt), "shared value does not start my cooldown");
    }

    [Test]
    public void State_NegativeAgeAndWrap()
    {
        Assert.AreEqual(Default, EyeExpressionState.Resolve(Happy, -0.1f), "clock ahead = default");
        Assert.AreEqual(Default, EyeExpressionState.Resolve(Default, 1f));
        Assert.AreEqual(Default, EyeExpressionState.Resolve(9, 1f), "invalid");
        var s = new EyeExpressionState();
        s.SetShared(Angry, int.MaxValue - 1000);
        Assert.AreEqual(Angry, s.ExpressionAt(unchecked(int.MaxValue + 2000)), "stamp wrap-around");
    }

    // ---------------- 바퀴 열기 조건(EmoteWheelRules) ----------------

    [Test]
    public void Wheel_OpensForCookieOnly_NotOnTitleScreen()
    {
        Assert.IsTrue(EmoteWheelRules.CanOpen(new EmoteWheelConditions()));
        Assert.IsFalse(EmoteWheelRules.CanOpen(new EmoteWheelConditions { Monster = true }), "E8 seeker");
        Assert.IsFalse(EmoteWheelRules.CanOpen(new EmoteWheelConditions { TitleScene = true }), "E7 LobbyScene");
    }

    [Test]
    public void Wheel_E9States_BlockOpeningAndCancelOpenWheel()
    {
        var blocked = new[]
        {
            new EmoteWheelConditions { Spectating = true },
            new EmoteWheelConditions { Broken = true },
            new EmoteWheelConditions { Carried = true },
            new EmoteWheelConditions { Hidden = true },
            new EmoteWheelConditions { Cutscene = true },
            new EmoteWheelConditions { Chatting = true },
            new EmoteWheelConditions { Menu = true },
        };
        for (int i = 0; i < blocked.Length; i++)
        {
            Assert.IsFalse(EmoteWheelRules.CanOpen(blocked[i]), "E9 #" + i);
            Assert.IsTrue(EmoteWheelRules.ShouldCancel(blocked[i]), "E10 #" + i);
        }
        Assert.IsFalse(EmoteWheelRules.ShouldCancel(new EmoteWheelConditions()));
    }

    [Test]
    public void Wheel_BecomingSeekerWhileOpen_Cancels()
    {
        var open = new EmoteWheelConditions();
        Assert.IsTrue(EmoteWheelRules.CanOpen(open));
        Assert.IsFalse(EmoteWheelRules.ShouldCancel(open));
        open.Monster = true;
        Assert.IsTrue(EmoteWheelRules.ShouldCancel(open), "E10 seeker while open");
    }

    [Test]
    public void Wheel_QuickRelease_IsTapCancel()
    {
        float limit = EmoteWheelRules.TapCancelSeconds;
        Assert.AreEqual(0.15f, limit, 1e-6f);
        Assert.IsTrue(EmoteWheelRules.IsTapCancel(0f), "released the same frame");
        Assert.IsTrue(EmoteWheelRules.IsTapCancel(limit - 0.001f), "just under the limit");
        Assert.IsFalse(EmoteWheelRules.IsTapCancel(limit), "exactly the limit picks");
        Assert.IsFalse(EmoteWheelRules.IsTapCancel(limit + 0.001f));
        Assert.IsFalse(EmoteWheelRules.IsTapCancel(2f));
    }

    [Test]
    public void State_MissingSharedKey_KeepsOwnPickClearsOthers()
    {
        var mine = new EyeExpressionState();
        Assert.IsTrue(mine.TryPick(Happy, 1000));
        mine.ApplyShared(false, 0, 0, true);
        Assert.AreEqual(Happy, mine.ExpressionAt(1000 + Ms(1f)), "own pick survives a notification before my write echoes");
        mine.ApplyShared(true, Sad, 2000, true);
        Assert.AreEqual(Sad, mine.Expression, "shared value still applies to my own character");

        var other = new EyeExpressionState();
        other.SetShared(Angry, 1000);
        other.ApplyShared(false, 0, 0, false);
        Assert.AreEqual(Default, other.Expression, "other players clear when the key is gone");
        Assert.AreEqual(0, other.At);
    }

    [Test]
    public void Wheel_NoPickerRegistered_PicksDefault()
    {
        Assert.AreEqual(Default, EmoteWheelInput.CurrentPick());
        var picker = new FixedPicker { Pick = Happy };
        EmoteWheelInput.RegisterPicker(picker);
        try
        {
            Assert.AreEqual(Happy, EmoteWheelInput.CurrentPick());
            picker.Pick = 42;
            Assert.AreEqual(Default, EmoteWheelInput.CurrentPick(), "out of range = default");
        }
        finally { EmoteWheelInput.UnregisterPicker(picker); }
        Assert.AreEqual(Default, EmoteWheelInput.CurrentPick());
    }

    private class FixedPicker : IEmoteWheelPicker
    {
        public int Pick;
        public int CurrentPick() => Pick;
    }

    // ---------------- 키 설정 ----------------

    [Test]
    public void Keys_EmoteWheelDefaultsToC_AndSavedKeyNumbersStay()
    {
        Assert.AreEqual(KeyCode.C, KeyBindings.Default(KeyAction.EmoteWheel));
        Assert.AreEqual(KeyBindings.All.Length - 1, (int)KeyAction.EmoteWheel, "appended at the end");
        Assert.AreEqual(21, (int)KeyAction.Dance);
        Assert.AreEqual(23, (int)KeyAction.ShowCursor);
        Assert.AreEqual(27, (int)KeyAction.MonsterAim);
        Assert.AreEqual(KeyGroup.Cookie, KeyBindings.GroupOf(KeyAction.EmoteWheel));
        Assert.IsFalse(KeyBindings.HasConflict(KeyAction.EmoteWheel, KeyBindings.Default), "C is free among cookie keys");
        Assert.AreEqual(KeyCategory.Survivor, KeyLayout.CategoryOf(KeyAction.EmoteWheel));
    }

    // ---------------- 캐릭터 목록 · 세트 ----------------

    private static SkinCatalogSO Catalog
    {
        get
        {
            SkinCatalogSO c = GameSettings.Current != null ? GameSettings.Current.CharacterCatalog : null;
            Assert.NotNull(c, "character catalog");
            return c;
        }
    }

    [Test]
    public void Catalog_EveryCharacterModelHasAnEyeSet()
    {
        SkinCatalogSO c = Catalog;
        int withModel = 0;
        for (int i = 0; i < c.Count; i++)
        {
            GameObject model = c.GetModel(i);
            if (model == null) continue;
            withModel++;
            EyeExpressionSetSO set = c.GetEyes(i);
            Assert.NotNull(set, model.name + ": eye set");
            Assert.AreSame(set, c.EyesForModel(model));
            Assert.NotNull(set.Atlas, model.name + ": atlas");
            Assert.NotNull(set.Material, model.name + ": material");
            Assert.AreEqual(NetEyeExpression.Count, set.CellCount, model.name + ": cells");
            Assert.AreSame(set.Atlas, set.Material.mainTexture, model.name + ": material uses its atlas");
            Assert.AreEqual(new Vector2(1f / set.CellCount, 1f), set.Material.mainTextureScale, model.name + ": material shows cell 0");
            Assert.Greater(set.Size.x, 0f);
            Assert.Greater(set.CurveRadius, 0f, model.name + ": eyes bend around the head");
        }
        Assert.AreEqual(4, withModel, "four characters");
    }

    [Test]
    public void Set_CellScaleOffset_PicksOneCell()
    {
        EyeExpressionSetSO set = null;
        SkinCatalogSO c = Catalog;
        for (int i = 0; i < c.Count && set == null; i++) set = c.GetEyes(i);
        Assert.NotNull(set);
        Assert.AreEqual(new Vector4(0.25f, 1f, 0.5f, 0f), set.CellScaleOffset(Sad));
        Assert.AreEqual(new Rect(0.75f, 0f, 0.25f, 1f), set.CellUv(Happy));
        Assert.AreEqual(new Vector4(0.25f, 1f, 0.75f, 0f), set.CellScaleOffset(99), "clamped");
    }

    // ---------------- 휜 눈 면(EyeCurveMesh) ----------------

    [Test]
    public void CurveMesh_VertexCount_FlatWhenRadiusZero()
    {
        Mesh flat = EyeCurveMesh.Build(0f);
        Assert.AreEqual(EyeCurveMesh.VertexCount, flat.vertexCount);
        Assert.AreEqual((EyeCurveMesh.Segments + 1) * 2, flat.vertexCount);
        Assert.GreaterOrEqual(EyeCurveMesh.Segments, 8);
        Assert.LessOrEqual(EyeCurveMesh.Segments, 16);
        Assert.AreEqual(EyeCurveMesh.Segments * 6, flat.triangles.Length);
        foreach (Vector3 v in flat.vertices) Assert.AreEqual(0f, v.z, 1e-6f, "radius 0 = flat");
        Assert.AreEqual(1f, flat.bounds.size.x, 1e-4f);
        Assert.IsTrue(EyeCurveMesh.IsFlat(1000f), "very large radius = flat");

        Mesh bent = EyeCurveMesh.Build(0.6f);
        Vector3[] vs = bent.vertices;
        Vector2[] uv = bent.uv;
        Assert.AreEqual(0f, vs[EyeCurveMesh.Segments].z, 1e-4f, "centre column at the front");
        Assert.Greater(vs[0].z, 0.1f, "edges bend back toward the head (+z, the face looks at -z)");
        Assert.AreEqual(vs[0].z, vs[vs.Length - 1].z, 1e-5f, "symmetric");
        Assert.Less(bent.bounds.size.x, 1f, "bent width is shorter than the unrolled width");
        Assert.AreEqual(0f, uv[0].x, 1e-6f);
        Assert.AreEqual(1f, uv[vs.Length - 1].x, 1e-6f, "uv unrolled across the full width");
        Assert.AreEqual(0.5f, uv[EyeCurveMesh.Segments].x, 1e-6f);
        Object.DestroyImmediate(flat);
        Object.DestroyImmediate(bent);
    }

    [Test]
    public void CurveMesh_CachedPerRatio()
    {
        Assert.AreSame(EyeCurveMesh.Get(0.55f), EyeCurveMesh.Get(0.5501f), "same ratio shares one mesh");
        Assert.AreNotSame(EyeCurveMesh.Get(0.55f), EyeCurveMesh.Get(0.7f));
        Assert.AreSame(EyeCurveMesh.Get(0f), EyeCurveMesh.Get(-1f), "all flat ratios share the flat mesh");
        Assert.AreSame(EyeCurveMesh.Get(0f), EyeCurveMesh.Get(500f));
    }

    // ---------------- 눈 붙이기(CharacterModelSwap → EyeExpressionView) ----------------

    [Test]
    public void ModelSwap_AttachesEyesToHead_FacingForward_InBodyRenderers()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        Assert.NotNull(prefab, PlayerPrefab);
        GameObject player = Object.Instantiate(prefab);
        player.hideFlags = HideFlags.HideAndDontSave;
        try
        {
            SkinCatalogSO c = Catalog;
            for (int i = 0; i < c.Count; i++)
            {
                GameObject model = c.GetModel(i);
                if (model == null) continue;
                CharacterModelSwap.Apply(player.transform, model);
                EyeExpressionView eyes = player.GetComponentInChildren<EyeExpressionView>(true);
                Assert.NotNull(eyes, model.name + ": eyes attached");
                Animator anim = player.GetComponent<Animator>();
                Transform head = anim.GetBoneTransform(HumanBodyBones.Head);
                Assert.AreSame(head, eyes.transform.parent, model.name + ": child of the head bone");
                Assert.Less(Vector3.Dot(eyes.transform.forward, player.transform.forward), -0.99f, model.name + ": quad faces the character's front");
                Assert.Greater(Vector3.Dot(eyes.transform.position - head.position, player.transform.forward), 0f, model.name + ": in front of the head");
                Assert.Contains(eyes.Renderer, CharacterModelSwap.BodyRenderers(player.transform), model.name + ": hidden with the body");
                Assert.AreSame(EyeCurveMesh.Get(c.GetEyes(i).CurveRatio), eyes.GetComponent<MeshFilter>().sharedMesh, model.name + ": shared curved mesh");
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, eyes.Renderer.shadowCastingMode);
                Assert.IsFalse(eyes.Renderer.HasPropertyBlock(), "default eyes use the material as is");
                eyes.Show(Happy);
                Assert.IsTrue(eyes.Renderer.HasPropertyBlock());
                eyes.Show(Default);
                Assert.IsFalse(eyes.Renderer.HasPropertyBlock());
            }
            CharacterModelSwap.Apply(player.transform, null);
        }
        finally { Object.DestroyImmediate(player); }
    }
}
