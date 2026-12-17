using System.Collections.Generic;
using UnityEngine;

/// <summary>Rolling kill lines for Solo/Squad Hunt HUD.</summary>
public sealed class HuntKillFeed
{
    public readonly struct Entry
    {
        public readonly string Killer;
        public readonly string Victim;
        public readonly float Time;
        public readonly bool FriendlyKiller;
        public readonly bool FriendlyVictim;

        public Entry(string killer, string victim, float time, bool friendlyKiller, bool friendlyVictim)
        {
            Killer = killer ?? string.Empty;
            Victim = victim ?? string.Empty;
            Time = time;
            FriendlyKiller = friendlyKiller;
            FriendlyVictim = friendlyVictim;
        }
    }

    public const float VisibleSeconds = 7f;
    public const int MaxEntries = 6;

    private readonly List<Entry> entries = new List<Entry>(MaxEntries);

    public IReadOnlyList<Entry> Entries => entries;

    public void Record(string killer, string victim, float time, bool friendlyKiller = false, bool friendlyVictim = false)
    {
        entries.Insert(0, new Entry(killer, victim, time, friendlyKiller, friendlyVictim));
        while (entries.Count > MaxEntries)
            entries.RemoveAt(entries.Count - 1);
    }

    public void Clear() => entries.Clear();

    public void Prune(float now)
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            if (now - entries[i].Time > VisibleSeconds)
                entries.RemoveAt(i);
        }
    }
}
