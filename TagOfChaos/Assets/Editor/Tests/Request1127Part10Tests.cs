using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

// Request1127 10부: 시작할 때 역할 카드(뒷면 → 2초 → 스파이/러너 앞면 + 반짝임).
public class Request1127Part10Tests
{
    private GameObject hud;

    [TearDown]
    public void TearDown()
    {
        if (hud != null) Object.DestroyImmediate(hud);
    }

    private RoleCardPresenter NewPresenter(RoleCardStyleSO style = null)
    {
        hud = new GameObject("TestHud", typeof(RectTransform), typeof(Canvas));
        hud.hideFlags = HideFlags.HideAndDontSave;
        ((RectTransform)hud.transform).sizeDelta = new Vector2(1920f, 1080f);
        return RoleCardPresenter.Create(hud.transform, new Vector2(210f, -60f), style);
    }

    private static RoleCardStyleSO Style
    {
        get
        {
            RoleCardStyleSO s = Resources.Load<RoleCardStyleSO>(RoleCardStyleSO.ResourcePath);
            Assert.NotNull(s, "Resources/" + RoleCardStyleSO.ResourcePath);
            return s;
        }
    }

    // ---------------- 규칙 ----------------

    [TestCase(false, false, false, RoleCardKind.None)]   // 아직 역할 모름
    [TestCase(true, true, false, RoleCardKind.None)]     // 술래
    [TestCase(true, true, true, RoleCardKind.None)]
    [TestCase(true, false, true, RoleCardKind.Spy)]
    [TestCase(true, false, false, RoleCardKind.Runner)]  // 스파이 0명 방 포함
    public void Rules_KindFor(bool settled, bool monster, bool spy, RoleCardKind expected)
    {
        Assert.AreEqual(expected, RoleCardRules.KindFor(settled, monster, spy));
    }

    [TestCase(false, false, false, RoleCardKind.Runner, true)]
    [TestCase(true, false, false, RoleCardKind.Runner, false)]  // 로딩 화면
    [TestCase(false, true, false, RoleCardKind.Spy, false)]     // 판 시작 값 대기
    [TestCase(false, false, true, RoleCardKind.Spy, false)]     // 결과 화면
    [TestCase(false, false, false, RoleCardKind.None, false)]
    public void Rules_CanStart(bool loading, bool waiting, bool result, RoleCardKind kind, bool expected)
    {
        Assert.AreEqual(expected, RoleCardRules.CanStart(loading, waiting, result, kind));
    }

    // ---------------- 시간표 ----------------

    [Test]
    public void Timeline_BackForTwoSeconds_ThenFlipsToFront()
    {
        var tl = new RoleCardTimeline(0.35f, 2f, 0.5f, 2.5f, 0.45f);
        Assert.AreEqual(2.35f, tl.FlipStart, 1e-4f);
        Assert.AreEqual(2.6f, tl.SwapTime, 1e-4f);
        Assert.AreEqual(5.8f, tl.Total, 1e-4f);

        Assert.AreEqual(RoleCardStage.Enter, tl.Sample(0.1f).Stage);
        Assert.Less(tl.Sample(0f).Alpha, 0.01f, "fades in");
        for (float t = 0f; t < 2.59f; t += 0.1f) Assert.IsFalse(tl.Sample(t).ShowFront, $"back at {t:F1}s");
        Assert.AreEqual(RoleCardStage.Hold, tl.Sample(1.5f).Stage);
        Assert.AreEqual(1f, tl.Sample(1.5f).Width, 1e-4f);

        RoleCardPose mid = tl.Sample(tl.SwapTime);
        Assert.AreEqual(RoleCardStage.Flip, mid.Stage);
        Assert.Less(mid.Width, 0.02f, "edge-on at the swap");
        Assert.IsTrue(mid.ShowFront);
        Assert.IsFalse(tl.Sample(tl.SwapTime - 0.01f).ShowFront);

        Assert.AreEqual(RoleCardStage.Reveal, tl.Sample(4f).Stage);
        Assert.IsTrue(tl.Sample(4f).ShowFront);
        Assert.AreEqual(1f, tl.Sample(4f).Width, 1e-4f);
        Assert.AreEqual(RoleCardStage.Exit, tl.Sample(5.6f).Stage);
        // Assert.AreEqual(RoleCardStage.Done, tl.Sample(6f).Stage);
        Assert.AreEqual(RoleCardStage.Docked, tl.Sample(6f).Stage, "part 15: stays docked at the top-left");
    }

