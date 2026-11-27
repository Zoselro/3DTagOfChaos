using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// Request1127 9부: 대기실 녹음기 — 캐릭터 뼈대 배율과 무관한 크기, 캐릭터 모델이 바뀌어도 사라지지 않음.
public class Request1127Part9Tests
{
    private const string PlayerPrefab = "Assets/04. Prefabs/Resources/HideOrSeekPlayer.prefab";
    private GameObject player;

    [SetUp]
    public void SetUp()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        Assert.NotNull(prefab, PlayerPrefab);
        player = Object.Instantiate(prefab);
        player.hideFlags = HideFlags.HideAndDontSave;
    }

    [TearDown]
    public void TearDown()
    {
        if (player != null) Object.DestroyImmediate(player);
    }

    private static SkinCatalogSO Catalog
    {
        get
        {
            SkinCatalogSO c = GameSettings.Current != null ? GameSettings.Current.CharacterCatalog : null;
            Assert.NotNull(c, "character catalog");
            Assert.GreaterOrEqual(c.Count, 2, "need a non-cookie character");
            return c;
        }
    }

    private Animator Anim => player.GetComponent<Animator>();

    private void Wear(int index)
    {
        CharacterModelSwap.Apply(player.transform, Catalog.GetModel(index));
        Anim.Rebind();
    }

    private static int FirstModelIndex()
    {
        for (int i = 0; i < Catalog.Count; i++) if (Catalog.GetModel(i) != null) return i;
        Assert.Fail("no character model in the catalog");
        return -1;
    }

    private static void Tick(LobbyToolPresenter p) =>
        typeof(LobbyToolPresenter).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(p, null);

    private static float WorldHeight(LobbyHeldModel held) => LobbyHeldModel.MeasureHalfHeight(held.Root, out _) * 2f;

    // ---------------- 손 뼈 다시 찾기 ----------------

    [Test]
    public void Bones_RefindHandAfterModelSwap()
    {
        var bones = new CharacterBones(Anim);
        Assert.IsTrue(bones.Refresh(), "first look");
        Transform cookieHand = bones.RightHand;
        Assert.NotNull(cookieHand);
        Assert.IsFalse(bones.Refresh(), "same avatar — nothing to do");

        Wear(FirstModelIndex());
        Assert.IsTrue(bones.Refresh(), "avatar changed");
        Assert.AreNotSame(cookieHand, bones.RightHand);
        Assert.IsTrue(bones.RightHand.IsChildOf(player.transform.Find(CharacterModelSwap.ModelName)), "hand of the new model");
        Assert.IsTrue(bones.Usable);
        Assert.AreEqual(2, bones.Version);
    }

    // ---------------- 크기: 캐릭터와 무관 ----------------

    [Test]
    public void Recorder_SameSizeForEveryCharacter()
    {
        var socket = new GameObject("Socket").transform;
        socket.SetParent(player.transform, false);
        float cookie = -1f;
        for (int i = 0; i < Catalog.Count; i++)
        {
            Wear(i);
            LobbyHeldModel held = LobbyToolLook.For(LobbyRecorderTool.RecorderId).Build(socket);
            Assert.NotNull(held, "recorder model");
            float h = WorldHeight(held);
            if (cookie < 0f) cookie = h;
            Assert.AreEqual(cookie, h, cookie * 0.05f, $"character {i} ({Catalog.GetLabel(i)})");
            held.Dispose();
        }
        Assert.Greater(cookie, 0.05f);
        Assert.Less(cookie, 1.5f, "hand-sized, not ×100");
    }

    // ---------------- 순서 바꿔 보기 ----------------

    [Test]
    public void Presenter_ShowThenSwap_KeepsRecorderOnNewHand()
    {
        var p = player.AddComponent<LobbyToolPresenter>();
        p.ShowForTest(LobbyRecorderTool.RecorderId);
        Assert.NotNull(p.Held, "built on the cookie");
        float before = WorldHeight(p.Held);

        Wear(FirstModelIndex());
        Tick(p);
        Assert.IsTrue(p.Held != null && p.Held.Alive, "still there after the swap");
        Assert.IsTrue(p.Held.Root.activeInHierarchy, "visible (not left on the hidden cookie skeleton)");
        Assert.AreEqual(before, WorldHeight(p.Held), before * 0.05f, "same size");
        Assert.Less(Vector3.Distance(p.Held.Root.transform.position, p.Bones.RightHand.position), 1.5f, "follows the new hand");
    }

    [Test]
    public void Presenter_SwapThenShow_SameResult()
    {
        Wear(FirstModelIndex());
        var p = player.AddComponent<LobbyToolPresenter>();
        p.ShowForTest(LobbyRecorderTool.RecorderId);
        Tick(p);
        Assert.IsTrue(p.Held != null && p.Held.Alive);
        Assert.IsTrue(p.Held.Root.activeInHierarchy);
        Assert.Less(WorldHeight(p.Held), 1.5f, "hand-sized, not ×100");
        Assert.IsFalse(p.Held.Root.transform.IsChildOf(p.Bones.RightHand), "not a child of the hand bone");
    }

    // ---------------- 바꿈 반복 ----------------

    [Test]
    public void Presenter_RepeatedSwaps_RecorderSurvives()
    {
        var p = player.AddComponent<LobbyToolPresenter>();
        p.ShowForTest(LobbyRecorderTool.RecorderId);
        float size = WorldHeight(p.Held);
        int model = FirstModelIndex();
        int last = Catalog.Count - 1;
        foreach (int index in new[] { model, 0, last, 0 })
        {
            Wear(index);
            Tick(p);
            Assert.IsTrue(p.Held != null && p.Held.Alive, $"alive after wearing {index}");
            Assert.IsTrue(p.Held.Root.activeInHierarchy, $"visible after wearing {index}");
            Assert.AreEqual(size, WorldHeight(p.Held), size * 0.05f, $"size after wearing {index}");
        }
    }

    [Test]
    public void Presenter_ToolZero_RemovesModel()
    {
        var p = player.AddComponent<LobbyToolPresenter>();
        p.ShowForTest(LobbyRecorderTool.RecorderId);
        Assert.NotNull(p.Held);
        p.ShowForTest(0);
        Assert.IsNull(p.Held);
    }

    // ---------------- 다형성 ----------------

    [Test]
    public void Look_ForToolId()
    {
        Assert.IsNull(LobbyToolLook.For(0));
        Assert.IsInstanceOf<RecorderLook>(LobbyToolLook.For(LobbyRecorderTool.RecorderId));
        Assert.IsInstanceOf<ILobbyToolLook>(LobbyToolLook.For(LobbyRecorderTool.RecorderId));
    }
}
