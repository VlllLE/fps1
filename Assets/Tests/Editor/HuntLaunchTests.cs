using NUnit.Framework;

public class HuntLaunchTests
{
    [Test]
    public void Supports_ExcludesTestRange_IncludesDome()
    {
        Assert.IsFalse(HuntLaunch.Supports("TestRange"));
        Assert.IsTrue(HuntLaunch.Supports("Dome"));
        Assert.IsTrue(HuntLaunch.Supports("Shipment"));
        Assert.IsFalse(HuntLaunch.Supports("NotARealMap"));
    }

    [Test]
    public void TryLaunch_ReturnsFalse_ForNoneMode()
    {
        Assert.IsFalse(HuntLaunch.TryLaunch(HuntMode.None, "Dome"));
    }
}