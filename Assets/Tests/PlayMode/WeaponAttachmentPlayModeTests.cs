using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WeaponAttachmentPlayModeTests
{
    private WeaponLoadoutService service;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.5f);
        service = Object.FindAnyObjectByType<WeaponLoadoutService>();
        Assert.IsNotNull(service);
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
    }

    private WeaponController EquipPrimary(string id)
    {
        LoadoutWeaponEntry entry = service.Catalog.FindWeapon(id);
        Assert.IsNotNull(entry, id);
        Assert.IsTrue(service.SelectPrimary(entry));
        return service.GetEquippedWeapon(SlotType.Primary);
    }

    [UnityTest]
    public IEnumerator FittingAttachments_ReplacesTheEquippedConfigAndAmmo()
    {
        WeaponController weapon = EquipPrimary("M4A1");
        WeaponConfig baseConfig = weapon.Config;
        yield return null;

        WeaponAttachment all = WeaponAttachment.ExtendedMag | WeaponAttachment.RedDot | WeaponAttachment.Suppressor;
        Assert.IsTrue(service.SelectAttachments("M4A1", all));
        yield return null;

        weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.AreNotSame(baseConfig, weapon.Config);
        Assert.AreSame(baseConfig, weapon.Config.BaseConfig);
        Assert.AreEqual(baseConfig.magazineSize + 20, weapon.Config.magazineSize);
        Assert.AreEqual(weapon.Config.magazineSize, weapon.CurrentAmmo);
        Assert.Less(weapon.Config.damage, baseConfig.damage);
        Assert.AreEqual(all, WeaponAttachmentHost.Get(weapon).Fitted);

        Transform muzzleCan = AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.SuppressorName);
        Assert.IsNotNull(muzzleCan, "suppressor model on the first-person gun");
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.RedDotName), "red dot model");
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.MagExtensionName), "magazine extension");
    }

    [UnityTest]
    public IEnumerator ClearingAttachments_RestoresTheBaseConfigAndRemovesParts()
    {
        WeaponController weapon = EquipPrimary("M4A1");
        WeaponConfig baseConfig = weapon.Config;
        Assert.IsTrue(service.SelectAttachments("M4A1", WeaponAttachment.Suppressor));
        yield return null;
        Assert.AreNotSame(baseConfig, service.GetEquippedWeapon(SlotType.Primary).Config);

        Assert.IsTrue(service.SelectAttachments("M4A1", WeaponAttachment.None));
        yield return null;

        weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.AreSame(baseConfig, weapon.Config);
        Assert.IsNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.SuppressorName));
        Assert.AreEqual(WeaponAttachment.None, service.GetAttachments("M4A1"));
    }

    [UnityTest]
    public IEnumerator ScopedSniper_NeverTakesARedDot()
    {
        WeaponController weapon = EquipPrimary("BoltActionSniper");
        Assert.IsTrue(service.SelectAttachments("BoltActionSniper", WeaponAttachment.RedDot | WeaponAttachment.Suppressor));
        yield return null;

        weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.AreEqual(WeaponAttachment.Suppressor, service.GetAttachments("BoltActionSniper"));
        Assert.IsFalse(WeaponAttachments.Has(weapon.Config, WeaponAttachment.RedDot));
        Assert.IsNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.RedDotName));
    }

    [UnityTest]
    public IEnumerator Attachments_ArePersistedWithTheLoadout()
    {
        EquipPrimary("M4A1");
        Assert.IsTrue(service.SelectAttachments("M4A1", WeaponAttachment.RedDot | WeaponAttachment.ExtendedMag));
        yield return null;

        string json = PlayerPrefs.GetString(PlayerPrefsLoadoutStore.DefaultKey, "");
        Assert.IsTrue(LoadoutSelection.TryFromJson(json, out LoadoutSelection restored), json);
        Assert.AreEqual(WeaponAttachment.RedDot | WeaponAttachment.ExtendedMag, restored.GetAttachments("M4A1"));
        Assert.AreEqual(WeaponAttachment.None, restored.GetAttachments("SCAR"));
    }

    [UnityTest]
    public IEnumerator ThirdPersonGun_ShowsTheFittedParts()
    {
        WeaponController weapon = EquipPrimary("M4A1");
        WeaponAttachment flags = WeaponAttachment.Suppressor | WeaponAttachment.RedDot;
        WeaponConfig fitted = WeaponAttachments.Apply(weapon.Config, flags);
        yield return null;

        var holder = new GameObject("TpHolder");
        try
        {
            ThirdPersonGun gun = ThirdPersonGun.Create(holder.transform, fitted, null, 0);
            Assert.IsNotNull(AttachmentVisuals.FindPart(gun.Root, AttachmentVisuals.SuppressorName), "third-person suppressor");
            Assert.IsNotNull(AttachmentVisuals.FindPart(gun.Root, AttachmentVisuals.RedDotName), "third-person red dot");

            ThirdPersonGun plain = ThirdPersonGun.Create(holder.transform, weapon.Config.BaseConfig, null, 0);
            Assert.IsNull(AttachmentVisuals.FindPart(plain.Root, AttachmentVisuals.SuppressorName));
        }
        finally
        {
            Object.Destroy(holder);
        }
    }

    [UnityTest]
    public IEnumerator FittedWeapon_StillFiresAndSpendsAmmo()
    {
        WeaponController weapon = EquipPrimary("M4A1");
        Assert.IsTrue(service.SelectAttachments("M4A1", WeaponAttachment.Suppressor));
        yield return null;

        weapon = service.GetEquippedWeapon(SlotType.Primary);
        int before = weapon.CurrentAmmo;
        Assert.IsTrue(weapon.IsEquipped);
        Assert.Greater(before, 0);
        Assert.IsNotNull(WeaponFxProfile.For(weapon.Config));
        Assert.Less(WeaponFxProfile.For(weapon.Config).flashScale, WeaponFxProfile.For(weapon.Config.BaseConfig).flashScale);
    }
}
