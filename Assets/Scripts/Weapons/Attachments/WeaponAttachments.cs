using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The attachments a weapon can carry, stored as flags (the bit values are part of the save format, so they never change).
/// A weapon takes at most one attachment per <see cref="AttachmentSlot"/>, so any combination across slots can be fitted
/// to a weapon that allows them.
/// </summary>
[Flags]
public enum WeaponAttachment
{
    None = 0,
    ExtendedMag = 1,
    RedDot = 2,
    Suppressor = 4,
    Compensator = 8,
    FlashHider = 16,
    MuzzleBrake = 32,
    FastMag = 64,
    DrumMag = 128,
    ArmorPiercing = 256,
    VerticalGrip = 512,
    AngledGrip = 1024,
    LongBarrel = 2048,
    Stock = 4096,
    Holographic = 8192,
    Scope2x = 16384,
    Scope4x = 32768,
    Thermal = 65536
}

/// <summary>The places on a gun that take one attachment each.</summary>
public enum AttachmentSlot
{
    Muzzle = 0,
    Magazine = 1,
    Optic = 2,
    Grip = 3,
    Barrel = 4,
    Stock = 5
}

/// <summary>One line of the loadout menu: a label and the slots whose attachments it lists.</summary>
public readonly struct AttachmentRow
{
    public readonly string Label;
    public readonly AttachmentSlot[] Slots;

    public AttachmentRow(string label, params AttachmentSlot[] slots)
    {
        Label = label;
        Slots = slots;
    }
}

/// <summary>How a weapon's Extended Mag grows its magazine (set per weapon in <see cref="WeaponConfig.extendedMagMode"/>).</summary>
public enum ExtendedMagMode
{
    FlatBonus = 0,
    Proportional = 1
}

/// <summary>
/// Rules and stat changes of the weapon attachments. A fitted weapon never edits its config asset: it gets a cached
/// runtime copy (<see cref="Apply"/>) whose <see cref="WeaponConfig.attachments"/> says what is fitted, so the first-person
/// gun, the third-person gun, the bots and the effects all read the same numbers.
/// </summary>
public static class WeaponAttachments
{
    public const float ExtendedMagReloadTime = 1.12f;
    public const float RedDotAdsSpeed = 0.88f;
    public const float RedDotAdsSpread = 0.8f;
    public const float SuppressorDamage = 0.92f;
    public const float SuppressorRange = 0.85f;
    public const float SuppressorFlash = 0.18f;
    public const float SuppressorVolume = 0.3f;

    public const float CompensatorRecoil = 0.85f;
    public const float CompensatorVolume = 1.12f;
    public const float CompensatorFlash = 1.1f;
    public const float FlashHiderFlash = 0.1f;
    public const float FlashHiderVolume = 0.85f;
    public const float FlashHiderRange = 0.8f;
    public const float MuzzleBrakeRecoil = 0.7f;
    public const float MuzzleBrakeVolume = 1.35f;
    public const float MuzzleBrakeFlash = 1.35f;
    public const float MuzzleBrakeNearRadius = 1.5f;

    public const float FastMagReload = 0.7f;
    public const float DrumMagReload = 1.25f;
    public const float DrumMagSwitch = 1.35f;
    public const float ArmorPiercingRange = 0.85f;
    public const float ArmorPiercingDepth = 0.6f;
    public const float ArmorPiercingRetention = 0.7f;

    public const float VerticalGripSpreadGrowth = 0.55f;
    public const float AngledGripAdsSpeed = 0.85f;
    public const float LongBarrelRange = 1.25f;
    public const float LongBarrelAdsSpeed = 1.15f;
    public const float StockSway = 0.6f;
    public const float StockBob = 0.5f;

    public const float HoloAdsSpeed = 0.9f;
    public const float HoloAdsSpread = 0.92f;
    public const float Scope2xAdsSpeed = 1.1f;
    public const float Scope4xAdsSpeed = 1.2f;
    public const float ThermalAdsSpeed = 1.05f;

    private struct Info
    {
        public WeaponAttachment attachment;
        public AttachmentSlot slot;
        public string name;
        public string shortName;
    }

