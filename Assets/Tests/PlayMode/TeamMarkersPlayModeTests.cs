using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class TeamMarkersPlayModeTests
{
    private readonly List<GameObject> created = new List<GameObject>();
    private PlayerHealth playerHealth;
    private BotManager manager;
    private Camera camera;
    private TeamMarkers markers;
    private GameObject wall;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Scene leftover = SceneManager.GetActiveScene();
        if (System.Array.IndexOf(BotMapPlayModeTests.Maps, leftover.name) >= 0)
        {
            Scene arena = SceneManager.CreateScene("TeamMarkerArena");
            SceneManager.SetActiveScene(arena);
            yield return SceneManager.UnloadSceneAsync(leftover);
        }

        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.transform.position = new Vector3(0f, -0.5f, 0f);
        ground.transform.localScale = new Vector3(200f, 1f, 200f);
        created.Add(ground);

        var playerObject = new GameObject("TeamMarkerPlayer");
        playerObject.transform.position = new Vector3(0f, 0.05f, -20f);
        var controller = playerObject.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.4f;
        controller.center = new Vector3(0f, 1f, 0f);
        playerHealth = playerObject.AddComponent<PlayerHealth>();
        playerHealth.Team = CombatTeam.Attackers;
        created.Add(playerObject);

        var cameraObject = new GameObject("TeamMarkerCamera");
        cameraObject.tag = "MainCamera";
        camera = cameraObject.AddComponent<Camera>();
        cameraObject.transform.position = new Vector3(0f, 1.6f, -20f);
        cameraObject.transform.rotation = Quaternion.identity;
        created.Add(cameraObject);

        manager = BotManager.Create();
        manager.AutoSpawnCount = 0;
        manager.KeysEnabled = false;
        float timeout = 10f;
        while (!manager.IsReady && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        markers = TeamMarkers.Instance;
        if (markers == null)
        {
            var go = new GameObject("TeamMarkersTest");
            created.Add(go);
            markers = go.AddComponent<TeamMarkers>();
        }

        yield return null;
    }

    [TearDown]
    public void TearDown()
    {
        var bots = new List<BotController>(BotController.All);
        for (int i = 0; i < bots.Count; i++)
        {
            if (bots[i] != null)
                Object.DestroyImmediate(bots[i].gameObject);
        }

        if (manager != null)
            Object.DestroyImmediate(manager.gameObject);
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null)
                Object.DestroyImmediate(created[i]);
        }

        created.Clear();
    }

    private BotController Spawn(CombatTeam team, float x, float z)
    {
        BotController bot = manager.SpawnTeamBot(team, new Vector3(x, 0f, z), 0f);
        bot.Frozen = true;
        return bot;
    }

    private TeamMarkerEntry EntryFor(BotController bot)
    {
        foreach (TeamMarkerEntry entry in markers.Entries)
        {
            if (entry.bot == bot)
                return entry;
        }

        Assert.Fail("no marker entry for " + bot.name);
        return default;
    }

    [UnityTest]
    public IEnumerator Teammate_IsMarkedFriendlyAndShowsThroughAWall()
    {
        BotController friend = Spawn(CombatTeam.Attackers, 0f, 10f);
        wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = new Vector3(0f, 2f, 0f);
        wall.transform.localScale = new Vector3(30f, 6f, 1f);
        created.Add(wall);
        Physics.SyncTransforms();
        yield return null;

        markers.Refresh(camera, playerHealth);
        TeamMarkerEntry entry = EntryFor(friend);

        Assert.AreEqual(TeamRelation.Friendly, entry.relation);
        Assert.IsTrue(entry.occluded, "the wall blocks the line of sight");
        Assert.IsTrue(entry.onScreen);
        Assert.IsTrue(entry.drawn, "teammates stay marked through walls");
        Assert.AreEqual(30f, entry.distance, 1f);
    }

    [UnityTest]
    public IEnumerator Enemy_IsHiddenBehindAWallAndSubtleWhenSeen()
    {
        BotController enemy = Spawn(CombatTeam.Defenders, 0f, 10f);
        wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.transform.position = new Vector3(0f, 2f, -5f);
        wall.transform.localScale = new Vector3(30f, 6f, 1f);
        created.Add(wall);
        Physics.SyncTransforms();
        yield return null;

        markers.Refresh(camera, playerHealth);
        TeamMarkerEntry hidden = EntryFor(enemy);
        Assert.AreEqual(TeamRelation.Enemy, hidden.relation);
        Assert.IsTrue(hidden.occluded);
        Assert.IsFalse(hidden.drawn, "no wall hack on enemies");

        Object.DestroyImmediate(wall);
        Physics.SyncTransforms();
        yield return null;

        markers.Refresh(camera, playerHealth);
        TeamMarkerEntry seen = EntryFor(enemy);
        Assert.IsFalse(seen.occluded);
        Assert.IsTrue(seen.drawn);
        Assert.LessOrEqual(seen.alpha, 0.6f, "enemy markers are subtle");
    }

    [UnityTest]
    public IEnumerator Markers_FollowTheViewersSide_AndSameTeamBotsNeverReadAsEnemies()
    {
        BotController ally = Spawn(CombatTeam.Defenders, -4f, 10f);
        BotController foe = Spawn(CombatTeam.Attackers, 4f, 10f);
        yield return null;

        playerHealth.Team = CombatTeam.Defenders;
        markers.Refresh(camera, playerHealth);
        Assert.AreEqual(TeamRelation.Friendly, EntryFor(ally).relation);
        Assert.AreEqual(TeamRelation.Enemy, EntryFor(foe).relation);
        Assert.IsTrue(markers.TryGetTint(ally, out TeamRelation allyTint));
        Assert.AreEqual(TeamRelation.Friendly, allyTint);
        Assert.IsTrue(markers.TryGetTint(foe, out TeamRelation foeTint));
        Assert.AreEqual(TeamRelation.Enemy, foeTint);
        Assert.IsFalse(CombatTeams.AreEnemies(ally.Team, playerHealth.Team));

        playerHealth.Team = CombatTeam.Attackers;
        markers.Refresh(camera, playerHealth);
        Assert.AreEqual(TeamRelation.Enemy, EntryFor(ally).relation, "sides swapped, so did the markers");
        Assert.AreEqual(TeamRelation.Friendly, EntryFor(foe).relation);
        markers.TryGetTint(ally, out allyTint);
        Assert.AreEqual(TeamRelation.Enemy, allyTint, "suits follow the swap");
    }

    [UnityTest]
    public IEnumerator NoTeamNoMarkers_AndDeadBotsAreSkipped()
    {
        BotController ally = Spawn(CombatTeam.Attackers, 0f, 10f);
        yield return null;

        playerHealth.Team = CombatTeam.None;
        markers.Refresh(camera, playerHealth);
        Assert.AreEqual(0, markers.Entries.Count, "practice bots are not on any team");

        playerHealth.Team = CombatTeam.Attackers;
        markers.Refresh(camera, playerHealth);
        Assert.AreEqual(1, markers.Entries.Count);

        ally.TakeDamage(10000f, Vector3.forward, false);
        yield return null;
        markers.Refresh(camera, playerHealth);
        Assert.AreEqual(0, markers.Entries.Count, "a dead teammate loses its marker");
    }

    [UnityTest]
    public IEnumerator DistantTeammateGetsASmallerMarkerThanANearOne()
    {
        BotController near = Spawn(CombatTeam.Attackers, -2f, -10f);
        BotController far = Spawn(CombatTeam.Attackers, 2f, 60f);
        yield return null;

        markers.Refresh(camera, playerHealth);
        Assert.Greater(EntryFor(near).scale, EntryFor(far).scale);
        Assert.IsTrue(EntryFor(far).drawn);
    }
}
