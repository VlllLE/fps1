using UnityEngine;

/// <summary>
/// Mirrors the first-person weapon state onto the player's third-person <see cref="HumanoidBody"/>: the equipped
/// weapon model, aim/sprint stance, shots and reloads. Added automatically to bodies that hide parts from the local
/// camera; the gun is culled from the first-person camera like the rest of the body.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-90)]
public sealed class PlayerBodyWeaponSync : MonoBehaviour
{
    private HumanoidBody body;
    private WeaponSwitcher switcher;
    private MovementController movement;
    private WeaponController current;
    private WeaponConfig equippedConfig;
    private ProceduralFirstPersonArms arms;
    private bool lookFollowsPrimary = true;

    /// <summary>When false the body keeps whatever look it was given (tests and tools that pin a look).</summary>
    public bool LookFollowsPrimary { get => lookFollowsPrimary; set => lookFollowsPrimary = value; }

    private void OnEnable()
    {
        body = GetComponent<HumanoidBody>();
        movement = GetComponent<MovementController>();
    }

    private void OnDisable()
    {
        Unsubscribe();
        current = null;
    }

    private void Update()
    {
        if (body == null || !body.IsBuilt || body.IsDying)
            return;

        if (switcher == null)
            switcher = GetComponentInChildren<WeaponSwitcher>(true);

        UpdateLook();

        WeaponController weapon = switcher != null ? switcher.CurrentWeapon : null;
        if (weapon != current || (current != null && current.Config != equippedConfig))
            SetWeapon(weapon);

        if (current == null)
            return;

        HoldStance stance = HoldStance.Ready;
        if (current.IsAiming && current.ADSProgress > 0.3f)
            stance = HoldStance.Aim;
        else if (movement != null && (movement.CurrentState == MovementController.MovementState.Sprinting || movement.CurrentState == MovementController.MovementState.Sliding))
            stance = HoldStance.Lowered;
        body.Stance = stance;

        int cycles = 1;
        if (current.Config != null && current.Config.perShellReload)
            cycles = Mathf.Clamp(current.Config.magazineSize - Mathf.Max(0, current.CurrentAmmo), 1, 12);
        body.SetReloadState(current.IsReloading, current.ReloadProgress, cycles);
    }

    /// <summary>Wears the look of the primary weapon (see <see cref="CharacterLooks.ForWeapon"/>) and matches the first-person sleeves to it.</summary>
    private void UpdateLook()
    {
        if (switcher == null || !lookFollowsPrimary)
            return;

        WeaponController primary = switcher.GetWeaponOfType(SlotType.Primary);
        string wanted = primary != null && primary.Config != null ? CharacterLooks.ForWeapon(primary.Config) : CharacterLooks.Soldier;
        if (wanted == body.LookId)
            return;

        body.SetLook(wanted, 0f);
        if (arms == null)
            arms = GetComponentInChildren<ProceduralFirstPersonArms>(true);
        if (arms != null && arms.IsBuilt)
            arms.SetPalette(CharacterLooks.GetArmsPalette(wanted));
        current = null;
    }

    private void SetWeapon(WeaponController weapon)
    {
        Unsubscribe();
        current = weapon;
        if (current == null || current.Config == null)
        {
            body.ClearWeapon();
            current = null;
            return;
        }

        current.OnWeaponFired += HandleFired;
        current.OnMeleeSwing += HandleSwing;
        current.OnMeleeFlourish += HandleFlourish;
        current.OnInspectStarted += HandleInspectStarted;
        current.OnInspectEnded += HandleInspectEnded;
        equippedConfig = current.Config;
        body.EquipWeapon(current.Config, current.gameObject);
        if (current.ActiveFlourish != MeleeFlourish.None)
            body.NotifyFlourish(current.ActiveFlourish);
    }

    private void Unsubscribe()
    {
        if (current == null)
            return;
        current.OnWeaponFired -= HandleFired;
        current.OnMeleeSwing -= HandleSwing;
        current.OnMeleeFlourish -= HandleFlourish;
        current.OnInspectStarted -= HandleInspectStarted;
        current.OnInspectEnded -= HandleInspectEnded;
        if (body != null)
            body.EndGunInspect();
    }

    private void HandleInspectStarted(float duration)
    {
        if (body != null && current != null && current.Config != null)
            body.NotifyGunInspect(current.Config.weaponType, GunInspect.IsBoltAction(current.Config), duration);
    }

    private void HandleInspectEnded(bool completed)
    {
        if (body != null && !completed)
            body.EndGunInspect();
    }

    private void HandleFired()
    {
        if (body == null || (current != null && current.IsMelee))
            return;

        // The body's gun sits on the hidden-from-first-person layer, so its flash and casings never show in the player's own view.
        body.NotifyFired(false);
    }

    private void HandleSwing()
    {
        if (body != null)
            body.NotifySwing(current != null ? current.LastMeleeStyle : MeleeStyle.Forehand);
    }

    private void HandleFlourish(MeleeFlourish kind)
    {
        if (body != null)
            body.NotifyFlourish(kind);
    }
}