    private static readonly Info[] Table =
    {
        new Info { attachment = WeaponAttachment.ExtendedMag, slot = AttachmentSlot.Magazine, name = "Extended Mag", shortName = "Ext. Mag" },
        new Info { attachment = WeaponAttachment.FastMag, slot = AttachmentSlot.Magazine, name = "Fast Mag", shortName = "Fast Mag" },
        new Info { attachment = WeaponAttachment.DrumMag, slot = AttachmentSlot.Magazine, name = "Drum Mag", shortName = "Drum" },
        new Info { attachment = WeaponAttachment.RedDot, slot = AttachmentSlot.Optic, name = "Red Dot Sight", shortName = "Red Dot" },
        new Info { attachment = WeaponAttachment.Holographic, slot = AttachmentSlot.Optic, name = "Holographic Sight", shortName = "Holo" },
        new Info { attachment = WeaponAttachment.Scope2x, slot = AttachmentSlot.Optic, name = "2x Scope", shortName = "2x" },
        new Info { attachment = WeaponAttachment.Scope4x, slot = AttachmentSlot.Optic, name = "4x Scope", shortName = "4x" },
        new Info { attachment = WeaponAttachment.Thermal, slot = AttachmentSlot.Optic, name = "Thermal Sight", shortName = "Thermal" },
        new Info { attachment = WeaponAttachment.Suppressor, slot = AttachmentSlot.Muzzle, name = "Suppressor", shortName = "Suppressor" },
        new Info { attachment = WeaponAttachment.Compensator, slot = AttachmentSlot.Muzzle, name = "Compensator", shortName = "Comp." },
        new Info { attachment = WeaponAttachment.FlashHider, slot = AttachmentSlot.Muzzle, name = "Flash Hider", shortName = "Flash Hider" },
        new Info { attachment = WeaponAttachment.MuzzleBrake, slot = AttachmentSlot.Muzzle, name = "Muzzle Brake", shortName = "Brake" },
        new Info { attachment = WeaponAttachment.ArmorPiercing, slot = AttachmentSlot.Magazine, name = "Armour Piercing Rounds", shortName = "AP Rounds" },
        new Info { attachment = WeaponAttachment.VerticalGrip, slot = AttachmentSlot.Grip, name = "Vertical Grip", shortName = "Vert. Grip" },
        new Info { attachment = WeaponAttachment.AngledGrip, slot = AttachmentSlot.Grip, name = "Angled Grip", shortName = "Angled Grip" },
        new Info { attachment = WeaponAttachment.LongBarrel, slot = AttachmentSlot.Barrel, name = "Long Barrel", shortName = "Long Barrel" },
        new Info { attachment = WeaponAttachment.Stock, slot = AttachmentSlot.Stock, name = "Stock", shortName = "Stock" }
    };

    private static readonly WeaponAttachment[] All = BuildAll();
    private static readonly Dictionary<(WeaponConfig, int), WeaponConfig> Cache = new Dictionary<(WeaponConfig, int), WeaponConfig>();

    private static WeaponAttachment[] BuildAll()
    {
        var list = new WeaponAttachment[Table.Length];
        for (int i = 0; i < Table.Length; i++)
            list[i] = Table[i].attachment;
        return list;
    }

    public static IReadOnlyList<WeaponAttachment> Kinds => All;

    /// <summary>The slots in menu order.</summary>
    public static IReadOnlyList<AttachmentSlot> Slots { get; } = new[]
    {
        AttachmentSlot.Muzzle, AttachmentSlot.Magazine, AttachmentSlot.Grip, AttachmentSlot.Barrel, AttachmentSlot.Stock, AttachmentSlot.Optic
    };

    /// <summary>The menu lines: the magazine slot also holds the ammo type (one of the four at a time), and the grip, barrel and stock share one line.</summary>
    public static IReadOnlyList<AttachmentRow> Rows { get; } = new[]
    {
        new AttachmentRow("Muzzle", AttachmentSlot.Muzzle),
        new AttachmentRow("Mag/Ammo", AttachmentSlot.Magazine),
        new AttachmentRow("Handling", AttachmentSlot.Grip, AttachmentSlot.Barrel, AttachmentSlot.Stock),
        new AttachmentRow("Optic", AttachmentSlot.Optic)
    };

