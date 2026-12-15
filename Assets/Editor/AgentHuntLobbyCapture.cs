using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Captures lobby + skin verify shots into the parent agent store.
/// Real IMGUI UI: run WITHOUT -batchmode:
///   Unity -projectPath . -executeMethod AgentHuntLobbyCapture.CaptureUiBatch
/// Offline stage composites (batchmode-safe):
///   Unity -batchmode -projectPath . -executeMethod AgentHuntLobbyCapture.CaptureBatch -quit
/// </summary>
public static class AgentHuntLobbyCapture
{
    /// <summary>Enter playmode and ScreenCapture the real OPERATIONS IMGUI (no -batchmode).</summary>
    public static void CaptureUiBatch()
    {
        string outDir = ParseOutDir();
        Directory.CreateDirectory(outDir);
        // Survives playmode domain reload; runner boots via RuntimeInitializeOnLoadMethod.
        SessionState.SetBool(HuntLobbyUiCaptureRunner.PendingKey, true);
        SessionState.SetString(HuntLobbyUiCaptureRunner.OutDirKey, outDir);

        LobbySceneBuilder.CreateOrUpdate();
        var scene = EditorSceneManager.OpenScene(LobbySceneBuilder.ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[AgentHuntLobbyCapture] Lobby scene failed to open");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[AgentHuntLobbyCapture] entering playmode for UI capture -> " + outDir);
        EditorApplication.isPlaying = true;
    }

    /// <summary>Offline composites (batchmode-safe). Prefer CaptureUiBatch for real menu chrome.</summary>
    public static void CaptureBatch()
    {
        try
        {
            string outDir = ParseOutDir();
            Directory.CreateDirectory(outDir);
            CaptureLobbyResolutions(outDir);
            CaptureSkinPreviews(outDir);
            CapturePlayerInGame(outDir);

            Debug.Log("[AgentHuntLobbyCapture] wrote shots to " + outDir);
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    private static string ParseOutDir()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-outDir")
                return args[i + 1];
        }

        return HuntLobbyUiCaptureRunner.DefaultOut;
    }

    private static void CaptureLobbyResolutions(string outDir)
    {
        LobbySceneBuilder.CreateOrUpdate();
        var scene = EditorSceneManager.OpenScene(LobbySceneBuilder.ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
            throw new System.InvalidOperationException("Lobby scene failed to open");
        DesktopLobbyBootstrap.EnsureComponents();
        DesktopLobbyMenu menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        if (menu == null)
            throw new System.InvalidOperationException("DesktopLobbyMenu missing");

        LobbyPlayerStage stage = Object.FindAnyObjectByType<LobbyPlayerStage>();
        if (stage == null)
            throw new System.InvalidOperationException("LobbyPlayerStage missing");

        stage.FaceCameraFullBody();
        stage.RefreshPreview(PlayerSkins.SelectedId);
        stage.FaceCameraFullBody();

        CaptureLobbySection(menu, stage, DesktopLobbyMenu.LobbySection.Home, "lobby", outDir);
        CaptureLobbySection(menu, stage, DesktopLobbyMenu.LobbySection.PlayerSkins, "skins", outDir);
        CaptureLobbySection(menu, stage, DesktopLobbyMenu.LobbySection.ClassEdit, "class", outDir);
        CaptureLobbySection(menu, stage, DesktopLobbyMenu.LobbySection.CamoEdit, "camo", outDir);
        CaptureLobbySection(menu, stage, DesktopLobbyMenu.LobbySection.Maps, "maps", outDir);
    }

    private static void CaptureLobbySection(
        DesktopLobbyMenu menu,
        LobbyPlayerStage stage,
        DesktopLobbyMenu.LobbySection section,
        string fileStem,
        string outDir)
    {
        menu.SetSection(section);
        if (section == DesktopLobbyMenu.LobbySection.PlayerSkins)
        {
            PlayerSkins.Select("Vesper");
            stage.RefreshPreview("Vesper");
        }
        else if (section == DesktopLobbyMenu.LobbySection.Home)
        {
            stage.RefreshPreview(PlayerSkins.SelectedId);
        }

        stage.FaceCameraFullBody();
        Camera stageCam = stage.StageCamera != null ? stage.StageCamera : stage.GetComponentInChildren<Camera>(true);
        if (stageCam == null)
            throw new System.InvalidOperationException("Lobby stage camera missing");

        ForceLayer(stage.transform, LobbyPlayerStage.PreviewLayer);

        WriteFramedLobbyShot(stageCam, Path.Combine(outDir, fileStem + ".png"), 1920, 1080, section.ToString());
        WriteFramedLobbyShot(stageCam, Path.Combine(outDir, fileStem + "-720.png"), 1280, 720, section.ToString());
        Debug.Log("[AgentHuntLobbyCapture] " + section + " captured");
    }

    private static void ForceLayer(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++)
            ForceLayer(root.GetChild(i), layer);
    }

