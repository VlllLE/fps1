using FpsTactical;
using NUnit.Framework;

public class TacticalAceTests
{
    private static object Foe(int i) => "Bravo " + i;

    [Test]
    public void PlayerKillingEveryEnemy_IsAnAce_OnTheLastKillOnly()
    {
        var ace = new TacticalAceTracker();
        ace.BeginRound(4);

        Assert.IsFalse(ace.RecordKill(true, true, Foe(1)));
        Assert.IsFalse(ace.RecordKill(true, true, Foe(2)));
        Assert.IsFalse(ace.RecordKill(true, true, Foe(3)));
        Assert.AreEqual(3, ace.PlayerKills);
        Assert.IsFalse(ace.Achieved);

        Assert.IsTrue(ace.RecordKill(true, true, Foe(4)));
        Assert.IsTrue(ace.Achieved);
        Assert.AreEqual(4, ace.PlayerKills);
    }

    [Test]
    public void ATeammateFinishing_IsNoAce()
    {
        var ace = new TacticalAceTracker();
        ace.BeginRound(4);

        ace.RecordKill(true, true, Foe(1));
        ace.RecordKill(true, true, Foe(2));
        ace.RecordKill(true, true, Foe(3));
        Assert.IsFalse(ace.RecordKill(false, true, Foe(4)), "a teammate made the last kill");
        Assert.IsFalse(ace.Achieved);
        Assert.AreEqual(3, ace.PlayerKills);
    }

    [Test]
    public void TeamKills_AndKillsOfTeammates_DoNotCount()
    {
        var ace = new TacticalAceTracker();
        ace.BeginRound(4);

        Assert.IsFalse(ace.RecordKill(true, false, "Alpha 2"), "the player's own team kill");
        for (int i = 1; i <= 3; i++)
            Assert.IsFalse(ace.RecordKill(true, true, Foe(i)));
        Assert.IsFalse(ace.RecordKill(true, false, "Alpha 3"));
        Assert.AreEqual(3, ace.PlayerKills);
        Assert.IsFalse(ace.Achieved);
    }

    [Test]
    public void TheSameEnemyIsCountedOnce_AndANullVictimIsIgnored()
    {
        var ace = new TacticalAceTracker();
        ace.BeginRound(2);

        Assert.IsFalse(ace.RecordKill(true, true, Foe(1)));
        Assert.IsFalse(ace.RecordKill(true, true, Foe(1)));
        Assert.IsFalse(ace.RecordKill(true, true, null));
        Assert.AreEqual(1, ace.PlayerKills);
        Assert.IsTrue(ace.RecordKill(true, true, Foe(2)));
    }

    [Test]
    public void BeginRound_ResetsTheCountAndTheAce()
    {
        var ace = new TacticalAceTracker();
        ace.BeginRound(2);
        ace.RecordKill(true, true, Foe(1));
        Assert.IsTrue(ace.RecordKill(true, true, Foe(2)));

        ace.BeginRound(2);
        Assert.AreEqual(0, ace.PlayerKills);
        Assert.IsFalse(ace.Achieved);
        Assert.IsFalse(ace.RecordKill(true, true, Foe(1)), "kills of the earlier round do not carry over");
        Assert.IsTrue(ace.RecordKill(true, true, Foe(2)));
    }

    [Test]
    public void AnAceShowsOncePerRound()
    {
        var ace = new TacticalAceTracker();
        ace.BeginRound(1);
        Assert.IsTrue(ace.RecordKill(true, true, Foe(1)));
        Assert.IsFalse(ace.RecordKill(true, true, Foe(2)), "an extra victim does not raise it twice");
    }

    [Test]
    public void NoEnemies_IsNeverAnAce()
    {
        var ace = new TacticalAceTracker();
        ace.BeginRound(0);
        Assert.IsFalse(ace.RecordKill(true, true, Foe(1)));
        ace.BeginRound(-3);
        Assert.AreEqual(0, ace.EnemyCount);
    }

    [Test]
    public void HudText_NamesTheAceAndTheEnemyCount()
    {
        Assert.AreEqual("ACED", TacticalHudText.AcedTitle);
        Assert.AreEqual("ALL 4 ENEMIES ELIMINATED BY YOU", TacticalHudText.AcedSubtitle(4));
        Assert.AreEqual("THE ENEMY WENT DOWN TO YOU", TacticalHudText.AcedSubtitle(1));
        Assert.GreaterOrEqual(TacticalHudText.AcedSeconds, 2f);
        Assert.LessOrEqual(TacticalHudText.AcedSeconds, 5f);
    }

    [Test]
    public void Sting_IsAShortAudibleClipWithoutClipping()
    {
        float[] data = TacticalAcedSting.Generate(TacticalAcedSting.SampleRate);
        float peak = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            Assert.IsFalse(float.IsNaN(data[i]));
            peak = System.Math.Max(peak, System.Math.Abs(data[i]));
        }

        Assert.Greater(peak, 0.2f, "audible");
        Assert.LessOrEqual(peak, 1f, "no clipping");
        Assert.Less(TacticalAcedSting.Seconds, 1.5f, "a short sting");
    }
}
