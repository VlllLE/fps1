using System;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;

/// <summary>
/// Records whether the Unity Test Framework is really running tests, in <see cref="SessionState"/> (it survives the domain
/// reload when Play Mode starts), so <see cref="TestRunnerGuard"/> can ignore the leftovers of an aborted run.
/// </summary>
[InitializeOnLoad]
public static class TestRunStateTracker
{
    private static readonly TestRunnerApi Api;

    static TestRunStateTracker()
    {
        Api = UnityEngine.ScriptableObject.CreateInstance<TestRunnerApi>();
        Api.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
        Api.RegisterCallbacks(new Callbacks());
    }

    private sealed class Callbacks : ICallbacks
    {
        public void RunStarted(ITestAdaptor testsToRun)
        {
            SessionState.SetBool(TestRunnerGuard.SessionKey, true);
            SessionState.SetString(TestRunnerGuard.SessionStartedKey, DateTime.UtcNow.Ticks.ToString());
        }

        public void RunFinished(ITestResultAdaptor result)
        {
            SessionState.SetBool(TestRunnerGuard.SessionKey, false);
        }

        public void TestStarted(ITestAdaptor test) { }

        public void TestFinished(ITestResultAdaptor result) { }
    }
}
