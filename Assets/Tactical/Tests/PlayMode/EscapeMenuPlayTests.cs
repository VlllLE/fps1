using System;
using System.Collections;
using FpsMaps.Bazaar;
using FpsTactical;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Escape while the tactical class select is open: the menu opens on top at the normal GUI scale and the class-select panel
/// is neither hidden nor resized, and everything is back as it was when the menu closes.
/// </summary>
public class EscapeMenuPlayTests
{
    private TacticalMatch match;
    private LoadoutPauseMenu menu;

    private IEnumerator Boot()
    {
#if UNITY_EDITOR
        var sceneAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(BazaarLayout.ScenePath);
        if (sceneAsset == null)
            Assert.Ignore("Bazaar scene not generated yet.");
        var loading = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            BazaarLayout.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (!loading.isDone)
            yield return null;
#else
        SceneManager.LoadScene(BazaarLayout.SceneName, LoadSceneMode.Single);
        yield return null;
#endif
        yield return null;

        BotManager manager = BotManager.Create();
        manager.AutoSpawnCount = 0;
        manager.KeysEnabled = false;
        float wait = 20f;
        while ((!manager.IsReady || !BotNavigation.IsReady) && wait > 0f)
        {
            wait -= Time.deltaTime;
            yield return null;
        }

        match = TacticalMatch.Create(new TacticalRules());
        match.AutoStart = false;
        match.AutoRestart = false;
        match.ManualClock = true;
        match.ActionInput = () => false;
        match.Seed(7);
        Assert.IsTrue(match.Begin());
        yield return null;
        yield return null;

        menu = UnityEngine.Object.FindAnyObjectByType<LoadoutPauseMenu>();
        Assert.IsNotNull(menu, "the Bazaar player has the Escape menu");
        Assert.IsTrue(match.Hud.IsClassSelectOpen);
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        LoadoutPauseMenu.KeepCursorFree = false;
        if (menu != null && menu.IsOpen)
            menu.SetOpen(false);
        if (match != null)
            UnityEngine.Object.DestroyImmediate(match.gameObject);
        if (BotManager.Instance != null)
            UnityEngine.Object.DestroyImmediate(BotManager.Instance.gameObject);
        BotNavigation.Reset();
        match = null;
    }

    [UnityTest]
    public IEnumerator Escape_OverClassSelect_KeepsTheClassSelectStateAndTheScale()
    {
        yield return Boot();
        float scale = LoadoutPauseMenu.CurrentScale;
        ILoadoutMenuPage page = LoadoutMenuPages.Primary;
        Assume.That(page, Is.Not.Null);
        Assert.AreEqual(1, LoadoutMenuPages.ViewerCount(page), "class select shows the page");

        menu.SetOpen(true);
        yield return null;
        yield return null;
        Assert.IsTrue(menu.IsOpen);
        Assert.IsTrue(match.Hud.IsClassSelectOpen, "the class-select state is not altered by the menu");
        Assert.AreEqual(2, LoadoutMenuPages.ViewerCount(page), "both screens hold the page, so the preview keeps working");
        Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
        Assert.AreEqual(scale, LoadoutPauseMenu.CurrentScale, 0.0001f);

        menu.SetOpen(false);
        yield return null;
        yield return null;
        Assert.IsFalse(menu.IsOpen);
        Assert.IsTrue(match.Hud.IsClassSelectOpen, "back to the class select");
        Assert.AreEqual(1, LoadoutMenuPages.ViewerCount(page));
        Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "the cursor stays free for the class select");
        Assert.AreEqual(scale, LoadoutPauseMenu.CurrentScale, 0.0001f);
    }

    [UnityTest]
    public IEnumerator Escape_PressedRepeatedly_AlwaysRestoresTheSameLayout()
    {
        yield return Boot();
        ILoadoutMenuPage page = LoadoutMenuPages.Primary;
        Assume.That(page, Is.Not.Null);
        float scale = LoadoutPauseMenu.CurrentScale;
        Rect first = LoadoutPauseMenu.PanelRect(Screen.width / scale, Screen.height / scale, true);

        for (int i = 0; i < 4; i++)
        {
            menu.SetOpen(true);
            yield return null;
            Assert.AreEqual(2, LoadoutMenuPages.ViewerCount(page), "open #" + i);
            menu.SetOpen(false);
            yield return null;
            Assert.AreEqual(1, LoadoutMenuPages.ViewerCount(page), "close #" + i);
        }

        float after = LoadoutPauseMenu.CurrentScale;
        Assert.AreEqual(scale, after, 0.0001f);
        Assert.AreEqual(first, LoadoutPauseMenu.PanelRect(Screen.width / after, Screen.height / after, true));
        Assert.IsTrue(match.Hud.IsClassSelectOpen);
    }

    [UnityTest]
    public IEnumerator GoingLive_WithTheMenuClosed_LocksTheCursorAgain()
    {
        yield return Boot();
        menu.SetOpen(true);
        yield return null;
        menu.SetOpen(false);
        yield return null;

        match.Model.SkipFreeze();
        match.Step(0.01f);
        yield return null;
        yield return null;
        Assert.AreEqual(TacticalPhase.Live, match.Model.Phase);
        Assert.IsFalse(match.Hud.IsClassSelectOpen);
        Assert.IsFalse(LoadoutPauseMenu.KeepCursorFree);
        Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);
    }

    [UnityTest]
    public IEnumerator MapTab_OverClassSelect_ClickingACardLoadsThatMap()
    {
        yield return Boot();
        var selector = MapSelector.EnsureInstance();
        int target = MapCatalog.IndexOfScene("Dome");
        Assume.That(target >= 0 && selector.IsMapAvailable(target), "Dome must be in Build Settings");

        menu.OpenTab(LoadoutPauseMenu.MenuTab.Map);
        yield return null;
        yield return null;
        Assert.IsTrue(menu.IsOpen);
        Assert.AreEqual(LoadoutPauseMenu.MenuTab.Map, menu.CurrentTab);
        Assert.IsTrue(match.Hud.IsClassSelectOpen, "the class select is still underneath");

        Assert.IsTrue(menu.ActivateMapCard(target));
        Assert.IsFalse(menu.IsOpen);

        float deadline = Time.realtimeSinceStartup + 30f;
        while (selector.IsLoading && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.AreEqual("Dome", SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator Menu_OpenedDuringTheRound_ReleasesAndRestoresTheCursor()
    {
        yield return Boot();
        match.Model.SkipFreeze();
        match.Step(0.01f);
        yield return null;
        yield return null;
        Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);

        menu.SetOpen(true);
        Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
        menu.SetOpen(false);
        Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);
    }
}
