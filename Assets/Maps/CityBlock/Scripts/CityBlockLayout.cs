using UnityEngine;

namespace FpsMaps.CityBlock
{
    public enum CityBlockSurface
    {
        Asphalt,
        Cobble,
        Sidewalk,
        Kerb,
        Concrete,
        ConcreteDark,
        Brick,
        BrickDark,
        Plaster,
        PlasterBurnt,
        Rubble,
        Scorch,
        Metal,
        Rust,
        Wood,
        Board,
        Awning,
        Crate,
        Glass,
        GlassBroken,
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

            private void Scorch(string n, float x, float z, float diameter)
            {
                Disc(n, S(CityBlockSurface.Scorch), x, z, diameter, 0.018f);
                Disc(n + "_Rim", S(CityBlockSurface.Asphalt), x, z, diameter + 1.4f, 0.014f);
            }

            private void Car(string n, float x, float z, float yaw, CityBlockSurface paint)
            {
                var o = new Vector3(x, 0f, z);
                var rot = new Vector3(0f, yaw, 0f);
                Piece(n + "_Body", S(paint), Local(o, yaw, 0f, 0.75f, 0f), new Vector3(1.9f, 0.75f, 4.2f), rot);
                Piece(n + "_Cabin", S(paint), Local(o, yaw, 0f, 1.45f, -0.25f), new Vector3(1.7f, 0.65f, 2.1f), rot);
                Piece(n + "_Glass", S(CityBlockSurface.GlassBroken), Local(o, yaw, 0f, 1.48f, -0.25f), new Vector3(1.74f, 0.35f, 1.9f), rot, false);
            }

            private void BuildingShell(string n, float x0, float x1, float z0, float z1, float h, float wall,
                float[] gapsS, float[] gapsN, float[] gapsW, float[] gapsE, float lintel = 2.5f)
            {
                // Ground storey only through the door lintel — upper facade is windowed / broken separately.
                WallX(n + "_S", S(CityBlockSurface.Brick), x0, x1, z0 + wall * 0.5f, wall, lintel, lintel, gapsS);
                WallX(n + "_N", S(CityBlockSurface.BrickDark), x0, x1, z1 - wall * 0.5f, wall, lintel, lintel, gapsN);
                WallZ(n + "_W", S(CityBlockSurface.Brick), z0 + wall, z1 - wall, x0 + wall * 0.5f, wall, lintel, lintel, gapsW);
                WallZ(n + "_E", S(CityBlockSurface.BrickDark), z0 + wall, z1 - wall, x1 - wall * 0.5f, wall, lintel, lintel, gapsE);
                // Interior ground slab so rooms don't sit on street asphalt.
                Box(n + "_Floor0", S(CityBlockSurface.Concrete), x0 + wall, x1 - wall, 0.02f, 0.12f, z0 + wall, z1 - wall, false);
                // Upper storey band with punched windows and missing sections.
                FacadeWindowsX(n + "_SWin", x0 + 1.2f, x1 - 1.2f, z0 + wall * 0.5f, wall, lintel, h, 101, true);
                FacadeWindowsX(n + "_NWin", x0 + 1.2f, x1 - 1.2f, z1 - wall * 0.5f, wall, lintel, h, 202, false);
                FacadeWindowsZ(n + "_WWin", z0 + wall + 1.2f, z1 - wall - 1.2f, x0 + wall * 0.5f, wall, lintel, h, 303, true);
                FacadeWindowsZ(n + "_EWin", z0 + wall + 1.2f, z1 - wall - 1.2f, x1 - wall * 0.5f, wall, lintel, h, 404, false);
                // Broken / partial roof so aerial shots read as ruined, not sealed boxes.
                float midX = (x0 + x1) * 0.5f;
                float midZ = (z0 + z1) * 0.5f;
                Box(n + "_RoofA", S(CityBlockSurface.ConcreteDark), x0 - 0.2f, midX + 1.5f, h, h + 0.4f, z0 - 0.2f, midZ + 1.2f);
                Box(n + "_RoofB", S(CityBlockSurface.Concrete), midX - 1f, x1 + 0.2f, h - 0.15f, h + 0.25f, midZ - 0.5f, z1 + 0.2f);
                Piece(n + "_RoofFallen", S(CityBlockSurface.Concrete), new Vector3(x1 - 2f, h * 0.55f, z1 + 1.2f),
                    new Vector3(3.2f, 0.35f, 4.5f), new Vector3(18f, 12f, -28f));
                Piece(n + "_RoofSlab", S(CityBlockSurface.ConcreteDark), new Vector3(midX + 2f, 0.35f, z0 - 1.5f),
                    new Vector3(2.8f, 0.4f, 3.2f), new Vector3(8f, 35f, -12f));
            }

