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
        yield return RunHunt(HuntMode.Solo, verifyLiveDamage: false);
    }

    [UnityTest]
    public IEnumerator SquadHunt_CityBlock_ScoresRespawnsAndReturnsToLobby()
    {
        yield return RunHunt(HuntMode.Squad, verifyLiveDamage: false);
    }

    [UnityTest]
    public IEnumerator SoloHunt_PlayerAndBotsCanKillEachOther()
    {
        yield return RunHunt(HuntMode.Solo, verifyLiveDamage: true);
    }

    [UnityTest]
    public IEnumerator SquadHunt_EnemiesDie_TeammatesAreFriendly()
    {
        yield return RunHunt(HuntMode.Squad, verifyLiveDamage: true);
    }

    private static IEnumerator RunHunt(HuntMode mode, bool verifyLiveDamage)
    {
        Assert.IsTrue(HuntLaunch.TryLaunch(mode, "CityBlock"), "TryLaunch " + mode);

        float loadDeadline = Time.realtimeSinceStartup + 45f;
        while (SceneManager.GetActiveScene().name != "CityBlock" && Time.realtimeSinceStartup < loadDeadline)
            yield return null;
        Assert.AreEqual("CityBlock", SceneManager.GetActiveScene().name);
        Assert.AreEqual(mode, HuntLaunch.Current, "launch should keep Hunt mode through load");

        float playerDeadline = Time.realtimeSinceStartup + 20f;
        while (Object.FindAnyObjectByType<MovementController>() == null && Time.realtimeSinceStartup < playerDeadline)
            yield return null;
        Assert.IsNotNull(Object.FindAnyObjectByType<MovementController>(), "City Block needs a player");

        // HuntBootstrap skips under the test runner — create the match the same way production does.
        // Tear down any leftover match from a prior case so mode cannot stick as Solo across tests.
        if (HuntMatch.Instance != null)
            HuntMatch.ShutdownActive();
        yield return null;
        HuntMatch match = HuntMatch.Create(mode);
        match.AutoStart = true;
        Assert.IsTrue(match.Begin(), "HuntMatch.Begin: " + match.StartFailure);
        Assert.AreEqual(mode, match.Mode);
        Assert.IsTrue(match.MatchLive);

        Assert.IsNotNull(Object.FindAnyObjectByType<HuntHud>(), "Hunt HUD should be present");
        bool tacticalRunning = false;
        MonoBehaviour[] behaviours = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude);
        for (int i = 0; i < behaviours.Length; i++)
        {
            if (behaviours[i] != null && behaviours[i].GetType().Name == "TacticalMatch")
            {
                tacticalRunning = true;
                break;
            }
        }

        Assert.IsFalse(tacticalRunning, "Hunt must not start a bomb/tactical match");

        if (verifyLiveDamage)
            AssertLiveDamage(match, mode);
        else
            AssertModelScore(match, mode);

        Assert.IsTrue(LoadoutPauseMenu.ReturnToLobby(), "ReturnToLobby");
        float lobbyDeadline = Time.realtimeSinceStartup + 30f;
        while (SceneManager.GetActiveScene().name != LoadoutPauseMenu.LobbySceneName
               && Time.realtimeSinceStartup < lobbyDeadline)
            yield return null;

        Assert.AreEqual(LoadoutPauseMenu.LobbySceneName, SceneManager.GetActiveScene().name);
        Assert.AreEqual(HuntMode.None, HuntLaunch.Current, "Hunt state cleared in lobby");
    }

    private static void AssertModelScore(HuntMatch match, HuntMode mode)
    {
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
    }

    private static void AssertLiveDamage(HuntMatch match, HuntMode mode)
    {
        PlayerHealth player = match.Player;
        Assert.IsNotNull(player);
        Assert.AreEqual(0, player.HuntSlot);
        int playerSource = player.gameObject.GetHashCode();

        WeaponController weapon = player.GetComponentInChildren<WeaponController>(true);
        if (weapon != null)
            Assert.AreEqual(playerSource, weapon.CombatantSourceId, "player shots must stamp player SourceId");

        if (mode == HuntMode.Solo)
        {
            Assert.AreEqual(CombatTeam.None, player.Team);
            BotController victim = match.GetBotInSlot(1);
            BotController other = match.GetBotInSlot(2);
            Assert.IsNotNull(victim);
            Assert.IsNotNull(other);
            Assert.IsTrue(HuntCombat.CanDamage(player, victim));
            Assert.IsTrue(HuntCombat.CanDamage(victim, other));

            float before = victim.Health;
            victim.ApplyHitDamage(Lethal(playerSource));
            Assert.IsTrue(victim.IsDead, "player must be able to kill Solo Hunt bots");
            Assert.Less(victim.Health, before);

            // Killer must still be alive — AreEnemies rejects dead attackers.
            BotController killer = match.GetBotInSlot(3);
            Assert.IsNotNull(killer);
            Assert.IsFalse(killer.IsDead);
            other.ApplyHitDamage(Lethal(killer.SourceId));
            Assert.IsTrue(other.IsDead, "Solo Hunt bots must be able to kill each other");
            return;
        }

        Assert.AreEqual(CombatTeam.Attackers, player.Team);
        BotController ally = match.GetBotInSlot(1);
        BotController enemy = match.GetBotInSlot(HuntMatchModel.SquadSize);
        Assert.IsNotNull(ally);
        Assert.IsNotNull(enemy);
        Assert.AreEqual(CombatTeam.Attackers, ally.Team);
        Assert.AreEqual(CombatTeam.Defenders, enemy.Team);
        Assert.IsFalse(HuntCombat.CanDamage(player, ally), "squad teammates stay friendly");
        Assert.IsTrue(HuntCombat.CanDamage(player, enemy));

        float allyHealth = ally.Health;
        ally.ApplyHitDamage(Lethal(playerSource));
        Assert.IsFalse(ally.IsDead, "friendly fire blocked in Squad Hunt");
        Assert.AreEqual(allyHealth, ally.Health, 0.01f);

        enemy.ApplyHitDamage(Lethal(playerSource));
        Assert.IsTrue(enemy.IsDead, "player must kill opposing Squad Hunt bots");
    }

    private static HitDamageInfo Lethal(int sourceId)
    {
        return new HitDamageInfo(1, sourceId, 9999f, Vector3.zero, Vector3.up, Vector3.forward, HitZoneType.Body, null);
    }
}
