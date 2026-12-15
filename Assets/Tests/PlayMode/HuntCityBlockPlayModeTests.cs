using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>City Block Solo/Squad Hunt smoke: no bomb UI, scoring, respawn, return to lobby.</summary>
public class HuntCityBlockPlayModeTests
{
    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        PlayerPrefs.DeleteKey("cod.player_skin_id");
        if (!MapCatalog.IsInBuild("CityBlock"))
            Assert.Ignore("CityBlock not in Build Settings");
        if (!MapCatalog.IsInBuild(LoadoutPauseMenu.LobbySceneName)
            && !Application.CanStreamedLevelBeLoaded(LoadoutPauseMenu.LobbySceneName))
            Assert.Ignore("Lobby not in Build Settings");
        yield return null;
    }

    [UnityTest]
    public IEnumerator SoloHunt_CityBlock_ScoresRespawnsAndReturnsToLobby()
    {
        yield return RunHunt(HuntMode.Solo);
    }

    [UnityTest]
    public IEnumerator SquadHunt_CityBlock_ScoresRespawnsAndReturnsToLobby()
    {
        yield return RunHunt(HuntMode.Squad);
    }

    private static IEnumerator RunHunt(HuntMode mode)
    {
        Assert.IsTrue(HuntLaunch.TryLaunch(mode, "CityBlock"), "TryLaunch " + mode);

        float loadDeadline = Time.realtimeSinceStartup + 45f;
        while (SceneManager.GetActiveScene().name != "CityBlock" && Time.realtimeSinceStartup < loadDeadline)
            yield return null;
        Assert.AreEqual("CityBlock", SceneManager.GetActiveScene().name);
        Assert.AreEqual(mode, HuntLaunch.Current, "launch should keep Hunt mode through load");

        float playerDeadline = Time.realtimeSinceStartup + 20f;
        while (Object.FindFirstObjectByType<MovementController>() == null && Time.realtimeSinceStartup < playerDeadline)
            yield return null;
        Assert.IsNotNull(Object.FindFirstObjectByType<MovementController>(), "City Block needs a player");

        // HuntBootstrap skips under the test runner — create the match the same way production does.
        HuntMatch match = HuntMatch.Instance ?? HuntMatch.Create(mode);
        match.AutoStart = true;
        Assert.IsTrue(match.Begin(), "HuntMatch.Begin: " + match.StartFailure);
        Assert.AreEqual(mode, match.Mode);

        Assert.IsNotNull(Object.FindAnyObjectByType<HuntHud>(), "Hunt HUD should be present");
        bool tacticalRunning = false;
        MonoBehaviour[] behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null && behaviours[i].GetType().Name == "TacticalMatch")
            {
                tacticalRunning = true;
                break;
            }
        }

        Assert.IsFalse(tacticalRunning, "Hunt must not start a bomb/tactical match");

        HuntMatchModel model = match.Model;
        Assert.IsNotNull(model);
        int before = model.Score(0);
        // Solo: any other slot. Squad: kill an opposing-team slot (5..9), not a teammate.
        int victim = mode == HuntMode.Squad ? HuntMatchModel.SquadSize : 1;
        model.RecordDeath(victim, 0);
        Assert.Greater(model.Score(0), before, "killer should gain score");
        Assert.Greater(model.RespawnIn(victim), 0f, "victim should be on respawn timer");
        model.Step(HuntMatchModel.RespawnDelay + 0.05f);
        Assert.IsTrue(model.TakeRespawn(victim), "respawn after delay");

        Assert.IsTrue(LoadoutPauseMenu.ReturnToLobby(), "ReturnToLobby");
        float lobbyDeadline = Time.realtimeSinceStartup + 30f;
        while (SceneManager.GetActiveScene().name != LoadoutPauseMenu.LobbySceneName
               && Time.realtimeSinceStartup < lobbyDeadline)
            yield return null;

        Assert.AreEqual(LoadoutPauseMenu.LobbySceneName, SceneManager.GetActiveScene().name);
        Assert.AreEqual(HuntMode.None, HuntLaunch.Current, "Hunt state cleared in lobby");
    }
}
