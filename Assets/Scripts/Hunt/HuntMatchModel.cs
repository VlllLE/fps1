using System;

public enum HuntMode
{
    None,
    Solo,
    Squad
}

/// <summary>Slot 0 is the player. Solo has ten independent scores; Squad pools each five consecutive slots.</summary>
public sealed class HuntMatchModel
{
    public const int SquadSize = 5;
    public const int PlayerCount = SquadSize * 2;
    public const int BotCount = PlayerCount - 1;
    public const int SoloLimit = 20;
    public const int SquadLimit = 50;
    public const float Duration = 8 * 60f;
    public const float RespawnDelay = 3f;

    private readonly int[] kills = new int[PlayerCount];
    private readonly int[] deaths = new int[PlayerCount];
    private readonly float[] respawnAt = new float[PlayerCount];
    private readonly int[] scores;

    public HuntMode Mode { get; }
    public int Limit => Mode == HuntMode.Solo ? SoloLimit : SquadLimit;
    public float Remaining { get; private set; } = Duration;
    public bool Finished { get; private set; }
    public int Winner { get; private set; } = -1;

    public HuntMatchModel(HuntMode mode)
    {
        if (mode != HuntMode.Solo && mode != HuntMode.Squad)
            throw new ArgumentOutOfRangeException(nameof(mode));
        Mode = mode;
        scores = new int[mode == HuntMode.Solo ? PlayerCount : 2];
    }

    public int Side(int slot) => Mode == HuntMode.Solo ? slot : slot / SquadSize;
    public int Score(int side) => scores[side];
    public int Kills(int slot) => kills[slot];
    public int Deaths(int slot) => deaths[slot];
    public float RespawnIn(int slot) => Math.Max(0f, Remaining - respawnAt[slot]);

    public int BestOpponent
    {
        get
        {
            int best = 1;
            for (int side = 2; side < scores.Length; side++)
            {
                if (scores[side] > scores[best])
                    best = side;
            }

            return best;
        }
    }

    public void RecordDeath(int victim, int killer = -1)
    {
        if (Finished || respawnAt[victim] != 0f)
            return;

        deaths[victim]++;
        respawnAt[victim] = Remaining - RespawnDelay;
        if (killer < 0 || Side(victim) == Side(killer))
            return;

        kills[killer]++;
        int side = Side(killer);
        if (++scores[side] >= Limit)
        {
            Finished = true;
            Winner = side;
        }
    }

    public bool TakeRespawn(int slot)
    {
        if (Finished || respawnAt[slot] == 0f || RespawnIn(slot) > 0f)
            return false;
        respawnAt[slot] = 0f;
        return true;
    }

    public void Step(float seconds)
    {
        if (Finished || seconds <= 0f)
            return;
        Remaining = Math.Max(0f, Remaining - seconds);
        if (Remaining > 0f)
            return;

        Finished = true;
        int best = 0;
        bool tied = false;
        for (int side = 1; side < scores.Length; side++)
        {
            if (scores[side] < scores[best])
                continue;
            tied = scores[side] == scores[best];
            best = side;
        }

        Winner = tied ? -1 : best;
    }
}