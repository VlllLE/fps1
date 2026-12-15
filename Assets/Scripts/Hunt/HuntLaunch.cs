using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>How the next match is started from the desktop lobby. Cleared when a map loads outside <see cref="HuntLaunch.TryLaunch"/>.</summary>
public enum HuntMode
{
    None = 0,
    Solo = 1,
    Squad = 2
}

/// <summary>
/// Hunt match entry from the lobby. Owns async single-scene loads started via <see cref="TryLaunch"/>; ordinary map loads
/// (for example the in-game <see cref="MapSelector"/>) clear <see cref="Current"/> without this class modifying the selector.
/// </summary>
public static class HuntLaunch
{
    private static readonly string[] SupportedSceneNames =
    {
        "Shipment",
        "Dome",
        "Triad",
        "Bazaar",
        "Wasteland",
        "Moon",
        "CityBlock"
    };

    private static HuntMode current;
    private static bool loading;
    private static bool pendingHuntLaunch;
    private static bool hooked;

    public static HuntMode Current => current;
    public static bool IsLoading => loading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (hooked)
            return;
        hooked = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    public static bool Supports(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
            return false;
        if (string.Equals(sceneName, "TestRange", StringComparison.OrdinalIgnoreCase))
            return false;
        for (int i = 0; i < SupportedSceneNames.Length; i++)
        {
            if (string.Equals(SupportedSceneNames[i], sceneName, StringComparison.OrdinalIgnoreCase))
                return MapCatalog.IsInBuild(sceneName);
        }

        return false;
    }

    /// <summary>
    /// Loads <paramref name="sceneName"/> when the mode and map are valid. Returns false for <see cref="HuntMode.None"/>,
    /// unsupported maps, maps not in build settings, or while another launch is in progress.
    /// </summary>
    public static bool TryLaunch(HuntMode mode, string sceneName)
    {
        Install();
        if (mode == HuntMode.None || loading)
            return false;
        if (!Supports(sceneName) || !MapCatalog.IsInBuild(sceneName))
            return false;

        loading = true;
        pendingHuntLaunch = true;
        current = mode;
        LoadoutPauseMenu.NotifyMatchLaunchFromLobby();

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        if (operation == null)
        {
            loading = false;
            pendingHuntLaunch = false;
            current = HuntMode.None;
            return false;
        }

        return true;
    }

    /// <summary>Marks an ordinary map load from the lobby (non-hunt) so hunt state is cleared after the scene loads.</summary>
    public static void NotifyOrdinaryMapLoadStarted()
    {
        Install();
        pendingHuntLaunch = false;
        loading = true;
        LoadoutPauseMenu.NotifyMatchLaunchFromLobby();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        loading = false;
        if (string.Equals(scene.name, LoadoutPauseMenu.LobbySceneName, StringComparison.Ordinal))
        {
            current = HuntMode.None;
            pendingHuntLaunch = false;
            return;
        }

        if (!pendingHuntLaunch)
            current = HuntMode.None;
        pendingHuntLaunch = false;
    }
}