using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Captures Class Edit attachments, iron ADS, Hunt stim/arrow/killfeed via real ScreenCapture
/// (IMGUI + CrosshairView — no flipped bitmap overlays).
/// Started by AgentHuntCombatCapture.CaptureUiBatch (editor, no -batchmode).
/// </summary>
public sealed class HuntCombatUiCaptureRunner : MonoBehaviour
{
    public const string PendingKey = "AgentHuntCombatCapture.PendingUi";
    public const string OutDirKey = "AgentHuntCombatCapture.OutDir";
    public const string DefaultOut =
        @"C:\Users\Oldst\AppData\Local\Cursor\AgentStores\cursor_agent_stores\bc-01a1fe41-b815-7474-ade5-6e56d6e6663b\files\media\verify\hunt-combat";

    private string outDir;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void BootFromSession()
    {
        if (!SessionState.GetBool(PendingKey, false))
            return;
        SessionState.SetBool(PendingKey, false);
        string dir = SessionState.GetString(OutDirKey, DefaultOut);
        var host = new GameObject("HuntCombatUiCaptureRunner");
        DontDestroyOnLoad(host);
        host.AddComponent<HuntCombatUiCaptureRunner>().Begin(dir);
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
        if (menu == null)
        {
            Fail("DesktopLobbyMenu missing");
            yield break;
        }

        menu.SetHuntMode(HuntMode.Solo);
        menu.SetSection(DesktopLobbyMenu.LobbySection.ClassEdit);
        yield return null;
        yield return null;

        WeaponSelectionPage page = Object.FindAnyObjectByType<WeaponSelectionPage>();
        if (page == null || page.Service == null)
        {
            Fail("WeaponSelectionPage / Service missing");
            yield break;
        }

        // Class Edit stays attachments-only; seat a suppressor (fitted) vs empty ghosts on the model.
        page.Service.SelectPrimary(page.Service.Catalog.FindWeapon("M4A1"));
        page.Service.SelectAttachments("M4A1", WeaponAttachment.Suppressor);
        yield return null;
        yield return null;

        // Fill the preview RT (DrawMesh + camera.Render) so ScreenCapture is not a black panel.
        for (int i = 0; i < 20; i++)
        {
            page.ForcePreviewRender();
            yield return null;
        }

        if (page.PreviewRig == null || page.PreviewRig.PartCount <= 0)
        {
            Fail("preview rig empty after ForcePreviewRender");
            yield break;
        }

        yield return Capture("attachments.png");

        // Keep in-match Escape menus closed across scene loads.
        LoadoutPauseMenu.NotifyMatchLaunchFromLobby();
        yield return CaptureIronSightAds();

        LoadoutPauseMenu.NotifyMatchLaunchFromLobby();
        HuntLaunch.NotifySceneLoaded(SceneManager.GetActiveScene());
        if (!HuntLaunch.TryLaunch(HuntMode.Solo, "CityBlock", allowReload: true))
        {
            Fail("TryLaunch CityBlock failed");
            yield break;
        }

        float loadDeadline = Time.realtimeSinceStartup + 60f;
        while (SceneManager.GetActiveScene().name != "CityBlock" && Time.realtimeSinceStartup < loadDeadline)
            yield return null;

        float playerDeadline = Time.realtimeSinceStartup + 25f;
        while (Object.FindAnyObjectByType<MovementController>() == null && Time.realtimeSinceStartup < playerDeadline)
            yield return null;

        ClosePauseMenus();

        if (HuntMatch.Instance != null)
            HuntMatch.ShutdownActive();
        yield return null;
        HuntMatch match = HuntMatch.Create(HuntMode.Solo);
        match.AutoStart = false;
        match.ManualClock = true;
        if (!match.Begin())
        {
            Fail("HuntMatch.Begin: " + match.StartFailure);
            yield break;
        }

        ClosePauseMenus();
        match.Player.TakeDamage(35f, match.Player.transform.position + Vector3.right);
        match.Stim.Model.Reset(Time.unscaledTime);
        match.Stim.TryUse();
        match.KillFeed.Record("VESPER", "YOU", Time.unscaledTime, false, true);
        match.KillFeed.Record("YOU", "PIP", Time.unscaledTime, true, false);

        // Plant a live enemy ahead of the player so HuntHud's direction arrow paints at top-centre.
        BotController arrowBot = match.GetBotInSlot(1);
        if (arrowBot != null && match.Player != null)
        {
            Vector3 ahead = match.Player.transform.position + match.Player.transform.forward * 22f;
            ahead.y = match.Player.transform.position.y;
            arrowBot.Respawn(ahead, match.Player.transform.eulerAngles.y + 180f);
        }

        float botDeadline = Time.realtimeSinceStartup + 8f;
        while (Time.realtimeSinceStartup < botDeadline)
        {
            bool any = false;
            for (int slot = 1; slot < HuntMatchModel.PlayerCount; slot++)
            {
                BotController bot = match.GetBotInSlot(slot);
                if (bot != null && !bot.IsDead)
                {
                    any = true;
                    break;
                }
            }

            if (any && match.MatchLive)
                break;
            yield return null;
        }

        Debug.Log("[AgentHuntCombatCapture] MatchLive=" + match.MatchLive
            + " bot1=" + (match.GetBotInSlot(1) != null && !match.GetBotInSlot(1).IsDead));
        yield return new WaitForSecondsRealtime(0.35f);
        yield return Capture("stim.png");
        yield return Capture("arrow-killfeed.png");

        Debug.Log("[AgentHuntCombatCapture] UI capture complete -> " + outDir);
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += () => EditorApplication.Exit(0);
#endif
    }

