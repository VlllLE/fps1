using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Main weapon controller handling shooting, reloading, ADS, and weapon feel.
/// Attach to each weapon prefab.
/// </summary>
public class WeaponController : MonoBehaviour
{
    [Header("Configuration")]
    [SerializeField] private WeaponConfig config;
    
    [Header("References")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private Transform adsPosition;
    [SerializeField] private Transform hipPosition;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private RecoilSystem recoilSystem;
    [SerializeField] private HitDetection hitDetection;
    [SerializeField] private Animator animator;
    [SerializeField] private AudioSource audioSource;
    
    [Header("Muzzle & Effects")]
    [SerializeField] private Transform muzzlePoint;
    [SerializeField] private Transform shellEjectPoint;
    
    [Header("Sway Settings Override")]
    [SerializeField] private bool overrideSwaySettings = false;
    [SerializeField] private float customSwayAmount = 0.02f;
    [SerializeField] private float customMaxSway = 0.06f;
    
    [Header("Authority")]
    [Tooltip("Set true for local player or server-authoritative shots")]
    [SerializeField] private bool isAuthoritative = true;
    
    private int currentAmmo;
    private int reserveAmmo;
    private float lastFireTime;
    private float currentSpread;
    private int burstShotsRemaining;
    private int currentFireModeIndex;
    private long shotIdCounter;
    
    private bool isReloading;
    private bool isAiming;
    private bool isFiring;
    private bool isEquipped;
    private bool canFire = true;
    
    private Vector3 currentSwayPosition;
    private Vector3 swayVelocity;
    private float bobTimer;
    private Vector3 initialLocalPosition;
    private Quaternion initialLocalRotation;

    private float reloadProgress;
    private Transform magazineTransform;
    private Vector3 magazineInitialLocalPos;
    private Quaternion magazineInitialLocalRot;
    private Vector3 magazineInitialLocalScale;
    private Transform boltTransform;
    private Vector3 boltInitialLocalPos;
    private Quaternion boltInitialLocalRot;

    private readonly WeaponFireKick fireKick = new WeaponFireKick();
    private float boltCycleStart = -100f;

    private float rechamberShotTime = -100f;
    private float rechamberReadyTime = -100f;
    private int rechamberStage;
    private bool rechamberEjected;
    private float boltSuspend;
    private Vector3 rechamberPosition;
    private Quaternion rechamberRotation = Quaternion.identity;

    private float shotgunKickShotTime = -100f;
    private Vector3 shotgunKickPosition;
    private Quaternion shotgunKickRotation = Quaternion.identity;

    private static AudioClip proceduralMagOutClip;
    private static AudioClip proceduralMagInClip;
    private static AudioClip proceduralBoltRackClip;
    
    private float adsProgress;
    private float defaultFOV;
    
    private Transform cachedIgnoreRoot;
    
    private Coroutine reloadCoroutine;
    private Coroutine burstCoroutine;
    private Coroutine meleeCoroutine;
    
    public event Action<int, int> OnAmmoChanged;
    public event Action<FireMode> OnFireModeChanged;
    public event Action OnWeaponFired;
    public event Action<HitResult> OnHitResolved;
    public event Action<List<HitResult>> OnShotgunHitsResolved;
    public event Action OnReloadStarted;
    public event Action OnReloadComplete;
    public event Action OnWeaponEquipped;
    public event Action OnWeaponHolstered;
    /// <summary>Raised when a melee slash starts (drives the slash animation).</summary>
    public event Action OnMeleeSwing;
    /// <summary>Raised when a melee weapon starts a draw, inspect or idle flourish.</summary>
    public event Action<MeleeFlourish> OnMeleeFlourish;

    private int meleeComboIndex;
    private float lastMeleeSwingTime = -100f;
    private float lastMeleeActionTime;
    private float flourishUntil;
    private MeleeFlourish activeFlourish;

    /// <summary>Style of the swing that raised the latest <see cref="OnMeleeSwing"/>.</summary>
    public MeleeStyle LastMeleeStyle { get; private set; }
    public MeleeFlourish ActiveFlourish => Time.time < flourishUntil ? activeFlourish : MeleeFlourish.None;

    /// <summary>
    /// Plays a draw, inspect or idle flourish (visual only). Ignored for non-melee weapons, unequipped weapons,
    /// during an attack or while another flourish is still playing. Returns true when it started.
    /// </summary>
    public bool TryPlayFlourish(MeleeFlourish kind)
    {
        if (!IsMelee || !isEquipped || kind == MeleeFlourish.None)
            return false;
        if (Time.time < flourishUntil || Time.time < lastMeleeSwingTime + config.meleeSwingDuration)
            return false;

        activeFlourish = kind;
        flourishUntil = Time.time + MeleeCombo.FlourishDuration(kind);
        lastMeleeActionTime = Time.time;
        OnMeleeFlourish?.Invoke(kind);
        return true;
    }

    #region Inspect

    private float inspectStart = -1f;
    private float inspectDuration;
    private GunInspect.Pose inspectPose;
    private bool inspectBoltAction;
    private MovementController inspectMovement;
    private bool partAnimatorChecked;
    private WeaponPartAnimator partAnimator;

    /// <summary>Raised when a firearm inspect starts, with its length in seconds (the third-person body mirrors it).</summary>
    public event Action<float> OnInspectStarted;
    /// <summary>Raised when an inspect stops: true when it played out, false when something cancelled it.</summary>
    public event Action<bool> OnInspectEnded;

    /// <summary>Replaces the sprint test (default: the movement controller, or shift while moving). Tests set it.</summary>
    public Func<bool> SprintingInput { get; set; }

    public bool IsInspecting => inspectStart >= 0f;
    public float InspectDuration => inspectDuration;
    public float InspectProgress => inspectStart < 0f ? 0f : Mathf.Clamp01((Time.time - inspectStart) / Mathf.Max(0.0001f, inspectDuration));
    public GunInspect.Pose InspectPose => inspectPose;
    /// <summary>0..1 draw of the bolt, slide or pump during an inspect (read by <see cref="WeaponPartAnimator"/>).</summary>
    public float InspectBolt => inspectStart < 0f ? 0f : inspectPose.bolt;

    /// <summary>
    /// F: a knife plays its flip, a firearm rolls into view with a magazine check and a bolt, slide or pump flick,
    /// then returns. Refused while reloading, firing, aiming, sprinting, mid bolt cycle or already inspecting.
    /// </summary>
    public bool TryInspect()
    {
        if (config == null || !isEquipped)
            return false;
        if (IsMelee)
            return TryPlayFlourish(MeleeFlourish.Inspect);
        if (inspectStart >= 0f || isReloading || isFiring || isAiming || adsProgress > 0.02f || !canFire)
            return false;
        if (boltCycleStart >= 0f || IsRechambering || Time.time < lastFireTime + Mathf.Max(0.2f, config.FireInterval))
            return false;
        if (IsSprintingForInspect())
            return false;

        inspectBoltAction = GunInspect.IsBoltAction(config);
        inspectDuration = GunInspect.Duration(config.weaponType, inspectBoltAction);
        inspectStart = Time.time;
        inspectPose = GunInspect.Evaluate(config.weaponType, inspectBoltAction, 0f);
        OnInspectStarted?.Invoke(inspectDuration);
        return true;
    }

    /// <summary>Stops an inspect in progress and puts the gun parts back. No-op when none is playing.</summary>
    public void CancelInspect()
    {
        EndInspect(false);
    }

    private void EndInspect(bool completed)
    {
        if (inspectStart < 0f)
            return;

        inspectStart = -1f;
        inspectPose = default;
        ResetReloadVisuals();
        OnInspectEnded?.Invoke(completed);
    }

    private bool IsSprintingForInspect()
    {
        if (SprintingInput != null)
            return SprintingInput();
        if (inspectMovement == null)
            inspectMovement = GetComponentInParent<MovementController>();
        if (inspectMovement != null && inspectMovement.CurrentState == MovementController.MovementState.Sprinting)
            return true;
        return Input.GetKey(KeyCode.LeftShift) && GetPlayerSpeed() > 0.1f;
    }

    private void ApplyInspect()
    {
        if (inspectStart < 0f)
            return;

        if (isReloading || isAiming || IsSprintingForInspect())
        {
            EndInspect(false);
            return;
        }

        float t = (Time.time - inspectStart) / Mathf.Max(0.0001f, inspectDuration);
        if (t >= 1f)
        {
            EndInspect(true);
            return;
        }

        inspectPose = GunInspect.Evaluate(config.weaponType, inspectBoltAction, t);
        transform.localPosition += inspectPose.position;
        transform.localRotation *= Quaternion.Euler(inspectPose.euler);

        if (magazineTransform != null)
        {
            magazineTransform.localPosition = magazineInitialLocalPos + new Vector3(0f, -0.09f * inspectPose.magazine, -0.01f * inspectPose.magazine);
            magazineTransform.localRotation = magazineInitialLocalRot * Quaternion.Euler(10f * inspectPose.magazine, 0f, 0f);
        }

        if (!partAnimatorChecked)
        {
            partAnimator = GetComponent<WeaponPartAnimator>();
            partAnimatorChecked = true;
        }

        if (boltTransform != null && partAnimator == null)
        {
            WeaponFxProfile fx = WeaponFxProfile.For(config);
            boltTransform.localPosition = boltInitialLocalPos + new Vector3(0f, 0f, -Mathf.Max(0.03f, fx.cycleTravel * 1.4f) * inspectPose.bolt);
            boltTransform.localRotation = inspectBoltAction
                ? boltInitialLocalRot * Quaternion.Euler(0f, 0f, -50f * inspectPose.bolt)
                : boltInitialLocalRot;
        }
    }

    #endregion

    /// <summary>Value broadcast through <see cref="OnAmmoChanged"/> by weapons that do not use ammo.</summary>
    public const int NoAmmoDisplay = -1;
    
    public WeaponConfig Config => config;
    public bool IsMelee => config != null && config.IsMelee;
    public bool UsesAmmo => !IsMelee;
    public int CurrentAmmo => IsMelee ? NoAmmoDisplay : currentAmmo;
    public int ReserveAmmo => IsMelee ? NoAmmoDisplay : reserveAmmo;
    public bool IsReloading => isReloading;
    public float ReloadProgress => reloadProgress;
    public bool IsAiming => isAiming;
    public Camera PlayerCamera => playerCamera;
    public bool IsEquipped => isEquipped;
    public FireMode CurrentFireMode => config.availableFireModes[currentFireModeIndex];
    public float ADSProgress => adsProgress;

    /// <summary>
    /// Combatant id stamped on hits. Hunt / team rules key off the pawn root (CharacterController /
    /// Rigidbody ignore root), not the weapon prefab's own GameObject hash.
    /// </summary>
    public int CombatantSourceId =>
        cachedIgnoreRoot != null ? cachedIgnoreRoot.gameObject.GetHashCode() : gameObject.GetHashCode();

    /// <summary>True from the shot of a bolt-action rifle until its bolt is locked again; the next shot is refused meanwhile.</summary>
    public bool IsRechambering => Time.time < rechamberReadyTime;

    /// <summary>0 to 1 through the rechamber (1 when ready or for guns without a bolt cycle).</summary>
    public float RechamberProgress
    {
        get
        {
            float total = rechamberReadyTime - rechamberShotTime;
            return total <= 0f ? 1f : Mathf.Clamp01((Time.time - rechamberShotTime) / total);
        }
    }

    /// <summary>0 to 1: how far a scoped shooter has dropped the scope to work the bolt.</summary>
    public float BoltScopeDrop => boltSuspend;

    /// <summary>The kick and hand-roll the bolt rifle is currently displaced by (identity when idle). Visual only.</summary>
    public Vector3 RechamberPositionOffset => rechamberPosition;
    public Quaternion RechamberRotationOffset => rechamberRotation;

    /// <summary>True while the shotgun's whole-gun kick or pump lean is still on the pose. Never gates fire.</summary>
    public bool IsShotgunKicking => ShotgunKick.AppliesTo(config) && ShotgunKick.IsActive(Time.time - shotgunKickShotTime);

    /// <summary>The whole-gun kick pose of a shotgun shot (identity when idle). Visual only — fire rate and ADS are unchanged.</summary>
    public Vector3 ShotgunKickPositionOffset => shotgunKickPosition;
    public Quaternion ShotgunKickRotationOffset => shotgunKickRotation;

    /// <summary>The ADS progress that is on screen: the raw progress, lowered while a scoped shooter works the bolt.</summary>
    private float VisibleAdsProgress => adsProgress * (1f - boltSuspend);
    public bool IsAuthoritative { get => isAuthoritative; set => isAuthoritative = value; }

    public void SetPlayerCamera(Camera camera)
    {
        playerCamera = camera;
        if (playerCamera != null)
            defaultFOV = playerCamera.fieldOfView;
    }
    
    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;
            
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }
        
