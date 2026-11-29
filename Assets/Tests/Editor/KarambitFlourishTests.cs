using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

public class KarambitFlourishTests
{
    private readonly List<Object> created = new List<Object>();

    [TearDown]
    public void TearDown()
    {
        for (int i = created.Count - 1; i >= 0; i--)
        {
            if (created[i] != null)
                Object.DestroyImmediate(created[i]);
        }
        created.Clear();
    }

    [Test]
    public void Combo_CyclesThroughEveryStyleAndWraps()
    {
        var seen = new HashSet<MeleeStyle>();
        for (int i = 0; i < MeleeCombo.StyleCount; i++)
            seen.Add(MeleeCombo.StyleAt(i));

        Assert.That(seen.Count, Is.EqualTo(MeleeCombo.StyleCount));
        Assert.That(MeleeCombo.StyleCount, Is.GreaterThanOrEqualTo(4));
        Assert.That(MeleeCombo.StyleAt(MeleeCombo.StyleCount), Is.EqualTo(MeleeCombo.StyleAt(0)));
        Assert.That(MeleeCombo.StyleAt(-1), Is.EqualTo(MeleeCombo.StyleAt(MeleeCombo.StyleCount - 1)));
    }

    [Test]
    public void Combo_ContinuesInsideTheWindowAndRestartsAfterIt()
    {
        Assert.That(MeleeCombo.NextIndex(2, 0.3f, true), Is.EqualTo(3));
        Assert.That(MeleeCombo.NextIndex(2, MeleeCombo.ComboWindow + 0.5f, true), Is.EqualTo(0));
        Assert.That(MeleeCombo.NextIndex(5, 0.1f, false), Is.EqualTo(0));
    }