    // ---------------- 다형성 ----------------

    [Test]
    public void Face_ForKind()
    {
        Assert.IsNull(RoleCardFace.For(RoleCardKind.None));
        RoleCardFace spy = RoleCardFace.For(RoleCardKind.Spy), runner = RoleCardFace.For(RoleCardKind.Runner);
        Assert.IsInstanceOf<SpyCardFace>(spy);
        Assert.IsInstanceOf<RunnerCardFace>(runner);
        Assert.IsTrue(spy.FlyToBadge);
        // Assert.IsFalse(runner.FlyToBadge);
        Assert.IsTrue(runner.FlyToBadge, "part 15: the runner card docks too");
        Assert.AreEqual(SoundId.UiRoleCardSpy, spy.RevealSound);
        Assert.AreEqual(SoundId.UiRoleCardRunner, runner.RevealSound);
        Assert.AreNotEqual(spy.SparkleColor(Style), runner.SparkleColor(Style));
        Assert.Greater(runner.SparkleColor(Style).b, runner.SparkleColor(Style).r, "runner sparkles blue");
        Assert.Greater(spy.SparkleColor(Style).r, spy.SparkleColor(Style).g, "spy sparkles purple");
    }

    // ---------------- 그림·소리 ----------------

    [Test]
    public void Style_ArtAndBodies()
    {
        RoleCardStyleSO s = Style;
        Assert.IsTrue(s.Complete, "back / spy / runner sprites");
        foreach (var (sprite, body, name) in new[] { (s.back, s.backBody, "back"), (s.spy, s.spyBody, "spy"), (s.runner, s.runnerBody, "runner") })
        {
            Assert.Greater(body.width, sprite.texture.width / 2, name + " body measured");
            Assert.LessOrEqual(body.xMax, sprite.texture.width, name);
            Assert.LessOrEqual(body.yMax, sprite.texture.height, name);
        }
        Assert.AreEqual(s.spyBody.width, (int)s.SpySprite.rect.width, "cropped to the card body");
        Assert.AreEqual(s.runnerBody.height, (int)s.RunnerSprite.rect.height);
        Assert.AreSame(s.SpySprite, s.SpySprite, "crop once");
    }

    [Test]
    public void Sounds_InCatalogWithClips()
    {
        foreach (SoundId id in new[] { SoundId.UiRoleCardAppear, SoundId.UiRoleCardSpy, SoundId.UiRoleCardRunner })
        {
            Assert.IsTrue(SoundCatalogSO.Current.TryGet(id, out SoundCatalogSO.Entry e), id.ToString());
            Assert.IsTrue(e.HasClip, id + " clip");
            Assert.AreEqual(SoundSpace.Flat2D, e.space, id + " 2D");
        }
    }

    // ---------------- 반짝임 ----------------

    [Test]
    public void Sparkle_DrawsOneQuadPerParticle()
    {
        hud = new GameObject("TestHud", typeof(RectTransform), typeof(Canvas));
        hud.hideFlags = HideFlags.HideAndDontSave;
        var sparkle = new ParticleCardSparkle(hud.transform, new Vector2(400f, 600f));
        var graphic = sparkle.Root.GetComponent<UiParticleGraphic>();
        Assert.IsFalse(sparkle.System.GetComponent<ParticleSystemRenderer>().enabled, "drawn by the UI graphic");
        Assert.NotNull(sparkle.Root.GetComponent<CanvasRenderer>(), "UI graphic can render");
        Assert.AreNotSame(sparkle.Root.gameObject, sparkle.System.gameObject, "particle renderer and canvas renderer on separate objects");
        var vh = new VertexHelper();
        Assert.AreEqual(0, graphic.Fill(vh));
        Assert.AreEqual(0, vh.currentVertCount);
        sparkle.Play(new Color(0.35f, 0.7f, 1f));
        int n = graphic.Fill(vh);
        Assert.AreEqual(ParticleCardSparkle.BurstStars, n, "burst at the flip");
        Assert.AreEqual(n * 4, vh.currentVertCount);
        Assert.LessOrEqual(sparkle.System.main.maxParticles, ParticleCardSparkle.MaxStars, "only a little sparkle");
        vh.Dispose();
    }

