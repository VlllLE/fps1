using UnityEngine;

/// <summary>
/// Timed burst of a thermal optic: while the shooter wants it (aiming through a thermal sight that is ready), the
/// view stays active for <see cref="ActiveSeconds"/>, then a cooldown of <see cref="CooldownSeconds"/> must pass before
/// another burst. Pure maths over the caller's clock so tests can step it without a scene.
/// </summary>
public sealed class ThermalSight
{
    public const float ActiveSeconds = 4f;
    public const float CooldownSeconds = 8f;

    public float ActiveRemaining { get; private set; }
    public float CooldownRemaining { get; private set; }
    public bool IsActive => ActiveRemaining > 0f;
    public bool IsReady => !IsActive && CooldownRemaining <= 0f;

    public void Reset()
    {
        ActiveRemaining = 0f;
        CooldownRemaining = 0f;
    }

    /// <summary>
    /// Advances the clock by <paramref name="dt"/>. When <paramref name="wantActive"/> is true and the sight is ready,
    /// a new burst starts. Leaving the aim early ends the burst and starts the cooldown.
    /// </summary>
    public void Tick(float dt, bool wantActive)
    {
        dt = Mathf.Max(0f, dt);
        if (ActiveRemaining > 0f)
        {
            if (!wantActive)
            {
                ActiveRemaining = 0f;
                CooldownRemaining = CooldownSeconds;
                return;
            }

            ActiveRemaining = Mathf.Max(0f, ActiveRemaining - dt);
            if (ActiveRemaining <= 0f)
                CooldownRemaining = CooldownSeconds;
            return;
        }

        if (CooldownRemaining > 0f)
            CooldownRemaining = Mathf.Max(0f, CooldownRemaining - dt);

        if (wantActive && CooldownRemaining <= 0f)
            ActiveRemaining = ActiveSeconds;
    }
}
