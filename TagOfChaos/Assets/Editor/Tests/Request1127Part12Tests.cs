using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Request1127 part 12: UI overlaps and layout — lobby notice lane, chat box, cutscene HUD, result headline, lobby/settings fixes.
public class Request1127Part12Tests
{
    // Waiting room (1920x1080): character buttons go down to 120 below the top, the room panel starts at x 1300.
    private const float SkinPanelBottom = 120f;
    private const float RoomPanelLeft = 1300f;

    [Test]
    public void NoticeLayout_MapUnchanged_LobbyClearOfButtonsAndPanel()
    {
        NoticeBoardLayout m = NoticeBoardLayout.Map;
        // Request1202 #28: toasts moved down (-100 -> -150) and the warning below them (-310 -> -350)
        Assert.AreEqual(-30f, m.TimerTop); Assert.AreEqual(-150f, m.ToastTop); Assert.AreEqual(-350f, m.WarningTop);
        Assert.AreEqual(HudNoticeBoard.ToastTop, m.ToastTop); Assert.AreEqual(HudNoticeBoard.WarningTop, m.WarningTop);
        Assert.GreaterOrEqual(m.TimerTop - 60f - 40f, m.ToastTop, "a clear gap under the timer");
        Assert.GreaterOrEqual(m.ToastTop - StackLane.RowStep * StackLane.Rows, m.WarningTop, "three toast rows end above the warning");
        Assert.AreEqual(1100f, m.Width); Assert.AreEqual(0f, m.OffsetX);
        Assert.AreEqual(HudNoticeBoard.Width, m.Width, "the old constant is still the map width");

        NoticeBoardLayout l = NoticeBoardLayout.Lobby;
        Assert.LessOrEqual(l.ToastTop, -SkinPanelBottom - 10f, "below the character buttons");
        Assert.LessOrEqual(l.Right(1920f), RoomPanelLeft - 20f, "left of the room panel");
        Assert.GreaterOrEqual(l.Left(1920f), 0f, "on screen");
    }

    // Request1202 #28·#29 plan A: toast and warning rows sit on the HUD wood frame (Frame_List, like the requirement list) with cream NotoSansKR text,
    // no black border edges and no text outline. Alert toasts get a soft red tint and a small red badge; the timer row keeps its plain look.
    [Test]
    public void NoticeRows_WoodPanelCreamTextNoOutline()
    {
        var root = new GameObject("TestHud", typeof(RectTransform), typeof(Canvas));
        try
        {
            HudNoticeBoard board = HudNoticeBoard.Create(root.transform);
            var stack = (StackLane)board.LaneOf(NoticeLaneKind.Toast);
            NoticeRow toast = stack.PoolRow(0);
            NoticeRow warning = ((StickyLane)board.LaneOf(NoticeLaneKind.Warning)).Row;
            WoodSkinSO skin = WoodSkinSO.Current;
            foreach (NoticeRow row in new[] { toast, warning })
            {
                Assert.IsTrue(row.HasBackground, "panel behind the text");
                Transform back = row.Rect.Find("Back");
                Assert.IsNotNull(back);
                Assert.IsNull(back.Find("Top"), "no black border edges");
                Assert.IsNotNull(back.Find("Text"), "text sits inside the panel");
                Assert.IsNotNull(back.Find("Badge"), "alert badge made once");
                Assert.IsFalse(row.HasOutline, "no text outline");
                Assert.IsFalse(row.BadgeShown);
                Assert.LessOrEqual(row.BackWidth, NoticeRow.MaxPanelWidth, "the 9-slice frame is not stretched across the whole lane");
                if (HudWood.Available)
                {
                    Assert.AreEqual(skin.subPanel, row.BackSprite, "same wood frame as the requirement list");
                    Assert.IsTrue(row.UsesHudFont, "game Korean font");
                }
            }
            if (HudWood.Available) Assert.AreEqual(skin.cream, toast.TextColor, "cream toast text");
            Assert.AreEqual(NoticeRow.WarmText, warning.TextColor, "soft orange warning text");

            int objects = root.GetComponentsInChildren<Transform>(true).Length;
            board.Post(NoticeLaneKind.Toast, new HudNotice("a"));
            board.Post(NoticeLaneKind.Toast, new HudNotice("bb", alert: true));
            board.Post(NoticeLaneKind.Warning, new HudNotice("fall", alert: true));
            Assert.AreEqual(objects, root.GetComponentsInChildren<Transform>(true).Length, "no objects created per notice");
            Assert.LessOrEqual(warning.BackWidth, Mathf.Min(900f, HudNoticeBoard.Width));
            Assert.IsFalse(warning.BadgeShown, "the warning keeps its own look");

            NoticeRow alert = null, plain = null;
            for (int i = 0; i < stack.PoolSize; i++)
            {
                NoticeRow r = stack.PoolRow(i);
                if (r.Message == "bb") alert = r; else if (r.Message == "a") plain = r;
            }
            Assert.IsNotNull(alert); Assert.IsNotNull(plain);
            Assert.IsTrue(alert.BadgeShown, "red badge before alert text");
            Assert.AreEqual(NoticeRow.WarmText, alert.TextColor);
            Assert.IsFalse(plain.BadgeShown);
            if (HudWood.Available)
            {
                Assert.Less(alert.BackColor.g, plain.BackColor.g, "soft red tint on the alert panel");
                Assert.Greater(alert.BackColor.r, 0.9f, "a tint, not a dark red plate");
            }

            Transform timer = board.LaneOf(NoticeLaneKind.Timer).Area.Find("Value");
            Assert.IsNotNull(timer); Assert.IsNull(timer.Find("Back"), "timer row has no panel");
        }
        finally { Object.DestroyImmediate(root); }
    }