    /// <summary>Every attachment of the slots of <paramref name="row"/>, in menu order.</summary>
    public static List<WeaponAttachment> KindsInRow(AttachmentRow row)
    {
        var list = new List<WeaponAttachment>(4);
        for (int s = 0; s < row.Slots.Length; s++)
            list.AddRange(KindsIn(row.Slots[s]));
        return list;
    }

    public static string SlotName(AttachmentSlot slot)
    {
        switch (slot)
        {
            case AttachmentSlot.Muzzle: return "Muzzle";
            case AttachmentSlot.Magazine: return "Magazine and ammo";
            case AttachmentSlot.Optic: return "Optic";
            case AttachmentSlot.Grip: return "Grip";
            case AttachmentSlot.Barrel: return "Barrel";
            case AttachmentSlot.Stock: return "Stock";
            default: return slot.ToString();
        }
    }

    private static bool TryInfo(WeaponAttachment attachment, out Info info)
    {
        for (int i = 0; i < Table.Length; i++)
        {
            if (Table[i].attachment == attachment)
            {
                info = Table[i];
                return true;
            }
        }

        info = default;
        return false;
    }

    public static AttachmentSlot SlotOf(WeaponAttachment attachment)
    {
        return TryInfo(attachment, out Info info) ? info.slot : AttachmentSlot.Muzzle;
    }

    /// <summary>Every attachment of <paramref name="slot"/>, in menu order.</summary>
    public static List<WeaponAttachment> KindsIn(AttachmentSlot slot)
    {
        var list = new List<WeaponAttachment>(4);
        for (int i = 0; i < Table.Length; i++)
        {
            if (Table[i].slot == slot)
                list.Add(Table[i].attachment);
        }

        return list;
    }

    /// <summary>The bits of every attachment that shares <paramref name="slot"/>.</summary>
    public static WeaponAttachment SlotMask(AttachmentSlot slot)
    {
        WeaponAttachment mask = WeaponAttachment.None;
        for (int i = 0; i < Table.Length; i++)
        {
            if (Table[i].slot == slot)
                mask |= Table[i].attachment;
        }

        return mask;
    }

    /// <summary>The attachment fitted in <paramref name="slot"/> (None when the slot is empty).</summary>
    public static WeaponAttachment InSlot(WeaponAttachment fitted, AttachmentSlot slot)
    {
        return fitted & SlotMask(slot);
    }

    public static string DisplayName(WeaponAttachment attachment)
    {
        return TryInfo(attachment, out Info info) ? info.name : "None";
    }

    public static string ShortName(WeaponAttachment attachment)
    {
        return TryInfo(attachment, out Info info) ? info.shortName : "None";
    }

    /// <summary>
    /// Switches <paramref name="attachment"/> on or off in <paramref name="current"/>. Fitting one displaces whatever
    /// else sits in the same slot, so a muzzle device and the suppressor are mutually exclusive.
    /// </summary>
    public static WeaponAttachment Toggle(WeaponAttachment current, WeaponAttachment attachment)
    {
        if (attachment == WeaponAttachment.None)
            return current;
        if ((current & attachment) != 0)
            return current & ~attachment;
        return (current & ~SlotMask(SlotOf(attachment))) | attachment;
    }

