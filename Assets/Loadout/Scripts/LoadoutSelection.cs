using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's chosen loadout as plain ids: class, primary weapon, secondary weapon and one skin per weapon.
/// Ids are stable asset names (class name, weapon prefab name, skin asset name) so they survive reordering.
/// </summary>
[Serializable]
public sealed class LoadoutSelection
{
    [Serializable]
    public sealed class SkinPick
    {
        public string weaponId;
        public string skinId;
    }

    [Serializable]
    public sealed class AttachmentPick
    {
        public string weaponId;
        public int flags;
    }

    [SerializeField] private string classId = string.Empty;
    [SerializeField] private string primaryId = string.Empty;
    [SerializeField] private string secondaryId = string.Empty;
    [SerializeField] private string lethalId = "frag_grenade";
    [SerializeField] private List<SkinPick> skins = new List<SkinPick>();
    [SerializeField] private List<AttachmentPick> attachments = new List<AttachmentPick>();

    public string ClassId
    {
        get => classId ?? string.Empty;
        set => classId = value ?? string.Empty;
    }

    public string PrimaryId
    {
        get => primaryId ?? string.Empty;
        set => primaryId = value ?? string.Empty;
    }

    public string SecondaryId
    {
        get => secondaryId ?? string.Empty;
        set => secondaryId = value ?? string.Empty;
    }

    /// <summary>Lethal equipment id (<c>frag_grenade</c>, <c>semtex</c>, <c>throwing_knife</c>, <c>claymore</c>).</summary>
    public string LethalId
    {
        get => string.IsNullOrEmpty(lethalId) ? LethalCatalog.Id(LethalKind.FragGrenade) : lethalId;
        set => lethalId = string.IsNullOrEmpty(value) ? LethalCatalog.Id(LethalKind.FragGrenade) : value;
    }

    public LethalKind LethalKind
    {
        get => LethalCatalog.TryParseId(LethalId, out LethalKind kind) ? kind : LethalKind.FragGrenade;
        set => lethalId = LethalCatalog.Id(value);
    }

    public int SkinCount => skins != null ? skins.Count : 0;

    /// <summary>Skin id picked for <paramref name="weaponId"/>, or empty for the weapon's default skin.</summary>
    public string GetSkinId(string weaponId)
    {
        if (skins == null || string.IsNullOrEmpty(weaponId))
            return string.Empty;

        for (int i = 0; i < skins.Count; i++)
        {
            if (skins[i] != null && skins[i].weaponId == weaponId)
                return skins[i].skinId ?? string.Empty;
        }

        return string.Empty;
    }

    /// <summary>Sets the skin for a weapon. Empty / null restores the weapon's default skin.</summary>
    public void SetSkinId(string weaponId, string skinId)
    {
        if (string.IsNullOrEmpty(weaponId))
            return;
        if (skins == null)
            skins = new List<SkinPick>();

        for (int i = skins.Count - 1; i >= 0; i--)
        {
            if (skins[i] == null || skins[i].weaponId == weaponId)
                skins.RemoveAt(i);
        }

        if (!string.IsNullOrEmpty(skinId))
            skins.Add(new SkinPick { weaponId = weaponId, skinId = skinId });
    }

    public void ClearSkins()
    {
        skins?.Clear();
    }

    /// <summary>Removes skin picks for which <paramref name="remove"/> (weaponId, skinId) returns true.</summary>
    public void RemoveSkinsWhere(Func<string, string, bool> remove)
    {
        if (skins == null || remove == null)
            return;

        for (int i = skins.Count - 1; i >= 0; i--)
        {
            SkinPick pick = skins[i];
            if (pick == null || remove(pick.weaponId, pick.skinId))
                skins.RemoveAt(i);
        }
    }

    /// <summary>Attachments fitted to <paramref name="weaponId"/> (each weapon keeps its own fit), or none.</summary>
    public WeaponAttachment GetAttachments(string weaponId)
    {
        if (attachments == null || string.IsNullOrEmpty(weaponId))
            return WeaponAttachment.None;

        for (int i = 0; i < attachments.Count; i++)
        {
            if (attachments[i] != null && attachments[i].weaponId == weaponId)
                return (WeaponAttachment)attachments[i].flags;
        }

        return WeaponAttachment.None;
    }

    public void SetAttachments(string weaponId, WeaponAttachment flags)
    {
        if (string.IsNullOrEmpty(weaponId))
            return;
        if (attachments == null)
            attachments = new List<AttachmentPick>();

        for (int i = attachments.Count - 1; i >= 0; i--)
        {
            if (attachments[i] == null || attachments[i].weaponId == weaponId)
                attachments.RemoveAt(i);
        }

        if (flags != WeaponAttachment.None)
            attachments.Add(new AttachmentPick { weaponId = weaponId, flags = (int)flags });
    }

    public int AttachmentPickCount => attachments != null ? attachments.Count : 0;

    /// <summary>Rewrites every attachment pick with <paramref name="fix"/> (weaponId, flags -> allowed flags); picks that end up empty are dropped.</summary>
    public void FixAttachments(Func<string, WeaponAttachment, WeaponAttachment> fix)
    {
        if (attachments == null || fix == null)
            return;

        for (int i = attachments.Count - 1; i >= 0; i--)
        {
            AttachmentPick pick = attachments[i];
            if (pick == null || string.IsNullOrEmpty(pick.weaponId))
            {
                attachments.RemoveAt(i);
                continue;
            }

            WeaponAttachment allowed = fix(pick.weaponId, (WeaponAttachment)pick.flags);
            if (allowed == WeaponAttachment.None)
                attachments.RemoveAt(i);
            else
                pick.flags = (int)allowed;
        }
    }

    public LoadoutSelection Clone()
    {
        var copy = new LoadoutSelection
        {
            classId = classId,
            primaryId = primaryId,
            secondaryId = secondaryId,
            lethalId = lethalId
        };
        if (skins != null)
        {
            for (int i = 0; i < skins.Count; i++)
            {
                if (skins[i] != null)
                    copy.skins.Add(new SkinPick { weaponId = skins[i].weaponId, skinId = skins[i].skinId });
            }
        }

        if (attachments != null)
        {
            for (int i = 0; i < attachments.Count; i++)
            {
                if (attachments[i] != null)
                    copy.attachments.Add(new AttachmentPick { weaponId = attachments[i].weaponId, flags = attachments[i].flags });
            }
        }

        return copy;
    }

    public string ToJson()
    {
        return JsonUtility.ToJson(this);
    }

    public static bool TryFromJson(string json, out LoadoutSelection selection)
    {
        selection = null;
        if (string.IsNullOrEmpty(json))
            return false;

        try
        {
            var parsed = new LoadoutSelection();
            JsonUtility.FromJsonOverwrite(json, parsed);
            if (parsed.skins == null)
                parsed.skins = new List<SkinPick>();
            if (parsed.attachments == null)
                parsed.attachments = new List<AttachmentPick>();
            selection = parsed;
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    public void Save(ILoadoutStore store)
    {
        store?.Write(ToJson());
    }

    /// <summary>Loads the persisted selection. Returns false when nothing (valid) is stored.</summary>
    public static bool TryLoad(ILoadoutStore store, out LoadoutSelection selection)
    {
        selection = null;
        if (store == null || !store.TryRead(out string json))
            return false;

        return TryFromJson(json, out selection);
    }
}
