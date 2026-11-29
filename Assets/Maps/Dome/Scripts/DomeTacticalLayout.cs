using System;
using System.Collections.Generic;
using UnityEngine;

namespace FpsMaps.Dome
{
    public enum DomeSurface
    {
        Wall,
        Drum,
        Platform,
        Cargo,
        Vehicle,
        Hazard,
        Explosive,
        Beacon
    }

    /// <summary>An axis-aligned box of the outer ring (the Dome's tactical extension). Walkable blocks are raised decks.</summary>
    [Serializable]
    public sealed class DomeBlock
    {
        public string Name;
        public string Group;
        public DomeSurface Surface;
        public Vector3 Center;
        public Vector3 Size;
        public bool Trim;
        public bool Walkable;
        public bool Round;
        public bool Solid = true;

        public Bounds Aabb => new Bounds(Center, Size);

        public float Top => Center.y + Size.y * 0.5f;
    }

    [Serializable]
    public sealed class DomeRampSpec
    {
        public string Name;
        public Vector3 Start;
        public float Yaw;
        public float Run;
        public float Rise;
        public float Width;
    }

    [Serializable]
    public sealed class DomeZoneSpec
    {
        public string Name;
        public DomeZoneKind Kind;
        public string Site;
        public Bounds Bounds;
    }

    [Serializable]
    public sealed class DomeSpawnSpec
    {
        public string Name;
        public int Team;
        public Vector3 Position;
        public float Yaw;
    }

    [Serializable]
    public sealed class DomeWaypointSpec
    {
        public string Name;
        public Vector3 Position;
    }

    [Serializable]
    public sealed class DomeRouteSpec
    {
        public string Name;
        public Vector3[] Points;
    }

    [Serializable]
    public sealed class DomeGateSpec
    {
        public string Name;
        public Vector3 Center;
        public float Width;
    }

    public sealed class DomeTacticalData
    {
        public readonly List<DomeBlock> Blocks = new List<DomeBlock>();
        public readonly List<DomeRampSpec> Ramps = new List<DomeRampSpec>();
        public readonly List<DomeZoneSpec> Zones = new List<DomeZoneSpec>();
        public readonly List<DomeSpawnSpec> Spawns = new List<DomeSpawnSpec>();
        public readonly List<DomeWaypointSpec> Waypoints = new List<DomeWaypointSpec>();
        public readonly List<DomeRouteSpec> Routes = new List<DomeRouteSpec>();
        public readonly List<DomeGateSpec> Gates = new List<DomeGateSpec>();
        public readonly List<BombSiteLight> Lights = new List<BombSiteLight>();

        public DomeZoneSpec FindZone(DomeZoneKind kind, string site)
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                if (Zones[i].Kind == kind && Zones[i].Site == site)
                    return Zones[i];
            }

