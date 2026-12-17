using NUnit.Framework;
using UnityEngine;

/// <summary>Centred ADS framing: optic or iron sights on the camera centreline, hip pose untouched at progress 0.</summary>
public class CentredOpticAdsTests
{
    private GameObject root;

    [SetUp]
    public void SetUp()
    {
        CentredOpticAds.Enabled = true;
        root = new GameObject("CentredOpticAdsTests");
    }

    [TearDown]
    public void TearDown()
    {
        CentredOpticAds.Enabled = true;
        if (root != null)
            Object.DestroyImmediate(root);
    }

    [Test]
    public void AppliesOnlyToRedDotAndHoloAttachments()
    {
        Assert.IsTrue(CentredOpticAds.AppliesTo(WeaponAttachment.RedDot));
        Assert.IsTrue(CentredOpticAds.AppliesTo(WeaponAttachment.Holographic));
        Assert.IsFalse(CentredOpticAds.AppliesTo(WeaponAttachment.None));
        Assert.IsFalse(CentredOpticAds.AppliesTo(WeaponAttachment.Scope2x));
        Assert.IsFalse(CentredOpticAds.AppliesTo(WeaponAttachment.Scope4x));
        Assert.IsFalse(CentredOpticAds.AppliesTo(WeaponAttachment.Thermal));
        Assert.IsFalse(CentredOpticAds.AppliesTo(WeaponAttachment.Suppressor));
        CentredOpticAds.Enabled = false;
        Assert.IsFalse(CentredOpticAds.AppliesTo(WeaponAttachment.RedDot));
    }

    [Test]
    public void UsesCentredViewmodelAds_ForIronSightsAndOptics_NotScopesOrMelee()
    {
        WeaponConfig rifle = ScriptableObject.CreateInstance<WeaponConfig>();
        rifle.weaponType = WeaponType.AssaultRifle;
        rifle.attachments = WeaponAttachment.None;
        Assert.IsTrue(CentredOpticAds.UsesCentredViewmodelAds(rifle));

        rifle.attachments = WeaponAttachment.RedDot;
        Assert.IsTrue(CentredOpticAds.UsesCentredViewmodelAds(rifle));

        rifle.attachments = WeaponAttachment.Scope2x;
        Assert.IsFalse(CentredOpticAds.UsesCentredViewmodelAds(rifle));

        rifle.attachments = WeaponAttachment.Thermal;
        Assert.IsFalse(CentredOpticAds.UsesCentredViewmodelAds(rifle));

        WeaponConfig sniper = ScriptableObject.CreateInstance<WeaponConfig>();
        sniper.weaponType = WeaponType.Sniper;
        sniper.fireRate = 55f;
        Assert.IsFalse(CentredOpticAds.UsesCentredViewmodelAds(sniper));

        WeaponConfig knife = ScriptableObject.CreateInstance<WeaponConfig>();
        knife.weaponType = WeaponType.Melee;
        Assert.IsFalse(CentredOpticAds.UsesCentredViewmodelAds(knife));

        rifle.attachments = WeaponAttachment.None;
        CentredOpticAds.Enabled = false;
        Assert.IsFalse(CentredOpticAds.UsesCentredViewmodelAds(rifle));
        CentredOpticAds.Enabled = true;
        Object.DestroyImmediate(rifle);
        Object.DestroyImmediate(sniper);
        Object.DestroyImmediate(knife);
    }

    [Test]
    public void IronSight_AimedPose_PutsRearSightOnCameraCentreline()
    {
        var camGo = new GameObject("Cam");
        camGo.transform.SetParent(root.transform, false);
        camGo.transform.position = new Vector3(0f, 1.6f, 0f);
        camGo.transform.rotation = Quaternion.Euler(8f, 22f, 0f);

        var holder = new GameObject("WeaponHolder");
        holder.transform.SetParent(camGo.transform, false);
        holder.transform.localPosition = new Vector3(0.3f, -0.2f, 0.5f);

        var gun = MakeGunBody(holder.transform);
        gun.transform.localPosition = new Vector3(0.08f, -0.05f, 0.02f);
        gun.transform.localRotation = Quaternion.Euler(4f, -12f, -3f);

        var rear = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rear.name = "RearSight";
        rear.transform.SetParent(gun.transform, false);
        rear.transform.localPosition = new Vector3(0f, 0.12f, -0.04f);
        rear.transform.localScale = Vector3.one * 0.03f;

        WeaponConfig rifle = ScriptableObject.CreateInstance<WeaponConfig>();
        rifle.weaponType = WeaponType.AssaultRifle;
        Assert.IsTrue(CentredOpticAds.TryGetAimWorldPoint(gun.transform, rifle, out Vector3 aimWorld));

        Vector3 hipPos = gun.transform.localPosition;
        Quaternion hipRot = gun.transform.localRotation;
        Vector3 aimLocal = gun.transform.InverseTransformPoint(aimWorld);
        Assert.IsTrue(CentredOpticAds.TryComputeLocalPose(
            gun.transform, holder.transform, camGo.transform, aimLocal, hipPos, hipRot,
            out Vector3 adsPos, out Quaternion adsRot));

        gun.transform.localPosition = adsPos;
        gun.transform.localRotation = adsRot;
        Assert.IsTrue(CentredOpticAds.TryGetAimWorldPoint(gun.transform, rifle, out aimWorld));
        Vector2 offset = CentredOpticAds.CameraAxisOffset(camGo.transform, aimWorld);
        Assert.That(offset.magnitude, Is.LessThan(0.015f));
        // Notch aperture (top of rear sight bounds) sits on the optical axis — not the transform pivot alone.
        Vector3 aperture = CentredOpticAds.ApertureWorldPoint(rear.transform);
        Assert.That(CentredOpticAds.CameraAxisOffset(camGo.transform, aperture).magnitude, Is.LessThan(0.02f));
        Assert.That(Vector3.Angle(gun.transform.forward, camGo.transform.forward), Is.LessThan(0.6f));

        CentredOpticAds.LerpLocalPose(0f, hipPos, hipRot, adsPos, adsRot, out Vector3 backPos, out Quaternion backRot);
        Assert.That((backPos - hipPos).sqrMagnitude, Is.LessThan(1e-10f));
        Object.DestroyImmediate(rifle);
    }