    // Plan A motion: a new row fades in over 0.15 s while its panel grows from 0.92 to 1, then the old hold and fade apply.
    [Test]
    public void NoticeRow_AppearsWithFadeAndScale()
    {
        var root = new GameObject("TestHud", typeof(RectTransform), typeof(Canvas));
        try
        {
            HudNoticeBoard board = HudNoticeBoard.Create(root.transform);
            var stack = (StackLane)board.LaneOf(NoticeLaneKind.Toast);
            board.Post(NoticeLaneKind.Toast, new HudNotice("a", hold: 1f));
            NoticeRow row = null;
            for (int i = 0; i < stack.PoolSize; i++) if (stack.PoolRow(i).Message == "a") row = stack.PoolRow(i);
            Assert.IsNotNull(row);
            Assert.AreEqual(0f, row.Alpha, 1e-4f);
            Assert.AreEqual(NoticeRow.AppearScale, row.Scale, 1e-4f);
            stack.Tick(NoticeRow.AppearSeconds * 0.5f);
            Assert.Greater(row.Alpha, 0.5f, "ease-out: more than half way at half time");
            Assert.Less(row.Alpha, 1f);
            Assert.Greater(row.Scale, NoticeRow.AppearScale); Assert.Less(row.Scale, 1f);
            stack.Tick(NoticeRow.AppearSeconds);
            Assert.AreEqual(1f, row.Alpha, 1e-4f);
            Assert.AreEqual(1f, row.Scale, 1e-4f);
            stack.Tick(1f + NoticeRow.FadeSeconds);
            Assert.IsFalse(row.Visible, "the old fade still ends the row");
        }
        finally { Object.DestroyImmediate(root); }
    }

