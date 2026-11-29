using NUnit.Framework;
using UnityEngine;

/// <summary>The Escape menu and the tactical HUD share one GUI scale, and shared loadout pages survive two screens at once.</summary>
public class EscapeMenuTests
{
    private sealed class FakePage : ILoadoutMenuPage
    {
        public int Shown;
        public int Hidden;
        public string PageTitle => "Fake";
        public int SortOrder => 0;
        public void OnPageShown() => Shown++;
        public void OnPageHidden() => Hidden++;
        public void DrawPage(float width, float height) { }
    }

    private static readonly Vector2[] Resolutions =
    {
        new Vector2(1280f, 720f), new Vector2(1920f, 1080f), new Vector2(2560f, 1440f), new Vector2(3840f, 2160f),
        new Vector2(3840f, 1080f), new Vector2(1080f, 1920f), new Vector2(720f, 1280f), new Vector2(1600f, 900f),
        new Vector2(1024f, 768f), new Vector2(800f, 600f)
    };

    [Test]
    public void GuiScale_MatchesTheTacticalHud()
    {
        foreach (Vector2 r in Resolutions)
            Assert.AreEqual(FpsTactical.TacticalHudText.ResolveScale(r.x, r.y), GuiScale.Resolve(r.x, r.y), 0.0001f);
    }

    [Test]
    public void GuiScale_GrowsWithTheWindow_SoTheMenuStaysReadable()
    {
        Assert.AreEqual(1f, GuiScale.Resolve(1280f, 720f), 0.001f);
        Assert.AreEqual(1.5f, GuiScale.Resolve(1920f, 1080f), 0.001f);
        Assert.AreEqual(3f, GuiScale.Resolve(3840f, 2160f), 0.001f);
        Assert.AreEqual(1.5f, GuiScale.Resolve(3840f, 1080f), 0.001f, "an ultra-wide window is limited by its height");
        Assert.AreEqual(1f, GuiScale.Resolve(0f, 0f), 0.001f);
    }

    [Test]
    public void EscapeMenu_TextIsNeverSmallerThanOnA720pWindow()
    {
        const float label = 13f;
        foreach (Vector2 r in Resolutions)
        {
            if (r.x < 720f || r.y < 720f)
                continue;
            float effective = label * GuiScale.Resolve(r.x, r.y);
            Assert.GreaterOrEqual(effective, label - 0.01f, r.x + "x" + r.y + " renders the menu text at " + effective + " px");
        }
    }

    [Test]
    public void PanelRect_FitsInsideTheVirtualScreen_AndIsCentred()
    {
        foreach (Vector2 r in Resolutions)
        {
            float scale = GuiScale.Resolve(r.x, r.y);
            float vw = r.x / scale, vh = r.y / scale;
            foreach (bool wide in new[] { true, false })
            {
                Rect p = LoadoutPauseMenu.PanelRect(vw, vh, wide);
                string id = r.x + "x" + r.y + (wide ? " wide" : " narrow");
                Assert.GreaterOrEqual(p.xMin, -0.01f, id);
                Assert.GreaterOrEqual(p.yMin, -0.01f, id);
                Assert.LessOrEqual(p.xMax, vw + 0.01f, id);
                Assert.LessOrEqual(p.yMax, vh + 0.01f, id);
                Assert.AreEqual(vw * 0.5f, p.center.x, 0.01f, id);
                Assert.AreEqual(vh * 0.5f, p.center.y, 0.01f, id);
                Assert.GreaterOrEqual(p.width * scale, Mathf.Min(r.x * 0.45f, 400f), id + " is a usable size on screen");
            }
        }
    }

    [Test]
    public void PanelRect_FillsMostOfAPortraitScreen_NotAThumbnail()
    {
        float scale = GuiScale.Resolve(1080f, 1920f);
        Rect p = LoadoutPauseMenu.PanelRect(1080f / scale, 1920f / scale, true);
        Assert.Greater(p.width * scale, 1080f * 0.9f, "the panel spans the portrait screen width");
    }

    [Test]
    public void Matrix_ScalesAroundTheOrigin_AndKeepsDepth()
    {
        Matrix4x4 m = GuiScale.Matrix(2f);
        Assert.AreEqual(new Vector3(20f, 10f, 0f), m.MultiplyPoint3x4(new Vector3(10f, 5f, 0f)));
        Assert.AreEqual(1f, m.MultiplyPoint3x4(new Vector3(0f, 0f, 1f)).z, 0.0001f);
    }

    [Test]
    public void PageViews_AreReferenceCounted_SoOneScreenOpeningOverAnotherKeepsThePageShown()
    {
        var page = new FakePage();
        LoadoutMenuPages.AcquireView(page);
        Assert.AreEqual(1, page.Shown);

        LoadoutMenuPages.AcquireView(page);
        Assert.AreEqual(1, page.Shown, "the second screen does not re-show it");
        Assert.AreEqual(2, LoadoutMenuPages.ViewerCount(page));

        LoadoutMenuPages.ReleaseView(page);
        Assert.AreEqual(0, page.Hidden, "still on show for the first screen");

        LoadoutMenuPages.ReleaseView(page);
        Assert.AreEqual(1, page.Hidden);
        Assert.AreEqual(0, LoadoutMenuPages.ViewerCount(page));
    }

    [Test]
    public void PageViews_ExtraReleasesAreHarmless()
    {
        var page = new FakePage();
        LoadoutMenuPages.ReleaseView(page);
        LoadoutMenuPages.ReleaseView(null);
        LoadoutMenuPages.AcquireView(null);
        Assert.AreEqual(0, page.Hidden);

        LoadoutMenuPages.AcquireView(page);
        LoadoutMenuPages.ReleaseView(page);
        LoadoutMenuPages.ReleaseView(page);
        Assert.AreEqual(1, page.Shown);
        Assert.AreEqual(1, page.Hidden);
    }

    [Test]
    public void Unregistering_ForgetsTheViewers()
    {
        var page = new FakePage();
        LoadoutMenuPages.Register(page);
        LoadoutMenuPages.AcquireView(page);
        LoadoutMenuPages.Unregister(page);
        Assert.AreEqual(0, LoadoutMenuPages.ViewerCount(page));
    }
}