            /// <summary>East-west facade strip: wall piers between recessed windows (boarded / shattered).</summary>
            private void FacadeWindowsX(string n, float x0, float x1, float zc, float wall, float y0, float y1, int seed, bool exteriorNegZ)
            {
                const float winW = 1.45f;
                const float pier = 0.75f;
                float yWin0 = y0 + 0.4f;
                float yWin1 = Mathf.Min(y1 - 0.45f, y0 + 2.7f);
                float zOut = exteriorNegZ ? zc - wall * 0.5f : zc + wall * 0.5f;
                float zIn = exteriorNegZ ? zc + wall * 0.35f : zc - wall * 0.35f;
                float zGlass0 = exteriorNegZ ? zc - wall * 0.05f : zc - wall * 0.35f;
                float zGlass1 = exteriorNegZ ? zc + wall * 0.35f : zc + wall * 0.05f;
                float x = x0;
                int i = 0;
                while (x + winW < x1)
                {
                    float xPierEnd = Mathf.Min(x + pier, x1);
                    Box(n + "_Pier" + i, S(CityBlockSurface.Brick), x, xPierEnd, y0, y1, zc - wall * 0.5f, zc + wall * 0.5f);
                    x = xPierEnd;
                    if (x + winW > x1)
                        break;

                    float xW1 = x + winW;
                    // Missing upper facade every 3rd bay — exposed floor plate.
                    if (i % 3 == 2)
                    {
                        Box(n + "_Sill" + i, S(CityBlockSurface.ConcreteDark), x, xW1, yWin0 - 0.12f, yWin0, Mathf.Min(zOut, zIn), Mathf.Max(zOut, zIn));
                        Box(n + "_ExposedFloor" + i, S(CityBlockSurface.Wood), x - 0.15f, xW1 + 0.15f, y0 - 0.05f, y0 + 0.14f,
                            zc - 1.1f, zc + 1.1f);
                        Piece(n + "_Joist" + i, S(CityBlockSurface.Wood), new Vector3((x + xW1) * 0.5f, y0 + 0.4f, zc),
                            new Vector3(winW + 0.5f, 0.18f, 0.18f), new Vector3(0f, 0f, (Rand(seed + i) - 0.5f) * 28f));
                        Piece(n + "_Joist2" + i, S(CityBlockSurface.Wood), new Vector3((x + xW1) * 0.5f, y0 + 0.85f, zc + (exteriorNegZ ? 0.35f : -0.35f)),
                            new Vector3(winW * 0.7f, 0.14f, 0.14f), new Vector3(12f, 0f, (Rand(seed + i + 9) - 0.5f) * 40f));
                    }
                    else
                    {
                        Box(n + "_Head" + i, S(CityBlockSurface.Brick), x, xW1, yWin1, y1, zc - wall * 0.5f, zc + wall * 0.5f);
                        Box(n + "_Sill" + i, S(CityBlockSurface.ConcreteDark), x, xW1, yWin0 - 0.14f, yWin0, Mathf.Min(zOut, zIn) - 0.05f, Mathf.Max(zOut, zIn) + 0.05f);
                        Box(n + "_FrameL" + i, S(CityBlockSurface.Wood), x, x + 0.12f, yWin0, yWin1, Mathf.Min(zOut, zIn), Mathf.Max(zOut, zIn));
                        Box(n + "_FrameR" + i, S(CityBlockSurface.Wood), xW1 - 0.12f, xW1, yWin0, yWin1, Mathf.Min(zOut, zIn), Mathf.Max(zOut, zIn));
                        bool boarded = Rand(seed + i * 3) > 0.4f;
                        if (boarded)
                            Box(n + "_Board" + i, S(CityBlockSurface.Board), x + 0.14f, xW1 - 0.14f, yWin0 + 0.06f, yWin1 - 0.06f,
                                zGlass0, zGlass1, false);
                        else
                            Box(n + "_Glass" + i, S(CityBlockSurface.GlassBroken), x + 0.14f, xW1 - 0.14f, yWin0 + 0.06f, yWin1 - 0.06f,
                                zGlass0, zGlass1, false);
                    }

                    x = xW1;
                    i++;
                }

                if (x < x1)
                    Box(n + "_PierEnd", S(CityBlockSurface.Brick), x, x1, y0, y1, zc - wall * 0.5f, zc + wall * 0.5f);
            }

