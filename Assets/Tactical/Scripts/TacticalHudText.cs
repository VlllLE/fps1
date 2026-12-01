using UnityEngine;

namespace FpsTactical
{
    /// <summary>Wording and sizing rules of the tactical HUD, kept free of IMGUI so they can be unit-tested.</summary>
    public static class TacticalHudText
    {
        public const float MinUiWidth = GuiScale.MinUiWidth;
        public const float BaseUiHeight = GuiScale.BaseUiHeight;

        /// <summary>
        /// Scale of the IMGUI HUD: 1 at 720p landscape, bigger on tall or high-resolution screens, and small enough that
        /// a narrow portrait phone screen still has at least <see cref="MinUiWidth"/> virtual pixels across.
        /// </summary>
        public static float ResolveScale(float screenWidth, float screenHeight)
        {
            return GuiScale.Resolve(screenWidth, screenHeight);
        }

        /// <summary>Whole seconds, rounded up, as m:ss.</summary>
        public static string Clock(float seconds)
        {
            int total = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            return (total / 60) + ":" + (total % 60).ToString("00");
        }

        public static string SideName(CombatTeam side)
        {
            switch (side)
            {
                case CombatTeam.Attackers: return "ATTACK";
                case CombatTeam.Defenders: return "DEFEND";
                default: return string.Empty;
            }
        }

        public static string SquadName(int squad)
        {
            return squad == 0 ? "ALPHA" : "BRAVO";
        }

        public static string PhaseLabel(TacticalPhase phase)
        {
            switch (phase)
            {
                case TacticalPhase.ClassSelect: return "CLASS SELECT";
                case TacticalPhase.Live: return "LIVE";
                case TacticalPhase.RoundEnd: return "ROUND OVER";
                case TacticalPhase.MatchEnd: return "MATCH OVER";
                default: return string.Empty;
            }
        }

        public static string RoleHint(CombatTeam side)
        {
            if (side == CombatTeam.Attackers)
                return "Plant the bomb at site A or B";
            if (side == CombatTeam.Defenders)
                return "Stop the bomb being planted, defuse it if it is";
            return string.Empty;
        }

        public static string BombLine(BombState state, string site, bool playerCarries, string carrierName, bool playerAttacks, float fuseRemaining)
        {
            switch (state)
            {
                case BombState.Carried:
                    if (playerCarries)
                        return "YOU HAVE THE BOMB";
                    if (playerAttacks)
                        return string.IsNullOrEmpty(carrierName) ? "BOMB CARRIED" : carrierName + " HAS THE BOMB";
                    return "BOMB NOT PLANTED";
                case BombState.Dropped:
                    return "BOMB DROPPED";
                case BombState.Planted:
                    return "BOMB PLANTED " + site + "  " + Clock(fuseRemaining);
                case BombState.Defused:
                    return "BOMB DEFUSED";
                case BombState.Exploded:
                    return "BOMB EXPLODED";
                default:
                    return string.Empty;
            }
        }

        /// <summary>One-line call to action shown while class select is open, so starting the round is never a guess.</summary>
        public static string StartHint(float remaining)
        {
            return "CLICK READY OR PRESS ENTER TO START  -  AUTO-START IN " + Clock(remaining);
        }

        public static string ReadyButtonLabel(float remaining)
        {
            return "READY - START ROUND   [ENTER]   " + Clock(remaining);
        }

        /// <summary>Spawned-bots state of the match: how many combatants are in the world next to the player.</summary>
        public static string BotsLine(int spawned, int expected)
        {
            if (spawned <= 0)
                return "NO BOTS SPAWNED";
            if (spawned < expected)
                return "BOTS SPAWNED: " + spawned + " OF " + expected;
            return "BOTS SPAWNED: " + spawned + " READY";
        }

        /// <summary>Pre-match status: the bots are being spawned, or the reason the match could not start.</summary>
        public static string PreMatchLine(bool failed, string failure, float waited)
        {
            if (failed)
                return "TACTICAL MATCH NOT STARTED: " + (string.IsNullOrEmpty(failure) ? "unknown reason" : failure);
            return "PREPARING MATCH - SPAWNING BOTS... " + Mathf.FloorToInt(Mathf.Max(0f, waited)) + "s";
        }

        public static string RoundTitle(bool won)
        {
            return won ? "ROUND WON" : "ROUND LOST";
        }

        public const string AcedTitle = "ACED";

        /// <summary>Seconds the ACED popup stays on screen.</summary>
        public const float AcedSeconds = 3f;

        public static string AcedSubtitle(int enemies)
        {
            return enemies == 1 ? "THE ENEMY WENT DOWN TO YOU" : "ALL " + enemies + " ENEMIES ELIMINATED BY YOU";
        }

        public static string MatchTitle(bool won)
        {
            return won ? "VICTORY" : "DEFEAT";
        }

        public static string ActionHint(bool plantable, bool defusable)
        {
            if (plantable)
                return "HOLD E TO PLANT";
            if (defusable)
                return "HOLD E TO DEFUSE";
            return null;
        }

        public static string ProgressLabel(bool planting, bool byPlayer)
        {
            if (planting)
                return byPlayer ? "PLANTING" : "BOMB BEING PLANTED";
            return byPlayer ? "DEFUSING" : "BOMB BEING DEFUSED";
        }
    }
}
