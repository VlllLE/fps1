using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class DesktopLobbyPlayModeTests
{
    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        PlayerPrefs.DeleteKey("cod.player_skin_id");
        if (!Application.CanStreamedLevelBeLoaded(LoadoutPauseMenu.LobbySceneName))
            Assert.Ignore("Lobby scene is not in Build Settings (Tools > Lobby > Create Or Update Lobby Scene).");

        SceneManager.LoadScene(LoadoutPauseMenu.LobbySceneName, LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.35f);
    }

    [UnityTest]
    public IEnumerator Lobby_ShowsDesktopMenu_WithSkinsAndMaps()
    {
        DesktopLobbyMenu menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        if (menu == null)
        {
            DesktopLobbyBootstrap.EnsureComponents();
            yield return null;
            menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        }

        Assert.IsNotNull(menu);
        menu.SetSection(DesktopLobbyMenu.LobbySection.PlayerSkins);
        yield return null;
        Assert.IsTrue(PlayerSkins.Select("Khepri"));
        menu.SetSection(DesktopLobbyMenu.LobbySection.Maps);
        yield return null;
        Assert.GreaterOrEqual(menu.SelectedMapIndex, 0);
        menu.SetSection(DesktopLobbyMenu.LobbySection.ClassEdit);
        yield return null;
        var page = Object.FindAnyObjectByType<WeaponSelectionPage>();
        Assert.IsNotNull(page);
        Assert.AreEqual(WeaponSelectionPage.LobbyFocus.ClassAttachments, page.Focus);
        Assert.AreEqual(WeaponSelectionPage.CamoSection.Attachments, page.Section);
        menu.SetSection(DesktopLobbyMenu.LobbySection.CamoEdit);
        yield return null;
        Assert.AreEqual(WeaponSelectionPage.LobbyFocus.CamoOnly, page.Focus);
        Assert.AreEqual(WeaponSelectionPage.CamoSection.Camo, page.Section);
        page.SetTarget(WeaponSelectionPage.CamoTarget.Karambit);
        yield return null;
        Assert.AreEqual(WeaponSelectionPage.CamoTarget.Karambit, page.Target);
    }

    [UnityTest]
    public IEnumerator FromTestRange_CanReturnToLobbyViaPauseMenu()
    {
        DesktopLobbyMenu menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        if (menu == null)
        {
            DesktopLobbyBootstrap.EnsureComponents();
            yield return null;
            menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        }

        Assert.IsNotNull(menu);
        int testRange = MapCatalog.IndexOfScene("TestRange");
        Assume.That(testRange >= 0);
        menu.SetHuntMode(HuntMode.None);
        menu.SetMapIndex(testRange);
        Assert.IsTrue(menu.TryPlay());

        float loadDeadline = Time.realtimeSinceStartup + 25f;
        while (SceneManager.GetActiveScene().name != "TestRange" && Time.realtimeSinceStartup < loadDeadline)
            yield return null;
        Assert.AreEqual("TestRange", SceneManager.GetActiveScene().name);
        Assert.IsTrue(LoadoutPauseMenu.CanReturnToLobby());
        Assert.IsTrue(LoadoutPauseMenu.ReturnToLobby());

        float lobbyDeadline = Time.realtimeSinceStartup + 30f;
        while (SceneManager.GetActiveScene().name != LoadoutPauseMenu.LobbySceneName
               && Time.realtimeSinceStartup < lobbyDeadline)
            yield return null;
        Assert.AreEqual(LoadoutPauseMenu.LobbySceneName, SceneManager.GetActiveScene().name);
        Assert.IsFalse(LoadoutPauseMenu.CanReturnToLobby());
    }

    [UnityTest]
    public IEnumerator Lobby_FreePlay_CanLoadTestRange()
    {
        DesktopLobbyMenu menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        if (menu == null)
        {
            DesktopLobbyBootstrap.EnsureComponents();
            yield return null;
            menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        }

        Assert.IsNotNull(menu);
        int testRange = MapCatalog.IndexOfScene("TestRange");
        Assume.That(testRange >= 0);
        menu.SetHuntMode(HuntMode.None);
        menu.SetMapIndex(testRange);
        Assert.IsTrue(menu.TryPlay());

        float deadline = Time.realtimeSinceStartup + 25f;
        while (SceneManager.GetActiveScene().name != "TestRange" && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.AreEqual("TestRange", SceneManager.GetActiveScene().name);
        Assert.AreEqual(HuntMode.None, HuntLaunch.Current);
    }
}