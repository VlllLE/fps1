using UnityEngine;

namespace FpsMaps.Moon
{
    public enum MoonSurface
    {
        Regolith,
        RegolithDark,
        RegolithLight,
        Rock,
        Mountain,
        Panel,
        PanelDark,
        Hull,
        HullBurnt,
        HullStripe,
        Grating,
        Solar,
        Crate,
        Hazard,
        Cyan,
        Lamp,
        Red,
        Explosive,
        Beacon,
        PaintWhite,
        PaintAttack,
        PaintDefend,
        PaintPlant
    }

    /// <summary>
    /// Pure-data layout of Moon, the tactical map on a moon of an imaginary gas giant (metres, origin at the map centre,
    /// ground at y = 0, +Z = north). Attackers start in the south yard and defenders in the north yard; three routes cross the
    /// 100 x 108 m playfield, each with its own landmark:
    ///   West "Moonbase": a habitat with three doors and an interior hall, a solar farm and a radar gantry whose deck overlooks site A.
    ///   Middle "Comms Crater": a walled comms-array compound in a crater strewn with boulders and cargo containers, then a mining rig.
    ///   East "Crash Site": an enterable crashed spaceship (tail breach, engine room, cargo bay, crew corridor with cabins and a
    ///     bridge whose broken viewport overlooks site B).
    /// Site A is a lander pad with a cargo canopy, site B lies beside the ship's bridge and bow wreckage.
    /// </summary>
    public static class MoonLayout
    {
        public const string SceneName = "Moon";
        public const string ScenePath = "Assets/Scenes/Moon.unity";
        public const string RootFolder = "Assets/Maps/Moon";

        public const float HalfWidth = 50f;
        public const float GateZ = 54f;
        public const float YardOuterZ = 70f;

        public const float SitePlantX = 32f;
        public const float SitePlantZ = 36f;
        public const float ClusterX = 37.6f;
        public const float ClusterZ = 32.4f;

        public const float ShipX0 = 29f;
        public const float ShipX1 = 43f;
        public const float ShipZ0 = -26f;
        public const float ShipZ1 = 26f;
        public const float ShipHeight = 5.5f;
        public const float GantryDeckY = 3.4f;

        public static readonly float[] GateCenters = { -34f, 0f, 34f };

        /// <summary>Where the gas giant hangs in the sky (unit vector from the map centre).</summary>
        public static readonly Vector3 PlanetDirection = new Vector3(0.36f, 0.5f, 0.78f).normalized;

        /// <summary>Direction towards the sun; the sky shader and the directional light share it so the giant's phase matches the shadows.</summary>
        public static readonly Vector3 SunDirection = new Vector3(-0.75f, 0.39f, -0.54f).normalized;

        public static readonly Color CyanGlow = new Color(0.35f, 0.9f, 1f);
        public static readonly Color Emergency = new Color(1f, 0.22f, 0.15f);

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
                Hazard = (int)MoonSurface.Hazard,
                Explosive = (int)MoonSurface.Explosive,
                Beacon = (int)MoonSurface.Beacon,
                Metal = (int)MoonSurface.PanelDark,
                PaintWhite = (int)MoonSurface.PaintWhite,
                PaintAttack = (int)MoonSurface.PaintAttack,
                PaintDefend = (int)MoonSurface.PaintDefend,
                PaintPlant = (int)MoonSurface.PaintPlant
            };

            protected override TacticalSurfaceSet Surfaces => Set;

            private static int S(MoonSurface s) => (int)s;

            public void Build()
            {
                Ground();
                Perimeter();
                Gates();
                Moonbase();
                Gantry();
                Comms();
                MiningRig();
                Ship();
                Debris();
                Mountains();
                SiteDecor();
                BombSites();
                Markers();
                Spawns();
                Waypoints();
                Areas();
                Zones();
                Routes();
            }

            #region Props

            private void Rocks(string n, float cx, float cz, int seed, int count = 5, float spread = 1.8f)
            {
                for (int i = 0; i < count; i++)
                {
                    int k = seed * 31 + i * 7;
                    float w = 0.9f + Rand(k) * 1.5f;
                    float h = 0.6f + Rand(k + 1) * 1.1f;
                    float d = 0.9f + Rand(k + 2) * 1.4f;
                    float ang = Rand(k + 3) * Mathf.PI * 2f;
                    float rad = Rand(k + 4) * spread;
                    Piece(n + "_" + i, S(i % 3 == 0 ? MoonSurface.RegolithDark : MoonSurface.Rock),
                        new Vector3(cx + Mathf.Cos(ang) * rad, h * 0.5f - 0.1f, cz + Mathf.Sin(ang) * rad), new Vector3(w, h, d),
                        new Vector3((Rand(k + 5) - 0.5f) * 40f, Rand(k + 6) * 180f, (Rand(k + 7) - 0.5f) * 40f));
                }
            }

            private void Crater(string n, float cx, float cz, float diameter)
            {
                Disc(n + "_Rim", S(MoonSurface.RegolithLight), cx, cz, diameter * 1.2f, 0.009f);
                Disc(n + "_Floor", S(MoonSurface.RegolithDark), cx, cz, diameter * 0.86f, 0.011f);
            }

            private void Container(string n, float x, float z, float yaw, MoonSurface paint)
            {
                Piece(n, S(paint), new Vector3(x, 1.25f, z), new Vector3(2.6f, 2.5f, 6f), new Vector3(0f, yaw, 0f));
                Piece(n + "_Stripe", S(MoonSurface.HullStripe), Local(new Vector3(x, 1.25f, z), yaw, 0f, 0.6f, 0f), new Vector3(2.64f, 0.35f, 6.04f), new Vector3(0f, yaw, 0f), false);
            }

