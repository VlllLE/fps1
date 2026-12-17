using System;
using System.Collections.Generic;

/// <summary>Random display names for Hunt bots (never Alpha/Bravo/Hunter numbered labels).</summary>
public static class HuntGamertags
{
    private static readonly string[] Pool =
    {
        "Vesper", "Khepri", "Luma", "Nyx", "Orbit", "Rook", "Sable", "Torrent",
        "Warden", "Quill", "Fable", "Drift", "Hex", "Ivy", "Jolt", "Knurl",
        "Loom", "Mirage", "Nova", "Opal", "Prism", "Quartz", "Rift", "Solace",
        "Tide", "Umbra", "Vox", "Wisp", "Yarn", "Zephyr", "Ashen", "Brisk",
        "Cipher", "Dusk", "Ember", "Flint", "Gale", "Haze", "Ion", "Jade"
    };

    public static string Pick(System.Random rng, HashSet<string> used)
    {
        if (rng == null)
            rng = new System.Random();
        if (used == null)
            used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int attempt = 0; attempt < Pool.Length * 2; attempt++)
        {
            string name = Pool[rng.Next(Pool.Length)];
            if (used.Add(name))
                return name;
        }

        string fallback = "Operative" + (used.Count + 1);
        used.Add(fallback);
        return fallback;
    }

    public static IReadOnlyList<string> All => Pool;
}