    /// <summary>One line describing what the attachment does to <paramref name="config"/> (the menu shows it under the toggle).</summary>
    public static string Describe(WeaponAttachment attachment, WeaponConfig config)
    {
        switch (attachment)
        {
            case WeaponAttachment.ExtendedMag:
                WeaponConfig source = config != null ? config.BaseConfig : null;
                int size = source != null ? source.magazineSize : 0;
                int grown = ExtendedMagSize(source);
                string change = source != null && source.extendedMagMode == ExtendedMagMode.Proportional
                    ? Percent(source.extendedMagMultiplier) + " capacity"
                    : "+" + (grown - size) + " rounds";
                return change + " (" + size + " > " + grown + "), reload " + Percent(ExtendedMagReloadTime) + " slower";
            case WeaponAttachment.FastMag:
                return "Reload time " + Percent(FastMagReload, true) + ", same " + (config != null ? config.BaseConfig.magazineSize : 0) + " round capacity";
            case WeaponAttachment.DrumMag:
                WeaponConfig drumSource = config != null ? config.BaseConfig : null;
                int drumBase = drumSource != null ? drumSource.magazineSize : 0;
                return "Capacity " + drumBase + " > " + DrumMagSize(drumSource) + " rounds, reload " + Percent(DrumMagReload) + " slower, weapon switch " + Percent(DrumMagSwitch) + " slower";
            case WeaponAttachment.ArmorPiercing:
                return "Rounds pass through thin cover (up to " + ArmorPiercingDepth.ToString("0.#") + " m), keeping " + Mathf.RoundToInt(ArmorPiercingRetention * 100f) + "% damage. Range " + Percent(ArmorPiercingRange, true);
            case WeaponAttachment.VerticalGrip:
                return "Spread growth while firing " + Percent(VerticalGripSpreadGrowth, true) + ": the first shots of a burst stay tight";
            case WeaponAttachment.AngledGrip:
                return "Aims " + Mathf.RoundToInt((1f - AngledGripAdsSpeed) * 100f) + "% faster";
            case WeaponAttachment.LongBarrel:
                return "Range " + Percent(LongBarrelRange) + " (damage falls off " + Mathf.RoundToInt((LongBarrelRange - 1f) * 100f) + "% later), aims " + Mathf.RoundToInt((LongBarrelAdsSpeed - 1f) * 100f) + "% slower";
            case WeaponAttachment.Stock:
                return "Weapon sway " + Percent(StockSway, true) + ", walking bob " + Percent(StockBob, true);
            case WeaponAttachment.RedDot:
                return "Red dot reticle when aiming. Aims " + Mathf.RoundToInt((1f - RedDotAdsSpeed) * 100f) + "% faster, aimed spread "
                    + Mathf.RoundToInt((1f - RedDotAdsSpread) * 100f) + "% tighter";
            case WeaponAttachment.Holographic:
                return "Bigger, softer holographic reticle when aiming. Aims " + Mathf.RoundToInt((1f - HoloAdsSpeed) * 100f) + "% faster, aimed spread "
                    + Mathf.RoundToInt((1f - HoloAdsSpread) * 100f) + "% tighter";
            case WeaponAttachment.Scope2x:
                return "2x magnified scope when aiming (scope picture). Aims " + Mathf.RoundToInt((Scope2xAdsSpeed - 1f) * 100f) + "% slower";
            case WeaponAttachment.Scope4x:
                return "4x magnified scope when aiming (scope picture). Aims " + Mathf.RoundToInt((Scope4xAdsSpeed - 1f) * 100f) + "% slower";
            case WeaponAttachment.Thermal:
                return "Green thermal view that marks enemies through walls for " + ThermalSight.ActiveSeconds.ToString("0.#")
                    + " s while aiming, then a " + ThermalSight.CooldownSeconds.ToString("0.#") + " s cooldown. Aims "
                    + Mathf.RoundToInt((ThermalAdsSpeed - 1f) * 100f) + "% slower";
            case WeaponAttachment.Suppressor:
                return "Quiet, hidden flash and faint tracer. Damage " + Percent(SuppressorDamage, true) + ", range " + Percent(SuppressorRange, true);
            case WeaponAttachment.Compensator:
                return "Recoil " + Percent(CompensatorRecoil, true) + ", slightly louder shots (" + Percent(CompensatorVolume) + " volume)";
            case WeaponAttachment.FlashHider:
                return "Hides the muzzle flash. Shot volume " + Percent(FlashHiderVolume, true) + ", carries " + Percent(FlashHiderRange, true) + " as far";
            case WeaponAttachment.MuzzleBrake:
                return "Recoil " + Percent(MuzzleBrakeRecoil, true) + ", big flash and a loud blast (" + Percent(MuzzleBrakeVolume) + " volume, strongest for nearby players)";
            default:
                return string.Empty;
        }
    }

    private static string Percent(float factor, bool lower = false)
    {
        float delta = (factor - 1f) * 100f;
        return (delta >= 0f && !lower ? "+" : string.Empty) + Mathf.RoundToInt(delta) + "%";
    }