            private void Rover(string n, float x, float z, float yaw)
            {
                var o = new Vector3(x, 0f, z);
                var rot = new Vector3(0f, yaw, 0f);
                Piece(n + "_Body", S(MoonSurface.Panel), Local(o, yaw, 0f, 1.0f, 0f), new Vector3(2.4f, 0.9f, 3.8f), rot);
                Piece(n + "_Cab", S(MoonSurface.PanelDark), Local(o, yaw, 0f, 1.75f, 0.6f), new Vector3(1.6f, 0.7f, 1.4f), rot);
                Piece(n + "_Panel", S(MoonSurface.Solar), Local(o, yaw, 0f, 1.7f, -1.1f), new Vector3(2.0f, 0.08f, 1.5f), new Vector3(0f, yaw, 0f), false);
                foreach (float sx in new[] { -1.35f, 1.35f })
                {
                    foreach (float sz in new[] { -1.4f, 0f, 1.4f })
                        Piece(n + "_Wheel", S(MoonSurface.PanelDark), Local(o, yaw, sx, 0.5f, sz), new Vector3(1f, 0.5f, 1f), new Vector3(0f, yaw, 90f), false, true);
                }
            }

            private void Tank(string n, float x, float z, float yaw, float length, float diameter = 3f)
            {
                Piece(n, S(MoonSurface.Panel), new Vector3(x, diameter * 0.5f + 0.3f, z), new Vector3(diameter, length, diameter), new Vector3(90f, yaw, 0f), true, true);
                Piece(n + "_Band", S(MoonSurface.HullStripe), new Vector3(x, diameter * 0.5f + 0.3f, z), new Vector3(diameter + 0.06f, 0.5f, diameter + 0.06f), new Vector3(90f, yaw, 0f), false, true);
            }

            private void LampPost(string n, float x, float z, float height = 6f)
            {
                Cyl(n + "_Post", S(MoonSurface.PanelDark), x, z, 0.3f, 0f, height, false);
                Box(n + "_Head", S(MoonSurface.Lamp), x - 0.5f, x + 0.5f, height, height + 0.25f, z - 0.5f, z + 0.5f, false);
                Light(n + "_Light", new Vector3(x, height - 0.4f, z), new Color(0.85f, 0.95f, 1f), 2.4f, 18f);
            }

            #endregion

            #region Ground, rim, gates

            private void Ground()
            {
                G("Ground");
                Box("Ground", S(MoonSurface.Regolith), -58f, 58f, -1.5f, 0f, -80f, 80f);
                Paint("Yard_Slab_S", S(MoonSurface.PanelDark), -48f, 48f, -70f, -55.2f, 0.01f);
                Paint("Yard_Slab_N", S(MoonSurface.PanelDark), -48f, 48f, 55.2f, 70f, 0.01f);
                Paint("Base_Pad", S(MoonSurface.Panel), -50f, -26f, -20f, 18f, 0.008f);
                Paint("Comms_Pad", S(MoonSurface.Panel), -9f, 9f, -8f, 8f, 0.008f);
                Crater("Crater_Mid", 0f, -28f, 24f);
                Crater("Crater_A", -20f, 8f, 10f);
                Crater("Crater_B", 14f, 38f, 12f);
                Crater("Crater_C", -12f, -46f, 9f);
                Crater("Crater_D", 44f, -46f, 8f);
                Crater("Crater_E", 20f, 14f, 7f);
                Crater("Crater_F", -4f, 44f, 8f);
                Crater("Crater_G", -42f, 52f, 9f);
                Crater("Crater_H", 47f, 8f, 7f);
                Paint("Furrow", S(MoonSurface.RegolithDark), 33f, 39f, -53f, -26.2f, 0.013f);
                Paint("Furrow_Wide", S(MoonSurface.RegolithLight), 31.5f, 40.5f, -48f, -26.2f, 0.007f);
                Disc("Scorch_Tail", S(MoonSurface.HullBurnt), 36f, -34f, 15f, 0.015f);
                Disc("Scorch_Bow", S(MoonSurface.HullBurnt), 36f, 29.5f, 8f, 0.015f);
            }

            private static float WallHeight(int i)
            {
                return 7f + 8f * Rand(i * 3 + 1);
            }

            private void Perimeter()
            {
                G("Perimeter");
                int i = 0;
                for (float z = -74f; z < 74f; z += 8f, i++)
                {
                    float z1 = Mathf.Min(z + 8f, 74f);
                    Box("Rim_W" + i, S(i % 3 == 0 ? MoonSurface.Rock : MoonSurface.RegolithDark), -54f, -50f, 0f, WallHeight(i), z, z1);
                    Box("Rim_E" + i, S(i % 3 == 1 ? MoonSurface.Rock : MoonSurface.RegolithDark), 50f, 54f, 0f, WallHeight(i + 40), z, z1);
                }

                for (float x = -54f; x < 54f; x += 8f, i++)
                {
                    float x1 = Mathf.Min(x + 8f, 54f);
                    Box("Rim_S" + i, S(i % 2 == 0 ? MoonSurface.Rock : MoonSurface.RegolithDark), x, x1, 0f, WallHeight(i + 80), -74f, -70f);
                    Box("Rim_N" + i, S(i % 2 == 1 ? MoonSurface.Rock : MoonSurface.RegolithDark), x, x1, 0f, WallHeight(i + 120), 70f, 74f);
                }
            }

