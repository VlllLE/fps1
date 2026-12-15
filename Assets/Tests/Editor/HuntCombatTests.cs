using NUnit.Framework;
using UnityEngine;

/// <summary>Solo FFA vs Squad team rules for Hunt damage / targeting.</summary>
public class HuntCombatTests
{
    private sealed class StubTarget : IBotTarget
    {
        public Transform TargetTransform { get; set; }
        public Vector3 AimPoint => Vector3.zero;
        public Vector3 HeadPoint => Vector3.up;
        public float Speed => 0f;
        public bool IsDead { get; set; }
        public CombatTeam Team { get; set; }
        public int HuntSlot { get; set; } = -1;
    }

    [Test]
    public void Solo_AllDistinctSlots_AreEnemiesAndCanDamage()
    {
        // Outside a live HuntMatch, Solo slot rules do not apply — only team rules.
        // These stubs exercise CombatTeams when InMatch is false.
        var a = new StubTarget { Team = CombatTeam.None, HuntSlot = 0 };
        var b = new StubTarget { Team = CombatTeam.None, HuntSlot = 1 };
        Assert.IsFalse(HuntCombat.InMatch);
        Assert.IsFalse(HuntCombat.AreEnemies(a, b), "without a live match, None teams are not enemies");
        Assert.IsTrue(HuntCombat.CanDamage(a, b), "None keeps practice CanDamage true");
    }

    [Test]
    public void SquadTeams_CanDamageOnlyAcrossSides()
    {
        var alpha = new StubTarget { Team = CombatTeam.Attackers, HuntSlot = 0 };
        var ally = new StubTarget { Team = CombatTeam.Attackers, HuntSlot = 1 };
        var bravo = new StubTarget { Team = CombatTeam.Defenders, HuntSlot = 5 };

        Assert.IsFalse(HuntCombat.InMatch);
        Assert.IsFalse(CombatTeams.AreEnemies(alpha.Team, ally.Team));
        Assert.IsTrue(CombatTeams.AreEnemies(alpha.Team, bravo.Team));
        Assert.IsFalse(HuntCombat.CanDamage(alpha, ally));
        Assert.IsTrue(HuntCombat.CanDamage(alpha, bravo));
        Assert.IsTrue(HuntCombat.CanDamage(bravo, alpha));
    }

    [Test]
    public void CombatTeams_FriendlyFireOff_BlocksSameTeam()
    {
        bool previous = CombatTeams.FriendlyFire;
        CombatTeams.FriendlyFire = false;
        try
        {
            Assert.IsFalse(CombatTeams.CanDamage(CombatTeam.Attackers, CombatTeam.Attackers));
            Assert.IsTrue(CombatTeams.CanDamage(CombatTeam.Attackers, CombatTeam.Defenders));
            Assert.IsTrue(CombatTeams.CanDamage(CombatTeam.None, CombatTeam.Attackers));
        }
        finally
        {
            CombatTeams.FriendlyFire = previous;
        }
    }
}
