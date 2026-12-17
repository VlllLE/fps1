using System;
using System.Collections.Generic;
using UnityEngine;

namespace FpsMaps
{
    /// <summary>One primitive of a generated tactical map. <see cref="Surface"/> is a map-specific enum value stored as an int.</summary>
    [Serializable]
    public sealed class MapBlock
    {
        public string Name;
        public string Group;
        public int Surface;
        public Vector3 Center;
        public Vector3 Size;
        public Vector3 Euler;
        public bool Solid = true;
        public bool Round;

        /// <summary>Visual only: no shadows (distant skyline, glow decals).</summary>
        public bool Flat;

        public Bounds Aabb => new Bounds(Center, Size);
    }

    [Serializable]
    public sealed class MapLight
    {
        public string Name;
        public Vector3 Position;
        public Color Color;
        public float Intensity;
        public float Range;
    }

    [Serializable]
    public sealed class MapSpawn
    {
        public string Name;
        public int Team;
        public Vector3 Position;
        public float Yaw;
    }

    [Serializable]
    public sealed class MapWaypoint
    {
        public string Name;
        public string Area;
        public Vector3 Position;
    }

    [Serializable]
    public sealed class MapArea
    {
        public string Name;
        public string Kind;
        public Bounds Bounds;
    }

    /// <summary>A named bot walk-through: the bot starts at <see cref="Start"/> and has to visit every point.</summary>
    [Serializable]
    public sealed class MapRoute
    {
        public string Name;
        public Vector3 Start;
        public List<Vector3> Points = new List<Vector3>();
    }

    /// <summary>Pure data of a generated tactical map; the editor builder turns it into a scene.</summary>
    public sealed class TacticalMapData
    {
        public readonly List<MapBlock> Blocks = new List<MapBlock>();
        public readonly List<MapLight> Lights = new List<MapLight>();
        public readonly List<MapSpawn> Spawns = new List<MapSpawn>();
        public readonly List<MapWaypoint> Waypoints = new List<MapWaypoint>();
        public readonly List<MapArea> Areas = new List<MapArea>();
        public readonly List<MapRoute> Routes = new List<MapRoute>();
        public readonly List<MapZone> Zones = new List<MapZone>();

        public MapZone FindZone(string name)
        {
            for (int i = 0; i < Zones.Count; i++)
            {
                if (Zones[i].Name == name)
                    return Zones[i];
            }

            return null;
        }

        public MapArea FindArea(string name)
        {
            for (int i = 0; i < Areas.Count; i++)
            {
                if (Areas[i].Name == name)
                    return Areas[i];
            }

            return null;
        }

        public MapWaypoint FindWaypoint(string name)
        {
            for (int i = 0; i < Waypoints.Count; i++)
            {
                if (Waypoints[i].Name == name)
                    return Waypoints[i];
            }

            return null;
        }
    }

    /// <summary>Which surface (enum value as int) each shared tactical element uses on a given map.</summary>
    public sealed class TacticalSurfaceSet
    {
        public int Hazard;
        public int Explosive;
        public int Beacon;
        public int Metal;
        public int PaintWhite;
        public int PaintAttack;
        public int PaintDefend;
        public int PaintPlant;
    }

    /// <summary>Authoring helpers shared by the generated tactical maps (boxes, ramps, bomb sites, markers, routes).</summary>
    public abstract class TacticalLayoutKit
    {
        public const float SiteZoneWidth = 16f;
        public const float SiteZoneDepth = 14f;

        protected readonly TacticalMapData Data = new TacticalMapData();
        private string group = "Misc";

        protected abstract TacticalSurfaceSet Surfaces { get; }

        protected void G(string name)
        {
            group = name;
        }

        protected MapBlock Box(string name, int surface, float x0, float x1, float y0, float y1, float z0, float z1, bool solid = true)
        {
            float ax = Mathf.Min(x0, x1), bx = Mathf.Max(x0, x1);
            float ay = Mathf.Min(y0, y1), by = Mathf.Max(y0, y1);
            float az = Mathf.Min(z0, z1), bz = Mathf.Max(z0, z1);
            if (bx - ax < 0.001f || by - ay < 0.001f || bz - az < 0.001f)
                return null;

            var b = new MapBlock
            {
                Name = name,
                Group = group,
                Surface = surface,
                Center = new Vector3((ax + bx) * 0.5f, (ay + by) * 0.5f, (az + bz) * 0.5f),
                Size = new Vector3(bx - ax, by - ay, bz - az),
                Solid = solid
            };
            Data.Blocks.Add(b);
            return b;
        }

