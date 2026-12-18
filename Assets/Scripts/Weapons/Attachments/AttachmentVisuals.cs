using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the little models of the fitted attachments and mounts them on a gun: a suppressor on the muzzle, a red dot
/// sight on top of the receiver and a longer magazine. The same builder dresses the first-person weapon, the
/// third-person gun of players and bots, and the loadout preview, so all of them show the same fit.
/// The parts are small primitives placed relative to the muzzle and the model bounds, so they sit right on any gun model.
/// </summary>
public static class AttachmentVisuals
{
    public const string RootName = "Attachments";
    public const string GhostRootName = "AttachmentGhosts";
    public const string PartPrefix = "Attachment";
    public const string GhostPrefix = "GhostAttachment";
    public const string MagExtensionName = "Attachment_MagExtension";
    public const string FastMagName = "Attachment_FastMag";
    public const string DrumMagName = "Attachment_DrumMag";
    public const string DrumMagRimName = "Attachment_DrumMagRim";
    public const string ArmorPiercingName = "Attachment_APBand";
    public const string SuppressorName = "Attachment_Suppressor";
    public const string CompensatorName = "Attachment_Compensator";
    public const string FlashHiderName = "Attachment_FlashHider";
    public const string MuzzleBrakeName = "Attachment_MuzzleBrake";
    public const string VerticalGripName = "Attachment_VerticalGrip";
    public const string AngledGripName = "Attachment_AngledGrip";
    public const string LongBarrelName = "Attachment_LongBarrel";
    public const string StockName = "Attachment_Stock";
    public const string MuzzleMountName = "MuzzleMount";
    public const string RedDotName = "Attachment_RedDot";
    public const string RedDotGlassName = "RedDotGlass";
    public const string RedDotEmitterName = "RedDotEmitter";
    public const string HoloName = "Attachment_Holographic";
    public const string HoloGlassName = "HoloGlass";
    public const string Scope2xName = "Attachment_Scope2x";
    public const string Scope4xName = "Attachment_Scope4x";
    public const string ScopeGlassName = "ScopeGlass";
    public const string ThermalName = "Attachment_Thermal";
    public const string ThermalGlassName = "ThermalGlass";

    private const WeaponAttachment MuzzleMask = WeaponAttachment.Suppressor | WeaponAttachment.Compensator | WeaponAttachment.FlashHider | WeaponAttachment.MuzzleBrake;
    private const WeaponAttachment OpticMask = WeaponAttachment.RedDot | WeaponAttachment.Holographic | WeaponAttachment.Scope2x | WeaponAttachment.Scope4x | WeaponAttachment.Thermal;
    private const WeaponAttachment ContainerMask = MuzzleMask | OpticMask | WeaponAttachment.VerticalGrip | WeaponAttachment.AngledGrip
        | WeaponAttachment.LongBarrel | WeaponAttachment.Stock;

    /// <summary>Built-in rail / iron-sight parts that sit in the optic sightline and read as camo filling the window.</summary>
    private static readonly string[] BuiltinOpticObstructions =
    {
        "CarryHandle", "FrontSight", "RearSight", "IronSight", "SightLeaf", "Rail"
    };

    private static Material metal;
    private static Material rail;
    private static Material glass;
    private static Material thermalGlass;
    private static Material dot;
    private static Material tape;
    private static Material apBand;
    private static Material fittedGlow;
    private static Material ghostMat;

    /// <summary>
    /// Replaces the attachment models under <paramref name="gunRoot"/> with those of <paramref name="flags"/>. The barrel
    /// axis is taken from <paramref name="muzzle"/> (any transform on the gun; null falls back to the model bounds).
    /// Returns the container of the muzzle and sight parts, or null when nothing is fitted or the gun has no model yet.
    /// </summary>
    public static GameObject Build(Transform gunRoot, Transform muzzle, WeaponConfig config, WeaponAttachment flags, bool useMuzzleAxis = true)
    {
        if (gunRoot == null)
            return null;

        Remove(gunRoot);
        if (flags == WeaponAttachment.None)
        {
            SetBuiltinOpticObstructionsVisible(gunRoot, true);
            return null;
        }

        bool hasBounds = TryGetBounds(gunRoot, gunRoot, out Bounds bounds);
        if (!hasBounds && muzzle == null)
            return null;

        Vector3 muzzlePos;
        Vector3 forward = Vector3.forward;
        if (muzzle != null && muzzle != gunRoot)
        {
            muzzlePos = gunRoot.InverseTransformPoint(muzzle.position);
            Vector3 f = gunRoot.InverseTransformDirection(muzzle.forward);
            if (useMuzzleAxis && f.sqrMagnitude > 0.0001f && Vector3.Dot(f.normalized, Vector3.forward) > 0.6f)
                forward = f.normalized;
        }
        else
        {
            muzzlePos = new Vector3(bounds.center.x, bounds.center.y, bounds.max.z);
        }

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 up = Vector3.Cross(forward, right);

        float rearReach = 0.5f;
        if (hasBounds)
        {
            float min = float.MaxValue;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (i & 4) == 0 ? bounds.min.z : bounds.max.z);
                min = Mathf.Min(min, Vector3.Dot(corner, forward));
            }

