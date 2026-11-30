using System;
using NUnit.Framework;
using UnityEngine;

public class GunInspectTests
{
    private static readonly WeaponType[] FirearmTypes =
    {
        WeaponType.AssaultRifle, WeaponType.SMG, WeaponType.LMG, WeaponType.Shotgun,
        WeaponType.Sniper, WeaponType.Pistol, WeaponType.Launcher
    };

    [Test]
    public void EveryFirearmType_StartsAndEndsInTheReadyPose()
    {
        foreach (WeaponType type in FirearmTypes)
        {
            foreach (bool bolt in new[] { false, true })
            {
                GunInspect.Pose start = GunInspect.Evaluate(type, bolt, 0f);
                GunInspect.Pose end = GunInspect.Evaluate(type, bolt, 1f);
                Assert.That(start.position.magnitude, Is.LessThan(1e-4f), type + " start offset");
                Assert.That(start.euler.magnitude, Is.LessThan(1e-3f), type + " start tilt");
                Assert.That(end.position.magnitude, Is.LessThan(1e-4f), type + " end offset");
                Assert.That(end.euler.magnitude, Is.LessThan(1e-3f), type + " end tilt");
                Assert.That(end.bolt, Is.Zero, type + " bolt returns");
                Assert.That(end.magazine, Is.Zero, type + " magazine returns");
            }
        }
    }

    [Test]
    public void EveryFirearmType_RotatesIntoViewMidway()
    {
        foreach (WeaponType type in FirearmTypes)
        {
            GunInspect.Pose mid = GunInspect.Evaluate(type, type == WeaponType.Sniper, 0.5f);
            Assert.That(Mathf.Abs(mid.euler.y), Is.GreaterThan(20f), type + " yaws toward the shooter");
            Assert.That(Mathf.Abs(mid.euler.z), Is.GreaterThan(15f), type + " rolls to show the side");
        }
    }

    [Test]
    public void MagazineGuns_CheckTheMagazine_AndTubeAndBoltGunsDoNot()
    {
        foreach (WeaponType type in new[] { WeaponType.AssaultRifle, WeaponType.SMG, WeaponType.LMG, WeaponType.Pistol })
            Assert.That(PeakMagazine(type, false), Is.GreaterThan(0.3f), type.ToString());

        Assert.That(PeakMagazine(WeaponType.Shotgun, false), Is.Zero);
        Assert.That(PeakMagazine(WeaponType.Sniper, true), Is.Zero);
        Assert.That(PeakMagazine(WeaponType.Sniper, false), Is.GreaterThan(0.3f), "the semi-auto sniper has a magazine");
        Assert.That(GunInspect.ChecksMagazine(WeaponType.Shotgun, false), Is.False);
        Assert.That(GunInspect.ChecksMagazine(WeaponType.Pistol, false), Is.True);
    }

    [Test]
    public void Bolt_IsWorkedDuringTheCheck_ForGunsWithABolt()
    {
        foreach (WeaponType type in new[] { WeaponType.AssaultRifle, WeaponType.SMG, WeaponType.LMG, WeaponType.Pistol, WeaponType.Shotgun })
            Assert.That(PeakBolt(type, false), Is.GreaterThan(0.6f), type + " works the bolt, slide or pump");
        Assert.That(PeakBolt(WeaponType.Sniper, true), Is.EqualTo(1f).Within(0.01f), "the bolt-action cycles fully");
        Assert.That(PeakBolt(WeaponType.Launcher, false), Is.Zero);
    }

    [Test]
    public void BoltActionSniper_HoldsTheBoltOpenForAWhile()
    {
        int framesOpen = 0;
        for (int i = 0; i <= 100; i++)
        {
            if (GunInspect.Evaluate(WeaponType.Sniper, true, i / 100f).bolt > 0.99f)
                framesOpen++;
        }

        Assert.That(framesOpen, Is.GreaterThanOrEqualTo(8));
    }

    [Test]
    public void Durations_AreLongEnoughToSeeAndShortEnoughNotToAnnoy()
    {
        foreach (WeaponType type in FirearmTypes)
        {
            foreach (bool bolt in new[] { false, true })
            {
                float d = GunInspect.Duration(type, bolt);
                Assert.That(d, Is.InRange(GunInspect.MinDuration, 3f), type.ToString());
            }
        }

        Assert.That(GunInspect.Duration(WeaponType.Sniper, true), Is.GreaterThan(GunInspect.Duration(WeaponType.Pistol, false)));
    }

    [Test]
    public void Supports_EveryFirearm_ButNotTheKnife()
    {
        var gun = ScriptableObject.CreateInstance<WeaponConfig>();
        gun.weaponType = WeaponType.Pistol;
        var knife = ScriptableObject.CreateInstance<WeaponConfig>();
        knife.weaponType = WeaponType.Melee;
        try
        {
            Assert.That(GunInspect.Supports(gun), Is.True);
            Assert.That(GunInspect.Supports(knife), Is.False);
            Assert.That(GunInspect.Supports(null), Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(gun);
            UnityEngine.Object.DestroyImmediate(knife);
        }
    }

    [Test]
    public void TheInspectKey_IsF()
    {
        Assert.AreEqual(KeyCode.F, PlayerWeaponBridge.InspectKey);
    }

    [Test]
    public void TheBodyAnimator_TracksTheInspectWindow()
    {
        var animator = new HumanoidAnimator();
        Assert.IsFalse(animator.IsGunInspecting);
        animator.NotifyGunInspect(WeaponType.SMG, false, 1.7f);
        Assert.IsTrue(animator.IsGunInspecting);
        animator.EndGunInspect();
        Assert.IsFalse(animator.IsGunInspecting);
    }

    private static float PeakMagazine(WeaponType type, bool bolt)
    {
        float peak = 0f;
        for (int i = 0; i <= 200; i++)
            peak = Mathf.Max(peak, GunInspect.Evaluate(type, bolt, i / 200f).magazine);
        return peak;
    }

    private static float PeakBolt(WeaponType type, bool boltAction)
    {
        float peak = 0f;
        for (int i = 0; i <= 200; i++)
            peak = Mathf.Max(peak, GunInspect.Evaluate(type, boltAction, i / 200f).bolt);
        return peak;
    }
}
