using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lobby contract: queues a Hunt mode, loads the map, and tracks <see cref="Current"/> until a non-Hunt scene load clears it.
/// </summary>
public static class HuntLaunch
{
    public const string LobbySceneName = "Lobby";

    private static HuntMode pendingMode = HuntMode.None;
    private static bool loading;
    private static Action shutdownActive;
    private static Func<bool> restartActive;

    public static HuntMode Current { get; private set; }

    public static bool IsLoading => loading;

    internal static void BindRuntime(Action shutdown, Func<bool> restart)
    {
        shutdownActive = shutdown;
        restartActive = restart;
    }

    public static bool IsLobbyScene(string sceneName)
    {
        return string.Equals(sceneName, LobbySceneName, StringComparison.OrdinalIgnoreCase);
    }

    public static bool Supports(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || IsLobbyScene(sceneName))
            return false;
        if (string.Equals(sceneName, "TestRange", StringComparison.OrdinalIgnoreCase))
            return false;

        int index = MapCatalog.IndexOfScene(sceneName);
        if (index < 0)
            return false;
        return MapCatalog.Maps[index].Kind != MapKind.Training;
    }

    /// <summary>Clears Hunt intent for map hotkeys, cycling, and other ordinary scene loads.</summary>
    public static void ClearForOrdinaryLoad()
    {
        pendingMode = HuntMode.None;
        Current = HuntMode.None;
        shutdownActive?.Invoke();
    }

    internal static HuntMode TakePendingMode()
    {
        HuntMode mode = pendingMode;
        pendingMode = HuntMode.None;
        return mode;
    }

    public static bool TryLaunch(HuntMode mode, string sceneName, bool allowReload = false)
    {
        if (mode != HuntMode.Solo && mode != HuntMode.Squad)
            return false;
        if (!Supports(sceneName) || !MapCatalog.IsInBuild(sceneName) || loading)
            return false;

        var selector = MapSelector.Instance;
        if (selector != null && selector.IsLoading)
            return false;

        string active = SceneManager.GetActiveScene().name;
        if (!allowReload
            && string.Equals(active, sceneName, StringComparison.OrdinalIgnoreCase)
            && Current == mode
            && restartActive != null
            && restartActive())
            return true;

        pendingMode = mode;
        Current = mode;
        loading = true;
        Time.timeScale = 1f;
        SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        return true;
    }

    public static void ReturnToLobby()
    {
        if (!MapCatalog.IsInBuild(LobbySceneName))
        {
            Debug.LogWarning("[HuntLaunch] Lobby is not in Build Settings.");
            return;
        }

        shutdownActive?.Invoke();
        pendingMode = HuntMode.None;
        Current = HuntMode.None;
        loading = true;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        LoadoutPauseMenu.KeepCursorFree = false;
        SceneManager.LoadSceneAsync(LobbySceneName, LoadSceneMode.Single);
    }

    internal static void NotifySceneLoaded(Scene scene)
    {
        loading = false;
        if (IsLobbyScene(scene.name) || !Supports(scene.name))
        {
            shutdownActive?.Invoke();
            Current = HuntMode.None;
            pendingMode = HuntMode.None;
        }
    }
}