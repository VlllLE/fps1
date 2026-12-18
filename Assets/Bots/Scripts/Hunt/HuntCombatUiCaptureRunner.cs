using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Captures Class Edit attachments, Hunt stim bar, direction arrow, and killfeed.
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
        if (page != null && page.Service != null)
        {
            page.Service.SelectPrimary(page.Service.Catalog.FindWeapon("M4A1"));
            page.Service.SelectAttachments("M4A1", WeaponAttachment.Suppressor);
        }

        for (int i = 0; i < 20; i++)
            yield return null;
        yield return Capture("attachments.png");

        yield return CaptureIronSightAds();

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

        match.Player.TakeDamage(35f, match.Player.transform.position + Vector3.right);
        match.Stim.Model.Reset(Time.unscaledTime);
        match.Stim.TryUse();
        match.KillFeed.Record("Vesper", "You", Time.unscaledTime, false, true);
        match.KillFeed.Record("You", "Nyx", Time.unscaledTime, true, false);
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
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        float deadline = Time.realtimeSinceStartup + 40f;
        while (SceneManager.GetActiveScene().name != "TestRange" && Time.realtimeSinceStartup < deadline)
            yield return null;

        float playerDeadline = Time.realtimeSinceStartup + 20f;
        while (Object.FindAnyObjectByType<MovementController>() == null && Time.realtimeSinceStartup < playerDeadline)
            yield return null;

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

        WeaponAttachmentHost.Apply(weapon, WeaponAttachment.None);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        weapon.StartAiming();
        float aimDeadline = Time.time + 2.5f;
        while (weapon.ADSProgress < 0.98f && Time.time < aimDeadline)
            yield return null;

        yield return new WaitForSecondsRealtime(0.2f);
        yield return Capture("iron-sight.png");
        weapon.StopAiming();
    }

    private IEnumerator Capture(string fileName)
    {
        yield return new WaitForEndOfFrame();
        string path = Path.Combine(outDir, fileName);
        ScreenCapture.CaptureScreenshot(path);
        // CaptureScreenshot writes asynchronously — give the file time to land.
        yield return new WaitForSecondsRealtime(0.4f);
        Debug.Log("[AgentHuntCombatCapture] wrote " + path);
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
