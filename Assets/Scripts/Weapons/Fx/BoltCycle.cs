using UnityEngine;

/// <summary>The audible beats of working a rifle bolt, in order.</summary>
public enum BoltStage
{
    Open = 0,
    Back,
    Close
}

/// <summary>
/// The rechamber of a bolt-action rifle after a shot: a hard kickback of the whole weapon, then the bolt is unlocked,
/// drawn back (the empty case leaves), pushed forward and locked, and only then may the next shot be fired. Pure math over
/// time so the first-person weapon, the bots' sounds and the tests share one timeline. The cycle's own timing
/// (<see cref="WeaponFxProfile.cycleDelay"/> and <see cref="WeaponFxProfile.cycleDuration"/>) places it after the kick.
/// </summary>
public static class BoltCycle
{
    /// <summary>Fractions of the cycle: the bolt handle lifts until here, is drawn back until <see cref="PullEnd"/>, rests, and is pushed home until <see cref="PushEnd"/>.</summary>
    public const float UnlockEnd = 0.18f;
    public const float PullEnd = 0.45f;
    public const float HoldEnd = 0.55f;
    public const float PushEnd = 0.82f;

    public const float KickDuration = 0.55f;
    public const float KickAttack = 0.05f;

    /// <summary>A scoped shooter comes out of the scope this long after the shot, so the bolt can be seen, and goes back in as it locks.</summary>
    public const float ScopeDropDelay = 0.1f;
    public const float ScopeBlendTime = 0.14f;

    public static bool IsBoltAction(WeaponConfig config)
    {
        return config != null && WeaponFxProfile.For(config).boltAction;
    }

    /// <summary>Seconds from the shot until the next shot is allowed (0 for guns without a bolt cycle).</summary>
    public static float Total(WeaponFxProfile profile)
    {
        return profile.boltAction ? profile.cycleDelay + profile.cycleDuration : 0f;
    }

    public static float Total(WeaponConfig config)
    {
        return config == null ? 0f : Total(WeaponFxProfile.For(config));
    }

    /// <summary>Seconds after the shot when the bolt is fully back and the empty case is thrown out.</summary>
    public static float EjectTime(WeaponFxProfile profile)
    {
        return profile.cycleDelay + PullEnd * profile.cycleDuration;
    }

    public static float StageTime(WeaponFxProfile profile, BoltStage stage)
    {
        switch (stage)
        {
            case BoltStage.Open: return profile.cycleDelay + 0.03f * profile.cycleDuration;
            case BoltStage.Back: return profile.cycleDelay + PullEnd * profile.cycleDuration;
            default: return profile.cycleDelay + PushEnd * profile.cycleDuration;
        }
    }

    /// <summary>
    /// The bolt handle at fraction <paramref name="p"/> (0 to 1) of the cycle: <paramref name="roll"/> is how far the handle
    /// is lifted (0 locked, 1 up) and <paramref name="slide"/> how far the bolt is drawn back (0 forward, 1 fully back).
    /// </summary>
    public static void Pose(float p, out float slide, out float roll)
    {
        p = Mathf.Clamp01(p);
        if (p < UnlockEnd)
        {
            roll = Smooth(p / UnlockEnd);
            slide = 0f;
        }
        else if (p < PullEnd)
        {
            roll = 1f;
            slide = Smooth((p - UnlockEnd) / (PullEnd - UnlockEnd));
        }
        else if (p < HoldEnd)
        {
            roll = 1f;
            slide = 1f;
        }
        else if (p < PushEnd)
        {
            roll = 1f;
            slide = 1f - Smooth((p - HoldEnd) / (PushEnd - HoldEnd));
        }
        else
        {
            slide = 0f;
            roll = 1f - Smooth((p - PushEnd) / (1f - PushEnd));
        }
    }

    /// <summary>The cycle fraction (0 to 1) at <paramref name="timeSinceShot"/> seconds after the shot; 0 before it starts, 1 after it ends.</summary>
    public static float CycleFraction(WeaponFxProfile profile, float timeSinceShot)
    {
        return Mathf.Clamp01((timeSinceShot - profile.cycleDelay) / Mathf.Max(0.0001f, profile.cycleDuration));
    }

    /// <summary>The shove of the shot itself: quick to the peak, then easing back to rest (0 at rest, 1 at the peak).</summary>
    public static float KickEnvelope(float timeSinceShot)
    {
        if (timeSinceShot <= 0f || timeSinceShot >= KickDuration)
            return 0f;
        if (timeSinceShot < KickAttack)
            return Smooth(timeSinceShot / KickAttack);
        float fall = (timeSinceShot - KickAttack) / (KickDuration - KickAttack);
        return 1f - Smooth(fall);
    }

    /// <summary>
    /// The extra pose of the whole weapon (offsets added to the ready pose): thrown back into the shoulder with the muzzle
    /// climbing, then rolled toward the shooter's working hand while the bolt is cycled. <paramref name="strength"/> scales
    /// it down when the sights are up.
    /// </summary>
    public static void WeaponPose(WeaponFxProfile profile, float timeSinceShot, float strength, out Vector3 position, out Quaternion rotation)
    {
        float kick = KickEnvelope(timeSinceShot);
        float p = CycleFraction(profile, timeSinceShot);
        float hand = timeSinceShot < profile.cycleDelay ? 0f : HandWeight(p);

        position = new Vector3(0.018f * hand, 0.014f * kick - 0.026f * hand, -0.085f * kick) * strength;
        float pitch = -7f * kick + 4f * hand;
        float roll = -13f * hand;
        float yaw = 3f * hand;
        rotation = Quaternion.Euler(pitch * strength, yaw * strength, roll * strength);
    }

    /// <summary>How far the rifle is turned toward the working hand during the cycle: eased in, held, eased out.</summary>
    public static float HandWeight(float p)
    {
        p = Mathf.Clamp01(p);
        if (p < 0.12f)
            return Smooth(p / 0.12f);
        if (p > 0.88f)
            return 1f - Smooth((p - 0.88f) / 0.12f);
        return 1f;
    }

    /// <summary>Whether a scoped view should be down: from just after the shot until the bolt is closing.</summary>
    public static bool ScopeDropped(WeaponFxProfile profile, float timeSinceShot)
    {
        float total = Total(profile);
        return total > 0f && timeSinceShot >= ScopeDropDelay && timeSinceShot < total - ScopeBlendTime;
    }

    private static float Smooth(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }
}