    /// <summary>Magazine size of <paramref name="baseConfig"/> with the extended mag, from the config's own mode (flat rounds or a rounded-up multiple). Single-shot weapons stay single-shot.</summary>
    public static int ExtendedMagSize(WeaponConfig baseConfig)
    {
        if (baseConfig == null)
            return 0;

        int baseSize = baseConfig.magazineSize;
        if (baseSize <= 1)
            return baseSize;

        return baseConfig.extendedMagMode == ExtendedMagMode.Proportional
            ? Mathf.CeilToInt(baseSize * Mathf.Max(1f, baseConfig.extendedMagMultiplier))
            : baseSize + Mathf.Max(0, baseConfig.extendedMagBonus);
    }

    /// <summary>Magazine size of <paramref name="baseConfig"/> with the drum: twice the extended mag's growth, by the config's own mode. Single-shot weapons stay single-shot.</summary>
    public static int DrumMagSize(WeaponConfig baseConfig)
    {
        if (baseConfig == null)
            return 0;

        int baseSize = baseConfig.magazineSize;
        if (baseSize <= 1)
            return baseSize;

        return baseConfig.extendedMagMode == ExtendedMagMode.Proportional
            ? Mathf.CeilToInt(baseSize * (1f + 2f * Mathf.Max(0f, baseConfig.extendedMagMultiplier - 1f)))
            : baseSize + 2 * Mathf.Max(0, baseConfig.extendedMagBonus);
    }

    /// <summary>The attachments actually fitted to <paramref name="config"/>: the weapon's own fit when it is a fitted copy.</summary>
    public static WeaponAttachment Fitted(WeaponConfig config)
    {
        return config != null ? config.attachments : WeaponAttachment.None;
    }

    public static bool Has(WeaponConfig config, WeaponAttachment attachment)
    {
        return config != null && (config.attachments & attachment) == attachment && attachment != WeaponAttachment.None;
    }

    public static bool IsSuppressed(WeaponConfig config)
    {
        return Has(config, WeaponAttachment.Suppressor);
    }

    /// <summary>Whether the weapon takes the attachment at all. Knives and launchers take none, tube-fed shotguns no bigger mag, scoped rifles no red dot.</summary>
    public static bool IsAllowed(WeaponConfig config, WeaponAttachment attachment)
    {
        if (config == null || attachment == WeaponAttachment.None)
            return false;

        WeaponConfig source = config.BaseConfig;
        if (source.IsMelee || source.weaponType == WeaponType.Launcher || source.fireRate <= 0f)
            return false;

        switch (attachment)
        {
            case WeaponAttachment.ExtendedMag:
            case WeaponAttachment.DrumMag:
            case WeaponAttachment.FastMag:
                return !source.perShellReload && source.magazineSize > 1;
            case WeaponAttachment.ArmorPiercing:
                return source.weaponType != WeaponType.Shotgun;
            case WeaponAttachment.VerticalGrip:
            case WeaponAttachment.AngledGrip:
            case WeaponAttachment.Stock:
                return source.weaponType != WeaponType.Pistol;
            case WeaponAttachment.LongBarrel:
                return true;
            case WeaponAttachment.RedDot:
            case WeaponAttachment.Holographic:
            case WeaponAttachment.Thermal:
                return ScopeProfile.BuiltIn(source) == null;
            case WeaponAttachment.Scope2x:
            case WeaponAttachment.Scope4x:
                return ScopeProfile.BuiltIn(source) == null
                    && (source.weaponType == WeaponType.AssaultRifle || source.weaponType == WeaponType.LMG);
            case WeaponAttachment.Suppressor:
            case WeaponAttachment.Compensator:
            case WeaponAttachment.FlashHider:
            case WeaponAttachment.MuzzleBrake:
                return true;
            default:
                return false;
        }
    }

    /// <summary>The subset of <paramref name="requested"/> the weapon accepts, at most one per slot (the first in menu order wins).</summary>
    public static WeaponAttachment Sanitize(WeaponConfig config, WeaponAttachment requested)
    {
        WeaponAttachment result = WeaponAttachment.None;
        for (int i = 0; i < All.Length; i++)
        {
            if ((requested & All[i]) == 0 || !IsAllowed(config, All[i]))
                continue;
            if (InSlot(result, SlotOf(All[i])) != WeaponAttachment.None)
                continue;
            result |= All[i];
        }

        return result;
    }