            private void Gates()
            {
                G("Gates");
                foreach (float sign in new[] { -1f, 1f })
                {
                    string h = sign < 0f ? "S" : "N";
                    float zc = GateZ * sign;
                    WallX("GateWall_" + h, S(MoonSurface.Panel), -50f, 50f, zc, 2f, 5f, 0f, -38f, -30f, -4f, 4f, 30f, 38f);
                    foreach (float gx in GateCenters)
                    {
                        string t = gx < -1f ? "W" : gx > 1f ? "E" : "M";
                        Box("GatePost_" + h + t + "L", S(MoonSurface.PanelDark), gx - 4.8f, gx - 4f, 0f, 7f, zc - 0.6f, zc + 0.6f);
                        Box("GatePost_" + h + t + "R", S(MoonSurface.PanelDark), gx + 4f, gx + 4.8f, 0f, 7f, zc - 0.6f, zc + 0.6f);
                        Box("GateBar_" + h + t, S(MoonSurface.Cyan), gx - 4f, gx + 4f, 6.6f, 6.9f, zc - 0.25f, zc + 0.25f, false);
                        Light("GateLight_" + h + t, new Vector3(gx, 5.5f, zc - 2f * sign), CyanGlow, 1.8f, 14f);
                    }

                    Box("CoverL_" + h, S(MoonSurface.Panel), -41f, -38.5f, 0f, 1.1f, (GateZ - 5f) * sign - 0.4f, (GateZ - 5f) * sign + 0.4f);
                    Box("CoverR_" + h, S(MoonSurface.Panel), 38.5f, 41f, 0f, 1.1f, (GateZ - 5f) * sign - 0.4f, (GateZ - 5f) * sign + 0.4f);
                    Box("CoverM_" + h, S(MoonSurface.Panel), 4.5f, 8f, 0f, 1.1f, (GateZ + 4f) * sign - 0.4f, (GateZ + 4f) * sign + 0.4f);
                    Box("CratesW_" + h, S(MoonSurface.Crate), -37f, -31f, 0f, 1.1f, (GateZ + 9f) * sign - 0.5f, (GateZ + 9f) * sign + 0.5f);
                    Box("CratesE_" + h, S(MoonSurface.Crate), 31f, 37f, 0f, 1.1f, (GateZ + 9f) * sign - 0.5f, (GateZ + 9f) * sign + 0.5f);
                    LampPost("YardLamp_W_" + h, -24f, 66f * sign);
                    LampPost("YardLamp_E_" + h, 24f, 66f * sign);
                }

                Rover("YardRover_S", -43f, -64f, 40f);
                Rover("YardRover_N", 43f, 64f, -35f);
                Container("YardContainer_N", -44f, 62f, 70f, MoonSurface.Hull);
                Container("YardContainer_S", 44f, -62f, -110f, MoonSurface.PanelDark);
            }

            #endregion

            #region Moonbase (west route)

            private void Moonbase()
            {
                G("Moonbase");
                const float h = 4.5f;
                WallX("Base_S", S(MoonSurface.Panel), -46f, -30f, -16f, 0.6f, h, 3.4f, -40f, -36f);
                WallX("Base_N", S(MoonSurface.Panel), -46f, -30f, 14f, 0.6f, h, 3.4f, -40f, -36f);
                WallZ("Base_W", S(MoonSurface.PanelDark), -16f, 14f, -46f, 0.6f, h, 0f);
                WallZ("Base_E", S(MoonSurface.Panel), -16f, 14f, -30f, 0.6f, h, 3.4f, -9f, -4f, 4f, 9f);
                WallX("Base_Mid", S(MoonSurface.PanelDark), -45.7f, -30.3f, 0f, 0.6f, h, 3.4f, -39f, -35f);
                Box("Base_Roof", S(MoonSurface.PanelDark), -46.4f, -29.6f, h, h + 0.5f, -16.4f, 14.4f);
                Box("Base_TrimS", S(MoonSurface.HullStripe), -46.34f, -29.66f, h - 0.7f, h - 0.2f, -16.34f, -16.3f, false);
                Box("Base_TrimN", S(MoonSurface.HullStripe), -46.34f, -29.66f, h - 0.7f, h - 0.2f, 14.3f, 14.34f, false);
                Box("Base_TrimW", S(MoonSurface.HullStripe), -46.34f, -46.3f, h - 0.7f, h - 0.2f, -16.34f, 14.34f, false);
                Box("Base_TrimE", S(MoonSurface.HullStripe), -29.7f, -29.66f, h - 0.7f, h - 0.2f, -16.34f, 14.34f, false);

                Cyl("Base_Dome", S(MoonSurface.Panel), -40f, -8f, 5f, h + 0.5f, h + 1.4f, false);
                Cyl("Base_Vent1", S(MoonSurface.PanelDark), -34f, 6f, 1.6f, h + 0.5f, h + 2.2f, false);
                Cyl("Base_Vent2", S(MoonSurface.PanelDark), -43f, 8f, 1.2f, h + 0.5f, h + 1.8f, false);
                Cyl("Base_Mast", S(MoonSurface.PanelDark), -32f, -12f, 0.4f, h + 0.5f, h + 9f, false);
                Light("Base_MastBeacon", new Vector3(-32f, h + 9.2f, -12f), Emergency, 1.4f, 12f);

                Box("BaseCrates_A", S(MoonSurface.Crate), -45.2f, -43.2f, 0f, 1.2f, -14.8f, -12.6f);
                Box("BaseCrates_B", S(MoonSurface.Crate), -45f, -43.6f, 1.2f, 2.3f, -14.6f, -13.2f);
                Box("BaseConsole_S", S(MoonSurface.PanelDark), -45.4f, -42f, 0f, 1.1f, -7f, -5.4f);
                Box("BaseCrates_C", S(MoonSurface.Crate), -33.8f, -31.4f, 0f, 1.2f, -14.8f, -12.6f);
                Box("BaseConsole_N1", S(MoonSurface.PanelDark), -45.4f, -42f, 0f, 1.1f, 3.6f, 5f);
                Box("BaseConsole_N2", S(MoonSurface.PanelDark), -33.4f, -31.4f, 0f, 1.1f, 9.4f, 12.4f);
                Box("BaseCrates_D", S(MoonSurface.Crate), -45.2f, -43.4f, 0f, 1.2f, 10.5f, 12.6f);
                Paint("Base_Floor_S", S(MoonSurface.Grating), -45.7f, -30.3f, -15.7f, -0.3f, 0.018f);
                Paint("Base_Floor_N", S(MoonSurface.Grating), -45.7f, -30.3f, 0.3f, 13.7f, 0.018f);
                Light("Base_LightS", new Vector3(-38f, 3.6f, -8f), CyanGlow, 2.2f, 12f);
                Light("Base_LightN", new Vector3(-38f, 3.6f, 7f), CyanGlow, 2.2f, 12f);

                for (int row = 0; row < 3; row++)
                {
                    float z = -46f + row * 8f;
                    for (int k = 0; k < 2; k++)
                    {
                        float x = -48f + k * 3.6f;
                        Piece("Solar_" + row + "_" + k, S(MoonSurface.Solar), new Vector3(x, 1.5f, z), new Vector3(3.2f, 0.12f, 6f), new Vector3(30f, 0f, 0f));
                        Cyl("Solar_Leg_" + row + "_" + k, S(MoonSurface.PanelDark), x, z - 2f, 0.3f, 0f, 1f);
                    }
                }

                Tank("Fuel_W1", -48f, 22f, 0f, 6f, 2.6f);
                Tank("Fuel_W2", -48f, 28f, 0f, 6f, 2.6f);
                Tank("Fuel_W3", -44.8f, 25f, 0f, 6f, 2.6f);
                Rocks("BaseRocks_S", -26f, -50f, 3, 4, 1.4f);
                Rocks("BaseRocks_N", -48f, 8f, 4, 3, 1.2f);
                LampPost("BaseLamp_S", -33f, -20f);
                LampPost("BaseLamp_N", -33f, 18f);
            }