    // PR #4 review: the warning row shows the appear motion together with its own fade, and the same text posted again while it fades out does not restart the scale pop.
    [Test]
    public void WarningRow_AppearTimesFade_SameTextNoRestart()
    {
        var root = new GameObject("TestHud", typeof(RectTransform), typeof(Canvas));
        try
        {
            HudNoticeBoard board = HudNoticeBoard.Create(root.transform);
            var lane = (StickyLane)board.LaneOf(NoticeLaneKind.Warning);
            NoticeRow row = lane.Row;
            board.Post(NoticeLaneKind.Warning, new HudNotice("fall"));
            Assert.AreEqual(NoticeRow.AppearScale, row.Scale, 1e-4f);
            float dt = NoticeRow.AppearSeconds * 0.5f;
            lane.Tick(dt);
            float laneAlpha = dt / StickyLane.FadeSeconds;
            Assert.Less(row.Alpha, laneAlpha, "appear fade multiplies the lane fade");
            Assert.Greater(row.Alpha, 0f);
            Assert.Greater(row.Scale, NoticeRow.AppearScale); Assert.Less(row.Scale, 1f);
            lane.Tick(StickyLane.FadeSeconds);
            Assert.AreEqual(1f, row.Alpha, 1e-4f);
            Assert.AreEqual(1f, row.Scale, 1e-4f);

            lane.Hide(false);
            lane.Tick(StickyLane.FadeSeconds * 0.5f);
            Assert.IsTrue(row.Visible, "still fading out");
            board.Post(NoticeLaneKind.Warning, new HudNotice("fall"));
            Assert.AreEqual(1f, row.Scale, 1e-4f, "no scale pop for the same text");
            float before = row.Alpha;
            lane.Tick(0.05f);
            Assert.Greater(row.Alpha, before, "fades back in from where it was");
            Assert.AreEqual(1f, row.Scale, 1e-4f);
        }
        finally { Object.DestroyImmediate(root); }
    }

    // PR #4 review: a very long notice stays on one line (no wrap, auto size down, then ellipsis) so the 48-high row never clips a second line.
    [Test]
    public void NoticeRow_LongTextStaysOneLine()
    {
        var root = new GameObject("TestHud", typeof(RectTransform), typeof(Canvas));
        try
        {
            HudNoticeBoard board = HudNoticeBoard.Create(root.transform);
            var stack = (StackLane)board.LaneOf(NoticeLaneKind.Toast);
            NoticeRow warning = ((StickyLane)board.LaneOf(NoticeLaneKind.Warning)).Row;
            foreach (NoticeRow row in new[] { stack.PoolRow(0), warning })
                Assert.IsTrue(row.SingleLine, "no wrap + ellipsis on panel rows");
            board.Post(NoticeLaneKind.Toast, new HudNotice(new string('W', 400)));
            NoticeRow longRow = null;
            for (int i = 0; i < stack.PoolSize; i++) if (stack.PoolRow(i).Visible) longRow = stack.PoolRow(i);
            Assert.IsNotNull(longRow);
            Assert.LessOrEqual(longRow.BackWidth, NoticeRow.MaxPanelWidth);
        }
        finally { Object.DestroyImmediate(root); }
    }

    [Test]
    public void NoticeRow_BackWidthFitsText()
    {
        Assert.AreEqual(NoticeRow.MinBackWidth, NoticeRow.BackWidthFor(0f, 1100f));
        Assert.AreEqual(400f + NoticeRow.BackPadding * 2f, NoticeRow.BackWidthFor(400f, 1100f));
        Assert.AreEqual(1100f, NoticeRow.BackWidthFor(5000f, 1100f), "never wider than the lane");
    }

    [Test]
    public void ChatActivity_HoldsThenFades_TypingKeepsIt()
    {
        var a = new ChatActivity();
        a.Touch(0f);
        Assert.AreEqual(1f, a.AlphaAt(5f, false));
        Assert.AreEqual(1f, a.AlphaAt(ChatActivity.HoldSeconds, false));
        Assert.AreEqual(0.5f, a.AlphaAt(ChatActivity.HoldSeconds + ChatActivity.FadeSeconds * 0.5f, false), 1e-4f);
        Assert.AreEqual(0f, a.AlphaAt(ChatActivity.HoldSeconds + ChatActivity.FadeSeconds + 0.1f, false));
        Assert.AreEqual(1f, a.AlphaAt(100f, true), "typing shows the box");
        a.Touch(100f);
        Assert.AreEqual(1f, a.AlphaAt(101f, false), "a new line shows it again");
    }

    [Test]
    public void ChatScroll_SameSpeedAsLobbyRoomList()
    {
        Assert.AreEqual(UiScrollTuning.RoomList, UiScrollTuning.Chat);
        Assert.Greater(UiScrollTuning.Chat, 1f, "the old default (1) barely moved per wheel step");
    }

    [Test]
    public void CutsceneHider_Targets()
    {
        Assert.AreEqual(0f, HudCutsceneHider.TargetFor(true));
        Assert.AreEqual(1f, HudCutsceneHider.TargetFor(false));
    }

