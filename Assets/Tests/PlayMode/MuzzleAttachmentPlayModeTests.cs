using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class MuzzleAttachmentPlayModeTests
{
    private GameObject root;
    private WeaponController weapon;
    private static readonly Vector3 FarAway = new Vector3(2400f, 0f, 2400f);

    [TearDown]
    public void TearDown()
    {
        if (root != null)
            Object.DestroyImmediate(root);
        root = null;
    }

    private IEnumerator Spawn(string id, WeaponAttachment attachments)
    {
        root = new GameObject("MuzzleShooter");
        root.transform.position = FarAway;
        root.AddComponent<HitDetection>();
        var cameraObject = new GameObject("Camera");
        cameraObject.transform.SetParent(root.transform, false);
        Camera camera = cameraObject.AddComponent<Camera>();

        LoadoutWeaponEntry entry = WeaponLoadoutCatalog.LoadFromResources().FindWeapon(id);
        Assert.That(entry, Is.Not.Null, id);
        weapon = Object.Instantiate(entry.prefab, root.transform).GetComponent<WeaponController>();
        weapon.SetPlayerCamera(camera);
        if (attachments != WeaponAttachment.None)
            WeaponAttachmentHost.Apply(weapon, attachments);
        yield return null;
        weapon.Equip();
        yield return new WaitForSeconds(0.5f);
    }

    private static IEnumerator MeanKick(WeaponConfig config, float[] result)
    {
        var holder = new GameObject("RecoilHolder");
        holder.transform.position = FarAway;
        RecoilSystem recoil = holder.AddComponent<RecoilSystem>();
        recoil.SetWeaponConfig(config);
        float total = 0f;
        const int shots = 12;
        for (int i = 0; i < shots; i++)
        {
            recoil.ApplyRecoilShot(false);
            float peak = 0f;
            for (int frame = 0; frame < 6; frame++)
            {
                yield return null;
                peak = Mathf.Max(peak, Mathf.Abs(recoil.CurrentRecoil.x));
            }

            total += peak;
            yield return new WaitForSeconds(0.35f);
        }

        result[0] = total / shots;
        Object.DestroyImmediate(holder);
    }

    [UnityTest]
    public IEnumerator FittedWeapon_CarriesTheDeviceConfig_AndItsModel()
    {
        var cases = new[]
        {
            (WeaponAttachment.Compensator, AttachmentVisuals.CompensatorName),
            (WeaponAttachment.FlashHider, AttachmentVisuals.FlashHiderName),
            (WeaponAttachment.MuzzleBrake, AttachmentVisuals.MuzzleBrakeName)
        };

        foreach (var (device, partName) in cases)
        {
            yield return Spawn("M4A1", device);
            Assert.AreEqual(device, weapon.Config.attachments, device.ToString());
            Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, partName), device + " model on the equipped gun");
            Assert.IsNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.SuppressorName));
            Object.DestroyImmediate(root);
        }
    }

    [UnityTest]
    public IEnumerator SwappingFromTheSuppressorToADevice_ReplacesTheModelAndTheStats()
    {
        yield return Spawn("M4A1", WeaponAttachment.Suppressor | WeaponAttachment.RedDot);
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.SuppressorName));

        WeaponAttachment next = WeaponAttachments.Toggle(weapon.Config.attachments, WeaponAttachment.MuzzleBrake);
        WeaponAttachmentHost.Apply(weapon, next);
        yield return null;

        Assert.AreEqual(WeaponAttachment.MuzzleBrake | WeaponAttachment.RedDot, weapon.Config.attachments);
        Assert.IsNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.SuppressorName));
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.MuzzleBrakeName));
        Assert.IsNotNull(AttachmentVisuals.FindPart(weapon.transform, AttachmentVisuals.RedDotName), "the sight is untouched");
        Assert.AreEqual(weapon.Config.BaseConfig.damage, weapon.Config.damage, 0.0001f, "no suppressor damage penalty any more");
        Assert.AreEqual(weapon.Config.BaseConfig.range, weapon.Config.range, 0.0001f);
    }

    [UnityTest]
    public IEnumerator Recoil_IsReducedByTheCompensatorAndMoreByTheBrake()
    {
        yield return Spawn("M4A1", WeaponAttachment.None);
        WeaponConfig bare = weapon.Config;
        WeaponConfig comp = WeaponAttachments.Apply(bare, WeaponAttachment.Compensator);
        WeaponConfig brake = WeaponAttachments.Apply(bare, WeaponAttachment.MuzzleBrake);

        var bareKick = new float[1];
        var compKick = new float[1];
        var brakeKick = new float[1];
        yield return MeanKick(bare, bareKick);
        yield return MeanKick(comp, compKick);
        yield return MeanKick(brake, brakeKick);
        Debug.Log($"[muzzle] mean vertical kick bare {bareKick[0]:F3} comp {compKick[0]:F3} brake {brakeKick[0]:F3}");

        Assert.Greater(bareKick[0], 0.1f, "the recoil system kicks the view");
        Assert.That(compKick[0] / bareKick[0], Is.LessThan(0.95f), "compensator: less recoil");
        Assert.That(brakeKick[0] / bareKick[0], Is.LessThan(0.85f), "brake: clearly less recoil");
        Assert.That(brakeKick[0], Is.LessThan(compKick[0]), "brake controls recoil better than the compensator");
    }

    [UnityTest]
    public IEnumerator FlashAndSound_FollowTheDevice()
    {
        yield return Spawn("M4A1", WeaponAttachment.None);
        WeaponConfig bare = weapon.Config;
        WeaponConfig comp = WeaponAttachments.Apply(bare, WeaponAttachment.Compensator);
        WeaponConfig hider = WeaponAttachments.Apply(bare, WeaponAttachment.FlashHider);
        WeaponConfig brake = WeaponAttachments.Apply(bare, WeaponAttachment.MuzzleBrake);

        float bareFlash = WeaponFxProfile.For(bare).flashScale;
        Assert.Less(WeaponFxProfile.For(hider).flashScale, bareFlash * 0.2f, "flash hider hides the flash");
        Assert.Greater(WeaponFxProfile.For(brake).flashScale, bareFlash);

        float bareVolume = GunSounds.Volume(bare);
        Assert.Greater(GunSounds.Volume(comp), bareVolume, "compensator: slightly louder");
        Assert.Less(GunSounds.Volume(comp), bareVolume * 1.3f, "but only slightly");
        Assert.Less(GunSounds.Volume(hider), bareVolume, "flash hider: quieter");
        Assert.Greater(GunSounds.Volume(brake), GunSounds.Volume(comp), "brake: loudest");

        GunSounds.Range(bare, out float bareMin, out float bareMax);
        GunSounds.Range(brake, out float brakeMin, out float brakeMax);
        Assert.Greater(brakeMin, bareMin, "louder for nearby players");
        Assert.AreEqual(bareMax, brakeMax, 0.001f);
    }
}
