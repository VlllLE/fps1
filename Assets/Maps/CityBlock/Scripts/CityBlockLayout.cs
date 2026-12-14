using UnityEngine;

namespace FpsMaps.CityBlock
{
    public enum CityBlockSurface
    {
        Asphalt,
        Cobble,
        Concrete,
        ConcreteDark,
        Brick,
        BrickDark,
        Plaster,
        PlasterBurnt,
        Rubble,
        Metal,
        Rust,
        Wood,
        Crate,
        Glass,
        Hazard,
        Lamp,
        Skyline,
        Explosive,
        Beacon,
        PaintWhite,
        PaintAttack,
        PaintDefend,
        PaintPlant
    }

    /// <summary>
    /// Pure-data layout of City Block, a rundown war-torn downtown square (metres, origin at map centre, ground at y = 0,
    /// +Z = north). Attackers start in the south yard and defenders in the north yard. Three routes cross the 100 x 108 m
    /// playfield:
    ///   West "Tenement Street": burned shopfronts and an enterable walk-up apartment that overlooks site A.
    ///   Middle "Civic Square": a large open plaza with a ruined monument/obelisk landmark, then the municipal hall shell.
    ///   East "Alley Row": a linked alley through a cinema lobby and courtyard flats leading to site B.
    /// Site A is the bank plaza (vault lobby shell); site B is the cinema plaza (marquee and foyer).
    /// </summary>
    public static class CityBlockLayout
    {
        public const string SceneName = "CityBlock";
        public const string ScenePath = "Assets/Scenes/CityBlock.unity";
        public const string RootFolder = "Assets/Maps/CityBlock";

        public const float HalfWidth = 50f;
        public const float GateZ = 54f;
        public const float YardOuterZ = 70f;

        public const float SitePlantX = 32f;
        public const float SitePlantZ = 36f;
        public const float ClusterX = 37.6f;
        public const float ClusterZ = 32.4f;

        public static readonly float[] GateCenters = { -34f, 0f, 34f };

        public static readonly Color Amber = new Color(1f, 0.72f, 0.4f);
        public static readonly Color Neon = new Color(1f, 0.35f, 0.2f);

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
                Hazard = (int)CityBlockSurface.Hazard,
                Explosive = (int)CityBlockSurface.Explosive,
                Beacon = (int)CityBlockSurface.Beacon,
                Metal = (int)CityBlockSurface.Metal,
                PaintWhite = (int)CityBlockSurface.PaintWhite,
                PaintAttack = (int)CityBlockSurface.PaintAttack,
                PaintDefend = (int)CityBlockSurface.PaintDefend,
                PaintPlant = (int)CityBlockSurface.PaintPlant
            };

            protected override TacticalSurfaceSet Surfaces => Set;

            private static int S(CityBlockSurface s) => (int)s;

