using System.Collections;
using System.Collections.Generic;
using FpsMaps;
using FpsTactical;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Shared tactical checks for generated maps (layout, walkability with the runtime NavMesh, flanks and a bomb plant by bots).</summary>
public abstract class TacticalMapPlayTestBase
{
    protected PlayerHealth player;
    protected TacticalMatch match;
    private readonly List<Vector3> corners = new List<Vector3>();

    protected abstract string ScenePath { get; }
    protected abstract string SceneName { get; }
    protected abstract string BuildMenu { get; }
    protected abstract TacticalMapData CreateLayout();

    /// <summary>Attacker spawns have z below -YardLimit, defender spawns above +YardLimit.</summary>
    protected abstract float YardLimit { get; }

    /// <summary>Points the attacker yard must be able to reach (one per lane or route entrance).</summary>
    protected abstract Vector3[] LaneProbes { get; }

    /// <summary>Waypoint names that must be reachable and see the plant spot of the given site.</summary>
    protected abstract KeyValuePair<string, string>[] Overlooks { get; }

    protected virtual float DistanceTolerance => 0.1f;
    protected virtual float MaxYardToYard => 190f;
    protected virtual float MinYardToYard => 100f;
    protected virtual float MinSiteDistance => 60f;
    protected virtual int MinWaypoints => 60;

    protected IEnumerator Boot()
    {
#if UNITY_EDITOR
        var sceneAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(ScenePath);
        if (sceneAsset == null)
            Assert.Ignore(SceneName + " scene not generated yet. Run " + BuildMenu + ".");

        var loading = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        while (!loading.isDone)
            yield return null;
#else
        SceneManager.LoadScene(SceneName, LoadSceneMode.Single);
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
        Assert.IsTrue(match.Begin(), SceneName + " should provide plant zones and spawns");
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

    protected float PathLength(Vector3 from, Vector3 to, out bool complete)
    {
        if (!BotNavigation.TryCalculatePath(from, to, corners, out complete))
            return float.MaxValue;
        return TacticalRoutePlanner.PathLength(corners);
    }

    protected static Vector3 Centre(ITacticalZone zone)
    {
        Bounds b = zone.ZoneBounds;
        return new Vector3(b.center.x, b.min.y + 0.05f, b.center.z);
    }

    [UnityTest]
    public IEnumerator Map_ProvidesATacticalLayout()
    {
        yield return Boot();

        Assert.AreEqual(2, match.PlantZones.Count);
        Assert.AreEqual("A", match.PlantZones[0].ZoneSite);
        Assert.AreEqual("B", match.PlantZones[1].ZoneSite);
        Assert.GreaterOrEqual(match.SpawnsOf(CombatTeam.Attackers).Count, 5);
        Assert.GreaterOrEqual(match.SpawnsOf(CombatTeam.Defenders).Count, 5);
        Assert.GreaterOrEqual(BotWaypoint.All.Count, MinWaypoints);

        foreach (Transform spawn in match.SpawnsOf(CombatTeam.Attackers))
            Assert.Less(spawn.position.z, -YardLimit, spawn.name + " is in the attacker yard");
        foreach (Transform spawn in match.SpawnsOf(CombatTeam.Defenders))
            Assert.Greater(spawn.position.z, YardLimit, spawn.name + " is in the defender yard");

        Assert.Less(player.transform.position.z, -YardLimit, "the player starts with the attackers");
    }

    [UnityTest]
    public IEnumerator EverySpawn_WalksToBothSites_WithComparableDistances()
    {
        yield return Boot();

        foreach (CombatTeam side in new[] { CombatTeam.Attackers, CombatTeam.Defenders })
        {
            float sumA = 0f, sumB = 0f;
            foreach (Transform spawn in match.SpawnsOf(side))
            {
                float toA = PathLength(spawn.position, Centre(match.ZoneBySite("A")), out bool completeA);
                float toB = PathLength(spawn.position, Centre(match.ZoneBySite("B")), out bool completeB);
                Assert.IsTrue(completeA, spawn.name + " should reach site A");
                Assert.IsTrue(completeB, spawn.name + " should reach site B");
                Assert.Less(toA, 220f, spawn.name);
                Assert.Less(toB, 220f, spawn.name);
                sumA += toA;
                sumB += toB;
            }

            Assert.AreEqual(sumA, sumB, Mathf.Max(sumA, sumB) * DistanceTolerance, side + " should be about as far from A as from B on average");
        }

        Transform start = match.SpawnsOf(CombatTeam.Attackers)[0];
        float a = PathLength(start.position, Centre(match.ZoneBySite("A")), out _);
        float b = PathLength(start.position, Centre(match.ZoneBySite("B")), out _);
        Assert.Greater(Mathf.Min(a, b), MinSiteDistance, "the attacker yard is far from both sites");
    }

    [UnityTest]
    public IEnumerator Yards_StayConnected_ThroughEveryRoute()
    {
        yield return Boot();
        Transform attackSpawn = match.SpawnsOf(CombatTeam.Attackers)[0];
        Transform defendSpawn = match.SpawnsOf(CombatTeam.Defenders)[0];

        float through = PathLength(attackSpawn.position, defendSpawn.position, out bool complete);
        Assert.IsTrue(complete, "the yards should connect");
        Assert.Greater(through, MinYardToYard);
        Assert.Less(through, MaxYardToYard, "the shortest way through stays short");

        foreach (Vector3 probe in LaneProbes)
        {
            PathLength(attackSpawn.position, probe, out complete);
            Assert.IsTrue(complete, "route entrance at " + probe + " should be reachable from the attacker yard");
        }
    }

    [UnityTest]
    public IEnumerator NamedRoutes_AreWalkable()
    {
        yield return Boot();
        TacticalMapData data = CreateLayout();
        foreach (MapRoute route in data.Routes)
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
    public IEnumerator Overlooks_AreReachable_AndSeeThePlantSpot()
    {
        yield return Boot();
        TacticalMapData data = CreateLayout();
        foreach (KeyValuePair<string, string> overlook in Overlooks)
        {
            MapWaypoint wp = data.FindWaypoint(overlook.Key);
            Assert.IsNotNull(wp, overlook.Key);
            PathLength(match.SpawnsOf(CombatTeam.Attackers)[0].position, wp.Position, out bool complete);
            Assert.IsTrue(complete, overlook.Key + " should be reachable");

            ITacticalZone zone = match.ZoneBySite(overlook.Value);
            Vector3 eye = wp.Position + Vector3.up * 1.6f;
            Vector3 target = Centre(zone) + Vector3.up * 1f;
            bool blocked = Physics.Linecast(eye, target, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.distance < Vector3.Distance(eye, target) - 0.5f;
            Assert.IsFalse(blocked, overlook.Key + " should overlook site " + overlook.Value + " (blocked by " + (blocked ? hit.collider.name : null) + ")");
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
