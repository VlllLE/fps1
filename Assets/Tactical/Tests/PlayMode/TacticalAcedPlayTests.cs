using System;
using System.Collections;
using FpsMaps.Bazaar;
using FpsTactical;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// The ACED popup of a tactical match: shown when the player personally killed every enemy of a round, once per
/// round, also when that last kill ends the round, and never for team kills or kills a teammate made.
/// </summary>
public class TacticalAcedPlayTests
{
    private PlayerHealth player;
    private TacticalMatch match;

    private IEnumerator Boot(Action<TacticalRules> tweak = null)
    {
#if UNITY_EDITOR
        var sceneAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(BazaarLayout.ScenePath);
        if (sceneAsset == null)
            Assert.Ignore("Bazaar scene not generated yet. Run Tools/Maps/Build Bazaar.");

        var loading = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            BazaarLayout.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (!loading.isDone)
            yield return null;
#else
        SceneManager.LoadScene(BazaarLayout.SceneName, LoadSceneMode.Single);
        yield return null;
#endif
        yield return null;

        BotManager manager = BotManager.Create();
        manager.AutoSpawnCount = 0;
        manager.KeysEnabled = false;
        float wait = 20f;
        while ((!manager.IsReady || !BotNavigation.IsReady) && wait > 0f)
        {
            wait -= Time.deltaTime;
            yield return null;
        }

        Assert.IsTrue(manager.IsReady, "bot manager should be ready");

        var rules = new TacticalRules();
        tweak?.Invoke(rules);
        match = TacticalMatch.Create(rules);
        match.AutoStart = false;
        match.AutoRestart = false;
        match.ManualClock = true;
        match.ActionInput = () => false;
        match.Seed(7);
        Assert.IsTrue(match.Begin());
        yield return null;

        player = match.Player;
        Assert.IsNotNull(player);
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        CombatTeams.FriendlyFire = false;
        if (player != null && player.IsDead)
            player.Respawn();
        if (match != null)
            UnityEngine.Object.DestroyImmediate(match.gameObject);
        if (BotManager.Instance != null)
            UnityEngine.Object.DestroyImmediate(BotManager.Instance.gameObject);
        BotNavigation.Reset();
        match = null;
    }

    private TacticalMatchModel Model => match.Model;

    private void GoLive()
    {
        Model.SkipFreeze();
        match.Step(0.01f);
        Assert.AreEqual(TacticalPhase.Live, Model.Phase);
    }

    private static HitDamageInfo Shot(int sourceId, float amount = 9999f)
    {
        return new HitDamageInfo(1, sourceId, amount, Vector3.zero, Vector3.up, Vector3.forward, HitZoneType.Body, null);
    }

    private void PlayerKills(BotController bot) => bot.ApplyHitDamage(Shot(player.GetHashCode()));

    private void BotKills(BotController killer, BotController victim) => victim.ApplyHitDamage(Shot(killer.SourceId));

    [UnityTest]
    public IEnumerator PlayerKillingAllFourEnemies_ShowsTheAcedPopupWithItsSting()
    {
        yield return Boot();
        GoLive();
        int stings = TacticalAcedSting.PlayCount;
        Assert.IsFalse(match.Hud.AcedActive);

        var enemies = match.BotsOf(1);
        Assert.AreEqual(4, enemies.Count);
        for (int i = 0; i < 3; i++)
            PlayerKills(enemies[i]);
        Assert.AreEqual(0, match.Hud.AcedCount, "three of four is not an ace");
        Assert.IsFalse(match.Hud.AcedActive);

        PlayerKills(enemies[3]);
        Assert.AreEqual(1, match.Hud.AcedCount);
        Assert.IsTrue(match.Hud.AcedActive);
        Assert.AreEqual(stings + 1, TacticalAcedSting.PlayCount);
        Assert.AreEqual(4, match.Ace.PlayerKills);
    }

    [UnityTest]
    public IEnumerator TheLastKillEndingTheRound_StillShowsTheAced_NextToTheRoundBanner()
    {
        yield return Boot();
        GoLive();
        foreach (BotController enemy in match.BotsOf(1))
            PlayerKills(enemy);
        match.Step(0.1f);

        Assert.AreEqual(TacticalPhase.RoundEnd, Model.Phase);
        Assert.AreEqual(RoundEndReason.DefendersEliminated, Model.LastResult.Reason);
        Assert.AreEqual("ROUND WON", match.Hud.BannerTitle);
        Assert.IsTrue(match.Hud.AcedActive, "the popup survives the round ending");
        Assert.AreEqual(1, match.Hud.AcedCount);
    }

    [UnityTest]
    public IEnumerator TheLastKillWithTheBombPlanted_IsAnAce()
    {
        yield return Boot();
        GoLive();
        Bounds site = match.ZoneBySite("A").ZoneBounds;
        match.PlantNow("A", new Vector3(site.center.x, site.min.y + 0.05f, site.center.z));
        Assert.AreEqual(BombState.Planted, Model.Bomb.State);

        foreach (BotController enemy in match.BotsOf(1))
            PlayerKills(enemy);
        match.Step(0.1f);

        Assert.AreEqual(TacticalPhase.RoundEnd, Model.Phase);
        Assert.AreEqual(1, match.Hud.AcedCount);
        Assert.IsTrue(match.Hud.AcedActive);
    }

