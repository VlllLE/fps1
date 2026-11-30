using UnityEngine;

/// <summary>
/// Weapon-holding half of <see cref="HumanoidAnimator"/>: distributes aim pitch/yaw over the spine, places the weapon
/// from a <see cref="GunHoldProfile"/> and stance, and drives both hands onto the weapon with two-bone IK
/// (right hand on the grip, left hand on the handguard, magwell or shell port during reloads). Everything is
/// additive: with no profile the animator behaves exactly as before.
/// </summary>
public sealed partial class HumanoidAnimator
{
    /// <summary>Distance from the wrist (hand bone) to the palm centre along the fingers.</summary>
    public const float PalmOffset = 0.055f;

    private const int LeftIndex = 0;
    private const int RightIndex = 1;
    private const float ArmReach = (HumanoidProportions.UpperArmLength + HumanoidProportions.ForearmLength) * 0.985f;

    private GunHoldProfile profile;
    private float holdWeight;
    private float stanceT;
    private float aimYaw;
    private float recoil;
    private float recoilVelocity;
    private bool reloading;
    private float reloadProgress;
    private int reloadCycles = 1;

    private Vector3 gunPosition;
    private Quaternion gunRotation = Quaternion.identity;
    private Vector3 magazineOffset;
    private Vector3 boltOffset;
    private float guardSlide;
    private readonly Vector3[] holdWrist = new Vector3[2];
    private readonly Quaternion[] holdHand = { Quaternion.identity, Quaternion.identity };
    private readonly float[] holdArmWeight = new float[2];

    /// <summary>0 = no weapon held, 1 = fully holding. Blends in and out when a weapon is equipped or dropped.</summary>
    public float HoldWeight => holdWeight;

    public bool IsHolding => holdWeight > 0.02f && profile != null;

    public GunHoldProfile HoldProfile => profile;

    /// <summary>Smoothed stance parameter: 0 = lowered, 1 = ready, 2 = aim.</summary>
    public float StanceValue => stanceT;

    /// <summary>Weapon origin in unscaled body-root space.</summary>
    public Vector3 GunPosition => gunPosition;

    public Quaternion GunRotation => gunRotation;

    /// <summary>How far the "Magazine" part has been pulled from its rest position (weapon space).</summary>
    public Vector3 MagazineOffset => magazineOffset;

    /// <summary>Offset of the bolt handle while the right hand cycles it (weapon space).</summary>
    public Vector3 BoltOffset => boltOffset;

    /// <summary>0..1 position along the segment from the handguard grip to <see cref="GunHoldProfile.leftGripRear"/>.</summary>
    public float GuardSlide => guardSlide;

    public float Recoil => recoil;

    /// <summary>Length of one melee swing in seconds.</summary>
    public const float SwingDuration = 0.45f;

    private float fireCycleTime = 10f;
    private float swingTime = 10f;

    /// <summary>True while a melee swing is playing.</summary>
    public bool IsSwinging => swingTime < SwingDuration;

    /// <summary>0..1 through the current swing (1 once it is over).</summary>
    public float SwingProgress => Mathf.Clamp01(swingTime / SwingDuration);

    /// <summary>Seconds since the last shot started a bolt/pump/slide cycle.</summary>
    public float FireCycleTime => fireCycleTime;

    /// <summary>Starts the bolt/pump/slide cycle that follows a shot (the part moves via <see cref="BoltOffset"/>).</summary>
    public void NotifyFireCycle()
    {
        fireCycleTime = 0f;
    }

    private WeaponType inspectType;
    private bool inspectBoltAction;
    private float inspectDuration = 1f;
    private float inspectTime = 100f;

    /// <summary>True while a firearm inspect (F) is playing on the held gun.</summary>
    public bool IsGunInspecting => inspectTime < inspectDuration;

    /// <summary>Starts the firearm inspect: the gun rolls into view, the magazine and bolt are checked, then it returns.</summary>
    public void NotifyGunInspect(WeaponType type, bool boltAction, float duration)
    {
        inspectType = type;
        inspectBoltAction = boltAction;
        inspectDuration = Mathf.Max(0.1f, duration);
        inspectTime = 0f;
    }

    /// <summary>Stops the firearm inspect at once.</summary>
    public void EndGunInspect()
    {
        inspectTime = inspectDuration + 1f;
    }

