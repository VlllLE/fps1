using UnityEngine;

/// <summary>
/// First-person ADS framing for red-dot, holographic, and plain iron sights: pull the whole viewmodel onto the
/// camera centreline so the sight picture sits at screen centre and the gun rises symmetrically from the bottom
/// of the frame. Hip pose is the caller's base local transform; this only supplies the fully-aimed local pose.
/// Magnified scopes (fitted or built-in), thermal, and melee are out of scope.
/// </summary>
public static class CentredOpticAds
{
    private const WeaponAttachment CentredOptic =
        WeaponAttachment.RedDot | WeaponAttachment.Holographic;

    private const WeaponAttachment MagnifiedOptic =
        WeaponAttachment.Scope2x | WeaponAttachment.Scope4x | WeaponAttachment.Thermal;

    // Prefer the rear aperture. FrontSight as the aim lock puts the rear peep off-centre.
    private static readonly string[] IronSightPartNames =
    {
        "RearSight", "IronSight", "SightLeaf", "sights", "CarryHandle"
    };

    /// <summary>Comfortable eye relief (metres) along the camera forward axis when hip distance is unknown.</summary>
    public const float DefaultEyeRelief = 0.42f;

    public const float MinEyeRelief = 0.28f;
    public const float MaxEyeRelief = 0.58f;

    /// <summary>Editor/capture harness may flip this off to shoot a pre-centred reference frame.</summary>
    public static bool Enabled = true;

    /// <summary>How closed FP fingers sit while centred ADS is up (open curl fans into the sight).</summary>
    public const float AdsFingerCurl = 0.96f;

    /// <summary>Camera-space bias for the support wrist so the glove stays below/left of the optic window.</summary>
    public static readonly Vector3 SupportWristAdsBias = new Vector3(-0.07f, -0.12f, 0.05f);

    /// <summary>Camera-space bias for the firing-hand wrist — grip fingers otherwise rise beside the optic.</summary>
    public static readonly Vector3 FiringWristAdsBias = new Vector3(0.07f, -0.12f, 0.04f);

    /// <summary>
    /// Extra camera-space shift of the viewmodel during iron ADS (x = right, y = up).
    /// Kept near zero when the Body/rear sample hits the peep; leftover bias pulls a
    /// hair left/down so the peep sits on the player crosshair (no optic fitted).
    /// </summary>
    public static Vector2 IronSightViewNudge = new Vector2(-0.012f, -0.021f);

    /// <summary>True when a fitted red-dot or holo should use the centred whole-gun ADS pose.</summary>
    public static bool AppliesTo(WeaponAttachment fitted)
    {
        return Enabled && (fitted & CentredOptic) != 0;
    }

    /// <summary>True when the weapon should use centred viewmodel ADS (optic glass or iron sights).</summary>
    public static bool AppliesTo(WeaponConfig config)
    {
        return UsesCentredViewmodelAds(config);
    }

    /// <summary>
    /// Centred pull for iron sights (no optic), red-dot, or holo — not magnified scopes, built-in sniper optics, or melee.
    /// </summary>
    public static bool UsesCentredViewmodelAds(WeaponConfig config)
    {
        if (!Enabled || config == null || config.IsMelee)
            return false;

        if (ScopeProfile.BuiltIn(config) != null)
            return false;

        WeaponAttachment optic = WeaponAttachments.InSlot(WeaponAttachments.Fitted(config), AttachmentSlot.Optic);
        if ((optic & MagnifiedOptic) != 0)
            return false;
        if ((optic & CentredOptic) != 0)
            return true;
        return optic == WeaponAttachment.None;
    }

    /// <summary>0..1 blend of centred ADS for a live weapon (0 when not eligible or hip).</summary>
    public static float AdsBlend(WeaponController weapon)
    {
        if (weapon == null || !UsesCentredViewmodelAds(weapon.Config))
            return 0f;
        return Mathf.Clamp01(weapon.ADSProgress);
    }

