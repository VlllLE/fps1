using System;

/// <summary>The four classes a bot can be dealt (they mirror the player's class definitions).</summary>
public enum BotClass
{
    Assault,
    SMG,
    Sniper,
    Hybrid
}

/// <summary>Soft hint for the class roll: a mode that knows a bot's job nudges the odds, it never forces a class.</summary>
public enum BotRoleHint
{
    Any,
    Entry,
    Support,
    Anchor,
    Flanker
}

/// <summary>What one bot carries and wears: class, primary, optional sidearm and character look.</summary>
public sealed class BotLoadout
{
    public BotClass Class;
    public WeaponConfig Primary;
    public WeaponConfig Secondary;
    public string Look;
    public string PrimaryToken;
    public string SecondaryToken;
    /// <summary>Attachments fitted to the primary / sidearm. <see cref="Primary"/> and <see cref="Secondary"/> already carry them (they are the fitted copies).</summary>
    public WeaponAttachment PrimaryAttachments;
    public WeaponAttachment SecondaryAttachments;

    public override string ToString()
    {
        return Class + " " + (Primary != null ? Primary.weaponName : "-") + " / " + (Secondary != null ? Secondary.weaponName : "-") + " (" + Look + ")";
    }
}

/// <summary>
/// Rolls bot loadouts. Everything draws from the caller's <see cref="System.Random"/>, so a fixed seed gives the same
/// squad every time (see <c>BotManager.LoadoutSeed</c>). Weapons are named by token ("m4a1", "ump45", ...) and resolved by the
/// caller, so the logic runs without the loadout catalog.
/// </summary>
public static class BotLoadouts
{
    /// <summary>A sniper-class primary gives way to the sidearm when the target is closer than this (metres).</summary>
    public const float CloseRange = 8f;

    /// <summary>How long a bot needs to bring the other gun up.</summary>
    public const float SwapTime = 0.45f;

    private static readonly BotClass[] Classes = { BotClass.Assault, BotClass.SMG, BotClass.Sniper, BotClass.Hybrid };

    private static readonly string[] AssaultPrimary = { "m4a1", "m4a1", "scar", "scar", "lmg" };
    private static readonly string[] SmgPrimary = { "ump45", "ump45", "ump45", "shotgun" };
    private static readonly string[] SniperPrimary = { "bolt", "bolt", "bolt", "dmr" };
    private static readonly string[] HybridPrimary = { "dmr", "dmr", "scar" };

    private static readonly string[] AssaultSecondary = { "ump45", "shotgun" };
    private static readonly string[] SmgSecondary = { "shotgun", "m4a1" };
    private static readonly string[] SniperSecondary = { "ump45", "shotgun", "m4a1" };
    private static readonly string[] HybridSecondary = { "ump45", "shotgun" };

    public static float[] ClassWeights(BotRoleHint hint)
    {
        switch (hint)
        {
            case BotRoleHint.Entry: return new[] { 0.30f, 0.50f, 0.05f, 0.15f };
            case BotRoleHint.Support: return new[] { 0.50f, 0.15f, 0.10f, 0.25f };
            case BotRoleHint.Anchor: return new[] { 0.25f, 0.10f, 0.40f, 0.25f };
            case BotRoleHint.Flanker: return new[] { 0.30f, 0.40f, 0.05f, 0.25f };
            default: return new[] { 0.35f, 0.25f, 0.15f, 0.25f };
        }
    }

    public static BotClass RollClass(Random rng, BotRoleHint hint)
    {
        return Classes[PickIndex(rng, ClassWeights(hint))];
    }

    /// <summary>Operator, Soldier or Ghillie, leaning on the class (snipers like the ghillie suit, SMG users the operator).</summary>
    public static string RollLook(Random rng, BotClass botClass)
    {
        float[] weights;
        switch (botClass)
        {
            case BotClass.Sniper: weights = new[] { 0.20f, 0.20f, 0.60f }; break;
            case BotClass.SMG: weights = new[] { 0.50f, 0.25f, 0.25f }; break;
            case BotClass.Assault: weights = new[] { 0.35f, 0.45f, 0.20f }; break;
            default: weights = new[] { 1f / 3f, 1f / 3f, 1f / 3f }; break;
        }

        string[] looks = { CharacterLooks.Operator, CharacterLooks.Soldier, CharacterLooks.Ghillie };
        return looks[PickIndex(rng, weights)];
    }