    [Test]
    public void IronSight_IgnoresInactiveProceduralCarryHandle()
    {
        var gun = MakeGunBody(root.transform);
        var procedural = new GameObject("Procedural");
        procedural.transform.SetParent(gun.transform, false);
        var carry = GameObject.CreatePrimitive(PrimitiveType.Cube);
        carry.name = "CarryHandle";
        carry.transform.SetParent(procedural.transform, false);
        carry.transform.localPosition = new Vector3(0f, 0.4f, -0.1f);
        procedural.SetActive(false);

        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(gun.transform, false);
        body.transform.localPosition = Vector3.zero;
        body.transform.localScale = new Vector3(0.05f, 0.08f, 0.4f);

        WeaponConfig rifle = ScriptableObject.CreateInstance<WeaponConfig>();
        rifle.weaponType = WeaponType.AssaultRifle;
        Assert.IsTrue(CentredOpticAds.TryGetAimWorldPoint(gun.transform, rifle, out Vector3 aim));
        // Must not lock onto the inactive CarryHandle 0.4m above the gun.
        Assert.That(Mathf.Abs(gun.transform.InverseTransformPoint(aim).y - 0.4f), Is.GreaterThan(0.05f));
        Object.DestroyImmediate(rifle);
    }

    private static GameObject MakeGunBody(Transform parent)
    {
        var gun = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gun.name = "Gun";
        gun.transform.SetParent(parent, false);
        // Uniform scale so TRS pose math matches TransformPoint without shear edge cases.
        gun.transform.localScale = Vector3.one * 0.2f;
        return gun;
    }

