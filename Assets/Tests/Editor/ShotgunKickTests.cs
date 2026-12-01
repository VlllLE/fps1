using NUnit.Framework;
using UnityEngine;

/// <summary>Pure-math checks for the shotgun's whole-gun kick pose (no fire gate, no scope drop).</summary>
public class ShotgunKickTests
{
    private WeaponConfig Make(WeaponType type)
    {
        var config = ScriptableObject.CreateInstance<WeaponConfig>();
        config.weaponType = type;
        return config;
    }

    [Test]
    public void AppliesOnlyToShotguns()
    {
        WeaponConfig shotgun = Make(WeaponType.Shotgun);
        WeaponConfig rifle = Make(WeaponType.AssaultRifle);
        WeaponConfig sniper = Make(WeaponType.Sniper);

        Assert.IsTrue(ShotgunKick.AppliesTo(shotgun));
        Assert.IsFalse(ShotgunKick.AppliesTo(rifle));
        Assert.IsFalse(ShotgunKick.AppliesTo(sniper));
        Assert.IsFalse(ShotgunKick.AppliesTo(null));

        Object.DestroyImmediate(shotgun);
        Object.DestroyImmediate(rifle);
        Object.DestroyImmediate(sniper);
    }

    [Test]
    public void KickEnvelope_PeaksQuicklyAndSettles()
    {
        Assert.AreEqual(0f, ShotgunKick.KickEnvelope(0f));
        Assert.AreEqual(1f, ShotgunKick.KickEnvelope(ShotgunKick.KickAttack), 0.001f);
        Assert.Less(ShotgunKick.KickEnvelope(ShotgunKick.KickDuration * 0.9f), 0.25f);
        Assert.AreEqual(0f, ShotgunKick.KickEnvelope(ShotgunKick.KickDuration));
        Assert.AreEqual(0f, ShotgunKick.KickEnvelope(-1f));
    }

    [Test]
    public void PumpWeight_PeaksAfterTheKick_AndEndsBeforeKickDuration()
    {
        Assert.AreEqual(0f, ShotgunKick.PumpWeight(0f));
        Assert.AreEqual(0f, ShotgunKick.PumpWeight(ShotgunKick.KickAttack));
        Assert.Greater(ShotgunKick.PumpWeight(ShotgunKick.PumpPeak), 0.95f);
        Assert.AreEqual(0f, ShotgunKick.PumpWeight(ShotgunKick.PumpEnd));
        Assert.Less(ShotgunKick.PumpEnd, ShotgunKick.KickDuration);
    }

    [Test]
    public void WeaponPose_ThrowsBackAndClimbs_ThenPumps_ThenRests()
    {
        ShotgunKick.WeaponPose(ShotgunKick.KickAttack, 1f, out Vector3 kickPos, out Quaternion kickRot);
        Assert.Less(kickPos.z, -0.07f, "thrown back into the shoulder");
        Assert.Greater(kickPos.y, 0.01f);
        Assert.Greater(Quaternion.Angle(Quaternion.identity, kickRot), 6f, "muzzle climbs");

        ShotgunKick.WeaponPose(ShotgunKick.PumpPeak, 1f, out Vector3 pumpPos, out Quaternion pumpRot);
        Assert.Greater(Quaternion.Angle(Quaternion.identity, pumpRot), 1f, "pump lean is visible");
        Assert.Greater(Mathf.Abs(pumpPos.x) + Mathf.Abs(pumpPos.y), 0.005f);

        ShotgunKick.WeaponPose(ShotgunKick.KickDuration + 0.01f, 1f, out Vector3 restPos, out Quaternion restRot);
        Assert.Less(restPos.magnitude, 0.0001f);
        Assert.Less(Quaternion.Angle(Quaternion.identity, restRot), 0.01f);
    }

    [Test]
    public void WeaponPose_IsShorterThanTheBoltRechamber_AndNeverGatesFire()
    {
        Assert.Less(ShotgunKick.KickDuration, 0.6f, "shotgun kick settles faster than a bolt cycle");
        Assert.Less(ShotgunKick.KickDuration, BoltCycle.Total(WeaponFxProfile.For(WeaponType.Sniper, 55f)));
        Assert.IsFalse(WeaponFxProfile.For(WeaponType.Shotgun, 75f).boltAction, "pump is not a bolt");
        Assert.AreEqual(0f, BoltCycle.Total(WeaponFxProfile.For(WeaponType.Shotgun, 75f)));
    }

    [Test]
    public void WeaponPose_ScalesWithStrength_AndMovesSmoothly()
    {
        ShotgunKick.WeaponPose(ShotgunKick.KickAttack, 1f, out Vector3 full, out _);
        ShotgunKick.WeaponPose(ShotgunKick.KickAttack, 0.5f, out Vector3 half, out _);
        Assert.AreEqual(full.z * 0.5f, half.z, 0.0001f);

        Vector3 last = Vector3.zero;
        for (int i = 0; i <= 200; i++)
        {
            float t = i / 200f * ShotgunKick.KickDuration;
            ShotgunKick.WeaponPose(t, 1f, out Vector3 p, out Quaternion r);
            Assert.Less(Quaternion.Angle(Quaternion.identity, r), 20f);
            Assert.Less((p - last).magnitude, 0.05f, "no jumps at " + i);
            last = p;
        }
    }
}
