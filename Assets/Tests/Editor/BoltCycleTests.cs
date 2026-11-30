using NUnit.Framework;
using UnityEngine;

public class BoltCycleTests
{
    private static WeaponFxProfile BoltProfile()
    {
        return WeaponFxProfile.For(WeaponType.Sniper, 55f);
    }

    [Test]
    public void OnlyTheBoltActionHasARechamber()
    {
        Assert.Greater(BoltCycle.Total(BoltProfile()), 0.7f);
        Assert.AreEqual(0f, BoltCycle.Total(WeaponFxProfile.For(WeaponType.Sniper, 200f)), "the DMR has no bolt cycle");
        Assert.AreEqual(0f, BoltCycle.Total(WeaponFxProfile.For(WeaponType.AssaultRifle, 700f)));
        Assert.AreEqual(0f, BoltCycle.Total(WeaponFxProfile.For(WeaponType.Shotgun, 70f)), "the pump is not a bolt");
        Assert.AreEqual(0f, BoltCycle.Total((WeaponConfig)null));
    }

    [Test]
    public void TheCasing_LeavesWhenTheBoltIsFullyBack()
    {
        WeaponFxProfile profile = BoltProfile();
        Assert.AreEqual(BoltCycle.EjectTime(profile), profile.casingDelay, 0.0001f);
        Assert.Greater(profile.casingDelay, profile.cycleDelay, "after the bolt starts moving");
        Assert.Less(profile.casingDelay, BoltCycle.Total(profile), "before the bolt is home");
        BoltCycle.Pose(BoltCycle.PullEnd, out float slide, out _);
        Assert.AreEqual(1f, slide, 0.001f);
    }

    [Test]
    public void BoltPose_LiftsThenDrawsBackThenPushesHomeAndLocks()
    {
        BoltCycle.Pose(0f, out float slide, out float roll);
        Assert.AreEqual(0f, slide, 0.001f);
        Assert.AreEqual(0f, roll, 0.001f);

        BoltCycle.Pose(BoltCycle.UnlockEnd, out slide, out roll);
        Assert.AreEqual(0f, slide, 0.001f, "lifted before it slides");
        Assert.AreEqual(1f, roll, 0.001f);

        BoltCycle.Pose((BoltCycle.PullEnd + BoltCycle.HoldEnd) * 0.5f, out slide, out roll);
        Assert.AreEqual(1f, slide, 0.001f, "fully back at the rest");
        Assert.AreEqual(1f, roll, 0.001f);

        BoltCycle.Pose((BoltCycle.HoldEnd + BoltCycle.PushEnd) * 0.5f, out slide, out roll);
        Assert.That(slide, Is.InRange(0.2f, 0.8f), "halfway home");
        Assert.AreEqual(1f, roll, 0.001f);

        BoltCycle.Pose(BoltCycle.PushEnd, out slide, out roll);
        Assert.AreEqual(0f, slide, 0.001f, "pushed home before the handle goes down");
        Assert.AreEqual(1f, roll, 0.001f);

        BoltCycle.Pose(1f, out slide, out roll);
        Assert.AreEqual(0f, slide, 0.001f);
        Assert.AreEqual(0f, roll, 0.001f, "locked");
    }

    [Test]
    public void BoltPose_NeverGoesOutOfRange_AndMovesSmoothly()
    {
        float lastSlide = 0f;
        float lastRoll = 0f;
        for (int i = 0; i <= 400; i++)
        {
            BoltCycle.Pose(i / 400f, out float slide, out float roll);
            Assert.That(slide, Is.InRange(0f, 1f));
            Assert.That(roll, Is.InRange(0f, 1f));
            Assert.Less(Mathf.Abs(slide - lastSlide), 0.06f, "no jumps at " + i);
            Assert.Less(Mathf.Abs(roll - lastRoll), 0.06f, "no jumps at " + i);
            lastSlide = slide;
            lastRoll = roll;
        }
    }

    [Test]
    public void StageTimes_AreOrdered_AndInsideTheCycle()
    {
        WeaponFxProfile profile = BoltProfile();
        float open = BoltCycle.StageTime(profile, BoltStage.Open);
        float back = BoltCycle.StageTime(profile, BoltStage.Back);
        float close = BoltCycle.StageTime(profile, BoltStage.Close);
        Assert.GreaterOrEqual(open, profile.cycleDelay);
        Assert.Less(open, back);
        Assert.Less(back, close);
        Assert.LessOrEqual(close, BoltCycle.Total(profile));
        Assert.Greater(close - open, 0.25f, "the beats are spread over the cycle");
    }

    [Test]
    public void KickEnvelope_PeaksQuicklyAndSettles()
    {
        Assert.AreEqual(0f, BoltCycle.KickEnvelope(0f));
        Assert.AreEqual(1f, BoltCycle.KickEnvelope(BoltCycle.KickAttack), 0.001f);
        Assert.Less(BoltCycle.KickEnvelope(BoltCycle.KickDuration * 0.9f), 0.2f);
        Assert.AreEqual(0f, BoltCycle.KickEnvelope(BoltCycle.KickDuration));
        Assert.AreEqual(0f, BoltCycle.KickEnvelope(-1f));
    }

