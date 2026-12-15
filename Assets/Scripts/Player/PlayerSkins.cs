using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lobby and runtime API for the local player's high-poly skin choice. Bots and training targets keep
/// <see cref="CharacterLooks"/>; only the human player and lobby preview use this catalogue.
/// </summary>
public static class PlayerSkins
{
    public const string DefaultId = "Luma";

    private const string PrefKey = "cod.player_skin_id";

    private static readonly string[] OrderedIds = { "Luma", "Khepri", "Vesper", "Vesper-Fox" };

    private static readonly Dictionary<string, string> DisplayNames = new Dictionary<string, string>
    {
        { "Luma", "Luma" },
        { "Khepri", "Khepri" },
        { "Vesper", "Vesper" },
        { "Vesper-Fox", "Vesper-Fox" }
    };

    /// <summary>Fired after <see cref="Select"/> succeeds or <see cref="SelectedId"/> is assigned.</summary>
    public static event Action<string> SelectionChanged;

    /// <summary>Stable ids in lobby order.</summary>
    public static IReadOnlyList<string> Ids => OrderedIds;

    public static string DisplayName(string id)
    {
        if (string.IsNullOrEmpty(id))
            return string.Empty;
        if (DisplayNames.TryGetValue(id, out string named))
            return named;
        CharacterLookEntry entry = PlayerSkinCatalog.Load()?.Get(id);
        return entry != null && !string.IsNullOrEmpty(entry.displayName) ? entry.displayName : id;
    }

    public static string SelectedId
    {
        get
        {
            string stored = PlayerPrefs.GetString(PrefKey, DefaultId);
            return IsKnownId(stored) ? stored : DefaultId;
        }
        set
        {
            if (!IsKnownId(value))
                return;
            if (SelectedId == value)
                return;
            PlayerPrefs.SetString(PrefKey, value);
            PlayerPrefs.Save();
            SelectionChanged?.Invoke(value);
        }
    }

    public static bool Select(string id)
    {
        if (!IsKnownId(id))
            return false;
        SelectedId = id;
        return true;
    }

    /// <summary>True when the high-poly model is assigned in <see cref="PlayerSkinCatalog"/>.</summary>
    public static bool IsAvailable(string id)
    {
        CharacterLookEntry entry = PlayerSkinCatalog.Load()?.Get(id);
        return entry != null && entry.model != null;
    }

    /// <summary>
    /// Spawns an inert third-person preview: identity local rotation (+Z forward), feet at parent local origin,
    /// ~1.8 m tall once imported. Parent owns rotation/camera and must destroy the returned root when replaced.
    /// </summary>
    public static GameObject CreatePreview(string id, Transform parent)
    {
        if (parent == null || !IsAvailable(id))
            return null;

        CharacterLookEntry entry = PlayerSkinCatalog.Load().Get(id);
        var root = new GameObject("PlayerSkinPreview_" + id);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;
        root.transform.localScale = Vector3.one;
        SetLayerRecursive(root, parent.gameObject.layer);

        var settings = new HumanoidBodySettings
        {
            palette = HumanoidPalette.Player,
            scale = 1f,
            useFeetOffset = true,
            feetOffset = Vector3.zero,
            armPose = HumanoidArmPose.Relaxed,
            look = id,
            lookTint = 0f,
            createHitboxes = false
        };

        HumanoidBody body = HumanoidBody.AddTo(root, settings);
        body.AnimationEnabled = false;
        if (!body.IsBuilt)
            body.Build();

        return root;
    }

    /// <summary>Look worn by the local player: selected high-poly skin when imported, else weapon-class look.</summary>
    public static string ResolveGameplayLook(WeaponConfig primaryWeapon)
    {
        string selected = SelectedId;
        if (IsAvailable(selected))
            return selected;
        return primaryWeapon != null ? CharacterLooks.ForWeapon(primaryWeapon) : CharacterLooks.Soldier;
    }

    /// <summary>First-person sleeve palette for the active player look.</summary>
    public static HumanoidPalette GetArmsPalette(string lookId)
    {
        if (IsKnownId(lookId))
            return HumanoidPalette.Player;
        return CharacterLooks.GetArmsPalette(lookId);
    }

    internal static bool IsKnownId(string id)
    {
        for (int i = 0; i < OrderedIds.Length; i++)
        {
            if (OrderedIds[i] == id)
                return true;
        }

        return false;
    }

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        Transform t = go.transform;
        for (int i = 0; i < t.childCount; i++)
            SetLayerRecursive(t.GetChild(i).gameObject, layer);
    }
}