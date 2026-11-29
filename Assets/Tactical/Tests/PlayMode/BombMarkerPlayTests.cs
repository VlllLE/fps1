using System.Collections;
using FpsMaps;
using FpsMaps.Bazaar;
using FpsMaps.Dome;
using FpsTactical;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// The yellow bomb marker (carried, dropped, planted) on the Bazaar scene, and the explosives dumps that mark the plant
/// sites in the Bazaar and Dome scenes.
/// </summary>
public class BombMarkerPlayTests
{
    private PlayerHealth player;
    private CharacterController controller;
    private TacticalMatch match;

    private static IEnumerator LoadScene(string path, string name)
    {
#if UNITY_EDITOR
        var sceneAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path);
        if (sceneAsset == null)
            Assert.Ignore(name + " scene not generated yet.");

        var loading = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            path, new LoadSceneParameters(LoadSceneMode.Single));
        while (!loading.isDone)
            yield return null;
#else
        SceneManager.LoadScene(name, LoadSceneMode.Single);
        yield return null;
#endif
        yield return null;
    }

    private IEnumerator Boot(bool playerAttacks = true)
    {
        yield return LoadScene(BazaarLayout.ScenePath, BazaarLayout.SceneName);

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

        var rules = new TacticalRules { playerAttacksFirst = playerAttacks };
        match = TacticalMatch.Create(rules);
        match.AutoStart = false;
        match.AutoRestart = false;
        match.ManualClock = true;
        match.ActionInput = () => false;
        match.Seed(7);
        Assert.IsTrue(match.Begin());
        yield return null;

        player = match.Player;
        controller = player.GetComponent<CharacterController>();
        match.Model.SkipFreeze();
        match.Step(0.01f);
        Assert.AreEqual(TacticalPhase.Live, match.Model.Phase);
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        CombatTeams.FriendlyFire = false;
        if (player != null && player.IsDead)
            player.Respawn();
        if (match != null)
            Object.DestroyImmediate(match.gameObject);
        if (BotManager.Instance != null)
            Object.DestroyImmediate(BotManager.Instance.gameObject);
        BotNavigation.Reset();
        match = null;
    }

    private void Teleport(Vector3 position)
    {
        controller.enabled = false;
        player.transform.position = position;
        controller.enabled = true;
    }

    private Vector3 SiteCentre(string site)
    {
        Bounds bounds = match.ZoneBySite(site).ZoneBounds;
        return new Vector3(bounds.center.x, bounds.min.y + 0.05f, bounds.center.z);
    }

    private BombMarkerEntry Marker(out bool has)
    {
        Camera cam = Camera.main;
        Assert.IsNotNull(cam, "the player camera");
        match.BombMarker.Refresh(cam);
        has = match.BombMarker.HasEntry;
        return match.BombMarker.Entry;
    }

    private BotController AttackerBot()
    {
        foreach (BotController bot in match.BotsOf(0))
        {
            if (bot != null && !bot.IsDead && bot.Team == CombatTeam.Attackers)
                return bot;
        }

        foreach (BotController bot in match.BotsOf(1))
        {
            if (bot != null && !bot.IsDead && bot.Team == CombatTeam.Attackers)
                return bot;
        }

        return null;
    }

    [UnityTest]
    public IEnumerator Begin_AttachesTheBombMarker_EvenWithoutTheHud()
    {
        yield return Boot();
        Assert.IsNotNull(match.BombMarker);
    }

    [UnityTest]
    public IEnumerator CarriedByATeammate_ShowsAChevronAboveHimToAttackers()
    {
        yield return Boot();
        BotController carrier = AttackerBot();
        Assert.IsNotNull(carrier);
        match.GiveBomb(carrier);
        Teleport(carrier.transform.position - carrier.transform.forward * 4f);

        BombMarkerEntry e = Marker(out bool has);
        Assert.IsTrue(has);
        Assert.AreEqual(BombState.Carried, e.state);
        Assert.IsTrue(e.shown);
        Assert.AreEqual(carrier.transform.position.y + BombMarkerStyle.CarrierHeight, e.worldPosition.y, 0.05f);
        Assert.AreEqual(carrier.transform.position.x, e.worldPosition.x, 0.05f);
        StringAssert.StartsWith("BOMB", e.label);
    }

    [UnityTest]
    public IEnumerator CarriedByThePlayer_HasNoMarkerOverTheCarrier()
    {
        yield return Boot();
        match.GiveBomb(null);

        BombMarkerEntry e = Marker(out bool has);
        Assert.IsFalse(has && e.shown, "you do not see a marker over yourself");
    }

    [UnityTest]
    public IEnumerator CarriedBomb_IsHiddenFromDefenders()
    {
        yield return Boot(false);
        Assert.AreEqual(CombatTeam.Defenders, match.PlayerSide);
        BotController carrier = AttackerBot();
        Assert.IsNotNull(carrier);
        match.GiveBomb(carrier);

        BombMarkerEntry e = Marker(out bool has);
        Assert.IsFalse(has && e.shown, "defenders do not get to track the carrier");
    }

    [UnityTest]
    public IEnumerator DroppedBomb_IsMarkedOnTheGround_ForAttackersThroughWalls()
    {
        yield return Boot();
        BotController carrier = AttackerBot();
        match.GiveBomb(carrier);
        Teleport(match.SpawnsOf(CombatTeam.Attackers)[0].position);
        carrier.TakeDamage(9999f, Vector3.forward, false);
        match.Step(0.05f);

        Assert.AreEqual(BombState.Dropped, match.Model.Bomb.State);
        BombMarkerEntry e = Marker(out bool has);
        Assert.IsTrue(has);
        Assert.AreEqual(BombState.Dropped, e.state);
        Assert.IsTrue(e.shown, "attackers always see where their bomb lies");
        Assert.AreEqual(match.BombPosition.y + BombMarkerStyle.DroppedHeight, e.worldPosition.y, 0.05f);
        StringAssert.StartsWith("DROPPED BOMB", e.label);
    }

    [UnityTest]
    public IEnumerator DroppedBomb_ForDefenders_FollowsLineOfSight()
    {
        yield return Boot(false);
        BotController carrier = AttackerBot();
        match.GiveBomb(carrier);
        carrier.TakeDamage(9999f, Vector3.forward, false);
        match.Step(0.05f);
        Assume.That(match.Model.Bomb.State, Is.EqualTo(BombState.Dropped));

        Teleport(match.BombPosition + new Vector3(0f, 0.05f, -2f));
        BombMarkerEntry near = Marker(out bool hasNear);
        Assert.IsTrue(hasNear);
        Assert.AreEqual(!near.occluded, near.shown, "defenders see it only while nothing is in the way");

        Teleport(match.SpawnsOf(CombatTeam.Defenders)[0].position);
        BombMarkerEntry far = Marker(out bool hasFar);
        Assert.IsTrue(hasFar);
        Assert.AreEqual(!far.occluded, far.shown);
    }

    [UnityTest]
    public IEnumerator PlantedBomb_IsMarkedForBothSides_WithTheCountdown()
    {
        yield return Boot();
        Vector3 site = SiteCentre("A");
        match.PlantNow("A", site);
        match.Step(0.05f);
        Teleport(match.SpawnsOf(CombatTeam.Attackers)[0].position);

        BombMarkerEntry e = Marker(out bool has);
        Assert.IsTrue(has);
        Assert.AreEqual(BombState.Planted, e.state);
        Assert.IsTrue(e.shown);
        StringAssert.StartsWith("BOMB A", e.label);
        StringAssert.Contains(":", e.label);
        string before = e.label;

        match.Step(6f);
        BombMarkerEntry later = Marker(out has);
        Assert.IsTrue(has);
        Assert.AreNotEqual(before, later.label, "the countdown ticks down");
        Assert.AreEqual(site.x, later.worldPosition.x, 1.5f, "the marker stays over the planted bomb");
    }

    [UnityTest]
    public IEnumerator PlantedBomb_IsMarkedForDefendersToo()
    {
        yield return Boot(false);
        match.PlantNow("B", SiteCentre("B"));
        match.Step(0.05f);
        Teleport(match.SpawnsOf(CombatTeam.Defenders)[0].position);

        BombMarkerEntry e = Marker(out bool has);
        Assert.IsTrue(has);
        Assert.IsTrue(e.shown, "defenders need to find the bomb to defuse it");
        StringAssert.StartsWith("BOMB B", e.label);
    }

    [UnityTest]
    public IEnumerator DefusedBomb_LeavesNoMarker()
    {
        yield return Boot(false);
        Vector3 site = SiteCentre("A");
        match.PlantNow("A", site);
        match.Step(0.05f);
        for (int i = 0; i < 200 && match.Model.Bomb.State == BombState.Planted; i++)
            match.Model.Bomb.Tick(0.1f, "A", false, true);

        Assert.AreEqual(BombState.Defused, match.Model.Bomb.State);
        Marker(out bool has);
        Assert.IsFalse(has, "nothing is left to mark after a defuse");
    }

    private static IEnumerator CheckScenePieces(string scenePath, string sceneName, char site, bool expectLights)
    {
        yield return LoadScene(scenePath, sceneName);

        string prefix = "Bomb" + site + "_";
        int pieces = 0, colliders = 0, glowing = 0;
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (!r.name.StartsWith(prefix))
                continue;

            pieces++;
            Assert.IsNotNull(r.sharedMaterial, r.name);
            bool isLetter = r.name.Contains("Letter") || r.name.Contains("Beacon");
            Collider c = r.GetComponent<Collider>();
            if (isLetter)
            {
                Assert.IsNull(c, r.name + " must not have a collider");
                glowing++;
            }

            if (c != null)
                colliders++;
        }

        Assert.GreaterOrEqual(pieces, 35, sceneName + " " + site + " explosives dump");
        Assert.GreaterOrEqual(colliders, 16, "the crates, barrels and TNT are solid cover");
        Assert.GreaterOrEqual(glowing, 8, "the glowing letter and beacon");

        if (expectLights)
        {
            int lights = 0;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.name.StartsWith(prefix))
                    lights++;
            }

            Assert.AreEqual(2, lights, "letter light and cache light");
        }
    }

    [UnityTest]
    public IEnumerator BazaarScene_HasBothExplosivesDumps()
    {
        yield return CheckScenePieces(BazaarLayout.ScenePath, BazaarLayout.SceneName, 'A', true);
        yield return CheckScenePieces(BazaarLayout.ScenePath, BazaarLayout.SceneName, 'B', true);
    }

    [UnityTest]
    public IEnumerator DomeScene_HasBothExplosivesDumps()
    {
        yield return CheckScenePieces(DomeLayout.ScenePath, DomeLayout.SceneName, 'A', true);
        yield return CheckScenePieces(DomeLayout.ScenePath, DomeLayout.SceneName, 'B', true);
    }
}