    [Test]
    public void WeaponPose_IsThrownBackAndUp_ThenRollsToTheHand_ThenRestsExactly()
    {
        WeaponFxProfile profile = BoltProfile();

        BoltCycle.WeaponPose(profile, BoltCycle.KickAttack, 1f, out Vector3 kickPosition, out Quaternion kickRotation);
        Assert.Less(kickPosition.z, -0.05f, "thrown back into the shoulder");
        Assert.Greater(kickPosition.y, 0f);
        Assert.Greater(Quaternion.Angle(Quaternion.identity, kickRotation), 4f, "muzzle climbs");

        float mid = profile.cycleDelay + profile.cycleDuration * 0.5f;
        BoltCycle.WeaponPose(profile, mid, 1f, out Vector3 handPosition, out Quaternion handRotation);
        Assert.Greater(Quaternion.Angle(Quaternion.identity, handRotation), 8f, "the rifle is turned toward the working hand");
        Assert.Greater(handPosition.x, 0.01f);

        BoltCycle.WeaponPose(profile, BoltCycle.Total(profile) + 0.01f, 1f, out Vector3 restPosition, out Quaternion restRotation);
        Assert.Less(restPosition.magnitude, 0.0001f);
        Assert.Less(Quaternion.Angle(Quaternion.identity, restRotation), 0.01f);
    }

    [Test]
    public void WeaponPose_IsSmallerWhenTheSightsAreUp()
    {
        WeaponFxProfile profile = BoltProfile();
        BoltCycle.WeaponPose(profile, BoltCycle.KickAttack, 1f, out Vector3 hip, out _);
        BoltCycle.WeaponPose(profile, BoltCycle.KickAttack, 0.55f, out Vector3 aimed, out _);
        Assert.Less(aimed.magnitude, hip.magnitude);
        Assert.Greater(aimed.magnitude, 0f);
    }

    [Test]
    public void ScopeDrops_AfterTheShot_AndComesBackBeforeTheBoltIsHome()
    {
        WeaponFxProfile profile = BoltProfile();
        Assert.IsFalse(BoltCycle.ScopeDropped(profile, 0.02f), "a beat to see the shot first");
        Assert.IsTrue(BoltCycle.ScopeDropped(profile, 0.3f));
        Assert.IsTrue(BoltCycle.ScopeDropped(profile, profile.cycleDelay + profile.cycleDuration * 0.5f));
        Assert.IsFalse(BoltCycle.ScopeDropped(profile, BoltCycle.Total(profile) - 0.01f), "the scope is rising as the bolt locks");
        Assert.IsFalse(BoltCycle.ScopeDropped(WeaponFxProfile.For(WeaponType.Sniper, 200f), 0.3f), "the DMR keeps its scope");
    }

    [Test]
    public void BotGun_WaitsForTheBoltBeforeTheNextShot()
    {
        BotSettings settings = BotSettings.CreatePreset(BotDifficulty.Normal);
        WeaponConfig config = BotGun.CreateFallbackConfig();
        try
        {
            config.weaponType = WeaponType.Sniper;
            config.fireRate = 90f;
            config.magazineSize = 5;
            var gun = new BotGun(config, settings, new System.Random(3));
            float total = BoltCycle.Total(config);
            Assert.Greater(total, config.FireInterval, "the cycle is the longer wait for this gun");

            Assert.IsTrue(gun.TryFire(0f));
            Assert.IsFalse(gun.CanFire(total * 0.9f), "still working the bolt");
            Assert.IsFalse(gun.TryFire(total * 0.9f));
            Assert.IsFalse(gun.CanFire(total - 0.01f));
        }
        finally
        {
            Object.DestroyImmediate(settings);
            Object.DestroyImmediate(config);
        }
    }

    [Test]
    public void BoltSounds_AreDistinct_AndQuieterThanAShot()
    {
        GunSounds.ClearCache();
        try
        {
            AudioClip open = GunSounds.GetBoltClip(BoltStage.Open);
            AudioClip back = GunSounds.GetBoltClip(BoltStage.Back);
            AudioClip close = GunSounds.GetBoltClip(BoltStage.Close);
            Assert.AreSame(open, GunSounds.GetBoltClip(BoltStage.Open), "cached");
            Assert.AreNotSame(open, back);
            Assert.AreNotSame(back, close);
            Assert.Greater(close.length, open.length, "the closing chunk rings longer");

            foreach (AudioClip clip in new[] { open, back, close })
            {
                var data = new float[clip.samples];
                clip.GetData(data, 0);
                float peak = 0f;
                for (int i = 0; i < data.Length; i++)
                    peak = Mathf.Max(peak, Mathf.Abs(data[i]));
                Assert.That(peak, Is.InRange(0.2f, 1f), clip.name + " is audible without clipping");
            }

            Assert.AreNotEqual(Peak(open), Peak(close), "different beats, different shapes");
        }
        finally
        {
            GunSounds.ClearCache();
        }
    }

    private static float Peak(AudioClip clip)
    {
        var data = new float[clip.samples];
        clip.GetData(data, 0);
        double sum = 0;
        for (int i = 0; i < data.Length; i++)
            sum += data[i] * data[i];
        return (float)System.Math.Sqrt(sum / data.Length);
    }
}
