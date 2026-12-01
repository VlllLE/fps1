using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

/// <summary>
/// Bots pick attachments by class: snipers lean on optics (and stock/suppressor when the optic is built in),
/// assault bots lean on grips and magazines. Magazines stay exclusive. There is no bipod.
/// </summary>
public class BotAttachmentClassTests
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

    [Test]
    public void AssaultBots_OftenTakeGripAndMagazine()
    {
        WeaponConfig rifle = Rifle();
        int grips = 0;
        int mags = 0;
        WeaponAttachment magMask = WeaponAttachments.SlotMask(AttachmentSlot.Magazine);
        WeaponAttachment gripMask = WeaponAttachments.SlotMask(AttachmentSlot.Grip);

        for (int seed = 0; seed < 400; seed++)
        {
            WeaponAttachment rolled = WeaponAttachments.RollForBot(new System.Random(seed), rifle, BotClass.Assault);
            if ((rolled & gripMask) != 0)
                grips++;
            if ((rolled & magMask) != 0)
                mags++;
            Assert.AreEqual(rolled, WeaponAttachments.Sanitize(rifle, rolled));
            Assert.LessOrEqual(Bits(rolled & magMask), 1);
            Assert.LessOrEqual(Bits(rolled & gripMask), 1);
        }

        Assert.Greater(grips, 120, "assault bots take grips often");
        Assert.Greater(mags, 120, "assault bots take magazines often");
    }

    [Test]
    public void SniperBots_PreferOptics_WhenTheWeaponAllowsThem()
    {
        WeaponConfig scar = Rifle();
        scar.name = "ScarLike";
        int optics = 0;
        for (int seed = 0; seed < 400; seed++)
        {
            WeaponAttachment rolled = WeaponAttachments.RollForBot(new System.Random(seed), scar, BotClass.Sniper);
            if ((rolled & WeaponAttachment.RedDot) != 0)
                optics++;
        }

        Assert.Greater(optics, 200, "sniper-class rolls take a red dot when the gun has no built-in scope");

        WeaponConfig bolt = Bolt();
        for (int seed = 0; seed < 200; seed++)
        {
            WeaponAttachment rolled = WeaponAttachments.RollForBot(new System.Random(seed), bolt, BotClass.Sniper);
            Assert.That(rolled & WeaponAttachment.RedDot, Is.EqualTo(WeaponAttachment.None),
                "built-in scopes still reject the red-dot optic");
        }
    }

    [Test]
    public void SniperBots_LeanOnStockAndSuppressor_WhenOpticsAreBuiltIn()
    {
        WeaponConfig bolt = Bolt();
        int stock = 0;
        int suppressor = 0;
        for (int seed = 0; seed < 400; seed++)
        {
            WeaponAttachment rolled = WeaponAttachments.RollForBot(new System.Random(seed), bolt, BotClass.Sniper);
            if ((rolled & WeaponAttachment.Stock) != 0)
                stock++;
            if ((rolled & WeaponAttachment.Suppressor) != 0)
                suppressor++;
        }

        Assert.Greater(stock, 120, "scoped snipers often take a stock");
        Assert.Greater(suppressor, 80, "scoped snipers often take a suppressor");
    }

    [Test]
    public void BotLoadout_PassesClassIntoTheAttachmentRoll()
    {
        var configs = new Dictionary<string, WeaponConfig>
        {
            { "m4a1", Rifle() }, { "scar", Rifle() }, { "lmg", Lmg() },
            { "ump45", Smg() }, { "shotgun", Shotgun() },
            { "bolt", Bolt() }, { "dmr", Dmr() }
        };
        System.Func<string, WeaponConfig> resolve = token => configs.TryGetValue(token, out WeaponConfig c) ? c : null;

        int assaultGrips = 0;
        int assaultCount = 0;
        int sniperOpticsOnOpenSight = 0;
        int sniperOpenSight = 0;

        for (int seed = 0; seed < 500; seed++)
        {
            BotLoadout loadout = BotLoadouts.Roll(new System.Random(seed), resolve);
            Assert.AreEqual(loadout.PrimaryAttachments, WeaponAttachments.Fitted(loadout.Primary));
            Assert.AreEqual(loadout.PrimaryAttachments, WeaponAttachments.Sanitize(loadout.Primary.BaseConfig, loadout.PrimaryAttachments));

            if (loadout.Class == BotClass.Assault)
            {
                assaultCount++;
                if ((loadout.PrimaryAttachments & WeaponAttachments.SlotMask(AttachmentSlot.Grip)) != 0)
                    assaultGrips++;
            }

            if (loadout.Class == BotClass.Sniper && WeaponAttachments.IsAllowed(loadout.Primary.BaseConfig, WeaponAttachment.RedDot))
            {
                sniperOpenSight++;
                if ((loadout.PrimaryAttachments & WeaponAttachment.RedDot) != 0)
                    sniperOpticsOnOpenSight++;
            }
        }

        Assert.Greater(assaultCount, 50);
        Assert.Greater(assaultGrips * 2, assaultCount, "assault loadouts lean on grips");
        // Sniper primaries are usually scoped; when an open-sight one appears, optics should still be common.
        if (sniperOpenSight > 10)
            Assert.Greater(sniperOpticsOnOpenSight * 2, sniperOpenSight);
    }

    [Test]
    public void NoBipodAttachmentExists_ForBotRolls()
    {
        foreach (WeaponAttachment kind in WeaponAttachments.Kinds)
            StringAssert.DoesNotContain("Bipod", kind.ToString());
        StringAssert.DoesNotContain("Bipod", string.Join(",", System.Enum.GetNames(typeof(WeaponAttachment))));
    }

    private WeaponConfig Rifle()
    {
        return NewConfig("Rifle", WeaponType.AssaultRifle, 30);
    }

    private WeaponConfig Bolt()
    {
        return NewConfig("Bolt", WeaponType.Sniper, 5, 50f);
    }

    private WeaponConfig Dmr()
    {
        return NewConfig("Dmr", WeaponType.Sniper, 10, 180f);
    }

    private WeaponConfig Smg()
    {
        return NewConfig("Ump", WeaponType.SMG, 25);
    }

    private WeaponConfig Lmg()
    {
        return NewConfig("Lmg", WeaponType.LMG, 100);
    }

    private WeaponConfig Shotgun()
    {
        WeaponConfig config = NewConfig("Shotgun", WeaponType.Shotgun, 8);
        config.perShellReload = true;
        return config;
    }

    private WeaponConfig NewConfig(string name, WeaponType type, int mag, float fireRate = 700f)
    {
        var config = ScriptableObject.CreateInstance<WeaponConfig>();
        config.name = name;
        config.weaponName = name;
        config.weaponType = type;
        config.magazineSize = mag;
        config.fireRate = fireRate;
        config.damage = 30f;
        config.reloadTime = 2f;
        config.tacticalReloadTime = 1.6f;
        created.Add(config);
        return config;
    }

    private static int Bits(WeaponAttachment flags)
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
}
