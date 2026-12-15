using NUnit.Framework;

public class HuntMatchModelTests
{
    [Test]
    public void Solo_FirstCombatantToTwentyKillsWins()
    {
        var model = new HuntMatchModel(HuntMode.Solo);
        for (int i = 0; i < HuntMatchModel.SoloLimit; i++)
        {
            int victim = 1 + (i % (HuntMatchModel.PlayerCount - 1));
            model.RecordDeath(victim, 0);
            // Victims stay dead until respawn; advance the clock so the next kill counts.
            model.Step(HuntMatchModel.RespawnDelay);
            model.TakeRespawn(victim);
        }

        Assert.IsTrue(model.Finished);
        Assert.AreEqual(0, model.Winner);
        Assert.AreEqual(HuntMatchModel.SoloLimit, model.Score(0));
    }

    [Test]
    public void Squad_TeamScoreCountsTowardFifty()
    {
        var model = new HuntMatchModel(HuntMode.Squad);
        for (int i = 0; i < HuntMatchModel.SquadLimit; i++)
        {
            int victim = HuntMatchModel.SquadSize + (i % HuntMatchModel.SquadSize);
            model.RecordDeath(victim, 1);
            model.Step(HuntMatchModel.RespawnDelay);
            model.TakeRespawn(victim);
        }

        Assert.IsTrue(model.Finished);
        Assert.AreEqual(0, model.Winner);
        Assert.AreEqual(HuntMatchModel.SquadLimit, model.Score(0));
    }

    [Test]
    public void RespawnBecomesAvailableAfterThreeSeconds()
    {
        var model = new HuntMatchModel(HuntMode.Solo);
        model.RecordDeath(0, 1);
        Assert.Greater(model.RespawnIn(0), 0f);
        model.Step(HuntMatchModel.RespawnDelay);
        Assert.AreEqual(0f, model.RespawnIn(0));
        Assert.IsTrue(model.TakeRespawn(0));
    }

    [Test]
    public void TimerExpiryPicksHighestScore()
    {
        var model = new HuntMatchModel(HuntMode.Squad);
        for (int i = 0; i < 10; i++)
            model.RecordDeath(i % HuntMatchModel.SquadSize, 6);
        model.Step(HuntMatchModel.Duration);
        Assert.IsTrue(model.Finished);
        Assert.AreEqual(1, model.Winner);
    }

    [Test]
    public void FriendlyKillDoesNotAwardPoints()
    {
        var model = new HuntMatchModel(HuntMode.Squad);
        model.RecordDeath(2, 3);
        Assert.AreEqual(0, model.Score(0));
        Assert.AreEqual(0, model.Score(1));
    }
}