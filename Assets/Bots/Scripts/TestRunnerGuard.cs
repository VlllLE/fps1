using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum TestRunnerState
{
    /// <summary>No test runner object anywhere: a normal play session.</summary>
    None,

    /// <summary>The Unity Test Framework is really running Play Mode tests.</summary>
    Active,

    /// <summary>A "Code-based tests runner" object or an <c>InitTestScene</c> is around, but no test run is in progress.</summary>
    Stale
}

/// <summary>
/// Tells a real Play Mode test run from a leftover of one. The Test Framework saves <c>Assets/InitTestScene&lt;guid&gt;.unity</c>
/// with a "Code-based tests runner" object in it and deletes it when the run ends; after an aborted run (editor stopped or
/// crashed, run cancelled) the scene and the object survive. Treating them as a live run switched the bots and the
/// tactical match off for every normal Play afterwards. In the Editor a tracker (<c>TestRunStateTracker</c>) records the
/// real run state in <c>SessionState</c>; a runner object without an active run is stale: it is ignored and reported once.
/// </summary>
public static class TestRunnerGuard
{
    public const string SessionKey = "FPS.TestRunActive";
    public const string SessionStartedKey = "FPS.TestRunStartedUtcTicks";
    public const string RunnerObjectName = "Code-based tests runner";
    public const string InitSceneNamePrefix = "InitTestScene";

    /// <summary>A run that started longer ago than this is treated as never finished.</summary>
    public static readonly TimeSpan MaxRunAge = TimeSpan.FromHours(3);

    private static bool warned;

    /// <summary>Last message logged about a stale runner (tests read it).</summary>
    public static string LastWarning { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        warned = false;
        LastWarning = null;
    }

    /// <param name="runnerObjectPresent">A runner object exists in a loaded scene.</param>
    /// <param name="initSceneActive">The active scene is an <c>InitTestScene</c>.</param>
    /// <param name="editorRunActive">Whether the Editor reports a test run in progress; null outside the Editor.</param>
    public static TestRunnerState Classify(bool runnerObjectPresent, bool initSceneActive, bool? editorRunActive)
    {
        if (!runnerObjectPresent && !initSceneActive)
            return TestRunnerState.None;
        return editorRunActive == false ? TestRunnerState.Stale : TestRunnerState.Active;
    }

    /// <summary>True when <paramref name="startedUtcTicks"/> is a run start that is not older than <see cref="MaxRunAge"/>.</summary>
    public static bool IsRecent(string startedUtcTicks, DateTime utcNow)
    {
        if (!long.TryParse(startedUtcTicks, out long ticks) || ticks <= 0)
            return false;
        var started = new DateTime(ticks, DateTimeKind.Utc);
        return utcNow >= started && utcNow - started <= MaxRunAge;
    }

    public static TestRunnerState Current()
    {
        bool runner = FindRunnerObject();
        Scene active = SceneManager.GetActiveScene();
        bool initScene = active.IsValid() && active.name != null
            && active.name.StartsWith(InitSceneNamePrefix, StringComparison.Ordinal);

        TestRunnerState state = Classify(runner, initScene, EditorRunActive());
        if (state == TestRunnerState.Stale)
            WarnStale(runner, initScene);
        return state;
    }

    private static bool? EditorRunActive()
    {
#if UNITY_EDITOR
        bool flag = UnityEditor.SessionState.GetBool(SessionKey, false);
        return flag && IsRecent(UnityEditor.SessionState.GetString(SessionStartedKey, string.Empty), DateTime.UtcNow);
#else
        return null;
#endif
    }

    private static bool FindRunnerObject()
    {
        foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type runner = assembly.GetType("UnityEngine.TestTools.TestRunner.PlaymodeTestsController", false);
            if (runner != null && UnityEngine.Object.FindObjectsByType(runner, FindObjectsSortMode.None).Length > 0)
                return true;
        }

        return GameObject.Find(RunnerObjectName) != null;
    }

    private static void WarnStale(bool runnerObject, bool initScene)
    {
        if (warned)
            return;
        warned = true;
        LastWarning = "Ignoring a stale Unity Test Framework leftover (" + (runnerObject ? "a \"" + RunnerObjectName + "\" object" : string.Empty)
            + (runnerObject && initScene ? " and " : string.Empty) + (initScene ? "the active scene " + InitSceneNamePrefix + "*" : string.Empty)
            + ") while no test run is in progress, so the bots and the tactical match start normally. "
            + "Delete Assets/InitTestScene*.unity and close any scene that contains the runner object to clear it.";
        Debug.LogWarning(LastWarning);
    }
}