    [Test]
    public void ResultHeadline_OnlyForEscapeRounds_NoWinLoss()
    {
        const string format = "\uCFE0\uD0A4 {0}\uBA85 \uD0C8\uCD9C!";
        Assert.AreEqual("\uCFE0\uD0A4 2\uBA85 \uD0C8\uCD9C!", ResultHeadline.TextFor(GameResult.EscapeEnded, 2, format));
        Assert.AreEqual("\uCFE0\uD0A4 0\uBA85 \uD0C8\uCD9C!", ResultHeadline.TextFor(GameResult.EscapeEnded, 0, format));
        Assert.IsNull(ResultHeadline.TextFor(GameResult.MonsterWins, 0, format), "no win/loss headline");
        Assert.IsNull(ResultHeadline.TextFor(GameResult.CookiesWin, 3, format));
        Assert.AreEqual("1 / 3", ResultHeadline.Count(null, 1, 3));
        Assert.AreEqual("1 / 3", ResultHeadline.Count("{5}", 1, 3), "a broken format falls back");
    }

    private static SerializedObject Comp<T>(string prefab) where T : Component
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
        Assert.NotNull(root, prefab);
        T c = root.GetComponentInChildren<T>(true);
        Assert.NotNull(c, typeof(T).Name);
        return new SerializedObject(c);
    }

    private static Transform Find(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform c in t) { Transform r = Find(c, name); if (r != null) return r; }
        return null;
    }

    private static float FontSize(Object text) => new SerializedObject(text).FindProperty("m_fontSize").floatValue;
    private static string TextOf(Object text) => new SerializedObject(text).FindProperty("m_text").stringValue;

    [Test]
    public void Prefabs_HaveTheNewLayout()
    {
        const string core = "Assets/04. Prefabs/Scene/GameSceneCore.prefab";
        SerializedObject result = Comp<ResultScreenController>(core);
        Assert.NotNull(result.FindProperty("headlineText").objectReferenceValue, "result headline");
        StringAssert.Contains("{0}", result.FindProperty("escapedHeadlineFormat").stringValue);
        StringAssert.Contains("\uCFE0\uD0A4", result.FindProperty("escapedCountFormat").stringValue);
        StringAssert.Contains("\uCFE0\uD0A4", result.FindProperty("remainingCountFormat").stringValue);

        var coreRoot = AssetDatabase.LoadAssetAtPath<GameObject>(core);
        Assert.AreEqual(420f, ((RectTransform)Find(coreRoot.transform, "PanelLogMsg")).sizeDelta.x, "chat box width");

        var row = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/UI/Scene/PlayerResultRow/PlayerResultRow.prefab");
        Assert.AreEqual(new Vector2(600f, 44f), ((RectTransform)row.transform).sizeDelta);
        Assert.IsFalse(row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth, "name and status sit together in the middle");
        foreach (string n in new[] { "NameText", "StatusText" })
        {
            Component t = Find(row.transform, n).GetComponent("TMP_Text") ?? Find(row.transform, n).GetComponent("TextMeshProUGUI");
            Assert.AreEqual(26f, FontSize(t), n);
        }

        var settings = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/04. Prefabs/UI/SettingsMenu.prefab");
        ScrollRect keys = Find(Find(settings.transform, "ControlsPage"), "Scroll").GetComponent<ScrollRect>();
        Assert.NotNull(keys.verticalScrollbar, "key list scrollbar");

        const string lobby = "Assets/Resources/UI/Scene/LobbyPanel/LobbyPanel.prefab";
        Assert.NotNull(Comp<LobbyController>(lobby).FindProperty("emptyListText").objectReferenceValue, "empty room hint");
        var lobbyRoot = AssetDatabase.LoadAssetAtPath<GameObject>(lobby);
        Component viewLabel = Find(Find(lobbyRoot.transform, "Row_ViewRegion"), "Label").GetComponent("TextMeshProUGUI");
        Assert.AreEqual("\uBAA9\uB85D \uC9C0\uC5ED", TextOf(viewLabel));
    }
}