            private void Gantry()
            {
                G("Gantry");
                const float y = GantryDeckY;
                RampZ("Gantry_Ramp", S(MoonSurface.Panel), -26f, -18f, 4f, 0f, 18f, y, 0.7f);
                Box("Gantry_Deck", S(MoonSurface.Grating), -26f, -18f, y - 0.5f, y, 18f, 28f);
                foreach (float x in new[] { -24.5f, -19.5f })
                {
                    foreach (float z in new[] { 19f, 27f })
                        Cyl("Gantry_Pillar_" + x + "_" + z, S(MoonSurface.PanelDark), x, z, 1f, 0f, y - 0.5f);
                }

                Box("Gantry_RailE", S(MoonSurface.PanelDark), -18.3f, -18f, y, y + 1.1f, 18f, 28f);
                Box("Gantry_Cover1", S(MoonSurface.Crate), -25.8f, -24.4f, y, y + 1.1f, 19.2f, 20.8f);
                Box("Gantry_Cover2", S(MoonSurface.Crate), -19.8f, -18.4f, y, y + 1.1f, 20f, 21.6f);
                Cyl("Gantry_Mast", S(MoonSurface.PanelDark), -20f, 27f, 0.35f, y, y + 7f, false);
                Piece("Gantry_Dish", S(MoonSurface.Panel), new Vector3(-20f, y + 7.4f, 27f), new Vector3(3.6f, 0.3f, 3.6f), new Vector3(-55f, 20f, 0f), false, true);
                Light("Gantry_Light", new Vector3(-22f, y + 2.6f, 22f), CyanGlow, 1.8f, 12f);
            }

            #endregion

            #region Comms crater (middle route)

            private void Comms()
            {
                G("Comms");
                const float h = 1.3f;
                WallX("Comms_S", S(MoonSurface.Panel), -9f, 9f, -8f, 0.5f, h, 0f, -2.5f, 2.5f);
                WallX("Comms_N", S(MoonSurface.Panel), -9f, 9f, 8f, 0.5f, h, 0f, -2.5f, 2.5f);
                WallZ("Comms_W", S(MoonSurface.Panel), -8f, 8f, -9f, 0.5f, h, 0f, -2.5f, 2.5f);
                WallZ("Comms_E", S(MoonSurface.Panel), -8f, 8f, 9f, 0.5f, h, 0f, -2.5f, 2.5f);

                Cyl("Dish_Tower", S(MoonSurface.PanelDark), 0f, 0f, 2.2f, 0f, 6f);
                Cyl("Dish_Neck", S(MoonSurface.Panel), 0f, 0f, 0.9f, 6f, 8f, false);
                Piece("Dish_Bowl", S(MoonSurface.Panel), new Vector3(0f, 8.6f, 0f), new Vector3(8f, 0.4f, 8f), new Vector3(-48f, 30f, 0f), false, true);
                Cyl("Dish_Feed", S(MoonSurface.PanelDark), 0f, 0f, 0.25f, 8.4f, 11f, false);
                Light("Dish_Beacon", new Vector3(0f, 11.3f, 0f), Emergency, 1.6f, 14f);
                Light("Comms_Light", new Vector3(0f, 3f, -5f), CyanGlow, 1.6f, 12f);

                Box("Comms_CrateSW", S(MoonSurface.Crate), -7.5f, -5.5f, 0f, 1.2f, -6.8f, -5f);
                Box("Comms_CrateNE", S(MoonSurface.Crate), 5.5f, 7.5f, 0f, 1.2f, 5f, 6.8f);
                Box("Comms_ConsoleNW", S(MoonSurface.PanelDark), -7.8f, -5.6f, 0f, 1.1f, 5.4f, 6.6f);
                Box("Comms_ConsoleSE", S(MoonSurface.PanelDark), 5.6f, 7.8f, 0f, 1.1f, -6.6f, -5.4f);

                Container("Cont_S1", -9f, -30f, 20f, MoonSurface.Hull);
                Container("Cont_S2", -5.5f, -32f, 5f, MoonSurface.PanelDark);
                Container("Cont_S3", 10f, -26f, -15f, MoonSurface.Hull);
                Container("Cont_N1", 10f, 21f, 80f, MoonSurface.PanelDark);
                Container("Cont_N2", -11f, 17f, 100f, MoonSurface.Hull);
                Rover("Comms_Rover", 13f, -12f, 70f);
                Rocks("CommsRocks_A", -14f, -42f, 5, 5, 2f);
                Rocks("CommsRocks_B", 14f, -38f, 6, 4, 1.6f);
                Rocks("CommsRocks_C", 12f, 8f, 7, 4, 1.6f);
                Rocks("CommsRocks_D", -13f, 2f, 8, 3, 1.2f);
                Rocks("CommsRocks_E", 8f, 36f, 9, 4, 1.8f);
                Rocks("CommsRocks_F", -9f, 41f, 10, 3, 1.4f);
            }

            private void MiningRig()
            {
                G("MiningRig");
                foreach (float x in new[] { -11.5f, -4.5f })
                {
                    foreach (float z in new[] { 26.5f, 33.5f })
                        Cyl("Rig_Leg_" + x + "_" + z, S(MoonSurface.PanelDark), x, z, 0.8f, 0f, 9f);
                }

                Box("Rig_Platform", S(MoonSurface.Grating), -12.2f, -3.8f, 9f, 9.5f, 25.8f, 34.2f);
                Cyl("Rig_Drill", S(MoonSurface.HullStripe), -8f, 30f, 1.3f, 0.2f, 9f, false);
                Box("Rig_Cab", S(MoonSurface.Panel), -10f, -6f, 9.5f, 11.5f, 28f, 32f, false);
                Light("Rig_Light", new Vector3(-8f, 8.2f, 30f), new Color(1f, 0.82f, 0.4f), 2.2f, 14f);
                Box("Rig_Crates", S(MoonSurface.Crate), -9f, -7f, 0f, 1.2f, 22.4f, 24f);
            }

