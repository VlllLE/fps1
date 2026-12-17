/// <summary>Loadout-selectable lethal equipment. Claymore is placed; the others are thrown.</summary>
public enum LethalKind
{
    FragGrenade = 0,
    Semtex = 1,
    ThrowingKnife = 2,
    Claymore = 3
}

/// <summary>Shared stats for lethals — original feel, not a clone of another game's numbers.</summary>
public static class LethalCatalog
{
    public const int StartingCount = 2;

    public static string DisplayName(LethalKind kind)
    {
        switch (kind)
        {
            case LethalKind.Semtex: return "Semtex";
            case LethalKind.ThrowingKnife: return "Throwing Knife";
            case LethalKind.Claymore: return "Claymore";
            default: return "Frag Grenade";
        }
    }

    public static string Id(LethalKind kind)
    {
        switch (kind)
        {
            case LethalKind.Semtex: return "semtex";
            case LethalKind.ThrowingKnife: return "throwing_knife";
            case LethalKind.Claymore: return "claymore";
            default: return "frag_grenade";
        }
    }

    public static bool TryParseId(string id, out LethalKind kind)
    {
        kind = LethalKind.FragGrenade;
        if (string.IsNullOrEmpty(id))
            return false;
        switch (id.Trim().ToLowerInvariant())
        {
            case "frag":
            case "frag_grenade":
            case "grenade":
                kind = LethalKind.FragGrenade;
                return true;
            case "semtex":
                kind = LethalKind.Semtex;
                return true;
            case "knife":
            case "throwing_knife":
                kind = LethalKind.ThrowingKnife;
                return true;
            case "claymore":
            case "mine":
                kind = LethalKind.Claymore;
                return true;
            default:
                return false;
        }
    }

    public static float FuseSeconds(LethalKind kind)
    {
        switch (kind)
        {
            case LethalKind.Semtex: return 1.35f;
            case LethalKind.ThrowingKnife: return 0f;
            case LethalKind.Claymore: return 0f;
            default: return 2.1f;
        }
    }

    public static float ThrowSpeed(LethalKind kind)
    {
        switch (kind)
        {
            case LethalKind.Semtex: return 16f;
            case LethalKind.ThrowingKnife: return 28f;
            default: return 14f;
        }
    }

    public static float BlastRadius(LethalKind kind)
    {
        switch (kind)
        {
            case LethalKind.Semtex: return 4.2f;
            case LethalKind.FragGrenade: return 5.5f;
            case LethalKind.Claymore: return 6.5f;
            default: return 0f;
        }
    }

    public static float BlastDamage(LethalKind kind)
    {
        switch (kind)
        {
            case LethalKind.Semtex: return 140f;
            case LethalKind.FragGrenade: return 115f;
            case LethalKind.Claymore: return 160f;
            case LethalKind.ThrowingKnife: return 100f;
            default: return 100f;
        }
    }

    public static bool SticksOnImpact(LethalKind kind) => kind == LethalKind.Semtex;
}