    private static void WriteFramedLobbyShot(Camera stageCam, string path, int w, int h, string label)
    {
        var plate = new Texture2D(w, h, TextureFormat.RGB24, false);
        Color bg = new Color(0.05f, 0.07f, 0.12f, 1f);
        Color[] fill = new Color[w * h];
        for (int i = 0; i < fill.Length; i++)
            fill[i] = bg;
        plate.SetPixels(fill);

        RenderTexture prevTarget = stageCam.targetTexture;
        int prevMask = stageCam.cullingMask;
        var rt = new RenderTexture(960, 1200, 24, RenderTextureFormat.ARGB32);
        stageCam.cullingMask = 1 << LobbyPlayerStage.PreviewLayer;
        stageCam.targetTexture = rt;
        stageCam.Render();
        RenderTexture.active = rt;
        var preview = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        preview.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        preview.Apply();
        stageCam.targetTexture = prevTarget;
        stageCam.cullingMask = prevMask;
        RenderTexture.active = null;

        int destH = Mathf.RoundToInt(h * 0.82f);
        int destW = Mathf.RoundToInt(destH * (960f / 1200f));
        int ox = (w - destW) / 2;
        int oy = (h - destH) / 2;
        for (int y = 0; y < destH; y++)
        {
            int sy = Mathf.Clamp(Mathf.RoundToInt((y / (float)destH) * (preview.height - 1)), 0, preview.height - 1);
            for (int x = 0; x < destW; x++)
            {
                int sx = Mathf.Clamp(Mathf.RoundToInt((x / (float)destW) * (preview.width - 1)), 0, preview.width - 1);
                plate.SetPixel(ox + x, oy + y, preview.GetPixel(sx, sy));
            }
        }

        for (int y = h - 48; y < h; y++)
        for (int x = 0; x < w; x++)
            plate.SetPixel(x, y, new Color(0.08f, 0.1f, 0.16f));

        plate.Apply();
        File.WriteAllBytes(path, plate.EncodeToPNG());
        Object.DestroyImmediate(plate);
        Object.DestroyImmediate(preview);
        Object.DestroyImmediate(rt);
        Debug.Log("[AgentHuntLobbyCapture] wrote " + path + " label=" + label);
    }

    private static void CaptureSkinPreviews(string outDir)
    {
        var host = new GameObject("SkinPreviewCaptureHost");
        var camGo = new GameObject("SkinPreviewCam");
        camGo.transform.SetParent(host.transform, false);
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.12f, 1f);
        cam.cullingMask = ~0;
        cam.transform.localPosition = new Vector3(0f, 1.2f, -7.2f);
        cam.transform.LookAt(new Vector3(0f, 1.0f, 0f));
        cam.fieldOfView = 32f;

        string[] ids = { "Luma", "Khepri", "Vesper", "Vesper-Fox" };
        for (int i = 0; i < ids.Length; i++)
        {
            if (!PlayerSkins.IsAvailable(ids[i]))
            {
                Debug.LogWarning("[AgentHuntLobbyCapture] skin unavailable: " + ids[i]);
                continue;
            }

            var slot = new GameObject("Slot_" + ids[i]);
            slot.transform.SetParent(host.transform, false);
            slot.transform.localPosition = new Vector3((i - 1.5f) * 2.35f, 0f, 0f);
            slot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            PlayerSkins.CreatePreview(ids[i], slot.transform);
        }

        Shot(cam, Path.Combine(outDir, "players.png"), 1920, 1080);
        Object.DestroyImmediate(host);
    }

    private static void CapturePlayerInGame(string outDir)
    {
        PlayerSkins.Select("Vesper");
        EditorSceneManager.OpenScene("Assets/Scenes/CityBlock.unity", OpenSceneMode.Single);

        var host = new GameObject("InGameSkinCapture");
        var camGo = new GameObject("InGameCam");
        camGo.transform.SetParent(host.transform, false);
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;

        var bodyHost = new GameObject("SelectedPlayerBody");
        bodyHost.transform.position = new Vector3(2f, 0f, 0f);
        bodyHost.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        GameObject preview = PlayerSkins.CreatePreview(PlayerSkins.SelectedId, bodyHost.transform);
        if (preview == null)
            Debug.LogWarning("[AgentHuntLobbyCapture] in-game preview missing for " + PlayerSkins.SelectedId);

        Vector3 focus = bodyHost.transform.position + Vector3.up * 1.15f;
        cam.transform.position = focus + new Vector3(0.55f, 0.55f, -3.4f);
        cam.transform.LookAt(focus);
        cam.fieldOfView = 40f;

        Shot(cam, Path.Combine(outDir, "player-third-person.png"), 1920, 1080);
        Shot(cam, Path.Combine(outDir, "player-in-game.png"), 1920, 1080);
        Object.DestroyImmediate(host);
        Object.DestroyImmediate(bodyHost);
    }

    private static void Shot(Camera cam, string path, int w, int h)
    {
        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        RenderTexture prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        cam.targetTexture = prev;
        RenderTexture.active = null;
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(rt);
        Debug.Log("[AgentHuntLobbyCapture] wrote " + path + " bytes=" + new FileInfo(path).Length);
    }
}
