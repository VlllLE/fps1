using NUnit.Framework;
using UnityEngine;

public class MapCardGridTests
{
    private static readonly Vector2[] Screens =
    {
        new Vector2(1920f, 1080f),
        new Vector2(1080f, 1920f),
        new Vector2(390f, 844f),
        new Vector2(1280f, 720f),
        new Vector2(800f, 600f),
        new Vector2(3840f, 2160f),
        new Vector2(320f, 480f),
        new Vector2(844f, 390f),
    };

    private static MapCardLayout LayoutFor(Vector2 screen, bool ready, out Vector2 view, int count)
    {
        float scale = GuiScale.Resolve(screen.x, screen.y);
        view = LoadoutPauseMenu.MapViewSize(screen.x / scale, screen.y / scale, ready);
        return MapCardGrid.Compute(view.x, view.y, count);
    }

    [Test]
    public void EveryCatalogMap_HasAThumbnailResource_InSixteenByNine()
    {
        foreach (MapEntry map in MapCatalog.Maps)
        {
            Texture2D thumb = MapThumbnails.Load(map);
            Assert.IsNotNull(thumb, map.SceneName + " needs Assets/Resources/" + map.ThumbnailResource + ".jpg");
            Assert.AreEqual(16f / 9f, thumb.width / (float)thumb.height, 0.02f, map.SceneName + " thumbnail aspect");
            Assert.LessOrEqual(thumb.width, 512, map.SceneName + " thumbnail should be small");
        }
    }

    [Test]
    public void ThumbnailResources_AreNamedAfterTheirScene()
    {
        foreach (MapEntry map in MapCatalog.Maps)
            Assert.AreEqual("MapThumbs/" + map.SceneName, map.ThumbnailResource);
    }

    [Test]
    public void MissingThumbnail_FallsBackToAGeneratedPlaceholder()
    {
        var unknown = new MapEntry("Nowhere", "NoSuchScene", "Assets/Scenes/NoSuchScene.unity", KeyCode.F12);
        Assert.IsFalse(MapThumbnails.HasThumbnail(unknown));
        Texture2D placeholder = MapThumbnails.Get(unknown);
        Assert.IsNotNull(placeholder);
        Assert.AreSame(placeholder, MapThumbnails.Get(unknown), "the placeholder is cached");
        Assert.AreNotSame(placeholder, MapThumbnails.Placeholder("Another"), "each name gets its own tint");
    }

    [Test]
    public void EveryMap_HasAKindTag_AndPracticeMapsAreLabelledAsSuch()
    {
        foreach (MapEntry map in MapCatalog.Maps)
            Assert.IsNotEmpty(map.KindLabel, map.SceneName);

        Assert.AreEqual(MapKind.Training, MapCatalog.Maps[MapCatalog.IndexOfScene("TestRange")].Kind);
        Assert.AreEqual(MapKind.Practice1v1, MapCatalog.Maps[MapCatalog.IndexOfScene("Shipment")].Kind);
        foreach (string tactical in new[] { "Dome", "Triad", "Bazaar", "Wasteland", "Moon" })
            Assert.AreEqual(MapKind.Tactical, MapCatalog.Maps[MapCatalog.IndexOfScene(tactical)].Kind, tactical);
        Assert.AreEqual("TACTICAL", MapCatalog.KindLabel(MapKind.Tactical));
        Assert.AreEqual("1V1 PRACTICE", MapCatalog.KindLabel(MapKind.Practice1v1));
    }

    [Test]
    public void EveryCatalogMap_GetsACard_AtEveryResolution_WithAndWithoutTheReadyButton()
    {
        foreach (Vector2 screen in Screens)
        {
            foreach (bool ready in new[] { false, true })
            {
                MapCardLayout layout = LayoutFor(screen, ready, out Vector2 view, MapCatalog.Count);
                string where = $"{screen.x}x{screen.y} ready={ready}";
                Assert.AreEqual(MapCatalog.Count, layout.Cards.Length, where);
                for (int i = 0; i < layout.Cards.Length; i++)
                    Assert.Greater(layout.Cards[i].width, 0f, where + " card " + i);
            }
        }
    }

    [Test]
    public void Layout_FitsTheViewAtLandscapePortraitAndPhoneSizes()
    {
        foreach (Vector2 screen in Screens)
        {
            foreach (bool ready in new[] { false, true })
            {
                MapCardLayout layout = LayoutFor(screen, ready, out Vector2 view, MapCatalog.Count);
                string where = $"{screen.x}x{screen.y} ready={ready}";
                float usable = view.x - (layout.NeedsScroll ? MapCardGrid.ScrollbarWidth : 0f);
                Assert.LessOrEqual(layout.ContentWidth, usable + 0.01f, where + " content wider than the view");
                if (!layout.NeedsScroll)
                    Assert.LessOrEqual(layout.ContentHeight, view.y + 0.01f, where + " content taller than the view without a scroll bar");
                foreach (Rect card in layout.Cards)
                {
                    Assert.GreaterOrEqual(card.xMin, -0.01f, where);
                    Assert.LessOrEqual(card.xMax, usable + 0.01f, where);
                    Assert.LessOrEqual(card.yMax, layout.ContentHeight + 0.01f, where);
                }
            }
        }
    }

