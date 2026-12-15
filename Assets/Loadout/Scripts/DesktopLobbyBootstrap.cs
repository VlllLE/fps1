using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Wires the desktop lobby when the Lobby scene loads (no player required).</summary>
public static class DesktopLobbyBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AfterSceneLoad()
    {
        if (IsLobbyScene(SceneManager.GetActiveScene()))
            EnsureComponents();
    }

    public static bool IsLobbyScene(Scene scene)
    {
        return scene.IsValid() && string.Equals(scene.name, LoadoutPauseMenu.LobbySceneName, System.StringComparison.Ordinal);
    }

    public static DesktopLobbyMenu EnsureComponents()
    {
        DesktopLobbyMenu menu = Object.FindAnyObjectByType<DesktopLobbyMenu>();
        if (menu != null)
            return menu;

        var root = new GameObject("DesktopLobby");
        menu = root.AddComponent<DesktopLobbyMenu>();
        if (root.GetComponent<LobbyPlayerStage>() == null)
            root.AddComponent<LobbyPlayerStage>();

        WeaponLoadoutService service = root.GetComponent<WeaponLoadoutService>();
        if (service == null)
            service = root.AddComponent<WeaponLoadoutService>();
        service.ApplyToPlayer = false;

        if (root.GetComponent<WeaponSelectionPage>() == null)
            root.AddComponent<WeaponSelectionPage>();

        return menu;
    }
}