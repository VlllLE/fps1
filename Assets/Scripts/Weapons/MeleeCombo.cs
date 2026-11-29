using UnityEngine;

/// <summary>Attack styles a melee weapon cycles through while the player keeps swinging.</summary>
public enum MeleeStyle
{
    Forehand,
    Backhand,
    Overhead,
    FlipSlash,
    Thrust
}

/// <summary>Non-attack tricks of a melee weapon: the draw flourish, the inspect flip and the idle fidget.</summary>
public enum MeleeFlourish
{
    None,
    Draw,
    Inspect,
    Idle
}

/// <summary>
/// Pure timing and shape helpers for the knife's showy animations. Shared by the first-person
/// <see cref="MeleeSlashAnimator"/> and the third-person body so both play the same style at the same time.
/// </summary>
public static class MeleeCombo
{
    /// <summary>Seconds after a swing during which the next swing continues the combo.</summary>
    public const float ComboWindow = 0.9f;

    /// <summary>Seconds the hands rest on a melee weapon before it fidgets with an idle flip.</summary>
    public const float IdleFidgetDelay = 9f;

    private static readonly MeleeStyle[] Cycle =
    {
        MeleeStyle.Forehand,
        MeleeStyle.Backhand,
        MeleeStyle.Overhead,
        MeleeStyle.FlipSlash,
        MeleeStyle.Thrust
    };

    public static int StyleCount => Cycle.Length;

    /// <summary>Style of the swing at <paramref name="comboIndex"/> (wraps around).</summary>
    public static MeleeStyle StyleAt(int comboIndex)
    {
        int n = Cycle.Length;
        return Cycle[((comboIndex % n) + n) % n];
    }

    /// <summary>The combo index of the next swing: it continues while the previous swing is recent enough, otherwise restarts.</summary>
    public static int NextIndex(int currentIndex, float secondsSinceLastSwing, bool hadPreviousSwing)
    {
        if (!hadPreviousSwing || secondsSinceLastSwing > ComboWindow)
            return 0;
        return currentIndex + 1;
    }

    /// <summary>How long a flourish lasts in seconds.</summary>
    public static float FlourishDuration(MeleeFlourish kind)
    {
        switch (kind)
        {
            case MeleeFlourish.Draw: return 0.85f;
            case MeleeFlourish.Inspect: return 1.9f;
            case MeleeFlourish.Idle: return 1.1f;
            default: return 0f;
        }
    }

    /// <summary>Full turns the blade makes around the finger ring during a flourish.</summary>
    public static float FlourishTurns(MeleeFlourish kind)
    {
        switch (kind)
        {
            case MeleeFlourish.Draw: return 1f;
            case MeleeFlourish.Inspect: return 3f;
            case MeleeFlourish.Idle: return 1f;
            default: return 0f;
        }
    }

    /// <summary>Spin angle in degrees about the ring axis at normalised time <paramref name="t"/> (0 at both ends).</summary>
    public static float FlourishSpin(MeleeFlourish kind, float t)
    {
        float turns = FlourishTurns(kind);
        if (turns <= 0f)
            return 0f;
        t = Mathf.Clamp01(t);
        float eased;
        if (kind == MeleeFlourish.Inspect)
        {
            // Wind up slowly, whip two quick flips, then settle.
            float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.62f, t)) * 2f;
            float b = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 0.9f, t));
            eased = (a + b) / 3f;
        }
        else
        {
            eased = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.85f, t));
        }

        return 360f * turns * eased;
    }

    /// <summary>Vertical toss of the knife in metres at <paramref name="t"/> (flourishes throw it slightly up).</summary>
    public static float FlourishLift(MeleeFlourish kind, float t)
    {
        t = Mathf.Clamp01(t);
        float height = kind == MeleeFlourish.Draw ? 0.07f : (kind == MeleeFlourish.Inspect ? 0.05f : 0.04f);
        float bump = Mathf.Sin(Mathf.Clamp01(Mathf.InverseLerp(0.1f, 0.9f, t)) * Mathf.PI);
        return height * bump;
    }
}
