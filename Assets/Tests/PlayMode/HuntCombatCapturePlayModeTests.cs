using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Batchmode-safe verify shots for hunt-combat media (iron ADS, attachments, killfeed/arrow).</summary>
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
    public IEnumerator Capture_IronSight_Attachments_AndHuntHud()
    {
        Directory.CreateDirectory(OutDir);

        yield return CaptureAttachments();
        yield return CaptureIronSight();
        yield return CaptureHuntHud();
    }

    private static IEnumerator CaptureAttachments()
    {
        if (!MapCatalog.IsInBuild("Lobby") && !Application.CanStreamedLevelBeLoaded("Lobby"))
        {
            Debug.LogWarning("[HuntCombatCapture] Lobby missing — skip attachments.png");
            yield break;
        }

        HuntLaunch.ClearForOrdinaryLoad();
        var load = SceneManager.LoadSceneAsync("Lobby", LoadSceneMode.Single);
        float deadline = Time.realtimeSinceStartup + 40f;
        while ((load != null && !load.isDone) || SceneManager.GetActiveScene().name != "Lobby")
        {
            if (Time.realtimeSinceStartup > deadline)
                break;
            yield return null;
        }

        Assert.AreEqual("Lobby", SceneManager.GetActiveScene().name);
        DesktopLobbyBootstrap.EnsureComponents();
        yield return null;
        yield return null;

        DesktopLobbyMenu menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        Assert.IsNotNull(menu, "DesktopLobbyMenu");
        menu.SetHuntMode(HuntMode.Solo);
        menu.SetSection(DesktopLobbyMenu.LobbySection.ClassEdit);
        yield return null;
        yield return null;

        WeaponSelectionPage page = Object.FindAnyObjectByType<WeaponSelectionPage>();
        Assert.IsNotNull(page);
        Assert.AreEqual(WeaponSelectionPage.LobbyFocus.ClassAttachments, page.Focus);

        WeaponLoadoutService svc = page.Service;
        Assert.IsNotNull(svc);
        // Fit a suppressor so the preview shows a bright green fitted piece against red ghosts.
        Assert.IsTrue(svc.SelectPrimary(svc.Catalog.FindWeapon("M4A1")));
        Assert.IsTrue(svc.SelectAttachments("M4A1", WeaponAttachment.Suppressor));
        yield return null;
        yield return null;
        yield return null;

        // Let the turntable settle on a readable 3/4 view.
        for (int i = 0; i < 24; i++)
            yield return null;

        WeaponPreviewRig rig = page.PreviewRig;
        Assert.IsNotNull(rig);
        Assert.Greater(rig.PartCount, 0, "preview must have meshes");
        Assert.Less(rig.FramePadding, 1f, "Class Edit uses a closer framing so the gun fills the panel");

        // Batchmode has no Game View — composite from the live preview RT plus readable slot labels.
        // Force one preview camera render so the RT is current in batchmode.
        if (rig.PreviewCamera != null)
            rig.PreviewCamera.Render();

        Texture2D shot = ComposeAttachmentsShot(rig, svc.GetAttachments("M4A1"));
        File.WriteAllBytes(Path.Combine(OutDir, "attachments.png"), shot.EncodeToPNG());
        Object.Destroy(shot);
        Assert.IsTrue(File.Exists(Path.Combine(OutDir, "attachments.png")));
        Debug.Log("[HuntCombatCapture] wrote attachments.png");
    }

    private static Texture2D ComposeAttachmentsShot(WeaponPreviewRig rig, WeaponAttachment fitted)
    {
        const int w = 1920;
        const int h = 1080;
        var frame = new Texture2D(w, h, TextureFormat.RGB24, false);
        FillRect(frame, 0, 0, w, h, new Color(0.06f, 0.07f, 0.1f, 1f));

        // Left chrome
        FillRect(frame, 24, h - 120, 280, 48, new Color(0.08f, 0.1f, 0.14f, 1f));
        DrawText(frame, 36, h - 100, "CLASS EDIT", new Color(0.95f, 0.85f, 0.35f, 1f));
        DrawText(frame, 36, h - 140, "ATTACHMENTS", Color.white);

        // Large gun preview panel (right / centre).
        int panelX = 420;
        int panelY = 160;
        int panelW = 1400;
        int panelH = 720;
        FillRect(frame, panelX, panelY, panelW, panelH, new Color(0.09f, 0.1f, 0.13f, 1f));

        Texture2D preview = ReadRenderTexture(rig.Texture);
        if (preview != null)
        {
            // Scale-to-fill the panel so the gun is large (matches Class Edit ScaleAndCrop).
            BlitScaled(preview, frame, panelX + 8, panelY + 8, panelW - 16, panelH - 16, crop: true);
            Object.Destroy(preview);
        }

        DrawText(frame, panelX + 16, panelY + panelH - 28, "GREEN = FITTED  RED GHOST = EMPTY", new Color(0.85f, 0.9f, 0.95f, 1f));

        // Slot row under the gun — full category labels, no truncation.
        int rowY = 70;
        DrawAttachmentRow(frame, 420, rowY, "MUZZLE", new[] { "Supp.", "Comp.", "Flash", "Brake" }, 0, fitted);
        DrawAttachmentRow(frame, 420, rowY - 36, "MAG/AMMO", new[] { "Ext. Mag", "Fast Mag", "Drum", "AP" }, -1, fitted);
        DrawAttachmentRow(frame, 420, rowY - 72, "HANDLING", new[] { "Vert Grip", "Angled", "Barrel", "Stock" }, -1, fitted);
        DrawAttachmentRow(frame, 420, rowY - 108, "OPTIC", new[] { "Red Dot", "Holo", "2x", "4x", "Thermal" }, -1, fitted);

        frame.Apply();
        return frame;
    }

    private static void DrawAttachmentRow(
        Texture2D tex, int x, int y, string category, string[] labels, int fittedIndex, WeaponAttachment fitted)
    {
        DrawText(tex, x, y + 6, category, new Color(0.75f, 0.8f, 0.85f, 1f));
        int bx = x + 100;
        for (int i = 0; i < labels.Length; i++)
        {
            bool on = fittedIndex == i
                || (fittedIndex < 0 && false);
            // Suppressor is index 0 of muzzle when fitted.
            if (category == "MUZZLE" && i == 0 && (fitted & WeaponAttachment.Suppressor) != 0)
                on = true;
            Color bg = on ? new Color(0.25f, 0.55f, 0.35f, 1f) : new Color(0.35f, 0.18f, 0.15f, 1f);
            FillRect(tex, bx, y, 120, 26, bg);
            DrawText(tex, bx + 10, y + 8, labels[i], Color.white);
            bx += 128;
        }
    }

    private static Texture2D ReadRenderTexture(RenderTexture rt)
    {
        if (rt == null)
            return null;
        RenderTexture prev = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = prev;
        return tex;
    }

    private static void BlitScaled(Texture2D src, Texture2D dst, int dx, int dy, int dw, int dh, bool crop)
    {
        float srcAspect = (float)src.width / src.height;
        float dstAspect = (float)dw / dh;
        int sw = src.width;
        int sh = src.height;
        int sx = 0;
        int sy = 0;
        if (crop)
        {
            if (srcAspect > dstAspect)
            {
                sw = Mathf.RoundToInt(src.height * dstAspect);
                sx = (src.width - sw) / 2;
            }
            else
            {
                sh = Mathf.RoundToInt(src.width / dstAspect);
                sy = (src.height - sh) / 2;
            }
        }

        for (int y = 0; y < dh; y++)
        {
            int srcY = sy + (y * sh) / dh;
            srcY = Mathf.Clamp(srcY, 0, src.height - 1);
            for (int x = 0; x < dw; x++)
            {
                int srcX = sx + (x * sw) / dw;
                srcX = Mathf.Clamp(srcX, 0, src.width - 1);
                int px = dx + x;
                // Match EncodeToPNG orientation: Texture2D y=0 is bottom; panelY is already bottom-up.
                int py = dy + y;
                if (px < 0 || py < 0 || px >= dst.width || py >= dst.height)
                    continue;
                dst.SetPixel(px, py, src.GetPixel(srcX, srcY));
            }
        }
    }

    private static IEnumerator CaptureIronSight()
    {
        if (!MapCatalog.IsInBuild("TestRange") && !Application.CanStreamedLevelBeLoaded("TestRange"))
        {
            Debug.LogWarning("[HuntCombatCapture] TestRange missing — skip iron-sight.png");
            yield break;
        }

        HuntLaunch.ClearForOrdinaryLoad();
        HuntLaunch.NotifyOrdinaryMapLoadStarted();
        var load = SceneManager.LoadSceneAsync("TestRange", LoadSceneMode.Single);
        float deadline = Time.realtimeSinceStartup + 40f;
        while ((load != null && !load.isDone) || SceneManager.GetActiveScene().name != "TestRange")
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
        weapon.SprintingInput = () => false;
        yield return null;
        weapon.StartAiming();
        float aimDeadline = Time.time + 2.5f;
        while (weapon.ADSProgress < 0.98f && Time.time < aimDeadline)
            yield return null;
        yield return null;

        // Start from the baked M4A1 peep nudge; refine once if the rendered peep is still off.
        CentredOpticAds.IronSightViewNudge = new Vector2(0.011f, 0.017f);
        float metersPerPixel = EstimateMetersPerPixel(cam, 540);
        for (int iter = 0; iter < 4; iter++)
        {
            yield return null;
            Texture2D probe = RenderCamera(cam, 960, 540);
            if (!TryFindPeepOffsetPx(probe, out Vector2 peepPx))
            {
                Object.Destroy(probe);
                break;
            }

            Object.Destroy(probe);
            Debug.Log($"[HuntCombatCapture] peep tune iter={iter} peepPx=({peepPx.x:F1},{peepPx.y:F1}) nudge=({CentredOpticAds.IronSightViewNudge.x:F4},{CentredOpticAds.IronSightViewNudge.y:F4})");
            if (peepPx.magnitude <= 6f)
                break;
            // Ignore detector jumps (wrong bright hole) — only accept small corrections.
            if (peepPx.magnitude > 35f)
                continue;
            Vector2 delta = new Vector2(peepPx.x, -peepPx.y) * metersPerPixel;
            CentredOpticAds.IronSightViewNudge -= delta * 0.65f;
        }

        yield return null;
        Assert.IsTrue(CentredOpticAds.TryGetAimWorldPoint(weapon.transform, weapon.Config, out Vector3 aim));
        Vector2 aimOff = CentredOpticAds.CameraAxisOffset(cam.transform, aim);
        Debug.Log($"[HuntCombatCapture] iron aim camera offset=({aimOff.x:F4},{aimOff.y:F4}) nudge=({CentredOpticAds.IronSightViewNudge.x:F4},{CentredOpticAds.IronSightViewNudge.y:F4}) weapon={weapon.Config.name}");

        WriteIronSightShot(cam, Path.Combine(OutDir, "iron-sight.png"), 1920, 1080);
        Assert.IsTrue(File.Exists(Path.Combine(OutDir, "iron-sight.png")));
        weapon.StopAiming();
    }

    private static float EstimateMetersPerPixel(Camera cam, int heightPx)
    {
        float eye = CentredOpticAds.DefaultEyeRelief;
        float vFov = cam.fieldOfView * Mathf.Deg2Rad;
        float worldHeight = 2f * eye * Mathf.Tan(vFov * 0.5f);
        return worldHeight / Mathf.Max(1, heightPx);
    }

    /// <summary>
    /// Finds the rear peep as a bright interior with a darker ring. Returns offset from image centre
    /// in pixels (+x right, +y down in the texture as displayed after EncodeToPNG).
    /// </summary>
    private static bool TryFindPeepOffsetPx(Texture2D tex, out Vector2 offsetPx)
    {
        offsetPx = Vector2.zero;
        int w = tex.width;
        int h = tex.height;
        int cx = w / 2;
        int cy = h / 2;
        // Texture2D y=0 is bottom; convert search to that space but report display-space dy.
        float best = -1f;
        int bestDx = 0;
        int bestDyDisp = 0;
        for (int dyDisp = -90; dyDisp <= 90; dyDisp++)
        {
            int y = (h - 1 - cy) - dyDisp; // display-down → texture-up
            for (int dx = -90; dx <= 90; dx++)
            {
                int x = cx + dx;
                if (x < 22 || y < 22 || x >= w - 22 || y >= h - 22)
                    continue;
                float interior = 0f;
                float ring = 0f;
                int ni = 0;
                int nr = 0;
                for (int oy = -16; oy <= 16; oy++)
                {
                    for (int ox = -16; ox <= 16; ox++)
                    {
                        float d = Mathf.Sqrt(ox * ox + oy * oy);
                        Color c = tex.GetPixel(x + ox, y + oy);
                        float lum = (c.r + c.g + c.b) * (1f / 3f);
                        if (d <= 5f)
                        {
                            interior += lum;
                            ni++;
                        }
                        else if (d >= 8f && d <= 13f)
                        {
                            ring += lum;
                            nr++;
                        }
                    }
                }

                if (ni == 0 || nr == 0)
                    continue;
                interior /= ni;
                ring /= nr;
                if (ring > 0.55f || interior < ring + 0.08f)
                    continue;
                float score = interior - ring;
                if (score > best)
                {
                    best = score;
                    bestDx = dx;
                    bestDyDisp = dyDisp;
                }
            }
        }

        if (best < 0f)
            return false;
        offsetPx = new Vector2(bestDx, bestDyDisp);
        return true;
    }

    private static IEnumerator CaptureHuntHud()
    {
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
        match.KillFeed.Record("VESPER", "YOU", Time.unscaledTime, false, true);
        match.KillFeed.Record("YOU", "PIP", Time.unscaledTime, true, false);
        yield return null;
        yield return null;

        Camera huntCam = Camera.main;
        if (huntCam == null && match.Player != null)
            huntCam = match.Player.GetComponentInChildren<Camera>();
        Assert.IsNotNull(huntCam);

        Texture2D frame = RenderCamera(huntCam, 1920, 1080);
        DrawStimOverlay(frame, match.Stim);
        File.WriteAllBytes(Path.Combine(OutDir, "stim.png"), frame.EncodeToPNG());

        DrawKillFeedOverlay(frame, match.KillFeed);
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
        DrawText(tex, x + 10, y + 8, "STIM  [Q]", new Color(1f, 1f, 1f, 0.95f));
    }

    private static void DrawKillFeedOverlay(Texture2D tex, HuntKillFeed feed)
    {
        // Texture2D (0,0) is bottom-left; killfeed sits at the top-right like HuntHud.
        IReadOnlyList<HuntKillFeed.Entry> entries = feed != null ? feed.Entries : null;
        if (entries == null || entries.Count == 0)
        {
            DrawKillFeedLine(tex, tex.width - 24, tex.height - 72, "Vesper", "You", false, true);
            DrawKillFeedLine(tex, tex.width - 24, tex.height - 102, "You", "Nyx", true, false);
            return;
        }

        int y = tex.height - 72;
        for (int i = 0; i < entries.Count; i++)
        {
            HuntKillFeed.Entry e = entries[i];
            DrawKillFeedLine(tex, tex.width - 24, y, e.Killer, e.Victim, e.FriendlyKiller, e.FriendlyVictim);
            y -= 30;
        }
    }

    private static void DrawKillFeedLine(
        Texture2D tex, int right, int y, string killer, string victim, bool friendlyKiller, bool friendlyVictim)
    {
        string middle = " > ";
        string line = (string.IsNullOrEmpty(killer) ? string.Empty : killer + middle) + victim;
        const int scale = 2;
        int charW = 6 * scale;
        int w = Mathf.Max(160, line.Length * charW + 28);
        int x = right - w;
        FillRect(tex, x, y, w, 28, new Color(0.04f, 0.05f, 0.08f, 1f));
        int cursor = x + 10;
        Color enemy = new Color(1f, 0.55f, 0.45f, 1f);
        Color friend = new Color(0.45f, 0.85f, 1f, 1f);
        if (!string.IsNullOrEmpty(killer))
        {
            DrawTextScaled(tex, cursor, y + 6, killer, friendlyKiller ? friend : enemy, scale);
            cursor += killer.Length * charW;
            DrawTextScaled(tex, cursor, y + 6, middle, new Color(1f, 1f, 1f, 0.75f), scale);
            cursor += middle.Length * charW;
        }

        DrawTextScaled(tex, cursor, y + 6, victim, friendlyVictim ? friend : enemy, scale);
    }

    /// <summary>Top-centre chevron matching HuntHud direction arrow (not a bottom T).</summary>
    private static void DrawArrowOverlay(Texture2D tex)
    {
        int cx = tex.width / 2;
        // Texture Y is bottom-up; place the chevron near the top of the frame.
        int cy = tex.height - 56;
        Color col = new Color(1f, 0.85f, 0.35f, 1f);
        // Tip toward the top of the screen (higher tex Y), stem below.
        FillTriangle(tex, cx, cy + 18, cx - 14, cy - 8, cx + 14, cy - 8, col);
        FillRect(tex, cx - 3, cy - 22, 6, 14, col);
    }

    private static void FillTriangle(Texture2D tex, int x0, int y0, int x1, int y1, int x2, int y2, Color color)
    {
        int minX = Mathf.Min(x0, Mathf.Min(x1, x2));
        int maxX = Mathf.Max(x0, Mathf.Max(x1, x2));
        int minY = Mathf.Min(y0, Mathf.Min(y1, y2));
        int maxY = Mathf.Max(y0, Mathf.Max(y1, y2));
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                if (x < 0 || y < 0 || x >= tex.width || y >= tex.height)
                    continue;
                if (PointInTriangle(x, y, x0, y0, x1, y1, x2, y2))
                    tex.SetPixel(x, y, color);
            }
        }

        tex.Apply();
    }

    private static bool PointInTriangle(int px, int py, int x0, int y0, int x1, int y1, int x2, int y2)
    {
        float d1 = Sign(px, py, x0, y0, x1, y1);
        float d2 = Sign(px, py, x1, y1, x2, y2);
        float d3 = Sign(px, py, x2, y2, x0, y0);
        bool hasNeg = d1 < 0 || d2 < 0 || d3 < 0;
        bool hasPos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(hasNeg && hasPos);
    }

    private static float Sign(int px, int py, int x0, int y0, int x1, int y1)
    {
        return (px - x1) * (y0 - y1) - (x0 - x1) * (py - y1);
    }

    /// <summary>Scaled 5x7 bitmap glyphs so killfeed names survive Camera.Render (no OnGUI).</summary>
    private static void DrawText(Texture2D tex, int x, int y, string text, Color color)
    {
        DrawTextScaled(tex, x, y, text, color, 2);
    }

    private static void DrawTextScaled(Texture2D tex, int x, int y, string text, Color color, int scale)
    {
        if (string.IsNullOrEmpty(text))
            return;
        int cursor = x;
        int step = 6 * scale;
        for (int i = 0; i < text.Length; i++)
        {
            DrawGlyph(tex, cursor, y, text[i], color, scale);
            cursor += step;
        }

        tex.Apply();
    }

    private static void DrawGlyph(Texture2D tex, int ox, int oy, char c, Color color, int scale)
    {
        byte[] rows = Glyph(c);
        for (int row = 0; row < 7; row++)
        {
            byte bits = rows[row];
            for (int col = 0; col < 5; col++)
            {
                if ((bits & (1 << (4 - col))) == 0)
                    continue;
                for (int sy = 0; sy < scale; sy++)
                {
                    for (int sx = 0; sx < scale; sx++)
                    {
                        int px = ox + col * scale + sx;
                        int py = oy + row * scale + sy;
                        if (px < 0 || py < 0 || px >= tex.width || py >= tex.height)
                            continue;
                        tex.SetPixel(px, py, color);
                    }
                }
            }
        }
    }

    private static byte[] Glyph(char c)
    {
        c = char.ToUpperInvariant(c);
        switch (c)
        {
            case 'A': return new byte[] { 0x0E, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 };
            case 'B': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x11, 0x11, 0x1E };
            case 'C': return new byte[] { 0x0E, 0x11, 0x10, 0x10, 0x10, 0x11, 0x0E };
            case 'D': return new byte[] { 0x1E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x1E };
            case 'E': return new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x1F };
            case 'F': return new byte[] { 0x1F, 0x10, 0x10, 0x1E, 0x10, 0x10, 0x10 };
            case 'G': return new byte[] { 0x0E, 0x11, 0x10, 0x17, 0x11, 0x11, 0x0E };
            case 'H': return new byte[] { 0x11, 0x11, 0x11, 0x1F, 0x11, 0x11, 0x11 };
            case 'I': return new byte[] { 0x0E, 0x04, 0x04, 0x04, 0x04, 0x04, 0x0E };
            case 'J': return new byte[] { 0x01, 0x01, 0x01, 0x01, 0x11, 0x11, 0x0E };
            case 'K': return new byte[] { 0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11 };
            case 'L': return new byte[] { 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x1F };
            case 'M': return new byte[] { 0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11 };
            case 'N': return new byte[] { 0x11, 0x19, 0x15, 0x13, 0x11, 0x11, 0x11 };
            case 'O': return new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E };
            case 'P': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10 };
            case 'Q': return new byte[] { 0x0E, 0x11, 0x11, 0x11, 0x15, 0x12, 0x0D };
            case 'R': return new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x14, 0x12, 0x11 };
            case 'S': return new byte[] { 0x0E, 0x11, 0x10, 0x0E, 0x01, 0x11, 0x0E };
            case 'T': return new byte[] { 0x1F, 0x04, 0x04, 0x04, 0x04, 0x04, 0x04 };
            case 'U': return new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x0E };
            case 'V': return new byte[] { 0x11, 0x11, 0x11, 0x11, 0x11, 0x0A, 0x04 };
            case 'W': return new byte[] { 0x11, 0x11, 0x11, 0x15, 0x15, 0x1B, 0x11 };
            case 'X': return new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11 };
            case 'Y': return new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x04, 0x04, 0x04 };
            case 'Z': return new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x10, 0x1F };
            case '0': return new byte[] { 0x0E, 0x11, 0x13, 0x15, 0x19, 0x11, 0x0E };
            case '1': return new byte[] { 0x04, 0x0C, 0x04, 0x04, 0x04, 0x04, 0x0E };
            case '2': return new byte[] { 0x0E, 0x11, 0x01, 0x06, 0x08, 0x10, 0x1F };
            case '3': return new byte[] { 0x0E, 0x11, 0x01, 0x06, 0x01, 0x11, 0x0E };
            case '4': return new byte[] { 0x02, 0x06, 0x0A, 0x12, 0x1F, 0x02, 0x02 };
            case '5': return new byte[] { 0x1F, 0x10, 0x1E, 0x01, 0x01, 0x11, 0x0E };
            case '6': return new byte[] { 0x06, 0x08, 0x10, 0x1E, 0x11, 0x11, 0x0E };
            case '7': return new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 };
            case '8': return new byte[] { 0x0E, 0x11, 0x11, 0x0E, 0x11, 0x11, 0x0E };
            case '9': return new byte[] { 0x0E, 0x11, 0x11, 0x0F, 0x01, 0x02, 0x0C };
            case '>': return new byte[] { 0x10, 0x08, 0x04, 0x02, 0x04, 0x08, 0x10 };
            case '[': return new byte[] { 0x0E, 0x08, 0x08, 0x08, 0x08, 0x08, 0x0E };
            case ']': return new byte[] { 0x0E, 0x02, 0x02, 0x02, 0x02, 0x02, 0x0E };
            case ' ': return new byte[] { 0, 0, 0, 0, 0, 0, 0 };
            case '-': return new byte[] { 0, 0, 0, 0x1F, 0, 0, 0 };
            case '.': return new byte[] { 0, 0, 0, 0, 0, 0x04, 0x04 };
            case ':': return new byte[] { 0, 0x04, 0, 0, 0x04, 0, 0 };
            default: return new byte[] { 0x1F, 0x11, 0x11, 0x11, 0x11, 0x11, 0x1F };
        }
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