            #endregion

            #region Crashed spaceship (east route)

            private void Ship()
            {
                G("Ship");
                const float x0 = ShipX0, x1 = ShipX1, z0 = ShipZ0, z1 = ShipZ1;
                const float t = 0.6f;
                const float H = ShipHeight;

                WallZ("Hull_W", S(MoonSurface.Hull), z0, z1, x0 + t * 0.5f, t, H, 3.4f, -20f, -15f, -8f, -2f, 6f, 10f, 19f, 24f);
                WallZ("Hull_E", S(MoonSurface.HullBurnt), z0, z1, x1 - t * 0.5f, t, H, 3.4f, -6f, 0f, 18f, 23f);
                WallX("Hull_S", S(MoonSurface.Hull), x0, x1, z0 + t * 0.5f, t, H, 3.4f, 33f, 39f);

                Box("Bow_PillarW", S(MoonSurface.Hull), x0, 31f, 0f, H, z1 - t, z1);
                Box("Bow_PillarE", S(MoonSurface.HullBurnt), 41f, x1, 0f, H, z1 - t, z1);
                Box("Bow_Sill", S(MoonSurface.HullBurnt), 31f, 41f, 0f, 1f, z1 - t, z1);
                Box("Bow_Lintel", S(MoonSurface.Hull), 31f, 41f, 4.3f, H, z1 - t, z1);

                WallX("Bulk_Engine", S(MoonSurface.HullBurnt), x0 + t, x1 - t, -14f, 0.5f, H, 3.4f, 33f, 39f);
                WallX("Bulk_Crew", S(MoonSurface.Panel), x0 + t, x1 - t, 2f, 0.5f, H, 3.4f, 34f, 38f);
                WallX("Bulk_Bridge", S(MoonSurface.Panel), x0 + t, x1 - t, 16f, 0.5f, H, 3.4f, 34f, 38f);
                WallZ("Cabin_W", S(MoonSurface.Panel), 2f, 16f, 33.5f, 0.4f, H, 3.4f, 5f, 8f, 11f, 14f);
                WallZ("Cabin_E", S(MoonSurface.Panel), 2f, 16f, 38.5f, 0.4f, H, 3.4f, 5f, 8f, 11f, 14f);

                Paint("Ship_Floor", S(MoonSurface.Grating), x0 + t, x1 - t, z0 + t, z1 - t, 0.018f);
                Paint("Ship_Floor_Stripe", S(MoonSurface.HullStripe), 35.8f, 36.2f, z0 + t, 2f, 0.03f);

                // roof panels, with rips that let the sun in
                Box("Roof_Eng_W", S(MoonSurface.Hull), x0, 33.5f, H, H + 0.5f, z0, -20f);
                Box("Roof_Eng_E", S(MoonSurface.HullBurnt), 38.5f, x1, H, H + 0.5f, z0, -20f);
                Box("Roof_Eng_Back", S(MoonSurface.Hull), x0, x1, H, H + 0.5f, -17f, -13.5f);
                Box("Roof_Cargo_A", S(MoonSurface.Hull), x0, x1, H, H + 0.5f, -13.5f, -8f);
                Box("Roof_Cargo_B", S(MoonSurface.HullBurnt), x0, 36f, H, H + 0.5f, -8f, -2f);
                Box("Roof_Crew", S(MoonSurface.Hull), x0, x1, H, H + 0.5f, 2f, 16f);
                Box("Roof_Bridge_W", S(MoonSurface.Hull), x0, 33f, H, H + 0.5f, 16f, z1);
                Box("Roof_Bridge_E", S(MoonSurface.HullBurnt), 39f, x1, H, H + 0.5f, 16f, z1);
                Box("Roof_Bridge_Beam", S(MoonSurface.HullBurnt), 33f, 39f, H, H + 0.6f, 20.5f, 21.5f);

                // engines, fin and antenna
                foreach (float ex in new[] { 31f, 41f })
                {
                    Piece("Engine_" + ex, S(MoonSurface.HullBurnt), new Vector3(ex, 2.4f, -28.6f), new Vector3(3f, 5.2f, 3f), new Vector3(90f, 0f, 0f), true, true);
                    Piece("EngineRing_" + ex, S(MoonSurface.PanelDark), new Vector3(ex, 2.4f, -31f), new Vector3(3.4f, 0.5f, 3.4f), new Vector3(90f, 0f, 0f), false, true);
                }

                Box("Tail_Fin", S(MoonSurface.Hull), 35.7f, 36.3f, H + 0.5f, 12f, -26f, -17f);
                Box("Tail_FinBroken", S(MoonSurface.HullBurnt), 35.7f, 36.3f, H + 0.5f, 9f, -17f, -14f);
                Cyl("Ship_Mast", S(MoonSurface.PanelDark), 36f, 8f, 0.4f, H + 0.5f, H + 8f, false);
                Piece("Ship_Dish", S(MoonSurface.Panel), new Vector3(36f, H + 8.4f, 8f), new Vector3(3f, 0.3f, 3f), new Vector3(-40f, 60f, 0f), false, true);
                Piece("Wing_E", S(MoonSurface.Hull), new Vector3(46.6f, 1.8f, -3f), new Vector3(7f, 0.5f, 7f), new Vector3(0f, 0f, 24f));
                Piece("Wing_E_Tip", S(MoonSurface.HullBurnt), new Vector3(48.4f, 4.6f, -11f), new Vector3(0.5f, 5f, 4.5f), new Vector3(14f, 0f, 22f));
                Cyl("Engine_Core_W", S(MoonSurface.HullBurnt), 31.5f, -23.5f, 2.2f, 0f, 3.5f);
                Cyl("Engine_Core_E", S(MoonSurface.HullBurnt), 40.5f, -23.5f, 2.2f, 0f, 3.5f);
                Cyl("Engine_Glow_W", S(MoonSurface.Cyan), 31.5f, -23.5f, 1.4f, 3.5f, 3.8f, false);
                Cyl("Engine_Glow_E", S(MoonSurface.Cyan), 40.5f, -23.5f, 1.4f, 3.5f, 3.8f, false);

                // exterior hull stripe on the wall segments between the breaches
                Box("Hull_StripeW1", S(MoonSurface.HullStripe), x0 - 0.04f, x0, 3.8f, 4.3f, z0, -20f, false);
                Box("Hull_StripeW2", S(MoonSurface.HullStripe), x0 - 0.04f, x0, 3.8f, 4.3f, -15f, -8f, false);
                Box("Hull_StripeW3", S(MoonSurface.HullStripe), x0 - 0.04f, x0, 3.8f, 4.3f, -2f, 6f, false);
                Box("Hull_StripeW4", S(MoonSurface.HullStripe), x0 - 0.04f, x0, 3.8f, 4.3f, 10f, 19f, false);

                // cargo bay, crew cabins, bridge
                Box("Cargo_CratesW1", S(MoonSurface.Crate), 30f, 32f, 0f, 1.2f, -13f, -11f);
                Box("Cargo_CratesW2", S(MoonSurface.Crate), 30.2f, 31.8f, 1.2f, 2.4f, -12.6f, -11.2f);
                Box("Cargo_CratesE1", S(MoonSurface.Crate), 40.4f, 42.2f, 0f, 1.2f, -13f, -11.2f);
                Box("Cargo_Hazard", S(MoonSurface.Hazard), 40.6f, 42f, 0f, 1.1f, -9f, -7.6f);
                Box("Cargo_CratesW3", S(MoonSurface.Crate), 30.2f, 32.2f, 0f, 1.3f, -5f, -3.6f);
                Box("Bunk_W1", S(MoonSurface.PanelDark), 29.8f, 31.8f, 0f, 1.1f, 2.6f, 4.4f);
                Box("Bunk_W2", S(MoonSurface.PanelDark), 29.8f, 31.8f, 0f, 1.1f, 14f, 15.8f);
                Box("Bunk_E1", S(MoonSurface.PanelDark), 40.6f, 42.2f, 0f, 1.1f, 2.6f, 5f);
                Box("Bunk_E2", S(MoonSurface.PanelDark), 40.6f, 42.2f, 0f, 1.1f, 11.6f, 14.8f);
                Box("Console_BridgeW", S(MoonSurface.PanelDark), 31.4f, 33.8f, 0f, 1.1f, 23.4f, 25f);
                Box("Console_BridgeE", S(MoonSurface.PanelDark), 38.2f, 40.6f, 0f, 1.1f, 23.4f, 25f);
                Box("Console_Helm", S(MoonSurface.PanelDark), 35.2f, 36.8f, 0f, 1f, 24f, 25.2f);
                Box("Console_Glow", S(MoonSurface.Cyan), 35.4f, 36.6f, 1f, 1.08f, 24.2f, 25f, false);
                Box("Bridge_Chair", S(MoonSurface.Panel), 37f, 38.2f, 0f, 0.7f, 21.6f, 22.8f);

                Light("Ship_Cyan1", new Vector3(36f, 3.8f, -20f), CyanGlow, 2.4f, 13f);
                Light("Ship_Cyan2", new Vector3(36f, 3.8f, -8f), CyanGlow, 2.4f, 13f);
                Light("Ship_Cyan3", new Vector3(36f, 3.8f, 9f), CyanGlow, 2.4f, 13f);
                Light("Ship_Red1", new Vector3(31f, 3.5f, 8f), Emergency, 2.0f, 8f);
                Light("Ship_Red2", new Vector3(41f, 3.5f, 8f), Emergency, 2.0f, 8f);
                Light("Ship_Bridge", new Vector3(36f, 3.6f, 21f), new Color(0.6f, 0.85f, 1f), 2.6f, 14f);

                // wreckage and crash furrow edges
                Piece("Plate_1", S(MoonSurface.Hull), new Vector3(28f, 1.8f, -35f), new Vector3(0.4f, 3.6f, 5f), new Vector3(8f, 25f, 18f));
                Piece("Plate_2", S(MoonSurface.HullBurnt), new Vector3(43.5f, 1.6f, -36f), new Vector3(0.4f, 3.2f, 4.5f), new Vector3(-6f, -20f, -22f));
                Piece("Plate_3", S(MoonSurface.Hull), new Vector3(44.5f, 1.2f, -43f), new Vector3(3.5f, 0.4f, 2.5f), new Vector3(10f, 35f, 14f));
                Piece("Plate_4", S(MoonSurface.HullBurnt), new Vector3(29f, 0.8f, -46f), new Vector3(2.6f, 0.4f, 3.2f), new Vector3(-8f, 15f, 20f));
                Rocks("Furrow_RocksW", 31f, -40f, 11, 4, 1.2f);
                Rocks("Furrow_RocksE", 41.5f, -44f, 12, 4, 1.2f);
                Container("Cargo_Spill1", 46f, -22f, 35f, MoonSurface.Hull);
                Container("Cargo_Spill2", 47f, 14f, 10f, MoonSurface.HullBurnt);
            }