        protected MapBlock Piece(string name, int surface, Vector3 center, Vector3 size, Vector3 euler, bool solid = true, bool round = false)
        {
            var b = new MapBlock { Name = name, Group = group, Surface = surface, Center = center, Size = size, Euler = euler, Solid = solid, Round = round };
            Data.Blocks.Add(b);
            return b;
        }

        /// <summary>Upright cylinder with the given diameter standing on y0.</summary>
        protected MapBlock Cyl(string name, int surface, float cx, float cz, float diameter, float y0, float y1, bool solid = true)
        {
            var b = new MapBlock
            {
                Name = name, Group = group, Surface = surface,
                Center = new Vector3(cx, (y0 + y1) * 0.5f, cz),
                Size = new Vector3(diameter, y1 - y0, diameter),
                Solid = solid, Round = true
            };
            Data.Blocks.Add(b);
            return b;
        }

        /// <summary>A slab whose top surface climbs from (zA, yA) to (zB, yB) across x0..x1.</summary>
        protected MapBlock RampZ(string name, int surface, float x0, float x1, float zA, float yA, float zB, float yB, float thickness = 0.6f)
        {
            float dz = zB - zA, dy = yB - yA;
            float len = Mathf.Sqrt(dz * dz + dy * dy);
            float theta = Mathf.Atan2(dy, dz);
            var normal = new Vector3(0f, Mathf.Cos(theta), -Mathf.Sin(theta));
            var mid = new Vector3((x0 + x1) * 0.5f, (yA + yB) * 0.5f, (zA + zB) * 0.5f);
            return Piece(name, surface, mid - normal * (thickness * 0.5f), new Vector3(Mathf.Abs(x1 - x0), thickness, len),
                new Vector3(-theta * Mathf.Rad2Deg, 0f, 0f));
        }

        /// <summary>A slab whose top surface climbs from (xA, yA) to (xB, yB) across z0..z1.</summary>
        protected MapBlock RampX(string name, int surface, float z0, float z1, float xA, float yA, float xB, float yB, float thickness = 0.6f)
        {
            float dx = xB - xA, dy = yB - yA;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            float theta = Mathf.Atan2(dy, dx);
            var normal = new Vector3(-Mathf.Sin(theta), Mathf.Cos(theta), 0f);
            var mid = new Vector3((xA + xB) * 0.5f, (yA + yB) * 0.5f, (z0 + z1) * 0.5f);
            return Piece(name, surface, mid - normal * (thickness * 0.5f), new Vector3(len, thickness, Mathf.Abs(z1 - z0)),
                new Vector3(0f, 0f, theta * Mathf.Rad2Deg));
        }

        /// <summary>East-west wall along x0..x1 at zc; <paramref name="gaps"/> are ascending x pairs left open (with a lintel above when lintelY &gt; 0).</summary>
        protected void WallX(string n, int surface, float x0, float x1, float zc, float t, float h, float lintelY, params float[] gaps)
        {
            float cur = x0;
            int i = 0;
            for (int k = 0; k + 1 < gaps.Length; k += 2)
            {
                Box(n + "_" + i, surface, cur, gaps[k], 0f, h, zc - t * 0.5f, zc + t * 0.5f);
                if (lintelY > 0f)
                    Box(n + "_Lintel" + i, surface, gaps[k], gaps[k + 1], lintelY, h, zc - t * 0.5f, zc + t * 0.5f);
                cur = gaps[k + 1];
                i++;
            }

            Box(n + "_" + i, surface, cur, x1, 0f, h, zc - t * 0.5f, zc + t * 0.5f);
        }

