using UnityEngine;

/// <summary>
/// The "look at your gun" animation behind the F key on firearms: the weapon rolls and yaws into view, the shooter checks
/// the magazine and works the bolt, slide or pump, and the gun settles back into the ready pose. Everything is pure
/// math over normalised time so the first-person weapon, the third-person body and the tests share one curve per gun type.
/// </summary>
public static class GunInspect
{
    /// <summary>One frame of the animation. Offsets are weapon-local and added on top of the ready pose.</summary>
    public struct Pose
    {
        public Vector3 position;
        public Vector3 euler;
        /// <summary>0..1: how far the magazine is pulled out of its well for the check.</summary>
        public float magazine;
        /// <summary>0..1: how far the bolt, slide or pump is drawn back.</summary>
        public float bolt;
    }

    public const float MinDuration = 1.4f;

    /// <summary>Whether this weapon can be inspected (every firearm; the knife has its own flourish).</summary>
    public static bool Supports(WeaponConfig config)
    {
        return config != null && !config.IsMelee;
    }

    public static bool IsBoltAction(WeaponConfig config)
    {
        return config != null && WeaponFxProfile.For(config).boltAction;
    }

    public static float Duration(WeaponType type, bool boltAction)
    {
        switch (type)
        {
            case WeaponType.Pistol: return 1.6f;
            case WeaponType.SMG: return 1.7f;
            case WeaponType.Shotgun: return 2.1f;
            case WeaponType.LMG: return 2.4f;
            case WeaponType.Launcher: return 1.8f;
            case WeaponType.Sniper: return boltAction ? 2.6f : 2.1f;
            default: return 2.0f;
        }
    }

    public static float Duration(WeaponConfig config)
    {
        return config == null ? MinDuration : Duration(config.weaponType, IsBoltAction(config));
    }

    /// <summary>Whether the check includes pulling the magazine out a little (guns with a visible magazine).</summary>
    public static bool ChecksMagazine(WeaponType type, bool boltAction)
    {
        return type != WeaponType.Shotgun && type != WeaponType.Launcher && !boltAction;
    }

    /// <summary>The pose at normalised time <paramref name="t"/> (0 = start, 1 = back in the ready pose).</summary>
    public static Pose Evaluate(WeaponType type, bool boltAction, float t)
    {
        t = Mathf.Clamp01(t);
        float enter = Smooth(t / 0.2f);
        float exit = 1f - Smooth((t - 0.8f) / 0.2f);
        float w = enter * exit;

        float wobble = Mathf.Sin(t * Mathf.PI * 2f * 1.5f) * w;
        var pose = new Pose();

        switch (type)
        {
            case WeaponType.Pistol:
                pose.position = new Vector3(0.015f, 0.035f, 0.075f) * w;
                pose.euler = new Vector3(-20f * w, -(34f * w + 6f * wobble), -(62f * w + 4f * wobble));
                pose.bolt = 0.95f * Trapezoid(t, 0.34f, 0.42f, 0.54f, 0.62f);
                pose.magazine = 0.45f * Pulse(t, 0.72f, 0.07f);
                break;
            case WeaponType.SMG:
                pose.position = new Vector3(-0.02f, 0.03f, 0.055f) * w;
                pose.euler = new Vector3(-10f * w, -(46f * w + 7f * wobble), -(40f * w + 5f * wobble));
                pose.magazine = Pulse(t, 0.4f, 0.09f);
                pose.bolt = Pulse(t, 0.68f, 0.07f);
                break;
            case WeaponType.Shotgun:
                pose.position = new Vector3(-0.025f, 0.03f, 0.05f) * w;
                pose.euler = new Vector3(-8f * w, -(50f * w + 6f * wobble), -(28f * w + 4f * wobble));
                pose.bolt = Mathf.Max(Pulse(t, 0.42f, 0.07f), Pulse(t, 0.58f, 0.07f));
                break;
            case WeaponType.Sniper when boltAction:
                pose.position = new Vector3(-0.03f, 0.035f, 0.05f) * w;
                pose.euler = new Vector3(-6f * w, -(40f * w + 5f * wobble), -(22f * w + 3f * wobble));
                pose.bolt = Trapezoid(t, 0.28f, 0.4f, 0.54f, 0.66f);
                break;
            case WeaponType.Launcher:
                pose.position = new Vector3(-0.03f, 0.04f, 0.06f) * w;
                pose.euler = new Vector3(-12f * w, -(44f * w + 5f * wobble), -(26f * w + 3f * wobble));
                break;
            case WeaponType.LMG:
                pose.position = new Vector3(-0.045f, 0.035f, 0.045f) * w;
                pose.euler = new Vector3(-7f * w, -(52f * w + 5f * wobble), -(26f * w + 3f * wobble));
                pose.magazine = Pulse(t, 0.4f, 0.11f);
                pose.bolt = Pulse(t, 0.7f, 0.07f);
                break;
            default:
                pose.position = new Vector3(-0.04f, 0.03f, 0.05f) * w;
                pose.euler = new Vector3(-9f * w, -(48f * w + 6f * wobble), -(34f * w + 4f * wobble));
                pose.magazine = Pulse(t, 0.4f, 0.1f);
                pose.bolt = Pulse(t, 0.68f, 0.07f);
                break;
        }

        pose.position += new Vector3(0f, 0f, -0.012f * pose.bolt);
        return pose;
    }

    private static float Smooth(float x)
    {
        float c = Mathf.Clamp01(x);
        return c * c * (3f - 2f * c);
    }

    private static float Pulse(float t, float center, float halfWidth)
    {
        float d = Mathf.Abs(t - center) / Mathf.Max(halfWidth, 0.001f);
        if (d >= 1f)
            return 0f;
        float v = 1f - d;
        return v * v * (3f - 2f * v);
    }

    private static float Trapezoid(float t, float riseStart, float riseEnd, float fallStart, float fallEnd)
    {
        if (t <= riseStart || t >= fallEnd)
            return 0f;
        if (t < riseEnd)
            return Smooth((t - riseStart) / Mathf.Max(0.0001f, riseEnd - riseStart));
        if (t <= fallStart)
            return 1f;
        return 1f - Smooth((t - fallStart) / Mathf.Max(0.0001f, fallEnd - fallStart));
    }
}
