using UnityEngine;

/// <summary>
/// First-person ADS framing for red-dot and holographic sights: pull the whole viewmodel onto the
/// camera centreline so the optic glass sits at screen centre and the gun rises symmetrically from
/// the bottom of the frame. Hip pose is the caller's base local transform; this only supplies the
/// fully-aimed local pose. Magnified scopes and iron sights are out of scope.
/// </summary>
public static class CentredOpticAds
{
    private const WeaponAttachment Eligible = WeaponAttachment.RedDot | WeaponAttachment.Holographic;

    /// <summary>Comfortable eye relief (metres) along the camera forward axis when hip distance is unknown.</summary>
    public const float DefaultEyeRelief = 0.42f;

    public const float MinEyeRelief = 0.28f;
    public const float MaxEyeRelief = 0.58f;

    /// <summary>Editor/capture harness may flip this off to shoot a pre-centred reference frame.</summary>
    public static bool Enabled = true;

    /// <summary>How closed FP fingers sit while centred optic ADS is up (open curl fans into the sight).</summary>
    public const float AdsFingerCurl = 0.96f;

    /// <summary>Camera-space bias for the support wrist so the glove stays below/left of the optic window.</summary>
    public static readonly Vector3 SupportWristAdsBias = new Vector3(-0.07f, -0.12f, 0.05f);

    /// <summary>Camera-space bias for the firing-hand wrist — grip fingers otherwise rise beside the optic.</summary>
    public static readonly Vector3 FiringWristAdsBias = new Vector3(0.07f, -0.12f, 0.04f);

    /// <summary>True when the fitted optic should use the centred whole-gun ADS pose.</summary>
    public static bool AppliesTo(WeaponAttachment fitted)
    {
        return Enabled && (fitted & Eligible) != 0;
    }

    public static bool AppliesTo(WeaponConfig config)
    {
        return config != null && AppliesTo(WeaponAttachments.Fitted(config));
    }

    /// <summary>0..1 blend of centred optic ADS for a live weapon (0 when not eligible or hip).</summary>
    public static float AdsBlend(WeaponController weapon)
    {
        if (weapon == null || !AppliesTo(weapon.Config))
            return 0f;
        return Mathf.Clamp01(weapon.ADSProgress);
    }

    /// <summary>The glass transform used to align the optic to screen centre, or null when none is present.</summary>
    public static Transform FindAimGlass(Transform gunRoot, WeaponAttachment fitted)
    {
        if (gunRoot == null)
            return null;
        if ((fitted & WeaponAttachment.Holographic) != 0)
            return AttachmentVisuals.FindPart(gunRoot, AttachmentVisuals.HoloGlassName)
                ?? AttachmentVisuals.FindPart(gunRoot, AttachmentVisuals.HoloName);
        if ((fitted & WeaponAttachment.RedDot) != 0)
            return AttachmentVisuals.FindPart(gunRoot, AttachmentVisuals.RedDotGlassName)
                ?? AttachmentVisuals.FindPart(gunRoot, AttachmentVisuals.RedDotName);
        return null;
    }

    /// <summary>
    /// Local pose under <paramref name="parent"/> that puts the optic glass on the camera centreline
    /// with the barrel facing straight down the screen (no sideways yaw/pitch), gun body below centre.
    /// Eye relief is taken from the hip pose when provided so depth stays stable while ADS lerps.
    /// </summary>
    public static bool TryComputeLocalPose(
        Transform weapon,
        Transform parent,
        Transform camera,
        Transform glass,
        Vector3 hipLocalPosition,
        Quaternion hipLocalRotation,
        out Vector3 localPosition,
        out Quaternion localRotation)
    {
        localPosition = Vector3.zero;
        localRotation = Quaternion.identity;
        if (weapon == null || parent == null || camera == null || glass == null)
            return false;

        Vector3 glassLocal = weapon.InverseTransformPoint(glass.position);
        Vector3 hipGlassWorld = parent.TransformPoint(hipLocalPosition + hipLocalRotation * glassLocal);
        float eyeRelief = Vector3.Dot(hipGlassWorld - camera.position, camera.forward);
        if (eyeRelief < MinEyeRelief || eyeRelief > MaxEyeRelief)
            eyeRelief = DefaultEyeRelief;

        // Head-on: weapon axes match the camera (gun FBX barrel is +Z, up is +Y).
        Quaternion worldRotation = Quaternion.LookRotation(camera.forward, camera.up);
        localRotation = Quaternion.Inverse(parent.rotation) * worldRotation;

        Vector3 desiredGlassWorld = camera.position + camera.forward * eyeRelief;
        // glassLocal comes from InverseTransformPoint, so world offset must use the full TRS
        // (rotation * local is wrong under non-uniform scale).
        Matrix4x4 glassFromWeapon = Matrix4x4.TRS(Vector3.zero, worldRotation, weapon.localScale);
        Vector3 glassOffsetWorld = glassFromWeapon.MultiplyPoint3x4(glassLocal);
        Vector3 weaponWorld = desiredGlassWorld - glassOffsetWorld;
        localPosition = parent.InverseTransformPoint(weaponWorld);
        return true;
    }

    /// <summary>Blends hip → centred optic ADS. Progress 0 keeps hip; 1 is fully centred.</summary>
    public static void LerpLocalPose(
        float progress,
        Vector3 hipPosition,
        Quaternion hipRotation,
        Vector3 adsPosition,
        Quaternion adsRotation,
        out Vector3 localPosition,
        out Quaternion localRotation)
    {
        float t = Mathf.Clamp01(progress);
        localPosition = Vector3.Lerp(hipPosition, adsPosition, t);
        localRotation = Quaternion.Slerp(hipRotation, adsRotation, t);
    }

    /// <summary>
    /// Camera-space lateral offset of a world point from the optical axis. Near zero means the point
    /// reads at screen centre (ignoring FOV). Used by tests.
    /// </summary>
    public static Vector2 CameraAxisOffset(Transform camera, Vector3 worldPoint)
    {
        if (camera == null)
            return Vector2.positiveInfinity;
        Vector3 local = camera.InverseTransformPoint(worldPoint);
        if (local.z <= 0.01f)
            return Vector2.positiveInfinity;
        return new Vector2(local.x, local.y);
    }
}
