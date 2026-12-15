using System.Collections;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Playmode capture of the real OPERATIONS IMGUI plus face-on skin lineup / third-person skin.
/// Started by AgentHuntLobbyCapture.CaptureUiBatch (editor, no -batchmode).
/// Bootstraps via RuntimeInitializeOnLoad so domain reload does not drop the editor callback.
/// </summary>
public sealed class HuntLobbyUiCaptureRunner : MonoBehaviour
{
    public const string PendingKey = "AgentHuntLobbyCapture.PendingUi";
    public const string OutDirKey = "AgentHuntLobbyCapture.OutDir";
    public const string DefaultOut =
        @"C:\Users\Oldst\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-01a1fe41-b815-7474-ade5-6e56d6e6663b\files\media\verify\hunt-lobby";

    private string outDir;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootFromSession()
    {
        if (!SessionState.GetBool(PendingKey, false))
            return;
        SessionState.SetBool(PendingKey, false);
        string dir = SessionState.GetString(OutDirKey, DefaultOut);
        var host = new GameObject("HuntLobbyUiCaptureRunner");
        host.AddComponent<HuntLobbyUiCaptureRunner>().Begin(dir);
    }
#endif

    public void Begin(string directory)
    {
        outDir = directory;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        Directory.CreateDirectory(outDir);
        Screen.SetResolution(1920, 1080, FullScreenMode.Windowed);
        yield return null;

        DesktopLobbyBootstrap.EnsureComponents();
        DesktopLobbyMenu menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        LobbyPlayerStage stage = Object.FindAnyObjectByType<LobbyPlayerStage>();
        if (menu == null || stage == null)
        {
            Fail("DesktopLobbyMenu / LobbyPlayerStage missing");
            yield break;
        }

        stage.FaceCameraFullBody();
        PlayerSkins.Select("Luma");
        stage.RefreshPreview("Luma");
        menu.SetHuntMode(HuntMode.Solo);
        yield return CaptureUi(menu, stage, DesktopLobbyMenu.LobbySection.Home, "lobby.png", HuntMode.Solo);

        menu.SetHuntMode(HuntMode.Squad);
        PlayerSkins.Select("Vesper");
        stage.RefreshPreview("Vesper");
        yield return CaptureUi(menu, stage, DesktopLobbyMenu.LobbySection.PlayerSkins, "skins.png", HuntMode.Squad);

        yield return CaptureUi(menu, stage, DesktopLobbyMenu.LobbySection.ClassEdit, "class.png", HuntMode.Solo);
        yield return CaptureUi(menu, stage, DesktopLobbyMenu.LobbySection.CamoEdit, "camo.png", HuntMode.None);
        yield return CaptureUi(menu, stage, DesktopLobbyMenu.LobbySection.Maps, "maps.png", HuntMode.Squad);

        yield return CapturePlayersLineup();
        yield return CaptureThirdPerson();

        Debug.Log("[AgentHuntLobbyCapture] UI capture complete -> " + outDir);
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += () => EditorApplication.Exit(0);
#endif
    }

    private IEnumerator CaptureUi(
        DesktopLobbyMenu menu,
        LobbyPlayerStage stage,
        DesktopLobbyMenu.LobbySection section,
        string fileName,
        HuntMode mode)
    {
        menu.SetSection(section);
        menu.SetHuntMode(mode);
        stage.FaceCameraFullBody();
        stage.RefreshPreview(PlayerSkins.SelectedId);
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();
        WriteScreen(Path.Combine(outDir, fileName));
        Debug.Log("[AgentHuntLobbyCapture] UI " + section + " -> " + fileName);
    }

    private IEnumerator CapturePlayersLineup()
    {
        var host = new GameObject("PlayersLineup");
        var camGo = new GameObject("PlayersCam");
        camGo.transform.SetParent(host.transform, false);
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f);
        cam.transform.position = new Vector3(0f, 1.2f, -7.2f);
        cam.transform.LookAt(new Vector3(0f, 1.0f, 0f));
        cam.fieldOfView = 32f;

        string[] ids = { "Luma", "Khepri", "Vesper", "Vesper-Fox" };
        for (int i = 0; i < ids.Length; i++)
        {
            if (!PlayerSkins.IsAvailable(ids[i]))
            {
                Debug.LogWarning("[AgentHuntLobbyCapture] skin unavailable in lineup: " + ids[i]);
                continue;
            }

            var slot = new GameObject(ids[i]);
            slot.transform.SetParent(host.transform, false);
            slot.transform.localPosition = new Vector3((i - 1.5f) * 2.35f, 0f, 0f);
            slot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (PlayerSkins.CreatePreview(ids[i], slot.transform) == null)
                Debug.LogWarning("[AgentHuntLobbyCapture] CreatePreview failed: " + ids[i]);
        }

        yield return null;
        yield return new WaitForEndOfFrame();
        WriteCamera(cam, Path.Combine(outDir, "players.png"), 1920, 1080);
        Destroy(host);
    }

    private IEnumerator CaptureThirdPerson()
    {
        // Dedicated third-person plate of the selected high-poly skin (avoid CityBlock load hangs in editor capture).
        PlayerSkins.Select("Vesper");
        var host = new GameObject("ThirdPersonSelectedSkin");
        var camGo = new GameObject("ThirdPersonCam");
        camGo.transform.SetParent(host.transform, false);
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.10f, 0.12f, 0.16f);

        var body = new GameObject("Body");
        body.transform.SetParent(host.transform, false);
        // Slight yaw so the 3/4 third-person read shows depth while still facing the lens.
        body.transform.rotation = Quaternion.Euler(0f, 155f, 0f);
        AssertPreview(PlayerSkins.CreatePreview("Vesper", body.transform), "Vesper");

        Vector3 focus = Vector3.up * 1.15f;
        cam.transform.position = focus + new Vector3(1.15f, 0.65f, -3.6f);
        cam.transform.LookAt(focus);
        cam.fieldOfView = 38f;

        yield return null;
        yield return new WaitForEndOfFrame();
        WriteCamera(cam, Path.Combine(outDir, "player-third-person.png"), 1920, 1080);
        Destroy(host);
    }

    private static void AssertPreview(GameObject preview, string id)
    {
        if (preview == null)
            Debug.LogError("[AgentHuntLobbyCapture] CreatePreview failed for " + id);
    }

    private static void WriteScreen(string path)
    {
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        if (shot == null)
            throw new System.InvalidOperationException("ScreenCapture returned null for " + path);
        Texture2D sized = EnsureSize(shot, 1920, 1080);
        File.WriteAllBytes(path, sized.EncodeToPNG());
        if (!ReferenceEquals(sized, shot))
            Destroy(sized);
        Destroy(shot);
        Debug.Log("[AgentHuntLobbyCapture] wrote " + path + " bytes=" + new FileInfo(path).Length
            + " screen=" + Screen.width + "x" + Screen.height);
    }

    private static Texture2D EnsureSize(Texture2D source, int w, int h)
    {
        if (source.width == w && source.height == h)
            return source;

        var rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, rt);
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        Destroy(rt);
        return tex;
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
        Destroy(tex);
        Destroy(rt);
        Debug.Log("[AgentHuntLobbyCapture] wrote " + path + " bytes=" + new FileInfo(path).Length);
    }

    private static void Fail(string message)
    {
        Debug.LogError("[AgentHuntLobbyCapture] " + message);
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += () => EditorApplication.Exit(1);
#endif
    }
}
