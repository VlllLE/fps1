using NUnit.Framework;

public class HuntLaunchTests
{
    [Test]
    public void Supports_ExcludesLobbyTestRangeAndTrainingMaps()
    {
        Assert.IsFalse(HuntLaunch.Supports(LoadoutPauseMenu.LobbyScene));
        Assert.IsFalse(HuntLaunch.Supports("TestRange"));
        Assert.IsFalse(HuntLaunch.Supports(LoadoutPauseMenu.LobbyScene));
        Assert.IsTrue(HuntLaunch.Supports("Shipment"));
        Assert.IsTrue(HuntLaunch.Supports("Dome"));
        Assert.IsTrue(HuntLaunch.Supports("CityBlock"));
    }

    [Test]
    public void IsLobbyScene_IsCaseInsensitive()
    {
        Assert.IsTrue(HuntLaunch.IsLobbyScene("lobby"));
        Assert.IsFalse(HuntLaunch.IsLobbyScene("Dome"));
    }
}