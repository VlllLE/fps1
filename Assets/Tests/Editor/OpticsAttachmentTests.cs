using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class OpticsAttachmentTests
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
        config.adsSpeed = 0.2f;
        config.adsSpread = 0.5f;
        config.damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.5f);
        created.Add(config);
        return config;
    }

    private static readonly WeaponAttachment[] Optics =
    {
        WeaponAttachment.RedDot, WeaponAttachment.Holographic, WeaponAttachment.Scope2x, WeaponAttachment.Scope4x, WeaponAttachment.Thermal
    };

    [Test]
    public void OpticsShareTheOpticSlot_AndKeepStableBitValues()
    {
        foreach (WeaponAttachment kind in Optics)
            Assert.AreEqual(AttachmentSlot.Optic, WeaponAttachments.SlotOf(kind), kind.ToString());
        Assert.That(WeaponAttachments.KindsIn(AttachmentSlot.Optic), Is.EqualTo(Optics));
        Assert.AreEqual(2, (int)WeaponAttachment.RedDot);
        Assert.AreEqual(8192, (int)WeaponAttachment.Holographic);
        Assert.AreEqual(16384, (int)WeaponAttachment.Scope2x);
        Assert.AreEqual(32768, (int)WeaponAttachment.Scope4x);
        Assert.AreEqual(65536, (int)WeaponAttachment.Thermal);
    }

    [Test]
    public void Toggle_OpticsDisplaceEachOther()
    {
        WeaponAttachment fit = WeaponAttachments.Toggle(WeaponAttachment.None, WeaponAttachment.RedDot);
        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.Holographic);
        Assert.AreEqual(WeaponAttachment.Holographic, fit);
        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.Scope4x);
        Assert.AreEqual(WeaponAttachment.Scope4x, fit);
        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.Thermal);
        Assert.AreEqual(WeaponAttachment.Thermal, fit);
        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.Thermal);
        Assert.AreEqual(WeaponAttachment.None, fit);
    }

    [Test]
    public void Sanitize_KeepsOneOptic_PreferringMenuOrder()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        Assert.AreEqual(WeaponAttachment.RedDot,
            WeaponAttachments.Sanitize(rifle, WeaponAttachment.RedDot | WeaponAttachment.Holographic | WeaponAttachment.Thermal));
        Assert.AreEqual(WeaponAttachment.Holographic,
            WeaponAttachments.Sanitize(rifle, WeaponAttachment.Holographic | WeaponAttachment.Scope2x));
    }

    [Test]
    public void Compatibility_PerWeaponType()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig lmg = NewConfig(WeaponType.LMG, 100);
        WeaponConfig smg = NewConfig(WeaponType.SMG, 25, 900f);
        WeaponConfig pistol = NewConfig(WeaponType.Pistol, 12);
        WeaponConfig shotgun = NewConfig(WeaponType.Shotgun, 8, 80f);
        WeaponConfig bolt = NewConfig(WeaponType.Sniper, 5, 60f);
        WeaponConfig knife = NewConfig(WeaponType.Melee, 0, 0f);

        foreach (WeaponAttachment kind in new[] { WeaponAttachment.Holographic, WeaponAttachment.Thermal })
        {
            Assert.IsTrue(WeaponAttachments.IsAllowed(rifle, kind), "rifle " + kind);
            Assert.IsTrue(WeaponAttachments.IsAllowed(smg, kind), "smg " + kind);
            Assert.IsTrue(WeaponAttachments.IsAllowed(pistol, kind), "pistol " + kind);
            Assert.IsFalse(WeaponAttachments.IsAllowed(bolt, kind), "scoped " + kind);
            Assert.IsFalse(WeaponAttachments.IsAllowed(knife, kind), "knife " + kind);
        }

        Assert.IsTrue(WeaponAttachments.IsAllowed(rifle, WeaponAttachment.Scope2x));
        Assert.IsTrue(WeaponAttachments.IsAllowed(rifle, WeaponAttachment.Scope4x));
        Assert.IsTrue(WeaponAttachments.IsAllowed(lmg, WeaponAttachment.Scope2x));
        Assert.IsFalse(WeaponAttachments.IsAllowed(smg, WeaponAttachment.Scope2x), "no magnified scope on SMG");
        Assert.IsFalse(WeaponAttachments.IsAllowed(pistol, WeaponAttachment.Scope4x));
        Assert.IsFalse(WeaponAttachments.IsAllowed(shotgun, WeaponAttachment.Scope4x));
        Assert.IsFalse(WeaponAttachments.IsAllowed(bolt, WeaponAttachment.Scope2x), "built-in scope blocks fitted scopes");
        Assert.IsTrue(WeaponAttachments.IsAllowed(rifle, WeaponAttachment.RedDot), "existing red dot unchanged");
    }

    [Test]
    public void ExplicitBuiltInScopeOnARifle_BlocksEveryOptic()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        rifle.scopeMagnifications = new[] { 2.5f };
        foreach (WeaponAttachment kind in Optics)
            Assert.IsFalse(WeaponAttachments.IsAllowed(rifle, kind), kind.ToString());
    }

    [Test]
    public void Holographic_AimsSlightlyFasterWithASofterSpread()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.Holographic);
        Assert.AreEqual(0.2f * WeaponAttachments.HoloAdsSpeed, fitted.adsSpeed, 0.0001f);
        Assert.AreEqual(0.5f * WeaponAttachments.HoloAdsSpread, fitted.adsSpread, 0.0001f);
        Assert.AreEqual(WeaponAttachment.Holographic, fitted.attachments);
    }

    [Test]
    public void MagnifiedScopes_SlowAdsAndExposeAScopeProfile()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        Assert.IsNull(ScopeProfile.For(rifle));
        Assert.IsNull(ScopeProfile.BuiltIn(rifle));

        WeaponConfig scope2 = WeaponAttachments.Apply(rifle, WeaponAttachment.Scope2x);
        Assert.That(ScopeProfile.For(scope2).Magnifications, Is.EqualTo(new[] { 2f }));
        Assert.AreEqual(0.2f * WeaponAttachments.Scope2xAdsSpeed, scope2.adsSpeed, 0.0001f);
        Assert.IsNull(ScopeProfile.BuiltIn(scope2), "built-in check ignores the fitted optic");

        WeaponConfig scope4 = WeaponAttachments.Apply(rifle, WeaponAttachment.Scope4x);
        Assert.That(ScopeProfile.For(scope4).Magnifications, Is.EqualTo(new[] { 4f }));
        Assert.AreEqual(0.2f * WeaponAttachments.Scope4xAdsSpeed, scope4.adsSpeed, 0.0001f);
    }

    [Test]
    public void Thermal_SlowsAdsSlightly_AndDescribesTheBurst()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.Thermal);
        Assert.AreEqual(0.2f * WeaponAttachments.ThermalAdsSpeed, fitted.adsSpeed, 0.0001f);
        StringAssert.Contains("4", WeaponAttachments.Describe(WeaponAttachment.Thermal, rifle));
        StringAssert.Contains("8", WeaponAttachments.Describe(WeaponAttachment.Thermal, rifle));
        StringAssert.Contains("walls", WeaponAttachments.Describe(WeaponAttachment.Thermal, rifle));
    }

    [Test]
    public void RedDotBehaviour_IsUnchanged()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.RedDot);
        Assert.AreEqual(0.2f * WeaponAttachments.RedDotAdsSpeed, fitted.adsSpeed, 0.0001f);
        Assert.AreEqual(0.5f * WeaponAttachments.RedDotAdsSpread, fitted.adsSpread, 0.0001f);
    }

    [Test]
    public void Optics_StackWithMuzzleMagazineAndHandling()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponAttachment all = WeaponAttachment.Scope2x | WeaponAttachment.Suppressor | WeaponAttachment.DrumMag
            | WeaponAttachment.VerticalGrip | WeaponAttachment.LongBarrel | WeaponAttachment.Stock;
        Assert.AreEqual(all, WeaponAttachments.Sanitize(rifle, all));
        Assert.AreEqual(all, WeaponAttachments.Apply(rifle, all).attachments);
    }

    [Test]
    public void Describe_MentionsTheNumbers()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        StringAssert.Contains("10%", WeaponAttachments.Describe(WeaponAttachment.Holographic, rifle));
        StringAssert.Contains("2x", WeaponAttachments.Describe(WeaponAttachment.Scope2x, rifle));
        StringAssert.Contains("4x", WeaponAttachments.Describe(WeaponAttachment.Scope4x, rifle));
        StringAssert.Contains("20%", WeaponAttachments.Describe(WeaponAttachment.Scope4x, rifle));
    }

    [Test]
    public void Visuals_BuildEachOptic()
    {
        var gun = new GameObject("Gun");
        created.Add(gun);
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(gun.transform, false);
        body.transform.localScale = new Vector3(0.05f, 0.09f, 0.8f);
        var muzzle = new GameObject("MuzzlePoint").transform;
        muzzle.SetParent(gun.transform, false);
        muzzle.localPosition = new Vector3(0f, 0.01f, 0.4f);
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);

        AttachmentVisuals.Build(gun.transform, muzzle, rifle, WeaponAttachment.Holographic);
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.HoloName));
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.HoloGlassName));

        AttachmentVisuals.Build(gun.transform, muzzle, rifle, WeaponAttachment.Scope2x);
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.Scope2xName));
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.ScopeGlassName));
        Assert.IsNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.HoloName));

        AttachmentVisuals.Build(gun.transform, muzzle, rifle, WeaponAttachment.Scope4x);
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.Scope4xName));

        AttachmentVisuals.Build(gun.transform, muzzle, rifle, WeaponAttachment.Thermal);
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.ThermalName));
        Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.ThermalGlassName));
    }

    [Test]
    public void OldSaveWithConflictingOptics_SanitisesToOne()
    {
        var selection = new LoadoutSelection { ClassId = "Assault", PrimaryId = "M4A1", SecondaryId = "UMP" };
        selection.SetAttachments("M4A1", WeaponAttachment.RedDot | WeaponAttachment.Holographic | WeaponAttachment.Thermal);
        Assert.That(LoadoutSelection.TryFromJson(selection.ToJson(), out LoadoutSelection loaded), Is.True);
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        Assert.AreEqual(WeaponAttachment.RedDot, WeaponAttachments.Sanitize(rifle, loaded.GetAttachments("M4A1")));
    }

    [Test]
    public void ThermalSight_BurstsThenCoolsDown()
    {
        var sight = new ThermalSight();
        Assert.IsTrue(sight.IsReady);
        sight.Tick(0f, true);
        Assert.IsTrue(sight.IsActive);
        Assert.AreEqual(ThermalSight.ActiveSeconds, sight.ActiveRemaining, 0.0001f);

        sight.Tick(ThermalSight.ActiveSeconds, true);
        Assert.IsFalse(sight.IsActive);
        Assert.AreEqual(ThermalSight.CooldownSeconds, sight.CooldownRemaining, 0.0001f);

        sight.Tick(ThermalSight.CooldownSeconds * 0.5f, true);
        Assert.IsFalse(sight.IsActive, "still cooling; a new burst does not start early");
        sight.Tick(ThermalSight.CooldownSeconds * 0.5f, true);
        Assert.IsTrue(sight.IsActive, "auto-starts once the cooldown ends while still aiming");
    }

    [Test]
    public void ThermalSight_LeavingAimEarly_StartsTheCooldown()
    {
        var sight = new ThermalSight();
        sight.Tick(0f, true);
        sight.Tick(1f, true);
        sight.Tick(0f, false);
        Assert.IsFalse(sight.IsActive);
        Assert.AreEqual(ThermalSight.CooldownSeconds, sight.CooldownRemaining, 0.0001f);
    }

    [Test]
    public void ThermalOverlay_TreatsUntaggedBotsAsTargets()
    {
        Assert.IsTrue(ThermalOverlay.IsEnemy(CombatTeam.None, CombatTeam.None));
        Assert.IsTrue(ThermalOverlay.IsEnemy(CombatTeam.Attackers, CombatTeam.None));
        Assert.IsTrue(ThermalOverlay.IsEnemy(CombatTeam.Attackers, CombatTeam.Defenders));
        Assert.IsFalse(ThermalOverlay.IsEnemy(CombatTeam.Attackers, CombatTeam.Attackers));
    }

    [Test]
    public void MenuStillListsFourRows_AndEveryOpticOnce()
    {
        Assert.AreEqual(4, WeaponAttachments.Rows.Count);
        AttachmentRow optic = WeaponAttachments.Rows.First(r => r.Slots.Contains(AttachmentSlot.Optic));
        Assert.That(WeaponAttachments.KindsInRow(optic), Is.EqualTo(Optics));
        foreach (WeaponAttachment kind in Optics)
            Assert.AreEqual(1, WeaponAttachments.Rows.Count(r => WeaponAttachments.KindsInRow(r).Contains(kind)));
    }
}
