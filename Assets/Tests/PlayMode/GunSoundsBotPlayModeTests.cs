using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>A bot's shot is a 3D sound at the bot, loud far away for a plain gun and only heard close by when suppressed.</summary>
public class GunSoundsBotPlayModeTests
{
    private readonly List<GameObject> created = new List<GameObject>();
    private GameObject playerObject;
    private BotManager manager;
    private WeaponConfig weapon;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        Scene leftover = SceneManager.GetActiveScene();
        if (System.Array.IndexOf(BotMapPlayModeTests.Maps, leftover.name) >= 0)
        {
            Scene arena = SceneManager.CreateScene("GunSoundArena");
            SceneManager.SetActiveScene(arena);
            yield return SceneManager.UnloadSceneAsync(leftover);
        }

        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "GunSoundGround";
        ground.transform.position = new Vector3(0f, -0.5f, 0f);
        ground.transform.localScale = new Vector3(120f, 1f, 120f);
        created.Add(ground);

        playerObject = new GameObject("GunSoundPlayer");
        playerObject.transform.position = new Vector3(0f, 0.05f, -20f);
        var controller = playerObject.AddComponent<CharacterController>();
        controller.height = 2f;
        controller.radius = 0.4f;
        controller.center = new Vector3(0f, 1f, 0f);
        playerObject.AddComponent<PlayerHealth>();
        created.Add(playerObject);

        weapon = BotGun.CreateFallbackConfig();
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
        PlayerPrefs.DeleteKey(GunSounds.VolumeKey);
        GunSounds.ReloadVolume();
        GunSounds.ClearCache();

        BotSettings s = manager.Settings;
        s.reactionTime = 0.1f;
        s.aimErrorDegrees = 0.5f;
        s.aimErrorWhileMoving = 0f;
        s.aimErrorPerTargetSpeed = 0f;
        s.aimTurnSpeed = 720f;
        s.damageMultiplier = 0.1f;
        s.strafe = false;
        s.useCover = false;
    }

    [TearDown]
    public void TearDown()
    {
        foreach (BotController bot in new List<BotController>(BotController.All))
        {
            if (bot != null)
                Object.DestroyImmediate(bot.gameObject);
        }

        if (manager != null)
            Object.DestroyImmediate(manager.gameObject);
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null)
                Object.DestroyImmediate(created[i]);
        }

        created.Clear();
        if (weapon != null)
            Object.DestroyImmediate(weapon);
        BotNavigation.Reset();
        WeaponAttachments.ClearCache();
        GunSounds.ClearCache();
        PlayerPrefs.DeleteKey(GunSounds.VolumeKey);
        GunSounds.ReloadVolume();
        Time.timeScale = 1f;
    }

    private IEnumerator FightUntilShot(WeaponConfig config, int seed)
    {
        Vector3 spot = new Vector3(0f, 0f, -5f);
        Vector3 toPlayer = playerObject.transform.position - spot;
        toPlayer.y = 0f;
        BotController bot = BotController.Create("SoundBot", spot, Quaternion.LookRotation(toPlayer), manager.Settings, config, Color.red, seed);
        yield return null;

        float deadline = Time.realtimeSinceStartup + 8f;
        while (bot.ShotsFired == 0 && Time.realtimeSinceStartup < deadline)
            yield return null;

        Assert.Greater(bot.ShotsFired, 0, "the bot opened fire");
        Assert.Greater(GunSounds.ShotCount, 0);
        Assert.IsTrue(GunSounds.LastShot.spatial);
        Assert.Less(Vector3.Distance(GunSounds.LastShot.position, bot.transform.position + Vector3.up * 1.4f), 3f,
            "the sound comes from the bot");
    }

    [UnityTest]
    public IEnumerator BotShot_IsA3DSoundThatCarriesFar()
    {
        yield return FightUntilShot(weapon, 4321);
        Assert.IsFalse(GunSounds.LastShot.suppressed);
        Assert.AreEqual(GunSoundClass.Rifle, GunSounds.LastShot.soundClass);
        Assert.IsNotNull(GunSounds.LastSource);
        Assert.AreEqual(1f, GunSounds.LastSource.spatialBlend);
        Assert.Greater(GunSounds.LastSource.maxDistance, 120f);
    }

    [UnityTest]
    public IEnumerator SuppressedBotShot_IsMuffledAndOnlyHeardClose()
    {
        WeaponConfig quiet = WeaponAttachments.Apply(weapon, WeaponAttachment.Suppressor);
        yield return FightUntilShot(quiet, 4322);
        Assert.IsTrue(GunSounds.LastShot.suppressed);
        StringAssert.Contains("Suppressed", GunSounds.LastShot.clip.name);
        Assert.Less(GunSounds.LastSource.maxDistance, 80f);
    }
}
