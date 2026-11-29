using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class BotVarietyPlayModeTests
{
    private readonly List<GameObject> created = new List<GameObject>();
    private PlayerHealth playerHealth;
    private BotManager manager;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Scene leftover = SceneManager.GetActiveScene();
        if (System.Array.IndexOf(BotMapPlayModeTests.Maps, leftover.name) >= 0)
        {
            Scene arena = SceneManager.CreateScene("BotVarietyArena");
            SceneManager.SetActiveScene(arena);
            yield return SceneManager.UnloadSceneAsync(leftover);
        }

        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.transform.position = new Vector3(0f, -0.5f, 0f);
        ground.transform.localScale = new Vector3(200f, 1f, 200f);
        created.Add(ground);

        var playerObject = new GameObject("BotVarietyPlayer");
        playerObject.transform.position = new Vector3(0f, 0.05f, -20f);
        var controller = playerObject.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.4f;
        controller.center = new Vector3(0f, 1f, 0f);
        playerHealth = playerObject.AddComponent<PlayerHealth>();
        created.Add(playerObject);

        manager = BotManager.Create();
        manager.AutoSpawnCount = 0;
        manager.KeysEnabled = false;
        manager.StartDifficulty = BotDifficulty.Normal;
        float timeout = 10f;
        while (!manager.IsReady && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        Assert.That(manager.IsReady, Is.True);
    }

    [TearDown]
    public void TearDown()
    {
        ClearBots();
        if (manager != null)
            Object.DestroyImmediate(manager.gameObject);
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null)
                Object.DestroyImmediate(created[i]);
        }

        created.Clear();
    }

    private static void ClearBots()
    {
        var bots = new List<BotController>(BotController.All);
        for (int i = 0; i < bots.Count; i++)
        {
            if (bots[i] != null)
                Object.DestroyImmediate(bots[i].gameObject);
        }
    }

    private List<BotController> SpawnSquad(int count)
    {
        var bots = new List<BotController>();
        for (int i = 0; i < count; i++)
        {
            BotController bot = manager.SpawnTeamBot(CombatTeam.None, new Vector3(-30f + i * 5f, 0f, 30f), 0f);
            bot.Frozen = true;
            bots.Add(bot);
        }

        return bots;
    }

    private static string Describe(BotController bot)
    {
        return bot.Loadout.Class + "|" + bot.Loadout.Primary.weaponName + "|" + (bot.Loadout.Secondary != null ? bot.Loadout.Secondary.weaponName : "-") + "|" + bot.Body.ActiveLookId;
    }

    [UnityTest]
    public IEnumerator Bots_AreDealtDifferentClassesWeaponsAndLooks()
    {
        manager.LoadoutSeed = 2024;
        List<BotController> bots = SpawnSquad(24);
        yield return null;

        var classes = new HashSet<BotClass>();
        var looks = new HashSet<string>();
        var primaries = new HashSet<string>();
        var secondaries = new HashSet<string>();
        foreach (BotController bot in bots)
        {
            Assert.IsNotNull(bot.Loadout, bot.name + " has a loadout");
            classes.Add(bot.Loadout.Class);
            looks.Add(bot.Body.ActiveLookId);
            primaries.Add(bot.Gun.Config.weaponName);
            Assert.AreSame(bot.Loadout.Primary, bot.PrimaryGun.Config);
            Assert.IsNotNull(bot.SecondaryGun, "sidearm carried");
            secondaries.Add(bot.SecondaryGun.Config.weaponName);
            Assert.AreEqual(bot.Loadout.Look, bot.Body.ActiveLookId, "the body wears the rolled look");
        }

        Assert.GreaterOrEqual(classes.Count, 3, "classes: " + string.Join(",", classes));
        Assert.AreEqual(3, looks.Count, "looks: " + string.Join(",", looks));
        Assert.GreaterOrEqual(primaries.Count, 4, "primaries: " + string.Join(",", primaries));
        Assert.GreaterOrEqual(secondaries.Count, 2, "secondaries: " + string.Join(",", secondaries));
    }

    [UnityTest]
    public IEnumerator FixedSeed_RepeatsTheSameSquad()
    {
        manager.LoadoutSeed = 77;
        var first = new List<string>();
        foreach (BotController bot in SpawnSquad(8))
            first.Add(Describe(bot));
        yield return null;
        ClearBots();
        yield return null;

        manager.LoadoutSeed = 77;
        var second = new List<string>();
        foreach (BotController bot in SpawnSquad(8))
            second.Add(Describe(bot));

        CollectionAssert.AreEqual(first, second);

        manager.LoadoutSeed = 78;
        ClearBots();
        yield return null;
        var third = new List<string>();
        foreach (BotController bot in SpawnSquad(8))
            third.Add(Describe(bot));
        CollectionAssert.AreNotEqual(first, third, "another seed deals another squad");
    }

    [UnityTest]
    public IEnumerator Roles_BiasTacticalSquads()
    {
        manager.LoadoutSeed = 5;
        int anchorSnipers = 0, entrySnipers = 0;
        for (int i = 0; i < 40; i++)
        {
            if (manager.RollLoadout(BotRoleHint.Anchor).Class == BotClass.Sniper) anchorSnipers++;
            if (manager.RollLoadout(BotRoleHint.Entry).Class == BotClass.Sniper) entrySnipers++;
        }

        Assert.Greater(anchorSnipers, entrySnipers);
        yield return null;
    }

    private BotController SpawnArmed(string primaryToken, string secondaryToken, Vector3 position)
    {
        WeaponConfig primary = manager.ResolveWeapon(primaryToken);
        WeaponConfig secondary = manager.ResolveWeapon(secondaryToken);
        Assert.IsNotNull(primary, primaryToken);
        Assert.IsNotNull(secondary, secondaryToken);
        var loadout = new BotLoadout
        {
            Class = BotClass.Assault,
            Primary = primary,
            Secondary = secondary,
            Look = CharacterLooks.Soldier
        };
        BotController bot = BotController.Create("ArmedBot", position, Quaternion.LookRotation(Vector3.back), manager.Settings, primary, Color.gray, 1, loadout);
        created.Add(bot.gameObject);
        return bot;
    }

    [UnityTest]
    public IEnumerator EmptyPrimary_SwitchesToTheSidearmAndBackAfterRespawn()
    {
        BotController bot = SpawnArmed("m4a1", "ump45", new Vector3(0f, 0f, 0f));
        playerHealth.transform.position = new Vector3(0f, 0.05f, -18f);

        float now = Time.time;
        for (int i = 0; i < bot.PrimaryGun.MagazineSize + 2; i++)
            bot.PrimaryGun.TryFire(now + i * 5f);
        Assert.IsTrue(bot.PrimaryGun.IsReloading || bot.PrimaryGun.IsEmpty);
        Assert.IsFalse(bot.UsingSecondary);

        float timeout = 6f;
        while (!bot.UsingSecondary && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        Assert.IsTrue(bot.UsingSecondary, "the bot pulled its sidearm while the rifle reloads");
        Assert.AreEqual("UMP45", bot.Gun.Config.weaponName);

        bot.Respawn(new Vector3(0f, 0f, 0f), 0f);
        Assert.IsFalse(bot.UsingSecondary, "respawn starts on the primary again");
        Assert.AreEqual(bot.PrimaryGun.MagazineSize, bot.PrimaryGun.Ammo);
    }

    [UnityTest]
    public IEnumerator SniperUpClose_PullsTheSidearm()
    {
        BotController bot = SpawnArmed("bolt", "shotgun", new Vector3(0f, 0f, 0f));
        playerHealth.transform.position = new Vector3(0f, 0.05f, -5f);

        float timeout = 6f;
        while (!bot.UsingSecondary && timeout > 0f)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        Assert.IsTrue(bot.UsingSecondary, "a bolt-action at 5 m is useless, the shotgun comes out");
    }

    [UnityTest]
    public IEnumerator SniperAtRange_KeepsTheRifle()
    {
        BotController bot = SpawnArmed("bolt", "shotgun", new Vector3(0f, 0f, 0f));
        playerHealth.transform.position = new Vector3(0f, 0.05f, -40f);

        yield return new WaitForSeconds(2f);
        Assert.IsFalse(bot.UsingSecondary);
    }
}
