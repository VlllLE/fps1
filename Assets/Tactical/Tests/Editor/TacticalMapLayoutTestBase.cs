using System.Linq;
using FpsMaps;
using NUnit.Framework;
using UnityEngine;

/// <summary>Pure-data checks shared by generated tactical maps: bomb sites, plant zones, yards, spawns and hold points.</summary>
public abstract class TacticalMapLayoutTestBase
{
    protected TacticalMapData layout;

    protected abstract TacticalMapData CreateLayout();
    protected abstract int HazardSurface { get; }
    protected abstract int ExplosiveSurface { get; }
    protected abstract int BeaconSurface { get; }

    /// <summary>Plant zones sit at least this far north of the middle of the map.</summary>
    protected virtual float SiteMinZ => 20f;

    [SetUp]
    public void SetUp()
    {
        layout = CreateLayout();
    }

    protected static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    [Test]
    public void Zones_TwoPlantSitesAndTwoYards()
    {
        Assert.AreEqual(4, layout.Zones.Count);
        Assert.AreEqual(TacticalZoneKind.Plant, layout.FindZone("PlantZone_A").Kind);
        Assert.AreEqual(TacticalZoneKind.Plant, layout.FindZone("PlantZone_B").Kind);
        Assert.AreEqual("Attack", layout.FindZone("BuyZone_Attack").Site);
        Assert.AreEqual("Defend", layout.FindZone("BuyZone_Defend").Site);
        Assert.AreEqual(TacticalZoneKind.Buy, layout.FindZone("BuyZone_Attack").Kind);
    }

    [Test]
    public void PlantZones_AreMirrorImages_InTheDefenderHalf()
    {
        Bounds a = layout.FindZone("PlantZone_A").Bounds;
        Bounds b = layout.FindZone("PlantZone_B").Bounds;
        Assert.AreEqual(-b.center.x, a.center.x, 0.001f);
        Assert.AreEqual(b.center.z, a.center.z, 0.001f);
        Assert.AreEqual(b.size, a.size);
        Assert.Greater(a.center.z, SiteMinZ, "sites are in the north half, close to the defender yard");
        Assert.GreaterOrEqual(a.size.x * a.size.z, 150f, "a plant zone is big enough to fight in");
    }

    [Test]
    public void Yards_CoverEverySpawnOfTheirTeam()
    {
        Bounds attack = layout.FindZone("BuyZone_Attack").Bounds;
        Bounds defend = layout.FindZone("BuyZone_Defend").Bounds;
        foreach (MapSpawn s in layout.Spawns)
        {
            Bounds yard = s.Team == 0 ? attack : defend;
            Assert.IsTrue(yard.Contains(s.Position + Vector3.up * 0.5f), s.Name + " should stand in its yard");
        }
    }

    [Test]
    public void Spawns_AreNamedByRole()
    {
        Assert.AreEqual("PlayerSpawn", layout.Spawns[0].Name);
        Assert.IsTrue(layout.Spawns.Where(s => s.Team == 0).All(s => s.Name == "PlayerSpawn" || s.Name.StartsWith("Spawn_A")));
        Assert.IsTrue(layout.Spawns.Where(s => s.Team == 1).All(s => s.Name.StartsWith("Spawn_D")));
        Assert.GreaterOrEqual(layout.Spawns.Count(s => s.Team == 0), 5);
        Assert.GreaterOrEqual(layout.Spawns.Count(s => s.Team == 1), 5);
    }

    [Test]
    public void Sites_AreEquallyFarFromBothYards()
    {
        Vector3 plantA = layout.Waypoints.First(w => w.Name == "SiteA_Plant").Position;
        Vector3 plantB = layout.Waypoints.First(w => w.Name == "SiteB_Plant").Position;
        foreach (int team in new[] { 0, 1 })
        {
            var spawns = layout.Spawns.Where(s => s.Team == team).ToList();
            float toA = spawns.Average(s => Vector3.Distance(Flat(s.Position), Flat(plantA)));
            float toB = spawns.Average(s => Vector3.Distance(Flat(s.Position), Flat(plantB)));
            Assert.AreEqual(toA, toB, 2f, "team " + team + " should be about as far from A as from B");
        }
    }

