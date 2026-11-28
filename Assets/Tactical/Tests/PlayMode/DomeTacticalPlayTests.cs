using System.Collections;
using System.Collections.Generic;
using FpsMaps.Dome;
using FpsTactical;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>The Dome as a tactical map: zones, spawns and waypoints exist, every side can walk to both sites, and bots plant.</summary>
public class DomeTacticalPlayTests
{
    private PlayerHealth player;
    private TacticalMatch match;
    private readonly List<Vector3> corners = new List<Vector3>();

    private IEnumerator Boot()
    {
#if UNITY_EDITOR
        var sceneAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(DomeLayout.ScenePath);
        if (sceneAsset == null)
            Assert.Ignore("Dome scene not generated yet. Run Tools/Maps/Build Dome.");

        var loading = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            DomeLayout.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (!loading.isDone)
            yield return null;
#else
        SceneManager.LoadScene(DomeLayout.SceneName, LoadSceneMode.Single);
        yield return null;
#endif
        yield return null;

        BotManager manager = BotManager.Create();
        manager.AutoSpawnCount = 0;
        manager.KeysEnabled = false;
        float wait = 30f;
        while ((!manager.IsReady || !BotNavigation.IsReady) && wait > 0f)
        {
            wait -= Time.deltaTime;
            yield return null;
        }

        Assert.IsTrue(manager.IsReady, "bot manager should be ready");

        match = TacticalMatch.Create(new TacticalRules { roundSeconds = 900f });
        match.AutoStart = false;
        match.AutoRestart = false;
        match.ManualClock = true;
        match.ActionInput = () => false;
        match.Seed(7);
        Assert.IsTrue(match.Begin(), "the Dome should provide plant zones and spawns");
        yield return null;

        player = match.Player;
        Assume.That(BotNavigation.Mode, Is.EqualTo(BotNavMode.NavMesh), "route checks need the runtime NavMesh");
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

    private float PathLength(Vector3 from, Vector3 to, out bool complete)
    {
        if (!BotNavigation.TryCalculatePath(from, to, corners, out complete))
            return float.MaxValue;
        return TacticalRoutePlanner.PathLength(corners);
    }

    private static Vector3 Centre(ITacticalZone zone)
    {
        Bounds b = zone.ZoneBounds;
        return new Vector3(b.center.x, b.min.y + 0.05f, b.center.z);
    }

    [UnityTest]
    public IEnumerator Dome_ProvidesATacticalLayout()
    {
        yield return Boot();

        Assert.AreEqual(2, match.PlantZones.Count);
        Assert.AreEqual("A", match.PlantZones[0].ZoneSite);
        Assert.AreEqual("B", match.PlantZones[1].ZoneSite);
        Assert.GreaterOrEqual(match.SpawnsOf(CombatTeam.Attackers).Count, 5);
        Assert.GreaterOrEqual(match.SpawnsOf(CombatTeam.Defenders).Count, 5);
        Assert.GreaterOrEqual(BotWaypoint.All.Count, 40);

        foreach (Transform spawn in match.SpawnsOf(CombatTeam.Attackers))
            Assert.Less(spawn.position.z, -50f, spawn.name + " is in the south yard");
        foreach (Transform spawn in match.SpawnsOf(CombatTeam.Defenders))
            Assert.Greater(spawn.position.z, 50f, spawn.name + " is in the north yard");

        Assert.Less(player.transform.position.z, -50f, "the player starts with the attackers in the south yard");
    }

    [UnityTest]
    public IEnumerator EverySpawn_WalksToBothSites_WithComparableDistances()
    {
        yield return Boot();

        foreach (CombatTeam side in new[] { CombatTeam.Attackers, CombatTeam.Defenders })
        {
            foreach (Transform spawn in match.SpawnsOf(side))
            {
                float toA = PathLength(spawn.position, Centre(match.ZoneBySite("A")), out bool completeA);
                float toB = PathLength(spawn.position, Centre(match.ZoneBySite("B")), out bool completeB);
                Assert.IsTrue(completeA, spawn.name + " should reach site A");
                Assert.IsTrue(completeB, spawn.name + " should reach site B");
                Assert.Greater(toA, 60f, spawn.name + " is far from site A");
                Assert.Greater(toB, 60f, spawn.name + " is far from site B");
                Assert.Less(toA, 200f, spawn.name);
                Assert.Less(toB, 200f, spawn.name);
                Assert.AreEqual(toA, toB, Mathf.Max(toA, toB) * 0.15f, spawn.name + " should be similarly far from both sites");
            }
        }
    }

    [UnityTest]
    public IEnumerator Interior_StaysConnectedToTheYards()
    {
        yield return Boot();
        Transform attackSpawn = match.SpawnsOf(CombatTeam.Attackers)[0];
        Transform defendSpawn = match.SpawnsOf(CombatTeam.Defenders)[0];

        float throughDome = PathLength(attackSpawn.position, defendSpawn.position, out bool complete);
        Assert.IsTrue(complete, "the yards should connect");
        Assert.Greater(throughDome, 120f);
        Assert.Less(throughDome, 190f, "the straight way through the gates and the dome stays short");

        PathLength(attackSpawn.position, new Vector3(7f, 0f, 0f), out complete);
        Assert.IsTrue(complete, "the dome floor around the core should be reachable from the south yard");
        PathLength(attackSpawn.position, DomeLayout.Direction(60f) * DomeLayout.CatwalkRadius + Vector3.up * DomeLayout.CatwalkTopY, out complete);
        Assert.IsTrue(complete, "the ring catwalk should be reachable");
    }

    [UnityTest]
    public IEnumerator NamedRoutes_AreWalkable_AndStayCloseToTheirLines()
    {
        yield return Boot();
        DomeTacticalData data = DomeTacticalLayout.Create();
        foreach (DomeRouteSpec route in data.Routes)
        {
            for (int i = 1; i < route.Points.Length; i++)
            {
                float straight = Vector3.Distance(route.Points[i - 1], route.Points[i]);
                float walked = PathLength(route.Points[i - 1], route.Points[i], out bool complete);
                Assert.IsTrue(complete, route.Name + " segment " + i + " should be walkable");
                Assert.LessOrEqual(walked, straight * 1.3f + 3f, route.Name + " segment " + i + " should not need a detour");
            }
        }
    }

    [UnityTest]
    public IEnumerator HeavenDecks_AreReachable_AndSeeTheSite()
    {
        yield return Boot();
        foreach (string site in new[] { "A", "B" })
        {
            Vector3 deck = new Vector3(site == "A" ? 66f : -66f, DomeTacticalLayout.DeckTop, 33f);
            PathLength(new Vector3(site == "A" ? 56f : -56f, 0f, 24f), deck, out bool complete);
            Assert.IsTrue(complete, "heaven of site " + site + " should be reachable by the ramp");

            ITacticalZone zone = match.ZoneBySite(site);
            Vector3 eye = deck + Vector3.up * 1.6f;
            Vector3 target = Centre(zone) + Vector3.up * 1f;
            bool blocked = Physics.Linecast(eye, target, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.distance < Vector3.Distance(eye, target) - 0.5f;
            Assert.IsFalse(blocked, "heaven should overlook the plant spot (blocked by " + (blocked ? hit.collider.name : null) + ")");
        }
    }

    [UnityTest]
    public IEnumerator Attackers_CanFlankEachSite_ByAnAlternateWaypoint()
    {
        yield return Boot();
        Vector3 start = match.SpawnsOf(CombatTeam.Attackers)[0].position;
        var waypoints = new List<Vector3>();
        foreach (BotWaypoint w in BotWaypoint.All)
            waypoints.Add(w.transform.position);

        foreach (string site in new[] { "A", "B" })
        {
            Vector3 goal = Centre(match.ZoneBySite(site));
            int pick = TacticalRoutePlanner.PickFlank(start, goal, waypoints, (a, b) => PathLength(a, b, out _), 0, new System.Random(3));
            Assert.GreaterOrEqual(pick, 0, "site " + site + " should have an alternate route for a flanker");
        }
    }

    [UnityTest]
    [Timeout(240000)]
    public IEnumerator Bots_CarryTheBombAcrossTheDome_AndPlantItWithoutThePlayer()
    {
        yield return Boot();
        match.ManualClock = false;
        match.Model.SkipFreeze();
        match.Step(0.01f);
        Assert.AreEqual(TacticalPhase.Live, match.Model.Phase);

        player.TakeDamage(9999f, player.transform.position + Vector3.forward);
        foreach (BotController bot in match.BotsOf(1))
            bot.Frozen = true;
        foreach (BotController bot in match.BotsOf(1))
            bot.transform.position = new Vector3(2000f, 0f, 2000f);
        Assert.IsNotNull(match.CarrierBot, "with the player down a bot must carry the bomb");

        Time.timeScale = 4f;
        float limit = 100f;
        while (match.Model.Bomb.State == BombState.Carried && limit > 0f && match.Model.Phase == TacticalPhase.Live)
        {
            limit -= Time.unscaledDeltaTime;
            yield return null;
        }

        Time.timeScale = 1f;
        BotController carrier = match.CarrierBot;
        string diagnostics = carrier == null ? "no carrier" : string.Format(
            "carrier {0} at {1} objective {2} phase {3} remaining {4:F1}",
            carrier.name, carrier.transform.position, carrier.HasObjective, match.Model.Phase, match.Model.PhaseRemaining);
        Assert.AreEqual(BombState.Planted, match.Model.Bomb.State, "attacking bots should plant: " + diagnostics);
    }
}
