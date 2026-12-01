using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class WeaponAttachmentTests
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

    private WeaponConfig NewConfig(string name, WeaponType type, float fireRate = 600f)
    {
        var config = ScriptableObject.CreateInstance<WeaponConfig>();
        config.name = name;
        config.weaponName = name;
        config.weaponType = type;
        config.fireRate = fireRate;
        config.damage = 30f;
        config.range = 100f;
        config.magazineSize = 30;
        config.reloadTime = 2.2f;
        config.tacticalReloadTime = 1.8f;
        config.reloadAmmoTime = 1.5f;
        config.adsSpeed = 0.2f;
        config.adsSpread = 0.5f;
        config.fireSoundVolume = 1f;
        config.damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.5f);
        created.Add(config);
        return config;
    }

    private WeaponConfig Rifle() => NewConfig("Rifle", WeaponType.AssaultRifle);
    private WeaponConfig BoltSniper() => Proportional(NewConfig("Bolt", WeaponType.Sniper, 60f));
    private WeaponConfig Dmr() => Proportional(NewConfig("Dmr", WeaponType.Sniper, 180f));

    private static WeaponConfig Proportional(WeaponConfig config)
    {
        config.extendedMagMode = ExtendedMagMode.Proportional;
        config.extendedMagMultiplier = 1.5f;
        return config;
    }

    // ------------------------------------------------------------ rules

    [Test]
    public void Rifle_TakesEveryAttachment()
    {
        WeaponConfig rifle = Rifle();
        Assert.That(WeaponAttachments.AllowedFor(rifle), Is.EquivalentTo(new[]
        {
            WeaponAttachment.ExtendedMag, WeaponAttachment.FastMag, WeaponAttachment.DrumMag, WeaponAttachment.RedDot,
            WeaponAttachment.Holographic, WeaponAttachment.Scope2x, WeaponAttachment.Scope4x, WeaponAttachment.Thermal,
            WeaponAttachment.Suppressor, WeaponAttachment.Compensator, WeaponAttachment.FlashHider, WeaponAttachment.MuzzleBrake,
            WeaponAttachment.ArmorPiercing, WeaponAttachment.VerticalGrip, WeaponAttachment.AngledGrip,
            WeaponAttachment.LongBarrel, WeaponAttachment.Stock
        }));
    }

    [Test]
    public void ScopedSnipers_NeverTakeARedDot()
    {
        foreach (WeaponConfig scoped in new[] { BoltSniper(), Dmr() })
        {
            Assert.That(WeaponAttachments.IsAllowed(scoped, WeaponAttachment.RedDot), Is.False, scoped.name + " already has a scope");
            Assert.That(WeaponAttachments.IsAllowed(scoped, WeaponAttachment.Suppressor), Is.True);
            Assert.That(WeaponAttachments.IsAllowed(scoped, WeaponAttachment.ExtendedMag), Is.True);
            Assert.That(WeaponAttachments.Sanitize(scoped, WeaponAttachment.RedDot | WeaponAttachment.Suppressor), Is.EqualTo(WeaponAttachment.Suppressor));
        }
    }

    [Test]
    public void ExplicitScopeOnARifle_BlocksTheRedDotToo()
    {
        WeaponConfig rifle = Rifle();
        rifle.scopeMagnifications = new[] { 4f };
        Assert.That(WeaponAttachments.IsAllowed(rifle, WeaponAttachment.RedDot), Is.False);
    }

    [Test]
    public void TubeShotgun_HasNoExtendedMag_ButTakesTheRest()
    {
        WeaponConfig shotgun = NewConfig("Shotgun", WeaponType.Shotgun, 80f);
        shotgun.perShellReload = true;
        Assert.That(WeaponAttachments.IsAllowed(shotgun, WeaponAttachment.ExtendedMag), Is.False);
        Assert.That(WeaponAttachments.IsAllowed(shotgun, WeaponAttachment.RedDot), Is.True);
        Assert.That(WeaponAttachments.IsAllowed(shotgun, WeaponAttachment.Suppressor), Is.True);
    }

    [Test]
    public void KnivesAndLaunchers_TakeNothing()
    {
        WeaponConfig knife = NewConfig("Knife", WeaponType.Melee);
        WeaponConfig launcher = NewConfig("Launcher", WeaponType.Launcher);
        Assert.That(WeaponAttachments.AllowedFor(knife), Is.Empty);
        Assert.That(WeaponAttachments.AllowedFor(launcher), Is.Empty);
        Assert.That(WeaponAttachments.AllowedFor(null), Is.Empty);
        Assert.That(WeaponAttachments.Sanitize(knife, (WeaponAttachment)7), Is.EqualTo(WeaponAttachment.None));
    }

    // ------------------------------------------------------------ stats

    [Test]
    public void NothingFitted_ReturnsTheAssetItself()
    {
        WeaponConfig rifle = Rifle();
        Assert.AreSame(rifle, WeaponAttachments.Apply(rifle, WeaponAttachment.None));
        Assert.AreSame(rifle, WeaponAttachments.Apply(rifle, (WeaponAttachment)0));
        Assert.That(WeaponAttachments.Fitted(rifle), Is.EqualTo(WeaponAttachment.None));
    }

    [Test]
    public void ExtendedMag_GrowsTheMagazine_AndSlowsTheReload()
    {
        WeaponConfig rifle = Rifle();
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.ExtendedMag);

        Assert.AreNotSame(rifle, fitted);
        Assert.AreEqual(50, fitted.magazineSize, "30 + 20");
        Assert.AreEqual(2.2f * WeaponAttachments.ExtendedMagReloadTime, fitted.reloadTime, 0.0001f);
        Assert.AreEqual(1.8f * WeaponAttachments.ExtendedMagReloadTime, fitted.tacticalReloadTime, 0.0001f);
        Assert.AreEqual(1.5f * WeaponAttachments.ExtendedMagReloadTime, fitted.reloadAmmoTime, 0.0001f);
        Assert.Greater(fitted.reloadTime, rifle.reloadTime);
        Assert.AreEqual(fitted.damage, rifle.damage, "only the magazine and reload change");
        Assert.That(WeaponAttachments.Has(fitted, WeaponAttachment.ExtendedMag), Is.True);
        Assert.That(WeaponAttachments.Has(fitted, WeaponAttachment.Suppressor), Is.False);
    }

    [Test]
    public void ExtendedMag_FlatBonusMode_AddsExactlyTwentyRounds_OnEveryMagazineSize()
    {
        Assert.AreEqual(ExtendedMagMode.FlatBonus, Rifle().extendedMagMode, "flat is the default");
        Assert.AreEqual(20, Rifle().extendedMagBonus);
        foreach (int size in new[] { 2, 5, 10, 20, 30, 100 })
        {
            WeaponConfig gun = Rifle();
            gun.magazineSize = size;
            Assert.AreEqual(size + 20, WeaponAttachments.Apply(gun, WeaponAttachment.ExtendedMag).magazineSize, "mag " + size);
            Assert.AreEqual(size + 20, WeaponAttachments.ExtendedMagSize(gun));
        }

        WeaponConfig single = Rifle();
        single.magazineSize = 1;
        Assert.AreEqual(1, WeaponAttachments.ExtendedMagSize(single), "a single-shot weapon stays single-shot");
    }

    [Test]
    public void ExtendedMag_ProportionalMode_ScalesAndRoundsUp()
    {
        WeaponConfig bolt = BoltSniper();
        bolt.magazineSize = 5;
        Assert.AreEqual(8, WeaponAttachments.Apply(bolt, WeaponAttachment.ExtendedMag).magazineSize, "5 x 1.5 = 7.5, rounded up");

        WeaponConfig dmr = Dmr();
        dmr.magazineSize = 10;
        Assert.AreEqual(15, WeaponAttachments.Apply(dmr, WeaponAttachment.ExtendedMag).magazineSize);

        dmr.extendedMagMultiplier = 2f;
        dmr.magazineSize = 10;
        Assert.AreEqual(20, WeaponAttachments.ExtendedMagSize(dmr), "the multiplier is data, not a constant");
    }

    [Test]
    public void ExtendedMag_ModeAndNumbersComeFromTheConfig()
    {
        WeaponConfig gun = Rifle();
        gun.magazineSize = 30;
        gun.extendedMagBonus = 12;
        Assert.AreEqual(42, WeaponAttachments.Apply(gun, WeaponAttachment.ExtendedMag).magazineSize);

        gun.extendedMagMode = ExtendedMagMode.Proportional;
        gun.extendedMagMultiplier = 1.5f;
        Assert.AreEqual(45, WeaponAttachments.ExtendedMagSize(gun));
    }

    [Test]
    public void ExtendedMag_ShippedWeaponConfigs_BoltAndDmrAreProportional_EverythingElseFlat()
    {
        string[] proportional = { "BoltActionSniperConfig", "DMRSniperConfig" };
        string[] flat = { "M4A1Config", "SCARConfig", "UMPConfig", "LMGConfig" };
        int[] expectedFlat = { 50, 40, 50, 120 };
        int[] expectedProportional = { 8, 15 };

        for (int i = 0; i < proportional.Length; i++)
        {
            WeaponConfig config = LoadShippedConfig(proportional[i]);
            Assert.AreEqual(ExtendedMagMode.Proportional, config.extendedMagMode, proportional[i]);
            Assert.AreEqual(expectedProportional[i], WeaponAttachments.Apply(config, WeaponAttachment.ExtendedMag).magazineSize, proportional[i]);
        }

        for (int i = 0; i < flat.Length; i++)
        {
            WeaponConfig config = LoadShippedConfig(flat[i]);
            Assert.AreEqual(ExtendedMagMode.FlatBonus, config.extendedMagMode, flat[i]);
            Assert.AreEqual(expectedFlat[i], WeaponAttachments.Apply(config, WeaponAttachment.ExtendedMag).magazineSize, flat[i]);
        }
    }

    private static WeaponConfig LoadShippedConfig(string assetName)
    {
        string[] guids = UnityEditor.AssetDatabase.FindAssets(assetName + " t:WeaponConfig");
        Assert.IsNotEmpty(guids, assetName);
        return UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponConfig>(UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
    }

    [Test]
    public void ExtendedMag_BotGuns_StartFullAndRefillToTheBiggerMagazine()
    {
        WeaponConfig rifle = Rifle();
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.ExtendedMag);
        BotSettings settings = BotSettings.CreatePreset(BotDifficulty.Normal);
        try
        {
            var gun = new BotGun(fitted, settings, new System.Random(3));
            Assert.AreEqual(50, gun.MagazineSize);
            Assert.AreEqual(50, gun.Ammo, "a bot spawns with a full extended mag");

            Assert.IsTrue(gun.TryFire(10f));
            Assert.AreEqual(49, gun.Ammo);
            gun.Refill();
            Assert.AreEqual(50, gun.Ammo, "a respawn / round start refills to it");

            gun.TryFire(20f);
            Assert.IsTrue(gun.TryStartReload(30f));
            gun.Tick(30f + BotGun.ReloadDuration(fitted, gun.Ammo) + 0.1f, 0.02f);
            Assert.AreEqual(50, gun.Ammo, "a reload tops it up to the extended size");
        }
        finally
        {
            Object.DestroyImmediate(settings);
        }
    }

    [Test]
    public void RedDot_AimsFasterAndTighter()
    {
        WeaponConfig rifle = Rifle();
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.RedDot);

        Assert.Less(fitted.adsSpeed, rifle.adsSpeed);
        Assert.Less(fitted.adsSpread, rifle.adsSpread);
        Assert.AreEqual(0.2f * WeaponAttachments.RedDotAdsSpeed, fitted.adsSpeed, 0.0001f);
        Assert.AreEqual(0.5f * WeaponAttachments.RedDotAdsSpread, fitted.adsSpread, 0.0001f);
        Assert.AreEqual(rifle.magazineSize, fitted.magazineSize);
    }

    [Test]
    public void Suppressor_TradesDamageAndRangeForQuiet()
    {
        WeaponConfig rifle = Rifle();
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor);

        Assert.AreEqual(30f * WeaponAttachments.SuppressorDamage, fitted.damage, 0.0001f);
        Assert.AreEqual(100f * WeaponAttachments.SuppressorRange, fitted.range, 0.0001f);
        Assert.AreEqual(WeaponAttachments.SuppressorVolume, fitted.fireSoundVolume, 0.0001f);
        Assert.Less(fitted.FalloffAt(60f), rifle.FalloffAt(60f), "damage falls off over a shorter distance");
        Assert.AreEqual(rifle.FalloffAt(60f), fitted.FalloffAt(60f * WeaponAttachments.SuppressorRange), 0.01f, "the curve is the same, squeezed into the shorter range");
        Assert.That(WeaponAttachments.IsSuppressed(fitted), Is.True);
        Assert.That(WeaponAttachments.IsSuppressed(rifle), Is.False);
    }

    [Test]
    public void Attachments_Combine()
    {
        WeaponConfig rifle = Rifle();
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.ExtendedMag | WeaponAttachment.RedDot | WeaponAttachment.Suppressor);

        Assert.AreEqual(50, fitted.magazineSize);
        Assert.Less(fitted.adsSpeed, rifle.adsSpeed);
        Assert.Less(fitted.damage, rifle.damage);
        Assert.AreEqual((WeaponAttachment)7, WeaponAttachments.Fitted(fitted));
    }

    [Test]
    public void FittingNeverTouchesTheAsset()
    {
        WeaponConfig rifle = Rifle();
        WeaponAttachments.Apply(rifle, (WeaponAttachment)7);

        Assert.AreEqual(30, rifle.magazineSize);
        Assert.AreEqual(30f, rifle.damage);
        Assert.AreEqual(0.2f, rifle.adsSpeed);
        Assert.AreEqual(WeaponAttachment.None, rifle.attachments);
        Assert.IsNull(rifle.attachmentBase);
    }

    [Test]
    public void SameFit_SharesOneCopy_AndRefittingStartsFromTheAsset()
    {
        WeaponConfig rifle = Rifle();
        WeaponConfig a = WeaponAttachments.Apply(rifle, WeaponAttachment.ExtendedMag);
        WeaponConfig b = WeaponAttachments.Apply(rifle, WeaponAttachment.ExtendedMag);
        Assert.AreSame(a, b);

        WeaponConfig refit = WeaponAttachments.Apply(a, WeaponAttachment.Suppressor);
        Assert.AreSame(rifle, refit.BaseConfig);
        Assert.AreEqual(30, refit.magazineSize, "the old fit is not stacked on the new one");
        Assert.AreSame(rifle, WeaponAttachments.Apply(a, WeaponAttachment.None));
    }

    [Test]
    public void InvalidAttachments_AreDroppedWhenFitting()
    {
        WeaponConfig bolt = BoltSniper();
        WeaponConfig fitted = WeaponAttachments.Apply(bolt, WeaponAttachment.RedDot | WeaponAttachment.Suppressor);
        Assert.AreEqual(WeaponAttachment.Suppressor, fitted.attachments);
        Assert.AreSame(bolt, WeaponAttachments.Apply(bolt, WeaponAttachment.RedDot), "a red dot alone on a scoped rifle fits nothing");
    }

    [Test]
    public void Describe_MentionsTheNumbers()
    {
        WeaponConfig rifle = Rifle();
        StringAssert.Contains("+20 rounds (30 > 50)", WeaponAttachments.Describe(WeaponAttachment.ExtendedMag, rifle));
        WeaponConfig bolt = BoltSniper();
        bolt.magazineSize = 5;
        StringAssert.Contains("+50% capacity (5 > 8)", WeaponAttachments.Describe(WeaponAttachment.ExtendedMag, bolt));
        StringAssert.Contains("12%", WeaponAttachments.Describe(WeaponAttachment.RedDot, rifle));
        StringAssert.Contains("-8%", WeaponAttachments.Describe(WeaponAttachment.Suppressor, rifle));
    }

    [Test]
    public void RedDotReticle_FadesInWhileAiming()
    {
        Assert.AreEqual(0f, WeaponAttachmentHost.ReticleAlpha(0f));
        Assert.AreEqual(0f, WeaponAttachmentHost.ReticleAlpha(0.3f));
        Assert.Greater(WeaponAttachmentHost.ReticleAlpha(0.6f), 0f);
        Assert.AreEqual(1f, WeaponAttachmentHost.ReticleAlpha(1f));
    }

    // ------------------------------------------------------------ suppressed effects

    [Test]
    public void SuppressedGun_HasATinyFlashAndAFaintTracer()
    {
        WeaponConfig rifle = Rifle();
        WeaponFxProfile loud = WeaponFxProfile.For(rifle);
        WeaponFxProfile quiet = WeaponFxProfile.For(WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor));

        Assert.AreEqual(loud.flashScale * WeaponAttachments.SuppressorFlash, quiet.flashScale, 0.0001f);
        Assert.Less(quiet.flashLightIntensity, loud.flashLightIntensity);
        Assert.Less(quiet.tracerWidth, loud.tracerWidth);
        Assert.Less(quiet.tracerLength, loud.tracerLength);
        Assert.Less(quiet.tracerColor.a, loud.tracerColor.a);
    }

    [Test]
    public void OtherAttachments_LeaveTheEffectsAlone()
    {
        WeaponConfig rifle = Rifle();
        WeaponFxProfile plain = WeaponFxProfile.For(rifle);
        WeaponFxProfile fitted = WeaponFxProfile.For(WeaponAttachments.Apply(rifle, WeaponAttachment.ExtendedMag | WeaponAttachment.RedDot));
        Assert.AreEqual(plain.flashScale, fitted.flashScale);
        Assert.AreEqual(plain.tracerWidth, fitted.tracerWidth);
    }

    // ------------------------------------------------------------ models

    [Test]
    public void Visuals_BuildTheFittedPartsOnAnyGun()
    {
        var gun = new GameObject("Gun");
        created.Add(gun);
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(gun.transform, false);
        body.transform.localScale = new Vector3(0.05f, 0.09f, 0.8f);
        GameObject magazine = GameObject.CreatePrimitive(PrimitiveType.Cube);
        magazine.name = "Magazine";
        magazine.transform.SetParent(gun.transform, false);
        magazine.transform.localPosition = new Vector3(0f, -0.12f, 0.05f);
        magazine.transform.localScale = new Vector3(0.03f, 0.13f, 0.05f);

        WeaponConfig rifle = Rifle();
        var muzzle = new GameObject("MuzzlePoint").transform;
        muzzle.SetParent(gun.transform, false);
        muzzle.localPosition = new Vector3(0f, 0.01f, 0.4f);

        GameObject container = AttachmentVisuals.Build(gun.transform, muzzle, rifle, (WeaponAttachment)7);
        Assert.IsNotNull(container);

        Transform suppressor = AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.SuppressorName);
        Transform sight = AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.RedDotName);
        Transform extension = AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.MagExtensionName);
        Assert.IsNotNull(suppressor);
        Assert.IsNotNull(sight);
        Assert.IsNotNull(extension);
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.RedDotGlassName));

        Assert.AreEqual(0.4f, container.transform.localPosition.z, 0.001f, "the parts hang off the muzzle");
        Assert.Greater(gun.transform.InverseTransformPoint(suppressor.position).z, 0.4f - 0.001f);
        Vector3 sightLocal = gun.transform.InverseTransformPoint(sight.position);
        Assert.Less(sightLocal.z, 0.4f, "the sight sits behind the muzzle");
        Assert.Greater(sightLocal.y, 0.02f, "and above the barrel");
        Assert.Less(gun.transform.InverseTransformPoint(extension.position).y, -0.12f, "the longer magazine reaches below the old one");

        Assert.That(extension.parent, Is.EqualTo(magazine.transform), "it moves with the magazine");
        Assert.AreEqual(0, extension.GetComponentsInChildren<Collider>().Length);
    }

    [Test]
    public void Visuals_Rebuild_ReplacesAndRemovesParts()
    {
        var gun = new GameObject("Gun");
        created.Add(gun);
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.transform.SetParent(gun.transform, false);
        body.transform.localScale = new Vector3(0.05f, 0.09f, 0.8f);
        WeaponConfig rifle = Rifle();

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.Suppressor);
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.SuppressorName));

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.RedDot);
        Assert.IsNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.SuppressorName));
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.RedDotName));
        Assert.AreEqual(1, gun.transform.Find(AttachmentVisuals.RootName) != null ? 1 : 0);

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.None);
        Assert.IsNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.RedDotName));
        Assert.IsNull(gun.transform.Find(AttachmentVisuals.RootName));
    }

    [Test]
    public void RedDotGlass_IsNeverSkinned()
    {
        var gun = new GameObject("Gun");
        created.Add(gun);
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.transform.SetParent(gun.transform, false);
        body.transform.localScale = new Vector3(0.05f, 0.09f, 0.8f);
        AttachmentVisuals.Build(gun.transform, null, Rifle(), WeaponAttachment.RedDot);

        Renderer glass = AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.RedDotGlassName).GetComponent<Renderer>();
        Assert.That(WeaponGlass.IsGlassSlot(glass, glass.sharedMaterial), Is.True);
    }

    // ------------------------------------------------------------ persistence

    [Test]
    public void Selection_KeepsAttachmentsPerWeapon_AcrossJson()
    {
        var selection = new LoadoutSelection { ClassId = "Assault", PrimaryId = "M4A1", SecondaryId = "UMP" };
        selection.SetAttachments("M4A1", WeaponAttachment.RedDot | WeaponAttachment.Suppressor);
        selection.SetAttachments("UMP", WeaponAttachment.ExtendedMag);

        Assert.That(LoadoutSelection.TryFromJson(selection.ToJson(), out LoadoutSelection loaded), Is.True);
        Assert.AreEqual(WeaponAttachment.RedDot | WeaponAttachment.Suppressor, loaded.GetAttachments("M4A1"));
        Assert.AreEqual(WeaponAttachment.ExtendedMag, loaded.GetAttachments("UMP"));
        Assert.AreEqual(WeaponAttachment.None, loaded.GetAttachments("Shotgun"));
        Assert.AreEqual(2, loaded.AttachmentPickCount);
    }

    [Test]
    public void Selection_SetAttachments_ReplacesAndNoneRemoves()
    {
        var selection = new LoadoutSelection();
        selection.SetAttachments("M4A1", WeaponAttachment.RedDot);
        selection.SetAttachments("M4A1", WeaponAttachment.Suppressor);
        Assert.AreEqual(1, selection.AttachmentPickCount);
        Assert.AreEqual(WeaponAttachment.Suppressor, selection.GetAttachments("M4A1"));

        selection.SetAttachments("M4A1", WeaponAttachment.None);
        Assert.AreEqual(0, selection.AttachmentPickCount);
    }

    [Test]
    public void Selection_Clone_CopiesAttachments()
    {
        var selection = new LoadoutSelection();
        selection.SetAttachments("M4A1", WeaponAttachment.ExtendedMag);
        LoadoutSelection copy = selection.Clone();
        selection.SetAttachments("M4A1", WeaponAttachment.None);

        Assert.AreEqual(WeaponAttachment.ExtendedMag, copy.GetAttachments("M4A1"));
    }

    [Test]
    public void OldSavedLoadouts_WithoutAttachments_StillLoad()
    {
        const string legacy = "{\"classId\":\"Assault\",\"primaryId\":\"M4A1\",\"secondaryId\":\"UMP\",\"skins\":[]}";
        Assert.That(LoadoutSelection.TryFromJson(legacy, out LoadoutSelection loaded), Is.True);
        Assert.AreEqual("M4A1", loaded.PrimaryId);
        Assert.AreEqual(WeaponAttachment.None, loaded.GetAttachments("M4A1"));
        loaded.SetAttachments("M4A1", WeaponAttachment.RedDot);
        Assert.AreEqual(WeaponAttachment.RedDot, loaded.GetAttachments("M4A1"));
    }

    [Test]
    public void MemoryStore_RoundTripsAttachments()
    {
        var store = new MemoryLoadoutStore();
        var selection = new LoadoutSelection { ClassId = "Assault", PrimaryId = "M4A1" };
        selection.SetAttachments("M4A1", (WeaponAttachment)7);
        selection.Save(store);

        Assert.That(LoadoutSelection.TryLoad(store, out LoadoutSelection loaded), Is.True);
        Assert.AreEqual((WeaponAttachment)7, loaded.GetAttachments("M4A1"));
    }

    [Test]
    public void Normalize_DropsAttachmentsAWeaponCannotTake_AndUnknownWeapons()
    {
        WeaponLoadoutCatalog catalog = CreateCatalog(out string rifleId, out string boltId);
        var selection = new LoadoutSelection { ClassId = "Gunner", PrimaryId = rifleId, SecondaryId = boltId };
        selection.SetAttachments(rifleId, (WeaponAttachment)7);
        selection.SetAttachments(boltId, (WeaponAttachment)7);
        selection.SetAttachments("Gone", WeaponAttachment.Suppressor);

        catalog.Normalize(selection);

        Assert.AreEqual((WeaponAttachment)7, selection.GetAttachments(rifleId));
        Assert.AreEqual(WeaponAttachment.ExtendedMag | WeaponAttachment.Suppressor, selection.GetAttachments(boltId), "no red dot on the scoped rifle");
        Assert.AreEqual(WeaponAttachment.None, selection.GetAttachments("Gone"));
        Assert.AreEqual(2, selection.AttachmentPickCount);
    }

    private WeaponLoadoutCatalog CreateCatalog(out string rifleId, out string boltId)
    {
        var riflePrefab = new GameObject("RiflePrefab");
        var boltPrefab = new GameObject("BoltPrefab");
        created.Add(riflePrefab);
        created.Add(boltPrefab);
        rifleId = riflePrefab.name;
        boltId = boltPrefab.name;

        var classDefinition = ScriptableObject.CreateInstance<ClassDefinition>();
        classDefinition.className = "Gunner";
        classDefinition.primaryWeaponPrefab = riflePrefab;
        classDefinition.secondaryWeaponPrefab = boltPrefab;
        created.Add(classDefinition);

        var catalog = ScriptableObject.CreateInstance<WeaponLoadoutCatalog>();
        created.Add(catalog);
        catalog.weapons = new[]
        {
            new LoadoutWeaponEntry { prefab = riflePrefab, config = Rifle() },
            new LoadoutWeaponEntry { prefab = boltPrefab, config = BoltSniper() }
        };
        catalog.classes = new[] { classDefinition };
        return catalog;
    }

    // ------------------------------------------------------------ bots

    [Test]
    public void BotRoll_IsSeeded_AndNeverBreaksTheRules()
    {
        WeaponConfig rifle = Rifle();
        WeaponConfig bolt = BoltSniper();
        for (int seed = 0; seed < 200; seed++)
        {
            WeaponAttachment a = WeaponAttachments.RollForBot(new System.Random(seed), bolt, BotClass.Sniper);
            WeaponAttachment b = WeaponAttachments.RollForBot(new System.Random(seed), bolt, BotClass.Sniper);
            Assert.AreEqual(a, b);
            Assert.That(a & WeaponAttachment.RedDot, Is.EqualTo(WeaponAttachment.None), "no red dot on a scoped rifle");
            Assert.AreEqual(a, WeaponAttachments.Sanitize(bolt, a));
        }

        var seen = new HashSet<WeaponAttachment>();
        for (int seed = 0; seed < 400; seed++)
            seen.Add(WeaponAttachments.RollForBot(new System.Random(seed), rifle, BotClass.Assault));
        Assert.That(seen, Does.Contain(WeaponAttachment.None));
        Assert.That(seen.Count, Is.GreaterThanOrEqualTo(6), "bots get a real mix of fits");
    }

    [Test]
    public void BotRoll_DrawsTheSameNumbersWhateverTheWeapon()
    {
        var a = new System.Random(5);
        var b = new System.Random(5);
        WeaponAttachments.RollForBot(a, Rifle(), BotClass.Assault);
        WeaponAttachments.RollForBot(b, NewConfig("Knife", WeaponType.Melee), BotClass.Assault);
        Assert.AreEqual(a.Next(), b.Next());
    }

    [Test]
    public void BotLoadout_CarriesTheFittedCopies_AndAttachmentsDoNotChangeTheRest()
    {
        var configs = new Dictionary<string, WeaponConfig>
        {
            { "m4a1", Rifle() }, { "scar", Rifle() }, { "lmg", NewConfig("Lmg", WeaponType.LMG) },
            { "ump45", NewConfig("Ump", WeaponType.SMG) }, { "shotgun", NewConfig("Shotgun", WeaponType.Shotgun, 80f) },
            { "bolt", BoltSniper() }, { "dmr", Dmr() }
        };
        System.Func<string, WeaponConfig> resolve = token => configs.TryGetValue(token, out WeaponConfig c) ? c : null;

        int fitted = 0;
        for (int seed = 0; seed < 100; seed++)
        {
            BotLoadout with = BotLoadouts.Roll(new System.Random(seed), resolve);
            BotLoadout without = BotLoadouts.Roll(new System.Random(seed), resolve, BotRoleHint.Any, false);

            Assert.AreEqual(without.Class, with.Class);
            Assert.AreEqual(without.Look, with.Look);
            Assert.AreEqual(without.PrimaryToken, with.PrimaryToken);
            Assert.AreEqual(WeaponAttachment.None, without.PrimaryAttachments);
            Assert.AreSame(configs[without.PrimaryToken], without.Primary);

            Assert.AreSame(configs[with.PrimaryToken], with.Primary.BaseConfig);
            Assert.AreEqual(with.PrimaryAttachments, WeaponAttachments.Fitted(with.Primary));
            if (with.PrimaryAttachments != WeaponAttachment.None)
                fitted++;
        }

        Assert.Greater(fitted, 20, "a good share of the bots carry attachments");
    }
}