        if (hitDetection == null)
            hitDetection = FindAnyObjectByType<HitDetection>();
            
        cachedIgnoreRoot = GetComponentInParent<CharacterController>()?.transform 
            ?? GetComponentInParent<Rigidbody>()?.transform 
            ?? transform.root;
            
        initialLocalPosition = transform.localPosition;
        initialLocalRotation = transform.localRotation;

        CacheReloadParts();
        
        if (playerCamera != null)
            defaultFOV = playerCamera.fieldOfView;
    }
    
    private void Start()
    {
        InitializeAmmo();
    }

    private void OnDisable()
    {
        ReleaseScope();
        EndInspect(false);
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }
        isReloading = false;
        reloadProgress = 0f;
        meleeCoroutine = null;
        ClearFireState();
        fireKick.Reset();
        boltCycleStart = -100f;
        CancelRechamberEffects();
        shotgunKickShotTime = -100f;
        shotgunKickPosition = Vector3.zero;
        shotgunKickRotation = Quaternion.identity;
        ResetReloadVisuals();
    }
    
    private void Update()
    {
        if (!isEquipped) return;
        
        UpdateRechamber();
        UpdateADS();
        ApplyReloadAnimation();
        UpdateSway();
        UpdateBob();
        ApplyFireKick();
        ApplyRechamberPose();
        ApplyShotgunKickPose();
        ApplyInspect();
        ApplyFireBoltCycle();
        UpdateSpreadRecovery();
        if (IsMelee && Time.time > lastMeleeActionTime + MeleeCombo.IdleFidgetDelay)
            TryPlayFlourish(MeleeFlourish.Idle);
    }

    /// <summary>Current first-person kick spring (0 at rest, about 0.7 at the peak of one shot). Visual only.</summary>
    public float FireKickDisplacement => fireKick.Displacement;
    public Vector3 FireKickPositionOffset => fireKick.PositionOffset;
    public Quaternion FireKickRotationOffset => fireKick.RotationOffset;

    /// <summary>The transform the shot's muzzle effects are anchored to.</summary>
    public Transform MuzzleTransform => muzzlePoint != null ? muzzlePoint : (firePoint != null ? firePoint : transform);

    private void ApplyFireKick()
    {
        if (!fireKick.IsMoving)
            return;

        fireKick.Tick(Time.deltaTime);
        transform.localPosition += fireKick.PositionOffset;
        transform.localRotation *= fireKick.RotationOffset;
    }

    private void StartFireVisuals()
    {
        if (config == null || IsMelee)
            return;

        CancelInspect();
        fireKick.Kick(config, isAiming, UnityEngine.Random.Range(-1f, 1f));
        if (boltTransform != null && !isReloading)
            boltCycleStart = Time.time;

        WeaponFxProfile profile = WeaponFxProfile.For(config);
        if (profile.boltAction)
            StartRechamber(profile);
        if (ShotgunKick.AppliesTo(config))
            shotgunKickShotTime = Time.time;
    }

    private void ApplyFireBoltCycle()
    {
        if (boltTransform == null || isReloading || boltCycleStart < 0f)
            return;

        WeaponFxProfile profile = WeaponFxProfile.For(config);
        if (profile.boltAction)
        {
            ApplyBoltHandle(profile);
            return;
        }

        float t = Time.time - boltCycleStart - profile.cycleDelay;
        if (t < 0f)
            return;

        if (t >= profile.cycleDuration)
        {
            boltCycleStart = -100f;
            boltTransform.localPosition = boltInitialLocalPos;
            boltTransform.localRotation = boltInitialLocalRot;
            return;
        }

        float p = t / Mathf.Max(0.0001f, profile.cycleDuration);
        float pulse = p < 0.35f
            ? SmoothStep01(p / 0.35f)
            : (p < 0.55f ? 1f : 1f - SmoothStep01((p - 0.55f) / 0.45f));
        boltTransform.localPosition = boltInitialLocalPos + new Vector3(0f, 0f, -profile.cycleTravel * pulse);
        boltTransform.localRotation = profile.boltAction
            ? boltInitialLocalRot * Quaternion.Euler(0f, 0f, -50f * pulse)
            : boltInitialLocalRot;
    }
    
    private void ApplyBoltHandle(WeaponFxProfile profile)
    {
        float since = Time.time - boltCycleStart;
        if (since >= BoltCycle.Total(profile))
        {
            boltCycleStart = -100f;
            boltTransform.localPosition = boltInitialLocalPos;
            boltTransform.localRotation = boltInitialLocalRot;
            return;
        }

        BoltCycle.Pose(BoltCycle.CycleFraction(profile, since), out float slide, out float roll);
        boltTransform.localPosition = boltInitialLocalPos + new Vector3(0f, 0f, -profile.cycleTravel * slide);
        boltTransform.localRotation = boltInitialLocalRot * Quaternion.Euler(0f, 0f, -50f * roll);
    }

    private void StartRechamber(WeaponFxProfile profile)
    {
        rechamberShotTime = Time.time;
        rechamberReadyTime = Time.time + BoltCycle.Total(profile);
        rechamberStage = 0;
    }

    private void CancelRechamberEffects()
    {
        rechamberStage = 3;
        boltSuspend = 0f;
        rechamberPosition = Vector3.zero;
        rechamberRotation = Quaternion.identity;
    }

    private void UpdateRechamber()
    {
        float target = 0f;
        if (config != null && !IsMelee && Time.time < rechamberReadyTime && !isReloading)
        {
            WeaponFxProfile profile = WeaponFxProfile.For(config);
            float since = Time.time - rechamberShotTime;
            target = BoltCycle.ScopeDropped(profile, since) ? 1f : 0f;
            while (rechamberStage < 3 && since >= BoltCycle.StageTime(profile, (BoltStage)rechamberStage))
            {
                GunSounds.PlayBoltLocal(audioSource, (BoltStage)rechamberStage);
                rechamberStage++;
            }
        }

        boltSuspend = Mathf.MoveTowards(boltSuspend, target, Time.deltaTime / BoltCycle.ScopeBlendTime);
    }

    private void ApplyRechamberPose()
    {
        rechamberPosition = Vector3.zero;
        rechamberRotation = Quaternion.identity;
        if (config == null || IsMelee || isReloading || rechamberShotTime < 0f)
            return;

        float since = Time.time - rechamberShotTime;
        if (since >= Mathf.Max(BoltCycle.KickDuration, rechamberReadyTime - rechamberShotTime))
            return;

        WeaponFxProfile profile = WeaponFxProfile.For(config);
        if (!profile.boltAction)
            return;

        float strength = 1f - 0.45f * VisibleAdsProgress;
        BoltCycle.WeaponPose(profile, since, strength, out rechamberPosition, out rechamberRotation);
        transform.localPosition += rechamberPosition;
        transform.localRotation *= rechamberRotation;
    }

    private void ApplyShotgunKickPose()
    {
        shotgunKickPosition = Vector3.zero;
        shotgunKickRotation = Quaternion.identity;
        if (config == null || IsMelee || isReloading || shotgunKickShotTime < 0f)
            return;
        if (!ShotgunKick.AppliesTo(config))
            return;

        float since = Time.time - shotgunKickShotTime;
        if (!ShotgunKick.IsActive(since))
            return;

        // ADS softens the kick a little so the sights stay readable; it never drops the scope like the bolt cycle.
        float strength = 1f - 0.35f * VisibleAdsProgress;
        ShotgunKick.WeaponPose(since, strength, out shotgunKickPosition, out shotgunKickRotation);
        transform.localPosition += shotgunKickPosition;
        transform.localRotation *= shotgunKickRotation;
    }

    public void Initialize(WeaponConfig weaponConfig)
    {
        config = weaponConfig;
        InitializeAmmo();
        
        if (recoilSystem != null)
            recoilSystem.SetWeaponConfig(config);
    }
    
    private void NotifyAmmoChanged()
    {
        if (IsMelee)
            OnAmmoChanged?.Invoke(NoAmmoDisplay, NoAmmoDisplay);
        else
            OnAmmoChanged?.Invoke(currentAmmo, reserveAmmo);
    }

    private void InitializeAmmo()
    {
        if (config == null) return;
        
        currentAmmo = config.magazineSize;
        reserveAmmo = config.startingReserveAmmo;
        NotifyAmmoChanged();
    }
    
    #region Shooting
    
    public void StartFiring()
    {
        if (!canFire || !isEquipped) return;
        CancelInspect();

        if (isReloading)
        {
            if (!CanInterruptReloadToFire()) return;
            CancelReload();
        }
        
        isFiring = true;
        
        switch (CurrentFireMode)
        {
            case FireMode.Auto:
                TryFire();
                break;
            case FireMode.Semi:
                TryFire();
                break;
            case FireMode.Burst:
                StartBurst();
                break;
        }
    }
    
    public void StopFiring()
    {
        isFiring = false;
    }

    /// <summary>Tube-fed weapons may fire mid-reload as long as a round is already chambered.</summary>
    private bool CanInterruptReloadToFire()
    {
        return config.perShellReload && config.canCancelReload && currentAmmo > 0;
    }
    
    public void UpdateFiring()
    {
        if (!isFiring || !canFire || isReloading || !isEquipped) return;
        
        if (CurrentFireMode == FireMode.Auto)
        {
            TryFire();
        }
    }
    
    private void TryFire()
    {
        if (Time.time < lastFireTime + config.FireInterval) return;
        if (Time.time < rechamberReadyTime) return;

        if (IsMelee)
        {
            MeleeAttack();
            return;
        }
        
        if (currentAmmo <= 0)
        {
            PlayEmptySound();
            if (config.canCancelReload || !isReloading)
            {
                TryReload();
            }
            return;
        }
        
        Fire();
    }
    
    private void Fire()
    {
        lastFireTime = Time.time;
        currentAmmo -= config.ammoPerShot;
        
        currentSpread = Mathf.Min(currentSpread + config.spreadPerShot, config.maxSpread);
        
        float finalSpread = isAiming ? config.adsSpread : config.baseSpread;
        finalSpread += currentSpread;
        
        Vector3 fireDirection = GetFireDirection(finalSpread);
        
        if (config.useProjectile)
        {
            FireProjectile(fireDirection);
        }
        else
        {
            FireHitscan(fireDirection);
        }
        
        recoilSystem?.ApplyRecoilShot(isAiming);
        
        PlayFireEffects();
        StartFireVisuals();
        
        if (animator != null)
            animator.SetTrigger("Fire");
        
        NotifyAmmoChanged();
        OnWeaponFired?.Invoke();
    }
    
    private Vector3 GetFireDirection(float spread)
    {
        Vector3 direction = playerCamera != null ? playerCamera.transform.forward : transform.forward;
        
        if (spread > 0f)
        {
            float spreadRad = spread * Mathf.Deg2Rad;
            float randomAngle = UnityEngine.Random.Range(0f, 2f * Mathf.PI);
            float randomRadius = UnityEngine.Random.Range(0f, Mathf.Tan(spreadRad));
            
            Vector3 spreadOffset = new Vector3(
                Mathf.Cos(randomAngle) * randomRadius,
                Mathf.Sin(randomAngle) * randomRadius,
                1f
            );
            
            Quaternion rotation = Quaternion.LookRotation(direction);
            direction = rotation * spreadOffset.normalized;
        }
        
        return direction;
    }
    
    private void FireHitscan(Vector3 direction)
    {
        if (hitDetection == null) return;
        
        Vector3 origin = playerCamera != null ? playerCamera.transform.position : firePoint.position;
        int pellets = Mathf.Max(1, config.pelletCount);
        
        if (pellets > 1)
        {
            FireShotgunPellets(origin, direction, pellets);
        }
        else
        {
            FireSingleHitscan(origin, direction);
        }
    }
    
    private void FireSingleHitscan(Vector3 origin, Vector3 direction)
    {
        HitRequest request = CreateHitRequest(origin, direction);
        HitResult result = hitDetection.Resolve(request);
        ShotEffects.PlayHitscan(MuzzleTransform.position, result, config);
        OnHitResolved?.Invoke(result);
    }
    
    private void FireShotgunPellets(Vector3 origin, Vector3 baseDirection, int pelletCount)
    {
        List<HitResult> results = new List<HitResult>(pelletCount);
        float spreadAngle = isAiming ? config.adsSpread : config.baseSpread;
        spreadAngle += currentSpread;
        
        for (int i = 0; i < pelletCount; i++)
        {
            Vector3 pelletDirection = ApplySpreadToDirection(baseDirection, spreadAngle);
            HitRequest request = CreateHitRequest(origin, pelletDirection);
            HitResult result = hitDetection.Resolve(request);
            results.Add(result);
            ShotEffects.PlayHitscan(MuzzleTransform.position, result, config);
        }
        
        OnShotgunHitsResolved?.Invoke(results);
    }
    
    private HitRequest CreateHitRequest(Vector3 origin, Vector3 direction)
    {
        shotIdCounter++;
        
        return new HitRequest
        {
            ShotId = shotIdCounter,
            SourceId = CombatantSourceId,
            Origin = origin,
            Direction = direction,
            MaxDistance = config.range,
            BaseDamage = config.damage,
            IgnoreRoot = cachedIgnoreRoot,
            IsAuthoritative = isAuthoritative,
            InvokeSurfaceResponses = true,
            HeadMultiplier = config.headshotMultiplier,
            BodyMultiplier = 1f,
            LimbMultiplier = config.limbMultiplier,
            DamageFalloff = config.damageFalloff,
            AllowPenetration = config.canPenetrate,
            MaxPenetrations = config.canPenetrate ? 3 : 0,
            PenetrationDamageRetention = config.penetrationDamageRetention,
            MinimumPenetrationDamage = 1f,
            CoverPierceDepth = config.coverPierceDepth,
            CoverPierceRetention = config.coverPierceRetention
        };
    }
    
    private Vector3 ApplySpreadToDirection(Vector3 direction, float spreadAngle)
    {
        if (spreadAngle <= 0f) return direction;
        
        float spreadRad = spreadAngle * Mathf.Deg2Rad;
        float randomAngle = UnityEngine.Random.Range(0f, 2f * Mathf.PI);
        float randomRadius = UnityEngine.Random.Range(0f, Mathf.Tan(spreadRad));
        
        Vector3 spreadOffset = new Vector3(
            Mathf.Cos(randomAngle) * randomRadius,
            Mathf.Sin(randomAngle) * randomRadius,
            1f
        );
        
        Quaternion rotation = Quaternion.LookRotation(direction);
        return rotation * spreadOffset.normalized;
    }
    
    private void FireProjectile(Vector3 direction)
    {
        if (config.projectilePrefab == null) return;
        
        shotIdCounter++;
        Vector3 spawnPoint = firePoint != null ? firePoint.position : muzzlePoint.position;
        GameObject projectile = Instantiate(config.projectilePrefab, spawnPoint, Quaternion.LookRotation(direction));
        
        Projectile proj = projectile.GetComponent<Projectile>();
        if (proj != null)
        {
            proj.Initialize(config, direction, CombatantSourceId, cachedIgnoreRoot, isAuthoritative, shotIdCounter);
            proj.OnProjectileHit += OnHitResolved;
        }
        else
        {
            Rigidbody rb = projectile.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = direction * config.projectileSpeed;
            }
        }
    }
    
    /// <summary>
    /// Drops any held-trigger and in-flight burst state so nothing can fire without fresh input
    /// (holster, disable, respawn).
    /// </summary>
    private void ClearFireState()
    {
        isFiring = false;
        burstShotsRemaining = 0;
        if (burstCoroutine != null)
        {
            StopCoroutine(burstCoroutine);
            burstCoroutine = null;
        }
    }

    private void StartBurst()
    {
        if (burstCoroutine != null) return;
        burstCoroutine = StartCoroutine(BurstFireRoutine());
    }
    
    private IEnumerator BurstFireRoutine()
    {
        burstShotsRemaining = config.burstCount;
        
        while (burstShotsRemaining > 0 && currentAmmo > 0 && isEquipped)
        {
            if (Time.time >= lastFireTime + config.FireInterval)
            {
                Fire();
                burstShotsRemaining--;
            }
            yield return null;
        }
        
        yield return new WaitForSeconds(config.burstDelay);
        burstCoroutine = null;
    }
    
    private void PlayFireEffects()
    {
        if (config.muzzleFlashPrefab != null && muzzlePoint != null)
        {
            GameObject flash = Instantiate(config.muzzleFlashPrefab, muzzlePoint.position, muzzlePoint.rotation, muzzlePoint);
            Destroy(flash, 0.1f);
        }
        else
        {
            ShotEffects.PlayMuzzleFlash(MuzzleTransform, config, true);
        }

        if (config.shellEjectPrefab == null)
        {
            ShotEffects.PlayCasing(shellEjectPoint, config);
        }
        else if (shellEjectPoint != null)
        {
            GameObject shell = Instantiate(config.shellEjectPrefab, shellEjectPoint.position, shellEjectPoint.rotation);
            Rigidbody shellRb = shell.GetComponent<Rigidbody>();
            if (shellRb != null)
            {
                Vector3 ejectDir = shellEjectPoint.right + Vector3.up * 0.5f;
                shellRb.AddForce(ejectDir * config.shellEjectForce, ForceMode.Impulse);
                shellRb.AddTorque(UnityEngine.Random.insideUnitSphere * 10f, ForceMode.Impulse);
            }
            Destroy(shell, 3f);
        }
        
        GunSounds.PlayLocal(audioSource, config);
    }
    
    private void PlayEmptySound()
    {
        if (config.emptySound != null && audioSource != null)
        {
            audioSource.PlayOneShot(config.emptySound);
        }
    }
    
    #endregion
    
    #region Melee

    private void MeleeAttack()
    {
        lastFireTime = Time.time;

        if (animator != null)
            animator.SetTrigger("Fire");

        if (config.fireSound != null && audioSource != null)
            audioSource.PlayOneShot(config.fireSound, config.fireSoundVolume);

        bool hadPrevious = lastMeleeSwingTime > -50f;
        meleeComboIndex = MeleeCombo.NextIndex(meleeComboIndex, Time.time - lastMeleeSwingTime, hadPrevious);
        lastMeleeSwingTime = Time.time;
        lastMeleeActionTime = Time.time;
        flourishUntil = 0f;
        LastMeleeStyle = MeleeCombo.StyleAt(meleeComboIndex);

        OnMeleeSwing?.Invoke();
        OnWeaponFired?.Invoke();

        if (meleeCoroutine != null)
            StopCoroutine(meleeCoroutine);
        meleeCoroutine = StartCoroutine(MeleeHitRoutine());
    }

    private IEnumerator MeleeHitRoutine()
    {
        float delay = Mathf.Max(0f, config.meleeHitDelay);
        if (delay > 0f)
            yield return new WaitForSeconds(delay);

        meleeCoroutine = null;
        if (!isEquipped)
            yield break;

        if (hitDetection == null)
            hitDetection = FindAnyObjectByType<HitDetection>();
        if (hitDetection == null)
            yield break;

        Transform view = playerCamera != null ? playerCamera.transform : transform;
        shotIdCounter++;
        HitResult result = MeleeAttackResolver.Resolve(
            hitDetection,
            config,
            view.position,
            view.forward,
            view.up,
            cachedIgnoreRoot,
            CombatantSourceId,
            shotIdCounter,
            isAuthoritative);

        if (result != null)
            OnHitResolved?.Invoke(result);
    }

    #endregion

    #region Reloading
    
    public void TryReload()
    {
        if (IsMelee) return;
        if (isReloading || currentAmmo >= config.magazineSize || reserveAmmo <= 0) return;
        CancelInspect();
        
        if (reloadCoroutine != null)
            StopCoroutine(reloadCoroutine);
            
        reloadCoroutine = StartCoroutine(config.perShellReload ? ReloadShellsRoutine() : ReloadRoutine());
    }
    
    public void CancelReload()
    {
        if (!isReloading || !config.canCancelReload) return;
        
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }
        
        isReloading = false;
        reloadProgress = 0f;
        ResetReloadVisuals();
        
        if (animator != null)
            animator.SetBool("IsReloading", false);
    }
    
    private IEnumerator ReloadRoutine()
    {
        isReloading = true;
        reloadProgress = 0f;
        if (isAiming)
            StopAiming();
        OnReloadStarted?.Invoke();
        
        if (animator != null)
            animator.SetBool("IsReloading", true);
            
        bool hasCustomReloadClip = config.reloadSound != null && audioSource != null;
        if (hasCustomReloadClip)
            audioSource.PlayOneShot(config.reloadSound);
        else
            EnsureProceduralReloadClips();
        
        float reloadTime = currentAmmo > 0 ? config.tacticalReloadTime : config.reloadTime;
        reloadTime = Mathf.Max(reloadTime, 0.25f);
        float ammoInsertTime = Mathf.Clamp(config.reloadAmmoTime, 0.05f, reloadTime);

        float elapsed = 0f;
        bool ammoAdded = false;
        bool playedMagOut = false;
        bool playedMagIn = false;
        bool playedBoltRack = false;

        while (elapsed < reloadTime)
        {
            elapsed += Time.deltaTime;
            reloadProgress = Mathf.Clamp01(elapsed / reloadTime);

            if (!hasCustomReloadClip && audioSource != null)
            {
                if (!playedMagOut && reloadProgress >= 0.20f)
                {
                    playedMagOut = true;
                    audioSource.PlayOneShot(proceduralMagOutClip, 0.55f);
                }
                if (!playedMagIn && elapsed >= ammoInsertTime)
                {
                    playedMagIn = true;
                    audioSource.PlayOneShot(proceduralMagInClip, 0.65f);
                }
                if (!playedBoltRack && reloadProgress >= 0.78f)
                {
                    playedBoltRack = true;
                    audioSource.PlayOneShot(proceduralBoltRackClip, 0.55f);
                }
            }

            if (!ammoAdded && elapsed >= ammoInsertTime)
            {
                ammoAdded = true;
                int ammoNeeded = config.magazineSize - currentAmmo;
                int ammoToAdd = Mathf.Min(ammoNeeded, reserveAmmo);

                currentAmmo += ammoToAdd;
                reserveAmmo -= ammoToAdd;

                NotifyAmmoChanged();
            }

            yield return null;
        }

        if (!ammoAdded)
        {
            int ammoNeeded = config.magazineSize - currentAmmo;
            int ammoToAdd = Mathf.Min(ammoNeeded, reserveAmmo);
            currentAmmo += ammoToAdd;
            reserveAmmo -= ammoToAdd;
            NotifyAmmoChanged();
        }
        
        isReloading = false;
        reloadProgress = 0f;
        reloadCoroutine = null;
        ResetReloadVisuals();
        
        if (animator != null)
            animator.SetBool("IsReloading", false);
            
        OnReloadComplete?.Invoke();
    }

    private IEnumerator ReloadShellsRoutine()
    {
        isReloading = true;
        reloadProgress = 0f;
        if (isAiming)
            StopAiming();
        OnReloadStarted?.Invoke();

        if (animator != null)
            animator.SetBool("IsReloading", true);

        bool hasCustomReloadClip = config.reloadSound != null && audioSource != null;
        if (hasCustomReloadClip)
            audioSource.PlayOneShot(config.reloadSound);
        else
            EnsureProceduralReloadClips();

        float leadIn = Mathf.Max(0f, config.reloadAmmoTime);
        float perShell = Mathf.Max(0.05f, config.shellReloadTime);
        float finish = Mathf.Max(0f, config.shellReloadFinishTime);
        int shellsNeeded = Mathf.Min(config.magazineSize - currentAmmo, reserveAmmo);
        float totalTime = Mathf.Max(0.01f, leadIn + shellsNeeded * perShell + finish);
        float done = 0f;

        for (float t = 0f; t < leadIn; t += Time.deltaTime)
        {
            reloadProgress = Mathf.Clamp01((done + t) / totalTime);
            yield return null;
        }
        done += leadIn;

        while (currentAmmo < config.magazineSize && reserveAmmo > 0)
        {
            for (float t = 0f; t < perShell; t += Time.deltaTime)
            {
                reloadProgress = Mathf.Clamp01((done + t) / totalTime);
                yield return null;
            }
            done += perShell;

            currentAmmo++;
            reserveAmmo--;
            NotifyAmmoChanged();

            if (!hasCustomReloadClip && audioSource != null)
                audioSource.PlayOneShot(proceduralMagInClip, 0.5f);
        }

        for (float t = 0f; t < finish; t += Time.deltaTime)
        {
            reloadProgress = Mathf.Clamp01((done + t) / totalTime);
            yield return null;
        }

        if (!hasCustomReloadClip && audioSource != null)
            audioSource.PlayOneShot(proceduralBoltRackClip, 0.55f);

        isReloading = false;
        reloadProgress = 0f;
        reloadCoroutine = null;
        ResetReloadVisuals();

        if (animator != null)
            animator.SetBool("IsReloading", false);

        OnReloadComplete?.Invoke();
    }

    private void CacheReloadParts()
    {
        magazineTransform = FindDescendantByName(transform, "Magazine");
        if (magazineTransform != null)
        {
            magazineInitialLocalPos = magazineTransform.localPosition;
            magazineInitialLocalRot = magazineTransform.localRotation;
            magazineInitialLocalScale = magazineTransform.localScale;
        }

        boltTransform = FindDescendantByName(transform, "Bolt") ?? FindDescendantByName(transform, "Slide");
        if (boltTransform != null)
        {
            boltInitialLocalPos = boltTransform.localPosition;
            boltInitialLocalRot = boltTransform.localRotation;
        }
    }

    private static Transform FindDescendantByName(Transform root, string targetName)
    {
        foreach (Transform child in root)
        {
            if (child.name == targetName)
                return child;
            Transform nested = FindDescendantByName(child, targetName);
            if (nested != null)
                return nested;
        }
        return null;
    }

    private void ResetReloadVisuals()
    {
        if (magazineTransform != null)
        {
            magazineTransform.localPosition = magazineInitialLocalPos;
            magazineTransform.localRotation = magazineInitialLocalRot;
            magazineTransform.localScale = magazineInitialLocalScale;
        }

        if (boltTransform != null)
        {
            boltTransform.localPosition = boltInitialLocalPos;
            boltTransform.localRotation = boltInitialLocalRot;
        }
    }

    /// <summary>
    /// Procedural first-person reload motion (tilt, magazine drop/insert, bolt rack).
    /// Runs whenever no Animator overrides the weapon so every gun has clear reload feedback.
    /// </summary>
    private void ApplyReloadAnimation()
    {
        if (!isReloading)
            return;

        float t = reloadProgress;

        // Smooth raise into reload pose (0..0.18) and return to ready (0.82..1.0).
        float enter = SmoothStep01(t / 0.18f);
        float exit = 1f - SmoothStep01((t - 0.82f) / 0.18f);
        float poseWeight = enter * exit;

        // Subtle weapon reactions on mag out (~0.24), mag slap (~0.66), and rack (~0.82).
        float magOutDip = Pulse01(t, 0.24f, 0.08f);
        float magInKick = Pulse01(t, 0.66f, 0.09f);
        float rackPull = Pulse01(t, 0.82f, 0.09f);

        Vector3 posOffset = new Vector3(
            -0.065f * poseWeight,
            -0.055f * poseWeight - 0.028f * magOutDip + 0.035f * magInKick,
            -0.04f * poseWeight - 0.03f * rackPull);

        Vector3 rotOffset = new Vector3(
            -14f * poseWeight + 6f * magOutDip - 9f * magInKick + 4f * rackPull,
            15f * poseWeight,
            34f * poseWeight - 6f * rackPull);

        transform.localPosition += posOffset;
        transform.localRotation *= Quaternion.Euler(rotOffset);

        if (magazineTransform != null)
        {
            // 0.18..0.44 pull old mag out; 0.44..0.52 hidden below; 0.52..0.70 insert fresh mag.
            float magDepth = 0f;
            float magScale = 1f;
            if (t >= 0.18f && t < 0.44f)
            {
                float u = SmoothStep01((t - 0.18f) / 0.26f);
                magDepth = u;
                magScale = Mathf.Lerp(1f, 0.01f, SmoothStep01((u - 0.75f) / 0.25f));
            }
            else if (t >= 0.44f && t < 0.52f)
            {
                magDepth = 1f;
                magScale = 0.01f;
            }
            else if (t >= 0.52f && t <= 0.72f)
            {
                float u = SmoothStep01((t - 0.52f) / 0.20f);
                magDepth = 1f - u;
                magScale = Mathf.Lerp(0.01f, 1f, SmoothStep01(u / 0.25f));
            }

            magazineTransform.localPosition = magazineInitialLocalPos
                + new Vector3(0f, -0.32f * magDepth, -0.02f * magDepth);
            magazineTransform.localRotation = magazineInitialLocalRot
                * Quaternion.Euler(18f * magDepth, 0f, 0f);
            magazineTransform.localScale = magazineInitialLocalScale * magScale;
        }

        if (boltTransform != null)
        {
            float boltCycle = Pulse01(t, 0.82f, 0.10f);
            boltTransform.localPosition = boltInitialLocalPos + new Vector3(0f, 0f, -0.085f * boltCycle);
            boltTransform.localRotation = boltInitialLocalRot * Quaternion.Euler(0f, 0f, -50f * boltCycle);
        }
    }

    private static float SmoothStep01(float x)
    {
        float c = Mathf.Clamp01(x);
        return c * c * (3f - 2f * c);
    }

    private static float Pulse01(float t, float center, float halfWidth)
    {
        float d = Mathf.Abs(t - center) / Mathf.Max(halfWidth, 0.001f);
        if (d >= 1f) return 0f;
        float v = 1f - d;
        return v * v * (3f - 2f * v);
    }

    private static void EnsureProceduralReloadClips()
    {
        if (proceduralMagOutClip == null)
            proceduralMagOutClip = BuildClickClip("ReloadMagOut", 0.09f, 520f, 260f, 0.35f);
        if (proceduralMagInClip == null)
            proceduralMagInClip = BuildClickClip("ReloadMagIn", 0.11f, 220f, 780f, 0.55f);
        if (proceduralBoltRackClip == null)
            proceduralBoltRackClip = BuildClickClip("ReloadBoltRack", 0.14f, 640f, 1150f, 0.45f);
    }

    private static AudioClip BuildClickClip(string clipName, float duration, float freqA, float freqB, float noiseMix)
    {
        const int sampleRate = 22050;
        int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] data = new float[samples];
        uint seed = (uint)(clipName.GetHashCode() ^ 0x51a7c3);

        for (int i = 0; i < samples; i++)
        {
            float u = (float)i / samples;
            float env = Mathf.Pow(1f - u, 2.2f);
            float freq = Mathf.Lerp(freqA, freqB, u);
            float tone = Mathf.Sin(2f * Mathf.PI * freq * (i / (float)sampleRate));

            seed = seed * 1664525u + 1013904223u;
            float noise = ((seed & 0xffff) / 32768f) - 1f;

            data[i] = (tone * (1f - noiseMix) + noise * noiseMix) * env * 0.45f;
        }

        var clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
    
    #endregion
    
    #region ADS
    
    public void StartAiming()
    {
        if (isReloading || IsMelee) return;
        CancelInspect();
        isAiming = true;
        
        if (animator != null)
            animator.SetBool("IsAiming", true);
    }
    
    public void StopAiming()
    {
        isAiming = false;
        
        if (animator != null)
            animator.SetBool("IsAiming", false);
    }
    
    private void UpdateADS()
    {
        float targetProgress = isAiming ? 1f : 0f;
        adsProgress = Mathf.MoveTowards(adsProgress, targetProgress, Time.deltaTime / config.adsSpeed);

        if (TryApplyCentredAdsPose())
        {
            // Whole-gun red-dot, holo, or iron-sight framing; hip locals restored as progress returns to 0.
        }
        else if (adsPosition != null && hipPosition != null)
        {
            transform.localPosition = Vector3.Lerp(hipPosition.localPosition, adsPosition.localPosition, VisibleAdsProgress);
            transform.localRotation = Quaternion.Slerp(hipPosition.localRotation, adsPosition.localRotation, VisibleAdsProgress);
        }
        else
        {
            // Reset to base pose each frame so sway, bob, and reload offsets compose without accumulating drift.
            transform.localPosition = initialLocalPosition;
            transform.localRotation = initialLocalRotation;
        }
        
        if (playerCamera != null)
        {
            ScopeProfile profile = Scope;
            float adsFov = profile != null ? ScopeFovTarget(profile) : config.adsFOV;
            playerCamera.fieldOfView = Mathf.Lerp(defaultFOV, adsFov, VisibleAdsProgress);
            if (profile != null && adsProgress > 0f)
                scopeFovApplied = true;
        }

        UpdateScope();
    }

    /// <summary>
    /// Red-dot, holographic, or iron-sight ADS: pull the viewmodel onto the camera centreline.
    /// Returns false when this weapon should keep authored poses or magnified scope ADS.
    /// </summary>
    private bool TryApplyCentredAdsPose()
    {
        if (!CentredOpticAds.UsesCentredViewmodelAds(config) || playerCamera == null)
            return false;

        Transform parent = transform.parent;
        if (parent == null || !CentredOpticAds.TryGetAimWorldPoint(transform, config, out Vector3 aimWorld))
            return false;

        Vector3 aimLocal = transform.InverseTransformPoint(aimWorld);
        if (!CentredOpticAds.TryComputeLocalPose(
                transform, parent, playerCamera.transform, aimLocal,
                initialLocalPosition, initialLocalRotation,
                out Vector3 adsLocalPos, out Quaternion adsLocalRot))
            return false;

        // Iron sights only: Body AABB peep is left/low of the real aperture — nudge the
        // whole viewmodel so the peep (not the AABB sample) sits on the crosshair.
        WeaponAttachment optic = WeaponAttachments.InSlot(WeaponAttachments.Fitted(config), AttachmentSlot.Optic);
        if (optic == WeaponAttachment.None)
        {
            Vector2 n = CentredOpticAds.IronSightViewNudge;
            Vector3 nudgeWorld = playerCamera.transform.right * n.x + playerCamera.transform.up * n.y;
            adsLocalPos += parent.InverseTransformVector(nudgeWorld);
        }

        CentredOpticAds.LerpLocalPose(
            VisibleAdsProgress,
            initialLocalPosition,
            initialLocalRotation,
            adsLocalPos,
            adsLocalRot,
            out Vector3 localPos,
            out Quaternion localRot);
        transform.localPosition = localPos;
        transform.localRotation = localRot;
        return true;
    }
    
    #endregion

    #region Scope

    private ScopeProfile scopeProfile;
    private WeaponConfig scopeProfileConfig;
    private int scopeStep;
    private float scopeFov;
    private bool scoped;
    private bool scopeFovApplied;
    private bool scopeRigActive;
    private FirstPersonCamera scopeLook;
    private ScopeSway scopeSwayState;
    private ScopeSway scopeSway => scopeSwayState ?? (scopeSwayState = new ScopeSway(UnityEngine.Random.value * 100f));
    private readonly List<Renderer> scopeHiddenRenderers = new List<Renderer>();

    public event Action<bool> OnScopeChanged;

    /// <summary>Reads the hold-breath control (default: left shift). Tests replace it.</summary>
    public Func<bool> HoldBreathInput { get; set; }

    /// <summary>Returns -1, 0 or +1 to step the scope zoom (default: mouse wheel, or the Z key to cycle). Tests replace it.</summary>
    public Func<int> ZoomStepInput { get; set; }

    /// <summary>The optical scope of this weapon, or null for weapons that use plain iron-sight ADS.</summary>
    public ScopeProfile Scope
    {
        get
        {
            if (scopeProfileConfig != config)
            {
                scopeProfileConfig = config;
                scopeProfile = ScopeProfile.For(config);
                scopeStep = 0;
                scopeFov = 0f;
            }
            return scopeProfile;
        }
    }

    public bool HasScope => Scope != null;

    /// <summary>True while the scope picture is up: aiming a scoped weapon with the sights fully raised.</summary>
    public bool IsScoped => scoped;

    public int ScopeStep => scopeStep;
    public float ScopeMagnification => Scope != null ? Scope.Clamp(scopeStep) : 1f;
    public float ScopeBreath => scopeSway.Breath;
    public bool ScopeHoldingBreath => scoped && scopeSway.Holding;
    public bool ScopeWinded => scoped && scopeSway.Winded;
    public Vector2 ScopeSwayOffset => scoped ? scopeSway.Offset : Vector2.zero;

    /// <summary>Whether the mouse wheel currently zooms the scope instead of switching weapons.</summary>
    public bool ConsumesScroll => scoped && Scope != null && Scope.Variable;

    /// <summary>Steps the scope magnification by one (clamped). Returns true when the zoom changed.</summary>
    public bool CycleScopeZoom(int direction)
    {
        ScopeProfile profile = Scope;
        if (profile == null || direction == 0)
            return false;

        int next = Mathf.Clamp(scopeStep + (direction > 0 ? 1 : -1), 0, profile.Magnifications.Length - 1);
        if (next == scopeStep)
            return false;
        scopeStep = next;
        return true;
    }

    private float ScopeFovTarget(ScopeProfile profile)
    {
        float target = ScopeProfile.FovFor(defaultFOV, profile.Clamp(scopeStep));
        if (scopeFov <= 0f)
            scopeFov = target;
        else
            scopeFov = Mathf.Lerp(scopeFov, target, 1f - Mathf.Exp(-14f * Time.deltaTime));
        return scopeFov;
    }

    private void UpdateScope()
    {
        ScopeProfile profile = Scope;
        bool want = profile != null && isEquipped && isAiming && VisibleAdsProgress >= ScopeProfile.OverlayThreshold;
        if (want != scoped)
        {
            scoped = want;
            SetScopeViewModelHidden(want);
            if (want)
                ScopeOverlay.Attach(this);
            else
                ResetScopeRig();
            OnScopeChanged?.Invoke(want);
        }

        if (!scoped)
            return;

        int step = ZoomStepInput != null ? ZoomStepInput() : ReadZoomInput(profile);
        if (step != 0)
            CycleScopeZoom(step);

        bool hold = HoldBreathInput != null ? HoldBreathInput() : Input.GetKey(KeyCode.LeftShift);
        scopeSway.Tick(Time.deltaTime, Time.time, hold);

        if (scopeLook == null && playerCamera != null)
            scopeLook = playerCamera.GetComponentInParent<FirstPersonCamera>();
        if (scopeLook != null)
        {
            scopeLook.AimOffset = scopeSway.Offset;
            scopeLook.LookScale = ScopeProfile.SensitivityScale(playerCamera.fieldOfView, defaultFOV);
            scopeRigActive = true;
        }
    }

    private int ReadZoomInput(ScopeProfile profile)
    {
        if (!profile.Variable)
            return 0;
        if (Input.GetKeyDown(KeyCode.Z))
            return scopeStep + 1 < profile.Magnifications.Length ? 1 : -(profile.Magnifications.Length - 1);
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        return scroll > 0f ? 1 : scroll < 0f ? -1 : 0;
    }

    private void ResetScopeRig()
    {
        if (scopeRigActive && scopeLook != null)
        {
            scopeLook.AimOffset = Vector2.zero;
            scopeLook.LookScale = 1f;
        }
        scopeRigActive = false;
        scopeSway.Reset();
    }

    private void SetScopeViewModelHidden(bool hide)
    {
        if (!hide)
        {
            for (int i = 0; i < scopeHiddenRenderers.Count; i++)
            {
                if (scopeHiddenRenderers[i] != null)
                    scopeHiddenRenderers[i].enabled = true;
            }
            scopeHiddenRenderers.Clear();
            return;
        }

        HideRenderers(GetComponentsInChildren<Renderer>(false));
        if (playerCamera != null)
        {
            foreach (ProceduralFirstPersonArms arms in playerCamera.transform.root.GetComponentsInChildren<ProceduralFirstPersonArms>(false))
            {
                if (arms.ArmsRoot != null)
                    HideRenderers(arms.ArmsRoot.GetComponentsInChildren<Renderer>(false));
            }
        }
    }

    private void HideRenderers(Renderer[] renderers)
    {
        foreach (Renderer r in renderers)
        {
            if (r == null || !r.enabled || r is ParticleSystemRenderer || scopeHiddenRenderers.Contains(r))
                continue;
            r.enabled = false;
            scopeHiddenRenderers.Add(r);
        }
    }

    /// <summary>
    /// Drops out of the scope immediately: restores the camera field of view, look sensitivity, sway and the gun model.
    /// Called when the weapon is holstered, disabled, reset or the player dies.
    /// </summary>
    public void ReleaseScope()
    {
        bool wasScoped = scoped;
        scoped = false;
        if (Scope != null)
            isAiming = false;
        SetScopeViewModelHidden(false);
        ResetScopeRig();
        scopeFov = 0f;

        if (scopeFovApplied)
        {
            scopeFovApplied = false;
            adsProgress = 0f;
            if (playerCamera != null)
                playerCamera.fieldOfView = defaultFOV;
        }

        if (wasScoped)
            OnScopeChanged?.Invoke(false);
    }

    #endregion
    
    #region Sway & Bob
    
    private void UpdateSway()
    {
        // Centred iron/optic ADS locks the peep/glass on the crosshair — mouse sway would shove it aside.
        if (isAiming && CentredOpticAds.UsesCentredViewmodelAds(config))
        {
            currentSwayPosition = Vector3.zero;
            swayVelocity = Vector3.zero;
            return;
        }

        float swayAmount = overrideSwaySettings ? customSwayAmount : config.swayAmount;
        float maxSway = overrideSwaySettings ? customMaxSway : config.maxSwayAmount;
        
        float swayReduction = isAiming ? config.adsSwayReduction : 0f;
        swayAmount *= (1f - swayReduction);
        maxSway *= (1f - swayReduction);
        
        float mouseX = Input.GetAxis("Mouse X") * swayAmount;
        float mouseY = Input.GetAxis("Mouse Y") * swayAmount;
        
        Vector3 targetSway = new Vector3(
            Mathf.Clamp(-mouseY, -maxSway, maxSway),
            Mathf.Clamp(-mouseX, -maxSway, maxSway),
            0f
        );
        
        currentSwayPosition = Vector3.SmoothDamp(currentSwayPosition, targetSway, ref swayVelocity, 1f / config.swaySmooth);
        
        transform.localRotation *= Quaternion.Euler(currentSwayPosition);
    }
    
    private void UpdateBob()
    {
        if (isAiming) return;
        
        float speed = GetPlayerSpeed();
        if (speed < 0.1f)
        {
            bobTimer = 0f;
            return;
        }
        
        float bobMultiplier = IsPlayerSprinting() ? config.sprintBobMultiplier : 1f;
        
        bobTimer += Time.deltaTime * config.bobSpeed * (speed / 5f);
        
        float bobX = Mathf.Sin(bobTimer) * config.bobAmount * bobMultiplier;
        float bobY = Mathf.Sin(bobTimer * 2f) * config.bobAmount * 0.5f * bobMultiplier;
        
        Vector3 bobOffset = new Vector3(bobX, bobY, 0f);
        transform.localPosition += bobOffset;
    }
    
    private float GetPlayerSpeed()
    {
        CharacterController cc = GetComponentInParent<CharacterController>();
        if (cc != null)
        {
            Vector3 horizontalVelocity = new Vector3(cc.velocity.x, 0, cc.velocity.z);
            return horizontalVelocity.magnitude;
        }
        
        Rigidbody rb = GetComponentInParent<Rigidbody>();
        if (rb != null)
        {
            Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
            return horizontalVelocity.magnitude;
        }
        
        return 0f;
    }
    
    private bool IsPlayerSprinting()
    {
        return Input.GetKey(KeyCode.LeftShift);
    }
    
    #endregion
    
    #region Spread
    
    private void UpdateSpreadRecovery()
    {
        if (currentSpread > 0f)
        {
            currentSpread = Mathf.Max(0f, currentSpread - config.spreadRecoverySpeed * Time.deltaTime);
        }
    }
    
    public float GetCurrentSpread()
    {
        float baseSpread = isAiming ? config.adsSpread : config.baseSpread;
        return baseSpread + currentSpread;
    }
    
    #endregion
    
    #region Fire Mode
    
    public void CycleFireMode()
    {
        if (config.availableFireModes.Length <= 1) return;
        
        currentFireModeIndex = (currentFireModeIndex + 1) % config.availableFireModes.Length;
        OnFireModeChanged?.Invoke(CurrentFireMode);
    }
    
    public void SetFireMode(FireMode mode)
    {
        for (int i = 0; i < config.availableFireModes.Length; i++)
        {
            if (config.availableFireModes[i] == mode)
            {
                currentFireModeIndex = i;
                OnFireModeChanged?.Invoke(CurrentFireMode);
                return;
            }
        }
    }
    
    #endregion
    
    #region Equip/Holster
    
    public void Equip()
    {
        isEquipped = true;
        gameObject.SetActive(true);
        
        if (animator != null)
            animator.SetTrigger("Equip");
            
        if (config.equipSound != null && audioSource != null)
            audioSource.PlayOneShot(config.equipSound);
            
        if (recoilSystem != null)
            recoilSystem.SetWeaponConfig(config);
        
        OnWeaponEquipped?.Invoke();

        if (IsMelee)
        {
            lastMeleeActionTime = Time.time;
            flourishUntil = 0f;
            meleeComboIndex = 0;
            lastMeleeSwingTime = -100f;
            TryPlayFlourish(MeleeFlourish.Draw);
        }
    }
    
    public void Holster()
    {
        isEquipped = false;
        isAiming = false;
        EndInspect(false);
        ReleaseScope();
        ClearFireState();
        
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }
        isReloading = false;
        reloadProgress = 0f;
        if (meleeCoroutine != null)
        {
            StopCoroutine(meleeCoroutine);
            meleeCoroutine = null;
        }
        ResetReloadVisuals();
        if (animator != null)
            animator.SetBool("IsReloading", false);
        
        if (animator != null)
            animator.SetTrigger("Holster");
            
        OnWeaponHolstered?.Invoke();
    }
    
    public void SetEquippedState(bool equipped)
    {
        if (equipped)
            Equip();
        else
            Holster();
    }
    
    #endregion
    
    #region Ammo Management
    
    public void AddAmmo(int amount)
    {
        reserveAmmo = Mathf.Min(reserveAmmo + amount, config.maxReserveAmmo);
        NotifyAmmoChanged();
    }
    
    public void SetAmmo(int magazine, int reserve)
    {
        currentAmmo = Mathf.Clamp(magazine, 0, config.magazineSize);
        reserveAmmo = Mathf.Clamp(reserve, 0, config.maxReserveAmmo);
        NotifyAmmoChanged();
    }
    
    public bool HasAmmo()
    {
        return IsMelee || currentAmmo > 0 || reserveAmmo > 0;
    }
    
    public bool NeedsReload()
    {
        return !IsMelee && currentAmmo < config.magazineSize && reserveAmmo > 0;
    }
    
    #endregion
    
    public void SetCanFire(bool value)
    {
        canFire = value;
    }
    
    public void ResetWeapon()
    {
        if (reloadCoroutine != null)
        {
            StopCoroutine(reloadCoroutine);
            reloadCoroutine = null;
        }
        InitializeAmmo();
        currentSpread = 0f;
        currentFireModeIndex = 0;
        isReloading = false;
        reloadProgress = 0f;
        isAiming = false;
        EndInspect(false);
        ClearFireState();
        adsProgress = 0f;
        rechamberShotTime = -100f;
        rechamberReadyTime = -100f;
        CancelRechamberEffects();
        shotgunKickShotTime = -100f;
        shotgunKickPosition = Vector3.zero;
        shotgunKickRotation = Quaternion.identity;
        ReleaseScope();
        ResetReloadVisuals();
        
        if (recoilSystem != null)
            recoilSystem.ResetRecoil();
    }
}