    [Test]
    public void Layout_CardsNeverOverlap_AndKeepAReadableWidth()
    {
        foreach (Vector2 screen in Screens)
        {
            MapCardLayout layout = LayoutFor(screen, true, out Vector2 view, MapCatalog.Count);
            string where = $"{screen.x}x{screen.y}";
            for (int i = 0; i < layout.Cards.Length; i++)
            {
                Assert.GreaterOrEqual(layout.Cards[i].width, 140f, where + " card " + i + " too narrow to read");
                Assert.LessOrEqual(layout.Cards[i].width, MapCardGrid.MaxCardWidth + 0.01f, where);
                for (int j = i + 1; j < layout.Cards.Length; j++)
                    Assert.IsFalse(layout.Cards[i].Overlaps(layout.Cards[j]), where + " cards " + i + " and " + j + " overlap");
            }
        }
    }

    [Test]
    public void Layout_UsesMoreColumnsOnWideScreens_AndWrapsIntoRowsOnNarrowOnes()
    {
        MapCardLayout landscape = LayoutFor(new Vector2(1920f, 1080f), false, out _, MapCatalog.Count);
        MapCardLayout phone = LayoutFor(new Vector2(390f, 844f), false, out _, MapCatalog.Count);
        Assert.GreaterOrEqual(landscape.Columns, 4, "a wide window shows several cards per row");
        Assert.LessOrEqual(landscape.Rows, 2);
        Assert.AreEqual(2, phone.Columns, "a phone shows two cards per row");
        Assert.Greater(phone.Rows, landscape.Rows, "a phone wraps into more rows");
    }

    [Test]
    public void Layout_ScrollsWhenTheRowsAreTallerThanTheView()
    {
        MapCardLayout fits = MapCardGrid.Compute(900f, 600f, 7);
        Assert.IsFalse(fits.NeedsScroll);

        MapCardLayout many = MapCardGrid.Compute(900f, 300f, 40);
        Assert.IsTrue(many.NeedsScroll);
        Assert.Greater(many.ContentHeight, 300f);
        Assert.LessOrEqual(many.ContentWidth, 900f - MapCardGrid.ScrollbarWidth + 0.01f, "the scroll bar keeps its own strip");
        Assert.AreEqual(40, many.Cards.Length);
    }

    [Test]
    public void Layout_HandlesNoMaps_AndTinyWidths()
    {
        MapCardLayout none = MapCardGrid.Compute(500f, 300f, 0);
        Assert.AreEqual(0, none.Cards.Length);
        Assert.AreEqual(0f, none.ContentHeight);

        MapCardLayout tiny = MapCardGrid.Compute(60f, 300f, 7);
        Assert.AreEqual(1, tiny.Columns);
        Assert.AreEqual(7, tiny.Cards.Length);
    }

    [Test]
    public void HitTest_FindsTheCardUnderThePoint_AndNothingInTheGaps()
    {
        MapCardLayout layout = MapCardGrid.Compute(900f, 600f, MapCatalog.Count);
        for (int i = 0; i < layout.Cards.Length; i++)
            Assert.AreEqual(i, layout.HitTest(layout.Cards[i].center), "card " + i);

        Rect first = layout.Cards[0];
        Assert.AreEqual(-1, layout.HitTest(new Vector2(first.xMax + MapCardGrid.Gap * 0.5f, first.center.y)));
        Assert.AreEqual(-1, layout.HitTest(new Vector2(-5f, -5f)));
    }

    [Test]
    public void MapViewSize_FitsInsideThePanel_ForEveryResolution()
    {
        foreach (Vector2 screen in Screens)
        {
            float scale = GuiScale.Resolve(screen.x, screen.y);
            float vw = screen.x / scale;
            float vh = screen.y / scale;
            Rect panel = LoadoutPauseMenu.PanelRect(vw, vh, true);
            Assert.GreaterOrEqual(panel.xMin, 0f, $"{screen}");
            Assert.LessOrEqual(panel.xMax, vw + 0.01f, $"{screen}");
            Assert.GreaterOrEqual(panel.yMin, 0f, $"{screen}");
            Assert.LessOrEqual(panel.yMax, vh + 0.01f, $"{screen}");

            Vector2 view = LoadoutPauseMenu.MapViewSize(vw, vh, true);
            Assert.LessOrEqual(view.x, panel.width - 40f + 0.01f);
            Assert.LessOrEqual(view.y, panel.height, $"{screen} map view must be shorter than the panel");
        }
    }
}
