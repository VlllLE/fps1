using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Captures Hunt combat UI verify shots (attachments, stim, arrow/killfeed).
/// Run WITHOUT -batchmode:
///   Unity -projectPath . -executeMethod AgentHuntCombatCapture.CaptureUiBatch
/// </summary>
public static class AgentHuntCombatCapture
{
    public static void CaptureUiBatch()
    {
        string outDir = ParseOutDir();
        Directory.CreateDirectory(outDir);
        SessionState.SetBool(HuntCombatUiCaptureRunner.PendingKey, true);
        SessionState.SetString(HuntCombatUiCaptureRunner.OutDirKey, outDir);

        LobbySceneBuilder.CreateOrUpdate();
        var scene = EditorSceneManager.OpenScene(LobbySceneBuilder.ScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            Debug.LogError("[AgentHuntCombatCapture] Lobby scene failed to open");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log("[AgentHuntCombatCapture] entering playmode for UI capture -> " + outDir);
        EditorApplication.isPlaying = true;
    }

    private static string ParseOutDir()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-outDir")
                return args[i + 1];
        }

        return HuntCombatUiCaptureRunner.DefaultOut;
    }
}
