using UnityEngine;

namespace FpsMaps.Wasteland
{
    public enum WastelandSurface
    {
        Sand,
        SandDark,
        Rock,
        Concrete,
        ConcreteDark,
        Asphalt,
        Rubble,
        RustRed,
        RustBlue,
        RustYellow,
        RustGrey,
        RustGreen,
        Wood,
        Crate,
        Hazard,
        Skyline,
        Glow,
        Lamp,
        Tire,
        Sandbag,
        Explosive,
        Beacon,
        PaintWhite,
        PaintAttack,
        PaintDefend,
        PaintPlant
    }

    /// <summary>
    /// Pure-data layout of Wasteland, the nuclear blast-zone tactical map (metres, origin at the map centre, ground at y = 0,
    /// +Z = north). Attackers start in the south yard and defenders in the north yard; three routes cross the 100 x 108 m
    /// playfield, each with its own landmark:
    ///   West "Highway": a rusted pile-up of cars, a bus and a tanker under a collapsed overpass whose deck is a walkable ramp
    ///     route that lands near site A.
    ///   Middle "Cooling Tower": a broken cooling tower ring with a glowing reactor stub inside, leading to the ruined apartment
    ///     block (ground floor, collapsed upper slab reached by a rubble ramp).
    ///   East "Bunker Line": two concrete bunkers with blast-door openings, sandbags and a wrecked APC, ending at site B.
    /// Site A is a ruined gas station, site B a reactor ruin with a chimney. Irradiated green pools glow across the map.
    /// </summary>
    public static class WastelandLayout
    {
        public const string SceneName = "Wasteland";
        public const string ScenePath = "Assets/Scenes/Wasteland.unity";
        public const string RootFolder = "Assets/Maps/Wasteland";

        public const float HalfWidth = 50f;
        public const float GateZ = 54f;
        public const float YardOuterZ = 70f;

        public const float SitePlantX = 32f;
        public const float SitePlantZ = 36f;
        public const float ClusterX = 37.6f;
        public const float ClusterZ = 32.4f;

        public const float TowerRadius = 12f;
        public const float DeckY = 4f;

        public static readonly float[] GateCenters = { -34f, 0f, 34f };

        public static readonly Color GreenGlow = new Color(0.35f, 1f, 0.28f);
        public static readonly Color Amber = new Color(1f, 0.68f, 0.34f);

        public static TacticalMapData Create()
        {
            var gen = new Generator();
            gen.Build();
            return gen.Data;
        }

