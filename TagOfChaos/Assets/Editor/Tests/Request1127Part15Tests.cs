using NUnit.Framework;
using UnityEngine;

// Request1127 part 15: both role cards (spy and runner) fly to the top-left and stay there as a small card.
public class Request1127Part15Tests
{
    private GameObject hud;

    [TearDown]
    public void TearDown()
    {
        if (hud != null) Object.DestroyImmediate(hud);
    }

    private static RoleCardStyleSO Style => Resources.Load<RoleCardStyleSO>(RoleCardStyleSO.ResourcePath);

    private RoleCardPresenter NewPresenter()
    {
        hud = new GameObject("TestHud", typeof(RectTransform), typeof(Canvas));
        hud.hideFlags = HideFlags.HideAndDontSave;
        ((RectTransform)hud.transform).sizeDelta = new Vector2(1920f, 1080f);
        return RoleCardPresenter.Create(hud.transform, EscapeHud.RoleCardDockMargin, Style);
    }

    [Test]
    public void Timeline_EndsDocked_NotFaded()
    {
        RoleCardTimeline tl = Style.Timeline;
        RoleCardPose end = tl.Sample(tl.Total + 5f);
        Assert.AreEqual(RoleCardStage.Docked, end.Stage);
        Assert.AreEqual(1f, end.Alpha, 1e-4f);
        Assert.IsTrue(end.ShowFront);
    }

    [Test]
    public void BothFaces_Dock()
    {
        Assert.IsTrue(RoleCardFace.For(RoleCardKind.Spy).FlyToBadge);
        Assert.IsTrue(RoleCardFace.For(RoleCardKind.Runner).FlyToBadge);
    }

    [TestCase(RoleCardKind.Spy)]
    [TestCase(RoleCardKind.Runner)]
    public void Presenter_LeavesASmallReadableCardAtTheTopLeft(RoleCardKind kind)
    {
        RoleCardPresenter p = NewPresenter();
        p.Begin(kind, 0f);
        p.Tick(Style.Timeline.Total + 0.1f);
        Assert.IsTrue(p.Finished && p.Docked);
        Assert.IsTrue(p.Front.enabled, "front face stays");

        float height = p.Front.rectTransform.sizeDelta.y * p.Card.localScale.y;
        Assert.AreEqual(RoleCardPresenter.DockHeight, height, 0.5f, "small but the Spy/Runner word stays readable");
        float width = p.Front.rectTransform.sizeDelta.x * p.Card.localScale.x;

        // card centre in screen space (root is 1920x1080, card anchored at the centre)
        Vector2 c = p.Card.anchoredPosition + new Vector2(960f, 540f);
        Assert.AreEqual(EscapeHud.RoleCardDockMargin.x, c.x - width * 0.5f, 0.5f, "left edge");
        Assert.AreEqual(1080f + EscapeHud.RoleCardDockMargin.y, c.y + height * 0.5f, 0.5f, "top edge");
        Assert.AreEqual(1f, p.GetComponent<CanvasGroup>().alpha, 1e-4f, "not faded");
    }
}