    [Test]
    public void FindAimGlass_PrefersGlassOverHousing()
    {
        var gun = MakeGunBody(root.transform);
        WeaponConfig rifle = ScriptableObject.CreateInstance<WeaponConfig>();
        rifle.weaponType = WeaponType.AssaultRifle;
        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.RedDot);
        Transform glass = CentredOpticAds.FindAimGlass(gun.transform, WeaponAttachment.RedDot);
        Assert.IsNotNull(glass);
        Assert.AreEqual(AttachmentVisuals.RedDotGlassName, glass.name);

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.Holographic);
        glass = CentredOpticAds.FindAimGlass(gun.transform, WeaponAttachment.Holographic);
        Assert.IsNotNull(glass);
        Assert.AreEqual(AttachmentVisuals.HoloGlassName, glass.name);
        Object.DestroyImmediate(rifle);
    }

    [Test]
    public void AimedPose_PutsGlassOnCameraCentreline_HeadOn()
    {
        var camGo = new GameObject("Cam");
        camGo.transform.SetParent(root.transform, false);
        camGo.transform.position = new Vector3(1f, 2f, 3f);
        camGo.transform.rotation = Quaternion.Euler(5f, 35f, 0f);

        var holder = new GameObject("WeaponHolder");
        holder.transform.SetParent(camGo.transform, false);
        holder.transform.localPosition = new Vector3(0.3f, -0.2f, 0.5f);

        var gun = MakeGunBody(holder.transform);
        gun.transform.localPosition = new Vector3(0.05f, -0.04f, 0.02f);
        gun.transform.localRotation = Quaternion.Euler(2f, 8f, -4f);

        WeaponConfig rifle = ScriptableObject.CreateInstance<WeaponConfig>();
        rifle.weaponType = WeaponType.AssaultRifle;
        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.RedDot);
        Transform glass = CentredOpticAds.FindAimGlass(gun.transform, WeaponAttachment.RedDot);
        Assert.IsNotNull(glass);

        Vector3 hipPos = gun.transform.localPosition;
        Quaternion hipRot = gun.transform.localRotation;
        Assert.IsTrue(CentredOpticAds.TryComputeLocalPose(
            gun.transform, holder.transform, camGo.transform, glass, hipPos, hipRot,
            out Vector3 adsPos, out Quaternion adsRot));

        gun.transform.localPosition = adsPos;
        gun.transform.localRotation = adsRot;

        Vector2 offset = CentredOpticAds.CameraAxisOffset(camGo.transform, glass.position);
        Assert.That(offset.magnitude, Is.LessThan(0.01f), "glass sits on the optical axis (screen centre)");
        Assert.That(Vector3.Angle(gun.transform.forward, camGo.transform.forward), Is.LessThan(0.5f), "barrel faces head-on");
        Assert.That(Vector3.Angle(gun.transform.up, camGo.transform.up), Is.LessThan(0.5f), "no sideways roll");

        // Gun body (origin) sits below the glass / screen centre.
        Vector3 gunCam = camGo.transform.InverseTransformPoint(gun.transform.position);
        Vector3 glassCam = camGo.transform.InverseTransformPoint(glass.position);
        Assert.That(gunCam.y, Is.LessThan(glassCam.y - 0.01f), "model rises from below centre");

        CentredOpticAds.LerpLocalPose(0f, hipPos, hipRot, adsPos, adsRot, out Vector3 backPos, out Quaternion backRot);
        Assert.That((backPos - hipPos).sqrMagnitude, Is.LessThan(1e-10f));
        Assert.That(Quaternion.Angle(backRot, hipRot), Is.LessThan(0.01f));
        Object.DestroyImmediate(rifle);
    }

    [Test]
    public void Holographic_BuildsOpenWindow_AndClearGlass()
    {
        var gun = MakeGunBody(root.transform);
        var carry = GameObject.CreatePrimitive(PrimitiveType.Cube);
        carry.name = "CarryHandle";
        carry.transform.SetParent(gun.transform, false);
        var rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rail.name = "Rail";
        rail.transform.SetParent(gun.transform, false);

        WeaponConfig rifle = ScriptableObject.CreateInstance<WeaponConfig>();
        rifle.weaponType = WeaponType.AssaultRifle;
        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.Holographic);

        Assert.IsNull(AttachmentVisuals.FindPart(gun.transform, "Frame"),
            "solid Frame cube would fill the aperture with camo when ADS is head-on");
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, "FrameLeft"));
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, "FrameRight"));
        Assert.IsFalse(carry.activeSelf, "carry handle hides so it cannot fill the optic with camo");
        Assert.IsFalse(rail.activeSelf, "top rail hides so the aperture stays clear");
        Transform glass = CentredOpticAds.FindAimGlass(gun.transform, WeaponAttachment.Holographic);
        Assert.IsNotNull(glass);
        Assert.IsFalse(glass.GetComponent<Renderer>().enabled,
            "glass mesh stays off so the open window never reads as a filled camo plate");
        Material mat = glass.GetComponent<Renderer>().sharedMaterial;
        Assert.That(mat.color.a, Is.LessThan(0.5f), "lens material stays see-through if re-enabled");

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.None);
        Assert.IsTrue(carry.activeSelf, "iron sights return when the optic is removed");
        Assert.IsTrue(rail.activeSelf);
        Object.DestroyImmediate(rifle);
    }

    [Test]
    public void AimedPose_WorksForHoloAndKeepsHipAtZeroProgress()
    {
        var camGo = new GameObject("Cam");
        camGo.transform.SetParent(root.transform, false);
        var holder = new GameObject("WeaponHolder");
        holder.transform.SetParent(camGo.transform, false);
        holder.transform.localPosition = new Vector3(0.3f, -0.2f, 0.5f);
        var gun = MakeGunBody(holder.transform);
        gun.transform.localPosition = new Vector3(0.1f, -0.05f, 0f);

        WeaponConfig rifle = ScriptableObject.CreateInstance<WeaponConfig>();
        rifle.weaponType = WeaponType.AssaultRifle;
        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.Holographic);
        Transform glass = CentredOpticAds.FindAimGlass(gun.transform, WeaponAttachment.Holographic);
        Assert.IsNotNull(glass);

        Vector3 hipPos = gun.transform.localPosition;
        Quaternion hipRot = gun.transform.localRotation;
        Assert.IsTrue(CentredOpticAds.TryComputeLocalPose(
            gun.transform, holder.transform, camGo.transform, glass, hipPos, hipRot,
            out Vector3 adsPos, out Quaternion adsRot));
        Assert.That((adsPos - hipPos).sqrMagnitude, Is.GreaterThan(0.0001f), "ADS actually moves the gun");

        CentredOpticAds.LerpLocalPose(0f, hipPos, hipRot, adsPos, adsRot, out Vector3 zeroPos, out _);
        Assert.AreEqual(hipPos.x, zeroPos.x, 1e-5f);
        Assert.AreEqual(hipPos.y, zeroPos.y, 1e-5f);
        Assert.AreEqual(hipPos.z, zeroPos.z, 1e-5f);
        Object.DestroyImmediate(rifle);
    }
}
