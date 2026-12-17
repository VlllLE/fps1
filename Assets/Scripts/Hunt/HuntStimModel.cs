using UnityEngine;

/// <summary>Pure stim cooldown: full heal on use, then a fixed recharge. Solo/Squad Hunt only at the call site.</summary>
public sealed class HuntStimModel
{
    public const float RechargeSeconds = 15f;

    private float readyAt;
    private float clock;

    public float Clock => clock;
    public float ReadyAt => readyAt;
    public bool IsReady => clock >= readyAt;
    public float Remaining => Mathf.Max(0f, readyAt - clock);
    public float Recharge01 => IsReady ? 1f : 1f - Mathf.Clamp01(Remaining / RechargeSeconds);

    public void SetClock(float now) => clock = now;

    public void Step(float now) => clock = now;

    /// <summary>Starts the recharge. Caller applies the heal. Returns false when still recharging.</summary>
    public bool TryUse(float now)
    {
        clock = now;
        if (!IsReady)
            return false;
        readyAt = now + RechargeSeconds;
        return true;
    }

    public void Reset(float now = 0f)
    {
        clock = now;
        readyAt = now;
    }
}
