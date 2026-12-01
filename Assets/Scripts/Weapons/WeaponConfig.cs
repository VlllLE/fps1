using UnityEngine;

/// <summary>
/// ScriptableObject defining all weapon statistics and behavior parameters.
/// Create via Assets > Create > Weapons > Weapon Config
/// </summary>
[CreateAssetMenu(fileName = "NewWeaponConfig", menuName = "Weapons/Weapon Config")]
public class WeaponConfig : ScriptableObject
{
    [Header("General")]
    public string weaponName = "Weapon";
    public WeaponType weaponType = WeaponType.AssaultRifle;
    public GameObject weaponPrefab;
    public Sprite weaponIcon;
    
    [Header("Damage")]
    [Tooltip("Base damage per hit")]
    public float damage = 30f;
    [Tooltip("Headshot damage multiplier")]
    public float headshotMultiplier = 1.5f;
    [Tooltip("Limb damage multiplier")]
    public float limbMultiplier = 0.8f;
    [Tooltip("Damage multiplier over distance. The time axis is the fraction of the weapon's range (0 = muzzle, 1 = maximum range), not metres.")]
    public AnimationCurve damageFalloff = new AnimationCurve(
        new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.2f, 1f, 0f, -0.5714f), new Keyframe(1f, 0.55f, -0.5714f, 0f));
    
    [Header("Fire Rate")]
    [Tooltip("Rounds per minute")]
    public float fireRate = 600f;
    [Tooltip("Available fire modes")]
    public FireMode[] availableFireModes = { FireMode.Auto };
    [Tooltip("Rounds per burst (for burst mode)")]
    public int burstCount = 3;
    [Tooltip("Delay between bursts")]
    public float burstDelay = 0.1f;
    
    [Header("Accuracy")]
    [Tooltip("Maximum effective range")]
    public float range = 100f;
    [Tooltip("Base spread in degrees (hip fire)")]
    public float baseSpread = 2f;
    [Tooltip("Spread while ADS")]
    public float adsSpread = 0.5f;
    [Tooltip("Spread increase per shot")]
    public float spreadPerShot = 0.3f;
    [Tooltip("Max spread from continuous fire")]
    public float maxSpread = 6f;
    [Tooltip("Spread recovery speed")]
    public float spreadRecoverySpeed = 5f;
    
    [Header("Ammo")]
    [Tooltip("Magazine capacity")]
    public int magazineSize = 30;
    [Tooltip("How the Extended Mag attachment grows the magazine: a flat number of rounds, or a multiple of the capacity (small snipers)")]
    public ExtendedMagMode extendedMagMode = ExtendedMagMode.FlatBonus;
    [Tooltip("Rounds added by the Extended Mag when the mode is Flat Bonus")]
    public int extendedMagBonus = 20;
    [Tooltip("Capacity multiplier of the Extended Mag when the mode is Proportional (rounded up)")]
    public float extendedMagMultiplier = 1.5f;
    [Tooltip("Max reserve ammo")]
    public int maxReserveAmmo = 120;
    [Tooltip("Starting reserve ammo")]
    public int startingReserveAmmo = 90;
    [Tooltip("Ammo consumed per shot")]
    public int ammoPerShot = 1;
    
    [Header("Reload")]
    [Tooltip("Scales the holster and draw time of this weapon when switching to or from it (1 = normal)")]
    public float switchTimeMultiplier = 1f;
    [Tooltip("Full reload time in seconds")]
    public float reloadTime = 2.2f;
    [Tooltip("Tactical reload time (rounds remaining)")]
    public float tacticalReloadTime = 1.8f;
    [Tooltip("Time before ammo is actually added during reload")]
    public float reloadAmmoTime = 1.5f;
    [Tooltip("Can interrupt reload to fire")]
    public bool canCancelReload = true;
    
    [Header("ADS (Aim Down Sights)")]
    [Tooltip("Time to fully ADS")]
    public float adsSpeed = 0.2f;
    [Tooltip("FOV while aiming")]
    public float adsFOV = 50f;
    [Tooltip("Movement speed multiplier while ADS")]
    public float adsMovementMultiplier = 0.7f;
    [Tooltip("Sway reduction while ADS (0-1)")]
    [Range(0f, 1f)]
    public float adsSwayReduction = 0.7f;
    [Tooltip("Optical scope magnification steps (one entry = fixed zoom). Leave empty for the default: snipers get a scope, other weapons use adsFOV.")]
    public float[] scopeMagnifications;
    
    [Header("Recoil - Vertical")]
    [Tooltip("Vertical recoil curve over magazine")]
    public AnimationCurve verticalRecoilCurve = AnimationCurve.Linear(0f, 1f, 1f, 1.5f);
    [Tooltip("Base vertical recoil per shot")]
    public float verticalRecoil = 1.5f;
    [Tooltip("Vertical recoil randomness")]
    [Range(0f, 1f)]
    public float verticalRandomness = 0.1f;
    
    [Header("Recoil - Horizontal")]
    [Tooltip("Horizontal recoil pattern (positive = right, negative = left)")]
    public AnimationCurve horizontalRecoilPattern = AnimationCurve.EaseInOut(0f, 0f, 1f, 0f);
    [Tooltip("Base horizontal recoil magnitude")]
    public float horizontalRecoil = 0.5f;
    [Tooltip("Horizontal recoil randomness")]
    [Range(0f, 1f)]
    public float horizontalRandomness = 0.3f;
    
    [Header("Recoil - Recovery")]
    [Tooltip("How fast recoil recovers")]
    public float recoilRecoverySpeed = 8f;
    [Tooltip("Delay before recovery starts")]
    public float recoilRecoveryDelay = 0.1f;
    [Tooltip("ADS recoil multiplier")]
    [Range(0f, 1f)]
    public float adsRecoilMultiplier = 0.65f;
    
    [Header("Visual Recoil")]
    [Tooltip("Gun kick back amount")]
    public float gunKickback = 0.05f;
    [Tooltip("Gun rotation kick")]
    public Vector3 gunRotationKick = new Vector3(-3f, 1f, 2f);
    [Tooltip("Gun visual recoil recovery speed")]
    public float gunRecoilRecoverySpeed = 15f;
    
    [Header("Weapon Sway")]
    [Tooltip("Sway amount when moving mouse")]
    public float swayAmount = 0.02f;
    [Tooltip("Max sway offset")]
    public float maxSwayAmount = 0.06f;
    [Tooltip("Sway smoothing speed")]
    public float swaySmooth = 6f;
    
    [Header("Weapon Bob")]
    [Tooltip("Bob speed while walking")]
    public float bobSpeed = 10f;
    [Tooltip("Bob amount while walking")]
    public float bobAmount = 0.03f;
    [Tooltip("Bob amount while sprinting")]
    public float sprintBobMultiplier = 1.5f;
    
    [Header("Shotgun")]
    [Tooltip("Number of pellets per shot (shotguns)")]
    public int pelletCount = 1;
    [Tooltip("Load one round at a time (tube magazine). Uses reloadAmmoTime as the lead-in before the first round, " +
             "shellReloadTime per round and shellReloadFinishTime after the last one. Firing interrupts the reload when canCancelReload is set.")]
    public bool perShellReload = false;
    [Tooltip("Seconds to insert one round when perShellReload is enabled")]
    public float shellReloadTime = 0.45f;
    [Tooltip("Seconds of recovery after the last round when perShellReload is enabled")]
    public float shellReloadFinishTime = 0.3f;
    
    [Header("Projectile (Optional)")]
    [Tooltip("Use projectile instead of hitscan")]
    public bool useProjectile = false;
    [Tooltip("Projectile prefab")]
    public GameObject projectilePrefab;
    [Tooltip("Projectile speed")]
    public float projectileSpeed = 100f;
    [Tooltip("Projectile gravity multiplier")]
    public float projectileGravity = 0f;
    
    [Header("Penetration")]
    [Tooltip("Can penetrate surfaces")]
    public bool canPenetrate = false;
    [Tooltip("Max penetration depth in units")]
    public float penetrationDepth = 0.5f;
    [Tooltip("Damage retained after penetration (0-1)")]
    [Range(0f, 1f)]
    public float penetrationDamageRetention = 0.5f;
    [Tooltip("Thickest piece of cover (metres) the bullet passes through. Set by the armour-piercing attachment; 0 = none")]
    public float coverPierceDepth = 0f;
    [Tooltip("Damage kept after passing through cover (0-1), when Cover Pierce Depth is above 0")]
    [Range(0f, 1f)]
    public float coverPierceRetention = 0.7f;
    
    [Header("Melee (WeaponType.Melee only)")]
    [Tooltip("Reach of a melee swing in metres, measured from the camera.")]
    public float meleeRange = 1.8f;
    [Tooltip("Lateral/vertical forgiveness in metres at full range. Extra rays are fanned out by this amount.")]
    public float meleeRadius = 0.3f;
    [Tooltip("Seconds between pressing attack and the damage check (matches the slash animation).")]
    public float meleeHitDelay = 0.1f;
    [Tooltip("Duration of the slash animation in seconds.")]
    public float meleeSwingDuration = 0.32f;

    [Header("Audio")]
    public AudioClip fireSound;
    public AudioClip reloadSound;
    public AudioClip emptySound;
    public AudioClip equipSound;
    [Range(0f, 1f)]
    public float fireSoundVolume = 1f;
    
    [Header("Effects")]
    public GameObject muzzleFlashPrefab;
    public GameObject shellEjectPrefab;
    public float shellEjectForce = 2f;
    
    /// <summary>Attachments fitted to this runtime copy (see <see cref="WeaponAttachments.Apply"/>). Never saved on the asset.</summary>
    [System.NonSerialized] public WeaponAttachment attachments;
    /// <summary>The asset this runtime copy was made from, or null on the asset itself.</summary>
    [System.NonSerialized] public WeaponConfig attachmentBase;

    public WeaponConfig BaseConfig => attachmentBase != null ? attachmentBase : this;

    public float FireInterval => 60f / fireRate;

    /// <summary>Damage multiplier at <paramref name="distance"/> metres: the falloff curve sampled at the fraction of the weapon's range.</summary>
    public float FalloffAt(float distance)
    {
        if (damageFalloff == null || damageFalloff.length == 0)
            return 1f;

        float fraction = range > 0.001f ? Mathf.Clamp01(distance / range) : 0f;
        return Mathf.Max(0f, damageFalloff.Evaluate(fraction));
    }

    public bool IsMelee => weaponType == WeaponType.Melee;
}

public enum WeaponType
{
    AssaultRifle,
    SMG,
    LMG,
    Shotgun,
    Sniper,
    Pistol,
    Launcher,
    Melee
}

public enum FireMode
{
    Auto,
    Semi,
    Burst
}
