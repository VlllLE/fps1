using FpsTactical;
using NUnit.Framework;
using UnityEngine;

public class BombMarkerTests
{
    [Test]
    public void CarriedBomb_IsShownToAttackersExceptTheCarrier_AndNeverToDefenders()
    {
        Assert.IsTrue(BombMarkerStyle.Shown(BombState.Carried, CombatTeam.Attackers, false, false));
        Assert.IsFalse(BombMarkerStyle.Shown(BombState.Carried, CombatTeam.Attackers, true, false), "the carrier does not see a marker over himself");
        Assert.IsFalse(BombMarkerStyle.Shown(BombState.Carried, CombatTeam.Defenders, false, false));
        Assert.IsFalse(BombMarkerStyle.Shown(BombState.Carried, CombatTeam.Defenders, false, true));
    }

    [Test]
    public void CarriedBomb_IsShownThroughWallsToAttackers()
    {
        Assert.IsTrue(BombMarkerStyle.Shown(BombState.Carried, CombatTeam.Attackers, false, true));
    }

    [Test]
    public void DroppedBomb_IsShownToAttackersThroughWalls_AndToDefendersOnlyInSight()
    {
        Assert.IsTrue(BombMarkerStyle.Shown(BombState.Dropped, CombatTeam.Attackers, false, true));
        Assert.IsTrue(BombMarkerStyle.Shown(BombState.Dropped, CombatTeam.Attackers, false, false));
        Assert.IsTrue(BombMarkerStyle.Shown(BombState.Dropped, CombatTeam.Defenders, false, false));
        Assert.IsFalse(BombMarkerStyle.Shown(BombState.Dropped, CombatTeam.Defenders, false, true));
    }

    [Test]
    public void PlantedBomb_IsShownToEverybody_EvenBehindWalls()
    {
        foreach (CombatTeam side in new[] { CombatTeam.Attackers, CombatTeam.Defenders })
        {
            Assert.IsTrue(BombMarkerStyle.Shown(BombState.Planted, side, false, true));
            Assert.IsTrue(BombMarkerStyle.Shown(BombState.Planted, side, true, false));
        }
    }

    [Test]
    public void NoBomb_ShowsNoMarker()
    {
        foreach (BombState state in new[] { BombState.Defused, BombState.Exploded })
            Assert.IsFalse(BombMarkerStyle.Shown(state, CombatTeam.Attackers, false, false), state.ToString());
    }

    [Test]
    public void IsDrawn_NeedsVisibility_ScreenAndRange()
    {
        Assert.IsTrue(BombMarkerStyle.IsDrawn(true, 30f, true));
        Assert.IsFalse(BombMarkerStyle.IsDrawn(false, 30f, true));
        Assert.IsFalse(BombMarkerStyle.IsDrawn(true, 30f, false));
        Assert.IsFalse(BombMarkerStyle.IsDrawn(true, BombMarkerStyle.MaxDistance + 1f, true));
        Assert.IsTrue(BombMarkerStyle.IsDrawn(true, BombMarkerStyle.MaxDistance, true));
        Assert.Greater(BombMarkerStyle.MaxDistance, 100f, "the objective stays visible far beyond team marker range");
    }

    [Test]
    public void Scale_ShrinksWithDistance_AndStaysBiggerThanTeamMarkers()
    {
        float previous = float.MaxValue;
        foreach (float d in new[] { 2f, 10f, 30f, 80f, 200f })
        {
            float s = BombMarkerStyle.Scale(d, BombState.Dropped);
            Assert.LessOrEqual(s, previous + 0.0001f, "distance " + d);
            Assert.Greater(s, 0.25f, "still readable at " + d);
            Assert.GreaterOrEqual(s, TeamMarkerStyle.Scale(d), "bomb marker is not smaller than a team marker at " + d);
            previous = s;
        }

        Assert.Greater(BombMarkerStyle.Scale(50f, BombState.Planted), BombMarkerStyle.Scale(50f, BombState.Dropped));
    }

    [Test]
    public void Alpha_FadesButNeverVanishes()
    {
        Assert.AreEqual(1f, BombMarkerStyle.Alpha(5f), 0.001f);
        Assert.Less(BombMarkerStyle.Alpha(300f), BombMarkerStyle.Alpha(50f));
        Assert.GreaterOrEqual(BombMarkerStyle.Alpha(BombMarkerStyle.MaxDistance), 0.5f);
    }

    [Test]
    public void Heights_PutTheCarrierMarkerAboveTheTeamChevron()
    {
        Assert.Greater(BombMarkerStyle.HeightOf(BombState.Carried), 2.4f);
        Assert.Less(BombMarkerStyle.HeightOf(BombState.Dropped), 1.5f);
        Assert.Less(BombMarkerStyle.HeightOf(BombState.Planted), 2f);
    }

    [Test]
    public void Labels_NameTheBomb_TheDistance_AndTheFuse()
    {
        Assert.AreEqual("BOMB  22m", BombMarkerStyle.Label(BombState.Carried, null, 0f, 22.2f));
        Assert.AreEqual("DROPPED BOMB  12m", BombMarkerStyle.Label(BombState.Dropped, null, 0f, 11.6f));
        string planted = BombMarkerStyle.Label(BombState.Planted, "A", 32f, 40f);
        StringAssert.StartsWith("BOMB A", planted);
        StringAssert.Contains("0:32", planted);
        StringAssert.Contains("0:05", BombMarkerStyle.Label(BombState.Planted, "B", 5f, 4f));
    }

    [Test]
    public void MarkerColour_IsYellow()
    {
        Color c = BombMarkerStyle.Color;
        Assert.Greater(c.r, 0.9f);
        Assert.Greater(c.g, 0.7f);
        Assert.Less(c.b, 0.3f);
    }
}
