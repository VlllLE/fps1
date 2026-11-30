using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GunSoundsPlayModeTests
{
    private WeaponLoadoutService service;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        PlayerPrefs.DeleteKey(GunSounds.VolumeKey);
        GunSounds.ReloadVolume();
        SceneManager.LoadScene("TestRange", LoadSceneMode.Single);
        yield return null;
        yield return new WaitForSeconds(0.5f);
        service = Object.FindAnyObjectByType<WeaponLoadoutService>();
        Assert.IsNotNull(service);
        GunSounds.ClearCache();
    }

    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
        PlayerPrefs.DeleteKey(GunSounds.VolumeKey);
        GunSounds.ReloadVolume();
    }

    private IEnumerator FireOnce(string weaponId, WeaponAttachment attachments = WeaponAttachment.None)
    {
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon(weaponId)), weaponId);
        if (attachments != WeaponAttachment.None)
            service.SelectAttachments(weaponId, attachments);
        yield return new WaitForSeconds(1.0f);

        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.IsTrue(weapon.IsEquipped, weaponId + " equipped");
        int before = GunSounds.ShotCount;
        weapon.StartFiring();
        weapon.StopFiring();
        Assert.Greater(GunSounds.ShotCount, before, weaponId + " made a shot sound");
    }

    [UnityTest]
    public IEnumerator PlayerShot_UsesTheWeaponClassSound_Flat()
    {
        var expected = new (string id, GunSoundClass soundClass)[]
        {
            ("M4A1", GunSoundClass.Rifle),
            ("UMP", GunSoundClass.Smg),
            ("LMG", GunSoundClass.Lmg),
            ("Shotgun", GunSoundClass.Shotgun),
            ("BoltActionSniper", GunSoundClass.Sniper),
            ("DMRSniper", GunSoundClass.Dmr)
        };

        foreach ((string id, GunSoundClass soundClass) in expected)
        {
            yield return FireOnce(id);
            Assert.AreEqual(soundClass, GunSounds.LastShot.soundClass, id);
            Assert.IsFalse(GunSounds.LastShot.suppressed, id);
            Assert.IsFalse(GunSounds.LastShot.spatial, id + " plays flat on the player's own source");
            Assert.IsNotNull(GunSounds.LastShot.clip, id);
        }
    }

    [UnityTest]
    public IEnumerator PlayerShot_WithASuppressor_UsesTheMuffledSound()
    {
        yield return FireOnce("M4A1");
        float openVolume = GunSounds.LastShot.volume;
        AudioClip openClip = GunSounds.LastShot.clip;

        yield return FireOnce("M4A1", WeaponAttachment.Suppressor);
        Assert.IsTrue(GunSounds.LastShot.suppressed);
        Assert.AreEqual(GunSoundClass.Rifle, GunSounds.LastShot.soundClass);
        Assert.AreNotSame(openClip, GunSounds.LastShot.clip);
        Assert.Less(GunSounds.LastShot.volume, openVolume);
        StringAssert.Contains("Suppressed", GunSounds.LastShot.clip.name);
    }

    [UnityTest]
    public IEnumerator PlayerShot_FollowsTheVolumeSetting()
    {
        GunSounds.MasterVolume = 0.25f;
        yield return FireOnce("M4A1");
        Assert.AreEqual(0.25f, GunSounds.LastShot.volume, 1e-3f);

        GunSounds.MasterVolume = 0f;
        int before = GunSounds.ShotCount;
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        yield return new WaitForSeconds(0.3f);
        weapon.StartFiring();
        weapon.StopFiring();
        Assert.Greater(GunSounds.ShotCount, before);
        Assert.AreEqual(0f, GunSounds.LastShot.volume, 1e-4f);
    }

    [UnityTest]
    public IEnumerator PlayAt_UsesAPooled3DSourceWithDistanceFalloff()
    {
        WeaponConfig rifle = service.Catalog.FindWeapon("M4A1").EffectiveConfig;
        WeaponConfig quiet = WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor);

        GunSounds.PlayAt(new Vector3(40f, 1f, 40f), rifle);
        AudioSource loud = GunSounds.LastSource;
        Assert.IsNotNull(loud);
        Assert.AreEqual(1f, loud.spatialBlend);
        Assert.AreEqual(AudioRolloffMode.Custom, loud.rolloffMode);
        Assert.IsTrue(GunSounds.LastShot.spatial);
        Assert.AreEqual(new Vector3(40f, 1f, 40f), loud.transform.position);
        float loudMax = loud.maxDistance;
        AnimationCurve curve = loud.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
        Assert.AreEqual(1f, curve.Evaluate(0f), 0.01f);
        Assert.Less(curve.Evaluate(0.5f), 0.3f);
        Assert.AreEqual(0f, curve.Evaluate(1f), 0.01f);
        yield return null;

        GunSounds.PlayAt(new Vector3(-40f, 1f, 40f), quiet);
        AudioSource muffled = GunSounds.LastSource;
        Assert.AreNotSame(loud, muffled, "a still-playing source is not stolen while the pool has room");
        Assert.Less(muffled.maxDistance, loudMax * 0.4f, "a suppressed shot is only heard close by");
        Assert.IsTrue(GunSounds.LastShot.suppressed);
    }
}
