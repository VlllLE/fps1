using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Lobby contract: queues a Hunt mode, loads the map, and tracks <see cref="Current"/> until a non-Hunt scene load clears it.
/// Desktop lobby uses <see cref="TryLaunch"/> / <see cref="NotifyOrdinaryMapLoadStarted"/>; Hunt runtime binds teardown via
/// <see cref="PrepareForLobbyExit"/> registered on <see cref="LoadoutPauseMenu.BeforeReturnToLobby"/>.
/// </summary>
public static class HuntLaunch
{
    public static string LobbySceneName => LoadoutPauseMenu.LobbyScene;

    private static HuntMode pendingMode = HuntMode.None;
    private static bool loading;
    private static Action shutdownActive;
    private static Func<bool> restartActive;

    // Public for Bots.asmdef consumers (HuntBootstrap / HuntMatch).
    public static HuntMode Current { get; set; }

    public static bool IsLoading => loading;

    public static void BindRuntime(Action shutdown, Func<bool> restart)
    {
        shutdownActive = shutdown;
        restartActive = restart;
    }

    public static bool IsLobbyScene(string sceneName)
    {
        return string.Equals(sceneName, LoadoutPauseMenu.LobbyScene, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Tears down Hunt state before <see cref="LoadoutPauseMenu.ReturnToLobby"/> loads the lobby.</summary>
    public static void PrepareForLobbyExit()
    {
        shutdownActive?.Invoke();
        pendingMode = HuntMode.None;
        Current = HuntMode.None;
        loading = true;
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

    /// <summary>Marks an ordinary map load from the lobby (non-hunt) so hunt state is cleared and spawn menus stay closed.</summary>
    public static void NotifyOrdinaryMapLoadStarted()
    {
        ClearForOrdinaryLoad();
        loading = true;
        LoadoutPauseMenu.NotifyMatchLaunchFromLobby();
    }

    public static HuntMode TakePendingMode()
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
        LoadoutPauseMenu.NotifyMatchLaunchFromLobby();
        SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        return true;
    }

    public static void ReturnToLobby()
    {
        LoadoutPauseMenu.ReturnToLobby();
    }

    public static void NotifySceneLoaded(Scene scene)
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
