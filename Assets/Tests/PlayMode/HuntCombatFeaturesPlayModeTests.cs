using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Stim cooldown, death ammo refill, Solo spawn spread on CityBlock Hunt.</summary>
public class HuntCombatFeaturesPlayModeTests
{
    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        if (!MapCatalog.IsInBuild("CityBlock"))
            Assert.Ignore("CityBlock not in Build Settings");
        yield return null;
    }

    [UnityTest]
    public IEnumerator SoloHunt_Stim_RechargesFifteenSeconds()
    {
        yield return BeginSolo();
        HuntMatch match = HuntMatch.Instance;
        Assert.IsNotNull(match.Stim);
        Assert.IsTrue(match.Stim.Active);

        PlayerHealth player = match.Player;
        player.TakeDamage(40f, player.transform.position + Vector3.forward);
        Assert.Less(player.CurrentHealth, player.MaxHealth);

        Assert.IsTrue(match.Stim.TryUse());
        Assert.AreEqual(player.MaxHealth, player.CurrentHealth, 0.01f);
        Assert.IsFalse(match.Stim.IsReady);
        Assert.Greater(match.Stim.Remaining, 14f);

        player.TakeDamage(20f, player.transform.position + Vector3.forward);
        Assert.IsFalse(match.Stim.TryUse(), "second stim blocked while recharging");

        match.Stim.Model.Step(Time.unscaledTime + HuntStimModel.RechargeSeconds + 0.05f);
        Assert.IsTrue(match.Stim.IsReady);

        Cleanup();
        yield return null;
    }

    [UnityTest]
    public IEnumerator SoloHunt_Death_RefillsAmmoAndLethal()
    {
        yield return BeginSolo();
        HuntMatch match = HuntMatch.Instance;
        PlayerHealth player = match.Player;

        WeaponSwitcher switcher = player.GetComponentInChildren<WeaponSwitcher>(true);
        Assert.IsNotNull(switcher);
        WeaponController weapon = switcher.CurrentWeapon ?? switcher.GetWeaponOfType(SlotType.Primary);
        Assert.IsNotNull(weapon);
        Assume.That(!weapon.IsMelee);

        int magCap = weapon.Config.magazineSize;
        int reserveCap = weapon.Config.maxReserveAmmo;
        weapon.SetAmmo(1, 0);
        Assert.AreEqual(1, weapon.CurrentAmmo);

        var equipment = player.GetComponent<PlayerEquipment>();
        Assert.IsNotNull(equipment);
        equipment.Configure(LethalKind.FragGrenade, 0);
        Assert.AreEqual(0, equipment.Remaining);

        int beforeDeaths = match.Model.Deaths(0);
        player.ApplyHitDamage(new HitDamageInfo(1, 999001, 9999f, Vector3.zero, Vector3.up, Vector3.forward, HitZoneType.Body, null));
        Assert.IsTrue(player.IsDead);
        Assert.Greater(match.Model.Deaths(0), beforeDeaths);
        Assert.AreEqual(magCap, weapon.CurrentAmmo);
        Assert.AreEqual(weapon.Config.startingReserveAmmo, weapon.ReserveAmmo);
        Assert.AreEqual(LethalCatalog.StartingCount, equipment.Remaining);
        Assert.LessOrEqual(weapon.ReserveAmmo, reserveCap);

        Cleanup();
        yield return null;
    }

    [UnityTest]
    public IEnumerator SoloHunt_SpawnsAreSpreadOut()
    {
        yield return BeginSolo();
        HuntMatch match = HuntMatch.Instance;
        Assert.IsNotNull(match.SoloSpawnPoints);
        Assert.GreaterOrEqual(match.SoloSpawnPoints.Count, HuntMatchModel.PlayerCount);

        var positions = new List<Vector3>();
        positions.Add(match.Player.transform.position);
        for (int slot = 1; slot < HuntMatchModel.PlayerCount; slot++)
        {
            BotController bot = match.GetBotInSlot(slot);
            Assert.IsNotNull(bot);
            positions.Add(bot.transform.position);
            Assert.IsFalse(bot.DisplayName.StartsWith("Alpha "));
            Assert.IsFalse(bot.DisplayName.StartsWith("Hunter "));
        }

        int closePairs = 0;
        float minSq = 2.5f * 2.5f;
        for (int i = 0; i < positions.Count; i++)
        {
            for (int j = i + 1; j < positions.Count; j++)
            {
                float dx = positions[i].x - positions[j].x;
                float dz = positions[i].z - positions[j].z;
                if (dx * dx + dz * dz < minSq)
                    closePairs++;
            }
        }

        Assert.Less(closePairs, 3, "players/bots should not be stacked on spawn");
        Assert.IsTrue(HuntSpawnSpread.IsSpread(new List<HuntSpawnSpread.Point>(match.SoloSpawnPoints), HuntSpawnSpread.MinSeparation * 0.75f));

        Cleanup();
        yield return null;
    }

    private static IEnumerator BeginSolo()
    {
        HuntLaunch.NotifySceneLoaded(SceneManager.GetActiveScene());
        if (SceneManager.GetActiveScene().name != "CityBlock" || HuntLaunch.Current != HuntMode.Solo)
        {
            Assert.IsTrue(HuntLaunch.TryLaunch(HuntMode.Solo, "CityBlock", allowReload: true), "TryLaunch Solo CityBlock");
            float loadDeadline = Time.realtimeSinceStartup + 45f;
            while (SceneManager.GetActiveScene().name != "CityBlock" && Time.realtimeSinceStartup < loadDeadline)
                yield return null;
        }

        Assert.AreEqual("CityBlock", SceneManager.GetActiveScene().name);
        HuntLaunch.Current = HuntMode.Solo;
        HuntLaunch.NotifySceneLoaded(SceneManager.GetActiveScene());

        float playerDeadline = Time.realtimeSinceStartup + 20f;
        while (Object.FindAnyObjectByType<MovementController>() == null && Time.realtimeSinceStartup < playerDeadline)
            yield return null;

        if (HuntMatch.Instance != null)
            HuntMatch.ShutdownActive();
        yield return null;

        HuntMatch match = HuntMatch.Create(HuntMode.Solo);
        match.AutoStart = false;
        Assert.IsTrue(match.Begin(), match.StartFailure);
        Assert.IsTrue(match.MatchLive);
    }

    private static void Cleanup()
    {
        if (HuntMatch.Instance != null)
            HuntMatch.ShutdownActive();
        HuntLaunch.ClearForOrdinaryLoad();
        HuntLaunch.NotifySceneLoaded(SceneManager.GetActiveScene());
    }
}