    /// <summary>The glass transform used to align a fitted optic to screen centre, or null when none is present.</summary>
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

    /// <summary>World position of the centred ADS anchor (optic glass or iron sight line).</summary>
    public static bool TryGetAimWorldPoint(Transform gunRoot, WeaponConfig config, out Vector3 worldPoint)
    {
        worldPoint = Vector3.zero;
        if (gunRoot == null || config == null)
            return false;

        WeaponAttachment fitted = WeaponAttachments.Fitted(config);
        Transform glass = FindAimGlass(gunRoot, fitted);
        if (glass != null)
        {
            worldPoint = glass.position;
            return true;
        }

        return TryGetIronSightWorldPoint(gunRoot, out worldPoint);
    }

    /// <summary>
    /// Local pose under <paramref name="parent"/> that puts the aim point on the camera centreline
    /// with the barrel facing straight down the screen (no sideways yaw/pitch), gun body below centre.
    /// Eye relief is taken from the hip pose when provided so depth stays stable while ADS lerps.
    /// </summary>
    public static bool TryComputeLocalPose(
        Transform weapon,
        Transform parent,
        Transform camera,
        Transform aimTransform,
        Vector3 hipLocalPosition,
        Quaternion hipLocalRotation,
        out Vector3 localPosition,
        out Quaternion localRotation)
    {
        localPosition = Vector3.zero;
        localRotation = Quaternion.identity;
        if (aimTransform == null)
            return false;
        Vector3 aimLocal = weapon.InverseTransformPoint(aimTransform.position);
        return TryComputeLocalPose(
            weapon, parent, camera, aimLocal, hipLocalPosition, hipLocalRotation,
            out localPosition, out localRotation);
    }

    public static bool TryComputeLocalPose(
        Transform weapon,
        Transform parent,
        Transform camera,
        Vector3 aimLocalInWeapon,
        Vector3 hipLocalPosition,
        Quaternion hipLocalRotation,
        out Vector3 localPosition,
        out Quaternion localRotation)
    {
        localPosition = Vector3.zero;
        localRotation = Quaternion.identity;
        if (weapon == null || parent == null || camera == null)
            return false;

        Vector3 hipAimWorld = parent.TransformPoint(hipLocalPosition + hipLocalRotation * aimLocalInWeapon);
        float eyeRelief = Vector3.Dot(hipAimWorld - camera.position, camera.forward);
        if (eyeRelief < MinEyeRelief || eyeRelief > MaxEyeRelief)
            eyeRelief = DefaultEyeRelief;

        Quaternion worldRotation = Quaternion.LookRotation(camera.forward, camera.up);
        localRotation = Quaternion.Inverse(parent.rotation) * worldRotation;

        Vector3 desiredAimWorld = camera.position + camera.forward * eyeRelief;
        Matrix4x4 aimFromWeapon = Matrix4x4.TRS(Vector3.zero, worldRotation, weapon.localScale);
        Vector3 aimOffsetWorld = aimFromWeapon.MultiplyPoint3x4(aimLocalInWeapon);
        Vector3 weaponWorld = desiredAimWorld - aimOffsetWorld;
        localPosition = parent.InverseTransformPoint(weaponWorld);
        return true;
    }

    /// <summary>Blends hip → centred ADS. Progress 0 keeps hip; 1 is fully centred.</summary>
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