            private void FacadeWindowsZ(string n, float z0, float z1, float xc, float wall, float y0, float y1, int seed, bool exteriorNegX)
            {
                const float winW = 1.45f;
                const float pier = 0.75f;
                float yWin0 = y0 + 0.4f;
                float yWin1 = Mathf.Min(y1 - 0.45f, y0 + 2.7f);
                float xOut = exteriorNegX ? xc - wall * 0.5f : xc + wall * 0.5f;
                float xIn = exteriorNegX ? xc + wall * 0.35f : xc - wall * 0.35f;
                float xGlass0 = exteriorNegX ? xc - wall * 0.05f : xc - wall * 0.35f;
                float xGlass1 = exteriorNegX ? xc + wall * 0.35f : xc + wall * 0.05f;
                float z = z0;
                int i = 0;
                while (z + winW < z1)
                {
                    float zPierEnd = Mathf.Min(z + pier, z1);
                    Box(n + "_Pier" + i, S(CityBlockSurface.BrickDark), xc - wall * 0.5f, xc + wall * 0.5f, y0, y1, z, zPierEnd);
                    z = zPierEnd;
                    if (z + winW > z1)
                        break;

                    float zW1 = z + winW;
                    if (i % 3 == 2)
                    {
                        Box(n + "_Sill" + i, S(CityBlockSurface.ConcreteDark), Mathf.Min(xOut, xIn), Mathf.Max(xOut, xIn), yWin0 - 0.12f, yWin0, z, zW1);
                        Box(n + "_ExposedFloor" + i, S(CityBlockSurface.Wood), xc - 1.1f, xc + 1.1f, y0 - 0.05f, y0 + 0.14f, z - 0.15f, zW1 + 0.15f);
                        Piece(n + "_Joist" + i, S(CityBlockSurface.Wood), new Vector3(xc, y0 + 0.4f, (z + zW1) * 0.5f),
                            new Vector3(0.18f, 0.18f, winW + 0.5f), new Vector3((Rand(seed + i) - 0.5f) * 28f, 0f, 0f));
                    }
                    else
                    {
                        Box(n + "_Head" + i, S(CityBlockSurface.BrickDark), xc - wall * 0.5f, xc + wall * 0.5f, yWin1, y1, z, zW1);
                        Box(n + "_Sill" + i, S(CityBlockSurface.ConcreteDark), Mathf.Min(xOut, xIn) - 0.05f, Mathf.Max(xOut, xIn) + 0.05f, yWin0 - 0.14f, yWin0, z, zW1);
                        Box(n + "_FrameB" + i, S(CityBlockSurface.Wood), Mathf.Min(xOut, xIn), Mathf.Max(xOut, xIn), yWin0, yWin1, z, z + 0.12f);
                        Box(n + "_FrameT" + i, S(CityBlockSurface.Wood), Mathf.Min(xOut, xIn), Mathf.Max(xOut, xIn), yWin0, yWin1, zW1 - 0.12f, zW1);
                        bool boarded = Rand(seed + i * 5) > 0.42f;
                        if (boarded)
                            Box(n + "_Board" + i, S(CityBlockSurface.Board), xGlass0, xGlass1, yWin0 + 0.06f, yWin1 - 0.06f,
                                z + 0.14f, zW1 - 0.14f, false);
                        else
                            Box(n + "_Glass" + i, S(CityBlockSurface.GlassBroken), xGlass0, xGlass1, yWin0 + 0.06f, yWin1 - 0.06f,
                                z + 0.14f, zW1 - 0.14f, false);
                    }

                    z = zW1;
                    i++;
                }

                if (z < z1)
                    Box(n + "_PierEnd", S(CityBlockSurface.BrickDark), xc - wall * 0.5f, xc + wall * 0.5f, y0, y1, z, z1);
            }

