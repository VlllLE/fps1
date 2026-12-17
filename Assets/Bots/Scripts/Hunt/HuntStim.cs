using UnityEngine;

/// <summary>Q stim for Solo/Squad Hunt: refill health to full, then 15s recharge. Disabled outside Hunt / in bomb modes.</summary>
[DisallowMultipleComponent]
public sealed class HuntStim : MonoBehaviour
{
    public const KeyCode StimKey = KeyCode.Q;

    private readonly HuntStimModel model = new HuntStimModel();
    private PlayerHealth health;
    private bool active;

    public HuntStimModel Model => model;
    public bool Active => active;
    public bool IsReady => active && model.IsReady;
    public float Remaining => model.Remaining;
    public float Recharge01 => model.Recharge01;

    public void Bind(PlayerHealth owner)
    {
        health = owner;
    }

    public void SetActive(bool enabled)
    {
        active = enabled;
        if (enabled)
            model.Reset(Time.unscaledTime);
    }

    private void Awake()
    {
        if (health == null)
            health = GetComponent<PlayerHealth>();
    }

    private void Update()
    {
        if (!active || health == null)
            return;

        model.Step(Time.unscaledTime);
        if (health.IsDead || LoadoutPauseMenu.AnyMenuOpen)
            return;
        if (!Input.GetKeyDown(StimKey))
            return;
        TryUse();
    }

    /// <summary>Heals to full and starts the recharge when ready and the player is injured.</summary>
    public bool TryUse()
    {
        if (!active || health == null || health.IsDead)
            return false;
        if (health.CurrentHealth >= health.MaxHealth)
            return false;
        if (!model.TryUse(Time.unscaledTime))
            return false;

        health.Heal(health.MaxHealth - health.CurrentHealth);
        return true;
    }
}