    private MeleeStyle swingStyle;
    private MeleeFlourish flourishKind;
    private float flourishTime = 10f;

    /// <summary>The attack style of the swing in progress (or the last one).</summary>
    public MeleeStyle SwingStyle => swingStyle;

    /// <summary>True while a draw, inspect or idle flourish is playing.</summary>
    public bool IsFlourishing => flourishKind != MeleeFlourish.None && flourishTime < MeleeCombo.FlourishDuration(flourishKind);

    /// <summary>0..1 through the current flourish (1 once it is over).</summary>
    public float FlourishProgress => flourishKind == MeleeFlourish.None ? 1f : Mathf.Clamp01(flourishTime / Mathf.Max(0.0001f, MeleeCombo.FlourishDuration(flourishKind)));

    /// <summary>Starts a melee swing: wind-up, slash across the body with a lunge and torso twist, recovery.</summary>
    public void NotifySwing(MeleeStyle style = MeleeStyle.Forehand)
    {
        swingTime = 0f;
        swingStyle = style;
        flourishKind = MeleeFlourish.None;
    }

    /// <summary>Starts a knife flourish (draw, inspect or idle flip): the blade spins about the hand and the arm lifts.</summary>
    public void NotifyFlourish(MeleeFlourish kind)
    {
        flourishKind = kind;
        flourishTime = 0f;
    }

    private void SwingPose(out float yaw, out float pitch, out float roll, out float lunge)
    {
        float u = Mathf.Clamp01(swingTime / SwingDuration);
        float wind = Segment(u, 0f, 0.28f);
        float slash = Segment(u, 0.28f, 0.58f);
        float back = Segment(u, 0.58f, 1f);
        switch (swingStyle)
        {
            case MeleeStyle.Backhand:
                yaw = -42f * wind + 100f * slash - 58f * back;
                pitch = -18f * wind + 48f * slash - 30f * back;
                roll = -25f * wind + 70f * slash - 45f * back;
                lunge = -0.04f * wind + 0.16f * slash - 0.12f * back;
                break;
            case MeleeStyle.Overhead:
                yaw = 8f * wind - 18f * slash + 10f * back;
                pitch = -62f * wind + 125f * slash - 63f * back;
                roll = 0f;
                lunge = -0.03f * wind + 0.14f * slash - 0.11f * back;
                break;
            case MeleeStyle.FlipSlash:
                yaw = 42f * wind - 100f * slash + 58f * back;
                pitch = -18f * wind + 48f * slash - 30f * back;
                roll = 25f * wind - 70f * slash + 45f * back + 360f * Segment(u, 0.2f, 0.7f);
                lunge = -0.04f * wind + 0.16f * slash - 0.12f * back;
                break;
            case MeleeStyle.Thrust:
                yaw = 10f * wind - 14f * slash + 4f * back;
                pitch = -4f * wind + 8f * slash - 4f * back;
                roll = 0f;
                lunge = -0.10f * wind + 0.34f * slash - 0.24f * back;
                break;
            default:
                yaw = 42f * wind - 100f * slash + 58f * back;
                pitch = -18f * wind + 48f * slash - 30f * back;
                roll = 25f * wind - 70f * slash + 45f * back;
                lunge = -0.04f * wind + 0.16f * slash - 0.12f * back;
                break;
        }
    }
    private bool SwingActive => IsSwinging && profile != null && profile.category == HoldCategory.Melee;

    /// <summary>Kicks the weapon (and the hands holding it) for one shot. Strength 1 is a rifle round.</summary>
    public void NotifyShot(float strength = 1f)
    {
        if (profile != null && profile.category == HoldCategory.Melee)
            return;
        float scale = profile != null ? profile.recoilKick : 1f;
        recoilVelocity = Mathf.Min(recoilVelocity + RecoilImpulse * Mathf.Clamp(strength, 0f, 2f) * scale, RecoilImpulse * 3f);
    }

    private const float RecoilImpulse = 40f;
    private const float RecoilOmega = 21f;
    private const float RecoilDamping = 0.55f;