    /// <summary>The attachments the weapon accepts, in menu order.</summary>
    public static List<WeaponAttachment> AllowedFor(WeaponConfig config)
    {
        var list = new List<WeaponAttachment>(All.Length);
        for (int i = 0; i < All.Length; i++)
        {
            if (IsAllowed(config, All[i]))
                list.Add(All[i]);
        }

        return list;
    }

    /// <summary>
    /// The config of <paramref name="source"/> with <paramref name="requested"/> fitted (invalid ones are dropped). Returns
    /// <paramref name="source"/> itself when nothing is fitted; otherwise a cached, never-saved copy, so equal fits share one object.
    /// </summary>
    public static WeaponConfig Apply(WeaponConfig source, WeaponAttachment requested)
    {
        if (source == null)
            return null;

        WeaponConfig baseConfig = source.BaseConfig;
        WeaponAttachment fitted = Sanitize(baseConfig, requested);
        if (fitted == WeaponAttachment.None)
            return baseConfig;

        (WeaponConfig, int) key = (baseConfig, (int)fitted);
        if (Cache.TryGetValue(key, out WeaponConfig cached) && cached != null)
            return cached;

        WeaponConfig copy = UnityEngine.Object.Instantiate(baseConfig);
        copy.hideFlags = HideFlags.HideAndDontSave;
        copy.name = baseConfig.name;
        copy.attachmentBase = baseConfig;
        copy.attachments = fitted;
        Modify(copy, baseConfig, fitted);
        Cache[key] = copy;
        return copy;
    }

    private static void Modify(WeaponConfig copy, WeaponConfig baseConfig, WeaponAttachment fitted)
    {
        if ((fitted & WeaponAttachment.ExtendedMag) != 0)
        {
            copy.magazineSize = ExtendedMagSize(baseConfig);
            copy.reloadTime = baseConfig.reloadTime * ExtendedMagReloadTime;
            copy.tacticalReloadTime = baseConfig.tacticalReloadTime * ExtendedMagReloadTime;
            copy.reloadAmmoTime = baseConfig.reloadAmmoTime * ExtendedMagReloadTime;
        }

        if ((fitted & WeaponAttachment.FastMag) != 0)
            ScaleReload(copy, baseConfig, FastMagReload);

        if ((fitted & WeaponAttachment.DrumMag) != 0)
        {
            copy.magazineSize = DrumMagSize(baseConfig);
            ScaleReload(copy, baseConfig, DrumMagReload);
            copy.switchTimeMultiplier = baseConfig.switchTimeMultiplier * DrumMagSwitch;
        }

        if ((fitted & WeaponAttachment.ArmorPiercing) != 0)
        {
            copy.range = copy.range * ArmorPiercingRange;
            copy.coverPierceDepth = ArmorPiercingDepth;
            copy.coverPierceRetention = ArmorPiercingRetention;
        }

        if ((fitted & WeaponAttachment.VerticalGrip) != 0)
            copy.spreadPerShot = baseConfig.spreadPerShot * VerticalGripSpreadGrowth;

        if ((fitted & WeaponAttachment.AngledGrip) != 0)
            copy.adsSpeed = copy.adsSpeed * AngledGripAdsSpeed;

        if ((fitted & WeaponAttachment.LongBarrel) != 0)
        {
            copy.range = copy.range * LongBarrelRange;
            copy.adsSpeed = copy.adsSpeed * LongBarrelAdsSpeed;
        }

        if ((fitted & WeaponAttachment.Stock) != 0)
        {
            copy.swayAmount = baseConfig.swayAmount * StockSway;
            copy.maxSwayAmount = baseConfig.maxSwayAmount * StockSway;
            copy.bobAmount = baseConfig.bobAmount * StockBob;
        }

        if ((fitted & WeaponAttachment.RedDot) != 0)
        {
            copy.adsSpeed = copy.adsSpeed * RedDotAdsSpeed;
            copy.adsSpread = baseConfig.adsSpread * RedDotAdsSpread;
        }

        if ((fitted & WeaponAttachment.Holographic) != 0)
        {
            copy.adsSpeed = copy.adsSpeed * HoloAdsSpeed;
            copy.adsSpread = baseConfig.adsSpread * HoloAdsSpread;
        }

        if ((fitted & WeaponAttachment.Scope2x) != 0)
            copy.adsSpeed = copy.adsSpeed * Scope2xAdsSpeed;

        if ((fitted & WeaponAttachment.Scope4x) != 0)
            copy.adsSpeed = copy.adsSpeed * Scope4xAdsSpeed;

        if ((fitted & WeaponAttachment.Thermal) != 0)
            copy.adsSpeed = copy.adsSpeed * ThermalAdsSpeed;

        if ((fitted & WeaponAttachment.Suppressor) != 0)
        {
            copy.damage = copy.damage * SuppressorDamage;
            copy.range = copy.range * SuppressorRange;
            copy.fireSoundVolume = baseConfig.fireSoundVolume * SuppressorVolume;
        }

        if ((fitted & WeaponAttachment.Compensator) != 0)
            ScaleRecoil(copy, baseConfig, CompensatorRecoil);
        if ((fitted & WeaponAttachment.MuzzleBrake) != 0)
            ScaleRecoil(copy, baseConfig, MuzzleBrakeRecoil);
    }

