using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Request1202Plan.md 8장 표정 바퀴 화면: 칸 고르기 경계(가운데 원·칸 가운데·120도 경계·바퀴 밖·캔버스 배율), 칸 이름 에셋, 키 설정 이름표.
public class EmoteWheelHudTests
{
    private const int Default = (int)EyeExpression.Default;
    private const int Angry = (int)EyeExpression.Angry;
    private const int Sad = (int)EyeExpression.Sad;
    private const int Happy = (int)EyeExpression.Happy;
    private const float R = 80f;

    // 표정 바퀴 — 코드에 한글을 쓰지 않으려고 이스케이프로 적는다
    private const string EmoteWheelLabel = "\uD45C\uC815 \uBC14\uD034";

    private static Vector2 Dir(float degrees, float distance)
    {
        float rad = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * distance;
    }

    // ---------------- 고르기(EmoteWheelLayout.Pick) ----------------

    [Test]
    public void Pick_InsideCentreCircle_IsDefault()
    {
        Assert.AreEqual(Default, EmoteWheelLayout.Pick(Vector2.zero, R), "tap without moving");
        Assert.AreEqual(Default, EmoteWheelLayout.Pick(new Vector2(30f, -40f), R));
        Assert.AreEqual(Default, EmoteWheelLayout.Pick(new Vector2(0f, R), R), "on the circle edge counts as inside");
        Assert.AreEqual(Happy, EmoteWheelLayout.Pick(new Vector2(0f, R + 0.5f), R), "just outside");
        Assert.AreEqual(Default, EmoteWheelLayout.Pick(Vector2.zero, 0f));
        Assert.AreEqual(Sad, EmoteWheelLayout.Pick(new Vector2(1f, 0f), -5f), "negative radius acts as zero");
    }

    [Test]
    public void Pick_SectorCentres_TopHappy_LowerLeftAngry_LowerRightSad()
    {
        foreach (float d in new[] { 150f, 5000f }) // inside the wheel and far outside it
        {
            Assert.AreEqual(Happy, EmoteWheelLayout.Pick(Dir(90f, d), R), "up " + d);
            Assert.AreEqual(Angry, EmoteWheelLayout.Pick(Dir(210f, d), R), "lower left " + d);
            Assert.AreEqual(Sad, EmoteWheelLayout.Pick(Dir(330f, d), R), "lower right " + d);
        }
        Assert.AreEqual(Angry, EmoteWheelLayout.Pick(Dir(180f, 200f), R), "left");
        Assert.AreEqual(Sad, EmoteWheelLayout.Pick(Dir(0f, 200f), R), "right");
        Assert.AreEqual(90f, EmoteWheelLayout.CentreAngle(Happy), 1e-4f);
        Assert.AreEqual(210f, EmoteWheelLayout.CentreAngle(Angry), 1e-4f);
        Assert.AreEqual(330f, EmoteWheelLayout.CentreAngle(Sad), 1e-4f);
    }

    [Test]
    public void Pick_Boundaries_BelongToNextSectorCounterClockwise()
    {
        Assert.AreEqual(Happy, EmoteWheelLayout.Pick(Dir(30f, 200f), R), "30");
        Assert.AreEqual(Sad, EmoteWheelLayout.Pick(Dir(29.9f, 200f), R), "29.9");
        Assert.AreEqual(Angry, EmoteWheelLayout.Pick(Dir(150f, 200f), R), "150");
        Assert.AreEqual(Happy, EmoteWheelLayout.Pick(Dir(149.9f, 200f), R), "149.9");
        Assert.AreEqual(Sad, EmoteWheelLayout.Pick(Dir(270f, 200f), R), "270 straight down");
        Assert.AreEqual(Angry, EmoteWheelLayout.Pick(Dir(269.9f, 200f), R), "269.9");
        Assert.AreEqual(Sad, EmoteWheelLayout.Pick(Dir(359.99f, 200f), R), "just below 360");
    }

    [Test]
    public void PickOnScreen_ScalesCentreRadiusWithCanvas()
    {
        var centre = new Vector2(1280f, 720f);
        var pointer = centre + new Vector2(0f, 100f); // 100 px up
        Assert.AreEqual(Happy, EmoteWheelLayout.PickOnScreen(pointer, centre, R, 1f), "80 px circle");
        Assert.AreEqual(Default, EmoteWheelLayout.PickOnScreen(pointer, centre, R, 1.5f), "120 px circle on a bigger screen");
        Assert.AreEqual(Angry, EmoteWheelLayout.PickOnScreen(centre + Dir(210f, 1000f), centre, R, 0.5f));
    }

    // ---------------- 화면 ----------------

    [Test]
    public void Hud_BuildsThreeSectorsAndCentre_AndPicksDefaultWhileHidden()
    {
        EmoteWheelHud hud = EmoteWheelHud.Create();
        try
        {
            Assert.AreEqual(4, hud.CellCount);
            Assert.IsFalse(hud.Visible);
            Assert.AreEqual(Default, hud.CurrentPick());
            Assert.IsTrue(hud is IEmoteWheelPicker);
            hud.Refresh(null); // no eyes: names only, must not throw
        }
        finally
        {
            Object.DestroyImmediate(hud.gameObject);
        }
    }

    [Test]
    public void Texts_AssetHasDistinctNamesForAllFour()
    {
        var texts = Resources.Load<EmoteWheelTextsSO>(EmoteWheelTextsSO.ResourcePath);
        Assert.IsNotNull(texts, "Resources/UI/EmoteWheelTexts");
        var seen = new System.Collections.Generic.HashSet<string>();
        for (int e = 0; e < NetEyeExpression.Count; e++)
        {
            string name = texts.NameOf(e);
            Assert.IsFalse(string.IsNullOrEmpty(name));
            Assert.AreNotEqual(((EyeExpression)e).ToString(), name, "asset value, not the fallback");
            Assert.IsTrue(seen.Add(name), "duplicate " + name);
        }
    }

    // ---------------- 키 설정 이름표 ----------------

    [TestCase("Assets/04. Prefabs/UI/SettingsMenu.prefab")]
    [TestCase("Assets/04. Prefabs/Scene/GameSceneCore.prefab")]
    public void KeyBindingsPage_HasEmoteWheelLabel(string prefabPath)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        Assert.IsNotNull(prefab, prefabPath);
        var page = prefab.GetComponentInChildren<KeyBindingsPage>(true);
        Assert.IsNotNull(page, "KeyBindingsPage in " + prefabPath);
        SerializedProperty labels = new SerializedObject(page).FindProperty("actionLabels");
        Assert.GreaterOrEqual(labels.arraySize, KeyBindings.All.Length, "one label per KeyAction");
        Assert.AreEqual(EmoteWheelLabel, labels.GetArrayElementAtIndex((int)KeyAction.EmoteWheel).stringValue);
        Assert.IsNull(KeyLayout.LabelOverride(KeyAction.EmoteWheel), "prefab label is used");
        Assert.AreEqual(KeyCategory.Survivor, KeyLayout.CategoryOf(KeyAction.EmoteWheel));
    }
}
