using System.Collections.Generic;
using UnityEngine;

/// <summary>Something the thermal sight can paint through walls (bots register themselves).</summary>
public interface IThermalTarget
{
    Vector3 ThermalWorldPosition { get; }
    bool ThermalIsLive { get; }
    CombatTeam ThermalTeam { get; }
}

/// <summary>Living combatants the thermal overlay paints. Bots register and unregister themselves.</summary>
public static class ThermalTargets
{
    private static readonly List<IThermalTarget> All = new List<IThermalTarget>(32);

    public static void Register(IThermalTarget target)
    {
        if (target != null && !All.Contains(target))
            All.Add(target);
    }

    public static void Unregister(IThermalTarget target)
    {
        if (target != null)
            All.Remove(target);
    }

    public static IReadOnlyList<IThermalTarget> Current => All;
}

/// <summary>
/// Draws the thermal picture while a <see cref="WeaponController"/> is aiming through a fitted thermal sight and the
/// burst is active: a green wash over the screen and a green silhouette mark on every living enemy, including those
/// behind walls. One overlay per scene follows whichever weapon attached last.
/// </summary>
[DisallowMultipleComponent]
public sealed class ThermalOverlay : MonoBehaviour
{
    public const string ObjectName = "ThermalOverlay";

    public static ThermalOverlay Instance { get; private set; }

    /// <summary>The local player's team for friend/foe marks. Tests and the player health component set this.</summary>
    public static CombatTeam ViewerTeam { get; set; }

    public WeaponController Source { get; private set; }
    public ThermalSight Sight { get; } = new ThermalSight();

    /// <summary>True while the green wash and enemy marks are drawn this frame.</summary>
    public bool Visible => Sight.IsActive && Source != null && Source.IsEquipped;

    /// <summary>Points the (single, lazily created) overlay at <paramref name="weapon"/>.</summary>
    public static ThermalOverlay Attach(WeaponController weapon)
    {
        if (Instance == null)
        {
            var go = new GameObject(ObjectName);
            Instance = go.AddComponent<ThermalOverlay>();
        }

        Instance.Source = weapon;
        return Instance;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LateUpdate()
    {
        if (Source == null)
            Source = FindThermalWeapon();

        bool want = Source != null
            && Source.IsEquipped
            && Source.IsAiming
            && Source.ADSProgress > 0.35f
            && WeaponAttachments.Has(Source.Config, WeaponAttachment.Thermal);
        Sight.Tick(Time.deltaTime, want);
        if (Source != null && !WeaponAttachments.Has(Source.Config, WeaponAttachment.Thermal) && !Sight.IsActive)
            Sight.Reset();
    }

    private static WeaponController FindThermalWeapon()
    {
        WeaponController[] weapons = Object.FindObjectsByType<WeaponController>(FindObjectsInactive.Exclude);
        for (int i = 0; i < weapons.Length; i++)
        {
            WeaponController weapon = weapons[i];
            if (weapon != null && weapon.IsEquipped && WeaponAttachments.Has(weapon.Config, WeaponAttachment.Thermal))
                return weapon;
        }

        return null;
    }

    private void OnGUI()
    {
        if (!Visible || Event.current.type != EventType.Repaint)
            return;
        if (Time.timeScale <= 0f)
            return;

        Color previous = GUI.color;
        GUI.color = new Color(0.1f, 0.85f, 0.25f, 0.18f);
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);

        Camera cam = Source != null ? Source.PlayerCamera : Camera.main;
        if (cam == null)
        {
            GUI.color = previous;
            return;
        }

        IReadOnlyList<IThermalTarget> targets = ThermalTargets.Current;
        for (int i = 0; i < targets.Count; i++)
        {
            IThermalTarget target = targets[i];
            if (target == null || !target.ThermalIsLive)
                continue;
            if (!IsEnemy(ViewerTeam, target.ThermalTeam))
                continue;

            Vector3 screen = cam.WorldToScreenPoint(target.ThermalWorldPosition);
            if (screen.z <= 0.1f)
                continue;

            float size = Mathf.Clamp(220f / screen.z, 14f, 48f);
            float x = screen.x - size * 0.5f;
            float y = Screen.height - screen.y - size;
            GUI.color = new Color(0.15f, 1f, 0.35f, 0.85f);
            GUI.DrawTexture(new Rect(x, y, size, size * 1.6f), Texture2D.whiteTexture);
        }

        GUI.color = previous;
    }

    /// <summary>Practice (no teams) treats every target as an enemy; team modes mark only the other side.</summary>
    public static bool IsEnemy(CombatTeam viewer, CombatTeam other)
    {
        if (viewer == CombatTeam.None || other == CombatTeam.None)
            return true;
        return CombatTeams.AreEnemies(viewer, other);
    }
}
