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

/// <summary>
/// What one bot carries and wears: class, a primary gun and a character look. Like the player, a bot's secondary is
/// always the karambit; it never carries a second gun (and does not use the knife).
/// </summary>
public sealed class BotLoadout
{
    public BotClass Class;
    public WeaponConfig Primary;
    public string Look;
    public string PrimaryToken;
    /// <summary>Attachments fitted to the primary. <see cref="Primary"/> already carries them (it is the fitted copy).</summary>
    public WeaponAttachment PrimaryAttachments;

    public override string ToString()
    {
        return Class + " " + (Primary != null ? Primary.weaponName : "-") + " (" + Look + ")";
    }
}

/// <summary>
/// Rolls bot loadouts. Everything draws from the caller's <see cref="System.Random"/>, so a fixed seed gives the same
/// squad every time (see <c>BotManager.LoadoutSeed</c>). Weapons are named by token ("m4a1", "ump45", ...) and resolved by the
/// caller, so the logic runs without the loadout catalog.
/// </summary>
public static class BotLoadouts
{
    private static readonly BotClass[] Classes = { BotClass.Assault, BotClass.SMG, BotClass.Sniper, BotClass.Hybrid };

    private static readonly string[] AssaultPrimary = { "m4a1", "m4a1", "scar", "scar", "lmg" };
    private static readonly string[] SmgPrimary = { "ump45", "ump45", "ump45", "shotgun" };
    private static readonly string[] SniperPrimary = { "bolt", "bolt", "bolt", "dmr" };
    private static readonly string[] HybridPrimary = { "dmr", "dmr", "scar" };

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

        // Rolled last so the class, look and weapon of a seed never change when attachments are on or off.
        WeaponAttachment primaryFit = WeaponAttachment.None;
        if (attachments)
            primaryFit = WeaponAttachments.RollForBot(rng, primary, botClass == BotClass.Sniper ? 0.45f : 0.2f);

        return new BotLoadout
        {
            Class = botClass,
            Primary = WeaponAttachments.Apply(primary, primaryFit),
            Look = look,
            PrimaryToken = primaryToken,
            PrimaryAttachments = primaryFit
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