            private void Shopfront(string n, float x0, float x1, float zFront, float zBack, float h, bool faceNorth)
            {
                float zWall = faceNorth ? zFront : zBack;
                float zDepth0 = Mathf.Min(zFront, zBack);
                float zDepth1 = Mathf.Max(zFront, zBack);
                Box(n + "_SideW", S(CityBlockSurface.Brick), x0, x0 + 0.55f, 0f, h, zDepth0, zDepth1);
                Box(n + "_SideE", S(CityBlockSurface.BrickDark), x1 - 0.55f, x1, 0f, h, zDepth0, zDepth1);
                Box(n + "_Roof", S(CityBlockSurface.ConcreteDark), x0, x1, h, h + 0.4f, zDepth0 - 0.2f, zDepth1 + 0.2f);
                // Display window bay
                float mid = (x0 + x1) * 0.5f;
                Box(n + "_DoorPier", S(CityBlockSurface.Brick), mid - 0.35f, mid + 0.35f, 0f, 2.4f, zWall - 0.3f, zWall + 0.3f);
                Box(n + "_Lintel", S(CityBlockSurface.Concrete), x0 + 0.55f, x1 - 0.55f, 2.35f, 2.7f, zWall - 0.35f, zWall + 0.35f);
                Box(n + "_GlassL", S(CityBlockSurface.GlassBroken), x0 + 0.7f, mid - 0.45f, 0.4f, 2.3f, zWall - 0.12f, zWall + 0.12f, false);
                Box(n + "_GlassR", S(CityBlockSurface.GlassBroken), mid + 0.45f, x1 - 0.7f, 0.4f, 2.3f, zWall - 0.12f, zWall + 0.12f, false);
                Box(n + "_BoardPatch", S(CityBlockSurface.Board), mid + 0.6f, mid + 1.8f, 0.7f, 1.9f, zWall - 0.18f, zWall + 0.18f, false);
                Box(n + "_Awning", S(CityBlockSurface.Awning), x0 + 0.4f, x1 - 0.4f, 2.55f, 2.85f,
                    faceNorth ? zWall : zWall - 1.4f, faceNorth ? zWall + 1.4f : zWall);
                Box(n + "_Sign", S(CityBlockSurface.Rust), mid - 1.6f, mid + 1.6f, 3.0f, 3.7f, zWall - 0.2f, zWall + 0.2f);
                Box(n + "_Counter", S(CityBlockSurface.Wood), x0 + 1.2f, x1 - 1.2f, 0f, 1.05f,
                    faceNorth ? zWall + 0.8f : zWall - 1.6f, faceNorth ? zWall + 1.5f : zWall - 0.7f);
                Box(n + "_Shelf", S(CityBlockSurface.Wood), x0 + 0.8f, x0 + 1.1f, 0.4f, 2.0f, zDepth0 + 0.4f, zDepth1 - 0.4f);
            }

            #endregion

            #region Ground, perimeter, gates

