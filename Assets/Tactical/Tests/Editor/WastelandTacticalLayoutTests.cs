using System.Linq;
using FpsMaps;
using FpsMaps.Wasteland;
using NUnit.Framework;
using UnityEngine;

/// <summary>Wasteland layout checks: the shared tactical setup plus its landmarks.</summary>
public class WastelandTacticalLayoutTests : TacticalMapLayoutTestBase
{
    protected override TacticalMapData CreateLayout() => WastelandLayout.Create();
    protected override int HazardSurface => (int)WastelandSurface.Hazard;
    protected override int ExplosiveSurface => (int)WastelandSurface.Explosive;
    protected override int BeaconSurface => (int)WastelandSurface.Beacon;

    [Test]
    public void Landmarks_ThreeRoutesAndABuilding()
    {
        Assert.AreEqual(3, layout.Areas.Count(a => a.Kind == "Lane"));
        Assert.AreEqual(1, layout.Areas.Count(a => a.Kind == "Building"));
        Assert.AreEqual(2, layout.Areas.Count(a => a.Kind == "Site"));
        foreach (string area in new[] { "Highway", "CoolingTower", "BunkerLine", "RuinedBlock" })
            Assert.IsNotNull(layout.FindArea(area), area);
    }

    [Test]
    public void Theme_HasGlowPoolsRustedVehiclesAndDistantRuins()
    {
        Assert.GreaterOrEqual(layout.Blocks.Count(b => b.Surface == (int)WastelandSurface.Glow), 7, "irradiated pools");
        Assert.Greater(layout.Blocks.Count(b => b.Surface >= (int)WastelandSurface.RustRed && b.Surface <= (int)WastelandSurface.RustGreen), 20, "rusted vehicles");
        Assert.GreaterOrEqual(layout.Blocks.Count(b => b.Surface == (int)WastelandSurface.Skyline && !b.Solid), 30, "distant ruined skyline");
        Assert.IsTrue(layout.Blocks.Any(b => b.Name.StartsWith("Tower_") && b.Round), "cooling tower");
    }

    [Test]
    public void CoolingTower_HasEnterableOpenings()
    {
        Bounds tower = layout.FindArea("CoolingTower").Bounds;
        Assert.GreaterOrEqual(tower.size.y, 15f, "the tower is tall");
        Assert.IsTrue(layout.Waypoints.Any(w => w.Name == "Tower_Sin"));
        Assert.IsTrue(layout.Waypoints.Any(w => w.Name == "Tower_Nin"));
    }

    [Test]
    public void Highway_HasARampedOverpass()
    {
        MapWaypoint deck = layout.Waypoints.First(w => w.Name == "HW_Deck");
        Assert.Greater(deck.Position.y, 3.5f);
        Assert.IsTrue(layout.Waypoints.Any(w => w.Name == "HW_RampMid" && w.Position.y > 1f));
    }
}
