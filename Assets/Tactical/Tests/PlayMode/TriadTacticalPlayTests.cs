using System.Collections;
using System.Collections.Generic;
using FpsMaps.Triad;
using FpsTactical;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Triad as a tactical map: zones, spawns and waypoints exist, every side can walk to both sites, and bots plant.</summary>
public class TriadTacticalPlayTests
{
    private PlayerHealth player;
    private TacticalMatch match;
    private readonly List<Vector3> corners = new List<Vector3>();

    private IEnumerator Boot()
    {
#if UNITY_EDITOR
        var sceneAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(TriadLayout.ScenePath);
        if (sceneAsset == null)
            Assert.Ignore("Triad scene not generated yet. Run Tools/Maps/Build Triad.");

        var loading = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            TriadLayout.ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (!loading.isDone)
            yield return null;
#else
        SceneManager.LoadScene(TriadLayout.SceneName, LoadSceneMode.Single);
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
        Assert.IsTrue(match.Begin(), "Triad should provide plant zones and spawns");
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
    public IEnumerator Triad_ProvidesATacticalLayout()
    {
        yield return Boot();

        Assert.AreEqual(2, match.PlantZones.Count);
        Assert.AreEqual("A", match.PlantZones[0].ZoneSite);
        Assert.AreEqual("B", match.PlantZones[1].ZoneSite);
        Assert.GreaterOrEqual(match.SpawnsOf(CombatTeam.Attackers).Count, 5);
        Assert.GreaterOrEqual(match.SpawnsOf(CombatTeam.Defenders).Count, 5);
        Assert.GreaterOrEqual(BotWaypoint.All.Count, 60);

        foreach (Transform spawn in match.SpawnsOf(CombatTeam.Attackers))
            Assert.Less(spawn.position.z, -47f, spawn.name + " is in the south yard");
        foreach (Transform spawn in match.SpawnsOf(CombatTeam.Defenders))
            Assert.Greater(spawn.position.z, 47f, spawn.name + " is in the north yard");

        Assert.Less(player.transform.position.z, -47f, "the player starts with the attackers in the south yard");
    }

    [UnityTest]
    public IEnumerator EverySpawn_WalksToBothSites_WithComparableDistances()
    {
        yield return Boot();

        foreach (CombatTeam side in new[] { CombatTeam.Attackers, CombatTeam.Defenders })
        {
            float sumA = 0f, sumB = 0f;
            IReadOnlyList<Transform> spawns = match.SpawnsOf(side);
            foreach (Transform spawn in spawns)
            {
                float toA = PathLength(spawn.position, Centre(match.ZoneBySite("A")), out bool completeA);
                float toB = PathLength(spawn.position, Centre(match.ZoneBySite("B")), out bool completeB);
                Assert.IsTrue(completeA, spawn.name + " should reach site A");
                Assert.IsTrue(completeB, spawn.name + " should reach site B");
                Assert.Less(toA, 200f, spawn.name);
                Assert.Less(toB, 200f, spawn.name);
                sumA += toA;
                sumB += toB;
            }

            Assert.AreEqual(sumA, sumB, Mathf.Max(sumA, sumB) * 0.1f, side + " should be about as far from A as from B on average");
        }

        Transform center = match.SpawnsOf(CombatTeam.Attackers)[0];
        float a = PathLength(center.position, Centre(match.ZoneBySite("A")), out _);
        float b = PathLength(center.position, Centre(match.ZoneBySite("B")), out _);
        Assert.Greater(Mathf.Min(a, b), 60f, "the attacker yard is far from both sites");
    }

    [UnityTest]
    public IEnumerator Yards_StayConnected_ThroughEveryLane()
    {
        yield return Boot();
        Transform attackSpawn = match.SpawnsOf(CombatTeam.Attackers)[0];
        Transform defendSpawn = match.SpawnsOf(CombatTeam.Defenders)[0];

        float through = PathLength(attackSpawn.position, defendSpawn.position, out bool complete);
        Assert.IsTrue(complete, "the yards should connect");
        Assert.Greater(through, 100f);
        Assert.Less(through, 190f, "the straight way through the middle lane stays short");

        foreach (float lane in TriadLayout.LaneCenters)
        {
            PathLength(attackSpawn.position, new Vector3(lane, 0.05f, 0f), out complete);
            Assert.IsTrue(complete, "lane at x=" + lane + " should be reachable from the south yard");
        }
    }

    [UnityTest]
    public IEnumerator NamedRoutes_AreWalkable()
    {
        yield return Boot();
        TriadLayoutData data = TriadLayout.Create();
        foreach (RouteSpec route in data.Routes)
        {
            Vector3 previous = route.Start;
            foreach (Vector3 point in route.Points)
            {
                PathLength(previous, point, out bool complete);
                Assert.IsTrue(complete, route.Name + " from " + previous + " to " + point + " should be walkable");
                previous = point;
            }
        }
    }

    [UnityTest]
    public IEnumerator SiteRoofs_AreReachable_AndOverlookThePlantSpot()
    {
        yield return Boot();
        TriadLayoutData data = TriadLayout.Create();
        foreach (string site in new[] { "A", "B" })
        {
            WaypointSpec roof = data.Waypoints.Find(w => w.Name == "Site" + site + "_Roof");
            PathLength(match.SpawnsOf(CombatTeam.Attackers)[0].position, roof.Position, out bool complete);
            Assert.IsTrue(complete, "the roof overlook of site " + site + " should be reachable");

            ITacticalZone zone = match.ZoneBySite(site);
            Vector3 eye = roof.Position + Vector3.up * 1.6f;
            Vector3 target = Centre(zone) + Vector3.up * 1f;
            bool blocked = Physics.Linecast(eye, target, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.distance < Vector3.Distance(eye, target) - 0.5f;
            Assert.IsFalse(blocked, "the roof should overlook the plant spot (blocked by " + (blocked ? hit.collider.name : null) + ")");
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
    public IEnumerator Bots_CarryTheBombToASite_AndPlantItWithoutThePlayer()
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
