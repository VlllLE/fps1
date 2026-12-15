using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Creates the Lobby scene and registers it as build index 0 (menu), without assuming index 0 is a match map.</summary>
public static class LobbySceneBuilder
{
    public const string ScenePath = "Assets/Scenes/Lobby.unity";
    public const string SceneName = "Lobby";

    [MenuItem("Tools/Lobby/Create Or Update Lobby Scene")]
    public static void CreateOrUpdate()
    {
        EnsureSceneAsset();
        InsertLobbyFirstInBuildSettings();
        Debug.Log("[LobbySceneBuilder] Lobby scene is at " + ScenePath + " (build index 0).");
    }

    public static void EnsureSceneAsset()
    {
        Scene scene;
        if (System.IO.File.Exists(ScenePath))
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        else
        {
            scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        }

        if (Object.FindAnyObjectByType<DesktopLobbyMenu>() == null)
        {
            var root = new GameObject("DesktopLobby");
            root.AddComponent<LobbyPlayerStage>();
            var service = root.AddComponent<WeaponLoadoutService>();
            service.ApplyToPlayer = false;
            root.AddComponent<WeaponSelectionPage>();
            root.AddComponent<DesktopLobbyMenu>();
        }

        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.12f, 0.14f, 0.2f);
        RenderSettings.fog = false;

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
    }

    public static void InsertLobbyFirstInBuildSettings()
    {
        var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        int lobbyIndex = -1;
        for (int i = 0; i < scenes.Count; i++)
        {
            if (scenes[i].path == ScenePath)
            {
                lobbyIndex = i;
                break;
            }
        }

        var lobby = new EditorBuildSettingsScene(ScenePath, true);
        if (lobbyIndex >= 0)
            scenes.RemoveAt(lobbyIndex);
        scenes.Insert(0, lobby);
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}