    private static void ScaleReload(WeaponConfig copy, WeaponConfig baseConfig, float factor)
    {
        copy.reloadTime = baseConfig.reloadTime * factor;
        copy.tacticalReloadTime = baseConfig.tacticalReloadTime * factor;
        copy.reloadAmmoTime = baseConfig.reloadAmmoTime * factor;
    }

    private static void ScaleRecoil(WeaponConfig copy, WeaponConfig baseConfig, float factor)
    {
        copy.verticalRecoil = baseConfig.verticalRecoil * factor;
        copy.horizontalRecoil = baseConfig.horizontalRecoil * factor;
        copy.gunKickback = baseConfig.gunKickback * factor;
        copy.gunRotationKick = baseConfig.gunRotationKick * factor;
    }

    /// <summary>Loudness of a shot from the muzzle device alone (1 with none or the suppressor, which has its own gain).</summary>
    public static float MuzzleVolume(WeaponConfig config)
    {
        if (Has(config, WeaponAttachment.Compensator))
            return CompensatorVolume;
        if (Has(config, WeaponAttachment.FlashHider))
            return FlashHiderVolume;
        if (Has(config, WeaponAttachment.MuzzleBrake))
            return MuzzleBrakeVolume;
        return 1f;
    }

    /// <summary>How far a shot carries relative to the bare gun: the flash hider muffles it, the others do not change it.</summary>
    public static float MuzzleSoundRange(WeaponConfig config)
    {
        return Has(config, WeaponAttachment.FlashHider) ? FlashHiderRange : 1f;
    }

    /// <summary>Scale of the muzzle flash and its light from the muzzle device alone (the suppressor has its own, see <see cref="SuppressorFlash"/>).</summary>
    public static float MuzzleFlash(WeaponConfig config)
    {
        if (Has(config, WeaponAttachment.Compensator))
            return CompensatorFlash;
        if (Has(config, WeaponAttachment.FlashHider))
            return FlashHiderFlash;
        if (Has(config, WeaponAttachment.MuzzleBrake))
            return MuzzleBrakeFlash;
        return 1f;
    }

