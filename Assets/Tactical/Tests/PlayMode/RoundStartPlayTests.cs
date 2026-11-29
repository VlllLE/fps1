using System.Collections;
using FpsMaps.Bazaar;
using FpsTactical;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Starting a round: the bots are spawned and visible as such during class select, READY (button, key or Escape menu) and the
/// auto-start timer both go live, and a map that cannot host a round says so instead of staying silent.
/// </summary>
public class RoundStartPlayTests
{
    private TacticalMatch match;
    private LoadoutPauseMenu menu;

    private IEnumerator Boot(TacticalRules rules = null, bool begin = true)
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

        match = TacticalMatch.Create(rules ?? new TacticalRules());
        match.AutoStart = false;
        match.AutoRestart = false;
        match.ManualClock = true;
        match.ActionInput = () => false;
        match.Seed(7);
        if (begin)
            Assert.IsTrue(match.Begin(), match.StartFailure);
        yield return null;
        yield return null;

        menu = Object.FindAnyObjectByType<LoadoutPauseMenu>();
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        LoadoutPauseMenu.KeepCursorFree = false;
        LoadoutPauseMenu.ReadyAction = null;
        LoadoutPauseMenu.ReadyLabel = null;
        if (menu != null && menu.IsOpen)
            menu.SetOpen(false);
        if (match != null)
            Object.DestroyImmediate(match.gameObject);
        if (BotManager.Instance != null)
            Object.DestroyImmediate(BotManager.Instance.gameObject);
        BotNavigation.Reset();
        match = null;
        menu = null;
    }

    [UnityTest]
    public IEnumerator ClassSelect_ShowsTheBotsAsSpawnedAndTheCursorFree()
    {
        yield return Boot();
        Assert.IsTrue(match.Hud.IsClassSelectOpen);
        Assert.AreEqual(TacticalPhase.ClassSelect, match.Model.Phase);
        Assert.AreEqual(match.ExpectedBotCount, match.SpawnedBotCount, "every bot of both squads is in the world before the round");
        Assert.Greater(match.SpawnedBotCount, 0);
        Assert.IsNull(match.StartFailure);
        Assert.AreEqual(CursorLockMode.None, Cursor.lockState, "the mouse can reach the READY button");
        Assert.IsTrue(LoadoutPauseMenu.KeepCursorFree);
    }

    [UnityTest]
    public IEnumerator Ready_StartsTheRound_AndLocksTheCursor()
    {
        yield return Boot();
        match.Hud.Ready();
        match.Step(0.01f);
        yield return null;
        yield return null;
        Assert.AreEqual(TacticalPhase.Live, match.Model.Phase);
        Assert.IsFalse(match.Hud.IsClassSelectOpen);
        Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);
    }

    [UnityTest]
    public IEnumerator FreezeTimer_StartsTheRound_WhenNobodyPressesReady()
    {
        var rules = new TacticalRules { freezeSeconds = 3f };
        yield return Boot(rules);
        Assert.AreEqual(TacticalPhase.ClassSelect, match.Model.Phase);

        for (int i = 0; i < 5; i++)
        {
            match.Step(0.5f);
            Assert.AreEqual(TacticalPhase.ClassSelect, match.Model.Phase, "still counting down at " + (i + 1) * 0.5f + " s");
        }

        for (int i = 0; i < 4; i++)
            match.Step(0.5f);
        yield return null;
        Assert.AreEqual(TacticalPhase.Live, match.Model.Phase, "auto-start after the freeze time without any input");
    }

    [UnityTest]
    public IEnumerator PauseMenu_OverClassSelect_OffersReady_AndStartsTheRound()
    {
        yield return Boot();
        Assume.That(menu, Is.Not.Null);
        Assert.IsFalse(LoadoutPauseMenu.AnyMenuOpen);
        Assert.IsNotNull(LoadoutPauseMenu.ReadyAction, "the Escape menu has a READY button during class select");
        StringAssert.Contains("START ROUND", LoadoutPauseMenu.ReadyLabel);

        menu.SetOpen(true);
        yield return null;
        Assert.IsTrue(LoadoutPauseMenu.AnyMenuOpen);
        menu.PressReady();
        match.Step(0.01f);
        yield return null;
        yield return null;

        Assert.IsFalse(menu.IsOpen, "pressing READY closes the menu");
        Assert.IsFalse(LoadoutPauseMenu.AnyMenuOpen);
        Assert.AreEqual(TacticalPhase.Live, match.Model.Phase);
        Assert.IsNull(LoadoutPauseMenu.ReadyAction, "no READY button once the round is live");
        Assert.AreEqual(CursorLockMode.Locked, Cursor.lockState);
    }

    [UnityTest]
    public IEnumerator Live_UnfreezesTheBots()
    {
        yield return Boot();
        var bots = Object.FindObjectsByType<BotController>(FindObjectsSortMode.None);
        Assume.That(bots.Length, Is.GreaterThan(0));
        foreach (BotController bot in bots)
            Assert.IsTrue(bot.Frozen, "bots wait during class select");

        match.Hud.Ready();
        match.Step(0.01f);
        yield return null;
        foreach (BotController bot in bots)
            Assert.IsFalse(bot.Frozen, "bots move once the round is live");
    }

    [UnityTest]
    public IEnumerator MapWithoutBombSites_ReportsWhyTheRoundDidNotStart()
    {
        yield return Boot(null, false);
        foreach (MonoBehaviour behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
        {
            if (behaviour is ITacticalZone zone && zone.ZoneKind == TacticalZoneKind.Plant)
                Object.DestroyImmediate(behaviour.gameObject);
        }

        Assert.IsFalse(match.Begin(), "a map without bomb sites cannot host a round");
        StringAssert.Contains("bomb sites", match.StartFailure);
        Assert.IsFalse(match.Hud != null && match.Hud.IsClassSelectOpen);
    }

    [Test]
    public void RealTestRun_StillSuppressesTheAutoBotsAndTactical()
    {
        Assert.IsTrue(BotManager.IsRunningUnderTestRunner(), "inside a real run the runner object is not stale");
    }
}