    private static bool TryGetIronSightWorldPoint(Transform gunRoot, out Vector3 worldPoint)
    {
        worldPoint = Vector3.zero;

        // Prefer an explicit rear notch / carry-handle aperture. Skip inactive procedural helpers —
        // AssaultWeaponModel hides "Procedural" when the imported mesh is live, but FindPart still
        // walks inactive children and would otherwise lock onto the wrong (hidden) CarryHandle.
        Transform aperture = FindFirstActiveNamedPart(gunRoot, IronSightPartNames);
        if (aperture != null)
        {
            worldPoint = ApertureWorldPoint(aperture);
            return true;
        }

        // Prefer Body (imported Blender rifles) so stock / magazine / front post do not pull the aim.
        Transform body = FindFirstActiveNamedPart(gunRoot, new[] { "Body" });
        if (body != null)
        {
            worldPoint = ApertureWorldPoint(body);
            return true;
        }

        if (!TryGetActiveMeshBounds(gunRoot, out Bounds bounds))
            return false;

        // Imported rifles without named sight empties: upper rear of the visible mesh
        // (carry-handle / rear-sight height — not the absolute AABB top, which can be a stock tip).
        Vector3 aimLocal = new Vector3(
            bounds.center.x,
            Mathf.Lerp(bounds.center.y, bounds.max.y, 0.98f),
            Mathf.Lerp(bounds.min.z, bounds.max.z, 0.20f));
        worldPoint = gunRoot.TransformPoint(aimLocal);
        return true;
    }

    /// <summary>
    /// World point of the sight notch / peep. Uses the part's local mesh bounds so hip tilt does not
    /// inflate a world AABB and pull the aim into the magazine well.
    /// </summary>
    public static Vector3 ApertureWorldPoint(Transform part)
    {
        if (part == null)
            return Vector3.zero;

        Renderer renderer = part.GetComponent<Renderer>();
        if (renderer == null)
            renderer = part.GetComponentInChildren<Renderer>();
        if (renderer != null && renderer.enabled && renderer.gameObject.activeInHierarchy)
        {
            Bounds b = renderer.localBounds;
            bool body = part.name.IndexOf("Body", System.StringComparison.OrdinalIgnoreCase) >= 0
                || renderer.gameObject.name.IndexOf("Body", System.StringComparison.OrdinalIgnoreCase) >= 0;
            // Named rear sights / carry-handle: peep near the top of that mesh.
            // Body (imported rifles): carry-handle peep is on the local crown at the rear.
            // yFrac 0.88 sat on the receiver roof below the peep — ADS then left the hole
            // above the crosshair. Mesh Read/Write is off on shipped FBX — localBounds only.
            float yFrac = body ? 1f : 0.7f;
            float zFrac = body ? 0.18f : 0.45f;
            // Imported Body AABB centre sits right of the peep hole — sample left toward the aperture.
            float x = body ? b.center.x - b.extents.x * 0.06f : b.center.x;
            Vector3 local = new Vector3(
                x,
                Mathf.Lerp(b.center.y, b.max.y, yFrac),
                Mathf.Lerp(b.min.z, b.max.z, zFrac));
            return renderer.transform.TransformPoint(local);
        }

        return part.position + part.up * 0.01f;
    }

    private static Transform FindFirstActiveNamedPart(Transform gunRoot, string[] names)
    {
        for (int i = 0; i < names.Length; i++)
        {
            Transform part = AttachmentVisuals.FindPart(gunRoot, names[i]);
            if (part != null && part.gameObject.activeInHierarchy)
                return part;
        }

        return null;
    }

    private static bool TryGetActiveMeshBounds(Transform gunRoot, out Bounds bounds)
    {
        bounds = new Bounds();
        if (gunRoot == null)
            return false;

        Renderer[] renderers = gunRoot.GetComponentsInChildren<Renderer>(false);
        bool any = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                continue;
            string n = r.gameObject.name;
            if (n.StartsWith(AttachmentVisuals.PartPrefix, System.StringComparison.Ordinal)
                || n.StartsWith(AttachmentVisuals.GhostPrefix, System.StringComparison.Ordinal)
                || n == AttachmentVisuals.GhostRootName)
                continue;

            if (!any)
            {
                bounds = r.bounds;
                any = true;
            }
            else
                bounds.Encapsulate(r.bounds);
        }

        if (any)
            return true;

        return AttachmentVisuals.TryGetBounds(gunRoot, gunRoot, out bounds);
    }
}