    /// <summary>
    /// Bot fit by class: a seeded roll, so a fixed seed gives the same attachments. Always draws eight random values
    /// whatever the weapon allows, so changing the gun (or which of its slots are legal) never shifts later rolls.
    /// Snipers lean on optics (and a stock / suppressor when the optic is already built in), assault and SMG bots lean
    /// on grips and magazines, hybrids mix both. There is no bipod (no prone stance). Magazines stay exclusive.
    /// </summary>
    public static WeaponAttachment RollForBot(System.Random rng, WeaponConfig config, BotClass botClass = BotClass.Assault)
    {
        float magChance = (float)rng.NextDouble();
        float opticChance = (float)rng.NextDouble();
        float muzzleChance = (float)rng.NextDouble();
        float gripChance = (float)rng.NextDouble();
        float stockChance = (float)rng.NextDouble();
        float whichMag = (float)rng.NextDouble();
        float whichGrip = (float)rng.NextDouble();
        float whichMuzzle = (float)rng.NextDouble();

        float wantMag;
        float wantOptic;
        float wantMuzzle;
        float wantGrip;
        float wantStock;
        switch (botClass)
        {
            case BotClass.Sniper:
                wantMag = 0.35f;
                wantOptic = 0.75f;
                wantMuzzle = 0.45f;
                wantGrip = 0.12f;
                wantStock = 0.55f;
                break;
            case BotClass.SMG:
                wantMag = 0.5f;
                wantOptic = 0.28f;
                wantMuzzle = 0.28f;
                wantGrip = 0.48f;
                wantStock = 0.18f;
                break;
            case BotClass.Hybrid:
                wantMag = 0.4f;
                wantOptic = 0.45f;
                wantMuzzle = 0.3f;
                wantGrip = 0.35f;
                wantStock = 0.35f;
                break;
            default:
                wantMag = 0.55f;
                wantOptic = 0.25f;
                wantMuzzle = 0.22f;
                wantGrip = 0.55f;
                wantStock = 0.2f;
                break;
        }

        WeaponAttachment result = WeaponAttachment.None;
        if (magChance < wantMag)
            result |= PickBotMagazine(whichMag, botClass);
        if (opticChance < wantOptic)
            result |= WeaponAttachment.RedDot;
        if (muzzleChance < wantMuzzle)
            result |= PickBotMuzzle(whichMuzzle, botClass);
        if (gripChance < wantGrip)
            result |= whichGrip < 0.55f ? WeaponAttachment.VerticalGrip : WeaponAttachment.AngledGrip;
        if (stockChance < wantStock)
            result |= WeaponAttachment.Stock;
        return Sanitize(config, result);
    }

    private static WeaponAttachment PickBotMagazine(float roll, BotClass botClass)
    {
        // One of the exclusive mag/ammo options. Assault likes capacity; SMG likes fast; snipers lean AP / extended.
        switch (botClass)
        {
            case BotClass.SMG:
                if (roll < 0.45f) return WeaponAttachment.FastMag;
                if (roll < 0.7f) return WeaponAttachment.ExtendedMag;
                if (roll < 0.85f) return WeaponAttachment.DrumMag;
                return WeaponAttachment.ArmorPiercing;
            case BotClass.Sniper:
                if (roll < 0.4f) return WeaponAttachment.ArmorPiercing;
                if (roll < 0.75f) return WeaponAttachment.ExtendedMag;
                if (roll < 0.9f) return WeaponAttachment.FastMag;
                return WeaponAttachment.DrumMag;
            default:
                if (roll < 0.35f) return WeaponAttachment.ExtendedMag;
                if (roll < 0.55f) return WeaponAttachment.DrumMag;
                if (roll < 0.75f) return WeaponAttachment.FastMag;
                return WeaponAttachment.ArmorPiercing;
        }
    }

    private static WeaponAttachment PickBotMuzzle(float roll, BotClass botClass)
    {
        if (botClass == BotClass.Sniper)
            return roll < 0.7f ? WeaponAttachment.Suppressor : WeaponAttachment.FlashHider;
        if (botClass == BotClass.SMG)
        {
            if (roll < 0.35f) return WeaponAttachment.Compensator;
            if (roll < 0.6f) return WeaponAttachment.FlashHider;
            if (roll < 0.8f) return WeaponAttachment.Suppressor;
            return WeaponAttachment.MuzzleBrake;
        }

        if (roll < 0.4f) return WeaponAttachment.Suppressor;
        if (roll < 0.65f) return WeaponAttachment.Compensator;
        if (roll < 0.85f) return WeaponAttachment.MuzzleBrake;
        return WeaponAttachment.FlashHider;
    }

    public static void ClearCache()
    {
        foreach (KeyValuePair<(WeaponConfig, int), WeaponConfig> pair in Cache)
        {
            if (pair.Value == null)
                continue;
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(pair.Value);
            else
                UnityEngine.Object.DestroyImmediate(pair.Value);
        }

        Cache.Clear();
    }
}
