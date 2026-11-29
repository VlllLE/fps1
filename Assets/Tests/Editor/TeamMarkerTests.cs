using NUnit.Framework;
using UnityEngine;

public class TeamMarkerTests
{
    [Test]
    public void Classify_SplitsFriendEnemyAndNeutral()
    {
        Assert.AreEqual(TeamRelation.Friendly, TeamMarkerStyle.Classify(CombatTeam.Attackers, CombatTeam.Attackers));
        Assert.AreEqual(TeamRelation.Friendly, TeamMarkerStyle.Classify(CombatTeam.Defenders, CombatTeam.Defenders));
        Assert.AreEqual(TeamRelation.Enemy, TeamMarkerStyle.Classify(CombatTeam.Attackers, CombatTeam.Defenders));
        Assert.AreEqual(TeamRelation.Enemy, TeamMarkerStyle.Classify(CombatTeam.Defenders, CombatTeam.Attackers));
        Assert.AreEqual(TeamRelation.Neutral, TeamMarkerStyle.Classify(CombatTeam.None, CombatTeam.Attackers));
        Assert.AreEqual(TeamRelation.Neutral, TeamMarkerStyle.Classify(CombatTeam.Attackers, CombatTeam.None));
    }

    [Test]
    public void Colours_FriendsAreBlueAndEnemiesAreRedWhicheverSide()
    {
        Color friend = TeamMarkerStyle.ColorOf(TeamRelation.Friendly);
        Color enemy = TeamMarkerStyle.ColorOf(TeamRelation.Enemy);
        Assert.Greater(friend.b, friend.r + 0.3f);
        Assert.Greater(enemy.r, enemy.b + 0.3f);
        Assert.AreEqual(friend, TeamMarkerStyle.HudColor(CombatTeam.Attackers, CombatTeam.Attackers));
        Assert.AreEqual(friend, TeamMarkerStyle.HudColor(CombatTeam.Defenders, CombatTeam.Defenders));
        Assert.AreEqual(enemy, TeamMarkerStyle.HudColor(CombatTeam.Defenders, CombatTeam.Attackers));
        Assert.AreEqual(enemy, TeamMarkerStyle.HudColor(CombatTeam.Attackers, CombatTeam.Defenders));
        Assert.Greater(TeamMarkerStyle.BodyTint(TeamRelation.Friendly).b, TeamMarkerStyle.BodyTint(TeamRelation.Friendly).r);
        Assert.Greater(TeamMarkerStyle.BodyTint(TeamRelation.Enemy).r, TeamMarkerStyle.BodyTint(TeamRelation.Enemy).b);
    }

    [Test]
    public void Scale_ShrinksWithDistanceButStaysReadable()
    {
        float previous = float.MaxValue;
        for (float d = 0f; d <= 200f; d += 10f)
        {
            float scale = TeamMarkerStyle.Scale(d);
            Assert.LessOrEqual(scale, previous + 1e-5f);
            Assert.GreaterOrEqual(scale, 0.5f);
            previous = scale;
        }

        Assert.Greater(TeamMarkerStyle.Scale(5f), TeamMarkerStyle.Scale(80f) + 0.2f);
    }

    [Test]
    public void Alpha_FadesWithDistanceAndEnemiesAreSubtle()
    {
        Assert.AreEqual(1f, TeamMarkerStyle.Alpha(TeamRelation.Friendly, 10f), 1e-4f);
        Assert.Less(TeamMarkerStyle.Alpha(TeamRelation.Friendly, 150f), 0.7f);
        Assert.Greater(TeamMarkerStyle.Alpha(TeamRelation.Friendly, 150f), 0.3f);
        Assert.LessOrEqual(TeamMarkerStyle.Alpha(TeamRelation.Enemy, 5f), 0.6f);
        Assert.Less(TeamMarkerStyle.Alpha(TeamRelation.Enemy, 5f), TeamMarkerStyle.Alpha(TeamRelation.Friendly, 5f));
    }

    [Test]
    public void IsDrawn_FriendsShowThroughWallsEnemiesOnlyWhenSeen()
    {
        Assert.IsTrue(TeamMarkerStyle.IsDrawn(TeamRelation.Friendly, 40f, true, true), "friend behind a wall");
        Assert.IsFalse(TeamMarkerStyle.IsDrawn(TeamRelation.Friendly, 40f, false, false), "friend off screen");
        Assert.IsFalse(TeamMarkerStyle.IsDrawn(TeamRelation.Friendly, TeamMarkerStyle.FriendlyMaxDistance + 1f, false, true));
        Assert.IsFalse(TeamMarkerStyle.IsDrawn(TeamRelation.Enemy, 20f, true, true), "enemy behind a wall stays hidden");
        Assert.IsTrue(TeamMarkerStyle.IsDrawn(TeamRelation.Enemy, 20f, false, true), "visible enemy gets a subtle marker");
        Assert.IsFalse(TeamMarkerStyle.IsDrawn(TeamRelation.Enemy, TeamMarkerStyle.EnemyMaxDistance + 1f, false, true));
        Assert.IsFalse(TeamMarkerStyle.IsDrawn(TeamRelation.Neutral, 5f, false, true));
    }

    [Test]
    public void Chevron_IsPaintedInTheMiddleAndClearAtTheCorners()
    {
        Texture2D texture = TeamMarkers.BuildChevron(64);
        try
        {
            Assert.AreEqual(64, texture.width);
            Assert.Greater(texture.GetPixel(32, 20).a, 0.9f, "the arm of the chevron is solid");
            Assert.Less(texture.GetPixel(2, 2).a, 0.05f);
            Assert.Less(texture.GetPixel(62, 62).a, 0.05f);
            Assert.Less(texture.GetPixel(32, 62).a, 0.05f, "nothing above the chevron");
        }
        finally
        {
            Object.DestroyImmediate(texture);
        }
    }
}