    /// <summary>Under-damped spring: a shot snaps the weapon back and up, then it settles with a small overshoot.</summary>
    private void TickRecoil(float dt)
    {
        int steps = Mathf.Max(1, Mathf.CeilToInt(dt / 0.004f));
        float h = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            float accel = -RecoilOmega * RecoilOmega * recoil - 2f * RecoilDamping * RecoilOmega * recoilVelocity;
            recoilVelocity += accel * h;
            recoil += recoilVelocity * h;
        }

        recoil = Mathf.Clamp(recoil, -0.3f, 2.2f);
    }

    /// <summary>World-space (body-root space) palm centre of the animated hand.</summary>
    public Vector3 GetPalmPosition(bool right)
    {
        int hand = (int)(right ? HumanoidBone.HandR : HumanoidBone.HandL);
        return worldPos[hand] + worldRot[hand] * new Vector3(0f, -PalmOffset, 0f);
    }

    /// <summary>Where the weapon says the palm should be (body-root space). Only meaningful while holding.</summary>
    public Vector3 GetPalmTarget(bool right)
    {
        int index = right ? RightIndex : LeftIndex;
        return holdWrist[index] + holdHand[index] * new Vector3(0f, -PalmOffset, 0f);
    }

    private float fingerCurlLeft = RelaxedFingerCurl;
    private float fingerCurlRight = RelaxedFingerCurl;

    /// <summary>Slightly closed hand a relaxed arm hangs with.</summary>
    public const float RelaxedFingerCurl = 0.30f;

    /// <summary>How far the fingers of a hand are closed (0 = flat, 1 = full fist): wrapped round the grip, cupped under the handguard, loose at the side.</summary>
    public float GetFingerCurl(bool right)
    {
        return right ? fingerCurlRight : fingerCurlLeft;
    }

    private float GripCurl(bool right)
    {
        if (profile == null)
            return RelaxedFingerCurl;
        switch (profile.category)
        {
            case HoldCategory.Melee:
                return 1f;
            case HoldCategory.Pistol:
                return 0.92f;
            case HoldCategory.Shotgun:
                return right ? 0.88f : 0.72f;
            case HoldCategory.Lmg:
                return right ? 0.88f : 0.70f;
            default:
                return right ? 0.88f : 0.64f;
        }
    }

    private void TickFingers(float dt)
    {
        float relaxed = RelaxedFingerCurl + 0.18f * runWeight * moveWeight;
        float left = relaxed;
        float right = relaxed;
        if (HoldActive)
        {
            float leftGrip = reloading ? 0.5f : GripCurl(false);
            left = Mathf.Lerp(relaxed, leftGrip, holdArmWeight[LeftIndex]);
            right = Mathf.Lerp(relaxed, GripCurl(true), holdArmWeight[RightIndex]);
        }

        fingerCurlLeft = Approach(fingerCurlLeft, left, dt, 14f);
        fingerCurlRight = Approach(fingerCurlRight, right, dt, 14f);
    }

    /// <summary>Weight with which the given hand follows the weapon (0 for a free support hand).</summary>
    public float GetHandHoldWeight(bool right)
    {
        return holdArmWeight[right ? RightIndex : LeftIndex];
    }

    /// <summary>Knee bend a braced (bipod) weapon asks for while aiming.</summary>
    private static float HoldCrouchTarget(HumanoidAnimationInput input)
    {
        GunHoldProfile p = input.holdProfile;
        if (p == null || p.aimCrouch <= 0f)
            return 0f;
        return p.aimCrouch * Mathf.Clamp01((int)input.holdStance - 1f);
    }

    private void TickHold(float dt, HumanoidAnimationInput input)
    {
        if (input.holdProfile != null)
        {
            if (profile != input.holdProfile && holdWeight < 0.05f)
                stanceT = (float)input.holdStance;
            profile = input.holdProfile;
        }

        holdWeight = Approach(holdWeight, input.holdProfile != null ? 1f : 0f, dt, 8f);
        if (input.holdProfile == null && holdWeight < 0.002f)
            holdWeight = 0f;
        stanceT = Approach(stanceT, (float)input.holdStance, dt, 7f);
        aimYaw = Approach(aimYaw, Mathf.Clamp(input.aimYawDegrees, -120f, 120f), dt, 14f);
        TickRecoil(dt);
        fireCycleTime += dt;
        swingTime += dt;
        flourishTime += dt;
        inspectTime += dt;
        reloading = input.reloading;
        reloadProgress = Mathf.Clamp01(input.reloadProgress);
        reloadCycles = Mathf.Max(1, input.reloadCycles);
    }

    private bool HoldActive => profile != null && holdWeight > 1e-3f;

    private void ApplyHoldTorso(float spinePitch, float chestPitch, float hipsYaw, float leanSum)
    {
        if (!HoldActive)
            return;

        HoldStancePose pose = profile.Evaluate(stanceT);
        float w = holdWeight;
        float aimWeight = Mathf.Clamp01(stanceT - 1f);
        float lean = profile.bipodStance ? 6f * Mathf.Clamp01(stanceT) : 0f;
        lean += profile.aimLean * aimWeight - 2.4f * recoil;

        float spineYaw = -hipsYaw * 0.9f + w * (pose.blade * 0.5f + aimYaw * 0.25f);
        float chestYaw = -hipsYaw * 0.5f + w * (pose.blade * 0.5f + aimYaw * 0.35f);
        if (SwingActive)
        {
            SwingPose(out float swingYaw, out float swingPitch, out _, out _);
            spineYaw += w * swingYaw * 0.18f;
            chestYaw += w * swingYaw * 0.32f;
            lean += swingPitch * 0.12f;
        }

        localRot[(int)HumanoidBone.Spine] = Quaternion.Euler(spinePitch + w * (lookPitch * 0.10f + lean), spineYaw, 0f);
        localRot[(int)HumanoidBone.Chest] = Quaternion.Euler(chestPitch + lookPitch * (0.2f + 0.1f * w) - 1.6f * recoil * w, chestYaw, flinchRoll);

        UpdateWorld(HumanoidBone.Hips);
        UpdateWorld(HumanoidBone.Spine);
        UpdateWorld(HumanoidBone.Chest);

        Quaternion chest = worldRot[(int)HumanoidBone.Chest];
        Quaternion headBase = chest * localRot[(int)HumanoidBone.Neck] * localRot[(int)HumanoidBone.Head];
        Quaternion lookRotation = Quaternion.Euler(lookPitch, aimYaw, 0f);
        Quaternion headTarget = Quaternion.Slerp(headBase, lookRotation, w);
        Quaternion residual = Quaternion.Inverse(chest) * headTarget;
        residual *= Quaternion.Euler((pose.headNod - 3f * recoil) * w, 0f, pose.headRoll * w);
        Quaternion neck = Quaternion.Slerp(Quaternion.identity, residual, 0.4f);
        localRot[(int)HumanoidBone.Neck] = neck;
        localRot[(int)HumanoidBone.Head] = Quaternion.Inverse(neck) * residual;
    }

    /// <summary>Support-hand weight: 0 when the profile frees it (knife, lowered pistol).</summary>
    private float SupportWeight()
    {
        if (profile == null || !profile.twoHanded)
            return 0f;
        if (profile.supportHandFreeWhenLowered)
            return Mathf.Clamp01(stanceT * 2f);
        return 1f;
    }

    private float HoldArmWeight(float side)
    {
        if (!HoldActive)
            return 0f;
        return holdArmWeight[side < 0f ? LeftIndex : RightIndex];
    }

    /// <summary>Elbow pole direction (chest space) for the held-weapon arm: tucked in for the shooting arm, under the gun for the support arm.</summary>
    private Vector3 HoldElbowPole(float side)
    {
        HoldStancePose pose = profile.Evaluate(stanceT);
        Vector2 elbow = side < 0f ? pose.leftElbow : pose.rightElbow;
        return new Vector3(side * elbow.x, -1f, -elbow.y);
    }

    private Vector3 HoldWristTarget(float side)
    {
        return holdWrist[side < 0f ? LeftIndex : RightIndex];
    }

    private Quaternion HoldHandRotation(float side)
    {
        return holdHand[side < 0f ? LeftIndex : RightIndex];
    }

    private static float Ease(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private static float Segment(float t, float t0, float t1)
    {
        return t1 <= t0 ? (t >= t1 ? 1f : 0f) : Ease((t - t0) / (t1 - t0));
    }

    /// <summary>Breathing and footfall motion of the held weapon in chest space; calmer while aiming down sights.</summary>
    private void HoldSway(float aimWeight, out Vector3 offset, out float rollDegrees, out float pitchDegrees)
    {
        float idle = 1f - moveWeight * 0.85f;
        float run = runWeight * moveWeight;
        float walk = moveWeight * (1f - runWeight);
        float steady = Mathf.Lerp(1f, 0.35f, aimWeight);
        float gait = phase * TwoPi;

        offset = new Vector3(
            0.0035f * Mathf.Sin(idleTime * TwoPi * 0.13f) * idle * steady,
            0.0045f * Mathf.Sin(idleTime * TwoPi * 0.22f) * idle * steady,
            0f);
        offset.y += (0.012f * run + 0.004f * walk) * Mathf.Cos(2f * gait) * steady;
        offset.x += (0.014f * run + 0.005f * walk) * Mathf.Sin(gait) * steady;
        rollDegrees = 2.8f * run * Mathf.Sin(gait) * steady;
        pitchDegrees = (1.4f * run + 0.5f * walk) * Mathf.Cos(2f * gait) * steady
            + 0.35f * Mathf.Sin(idleTime * TwoPi * 0.22f) * idle * steady;
    }

    private void ComputeHold()
    {
        holdArmWeight[LeftIndex] = 0f;
        holdArmWeight[RightIndex] = 0f;
        magazineOffset = Vector3.zero;
        boltOffset = Vector3.zero;
        if (!HoldActive)
            return;

        Quaternion chestRotation = worldRot[(int)HumanoidBone.Chest];
        Vector3 chestPosition = worldPos[(int)HumanoidBone.Chest];
        HoldStancePose pose = profile.Evaluate(stanceT);

        float aimSteady = Mathf.Clamp01(stanceT - 1f);
        HoldSway(aimSteady, out Vector3 sway, out float swayRoll, out float swayPitch);
        float pitch = pose.pitchBase + lookPitch * pose.pitchLook - 7.5f * recoil + swayPitch;
        gunRotation = Quaternion.Euler(pitch, aimYaw + pose.yawOffset, swayRoll);
        Vector3 reference = chestPosition + chestRotation * (pose.anchor + sway);
        reference += gunRotation * new Vector3(0f, 0.008f * recoil, -0.065f * recoil);
        if (SwingActive)
        {
            SwingPose(out float swingYaw, out float swingPitch, out float swingRoll, out float swingLunge);
            Quaternion facing = Quaternion.Euler(0f, aimYaw + pose.yawOffset, 0f);
            reference += facing * Vector3.forward * swingLunge;
            gunRotation *= Quaternion.Euler(swingPitch, swingYaw, swingRoll);
        }
        if (profile.category == HoldCategory.Melee && IsFlourishing)
        {
            float f = FlourishProgress;
            reference += Vector3.up * MeleeCombo.FlourishLift(flourishKind, f);
            gunRotation *= Quaternion.AngleAxis(MeleeCombo.FlourishSpin(flourishKind, f), Vector3.right);
        }
        GunInspect.Pose inspect = default;
        bool inspecting = profile.category != HoldCategory.Melee && !reloading && IsGunInspecting;
        if (inspecting)
        {
            inspect = GunInspect.Evaluate(inspectType, inspectBoltAction, inspectTime / inspectDuration);
            reference += gunRotation * inspect.position;
            gunRotation *= Quaternion.Euler(inspect.euler * 0.7f);
        }
        gunPosition = reference - gunRotation * profile.ReferencePoint;

        Quaternion leftFrame = GunHoldCatalog.HandRotation(false, profile.leftFingers, profile.leftPalmNormal);
        float supportWeight = SupportWeight();

        UpdateWorld(HumanoidBone.UpperArmL);
        UpdateWorld(HumanoidBone.UpperArmR);

        guardSlide = 0f;
        if (supportWeight > 0.01f)
        {
            Vector3 leftShoulder = worldPos[(int)HumanoidBone.UpperArmL];
            Vector3 wristOffset = gunRotation * leftFrame * new Vector3(0f, PalmOffset, 0f);
            Vector3 WristAt(float t)
            {
                return gunPosition + gunRotation * Vector3.Lerp(profile.leftGrip, profile.leftGripRear, t) + wristOffset;
            }

            if ((WristAt(0f) - leftShoulder).magnitude > ArmReach)
            {
                float lo = 0f;
                float hi = 1f;
                if ((WristAt(1f) - leftShoulder).magnitude > ArmReach)
                {
                    lo = 1f;
                }
                else
                {
                    for (int i = 0; i < 10; i++)
                    {
                        float mid = 0.5f * (lo + hi);
                        if ((WristAt(mid) - leftShoulder).magnitude > ArmReach)
                            lo = mid;
                        else
                            hi = mid;
                    }

                    lo = hi;
                }

                guardSlide = lo;
                if (lo >= 1f)
                {
                    Vector3 wrist = WristAt(1f);
                    Vector3 toShoulder = leftShoulder - wrist;
                    float shortfall = toShoulder.magnitude - ArmReach;
                    if (shortfall > 0f && toShoulder.sqrMagnitude > 1e-8f)
                        gunPosition += toShoulder.normalized * Mathf.Min(shortfall + 0.002f, 0.2f);
                }
            }
        }

        Vector3 guardPalm = Vector3.Lerp(profile.leftGrip, profile.leftGripRear, guardSlide);
        Vector3 leftPalm = guardPalm;
        Quaternion leftFrameGun = leftFrame;
        Vector3 rightPalm = profile.rightGrip;
        Quaternion rightFrameGun = GunHoldCatalog.HandRotation(true, profile.rightFingers, profile.rightPalmNormal);

        if (reloading && supportWeight > 0.01f)
        {
            EvaluateReload(reloadProgress, guardPalm, out leftPalm, out float magBlend, out magazineOffset, out float boltWeight, out float boltPull);
            Quaternion magFrame = GunHoldCatalog.HandRotation(false, profile.magFingers, profile.magPalmNormal);
            leftFrameGun = Quaternion.Slerp(leftFrame, magFrame, magBlend);
            if (profile.boltRack && boltWeight > 0f)
            {
                boltOffset = new Vector3(0f, 0f, -0.07f * boltPull);
                rightPalm = Vector3.Lerp(profile.rightGrip, profile.boltHandle + boltOffset, boltWeight);
            }
        }

        if (!reloading)
            ApplyFireCycle(ref rightPalm, ref leftPalm);
        if (inspecting)
        {
            magazineOffset = new Vector3(0f, -0.09f * inspect.magazine, 0f);
            if (boltOffset == Vector3.zero)
                boltOffset = new Vector3(0f, 0f, -0.07f * inspect.bolt);
        }

        SetHoldTarget(RightIndex, rightPalm, rightFrameGun, 1f);
        SetHoldTarget(LeftIndex, leftPalm, leftFrameGun, supportWeight);
    }

    /// <summary>The weapon type whose <see cref="WeaponFxProfile"/> times the cycle of this hold profile.</summary>
    private static WeaponFxProfile CycleProfile(GunHoldProfile hold)
    {
        switch (hold.category)
        {
            case HoldCategory.Smg: return WeaponFxProfile.For(WeaponType.SMG, 900f);
            case HoldCategory.Lmg: return WeaponFxProfile.For(WeaponType.LMG, 700f);
            case HoldCategory.Shotgun: return WeaponFxProfile.For(WeaponType.Shotgun, 75f);
            case HoldCategory.Sniper: return WeaponFxProfile.For(WeaponType.Sniper, hold.boltRack ? 55f : 200f);
            case HoldCategory.Pistol: return WeaponFxProfile.For(WeaponType.Pistol, 400f);
            default: return WeaponFxProfile.For(WeaponType.AssaultRifle, 700f);
        }
    }

    /// <summary>
    /// After a shot the bolt/slide/pump of the held gun cycles (<see cref="BoltOffset"/>); a bolt-action's right hand
    /// works the bolt handle and a pump-action's support hand pumps the fore-end.
    /// </summary>
    private void ApplyFireCycle(ref Vector3 rightPalm, ref Vector3 leftPalm)
    {
        if (profile.category == HoldCategory.Melee)
            return;

        WeaponFxProfile fx = CycleProfile(profile);
        float t = fireCycleTime - fx.cycleDelay;
        if (t < 0f || t >= fx.cycleDuration)
            return;

        float p = t / Mathf.Max(0.0001f, fx.cycleDuration);
        float pulse = p < 0.35f ? Ease(p / 0.35f) : (p < 0.55f ? 1f : 1f - Ease((p - 0.55f) / 0.45f));
        Vector3 offset = new Vector3(0f, 0f, -fx.cycleTravel * pulse);
        boltOffset = offset;
        if (fx.boltAction && profile.boltRack)
            rightPalm = Vector3.Lerp(profile.rightGrip, profile.boltHandle + offset, pulse);
        else if (profile.category == HoldCategory.Shotgun && SupportWeight() > 0.01f)
            leftPalm += offset;
    }

    private void SetHoldTarget(int index, Vector3 palmGun, Quaternion handGun, float weight)
    {
        Quaternion world = gunRotation * handGun;
        Vector3 palm = gunPosition + gunRotation * palmGun;
        holdHand[index] = world;
        holdWrist[index] = palm - world * new Vector3(0f, -PalmOffset, 0f);
        holdArmWeight[index] = holdWeight * Mathf.Clamp01(weight);
    }

    /// <summary>
    /// Support-hand path for a reload (weapon space). Magazine guns: guard, magwell, pull the magazine, to the pouch,
    /// fresh magazine back up into the well, rack, back to the guard. Shell guns repeat pouch to port.
    /// </summary>
    private void EvaluateReload(
        float t,
        Vector3 guard,
        out Vector3 palm,
        out float magBlend,
        out Vector3 magOffset,
        out float boltWeight,
        out float boltPull)
    {
        Vector3 well = profile.magwell;
        Vector3 pulled = well + new Vector3(0f, -0.20f, 0f);
        Vector3 pouch = well + new Vector3(-0.11f, -0.30f, -0.10f);
        magOffset = Vector3.zero;
        boltWeight = 0f;
        boltPull = 0f;

        if (profile.shellReload)
        {
            Vector3 shell = well + new Vector3(-0.10f, -0.18f, -0.05f);
            if (t < 0.10f)
            {
                float k = Segment(t, 0f, 0.10f);
                palm = Vector3.Lerp(guard, shell, k);
                magBlend = k;
            }
            else if (t > 0.92f)
            {
                float k = Segment(t, 0.92f, 1f);
                palm = Vector3.Lerp(well, guard, k);
                magBlend = 1f - k;
            }
            else
            {
                float cycle = (t - 0.10f) / 0.82f * reloadCycles;
                float local = cycle - Mathf.Floor(cycle);
                palm = local < 0.5f
                    ? Vector3.Lerp(shell, well, Segment(local, 0f, 0.5f))
                    : Vector3.Lerp(well, shell, Segment(local, 0.5f, 1f));
                magBlend = 1f;
            }

            return;
        }

        if (t < 0.12f)
        {
            float k = Segment(t, 0f, 0.12f);
            palm = Vector3.Lerp(guard, well, k);
            magBlend = k;
        }
        else if (t < 0.30f)
        {
            palm = Vector3.Lerp(well, pulled, Segment(t, 0.12f, 0.30f));
            magBlend = 1f;
            magOffset = palm - well;
        }
        else if (t < 0.48f)
        {
            palm = Vector3.Lerp(pulled, pouch, Segment(t, 0.30f, 0.48f));
            magBlend = 1f;
            magOffset = palm - well;
        }
        else if (t < 0.58f)
        {
            palm = pouch;
            magBlend = 1f;
            magOffset = palm - well;
        }
        else if (t < 0.74f)
        {
            palm = Vector3.Lerp(pouch, pulled, Segment(t, 0.58f, 0.74f));
            magBlend = 1f;
            magOffset = palm - well;
        }
        else if (t < 0.86f)
        {
            palm = Vector3.Lerp(pulled, well, Segment(t, 0.74f, 0.86f));
            magBlend = 1f;
            magOffset = palm - well;
        }
        else
        {
            float k = Segment(t, 0.86f, 1f);
            palm = Vector3.Lerp(well, guard, k);
            magBlend = 1f - k;
        }

        if (profile.boltRack && t > 0.80f)
        {
            boltWeight = Segment(t, 0.80f, 0.86f) * (1f - Segment(t, 0.97f, 1f));
            boltPull = t < 0.93f ? Segment(t, 0.86f, 0.93f) : 1f - Segment(t, 0.93f, 0.97f);
        }
    }
}
