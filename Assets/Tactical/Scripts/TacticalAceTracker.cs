using System.Collections.Generic;

namespace FpsTactical
{
    /// <summary>
    /// Counts the local player's own kills of the opposing squad in one round. The round is an "ace" when every enemy
    /// of it was killed by the player: team kills, kills by a teammate and deaths without a killer never count. Pure
    /// data, so the rules are unit-testable; <see cref="TacticalMatch"/> resets it at every round start (which covers
    /// the side swap and a new match).
    /// </summary>
    public sealed class TacticalAceTracker
    {
        private readonly HashSet<object> victims = new HashSet<object>();

        /// <summary>Enemies the player has to kill this round for an ace.</summary>
        public int EnemyCount { get; private set; }

        /// <summary>Distinct enemies the player killed this round.</summary>
        public int PlayerKills => victims.Count;

        /// <summary>True once this round has been an ace (it shows once per round).</summary>
        public bool Achieved { get; private set; }

        public void BeginRound(int enemyCount)
        {
            victims.Clear();
            EnemyCount = enemyCount < 0 ? 0 : enemyCount;
            Achieved = false;
        }

        /// <summary>
        /// Records one death. Returns true exactly when this kill completes the ace: it was made by the player, it was
        /// an enemy, and it was the last enemy still standing that the player had not already killed.
        /// </summary>
        public bool RecordKill(bool byPlayer, bool victimIsEnemy, object victim)
        {
            if (!byPlayer || !victimIsEnemy || victim == null || Achieved)
                return false;

            victims.Add(victim);
            if (EnemyCount > 0 && victims.Count >= EnemyCount)
            {
                Achieved = true;
                return true;
            }

            return false;
        }
    }
}
