using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

public class GripBarrelAttachmentTests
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
        config.spreadPerShot = 0.3f;
        config.swayAmount = 0.02f;
        config.maxSwayAmount = 0.06f;
        config.bobAmount = 0.03f;
        config.damageFalloff = AnimationCurve.Linear(0f, 1f, 1f, 0.5f);
        created.Add(config);
        return config;
    }

    private static readonly WeaponAttachment[] Handling =
    {
        WeaponAttachment.VerticalGrip, WeaponAttachment.AngledGrip, WeaponAttachment.LongBarrel, WeaponAttachment.Stock
    };

    // ------------------------------------------------------------ slots and rows

    [Test]
    public void GripsShareASlot_BarrelAndStockHaveTheirOwn()
    {
        Assert.AreEqual(AttachmentSlot.Grip, WeaponAttachments.SlotOf(WeaponAttachment.VerticalGrip));
        Assert.AreEqual(AttachmentSlot.Grip, WeaponAttachments.SlotOf(WeaponAttachment.AngledGrip));
        Assert.AreEqual(AttachmentSlot.Barrel, WeaponAttachments.SlotOf(WeaponAttachment.LongBarrel));
        Assert.AreEqual(AttachmentSlot.Stock, WeaponAttachments.SlotOf(WeaponAttachment.Stock));
        Assert.AreEqual(2, WeaponAttachments.KindsIn(AttachmentSlot.Grip).Count);
        Assert.AreEqual(1, WeaponAttachments.KindsIn(AttachmentSlot.Barrel).Count);
        Assert.AreEqual(1, WeaponAttachments.KindsIn(AttachmentSlot.Stock).Count);
    }

    [Test]
    public void TheMenuListsGripBarrelAndStockOnOneLine_SoThePanelStaysFourLinesTall()
    {
        AttachmentRow row = WeaponAttachments.Rows.First(r => r.Slots.Contains(AttachmentSlot.Grip));
        Assert.That(WeaponAttachments.KindsInRow(row), Is.EqualTo(Handling));
        Assert.AreEqual(4, WeaponAttachments.Rows.Count, "Muzzle, Mag/Ammo, Handling, Optic");
        foreach (AttachmentSlot slot in WeaponAttachments.Slots)
            Assert.AreEqual(1, WeaponAttachments.Rows.Count(r => r.Slots.Contains(slot)), slot + " appears on exactly one line");
        foreach (WeaponAttachment kind in WeaponAttachments.Kinds)
            Assert.AreEqual(1, WeaponAttachments.Rows.Count(r => WeaponAttachments.KindsInRow(r).Contains(kind)), kind + " is listed once");
    }

    [Test]
    public void Toggle_TheTwoGripsDisplaceEachOther_ButBarrelAndStockStayFitted()
    {
        WeaponAttachment fit = WeaponAttachments.Toggle(WeaponAttachment.None, WeaponAttachment.VerticalGrip);
        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.LongBarrel);
        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.Stock);
        Assert.AreEqual(WeaponAttachment.VerticalGrip | WeaponAttachment.LongBarrel | WeaponAttachment.Stock, fit);

        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.AngledGrip);
        Assert.AreEqual(WeaponAttachment.AngledGrip | WeaponAttachment.LongBarrel | WeaponAttachment.Stock, fit);

        fit = WeaponAttachments.Toggle(fit, WeaponAttachment.AngledGrip);
        Assert.AreEqual(WeaponAttachment.LongBarrel | WeaponAttachment.Stock, fit);
    }

    [Test]
    public void Sanitize_KeepsOneGrip()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        Assert.AreEqual(WeaponAttachment.VerticalGrip | WeaponAttachment.Stock,
            WeaponAttachments.Sanitize(rifle, WeaponAttachment.VerticalGrip | WeaponAttachment.AngledGrip | WeaponAttachment.Stock));
    }

    [Test]
    public void EveryHandlingAttachment_FitsWithMuzzleMagazineAndOptic()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponAttachment all = WeaponAttachment.AngledGrip | WeaponAttachment.LongBarrel | WeaponAttachment.Stock
            | WeaponAttachment.Suppressor | WeaponAttachment.DrumMag | WeaponAttachment.RedDot;
        Assert.AreEqual(all, WeaponAttachments.Sanitize(rifle, all));
        Assert.AreEqual(all, WeaponAttachments.Apply(rifle, all).attachments);
    }

    // ------------------------------------------------------------ compatibility

    [Test]
    public void Compatibility_PerWeaponType()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig smg = NewConfig(WeaponType.SMG, 25, 900f);
        WeaponConfig lmg = NewConfig(WeaponType.LMG, 100, 700f);
        WeaponConfig bolt = NewConfig(WeaponType.Sniper, 5, 60f);
        WeaponConfig tube = NewConfig(WeaponType.Shotgun, 8, 80f);
        tube.perShellReload = true;
        WeaponConfig pistol = NewConfig(WeaponType.Pistol, 12);
        WeaponConfig knife = NewConfig(WeaponType.Melee, 0, 0f);
        WeaponConfig launcher = NewConfig(WeaponType.Launcher, 1, 30f);

        foreach (WeaponConfig gun in new[] { rifle, smg, lmg, bolt, tube })
        {
            foreach (WeaponAttachment kind in Handling)
                Assert.IsTrue(WeaponAttachments.IsAllowed(gun, kind), gun.name + " " + kind);
        }

        Assert.IsTrue(WeaponAttachments.IsAllowed(pistol, WeaponAttachment.LongBarrel));
        Assert.IsFalse(WeaponAttachments.IsAllowed(pistol, WeaponAttachment.Stock), "a pistol has no stock");
        Assert.IsFalse(WeaponAttachments.IsAllowed(pistol, WeaponAttachment.VerticalGrip));
        Assert.IsFalse(WeaponAttachments.IsAllowed(pistol, WeaponAttachment.AngledGrip));

        foreach (WeaponAttachment kind in Handling)
        {
            Assert.IsFalse(WeaponAttachments.IsAllowed(knife, kind), "the karambit takes no " + kind);
            Assert.IsFalse(WeaponAttachments.IsAllowed(launcher, kind), "launcher " + kind);
        }

        Assert.AreEqual(WeaponAttachment.None, WeaponAttachments.Sanitize(knife, WeaponAttachment.Stock | WeaponAttachment.LongBarrel));
        Assert.AreSame(knife, WeaponAttachments.Apply(knife, WeaponAttachment.AngledGrip));
    }

    [Test]
    public void ScopedSnipers_StillTakeNoRedDot_ButTakeTheHandlingParts()
    {
        WeaponConfig bolt = NewConfig(WeaponType.Sniper, 5, 60f);
        bolt.name = "SniperScoped";
        foreach (WeaponAttachment kind in Handling)
            Assert.IsTrue(WeaponAttachments.IsAllowed(bolt, kind), kind.ToString());
    }

    // ------------------------------------------------------------ stats

    [Test]
    public void VerticalGrip_SlowsSpreadGrowth_AndNothingElse()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.VerticalGrip);

        Assert.AreEqual(0.3f * WeaponAttachments.VerticalGripSpreadGrowth, fitted.spreadPerShot, 0.0001f);
        Assert.Less(fitted.spreadPerShot, rifle.spreadPerShot);
        Assert.AreEqual(rifle.adsSpeed, fitted.adsSpeed);
        Assert.AreEqual(rifle.range, fitted.range);
        Assert.AreEqual(rifle.swayAmount, fitted.swayAmount);
        Assert.AreEqual(0.3f, rifle.spreadPerShot, "the asset is never edited");
    }

    [Test]
    public void AngledGrip_AimsFaster_AndNothingElse()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.AngledGrip);

        Assert.AreEqual(0.2f * WeaponAttachments.AngledGripAdsSpeed, fitted.adsSpeed, 0.0001f);
        Assert.Less(fitted.adsSpeed, rifle.adsSpeed, "a smaller time to aim is faster");
        Assert.AreEqual(rifle.spreadPerShot, fitted.spreadPerShot);
        Assert.AreEqual(rifle.range, fitted.range);
        Assert.AreEqual(0.2f, rifle.adsSpeed, "the asset is never edited");
    }

    [Test]
    public void LongBarrel_ReachesFurther_StretchesTheFalloff_AndAimsSlower()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.LongBarrel);

        Assert.AreEqual(100f * WeaponAttachments.LongBarrelRange, fitted.range, 0.0001f);
        Assert.AreEqual(0.2f * WeaponAttachments.LongBarrelAdsSpeed, fitted.adsSpeed, 0.0001f);
        Assert.Greater(fitted.adsSpeed, rifle.adsSpeed, "a longer time to aim is slower");
        Assert.AreEqual(rifle.damage, fitted.damage);

        foreach (float distance in new[] { 30f, 60f, 90f })
            Assert.Greater(fitted.FalloffAt(distance), rifle.FalloffAt(distance), "less falloff at " + distance + " m");
        Assert.AreEqual(rifle.FalloffAt(60f), fitted.FalloffAt(60f * WeaponAttachments.LongBarrelRange), 0.0001f, "the curve is stretched by the range gain");
        Assert.Greater(fitted.FalloffAt(110f), 0.5f, "still damaging beyond the plain range");
        Assert.AreEqual(0.5f, rifle.FalloffAt(110f), 0.0001f, "the plain gun is at the floor of the curve there");
    }

    [Test]
    public void Stock_CalmsSwayAndBob_AndNothingElse()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.Stock);

        Assert.AreEqual(0.02f * WeaponAttachments.StockSway, fitted.swayAmount, 0.0001f);
        Assert.AreEqual(0.06f * WeaponAttachments.StockSway, fitted.maxSwayAmount, 0.0001f);
        Assert.AreEqual(0.03f * WeaponAttachments.StockBob, fitted.bobAmount, 0.0001f);
        Assert.Less(fitted.swayAmount, rifle.swayAmount);
        Assert.Less(fitted.bobAmount, rifle.bobAmount);
        Assert.AreEqual(rifle.adsSpeed, fitted.adsSpeed);
        Assert.AreEqual(rifle.range, fitted.range);
        Assert.AreEqual(0.03f, rifle.bobAmount, "the asset is never edited");
    }

    [Test]
    public void Stats_StackWithOtherAttachments()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.LongBarrel | WeaponAttachment.Suppressor | WeaponAttachment.RedDot | WeaponAttachment.Stock);

        Assert.AreEqual(100f * WeaponAttachments.LongBarrelRange * WeaponAttachments.SuppressorRange, fitted.range, 0.001f);
        Assert.AreEqual(0.2f * WeaponAttachments.LongBarrelAdsSpeed * WeaponAttachments.RedDotAdsSpeed, fitted.adsSpeed, 0.0001f);
        Assert.AreEqual(30f * WeaponAttachments.SuppressorDamage, fitted.damage, 0.0001f);
        Assert.AreEqual(0.03f * WeaponAttachments.StockBob, fitted.bobAmount, 0.0001f);
    }

    [Test]
    public void LongBarrelAndAngledGrip_PartlyCancelOnAimSpeed()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        WeaponConfig fitted = WeaponAttachments.Apply(rifle, WeaponAttachment.LongBarrel | WeaponAttachment.AngledGrip);
        Assert.AreEqual(0.2f * WeaponAttachments.LongBarrelAdsSpeed * WeaponAttachments.AngledGripAdsSpeed, fitted.adsSpeed, 0.0001f);
    }

    [Test]
    public void ExistingStats_StayTheSame()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        Assert.AreEqual(0.2f * WeaponAttachments.RedDotAdsSpeed, WeaponAttachments.Apply(rifle, WeaponAttachment.RedDot).adsSpeed, 0.0001f);
        Assert.AreEqual(rifle.adsSpread * WeaponAttachments.RedDotAdsSpread, WeaponAttachments.Apply(rifle, WeaponAttachment.RedDot).adsSpread, 0.0001f);
        Assert.AreEqual(30f * WeaponAttachments.SuppressorDamage, WeaponAttachments.Apply(rifle, WeaponAttachment.Suppressor).damage, 0.0001f);
        Assert.AreEqual(50, WeaponAttachments.Apply(rifle, WeaponAttachment.ExtendedMag).magazineSize);
    }

    [Test]
    public void Describe_StatesTheNumbers()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        StringAssert.Contains("-45%", WeaponAttachments.Describe(WeaponAttachment.VerticalGrip, rifle));
        StringAssert.Contains("15% faster", WeaponAttachments.Describe(WeaponAttachment.AngledGrip, rifle));
        string barrel = WeaponAttachments.Describe(WeaponAttachment.LongBarrel, rifle);
        StringAssert.Contains("+25%", barrel);
        StringAssert.Contains("15% slower", barrel);
        string stock = WeaponAttachments.Describe(WeaponAttachment.Stock, rifle);
        StringAssert.Contains("-40%", stock);
        StringAssert.Contains("-50%", stock);
        Assert.AreEqual("Vertical Grip", WeaponAttachments.DisplayName(WeaponAttachment.VerticalGrip));
        Assert.AreEqual("Angled Grip", WeaponAttachments.DisplayName(WeaponAttachment.AngledGrip));
        Assert.AreEqual("Long Barrel", WeaponAttachments.DisplayName(WeaponAttachment.LongBarrel));
        Assert.AreEqual("Stock", WeaponAttachments.DisplayName(WeaponAttachment.Stock));
    }

    [Test]
    public void BotRolls_AssaultPicksGrips_AndSanitizeKeepsOnePerSlot()
    {
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        int grips = 0;
        for (int seed = 0; seed < 300; seed++)
        {
            WeaponAttachment rolled = WeaponAttachments.RollForBot(new System.Random(seed), rifle, BotClass.Assault);
            Assert.AreEqual(rolled, WeaponAttachments.Sanitize(rifle, rolled), "seed " + seed);
            Assert.LessOrEqual(BitCount(rolled & WeaponAttachments.SlotMask(AttachmentSlot.Grip)), 1);
            if ((rolled & (WeaponAttachment.VerticalGrip | WeaponAttachment.AngledGrip)) != 0)
                grips++;
        }

        Assert.Greater(grips, 80, "assault bots often take a grip");
    }

    private static int BitCount(WeaponAttachment flags)
    {
        int n = (int)flags;
        int count = 0;
        while (n != 0)
        {
            count += n & 1;
            n >>= 1;
        }

        return count;
    }

    // ------------------------------------------------------------ visuals

    private GameObject NewGun()
    {
        var gun = new GameObject("HandlingGun");
        created.Add(gun);
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.transform.SetParent(gun.transform, false);
        body.transform.localScale = new Vector3(0.05f, 0.08f, 0.6f);
        body.transform.localPosition = new Vector3(0f, -0.02f, -0.25f);
        var barrel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        barrel.transform.SetParent(gun.transform, false);
        barrel.transform.localScale = new Vector3(0.02f, 0.02f, 0.3f);
        barrel.transform.localPosition = new Vector3(0f, 0f, -0.1f);
        return gun;
    }

    [Test]
    public void Visuals_BuildTheHandlingParts_AndRemoveThem()
    {
        GameObject gun = NewGun();
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        var expected = new Dictionary<WeaponAttachment, string>
        {
            { WeaponAttachment.VerticalGrip, AttachmentVisuals.VerticalGripName },
            { WeaponAttachment.AngledGrip, AttachmentVisuals.AngledGripName },
            { WeaponAttachment.LongBarrel, AttachmentVisuals.LongBarrelName },
            { WeaponAttachment.Stock, AttachmentVisuals.StockName }
        };

        foreach (KeyValuePair<WeaponAttachment, string> pair in expected)
        {
            AttachmentVisuals.Build(gun.transform, null, rifle, pair.Key);
            foreach (KeyValuePair<WeaponAttachment, string> other in expected)
                Assert.AreEqual(other.Key == pair.Key, AttachmentVisuals.FindPart(gun.transform, other.Value) != null, pair.Key + " vs " + other.Key);
            Assert.AreEqual(0, AttachmentVisuals.FindPart(gun.transform, pair.Value).GetComponentsInChildren<Collider>().Length, pair.Value + " has no collider");
        }

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.None);
        foreach (string name in expected.Values)
            Assert.IsNull(AttachmentVisuals.FindPart(gun.transform, name));
        Assert.IsNull(gun.transform.Find(AttachmentVisuals.RootName));
    }

    [Test]
    public void Visuals_TheGripsHangBelowTheBarrel_TheStockSitsAtTheRear()
    {
        GameObject gun = NewGun();
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.VerticalGrip | WeaponAttachment.Stock);
        Bounds grip = RendererBounds(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.VerticalGripName));
        Bounds stock = RendererBounds(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.StockName));
        Assert.Less(grip.center.y, 0f, "the grip is under the barrel line");
        Assert.Less(stock.center.z, grip.center.z, "the stock is behind the grip");
        Assert.Less(stock.center.z, -0.3f, "at the rear of the gun");
    }

    [Test]
    public void Visuals_TheLongBarrelCarriesTheMuzzleDeviceToItsEnd()
    {
        GameObject gun = NewGun();
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.Suppressor);
        float plainFront = RendererBounds(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.SuppressorName)).max.z;

        AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.Suppressor | WeaponAttachment.LongBarrel);
        Transform barrel = AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.LongBarrelName);
        Transform suppressor = AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.SuppressorName);
        Assert.IsNotNull(barrel);
        Assert.IsNotNull(suppressor);
        float barrelFront = RendererBounds(barrel).max.z;
        Bounds can = RendererBounds(suppressor);
        Assert.Greater(barrelFront, plainFront - 0.2f, "the barrel extension reaches out from the muzzle");
        Assert.GreaterOrEqual(can.min.z, barrelFront - 0.03f, "the suppressor starts where the extension ends");
        Assert.Greater(can.max.z, plainFront + 0.1f, "so it sits further forward than without the long barrel");
    }

    [Test]
    public void Visuals_EveryCombination_BuildsWithoutErrors()
    {
        GameObject gun = NewGun();
        WeaponConfig rifle = NewConfig(WeaponType.AssaultRifle);
        foreach (WeaponType type in new[] { WeaponType.AssaultRifle, WeaponType.SMG, WeaponType.Sniper, WeaponType.LMG, WeaponType.Shotgun })
        {
            rifle.weaponType = type;
            AttachmentVisuals.Build(gun.transform, null, rifle, WeaponAttachment.AngledGrip | WeaponAttachment.LongBarrel | WeaponAttachment.Stock
                | WeaponAttachment.MuzzleBrake | WeaponAttachment.RedDot | WeaponAttachment.DrumMag);
            Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.AngledGripName), type.ToString());
            Assert.IsNotNull(AttachmentVisuals.FindPart(gun.transform, AttachmentVisuals.MuzzleBrakeName), type.ToString());
        }
    }

    private static Bounds RendererBounds(Transform part)
    {
        Renderer[] renderers = part.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    // ------------------------------------------------------------ persistence and old saves

    [Test]
    public void NewFlags_TakeNewBits_AndOldSavesStillLoad()
    {
        Assert.AreEqual(512, (int)WeaponAttachment.VerticalGrip);
        Assert.AreEqual(1024, (int)WeaponAttachment.AngledGrip);
        Assert.AreEqual(2048, (int)WeaponAttachment.LongBarrel);
        Assert.AreEqual(4096, (int)WeaponAttachment.Stock);
        Assert.AreEqual(64, (int)WeaponAttachment.FastMag);
        Assert.AreEqual(256, (int)WeaponAttachment.ArmorPiercing);

        const string legacy = "{\"classId\":\"Assault\",\"primaryId\":\"M4A1\",\"secondaryId\":\"UMP\",\"skins\":[],\"attachments\":[{\"weaponId\":\"M4A1\",\"flags\":3}]}";
        Assert.That(LoadoutSelection.TryFromJson(legacy, out LoadoutSelection loaded), Is.True);
        Assert.AreEqual(WeaponAttachment.ExtendedMag | WeaponAttachment.RedDot, loaded.GetAttachments("M4A1"));
    }

    [Test]
    public void Selection_RoundTripsTheHandlingFlags_AcrossJson()
    {
        var selection = new LoadoutSelection { ClassId = "Assault", PrimaryId = "M4A1", SecondaryId = "UMP" };
        WeaponAttachment fit = WeaponAttachment.AngledGrip | WeaponAttachment.LongBarrel | WeaponAttachment.Stock | WeaponAttachment.DrumMag;
        selection.SetAttachments("M4A1", fit);
        Assert.That(LoadoutSelection.TryFromJson(selection.ToJson(), out LoadoutSelection loaded), Is.True);
        Assert.AreEqual(fit, loaded.GetAttachments("M4A1"));
    }

    [Test]
    public void Normalize_DropsTheHandlingPartsOnTheKnife_AndKeepsOneGrip()
    {
        var riflePrefab = new GameObject("HandlingRiflePrefab");
        var knifePrefab = new GameObject("HandlingKnifePrefab");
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
        selection.SetAttachments(riflePrefab.name, WeaponAttachment.VerticalGrip | WeaponAttachment.AngledGrip | WeaponAttachment.LongBarrel);
        selection.SetAttachments(knifePrefab.name, WeaponAttachment.Stock | WeaponAttachment.LongBarrel);
        catalog.Normalize(selection);

        Assert.AreEqual(WeaponAttachment.VerticalGrip | WeaponAttachment.LongBarrel, selection.GetAttachments(riflePrefab.name));
        Assert.AreEqual(WeaponAttachment.None, selection.GetAttachments(knifePrefab.name));
    }
}
