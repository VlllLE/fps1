using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>Live centred ADS: optic glass or iron sights on the camera axis; hip returns on release.</summary>
public class CentredOpticAdsPlayModeTests
{
    private WeaponLoadoutService service;

    [SetUp]
    public void SetUp()
    {
        CentredOpticAds.Enabled = true;
    }

    [TearDown]
    public void TearDown()
    {
        CentredOpticAds.Enabled = true;
        Time.timeScale = 1f;
        PlayerPrefs.DeleteKey(PlayerPrefsLoadoutStore.DefaultKey);
    }

    private IEnumerator LoadRange()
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

    private IEnumerator Equip(string weaponId, WeaponAttachment optic)
    {
        Assert.IsTrue(service.SelectPrimary(service.Catalog.FindWeapon(weaponId)));
        Assert.IsTrue(service.SelectAttachments(weaponId, optic));
        yield return new WaitForSeconds(1.2f);
    }

    private static IEnumerator AimFully(WeaponController weapon)
    {
        weapon.SprintingInput = () => false;
        weapon.StartAiming();
        float timeout = Time.time + 3f;
        while (weapon.ADSProgress < 0.97f && Time.time < timeout)
            yield return null;
        Assert.Greater(weapon.ADSProgress, 0.95f);
    }

    private static Transform FindNamed(Transform root, string name)
    {
        if (root == null)
            return null;
        if (root.name == name)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindNamed(root.GetChild(i), name);
            if (found != null)
                return found;
        }
        return null;
    }

    [UnityTest]
    public IEnumerator RedDotOnM4A1_CentresGlassOnCameraAxis()
    {
        yield return LoadRange();
        yield return Equip("M4A1", WeaponAttachment.RedDot);
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.IsNotNull(weapon);
        Assert.IsNull(weapon.Scope);
        Transform glass = CentredOpticAds.FindAimGlass(weapon.transform, WeaponAttachment.RedDot);
        Assert.IsNotNull(glass);
        Camera cam = weapon.PlayerCamera;
        Assert.IsNotNull(cam);
        var arms = Object.FindAnyObjectByType<ProceduralFirstPersonArms>();

        Vector3 hipLocal = weapon.transform.localPosition;
        Quaternion hipRot = weapon.transform.localRotation;
        yield return AimFully(weapon);

        Vector2 offset = CentredOpticAds.CameraAxisOffset(cam.transform, glass.position);
        Assert.That(offset.magnitude, Is.LessThan(0.025f), "red-dot glass at screen centre");
        Assert.That(Vector3.Angle(weapon.transform.forward, cam.transform.forward), Is.LessThan(2f));
        Assert.That((weapon.transform.localPosition - hipLocal).sqrMagnitude, Is.GreaterThan(0.001f));
        if (arms != null)
        {
            Assert.That(arms.GetFingerCurl(false), Is.GreaterThan(0.8f), "support glove closes so fingers stay out of the optic");
            Assert.That(arms.GetFingerCurl(true), Is.GreaterThan(0.8f));
        }

        Assert.IsFalse(glass.GetComponent<Renderer>().enabled, "red-dot aperture is open air under camo");

        weapon.StopAiming();
        float timeout = Time.time + 3f;
        while (weapon.ADSProgress > 0.02f && Time.time < timeout)
            yield return null;
        Assert.That((weapon.transform.localPosition - hipLocal).magnitude, Is.LessThan(0.03f), "hip pose restored");
        Assert.That(Quaternion.Angle(weapon.transform.localRotation, hipRot), Is.LessThan(3f));
    }

    [UnityTest]
    public IEnumerator HoloOnScar_CentresGlass_AndUmpRedDotToo()
    {
        yield return LoadRange();
        yield return Equip("SCAR", WeaponAttachment.Holographic);
        WeaponController scar = service.GetEquippedWeapon(SlotType.Primary);
        Transform glass = CentredOpticAds.FindAimGlass(scar.transform, WeaponAttachment.Holographic);
        Assert.IsNull(AttachmentVisuals.FindPart(scar.transform, "Frame"), "hollow holo window, not a solid camo plate");
        Camera cam = scar.PlayerCamera;
        yield return AimFully(scar);
        Assert.That(CentredOpticAds.CameraAxisOffset(cam.transform, glass.position).magnitude, Is.LessThan(0.03f));
        Assert.IsFalse(glass.GetComponent<Renderer>().enabled, "holo aperture is open air under camo");
        Assert.IsFalse(FindNamed(scar.transform, "Rail")?.gameObject.activeInHierarchy ?? false,
            "built-in rail hides so it cannot fill the optic");
        scar.StopAiming();
        yield return new WaitForSeconds(0.5f);

        yield return Equip("UMP", WeaponAttachment.RedDot);
        WeaponController ump = service.GetEquippedWeapon(SlotType.Primary);
        glass = CentredOpticAds.FindAimGlass(ump.transform, WeaponAttachment.RedDot);
        cam = ump.PlayerCamera;
        yield return AimFully(ump);
        Assert.That(CentredOpticAds.CameraAxisOffset(cam.transform, glass.position).magnitude, Is.LessThan(0.03f));
        Assert.That(Vector3.Angle(ump.transform.forward, cam.transform.forward), Is.LessThan(2f));
        ump.StopAiming();
    }

    [UnityTest]
    public IEnumerator IronSightAds_WithoutOptic_CentresAndRestoresHip()
    {
        yield return LoadRange();
        yield return Equip("M4A1", WeaponAttachment.None);
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Assert.IsTrue(CentredOpticAds.UsesCentredViewmodelAds(weapon.Config));
        Assert.AreEqual(WeaponAttachment.None, weapon.Config.attachments & WeaponAttachments.SlotMask(AttachmentSlot.Optic));
        Camera cam = weapon.PlayerCamera;
        Vector3 hipLocal = weapon.transform.localPosition;
        Quaternion hipRot = weapon.transform.localRotation;
        yield return AimFully(weapon);
        Assert.That((weapon.transform.localPosition - hipLocal).sqrMagnitude, Is.GreaterThan(0.001f));
        Assert.IsTrue(CentredOpticAds.TryGetAimWorldPoint(weapon.transform, weapon.Config, out Vector3 aim));
        // AABB sample is intentionally left of the peep; IronSightViewNudge pulls the peep onto the crosshair.
        Assert.That(CentredOpticAds.CameraAxisOffset(cam.transform, aim).magnitude, Is.LessThan(0.06f));
        // Sight picture on centre: aim point must not be a hidden procedural CarryHandle.
        Transform hiddenCarry = FindInactiveNamed(weapon.transform, "CarryHandle");
        if (hiddenCarry != null)
            Assert.That((aim - hiddenCarry.position).sqrMagnitude, Is.GreaterThan(0.0004f));
        Assert.That(Vector3.Angle(weapon.transform.forward, cam.transform.forward), Is.LessThan(2.5f));

        weapon.StopAiming();
        float timeout = Time.time + 3f;
        while (weapon.ADSProgress > 0.02f && Time.time < timeout)
            yield return null;
        // Allow residual sway damp after ADS; hip locals should be essentially restored.
        Assert.That((weapon.transform.localPosition - hipLocal).magnitude, Is.LessThan(0.08f));
        Assert.That(Quaternion.Angle(weapon.transform.localRotation, hipRot), Is.LessThan(6f));
    }

    private static Transform FindInactiveNamed(Transform root, string name)
    {
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name == name && !all[i].gameObject.activeInHierarchy)
                return all[i];
        }

        return null;
    }

    [UnityTest]
    public IEnumerator IronSightAds_OnUmpAndShotgun_CentreAimPoint()
    {
        yield return LoadRange();
        yield return Equip("UMP", WeaponAttachment.None);
        WeaponController weapon = service.GetEquippedWeapon(SlotType.Primary);
        Camera cam = weapon.PlayerCamera;
        Vector3 hip = weapon.transform.localPosition;
        yield return AimFully(weapon);
        Assert.That((weapon.transform.localPosition - hip).sqrMagnitude, Is.GreaterThan(0.001f));
        Assert.IsTrue(CentredOpticAds.TryGetAimWorldPoint(weapon.transform, weapon.Config, out Vector3 aim));
        Assert.That(CentredOpticAds.CameraAxisOffset(cam.transform, aim).magnitude, Is.LessThan(0.07f));
        weapon.StopAiming();
        yield return new WaitForSeconds(0.6f);

        yield return Equip("Shotgun", WeaponAttachment.None);
        weapon = service.GetEquippedWeapon(SlotType.Primary);
        cam = weapon.PlayerCamera;
        hip = weapon.transform.localPosition;
        yield return AimFully(weapon);
        Assert.IsTrue(CentredOpticAds.TryGetAimWorldPoint(weapon.transform, weapon.Config, out aim));
        Assert.That(CentredOpticAds.CameraAxisOffset(cam.transform, aim).magnitude, Is.LessThan(0.08f));
        weapon.StopAiming();
    }
}

