using FpsMaps;
using FpsMaps.CityBlock;
using NUnit.Framework;

/// <summary>City Block layout data: plant zones, yards, bomb kits and routes.</summary>
public class CityBlockTacticalLayoutTests : TacticalMapLayoutTestBase
{
    protected override TacticalMapData CreateLayout() => CityBlockLayout.Create();
    protected override int HazardSurface => (int)CityBlockSurface.Hazard;
    protected override int ExplosiveSurface => (int)CityBlockSurface.Explosive;
    protected override int BeaconSurface => (int)CityBlockSurface.Beacon;

    [Test]
    public void Layout_HasEnterableBuildingsAndCentralSquare()
    {
        Assert.IsNotNull(layout.FindArea("CivicSquare"));
        Assert.IsNotNull(layout.FindArea("WestTenement"));
        Assert.IsNotNull(layout.FindArea("Cinema"));
        Assert.IsNotNull(layout.FindArea("MunicipalHall"));
        Assert.IsNotNull(layout.FindWaypoint("Square_Monument"));
        Assert.IsNotNull(layout.FindWaypoint("Tenement_Balcony"));
        Assert.IsNotNull(layout.FindWaypoint("Cinema_Balcony"));
        Assert.IsNotNull(layout.FindWaypoint("Hall_In"));
        Assert.GreaterOrEqual(layout.Blocks.Count, 200);
    }
}