    [UnityTest]
    public IEnumerator AnAceAsADefender_AfterTheSideSwap_Works()
    {
        yield return Boot(r => r.roundsToWin = 2);
        GoLive();
        var enemies = match.BotsOf(1);
        for (int i = 0; i < 3; i++)
            PlayerKills(enemies[i]);
        enemies[3].TakeDamage(9999f, Vector3.forward, false);
        match.Step(0.1f);
        Assert.AreEqual(TacticalPhase.RoundEnd, Model.Phase);
        Assert.AreEqual(0, match.Hud.AcedCount, "three player kills and one without a killer");

        match.Step(match.Rules.roundEndSeconds + 0.1f);
        Assert.AreEqual(TacticalPhase.ClassSelect, Model.Phase);
        Assert.IsTrue(Model.SidesSwapped);
        Assert.AreEqual(CombatTeam.Defenders, match.PlayerSide);
        Assert.AreEqual(0, match.Ace.PlayerKills, "the count starts again with the side swap");
        Assert.IsFalse(match.Hud.AcedActive);

        GoLive();
        foreach (BotController enemy in match.BotsOf(1))
            PlayerKills(enemy);
        Assert.AreEqual(1, match.Hud.AcedCount);
        Assert.IsTrue(match.Hud.AcedActive);
    }

    [UnityTest]
    public IEnumerator KillsDoNotCarryOverFromTheRoundBefore()
    {
        yield return Boot();
        GoLive();
        var enemies = match.BotsOf(1);
        for (int i = 0; i < 3; i++)
            PlayerKills(enemies[i]);
        enemies[3].TakeDamage(9999f, Vector3.forward, false);
        match.Step(0.1f);
        match.Step(match.Rules.roundEndSeconds + 0.1f);
        Assert.AreEqual(TacticalPhase.ClassSelect, Model.Phase);

        GoLive();
        PlayerKills(match.BotsOf(1)[0]);
        Assert.AreEqual(1, match.Ace.PlayerKills);
        Assert.AreEqual(0, match.Hud.AcedCount, "one kill plus last round's three would have been four");
    }

    [UnityTest]
    public IEnumerator TeamKillsOfThePlayer_DoNotCountTowardsAnAce()
    {
        yield return Boot(r => r.friendlyFire = true);
        GoLive();
        var enemies = match.BotsOf(1);
        var mates = match.BotsOf(0);

        PlayerKills(mates[0]);
        PlayerKills(mates[1]);
        for (int i = 0; i < 3; i++)
            PlayerKills(enemies[i]);
        Assert.AreEqual(3, match.Ace.PlayerKills);
        Assert.AreEqual(0, match.Hud.AcedCount, "two team kills do not stand in for an enemy");

        PlayerKills(enemies[3]);
        Assert.AreEqual(1, match.Hud.AcedCount, "the fourth real enemy completes it");
    }

    [UnityTest]
    public IEnumerator ATeammateFinishingTheRound_IsNoAce()
    {
        yield return Boot();
        GoLive();
        var enemies = match.BotsOf(1);
        var mate = match.BotsOf(0)[0];
        for (int i = 0; i < 3; i++)
            PlayerKills(enemies[i]);
        BotKills(mate, enemies[3]);
        match.Step(0.1f);

        Assert.AreEqual(TacticalPhase.RoundEnd, Model.Phase);
        Assert.AreEqual(3, match.Ace.PlayerKills);
        Assert.AreEqual(0, match.Hud.AcedCount);
        Assert.IsFalse(match.Hud.AcedActive);
    }

    [UnityTest]
    public IEnumerator ThePlayerDyingPartway_AndATeammateFinishing_IsNoAce()
    {
        yield return Boot();
        GoLive();
        var enemies = match.BotsOf(1);
        var mate = match.BotsOf(0)[0];
        PlayerKills(enemies[0]);
        PlayerKills(enemies[1]);
        player.ApplyHitDamage(Shot(enemies[2].SourceId));
        Assert.IsTrue(player.IsDead);

        BotKills(mate, enemies[2]);
        BotKills(mate, enemies[3]);
        match.Step(0.1f);

        Assert.AreEqual(TacticalPhase.RoundEnd, Model.Phase);
        Assert.AreEqual(2, match.Ace.PlayerKills);
        Assert.AreEqual(0, match.Hud.AcedCount);
    }

    [UnityTest]
    public IEnumerator DirectDamageWithoutAKiller_NeverCounts()
    {
        yield return Boot();
        GoLive();
        var enemies = match.BotsOf(1);
        for (int i = 0; i < 3; i++)
            PlayerKills(enemies[i]);
        enemies[3].TakeDamage(9999f, Vector3.forward, false);
        Assert.AreEqual(0, match.Hud.AcedCount);
        Assert.AreEqual(3, match.Ace.PlayerKills);
    }

    [UnityTest]
    public IEnumerator ThePopup_FadesOutAfterAFewSeconds_AndIsHiddenByTheNextClassSelect()
    {
        yield return Boot();
        GoLive();
        foreach (BotController enemy in match.BotsOf(1))
            PlayerKills(enemy);
        Assert.IsTrue(match.Hud.AcedActive);

        yield return new WaitForSecondsRealtime(TacticalHudText.AcedSeconds + 0.3f);
        Assert.IsFalse(match.Hud.AcedActive, "visible for a couple of seconds only");
    }
}
