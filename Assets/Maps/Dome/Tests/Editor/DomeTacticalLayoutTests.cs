using System.Collections.Generic;
using FpsMaps.Dome;
using NUnit.Framework;
using UnityEngine;

/// <summary>Checks the pure layout data of the Dome's outer ring: symmetry, clear spawns and routes, and that both sites are reachable.</summary>
public class DomeTacticalLayoutTests
{
    private const float AgentRadius = 0.4f;

    private DomeTacticalData data;

    [SetUp]
    public void SetUp()
    {
        data = DomeTacticalLayout.Create();
    }

    private bool InsideSolid(Vector3 p, float margin, out DomeBlock hit)
    {
        foreach (DomeBlock b in data.Blocks)
        {
            if (b.Walkable || !b.Solid)
                continue;

            Bounds box = b.Aabb;
            box.Expand(margin * 2f);
            if (p.x >= box.min.x && p.x <= box.max.x && p.z >= box.min.z && p.z <= box.max.z)
            {
                hit = b;
                return true;
            }
        }

        hit = null;
        return false;
    }

    [Test]
    public void Map_IsSubstantiallyLargerThanTheOriginalArena()
    {
        Assert.GreaterOrEqual(DomeLayout.ArenaHalfSize, 64f);
        float oldArea = 80f * 80f;
        float area = DomeLayout.ArenaHalfSize * 2f * DomeLayout.ArenaHalfSize * 2f;
        Assert.GreaterOrEqual(area, oldArea * 3f, "The map should be at least three times the original arena");
    }

    [Test]
    public void Layout_HasTwoPlantSitesAndTwoYards()
    {
        Assert.IsNotNull(data.FindZone(DomeZoneKind.Plant, "A"));
        Assert.IsNotNull(data.FindZone(DomeZoneKind.Plant, "B"));
        Assert.IsNotNull(data.FindZone(DomeZoneKind.Yard, DomeTacticalLayout.AttackSite));
        Assert.IsNotNull(data.FindZone(DomeZoneKind.Yard, DomeTacticalLayout.DefendSite));
    }

    [Test]
    public void SiteB_IsTheMirrorOfSiteA()
    {
        Bounds a = data.FindZone(DomeZoneKind.Plant, "A").Bounds;
        Bounds b = data.FindZone(DomeZoneKind.Plant, "B").Bounds;
        Assert.AreEqual(-a.center.x, b.center.x, 0.001f);
        Assert.AreEqual(a.center.z, b.center.z, 0.001f);
        Assert.AreEqual(a.size, b.size);
        Assert.GreaterOrEqual(a.size.x, 10f);
        Assert.GreaterOrEqual(a.size.z, 10f);
    }

    [Test]
    public void EveryEastBlock_HasAMirroredWestBlock()
    {
        var byName = new Dictionary<string, DomeBlock>();
        foreach (DomeBlock b in data.Blocks)
            byName[b.Name] = b;

        int pairs = 0;
        foreach (DomeBlock b in data.Blocks)
        {
            string mirrorName = null;
            if (b.Name.EndsWith("_A"))
                mirrorName = b.Name.Substring(0, b.Name.Length - 2) + "_B";
            else if (b.Name.EndsWith("_E"))
                mirrorName = b.Name.Substring(0, b.Name.Length - 2) + "_W";
            if (mirrorName == null)
                continue;

            Assert.IsTrue(byName.TryGetValue(mirrorName, out DomeBlock m), b.Name + " has no mirror " + mirrorName);
            Assert.AreEqual(-b.Center.x, m.Center.x, 0.001f, b.Name);
            Assert.AreEqual(b.Center.y, m.Center.y, 0.001f, b.Name);
            Assert.AreEqual(b.Center.z, m.Center.z, 0.001f, b.Name);
            Assert.AreEqual(b.Size, m.Size, b.Name);
            pairs++;
        }

        Assert.GreaterOrEqual(pairs, 20);
    }

    [Test]
    public void Blocks_HaveUniqueNamesAndStayInsideTheArena()
    {
        var names = new HashSet<string>();
        float limit = DomeLayout.ArenaHalfSize + DomeLayout.PerimeterThickness * 0.5f;
        foreach (DomeBlock b in data.Blocks)
        {
            Assert.IsTrue(names.Add(b.Name), "Duplicate block name " + b.Name);
            Assert.Greater(b.Size.x, 0f, b.Name);
            Assert.Greater(b.Size.y, 0f, b.Name);
            Assert.Greater(b.Size.z, 0f, b.Name);
            Assert.LessOrEqual(b.Aabb.max.x, limit + 0.001f, b.Name);
            Assert.GreaterOrEqual(b.Aabb.min.x, -limit - 0.001f, b.Name);
            Assert.LessOrEqual(b.Aabb.max.z, limit + 0.001f, b.Name);
            Assert.GreaterOrEqual(b.Aabb.min.z, -limit - 0.001f, b.Name);
            Assert.GreaterOrEqual(b.Aabb.min.y, -0.001f, b.Name + " should rest on the floor");
        }
    }