            return null;
        }

        public DomeRouteSpec FindRoute(string name)
        {
            for (int i = 0; i < Routes.Count; i++)
            {
                if (Routes[i].Name == name)
                    return Routes[i];
            }

            return null;
        }
    }

    /// <summary>
    /// The Dome's outer ring: the original arena (inside the ring wall at ±<see cref="InnerHalf"/>) is kept as the middle,
    /// and the map grows to ±<see cref="DomeLayout.ArenaHalfSize"/> with a team yard in the south (attackers) and the north
    /// (defenders) and a bomb site in the east (A) and the west (B). Everything on the west side is the exact mirror of
    /// the east side (x becomes -x), so the two sites play the same. +Z is north, +X is east.
    ///
    /// Each site has a Long lane along the outer wall, a Short lane along the middle, a door from the dome arena and a
    /// north entrance for defenders rotating along the north band.
    /// </summary>
    public static class DomeTacticalLayout
    {
        public const float InnerHalf = 40f;
        public const float WallHeight = 5f;
        public const float DeckTop = 2.6f;

        public const string AttackSite = "Attack";
        public const string DefendSite = "Defend";

        public static DomeTacticalData Create()
        {
            var d = new DomeTacticalData();
            AddRing(d);
            AddSiteBlocks(d);
            AddYards(d);
            AddBombSites(d);
            AddZones(d);
            AddSpawns(d);
            AddWaypoints(d);
            AddRoutes(d);
            return d;
        }

        public static Vector3 Mirror(Vector3 p)
        {
            return new Vector3(-p.x, p.y, p.z);
        }

        private static void Block(DomeTacticalData d, string name, string group, DomeSurface surface, Vector3 center, Vector3 size,
            bool trim = false, bool walkable = false)
        {
            d.Blocks.Add(new DomeBlock
            {
                Name = name, Group = group, Surface = surface, Center = center, Size = size, Trim = trim, Walkable = walkable
            });
        }

        /// <summary>Adds the east block as "Name_A" and its mirror as "Name_B".</summary>
        private static void SitePair(DomeTacticalData d, string name, string group, DomeSurface surface, Vector3 center, Vector3 size,
            bool trim = false, bool walkable = false)
        {
            Block(d, name + "_A", group, surface, center, size, trim, walkable);
            Block(d, name + "_B", group, surface, Mirror(center), size, trim, walkable);
        }

        /// <summary>Adds the east block as "Name_E" and its mirror as "Name_W" (shared structures, not site specific).</summary>
        private static void SidePair(DomeTacticalData d, string name, string group, DomeSurface surface, Vector3 center, Vector3 size,
            bool trim = false)
        {
            Block(d, name + "_E", group, surface, center, size, trim);
            Block(d, name + "_W", group, surface, Mirror(center), size, trim);
        }

        private static void AddRing(DomeTacticalData d)
        {
            const string g = "Ring";
            float t = DomeLayout.PerimeterThickness;
            float h = DomeLayout.PerimeterHeight;
            float y = h * 0.5f;
            float gate = 8f;
            float end = InnerHalf + t * 0.5f;
            float segLen = end - gate;
            float segMid = gate + segLen * 0.5f;

            Block(d, "Wall_Ring_N_E", g, DomeSurface.Wall, new Vector3(segMid, y, InnerHalf), new Vector3(segLen, h, t), true);
            Block(d, "Wall_Ring_N_W", g, DomeSurface.Wall, new Vector3(-segMid, y, InnerHalf), new Vector3(segLen, h, t), true);
            Block(d, "Wall_Ring_S_E", g, DomeSurface.Wall, new Vector3(segMid, y, -InnerHalf), new Vector3(segLen, h, t), true);
            Block(d, "Wall_Ring_S_W", g, DomeSurface.Wall, new Vector3(-segMid, y, -InnerHalf), new Vector3(segLen, h, t), true);

            // East and west walls: the centre gate (|z| < 8) plus a side door at z 20..28 that opens onto each bomb site.
            SidePair(d, "Wall_Ring_Side_S", g, DomeSurface.Wall,
                new Vector3(InnerHalf, y, -segMid), new Vector3(t, h, segLen), true);
            SidePair(d, "Wall_Ring_Side_N", g, DomeSurface.Wall,
                new Vector3(InnerHalf, y, 34.3f), new Vector3(t, h, end - 28f), true);
            SidePair(d, "Wall_Ring_Side_Mid", g, DomeSurface.Wall,
                new Vector3(InnerHalf, y, 14f), new Vector3(t, h, 12f), true);

            d.Gates.Add(new DomeGateSpec { Name = "Gate_N", Center = new Vector3(0f, 0f, InnerHalf), Width = gate * 2f });
            d.Gates.Add(new DomeGateSpec { Name = "Gate_S", Center = new Vector3(0f, 0f, -InnerHalf), Width = gate * 2f });
            d.Gates.Add(new DomeGateSpec { Name = "Gate_E", Center = new Vector3(InnerHalf, 0f, 0f), Width = gate * 2f });
            d.Gates.Add(new DomeGateSpec { Name = "Gate_W", Center = new Vector3(-InnerHalf, 0f, 0f), Width = gate * 2f });
            d.Gates.Add(new DomeGateSpec { Name = "Door_A", Center = new Vector3(InnerHalf, 0f, 24f), Width = 8f });
            d.Gates.Add(new DomeGateSpec { Name = "Door_B", Center = new Vector3(-InnerHalf, 0f, 24f), Width = 8f });
        }

        private static void AddSiteBlocks(DomeTacticalData d)
        {
            const string g = "Sites";
            float wh = WallHeight;
            float wy = wh * 0.5f;

            SitePair(d, "Wall_Long", g, DomeSurface.Wall, new Vector3(56f, wy, -31f), new Vector3(1.2f, wh, 42f), true);
            SitePair(d, "Wall_SiteSouth_Lobby", g, DomeSurface.Wall, new Vector3(56f, wy, 10f), new Vector3(10f, wh, 1.2f), true);
            SitePair(d, "Wall_SiteSouth_Edge", g, DomeSurface.Wall, new Vector3(70.5f, wy, 10f), new Vector3(3f, wh, 1.2f), true);
            SitePair(d, "Wall_SiteNorth_In", g, DomeSurface.Wall, new Vector3(45.3f, wy, 38f), new Vector3(9.4f, wh, 1.2f), true);
            SitePair(d, "Wall_SiteNorth_Out", g, DomeSurface.Wall, new Vector3(67f, wy, 38f), new Vector3(10f, wh, 1.2f), true);

            SitePair(d, "Crate_Site_Low", g, DomeSurface.Cargo, new Vector3(49f, 1f, 20f), new Vector3(2f, 2f, 2f));
            SitePair(d, "Crate_Site_Mid", g, DomeSurface.Cargo, new Vector3(51.2f, 1f, 20f), new Vector3(2f, 2f, 2f));
            SitePair(d, "Crate_Site_Top", g, DomeSurface.Cargo, new Vector3(50.1f, 3f, 20f), new Vector3(2f, 2f, 2f));
            SitePair(d, "Container_Site", g, DomeSurface.Vehicle, new Vector3(64f, 1.3f, 15f), new Vector3(6f, 2.6f, 2.4f), true);
            SitePair(d, "Pillar_Site", g, DomeSurface.Platform, new Vector3(54f, wy, 31f), new Vector3(1.8f, wh, 1.8f), true);
            SitePair(d, "Barrier_Site_Long", g, DomeSurface.Drum, new Vector3(60f, 0.55f, 27f), new Vector3(0.5f, 1.1f, 4f));
            SitePair(d, "Barrier_Site_Back", g, DomeSurface.Drum, new Vector3(53f, 0.55f, 28f), new Vector3(4f, 1.1f, 0.5f));

            SitePair(d, "Deck_Heaven", g, DomeSurface.Platform, new Vector3(66f, DeckTop * 0.5f, 33f), new Vector3(8f, DeckTop, 6f), true, true);
            SitePair(d, "Rail_Heaven_North", g, DomeSurface.Platform, new Vector3(66f, DeckTop + 0.5f, 35.8f), new Vector3(8f, 1f, 0.4f));
            SitePair(d, "Rail_Heaven_Edge", g, DomeSurface.Platform, new Vector3(69.8f, DeckTop + 0.5f, 33f), new Vector3(0.4f, 1f, 6f));
            d.Ramps.Add(new DomeRampSpec { Name = "Ramp_Heaven_A", Start = new Vector3(66f, 0f, 25f), Yaw = 0f, Run = 5f, Rise = DeckTop, Width = 3.4f });
            d.Ramps.Add(new DomeRampSpec { Name = "Ramp_Heaven_B", Start = new Vector3(-66f, 0f, 25f), Yaw = 0f, Run = 5f, Rise = DeckTop, Width = 3.4f });

            SitePair(d, "Container_Approach", g, DomeSurface.Vehicle, new Vector3(62f, 1.3f, -2f), new Vector3(6f, 2.6f, 2.4f), true);
            SitePair(d, "Crate_Approach", g, DomeSurface.Cargo, new Vector3(52f, 1f, -5f), new Vector3(2f, 2f, 2f));
            SitePair(d, "Container_Lobby", g, DomeSurface.Vehicle, new Vector3(44f, 1.3f, -30f), new Vector3(2.4f, 2.6f, 6f), true);
            SitePair(d, "Barrier_Lobby", g, DomeSurface.Drum, new Vector3(53f, 0.55f, -45f), new Vector3(3f, 1.1f, 0.5f));
            SitePair(d, "Crate_Long", g, DomeSurface.Cargo, new Vector3(64f, 1f, -38f), new Vector3(2f, 2f, 2f));
            SitePair(d, "Barrier_Long", g, DomeSurface.Drum, new Vector3(62f, 0.55f, -22f), new Vector3(3f, 1.1f, 0.5f));
            SitePair(d, "Container_Long", g, DomeSurface.Vehicle, new Vector3(68f, 1.3f, -46f), new Vector3(2.4f, 2.6f, 6f), true);
            SitePair(d, "Container_South", g, DomeSurface.Vehicle, new Vector3(36f, 1.3f, -56f), new Vector3(6f, 2.6f, 2.4f), true);
            SitePair(d, "Container_North", g, DomeSurface.Vehicle, new Vector3(36f, 1.3f, 56f), new Vector3(6f, 2.6f, 2.4f), true);
            SitePair(d, "Crate_North", g, DomeSurface.Cargo, new Vector3(48f, 1f, 50f), new Vector3(2f, 2f, 2f));
        }

        private static void AddYards(DomeTacticalData d)
        {
            const string g = "Yards";
            SidePair(d, "Wall_AttackYard", g, DomeSurface.Wall, new Vector3(24f, WallHeight * 0.5f, -54f), new Vector3(1.2f, WallHeight, 12f), true);
            SidePair(d, "Wall_DefendYard", g, DomeSurface.Wall, new Vector3(24f, WallHeight * 0.5f, 55f), new Vector3(1.2f, WallHeight, 14f), true);
            SidePair(d, "Barrier_AttackYard", g, DomeSurface.Drum, new Vector3(8f, 0.55f, -52f), new Vector3(4f, 1.1f, 0.5f));
            SidePair(d, "Barrier_DefendYard", g, DomeSurface.Drum, new Vector3(8f, 0.55f, 52f), new Vector3(4f, 1.1f, 0.5f));
        }

        private static void AddBombSites(DomeTacticalData d)
        {
            AddBombSite(d, 'A', new Vector3(58.8f, 0f, 18f), false);
            AddBombSite(d, 'B', new Vector3(-58.8f, 0f, 18f), true);
        }

        private static void AddBombSite(DomeTacticalData d, char site, Vector3 origin, bool mirror)
        {
            BombSiteSet set = BombSiteProps.Build(site, origin, mirror, true);
            foreach (BombSiteProp prop in set.Props)
            {
                d.Blocks.Add(new DomeBlock
                {
                    Name = prop.Name,
                    Group = "BombSites",
                    Surface = SurfaceOf(prop.Paint),
                    Center = prop.Center,
                    Size = prop.Size,
                    Round = prop.Round,
                    Solid = prop.Solid
                });
            }

            d.Lights.AddRange(set.Lights);
        }

        private static DomeSurface SurfaceOf(BombSitePaint paint)
        {
            switch (paint)
            {
                case BombSitePaint.Hazard: return DomeSurface.Hazard;
                case BombSitePaint.Explosive: return DomeSurface.Explosive;
                case BombSitePaint.Beacon: return DomeSurface.Beacon;
                default: return DomeSurface.Platform;
            }
        }
        private static void AddZones(DomeTacticalData d)
        {
            var siteA = new Bounds(new Vector3(56f, 1f, 24f), new Vector3(14f, 3.2f, 14f));
            var siteB = new Bounds(Mirror(siteA.center), siteA.size);
            d.Zones.Add(new DomeZoneSpec { Name = "PlantZone_A", Kind = DomeZoneKind.Plant, Site = "A", Bounds = siteA });
            d.Zones.Add(new DomeZoneSpec { Name = "PlantZone_B", Kind = DomeZoneKind.Plant, Site = "B", Bounds = siteB });
            d.Zones.Add(new DomeZoneSpec
            {
                Name = "AttackYard", Kind = DomeZoneKind.Yard, Site = AttackSite,
                Bounds = new Bounds(new Vector3(0f, 1.5f, -62f), new Vector3(32f, 3f, 14f))
            });
            d.Zones.Add(new DomeZoneSpec
            {
                Name = "DefendYard", Kind = DomeZoneKind.Yard, Site = DefendSite,
                Bounds = new Bounds(new Vector3(0f, 1.5f, 62f), new Vector3(32f, 3f, 14f))
            });
        }

        private static void AddSpawns(DomeTacticalData d)
        {
            float[] xs = { -9f, -3f, 3f, 9f, -6f, 6f };
            float[] zs = { 62f, 62f, 62f, 62f, 67f, 67f };
            for (int i = 0; i < xs.Length; i++)
            {
                string n = (i + 1).ToString("00");
                d.Spawns.Add(new DomeSpawnSpec { Name = "Spawn_A" + n, Team = 0, Position = new Vector3(xs[i], 0.1f, -zs[i]), Yaw = 0f });
                d.Spawns.Add(new DomeSpawnSpec { Name = "Spawn_D" + n, Team = 1, Position = new Vector3(xs[i], 0.1f, zs[i]), Yaw = 180f });
            }
        }

        private static void Wp(DomeTacticalData d, string name, float x, float y, float z, bool mirror = true)
        {
            d.Waypoints.Add(new DomeWaypointSpec { Name = name + (mirror ? "_A" : string.Empty), Position = new Vector3(x, y, z) });
            if (mirror)
                d.Waypoints.Add(new DomeWaypointSpec { Name = name + "_B", Position = new Vector3(-x, y, z) });
        }

        private static void AddWaypoints(DomeTacticalData d)
        {
            Wp(d, "Site_Plant", 56f, 0f, 24f);
            Wp(d, "Site_West", 46f, 0f, 26f);
            Wp(d, "Site_North", 56f, 0f, 34f);
            Wp(d, "Site_Long", 66f, 0f, 19f);
            Wp(d, "Site_Heaven", 66f, DeckTop, 33f);
            Wp(d, "Short_Mouth", 46f, 0f, 13f);
            Wp(d, "Long_Mouth", 65f, 0f, 12f);
            Wp(d, "Approach", 56f, 0f, 2f);
            Wp(d, "Approach_Inner", 46f, 0f, -2f);
            Wp(d, "Lobby", 48f, 0f, -20f);
            Wp(d, "Long_Lane", 59f, 0f, -24f);
            Wp(d, "Lobby_South", 48f, 0f, -52f);
            Wp(d, "Long_South", 62f, 0f, -56f);
            Wp(d, "South_Band", 36f, 0f, -64f);
            Wp(d, "North_Band", 56f, 0f, 46f);
            Wp(d, "North_Band_Mid", 32f, 0f, 46f);
            Wp(d, "Door", 44f, 0f, 24f);
            Wp(d, "Gate", 44f, 0f, 0f);
            Wp(d, "Yard_Attack", 6f, 0f, -58f);
            Wp(d, "Yard_Defend", 6f, 0f, 58f);
            Wp(d, "Mid_South", 14f, 0f, -44f);
            Wp(d, "Mid_North", 14f, 0f, 44f);
            Wp(d, "Dome_Mid", 27f, 0f, 0f);
            Wp(d, "Dome_Corner_S", 20f, 0f, -20f);
            Wp(d, "Dome_Corner_N", 20f, 0f, 20f);
            Wp(d, "Corridor_N", 0f, 0f, 27f, false);
            Wp(d, "Corridor_S", 0f, 0f, -27f, false);
            Wp(d, "Gate_N", 0f, 0f, 44f, false);
            Wp(d, "Gate_S", 0f, 0f, -44f, false);
        }

        private static void Route(DomeTacticalData d, string name, params Vector3[] points)
        {
            d.Routes.Add(new DomeRouteSpec { Name = name, Points = points });
        }

        private static Vector3[] MirrorAll(Vector3[] points)
        {
            var m = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
                m[i] = Mirror(points[i]);
            return m;
        }

        private static void Pair(DomeTacticalData d, string name, params Vector3[] eastPoints)
        {
            Route(d, name + " A", eastPoints);
            Route(d, name + " B", MirrorAll(eastPoints));
        }

        private static Vector3 P(float x, float z)
        {
            return new Vector3(x, 0f, z);
        }

        private static void AddRoutes(DomeTacticalData d)
        {
            Pair(d, "Long", P(0f, -64f), P(59f, -64f), P(59f, -12f), P(68f, -6f), P(68f, 20f), P(62f, 22f), P(56f, 24f));
            Pair(d, "Short", P(0f, -64f), P(48f, -64f), P(48f, -8f), P(47f, 12f), P(52f, 16f), P(56f, 24f));
            Pair(d, "Door", P(41f, 24f), P(56f, 24f));
            Pair(d, "Defend", P(0f, 58f), P(0f, 45f), P(56f, 45f), P(56f, 36f), P(56f, 26f));
            Route(d, "Rotate North", P(56f, 45f), P(-56f, 45f));
            Route(d, "Rotate South", P(56f, -64f), P(-56f, -64f));
        }
    }
}
