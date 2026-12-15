using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Writes lobby / skin verify PNGs at 1920x1080 and 1280x720 into the agent store.</summary>
public class HuntLobbyCapturePlayModeTests
{
    private const string OutDir =
        @"C:\Users\Oldst\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-01a1fe41-b815-7474-ade5-6e56d6e6663b\files\media\verify\hunt-lobby";

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Directory.CreateDirectory(OutDir);
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        PlayerPrefs.DeleteKey("cod.player_skin_id");
        if (!Application.CanStreamedLevelBeLoaded(LoadoutPauseMenu.LobbySceneName))
            Assert.Ignore("Lobby scene missing from build");
        SceneManager.LoadScene(LoadoutPauseMenu.LobbySceneName, LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.5f);
        DesktopLobbyBootstrap.EnsureComponents();
        yield return null;
    }

    [UnityTest]
    public IEnumerator Capture_LobbySections_AndPlayerSkins()
    {
        DesktopLobbyMenu menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        Assert.IsNotNull(menu);
        LobbyPlayerStage stage = Object.FindAnyObjectByType<LobbyPlayerStage>();
        Assert.IsNotNull(stage);

        yield return CaptureSection(menu, stage, DesktopLobbyMenu.LobbySection.Home, "lobby");
        yield return CaptureSection(menu, stage, DesktopLobbyMenu.LobbySection.PlayerSkins, "skins");
        yield return CaptureSection(menu, stage, DesktopLobbyMenu.LobbySection.ClassEdit, "class");
        yield return CaptureSection(menu, stage, DesktopLobbyMenu.LobbySection.CamoEdit, "camo");
        yield return CaptureSection(menu, stage, DesktopLobbyMenu.LobbySection.Maps, "maps");

        // Four-skin lineup.
        yield return CapturePlayersLineup();

        // Selected skin as in-game player body on City Block.
        PlayerSkins.Select("Vesper");
        Assert.IsTrue(PlayerSkins.IsAvailable("Vesper"));
        SceneManager.LoadScene("CityBlock", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(1.0f);

        Camera cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("CaptureCam");
            cam = go.AddComponent<Camera>();
            cam.transform.position = new Vector3(2f, 2.2f, -10f);
            cam.transform.LookAt(new Vector3(2f, 1.2f, 0f));
        }

        var bodyHost = new GameObject("SelectedPlayerBody");
        bodyHost.transform.position = new Vector3(2f, 0f, 0f);
        GameObject preview = PlayerSkins.CreatePreview(PlayerSkins.SelectedId, bodyHost.transform);
        Assert.IsNotNull(preview, "selected skin should preview in-game");
        yield return null;
        WriteCamera(cam, Path.Combine(OutDir, "player-in-game.png"), 1920, 1080);

        Assert.Greater(new FileInfo(Path.Combine(OutDir, "lobby.png")).Length, 20_000);
        Assert.Greater(new FileInfo(Path.Combine(OutDir, "skins.png")).Length, 20_000);
        Assert.Greater(new FileInfo(Path.Combine(OutDir, "players.png")).Length, 20_000);
        Assert.Greater(new FileInfo(Path.Combine(OutDir, "player-in-game.png")).Length, 20_000);
        Assert.Greater(new FileInfo(Path.Combine(OutDir, "lobby-720.png")).Length, 10_000);
    }

    private static IEnumerator CaptureSection(
        DesktopLobbyMenu menu,
        LobbyPlayerStage stage,
        DesktopLobbyMenu.LobbySection section,
        string stem)
    {
        menu.SetSection(section);
        if (section == DesktopLobbyMenu.LobbySection.PlayerSkins)
        {
            PlayerSkins.Select("Vesper");
            stage.RefreshPreview("Vesper");
        }

        yield return null;
        yield return null;

        Camera stageCam = stage.GetComponentInChildren<Camera>(true);
        Assert.IsNotNull(stageCam, "stage camera");
        WriteCamera(stageCam, Path.Combine(OutDir, stem + ".png"), 1920, 1080);
        WriteCamera(stageCam, Path.Combine(OutDir, stem + "-720.png"), 1280, 720);
    }

    private static IEnumerator CapturePlayersLineup()
    {
        var host = new GameObject("PlayersLineup");
        var camGo = new GameObject("PlayersCam");
        camGo.transform.SetParent(host.transform, false);
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
        cam.transform.position = new Vector3(0f, 1.15f, -4.4f);
        cam.transform.LookAt(new Vector3(0f, 0.95f, 0f));

        string[] ids = { "Luma", "Khepri", "Vesper", "Vesper-Fox" };
        for (int i = 0; i < ids.Length; i++)
        {
            Assert.IsTrue(PlayerSkins.IsAvailable(ids[i]), ids[i] + " available");
            var slot = new GameObject(ids[i]);
            slot.transform.SetParent(host.transform, false);
            slot.transform.localPosition = new Vector3((i - 1.5f) * 1.7f, 0f, 0f);
            Assert.IsNotNull(PlayerSkins.CreatePreview(ids[i], slot.transform), ids[i] + " preview");
        }

        yield return null;
        WriteCamera(cam, Path.Combine(OutDir, "players.png"), 1920, 1080);
        Object.Destroy(host);
    }

    private static void WriteCamera(Camera cam, string path, int w, int h)
    {
        RenderTexture prev = cam.targetTexture;
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = prev;
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.Destroy(tex);
        Object.Destroy(rt);
        Debug.Log("[HuntLobbyCapture] wrote " + path + " bytes=" + new FileInfo(path).Length);
    }
}