            private void Ground()
            {
                G("Ground");
                Box("Ground", S(CityBlockSurface.Asphalt), -58f, 58f, -1.5f, 0f, -80f, 80f);
                // Distant city apron so skyline ruins read as grounded, not floating.
                Box("CityApron", S(CityBlockSurface.ConcreteDark), -200f, 200f, -2.4f, -0.05f, -200f, 200f);

                Paint("Plaza_Slab", S(CityBlockSurface.Cobble), -18f, 18f, -14f, 18f, 0.012f);
                Paint("WestStreet", S(CityBlockSurface.Asphalt), -46f, -22f, -52f, 52f, 0.01f);
                Paint("EastStreet", S(CityBlockSurface.Asphalt), 22f, 46f, -52f, 52f, 0.01f);
                Paint("MidAvenue", S(CityBlockSurface.Asphalt), -8f, 8f, -52f, -14f, 0.01f);
                Paint("MidAvenueN", S(CityBlockSurface.Asphalt), -8f, 8f, 18f, 52f, 0.01f);
                // Sidewalks + kerbs along the avenues (varied road edge).
                Paint("Walk_W", S(CityBlockSurface.Sidewalk), -48f, -46f, -52f, 52f, 0.03f);
                Paint("Walk_WE", S(CityBlockSurface.Sidewalk), -22f, -20f, -52f, 52f, 0.03f);
                Paint("Walk_E", S(CityBlockSurface.Sidewalk), 20f, 22f, -52f, 52f, 0.03f);
                Paint("Walk_EE", S(CityBlockSurface.Sidewalk), 46f, 48f, -52f, 52f, 0.03f);
                Paint("Walk_PlazaW", S(CityBlockSurface.Sidewalk), -20f, -18f, -14f, 18f, 0.028f);
                Paint("Walk_PlazaE", S(CityBlockSurface.Sidewalk), 18f, 20f, -14f, 18f, 0.028f);
                Box("Kerb_W1", S(CityBlockSurface.Kerb), -46.15f, -45.85f, 0f, 0.14f, -52f, 52f);
                Box("Kerb_W2", S(CityBlockSurface.Kerb), -22.15f, -21.85f, 0f, 0.14f, -52f, 52f);
                Box("Kerb_E1", S(CityBlockSurface.Kerb), 21.85f, 22.15f, 0f, 0.14f, -52f, 52f);
                Box("Kerb_E2", S(CityBlockSurface.Kerb), 45.85f, 46.15f, 0f, 0.14f, -52f, 52f);
                Paint("Yard_Slab_S", S(CityBlockSurface.ConcreteDark), -48f, 48f, -70f, -55.2f, 0.01f);
                Paint("Yard_Slab_N", S(CityBlockSurface.ConcreteDark), -48f, 48f, 55.2f, 70f, 0.01f);
                for (float z = -48f; z < 48f; z += 9f)
                {
                    Paint("WestDash" + z, S(CityBlockSurface.PaintWhite), -34.15f, -33.85f, z, z + 3.2f, 0.024f);
                    Paint("EastDash" + z, S(CityBlockSurface.PaintWhite), 33.85f, 34.15f, z, z + 3.2f, 0.024f);
                }

                Scorch("Scorch_Plaza", -6f, -6f, 9f);
                Scorch("Scorch_West", -30f, -8f, 7f);
                Scorch("Scorch_East", 28f, 6f, 8f);
                Scorch("Scorch_MidS", 4f, -32f, 6f);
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
                Box("Tenement_Mattress", S(CityBlockSurface.Board), -44.6f, -42.7f, 4.55f, 4.75f, -5.8f, -4.0f, false);
                Box("Tenement_Table", S(CityBlockSurface.Wood), -33f, -31.2f, 0f, 0.9f, 8f, 9.6f);
                Box("Tenement_Chair", S(CityBlockSurface.Wood), -31f, -30.3f, 0f, 0.95f, 8.2f, 9.0f);
                Box("Tenement_Shelf", S(CityBlockSurface.Board), -45.0f, -44.6f, 0.3f, 2.4f, 7.5f, 11.5f);
                Box("Tenement_Fridge", S(CityBlockSurface.Metal), -30.2f, -29.0f, 0f, 1.8f, -5.5f, -4.3f);
                Box("Tenement_Sink", S(CityBlockSurface.Metal), -45.0f, -43.5f, 0f, 0.95f, -1.5f, -0.3f);
                Box("Tenement_Cupboard", S(CityBlockSurface.Wood), -44.9f, -43.6f, 0f, 1.6f, 0.2f, 1.4f);
                Box("Tenement_Stove", S(CityBlockSurface.Rust), -42.8f, -41.4f, 0f, 1.05f, -1.4f, -0.2f);
                Box("Tenement_Couch", S(CityBlockSurface.Board), -36.5f, -33.5f, 0f, 0.75f, -5.8f, -4.2f);
                Box("Tenement_TV", S(CityBlockSurface.Metal), -35.8f, -34.2f, 0.75f, 1.35f, -5.9f, -5.7f);
                Box("Tenement_Poster", S(CityBlockSurface.Hazard), -37.55f, -37.45f, 1.2f, 2.4f, 7.2f, 8.6f, false);
                Box("Tenement_Radiator", S(CityBlockSurface.Rust), -29.5f, -28.9f, 0.2f, 0.85f, 6.5f, 9.5f);
                Rubble("Tenement_RubbleIn", -43.5f, 11.5f, 24, 3, 1.0f);
                Light("Tenement_LampG", new Vector3(-37f, 2.8f, 2f), Amber, 1.3f, 9f);
                Light("Tenement_LampU", new Vector3(-37f, 5.8f, 8f), Amber, 1.2f, 9f);
                // Distressed shopfronts on the west sidewalk only (carriageway stays clear at x ≈ -34).
                Shopfront("Shop_W1", -48f, -42f, -18f, -24f, 3.8f, true);
                Shopfront("Shop_W2", -48f, -42.5f, -30f, -36f, 3.4f, true);
                Car("West_Car", -36f, -42f, 12f, CityBlockSurface.Rust);
                Rubble("West_Rubble1", -42f, -16f, 21, 5, 2.0f);
                Rubble("West_Rubble2", -30f, 18f, 22, 4, 1.7f);
                Rubble("West_Rubble3", -44f, 6f, 23, 3, 1.4f);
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
                Box("Cinema_TicketDesk", S(CityBlockSurface.Wood), 29.5f, 33.5f, 0f, 1.15f, -1.2f, -0.3f);
                Box("Cinema_Popcorn", S(CityBlockSurface.Metal), 29.8f, 31.2f, 1.15f, 1.85f, -1.0f, -0.4f);
                Box("Cinema_Poster", S(CityBlockSurface.Hazard), 36.55f, 36.65f, 1.0f, 2.6f, -1.5f, 0.2f, false);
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
                Box("Flat_Chair", S(CityBlockSurface.Wood), 33.8f, 34.5f, 0f, 0.95f, 18.4f, 19.2f);
                Box("Flat_Bed", S(CityBlockSurface.Wood), 40f, 42.5f, 0f, 0.75f, 24f, 26.5f);
                Box("Flat_Wardrobe", S(CityBlockSurface.Wood), 42.8f, 43.7f, 0f, 2.4f, 17.2f, 19.5f);
                Box("Flat_Crate", S(CityBlockSurface.Crate), 31.2f, 32.6f, 0f, 1.2f, 25.5f, 26.9f);
                Box("Flat_TV", S(CityBlockSurface.Metal), 31.4f, 33.2f, 0.9f, 1.55f, 19.6f, 19.85f);
                Light("Flat_Lamp", new Vector3(37f, 2.6f, 22f), Amber, 1.2f, 8f);

                Shopfront("Shop_E1", 42f, 48f, -18f, -24f, 3.5f, false);
                Car("East_Car", 24f, -28f, -18f, CityBlockSurface.Rust);
                Car("East_Bus", 42f, -40f, 95f, CityBlockSurface.Metal);
                Rubble("East_Rubble1", 24f, -16f, 31, 5, 1.9f);
                Rubble("East_Rubble2", 46f, 8f, 32, 4, 1.6f);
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
                Rubble("Rubble_S1", -12f, -40f, 71, 6, 2.2f);
                Rubble("Rubble_S2", 10f, -38f, 72, 5, 2.0f);
                Rubble("Rubble_M1", -18f, 16f, 73, 4, 1.8f);
                Rubble("Rubble_M2", 18f, 14f, 74, 4, 1.8f);
                Rubble("Rubble_N1", -10f, 48f, 75, 5, 1.8f);
                Rubble("Rubble_N2", 12f, 48f, 76, 5, 1.8f);
                Rubble("Rubble_SiteA", -26f, 34f, 77, 4, 1.6f);
                Rubble("Rubble_SiteB", 26f, 34f, 78, 4, 1.6f);
                Piece("Fallen_Sign", S(CityBlockSurface.Metal), new Vector3(8f, 0.4f, -22f), new Vector3(0.2f, 3.5f, 2.2f), new Vector3(90f, 35f, 0f), false);
                Piece("Fallen_Pole", S(CityBlockSurface.Metal), new Vector3(-8f, 0.35f, 20f), new Vector3(0.25f, 6f, 0.25f), new Vector3(90f, -40f, 0f), false, true);
                Piece("Fallen_Beam", S(CityBlockSurface.Wood), new Vector3(-16f, 0.4f, 8f), new Vector3(0.35f, 5.5f, 0.35f), new Vector3(90f, 55f, 0f), false);
                Box("Sandbag_Mid", S(CityBlockSurface.Rubble), -3f, 3f, 0f, 0.85f, -16.5f, -15.5f);
            }

