using NUnit.Framework;
using UnityEngine;

// 맵별 로딩 화면(Request1202Plan.md 11장). 그림 고르기(LoadingArt)와 문구 형식(LoadingCaption).
public class LoadingArtTests
{
    [TestCase("CandyForest")]
    [TestCase("ChocolateFactory")]
    [TestCase("CursedCandyCarnival")]
    [TestCase("GingerbreadVillage")]
    [TestCase("HeavenOfBakery")]
    public void FromGameLobby_ShowsRoomMap(string map)
    {
        Assert.AreEqual("UI/Loading/" + map + "_Loading", LoadingArt.ForLoad(SceneNames.GameLobby, map));
        Assert.AreEqual("UI/Loading/" + map + "_Loading", LoadingArt.ForLoad(SceneNames.GameLobby, SceneNames.TestMapScenePrefix + map), "Test_ maps use the same art");
    }

    [TestCase("CandyForest")]
    [TestCase("HeavenOfBakery")]
    [TestCase("Test_GingerbreadVillage")]
    public void FromMap_ShowsLobby(string map)
    {
        Assert.AreEqual("UI/Loading/Lobby_Loading", LoadingArt.ForLoad(map, SceneNames.GameLobby));
        Assert.AreEqual("UI/Loading/Lobby_Loading", LoadingArt.ForLoad(map, null));
    }

    [Test]
    public void JustArrivedInMap_KeepsMapArt()
    {
        Assert.AreEqual("UI/Loading/CandyForest_Loading", LoadingArt.ForLoad("CandyForest", "CandyForest"));
    }

    [TestCase("CandyForest")]
    [TestCase("HeavenOfBakery")]
    [TestCase("Test_GingerbreadVillage")]
    public void FromFirstLobby_LateJoin_ShowsRoomMap(string map)
    {
        Assert.AreEqual("UI/Loading/" + SceneNames.MapOf(map) + "_Loading", LoadingArt.ForLoad(SceneNames.Lobby, map));
    }

    [TestCase(SceneNames.Lobby, null)]
    [TestCase(SceneNames.Lobby, "")]
    [TestCase(SceneNames.Lobby, "PlayerTestScene")]
    [TestCase("PlayerTestScene", "PlayerTestScene")]
    [TestCase(SceneNames.GameLobby, "SomeUnknownScene")]
    [TestCase(SceneNames.GameLobby, null)]
    [TestCase(SceneNames.Lobby, SceneNames.GameLobby)]
    [TestCase("", "CandyForest")]
    [TestCase(null, "CandyForest")]
    public void UnknownScene_HasNoArt(string active, string room)
    {
        Assert.IsNull(LoadingArt.ForLoad(active, room));
    }

    [Test]
    public void UnknownName_HasNoArt()
    {
        Assert.IsNull(LoadingArt.ResourcePath("PlayerTestScene"));
        Assert.IsNull(LoadingArt.ResourcePath(SceneNames.Lobby));
        Assert.IsNull(LoadingArt.ResourcePath(null));
    }

    [Test]
    public void AllArt_LoadsAsSprite()
    {
        foreach (string map in SceneNames.RealMapScenes)
            Assert.NotNull(Resources.Load<Sprite>(LoadingArt.ResourcePath(map)), map);
        Assert.NotNull(Resources.Load<Sprite>(LoadingArt.ResourcePath(SceneNames.GameLobby)), "Lobby");
    }

    [Test]
    public void Caption_FullDots()
    {
        Assert.AreEqual("Loading....(42 %)", LoadingCaption.Format(4, 42));
    }

    [Test]
    public void Caption_KeepsFourDotSlots()
    {
        for (int dots = 1; dots <= LoadingCaption.MaxDots; dots++)
        {
            string text = LoadingCaption.Format(dots, 7);
            Assert.AreEqual("Loading....(7 %)", LoadingCaption.Plain(text), $"{dots} dots must keep 4 slots");
            StringAssert.StartsWith("Loading" + new string('.', dots), text);
        }
    }

    [Test]
    public void Caption_ClampsRange()
    {
        Assert.AreEqual("Loading....(0 %)", LoadingCaption.Plain(LoadingCaption.Format(9, -5)));
        Assert.AreEqual("Loading.<alpha=#00>...<alpha=#FF>(100 %)", LoadingCaption.Format(0, 150));
        Assert.AreEqual(0, LoadingCaption.Percent(-0.3f));
        Assert.AreEqual(100, LoadingCaption.Percent(1.7f));
        Assert.AreEqual(42, LoadingCaption.Percent(0.42f));
    }

    [Test]
    public void Dots_CycleOneToFour()
    {
        Assert.AreEqual(1, LoadingCaption.DotsAt(0f));
        Assert.AreEqual(2, LoadingCaption.DotsAt(0.26f));
        Assert.AreEqual(4, LoadingCaption.DotsAt(0.8f));
        Assert.AreEqual(1, LoadingCaption.DotsAt(1.01f));
        Assert.AreEqual(1, LoadingCaption.DotsAt(-3f));
    }
}