        private static float Rand(int seed)
        {
            float v = Mathf.Sin(seed * 12.9898f + 4.1414f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private sealed class Generator : TacticalLayoutKit
        {
            public new TacticalMapData Data => base.Data;

            private static readonly TacticalSurfaceSet Set = new TacticalSurfaceSet
            {
                Hazard = (int)WastelandSurface.Hazard,
                Explosive = (int)WastelandSurface.Explosive,
                Beacon = (int)WastelandSurface.Beacon,
                Metal = (int)WastelandSurface.RustGrey,
                PaintWhite = (int)WastelandSurface.PaintWhite,
                PaintAttack = (int)WastelandSurface.PaintAttack,
                PaintDefend = (int)WastelandSurface.PaintDefend,
                PaintPlant = (int)WastelandSurface.PaintPlant
            };

            protected override TacticalSurfaceSet Surfaces => Set;

            private static int S(WastelandSurface s) => (int)s;

            public void Build()
            {
                Ground();
                Perimeter();
                Gates();
                Highway();
                CoolingTower();
                RuinedBlock();
                BunkerLine();
                GasStation();
                ReactorRuin();
                Pools();
                Debris();
                Skyline();
                BombSites();
                Markers();
                Spawns();
                Waypoints();
                Areas();
                Zones();
                Routes();
            }

            #region Helpers

            private void WallX(string n, WastelandSurface s, float x0, float x1, float zc, float t, float h, float lintelY, params float[] gaps)
            {
                float cur = x0;
                int i = 0;
                for (int k = 0; k + 1 < gaps.Length; k += 2)
                {
                    Box(n + "_" + i, S(s), cur, gaps[k], 0f, h, zc - t * 0.5f, zc + t * 0.5f);
                    if (lintelY > 0f)
                        Box(n + "_Lintel" + i, S(s), gaps[k], gaps[k + 1], lintelY, h, zc - t * 0.5f, zc + t * 0.5f);
                    cur = gaps[k + 1];
                    i++;
                }

                Box(n + "_" + i, S(s), cur, x1, 0f, h, zc - t * 0.5f, zc + t * 0.5f);
            }

            private void WallZ(string n, WastelandSurface s, float z0, float z1, float xc, float t, float h, float lintelY, params float[] gaps)
            {
                float cur = z0;
                int i = 0;
                for (int k = 0; k + 1 < gaps.Length; k += 2)
                {
                    Box(n + "_" + i, S(s), xc - t * 0.5f, xc + t * 0.5f, 0f, h, cur, gaps[k]);
                    if (lintelY > 0f)
                        Box(n + "_Lintel" + i, S(s), xc - t * 0.5f, xc + t * 0.5f, lintelY, h, gaps[k], gaps[k + 1]);
                    cur = gaps[k + 1];
                    i++;
                }

                Box(n + "_" + i, S(s), xc - t * 0.5f, xc + t * 0.5f, 0f, h, cur, z1);
            }

            private void Wheel(string n, Vector3 pos, float yaw, float diameter, float width)
            {
                Piece(n, S(WastelandSurface.Tire), pos, new Vector3(diameter, width, diameter), new Vector3(0f, yaw, 90f), false, true);
            }

            private void Car(string n, float x, float z, float yaw, WastelandSurface paint)
            {
                var o = new Vector3(x, 0f, z);
                var rot = new Vector3(0f, yaw, 0f);
                Piece(n + "_Body", S(paint), Local(o, yaw, 0f, 0.8f, 0f), new Vector3(1.9f, 0.8f, 4.3f), rot);
                Piece(n + "_Cabin", S(paint), Local(o, yaw, 0f, 1.5f, -0.2f), new Vector3(1.7f, 0.7f, 2.2f), rot);
                Piece(n + "_Glass", S(WastelandSurface.Tire), Local(o, yaw, 0f, 1.52f, -0.2f), new Vector3(1.74f, 0.4f, 2.0f), rot, false);
                foreach (float sx in new[] { -0.95f, 0.95f })
                {
                    foreach (float sz in new[] { -1.4f, 1.4f })
                        Wheel(n + "_Wheel", Local(o, yaw, sx, 0.35f, sz), yaw, 0.7f, 0.3f);
                }
            }

            private void Bus(string n, float x, float z, float yaw, WastelandSurface paint)
            {
                var o = new Vector3(x, 0f, z);
                var rot = new Vector3(0f, yaw, 0f);
                Piece(n + "_Body", S(paint), Local(o, yaw, 0f, 1.8f, 0f), new Vector3(2.6f, 2.8f, 10.5f), rot);
                Piece(n + "_Windows", S(WastelandSurface.Tire), Local(o, yaw, 0f, 2.55f, 0f), new Vector3(2.64f, 0.8f, 9.6f), rot, false);
                foreach (float sx in new[] { -1.3f, 1.3f })
                {
                    foreach (float sz in new[] { -3.4f, 3.4f })
                        Wheel(n + "_Wheel", Local(o, yaw, sx, 0.55f, sz), yaw, 1.1f, 0.35f);
                }
            }

            private void Tanker(string n, float x, float z, float yaw)
            {
                var o = new Vector3(x, 0f, z);
                Piece(n + "_Cab", S(WastelandSurface.RustRed), Local(o, yaw, 0f, 1.6f, -5.2f), new Vector3(2.5f, 2.2f, 2.6f), new Vector3(0f, yaw, 0f));
                Piece(n + "_Chassis", S(WastelandSurface.RustGrey), Local(o, yaw, 0f, 0.7f, -0.5f), new Vector3(2.2f, 0.5f, 9f), new Vector3(0f, yaw, 0f));
                Piece(n + "_Tank", S(WastelandSurface.RustYellow), Local(o, yaw, 0f, 1.95f, 0.5f), new Vector3(2.6f, 6.5f, 2.6f), new Vector3(90f, yaw, 0f), true, true);
                foreach (float sz in new[] { -5f, -0.5f, 2.5f })
                {
                    foreach (float sx in new[] { -1.2f, 1.2f })
                        Wheel(n + "_Wheel", Local(o, yaw, sx, 0.5f, sz), yaw, 1f, 0.35f);
                }
            }

            private void Apc(string n, float x, float z, float yaw)
            {
                var o = new Vector3(x, 0f, z);
                var rot = new Vector3(0f, yaw, 0f);
                Piece(n + "_Hull", S(WastelandSurface.RustGreen), Local(o, yaw, 0f, 1.3f, 0f), new Vector3(2.8f, 1.6f, 6f), rot);
                Piece(n + "_Turret", S(WastelandSurface.RustGreen), Local(o, yaw, 0f, 2.4f, -0.4f), new Vector3(1.8f, 0.7f, 1.8f), rot, true, true);
                Piece(n + "_Barrel", S(WastelandSurface.RustGrey), Local(o, yaw, 0.3f, 2.5f, 1.4f), new Vector3(0.22f, 3f, 0.22f), new Vector3(90f, yaw, 0f), false, true);
                foreach (float sx in new[] { -1.55f, 1.55f })
                {
                    foreach (float sz in new[] { -2f, 0f, 2f })
                        Wheel(n + "_Wheel", Local(o, yaw, sx, 0.6f, sz), yaw, 1.2f, 0.5f);
                }
            }

            private void Rubble(string n, float cx, float cz, int seed, int count = 5, float spread = 1.6f)
            {
                for (int i = 0; i < count; i++)
                {
                    int k = seed * 31 + i * 7;
                    float w = 0.9f + Rand(k) * 1.4f;
                    float h = 0.5f + Rand(k + 1) * 0.9f;
                    float d = 0.9f + Rand(k + 2) * 1.2f;
                    float ang = Rand(k + 3) * Mathf.PI * 2f;
                    float rad = Rand(k + 4) * spread;
                    Piece(n + "_" + i, S(i % 2 == 0 ? WastelandSurface.Rubble : WastelandSurface.ConcreteDark),
                        new Vector3(cx + Mathf.Cos(ang) * rad, h * 0.5f - 0.05f, cz + Mathf.Sin(ang) * rad), new Vector3(w, h, d),
                        new Vector3((Rand(k + 5) - 0.5f) * 30f, Rand(k + 6) * 180f, (Rand(k + 7) - 0.5f) * 30f));
                }
            }

            #endregion

            #region Ground, perimeter, gates

            private void Ground()
            {
                G("Ground");
                Box("Ground", S(WastelandSurface.Sand), -58f, 58f, -1.5f, 0f, -80f, 80f);
                Paint("Highway_Asphalt", S(WastelandSurface.Asphalt), -49f, -23f, -52f, 52f, 0.012f);
                for (float z = -50f; z < 50f; z += 8f)
                    Paint("Highway_Dash" + z, S(WastelandSurface.PaintWhite), -36.15f, -35.85f, z, z + 3.5f, 0.026f);
                Paint("Yard_Slab_S", S(WastelandSurface.ConcreteDark), -48f, 48f, -70f, -55.2f, 0.01f);
                Paint("Yard_Slab_N", S(WastelandSurface.ConcreteDark), -48f, 48f, 55.2f, 70f, 0.01f);
                Paint("Bunker_Pad", S(WastelandSurface.ConcreteDark), 18f, 48f, -50f, 20f, 0.008f);
                Disc("Scorch_Mid", S(WastelandSurface.SandDark), 0f, 0f, 38f, 0.011f);
                Disc("Scorch_A", S(WastelandSurface.SandDark), -14f, -30f, 16f, 0.011f);
                Disc("Scorch_B", S(WastelandSurface.SandDark), 22f, 24f, 18f, 0.011f);
                Disc("Scorch_C", S(WastelandSurface.SandDark), 42f, -44f, 14f, 0.011f);
            }

            private static float WallHeight(int i)
            {
                return 8f + 6f * Rand(i * 3 + 1);
            }

            private void Perimeter()
            {
                G("Perimeter");
                int i = 0;
                for (float z = -74f; z < 74f; z += 8f, i++)
                {
                    float z1 = Mathf.Min(z + 8f, 74f);
                    Box("Wall_W" + i, S(i % 3 == 0 ? WastelandSurface.Rock : WastelandSurface.ConcreteDark), -54f, -50f, 0f, WallHeight(i), z, z1);
                    Box("Wall_E" + i, S(i % 3 == 1 ? WastelandSurface.Rock : WastelandSurface.ConcreteDark), 50f, 54f, 0f, WallHeight(i + 40), z, z1);
                }

                for (float x = -54f; x < 54f; x += 8f, i++)
                {
                    float x1 = Mathf.Min(x + 8f, 54f);
                    Box("Wall_S" + i, S(i % 2 == 0 ? WastelandSurface.Rock : WastelandSurface.ConcreteDark), x, x1, 0f, WallHeight(i + 80), -74f, -70f);
                    Box("Wall_N" + i, S(i % 2 == 1 ? WastelandSurface.Rock : WastelandSurface.ConcreteDark), x, x1, 0f, WallHeight(i + 120), 70f, 74f);
                }
            }

            private void Gates()
            {
                G("Gates");
                foreach (float sign in new[] { -1f, 1f })
                {
                    string h = sign < 0f ? "S" : "N";
                    float zc = GateZ * sign;
                    WallX("GateWall_" + h, WastelandSurface.Concrete, -50f, 50f, zc, 2f, 5.5f, 0f,
                        -38f, -30f, -4f, 4f, 30f, 38f);
                    foreach (float gx in GateCenters)
                    {
                        string t = gx < -1f ? "W" : gx > 1f ? "E" : "M";
                        Box("GatePost_" + h + t + "L", S(WastelandSurface.RustGrey), gx - 4.8f, gx - 4f, 0f, 7.5f, zc - 0.6f, zc + 0.6f);
                        Box("GatePost_" + h + t + "R", S(WastelandSurface.RustGrey), gx + 4f, gx + 4.8f, 0f, 6.2f, zc - 0.6f, zc + 0.6f);
                        Box("GateBar_" + h + t, S(WastelandSurface.Hazard), gx - 4f, gx - 1f, 6.6f, 7.2f, zc - 0.3f, zc + 0.3f, false);
                    }

                    Box("JerseyL_" + h, S(WastelandSurface.Concrete), -41f, -38.5f, 0f, 1.1f, (GateZ - 5f) * sign - 0.4f, (GateZ - 5f) * sign + 0.4f);
                    Box("JerseyR_" + h, S(WastelandSurface.Concrete), 38.5f, 41f, 0f, 1.1f, (GateZ - 5f) * sign - 0.4f, (GateZ - 5f) * sign + 0.4f);
                    Box("JerseyM_" + h, S(WastelandSurface.Concrete), 4.5f, 8f, 0f, 1.1f, (GateZ + 4f) * sign - 0.4f, (GateZ + 4f) * sign + 0.4f);
                    Box("SandbagsW_" + h, S(WastelandSurface.Sandbag), -37f, -31f, 0f, 1f, (GateZ + 9f) * sign - 0.5f, (GateZ + 9f) * sign + 0.5f);
                    Box("SandbagsE_" + h, S(WastelandSurface.Sandbag), 31f, 37f, 0f, 1f, (GateZ + 9f) * sign - 0.5f, (GateZ + 9f) * sign + 0.5f);
                }

                Car("YardCar_S", -43f, -64f, 40f, WastelandSurface.RustBlue);
                Car("YardCar_N", 43f, 64f, -35f, WastelandSurface.RustRed);
                Car("YardCar_N2", -44f, 62f, 70f, WastelandSurface.RustYellow);
                Car("YardCar_S2", 44f, -62f, -110f, WastelandSurface.RustGrey);
                foreach (float sign in new[] { -1f, 1f })
                {
                    Cyl("FireBarrel_" + sign, S(WastelandSurface.RustRed), -24f, 66f * sign, 0.9f, 0f, 1.1f);
                    Cyl("FireBarrel2_" + sign, S(WastelandSurface.RustRed), 24f, 66f * sign, 0.9f, 0f, 1.1f);
                    Cyl("FireGlow_" + sign, S(WastelandSurface.Lamp), -24f, 66f * sign, 0.7f, 1.1f, 1.18f, false);
                    Cyl("FireGlow2_" + sign, S(WastelandSurface.Lamp), 24f, 66f * sign, 0.7f, 1.1f, 1.18f, false);
                    Light("YardFire_W_" + sign, new Vector3(-24f, 2f, 66f * sign), Amber, 2.4f, 16f);
                    Light("YardFire_E_" + sign, new Vector3(24f, 2f, 66f * sign), Amber, 2.4f, 16f);
                }
            }

            #endregion

            #region Highway (west route)

            private void Highway()
            {
                G("Highway");
                Car("HW_Car1", -46f, -47f, 25f, WastelandSurface.RustRed);
                Car("HW_Car2", -24f, -46f, -50f, WastelandSurface.RustBlue);
                Bus("HW_Bus1", -35f, -36f, 12f, WastelandSurface.RustYellow);
                Car("HW_Car3", -45f, -31.5f, 80f, WastelandSurface.RustGrey);
                Tanker("HW_Tanker", -29f, -20f, -5f);
                Car("HW_Car4", -21f, -1f, 20f, WastelandSurface.RustGreen);
                Bus("HW_Bus2", -44f, 40f, 92f, WastelandSurface.RustBlue);
                Car("HW_Car5", -23f, 18f, 160f, WastelandSurface.RustRed);

                RampZ("Overpass_RampS", S(WastelandSurface.Concrete), -48f, -36f, -26f, 0f, -12f, DeckY, 0.7f);
                Box("Overpass_Deck", S(WastelandSurface.Concrete), -48f, -36f, DeckY - 0.6f, DeckY, -12f, 8f);
                RampZ("Overpass_RampN", S(WastelandSurface.ConcreteDark), -48f, -36f, 8f, DeckY, 22f, 0f, 0.7f);
                foreach (float x in new[] { -46f, -38f })
                {
                    foreach (float z in new[] { -9f, 5f })
                        Cyl("Overpass_Pillar_" + x + "_" + z, S(WastelandSurface.Concrete), x, z, 1.6f, 0f, DeckY - 0.6f);
                }

                Box("Overpass_RailW", S(WastelandSurface.ConcreteDark), -48f, -47.6f, DeckY, DeckY + 1.1f, -12f, 8f);
                Box("Overpass_RailE1", S(WastelandSurface.ConcreteDark), -36.4f, -36f, DeckY, DeckY + 1.1f, -12f, -5f);
                Box("Overpass_RailE2", S(WastelandSurface.ConcreteDark), -36.4f, -36f, DeckY, DeckY + 1.1f, 3f, 8f);
                Piece("Overpass_Rebar", S(WastelandSurface.RustGrey), new Vector3(-42f, DeckY + 1.4f, 8.6f), new Vector3(0.12f, 0.12f, 3.4f), new Vector3(28f, 0f, 0f), false);
                Rubble("Overpass_Rubble", -44f, 12.5f, 11, 4, 1.4f);
                Box("Overpass_Cover1", S(WastelandSurface.Concrete), -45.5f, -43.5f, DeckY, DeckY + 1f, -2.5f, -1.5f);
                Box("Overpass_Cover2", S(WastelandSurface.Concrete), -40.5f, -38.5f, DeckY, DeckY + 1f, 1.5f, 2.5f);

                Light("HW_Fire", new Vector3(-30f, 2f, -33f), Amber, 1.8f, 14f);
            }

            #endregion

            #region Cooling tower (middle route)

            private void CoolingTower()
            {
                G("CoolingTower");
                const int segments = 28;
                float step = 360f / segments;
                float chord = 2f * Mathf.PI * TowerRadius / segments;
                for (int i = 0; i < segments; i++)
                {
                    if (i == 13 || i == 14 || i == 15 || i == 27 || i == 0 || i == 1)
                        continue;

                    float a = i * step;
                    float rad = a * Mathf.Deg2Rad;
                    float h = 9f + 7f * Rand(i + 9);
                    if (i == 12 || i == 16 || i == 26 || i == 2)
                        h = 4f + 2f * Rand(i);
                    if (i == 3 || i == 24)
                        h = 2.4f;
                    Piece("Tower_Seg" + i, S(i % 4 == 0 ? WastelandSurface.ConcreteDark : WastelandSurface.Concrete),
                        new Vector3(Mathf.Sin(rad) * TowerRadius, h * 0.5f, Mathf.Cos(rad) * TowerRadius), new Vector3(1.4f, h, chord + 0.12f),
                        new Vector3(0f, 90f + a, 0f));
                }

                Cyl("Reactor_Stub", S(WastelandSurface.ConcreteDark), 0f, 0f, 5f, 0f, 4f);
                Cyl("Reactor_Core", S(WastelandSurface.Glow), 0f, 0f, 3.6f, 4f, 4.35f, false);
                Cyl("Reactor_Ring", S(WastelandSurface.RustGrey), 0f, 0f, 5.6f, 3.6f, 4f, true);
                Light("Reactor_Glow", new Vector3(0f, 5.6f, 0f), GreenGlow, 3.4f, 16f);
                Rubble("Tower_Rubble_W", -8.5f, 5f, 21, 4, 1.2f);
                Rubble("Tower_Rubble_E", 8.5f, -5f, 22, 4, 1.2f);
                Piece("Tower_FallenSlab", S(WastelandSurface.Concrete), new Vector3(15.5f, 1.0f, -4f), new Vector3(1.6f, 2f, 7f), new Vector3(0f, 18f, 12f));
                Piece("Tower_Pipe", S(WastelandSurface.RustGrey), new Vector3(0f, 7.5f, -15.5f), new Vector3(1.1f, 11f, 1.1f), new Vector3(0f, 0f, 90f), false, true);
                Cyl("Tower_PipeLeg1", S(WastelandSurface.RustGrey), -5f, -15.5f, 1.1f, 0f, 7f);
                Cyl("Tower_PipeLeg2", S(WastelandSurface.RustGrey), 5f, -15.5f, 1.1f, 0f, 7f);
            }

            #endregion

            #region Ruined apartment block (middle route, north)

            private void RuinedBlock()
            {
                G("RuinedBlock");
                const WastelandSurface wall = WastelandSurface.ConcreteDark;
                WallX("Block_South", wall, -9f, 9f, 25.95f, 0.7f, 3.4f, 2.6f, -6f, -2f, 2f, 6f);
                WallX("Block_North", wall, -9f, 9f, 39.65f, 0.7f, 3.4f, 2.6f, -2f, 2f);
                WallZ("Block_West", wall, 26.3f, 39.3f, -8.65f, 0.7f, 3.4f, 2.6f, 28f, 31f);
                WallZ("Block_East", wall, 26.3f, 39.3f, 8.65f, 0.7f, 3.4f, 2.6f, 28f, 31f);
                WallX("Block_Partition", wall, -9f, 9f, 32.35f, 0.7f, 3.4f, 2.6f, -3f, 3f);
                Box("Block_Slab", S(WastelandSurface.Concrete), -9.7f, 9.7f, 3.4f, 4f, 32f, 40.7f);
                RampX("Block_RubbleRamp", S(WastelandSurface.Rubble), 34f, 38f, 9.7f, 4f, 18f, 0f, 0.7f);
                Box("Block_RoofWall1", S(WastelandSurface.Concrete), -9f, -3.5f, 4f, 7.6f, 32f, 32.7f);
                Box("Block_RoofWall2", S(WastelandSurface.Concrete), 4.5f, 9f, 4f, 6.2f, 32f, 32.7f);
                Box("Block_RoofCover", S(WastelandSurface.ConcreteDark), -6.5f, -3.5f, 4f, 5f, 35.8f, 36.4f);
                Box("Block_RoofCover2", S(WastelandSurface.ConcreteDark), 2.5f, 5.5f, 4f, 4.9f, 38f, 38.6f);
                Piece("Block_Leaning", S(WastelandSurface.Concrete), new Vector3(0f, 2.3f, 24.2f), new Vector3(3.4f, 0.45f, 4.2f), new Vector3(-48f, 0f, 0f));
                Box("Block_Crate1", S(WastelandSurface.Crate), -7.6f, -6.4f, 0f, 1.2f, 28.5f, 29.7f);
                Box("Block_Crate2", S(WastelandSurface.Crate), 6.4f, 7.6f, 0f, 1.2f, 35.5f, 36.7f);
                Box("Block_Crate3", S(WastelandSurface.Crate), -7.8f, -6.4f, 0f, 1.4f, 36f, 37.4f);
                Box("Block_Bed", S(WastelandSurface.Wood), -8.3f, -6.3f, 0f, 0.8f, 33.5f, 35.6f);
                Light("Block_Lamp", new Vector3(0f, 2.8f, 36f), Amber, 1.6f, 11f);

                G("CollapsedGarage");
                WallX("Garage_South", WastelandSurface.Concrete, -20f, -12f, -15.7f, 0.6f, 4.4f, 0f, -17.5f, -14.5f);
                WallX("Garage_North", WastelandSurface.Concrete, -20f, -12f, -8.3f, 0.6f, 3.6f, 0f, -18.5f, -15f);
                WallZ("Garage_West", WastelandSurface.ConcreteDark, -15.4f, -8.6f, -19.7f, 0.6f, 4f, 0f, -13.5f, -10.5f);
                Box("Garage_East", S(WastelandSurface.ConcreteDark), -12.6f, -12f, 0f, 3f, -15.4f, -8.6f);
                Box("Garage_Roof", S(WastelandSurface.Concrete), -20f, -15f, 3.4f, 3.9f, -16f, -8f);
                Piece("Garage_Lean", S(WastelandSurface.Concrete), new Vector3(-14.5f, 1.9f, -11.5f), new Vector3(0.45f, 4.4f, 5f), new Vector3(0f, 0f, 35f));
                Car("Garage_Car", -8.5f, -13f, 100f, WastelandSurface.RustGrey);
            }

            #endregion

            #region Bunker line (east route)

            private void Bunker(string n, float x0, float x1, float z0, float z1, float[] gapsS, float[] gapsN, float[] gapsW, float[] gapsE)
            {
                const WastelandSurface wall = WastelandSurface.Concrete;
                WallX(n + "_S", wall, x0, x1, z0 + 0.4f, 0.8f, 3.4f, 2.6f, gapsS);
                WallX(n + "_N", wall, x0, x1, z1 - 0.4f, 0.8f, 3.4f, 2.6f, gapsN);
                WallZ(n + "_W", wall, z0 + 0.8f, z1 - 0.8f, x0 + 0.4f, 0.8f, 3.4f, 2.6f, gapsW);
                WallZ(n + "_E", wall, z0 + 0.8f, z1 - 0.8f, x1 - 0.4f, 0.8f, 3.4f, 2.6f, gapsE);
                Box(n + "_Roof", S(WastelandSurface.ConcreteDark), x0 - 0.4f, x1 + 0.4f, 3.4f, 4.1f, z0 - 0.4f, z1 + 0.4f);
            }

            private void BunkerLine()
            {
                G("Bunkers");
                Bunker("Bunker1", 22f, 36f, -32f, -22f, new[] { 25f, 29f }, new[] { 29f, 33f }, new float[0], new[] { -28f, -25f });
                Box("Bunker1_Partition", S(WastelandSurface.Concrete), 28.6f, 29.4f, 0f, 3.4f, -31.2f, -26.5f);
                Box("Bunker1_Crates1", S(WastelandSurface.Crate), 22.9f, 24.3f, 0f, 1.4f, -30.6f, -29.2f);
                Box("Bunker1_Crates2", S(WastelandSurface.Crate), 22.9f, 24.1f, 1.4f, 2.5f, -30.4f, -29.4f);
                Box("Bunker1_Bunk", S(WastelandSurface.Wood), 30f, 32f, 0f, 0.8f, -30.8f, -28.4f);
                Box("Bunker1_Table", S(WastelandSurface.Wood), 33.2f, 34.8f, 0f, 0.9f, -24.8f, -23.4f);
                Cyl("Bunker1_Mast", S(WastelandSurface.RustGrey), 26f, -27f, 0.4f, 4.1f, 14f);
                Light("Bunker1_LampW", new Vector3(25.5f, 2.8f, -27f), Amber, 1.5f, 8f);
                Light("Bunker1_LampE", new Vector3(32.5f, 2.8f, -26f), Amber, 1.5f, 8f);

                Bunker("Bunker2", 28f, 42f, 2f, 14f, new float[0], new[] { 31f, 35f }, new[] { 6f, 10f }, new float[0]);
                Box("Bunker2_Partition", S(WastelandSurface.Concrete), 35f, 35.8f, 0f, 3.4f, 2.8f, 7f);
                Box("Bunker2_Crates", S(WastelandSurface.Crate), 40.6f, 41.8f, 0f, 1.3f, 3.2f, 4.6f);
                Box("Bunker2_Bunk", S(WastelandSurface.Wood), 36.5f, 38.5f, 0f, 0.8f, 11.2f, 13f);
                Box("Bunker2_Table", S(WastelandSurface.Wood), 29.2f, 30.8f, 0f, 0.9f, 3.2f, 4.6f);
                Light("Bunker2_LampW", new Vector3(31.5f, 2.8f, 8f), Amber, 1.5f, 8f);
                Light("Bunker2_LampE", new Vector3(38f, 2.8f, 8f), Amber, 1.5f, 8f);

                Box("Sandbag_B1S_W", S(WastelandSurface.Sandbag), 21f, 24.5f, 0f, 0.95f, -36f, -35f);
                Box("Sandbag_B1S_E", S(WastelandSurface.Sandbag), 29.5f, 33f, 0f, 0.95f, -36f, -35f);
                Box("Sandbag_B2W_N", S(WastelandSurface.Sandbag), 23.5f, 25.5f, 0f, 0.95f, 11f, 14f);
                Box("Sandbag_B2W_S", S(WastelandSurface.Sandbag), 23.5f, 25.5f, 0f, 0.95f, 2f, 5f);
                Apc("APC", 44f, -10f, 160f);
                Car("BL_Car", 42f, -40f, 55f, WastelandSurface.RustYellow);
                Rubble("BL_Rubble1", 44f, -22f, 31, 4, 1.4f);
                Rubble("BL_Rubble2", 18.5f, -12f, 32, 4, 1.4f);
                Rubble("BL_Rubble3", 46f, 6f, 33, 3, 1.2f);
            }

            #endregion

            #region Site A (gas station) and site B (reactor ruin)

            private void GasStation()
            {
                G("GasStation");
                Box("Canopy_Roof", S(WastelandSurface.RustYellow), -23f, -11f, 5.1f, 5.6f, 40f, 48f);
                foreach (float x in new[] { -22f, -12f })
                {
                    foreach (float z in new[] { 41f, 47f })
                        Cyl("Canopy_Pillar_" + x + "_" + z, S(WastelandSurface.Concrete), x, z, 0.7f, 0f, 5.1f);
                }

                Box("Pump1", S(WastelandSurface.RustRed), -19.4f, -18.6f, 0f, 1.5f, 45.2f, 45.8f);
                Box("Pump2", S(WastelandSurface.RustRed), -15.4f, -14.6f, 0f, 1.5f, 45.2f, 45.8f);
                Box("Pump1_Top", S(WastelandSurface.Lamp), -19.4f, -18.6f, 1.5f, 1.65f, 45.2f, 45.8f, false);
                Box("Shop_Back", S(WastelandSurface.ConcreteDark), -23f, -11f, 0f, 4.2f, 50.8f, 51.6f);
                Box("Shop_Side", S(WastelandSurface.ConcreteDark), -23.2f, -22.4f, 0f, 3.2f, 48.2f, 51.6f);
                Box("Shop_SideE", S(WastelandSurface.Concrete), -11.8f, -11f, 0f, 2.2f, 49f, 51.6f);
                Cyl("Sign_Pole", S(WastelandSurface.RustGrey), -9f, 38f, 0.5f, 0f, 9f);
                Box("Sign_Panel", S(WastelandSurface.RustYellow), -10.8f, -7.2f, 7.4f, 9.2f, 37.8f, 38.2f);
                Box("Sign_Stripe", S(WastelandSurface.Hazard), -10.8f, -7.2f, 6.8f, 7.4f, 37.8f, 38.2f, false);
                Light("Canopy_Light", new Vector3(-17f, 4.6f, 44f), new Color(1f, 0.85f, 0.6f), 1.8f, 12f);
                Rubble("Gas_Rubble", -26f, 49.5f, 41, 4, 1.4f);
                Cyl("Gas_Barrel1", S(WastelandSurface.RustGreen), -44f, 30f, 0.9f, 0f, 1.2f);
                Cyl("Gas_Barrel2", S(WastelandSurface.RustGreen), -45.2f, 31f, 0.9f, 0f, 1.2f);
            }

            private void ReactorRuin()
            {
                G("Reactor");
                Cyl("Dome_Base", S(WastelandSurface.ConcreteDark), 45.8f, 46f, 7.6f, 0f, 5.4f);
                Cyl("Dome_Cap", S(WastelandSurface.Concrete), 45.8f, 46f, 6.2f, 5.4f, 6.4f);
                Cyl("Dome_Glow", S(WastelandSurface.Glow), 45.8f, 46f, 5.2f, 6.4f, 6.7f, false);
                Cyl("Chimney", S(WastelandSurface.Concrete), 46f, 36f, 3.4f, 0f, 24f);
                Cyl("Chimney_Band1", S(WastelandSurface.Hazard), 46f, 36f, 3.5f, 20f, 21.5f, false);
                Cyl("Chimney_Band2", S(WastelandSurface.Hazard), 46f, 36f, 3.5f, 15f, 16.5f, false);
                Light("Reactor_DomeGlow", new Vector3(45.8f, 7.5f, 46f), GreenGlow, 3f, 16f);
                Piece("Reactor_Pipe1", S(WastelandSurface.RustGrey), new Vector3(41.5f, 4f, 40f), new Vector3(0.9f, 8f, 0.9f), new Vector3(90f, 20f, 0f), true, true);
                Piece("Reactor_Slab1", S(WastelandSurface.Concrete), new Vector3(42f, 2.2f, 49f), new Vector3(5f, 0.5f, 4f), new Vector3(0f, 15f, 38f));
                Piece("Reactor_Slab2", S(WastelandSurface.ConcreteDark), new Vector3(48.5f, 2f, 40f), new Vector3(0.6f, 4f, 5f), new Vector3(8f, 0f, -12f));
                Box("Reactor_Wall", S(WastelandSurface.Concrete), 28f, 31.5f, 0f, 6.5f, 52.2f, 52.8f);
                Box("Reactor_Wall2", S(WastelandSurface.ConcreteDark), 38.5f, 41.2f, 0f, 5f, 51.4f, 52f);
                Rubble("Reactor_Rubble", 41f, 33f, 51, 4, 1.3f);
                Cyl("Reactor_Barrel1", S(WastelandSurface.Hazard), 43.2f, 44f, 0.9f, 0f, 1.2f);
                Cyl("Reactor_Barrel2", S(WastelandSurface.Hazard), 44.4f, 43.1f, 0.9f, 0f, 1.2f);
            }

            #endregion

            #region Pools, debris, skyline

            private void Pools()
            {
                G("Pools");
                AddPool("Pool_Wreck", -14f, -26f, 9f);
                AddPool("Pool_Tower", 0f, 0f, 8.5f, false);
                AddPool("Pool_Block", 17f, 22f, 10f);
                AddPool("Pool_West", -16f, 14f, 7f);
                AddPool("Pool_Bunker", 40f, -45f, 7f);
                AddPool("Pool_East", 44f, 22f, 6f);
                AddPool("Pool_Site", 12f, 46f, 5f);
                foreach (var p in new[] { new Vector2(-9.2f, -23f), new Vector2(-8.9f, -24.5f), new Vector2(-9.8f, -22.2f), new Vector2(-20.5f, 14f), new Vector2(-20.1f, 15.4f), new Vector2(21.8f, 25f), new Vector2(22.9f, 24f) })
                    Cyl("PoolBarrel_" + p.x + "_" + p.y, S(p.x < 0f ? WastelandSurface.Hazard : WastelandSurface.RustGreen), p.x, p.y, 0.9f, 0f, 1.2f);
            }

            private void AddPool(string n, float x, float z, float diameter, bool light = true)
            {
                Disc(n, S(WastelandSurface.Glow), x, z, diameter, 0.045f);
                Disc(n + "_Rim", S(WastelandSurface.SandDark), x, z, diameter + 1.8f, 0.016f);
                if (light)
                    Light(n + "_Light", new Vector3(x, 1.3f, z), GreenGlow, 2f, 11f);
            }

            private void Debris()
            {
                G("Debris");
                Rubble("Rubble_S1", -10f, -41f, 61, 5, 1.8f);
                Rubble("Rubble_S2", 9f, -39f, 62, 5, 1.8f);
                Rubble("Rubble_M1", 14f, 5f, 63, 4, 1.5f);
                Rubble("Rubble_M2", -24f, 4f, 64, 4, 1.5f);
                Rubble("Rubble_N1", -14f, 46f, 65, 4, 1.5f);
                Rubble("Rubble_N2", 20f, 44f, 66, 4, 1.5f);
                Rubble("Rubble_M3", 6f, 47f, 67, 3, 1.2f);
                Rubble("Rubble_E1", 14f, -30f, 68, 4, 1.5f);
                Piece("Fallen_Pole", S(WastelandSurface.RustGrey), new Vector3(8f, 0.35f, -27f), new Vector3(0.45f, 9f, 0.45f), new Vector3(90f, 40f, 0f), false, true);
                Piece("Fallen_Pole2", S(WastelandSurface.RustGrey), new Vector3(-8f, 0.35f, 28f), new Vector3(0.45f, 8f, 0.45f), new Vector3(90f, -25f, 0f), false, true);
            }

            private void Skyline()
            {
                G("Skyline");
                for (int i = 0; i < 46; i++)
                {
                    float t = i / 46f * 4f;
                    int side = Mathf.FloorToInt(t);
                    float u = t - side;
                    float along = Mathf.Lerp(-150f, 150f, u);
                    float off = 78f + Rand(i * 5) * 55f;
                    float x, z;
                    switch (side)
                    {
                        case 0: x = -off - 8f; z = along; break;
                        case 1: x = off + 8f; z = along; break;
                        case 2: x = along; z = -off - 24f; break;
                        default: x = along; z = off + 24f; break;
                    }

                    float w = 9f + Rand(i * 5 + 1) * 12f;
                    float d = 9f + Rand(i * 5 + 2) * 12f;
                    float h = 22f + Rand(i * 5 + 3) * 60f;
                    float lean = (Rand(i * 5 + 4) - 0.5f) * 14f;
                    Piece("Ruin_" + i, S(WastelandSurface.Skyline), new Vector3(x, h * 0.5f, z), new Vector3(w, h, d),
                        new Vector3(0f, Rand(i) * 40f, lean), false).Flat = true;
                }

                Cyl("Far_Tower1", S(WastelandSurface.Skyline), -118f, 130f, 30f, 0f, 62f, false).Flat = true;
                Cyl("Far_Tower2", S(WastelandSurface.Skyline), 108f, -138f, 26f, 0f, 55f, false).Flat = true;
                Cyl("Far_Stack1", S(WastelandSurface.Skyline), 122f, 96f, 7f, 0f, 90f, false).Flat = true;
                Cyl("Far_Stack2", S(WastelandSurface.Skyline), -126f, -92f, 6f, 0f, 78f, false).Flat = true;
            }

            #endregion

            #region Bomb sites, markers, spawns

            private void BombSites()
            {
                G("BombSites");
                AddBombSite('A', new Vector3(-ClusterX, 0f, ClusterZ), false);
                AddBombSite('B', new Vector3(ClusterX, 0f, ClusterZ), true);
            }

            private void Markers()
            {
                G("Markers");
                GroundLetter('A', -SitePlantX + 4.5f, SitePlantZ);
                GroundLetter('B', SitePlantX - 4.5f, SitePlantZ);
                PlantRing("A", -SitePlantX, SitePlantZ);
                PlantRing("B", SitePlantX, SitePlantZ);
                Disc("PlantSpot_A", S(WastelandSurface.PaintPlant), -SitePlantX, SitePlantZ, 1.6f, 0.03f);
                Disc("PlantSpot_B", S(WastelandSurface.PaintPlant), SitePlantX, SitePlantZ, 1.6f, 0.03f);
                float[] marks = { -20f, -10f, 0f, 10f, 20f };
                YardMarkings(true, -48f, 48f, -56f, -60f, marks);
                YardMarkings(false, -48f, 48f, 56f, 60f, marks);
            }

            private static readonly float[] SpawnXs = { -20f, -15f, -10f, -5f, 0f, 5f, 10f, 15f, 20f };

            private void Spawns()
            {
                SpawnRows(SpawnXs, -60f, 60f, 4, 0f);
            }

            #endregion

            #region Waypoints, areas, zones, routes

            private void Waypoints()
            {
                foreach (float sign in new[] { 1f, -1f })
                {
                    string h = sign > 0f ? "S" : "N";
                    Wp("Yard_" + h + "_W", "Yard", -34f, 0.05f, -58f * sign);
                    Wp("Yard_" + h + "_M", "Yard", 0f, 0.05f, -62f * sign);
                    Wp("Yard_" + h + "_E", "Yard", 34f, 0.05f, -58f * sign);
                }

                Wp("Gate_S_W", "Gate", -34f, 0.05f, -50f);
                Wp("Gate_S_M", "Gate", 0f, 0.05f, -50f);
                Wp("Gate_S_E", "Gate", 34f, 0.05f, -50f);
                Wp("Gate_N_M", "Gate", 0f, 0.05f, 50f);

                Wp("HW_W1", "Highway", -42f, 0.05f, -41f);
                Wp("HW_Foot", "Highway", -41f, 0.05f, -29f);
                Wp("HW_RampMid", "Highway", -42f, 2.05f, -19f);
                Wp("HW_Deck", "Highway", -42f, 4.05f, -4f);
                Wp("HW_DeckN", "Highway", -42f, 4.05f, 6f);
                Wp("HW_RampN", "Highway", -42f, 2.05f, 15f);
                Wp("HW_N", "Highway", -36f, 0.05f, 25f);
                Wp("HW_N2", "Highway", -29f, 0.05f, 26f);
                Wp("HW_S1", "Highway", -30f, 0.05f, -41f);
                Wp("HW_E1", "Highway", -24.5f, 0.05f, -30f);
                Wp("HW_E2", "Highway", -25f, 0.05f, -10f);
                Wp("HW_E3", "Highway", -31f, 0.05f, 14f);

                Wp("Mid_S1", "Tower", 0f, 0.05f, -38f);
                Wp("Tower_S", "Tower", 0f, 0.05f, -17f);
                Wp("Tower_Sin", "Tower", 0f, 0.05f, -9f);
                Wp("Tower_W", "Tower", -7f, 0.05f, 0f);
                Wp("Tower_E", "Tower", 7f, 0.05f, 0f);
                Wp("Tower_Nin", "Tower", 0f, 0.05f, 9f);
                Wp("Tower_N", "Tower", 0f, 0.05f, 17f);

                Wp("Hub_S", "Block", 0f, 0.05f, 22f);
                Wp("Hub_DoorS", "Block", -4f, 0.05f, 26f);
                Wp("Hub_Front", "Block", -4f, 0.05f, 29f);
                Wp("Hub_In", "Block", 0f, 0.05f, 35f);
                Wp("Hub_DoorN", "Block", 0f, 0.05f, 39.6f);
                Wp("Hub_Out", "Block", 0f, 0.05f, 44f);
                Wp("Hub_Foot", "Block", 19f, 0.05f, 36f);
                Wp("Hub_RampMid", "Block", 13.5f, 2.2f, 36f);
                Wp("Hub_Roof", "Block", 5f, 4.05f, 37f);

                Wp("BL_S1", "Bunkers", 30f, 0.05f, -43f);
                Wp("B1_Approach", "Bunkers", 27f, 0.05f, -34f);
                Wp("B1_DoorS", "Bunkers", 27f, 0.05f, -31.6f);
                Wp("B1_West", "Bunkers", 25.5f, 0.05f, -28f);
                Wp("B1_Back", "Bunkers", 26f, 0.05f, -24.6f);
                Wp("B1_East", "Bunkers", 31.5f, 0.05f, -24.8f);
                Wp("B1_DoorN", "Bunkers", 31f, 0.05f, -22.4f);
                Wp("BL_Mid", "Bunkers", 31f, 0.05f, -15f);
                Wp("BL_Mid2", "Bunkers", 24f, 0.05f, -4f);
                Wp("B2_Approach", "Bunkers", 24.5f, 0.05f, 8f);
                Wp("B2_DoorW", "Bunkers", 28.4f, 0.05f, 8f);
                Wp("B2_In", "Bunkers", 32f, 0.05f, 8f);
                Wp("B2_DoorN", "Bunkers", 33f, 0.05f, 13.6f);
                Wp("B2_Out", "Bunkers", 33f, 0.05f, 19f);
                Wp("BL_N", "Bunkers", 33f, 0.05f, 25f);

                foreach (float xs in new[] { -1f, 1f })
                {
                    string s = xs < 0f ? "A" : "B";
                    string area = "Site" + s;
                    Wp("Site" + s + "_Gate", area, 34f * xs, 0.05f, 50f);
                    Wp("Site" + s + "_Plant", area, SitePlantX * xs, 0.05f, SitePlantZ);
                    Wp("Site" + s + "_Crates", area, 33f * xs, 0.05f, 29f);
                    Wp("Site" + s + "_Back", area, 27f * xs, 0.05f, 45f);
                    Wp("Site" + s + "_Side", area, 25f * xs, 0.05f, 32f);
                }

                Wp("SiteA_Canopy", "SiteA", -17f, 0.05f, 41.5f);
                Wp("SiteB_Reactor", "SiteB", 40f, 0.05f, 46f);
            }

            private void Areas()
            {
                AddArea("SiteA", "Site", -40f, -24f, 0f, 3f, 29f, 43f);
                AddArea("SiteB", "Site", 24f, 40f, 0f, 3f, 29f, 43f);
                AddArea("Highway", "Lane", -50f, -22f, 0f, 5f, -52f, 28f);
                AddArea("CoolingTower", "Lane", -14f, 14f, 0f, 16f, -20f, 20f);
                AddArea("BunkerLine", "Lane", 18f, 50f, 0f, 5f, -44f, 26f);
                AddArea("RuinedBlock", "Building", -10f, 10f, 0f, 8f, 25f, 41f);
                AddArea("AttackYard", "Yard", -50f, 50f, 0f, 3f, -70f, -54f);
                AddArea("DefendYard", "Yard", -50f, 50f, 0f, 3f, 54f, 70f);
            }

            private void Zones()
            {
                Data.Zones.Add(MapZone.Plant("A", new Vector3(-SitePlantX, 0f, SitePlantZ), SiteZoneWidth, SiteZoneDepth));
                Data.Zones.Add(MapZone.Plant("B", new Vector3(SitePlantX, 0f, SitePlantZ), SiteZoneWidth, SiteZoneDepth));
                Data.Zones.Add(MapZone.Yard("Attack", -48f, 48f, -70f, -55f));
                Data.Zones.Add(MapZone.Yard("Defend", -48f, 48f, 55f, 70f));
            }

            private void Routes()
            {
                Vector3 P(string n) => WaypointPosition(n);

                AddRoute("Highway", P("Yard_S_W"), P("Gate_S_W"), P("HW_W1"), P("HW_Foot"), P("HW_RampMid"), P("HW_Deck"), P("HW_DeckN"),
                    P("HW_RampN"), P("HW_N"), P("HW_N2"), P("SiteA_Crates"), P("SiteA_Plant"));
                AddRoute("HighwayLow", P("Yard_S_W"), P("Gate_S_W"), P("HW_S1"), P("HW_E1"), P("HW_E2"), P("HW_E3"), P("HW_N2"));
                AddRoute("Tower", P("Yard_S_M"), P("Gate_S_M"), P("Mid_S1"), P("Tower_S"), P("Tower_Sin"), P("Tower_W"), P("Tower_Nin"), P("Tower_N"),
                    P("Hub_S"), P("Hub_DoorS"), P("Hub_Front"), P("Hub_In"), P("Hub_DoorN"), P("Hub_Out"), P("Gate_N_M"));
                AddRoute("Overlook", P("Hub_Foot"), P("Hub_RampMid"), P("Hub_Roof"), P("Hub_RampMid"), P("Hub_Foot"));
                AddRoute("Bunkers", P("Yard_S_E"), P("Gate_S_E"), P("BL_S1"), P("B1_Approach"), P("B1_DoorS"), P("B1_West"), P("B1_Back"), P("B1_East"),
                    P("B1_DoorN"), P("BL_Mid"), P("BL_Mid2"), P("B2_Approach"), P("B2_DoorW"), P("B2_In"), P("B2_DoorN"), P("B2_Out"), P("BL_N"),
                    P("SiteB_Crates"), P("SiteB_Plant"));
                AddRoute("SiteA", P("SiteA_Gate"), P("SiteA_Back"), P("SiteA_Canopy"), P("SiteA_Side"), P("SiteA_Plant"), P("SiteA_Crates"));
                AddRoute("SiteB", P("SiteB_Gate"), P("SiteB_Reactor"), P("SiteB_Back"), P("SiteB_Side"), P("SiteB_Plant"), P("SiteB_Crates"));
                AddRoute("Rotate", P("SiteA_Gate"), P("Yard_N_W"), P("Yard_N_M"), P("Yard_N_E"), P("SiteB_Gate"));
                AddRoute("Muster", P("Yard_S_W"), P("Yard_S_M"), P("Yard_S_E"));
            }

            #endregion
        }
    }
}