            private void Skyline()
            {
                G("Skyline");
                // Mid-ring ruins immediately outside the perimeter wall (never inside the yards).
                for (int i = 0; i < 20; i++)
                {
                    int side = i % 4;
                    float u = (i / 4) / 5f;
                    float along = Mathf.Lerp(-72f, 72f, u);
                    float off = 78f + Rand(i * 11) * 10f;
                    float x, z;
                    switch (side)
                    {
                        case 0: x = -off; z = along; break;
                        case 1: x = off; z = along; break;
                        case 2: x = along; z = -off; break;
                        default: x = along; z = off; break;
                    }

                    float w = 7f + Rand(i * 11 + 1) * 9f;
                    float d = 7f + Rand(i * 11 + 2) * 9f;
                    float h = 16f + Rand(i * 11 + 3) * 24f;
                    // Base taller than the perimeter wall (~9–14 m) so aerials read continuous grounded mass.
                    float baseH = 10f + Rand(i * 11 + 5) * 4f;
                    Box("NearRuinPad_" + i, S(CityBlockSurface.Asphalt), x - w * 0.7f, x + w * 0.7f, -0.05f, 0.5f,
                        z - d * 0.7f, z + d * 0.7f, false).Flat = true;
                    Box("NearRuinBase_" + i, S(CityBlockSurface.ConcreteDark), x - w * 0.55f, x + w * 0.55f, 0.5f, baseH,
                        z - d * 0.55f, z + d * 0.55f, false).Flat = true;
                    Piece("NearRuin_" + i, S(CityBlockSurface.Skyline), new Vector3(x, baseH + h * 0.5f, z), new Vector3(w, h, d),
                        new Vector3(0f, Rand(i) * 40f, (Rand(i * 11 + 4) - 0.5f) * 6f), false).Flat = true;
                }

                for (int i = 0; i < 36; i++)
                {
                    float t = i / 36f * 4f;
                    int side = Mathf.FloorToInt(t);
                    float u = t - side;
                    float along = Mathf.Lerp(-140f, 140f, u);
                    float off = 70f + Rand(i * 5) * 40f;
                    float x, z;
                    switch (side)
                    {
                        case 0: x = -off - 8f; z = along; break;
                        case 1: x = off + 8f; z = along; break;
                        case 2: x = along; z = -off - 16f; break;
                        default: x = along; z = off + 16f; break;
                    }

                    float w = 8f + Rand(i * 5 + 1) * 14f;
                    float d = 8f + Rand(i * 5 + 2) * 12f;
                    float h = 18f + Rand(i * 5 + 3) * 55f;
                    float lean = (Rand(i * 5 + 4) - 0.5f) * 8f;
                    float baseH = 3.5f + Rand(i * 5 + 8) * 4f;
                    Box("RuinPodium_" + i, S(CityBlockSurface.Asphalt), x - w * 0.75f, x + w * 0.75f, -0.05f, 0.55f,
                        z - d * 0.75f, z + d * 0.75f, false).Flat = true;
                    Box("RuinBase_" + i, S(CityBlockSurface.ConcreteDark), x - w * 0.58f, x + w * 0.58f, 0.55f, baseH,
                        z - d * 0.58f, z + d * 0.58f, false).Flat = true;
                    Piece("Ruin_" + i, S(CityBlockSurface.Skyline), new Vector3(x, baseH + h * 0.5f, z), new Vector3(w, h, d),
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
