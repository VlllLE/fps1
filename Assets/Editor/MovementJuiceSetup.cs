using UnityEngine;
using UnityEditor;

/// <summary>
/// Wires MovementFeedback onto the player and applies the one shared movement config to a scene player.
/// </summary>
public static class MovementJuiceSetup
{
    private const string ConfigPath = "Assets/Configs/DefaultMovementConfig.asset";
    private const string AudioFolder = "Assets/Audio/Movement";

    [MenuItem("Tools/Movement/Add Feedback To Scene Player")]
    public static void AddFeedbackToScenePlayer()
    {
        var movement = Object.FindAnyObjectByType<MovementController>();
        if (movement == null)
        {
            Debug.LogError("No MovementController in the open scene.");
            return;
        }

        EnsureFeedbackOnPlayer(movement.gameObject);
        EditorUtility.SetDirty(movement.gameObject);
        Debug.Log("MovementFeedback wired on " + movement.gameObject.name);
    }

    /// <summary>
    /// Ensures <see cref="MovementFeedback"/> + AudioSource + clip refs on a player root.
    /// Called from TestRange sync so juice is present without a manual menu click.
    /// </summary>
    public static MovementFeedback EnsureFeedbackOnPlayer(GameObject player)
    {
        if (player == null)
            return null;

        var movement = player.GetComponent<MovementController>();
        var feedback = player.GetComponent<MovementFeedback>();
        if (feedback == null)
            feedback = player.AddComponent<MovementFeedback>();

        var so = new SerializedObject(feedback);
        Assign(so, "movement", movement);

        var cam = player.GetComponentInChildren<Camera>();
        if (cam != null)
            Assign(so, "cameraEffectsTarget", cam.transform);

        var audio = player.GetComponent<AudioSource>();
        if (audio == null)
            audio = player.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;
        Assign(so, "audioSource", audio);

        AssignClip(so, "jumpClip", "sfx_jump");
        AssignClip(so, "landClip", "sfx_land");
        AssignClip(so, "slideStartClip", "sfx_slide_start");
        AssignClip(so, "slideLoopClip", "sfx_slide_loop");
        AssignClip(so, "wallBounceClip", "sfx_wall_bounce");
        AssignClip(so, "diveClip", "sfx_dive");
        AssignClip(so, "slideCancelClip", "sfx_slide_cancel");
        AssignClip(so, "bunnyHopClip", "sfx_bhop");

        so.FindProperty("createRuntimeParticles").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        return feedback;
    }

    [MenuItem("Tools/Movement/Apply Movement Config To Scene Player")]
    public static void ApplyDefaultToPlayer()
    {
        var cfg = AssetDatabase.LoadAssetAtPath<MovementConfig>(ConfigPath);
        if (cfg == null)
        {
            Debug.LogError("MovementConfig asset not found at " + ConfigPath);
            return;
        }

        var movement = Object.FindAnyObjectByType<MovementController>();
        if (movement == null)
        {
            Debug.LogError("No MovementController in the open scene.");
            return;
        }

        movement.SetConfig(cfg);
        var so = new SerializedObject(movement);
        var prop = so.FindProperty("config");
        if (prop != null)
            prop.objectReferenceValue = cfg;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(movement);
        Debug.Log($"Applied {cfg.name} to {movement.gameObject.name}");
    }

    private static void Assign(SerializedObject so, string name, Object value)
    {
        var prop = so.FindProperty(name);
        if (prop != null)
            prop.objectReferenceValue = value;
    }

    private static void AssignClip(SerializedObject so, string field, string clipName)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{AudioFolder}/{clipName}.wav");
        Assign(so, field, clip);
    }
}
