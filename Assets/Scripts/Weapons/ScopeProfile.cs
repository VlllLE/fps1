using UnityEngine;

/// <summary>
/// Optical scope description for a weapon: the magnification steps (one entry is a fixed scope), plus the maths that
/// turns a magnification into a camera field of view and a look-sensitivity multiplier.
/// </summary>
public sealed class ScopeProfile
{
    /// <summary>ADS progress at which the scope picture takes over (overlay up, gun model hidden).</summary>
    public const float OverlayThreshold = 0.9f;

    public static readonly float[] BoltSteps = { 4f, 8f };
    public static readonly float[] MarksmanSteps = { 3f };

    /// <summary>Fire rate (rounds per minute) from which a scoped rifle counts as a semi-auto marksman rifle.</summary>
    private const float MarksmanFireRate = 120f;

    public float[] Magnifications { get; }
    public bool Variable => Magnifications.Length > 1;

    public ScopeProfile(float[] magnifications)
    {
        Magnifications = magnifications != null && magnifications.Length > 0 ? magnifications : MarksmanSteps;
    }

    public float Clamp(int index) => Magnifications[Mathf.Clamp(index, 0, Magnifications.Length - 1)];

    /// <summary>
    /// The scope of <paramref name="config"/>, or null when the weapon has none. A fitted 2x or 4x optic attachment
    /// wins; otherwise an explicit <see cref="WeaponConfig.scopeMagnifications"/> list; otherwise snipers get a scope:
    /// a 4x/8x variable one for the bolt-action rifle and a fixed 3x for the faster marksman rifle.
    /// </summary>
    public static ScopeProfile For(WeaponConfig config)
    {
        if (config == null)
            return null;

        if ((config.attachments & WeaponAttachment.Scope4x) != 0)
            return new ScopeProfile(new[] { 4f });
        if ((config.attachments & WeaponAttachment.Scope2x) != 0)
            return new ScopeProfile(new[] { 2f });

        return BuiltIn(config);
    }

    /// <summary>The scope built into the weapon itself (ignores fitted optic attachments).</summary>
    public static ScopeProfile BuiltIn(WeaponConfig config)
    {
        if (config == null)
            return null;

        WeaponConfig source = config.BaseConfig;
        if (source.scopeMagnifications != null && source.scopeMagnifications.Length > 0)
            return new ScopeProfile(source.scopeMagnifications);

        if (source.weaponType != WeaponType.Sniper)
            return null;

        return new ScopeProfile(source.fireRate >= MarksmanFireRate ? MarksmanSteps : BoltSteps);
    }

    /// <summary>Vertical field of view (degrees) that shows <paramref name="magnification"/> times the angular size of <paramref name="baseFov"/>.</summary>
    public static float FovFor(float baseFov, float magnification)
    {
        float mag = Mathf.Max(1f, magnification);
        float half = Mathf.Atan(Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad) / mag);
        return half * 2f * Mathf.Rad2Deg;
    }

    /// <summary>Look-sensitivity multiplier that keeps the angular mouse speed proportional to the zoomed field of view.</summary>
    public static float SensitivityScale(float currentFov, float baseFov)
    {
        if (baseFov <= 0.01f)
            return 1f;
        float scale = Mathf.Tan(currentFov * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad);
        return Mathf.Clamp(scale, 0.05f, 1f);
    }
}

/// <summary>
/// Hand tremor of a scoped rifle, in degrees of view offset, plus the hold-breath stamina that steadies it. Pure maths
/// driven by the caller's clock so tests can step it deterministically.
/// </summary>
public sealed class ScopeSway
{
    public const float NormalAmplitude = 0.30f;
    public const float SteadyFactor = 0.12f;
    public const float WindedFactor = 1.6f;
    public const float BreathSeconds = 4f;
    public const float RecoverySeconds = 3.5f;
    public const float WindedUntil = 0.4f;

    private readonly float seed;
    private float amplitude = NormalAmplitude;

    public ScopeSway(float seed = 0f)
    {
        this.seed = seed;
    }

    /// <summary>Remaining breath, 1 when full.</summary>
    public float Breath { get; private set; } = 1f;
    public bool Holding { get; private set; }
    public bool Winded { get; private set; }
    public float Amplitude => amplitude;
    public Vector2 Offset { get; private set; }

    public void Reset()
    {
        Breath = 1f;
        Holding = false;
        Winded = false;
        amplitude = NormalAmplitude;
        Offset = Vector2.zero;
    }

    public void Tick(float dt, float time, bool holdInput)
    {
        if (Winded && Breath >= WindedUntil && !holdInput)
            Winded = false;

        Holding = holdInput && !Winded && Breath > 0f;
        if (Holding)
        {
            Breath = Mathf.Max(0f, Breath - dt / BreathSeconds);
            if (Breath <= 0f)
            {
                Holding = false;
                Winded = true;
            }
        }
        else
        {
            Breath = Mathf.Min(1f, Breath + dt / RecoverySeconds);
        }

        float target = NormalAmplitude * (Holding ? SteadyFactor : Winded ? WindedFactor : 1f);
        amplitude = Mathf.Lerp(amplitude, target, 1f - Mathf.Exp(-6f * dt));

        float x = (Mathf.PerlinNoise(time * 0.55f, seed) - 0.5f) * 2f;
        float y = (Mathf.PerlinNoise(seed + 31.7f, time * 0.55f) - 0.5f) * 2f;
        float breathing = Mathf.Sin(time * 1.4f) * 0.5f;
        Offset = new Vector2(x, y + breathing) * amplitude;
    }
}