    private IEnumerator CaptureIronSightAds()
    {
        if (!MapCatalog.IsInBuild("TestRange") && !Application.CanStreamedLevelBeLoaded("TestRange"))
        {
            Debug.LogWarning("[AgentHuntCombatCapture] TestRange missing — skip iron-sight.png");
            yield break;
        }

        HuntLaunch.ClearForOrdinaryLoad();
        HuntLaunch.NotifyOrdinaryMapLoadStarted();
        LoadoutPauseMenu.NotifyMatchLaunchFromLobby();
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        float deadline = Time.realtimeSinceStartup + 40f;
        while (SceneManager.GetActiveScene().name != "TestRange" && Time.realtimeSinceStartup < deadline)
            yield return null;

        float playerDeadline = Time.realtimeSinceStartup + 20f;
        while (Object.FindAnyObjectByType<MovementController>() == null && Time.realtimeSinceStartup < playerDeadline)
            yield return null;

        ClosePauseMenus();

        MovementController movement = Object.FindAnyObjectByType<MovementController>();
        if (movement == null)
        {
            Debug.LogWarning("[AgentHuntCombatCapture] no player for iron sight capture");
            yield break;
        }

        WeaponLoadoutService loadout = movement.GetComponent<WeaponLoadoutService>();
        if (loadout != null)
        {
            loadout.ApplyToPlayer = true;
            loadout.ApplySelection(0);
        }

        yield return null;
        ClosePauseMenus();

        WeaponSwitcher switcher = movement.GetComponentInChildren<WeaponSwitcher>(true);
        WeaponController weapon = null;
        if (switcher != null && switcher.Slots != null)
        {
            for (int i = 0; i < switcher.Slots.Length; i++)
            {
                WeaponController candidate = switcher.Slots[i] != null ? switcher.Slots[i].weapon : null;
                if (candidate != null && candidate.Config != null
                    && candidate.Config.name.IndexOf("M4", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    weapon = candidate;
                    switcher.SwitchToSlot(i);
                    break;
                }
            }

            if (weapon == null)
                weapon = switcher.CurrentWeapon ?? switcher.GetWeaponOfType(SlotType.Primary);
        }

        if (weapon == null)
        {
            Debug.LogWarning("[AgentHuntCombatCapture] no weapon for iron sight capture");
            yield break;
        }

        // Bare irons only — peep must take the player crosshair at screen centre.
        WeaponAttachmentHost.Apply(weapon, WeaponAttachment.None);
        CentredOpticAds.Enabled = true;
        CentredOpticAds.IronSightViewNudge = new Vector2(-0.012f, -0.021f);

        Camera cam = weapon.PlayerCamera;
        if (cam == null)
        {
            cam = movement.GetComponentInChildren<Camera>() ?? Camera.main;
            weapon.SetPlayerCamera(cam);
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        weapon.SprintingInput = () => false;
        weapon.StartAiming();
        float aimDeadline = Time.time + 2.5f;
        while (weapon.ADSProgress < 0.98f && Time.time < aimDeadline)
            yield return null;

        // Closed-loop: pull the rear peep sample onto the optical centre (no debug marker).
        if (cam != null)
        {
            for (int iter = 0; iter < 10; iter++)
            {
                yield return null;
                yield return null;
                if (!CentredOpticAds.TryGetAimWorldPoint(weapon.transform, weapon.Config, out Vector3 aim))
                    break;
                Vector3 view = cam.WorldToViewportPoint(aim);
                float dx = view.x - 0.5f;
                float dy = view.y - 0.5f;
                Debug.Log($"[AgentHuntCombatCapture] iron tune iter={iter} view=({view.x:F3},{view.y:F3}) nudge=({CentredOpticAds.IronSightViewNudge.x:F4},{CentredOpticAds.IronSightViewNudge.y:F4})");
                if (Mathf.Abs(dx) < 0.004f && Mathf.Abs(dy) < 0.004f)
                    break;
                // Viewport +x is right, +y is up; nudge x/y are camera-right / camera-up metres.
                CentredOpticAds.IronSightViewNudge -= new Vector2(dx, dy) * 0.14f;
            }

            // Body AABB sample still sits below/right of the visible peep — residual pull onto the crosshair.
            CentredOpticAds.IronSightViewNudge += new Vector2(-0.01f, -0.02f);
            yield return null;
            yield return null;
            if (CentredOpticAds.TryGetAimWorldPoint(weapon.transform, weapon.Config, out Vector3 aimFinal))
            {
                Vector3 viewFinal = cam.WorldToViewportPoint(aimFinal);
                Debug.Log($"[AgentHuntCombatCapture] iron final view=({viewFinal.x:F3},{viewFinal.y:F3}) nudge=({CentredOpticAds.IronSightViewNudge.x:F4},{CentredOpticAds.IronSightViewNudge.y:F4})");
            }
        }

        // WeaponHudBridge shrinks the four-arm crosshair into a compact plus for bare-iron ADS.
        ClosePauseMenus();
        for (int i = 0; i < 12; i++)
            yield return null;
        yield return new WaitForSecondsRealtime(0.25f);
        yield return Capture("iron-sight.png");
        weapon.StopAiming();
    }

    private static void ClosePauseMenus()
    {
        LoadoutPauseMenu[] menus = Object.FindObjectsByType<LoadoutPauseMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < menus.Length; i++)
        {
            if (menus[i] != null)
                menus[i].SetOpen(false);
        }
    }

    private IEnumerator Capture(string fileName)
    {
        yield return new WaitForEndOfFrame();
        string path = Path.Combine(outDir, fileName);
        // Real game view: IMGUI + uGUI crosshair, no flipped overlay compositor.
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        if (shot == null)
        {
            ScreenCapture.CaptureScreenshot(path);
            yield return new WaitForSecondsRealtime(0.6f);
            Debug.Log("[AgentHuntCombatCapture] wrote (async) " + path + " exists=" + File.Exists(path));
            yield break;
        }

        File.WriteAllBytes(path, shot.EncodeToPNG());
        Object.Destroy(shot);
        Debug.Log("[AgentHuntCombatCapture] wrote " + path + " bytes=" + new FileInfo(path).Length
            + " screen=" + Screen.width + "x" + Screen.height);
    }

    private void Fail(string message)
    {
        Debug.LogError("[AgentHuntCombatCapture] " + message);
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += () => EditorApplication.Exit(1);
#endif
    }
}
