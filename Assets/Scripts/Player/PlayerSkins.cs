using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Selectable player skins for the desktop lobby preview. IDs match their display names and persist across sessions.
/// </summary>
public static class PlayerSkins
{
    public const string DefaultId = "Luma";

    private static readonly string[] OrderedIds = { "Luma", "Khepri", "Vesper", "Vesper-Fox" };

    private const string PrefKey = "FPS.PlayerSkin.v1";

    private static string selectedId = DefaultId;
    private static bool loaded;

    public static IReadOnlyList<string> Ids => OrderedIds;

    public static string SelectedId
    {
        get
        {
            EnsureLoaded();
            return selectedId;
        }
    }

    public static string DisplayName(string id)
    {
        return string.IsNullOrEmpty(id) ? DefaultId : id;
    }

    public static bool IsAvailable(string id)
    {
        if (string.IsNullOrEmpty(id))
            return false;
        for (int i = 0; i < OrderedIds.Length; i++)
        {
            if (OrderedIds[i] == id)
                return true;
        }

        return false;
    }

    public static bool Select(string id)
    {
        if (!IsAvailable(id))
            return false;

        EnsureLoaded();
        if (selectedId == id)
            return true;

        selectedId = id;
        PlayerPrefs.SetString(PrefKey, selectedId);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>
    /// Builds an inert third-person body under <paramref name="parent"/> (feet at local origin, ~1.8 m, +Z forward).
    /// The lobby owns the camera, rotation and destruction. Returns null when <paramref name="id"/> is unavailable.
    /// </summary>
    public static GameObject CreatePreview(string id, Transform parent)
    {
        if (parent == null || !IsAvailable(id))
            return null;

        var host = new GameObject("PlayerSkinPreview_" + id);
        host.transform.SetParent(parent, false);
        host.transform.localPosition = Vector3.zero;
        host.transform.localRotation = Quaternion.identity;
        host.transform.localScale = Vector3.one;

        HumanoidBodySettings settings = SettingsFor(id);
        HumanoidBody body = HumanoidBody.AddTo(host, settings);
        body.AnimationEnabled = true;
        body.ArmPose = HumanoidArmPose.WeaponReady;

        ApplyLayerRecursive(host.transform, parent.gameObject.layer);
        return host;
    }

    private static HumanoidBodySettings SettingsFor(string id)
    {
        HumanoidPalette palette = PaletteFor(id);
        string look = LookFor(id);
        return new HumanoidBodySettings
        {
            palette = palette,
            scale = 0.9f,
            feetOffset = Vector3.zero,
            useFeetOffset = true,
            createHitboxes = false,
            armPose = HumanoidArmPose.WeaponReady,
            look = look,
            lookTint = LookTintFor(id)
        };
    }

    private static string LookFor(string id)
    {
        switch (id)
        {
            case "Khepri":
                return CharacterLooks.Operator;
            case "Vesper":
                return CharacterLooks.Ghillie;
            case "Vesper-Fox":
                return CharacterLooks.Operator;
            default:
                return CharacterLooks.Soldier;
        }
    }

    private static float LookTintFor(string id)
    {
        return id == "Vesper-Fox" ? 0.15f : 0f;
    }

    private static HumanoidPalette PaletteFor(string id)
    {
        switch (id)
        {
            case "Luma":
                return new HumanoidPalette
                {
                    suit = new Color(0.82f, 0.88f, 0.95f),
                    suitDark = new Color(0.35f, 0.42f, 0.52f),
                    skin = new Color(0.86f, 0.72f, 0.62f),
                    accent = new Color(0.45f, 0.78f, 1f),
                    visor = new Color(0.2f, 0.85f, 0.95f)
                };
            case "Khepri":
                return new HumanoidPalette
                {
                    suit = new Color(0.72f, 0.48f, 0.18f),
                    suitDark = new Color(0.28f, 0.16f, 0.08f),
                    skin = new Color(0.72f, 0.56f, 0.44f),
                    accent = new Color(1f, 0.72f, 0.2f),
                    visor = new Color(0.25f, 0.25f, 0.28f)
                };
            case "Vesper":
                return new HumanoidPalette
                {
                    suit = new Color(0.22f, 0.3f, 0.24f),
                    suitDark = new Color(0.1f, 0.14f, 0.11f),
                    skin = new Color(0.78f, 0.62f, 0.5f),
                    accent = new Color(0.55f, 0.75f, 0.35f),
                    visor = new Color(0.18f, 0.22f, 0.2f)
                };
            case "Vesper-Fox":
                return new HumanoidPalette
                {
                    suit = new Color(0.62f, 0.32f, 0.22f),
                    suitDark = new Color(0.22f, 0.1f, 0.08f),
                    skin = new Color(0.84f, 0.66f, 0.54f),
                    accent = new Color(0.95f, 0.45f, 0.22f),
                    visor = new Color(0.3f, 0.18f, 0.12f)
                };
            default:
                return HumanoidPalette.Player;
        }
    }

    private static void ApplyLayerRecursive(Transform root, int layer)
    {
        root.gameObject.layer = layer;
        for (int i = 0; i < root.childCount; i++)
            ApplyLayerRecursive(root.GetChild(i), layer);
    }

    private static void EnsureLoaded()
    {
        if (loaded)
            return;
        loaded = true;
        string stored = PlayerPrefs.GetString(PrefKey, DefaultId);
        selectedId = IsAvailable(stored) ? stored : DefaultId;
    }
}