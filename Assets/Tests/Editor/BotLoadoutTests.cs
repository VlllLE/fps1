using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class BotLoadoutTests
{
    private readonly Dictionary<string, WeaponConfig> configs = new Dictionary<string, WeaponConfig>();

    [SetUp]
    public void SetUp()
    {
        configs.Clear();
        Add("m4a1", WeaponType.AssaultRifle);
        Add("scar", WeaponType.AssaultRifle);
        Add("lmg", WeaponType.LMG);
        Add("ump45", WeaponType.SMG);
        Add("shotgun", WeaponType.Shotgun);
        Add("bolt", WeaponType.Sniper);
        Add("dmr", WeaponType.Sniper);
    }

    [TearDown]
    public void TearDown()
    {
        foreach (WeaponConfig config in configs.Values)
            UnityEngine.Object.DestroyImmediate(config);
        configs.Clear();
    }

    private void Add(string token, WeaponType type)
    {
        var config = ScriptableObject.CreateInstance<WeaponConfig>();
        config.name = token;
        config.weaponName = token;
        config.weaponType = type;
        configs[token] = config;
    }

    private WeaponConfig Resolve(string token)
    {
        return configs.TryGetValue(token, out WeaponConfig config) ? config : null;
    }

    private BotLoadout Roll(int seed, BotRoleHint hint = BotRoleHint.Any)
    {
        return BotLoadouts.Roll(new System.Random(seed), Resolve, hint);
    }

    [Test]
    public void SameSeed_GivesTheSameLoadout()
    {
        for (int seed = 0; seed < 50; seed++)
        {
            BotLoadout a = Roll(seed);
            BotLoadout b = Roll(seed);
            Assert.AreEqual(a.Class, b.Class);
            Assert.AreSame(a.Primary, b.Primary);
            Assert.AreSame(a.Secondary, b.Secondary);
            Assert.AreEqual(a.Look, b.Look);
        }
    }

    [Test]
    public void ManySeeds_ProduceEveryClassLookAndPlentyOfWeapons()
    {
        var classes = new HashSet<BotClass>();
        var looks = new HashSet<string>();
        var primaries = new HashSet<WeaponConfig>();
        var secondaries = new HashSet<WeaponConfig>();
        var combos = new HashSet<string>();
        for (int seed = 0; seed < 300; seed++)
        {
            BotLoadout loadout = Roll(seed);
            classes.Add(loadout.Class);
            looks.Add(loadout.Look);
            primaries.Add(loadout.Primary);
            if (loadout.Secondary != null)
                secondaries.Add(loadout.Secondary);
            combos.Add(loadout.ToString());
        }

        Assert.AreEqual(4, classes.Count, "assault, SMG, sniper and hybrid all show up");
        CollectionAssert.AreEquivalent(CharacterLooks.AllIds, looks, "operator, soldier and ghillie all show up");
        Assert.GreaterOrEqual(primaries.Count, 6);
        Assert.GreaterOrEqual(secondaries.Count, 3);
        Assert.GreaterOrEqual(combos.Count, 15, "plenty of distinct loadouts");
    }

    [Test]
    public void EachClass_CarriesItsOwnKindOfPrimary()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            BotLoadout loadout = Roll(seed);
            Assert.Contains(loadout.PrimaryToken, BotLoadouts.PrimaryTokens(loadout.Class));
            switch (loadout.Class)
            {
                case BotClass.Sniper:
                    Assert.AreEqual(WeaponType.Sniper, loadout.Primary.weaponType);
                    break;
                case BotClass.SMG:
                    Assert.That(loadout.Primary.weaponType, Is.EqualTo(WeaponType.SMG).Or.EqualTo(WeaponType.Shotgun));
                    break;
                case BotClass.Assault:
                    Assert.That(loadout.Primary.weaponType, Is.EqualTo(WeaponType.AssaultRifle).Or.EqualTo(WeaponType.LMG));
                    break;
            }
        }
    }

    [Test]
    public void SecondaryIsAnotherGunThanThePrimary()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            BotLoadout loadout = Roll(seed);
            Assert.IsNotNull(loadout.Secondary, "every class has a sidearm option here");
            Assert.AreNotSame(loadout.Primary, loadout.Secondary);
        }
    }

    [Test]
    public void MissingWeapons_FallBackCleanly()
    {
        Assert.IsNull(BotLoadouts.Roll(new System.Random(1), t => null), "no weapons at all means no loadout");

        configs.Remove("ump45");
        configs.Remove("shotgun");
        configs.Remove("m4a1");
        for (int seed = 0; seed < 100; seed++)
        {
            BotLoadout loadout = Roll(seed);
            if (loadout == null)
                continue;
            Assert.IsNotNull(loadout.Primary);
            if (loadout.Secondary != null)
                Assert.AreNotSame(loadout.Primary, loadout.Secondary);
        }
    }

    [Test]
    public void RoleHint_NudgesTheClassOdds()
    {
        int entrySnipers = 0, anchorSnipers = 0, entrySmgs = 0, anchorSmgs = 0;
        for (int seed = 0; seed < 1000; seed++)
        {
            BotClass entry = BotLoadouts.RollClass(new System.Random(seed), BotRoleHint.Entry);
            BotClass anchor = BotLoadouts.RollClass(new System.Random(seed), BotRoleHint.Anchor);
            if (entry == BotClass.Sniper) entrySnipers++;
            if (anchor == BotClass.Sniper) anchorSnipers++;
            if (entry == BotClass.SMG) entrySmgs++;
            if (anchor == BotClass.SMG) anchorSmgs++;
        }

        Assert.Greater(anchorSnipers, entrySnipers * 3, "anchors lean to snipers");
        Assert.Greater(entrySmgs, anchorSmgs * 3, "entries lean to SMGs");
        Assert.Greater(entrySnipers, 0, "a hint never forbids a class");
    }

    [Test]
    public void ClassWeights_AreAlwaysAValidDistribution()
    {
        foreach (BotRoleHint hint in Enum.GetValues(typeof(BotRoleHint)))
        {
            float[] weights = BotLoadouts.ClassWeights(hint);
            Assert.AreEqual(4, weights.Length);
            float sum = 0f;
            foreach (float w in weights)
            {
                Assert.GreaterOrEqual(w, 0f);
                sum += w;
            }

            Assert.AreEqual(1f, sum, 1e-4f, hint.ToString());
        }
    }

    [Test]
    public void Looks_LeanOnTheClassButMixEverywhere()
    {
        int ghillieSnipers = 0, operatorSnipers = 0, operatorSmgs = 0, ghillieSmgs = 0;
        for (int seed = 0; seed < 1000; seed++)
        {
            string sniperLook = BotLoadouts.RollLook(new System.Random(seed), BotClass.Sniper);
            string smgLook = BotLoadouts.RollLook(new System.Random(seed), BotClass.SMG);
            if (sniperLook == CharacterLooks.Ghillie) ghillieSnipers++;
            if (sniperLook == CharacterLooks.Operator) operatorSnipers++;
            if (smgLook == CharacterLooks.Operator) operatorSmgs++;
            if (smgLook == CharacterLooks.Ghillie) ghillieSmgs++;
        }

        Assert.Greater(ghillieSnipers, operatorSnipers * 2);
        Assert.Greater(operatorSmgs, ghillieSmgs);
        Assert.Greater(operatorSnipers, 50, "snipers still wear other suits now and then");
    }

    [Test]
    public void ShouldUseSecondary_FollowsTheSwapRules()
    {
        Assert.IsFalse(BotLoadouts.ShouldUseSecondary(false, true, true, false, true, 3f), "healthy rifle stays up even close");
        Assert.IsTrue(BotLoadouts.ShouldUseSecondary(false, false, true, false, true, 30f), "empty or reloading primary: sidearm");
        Assert.IsFalse(BotLoadouts.ShouldUseSecondary(true, true, true, false, true, 30f), "primary is back, go back to it");
        Assert.IsTrue(BotLoadouts.ShouldUseSecondary(false, true, true, true, true, 5f), "sniper at close range pulls the sidearm");
        Assert.IsFalse(BotLoadouts.ShouldUseSecondary(false, true, true, true, true, 30f), "sniper keeps the rifle at range");
        Assert.IsFalse(BotLoadouts.ShouldUseSecondary(false, true, true, true, false, 1f), "nobody to shoot, no swap");
        Assert.IsFalse(BotLoadouts.ShouldUseSecondary(false, true, false, true, true, 5f), "a dry sidearm is no help");
        Assert.IsTrue(BotLoadouts.ShouldUseSecondary(true, true, true, true, true, BotLoadouts.CloseRange + 1f), "hysteresis keeps it from flickering");
        Assert.IsFalse(BotLoadouts.ShouldUseSecondary(true, true, true, true, true, BotLoadouts.CloseRange + 4f));
        Assert.IsTrue(BotLoadouts.ShouldUseSecondary(true, false, false, false, true, 10f), "nothing usable: stay put");
        Assert.IsFalse(BotLoadouts.ShouldUseSecondary(false, false, false, false, true, 10f), "nothing usable: stay put");
    }

    [Test]
    public void IsLongRange_OnlyForSnipers()
    {
        Assert.IsTrue(BotLoadouts.IsLongRange(configs["bolt"]));
        Assert.IsTrue(BotLoadouts.IsLongRange(configs["dmr"]));
        Assert.IsFalse(BotLoadouts.IsLongRange(configs["m4a1"]));
        Assert.IsFalse(BotLoadouts.IsLongRange(null));
    }
}