        /// <summary>North-south wall along z0..z1 at xc; <paramref name="gaps"/> are ascending z pairs left open.</summary>
        protected void WallZ(string n, int surface, float z0, float z1, float xc, float t, float h, float lintelY, params float[] gaps)
        {
            float cur = z0;
            int i = 0;
            for (int k = 0; k + 1 < gaps.Length; k += 2)
            {
                Box(n + "_" + i, surface, xc - t * 0.5f, xc + t * 0.5f, 0f, h, cur, gaps[k]);
                if (lintelY > 0f)
                    Box(n + "_Lintel" + i, surface, xc - t * 0.5f, xc + t * 0.5f, lintelY, h, gaps[k], gaps[k + 1]);
                cur = gaps[k + 1];
                i++;
            }

            Box(n + "_" + i, surface, xc - t * 0.5f, xc + t * 0.5f, 0f, h, cur, z1);
        }

        protected static Vector3 Local(Vector3 origin, float yaw, float x, float y, float z)
        {
            return origin + Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, y, z);
        }

        /// <summary>A flat decal (floor paint, glow pool); never solid.</summary>
        protected MapBlock Paint(string name, int surface, float x0, float x1, float z0, float z1, float y = 0.02f)
        {
            MapBlock b = Box(name, surface, x0, x1, y - 0.015f, y + 0.015f, z0, z1, false);
            if (b != null)
                b.Flat = true;
            return b;
        }

        protected MapBlock Disc(string name, int surface, float cx, float cz, float diameter, float y = 0.03f)
        {
            MapBlock b = Cyl(name, surface, cx, cz, diameter, y - 0.025f, y + 0.025f, false);
            b.Flat = true;
            return b;
        }

        protected void Light(string name, Vector3 pos, Color color, float intensity, float range)
        {
            Data.Lights.Add(new MapLight { Name = name, Position = pos, Color = color, Intensity = intensity, Range = range });
        }

        protected void Wp(string name, string area, float x, float y, float z)
        {
            Data.Waypoints.Add(new MapWaypoint { Name = name, Area = area, Position = new Vector3(x, y, z) });
        }

        protected Vector3 WaypointPosition(string name)
        {
            MapWaypoint w = Data.FindWaypoint(name);
            if (w == null)
                throw new KeyNotFoundException("Waypoint not found: " + name);
            return w.Position;
        }

        protected void AddRoute(string name, Vector3 start, params Vector3[] points)
        {
            var route = new MapRoute { Name = name, Start = start };
            route.Points.AddRange(points);
            Data.Routes.Add(route);
        }