            #endregion

            #region Debris, mountains, site decor

            private void Debris()
            {
                G("Debris");
                Rocks("Rocks_A", -20f, -20f, 13, 4, 1.4f);
                Rocks("Rocks_B", 20f, -4f, 14, 3, 1.3f);
                Rocks("Rocks_C", 20f, 42f, 15, 4, 1.8f);
                Rocks("Rocks_D", -21f, 53f, 16, 3, 1.4f);
                Rocks("Rocks_E", 6f, 46f, 17, 3, 1.6f);
                Rocks("Rocks_F", -19f, -34f, 18, 3, 1.2f);
                Rocks("Rocks_G", 23f, -48f, 19, 3, 1.4f);
                Rocks("Rocks_H", -19f, 30f, 20, 3, 1.4f);
                Piece("Flag_Pole", S(MoonSurface.Panel), new Vector3(16f, 2.2f, -18f), new Vector3(0.12f, 4.4f, 0.12f), Vector3.zero, false, true);
                Piece("Flag", S(MoonSurface.HullStripe), new Vector3(16.7f, 3.8f, -18f), new Vector3(1.3f, 0.8f, 0.04f), Vector3.zero, false);
            }

            private void Mountains()
            {
                G("Mountains");
                for (int i = 0; i < 40; i++)
                {
                    float t = i / 40f * 4f;
                    int side = Mathf.FloorToInt(t);
                    float u = t - side;
                    float along = Mathf.Lerp(-160f, 160f, u);
                    float off = 120f + Rand(i * 5) * 80f;
                    float x, z;
                    switch (side)
                    {
                        case 0: x = -off - 8f; z = along; break;
                        case 1: x = off + 8f; z = along; break;
                        case 2: x = along; z = -off - 24f; break;
                        default: x = along; z = off + 24f; break;
                    }

                    float w = 30f + Rand(i * 5 + 1) * 40f;
                    float d = 30f + Rand(i * 5 + 2) * 40f;
                    float h = 6f + Rand(i * 5 + 3) * 16f;
                    float lean = (Rand(i * 5 + 4) - 0.5f) * 10f;
                    Piece("Peak_" + i, S(MoonSurface.Mountain), new Vector3(x, h * 0.5f - 1f, z), new Vector3(w, h, d),
                        new Vector3(lean, Rand(i) * 80f, lean * 0.6f), false).Flat = true;
                }
            }

