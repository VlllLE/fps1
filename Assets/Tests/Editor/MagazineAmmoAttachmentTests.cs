using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class MagazineAmmoAttachmentTests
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

    private WeaponConfig NewConfig(WeaponType type, int magazine = 30, float fireRate = 600f)
    {
        var config = ScriptableObject.CreateInstance<WeaponConfig>();
        config.name = type.ToString();
        config.weaponName = type.ToString();
        config.weaponType = type;
        config.fireRate = fireRate;
        config.damage = 30f;
        config.range = 100f;
        config.magazineSize = magazine;
        config.reloadTime = 2.2f;
        config.tacticalReloadTime = 1.8f;
        config.reloadAmmoTime = 1.5f;
        config.fireSoundVolume = 1f;
        config.damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.5f);
        created.Add(config);
        return config;
    }

    private static readonly WeaponAttachment[] Mags =
    {
        WeaponAttachment.ExtendedMag, WeaponAttachment.FastMag, WeaponAttachment.DrumMag
    };

    // ------------------------------------------------------------ slots

    [Test]
    public void MagsAndAmmo_ShareOneSlot_AndOneMenuRow()
    {
        foreach (WeaponAttachment kind in Mags.Concat(new[] { WeaponAttachment.ArmorPiercing }))
            Assert.AreEqual(AttachmentSlot.Magazine, WeaponAttachments.SlotOf(kind), kind.ToString());

        List<WeaponAttachment> kinds = WeaponAttachments.KindsIn(AttachmentSlot.Magazine);
        Assert.AreEqual(4, kinds.Count);
        Assert.AreEqual(WeaponAttachment.ArmorPiercing, kinds[3], "AP is last, so it loses a conflict with a magazine");

        AttachmentRow row = WeaponAttachments.Rows.First(r => r.Slots.Contains(AttachmentSlot.Magazine));
        Assert.AreEqual(1, row.Slots.Length, "the magazine slot has a line of its own");
        Assert.AreEqual(4, WeaponAttachments.KindsInRow(row).Count);
        Assert.AreEqual(0, WeaponAttachments.Slots.Count(s => s.ToString() == "Ammo"), "there is no separate ammo slot any more");
    }

    [Test]
    public void Toggle_FittingOneOfTheFour_DisplacesTheOthers_ButKeepsOtherSlots()
    {
        WeaponAttachment fit = WeaponAttachment.ExtendedMag | WeaponAttachment.Suppressor | WeaponAttachment.RedDot;
        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.ArmorPiercing);
        Assert.AreEqual(WeaponAttachment.ArmorPiercing | WeaponAttachment.Suppressor | WeaponAttachment.RedDot, fit, "AP displaces the extended mag");

        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.DrumMag);
        Assert.AreEqual(WeaponAttachment.DrumMag | WeaponAttachment.Suppressor | WeaponAttachment.RedDot, fit, "a mag displaces AP");

        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.FastMag);
        Assert.AreEqual(WeaponAttachment.FastMag | WeaponAttachment.Suppressor | WeaponAttachment.RedDot, fit);

        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.FastMag);
        Assert.AreEqual(WeaponAttachment.Suppressor | WeaponAttachment.RedDot, fit, "toggling the fitted one takes it off");

        foreach (WeaponAttachment a in Mags.Concat(new[] { WeaponAttachment.ArmorPiercing }))
        {
            foreach (WeaponAttachment b in Mags.Concat(new[] { WeaponAttachment.ArmorPiercing }))
            {
                if (a == b)
                    continue;
                WeaponAttachment result = WeaponAttachments.Toggle(WeaponAttachments.Toggle(WeaponAttachment.None, a), b);
                Assert.AreEqual(b, result, a + " then " + b);
            }
        }
    }

    [Test]
    public void Sanitize_KeepsOneOfMagsAndAmmo_PreferringAMagazineOverAP()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponAttachment all = WeaponAttachment.ExtendedMag | WeaponAttachment.FastMag | WeaponAttachment.DrumMag;
        Assert.AreEqual(WeaponAttachment.ExtendedMag, WeaponAttachments.Sanitize(rifle, all | WeaponAttachment.ArmorPiercing), "the first mag in menu order wins");
        Assert.AreEqual(WeaponAttachment.FastMag, WeaponAttachments.Sanitize(rifle, WeaponAttachment.DrumMag | WeaponAttachment.FastMag), "menu order decides");
        Assert.AreEqual(WeaponAttachment.FastMag, WeaponAttachments.Sanitize(rifle, WeaponAttachment.FastMag | WeaponAttachment.ArmorPiercing), "fast mag + AP keeps the mag");
        Assert.AreEqual(WeaponAttachment.DrumMag, WeaponAttachments.Sanitize(rifle, WeaponAttachment.DrumMag | WeaponAttachment.ArmorPiercing), "drum + AP keeps the drum");
        Assert.AreEqual(WeaponAttachment.ExtendedMag, WeaponAttachments.Sanitize(rifle, WeaponAttachment.ExtendedMag | WeaponAttachment.ArmorPiercing));
        Assert.AreEqual(WeaponAttachment.ArmorPiercing, WeaponAttachments.Sanitize(rifle, WeaponAttachment.ArmorPiercing), "AP alone stays");
        Assert.AreEqual(WeaponAttachment.FastMag | WeaponAttachment.Suppressor | WeaponAttachment.RedDot,
            WeaponAttachments.Sanitize(rifle, WeaponAttachment.FastMag | WeaponAttachment.ArmorPiercing | WeaponAttachment.Suppressor | WeaponAttachment.RedDot));
    }

    // ------------------------------------------------------------ compatibility

    [Test]
    public void Compatibility_PerWeaponType()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig pistol = NewConfig(WeaponType.Pistol, 12);
        WeaponConfig tube = NewConfig(WeaponType.Shotgun, 8, 80f);
        tube.perShellReload = true;
        WeaponConfig knife = NewConfig(WeaponType.Melee, 0, 0f);
        WeaponConfig launcher = NewConfig(WeaponType.Launcher, 1, 30f);
        WeaponConfig bolt = NewConfig(WeaponType.Sniper, 5, 60f);

        foreach (WeaponAttachment kind in new[] { WeaponAttachment.FastMag, WeaponAttachment.DrumMag, WeaponAttachment.ArmorPiercing })
        {
            Assert.IsTrue(WeaponAttachments.IsAllowed(rifle, kind), "rifle " + kind);
            Assert.IsTrue(WeaponAttachments.IsAllowed(pistol, kind), "pistol " + kind);
            Assert.IsTrue(WeaponAttachments.IsAllowed(bolt, kind), "bolt " + kind);
            Assert.IsFalse(WeaponAttachments.IsAllowed(knife, kind), "knife " + kind);
            Assert.IsFalse(WeaponAttachments.IsAllowed(launcher, kind), "launcher " + kind);
        }

        Assert.IsFalse(WeaponAttachments.IsAllowed(tube, WeaponAttachment.FastMag), "tube-fed shotguns have no magazine to swap");
        Assert.IsFalse(WeaponAttachments.IsAllowed(tube, WeaponAttachment.DrumMag));
        Assert.IsFalse(WeaponAttachments.IsAllowed(tube, WeaponAttachment.ArmorPiercing), "shotgun pellets take no AP rounds");
        Assert.AreEqual(WeaponAttachment.None, WeaponAttachments.Sanitize(knife, WeaponAttachment.DrumMag | WeaponAttachment.ArmorPiercing));
    }

    [Test]
    public void ExistingRules_StayTheSame()
    {
        WeaponConfig scoped = NewConfig(WeaponType.Sniper, 5, 60f);
        scoped.name = "SniperScoped";
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        Assert.IsTrue(WeaponAttachments.IsAllowed(rifle, WeaponAttachment.RedDot));
        Assert.IsTrue(WeaponAttachments.IsAllowed(rifle, WeaponAttachment.ExtendedMag));
        Assert.IsTrue(WeaponAttachments.IsAllowed(rifle, WeaponAttachment.Suppressor));
        Assert.AreEqual(1, (int)WeaponAttachment.ExtendedMag);
        Assert.AreEqual(2, (int)WeaponAttachment.RedDot);
        Assert.AreEqual(4, (int)WeaponAttachment.Suppressor);
    }

    // ------------------------------------------------------------ stats

    [Test]
    public void FastMag_ReloadsFaster_KeepsCapacity_AndOnlyThat()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.FastMag);

        Assert.AreNotSame(rifle, fitted);
        Assert.AreEqual(30, fitted.magazineSize);
        Assert.AreEqual(2.2f * WeaponAttachments.FastMagReload, fitted.reloadTime, 0.0001f);
        Assert.AreEqual(1.8f * WeaponAttachments.FastMagReload, fitted.tacticalReloadTime, 0.0001f);
        Assert.AreEqual(1.5f * WeaponAttachments.FastMagReload, fitted.reloadAmmoTime, 0.0001f);
        Assert.Less(fitted.reloadTime, rifle.reloadTime);
        Assert.AreEqual(rifle.damage, fitted.damage);
        Assert.AreEqual(rifle.range, fitted.range);
        Assert.AreEqual(1f, fitted.switchTimeMultiplier);
        Assert.AreEqual(0f, fitted.coverPierceDepth);
    }

    [Test]
    public void DrumMag_GrowsTheMagazineBeyondTheExtendedMag_AndSlowsReloadAndSwitching()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig extended = WeaponAttachments.Apply(rifle, WeaponAttachment.ExtendedMag);
        WeaponConfig drum = WeaponAttachments.Apply(rifle, WeaponAttachment.DrumMag);

        Assert.AreEqual(30 + 2 * rifle.extendedMagBonus, drum.magazineSize);
        Assert.Greater(drum.magazineSize, extended.magazineSize);
        Assert.AreEqual(2.2f * WeaponAttachments.DrumMagReload, drum.reloadTime, 0.0001f);
        Assert.Greater(drum.reloadTime, extended.reloadTime);
        Assert.AreEqual(WeaponAttachments.DrumMagSwitch, drum.switchTimeMultiplier, 0.0001f);
        Assert.AreEqual(1f, extended.switchTimeMultiplier);
        Assert.AreEqual(1f, rifle.switchTimeMultiplier, "the asset is never edited");
    }

    [Test]
    public void DrumMag_UsesTheConfigsMode_FlatOrProportional()
    {
        WeaponConfig dmr = NewConfig(WeaponType.Sniper, 10, 180f);
        dmr.extendedMagMode = ExtendedMagMode.Proportional;
        dmr.extendedMagMultiplier = 1.5f;
        Assert.AreEqual(15, WeaponAttachments.ExtendedMagSize(dmr));
        Assert.AreEqual(20, WeaponAttachments.DrumMagSize(dmr));
        Assert.AreEqual(20, WeaponAttachments.Apply(dmr, WeaponAttachment.DrumMag).magazineSize);

        WeaponConfig smg = NewConfig(WeaponType.SMG, 25, 900f);
        smg.extendedMagBonus = 15;
        Assert.AreEqual(55, WeaponAttachments.DrumMagSize(smg));

        WeaponConfig single = NewConfig(WeaponType.Sniper, 1, 40f);
        Assert.AreEqual(1, WeaponAttachments.DrumMagSize(single));
    }

    [Test]
    public void ArmorPiercing_ShortensRange_AndSetsCoverPiercing_WithoutTouchingDamage()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.ArmorPiercing);

        Assert.AreEqual(100f * WeaponAttachments.ArmorPiercingRange, fitted.range, 0.0001f);
        Assert.AreEqual(rifle.damage, fitted.damage);
        Assert.AreEqual(WeaponAttachments.ArmorPiercingDepth, fitted.coverPierceDepth, 0.0001f);
        Assert.AreEqual(WeaponAttachments.ArmorPiercingRetention, fitted.coverPierceRetention, 0.0001f);
        Assert.AreEqual(0f, rifle.coverPierceDepth, "the asset is never edited");
        Assert.AreEqual(rifle.magazineSize, fitted.magazineSize);

        float distance = 80f;
        Assert.Less(fitted.FalloffAt(distance), rifle.FalloffAt(distance), "the same distance is further into the curve");
    }

    [Test]
    public void AmmoStillStacks_WithTheMuzzleDevice()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.ArmorPiercing | WeaponAttachment.Suppressor);

        Assert.AreEqual(100f * WeaponAttachments.ArmorPiercingRange * WeaponAttachments.SuppressorRange, fitted.range, 0.001f);
        Assert.Greater(fitted.coverPierceDepth, 0f);
        Assert.AreEqual(WeaponAttachment.ArmorPiercing | WeaponAttachment.Suppressor, fitted.attachments);
    }

    [Test]
    public void ApplyingAConflictingFit_ResolvesToTheMagazine_AndLeavesNoApStats()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);

        WeaponConfig fastAp = WeaponAttachments.Apply(rifle, WeaponAttachment.FastMag | WeaponAttachment.ArmorPiercing);
        Assert.AreEqual(WeaponAttachment.FastMag, fastAp.attachments);
        Assert.AreSame(WeaponAttachments.Apply(rifle, WeaponAttachment.FastMag), fastAp, "the same fit shares one config");
        Assert.AreEqual(0f, fastAp.coverPierceDepth);
        Assert.AreEqual(rifle.range, fastAp.range);
        Assert.AreEqual(2.2f * WeaponAttachments.FastMagReload, fastAp.reloadTime, 0.0001f);

        WeaponConfig drumAp = WeaponAttachments.Apply(rifle, WeaponAttachment.DrumMag | WeaponAttachment.ArmorPiercing);
        Assert.AreEqual(WeaponAttachment.DrumMag, drumAp.attachments);
        Assert.AreEqual(70, drumAp.magazineSize);
        Assert.AreEqual(0f, drumAp.coverPierceDepth);
        Assert.AreEqual(rifle.range, drumAp.range);
    }

    [Test]
    public void Describe_StatesTheNumbers()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        StringAssert.Contains("-30%", WeaponAttachments.Describe(WeaponAttachment.FastMag, rifle));
        StringAssert.Contains("30", WeaponAttachments.Describe(WeaponAttachment.FastMag, rifle));
        string drum = WeaponAttachments.Describe(WeaponAttachment.DrumMag, rifle);
        StringAssert.Contains("30 > 70", drum);
        StringAssert.Contains("25%", drum);
        StringAssert.Contains("35%", drum);
        string ap = WeaponAttachments.Describe(WeaponAttachment.ArmorPiercing, rifle);
        StringAssert.Contains("0.6 m", ap);
        StringAssert.Contains("70%", ap);
        StringAssert.Contains("-15%", ap);
        Assert.AreEqual("Fast Mag", WeaponAttachments.DisplayName(WeaponAttachment.FastMag));
        Assert.AreEqual("Armour Piercing Rounds", WeaponAttachments.DisplayName(WeaponAttachment.ArmorPiercing));
    }

    // ------------------------------------------------------------ bots

    [Test]
    public void BotRolls_AssaultPicksMagazines_Exclusively()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponAttachment magMask = WeaponAttachments.SlotMask(AttachmentSlot.Magazine);
        int withMag = 0;
        for (int seed = 0; seed < 300; seed++)
        {
            WeaponAttachment rolled = WeaponAttachments.RollForBot(new System.Random(seed), rifle, BotClass.Assault);
            WeaponAttachment mag = rolled & magMask;
            Assert.AreEqual(mag, WeaponAttachments.InSlot(rolled, AttachmentSlot.Magazine));
            int bits = 0;
            for (int bit = 1; bit <= (int)magMask; bit <<= 1)
            {
                if ((mag & (WeaponAttachment)bit) != 0)
                    bits++;
            }

            Assert.LessOrEqual(bits, 1, "seed " + seed + " kept one magazine choice");
            if (mag != WeaponAttachment.None)
                withMag++;
        }

        Assert.Greater(withMag, 80, "assault bots often take a magazine or ammo");
    }

    // ------------------------------------------------------------ visuals

    [Test]
    public void Visuals_BuildTheMagazineParts_AndRemoveThem()
    {
        var gun = new GameObject("MagGun");
        created.Add(gun);
        var magazine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        magazine.name = "Magazine";
        magazine.transform.SetParent(gun.transform, false);
        magazine.transform.localScale = new Vector3(0.04f, 0.15f, 0.06f);
        magazine.transform.localPosition = new Vector3(0f, -0.1f, 0.05f);
        var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barrel.transform.SetParent(gun.transform, false);
        barrel.transform.localScale = new Vector3(0.04f, 0.04f, 0.5f);
        barrel.transform.localPosition = new Vector3(0f, 0f, 0.25f);
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);

        var expected = new Dictionary<WeaponAttachment, string[]>
        {
            { WeaponAttachment.ExtendedMag, new[] { AttachmentVisuals.MagExtensionName } },
            { WeaponAttachment.FastMag, new[] { AttachmentVisuals.FastMagName } },
            { WeaponAttachment.DrumMag, new[] { AttachmentVisuals.DrumMagName } },
            { WeaponAttachment.ArmorPiercing, new[] { AttachmentVisuals.ArmorPiercingName } }
        };

        foreach (KeyValuePair<WeaponAttachment, string[]> pair in expected)
        {
            AttachmentVisuals.Build(gun.transform, null, rifle, pair.Key);
            foreach (KeyValuePair<WeaponAttachment, string[]> other in expected)
            {
                foreach (string part in other.Value)
                    Assert.AreEqual(other.Key == pair.Key, AttachmentVisuals.FindPart(gun.transform, part) != null, pair.Key + " vs " + part);
            }

            foreach (string part in pair.Value)
                Assert.AreEqual(0, AttachmentVisuals.FindPart(gun.transform, part).GetComponentsInChildren<Collider>().Length, part);
        }

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.None);
        foreach (string[] parts in expected.Values)
        {
            foreach (string part in parts)
                Assert.IsNull(AttachmentVisuals.FindPart(gun.transform, part));
        }
    }

    // ------------------------------------------------------------ persistence and old saves

    [Test]
    public void Selection_RoundTripsTheNewFlags_AcrossJson()
    {
        var selection = new LoadoutSelection { ClassId = "Assault", PrimaryId = "M4A1", SecondaryId = "UMP" };
        selection.SetAttachments("M4A1", WeaponAttachment.DrumMag | WeaponAttachment.Compensator);
        selection.SetAttachments("UMP", WeaponAttachment.FastMag);

        Assert.That(LoadoutSelection.TryFromJson(selection.ToJson(), out LoadoutSelection loaded), Is.True);
        Assert.AreEqual(WeaponAttachment.DrumMag | WeaponAttachment.Compensator, loaded.GetAttachments("M4A1"));
        Assert.AreEqual(WeaponAttachment.FastMag, loaded.GetAttachments("UMP"));
    }

    [Test]
    public void NewFlags_TakeNewBits_AndOldSavesStillLoad()
    {
        Assert.AreEqual(64, (int)WeaponAttachment.FastMag);
        Assert.AreEqual(128, (int)WeaponAttachment.DrumMag);
        Assert.AreEqual(256, (int)WeaponAttachment.ArmorPiercing);

        const string legacy = "{\"classId\":\"Assault\",\"primaryId\":\"M4A1\",\"secondaryId\":\"UMP\",\"skins\":[],\"attachments\":[{\"weaponId\":\"M4A1\",\"flags\":3}]}";
        Assert.That(LoadoutSelection.TryFromJson(legacy, out LoadoutSelection loaded), Is.True);
        Assert.AreEqual(WeaponAttachment.ExtendedMag | WeaponAttachment.RedDot, loaded.GetAttachments("M4A1"));
    }

    [Test]
    public void Normalize_ResolvesAConflictingSave_ToOneOfTheFour_AndDropsAmmoOnTheKnife()
    {
        var riflePrefab = new GameObject("MagRiflePrefab");
        var knifePrefab = new GameObject("MagKnifePrefab");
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
            new LoadoutWeaponEntry { prefab = knifePrefab, config = NewConfig(WeaponType.Melee, 0, 0f) }
        };
        catalog.classes = new[] { classDefinition };

        var selection = new LoadoutSelection { ClassId = "Gunner", PrimaryId = riflePrefab.name, SecondaryId = knifePrefab.name };
        selection.SetAttachments(riflePrefab.name, WeaponAttachment.FastMag | WeaponAttachment.DrumMag | WeaponAttachment.ArmorPiercing);
        selection.SetAttachments(knifePrefab.name, WeaponAttachment.ArmorPiercing | WeaponAttachment.DrumMag);
        catalog.Normalize(selection);

        Assert.AreEqual(WeaponAttachment.FastMag, selection.GetAttachments(riflePrefab.name), "the magazine beats AP in an old conflicting save");
        Assert.AreEqual(WeaponAttachment.None, selection.GetAttachments(knifePrefab.name));
    }
}
