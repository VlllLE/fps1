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

        ResolveMountFrame(gunRoot, muzzle, hasBounds, bounds, useMuzzleAxis,
            out Vector3 muzzlePos, out Vector3 forward, out Vector3 up, out float rearReach);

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

    public static GameObject BuildPreview(Transform gunRoot, Transform muzzle, WeaponConfig config, WeaponAttachment fitted, bool showEmptySlotGhosts = true)
    {
        GameObject container = Build(gunRoot, muzzle, config, fitted);
        RestylePreview(gunRoot, muzzle, config, fitted, showEmptySlotGhosts);
        SetLayer(gunRoot, gunRoot.gameObject.layer);
        return container;
    }

    /// <summary>
    /// Re-applies green fitted glow and (optionally) red empty ghosts after a skin refresh.
    /// Class Edit passes ghosts on; Camo Edit leaves them off so the page stays camo-only.
    /// </summary>
    public static void RestylePreview(Transform gunRoot, Transform muzzle, WeaponConfig config, WeaponAttachment fitted, bool showEmptySlotGhosts = true)
    {
        if (showEmptySlotGhosts)
        {
            HighlightFitted(gunRoot);
            BuildGhostMarkers(gunRoot, muzzle, config, fitted);
        }
        else
        {
            DestroyAllGhosts(gunRoot);
        }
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
            if (IsUnderGhost(r.transform, gunRoot))
                continue;
            if (!IsUnderFittedPart(r.transform, gunRoot))
                continue;
            r.sharedMaterial = glow;
        }
    }

    private static bool IsUnderGhost(Transform t, Transform gunRoot)
    {
        while (t != null && t != gunRoot)
        {
            if (t.name == GhostRootName || t.name.StartsWith(GhostPrefix, System.StringComparison.Ordinal))
                return true;
            t = t.parent;
        }

        return false;
    }

    private static bool IsUnderFittedPart(Transform t, Transform gunRoot)
    {
        while (t != null && t != gunRoot)
        {
            string n = t.name;
            if (n.StartsWith(PartPrefix, System.StringComparison.Ordinal) || n == RootName)
                return true;
            t = t.parent;
        }

        return false;
    }

    /// <summary>
    /// One red ghost per empty slot, parented on the same mount frame (and local offsets) the
    /// fitted Build* helpers use — not floating AABB offsets above the rail / beside the muzzle.
    /// </summary>
    private static void BuildGhostMarkers(Transform gunRoot, Transform muzzle, WeaponConfig config, WeaponAttachment fitted)
    {
        DestroyAllGhosts(gunRoot);

        List<WeaponAttachment> allowed = WeaponAttachments.AllowedFor(config);
        if (allowed == null || allowed.Count == 0)
            return;

        WeaponType type = config != null ? config.weaponType : WeaponType.AssaultRifle;

        // Parent empty markers on the live Attachments mount whenever Build() already created it —
        // that is the exact transform the green suppressor uses.
        Transform mount;
        float rearReach;
        Transform attachments = gunRoot.Find(RootName);
        if (attachments != null)
        {
            mount = attachments;
            bool hasBounds = TryGetGunMeshBounds(gunRoot, out Bounds gunBounds);
            Vector3 forward = attachments.localRotation * Vector3.forward;
            rearReach = 0.5f;
            if (hasBounds)
            {
                float min = float.MaxValue;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3(
                        (i & 1) == 0 ? gunBounds.min.x : gunBounds.max.x,
                        (i & 2) == 0 ? gunBounds.min.y : gunBounds.max.y,
                        (i & 4) == 0 ? gunBounds.min.z : gunBounds.max.z);
                    min = Mathf.Min(min, Vector3.Dot(corner, forward));
                }

                rearReach = Mathf.Clamp(Vector3.Dot(attachments.localPosition, forward) - min, 0.15f, 1.6f);
            }
        }
        else
        {
            bool hasBounds = TryGetGunMeshBounds(gunRoot, out Bounds bounds);
            ResolveMountFrame(gunRoot, muzzle, hasBounds, bounds, true,
                out Vector3 muzzlePos, out Vector3 forward, out Vector3 up, out rearReach);
            var ghosts = new GameObject(GhostRootName);
            ghosts.transform.SetParent(gunRoot, false);
            var mountGo = new GameObject("GhostMount");
            mountGo.transform.SetParent(ghosts.transform, false);
            mountGo.transform.localPosition = muzzlePos;
            mountGo.transform.localRotation = Quaternion.LookRotation(forward, up);
            mount = mountGo.transform;
        }

        Material ghost = Ghost();
        bool muzzleEmpty = WeaponAttachments.InSlot(fitted, AttachmentSlot.Muzzle) == WeaponAttachment.None
            && SlotAllowed(allowed, AttachmentSlot.Muzzle);
        bool opticEmpty = WeaponAttachments.InSlot(fitted, AttachmentSlot.Optic) == WeaponAttachment.None
            && SlotAllowed(allowed, AttachmentSlot.Optic);
        bool gripEmpty = WeaponAttachments.InSlot(fitted, AttachmentSlot.Grip) == WeaponAttachment.None
            && SlotAllowed(allowed, AttachmentSlot.Grip);
        bool stockEmpty = WeaponAttachments.InSlot(fitted, AttachmentSlot.Stock) == WeaponAttachment.None
            && SlotAllowed(allowed, AttachmentSlot.Stock);
        bool magEmpty = WeaponAttachments.InSlot(fitted, AttachmentSlot.Magazine) == WeaponAttachment.None
            && SlotAllowed(allowed, AttachmentSlot.Magazine);
        bool barrelEmpty = WeaponAttachments.InSlot(fitted, AttachmentSlot.Barrel) == WeaponAttachment.None
            && SlotAllowed(allowed, AttachmentSlot.Barrel);

        if (muzzleEmpty)
        {
            float radius = MuzzleRadius(type);
            AddCube(mount, GhostPrefix + "_Muzzle", new Vector3(radius * 2.2f, radius * 2.2f, 0.12f),
                new Vector3(0f, 0f, 0.06f), ghost);
        }

        // Exact BuildRedDot / BuildGripMount local numbers — no Body AABB height guesswork.
        float opticFrac = type == WeaponType.Pistol ? 0.42f : type == WeaponType.Shotgun ? 0.5f : 0.55f;
        float gripFrac = type == WeaponType.SMG ? 0.3f : type == WeaponType.Sniper ? 0.3f : 0.27f;
        float railY = type == WeaponType.SMG ? 0.04f : type == WeaponType.Pistol ? 0.03f : 0.036f;

        if (opticEmpty)
        {
            // Real red-dot builder, then paint ghost — guaranteed same seat as a fitted optic.
            BuildRedDot(mount, type, rearReach);
            GhostifyPart(mount, RedDotName, GhostPrefix + "_Optic", ghost);
        }

        if (gripEmpty)
        {
            BuildVerticalGrip(mount, type, rearReach);
            GhostifyPart(mount, VerticalGripName, GhostPrefix + "_Grip", ghost);
        }

        if (stockEmpty)
        {
            BuildStock(mount, type, rearReach);
            GhostifyPart(mount, StockName, GhostPrefix + "_Stock", ghost);
        }

        if (barrelEmpty && muzzleEmpty)
        {
            BuildLongBarrel(mount, type);
            GhostifyPart(mount, LongBarrelName, GhostPrefix + "_Barrel", ghost);
        }

        if (magEmpty)
        {
            BuildMagBlock(gunRoot, GhostPrefix + "_Mag", 0.35f, 1.0f, ghost);
        }

        Debug.Log(
            $"[AttachmentVisuals] ghosts onAttachments={(attachments != null)} railY={railY:F3} rearReach={rearReach:F3}");
    }

    private static void GhostifyPart(Transform mount, string builtName, string ghostName, Material ghost)
    {
        Transform part = mount.Find(builtName);
        if (part == null)
            return;
        part.name = ghostName;
        Renderer[] renderers = part.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                renderers[i].sharedMaterial = ghost;
        }
    }

    private static bool TryGetNamedMeshLocal(Transform gunRoot, string name, out Transform part, out Bounds localBounds)
    {
        // Walk all descendants named `name`; skip procedural fallbacks and inactive-self branches.
        part = null;
        localBounds = default;
        Transform[] all = gunRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            Transform candidate = all[i];
            if (candidate == null || candidate.name != name)
                continue;
            if (!SelfAndAncestorsActiveSelf(candidate, gunRoot))
                continue;
            if (IsUnderProceduralFallback(candidate, gunRoot))
                continue;
            if (!TryMeshLocalBounds(candidate, out localBounds))
                continue;
            part = candidate;
            return true;
        }

        return false;
    }

    private static bool TryMeshLocalBounds(Transform part, out Bounds localBounds)
    {
        localBounds = default;
        MeshFilter filter = part.GetComponent<MeshFilter>();
        if (filter == null)
            filter = part.GetComponentInChildren<MeshFilter>(true);
        if (filter != null && filter.sharedMesh != null)
        {
            // Mesh.bounds are in the filter's local space.
            if (filter.transform == part)
            {
                localBounds = filter.sharedMesh.bounds;
                return true;
            }

            Bounds mesh = filter.sharedMesh.bounds;
            localBounds = new Bounds(part.InverseTransformPoint(filter.transform.TransformPoint(mesh.center)), Vector3.zero);
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = mesh.center + Vector3.Scale(mesh.extents, new Vector3(
                    (c & 1) == 0 ? -1f : 1f,
                    (c & 2) == 0 ? -1f : 1f,
                    (c & 4) == 0 ? -1f : 1f));
                localBounds.Encapsulate(part.InverseTransformPoint(filter.transform.TransformPoint(corner)));
            }

            return true;
        }

        SkinnedMeshRenderer skinned = part.GetComponent<SkinnedMeshRenderer>();
        if (skinned == null)
            skinned = part.GetComponentInChildren<SkinnedMeshRenderer>(true);
        if (skinned != null && skinned.sharedMesh != null)
        {
            localBounds = skinned.localBounds;
            return true;
        }

        return false;
    }

    /// <summary>Largest non-attachment mesh under the gun — used when Body/GunBody names are missing.</summary>
    private static bool TryGetPrimaryGunMesh(Transform gunRoot, out Transform part, out Bounds localBounds)
    {
        part = null;
        localBounds = default;
        MeshFilter[] filters = gunRoot.GetComponentsInChildren<MeshFilter>(true);
        float best = 0f;
        for (int i = 0; i < filters.Length; i++)
        {
            MeshFilter filter = filters[i];
            if (filter == null || filter.sharedMesh == null)
                continue;
            // Preview holder is often inactive (activeInHierarchy false) while activeSelf stays true.
            if (!SelfAndAncestorsActiveSelf(filter.transform, gunRoot))
                continue;
            if (IsUnderFittedPart(filter.transform, gunRoot) || IsUnderGhost(filter.transform, gunRoot))
                continue;
            if (IsUnderProceduralFallback(filter.transform, gunRoot))
                continue;

            float vol = filter.sharedMesh.bounds.size.x * filter.sharedMesh.bounds.size.y * filter.sharedMesh.bounds.size.z;
            if (vol <= best)
                continue;
            best = vol;
            part = filter.transform;
            localBounds = filter.sharedMesh.bounds;
        }

        return part != null;
    }

    private static bool SelfAndAncestorsActiveSelf(Transform t, Transform stop)
    {
        while (t != null)
        {
            if (!t.gameObject.activeSelf)
                return false;
            if (t == stop)
                return true;
            t = t.parent;
        }

        return true;
    }

    private static bool IsUnderProceduralFallback(Transform t, Transform gunRoot)
    {
        while (t != null && t != gunRoot)
        {
            string n = t.name;
            if (n == "Procedural" || n == "ProceduralFallback" || n.EndsWith("_Procedural", System.StringComparison.Ordinal)
                || n.EndsWith("_Fallback", System.StringComparison.Ordinal))
                return true;
            t = t.parent;
        }

        return false;
    }

    /// <summary>Gun mesh bounds only — skips attachment/ghost primitives that would inflate rearReach.</summary>
    private static bool TryGetGunMeshBounds(Transform gunRoot, out Bounds bounds)
    {
        bounds = new Bounds();
        if (gunRoot == null)
            return false;

        // Preview holder is often inactive; prefer activeSelf and skip hidden procedural fallbacks.
        MeshFilter[] filters = gunRoot.GetComponentsInChildren<MeshFilter>(true);
        bool any = false;
        Bounds local = new Bounds();
        for (int i = 0; i < filters.Length; i++)
        {
            MeshFilter filter = filters[i];
            if (filter == null || filter.sharedMesh == null)
                continue;
            if (!SelfAndAncestorsActiveSelf(filter.transform, gunRoot))
                continue;
            if (IsUnderFittedPart(filter.transform, gunRoot) || IsUnderGhost(filter.transform, gunRoot))
                continue;
            if (IsUnderProceduralFallback(filter.transform, gunRoot))
                continue;

            Bounds meshBounds = filter.sharedMesh.bounds;
            Transform t = filter.transform;
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = meshBounds.center + Vector3.Scale(meshBounds.extents, new Vector3(
                    (c & 1) == 0 ? -1f : 1f,
                    (c & 2) == 0 ? -1f : 1f,
                    (c & 4) == 0 ? -1f : 1f));
                Vector3 gunLocal = gunRoot.InverseTransformPoint(t.TransformPoint(corner));
                if (!any)
                {
                    local = new Bounds(gunLocal, Vector3.zero);
                    any = true;
                }
                else
                    local.Encapsulate(gunLocal);
            }
        }

        if (any)
        {
            bounds = local;
            return true;
        }

        return TryGetBounds(gunRoot, gunRoot, out bounds);
    }

    private static bool SlotAllowed(List<WeaponAttachment> allowed, AttachmentSlot slot)
    {
        WeaponAttachment mask = WeaponAttachments.SlotMask(slot);
        for (int i = 0; i < allowed.Count; i++)
        {
            if ((allowed[i] & mask) != 0)
                return true;
        }

        return false;
    }

    private static void ResolveMountFrame(
        Transform gunRoot,
        Transform muzzle,
        bool hasBounds,
        Bounds bounds,
        bool useMuzzleAxis,
        out Vector3 muzzlePos,
        out Vector3 forward,
        out Vector3 up,
        out float rearReach)
    {
        forward = Vector3.forward;
        if (muzzle != null && muzzle != gunRoot)
        {
            muzzlePos = gunRoot.InverseTransformPoint(muzzle.position);
            Vector3 f = gunRoot.InverseTransformDirection(muzzle.forward);
            if (useMuzzleAxis && f.sqrMagnitude > 0.0001f && Vector3.Dot(f.normalized, Vector3.forward) > 0.6f)
                forward = f.normalized;
        }
        else if (hasBounds)
        {
            muzzlePos = new Vector3(bounds.center.x, bounds.center.y, bounds.max.z);
        }
        else
        {
            muzzlePos = Vector3.forward * 0.35f;
        }

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        if (right.sqrMagnitude < 0.0001f)
            right = Vector3.right;
        up = Vector3.Cross(forward, right);

        rearReach = 0.5f;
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

        DestroyAllGhosts(gunRoot);

        Transform root = gunRoot.Find(RootName);
        if (root != null)
        {
            root.SetParent(null, false);
            if (Application.isPlaying)
                Object.Destroy(root.gameObject);
            else
                Object.DestroyImmediate(root.gameObject);
        }

        // Mag blocks sit as siblings (not under Attachments/).
        DestroyNamedChild(gunRoot, MagExtensionName);
        DestroyNamedChild(gunRoot, FastMagName);
        DestroyNamedChild(gunRoot, DrumMagName);
        DestroyNamedChild(gunRoot, DrumMagRimName);
        DestroyNamedChild(gunRoot, ArmorPiercingName);
    }

    private static void DestroyNamedChild(Transform gunRoot, string name)
    {
        Transform t = gunRoot.Find(name);
        if (t == null)
            return;
        t.SetParent(null, false);
        if (Application.isPlaying)
            Object.Destroy(t.gameObject);
        else
            Object.DestroyImmediate(t.gameObject);
    }

    private static void DestroyAllGhosts(Transform gunRoot)
    {
        if (gunRoot == null)
            return;

        // Mag ghosts may be parented under Magazine; others under AttachmentGhosts.
        Transform[] all = gunRoot.GetComponentsInChildren<Transform>(true);
        for (int i = all.Length - 1; i >= 0; i--)
        {
            Transform t = all[i];
            if (t == null)
                continue;
            string n = t.name;
            if (n != GhostRootName && !n.StartsWith(GhostPrefix, System.StringComparison.Ordinal))
                continue;
            t.SetParent(null, false);
            if (Application.isPlaying)
                Object.Destroy(t.gameObject);
            else
                Object.DestroyImmediate(t.gameObject);
        }
    }

    public static Transform FindPart(Transform gunRoot, string name)
    {
        return FindDescendant(gunRoot, name);
    }

    public static bool IsPart(Transform part, Transform gunRoot)
    {
        if (part == null || gunRoot == null)
            return false;
        string n = part.name;
        return n.StartsWith(PartPrefix, System.StringComparison.Ordinal)
            || n.StartsWith(GhostPrefix, System.StringComparison.Ordinal)
            || n == RootName
            || n == GhostRootName;
    }

    private static void BuildSuppressor(Transform container, WeaponType type)
    {
        float radius = MuzzleRadius(type);
        float length = type == WeaponType.Sniper ? 0.22f : type == WeaponType.SMG ? 0.14f : 0.18f;
        var suppressor = new GameObject(SuppressorName);
        suppressor.transform.SetParent(container, false);
        suppressor.transform.localPosition = Vector3.zero;
        AddCylinder(suppressor.transform, "Tube", radius, length, new Vector3(0f, 0f, length * 0.5f), Metal());
        AddCylinder(suppressor.transform, "Tip", radius * 0.85f, 0.02f, new Vector3(0f, 0f, length - 0.005f), Rail());
        AddCylinder(suppressor.transform, "Base", radius * 1.15f, 0.025f, new Vector3(0f, 0f, 0.01f), Rail());
    }

    private static void BuildCompensator(Transform container, WeaponType type)
    {
        float radius = MuzzleRadius(type);
        float length = 0.055f;
        var device = new GameObject(CompensatorName);
        device.transform.SetParent(container, false);
        device.transform.localPosition = Vector3.zero;
        AddCylinder(device.transform, "Body", radius * 1.15f, length, new Vector3(0f, 0f, length * 0.5f - 0.004f), Metal());
        AddCube(device.transform, "PortTop", new Vector3(radius * 0.7f, radius * 0.5f, 0.032f), new Vector3(0f, radius * 1.18f, length * 0.55f), Rail());
        AddCube(device.transform, "FinLeft", new Vector3(radius * 0.4f, radius * 1.6f, 0.04f), new Vector3(-radius * 1.2f, 0f, length * 0.55f), Rail());
        AddCube(device.transform, "FinRight", new Vector3(radius * 0.4f, radius * 1.6f, 0.04f), new Vector3(radius * 1.2f, 0f, length * 0.55f), Rail());
    }

    private static void BuildFlashHider(Transform container, WeaponType type)
    {
        float radius = MuzzleRadius(type);
        float length = 0.06f;
        var device = new GameObject(FlashHiderName);
        device.transform.SetParent(container, false);
        device.transform.localPosition = Vector3.zero;
        AddCylinder(device.transform, "Collar", radius * 1.2f, 0.018f, new Vector3(0f, 0f, 0.006f), Rail());
        for (int i = 0; i < 4; i++)
        {
            float ang = i * 90f * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(ang) * radius * 0.55f, Mathf.Sin(ang) * radius * 0.55f, 0f);
            GameObject prong = AddCube(device.transform, "Prong" + i, new Vector3(radius * 0.55f, radius * 0.55f, length - 0.02f), new Vector3(offset.x, offset.y, (length - 0.02f) * 0.5f + 0.02f), Metal());
        }
    }

    private static void BuildMuzzleBrake(Transform container, WeaponType type)
    {
        float radius = MuzzleRadius(type);
        float length = 0.07f;
        var device = new GameObject(MuzzleBrakeName);
        device.transform.SetParent(container, false);
        device.transform.localPosition = Vector3.zero;
        AddCylinder(device.transform, "Body", radius * 1.25f, length, new Vector3(0f, 0f, length * 0.5f - 0.006f), Metal());
        AddCylinder(device.transform, "RearCollar", radius * 1.5f, 0.012f, new Vector3(0f, 0f, 0.002f), Rail());
        AddCube(device.transform, "BaffleLeft", new Vector3(radius * 0.45f, radius * 2.1f, length * 0.6f), new Vector3(-radius * 1.35f, 0f, length * 0.55f), Rail());
        AddCube(device.transform, "BaffleRight", new Vector3(radius * 0.45f, radius * 2.1f, length * 0.6f), new Vector3(radius * 1.35f, 0f, length * 0.55f), Rail());
        AddCube(device.transform, "BaffleTop", new Vector3(radius * 2.1f, radius * 0.45f, length * 0.6f), new Vector3(0f, radius * 1.35f, length * 0.55f), Rail());
    }

    private static float MuzzleRadius(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Pistol: return 0.012f;
            case WeaponType.SMG: return 0.014f;
            case WeaponType.Shotgun: return 0.018f;
            case WeaponType.Sniper: return 0.016f;
            default: return 0.015f;
        }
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
        if (magazine == null || !TryGetBounds(magazine, magazine, out local))
        {
            local = default;
            return false;
        }

        // Prefer the longest local axis as the mag insert direction.
        Vector3 size = local.size;
        axis = 0;
        if (size.y >= size.x && size.y >= size.z)
            axis = 1;
        else if (size.z >= size.x && size.z >= size.y)
            axis = 2;
        sign = 1f;
        return true;
    }

    private static void BuildMagBlock(Transform gunRoot, string name, float growY, float growXZ, Material material)
    {
        if (!TryMagFrame(gunRoot, out Transform magazine, out Bounds local, out int axis, out float sign))
            return;
        // Grow along the mag's long axis.
        Vector3 scale = Vector3.one;
        if (axis == 0) scale.x = growY;
        else if (axis == 1) scale.y = growY;
        else scale.z = growY;
        scale.x = axis == 0 ? scale.x : scale.x * growXZ;
        scale.y = axis == 1 ? scale.y : scale.y * growXZ;
        scale.z = axis == 2 ? scale.z : scale.z * growXZ;

        Vector3 center = local.center;
        Vector3 size = Vector3.Scale(local.size, scale);
        var go = new GameObject(name);
        go.transform.SetParent(gunRoot, false);
        Vector3 world = magazine.TransformPoint(center);
        go.transform.position = world;
        go.transform.rotation = magazine.rotation;
        AddCube(go.transform, "Block", size, Vector3.zero, material);
    }

    private static void BuildDrumMag(Transform gunRoot)
    {
        if (!TryMagFrame(gunRoot, out Transform magazine, out Bounds local, out _, out _))
            return;
        Vector3 world = magazine.TransformPoint(local.center);
        var go = new GameObject(DrumMagName);
        go.transform.SetParent(gunRoot, false);
        go.transform.position = world;
        go.transform.rotation = magazine.rotation;
        float r = Mathf.Max(local.extents.x, local.extents.z) * 1.4f;
        AddCylinder(go.transform, "Drum", r, local.size.y * 0.85f, Vector3.zero, Metal());
        var rim = new GameObject(DrumMagRimName);
        rim.transform.SetParent(go.transform, false);
        AddCylinder(rim.transform, "Rim", r * 1.08f, 0.012f, new Vector3(0f, local.extents.y * 0.35f, 0f), Rail());
    }

    private static void BuildMagTint(Transform gunRoot, string name, Material material, float grow)
    {
        if (!TryMagFrame(gunRoot, out Transform magazine, out Bounds local, out _, out _))
            return;
        Vector3 world = magazine.TransformPoint(local.center);
        var go = new GameObject(name);
        go.transform.SetParent(gunRoot, false);
        go.transform.position = world;
        go.transform.rotation = magazine.rotation;
        AddCube(go.transform, "Tint", local.size * grow, Vector3.zero, material);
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
        Object.DestroyImmediate(go.GetComponent<Collider>());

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
        // Standard — Sprites/Default billboards in the preview DrawMesh path and reads as floating.
        ghostMat = MakeMaterial("AttachmentGhost", "Standard", new Color(0.95f, 0.28f, 0.22f, 0.55f), 0.05f, 0.35f);
        ghostMat.SetFloat("_Mode", 3f);
        ghostMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        ghostMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        ghostMat.SetInt("_ZWrite", 0);
        ghostMat.DisableKeyword("_ALPHATEST_ON");
        ghostMat.EnableKeyword("_ALPHABLEND_ON");
        ghostMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        ghostMat.renderQueue = 3000;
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
        return apBand != null ? apBand : apBand = MakeMaterial("AttachmentAP", "Standard", new Color(0.55f, 0.12f, 0.1f), 0.2f, 0.4f);
    }

    private static Material Glass()
    {
        return glass != null ? glass : glass = MakeMaterial("AttachmentGlass", "Standard", new Color(0.55f, 0.75f, 0.9f, 0.25f), 0.05f, 0.9f);
    }

    private static Material ThermalGlass()
    {
        return thermalGlass != null
            ? thermalGlass
            : thermalGlass = MakeMaterial("AttachmentThermalGlass", "Standard", new Color(0.2f, 0.95f, 0.35f, 0.35f), 0.1f, 0.7f);
    }

    private static Material Dot()
    {
        return dot != null ? dot : dot = MakeMaterial("AttachmentDot", "Standard", new Color(1f, 0.15f, 0.08f), 0f, 0.2f);
    }

    private static Material MakeMaterial(string name, string shaderName, Color color, float metallic, float smoothness)
    {
        Shader shader = Shader.Find(shaderName) ?? Shader.Find("Standard");
        var mat = new Material(shader) { name = name, color = color, hideFlags = HideFlags.HideAndDontSave };
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Glossiness"))
            mat.SetFloat("_Glossiness", smoothness);
        if (color.a < 0.99f)
        {
            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
        }

        return mat;
    }

    public static bool TryGetBounds(Transform space, Transform within, out Bounds bounds)
    {
        bounds = new Bounds();
        if (space == null || within == null)
            return false;

        Renderer[] renderers = within.GetComponentsInChildren<Renderer>(false);
        bool any = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy)
                continue;
            string n = r.gameObject.name;
            if (n.StartsWith(PartPrefix, System.StringComparison.Ordinal)
                || n.StartsWith(GhostPrefix, System.StringComparison.Ordinal)
                || n == GhostRootName
                || n == RootName)
                continue;

            Bounds b = r.bounds;
            Vector3 min = space.InverseTransformPoint(b.min);
            Vector3 max = space.InverseTransformPoint(b.max);
            Bounds local = new Bounds();
            local.Encapsulate(min);
            local.Encapsulate(max);
            // Also corners for rotated renderers.
            Vector3 c = b.center;
            Vector3 e = b.extents;
            for (int k = 0; k < 8; k++)
            {
                Vector3 corner = c + new Vector3(
                    (k & 1) == 0 ? -e.x : e.x,
                    (k & 2) == 0 ? -e.y : e.y,
                    (k & 4) == 0 ? -e.z : e.z);
                local.Encapsulate(space.InverseTransformPoint(corner));
            }

            if (!any)
            {
                bounds = local;
                any = true;
            }
            else
                bounds.Encapsulate(local);
        }

        return any;
    }

    private static Transform FindDescendant(Transform root, string name)
    {
        if (root == null || string.IsNullOrEmpty(name))
            return null;
        if (root.name == name)
            return root;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDescendant(root.GetChild(i), name);
            if (found != null)
                return found;
        }

        return null;
    }

    private static void SetLayer(Transform root, int layer)
    {
        if (root == null)
            return;
        Transform[] all = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < all.Length; i++)
            all[i].gameObject.layer = layer;
    }
}