    [Test]
    public void PlantSpot_IsInsideItsZone_AndClearOfSolids()
    {
        foreach (string site in new[] { "A", "B" })
        {
            Vector3 plant = layout.Waypoints.First(w => w.Name == "Site" + site + "_Plant").Position;
            MapZone zone = layout.FindZone("PlantZone_" + site);
            Assert.IsTrue(zone.Bounds.Contains(plant + Vector3.up * 0.5f), "plant spot of " + site);
            foreach (MapBlock b in layout.Blocks.Where(x => x.Solid && x.Aabb.min.y < 2f && x.Aabb.max.y > 0.3f && !x.Name.StartsWith("Ground")))
            {
                Bounds a = b.Aabb;
                float dx = Mathf.Max(a.min.x - plant.x, 0f, plant.x - a.max.x);
                float dz = Mathf.Max(a.min.z - plant.z, 0f, plant.z - a.max.z);
                Assert.GreaterOrEqual(Mathf.Sqrt(dx * dx + dz * dz), 2f, b.Name + " crowds the plant spot of site " + site);
            }
        }
    }

    [Test]
    public void EverySite_HasSurroundingWaypoints_AndAnArea()
    {
        foreach (string site in new[] { "A", "B" })
        {
            MapZone zone = layout.FindZone("PlantZone_" + site);
            Bounds grown = zone.Bounds;
            grown.Expand(12f);
            var near = layout.Waypoints.Where(w => grown.Contains(new Vector3(w.Position.x, grown.center.y, w.Position.z))).ToList();
            Assert.GreaterOrEqual(near.Count, 5, "hold points around site " + site);
            Assert.IsNotNull(layout.FindArea("Site" + site));
        }
    }

    [Test]
    public void SiteProps_FormTheFullKit_WithLettersAndLights()
    {
        foreach (string site in new[] { "A", "B" })
        {
            string prefix = "Bomb" + site + "_";
            var props = layout.Blocks.Where(b => b.Name.StartsWith(prefix)).ToList();
            Assert.GreaterOrEqual(props.Count, 35, site + " kit");
            Assert.IsTrue(props.Any(b => b.Surface == ExplosiveSurface && b.Round), site + " barrels");
            Assert.IsTrue(props.Any(b => b.Surface == HazardSurface), site + " hazard crates");
            Assert.IsTrue(props.Any(b => b.Surface == BeaconSurface && !b.Solid), site + " glowing letter");
            Assert.AreEqual(2, layout.Lights.Count(l => l.Name.StartsWith(prefix)), site + " lights");
        }
    }

    [Test]
    public void Markings_PlantRingsLettersAndYardLines_ArePaintedNotSolid()
    {
        foreach (string name in new[] { "LetterA_L", "LetterB_L", "PlantRing_A_S", "PlantRing_B_N", "YardLine_A", "YardLine_D" })
            Assert.IsTrue(layout.Blocks.Any(b => b.Name == name && !b.Solid), name);
    }

    [Test]
    public void Routes_ExistAndEachStartsInsideTheMapBounds()
    {
        Assert.GreaterOrEqual(layout.Routes.Count, 6);
        foreach (MapRoute route in layout.Routes)
        {
            Assert.GreaterOrEqual(route.Points.Count, 2, route.Name);
            Assert.IsTrue(layout.Waypoints.Any(w => Vector3.Distance(w.Position, route.Start) < 0.01f), route.Name + " starts on a waypoint");
        }
    }

    [Test]
    public void Waypoints_HaveUniqueNames()
    {
        Assert.AreEqual(layout.Waypoints.Count, layout.Waypoints.Select(w => w.Name).Distinct().Count());
    }
}