    /// <summary>
    /// Rolls a whole loadout. <paramref name="resolve"/> maps a weapon token to its config (null when unavailable); the
    /// roll returns null when no primary of the class can be found at all.
    /// </summary>
    public static BotLoadout Roll(Random rng, Func<string, WeaponConfig> resolve, BotRoleHint hint = BotRoleHint.Any, bool attachments = true)
    {
        if (rng == null)
            throw new ArgumentNullException(nameof(rng));
        if (resolve == null)
            throw new ArgumentNullException(nameof(resolve));

        BotClass botClass = RollClass(rng, hint);
        string look = RollLook(rng, botClass);

        string primaryToken = PickResolvable(rng, PrimaryTokens(botClass), resolve, null, out WeaponConfig primary);
        if (primary == null)
            return null;

        string secondaryToken = PickResolvable(rng, SecondaryTokens(botClass), resolve, primary, out WeaponConfig secondary);

        // Rolled last so the class, look and weapons of a seed never change when attachments are on or off.
        WeaponAttachment primaryFit = WeaponAttachment.None;
        WeaponAttachment secondaryFit = WeaponAttachment.None;
        if (attachments)
        {
            primaryFit = WeaponAttachments.RollForBot(rng, primary, botClass == BotClass.Sniper ? 0.45f : 0.2f);
            secondaryFit = WeaponAttachments.RollForBot(rng, secondary, 0.1f);
        }

        return new BotLoadout
        {
            Class = botClass,
            Primary = WeaponAttachments.Apply(primary, primaryFit),
            Secondary = secondary != null ? WeaponAttachments.Apply(secondary, secondaryFit) : null,
            Look = look,
            PrimaryToken = primaryToken,
            SecondaryToken = secondary != null ? secondaryToken : null,
            PrimaryAttachments = primaryFit,
            SecondaryAttachments = secondary != null ? secondaryFit : WeaponAttachment.None
        };
    }

    public static string[] PrimaryTokens(BotClass botClass)
    {
        switch (botClass)
        {
            case BotClass.SMG: return SmgPrimary;
            case BotClass.Sniper: return SniperPrimary;
            case BotClass.Hybrid: return HybridPrimary;
            default: return AssaultPrimary;
        }
    }

    public static string[] SecondaryTokens(BotClass botClass)
    {
        switch (botClass)
        {
            case BotClass.SMG: return SmgSecondary;
            case BotClass.Sniper: return SniperSecondary;
            case BotClass.Hybrid: return HybridSecondary;
            default: return AssaultSecondary;
        }
    }

    public static bool IsLongRange(WeaponConfig weapon)
    {
        return weapon != null && weapon.weaponType == WeaponType.Sniper;
    }

    /// <summary>
    /// Whether the bot should hold its sidearm now: the primary is empty or reloading, or a sniper-class primary has a
    /// target inside <see cref="CloseRange"/>. The sidearm is only chosen when it can actually shoot, and a small
    /// hysteresis keeps a close-range swap from flickering.
    /// </summary>
    public static bool ShouldUseSecondary(bool usingSecondary, bool primaryUsable, bool secondaryUsable, bool primaryLongRange, bool hasTarget, float targetDistance)
    {
        float closeLimit = usingSecondary ? CloseRange + 3f : CloseRange;
        bool closeSniper = primaryLongRange && hasTarget && targetDistance < closeLimit;
        if (closeSniper && secondaryUsable)
            return true;
        if (!primaryUsable)
            return secondaryUsable || usingSecondary;
        return false;
    }

    private static string PickResolvable(Random rng, string[] tokens, Func<string, WeaponConfig> resolve, WeaponConfig exclude, out WeaponConfig weapon)
    {
        weapon = null;
        int start = rng.Next(tokens.Length);
        for (int i = 0; i < tokens.Length; i++)
        {
            string token = tokens[(start + i) % tokens.Length];
            WeaponConfig candidate = resolve(token);
            if (candidate == null || candidate == exclude)
                continue;
            weapon = candidate;
            return token;
        }

        return null;
    }

    private static int PickIndex(Random rng, float[] weights)
    {
        float total = 0f;
        for (int i = 0; i < weights.Length; i++)
            total += weights[i];

        float roll = (float)rng.NextDouble() * total;
        for (int i = 0; i < weights.Length; i++)
        {
            roll -= weights[i];
            if (roll < 0f)
                return i;
        }

        return weights.Length - 1;
    }
}
