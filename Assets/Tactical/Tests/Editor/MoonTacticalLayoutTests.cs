using System.Linq;
using FpsMaps;
using FpsMaps.Moon;
using NUnit.Framework;
using UnityEngine;

/// <summary>Moon layout checks: the shared tactical setup plus its landmarks, the enterable spaceship and the comet planner.</summary>
public class MoonTacticalLayoutTests : TacticalMapLayoutTestBase
{
    protected override TacticalMapData CreateLayout() => MoonLayout.Create();
    protected override int HazardSurface => (int)MoonSurface.Hazard;
    protected override int ExplosiveSurface => (int)MoonSurface.Explosive;
    protected override int BeaconSurface => (int)MoonSurface.Beacon;

    [Test]
    public void Landmarks_ThreeRoutesAndTheSpaceship()
    {
        Assert.AreEqual(3, layout.Areas.Count(a => a.Kind == "Lane"));
        Assert.AreEqual(1, layout.Areas.Count(a => a.Kind == "Building"));
        Assert.AreEqual(2, layout.Areas.Count(a => a.Kind == "Site"));
        foreach (string area in new[] { "Moonbase", "CommsCrater", "CrashSite", "Spaceship" })
            Assert.IsNotNull(layout.FindArea(area), area);
    }

    [Test]
    public void Spaceship_HasHullBreachesCorridorsAndABridge()
    {
        Bounds ship = layout.FindArea("Spaceship").Bounds;
        Assert.GreaterOrEqual(ship.size.z, 50f, "a long hull");

        int hullWalls = layout.Blocks.Count(b => b.Name.StartsWith("Hull_W_") && !b.Name.Contains("Lintel"));
        Assert.GreaterOrEqual(hullWalls, 5, "the west hull wall is broken by breaches");
        Assert.IsTrue(layout.Blocks.Any(b => b.Name == "Hull_S_0") && layout.Blocks.Any(b => b.Name == "Hull_S_1"), "tail breach");
        Assert.IsTrue(layout.Blocks.Any(b => b.Name == "Bow_Sill") && layout.Blocks.Any(b => b.Name == "Bow_Lintel"), "bridge viewport");

        foreach (string wp in new[] { "Ship_Tail", "Ship_Eng", "Ship_Cargo", "Ship_Corr1", "Ship_Corr2", "Ship_Cabin1", "Ship_Bridge", "Ship_ExitW", "Ship_ExitE" })
        {
            MapWaypoint w = layout.FindWaypoint(wp);
            Assert.IsNotNull(w, wp);
            Assert.IsTrue(w.Position.x > ship.min.x - 4f && w.Position.x < ship.max.x + 4f, wp + " sits at the ship");
        }

        Assert.IsTrue(layout.Blocks.Any(b => b.Name.StartsWith("Console_") && b.Surface == (int)MoonSurface.PanelDark), "bridge consoles");
        Assert.IsTrue(layout.Blocks.Any(b => b.Name.StartsWith("Engine_Core")), "engine room");
        Assert.IsTrue(layout.Blocks.Any(b => b.Name.StartsWith("Roof_") && b.Solid), "hull roof");
    }

    [Test]
    public void Ship_InteriorWaypointsAreInsideTheHull()
    {
        Bounds ship = layout.FindArea("Spaceship").Bounds;
        foreach (string wp in new[] { "Ship_Eng", "Ship_Cargo", "Ship_Corr1", "Ship_Corr2", "Ship_Bridge", "Ship_Cabin1", "Ship_Cabin2" })
        {
            Vector3 p = layout.FindWaypoint(wp).Position;
            Assert.IsTrue(p.x > ship.min.x && p.x < ship.max.x && p.z > ship.min.z && p.z < ship.max.z, wp);
        }
    }

