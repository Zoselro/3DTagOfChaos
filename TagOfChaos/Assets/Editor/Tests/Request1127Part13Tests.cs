using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Request1127 part 13: wood skin on the settings window, menus, confirm dialogs and the waiting room.
public class Request1127Part13Tests
{
    private static WoodSkinSO Skin
    {
        get
        {
            WoodSkinSO s = Resources.Load<WoodSkinSO>(WoodSkinSO.ResourcePath);
            Assert.NotNull(s, "Resources/" + WoodSkinSO.ResourcePath);
            return s;
        }
    }

    private static Transform Find(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { Transform r = Find(c, name); if (r != null) return r; }
        return null;
    }

    private static Image Img(GameObject root, string name)
    {
        Transform t = Find(root.transform, name);
        Assert.NotNull(t, name);
        Image img = t.GetComponent<Image>();
        Assert.NotNull(img, name + " image");
        return img;
    }

    [Test]
    public void Skin_LoadsWithAllArt()
    {
        Assert.IsTrue(Skin.Complete, "11 sprites and the Korean font");
        Assert.AreEqual(0.55f, Skin.backdrop.a, 1e-4f, "user decision: 55% dim");
    }

    [Test]
    public void TabStyle_SwapsSpriteAndTint_FallsBackToColours()
    {
        var go = new GameObject("Tab", typeof(RectTransform), typeof(Image));
        try
        {
            var img = go.GetComponent<Image>();
            TabStyle wood = TabStyle.For(Skin, Color.red, Color.blue);
            wood.Apply(img, true);
            Assert.AreSame(Skin.primaryButton, img.sprite);
            Assert.AreEqual(Color.white, img.color);
            wood.Apply(img, false);
            Assert.AreSame(Skin.button, img.sprite);
            Assert.AreEqual(Skin.tabNormal, img.color);

            img.sprite = null;
            TabStyle plain = TabStyle.For(null, Color.red, Color.blue);
            plain.Apply(img, true);
            Assert.IsNull(img.sprite, "no skin: colour only, as before");
            Assert.AreEqual(Color.red, img.color);
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void Prefabs_ArePaintedWithTheSameLook()
    {
        WoodSkinSO s = Skin;
        var settings = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.SettingsPrefab);
        Assert.AreSame(s.panel, Img(settings, "Box").sprite, "settings frame");
        Assert.AreSame(s.button, Img(settings, "BackButton").sprite);
        Assert.AreSame(s.field, Img(settings, "KeyButton").sprite, "key field");
        Assert.AreEqual(s.backdrop, settings.GetComponent<Image>().color, "settings backdrop");

        var confirm = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.ConfirmPrefab);
        Assert.AreEqual(s.backdrop, confirm.GetComponent<Image>().color, "confirm backdrop");
        RectTransform root = (RectTransform)confirm.transform;
        Assert.AreEqual(Vector2.zero, root.anchorMin); Assert.AreEqual(Vector2.one, root.anchorMax);
        Assert.AreSame(s.subPanel, Img(confirm, "Box").sprite, "confirm box inside the backdrop");
        Assert.AreSame(s.primaryButton, Img(confirm, "YesButton").sprite);
        Assert.AreSame(s.button, Img(confirm, "NoButton").sprite);
        Assert.NotNull(confirm.GetComponent<ConfirmDialog>(), "behaviour kept on the root");

        var core = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.CorePrefab);
        Transform esc = Find(core.transform, "EscMenu");
        Assert.AreEqual(s.backdrop, esc.Find("Panel").GetComponent<Image>().color, "menu backdrop");
        Assert.AreSame(s.panel, esc.Find("Panel/Box").GetComponent<Image>().sprite, "menu frame");
        Assert.AreSame(s.primaryButton, Img(esc.gameObject, "ResumeButton").sprite);

        var waiting = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.GameLobbyPanelPrefab);
        Assert.AreSame(s.panel, waiting.GetComponent<Image>().sprite, "waiting room panel");
        Assert.AreSame(s.primaryButton, Img(waiting, "StartGameButton").sprite);
        var row = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.PlayerItemPrefab);
        Assert.AreSame(s.row, row.GetComponent<Image>().sprite, "player row");
    }
    [Test]
    public void WordKeep_BreaksOnlyBetweenWords()
    {
        Assert.AreEqual("<nobr>마카롱</nobr> <nobr>할아버지</nobr>", WordKeep.Apply("마카롱 할아버지"));
        Assert.AreEqual("쿠키", WordKeep.Apply("쿠키"), "one word: unchanged");
        string once = WordKeep.Apply("붕어빵 소년");
        Assert.AreEqual(once, WordKeep.Apply(once), "applying twice changes nothing");
        Assert.AreEqual(string.Empty, WordKeep.Apply(string.Empty));
    }

    private static Vector4 Margin(Component text) => new SerializedObject(text).FindProperty("m_margin").vector4Value;
    private static Component Tmp(Transform t) { foreach (var c in t.GetComponents<Component>()) if (c.GetType().Name == "TextMeshProUGUI") return c; return null; }

    [Test]
    public void Layout_TextStaysClearOfTheWoodOrnaments()
    {
        WoodSkinSO s = Skin;
        var settings = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.SettingsPrefab);
        var title = (RectTransform)settings.transform.Find("Box/Title");
        Assert.LessOrEqual(title.anchoredPosition.y, TitleRole.TopGap, "title below the thick frame top");
        Transform refresh = Find(settings.transform, "OutputRefreshButton");
        Assert.AreSame(s.button, refresh.GetComponent<Image>().sprite);
        Assert.GreaterOrEqual(((RectTransform)refresh).rect.width, SettingsMenuSkin.RefreshWidth);
        Transform caption = Find(settings.transform, "OutputDropdown").Find("Label");
        Assert.Greater(Margin(Tmp(caption)).x, 0f, "dropdown text pushed past the left cap");

        var back = Find(settings.transform, "BackButton");
        Assert.Greater(Margin(Tmp(back.GetChild(0))).x, 0f, "button text kept off the end caps");

        var waiting = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.GameLobbyPanelPrefab);
        var scroll = waiting.GetComponentInChildren<ScrollRect>(true);
        Assert.AreEqual(ScrollRect.ScrollbarVisibility.AutoHide, scroll.verticalScrollbarVisibility, "scroll must not resize the inset viewport");
        Assert.AreEqual(Vector2.one, scroll.viewport.anchorMax);
        Assert.Greater(scroll.viewport.offsetMin.y, 20f, "rows start inside the list frame");
        Assert.IsFalse(scroll.horizontalScrollbar.gameObject.activeSelf);

        var row = AssetDatabase.LoadAssetAtPath<GameObject>(WoodSkinInstaller.PlayerItemPrefab);
        Assert.Greater(Margin(Tmp(row.transform.Find("NicknameText"))).x, 0f, "name clear of the row gem");
    }
}
