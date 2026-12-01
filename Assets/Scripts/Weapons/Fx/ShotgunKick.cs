using UnityEngine;

/// <summary>
/// The first-person kick of a pump shotgun shot: the whole gun is thrown back into the shoulder with the muzzle
/// climbing, then a short pump-rack lean as the forend cycles, and it settles. Pure math over time so the weapon
/// controller and the tests share one curve. Unlike <see cref="BoltCycle"/> this never gates the next shot and never
/// drops the sights — fire rate and ADS stay on the normal weapon rules.
/// </summary>
public static class ShotgunKick
{
    public const float KickDuration = 0.42f;
    public const float KickAttack = 0.045f;
    /// <summary>When the pump-rack lean of the whole gun peaks (matches the prefab's pump delay + mid-stroke).</summary>
    public const float PumpPeak = 0.22f;
    public const float PumpEnd = 0.38f;

    public static bool AppliesTo(WeaponConfig config)
    {
        return config != null && config.weaponType == WeaponType.Shotgun;
    }

    /// <summary>The shove of the shot itself: quick to the peak, then easing back (0 at rest, 1 at the peak).</summary>
    public static float KickEnvelope(float timeSinceShot)
    {
        if (timeSinceShot <= 0f || timeSinceShot >= KickDuration)
            return 0f;
        if (timeSinceShot < KickAttack)
            return Smooth(timeSinceShot / KickAttack);
        float fall = (timeSinceShot - KickAttack) / (KickDuration - KickAttack);
        return 1f - Smooth(fall);
    }

    /// <summary>How far the gun leans into the pump stroke after the shot (0..1). Peaks around <see cref="PumpPeak"/>.</summary>
    public static float PumpWeight(float timeSinceShot)
    {
        if (timeSinceShot <= KickAttack || timeSinceShot >= PumpEnd)
            return 0f;
        if (timeSinceShot < PumpPeak)
            return Smooth((timeSinceShot - KickAttack) / Mathf.Max(0.0001f, PumpPeak - KickAttack));
        return 1f - Smooth((timeSinceShot - PumpPeak) / Mathf.Max(0.0001f, PumpEnd - PumpPeak));
    }

    /// <summary>
    /// Extra pose of the whole weapon (offsets added on top of the ready pose and the fire-kick spring).
    /// <paramref name="strength"/> scales it down when the sights are up so ADS stays readable.
    /// </summary>
    public static void WeaponPose(float timeSinceShot, float strength, out Vector3 position, out Quaternion rotation)
    {
        float kick = KickEnvelope(timeSinceShot);
        float pump = PumpWeight(timeSinceShot);
        strength = Mathf.Max(0f, strength);

        // Harder rear shove and muzzle climb than the ordinary fire-kick spring alone; the pump lean is smaller and later.
        position = new Vector3(
            0.012f * pump,
            0.02f * kick - 0.018f * pump,
            -0.11f * kick + 0.02f * pump) * strength;
        float pitch = -11f * kick + 3.5f * pump;
        float yaw = 2.5f * pump;
        float roll = -4f * pump;
        rotation = Quaternion.Euler(pitch * strength, yaw * strength, roll * strength);
    }

    /// <summary>True while any part of the kick or pump lean is still affecting the pose.</summary>
    public static bool IsActive(float timeSinceShot)
    {
        return timeSinceShot >= 0f && timeSinceShot < KickDuration;
    }

    private static float Smooth(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }
}
