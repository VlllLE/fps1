using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The attachments a weapon can carry. One per slot: a magazine, a sight and a muzzle device, so any combination of
/// the three can be fitted to a weapon that allows them.
/// </summary>
[Flags]
public enum WeaponAttachment
{
    None = 0,
    ExtendedMag = 1,
    RedDot = 2,
    Suppressor = 4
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

    private static readonly WeaponAttachment[] All = { WeaponAttachment.ExtendedMag, WeaponAttachment.RedDot, WeaponAttachment.Suppressor };
    private static readonly Dictionary<(WeaponConfig, int), WeaponConfig> Cache = new Dictionary<(WeaponConfig, int), WeaponConfig>();

    public static IReadOnlyList<WeaponAttachment> Kinds => All;

    public static string DisplayName(WeaponAttachment attachment)
    {
        switch (attachment)
        {
            case WeaponAttachment.ExtendedMag: return "Extended Mag";
            case WeaponAttachment.RedDot: return "Red Dot Sight";
            case WeaponAttachment.Suppressor: return "Suppressor";
            default: return "None";
        }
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
            case WeaponAttachment.RedDot:
                return "Red dot reticle when aiming. Aims " + Mathf.RoundToInt((1f - RedDotAdsSpeed) * 100f) + "% faster, aimed spread "
                    + Mathf.RoundToInt((1f - RedDotAdsSpread) * 100f) + "% tighter";
            case WeaponAttachment.Suppressor:
                return "Quiet, hidden flash and faint tracer. Damage " + Percent(SuppressorDamage, true) + ", range " + Percent(SuppressorRange, true);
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
                return !source.perShellReload && source.magazineSize > 1;
            case WeaponAttachment.RedDot:
                return ScopeProfile.For(source) == null;
            case WeaponAttachment.Suppressor:
                return true;
            default:
                return false;
        }
    }

    /// <summary>The subset of <paramref name="requested"/> the weapon accepts.</summary>
    public static WeaponAttachment Sanitize(WeaponConfig config, WeaponAttachment requested)
    {
        WeaponAttachment result = WeaponAttachment.None;
        for (int i = 0; i < All.Length; i++)
        {
            if ((requested & All[i]) != 0 && IsAllowed(config, All[i]))
                result |= All[i];
        }

        return result;
    }

    /// <summary>The attachments the weapon accepts, in menu order.</summary>
    public static List<WeaponAttachment> AllowedFor(WeaponConfig config)
    {
        var list = new List<WeaponAttachment>(3);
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

        if ((fitted & WeaponAttachment.RedDot) != 0)
        {
            copy.adsSpeed = baseConfig.adsSpeed * RedDotAdsSpeed;
            copy.adsSpread = baseConfig.adsSpread * RedDotAdsSpread;
        }

        if ((fitted & WeaponAttachment.Suppressor) != 0)
        {
            copy.damage = baseConfig.damage * SuppressorDamage;
            copy.range = baseConfig.range * SuppressorRange;
            copy.damageFalloff = ScaleCurveTime(baseConfig.damageFalloff, SuppressorRange);
            copy.fireSoundVolume = baseConfig.fireSoundVolume * SuppressorVolume;
        }
    }

    private static AnimationCurve ScaleCurveTime(AnimationCurve curve, float factor)
    {
        if (curve == null || curve.length == 0)
            return curve;

        Keyframe[] keys = curve.keys;
        for (int i = 0; i < keys.Length; i++)
        {
            keys[i].time *= factor;
            keys[i].inTangent /= factor;
            keys[i].outTangent /= factor;
        }

        return new AnimationCurve(keys);
    }

    /// <summary>Bot fit: a seeded roll, so a fixed seed gives the same attachments. Draws a fixed number of values whatever the weapon allows.</summary>
    public static WeaponAttachment RollForBot(System.Random rng, WeaponConfig config, float suppressorChance = 0.2f)
    {
        float mag = (float)rng.NextDouble();
        float sight = (float)rng.NextDouble();
        float muzzle = (float)rng.NextDouble();

        WeaponAttachment result = WeaponAttachment.None;
        if (mag < 0.25f)
            result |= WeaponAttachment.ExtendedMag;
        if (sight < 0.3f)
            result |= WeaponAttachment.RedDot;
        if (muzzle < suppressorChance)
            result |= WeaponAttachment.Suppressor;
        return Sanitize(config, result);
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
