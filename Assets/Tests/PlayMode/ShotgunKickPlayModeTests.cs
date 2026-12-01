using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>
/// Shotgun kickback: a visible whole-gun kick on every shot, without locking fire rate or dropping ADS
/// the way the bolt sniper's rechamber does.
/// </summary>
public class ShotgunKickPlayModeTests
{
    private static readonly Vector3 FarAway = new Vector3(3500f, 0f, 3500f);

    private GameObject root;
    private WeaponController weapon;
    private Camera camera;
    private WeaponConfig runtimeConfig;

    [SetUp]
    public void SetUp()
    {
        GunSounds.ClearCache();
    }

    [TearDown]
    public void TearDown()
    {
        if (root != null)
            Object.DestroyImmediate(root);
        if (runtimeConfig != null)
            Object.DestroyImmediate(runtimeConfig);
        root = null;
        weapon = null;
        runtimeConfig = null;
        Time.timeScale = 1f;
        GunSounds.ClearCache();
    }

    private WeaponController Spawn(string id)
    {
        root = new GameObject("ShotgunKickRoot");
        root.transform.position = FarAway;
        root.AddComponent<HitDetection>();

        var cameraObject = new GameObject("Camera");
        cameraObject.transform.SetParent(root.transform, false);
        camera = cameraObject.AddComponent<Camera>();
        camera.enabled = false;

        LoadoutWeaponEntry entry = WeaponLoadoutCatalog.LoadFromResources().FindWeapon(id);
        Assert.That(entry, Is.Not.Null, id);
        weapon = Object.Instantiate(entry.prefab, root.transform).GetComponent<WeaponController>();
        weapon.SetPlayerCamera(camera);
        weapon.SprintingInput = () => false;
        weapon.HoldBreathInput = () => false;
        weapon.ZoomStepInput = () => 0;
        return weapon;
    }

    private IEnumerator Ready()
    {
        yield return null;
        weapon.Equip();
        yield return new WaitForSeconds(0.6f);
        while (Time.time < 2f)
            yield return null;
    }

    private void FireOnce()
    {
        weapon.StartFiring();
        weapon.StopFiring();
    }

    [UnityTest]
    public IEnumerator Shot_VisiblyKicksTheGunBack_ThenSettles()
    {
        Spawn("Shotgun");
        yield return Ready();

        Assert.AreEqual(Vector3.zero, weapon.ShotgunKickPositionOffset);
        Assert.IsFalse(weapon.IsShotgunKicking);

        FireOnce();
        yield return new WaitForSeconds(ShotgunKick.KickAttack + 0.02f);
        Assert.IsTrue(weapon.IsShotgunKicking);
        Assert.Less(weapon.ShotgunKickPositionOffset.z, -0.04f, "thrown back into the shoulder");
        Assert.Greater(Quaternion.Angle(Quaternion.identity, weapon.ShotgunKickRotationOffset), 3f, "muzzle climbs");
        Assert.IsFalse(weapon.IsRechambering, "pump kick is not a bolt rechamber");
        Assert.AreEqual(0f, weapon.BoltScopeDrop, "sights stay up");

        yield return new WaitForSeconds(ShotgunKick.KickDuration + 0.1f);
        yield return null;
        Assert.IsFalse(weapon.IsShotgunKicking);
        Assert.Less(weapon.ShotgunKickPositionOffset.magnitude, 0.001f);
        Assert.Less(Quaternion.Angle(Quaternion.identity, weapon.ShotgunKickRotationOffset), 0.1f);
    }

    [UnityTest]
    public IEnumerator FireRate_IsNotGatedByTheKick_UnlikeTheBolt()
    {
        Spawn("Shotgun");
        yield return Ready();

        runtimeConfig = Object.Instantiate(weapon.Config);
        // Interval inside the kick window so a bolt-style gate would refuse the second shot.
        runtimeConfig.fireRate = 180f; // FireInterval ~= 0.333s < KickDuration 0.42s
        weapon.Initialize(runtimeConfig);

        Assert.Less(runtimeConfig.FireInterval, ShotgunKick.KickDuration);

        int ammo = weapon.CurrentAmmo;
        FireOnce();
        Assert.AreEqual(ammo - 1, weapon.CurrentAmmo);
        Assert.IsTrue(weapon.IsShotgunKicking);
        Assert.IsFalse(weapon.IsRechambering);

        yield return new WaitForSeconds(runtimeConfig.FireInterval + 0.05f);
        Assert.IsTrue(weapon.IsShotgunKicking, "still in the kick window");
        FireOnce();
        Assert.AreEqual(ammo - 2, weapon.CurrentAmmo, "second shot allowed while still kicking — unlike the bolt");
    }

    [UnityTest]
    public IEnumerator ADS_StaysUpThroughTheKick()
    {
        Spawn("Shotgun");
        yield return Ready();

        weapon.StartAiming();
        float timeout = Time.time + 2f;
        while (weapon.ADSProgress < 0.95f && Time.time < timeout)
            yield return null;
        Assert.Greater(weapon.ADSProgress, 0.95f);

        FireOnce();
        yield return new WaitForSeconds(ShotgunKick.KickAttack + 0.02f);
        Assert.IsTrue(weapon.IsShotgunKicking);
        Assert.AreEqual(0f, weapon.BoltScopeDrop, "no bolt-style scope drop");
        Assert.Greater(weapon.ADSProgress, 0.95f, "ADS progress itself stays high");
        Assert.IsTrue(weapon.IsAiming);

        yield return new WaitForSeconds(ShotgunKick.KickDuration);
        Assert.IsTrue(weapon.IsAiming);
        Assert.Greater(weapon.ADSProgress, 0.95f);
    }

    [UnityTest]
    public IEnumerator Rifle_DoesNotStartAShotgunKick()
    {
        Spawn("M4A1");
        yield return Ready();
        FireOnce();
        yield return new WaitForSeconds(0.05f);
        Assert.IsFalse(weapon.IsShotgunKicking);
        Assert.AreEqual(Vector3.zero, weapon.ShotgunKickPositionOffset);
    }
}
