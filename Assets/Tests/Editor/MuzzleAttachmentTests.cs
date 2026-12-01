using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class MuzzleAttachmentTests
{
    private readonly List<Object> created = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        WeaponAttachments.ClearCache();
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null)
                Object.DestroyImmediate(created[i]);
        }

        created.Clear();
    }

    private WeaponConfig NewConfig(WeaponType type, float fireRate = 600f)
    {
        var config = ScriptableObject.CreateInstance<WeaponConfig>();
        config.name = type.ToString();
        config.weaponName = type.ToString();
        config.weaponType = type;
        config.fireRate = fireRate;
        config.damage = 30f;
        config.range = 100f;
        config.magazineSize = 30;
        config.verticalRecoil = 2f;
        config.horizontalRecoil = 0.8f;
        config.gunKickback = 0.05f;
        config.gunRotationKick = new Vector3(-3f, 1f, 0.5f);
        config.fireSoundVolume = 1f;
        config.damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.5f);
        created.Add(config);
        return config;
    }

    private static readonly WeaponAttachment[] MuzzleDevices =
    {
        WeaponAttachment.Suppressor, WeaponAttachment.Compensator, WeaponAttachment.FlashHider, WeaponAttachment.MuzzleBrake
    };

    // ------------------------------------------------------------ slots

    [Test]
    public void MuzzleDevices_ShareOneSlot_TheOthersDoNot()
    {
        foreach (WeaponAttachment device in MuzzleDevices)
            Assert.AreEqual(AttachmentSlot.Muzzle, WeaponAttachments.SlotOf(device), device.ToString());

        Assert.AreEqual(AttachmentSlot.Magazine, WeaponAttachments.SlotOf(WeaponAttachment.ExtendedMag));
        Assert.AreEqual(AttachmentSlot.Optic, WeaponAttachments.SlotOf(WeaponAttachment.RedDot));
        Assert.AreEqual(4, WeaponAttachments.KindsIn(AttachmentSlot.Muzzle).Count);
    }

    [Test]
    public void Toggle_FittingAMuzzleDevice_DisplacesTheSuppressor_AndKeepsOtherSlots()
    {
        WeaponAttachment fit = WeaponAttachment.RedDot | WeaponAttachment.Suppressor;
        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.Compensator);
        Assert.AreEqual(WeaponAttachment.RedDot | WeaponAttachment.Compensator, fit);

        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.MuzzleBrake);
        Assert.AreEqual(WeaponAttachment.RedDot | WeaponAttachment.MuzzleBrake, fit);

        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.Suppressor);
        Assert.AreEqual(WeaponAttachment.RedDot | WeaponAttachment.Suppressor, fit);

        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.Suppressor);
        Assert.AreEqual(WeaponAttachment.RedDot, fit, "toggling the fitted one takes it off");
        Assert.AreEqual(WeaponAttachment.ExtendedMag, WeaponAttachments.Toggle(WeaponAttachment.None, WeaponAttachment.ExtendedMag));
    }

    [Test]
    public void Sanitize_KeepsOneMuzzleDevice_NeverTwo()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        foreach (WeaponAttachment a in MuzzleDevices)
        {
            foreach (WeaponAttachment b in MuzzleDevices)
            {
                if (a == b)
                    continue;
                WeaponAttachment result = WeaponAttachments.Sanitize(rifle, a | b);
                Assert.AreNotEqual(WeaponAttachment.None, result);
                Assert.AreEqual(1, CountBits(WeaponAttachments.InSlot(result, AttachmentSlot.Muzzle)), a + "+" + b);
            }
        }

        Assert.AreEqual(WeaponAttachment.ExtendedMag | WeaponAttachment.RedDot | WeaponAttachment.Suppressor,
            WeaponAttachments.Sanitize(rifle, (WeaponAttachment)63), "the suppressor comes first in menu order, so it wins a conflict");
    }

    [Test]
    public void Apply_NeverProducesTwoMuzzleDevices()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor | WeaponAttachment.Compensator);
        Assert.AreEqual(WeaponAttachment.Suppressor, fitted.attachments);
        Assert.AreEqual(rifle.verticalRecoil, fitted.verticalRecoil, 0.0001f, "the dropped compensator changes no recoil");
    }

    private static int CountBits(WeaponAttachment flags)
    {
        int value = (int)flags;
        int count = 0;
        while (value != 0)
        {
            count += value & 1;
            value >>= 1;
        }

        return count;
    }

    // ------------------------------------------------------------ compatibility

    [Test]
    public void EveryFirearm_TakesTheMuzzleDevices_IncludingScopedSnipers()
    {
        foreach (WeaponType type in new[] { WeaponType.AssaultRifle, WeaponType.SMG, WeaponType.LMG, WeaponType.Shotgun, WeaponType.Pistol, WeaponType.Sniper })
        {
            WeaponConfig config = NewConfig(type);
            foreach (WeaponAttachment device in MuzzleDevices)
                Assert.IsTrue(WeaponAttachments.IsAllowed(config, device), type + " " + device);
        }

        WeaponConfig bolt = NewConfig(WeaponType.Sniper, 60f);
        Assert.IsFalse(WeaponAttachments.IsAllowed(bolt, WeaponAttachment.RedDot), "a scoped rifle still cannot take a red dot");
    }

    [Test]
    public void KarambitAndLaunchers_TakeNoMuzzleDevice()
    {
        WeaponConfig knife = NewConfig(WeaponType.Melee);
        WeaponConfig launcher = NewConfig(WeaponType.Launcher);
        foreach (WeaponAttachment device in MuzzleDevices)
        {
            Assert.IsFalse(WeaponAttachments.IsAllowed(knife, device), "knife " + device);
            Assert.IsFalse(WeaponAttachments.IsAllowed(launcher, device), "launcher " + device);
        }

        Assert.AreSame(knife, WeaponAttachments.Apply(knife, WeaponAttachment.Compensator | WeaponAttachment.MuzzleBrake));
    }

    // ------------------------------------------------------------ stat application

    [Test]
    public void Compensator_CutsRecoil_AndIsSlightlyLouder()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.Compensator);

        Assert.AreEqual(rifle.verticalRecoil * WeaponAttachments.CompensatorRecoil, fitted.verticalRecoil, 0.0001f);
        Assert.AreEqual(rifle.horizontalRecoil * WeaponAttachments.CompensatorRecoil, fitted.horizontalRecoil, 0.0001f);
        Assert.AreEqual(rifle.gunKickback * WeaponAttachments.CompensatorRecoil, fitted.gunKickback, 0.0001f);
        Assert.AreEqual(rifle.gunRotationKick * WeaponAttachments.CompensatorRecoil, fitted.gunRotationKick);
        Assert.Less(fitted.verticalRecoil, rifle.verticalRecoil);

        Assert.AreEqual(rifle.damage, fitted.damage);
        Assert.AreEqual(rifle.range, fitted.range);
        Assert.AreEqual(rifle.magazineSize, fitted.magazineSize);

        float plain = GunSounds.Volume(rifle);
        float loud = GunSounds.Volume(fitted);
        Assert.Greater(loud, plain);
        Assert.AreEqual(plain * WeaponAttachments.CompensatorVolume, loud, 0.0001f);
    }

    [Test]
    public void FlashHider_HidesTheFlash_AndIsQuieter_WithoutTouchingRecoilOrDamage()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.FlashHider);

        WeaponFxProfile plain = WeaponFxProfile.For(rifle);
        WeaponFxProfile hidden = WeaponFxProfile.For(fitted);
        Assert.AreEqual(plain.flashScale * WeaponAttachments.FlashHiderFlash, hidden.flashScale, 0.0001f);
        Assert.AreEqual(plain.flashLightIntensity * WeaponAttachments.FlashHiderFlash, hidden.flashLightIntensity, 0.0001f);
        Assert.AreEqual(plain.tracerWidth, hidden.tracerWidth, "only the flash is hidden, the tracer stays");

        Assert.Less(GunSounds.Volume(fitted), GunSounds.Volume(rifle));
        GunSounds.Range(rifle, out _, out float plainMax);
        GunSounds.Range(fitted, out _, out float hiderMax);
        Assert.AreEqual(plainMax * WeaponAttachments.FlashHiderRange, hiderMax, 0.0001f);

        Assert.AreEqual(rifle.verticalRecoil, fitted.verticalRecoil);
        Assert.AreEqual(rifle.damage, fitted.damage);
        Assert.AreEqual(rifle.range, fitted.range);
    }

    [Test]
    public void FlashHider_IsQuieterThanBareAndLouderThanSuppressed()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        float bare = GunSounds.Volume(rifle);
        float hider = GunSounds.Volume(WeaponAttachments.Apply(rifle, WeaponAttachment.FlashHider));
        float suppressed = GunSounds.Volume(WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor));
        Assert.Less(suppressed, hider);
        Assert.Less(hider, bare);
    }

    [Test]
    public void MuzzleBrake_ControlsRecoilMost_AndIsLoudestUpClose()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig brake = WeaponAttachments.Apply(rifle, WeaponAttachment.MuzzleBrake);
        WeaponConfig comp = WeaponAttachments.Apply(rifle, WeaponAttachment.Compensator);

        Assert.AreEqual(rifle.verticalRecoil * WeaponAttachments.MuzzleBrakeRecoil, brake.verticalRecoil, 0.0001f);
        Assert.Less(brake.verticalRecoil, comp.verticalRecoil, "the brake controls recoil better than the compensator");
        Assert.Less(brake.horizontalRecoil, comp.horizontalRecoil);

        Assert.Greater(GunSounds.Volume(brake), GunSounds.Volume(comp));
        Assert.Greater(GunSounds.Volume(brake), GunSounds.Volume(rifle));

        GunSounds.Range(rifle, out float plainMin, out float plainMax);
        GunSounds.Range(brake, out float brakeMin, out float brakeMax);
        Assert.Greater(brakeMin, plainMin, "full volume reaches further out for nearby players");
        Assert.AreEqual(plainMax, brakeMax, 0.0001f, "but the shot does not carry further");

        WeaponFxProfile plainFx = WeaponFxProfile.For(rifle);
        WeaponFxProfile brakeFx = WeaponFxProfile.For(brake);
        Assert.Greater(brakeFx.flashScale, plainFx.flashScale);
    }

    [Test]
    public void MuzzleDevices_AreMutuallyExclusiveWithTheSuppressor_SoItsNumbersNeverMix()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig suppressed = WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor);
        Assert.AreEqual(rifle.damage * WeaponAttachments.SuppressorDamage, suppressed.damage, 0.0001f);
        Assert.AreEqual(rifle.range * WeaponAttachments.SuppressorRange, suppressed.range, 0.0001f);
        Assert.AreEqual(rifle.verticalRecoil, suppressed.verticalRecoil, "the suppressor leaves recoil alone");
        Assert.AreEqual(1f, WeaponAttachments.MuzzleVolume(suppressed));
        Assert.AreEqual(1f, WeaponAttachments.MuzzleFlash(suppressed));
    }

    [Test]
    public void MuzzleDevices_StackWithTheRedDotAndExtendedMag()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.Compensator | WeaponAttachment.RedDot | WeaponAttachment.ExtendedMag);
        Assert.AreEqual(50, fitted.magazineSize);
        Assert.Less(fitted.verticalRecoil, rifle.verticalRecoil);
        Assert.AreEqual(WeaponAttachment.Compensator | WeaponAttachment.RedDot | WeaponAttachment.ExtendedMag, fitted.attachments);
    }

    [Test]
    public void FittingNeverTouchesTheAsset()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponAttachments.Apply(rifle, WeaponAttachment.MuzzleBrake);
        Assert.AreEqual(2f, rifle.verticalRecoil);
        Assert.AreEqual(WeaponAttachment.None, rifle.attachments);
        Assert.AreEqual(1f, GunSounds.Volume(rifle) / (rifle.fireSoundVolume * GunSounds.MasterVolume), 0.0001f);
    }

    [Test]
    public void Describe_StatesTheNumbers()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        string comp = WeaponAttachments.Describe(WeaponAttachment.Compensator, rifle);
        StringAssert.Contains("-15%", comp);
        StringAssert.Contains("+12%", comp);

        string hider = WeaponAttachments.Describe(WeaponAttachment.FlashHider, rifle);
        StringAssert.Contains("flash", hider);
        StringAssert.Contains("-15%", hider);

        string brake = WeaponAttachments.Describe(WeaponAttachment.MuzzleBrake, rifle);
        StringAssert.Contains("-30%", brake);
        StringAssert.Contains("+35%", brake);
        Assert.AreEqual("Muzzle Brake", WeaponAttachments.DisplayName(WeaponAttachment.MuzzleBrake));
        Assert.AreEqual("Flash Hider", WeaponAttachments.DisplayName(WeaponAttachment.FlashHider));
    }

    // ------------------------------------------------------------ models

    private GameObject NewGun()
    {
        var gun = new GameObject("Gun");
        created.Add(gun);
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(gun.transform, false);
        body.transform.localScale = new Vector3(0.05f, 0.09f, 0.8f);
        return gun;
    }

    [Test]
    public void Visuals_BuildEachDevice_AtTheMuzzle_AndReplaceOneAnother()
    {
        GameObject gun = NewGun();
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        var names = new Dictionary<WeaponAttachment, string>
        {
            { WeaponAttachment.Suppressor, AttachmentVisuals.SuppressorName },
            { WeaponAttachment.Compensator, AttachmentVisuals.CompensatorName },
            { WeaponAttachment.FlashHider, AttachmentVisuals.FlashHiderName },
            { WeaponAttachment.MuzzleBrake, AttachmentVisuals.MuzzleBrakeName }
        };

        foreach (KeyValuePair<WeaponAttachment, string> pair in names)
        {
            GameObject container = AttachmentVisuals.Build(gun.transform, null, rifle, pair.Key);
            Assert.IsNotNull(container, pair.Key.ToString());
            foreach (KeyValuePair<WeaponAttachment, string> other in names)
            {
                bool expected = other.Key == pair.Key;
                Assert.AreEqual(expected, AttachmentVisuals.FindPart(gun.transform, other.Value) != null, pair.Key + " vs " + other.Key);
            }

            Transform part = AttachmentVisuals.FindPart(gun.transform, pair.Value);
            Assert.GreaterOrEqual(gun.transform.InverseTransformPoint(part.position).z, 0.4f - 0.001f, "sits at the muzzle");
            Assert.AreEqual(0, part.GetComponentsInChildren<Collider>().Length);
            Assert.Greater(part.GetComponentsInChildren<Renderer>().Length, 2, "a recognisable model, not a single block");
        }

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.None);
        foreach (string name in names.Values)
            Assert.IsNull(AttachmentVisuals.FindPart(gun.transform, name));
    }

    // ------------------------------------------------------------ persistence and old saves

    [Test]
    public void Selection_RoundTripsMuzzleDevices_AcrossJson()
    {
        var selection = new LoadoutSelection { ClassId = "Assault", PrimaryId = "M4A1", SecondaryId = "UMP" };
        selection.SetAttachments("M4A1", WeaponAttachment.MuzzleBrake | WeaponAttachment.RedDot);
        selection.SetAttachments("UMP", WeaponAttachment.FlashHider);

        Assert.That(LoadoutSelection.TryFromJson(selection.ToJson(), out LoadoutSelection loaded), Is.True);
        Assert.AreEqual(WeaponAttachment.MuzzleBrake | WeaponAttachment.RedDot, loaded.GetAttachments("M4A1"));
        Assert.AreEqual(WeaponAttachment.FlashHider, loaded.GetAttachments("UMP"));
    }

    [Test]
    public void OldSaves_KeepTheirOriginalFlagValues()
    {
        Assert.AreEqual(1, (int)WeaponAttachment.ExtendedMag);
        Assert.AreEqual(2, (int)WeaponAttachment.RedDot);
        Assert.AreEqual(4, (int)WeaponAttachment.Suppressor);

        const string legacy = "{\"classId\":\"Assault\",\"primaryId\":\"M4A1\",\"secondaryId\":\"UMP\",\"skins\":[],\"attachments\":[{\"weaponId\":\"M4A1\",\"flags\":7}]}";
        Assert.That(LoadoutSelection.TryFromJson(legacy, out LoadoutSelection loaded), Is.True);
        Assert.AreEqual((WeaponAttachment)7, loaded.GetAttachments("M4A1"));
    }

    [Test]
    public void Normalize_ResolvesAConflictingSave_ToOneMuzzleDevice_AndDropsDevicesOnTheKnife()
    {
        var riflePrefab = new GameObject("MuzzleRiflePrefab");
        var knifePrefab = new GameObject("MuzzleKnifePrefab");
        created.Add(riflePrefab);
        created.Add(knifePrefab);
        var classDefinition = ScriptableObject.CreateInstance<ClassDefinition>();
        classDefinition.className = "Gunner";
        classDefinition.primaryWeaponPrefab = riflePrefab;
        classDefinition.secondaryWeaponPrefab = knifePrefab;
        created.Add(classDefinition);
        var catalog = ScriptableObject.CreateInstance<WeaponLoadoutCatalog>();
        created.Add(catalog);
        catalog.weapons = new[]
        {
            new LoadoutWeaponEntry { prefab = riflePrefab, config = NewConfig(WeaponType.AssaultRifle) },
            new LoadoutWeaponEntry { prefab = knifePrefab, config = NewConfig(WeaponType.Melee) }
        };
        catalog.classes = new[] { classDefinition };

        var selection = new LoadoutSelection { ClassId = "Gunner", PrimaryId = riflePrefab.name, SecondaryId = knifePrefab.name };
        selection.SetAttachments(riflePrefab.name, WeaponAttachment.Compensator | WeaponAttachment.Suppressor | WeaponAttachment.RedDot);
        selection.SetAttachments(knifePrefab.name, WeaponAttachment.Compensator);
        catalog.Normalize(selection);

        Assert.AreEqual(WeaponAttachment.Suppressor | WeaponAttachment.RedDot, selection.GetAttachments(riflePrefab.name));
        Assert.AreEqual(WeaponAttachment.None, selection.GetAttachments(knifePrefab.name));
    }
}
