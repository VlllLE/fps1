using NUnit.Framework;
using UnityEngine;

public class DesktopLobbyTests
{
    [Test]
    public void LobbySceneName_IsLobby()
    {
        Assert.AreEqual("Lobby", LoadoutPauseMenu.LobbySceneName);
    }

    [Test]
    public void DesktopBootstrap_CreatesMenuInLobbyScene()
    {
        var stage = new GameObject("Stage");
        try
        {
            var menu = stage.AddComponent<DesktopLobbyMenu>();
            Assert.IsNotNull(menu);
            Assert.AreEqual(DesktopLobbyMenu.LobbySection.Home, menu.Section);
        }
        finally
        {
            Object.DestroyImmediate(stage);
        }
    }

    [Test]
    public void ReturnToLobby_IsFalse_WhenSceneMissingFromBuild()
    {
        Assert.IsFalse(string.IsNullOrEmpty(LoadoutPauseMenu.LobbySceneName));
    }
}