    // ---------------- 표시 ----------------

    [Test]
    public void Presenter_MissingArt_FinishesAtOnce()
    {
        LogAssert.Expect(LogType.Warning, new Regex(@"\[RoleCard\]"));
        var empty = ScriptableObject.CreateInstance<RoleCardStyleSO>();
        RoleCardPresenter p = NewPresenter(empty);
        Assert.IsTrue(p.Finished);
        Assert.AreEqual(RoleCardKind.None, p.Kind, "EscapeHud falls back to the old spy notice");
        Object.DestroyImmediate(empty);
    }

    [TestCase(RoleCardKind.Spy)]
    [TestCase(RoleCardKind.Runner)]
    public void Presenter_FullRun(RoleCardKind kind)
    {
        RoleCardPresenter p = NewPresenter(Style);
        Assert.IsFalse(p.Finished);
        p.Begin(kind, 0f);
        Assert.AreEqual(kind, p.Kind);
        RoleCardTimeline tl = Style.Timeline;

        p.Tick(1f);
        Assert.IsTrue(p.Back.enabled && !p.Front.enabled, "back first");
        Assert.AreSame(Style.BackSprite, p.Back.sprite);

        p.Tick(tl.SwapTime + 0.01f);
        Assert.IsTrue(!p.Back.enabled && p.Front.enabled, "front after the flip");
        Assert.AreSame(RoleCardFace.For(kind).Sprite(Style), p.Front.sprite);
        Assert.AreEqual(p.Front.rectTransform.sizeDelta.y, p.Back.rectTransform.sizeDelta.y, 0.01f, "same height");
        Assert.Greater(p.Sparkle.Root.GetComponent<UiParticleGraphic>().Fill(new VertexHelper()), 0, "sparkles on the front");

        p.Tick(tl.ExitStart + 0.44f);
        // if (kind == RoleCardKind.Spy) Assert.Less(p.Card.anchoredPosition.x, -500f, "flies toward the top-left badge");
        // else Assert.AreEqual(Vector2.zero, p.Card.anchoredPosition, "runner shrinks in place");
        Assert.Less(p.Card.anchoredPosition.x, -500f, "part 15: both fly toward the top-left");

        p.Tick(tl.Total + 0.1f);
        Assert.IsTrue(p.Finished);
        Assert.IsTrue(p.Docked, "part 15: stays as a small card");
    }

    // ---------------- 오프라인 개발 방(OfflineModeBootstrap) ----------------

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]   // 둘 다 켜면 술래(예전과 같음)
    public void OfflineBootstrap_WritesRolesLikeARealStart(bool spy, bool monster)
    {
        var props = new TagOfChaos.Networking.NetProps();
        OfflineModeBootstrap.AddRoleProps(props, spy, monster, 1);
        props.TryGetValue(NetKeys.SpyActorNumbers, out object spies);
        props.TryGetValue(NetKeys.MonsterActorNumbers, out object monsters);
        if (monster)
        {
            CollectionAssert.AreEqual(new[] { 1 }, (int[])monsters);
            Assert.IsNull(spies, "monster start writes no spy list");
            return;
        }
        Assert.IsNull(monsters);
        Assert.IsInstanceOf<int[]>(spies, "runner and spy both settle the role card");
        CollectionAssert.AreEqual(spy ? new[] { 1 } : new int[0], (int[])spies);
        bool settled = spies is int[];
        bool localSpy = System.Array.IndexOf((int[])spies, 1) >= 0;
        Assert.AreEqual(spy ? RoleCardKind.Spy : RoleCardKind.Runner, RoleCardRules.KindFor(settled, false, localSpy));
    }
}
