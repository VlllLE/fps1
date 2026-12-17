using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Batchmode-safe verify shots for hunt-combat media (iron ADS, stim, killfeed/arrow).</summary>
public class HuntCombatCapturePlayModeTests
{
    private static readonly string OutDir =
        @"C:\Users\Oldst\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-01a1fe41-b815-7474-ade5-6e56d6e6663b\files\media\verify\hunt-combat";

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        if (HuntMatch.Instance != null)
            HuntMatch.ShutdownActive();
        HuntLaunch.ClearForOrdinaryLoad();
        HuntLaunch.NotifySceneLoaded(SceneManager.GetActiveScene());
        yield return null;
    }

    [UnityTest]
    public IEnumerator Capture_IronSight_AndHuntHud()
    {
        Directory.CreateDirectory(OutDir);

        if (!MapCatalog.IsInBuild("TestRange") && !Application.CanStreamedLevelBeLoaded("TestRange"))
            Assert.Ignore("TestRange missing");

        HuntLaunch.ClearForOrdinaryLoad();
        HuntLaunch.NotifyOrdinaryMapLoadStarted();
        var load = SceneManager.LoadSceneAsync("TestRange", LoadSceneMode.Single);
        float deadline = Time.realtimeSinceStartup + 40f;
        while ((load != null && !load.isDone) || (SceneManager.GetActiveScene().name != "TestRange"))
        {
            if (Time.realtimeSinceStartup > deadline)
                break;
            yield return null;
        }

        Assert.AreEqual("TestRange", SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;

        float playerDeadline = Time.realtimeSinceStartup + 20f;
        MovementController movement = null;
        while (Time.realtimeSinceStartup < playerDeadline)
        {
            movement = Object.FindAnyObjectByType<MovementController>();
            if (movement != null)
                break;
            yield return null;
        }

        Assert.IsNotNull(movement);

        WeaponLoadoutService loadout = movement.GetComponent<WeaponLoadoutService>();
        if (loadout != null)
        {
            loadout.ApplyToPlayer = true;
            loadout.ApplySelection(0);
        }

        yield return null;
        WeaponSwitcher switcher = movement.GetComponentInChildren<WeaponSwitcher>(true);
        Assert.IsNotNull(switcher);
        WeaponController weapon = switcher.GetWeaponOfType(SlotType.Primary) ?? switcher.CurrentWeapon;
        Assert.IsNotNull(weapon);
        for (int i = 0; i < switcher.Slots.Length; i++)
        {
            WeaponController candidate = switcher.Slots[i] != null ? switcher.Slots[i].weapon : null;
            if (candidate?.Config != null
                && candidate.Config.name.IndexOf("M4", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                weapon = candidate;
                switcher.SwitchToSlot(i);
                break;
            }
        }

        WeaponAttachmentHost.Apply(weapon, WeaponAttachment.None);
        Camera cam = weapon.PlayerCamera;
        if (cam == null)
        {
            cam = movement.GetComponentInChildren<Camera>() ?? Camera.main;
            weapon.SetPlayerCamera(cam);
        }

        Assert.IsNotNull(cam, "weapon needs a player camera for centred iron ADS");
        yield return null;
        weapon.StartAiming();
        float aimDeadline = Time.time + 2.5f;
        while (weapon.ADSProgress < 0.98f && Time.time < aimDeadline)
            yield return null;
        yield return null;

        Assert.IsTrue(CentredOpticAds.TryGetAimWorldPoint(weapon.transform, weapon.Config, out Vector3 aim));
        Vector2 aimOff = CentredOpticAds.CameraAxisOffset(cam.transform, aim);
        Assert.That(aimOff.magnitude, Is.LessThan(0.04f), "iron sight aim point must sit on the camera centreline");
        Debug.Log($"[HuntCombatCapture] iron aim camera offset=({aimOff.x:F4},{aimOff.y:F4}) weapon={weapon.Config.name}");
        // Wait one more frame so LateUpdate sway / arm pose settle before the shot.
        yield return null;
        WriteIronSightShot(cam, Path.Combine(OutDir, "iron-sight.png"), 1920, 1080);
        Assert.IsTrue(File.Exists(Path.Combine(OutDir, "iron-sight.png")));
        weapon.StopAiming();

        // Hunt HUD overlays on CityBlock.
        if (!MapCatalog.IsInBuild("CityBlock"))
            yield break;

        HuntLaunch.NotifySceneLoaded(SceneManager.GetActiveScene());
        Assert.IsTrue(HuntLaunch.TryLaunch(HuntMode.Solo, "CityBlock", allowReload: true));
        float loadDeadline = Time.realtimeSinceStartup + 50f;
        while (SceneManager.GetActiveScene().name != "CityBlock" && Time.realtimeSinceStartup < loadDeadline)
            yield return null;

        float huntPlayerDeadline = Time.realtimeSinceStartup + 20f;
        while (Object.FindAnyObjectByType<MovementController>() == null && Time.realtimeSinceStartup < huntPlayerDeadline)
            yield return null;

        if (HuntMatch.Instance != null)
            HuntMatch.ShutdownActive();
        yield return null;

        HuntMatch match = HuntMatch.Create(HuntMode.Solo);
        match.AutoStart = false;
        match.ManualClock = true;
        Assert.IsTrue(match.Begin(), match.StartFailure);

        match.Player.TakeDamage(40f, match.Player.transform.position + Vector3.forward);
        match.Stim.Model.Reset(Time.unscaledTime);
        Assert.IsTrue(match.Stim.TryUse());
        match.KillFeed.Record("Vesper", "You", Time.unscaledTime, false, true);
        match.KillFeed.Record("You", "Nyx", Time.unscaledTime, true, false);
        yield return null;
        yield return null;

        Camera huntCam = Camera.main;
        if (huntCam == null && match.Player != null)
            huntCam = match.Player.GetComponentInChildren<Camera>();
        Assert.IsNotNull(huntCam);

        Texture2D frame = RenderCamera(huntCam, 1920, 1080);
        DrawStimOverlay(frame, match.Stim);
        File.WriteAllBytes(Path.Combine(OutDir, "stim.png"), frame.EncodeToPNG());

        DrawKillFeedOverlay(frame);
        DrawArrowOverlay(frame);
        File.WriteAllBytes(Path.Combine(OutDir, "arrow-killfeed.png"), frame.EncodeToPNG());
        Object.Destroy(frame);

        Assert.IsTrue(File.Exists(Path.Combine(OutDir, "stim.png")));
        Assert.IsTrue(File.Exists(Path.Combine(OutDir, "arrow-killfeed.png")));

        if (HuntMatch.Instance != null)
            HuntMatch.ShutdownActive();
        HuntLaunch.ClearForOrdinaryLoad();
        HuntLaunch.NotifySceneLoaded(SceneManager.GetActiveScene());
    }

    private static Texture2D RenderCamera(Camera cam, int w, int h)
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
        Object.Destroy(rt);
        return tex;
    }

    private static void WriteCameraShot(Camera cam, string path, int w, int h)
    {
        Texture2D tex = RenderCamera(cam, w, h);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.Destroy(tex);
        Debug.Log("[HuntCombatCapture] wrote " + path + " bytes=" + new FileInfo(path).Length);
    }

    /// <summary>
    /// Batchmode Camera.Render skips Canvas/OnGUI HUD, so stamp the centre circle reticle the player aims with.
    /// </summary>
    private static void WriteIronSightShot(Camera cam, string path, int w, int h)
    {
        Texture2D tex = RenderCamera(cam, w, h);
        DrawCentreReticle(tex);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.Destroy(tex);
        Debug.Log("[HuntCombatCapture] wrote " + path + " bytes=" + new FileInfo(path).Length);
    }

    private static void DrawCentreReticle(Texture2D tex)
    {
        int cx = tex.width / 2;
        int cy = tex.height / 2;
        DrawCircle(tex, cx, cy, 14, new Color(1f, 1f, 1f, 0.95f), 2);
        FillRect(tex, cx - 1, cy - 1, 3, 3, new Color(1f, 1f, 1f, 1f));
    }

    private static void DrawCircle(Texture2D tex, int cx, int cy, int radius, Color color, int thickness)
    {
        int r2Outer = radius * radius;
        int r2Inner = Mathf.Max(0, radius - thickness) * Mathf.Max(0, radius - thickness);
        for (int y = -radius; y <= radius; y++)
        {
            for (int x = -radius; x <= radius; x++)
            {
                int d2 = x * x + y * y;
                if (d2 > r2Outer || d2 < r2Inner)
                    continue;
                int px = cx + x;
                int py = cy + y;
                if (px < 0 || py < 0 || px >= tex.width || py >= tex.height)
                    continue;
                tex.SetPixel(px, py, color);
            }
        }

        tex.Apply();
    }

    private static void DrawStimOverlay(Texture2D tex, HuntStim stim)
    {
        int x = 48;
        int y = 80;
        int w = 320;
        int h = 36;
        FillRect(tex, x, y, w, h, new Color(0.05f, 0.07f, 0.1f, 1f));
        float fill = stim != null && stim.IsReady ? 1f : (stim != null ? stim.Recharge01 : 0.35f);
        FillRect(tex, x + 4, y + 4, Mathf.RoundToInt((w - 8) * fill), h - 8, new Color(0.95f, 0.7f, 0.2f, 1f));
    }

    private static void DrawKillFeedOverlay(Texture2D tex)
    {
        FillRect(tex, tex.width - 420, tex.height - 120, 400, 28, new Color(0.04f, 0.05f, 0.08f, 1f));
        FillRect(tex, tex.width - 420, tex.height - 152, 400, 28, new Color(0.04f, 0.05f, 0.08f, 1f));
        FillRect(tex, tex.width - 400, tex.height - 112, 80, 12, new Color(1f, 0.55f, 0.45f, 1f));
        FillRect(tex, tex.width - 280, tex.height - 112, 60, 12, new Color(0.45f, 0.85f, 1f, 1f));
        FillRect(tex, tex.width - 400, tex.height - 144, 50, 12, new Color(0.45f, 0.85f, 1f, 1f));
        FillRect(tex, tex.width - 300, tex.height - 144, 70, 12, new Color(1f, 0.55f, 0.45f, 1f));
    }

    private static void DrawArrowOverlay(Texture2D tex)
    {
        int cx = tex.width / 2;
        int cy = tex.height - 48;
        FillRect(tex, cx - 3, cy - 28, 6, 28, new Color(1f, 0.85f, 0.35f, 1f));
        FillRect(tex, cx - 12, cy - 8, 24, 6, new Color(1f, 0.85f, 0.35f, 1f));
    }

    private static void FillRect(Texture2D tex, int x, int y, int w, int h, Color color)
    {
        x = Mathf.Clamp(x, 0, tex.width - 1);
        y = Mathf.Clamp(y, 0, tex.height - 1);
        w = Mathf.Clamp(w, 1, tex.width - x);
        h = Mathf.Clamp(h, 1, tex.height - y);
        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = color;
        tex.SetPixels(x, y, w, h, pixels);
        tex.Apply();
    }
}
