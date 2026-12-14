using System.Collections.Generic;
using System.Linq;
using FpsMaps;
using FpsMaps.Bazaar;
using FpsMaps.CityBlock;
using FpsMaps.Dome;
using FpsMaps.Moon;
using FpsMaps.Wasteland;
using NUnit.Framework;
using UnityEngine;

/// <summary>The explosives dump that marks every plant site: shared prop data plus where each tactical map puts it.</summary>
public class BombSiteTests
{
    private const float RouteClearance = 0.9f;
    private const float PlantClearance = 2.5f;

    private sealed class SiteProps
    {
        public string Map;
        public char Site;
        public Bounds Zone;
        public Vector3 Plant;
        public List<BombSiteProp> Props = new List<BombSiteProp>();
        public List<List<Vector3>> Routes = new List<List<Vector3>>();
        public bool InFront;
    }

    private static BombSiteProp FromBlock(string name, Vector3 center, Vector3 size, bool solid, bool round, BombSitePaint paint)
    {
        return new BombSiteProp { Name = name, Center = center, Size = size, Solid = solid, Round = round, Paint = paint };
    }

    private static List<SiteProps> AllSites()
    {
        var result = new List<SiteProps>();
        BazaarLayoutData bazaar = BazaarLayout.Create();
        foreach (char site in new[] { 'A', 'B' })
        {
            ZoneSpec zone = bazaar.FindZone("PlantZone_" + site);
            var s = new SiteProps
            {
                Map = "Bazaar", Site = site, Zone = zone.Bounds,
                Plant = bazaar.Waypoints.First(w => w.Name == site + "Site_Plant").Position
            };
            foreach (BlockSpec b in bazaar.Blocks.Where(x => x.Name.StartsWith("Bomb" + site + "_")))
                s.Props.Add(FromBlock(b.Name, b.Center, b.Size, b.Solid, b.Round, b.Surface == BazaarSurface.Hazard ? BombSitePaint.Hazard : b.Surface == BazaarSurface.Explosive ? BombSitePaint.Explosive : b.Surface == BazaarSurface.Beacon ? BombSitePaint.Beacon : BombSitePaint.Metal));
            foreach (RouteSpec r in bazaar.Routes)
            {
                var pts = new List<Vector3> { r.Start };
                pts.AddRange(r.Points);
                s.Routes.Add(pts);
            }

            result.Add(s);
        }

        FpsMaps.Triad.TriadLayoutData triad = FpsMaps.Triad.TriadLayout.Create();
        foreach (char site in new[] { 'A', 'B' })
        {
            MapZone zone = triad.FindZone("PlantZone_" + site);
            var s = new SiteProps
            {
                Map = "Triad", Site = site, Zone = zone.Bounds,
                Plant = triad.Waypoints.First(w => w.Name == "Site" + site + "_Plant").Position
            };
            foreach (FpsMaps.Triad.BlockSpec b in triad.Blocks.Where(x => x.Name.StartsWith("Bomb" + site + "_")))
                s.Props.Add(FromBlock(b.Name, b.Center, b.Size, b.Solid, b.Round, b.Surface == FpsMaps.Triad.TriadSurface.Hazard ? BombSitePaint.Hazard : b.Surface == FpsMaps.Triad.TriadSurface.Explosive ? BombSitePaint.Explosive : b.Surface == FpsMaps.Triad.TriadSurface.Beacon ? BombSitePaint.Beacon : BombSitePaint.Metal));
            foreach (FpsMaps.Triad.RouteSpec r in triad.Routes)
            {
                var pts = new List<Vector3> { r.Start };
                pts.AddRange(r.Points);
                s.Routes.Add(pts);
            }

            result.Add(s);
        }

        DomeTacticalData dome = DomeTacticalLayout.Create();
        foreach (char site in new[] { 'A', 'B' })
        {
            DomeZoneSpec zone = dome.FindZone(DomeZoneKind.Plant, site.ToString());
            var s = new SiteProps
            {
                Map = "Dome", Site = site, Zone = zone.Bounds, InFront = true,
                Plant = dome.Waypoints.First(w => w.Name == "Site_Plant_" + site).Position
            };
            foreach (DomeBlock b in dome.Blocks.Where(x => x.Name.StartsWith("Bomb" + site + "_")))
                s.Props.Add(FromBlock(b.Name, b.Center, b.Size, b.Solid, b.Round, b.Surface == DomeSurface.Hazard ? BombSitePaint.Hazard : b.Surface == DomeSurface.Explosive ? BombSitePaint.Explosive : b.Surface == DomeSurface.Beacon ? BombSitePaint.Beacon : BombSitePaint.Metal));
            foreach (DomeRouteSpec r in dome.Routes)
                s.Routes.Add(r.Points.ToList());
            result.Add(s);
        }

        AddGeneric(result, "Wasteland", WastelandLayout.Create(), (int)WastelandSurface.Hazard, (int)WastelandSurface.Explosive, (int)WastelandSurface.Beacon);
        AddGeneric(result, "Moon", MoonLayout.Create(), (int)MoonSurface.Hazard, (int)MoonSurface.Explosive, (int)MoonSurface.Beacon);
        AddGeneric(result, "CityBlock", CityBlockLayout.Create(), (int)CityBlockSurface.Hazard, (int)CityBlockSurface.Explosive, (int)CityBlockSurface.Beacon);

        return result;
    }