        protected void AddArea(string name, string kind, float x0, float x1, float y0, float y1, float z0, float z1)
        {
            var bounds = new Bounds();
            bounds.SetMinMax(new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Min(z0, z1)), new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), Mathf.Max(z0, z1)));
            Data.Areas.Add(new MapArea { Name = name, Kind = kind, Bounds = bounds });
        }

        protected void AddBombSite(char site, Vector3 origin, bool mirrorX, bool towerInFront = false)
        {
            BombSiteSet set = BombSiteProps.Build(site, origin, mirrorX, towerInFront);
            foreach (BombSiteProp prop in set.Props)
            {
                MapBlock b = Box(prop.Name, SurfaceOf(prop.Paint), prop.Center.x - prop.Size.x * 0.5f, prop.Center.x + prop.Size.x * 0.5f,
                    prop.Center.y - prop.Size.y * 0.5f, prop.Center.y + prop.Size.y * 0.5f,
                    prop.Center.z - prop.Size.z * 0.5f, prop.Center.z + prop.Size.z * 0.5f, prop.Solid);
                b.Round = prop.Round;
            }

            foreach (BombSiteLight l in set.Lights)
                Light(l.Name, l.Position, l.Color, l.Intensity, l.Range);
        }

        private int SurfaceOf(BombSitePaint paint)
        {
            switch (paint)
            {
                case BombSitePaint.Hazard: return Surfaces.Hazard;
                case BombSitePaint.Explosive: return Surfaces.Explosive;
                case BombSitePaint.Beacon: return Surfaces.Beacon;
                default: return Surfaces.Metal;
            }
        }

        protected void GroundLetter(char c, float cx, float cz)
        {
            const float w = 3.6f;
            const float h = 5.4f;
            const float t = 0.7f;
            float x0 = cx - w * 0.5f, x1 = cx + w * 0.5f, z0 = cz - h * 0.5f, z1 = cz + h * 0.5f;
            string n = "Letter" + c;
            int paint = Surfaces.PaintWhite;
            Paint(n + "_L", paint, x0, x0 + t, z0, z1);
            if (c == 'A')
            {
                Paint(n + "_R", paint, x1 - t, x1, z0, z1);
                Paint(n + "_Top", paint, x0, x1, z1 - t, z1);
                Paint(n + "_Mid", paint, x0, x1, cz - t * 0.5f, cz + t * 0.5f);
            }
            else
            {
                Paint(n + "_Top", paint, x0, x1 - t * 0.5f, z1 - t, z1);
                Paint(n + "_Mid", paint, x0, x1 - t * 0.5f, cz - t * 0.5f, cz + t * 0.5f);
                Paint(n + "_Bot", paint, x0, x1 - t * 0.5f, z0, z0 + t);
                Paint(n + "_RU", paint, x1 - t, x1, cz, z1 - t * 0.5f);
                Paint(n + "_RD", paint, x1 - t, x1, z0 + t * 0.5f, cz);
            }
        }

        protected void PlantRing(string site, float cx, float cz)
        {
            const float hx = SiteZoneWidth * 0.5f;
            const float hz = SiteZoneDepth * 0.5f;
            const float t = 0.3f;
            string n = "PlantRing_" + site;
            Paint(n + "_S", Surfaces.PaintPlant, cx - hx, cx + hx, cz - hz, cz - hz + t);
            Paint(n + "_N", Surfaces.PaintPlant, cx - hx, cx + hx, cz + hz - t, cz + hz);
            Paint(n + "_W", Surfaces.PaintPlant, cx - hx, cx - hx + t, cz - hz + t, cz + hz - t);
            Paint(n + "_E", Surfaces.PaintPlant, cx + hx - t, cx + hx, cz - hz + t, cz + hz - t);
        }

        /// <summary>Coloured stripe across the yard's front edge and spawn markings.</summary>
        protected void YardMarkings(bool attack, float x0, float x1, float zFront, float zSpawn, float[] spawnXs)
        {
            int paint = attack ? Surfaces.PaintAttack : Surfaces.PaintDefend;
            string t = attack ? "A" : "D";
            float dir = attack ? 1f : -1f;
            Paint("YardLine_" + t, paint, x0, x1, zFront - 0.25f, zFront + 0.25f);
            for (int i = 0; i < spawnXs.Length; i++)
                Paint("SpawnMark_" + t + i, paint, spawnXs[i] - 0.9f, spawnXs[i] + 0.9f, zSpawn - 0.9f * dir, zSpawn + 0.9f * dir);
        }

        /// <summary>Spawn_A## / Spawn_D## rows plus the PlayerSpawn (first attacker slot at index <paramref name="playerIndex"/>), and mid-map Spawn_FFA## pads for Solo Hunt spread.</summary>
        protected void SpawnRows(float[] xs, float attackerZ, float defenderZ, int playerIndex, float stagger = 2f)
        {
            for (int team = 0; team < 2; team++)
            {
                for (int i = 0; i < xs.Length; i++)
                {
                    float back = (i % 2) * stagger;
                    float z = team == 0 ? attackerZ - back : defenderZ + back;
                    string name = team == 0 && i == playerIndex ? "PlayerSpawn" : "Spawn_" + (team == 0 ? "A" : "D") + (i + 1).ToString("00");
                    Data.Spawns.Add(new MapSpawn { Name = name, Team = team, Position = new Vector3(xs[i], 0.05f, z), Yaw = team == 0 ? 0f : 180f });
                }
            }

            float midZ = (attackerZ + defenderZ) * 0.5f;
            for (int i = 0; i < xs.Length; i++)
            {
                float z = midZ + ((i % 2 == 0) ? stagger : -stagger);
                Data.Spawns.Add(new MapSpawn
                {
                    Name = "Spawn_FFA" + (i + 1).ToString("00"),
                    Team = -1,
                    Position = new Vector3(xs[i], 0.05f, z),
                    Yaw = i % 2 == 0 ? 90f : 270f
                });
            }

            int p = Data.Spawns.FindIndex(sp => sp.Name == "PlayerSpawn");
            MapSpawn player = Data.Spawns[p];
            Data.Spawns.RemoveAt(p);
            Data.Spawns.Insert(0, player);
        }
    }
}
