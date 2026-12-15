using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Starts <see cref="HuntMatch"/> when <see cref="HuntLaunch"/> queued a Hunt on this map.</summary>
public static class HuntBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        HuntLaunch.NotifySceneLoaded(SceneManager.GetActiveScene());
        EnsureForScene();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HuntLaunch.NotifySceneLoaded(scene);
        EnsureForScene();
    }

    private static void EnsureForScene()
    {
        if (HuntMatch.Instance != null || BotManager.IsRunningUnderTestRunner())
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (HuntLaunch.IsLobbyScene(scene.name) || !HuntLaunch.Supports(scene.name))
            return;

        HuntMode mode = HuntLaunch.TakePendingMode();
        if (mode == HuntMode.None)
            mode = HuntLaunch.Current;
        if (mode == HuntMode.None)
            return;

        if (Object.FindFirstObjectByType<MovementController>() == null)
            return;

        HuntLaunch.Current = mode;
        var match = HuntMatch.Create(mode);
        match.AutoStart = true;
    }
}