    private static void AddGeneric(List<SiteProps> result, string map, TacticalMapData data, int hazard, int explosive, int beacon)
    {
        foreach (char site in new[] { 'A', 'B' })
        {
            MapZone zone = data.FindZone("PlantZone_" + site);
            var s = new SiteProps
            {
                Map = map, Site = site, Zone = zone.Bounds,
                Plant = data.Waypoints.First(w => w.Name == "Site" + site + "_Plant").Position
            };
            foreach (MapBlock b in data.Blocks.Where(x => x.Name.StartsWith("Bomb" + site + "_")))
                s.Props.Add(FromBlock(b.Name, b.Center, b.Size, b.Solid, b.Round, b.Surface == hazard ? BombSitePaint.Hazard : b.Surface == explosive ? BombSitePaint.Explosive : b.Surface == beacon ? BombSitePaint.Beacon : BombSitePaint.Metal));
            foreach (MapRoute r in data.Routes)
            {
                var pts = new List<Vector3> { r.Start };
                pts.AddRange(r.Points);
                s.Routes.Add(pts);
            }

            result.Add(s);
        }
    }

    private static float DistanceXZ(Vector3 p, Bounds b)
    {
        float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
        float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    [Test]
    public void Build_ProducesTheFullKit_ForBothLetters()
    {
        foreach (char site in new[] { 'A', 'B' })
        {
            BombSiteSet set = BombSiteProps.Build(site, Vector3.zero, false, false);
            Assert.GreaterOrEqual(set.Props.Count(p => p.Round && p.Solid), 6, "red barrels");
            Assert.GreaterOrEqual(set.Props.Count(p => p.Paint == BombSitePaint.Hazard && p.Solid && !p.Round), 2, "hazard crates");
            Assert.GreaterOrEqual(set.Props.Count(p => p.Name.Contains("_Tnt") && p.Solid), 6, "TNT stack");
            Assert.IsTrue(set.Props.Any(p => p.Name.EndsWith("SignBoard")), "warning sign");
            Assert.GreaterOrEqual(set.Props.Count(p => p.Name.Contains("LetterFront")), site == 'A' ? 4 : 6);
            Assert.AreEqual(set.Props.Count(p => p.Name.Contains("LetterFront")), set.Props.Count(p => p.Name.Contains("LetterBack")), "the letter reads from both sides");
            Assert.IsTrue(set.Props.Any(p => p.Name.EndsWith("BeaconLamp")), "beacon lamp");
            Assert.GreaterOrEqual(set.Lights.Count, 2);
            foreach (BombSiteLight l in set.Lights)
                Assert.GreaterOrEqual(l.Color.r, l.Color.b, l.Name + " should be a warm light");
        }
    }

    [Test]
    public void Letter_IsTallGlowingAndOutOfReach()
    {
        BombSiteSet set = BombSiteProps.Build('A', Vector3.zero, false, false);
        foreach (BombSiteProp p in set.Props.Where(x => x.Name.Contains("Letter")))
        {
            Assert.AreEqual(BombSitePaint.Beacon, p.Paint, p.Name);
            Assert.IsFalse(p.Solid, p.Name + " must not block shots or movement");
            Assert.GreaterOrEqual(p.Center.y - p.Size.y * 0.5f, BombSiteProps.LetterBottom - 0.001f, p.Name);
        }

        Assert.GreaterOrEqual(BombSiteProps.LetterBottom, 4f, "players must walk and jump under the letter");
        Assert.GreaterOrEqual(BombSiteProps.LetterTop - BombSiteProps.LetterBottom, 5.5f, "the letter should be big");
        Assert.GreaterOrEqual(BombSiteProps.LetterTop, 10f, "the letter must clear the rooftops");
        float top = set.Props.Max(p => p.Center.y + p.Size.y * 0.5f);
        Assert.Greater(top, BombSiteProps.LetterTop + 2f, "a beacon lamp tops the letter");
    }

    [Test]
    public void LetterGlyphs_DifferBetweenAAndB_AndAreNotMirroredWhenTheClusterIs()
    {
        var a = BombSiteProps.Build('A', Vector3.zero, false, false).Props.Where(p => p.Name.Contains("LetterFront")).ToList();
        var b = BombSiteProps.Build('B', Vector3.zero, false, false).Props.Where(p => p.Name.Contains("LetterFront")).ToList();
        Assert.AreNotEqual(a.Count, b.Count);

        var bMirrored = BombSiteProps.Build('B', Vector3.zero, true, false).Props.Where(p => p.Name.Contains("LetterFront")).ToList();
        Assert.AreEqual(b.Count, bMirrored.Count);
        for (int i = 0; i < b.Count; i++)
            Assert.AreEqual(b[i].Center.x, bMirrored[i].Center.x, 0.0001f, "The letter keeps reading correctly on a mirrored site");
    }

    [Test]
    public void SolidProps_NeverOverlap_AndAreChunky()
    {
        foreach (bool front in new[] { false, true })
        {
            var solids = BombSiteProps.Build('A', new Vector3(10f, 0f, 20f), false, front).Props.Where(p => p.Solid).ToList();
            for (int i = 0; i < solids.Count; i++)
            {
                Vector3 s = solids[i].Size;
                Assert.GreaterOrEqual(Mathf.Min(s.x, Mathf.Min(s.y, s.z)), 0.1f, solids[i].Name);
                for (int j = i + 1; j < solids.Count; j++)
                {
                    Bounds a = solids[i].Aabb, b = solids[j].Aabb;
                    a.Expand(-0.02f);
                    b.Expand(-0.02f);
                    Assert.IsFalse(a.Intersects(b), solids[i].Name + " overlaps " + solids[j].Name);
                }
            }
        }
    }

    [Test]
    public void Cover_FitsTheFootprint_AndTowerSitsBesideIt()
    {
        BombSiteSet set = BombSiteProps.Build('A', Vector3.zero, false, false);
        foreach (BombSiteProp p in set.Props.Where(x => x.Solid && !x.Name.Contains("Post")))
        {
            Bounds b = p.Aabb;
            Assert.GreaterOrEqual(b.min.x, -BombSiteProps.FootprintWidth * 0.5f - 0.001f, p.Name);
            Assert.LessOrEqual(b.max.x, BombSiteProps.FootprintWidth * 0.5f + 0.001f, p.Name);
            Assert.GreaterOrEqual(b.min.z, -0.001f, p.Name);
            Assert.LessOrEqual(b.max.z, BombSiteProps.FootprintDepth + 0.001f, p.Name);
        }

        Assert.Greater(BombSiteProps.TowerZ(false), BombSiteProps.FootprintDepth);
        Assert.Less(BombSiteProps.TowerZ(true), 0f);
    }

    [Test]
    public void EveryTacticalMap_HasAnExplosivesDumpInsideEachPlantZone()
    {
        List<SiteProps> sites = AllSites();
        Assert.AreEqual(12, sites.Count);
        foreach (SiteProps s in sites)
        {
            string id = s.Map + " " + s.Site;
            Assert.GreaterOrEqual(s.Props.Count, 35, id + " should have the full kit");
            Assert.IsTrue(s.Props.Any(p => p.Paint == BombSitePaint.Explosive && p.Round), id + " barrels");
            Assert.IsTrue(s.Props.Any(p => p.Paint == BombSitePaint.Hazard), id + " hazard stripes");
            Assert.IsTrue(s.Props.Any(p => p.Paint == BombSitePaint.Beacon), id + " glowing letter");
            foreach (BombSiteProp p in s.Props)
            {
                Bounds b = p.Aabb;
                float slack = p.Solid ? 0.001f : 0.3f;
                Assert.GreaterOrEqual(b.min.x, s.Zone.min.x - slack, id + " " + p.Name);
                Assert.LessOrEqual(b.max.x, s.Zone.max.x + slack, id + " " + p.Name);
                Assert.GreaterOrEqual(b.min.z, s.Zone.min.z - slack, id + " " + p.Name);
                Assert.LessOrEqual(b.max.z, s.Zone.max.z + slack, id + " " + p.Name);
            }
        }
    }

    [Test]
    public void Props_LeaveThePlantSpotAndTheRoutesFree()
    {
        foreach (SiteProps s in AllSites())
        {
            string id = s.Map + " " + s.Site;
            foreach (BombSiteProp p in s.Props.Where(x => x.Solid))
            {
                Assert.GreaterOrEqual(DistanceXZ(s.Plant, p.Aabb), PlantClearance, id + " " + p.Name + " is too close to the plant spot");
                foreach (List<Vector3> route in s.Routes)
                {
                    for (int i = 1; i < route.Count; i++)
                    {
                        Vector3 from = route[i - 1], to = route[i];
                        int steps = Mathf.CeilToInt(Vector3.Distance(from, to) / 0.25f);
                        for (int k = 0; k <= steps; k++)
                        {
                            Vector3 point = Vector3.Lerp(from, to, steps == 0 ? 0f : (float)k / steps);
                            Assert.GreaterOrEqual(DistanceXZ(point, p.Aabb), RouteClearance, id + " " + p.Name + " crowds a route near " + point);
                        }
                    }
                }
            }
        }
    }

    [Test]
    public void DomeSites_AreMirrorImages_ExceptForTheLetter()
    {
        DomeTacticalData dome = DomeTacticalLayout.Create();
        var a = dome.Blocks.Where(b => b.Name.StartsWith("BombA_") && !b.Name.Contains("Letter")).ToDictionary(b => b.Name.Substring(6));
        var bs = dome.Blocks.Where(b => b.Name.StartsWith("BombB_") && !b.Name.Contains("Letter")).ToDictionary(b => b.Name.Substring(6));
        Assert.AreEqual(a.Count, bs.Count);
        foreach (KeyValuePair<string, DomeBlock> pair in a)
        {
            DomeBlock m = bs[pair.Key];
            Assert.AreEqual(-pair.Value.Center.x, m.Center.x, 0.001f, pair.Key);
            Assert.AreEqual(pair.Value.Center.y, m.Center.y, 0.001f, pair.Key);
            Assert.AreEqual(pair.Value.Center.z, m.Center.z, 0.001f, pair.Key);
            Assert.AreEqual(pair.Value.Size, m.Size, pair.Key);
        }
    }

    [Test]
    public void Bazaar_KeepsItsGroundLettersAndPlantRings()
    {
        BazaarLayoutData layout = BazaarLayout.Create();
        foreach (string name in new[] { "LetterA_L", "LetterB_L", "PlantRing_A_S", "PlantRing_B_N" })
            Assert.IsTrue(layout.Blocks.Any(b => b.Name == name && !b.Solid), name);
    }

    [Test]
    public void Dome_KeepsItsSiteMarkings()
    {
        DomeTacticalData dome = DomeTacticalLayout.Create();
        Assert.AreEqual(2, dome.Zones.Count(z => z.Kind == DomeZoneKind.Plant));
        Assert.GreaterOrEqual(dome.Lights.Count, 4, "each site has a letter light and a cache light");
    }
}