            public void Build()
            {
                Ground();
                Perimeter();
                Gates();
                CivicSquare();
                WestTenement();
                EastCinemaBlock();
                MunicipalHall();
                BankPlaza();
                CinemaPlaza();
                StreetFurniture();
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

            private void Rubble(string n, float cx, float cz, int seed, int count = 5, float spread = 1.6f)
            {
                for (int i = 0; i < count; i++)
                {
                    int k = seed * 31 + i * 7;
                    float w = 0.8f + Rand(k) * 1.5f;
                    float h = 0.45f + Rand(k + 1) * 1.0f;
                    float d = 0.8f + Rand(k + 2) * 1.3f;
                    float ang = Rand(k + 3) * Mathf.PI * 2f;
                    float rad = Rand(k + 4) * spread;
                    Piece(n + "_" + i, S(i % 2 == 0 ? CityBlockSurface.Rubble : CityBlockSurface.ConcreteDark),
                        new Vector3(cx + Mathf.Cos(ang) * rad, h * 0.5f - 0.05f, cz + Mathf.Sin(ang) * rad),
                        new Vector3(w, h, d),
                        new Vector3((Rand(k + 5) - 0.5f) * 28f, Rand(k + 6) * 180f, (Rand(k + 7) - 0.5f) * 28f));
                }
            }

            private void Car(string n, float x, float z, float yaw, CityBlockSurface paint)
            {
                var o = new Vector3(x, 0f, z);
                var rot = new Vector3(0f, yaw, 0f);
                Piece(n + "_Body", S(paint), Local(o, yaw, 0f, 0.75f, 0f), new Vector3(1.9f, 0.75f, 4.2f), rot);
                Piece(n + "_Cabin", S(paint), Local(o, yaw, 0f, 1.45f, -0.25f), new Vector3(1.7f, 0.65f, 2.1f), rot);
                Piece(n + "_Glass", S(CityBlockSurface.Glass), Local(o, yaw, 0f, 1.48f, -0.25f), new Vector3(1.74f, 0.35f, 1.9f), rot, false);
            }

            private void BuildingShell(string n, float x0, float x1, float z0, float z1, float h, float wall,
                float[] gapsS, float[] gapsN, float[] gapsW, float[] gapsE, float lintel = 2.5f)
            {
                WallX(n + "_S", S(CityBlockSurface.Brick), x0, x1, z0 + wall * 0.5f, wall, h, lintel, gapsS);
                WallX(n + "_N", S(CityBlockSurface.BrickDark), x0, x1, z1 - wall * 0.5f, wall, h, lintel, gapsN);
                WallZ(n + "_W", S(CityBlockSurface.Brick), z0 + wall, z1 - wall, x0 + wall * 0.5f, wall, h, lintel, gapsW);
                WallZ(n + "_E", S(CityBlockSurface.BrickDark), z0 + wall, z1 - wall, x1 - wall * 0.5f, wall, h, lintel, gapsE);
            }

            #endregion

            #region Ground, perimeter, gates

            private void Ground()
            {
                G("Ground");
                Box("Ground", S(CityBlockSurface.Asphalt), -58f, 58f, -1.5f, 0f, -80f, 80f);
                Paint("Plaza_Slab", S(CityBlockSurface.Cobble), -18f, 18f, -14f, 18f, 0.012f);
                Paint("WestStreet", S(CityBlockSurface.Asphalt), -48f, -20f, -52f, 52f, 0.01f);
                Paint("EastStreet", S(CityBlockSurface.Asphalt), 20f, 48f, -52f, 52f, 0.01f);
                Paint("MidAvenue", S(CityBlockSurface.Asphalt), -8f, 8f, -52f, -14f, 0.01f);
                Paint("MidAvenueN", S(CityBlockSurface.Asphalt), -8f, 8f, 18f, 52f, 0.01f);
                Paint("Yard_Slab_S", S(CityBlockSurface.ConcreteDark), -48f, 48f, -70f, -55.2f, 0.01f);
                Paint("Yard_Slab_N", S(CityBlockSurface.ConcreteDark), -48f, 48f, 55.2f, 70f, 0.01f);
                for (float z = -48f; z < 48f; z += 9f)
                {
                    Paint("WestDash" + z, S(CityBlockSurface.PaintWhite), -34.15f, -33.85f, z, z + 3.2f, 0.024f);
                    Paint("EastDash" + z, S(CityBlockSurface.PaintWhite), 33.85f, 34.15f, z, z + 3.2f, 0.024f);
                }
            }

            private static float WallHeight(int i) => 9f + 5f * Rand(i * 3 + 1);

            private void Perimeter()
            {
                G("Perimeter");
                int i = 0;
                for (float z = -74f; z < 74f; z += 8f, i++)
                {
                    float z1 = Mathf.Min(z + 8f, 74f);
                    Box("Wall_W" + i, S(i % 2 == 0 ? CityBlockSurface.BrickDark : CityBlockSurface.ConcreteDark), -54f, -50f, 0f, WallHeight(i), z, z1);
                    Box("Wall_E" + i, S(i % 2 == 1 ? CityBlockSurface.Brick : CityBlockSurface.ConcreteDark), 50f, 54f, 0f, WallHeight(i + 40), z, z1);
                }

                for (float x = -50f; x < 50f; x += 8f, i++)
                {
                    float x1 = Mathf.Min(x + 8f, 50f);
                    Box("Wall_S" + i, S(CityBlockSurface.ConcreteDark), x, x1, 0f, WallHeight(i), -74f, -70f);
                    Box("Wall_N" + i, S(CityBlockSurface.Concrete), x, x1, 0f, WallHeight(i + 20), 70f, 74f);
                }
            }

            private void Gates()
            {
                G("Gates");
                foreach (float x in GateCenters)
                {
                    Box("GatePost_S_L_" + x, S(CityBlockSurface.Concrete), x - 5.5f, x - 4.5f, 0f, 5.5f, -55.5f, -54.5f);
                    Box("GatePost_S_R_" + x, S(CityBlockSurface.Concrete), x + 4.5f, x + 5.5f, 0f, 5.5f, -55.5f, -54.5f);
                    Box("GateLintel_S_" + x, S(CityBlockSurface.Metal), x - 5.5f, x + 5.5f, 5.2f, 5.8f, -55.6f, -54.4f);
                    Box("GatePost_N_L_" + x, S(CityBlockSurface.Concrete), x - 5.5f, x - 4.5f, 0f, 5.5f, 54.5f, 55.5f);
                    Box("GatePost_N_R_" + x, S(CityBlockSurface.Concrete), x + 4.5f, x + 5.5f, 0f, 5.5f, 54.5f, 55.5f);
                    Box("GateLintel_N_" + x, S(CityBlockSurface.Metal), x - 5.5f, x + 5.5f, 5.2f, 5.8f, 54.4f, 55.6f);
                }
            }

            #endregion

            #region Civic square landmark

            private void CivicSquare()
            {
                G("CivicSquare");
                // Broken civic monument — strong central landmark
                Box("Monument_Base", S(CityBlockSurface.Concrete), -4.5f, 4.5f, 0f, 1.2f, -2.5f, 2.5f);
                Box("Monument_Plinth", S(CityBlockSurface.ConcreteDark), -2.4f, 2.4f, 1.2f, 2.0f, -1.4f, 1.4f);
                Box("Monument_Obelisk", S(CityBlockSurface.Plaster), -0.7f, 0.7f, 2.0f, 11.5f, -0.7f, 0.7f);
                Piece("Monument_Crack", S(CityBlockSurface.PlasterBurnt), new Vector3(0.55f, 7.2f, 0f), new Vector3(0.35f, 4.5f, 1.5f), new Vector3(0f, 0f, 18f));
                Piece("Monument_Fallen", S(CityBlockSurface.Concrete), new Vector3(5.5f, 0.55f, 3.2f), new Vector3(5.5f, 0.7f, 1.1f), new Vector3(0f, 22f, 8f));
                Cyl("Monument_ColumnW", S(CityBlockSurface.Plaster), -7.5f, -6f, 1.1f, 0f, 4.2f);
                Cyl("Monument_ColumnE", S(CityBlockSurface.PlasterBurnt), 7.8f, -5.5f, 1.1f, 0f, 2.6f);
                Piece("Monument_CapW", S(CityBlockSurface.Concrete), new Vector3(-7.5f, 2.1f, -3.2f), new Vector3(1.4f, 0.45f, 3.2f), new Vector3(52f, 10f, 0f));
                Disc("Fountain_Ring", S(CityBlockSurface.ConcreteDark), 0f, 8f, 7.5f, 0.04f);
                Cyl("Fountain_Rim", S(CityBlockSurface.Concrete), 0f, 8f, 6.2f, 0f, 0.55f);
                Cyl("Fountain_Pool", S(CityBlockSurface.Rubble), 0f, 8f, 5.2f, 0.05f, 0.35f, false);
                Box("Bench_W1", S(CityBlockSurface.Wood), -14f, -11.5f, 0f, 0.55f, -8f, -6.8f);
                Box("Bench_E1", S(CityBlockSurface.Wood), 11.5f, 14f, 0f, 0.55f, -8f, -6.8f);
                Box("Bench_N1", S(CityBlockSurface.Wood), -3f, 3f, 0f, 0.55f, 14.5f, 15.7f);
                Light("Square_LampW", new Vector3(-12f, 4.5f, 0f), Amber, 1.4f, 14f);
                Light("Square_LampE", new Vector3(12f, 4.5f, 0f), Amber, 1.4f, 14f);
                Light("Square_LampN", new Vector3(0f, 4.2f, 12f), Amber, 1.2f, 12f);
                Rubble("Square_RubbleS", 0f, -11f, 11, 4, 2.2f);
                Rubble("Square_RubbleE", 14f, 4f, 12, 3, 1.6f);
            }

            #endregion

            #region West tenement (enterable)

            private void WestTenement()
            {
                G("WestTenement");
                // Outer shell with street door on east face and rear door on west
                BuildingShell("Tenement", -46f, -28f, -8f, 14f, 7.2f, 0.7f,
                    new[] { -40f, -36f }, new[] { -40f, -36f },
                    new[] { 0f, 4f }, new[] { 1f, 5f }, 2.6f);
                // Interior floors / partitions (walkable rooms)
                Box("Tenement_Floor2", S(CityBlockSurface.Concrete), -45.3f, -28.7f, 3.5f, 3.85f, -7.3f, 13.3f);
                Box("Tenement_Partition1", S(CityBlockSurface.Plaster), -38.4f, -37.6f, 0f, 3.5f, -7.3f, 2.5f);
                Box("Tenement_Partition2", S(CityBlockSurface.PlasterBurnt), -38.4f, -37.6f, 0f, 3.5f, 6f, 13.3f);
                // Doorway in the cross-partition so north/south rooms stay walkable.
                Box("Tenement_Partition3W", S(CityBlockSurface.Plaster), -45.3f, -39f, 0f, 3.5f, 4.6f, 5.4f);
                Box("Tenement_Partition3E", S(CityBlockSurface.Plaster), -35f, -28.7f, 0f, 3.5f, 4.6f, 5.4f);
                Box("Tenement_Landing", S(CityBlockSurface.Concrete), -33.5f, -29.2f, 3.85f, 4.15f, 0.6f, 4.5f);
                Box("Tenement_Balcony", S(CityBlockSurface.ConcreteDark), -28.7f, -26.5f, 3.85f, 4.15f, 1f, 5.5f);
                Box("Tenement_BalconyRail", S(CityBlockSurface.Metal), -26.7f, -26.5f, 4.15f, 5.1f, 1f, 5.5f);
                // Shallow exterior steps (≤ BotNavigation.StepHeight 0.55) up to the balcony overlook.
                for (int i = 0; i < 8; i++)
                {
                    float x0 = -34.6f + i * 0.95f;
                    float x1 = x0 + 0.95f;
                    float h = (i + 1) * 0.5f;
                    Box("Tenement_Climb" + i, S(CityBlockSurface.Rubble), x0, x1, 0f, h, 1.4f, 4.8f);
                }
                Box("Tenement_Crate1", S(CityBlockSurface.Crate), -44.5f, -43.1f, 0f, 1.2f, -6.5f, -5.1f);
                Box("Tenement_Crate2", S(CityBlockSurface.Crate), -44.6f, -43.2f, 0f, 1.2f, 10.5f, 11.9f);
                Box("Tenement_Bed", S(CityBlockSurface.Wood), -44.8f, -42.5f, 3.85f, 4.55f, -6f, -3.8f);
                Box("Tenement_Table", S(CityBlockSurface.Wood), -33f, -31.2f, 0f, 0.9f, 8f, 9.6f);
                Light("Tenement_LampG", new Vector3(-37f, 2.8f, 2f), Amber, 1.3f, 9f);
                Light("Tenement_LampU", new Vector3(-37f, 5.8f, 8f), Amber, 1.2f, 9f);
                // Shopfront ruins south of tenement along west street
                Box("Shop_W1", S(CityBlockSurface.Brick), -46f, -40f, 0f, 3.8f, -22f, -21.3f);
                Box("Shop_W1_Side", S(CityBlockSurface.BrickDark), -46f, -45.3f, 0f, 3.8f, -28f, -21.3f);
                Box("Shop_W1_Roof", S(CityBlockSurface.ConcreteDark), -46f, -40f, 3.8f, 4.3f, -28f, -21.3f);
                Box("Shop_W2", S(CityBlockSurface.PlasterBurnt), -38f, -32f, 0f, 3.2f, -30f, -29.3f);
                Box("Shop_W2_Side", S(CityBlockSurface.Brick), -32.7f, -32f, 0f, 3.2f, -36f, -29.3f);
                Car("West_Car", -36f, -42f, 12f, CityBlockSurface.Rust);
                Rubble("West_Rubble1", -42f, -16f, 21, 4, 1.8f);
                Rubble("West_Rubble2", -30f, 18f, 22, 3, 1.5f);
            }

            #endregion

            #region East cinema / apartments (enterable)

            private void EastCinemaBlock()
            {
                G("EastCinema");
                // Cinema building shell with foyer doors on west and north
                BuildingShell("Cinema", 28f, 46f, -10f, 12f, 6.5f, 0.7f,
                    new[] { 34f, 40f }, new[] { 34f, 40f },
                    new[] { -2f, 2f }, new float[0], 2.6f);
                Box("Cinema_Floor2", S(CityBlockSurface.Concrete), 28.7f, 45.3f, 3.4f, 3.75f, -9.3f, 11.3f);
                // Leave a doorway on the partition so foyer ↔ auditorium stays walkable.
                Box("Cinema_PartitionS", S(CityBlockSurface.Plaster), 36.6f, 37.4f, 0f, 3.4f, -9.3f, -2f);
                Box("Cinema_PartitionN", S(CityBlockSurface.Plaster), 36.6f, 37.4f, 0f, 3.4f, 2f, 4f);
                Box("Cinema_ScreenWall", S(CityBlockSurface.PlasterBurnt), 44.6f, 45.3f, 0f, 5.5f, -6f, 6f);
                // Seat rows leave a centre aisle on z ≈ 0 so foyer ↔ screen stays walkable.
                Box("Cinema_Seats1", S(CityBlockSurface.Wood), 39f, 44f, 0f, 0.7f, -5.5f, -3.5f);
                Box("Cinema_Seats2", S(CityBlockSurface.Wood), 39f, 44f, 0f, 0.7f, 3.5f, 5.5f);
                Box("Cinema_Balcony", S(CityBlockSurface.Concrete), 29.5f, 35f, 3.75f, 4.05f, 0f, 6f);
                for (int i = 0; i < 8; i++)
                {
                    float x0 = 21.2f + i * 0.95f;
                    float x1 = x0 + 0.95f;
                    float h = (i + 1) * 0.5f;
                    Box("Cinema_Climb" + i, S(CityBlockSurface.Rubble), x0, x1, 0f, h, -0.5f, 2.8f);
                }
                Box("Cinema_Marquee", S(CityBlockSurface.Metal), 26.5f, 28f, 3.2f, 4.4f, -1.5f, 3.5f);
                Box("Cinema_MarqueeGlow", S(CityBlockSurface.Lamp), 26.4f, 26.6f, 3.3f, 4.3f, -1.4f, 3.4f, false);
                Light("Cinema_FoyerLamp", new Vector3(32f, 2.8f, 0f), Neon, 1.5f, 10f);
                Light("Cinema_HallLamp", new Vector3(41f, 2.8f, 1f), Amber, 1.2f, 9f);

                // Courtyard flat north-east of cinema
                BuildingShell("Flat", 30f, 44f, 16f, 28f, 5.8f, 0.65f,
                    new[] { 34f, 38f }, new[] { 35f, 39f },
                    new[] { 20f, 24f }, new[] { 20f, 24f }, 2.5f);
                Box("Flat_Partition", S(CityBlockSurface.Plaster), 36.7f, 37.3f, 0f, 3.2f, 16.7f, 27.3f);
                Box("Flat_Table", S(CityBlockSurface.Wood), 31.5f, 33.5f, 0f, 0.9f, 18f, 20f);
                Box("Flat_Bed", S(CityBlockSurface.Wood), 40f, 42.5f, 0f, 0.75f, 24f, 26.5f);
                Box("Flat_Crate", S(CityBlockSurface.Crate), 31.2f, 32.6f, 0f, 1.2f, 25.5f, 26.9f);
                Light("Flat_Lamp", new Vector3(37f, 2.6f, 22f), Amber, 1.2f, 8f);

                Car("East_Car", 24f, -28f, -18f, CityBlockSurface.Rust);
                Car("East_Bus", 42f, -40f, 95f, CityBlockSurface.Metal);
                Rubble("East_Rubble1", 24f, -16f, 31, 4, 1.7f);
                Rubble("East_Rubble2", 46f, 8f, 32, 3, 1.5f);
            }

            #endregion

            #region Municipal hall (north mid, enterable shell)

            private void MunicipalHall()
            {
                G("MunicipalHall");
                BuildingShell("Hall", -12f, 12f, 22f, 40f, 6.8f, 0.75f,
                    new[] { -4f, 4f }, new[] { -3f, 3f },
                    new[] { 28f, 32f }, new[] { 28f, 32f }, 2.7f);
                Box("Hall_Partition", S(CityBlockSurface.Plaster), -0.4f, 0.4f, 0f, 4f, 22.8f, 32f);
                Box("Hall_Desk", S(CityBlockSurface.Wood), -8f, -5f, 0f, 1.1f, 34f, 36.5f);
                Box("Hall_Desk2", S(CityBlockSurface.Wood), 5f, 8f, 0f, 1.1f, 34f, 36.5f);
                Box("Hall_RoofHole", S(CityBlockSurface.ConcreteDark), -12.5f, 12.5f, 6.8f, 7.3f, 22f, 40.5f);
                Piece("Hall_FallenBeam", S(CityBlockSurface.Wood), new Vector3(2f, 2.2f, 30f), new Vector3(0.5f, 0.5f, 10f), new Vector3(0f, 12f, 28f));
                Box("Hall_Crate1", S(CityBlockSurface.Crate), -10.5f, -9.1f, 0f, 1.3f, 24f, 25.4f);
                Box("Hall_Crate2", S(CityBlockSurface.Crate), 9.1f, 10.5f, 0f, 1.3f, 24f, 25.4f);
                Light("Hall_Lamp", new Vector3(0f, 4f, 31f), Amber, 1.5f, 12f);
                Rubble("Hall_Rubble", 0f, 42f, 41, 4, 2f);
            }

            #endregion

            #region Sites A / B landmarks

            private void BankPlaza()
            {
                G("Bank");
                // Bank shell open to the plant plaza — distinctive columns and vault
                Box("Bank_Back", S(CityBlockSurface.ConcreteDark), -46f, -24f, 0f, 6.5f, 48.5f, 49.5f);
                Box("Bank_West", S(CityBlockSurface.BrickDark), -46.5f, -45.5f, 0f, 6.5f, 40f, 49.5f);
                Box("Bank_East", S(CityBlockSurface.Brick), -24.5f, -23.5f, 0f, 5.2f, 42f, 49.5f);
                Box("Bank_Roof", S(CityBlockSurface.Concrete), -46f, -24f, 6.2f, 6.8f, 40f, 49.5f);
                foreach (float x in new[] { -42f, -36f, -30f })
                    Cyl("Bank_Column_" + x, S(CityBlockSurface.Plaster), x, 41.5f, 1.0f, 0f, 5.5f);
                Box("Bank_Vault", S(CityBlockSurface.Metal), -44f, -40f, 0f, 2.8f, 45f, 48f);
                Box("Bank_Counter", S(CityBlockSurface.Wood), -38f, -28f, 0f, 1.2f, 45.5f, 46.5f);
                Box("Bank_Steps", S(CityBlockSurface.Concrete), -40f, -28f, 0f, 0.45f, 39.2f, 40.2f);
                Light("Bank_Lamp", new Vector3(-35f, 4.5f, 44f), Amber, 1.6f, 12f);
                Rubble("Bank_Rubble", -28f, 42f, 51, 3, 1.5f);
            }

            private void CinemaPlaza()
            {
                G("CinemaPlaza");
                // Outdoor plaza deck / ticket booth near plant B
                Box("Ticket_Booth", S(CityBlockSurface.Metal), 40f, 44f, 0f, 2.6f, 42f, 45.5f);
                Box("Ticket_Window", S(CityBlockSurface.Glass), 40.1f, 43.9f, 1.1f, 2.1f, 41.9f, 42.05f, false);
                Box("PosterWall", S(CityBlockSurface.Brick), 46f, 48.5f, 0f, 5.5f, 38f, 48f);
                Box("Poster1", S(CityBlockSurface.Hazard), 45.85f, 46.05f, 1.5f, 3.8f, 40f, 43f, false);
                Box("Poster2", S(CityBlockSurface.Lamp), 45.85f, 46.05f, 1.5f, 3.8f, 44f, 47f, false);
                Box("Plaza_Canopy", S(CityBlockSurface.Metal), 28f, 38f, 3.6f, 4.0f, 40f, 48f);
                foreach (float x in new[] { 29f, 37f })
                    foreach (float z in new[] { 41f, 47f })
                        Cyl("Canopy_Post_" + x + "_" + z, S(CityBlockSurface.Metal), x, z, 0.35f, 0f, 3.6f);
                for (int i = 0; i < 8; i++)
                {
                    float z1 = 49.4f - i * 0.55f;
                    float z0 = z1 - 0.55f;
                    float h = (i + 1) * 0.5f;
                    Box("PlazaB_Climb" + i, S(CityBlockSurface.Crate), 34f, 36.5f, 0f, h, z0, z1);
                }
                Box("Snack_Cart", S(CityBlockSurface.Rust), 30f, 33f, 0f, 1.4f, 46f, 48f);
                Light("PlazaB_Lamp", new Vector3(33f, 3.4f, 44f), Neon, 1.7f, 12f);
                Rubble("PlazaB_Rubble", 26f, 40f, 61, 3, 1.5f);
            }

            #endregion

            #region Street clutter, debris, skyline

            private void StreetFurniture()
            {
                G("StreetFurniture");
                foreach (var p in new[] {
                    new Vector3(-34f, 0f, -20f), new Vector3(-34f, 0f, 8f), new Vector3(-34f, 0f, 28f),
                    new Vector3(34f, 0f, -20f), new Vector3(34f, 0f, 8f), new Vector3(34f, 0f, 28f),
                    new Vector3(0f, 0f, -28f), new Vector3(0f, 0f, 46f)
                })
                {
                    Cyl("LampPost_" + p.x + "_" + p.z, S(CityBlockSurface.Metal), p.x, p.z, 0.28f, 0f, 5.5f);
                    Box("LampHead_" + p.x + "_" + p.z, S(CityBlockSurface.Lamp), p.x - 0.35f, p.x + 0.35f, 5.3f, 5.7f, p.z - 0.35f, p.z + 0.35f, false);
                    Light("StreetLight_" + p.x + "_" + p.z, new Vector3(p.x, 5.2f, p.z), Amber, 1.3f, 14f);
                }

                Box("Barrier_W1", S(CityBlockSurface.Concrete), -30f, -24f, 0f, 1.1f, -34f, -33f);
                Box("Barrier_E1", S(CityBlockSurface.Concrete), 24f, 30f, 0f, 1.1f, -34f, -33f);
                Box("Dumpster_W", S(CityBlockSurface.Rust), -28f, -25.5f, 0f, 1.5f, 20f, 23f);
                Box("Dumpster_E", S(CityBlockSurface.Rust), 25.5f, 28f, 0f, 1.5f, 20f, 23f);
            }

            private void Debris()
            {
                G("Debris");
                Rubble("Rubble_S1", -12f, -40f, 71, 5, 1.8f);
                Rubble("Rubble_S2", 10f, -38f, 72, 4, 1.6f);
                Rubble("Rubble_M1", -18f, 16f, 73, 3, 1.4f);
                Rubble("Rubble_M2", 18f, 14f, 74, 3, 1.4f);
                Rubble("Rubble_N1", -10f, 48f, 75, 4, 1.5f);
                Rubble("Rubble_N2", 12f, 48f, 76, 4, 1.5f);
                Piece("Fallen_Sign", S(CityBlockSurface.Metal), new Vector3(8f, 0.4f, -22f), new Vector3(0.2f, 3.5f, 2.2f), new Vector3(90f, 35f, 0f), false);
                Piece("Fallen_Pole", S(CityBlockSurface.Metal), new Vector3(-8f, 0.35f, 20f), new Vector3(0.25f, 6f, 0.25f), new Vector3(90f, -40f, 0f), false, true);
            }

            private void Skyline()
            {
                G("Skyline");
                for (int i = 0; i < 42; i++)
                {
                    float t = i / 42f * 4f;
                    int side = Mathf.FloorToInt(t);
                    float u = t - side;
                    float along = Mathf.Lerp(-150f, 150f, u);
                    float off = 78f + Rand(i * 5) * 50f;
                    float x, z;
                    switch (side)
                    {
                        case 0: x = -off - 8f; z = along; break;
                        case 1: x = off + 8f; z = along; break;
                        case 2: x = along; z = -off - 20f; break;
                        default: x = along; z = off + 20f; break;
                    }

                    float w = 8f + Rand(i * 5 + 1) * 14f;
                    float d = 8f + Rand(i * 5 + 2) * 12f;
                    float h = 18f + Rand(i * 5 + 3) * 55f;
                    float lean = (Rand(i * 5 + 4) - 0.5f) * 12f;
                    Piece("Ruin_" + i, S(CityBlockSurface.Skyline), new Vector3(x, h * 0.5f, z), new Vector3(w, h, d),
                        new Vector3(0f, Rand(i) * 35f, lean), false).Flat = true;
                }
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
                Disc("PlantSpot_A", S(CityBlockSurface.PaintPlant), -SitePlantX, SitePlantZ, 1.6f, 0.03f);
                Disc("PlantSpot_B", S(CityBlockSurface.PaintPlant), SitePlantX, SitePlantZ, 1.6f, 0.03f);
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

                // West street + tenement
                Wp("West_S1", "West", -34f, 0.05f, -40f);
                Wp("West_S2", "West", -34f, 0.05f, -22f);
                Wp("West_Mid", "West", -34f, 0.05f, -2f);
                Wp("West_N1", "West", -34f, 0.05f, 18f);
                Wp("West_N2", "West", -34f, 0.05f, 30f);
                Wp("Tenement_Door", "West", -28.4f, 0.05f, 3f);
                Wp("Tenement_Lobby", "West", -32f, 0.05f, 3f);
                Wp("Tenement_Foot", "West", -34.8f, 0.05f, 3.2f);
                Wp("Tenement_RampMid", "West", -31.2f, 2.05f, 3.2f);
                Wp("Tenement_Upper", "West", -29.5f, 4.05f, 3.2f);
                Wp("Tenement_Balcony", "West", -27.2f, 4.05f, 3.2f);
                Wp("Tenement_Back", "West", -45.2f, 0.05f, 2f);
                Wp("Tenement_RoomN", "West", -42f, 0.05f, 10f);

                // Square / middle
                Wp("Mid_S1", "Square", 0f, 0.05f, -36f);
                Wp("Mid_S2", "Square", 0f, 0.05f, -18f);
                Wp("Square_S", "Square", 0f, 0.05f, -10f);
                Wp("Square_Monument", "Square", 6.5f, 0.05f, 0f);
                Wp("Square_Fountain", "Square", 0f, 0.05f, 12.5f);
                Wp("Square_N", "Square", 0f, 0.05f, 16f);
                Wp("Hall_DoorS", "Hall", 0f, 0.05f, 22.4f);
                Wp("Hall_In", "Hall", 0f, 0.05f, 30f);
                Wp("Hall_DoorN", "Hall", 0f, 0.05f, 39.6f);
                Wp("Hall_Out", "Hall", 0f, 0.05f, 44f);

                // East street + cinema
                Wp("East_S1", "East", 34f, 0.05f, -40f);
                Wp("East_S2", "East", 34f, 0.05f, -22f);
                Wp("East_Mid", "East", 34f, 0.05f, -2f);
                Wp("East_N1", "East", 34f, 0.05f, 18f);
                Wp("East_N2", "East", 34f, 0.05f, 30f);
                Wp("Cinema_Door", "East", 28.4f, 0.05f, 0f);
                Wp("Cinema_Foyer", "East", 32f, 0.05f, 0f);
                Wp("Cinema_Hall", "East", 41f, 0.05f, 0f);
                Wp("Cinema_Foot", "East", 21.5f, 0.05f, 1f);
                Wp("Cinema_RampMid", "East", 24.5f, 2.05f, 1f);
                Wp("Cinema_Balcony", "East", 29.8f, 3.9f, 1f);
                Wp("Cinema_DoorN", "East", 37f, 0.05f, 11.6f);
                Wp("Flat_Door", "East", 36f, 0.05f, 16.4f);
                Wp("Flat_In", "East", 36f, 0.05f, 22f);
                Wp("Flat_DoorN", "East", 37f, 0.05f, 27.6f);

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

                Wp("SiteA_Bank", "SiteA", -35f, 0.05f, 42f);
                Wp("SiteB_Canopy", "SiteB", 33f, 0.05f, 44f);
                Wp("PlazaB_Foot", "SiteB", 35f, 0.05f, 49.6f);
                Wp("PlazaB_Step", "SiteB", 35f, 2.05f, 47.6f);
                Wp("PlazaB_Overlook", "SiteB", 35f, 4.05f, 45.6f);
            }

            private void Areas()
            {
                AddArea("SiteA", "Site", -40f, -24f, 0f, 3f, 29f, 43f);
                AddArea("SiteB", "Site", 24f, 40f, 0f, 3f, 29f, 43f);
                AddArea("WestStreet", "Lane", -48f, -22f, 0f, 5f, -52f, 32f);
                AddArea("CivicSquare", "Lane", -18f, 18f, 0f, 12f, -14f, 18f);
                AddArea("EastStreet", "Lane", 22f, 48f, 0f, 5f, -52f, 32f);
                AddArea("WestTenement", "Building", -46f, -28f, 0f, 8f, -8f, 14f);
                AddArea("Cinema", "Building", 28f, 46f, 0f, 7f, -10f, 12f);
                AddArea("Flat", "Building", 30f, 44f, 0f, 6f, 16f, 28f);
                AddArea("MunicipalHall", "Building", -12f, 12f, 0f, 8f, 22f, 40f);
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

                AddRoute("WestStreet", P("Yard_S_W"), P("Gate_S_W"), P("West_S1"), P("West_S2"), P("West_Mid"), P("West_N1"),
                    P("West_N2"), P("SiteA_Crates"), P("SiteA_Plant"));
                AddRoute("TenementGround", P("West_Mid"), P("Tenement_Door"), P("Tenement_Lobby"), P("Tenement_RoomN"),
                    P("Tenement_Back"));
                AddRoute("TenementCross", P("Tenement_Lobby"), P("Tenement_Door"), P("West_Mid"));
                AddRoute("Square", P("Yard_S_M"), P("Gate_S_M"), P("Mid_S1"), P("Mid_S2"), P("Square_S"), P("Square_Monument"),
                    P("Square_Fountain"), P("Square_N"), P("Hall_DoorS"), P("Hall_In"), P("Hall_DoorN"), P("Hall_Out"), P("Gate_N_M"));
                AddRoute("EastStreet", P("Yard_S_E"), P("Gate_S_E"), P("East_S1"), P("East_S2"), P("East_Mid"), P("East_N1"),
                    P("East_N2"), P("SiteB_Crates"), P("SiteB_Plant"));
                AddRoute("Cinema", P("East_Mid"), P("Cinema_Door"), P("Cinema_Foyer"), P("Cinema_Hall"), P("Cinema_DoorN"),
                    P("Flat_Door"), P("Flat_In"), P("Flat_DoorN"), P("East_N2"));
                AddRoute("SiteA", P("SiteA_Gate"), P("SiteA_Back"), P("SiteA_Bank"), P("SiteA_Side"), P("SiteA_Plant"), P("SiteA_Crates"));
                AddRoute("SiteB", P("SiteB_Gate"), P("SiteB_Canopy"), P("SiteB_Back"), P("SiteB_Side"), P("SiteB_Plant"), P("SiteB_Crates"));
                AddRoute("Rotate", P("SiteA_Gate"), P("Yard_N_W"), P("Yard_N_M"), P("Yard_N_E"), P("SiteB_Gate"));
                AddRoute("Muster", P("Yard_S_W"), P("Yard_S_M"), P("Yard_S_E"));
            }

            #endregion
        }
    }
}
