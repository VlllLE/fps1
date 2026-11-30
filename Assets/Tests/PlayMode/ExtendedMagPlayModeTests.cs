using System.Collections;
using CodMovementShooter.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>The extended magazine in the running game: spawn ammo, HUD count, reload refill, loadout re-apply and round start.</summary>
public class ExtendedMagPlayModeTests
{
    private WeaponLoadoutService service;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.6f);
        service = Object.FindAnyObjectByType<WeaponLoadoutService>();
        Assert.IsNotNull(service);
        while (Time.time < 2f)
            yield return null;
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
    }

    private WeaponController Equip(string id, WeaponAttachment fit)
    {
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon(id)));
        Assert.IsTrue(service.SelectAttachments(id, fit));
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.IsNotNull(weapon);
        return weapon;
    }

    private static string HudAmmoText()
    {
        AmmoCounterView view = Object.FindAnyObjectByType<AmmoCounterView>();
        Assert.IsNotNull(view, "an ammo counter on the HUD");
        return view.DisplayedText;
    }

    [UnityTest]
    public IEnumerator Plain_M4A1_Has30_AndTheHudShowsIt()
    {
        WeaponController weapon = Equip("M4A1", WeaponAttachment.None);
        yield return null;
        Assert.AreEqual(30, weapon.Config.magazineSize);
        Assert.AreEqual(30, weapon.CurrentAmmo);
        Assert.AreEqual("30 | " + weapon.ReserveAmmo, HudAmmoText());
    }

    [UnityTest]
    public IEnumerator RedDotAlone_DoesNotChangeTheMagazine()
    {
        WeaponController weapon = Equip("M4A1", WeaponAttachment.RedDot);
        yield return null;
        Assert.AreEqual(30, weapon.Config.magazineSize, "only the extended mag adds rounds");
        Assert.AreEqual("30 | " + weapon.ReserveAmmo, HudAmmoText());
    }

    [UnityTest]
    public IEnumerator ExtendedMag_FreshSpawnIsFull_AndTheHudShowsTheNewSize()
    {
        WeaponController weapon = Equip("M4A1", WeaponAttachment.ExtendedMag);
        yield return null;
        int expected = 30 + WeaponAttachments.ExtendedMagBonus;
        Assert.AreEqual(50, expected);
        Assert.AreEqual(expected, weapon.Config.magazineSize);
        Assert.AreEqual(expected, weapon.CurrentAmmo, "spawns full");
        Assert.AreEqual(expected + " | " + weapon.ReserveAmmo, HudAmmoText());
    }

    [UnityTest]
    public IEnumerator ExtendedMag_HudCountsDownAndReloadRefillsToTheFullSize()
    {
        WeaponController weapon = Equip("M4A1", WeaponAttachment.ExtendedMag);
        yield return null;
        int full = weapon.Config.magazineSize;

        weapon.SetAmmo(full - 7, weapon.ReserveAmmo);
        Assert.AreEqual((full - 7) + " | " + weapon.ReserveAmmo, HudAmmoText());

        weapon.SetAmmo(3, 120);
        weapon.TryReload();
        yield return new WaitForSeconds(weapon.Config.reloadTime + 0.8f);
        Assert.AreEqual(full, weapon.CurrentAmmo, "reload tops the mag up to the extended size");
        Assert.AreEqual(full + " | " + weapon.ReserveAmmo, HudAmmoText());
        Assert.AreEqual(120 - (full - 3), weapon.ReserveAmmo, "the reserve pays for exactly the missing rounds");
    }

    [UnityTest]
    public IEnumerator ExtendedMag_EmptyMagReloadsToFull()
    {
        WeaponController weapon = Equip("M4A1", WeaponAttachment.ExtendedMag);
        yield return null;
        int full = weapon.Config.magazineSize;
        int reserve = weapon.Config.maxReserveAmmo;
        weapon.SetAmmo(0, reserve);
        weapon.TryReload();
        yield return new WaitForSeconds(weapon.Config.reloadTime + 0.8f);
        Assert.AreEqual(full, weapon.CurrentAmmo);
        Assert.AreEqual(reserve - full, weapon.ReserveAmmo);
    }

    [UnityTest]
    public IEnumerator ReapplyingTheLoadout_AsAtARoundStart_ResetsToFullExtendedMag()
    {
        WeaponController weapon = Equip("M4A1", WeaponAttachment.ExtendedMag);
        yield return null;
        int full = weapon.Config.magazineSize;
        weapon.SetAmmo(4, 10);

        Assert.IsTrue(service.ApplySelection());
        yield return null;
        weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.AreEqual(full, weapon.Config.magazineSize);
        Assert.AreEqual(full, weapon.CurrentAmmo, "a new round starts with a full extended mag");
        Assert.AreEqual(full + " | " + weapon.ReserveAmmo, HudAmmoText());
    }

    [UnityTest]
    public IEnumerator ExtendedMag_AddsTheSameTwentyToEveryWeaponThatCanTakeIt()
    {
        int checkedWeapons = 0;
        foreach (LoadoutWeaponEntry entry in service.Catalog.weapons)
        {
            if (entry == null || entry.prefab == null || !entry.allowPrimary)
                continue;
            WeaponController prefab = entry.prefab.GetComponent<WeaponController>();
            if (prefab == null || prefab.Config == null || !WeaponAttachments.IsAllowed(prefab.Config, WeaponAttachment.ExtendedMag))
                continue;

            int baseSize = prefab.Config.magazineSize;
            WeaponController weapon = Equip(entry.Id, WeaponAttachment.ExtendedMag);
            yield return null;
            Assert.AreEqual(baseSize + 20, weapon.Config.magazineSize, entry.Id);
            Assert.AreEqual(baseSize + 20, weapon.CurrentAmmo, entry.Id + " spawns full");
            checkedWeapons++;
        }

        Assert.GreaterOrEqual(checkedWeapons, 4, "rifles, SMG and LMG at least");
    }
}