public class Projectile : MonoBehaviour
{
    [SerializeField] private HitDetection hitDetection;
    
    private WeaponConfig config;
    private Vector3 direction;
    private int sourceId;
    private Transform ignoreRoot;
    private bool isAuthoritative;
    private float spawnTime;
    private float traveledDistance;
    private long shotId;
    
    public event Action<HitResult> OnProjectileHit;
    
    public void Initialize(WeaponConfig weaponConfig, Vector3 fireDirection, int shooterId, 
        Transform ownerRoot = null, bool authoritative = true, long projectileShotId = 0)
    {
        config = weaponConfig;
        direction = fireDirection.normalized;
        sourceId = shooterId;
        ignoreRoot = ownerRoot;
        isAuthoritative = authoritative;
        shotId = projectileShotId > 0 ? projectileShotId : System.DateTime.UtcNow.Ticks;
        spawnTime = Time.time;
        
        if (hitDetection == null)
            hitDetection = FindAnyObjectByType<HitDetection>();
        
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = direction * config.projectileSpeed;
            rb.useGravity = config.projectileGravity > 0f;
            if (config.projectileGravity > 0f && config.projectileGravity != 1f)
            {
                rb.linearVelocity += Physics.gravity * (config.projectileGravity - 1f) * Time.fixedDeltaTime;
            }
        }
    }
    
    private void OnCollisionEnter(Collision collision)
    {
        if (ignoreRoot != null && collision.transform.IsChildOf(ignoreRoot)) return;
        if (collision.gameObject.GetHashCode() == sourceId) return;
        
        ContactPoint contact = collision.GetContact(0);
        
        if (hitDetection != null)
        {
            HitRequest request = new HitRequest
            {
                ShotId = shotId,
                SourceId = sourceId,
                Origin = contact.point - direction * 0.1f,
                Direction = direction,
                MaxDistance = 1f,
                BaseDamage = config.damage,
                IgnoreRoot = ignoreRoot,
                IsAuthoritative = isAuthoritative,
                InvokeSurfaceResponses = true,
                HeadMultiplier = config.headshotMultiplier,
                BodyMultiplier = 1f,
                LimbMultiplier = config.limbMultiplier,
                DamageFalloff = config.damageFalloff,
                AllowPenetration = config.canPenetrate,
                MaxPenetrations = config.canPenetrate ? 1 : 0,
                PenetrationDamageRetention = config.penetrationDamageRetention,
                MinimumPenetrationDamage = 1f
            };
            
            HitResult result = hitDetection.Resolve(request);
            OnProjectileHit?.Invoke(result);
        }
        
        Destroy(gameObject);
    }
    
    private void Update()
    {
        traveledDistance += Time.deltaTime * config.projectileSpeed;
        if (traveledDistance > config.range)
        {
            Destroy(gameObject);
        }
    }
}