    [Test]
    public void Flourish_SpinStartsAtZeroEndsOnWholeTurnsAndInspectDoesSeveralFlips()
    {
        foreach (MeleeFlourish kind in new[] { MeleeFlourish.Draw, MeleeFlourish.Inspect, MeleeFlourish.Idle })
        {
            Assert.That(MeleeCombo.FlourishDuration(kind), Is.GreaterThan(0.3f), kind.ToString());
            Assert.That(MeleeCombo.FlourishSpin(kind, 0f), Is.EqualTo(0f).Within(0.001f), kind.ToString());
            Assert.That(MeleeCombo.FlourishSpin(kind, 1f), Is.EqualTo(360f * MeleeCombo.FlourishTurns(kind)).Within(0.01f), kind.ToString());
            Assert.That(MeleeCombo.FlourishLift(kind, 0f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(MeleeCombo.FlourishLift(kind, 1f), Is.EqualTo(0f).Within(0.0001f));
            Assert.That(MeleeCombo.FlourishLift(kind, 0.5f), Is.GreaterThan(0.01f));
        }

        Assert.That(MeleeCombo.FlourishTurns(MeleeFlourish.Inspect), Is.GreaterThanOrEqualTo(2f));
        Assert.That(MeleeCombo.FlourishDuration(MeleeFlourish.None), Is.EqualTo(0f));
    }

    [Test]
    public void Flourish_SpinNeverRunsBackwards()
    {
        float previous = -1f;
        for (int i = 0; i <= 50; i++)
        {
            float spin = MeleeCombo.FlourishSpin(MeleeFlourish.Inspect, i / 50f);
            Assert.That(spin, Is.GreaterThanOrEqualTo(previous - 0.001f));
            previous = spin;
        }
    }

    [Test]
    public void SlashAnimator_EveryStyleStartsAndEndsAtRestAndMovesInBetween()
    {
        var go = new GameObject("SlashAnimator");
        created.Add(go);
        var animator = go.AddComponent<MeleeSlashAnimator>();

        for (int s = 0; s < MeleeCombo.StyleCount; s++)
        {
            MeleeStyle style = MeleeCombo.StyleAt(s);
            animator.Evaluate(style, 0f, out Vector3 startPos, out Quaternion startRot);
            animator.Evaluate(style, 1f, out Vector3 endPos, out Quaternion endRot);
            animator.Evaluate(style, 0.5f, out Vector3 midPos, out Quaternion midRot);

            Assert.That(startPos.magnitude, Is.LessThan(0.001f), style + " start");
            Assert.That(endPos.magnitude, Is.LessThan(0.001f), style + " end");
            Assert.That(Quaternion.Angle(Quaternion.identity, startRot), Is.LessThan(0.5f), style + " start rot");
            Assert.That(Quaternion.Angle(Quaternion.identity, endRot), Is.LessThan(0.5f), style + " end rot");
            Assert.That(midPos.magnitude > 0.02f || Quaternion.Angle(Quaternion.identity, midRot) > 20f, Is.True, style + " moves");
        }
    }

    [Test]
    public void SlashAnimator_StylesAreVisiblyDifferent()
    {
        var go = new GameObject("SlashAnimator");
        created.Add(go);
        var animator = go.AddComponent<MeleeSlashAnimator>();

        var poses = new List<Vector3>();
        for (int s = 0; s < MeleeCombo.StyleCount; s++)
        {
            animator.Evaluate(MeleeCombo.StyleAt(s), 0.5f, out Vector3 pos, out Quaternion rot);
            Vector3 fingerprint = pos * 10f + rot.eulerAngles * 0.01f;
            foreach (Vector3 other in poses)
                Assert.That((fingerprint - other).magnitude, Is.GreaterThan(0.05f));
            poses.Add(fingerprint);
        }
    }

    [Test]
    public void SlashAnimator_InspectFlourishSpinsTheKnifeAndReturnsToRest()
    {
        var go = new GameObject("SlashAnimator");
        created.Add(go);
        var animator = go.AddComponent<MeleeSlashAnimator>();

        animator.EvaluateFlourish(MeleeFlourish.Inspect, 1f, out Vector3 endPos, out Quaternion endRot);
        Assert.That(endPos.magnitude, Is.LessThan(0.001f));
        Assert.That(Quaternion.Angle(Quaternion.identity, endRot), Is.LessThan(1f));

        float maxAngle = 0f;
        for (int i = 1; i < 20; i++)
        {
            animator.EvaluateFlourish(MeleeFlourish.Inspect, i / 20f, out _, out Quaternion rot);
            maxAngle = Mathf.Max(maxAngle, Quaternion.Angle(Quaternion.identity, rot));
        }

        Assert.That(maxAngle, Is.GreaterThan(90f));
    }

    [Test]
    public void Weapon_TracksComboStyleAndPlaysDrawFlourishOnEquip()
    {
        WeaponController knife = CreateKnife();
        MeleeFlourish seen = MeleeFlourish.None;
        knife.OnMeleeFlourish += k => seen = k;

        knife.Equip();

        Assert.That(seen, Is.EqualTo(MeleeFlourish.Draw));
        Assert.That(knife.ActiveFlourish, Is.EqualTo(MeleeFlourish.Draw));
        Assert.That(knife.TryPlayFlourish(MeleeFlourish.Inspect), Is.False, "cannot interrupt the draw");
    }

    [Test]
    public void Weapon_FirearmNeverFlourishes()
    {
        var go = new GameObject("Rifle");
        created.Add(go);
        WeaponController rifle = go.AddComponent<WeaponController>();
        var config = ScriptableObject.CreateInstance<WeaponConfig>();
        created.Add(config);
        config.weaponType = WeaponType.AssaultRifle;
        rifle.Initialize(config);
        rifle.Equip();

        Assert.That(rifle.TryPlayFlourish(MeleeFlourish.Inspect), Is.False);
        Assert.That(rifle.ActiveFlourish, Is.EqualTo(MeleeFlourish.None));
    }

    [Test]
    public void ThirdPerson_KnifeIsHeldInOneHandOnly()
    {
        GunHoldProfile knife = GunHoldCatalog.Build("Karambit");
        var animator = new HumanoidAnimator();
        var input = new HumanoidAnimationInput { holdProfile = knife, holdStance = HoldStance.Ready };
        for (int i = 0; i < 125; i++)
            animator.Tick(0.016f, input);

        Assert.That(knife.twoHanded, Is.False);
        Assert.That(animator.GetHandHoldWeight(true), Is.GreaterThan(0.9f), "knife hand holds");
        Assert.That(animator.GetHandHoldWeight(false), Is.LessThan(0.05f), "support hand is free");
    }

    [Test]
    public void ThirdPerson_EveryStyleAndFlourishMovesTheKnifeAndSettlesAgain()
    {
        GunHoldProfile knife = GunHoldCatalog.Build("Karambit");
        var input = new HumanoidAnimationInput { holdProfile = knife, holdStance = HoldStance.Ready };

        for (int s = 0; s < MeleeCombo.StyleCount; s++)
        {
            var animator = new HumanoidAnimator();
            for (int i = 0; i < 125; i++)
                animator.Tick(0.016f, input);
            Quaternion rest = animator.GunRotation;
            Vector3 restPos = animator.GunPosition;

            animator.NotifySwing(MeleeCombo.StyleAt(s));
            Assert.That(animator.SwingStyle, Is.EqualTo(MeleeCombo.StyleAt(s)));
            float travel = 0f;
            float angle = 0f;
            for (int i = 0; i < 40; i++)
            {
                animator.Tick(0.016f, input);
                travel = Mathf.Max(travel, (animator.GunPosition - restPos).magnitude);
                angle = Mathf.Max(angle, Quaternion.Angle(rest, animator.GunRotation));
            }

            Assert.That(travel > 0.02f || angle > 20f, Is.True, MeleeCombo.StyleAt(s).ToString());
            for (int i = 0; i < 80; i++)
                animator.Tick(0.016f, input);
            Assert.That(Quaternion.Angle(rest, animator.GunRotation), Is.LessThan(6f), MeleeCombo.StyleAt(s) + " settles");
        }

        var flipper = new HumanoidAnimator();
        for (int i = 0; i < 125; i++)
            flipper.Tick(0.016f, input);
        Quaternion flipRest = flipper.GunRotation;
        flipper.NotifyFlourish(MeleeFlourish.Inspect);
        Assert.That(flipper.IsFlourishing, Is.True);
        float flipAngle = 0f;
        for (int i = 0; i < 80; i++)
        {
            flipper.Tick(0.016f, input);
            flipAngle = Mathf.Max(flipAngle, Quaternion.Angle(flipRest, flipper.GunRotation));
        }

        Assert.That(flipAngle, Is.GreaterThan(60f), "the knife flips in the third-person hand");
        for (int i = 0; i < 100; i++)
            flipper.Tick(0.016f, input);
        Assert.That(flipper.IsFlourishing, Is.False);
        Assert.That(Quaternion.Angle(flipRest, flipper.GunRotation), Is.LessThan(6f));
    }

    private WeaponController CreateKnife()
    {
        var go = new GameObject("Knife");
        created.Add(go);
        WeaponController weapon = go.AddComponent<WeaponController>();
        var config = ScriptableObject.CreateInstance<WeaponConfig>();
        created.Add(config);
        config.weaponType = WeaponType.Melee;
        weapon.Initialize(config);
        return weapon;
    }
}