            rearReach = Mathf.Clamp(Vector3.Dot(muzzlePos, forward) - min, 0.15f, 1.6f);
        }

        WeaponType type = config != null ? config.weaponType : WeaponType.AssaultRifle;
        GameObject container = null;
        if ((flags & ContainerMask) != 0)
        {
            container = new GameObject(RootName);
            container.transform.SetParent(gunRoot, false);
            container.transform.localPosition = muzzlePos;
            container.transform.localRotation = Quaternion.LookRotation(forward, up);
            container.transform.localScale = Vector3.one;

            Transform muzzleMount = container.transform;
            if ((flags & WeaponAttachment.LongBarrel) != 0)
            {
                float extension = BuildLongBarrel(container.transform, type);
                if ((flags & MuzzleMask) != 0)
                {
                    var mount = new GameObject(MuzzleMountName);
                    mount.transform.SetParent(container.transform, false);
                    mount.transform.localPosition = new Vector3(0f, 0f, extension);
                    muzzleMount = mount.transform;
                }
            }

            if ((flags & WeaponAttachment.Suppressor) != 0)
                BuildSuppressor(muzzleMount, type);
            if ((flags & WeaponAttachment.Compensator) != 0)
                BuildCompensator(muzzleMount, type);
            if ((flags & WeaponAttachment.FlashHider) != 0)
                BuildFlashHider(muzzleMount, type);
            if ((flags & WeaponAttachment.MuzzleBrake) != 0)
                BuildMuzzleBrake(muzzleMount, type);
            if ((flags & WeaponAttachment.VerticalGrip) != 0)
                BuildVerticalGrip(container.transform, type, rearReach);
            if ((flags & WeaponAttachment.AngledGrip) != 0)
                BuildAngledGrip(container.transform, type, rearReach);
            if ((flags & WeaponAttachment.Stock) != 0)
                BuildStock(container.transform, type, rearReach);
            if ((flags & WeaponAttachment.RedDot) != 0)
                BuildRedDot(container.transform, type, rearReach);
            if ((flags & WeaponAttachment.Holographic) != 0)
                BuildHolographic(container.transform, type, rearReach);
            if ((flags & WeaponAttachment.Scope2x) != 0)
                BuildMagnifiedScope(container.transform, type, rearReach, Scope2xName, 0.9f);
            if ((flags & WeaponAttachment.Scope4x) != 0)
                BuildMagnifiedScope(container.transform, type, rearReach, Scope4xName, 1.15f);
            if ((flags & WeaponAttachment.Thermal) != 0)
                BuildThermal(container.transform, type, rearReach);
        }

        if ((flags & WeaponAttachment.ExtendedMag) != 0)
            BuildMagBlock(gunRoot, MagExtensionName, 0.4f, 1.05f, Metal());
        if ((flags & WeaponAttachment.DrumMag) != 0)
            BuildDrumMag(gunRoot);
        if ((flags & WeaponAttachment.FastMag) != 0)
            BuildMagTint(gunRoot, FastMagName, Tape(), 1.035f);
        if ((flags & WeaponAttachment.ArmorPiercing) != 0)
            BuildMagTint(gunRoot, ArmorPiercingName, ApBand(), 1.06f);

        // Fitted optics need a clear aperture — hide the procedural iron sights / top rail that would
        // otherwise sit in the head-on ADS picture as camo-filled blocks.
        SetBuiltinOpticObstructionsVisible(gunRoot, (flags & OpticMask) == 0);

        SetLayer(gunRoot, gunRoot.gameObject.layer);
        return container;
    }

    /// <summary>
    /// Loadout preview: solid fitted parts (bright) plus translucent ghost markers for empty slots so equipped vs removed is obvious.
    /// </summary>
    public static GameObject BuildPreview(Transform gunRoot, Transform muzzle, WeaponConfig config, WeaponAttachment fitted)
    {
        GameObject container = Build(gunRoot, muzzle, config, fitted);
        RestylePreview(gunRoot, muzzle, config, fitted);
        SetLayer(gunRoot, gunRoot.gameObject.layer);
        return container;
    }

    /// <summary>
    /// Re-applies green fitted glow and red empty ghosts after a skin refresh (skins otherwise paint over them).
    /// </summary>
    public static void RestylePreview(Transform gunRoot, Transform muzzle, WeaponConfig config, WeaponAttachment fitted)
    {
        HighlightFitted(gunRoot);
        BuildGhostMarkers(gunRoot, muzzle, config, fitted);
    }

    /// <summary>Brightens fitted attachment meshes so they read clearly against the gun body.</summary>
    public static void HighlightFitted(Transform gunRoot)
    {
        if (gunRoot == null)
            return;
        Renderer[] renderers = gunRoot.GetComponentsInChildren<Renderer>(true);
        Material glow = FittedGlow();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || r.transform == gunRoot)
                continue;
            string n = r.gameObject.name;
            if (!n.StartsWith(PartPrefix, System.StringComparison.Ordinal) && n != RootName)
                continue;
            if (n.StartsWith(GhostPrefix, System.StringComparison.Ordinal))
                continue;
            r.sharedMaterial = glow;
        }
    }

    private static void BuildGhostMarkers(Transform gunRoot, Transform muzzle, WeaponConfig config, WeaponAttachment fitted)
    {
        Transform existing = gunRoot.Find(GhostRootName);
        if (existing != null)
        {
            if (Application.isPlaying)
                Object.Destroy(existing.gameObject);
            else
                Object.DestroyImmediate(existing.gameObject);
        }

        List<WeaponAttachment> allowed = WeaponAttachments.AllowedFor(config);
        if (allowed == null || allowed.Count == 0)
            return;

        bool hasBounds = TryGetBounds(gunRoot, gunRoot, out Bounds bounds);
        Vector3 muzzlePos = muzzle != null && muzzle != gunRoot
            ? gunRoot.InverseTransformPoint(muzzle.position)
            : (hasBounds ? new Vector3(bounds.center.x, bounds.center.y, bounds.max.z) : Vector3.forward * 0.35f);

        var ghosts = new GameObject(GhostRootName);
        ghosts.transform.SetParent(gunRoot, false);
        ghosts.transform.localPosition = Vector3.zero;
        ghosts.transform.localRotation = Quaternion.identity;

        Material ghost = Ghost();
        for (int i = 0; i < allowed.Count; i++)
        {
            WeaponAttachment kind = allowed[i];
            if ((fitted & kind) != 0)
                continue;

            Vector3 local;
            Vector3 size;
            if ((kind & MuzzleMask) != 0)
            {
                local = muzzlePos + Vector3.forward * 0.08f;
                size = new Vector3(0.05f, 0.05f, 0.16f);
            }
            else if ((kind & OpticMask) != 0)
            {
                local = hasBounds
                    ? new Vector3(bounds.center.x, bounds.max.y + 0.04f, bounds.center.z + bounds.extents.z * 0.15f)
                    : muzzlePos + Vector3.up * 0.08f - Vector3.forward * 0.12f;
                size = new Vector3(0.06f, 0.05f, 0.1f);
            }
            else if (kind == WeaponAttachment.VerticalGrip || kind == WeaponAttachment.AngledGrip)
            {
                local = hasBounds
                    ? new Vector3(bounds.center.x, bounds.min.y - 0.03f, bounds.center.z)
                    : muzzlePos + Vector3.up * -0.1f - Vector3.forward * 0.2f;
                size = new Vector3(0.04f, 0.1f, 0.04f);
            }
            else if (kind == WeaponAttachment.Stock)
            {
                local = hasBounds
                    ? new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - 0.05f)
                    : Vector3.back * 0.25f;
                size = new Vector3(0.05f, 0.08f, 0.14f);
            }
            else
            {
                // Mag / ammo slot under the receiver.
                local = hasBounds
                    ? new Vector3(bounds.center.x, bounds.min.y - 0.02f, bounds.center.z - bounds.extents.z * 0.1f)
                    : Vector3.up * -0.08f;
                size = new Vector3(0.05f, 0.1f, 0.05f);
            }

            AddCube(ghosts.transform, GhostPrefix + "_" + kind, size, local, ghost);
        }
    }

    /// <summary>Shows or hides built-in parts that occlude a fitted optic when aiming head-on.</summary>
    public static void SetBuiltinOpticObstructionsVisible(Transform gunRoot, bool visible)
    {
        if (gunRoot == null)
            return;

        for (int i = 0; i < BuiltinOpticObstructions.Length; i++)
        {
            Transform part = FindDescendant(gunRoot, BuiltinOpticObstructions[i]);
            if (part == null || IsPart(part, gunRoot))
                continue;
            part.gameObject.SetActive(visible);
        }
    }

    /// <summary>Removes every attachment model under <paramref name="gunRoot"/>.</summary>
    public static void Remove(Transform gunRoot)
    {
        if (gunRoot == null)
            return;

        SetBuiltinOpticObstructionsVisible(gunRoot, true);

        Transform ghosts = gunRoot.Find(GhostRootName);
        if (ghosts != null)
        {
            ghosts.SetParent(null, false);
            if (Application.isPlaying)
                Object.Destroy(ghosts.gameObject);
            else
                Object.DestroyImmediate(ghosts.gameObject);
        }

        var found = new List<GameObject>(4);
        CollectParts(gunRoot, found);
        for (int i = 0; i < found.Count; i++)
        {
            found[i].transform.SetParent(null, false);
            if (Application.isPlaying)
                Object.Destroy(found[i]);
            else
                Object.DestroyImmediate(found[i]);
        }
    }

    public static Transform FindPart(Transform gunRoot, string partName)
    {
        return gunRoot != null ? FindDescendant(gunRoot, partName) : null;
    }

    private static void CollectParts(Transform parent, List<GameObject> found)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name.StartsWith(PartPrefix))
                found.Add(child.gameObject);
            else
                CollectParts(child, found);
        }
    }

    private static void BuildSuppressor(Transform container, WeaponType type)
    {
        float length = 0.22f;
        float radius = 0.022f;
        switch (type)
        {
            case WeaponType.Pistol:
                length = 0.16f;
                radius = 0.018f;
                break;
            case WeaponType.SMG:
                length = 0.2f;
                break;
            case WeaponType.Sniper:
                length = 0.28f;
                radius = 0.024f;
                break;
        }

        var suppressor = new GameObject(SuppressorName);
        suppressor.transform.SetParent(container, false);
        suppressor.transform.localPosition = Vector3.zero;

        AddCylinder(suppressor.transform, "Can", radius, length, new Vector3(0f, 0f, length * 0.5f - 0.012f), Metal());
        AddCylinder(suppressor.transform, "RearCollar", radius * 1.18f, 0.018f, new Vector3(0f, 0f, 0.004f), Rail());
        AddCylinder(suppressor.transform, "FrontCap", radius * 1.1f, 0.012f, new Vector3(0f, 0f, length - 0.018f), Rail());
    }

    private static float MuzzleRadius(WeaponType type)
    {
        return type == WeaponType.Pistol ? 0.011f : type == WeaponType.Sniper ? 0.015f : 0.013f;
    }

    private static void BuildCompensator(Transform container, WeaponType type)
    {
        float radius = MuzzleRadius(type);
        float length = 0.065f;
        var device = new GameObject(CompensatorName);
        device.transform.SetParent(container, false);
        device.transform.localPosition = Vector3.zero;

        AddCylinder(device.transform, "Body", radius * 1.15f, length, new Vector3(0f, 0f, length * 0.5f - 0.006f), Metal());
        AddCylinder(device.transform, "RearCollar", radius * 1.3f, 0.012f, new Vector3(0f, 0f, 0.002f), Rail());
        AddCube(device.transform, "PortTop", new Vector3(radius * 0.7f, radius * 0.5f, 0.032f), new Vector3(0f, radius * 1.18f, length * 0.55f), Rail());
        AddCube(device.transform, "FinLeft", new Vector3(radius * 0.4f, radius * 1.6f, 0.04f), new Vector3(-radius * 1.2f, 0f, length * 0.55f), Rail());
        AddCube(device.transform, "FinRight", new Vector3(radius * 0.4f, radius * 1.6f, 0.04f), new Vector3(radius * 1.2f, 0f, length * 0.55f), Rail());
    }

    private static void BuildFlashHider(Transform container, WeaponType type)
    {
        float radius = MuzzleRadius(type);
        float length = 0.08f;
        var device = new GameObject(FlashHiderName);
        device.transform.SetParent(container, false);
        device.transform.localPosition = Vector3.zero;

        AddCylinder(device.transform, "Collar", radius * 1.1f, 0.026f, new Vector3(0f, 0f, 0.006f), Rail());
        AddCylinder(device.transform, "FrontRing", radius * 1.12f, 0.01f, new Vector3(0f, 0f, length - 0.01f), Metal());
        for (int i = 0; i < 4; i++)
        {
            float angle = i * 90f * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius * 1.0f;
            GameObject prong = AddCube(device.transform, "Prong" + i, new Vector3(radius * 0.55f, radius * 0.55f, length - 0.02f), new Vector3(offset.x, offset.y, (length - 0.02f) * 0.5f + 0.02f), Metal());
            prong.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
        }
    }

    private static void BuildMuzzleBrake(Transform container, WeaponType type)
    {
        float radius = MuzzleRadius(type);
        float length = 0.085f;
        var device = new GameObject(MuzzleBrakeName);
        device.transform.SetParent(container, false);
        device.transform.localPosition = Vector3.zero;

        AddCylinder(device.transform, "Body", radius * 1.25f, length, new Vector3(0f, 0f, length * 0.5f - 0.006f), Metal());
        AddCylinder(device.transform, "RearCollar", radius * 1.5f, 0.012f, new Vector3(0f, 0f, 0.002f), Rail());
        AddCube(device.transform, "BaffleLeft", new Vector3(radius * 0.45f, radius * 2.1f, length * 0.6f), new Vector3(-radius * 1.35f, 0f, length * 0.55f), Rail());
        AddCube(device.transform, "BaffleRight", new Vector3(radius * 0.45f, radius * 2.1f, length * 0.6f), new Vector3(radius * 1.35f, 0f, length * 0.55f), Rail());
        AddCube(device.transform, "BaffleTop", new Vector3(radius * 2.1f, radius * 0.45f, length * 0.6f), new Vector3(0f, radius * 1.35f, length * 0.55f), Rail());
    }
    private static void BuildRedDot(Transform container, WeaponType type, float rearReach)
    {
        float scale = type == WeaponType.Pistol ? 0.8f : 1f;
        float railHeight = type == WeaponType.SMG ? 0.04f : type == WeaponType.Pistol ? 0.03f : 0.036f;
        float fraction = type == WeaponType.Pistol ? 0.42f : type == WeaponType.Shotgun ? 0.5f : 0.55f;
        float z = -rearReach * fraction;

        var sight = new GameObject(RedDotName);
        sight.transform.SetParent(container, false);
        sight.transform.localPosition = new Vector3(0f, railHeight, z);
        sight.transform.localScale = Vector3.one * scale;

        AddCube(sight.transform, "Base", new Vector3(0.034f, 0.008f, 0.075f), new Vector3(0f, 0.004f, 0f), Rail());
        AddCube(sight.transform, "WallLeft", new Vector3(0.006f, 0.032f, 0.06f), new Vector3(-0.014f, 0.024f, 0f), Metal());
        AddCube(sight.transform, "WallRight", new Vector3(0.006f, 0.032f, 0.06f), new Vector3(0.014f, 0.024f, 0f), Metal());
        AddCube(sight.transform, "Roof", new Vector3(0.034f, 0.006f, 0.06f), new Vector3(0f, 0.043f, 0f), Metal());
        // Glass transform stays for ADS alignment / skin exclusion; mesh stays off so the aperture is open air
        // (the OnGUI reticle carries the aim point). A visible lens plate read as camo-filled when head-on.
        GameObject redDotGlass = AddCube(sight.transform, RedDotGlassName, new Vector3(0.022f, 0.026f, 0.002f), new Vector3(0f, 0.024f, 0.02f), Glass());
        Renderer redDotGlassRenderer = redDotGlass.GetComponent<Renderer>();
        redDotGlassRenderer.enabled = false;
        redDotGlassRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        GameObject emitter = AddCube(sight.transform, RedDotEmitterName, new Vector3(0.0045f, 0.0045f, 0.0045f), new Vector3(0f, 0.024f, 0.014f), Dot());
        emitter.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void BuildHolographic(Transform container, WeaponType type, float rearReach)
    {
        float scale = type == WeaponType.Pistol ? 0.85f : 1.05f;
        float railHeight = type == WeaponType.SMG ? 0.04f : type == WeaponType.Pistol ? 0.03f : 0.036f;
        float fraction = type == WeaponType.Pistol ? 0.42f : type == WeaponType.Shotgun ? 0.5f : 0.55f;
        float z = -rearReach * fraction;

        var sight = new GameObject(HoloName);
        sight.transform.SetParent(container, false);
        sight.transform.localPosition = new Vector3(0f, railHeight, z);
        sight.transform.localScale = Vector3.one * scale;

        AddCube(sight.transform, "Base", new Vector3(0.046f, 0.01f, 0.07f), new Vector3(0f, 0.005f, 0f), Rail());
        // Hollow window frame — a solid cube here filled the aperture with camo when aiming head-on.
        AddCube(sight.transform, "FrameLeft", new Vector3(0.006f, 0.044f, 0.014f), new Vector3(-0.023f, 0.034f, 0.01f), Metal());
        AddCube(sight.transform, "FrameRight", new Vector3(0.006f, 0.044f, 0.014f), new Vector3(0.023f, 0.034f, 0.01f), Metal());
        AddCube(sight.transform, "FrameTop", new Vector3(0.052f, 0.006f, 0.014f), new Vector3(0f, 0.053f, 0.01f), Metal());
        AddCube(sight.transform, "FrameBottom", new Vector3(0.052f, 0.006f, 0.014f), new Vector3(0f, 0.015f, 0.01f), Metal());
        GameObject holoGlass = AddCube(sight.transform, HoloGlassName, new Vector3(0.04f, 0.036f, 0.002f), new Vector3(0f, 0.034f, 0.016f), Glass());
        Renderer holoGlassRenderer = holoGlass.GetComponent<Renderer>();
        holoGlassRenderer.enabled = false;
        holoGlassRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void BuildMagnifiedScope(Transform container, WeaponType type, float rearReach, string name, float lengthScale)
    {
        float railHeight = type == WeaponType.SMG ? 0.042f : 0.038f;
        float fraction = 0.52f;
        float z = -rearReach * fraction;
        float length = 0.11f * lengthScale;

        var sight = new GameObject(name);
        sight.transform.SetParent(container, false);
        sight.transform.localPosition = new Vector3(0f, railHeight, z);

        AddCube(sight.transform, "Mount", new Vector3(0.03f, 0.012f, length * 0.7f), new Vector3(0f, 0.006f, 0f), Rail());
        AddCylinder(sight.transform, "Tube", 0.016f * lengthScale, length, new Vector3(0f, 0.028f, 0f), Metal());
        AddCylinder(sight.transform, "Eyepiece", 0.02f * lengthScale, 0.02f, new Vector3(0f, 0.028f, -length * 0.42f), Rail());
        AddCylinder(sight.transform, "Objective", 0.022f * lengthScale, 0.018f, new Vector3(0f, 0.028f, length * 0.42f), Rail());
        AddCube(sight.transform, ScopeGlassName, new Vector3(0.018f * lengthScale, 0.018f * lengthScale, 0.002f), new Vector3(0f, 0.028f, length * 0.5f), Glass());
    }

    private static void BuildThermal(Transform container, WeaponType type, float rearReach)
    {
        float railHeight = type == WeaponType.SMG ? 0.04f : type == WeaponType.Pistol ? 0.03f : 0.036f;
        float fraction = type == WeaponType.Pistol ? 0.42f : 0.55f;
        float z = -rearReach * fraction;

        var sight = new GameObject(ThermalName);
        sight.transform.SetParent(container, false);
        sight.transform.localPosition = new Vector3(0f, railHeight, z);

        AddCube(sight.transform, "Base", new Vector3(0.04f, 0.01f, 0.08f), new Vector3(0f, 0.005f, 0f), Rail());
        AddCube(sight.transform, "Body", new Vector3(0.05f, 0.04f, 0.07f), new Vector3(0f, 0.03f, 0f), Metal());
        AddCube(sight.transform, "LensHood", new Vector3(0.036f, 0.036f, 0.02f), new Vector3(0f, 0.03f, 0.04f), Rail());
        AddCube(sight.transform, ThermalGlassName, new Vector3(0.028f, 0.028f, 0.002f), new Vector3(0f, 0.03f, 0.05f), ThermalGlass());
    }

    private static Transform BuildGripMount(Transform container, string name, WeaponType type, float rearReach)
    {
        float fraction = type == WeaponType.SMG ? 0.3f : type == WeaponType.Sniper ? 0.3f : 0.27f;
        var grip = new GameObject(name);
        grip.transform.SetParent(container, false);
        grip.transform.localPosition = new Vector3(0f, -0.019f, -rearReach * fraction);
        AddCube(grip.transform, "Mount", new Vector3(0.032f, 0.012f, 0.05f), new Vector3(0f, -0.004f, 0f), Rail());
        return grip.transform;
    }

    private static void BuildVerticalGrip(Transform container, WeaponType type, float rearReach)
    {
        Transform grip = BuildGripMount(container, VerticalGripName, type, rearReach);
        AddPrimitive(PrimitiveType.Cylinder, grip, "Handle", new Vector3(0.034f, 0.047f, 0.034f), new Vector3(0f, -0.058f, 0f), Quaternion.identity, Metal());
        AddPrimitive(PrimitiveType.Cylinder, grip, "Cap", new Vector3(0.04f, 0.004f, 0.04f), new Vector3(0f, -0.108f, 0f), Quaternion.identity, Rail());
    }

    private static void BuildAngledGrip(Transform container, WeaponType type, float rearReach)
    {
        Transform grip = BuildGripMount(container, AngledGripName, type, rearReach);
        const float tilt = 35f;
        float half = 0.0425f;
        Vector3 center = new Vector3(0f, -0.004f - Mathf.Cos(tilt * Mathf.Deg2Rad) * half, Mathf.Sin(tilt * Mathf.Deg2Rad) * half);
        AddPrimitive(PrimitiveType.Cube, grip, "Handle", new Vector3(0.028f, 0.085f, 0.034f), center, Quaternion.Euler(-tilt, 0f, 0f), Metal());
        Vector3 end = new Vector3(0f, -0.004f - Mathf.Cos(tilt * Mathf.Deg2Rad) * half * 2f, Mathf.Sin(tilt * Mathf.Deg2Rad) * half * 2f);
        AddPrimitive(PrimitiveType.Cube, grip, "Cap", new Vector3(0.032f, 0.006f, 0.038f), end, Quaternion.Euler(-tilt, 0f, 0f), Rail());
    }

    /// <summary>A barrel extension ahead of the muzzle; returns its length so the muzzle devices can ride on its end.</summary>
    private static float BuildLongBarrel(Transform container, WeaponType type)
    {
        float length = type == WeaponType.Sniper ? 0.18f : type == WeaponType.SMG ? 0.11f : type == WeaponType.Shotgun ? 0.1f : 0.14f;
        float radius = MuzzleRadius(type) * 0.75f;
        var barrel = new GameObject(LongBarrelName);
        barrel.transform.SetParent(container, false);
        barrel.transform.localPosition = Vector3.zero;
        AddCylinder(barrel.transform, "Tube", radius, length + 0.02f, new Vector3(0f, 0f, length * 0.5f - 0.01f), Metal());
        AddCylinder(barrel.transform, "BaseCollar", radius * 1.7f, 0.034f, new Vector3(0f, 0f, 0.012f), Rail());
        AddCylinder(barrel.transform, "MidRing", radius * 1.35f, 0.012f, new Vector3(0f, 0f, length * 0.55f), Rail());
        return length;
    }

    private static void BuildStock(Transform container, WeaponType type, float rearReach)
    {
        var stock = new GameObject(StockName);
        stock.transform.SetParent(container, false);
        stock.transform.localPosition = new Vector3(0f, 0f, -rearReach);
        float height = type == WeaponType.Sniper ? 0.12f : 0.1f;
        AddCube(stock.transform, "ButtPad", new Vector3(0.04f, height, 0.014f), new Vector3(0f, 0.008f - height * 0.5f, -0.002f), Rail());
        AddCube(stock.transform, "CheekRiser", new Vector3(0.03f, 0.014f, 0.09f), new Vector3(0f, 0.015f, 0.075f), Metal());
    }

    private static bool TryMagFrame(Transform gunRoot, out Transform magazine, out Bounds local, out int axis, out float sign)
    {
        axis = 0;
        sign = 1f;
        magazine = FindDescendant(gunRoot, "Magazine");
        local = default;
        if (magazine == null || !TryGetBounds(magazine, magazine, out local))
            return false;

        Vector3 down = gunRoot.TransformDirection(Vector3.down).normalized;
        float best = 0f;
        for (int a = 0; a < 3; a++)
        {
            Vector3 axisWorld = magazine.TransformDirection(a == 0 ? Vector3.right : a == 1 ? Vector3.up : Vector3.forward).normalized;
            float d = Vector3.Dot(axisWorld, down);
            if (Mathf.Abs(d) > Mathf.Abs(best))
            {
                best = d;
                axis = a;
            }
        }

        sign = best >= 0f ? 1f : -1f;
        return true;
    }

    /// <summary>A block fitted under the magazine's lower end, <paramref name="lengthFactor"/> of the magazine's length long and <paramref name="widthScale"/> as wide.</summary>
    private static void BuildMagBlock(Transform gunRoot, string name, float lengthFactor, float widthScale, Material material, float inset = 0f)
    {
        if (!TryMagFrame(gunRoot, out Transform magazine, out Bounds local, out int axis, out float sign))
            return;

        float extension = local.size[axis] * lengthFactor;
        float overlap = extension * 0.15f;
        Vector3 center = local.center;
        center[axis] += sign * (local.extents[axis] + extension * 0.5f - overlap - inset * local.size[axis]);
        Vector3 size = local.size * widthScale;
        size[axis] = extension;

        GameObject part = AddCube(magazine, name, size, center, material);
        part.transform.localRotation = Quaternion.identity;
    }

    /// <summary>A coloured shell that hugs the magazine's own mesh (a copy a little larger than it), so the fitted magazine or ammo reads from a distance.</summary>
    private static void BuildMagTint(Transform gunRoot, string name, Material material, float grow)
    {
        Transform magazine = FindDescendant(gunRoot, "Magazine");
        if (magazine == null)
            return;

        MeshFilter[] filters = magazine.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            MeshFilter source = filters[i];
            if (source.sharedMesh == null || IsPart(source.transform, magazine) || source.GetComponent<MeshRenderer>() == null)
                continue;

            var shell = new GameObject(name);
            shell.transform.SetParent(source.transform.parent, false);
            Vector3 scale = source.transform.localScale;
            Vector3 center = source.sharedMesh.bounds.center;
            shell.transform.localRotation = source.transform.localRotation;
            shell.transform.localScale = scale * grow;
            shell.transform.localPosition = source.transform.localPosition - source.transform.localRotation * Vector3.Scale(scale, center) * (grow - 1f);
            shell.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            MeshRenderer renderer = shell.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    /// <summary>A round drum under the magazine, axis across the gun, riding on the magazine so it moves with it when reloading.</summary>
    private static void BuildDrumMag(Transform gunRoot)
    {
        Transform magazine = FindDescendant(gunRoot, "Magazine");
        if (magazine == null || !TryGetBounds(gunRoot, magazine, out Bounds b))
            return;

        float radius = Mathf.Clamp(Mathf.Max(b.size.z * 1.1f, b.size.y * 0.4f), 0.04f, 0.14f);
        float width = Mathf.Max(b.size.x * 1.6f, radius * 0.9f);
        Vector3 center = new Vector3(b.center.x, b.min.y - radius * 0.35f, b.center.z);
        Vector3 worldCenter = gunRoot.TransformPoint(center);
        Quaternion worldRotation = gunRoot.rotation * Quaternion.Euler(0f, 0f, 90f);

        Vector3 scale = magazine.lossyScale;
        bool uniform = Mathf.Abs(scale.x - scale.y) < 0.001f && Mathf.Abs(scale.y - scale.z) < 0.001f && scale.x > 0f;
        Transform parent = uniform ? magazine : gunRoot;
        float parentScale = uniform ? scale.x : 1f / Mathf.Max(0.0001f, gunRoot.lossyScale.x);
        Quaternion localRotation = Quaternion.Inverse(parent.rotation) * worldRotation;
        Vector3 localCenter = parent.InverseTransformPoint(worldCenter);
        float k = uniform ? 1f / scale.x : parentScale;
        float worldUnit = gunRoot.lossyScale.x;

        GameObject drum = AddPrimitive(PrimitiveType.Cylinder, parent, DrumMagName, new Vector3(2f * radius, width * 0.5f, 2f * radius) * worldUnit * k, localCenter, localRotation, Metal());
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 rimWorld = gunRoot.TransformPoint(center + new Vector3(side * width * 0.5f, 0f, 0f));
            AddPrimitive(PrimitiveType.Cylinder, parent, DrumMagRimName, new Vector3(2.12f * radius, width * 0.07f, 2.12f * radius) * worldUnit * k, parent.InverseTransformPoint(rimWorld), localRotation, Rail());
        }

        drum.transform.localRotation = localRotation;
    }

    private static GameObject AddCube(Transform parent, string name, Vector3 size, Vector3 localPosition, Material material)
    {
        return AddPrimitive(PrimitiveType.Cube, parent, name, size, localPosition, Quaternion.identity, material);
    }

    private static GameObject AddCylinder(Transform parent, string name, float radius, float length, Vector3 localPosition, Material material)
    {
        return AddPrimitive(PrimitiveType.Cylinder, parent, name, new Vector3(radius * 2f, length * 0.5f, radius * 2f), localPosition, Quaternion.Euler(90f, 0f, 0f), material);
    }

    private static GameObject AddPrimitive(PrimitiveType type, Transform parent, string name, Vector3 scale, Vector3 localPosition, Quaternion rotation, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        Collider collider = go.GetComponent<Collider>();
        if (collider != null)
        {
            if (Application.isPlaying)
                Object.Destroy(collider);
            else
                Object.DestroyImmediate(collider);
        }

        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = rotation;
        go.transform.localScale = scale;
        var renderer = go.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return go;
    }

    private static Material FittedGlow()
    {
        return fittedGlow != null
            ? fittedGlow
            : fittedGlow = MakeMaterial("AttachmentFitted", "Standard", new Color(0.25f, 0.95f, 0.55f), 0.2f, 0.65f);
    }

    private static Material Ghost()
    {
        if (ghostMat != null)
            return ghostMat;
        ghostMat = MakeMaterial("AttachmentGhost", "Sprites/Default", new Color(1f, 0.45f, 0.35f, 0.35f), 0f, 0f);
        return ghostMat;
    }

    private static Material Metal()
    {
        return metal != null ? metal : metal = MakeMaterial("AttachmentMetal", "Standard", new Color(0.075f, 0.078f, 0.085f), 0.55f, 0.55f);
    }

    private static Material Rail()
    {
        return rail != null ? rail : rail = MakeMaterial("AttachmentRail", "Standard", new Color(0.16f, 0.16f, 0.17f), 0.45f, 0.4f);
    }

    private static Material Tape()
    {
        return tape != null ? tape : tape = MakeMaterial("AttachmentTape", "Standard", new Color(0.95f, 0.45f, 0.08f), 0f, 0.25f);
    }

    private static Material ApBand()
    {
        return apBand != null ? apBand : apBand = MakeMaterial("AttachmentApBand", "Standard", new Color(0.78f, 0.1f, 0.08f), 0.2f, 0.35f);
    }

    private static Material Glass()
    {
        if (glass != null)
            return glass;

        // Very light tint only — head-on ADS must read the scene through the aperture, not a milky plate.
        // Sprites/Default stays additive-transparent; ScopeGlass premul can look filled when the optic is close.
        return glass = MakeMaterial("AttachmentGlass", "Sprites/Default", new Color(0.65f, 0.9f, 1f, 0.08f), 0f, 0f);
    }

    private static Material ThermalGlass()
    {
        return thermalGlass != null ? thermalGlass : thermalGlass = MakeMaterial("AttachmentThermalGlass", "Sprites/Default", new Color(0.2f, 1f, 0.35f, 0.45f), 0f, 0f);
    }

    private static Material Dot()
    {
        return dot != null ? dot : dot = MakeMaterial("AttachmentDot", "Sprites/Default", new Color(1f, 0.1f, 0.06f, 1f), 0f, 0f);
    }

    private static Material MakeMaterial(string name, string shaderName, Color color, float metallic, float smoothness)
    {
        Shader shader = Shader.Find(shaderName) ?? Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
        var material = new Material(shader) { name = name, color = color, hideFlags = HideFlags.HideAndDontSave };
        if (material.HasProperty("_Metallic"))
            material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Glossiness"))
            material.SetFloat("_Glossiness", smoothness);
        return material;
    }

    /// <summary>Bounds of every mesh under <paramref name="within"/> in the space of <paramref name="space"/>, ignoring attachment parts.</summary>
    public static bool TryGetBounds(Transform space, Transform within, out Bounds bounds)
    {
        bounds = new Bounds(Vector3.zero, Vector3.zero);
        bool any = false;
        Matrix4x4 toSpace = space.worldToLocalMatrix;

        MeshFilter[] filters = within.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filters.Length; i++)
        {
            if (filters[i].sharedMesh == null || IsPart(filters[i].transform, within))
                continue;
            Encapsulate(ref bounds, ref any, filters[i].sharedMesh.bounds, toSpace * filters[i].transform.localToWorldMatrix);
        }

        SkinnedMeshRenderer[] skinned = within.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < skinned.Length; i++)
        {
            if (skinned[i].sharedMesh == null || IsPart(skinned[i].transform, within))
                continue;
            Encapsulate(ref bounds, ref any, skinned[i].sharedMesh.bounds, toSpace * skinned[i].transform.localToWorldMatrix);
        }

        return any;
    }

    private static bool IsPart(Transform t, Transform stop)
    {
        while (t != null && t != stop)
        {
            if (t.name.StartsWith(PartPrefix))
                return true;
            t = t.parent;
        }

        return false;
    }

    private static void Encapsulate(ref Bounds bounds, ref bool any, Bounds meshBounds, Matrix4x4 matrix)
    {
        for (int corner = 0; corner < 8; corner++)
        {
            Vector3 point = matrix.MultiplyPoint3x4(new Vector3(
                (corner & 1) == 0 ? meshBounds.min.x : meshBounds.max.x,
                (corner & 2) == 0 ? meshBounds.min.y : meshBounds.max.y,
                (corner & 4) == 0 ? meshBounds.min.z : meshBounds.max.z));
            if (!any)
            {
                bounds = new Bounds(point, Vector3.zero);
                any = true;
            }
            else
            {
                bounds.Encapsulate(point);
            }
        }
    }

    private static void SetLayer(Transform root, int layer)
    {
        var parts = new List<GameObject>(4);
        CollectParts(root, parts);
        for (int i = 0; i < parts.Count; i++)
            SetLayerRecursive(parts[i].transform, layer);
    }

    private static void SetLayerRecursive(Transform t, int layer)
    {
        t.gameObject.layer = layer;
        for (int i = 0; i < t.childCount; i++)
            SetLayerRecursive(t.GetChild(i), layer);
    }

    private static Transform FindDescendant(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == name)
                return child;
            Transform nested = FindDescendant(child, name);
            if (nested != null)
                return nested;
        }

        return null;
    }
}