            private void SiteDecor()
            {
                G("SiteDecor");
                // site A: lander pad with the cargo canopy
                Disc("Pad_A", S(MoonSurface.PanelDark), -46f, 41f, 11f, 0.016f);
                Disc("Pad_A_Ring", S(MoonSurface.PaintWhite), -46f, 41f, 9.4f, 0.02f);
                Disc("Pad_A_Core", S(MoonSurface.PanelDark), -46f, 41f, 8.8f, 0.024f);
                Cyl("Lander_Body", S(MoonSurface.Panel), -46f, 41f, 5.6f, 2f, 5.2f);
                Cyl("Lander_Top", S(MoonSurface.HullStripe), -46f, 41f, 3.4f, 5.2f, 6.4f, false);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 90f + 45f;
                    Piece("Lander_Leg" + i, S(MoonSurface.PanelDark), new Vector3(-46f + Mathf.Cos(a * Mathf.Deg2Rad) * 3.4f, 1.1f, 41f + Mathf.Sin(a * Mathf.Deg2Rad) * 3.4f),
                        new Vector3(0.35f, 2.5f, 0.35f), new Vector3(0f, 0f, 0f), false);
                }

                Box("Canopy_Roof", S(MoonSurface.PanelDark), -20f, -12f, 4f, 4.4f, 38f, 45f);
                foreach (float x in new[] { -19.5f, -12.5f })
                    Cyl("Canopy_Pillar_" + x, S(MoonSurface.Panel), x, 44.5f, 1.2f, 0f, 4f);
                Box("Canopy_Crates1", S(MoonSurface.Crate), -15.2f, -13.4f, 0f, 1.2f, 42.4f, 44.2f);
                Box("Canopy_Crates2", S(MoonSurface.Crate), -14.8f, -13.8f, 1.2f, 2.3f, 42.8f, 43.8f);
                Light("Canopy_Light", new Vector3(-16f, 3.4f, 41.5f), CyanGlow, 2.4f, 12f);
                Tank("Tank_N1", -11f, 47f, 90f, 6f, 2.8f);
                Tank("Tank_N2", -6f, 48f, 90f, 6f, 2.8f);

                // site B: bow wreckage
                Piece("Bow_Wreck1", S(MoonSurface.Hull), new Vector3(46.5f, 2.6f, 40f), new Vector3(0.5f, 5.2f, 6f), new Vector3(10f, 15f, 18f));
                Piece("Bow_Wreck2", S(MoonSurface.HullBurnt), new Vector3(48f, 1.6f, 45f), new Vector3(0.5f, 3.2f, 5f), new Vector3(-8f, -25f, -20f));
                Piece("Bow_Wreck3", S(MoonSurface.Hull), new Vector3(45f, 0.9f, 35f), new Vector3(3.6f, 0.4f, 2.6f), new Vector3(12f, 30f, 16f));
                Piece("Bow_Antenna", S(MoonSurface.PanelDark), new Vector3(47f, 4f, 31f), new Vector3(0.18f, 9f, 0.18f), new Vector3(0f, 0f, 20f), false, true);
                Light("Wreck_Spark1", new Vector3(46f, 2.6f, 40f), Emergency, 2.2f, 10f);
                Light("Wreck_Spark2", new Vector3(36f, 4.6f, 28f), new Color(1f, 0.6f, 0.25f), 2.4f, 10f);
                Rocks("SiteB_Rocks", 46f, 50f, 21, 3, 1.4f);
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
                Disc("PlantSpot_A", S(MoonSurface.PaintPlant), -SitePlantX, SitePlantZ, 1.6f, 0.03f);
                Disc("PlantSpot_B", S(MoonSurface.PaintPlant), SitePlantX, SitePlantZ, 1.6f, 0.03f);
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

                Wp("BS_Approach", "Moonbase", -38f, 0.05f, -40f);
                Wp("BS_DoorS", "Moonbase", -38f, 0.05f, -18f);
                Wp("BS_In", "Moonbase", -38f, 0.05f, -9f);
                Wp("BS_Gap", "Moonbase", -37f, 0.05f, 0f);
                Wp("BS_Hall", "Moonbase", -38f, 0.05f, 8f);
                Wp("BS_DoorN", "Moonbase", -38f, 0.05f, 16f);
                Wp("BN_Out", "Moonbase", -36f, 0.05f, 22f);
                Wp("BE_S", "Moonbase", -27f, 0.05f, -40f);
                Wp("BE_1", "Moonbase", -27.5f, 0.05f, -22f);
                Wp("BE_Door", "Moonbase", -27f, 0.05f, -6.5f);
                Wp("BE_2", "Moonbase", -27.5f, 0.05f, 6.5f);
                Wp("BE_3", "Moonbase", -28f, 0.05f, 15f);
                Wp("BE_In", "Moonbase", -33f, 0.05f, -6.5f);