    [Test]
    public void Zones_AreInsideTheOuterRing()
    {
        foreach (DomeZoneSpec z in data.Zones)
        {
            Assert.Greater(z.Bounds.min.z, -DomeLayout.ArenaHalfSize, z.Name);
            Assert.Less(z.Bounds.max.z, DomeLayout.ArenaHalfSize, z.Name);
            Assert.Less(z.Bounds.max.x, DomeLayout.ArenaHalfSize, z.Name);
            Assert.Greater(z.Bounds.min.x, -DomeLayout.ArenaHalfSize, z.Name);
            if (z.Kind == DomeZoneKind.Plant)
                Assert.Greater(Mathf.Abs(z.Bounds.min.x), DomeTacticalLayout.InnerHalf, z.Name + " lies outside the ring wall");
        }
    }

    [Test]
    public void Spawns_AreFreeAndInTheirYards()
    {
        Bounds attack = data.FindZone(DomeZoneKind.Yard, DomeTacticalLayout.AttackSite).Bounds;
        Bounds defend = data.FindZone(DomeZoneKind.Yard, DomeTacticalLayout.DefendSite).Bounds;
        int attackers = 0, defenders = 0;
        var names = new HashSet<string>();
        foreach (DomeSpawnSpec s in data.Spawns)
        {
            Assert.IsTrue(names.Add(s.Name), "Duplicate spawn " + s.Name);
            Assert.IsFalse(InsideSolid(s.Position, AgentRadius, out DomeBlock hit), s.Name + " is inside " + (hit != null ? hit.Name : null));
            Assert.Less(Mathf.Abs(s.Position.x), DomeLayout.ArenaHalfSize - 3f, s.Name);
            Assert.Less(Mathf.Abs(s.Position.z), DomeLayout.ArenaHalfSize - 2f, s.Name);

            if (s.Team == 0)
            {
                attackers++;
                StringAssert.StartsWith("Spawn_A", s.Name);
                Assert.Less(s.Position.z, 0f, s.Name);
                Assert.AreEqual(0f, s.Yaw, 0.01f, s.Name + " faces north");
                Assert.IsTrue(attack.Contains(new Vector3(s.Position.x, attack.center.y, s.Position.z)) || s.Position.z < attack.min.z + 8f, s.Name);
            }
            else
            {
                defenders++;
                StringAssert.StartsWith("Spawn_D", s.Name);
                Assert.Greater(s.Position.z, 0f, s.Name);
                Assert.AreEqual(180f, s.Yaw, 0.01f, s.Name + " faces south");
                Assert.IsTrue(defend.Contains(new Vector3(s.Position.x, defend.center.y, s.Position.z)) || s.Position.z > defend.max.z - 8f, s.Name);
            }
        }

        Assert.GreaterOrEqual(attackers, 5);
        Assert.AreEqual(attackers, defenders);
    }

    [Test]
    public void Spawns_AreFarFromTheBombSitesAndEquallyFarFromBoth()
    {
        Vector3 a = data.FindZone(DomeZoneKind.Plant, "A").Bounds.center;
        Vector3 b = data.FindZone(DomeZoneKind.Plant, "B").Bounds.center;
        foreach (int team in new[] { 0, 1 })
        {
            float toA = 0f, toB = 0f;
            int n = 0;
            foreach (DomeSpawnSpec s in data.Spawns)
            {
                if (s.Team != team)
                    continue;

                toA += Vector3.Distance(s.Position, a);
                toB += Vector3.Distance(s.Position, b);
                n++;
                Assert.Greater(Vector3.Distance(s.Position, a), 30f, s.Name);
                Assert.Greater(Vector3.Distance(s.Position, b), 30f, s.Name);
            }

            Assert.AreEqual(toA / n, toB / n, 0.5f, "Team " + team + " should be equally far from A and B");
        }
    }

    [Test]
    public void Waypoints_AreFreeAndUniqueAndAbundant()
    {
        var names = new HashSet<string>();
        foreach (DomeWaypointSpec w in data.Waypoints)
        {
            Assert.IsTrue(names.Add(w.Name), "Duplicate waypoint " + w.Name);
            Assert.IsFalse(InsideSolid(w.Position, AgentRadius, out DomeBlock hit), w.Name + " is inside " + (hit != null ? hit.Name : null));
            Assert.Less(Mathf.Abs(w.Position.x), DomeLayout.ArenaHalfSize - 1f, w.Name);
            Assert.Less(Mathf.Abs(w.Position.z), DomeLayout.ArenaHalfSize - 1f, w.Name);
        }

        Assert.GreaterOrEqual(data.Waypoints.Count, 40);
    }

