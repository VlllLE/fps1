using NUnit.Framework;

public class HuntStimModelTests
{
    [Test]
    public void TryUse_StartsFifteenSecondRecharge()
    {
        var model = new HuntStimModel();
        model.Reset(0f);
        Assert.IsTrue(model.IsReady);
        Assert.IsTrue(model.TryUse(1f));
        Assert.IsFalse(model.IsReady);
        Assert.AreEqual(HuntStimModel.RechargeSeconds, model.Remaining, 0.001f);

        model.Step(1f + HuntStimModel.RechargeSeconds - 0.01f);
        Assert.IsFalse(model.IsReady);
        model.Step(1f + HuntStimModel.RechargeSeconds);
        Assert.IsTrue(model.IsReady);
        Assert.AreEqual(1f, model.Recharge01, 0.001f);
    }

    [Test]
    public void TryUse_WhileRecharging_Fails()
    {
        var model = new HuntStimModel();
        model.Reset(0f);
        Assert.IsTrue(model.TryUse(0f));
        Assert.IsFalse(model.TryUse(1f));
        Assert.Greater(model.Remaining, 0f);
    }
}
