using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Request1127 part 11: player-facing wording — one name for the seeker and the decoys, Korean join/leave lines,
// spelling fixes and one ellipsis style. Korean words are written as \u escapes (no Hangul in code).
public class Request1127Part11Tests
{
    private static readonly string[] PlayerTextFiles =
    {
        "Assets/Resources/Escape/EscapeTexts.asset",
        "Assets/Resources/UI/Scene/PlayerResultRow/PlayerResultRow.prefab",
        "Assets/04. Prefabs/UI/SettingsMenu.prefab",
        "Assets/04. Prefabs/Scene/GameSceneCore.prefab",
        "Assets/Resources/UI/Scene/LobbyPanel/LobbyPanel.prefab",
        "Assets/Resources/UI/Scene/GameLobbyPanel/GameLobbyPanel.prefab",
        "Assets/Scenes/GameLobbyScene.unity",
        "Assets/Scenes/LobbyScene.unity",
        "Assets/03. SO/Unit/SkinCatalog.asset",
    };

    private const string Monster = "\uAD34\uBB3C";          // the old word for the seeker
    private const string GiantMonster = "\uAC70\uB300 \uAD34\uBB3C";       // the witch's giant: a different creature, keeps its name
    private const string Seeker = "\uC220\uB798";

    // Every quoted Korean value in the file, unescaped (YAML stores Hangul as \uXXXX or raw UTF-8).
    private static IEnumerable<string> KoreanValues(string path)
    {
        var hangul = new Regex("[\uAC00-\uD7A3]");
        foreach (string line in File.ReadAllLines(path))
        {
            if (!line.Contains("\\u") && !hangul.IsMatch(line)) continue;
            string v;
            try { v = Regex.Unescape(line); } catch { v = line; }
            if (hangul.IsMatch(v)) yield return v;
        }
    }

    private static IEnumerable<(string file, string text)> AllPlayerText()
    {
        foreach (string f in PlayerTextFiles)
        {
            Assert.IsTrue(File.Exists(f), f);
            foreach (string v in KoreanValues(f)) yield return (f, v);
        }
        foreach (KeyAction a in System.Enum.GetValues(typeof(KeyAction)))
        {
            string label = KeyLayout.LabelOverride(a);
            if (label != null) yield return ("KeyLayout." + a, label);
        }
    }

    [Test]
    public void Seeker_IsCalledSullae_Everywhere()
    {
        var bad = new List<string>();
        foreach (var (file, text) in AllPlayerText())
            if (text.Replace(GiantMonster, string.Empty).Contains(Monster)) bad.Add(file + ": " + text.Trim());
        CollectionAssert.IsEmpty(bad);
        Assert.AreEqual(Seeker, EscapeTextsSO.Current.playerListMonster);
        StringAssert.StartsWith(Seeker, KeyLayout.LabelOverride(KeyAction.MonsterAim));
    }

    [Test]
    public void Decoys_AreCalledBunsin_NotAI()
    {
        var ai = new Regex("AI[\uAC00-\uD7A3]|[\uAC00-\uD7A3] ?AI\\b|\uB0B4 AI");
        var bad = new List<string>();
        foreach (var (file, text) in AllPlayerText()) if (ai.IsMatch(text)) bad.Add(file + ": " + text.Trim());
        CollectionAssert.IsEmpty(bad);
        StringAssert.Contains("\uBD84\uC2E0", EscapeTextsSO.Current.allDecoysGone);
        StringAssert.Contains("\uBD84\uC2E0", EscapeTextsSO.Current.recorderAim);
    }

    [Test]
    public void Spelling_AndEllipsis()
    {
        string[] typos = { "\uBD80\uC234\uC9D0", "\uC544\uB2C8\uC624", "\uCD08\uB4A4\uC5D0", "\uC9C4\uD589\uC911", "\uBA85 \uAE4C\uC9C0", "\uBD80\uCC29 \uC2DC\uD0AC", "\uB9C8\uB140\uC5D0 \uC758\uD574", "\uC5D0 \uC758\uD574 \uAC15\uD1F4" };
        var bad = new List<string>();
        foreach (var (file, text) in AllPlayerText())
        {
            foreach (string t in typos) if (text.Contains(t)) bad.Add(file + ": " + text.Trim());
            if (text.Contains("...")) bad.Add(file + " (ellipsis): " + text.Trim());
        }
        CollectionAssert.IsEmpty(bad);
    }

    [Test]
    public void JoinAndLeaveLines_AreKorean_AtChatSize()
    {
        var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/04. Prefabs/Scene/GameSceneCore.prefab");
        var gm = root.GetComponentInChildren<GameManager>(true);
        var so = new SerializedObject(gm);
        string joined = so.FindProperty("connectedFormat").stringValue;
        StringAssert.Contains("{0}", joined);
        StringAssert.DoesNotContain("Connected", joined);
        StringAssert.Contains("\uB2D8\uC774 \uB4E4\uC5B4\uC654\uC2B5\uB2C8\uB2E4", joined);
        var exit = root.GetComponentInChildren<RoomExitController>(true);
        string left = new SerializedObject(exit).FindProperty("leaveLogFormat").stringValue;
        StringAssert.Contains("{0}", left);
        StringAssert.Contains("\uB2D8\uC774 \uB098\uAC14\uC2B5\uB2C8\uB2E4", left);
        Object log = so.FindProperty("txtLogMsg").objectReferenceValue;
        Assert.NotNull(log, "chat text");
        Assert.AreEqual(24f, new SerializedObject(log).FindProperty("m_fontSize").floatValue, "chat text size");
        StringAssert.DoesNotContain("] Connected", File.ReadAllText("Assets/Scenes/GameLobbyScene.unity"), "waiting room too");
    }

    [Test]
    public void Names_AreSpacedLikeTheOthers()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<SkinCatalogSO>("Assets/03. SO/Unit/SkinCatalog.asset");
        var labels = new List<string>();
        for (int i = 0; i < catalog.Count; i++) labels.Add(catalog.GetLabel(i));
        CollectionAssert.Contains(labels, "\uBABD\uBE14\uB791 \uBC31\uC791");
        CollectionAssert.Contains(labels, "\uC5D0\uC774\uB4DC \uACF5\uC8FC");
    }
}
