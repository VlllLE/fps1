using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>The bolt-action sniper: a visible kick, the bolt worked after every shot with its sound and the case thrown out, and no next shot until it is locked.</summary>
public class BoltRechamberPlayModeTests
{
    private static readonly Vector3 FarAway = new Vector3(3400f, 0f, 3400f);

    private GameObject root;
    private WeaponController weapon;
    private Camera camera;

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
        root = null;
        weapon = null;
        Time.timeScale = 1f;
        GunSounds.ClearCache();
    }

    private WeaponController Spawn(string id)
    {
        root = new GameObject("RechamberRoot");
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

    private static Transform FindDeep(Transform parent, string name)
    {
        foreach (Transform child in parent)
        {
            if (child.name == name)
                return child;
            Transform nested = FindDeep(child, name);
            if (nested != null)
                return nested;
        }

        return null;
    }

    private void FireOnce()
    {
        weapon.StartFiring();
        weapon.StopFiring();
    }

    [UnityTest]
    public IEnumerator Shot_StartsTheRechamber_AndBlocksTheNextShotUntilItIsDone()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        int ammo = weapon.CurrentAmmo;
        float total = BoltCycle.Total(weapon.Config);

        FireOnce();
        Assert.AreEqual(ammo - 1, weapon.CurrentAmmo);
        Assert.IsTrue(weapon.IsRechambering);

        yield return new WaitForSeconds(total * 0.5f);
        FireOnce();
        Assert.AreEqual(ammo - 1, weapon.CurrentAmmo, "no second shot while the bolt is open");
        Assert.IsTrue(weapon.IsRechambering);
        Assert.That(weapon.RechamberProgress, Is.InRange(0.3f, 0.8f));

        yield return new WaitForSeconds(Mathf.Max(total, weapon.Config.FireInterval) + 0.1f);
        Assert.IsFalse(weapon.IsRechambering);
        Assert.AreEqual(1f, weapon.RechamberProgress);
        FireOnce();
        Assert.AreEqual(ammo - 2, weapon.CurrentAmmo, "ready again");
    }

    [UnityTest]
    public IEnumerator TheCycle_IsTheGate_EvenWhenTheFireRateWouldAllowAnEarlierShot()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        WeaponConfig fast = Object.Instantiate(weapon.Config);
        fast.fireRate = 90f;
        weapon.Initialize(fast);
        float total = BoltCycle.Total(fast);
        Assert.Greater(total, fast.FireInterval + 0.1f);

        int ammo = weapon.CurrentAmmo;
        FireOnce();
        yield return new WaitForSeconds(fast.FireInterval + 0.1f);
        Assert.IsTrue(weapon.IsRechambering, "the interval alone would have allowed it");
        FireOnce();
        Assert.AreEqual(ammo - 1, weapon.CurrentAmmo, "refused until the bolt is locked");

        yield return new WaitForSeconds(total - fast.FireInterval);
        FireOnce();
        Assert.AreEqual(ammo - 2, weapon.CurrentAmmo);
        Object.DestroyImmediate(fast);
    }

    [UnityTest]
    public IEnumerator TheGun_IsVisiblyKickedBack_ThenTurnedToTheHand_ThenSettles()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        WeaponFxProfile profile = WeaponFxProfile.For(weapon.Config);

        Assert.AreEqual(Vector3.zero, weapon.RechamberPositionOffset);
        FireOnce();
        yield return new WaitForSeconds(BoltCycle.KickAttack + 0.03f);
        Assert.Less(weapon.RechamberPositionOffset.z, -0.04f, "thrown back");
        Assert.Greater(Quaternion.Angle(Quaternion.identity, weapon.RechamberRotationOffset), 3f, "muzzle up");

        yield return new WaitForSeconds(profile.cycleDelay + profile.cycleDuration * 0.5f - BoltCycle.KickAttack - 0.03f);
        Assert.Greater(Quaternion.Angle(Quaternion.identity, weapon.RechamberRotationOffset), 6f, "rolled toward the working hand mid-cycle");

        yield return new WaitForSeconds(BoltCycle.Total(profile) * 0.5f + 0.2f);
        yield return null;
        Assert.Less(weapon.RechamberPositionOffset.magnitude, 0.001f);
        Assert.Less(Quaternion.Angle(Quaternion.identity, weapon.RechamberRotationOffset), 0.1f);
    }

    [UnityTest]
    public IEnumerator TheBoltHandle_IsLifted_DrawnBack_AndReturned()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        Transform bolt = FindDeep(weapon.transform, "Bolt");
        Assert.That(bolt, Is.Not.Null, "the sniper model has a bolt");
        Vector3 home = bolt.localPosition;
        Quaternion homeRotation = bolt.localRotation;
        WeaponFxProfile profile = WeaponFxProfile.For(weapon.Config);

        FireOnce();
        yield return new WaitForSeconds(profile.cycleDelay * 0.5f);
        Assert.Less(Vector3.Distance(home, bolt.localPosition), 0.002f, "still shut right after the shot");

        yield return new WaitForSeconds(profile.cycleDelay * 0.5f + profile.cycleDuration * 0.5f);
        Assert.Greater(Vector3.Distance(home, bolt.localPosition), 0.04f, "drawn back");
        Assert.Greater(Quaternion.Angle(homeRotation, bolt.localRotation), 20f, "handle lifted");

        yield return new WaitForSeconds(profile.cycleDuration * 0.5f + 0.1f);
        yield return null;
        Assert.Less(Vector3.Distance(home, bolt.localPosition), 0.002f);
        Assert.Less(Quaternion.Angle(homeRotation, bolt.localRotation), 1f);
    }

    [UnityTest]
    public IEnumerator TheCaseLeaves_WhenTheBoltIsBack_NotWithTheShot()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        foreach (ShellCasingFx old in Object.FindObjectsByType<ShellCasingFx>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            old.gameObject.SetActive(false);
        WeaponFxProfile profile = WeaponFxProfile.For(weapon.Config);

        int casings = ShotEffects.CasingsPlayed;
        FireOnce();
        Assert.AreEqual(casings + 1, ShotEffects.CasingsPlayed);
        yield return new WaitForSeconds(profile.casingDelay * 0.5f);
        Assert.AreEqual(0, VisibleCasings(), "nothing on the ground or in the air yet");

        yield return new WaitForSeconds(profile.casingDelay * 0.5f + 0.1f);
        Assert.AreEqual(1, VisibleCasings(), "the case is thrown out once the bolt is back");
    }

    private static int VisibleCasings()
    {
        int visible = 0;
        foreach (ShellCasingFx casing in Object.FindObjectsByType<ShellCasingFx>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            MeshRenderer renderer = casing.GetComponent<MeshRenderer>();
            if (casing.gameObject.activeInHierarchy && renderer != null && renderer.enabled)
                visible++;
        }

        return visible;
    }

    [UnityTest]
    public IEnumerator TheBoltMakesItsThreeSounds_InOrder_AndNotBeforeTheirTime()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        WeaponFxProfile profile = WeaponFxProfile.For(weapon.Config);
        int before = GunSounds.BoltCount;

        FireOnce();
        yield return new WaitForSeconds(BoltCycle.StageTime(profile, BoltStage.Open) * 0.5f);
        Assert.AreEqual(before, GunSounds.BoltCount, "silent while the gun is still kicking");

        yield return new WaitForSeconds(BoltCycle.StageTime(profile, BoltStage.Open) * 0.5f + 0.08f);
        Assert.AreEqual(before + 1, GunSounds.BoltCount);
        Assert.AreEqual(BoltStage.Open, GunSounds.LastBolt.stage);
        Assert.IsFalse(GunSounds.LastBolt.spatial, "your own bolt is flat");

        yield return new WaitForSeconds(BoltCycle.StageTime(profile, BoltStage.Back) - BoltCycle.StageTime(profile, BoltStage.Open));
        Assert.AreEqual(BoltStage.Back, GunSounds.LastBolt.stage);

        yield return new WaitForSeconds(BoltCycle.Total(profile) - BoltCycle.StageTime(profile, BoltStage.Back) + 0.1f);
        Assert.AreEqual(before + 3, GunSounds.BoltCount);
        Assert.AreEqual(BoltStage.Close, GunSounds.LastBolt.stage);
        Assert.IsNotNull(GunSounds.LastBolt.clip);
    }

    [UnityTest]
    public IEnumerator Scoped_TheScopeDrops_ToShowTheBolt_AndComesBackIfStillAiming()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        weapon.StartAiming();
        yield return new WaitForSeconds(weapon.Config.adsSpeed + 0.3f);
        Assert.IsTrue(weapon.IsScoped, "scoped before the shot");
        WeaponFxProfile profile = WeaponFxProfile.For(weapon.Config);

        FireOnce();
        yield return new WaitForSeconds(profile.cycleDelay + profile.cycleDuration * 0.5f);
        Assert.IsFalse(weapon.IsScoped, "the scope picture is down so the bolt can be seen");
        Assert.Greater(weapon.BoltScopeDrop, 0.9f);
        Assert.IsTrue(weapon.IsAiming, "still holding aim");

        yield return new WaitForSeconds(profile.cycleDuration * 0.5f + 0.35f);
        Assert.IsTrue(weapon.IsScoped, "back in the scope once the bolt is locked");
        Assert.AreEqual(0f, weapon.BoltScopeDrop, 0.01f);
    }

    [UnityTest]
    public IEnumerator ReleasingAim_DoesNotCancelTheRechamber()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        weapon.StartAiming();
        yield return new WaitForSeconds(weapon.Config.adsSpeed + 0.3f);
        int ammo = weapon.CurrentAmmo;

        FireOnce();
        yield return new WaitForSeconds(0.2f);
        weapon.StopAiming();
        yield return new WaitForSeconds(0.2f);
        Assert.IsTrue(weapon.IsRechambering, "letting go of aim does not skip the bolt");
        FireOnce();
        Assert.AreEqual(ammo - 1, weapon.CurrentAmmo);
    }

    [UnityTest]
    public IEnumerator SwitchingAway_DoesNotSkipTheCycle()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        int ammo = weapon.CurrentAmmo;
        FireOnce();
        yield return new WaitForSeconds(0.2f);

        weapon.Holster();
        yield return null;
        weapon.Equip();
        yield return null;
        Assert.IsTrue(weapon.IsRechambering, "swapping away and back is not a shortcut");
        FireOnce();
        Assert.AreEqual(ammo - 1, weapon.CurrentAmmo);
    }

    [UnityTest]
    public IEnumerator OtherGuns_HaveNoRechamber()
    {
        foreach (string id in new[] { "M4A1", "DMRSniper", "Shotgun" })
        {
            if (root != null)
                Object.DestroyImmediate(root);
            Spawn(id);
            yield return Ready();
            FireOnce();
            Assert.IsFalse(weapon.IsRechambering, id);
            Assert.AreEqual(Vector3.zero, weapon.RechamberPositionOffset, id);
            Assert.AreEqual(0f, weapon.BoltScopeDrop, id);
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator ResettingTheWeapon_ClearsTheRechamber()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        FireOnce();
        Assert.IsTrue(weapon.IsRechambering);
        weapon.ResetWeapon();
        Assert.IsFalse(weapon.IsRechambering);
    }

    [UnityTest]
    public IEnumerator ASuppressedBoltSniper_StillWorksItsBoltAtTheSameTime()
    {
        Spawn("BoltActionSniper");
        yield return Ready();
        WeaponConfig suppressed = WeaponAttachments.Apply(weapon.Config, WeaponAttachment.Suppressor);
        Assert.AreEqual(BoltCycle.Total(weapon.Config), BoltCycle.Total(suppressed), 0.0001f);
        weapon.Initialize(suppressed);
        int ammo = weapon.CurrentAmmo;
        FireOnce();
        Assert.AreEqual(ammo - 1, weapon.CurrentAmmo, "the shot went off, canFire=" + weapon.IsEquipped);
        Assert.IsTrue(weapon.IsRechambering);
    }
}
