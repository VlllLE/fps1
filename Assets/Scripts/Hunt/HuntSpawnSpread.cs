using System.Collections.Generic;
using UnityEngine;

/// <summary>Builds a spread-out Solo Hunt spawn set so players and bots are not stacked on the same pads.</summary>
public static class HuntSpawnSpread
{
    public const float MinSeparation = 6f;
    public const int DesiredSoloCount = 16;

    public readonly struct Point
    {
        public readonly Vector3 Position;
        public readonly float Yaw;

        public Point(Vector3 position, float yaw)
        {
            Position = position;
            Yaw = yaw;
        }
    }

    /// <summary>
    /// Returns at least <see cref="DesiredSoloCount"/> points when possible, preferring existing FFA pads and
    /// filling gaps with offsets from attacker/defender/player pads.
    /// </summary>
    public static List<Point> BuildSoloPoints(HuntSpawns.Layout layout, int desiredCount = DesiredSoloCount)
    {
        var seeds = new List<Point>();
        if (layout == null)
            return seeds;

        AddAll(seeds, layout.FreeForAll);
        AddAll(seeds, layout.Attackers);
        AddAll(seeds, layout.Defenders);
        if (layout.PlayerSpawn != null)
            seeds.Add(FromTransform(layout.PlayerSpawn));

        var picked = new List<Point>(desiredCount);
        for (int i = 0; i < seeds.Count; i++)
            TryAddSpread(picked, seeds[i], MinSeparation);

        // Offset ring around each seed until we have enough distinct pads.
        Vector3[] offsets =
        {
            new Vector3(8f, 0f, 0f), new Vector3(-8f, 0f, 0f), new Vector3(0f, 0f, 8f), new Vector3(0f, 0f, -8f),
            new Vector3(6f, 0f, 6f), new Vector3(-6f, 0f, 6f), new Vector3(6f, 0f, -6f), new Vector3(-6f, 0f, -6f),
            new Vector3(12f, 0f, 4f), new Vector3(-12f, 0f, -4f), new Vector3(4f, 0f, 12f), new Vector3(-4f, 0f, -12f)
        };

        for (int round = 0; round < 3 && picked.Count < desiredCount; round++)
        {
            int seedCount = seeds.Count;
            for (int s = 0; s < seedCount && picked.Count < desiredCount; s++)
            {
                Point seed = seeds[s];
                for (int o = 0; o < offsets.Length && picked.Count < desiredCount; o++)
                {
                    Vector3 pos = seed.Position + offsets[o] * (1f + round * 0.5f);
                    TryAddSpread(picked, new Point(pos, seed.Yaw + (o * 30f)), MinSeparation * 0.85f);
                }
            }
        }

        if (picked.Count == 0 && layout.PlayerSpawn != null)
            picked.Add(FromTransform(layout.PlayerSpawn));

        return picked;
    }

    /// <summary>True when every pairwise horizontal distance in <paramref name="points"/> is at least <paramref name="minSeparation"/> (or fewer than 2 points).</summary>
    public static bool IsSpread(IReadOnlyList<Point> points, float minSeparation = MinSeparation)
    {
        if (points == null || points.Count < 2)
            return true;
        float minSq = minSeparation * minSeparation;
        for (int i = 0; i < points.Count; i++)
        {
            for (int j = i + 1; j < points.Count; j++)
            {
                Vector3 a = points[i].Position;
                Vector3 b = points[j].Position;
                float dx = a.x - b.x;
                float dz = a.z - b.z;
                if (dx * dx + dz * dz < minSq)
                    return false;
            }
        }

        return true;
    }

    /// <summary>Picks an index in <paramref name="pool"/> farthest from <paramref name="occupied"/> when possible.</summary>
    public static int PickFarthest(IReadOnlyList<Point> pool, IReadOnlyList<Vector3> occupied, System.Random rng)
    {
        if (pool == null || pool.Count == 0)
            return -1;
        if (occupied == null || occupied.Count == 0)
            return rng != null ? rng.Next(pool.Count) : 0;

        int best = 0;
        float bestScore = float.MinValue;
        for (int i = 0; i < pool.Count; i++)
        {
            float nearest = float.MaxValue;
            Vector3 p = pool[i].Position;
            for (int o = 0; o < occupied.Count; o++)
            {
                float dx = p.x - occupied[o].x;
                float dz = p.z - occupied[o].z;
                float d = dx * dx + dz * dz;
                if (d < nearest)
                    nearest = d;
            }

            if (nearest > bestScore)
            {
                bestScore = nearest;
                best = i;
            }
        }

        return best;
    }

    private static void AddAll(List<Point> list, List<Transform> transforms)
    {
        if (transforms == null)
            return;
        for (int i = 0; i < transforms.Count; i++)
        {
            if (transforms[i] != null)
                list.Add(FromTransform(transforms[i]));
        }
    }

    private static Point FromTransform(Transform t)
    {
        return new Point(t.position, t.eulerAngles.y);
    }

    private static void TryAddSpread(List<Point> list, Point candidate, float minSeparation)
    {
        float minSq = minSeparation * minSeparation;
        for (int i = 0; i < list.Count; i++)
        {
            float dx = list[i].Position.x - candidate.Position.x;
            float dz = list[i].Position.z - candidate.Position.z;
            if (dx * dx + dz * dz < minSq)
                return;
        }

        list.Add(candidate);
    }
}