    [Test]
    public void HeavenWaypoints_StandOnTheDeck()
    {
        int found = 0;
        foreach (DomeWaypointSpec w in data.Waypoints)
        {
            if (!w.Name.StartsWith("Site_Heaven"))
                continue;

            found++;
            Assert.AreEqual(DomeTacticalLayout.DeckTop, w.Position.y, 0.01f, w.Name);
            bool onDeck = false;
            foreach (DomeBlock b in data.Blocks)
            {
                if (b.Walkable && b.Aabb.Contains(new Vector3(w.Position.x, b.Center.y, w.Position.z)))
                    onDeck = true;
            }

            Assert.IsTrue(onDeck, w.Name + " should be on a deck");
        }

        Assert.AreEqual(2, found);
    }

    [Test]
    public void Routes_AreClearOfCover()
    {
        Assert.GreaterOrEqual(data.Routes.Count, 10);
        foreach (DomeRouteSpec route in data.Routes)
        {
            Assert.GreaterOrEqual(route.Points.Length, 2, route.Name);
            for (int i = 1; i < route.Points.Length; i++)
            {
                Vector3 from = route.Points[i - 1], to = route.Points[i];
                int steps = Mathf.CeilToInt(Vector3.Distance(from, to) / 0.25f);
                for (int s = 0; s <= steps; s++)
                {
                    Vector3 p = Vector3.Lerp(from, to, steps == 0 ? 0f : (float)s / steps);
                    Assert.IsFalse(InsideSolid(p, AgentRadius, out DomeBlock hit),
                        route.Name + " segment " + i + " passes through " + (hit != null ? hit.Name : null) + " near " + p);
                }
            }
        }
    }

    [Test]
    public void EachSite_HasAtLeastFourRoutesIntoIt()
    {
        foreach (string site in new[] { "A", "B" })
        {
            Bounds zone = data.FindZone(DomeZoneKind.Plant, site).Bounds;
            int ending = 0;
            foreach (DomeRouteSpec r in data.Routes)
            {
                Vector3 last = r.Points[r.Points.Length - 1];
                if (zone.Contains(new Vector3(last.x, zone.center.y, last.z)))
                    ending++;
            }

            Assert.GreaterOrEqual(ending, 4, "Routes ending in site " + site);
        }
    }

    [Test]
    public void Routes_ReachBothSitesFromBothSides()
    {
        foreach (string name in new[] { "Long A", "Short A", "Door A", "Defend A", "Long B", "Short B", "Door B", "Defend B" })
            Assert.IsNotNull(data.FindRoute(name), name);

        Assert.Less(data.FindRoute("Long A").Points[0].z, -50f, "Attackers start in the south");
        Assert.Greater(data.FindRoute("Defend A").Points[0].z, 50f, "Defenders start in the north");
    }

    [Test]
    public void Gates_AreOpen()
    {
        Assert.GreaterOrEqual(data.Gates.Count, 6);
        foreach (DomeGateSpec g in data.Gates)
        {
            Assert.GreaterOrEqual(g.Width, 8f, g.Name);
            Assert.IsFalse(InsideSolid(g.Center, 0f, out DomeBlock hit), g.Name + " is blocked by " + (hit != null ? hit.Name : null));
            Vector3 across = Mathf.Abs(g.Center.x) > 1f ? Vector3.forward : Vector3.right;
            for (float offset = -g.Width * 0.5f + AgentRadius; offset <= g.Width * 0.5f - AgentRadius + 0.001f; offset += 0.5f)
                Assert.IsFalse(InsideSolid(g.Center + across * offset, 0f, out hit), g.Name + " is blocked at offset " + offset);
        }
    }

    [Test]
    public void SiteSouthWall_LeavesTwoEntrances()
    {
        foreach (string site in new[] { "A", "B" })
        {
            float sign = site == "A" ? 1f : -1f;
            int free = 0;
            bool previous = false;
            for (float x = 41f; x <= 71f; x += 0.5f)
            {
                bool open = !InsideSolid(new Vector3(sign * x, 0f, 10f), 0.4f, out _);
                if (open && !previous)
                    free++;
                previous = open;
            }

            Assert.AreEqual(2, free, "The south wall of site " + site + " should have the Short and Long gaps");
        }
    }
}
