using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>The Esc-menu MAP tab: the card grid draws without errors and clicking a card loads that map.</summary>
public class MapCardsPlayModeTests
{
    private LoadoutPauseMenu menu;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.5f);
        menu = Object.FindAnyObjectByType<LoadoutPauseMenu>();
        Assert.IsNotNull(menu, "TestRange needs its player with the Escape menu");
    }

    [TearDown]
    public void TearDown()
    {
        if (menu != null && menu.IsOpen)
            menu.SetOpen(false);
        Time.timeScale = 1f;
    }

    private static int FirstOtherAvailableMap(MapSelector selector)
    {
        for (int i = 0; i < MapCatalog.Count; i++)
        {
            if (i != MapSelector.CurrentMapIndex && selector.IsMapAvailable(i))
                return i;
        }

        return -1;
    }

    [UnityTest]
    public IEnumerator MapTab_DrawsTheCardGrid_ForSeveralFramesWithoutErrors()
    {
        menu.OpenTab(LoadoutPauseMenu.MenuTab.Map);
        for (int i = 0; i < 5; i++)
            yield return null;

        Assert.IsTrue(menu.IsOpen);
        Assert.AreEqual(LoadoutPauseMenu.MenuTab.Map, menu.CurrentTab);
    }

    [UnityTest]
    public IEnumerator ClickingTheCurrentMapsCard_DoesNothing()
    {
        var selector = MapSelector.EnsureInstance();
        menu.OpenTab(LoadoutPauseMenu.MenuTab.Map);
        yield return null;

        LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex(@"\[MapSelector\].*Already in"));
        Assert.IsFalse(menu.ActivateMapCard(MapSelector.CurrentMapIndex));
        yield return null;
        Assert.IsFalse(selector.IsLoading);
        Assert.IsTrue(menu.IsOpen, "the menu stays open when nothing was loaded");
    }

    [UnityTest]
    public IEnumerator ClickingAnotherMapsCard_LoadsItAndClosesTheMenu()
    {
        var selector = MapSelector.EnsureInstance();
        int target = FirstOtherAvailableMap(selector);
        if (target < 0)
            Assert.Ignore("Only TestRange is in Build Settings.");

        menu.OpenTab(LoadoutPauseMenu.MenuTab.Map);
        yield return null;

        Assert.IsTrue(menu.ActivateMapCard(target));
        Assert.IsFalse(menu.IsOpen, "the menu closes as soon as the load starts");

        float deadline = Time.realtimeSinceStartup + 30f;
        while (selector.IsLoading && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.IsFalse(selector.IsLoading);
        Assert.AreEqual(MapCatalog.Maps[target].SceneName, SceneManager.GetActiveScene().name);
        Assert.AreEqual(target, MapSelector.CurrentMapIndex);
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator ClickingAMapThatIsNotBuilt_IsRejected_AndKeepsTheMenuOpen()
    {
        var selector = MapSelector.EnsureInstance();
        int missing = -1;
        for (int i = 0; i < MapCatalog.Count; i++)
        {
            if (!selector.IsMapAvailable(i))
            {
                missing = i;
                break;
            }
        }

        if (missing < 0)
            Assert.Ignore("Every catalog map is in Build Settings.");

        menu.OpenTab(LoadoutPauseMenu.MenuTab.Map);
        yield return null;
        LogAssert.Expect(LogType.Log, new System.Text.RegularExpressions.Regex(@"\[MapSelector\]"));
        Assert.IsFalse(menu.ActivateMapCard(missing));
        Assert.IsTrue(menu.IsOpen);
        Assert.AreEqual("TestRange", SceneManager.GetActiveScene().name);
    }
}
