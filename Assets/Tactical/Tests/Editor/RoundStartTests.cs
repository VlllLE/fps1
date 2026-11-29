using System;
using FpsTactical;
using NUnit.Framework;

/// <summary>Wording, timing and the test-runner guard behind starting a tactical round.</summary>
public class RoundStartTests
{
    [Test]
    public void Guard_NoRunnerAnywhere_IsNone()
    {
        Assert.AreEqual(TestRunnerState.None, TestRunnerGuard.Classify(false, false, true));
        Assert.AreEqual(TestRunnerState.None, TestRunnerGuard.Classify(false, false, false));
        Assert.AreEqual(TestRunnerState.None, TestRunnerGuard.Classify(false, false, null));
    }

    [Test]
    public void Guard_RunnerWhileTheEditorRunsTests_IsActive()
    {
        Assert.AreEqual(TestRunnerState.Active, TestRunnerGuard.Classify(true, false, true));
        Assert.AreEqual(TestRunnerState.Active, TestRunnerGuard.Classify(false, true, true));
        Assert.AreEqual(TestRunnerState.Active, TestRunnerGuard.Classify(true, true, true));
    }

    [Test]
    public void Guard_RunnerWithoutARunInProgress_IsStale()
    {
        Assert.AreEqual(TestRunnerState.Stale, TestRunnerGuard.Classify(true, false, false), "leftover runner object");
        Assert.AreEqual(TestRunnerState.Stale, TestRunnerGuard.Classify(false, true, false), "leftover InitTestScene");
        Assert.AreEqual(TestRunnerState.Stale, TestRunnerGuard.Classify(true, true, false));
    }

    [Test]
    public void Guard_OutsideTheEditor_KeepsTheOldBehaviour()
    {
        Assert.AreEqual(TestRunnerState.Active, TestRunnerGuard.Classify(true, false, null));
        Assert.AreEqual(TestRunnerState.Active, TestRunnerGuard.Classify(false, true, null));
    }

    [Test]
    public void Guard_RunStartTimes_ExpireAfterTheMaximumAge()
    {
        DateTime now = new DateTime(2026, 11, 29, 12, 0, 0, DateTimeKind.Utc);
        Assert.IsTrue(TestRunnerGuard.IsRecent(now.AddMinutes(-30).Ticks.ToString(), now));
        Assert.IsTrue(TestRunnerGuard.IsRecent(now.Ticks.ToString(), now));
        Assert.IsFalse(TestRunnerGuard.IsRecent(now.Add(-TestRunnerGuard.MaxRunAge).AddSeconds(-1).Ticks.ToString(), now));
        Assert.IsFalse(TestRunnerGuard.IsRecent(now.AddMinutes(5).Ticks.ToString(), now), "a start in the future is not a run");
        Assert.IsFalse(TestRunnerGuard.IsRecent(string.Empty, now));
        Assert.IsFalse(TestRunnerGuard.IsRecent("nonsense", now));
    }

    [Test]
    public void Guard_RealRunTrackedBySessionState_IsActiveDuringThisVeryTest()
    {
        // This test runs inside a real EditMode run: the tracker must have recorded it.
        Assert.IsTrue(UnityEditor.SessionState.GetBool(TestRunnerGuard.SessionKey, false));
        Assert.IsTrue(TestRunnerGuard.IsRecent(UnityEditor.SessionState.GetString(TestRunnerGuard.SessionStartedKey, string.Empty), DateTime.UtcNow));
    }

    [Test]
    public void StartHint_NamesTheKeyTheButtonAndTheAutoStart()
    {
        string hint = TacticalHudText.StartHint(12f);
        StringAssert.Contains("READY", hint);
        StringAssert.Contains("ENTER", hint);
        StringAssert.Contains("AUTO-START", hint);
        StringAssert.Contains("0:12", hint);
    }

    [Test]
    public void ReadyButtonLabel_ShowsTheKeyAndTheCountdown()
    {
        string label = TacticalHudText.ReadyButtonLabel(9.2f);
        StringAssert.Contains("START ROUND", label);
        StringAssert.Contains("[ENTER]", label);
        StringAssert.Contains("0:10", label);
    }

    [Test]
    public void BotsLine_ReportsSpawnedPartialAndMissingBots()
    {
        Assert.AreEqual("NO BOTS SPAWNED", TacticalHudText.BotsLine(0, 7));
        Assert.AreEqual("BOTS SPAWNED: 3 OF 7", TacticalHudText.BotsLine(3, 7));
        Assert.AreEqual("BOTS SPAWNED: 7 READY", TacticalHudText.BotsLine(7, 7));
    }

    [Test]
    public void PreMatchLine_ShowsProgressOrTheFailureReason()
    {
        StringAssert.Contains("SPAWNING BOTS", TacticalHudText.PreMatchLine(false, null, 4.7f));
        StringAssert.Contains("4s", TacticalHudText.PreMatchLine(false, null, 4.7f));
        string failed = TacticalHudText.PreMatchLine(true, "this map has no bomb sites", 0f);
        StringAssert.Contains("NOT STARTED", failed);
        StringAssert.Contains("no bomb sites", failed);
        StringAssert.Contains("unknown", TacticalHudText.PreMatchLine(true, null, 0f));
    }

    [Test]
    public void FreezeSeconds_ComeFromTheEnvironmentAndAreClamped()
    {
        Assert.AreEqual(15f, TacticalBootstrap.ParseFreezeSeconds(null, 15f));
        Assert.AreEqual(15f, TacticalBootstrap.ParseFreezeSeconds("", 15f));
        Assert.AreEqual(15f, TacticalBootstrap.ParseFreezeSeconds("soon", 15f));
        Assert.AreEqual(30f, TacticalBootstrap.ParseFreezeSeconds("30", 15f));
        Assert.AreEqual(7.5f, TacticalBootstrap.ParseFreezeSeconds("7.5", 15f));
        Assert.AreEqual(TacticalBootstrap.MinFreezeSeconds, TacticalBootstrap.ParseFreezeSeconds("0", 15f));
        Assert.AreEqual(TacticalBootstrap.MaxFreezeSeconds, TacticalBootstrap.ParseFreezeSeconds("99999", 15f));
    }

    [Test]
    public void ReadyButton_IsBigEnoughToTapOnAPhone()
    {
        const float phoneScale = 0.5f;
        Assert.GreaterOrEqual(TacticalHud.ReadyButtonHeight * phoneScale, 24f, "even at the smallest GUI scale the button stays tappable");
    }
}
