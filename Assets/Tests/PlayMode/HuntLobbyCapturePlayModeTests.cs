using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Smoke that lobby scene + FaceCameraFullBody + skins are available.
/// Full IMGUI ScreenCapture is AgentHuntLobbyCapture.CaptureUiBatch (no -batchmode).
/// </summary>
public class HuntLobbyCapturePlayModeTests
{
    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        PlayerPrefs.DeleteKey("cod.player_skin_id");
        if (!Application.CanStreamedLevelBeLoaded(LoadoutPauseMenu.LobbySceneName))
            Assert.Ignore("Lobby scene missing from build");

        SceneManager.LoadScene(LoadoutPauseMenu.LobbySceneName, LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.4f);
        DesktopLobbyBootstrap.EnsureComponents();
        yield return null;
    }

    [UnityTest]
    public IEnumerator Lobby_FaceCamera_AndSkins_Ready()
    {
        DesktopLobbyMenu menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        Assert.IsNotNull(menu);
        LobbyPlayerStage stage = Object.FindAnyObjectByType<LobbyPlayerStage>();
        Assert.IsNotNull(stage);

        stage.FaceCameraFullBody();
        Assert.IsNotNull(stage.StageCamera);
        Assert.That(stage.StageCamera.transform.localPosition.z, Is.LessThan(-3f));

        Assert.IsTrue(PlayerSkins.IsAvailable("Luma"));
        Assert.IsTrue(PlayerSkins.IsAvailable("Vesper"));
        PlayerSkins.Select("Vesper");
        stage.RefreshPreview("Vesper");
        stage.FaceCameraFullBody();
        Assert.IsNotNull(stage.Texture);

        menu.SetSection(DesktopLobbyMenu.LobbySection.Home);
        menu.SetHuntMode(HuntMode.Solo);
        Assert.AreEqual(HuntMode.Solo, menu.SelectedHuntMode);
        yield return null;
    }
}