    [Test]
    public void Theme_HasMoonbaseSolarFarmGantryAndDistantPeaks()
    {
        Assert.GreaterOrEqual(layout.Blocks.Count(b => b.Name.StartsWith("Solar_") && b.Surface == (int)MoonSurface.Solar), 6, "solar farm");
        Assert.GreaterOrEqual(layout.Blocks.Count(b => b.Surface == (int)MoonSurface.Mountain && !b.Solid), 30, "distant peaks");
        Assert.IsTrue(layout.Blocks.Any(b => b.Name == "Dish_Tower" && b.Round), "comms dish tower");
        MapWaypoint deck = layout.FindWaypoint("GA_Deck");
        Assert.Greater(deck.Position.y, 3.2f);
        Assert.IsTrue(layout.Waypoints.Any(w => w.Name == "GA_Mid" && w.Position.y > 1f));
    }

    [Test]
    public void Layout_IsDeterministic()
    {
        TacticalMapData other = MoonLayout.Create();
        Assert.AreEqual(layout.Blocks.Count, other.Blocks.Count);
        for (int i = 0; i < layout.Blocks.Count; i++)
        {
            Assert.AreEqual(layout.Blocks[i].Name, other.Blocks[i].Name);
            Assert.AreEqual(layout.Blocks[i].Center, other.Blocks[i].Center);
        }
    }

    [Test]
    public void SkyDirections_PutTheGiantAboveTheHorizonAndTheSunLow()
    {
        Assert.Greater(MoonLayout.PlanetDirection.y, 0.35f);
        Assert.Greater(MoonLayout.SunDirection.y, 0.1f);
        Assert.AreEqual(1f, MoonLayout.PlanetDirection.magnitude, 1e-3f);
        Assert.AreEqual(1f, MoonLayout.SunDirection.magnitude, 1e-3f);
        Assert.Less(Vector3.Dot(MoonLayout.PlanetDirection, MoonLayout.SunDirection), 0.8f, "the giant shows a phase, not a full disc behind the sun");
    }

    [Test]
    public void CometPlanner_StaysOnTheSkyAboveTheHorizon()
    {
        var rng = new System.Random(1234);
        for (int i = 0; i < 300; i++)
        {
            CometPass pass = MoonCometPlanner.Plan(rng);
            Assert.AreEqual(1f, pass.StartDirection.magnitude, 1e-3f);
            Assert.GreaterOrEqual(pass.Lifetime, MoonCometPlanner.MinLifetime - 1e-4f);
            Assert.LessOrEqual(pass.Lifetime, MoonCometPlanner.MaxLifetime + 1e-4f);
            Assert.LessOrEqual(Mathf.Abs(pass.DegreesPerSecond), MoonCometPlanner.MaxDegreesPerSecond + 1e-4f);
            Assert.GreaterOrEqual(Mathf.Abs(pass.DegreesPerSecond), MoonCometPlanner.MinDegreesPerSecond - 1e-4f);
            Assert.IsTrue(MoonCometPlanner.StaysAboveHorizon(pass), "pass " + i);
            Assert.GreaterOrEqual(MoonCometPlanner.ElevationDegrees(pass.DirectionAt(pass.Lifetime)), MoonCometPlanner.MinElevationDegrees - 1e-3f);
        }
    }

    [Test]
    public void CometPlanner_DelaysStayInRange_AndPassesVary()
    {
        var rng = new System.Random(7);
        float min = float.MaxValue, max = 0f;
        for (int i = 0; i < 100; i++)
        {
            float d = MoonCometPlanner.NextDelay(rng, 7f, 20f);
            Assert.GreaterOrEqual(d, 7f);
            Assert.LessOrEqual(d, 20f);
            min = Mathf.Min(min, d);
            max = Mathf.Max(max, d);
        }

        Assert.Greater(max - min, 6f, "random intervals");
        Assert.AreNotEqual(MoonCometPlanner.Plan(rng).StartDirection, MoonCometPlanner.Plan(rng).StartDirection);
    }
}
