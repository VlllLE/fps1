using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MainMenuGangwayPlayModeTests
{
    private LoadoutPauseMenu menu;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.4f);
        menu = Object.FindAnyObjectByType<LoadoutPauseMenu>();
        Assert.IsNotNull(menu);
    }

    [UnityTest]
    public IEnumerator EscOpensHub_WithLoadoutAndMapAvailable()
    {
        menu.OpenTab(LoadoutPauseMenu.MenuTab.Hub);
        yield return null;
        Assert.IsTrue(menu.IsOpen);
        Assert.AreEqual(LoadoutPauseMenu.MenuTab.Hub, menu.CurrentTab);

        menu.OpenTab(LoadoutPauseMenu.MenuTab.Loadout);
        yield return null;
        Assert.AreEqual(LoadoutPauseMenu.MenuTab.Loadout, menu.CurrentTab);

        var page = Object.FindAnyObjectByType<WeaponSelectionPage>();
        Assert.IsNotNull(page);
        page.SetTab(WeaponSelectionPage.PageTab.CamoAttachments);
        page.SetTarget(WeaponSelectionPage.CamoTarget.Primary);
        page.SetSection(WeaponSelectionPage.CamoSection.Camo);
        yield return null;
        Assert.AreEqual(WeaponSelectionPage.CamoSection.Camo, page.Section);

        page.SetTarget(WeaponSelectionPage.CamoTarget.Karambit);
        yield return null;
        Assert.AreEqual(WeaponSelectionPage.CamoSection.Camo, page.Section);

        menu.OpenTab(LoadoutPauseMenu.MenuTab.Map);
        yield return null;
        Assert.AreEqual(LoadoutPauseMenu.MenuTab.Map, menu.CurrentTab);
        menu.SetOpen(false);
    }
}

/// <summary>Gangway (Shipment scene) keeps a single practice bot.</summary>
public class GangwayBotLimitPlayModeTests
{
    [UnityTest]
    public IEnumerator Gangway_SpawnsOnlyOneBot()
    {
        if (!Application.CanStreamedLevelBeLoaded("Shipment"))
            Assert.Ignore("Shipment/Gangway scene is not in Build Settings.");

        BotManager.AutomaticBootstrap = false;
        SceneManager.LoadScene("Shipment", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.5f);

        BotManager previous = BotManager.Instance;
        if (previous != null)
            Object.Destroy(previous.gameObject);
        yield return null;

        BotManager manager = BotManager.Create();
        manager.NavigateOnStart = false;
        manager.AutoSpawnCount = BotManager.DefaultBotCount;
        manager.KeysEnabled = false;
        yield return new WaitUntil(() => manager.IsReady);
        yield return null;

        Assert.AreEqual(1, manager.AutoSpawnCount, "Practice1v1 applies one-bot spawn count");
        Assert.AreEqual(1, manager.MaxConcurrentBots);
        Assert.AreEqual(1, manager.Bots.Count);

        Assert.IsNull(manager.SpawnBot(), "cap blocks a second concurrent bot");
        Assert.AreEqual(1, manager.Bots.Count);

        BotManager.AutomaticBootstrap = true;
        Object.Destroy(manager.gameObject);
    }
}
