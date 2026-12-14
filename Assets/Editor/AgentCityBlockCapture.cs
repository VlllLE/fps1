using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Batch Camera.Render shots of City Block into the parent agent store verify folder.
/// CLI: -batchmode -executeMethod AgentCityBlockCapture.CaptureBatch
/// Optional: -suffix -final  (writes square-final.png etc.)
/// </summary>
public static class AgentCityBlockCapture
{
    private const string DefaultOut =
        @"C:\Users\Oldst\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-01a1fe41-b815-7474-ade5-6e56d6e6663b\files\media\verify\city-block";

    private const int Width = 1920;
    private const int Height = 1080;

    public static void CaptureBatch()
    {
        try
        {
            CaptureAll(ParseSuffix(), ParseOutDir());
            EditorApplication.Exit(0);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    private static string ParseSuffix()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-suffix")
                return args[i + 1];
        }

        return "-final";
    }

    private static string ParseOutDir()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-outDir")
                return args[i + 1];
        }

        return DefaultOut;
    }

    private static void CaptureAll(string suffix, string outDir)
    {
        Directory.CreateDirectory(outDir);
        FpsMaps.CityBlock.EditorTools.CityBlockMapBuilder.Build();
        Scene scene = EditorSceneManager.OpenScene(FpsMaps.CityBlock.CityBlockLayout.ScenePath, OpenSceneMode.Single);

        var go = new GameObject("AgentCaptureCam");
        Camera cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.allowHDR = false;
        cam.allowMSAA = false;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 400f;
        cam.fieldOfView = 60f;

        // Civic square + ruined monument, windowed facades, sidewalk/kerb edge.
        Shot(cam, Path.Combine(outDir, "square" + suffix + ".png"),
            new Vector3(2f, 2.6f, -22f), new Vector3(0f, 4.0f, 4f), 60f);

        // West street: tenement east facade windows + west sidewalk shopfronts.
        Shot(cam, Path.Combine(outDir, "street" + suffix + ".png"),
            new Vector3(-30f, 2.2f, -24f), new Vector3(-40f, 3.5f, 2f), 58f);

        // East-north room: table, chair, radiator, hazard poster on partition.
        Shot(cam, Path.Combine(outDir, "interior" + suffix + ".png"),
            new Vector3(-30.2f, 1.55f, 7.0f), new Vector3(-36.5f, 1.35f, 9.8f), 70f);

        // Aerial framing both plant A and B; slightly flatter so near-ruin bases read above the wall.
        Shot(cam, Path.Combine(outDir, "sites" + suffix + ".png"),
            new Vector3(0f, 48f, -18f), new Vector3(0f, 2f, 34f), 66f);

        // Refresh map-picker card from the square hero angle (512x288 JPG).
        WriteThumb(cam, "Assets/Resources/MapThumbs/CityBlock.jpg",
            new Vector3(2f, 2.6f, -22f), new Vector3(0f, 4.0f, 4f), 60f);

        Object.DestroyImmediate(go);
        Debug.Log("[AgentCityBlockCapture] wrote verify shots to " + outDir + " suffix=" + suffix);
        EditorSceneManager.CloseScene(scene, true);
    }

    private static Texture2D RenderFrame(Camera cam, Vector3 pos, Vector3 lookAt, float fov, int w, int h)
    {
        cam.fieldOfView = fov;
        cam.transform.position = pos;
        cam.transform.rotation = Quaternion.LookRotation((lookAt - pos).normalized, Vector3.up);

        var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 1;
        cam.targetTexture = rt;
        cam.Render();

        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        return tex;
    }

    private static void Shot(Camera cam, string path, Vector3 pos, Vector3 lookAt, float fov)
    {
        Texture2D tex = RenderFrame(cam, pos, lookAt, fov, Width, Height);
        byte[] png = tex.EncodeToPNG();
        File.WriteAllBytes(path, png);
        Debug.Log("[AgentCityBlockCapture] wrote " + path + " bytes=" + png.Length);
        Object.DestroyImmediate(tex);
    }

    private static void WriteThumb(Camera cam, string assetPath, Vector3 pos, Vector3 lookAt, float fov)
    {
        Texture2D tex = RenderFrame(cam, pos, lookAt, fov, 512, 288);
        byte[] jpg = tex.EncodeToJPG(85);
        string full = Path.GetFullPath(Path.Combine(Application.dataPath, "..", assetPath));
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        File.WriteAllBytes(full, jpg);
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath);
        Debug.Log("[AgentCityBlockCapture] refreshed thumb " + assetPath + " bytes=" + jpg.Length);
    }
}