                Wp("GA_Foot", "Gantry", -22f, 0.05f, 2f);
                Wp("GA_Mid", "Gantry", -22f, 1.75f, 11f);
                Wp("GA_Deck", "Gantry", -22f, GantryDeckY + 0.05f, 22f);

                Wp("Mid_S1", "Comms", 0f, 0.05f, -40f);
                Wp("Comms_S", "Comms", 0f, 0.05f, -15f);
                Wp("Comms_SG", "Comms", 0f, 0.05f, -8f);
                Wp("Comms_W", "Comms", -5f, 0.05f, 0f);
                Wp("Comms_E", "Comms", 5f, 0.05f, 0f);
                Wp("Comms_NG", "Comms", 0f, 0.05f, 8f);
                Wp("Comms_N", "Comms", 0f, 0.05f, 15f);
                Wp("Mid_Rig", "Comms", -1f, 0.05f, 30f);
                Wp("Mid_N1", "Comms", 0f, 0.05f, 40f);

                Wp("Ship_Approach", "Ship", 36f, 0.05f, -40f);
                Wp("Ship_Tail", "Ship", 36f, 0.05f, -28f);
                Wp("Ship_Eng", "Ship", 36f, 0.05f, -20f);
                Wp("Ship_Gap1", "Ship", 36f, 0.05f, -14f);
                Wp("Ship_Cargo", "Ship", 35f, 0.05f, -8f);
                Wp("Ship_Gap2", "Ship", 36f, 0.05f, 2f);
                Wp("Ship_Corr1", "Ship", 36f, 0.05f, 6f);
                Wp("Ship_Corr2", "Ship", 36f, 0.05f, 12f);
                Wp("Ship_Gap3", "Ship", 36f, 0.05f, 16f);
                Wp("Ship_Bridge", "Ship", 35f, 0.05f, 21f);
                Wp("Ship_ExitW", "Ship", 27f, 0.05f, 21.5f);
                Wp("Ship_ExitE", "Ship", 46f, 0.05f, 20.5f);
                Wp("Ship_BreachW", "Ship", 27f, 0.05f, -5f);
                Wp("Ship_Cabin1", "Ship", 32.2f, 0.05f, 6.5f);
                Wp("Ship_Cabin2", "Ship", 32.2f, 0.05f, 12.5f);
                Wp("Ship_NW", "Ship", 27f, 0.05f, 28f);

                Wp("CF_S", "Crash", 24f, 0.05f, -42f);
                Wp("CF_1", "Crash", 24.5f, 0.05f, -24f);
                Wp("CF_3", "Crash", 25f, 0.05f, 12f);
                Wp("CF_4", "Crash", 25f, 0.05f, 24f);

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

                Wp("SiteA_Canopy", "SiteA", -20.5f, 0.05f, 41.5f);
                Wp("SiteB_Wreck", "SiteB", 41f, 0.05f, 46f);
            }

            private void Areas()
            {
                AddArea("SiteA", "Site", -40f, -24f, 0f, 3f, 29f, 43f);
                AddArea("SiteB", "Site", 24f, 40f, 0f, 3f, 29f, 43f);
                AddArea("Moonbase", "Lane", -50f, -22f, 0f, 5f, -52f, 28f);
                AddArea("CommsCrater", "Lane", -22f, 18f, 0f, 12f, -52f, 42f);
                AddArea("CrashSite", "Lane", 18f, 50f, 0f, 6f, -52f, 28f);
                AddArea("Spaceship", "Building", ShipX0, ShipX1, 0f, 6f, ShipZ0, ShipZ1);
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

                AddRoute("Moonbase", P("Yard_S_W"), P("Gate_S_W"), P("BS_Approach"), P("BS_DoorS"), P("BS_In"), P("BS_Gap"), P("BS_Hall"), P("BS_DoorN"),
                    P("BN_Out"), P("SiteA_Crates"), P("SiteA_Plant"));
                AddRoute("BaseEast", P("Yard_S_W"), P("Gate_S_W"), P("BE_S"), P("BE_1"), P("BE_Door"), P("BE_In"), P("BE_Door"), P("BE_2"), P("BE_3"),
                    P("SiteA_Side"));
                AddRoute("Gantry", P("GA_Foot"), P("GA_Mid"), P("GA_Deck"), P("GA_Mid"), P("GA_Foot"));
                AddRoute("Crater", P("Yard_S_M"), P("Gate_S_M"), P("Mid_S1"), P("Comms_S"), P("Comms_SG"), P("Comms_W"), P("Comms_NG"), P("Comms_N"),
                    P("Mid_Rig"), P("Mid_N1"), P("Gate_N_M"));
                AddRoute("Ship", P("Yard_S_E"), P("Gate_S_E"), P("Ship_Approach"), P("Ship_Tail"), P("Ship_Eng"), P("Ship_Gap1"), P("Ship_Cargo"),
                    P("Ship_Gap2"), P("Ship_Corr1"), P("Ship_Corr2"), P("Ship_Gap3"), P("Ship_Bridge"), P("Ship_ExitW"), P("Ship_NW"), P("SiteB_Crates"), P("SiteB_Plant"));
                AddRoute("ShipCabin", P("Ship_Corr1"), P("Ship_Cabin1"), P("Ship_Cabin2"), P("Ship_Corr2"));
                AddRoute("CrashField", P("Yard_S_E"), P("Gate_S_E"), P("CF_S"), P("CF_1"), P("Ship_BreachW"), P("CF_3"), P("CF_4"), P("SiteB_Side"));
                AddRoute("SiteA", P("SiteA_Gate"), P("SiteA_Back"), P("SiteA_Canopy"), P("SiteA_Side"), P("SiteA_Plant"), P("SiteA_Crates"));
                AddRoute("SiteB", P("SiteB_Gate"), P("SiteB_Wreck"), P("SiteB_Back"), P("SiteB_Side"), P("SiteB_Plant"), P("SiteB_Crates"));
                AddRoute("Rotate", P("SiteA_Gate"), P("Yard_N_W"), P("Yard_N_M"), P("Yard_N_E"), P("SiteB_Gate"));
                AddRoute("Muster", P("Yard_S_W"), P("Yard_S_M"), P("Yard_S_E"));
            }

            #endregion
        }
    }
}
