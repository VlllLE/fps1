using FpsMaps.EditorTools;
using UnityEditor;
using UnityEngine;

namespace FpsMaps.CityBlock.EditorTools
{
    /// <summary>Procedural asphalt / brick / plaster textures and overcast city sky for City Block.</summary>
    public static class CityBlockMapAssets
    {
        public const string TextureDir = CityBlockLayout.RootFolder + "/Textures";
        public const string MaterialDir = CityBlockLayout.RootFolder + "/Materials";

        private static readonly MapAssetKit Kit = new MapAssetKit(
            CityBlockLayout.RootFolder,
            CityBlockLayout.RootFolder + "/Shaders/CityBlockWorldTiled.shader",
            "CityBlock/WorldTiled");

        public static Material Skybox { get; private set; }

        public static Material For(CityBlockSurface surface)
        {
            return Kit.For((int)surface, surface.ToString());
        }

        private static Material BuildSky()
        {
            const string path = MaterialDir + "/Mat_Skybox_CityBlock.mat";
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(CityBlockLayout.RootFolder + "/Shaders/CityBlockSky.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.SetColor("_Top", new Color(0.28f, 0.34f, 0.42f));
            mat.SetColor("_Mid", new Color(0.48f, 0.52f, 0.58f));
            mat.SetColor("_Horizon", new Color(0.62f, 0.58f, 0.52f));
            mat.SetColor("_Bottom", new Color(0.35f, 0.32f, 0.28f));
            mat.SetColor("_SunColor", new Color(1f, 0.85f, 0.65f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void EnsureAll()
        {
            MapAssetKit k = Kit;
            k.Begin();

            Texture2D asphalt = k.WriteTexture("Asphalt", MakeAsphalt);
            Texture2D cobble = k.WriteTexture("Cobble", MakeCobble);
            Texture2D sidewalk = k.WriteTexture("Sidewalk", MakeSidewalk);
            Texture2D kerb = k.WriteTexture("Kerb", MakeKerb);
            Texture2D concrete = k.WriteTexture("Concrete", MapAssetKit.MakeConcrete);
            Texture2D brick = k.WriteTexture("Brick", MakeBrick);
            Texture2D plaster = k.WriteTexture("Plaster", MakePlaster);
            Texture2D rubble = k.WriteTexture("Rubble", MakeRubble);
            Texture2D scorch = k.WriteTexture("Scorch", MakeScorch);
            Texture2D metal = k.WriteTexture("Metal", MakeMetal);
            Texture2D wood = k.WriteTexture("Wood", MakeWood);
            Texture2D board = k.WriteTexture("Board", MakeBoard);
            Texture2D awning = k.WriteTexture("Awning", MakeAwning);
            Texture2D crate = k.WriteTexture("Crate", MapAssetKit.MakeCrate);
            Texture2D hazard = k.WriteTexture("Hazard", MapAssetKit.MakeHazard);
            Texture2D skyline = k.WriteTexture("Skyline", MakeSkyline);
            Texture2D glass = k.WriteTexture("Glass", MakeGlass);
            Texture2D white = k.WriteTexture("White", MapAssetKit.MakeWhite);

            k.Add((int)CityBlockSurface.Asphalt, "Asphalt", asphalt, null, new Color(0.38f, 0.38f, 0.4f), Color.black, 6f, 0.1f, 0f);
            k.Add((int)CityBlockSurface.Cobble, "Cobble", cobble, null, new Color(0.58f, 0.54f, 0.48f), Color.black, 2.8f, 0.08f, 0f);
            k.Add((int)CityBlockSurface.Sidewalk, "Sidewalk", sidewalk, null, new Color(0.62f, 0.62f, 0.6f), Color.black, 2.2f, 0.1f, 0f);
            k.Add((int)CityBlockSurface.Kerb, "Kerb", kerb, null, new Color(0.72f, 0.7f, 0.66f), Color.black, 1.2f, 0.15f, 0f);
            k.Add((int)CityBlockSurface.Concrete, "Concrete", concrete, null, new Color(0.72f, 0.72f, 0.7f), Color.black, 3f, 0.08f, 0f);
            k.Add((int)CityBlockSurface.ConcreteDark, "ConcreteDark", concrete, null, new Color(0.4f, 0.4f, 0.42f), Color.black, 3f, 0.08f, 0f);
            k.Add((int)CityBlockSurface.Brick, "Brick", brick, null, new Color(0.62f, 0.36f, 0.28f), Color.black, 2.4f, 0.06f, 0f);
            k.Add((int)CityBlockSurface.BrickDark, "BrickDark", brick, null, new Color(0.38f, 0.24f, 0.2f), Color.black, 2.4f, 0.06f, 0f);
            k.Add((int)CityBlockSurface.Plaster, "Plaster", plaster, null, new Color(0.78f, 0.74f, 0.66f), Color.black, 3f, 0.05f, 0f);
            k.Add((int)CityBlockSurface.PlasterBurnt, "PlasterBurnt", plaster, null, new Color(0.42f, 0.34f, 0.28f), Color.black, 3f, 0.05f, 0f);
            k.Add((int)CityBlockSurface.Rubble, "Rubble", rubble, null, new Color(0.58f, 0.54f, 0.48f), Color.black, 2.2f, 0.05f, 0f);
            k.Add((int)CityBlockSurface.Scorch, "Scorch", scorch, null, new Color(0.18f, 0.16f, 0.14f), Color.black, 4f, 0.05f, 0f);
            k.Add((int)CityBlockSurface.Metal, "Metal", metal, null, new Color(0.55f, 0.56f, 0.58f), Color.black, 2.5f, 0.4f, 0.55f);
            k.Add((int)CityBlockSurface.Rust, "Rust", metal, null, new Color(0.55f, 0.3f, 0.18f), Color.black, 2.4f, 0.3f, 0.4f);
            k.Add((int)CityBlockSurface.Wood, "Wood", wood, null, new Color(0.55f, 0.42f, 0.3f), Color.black, 2f, 0.1f, 0f);
            k.Add((int)CityBlockSurface.Board, "Board", board, null, new Color(0.48f, 0.38f, 0.26f), Color.black, 1.6f, 0.08f, 0f);
            k.Add((int)CityBlockSurface.Awning, "Awning", awning, null, new Color(0.55f, 0.12f, 0.12f), Color.black, 1.5f, 0.2f, 0f);
            k.Add((int)CityBlockSurface.Crate, "Crate", crate, null, new Color(0.7f, 0.58f, 0.4f), Color.black, 1.2f, 0.1f, 0f);
            k.Add((int)CityBlockSurface.Glass, "Glass", glass, null, new Color(0.55f, 0.7f, 0.78f), Color.black, 1f, 0.85f, 0.05f);
            k.Add((int)CityBlockSurface.GlassBroken, "GlassBroken", glass, null, new Color(0.35f, 0.42f, 0.48f), Color.black, 1f, 0.55f, 0.05f);
            k.Add((int)CityBlockSurface.Hazard, "Hazard", hazard, null, Color.white, Color.black, 1f, 0.15f, 0f);
            k.Add((int)CityBlockSurface.Lamp, "Lamp", white, white, new Color(0.2f, 0.16f, 0.1f), new Color(1f, 0.7f, 0.35f) * 2.2f, 1f, 0.3f, 0f);
            k.Add((int)CityBlockSurface.Skyline, "Skyline", skyline, null, new Color(0.32f, 0.34f, 0.38f), Color.black, 18f, 0.04f, 0f);
            k.Add((int)CityBlockSurface.Explosive, "Explosive", white, null, new Color(0.82f, 0.1f, 0.07f), Color.black, 1f, 0.45f, 0.35f);
            k.Add((int)CityBlockSurface.Beacon, "Beacon", white, white, new Color(1f, 0.78f, 0.2f), new Color(1f, 0.7f, 0.12f) * 2.6f, 1f, 0.3f, 0f);
            k.Add((int)CityBlockSurface.PaintWhite, "PaintWhite", white, null, new Color(0.82f, 0.8f, 0.76f), Color.black, 4f, 0.2f, 0f);
            k.Add((int)CityBlockSurface.PaintAttack, "PaintAttack", white, null, new Color(0.95f, 0.5f, 0.12f), Color.black, 4f, 0.2f, 0f);
            k.Add((int)CityBlockSurface.PaintDefend, "PaintDefend", white, null, new Color(0.18f, 0.5f, 0.9f), Color.black, 4f, 0.2f, 0f);
            k.Add((int)CityBlockSurface.PaintPlant, "PaintPlant", white, null, new Color(0.95f, 0.82f, 0.15f), Color.black, 4f, 0.2f, 0f);

            Skybox = BuildSky();
            AssetDatabase.SaveAssets();
        }

        private static Color MakeAsphalt(float u, float v)
        {
            // Fine grit + rare straight seams. Avoid noise-isosurface cracks (those read as squiggles).
            float g = 0.30f + (MapAssetKit.Pixel(u, v, 301) - 0.5f) * 0.06f;
            g += (MapAssetKit.Pixel(u * 0.5f, v * 0.5f, 305) - 0.5f) * 0.04f;
            float seamU = Mathf.Abs((u * 4f) % 1f - 0.5f);
            float seamV = Mathf.Abs((v * 3f) % 1f - 0.5f);
            if (seamU > 0.492f || seamV > 0.494f)
                g *= 0.72f;
            if (MapAssetKit.Pixel(u, v, 309) > 0.992f)
                g += 0.1f;
            return MapAssetKit.Grey(Mathf.Clamp01(g));
        }

        private static Color MakeCobble(float u, float v)
        {
            // Rectangular pavers with mortar joints (not sin-wave cells).
            float px = u * 7f;
            float py = v * 7f;
            int ix = Mathf.FloorToInt(px);
            int iy = Mathf.FloorToInt(py);
            float cx = Mathf.Abs((px % 1f) - 0.5f);
            float cy = Mathf.Abs((py % 1f) - 0.5f);
            bool mortar = cx > 0.44f || cy > 0.44f;
            float chip = MapAssetKit.Hash(ix, iy, 321);
            float g = mortar ? 0.34f : 0.48f + (chip - 0.5f) * 0.16f;
            if (!mortar && chip > 0.82f)
                g *= 0.78f; // cracked / missing paver
            g += (MapAssetKit.Pixel(u, v, 325) - 0.5f) * 0.04f;
            return MapAssetKit.Grey(Mathf.Clamp01(g));
        }

        private static Color MakeSidewalk(float u, float v)
        {
            float px = u * 5f;
            float py = v * 5f;
            float cx = Mathf.Abs((px % 1f) - 0.5f);
            float cy = Mathf.Abs((py % 1f) - 0.5f);
            bool joint = cx > 0.46f || cy > 0.46f;
            float g = joint ? 0.4f : 0.62f + (MapAssetKit.Fbm(u, v, 3, 331) - 0.5f) * 0.08f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeKerb(float u, float v)
        {
            float g = 0.7f + (MapAssetKit.Fbm(u, v, 2, 341) - 0.5f) * 0.1f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeBrick(float u, float v)
        {
            float row = Mathf.Floor(v * 14f);
            float offset = (row % 2f) * 0.5f;
            float bx = Mathf.Abs(((u * 10f + offset) % 1f) - 0.5f);
            float by = Mathf.Abs((v * 14f % 1f) - 0.5f);
            float mortar = (bx > 0.42f || by > 0.42f) ? 0.35f : 0.7f;
            float g = mortar + (MapAssetKit.Fbm(u, v, 3, 351) - 0.5f) * 0.12f;
            // Occasional soot / missing brick.
            if (MapAssetKit.Noise(u, v, 4, 355) > 0.88f)
                g *= 0.55f;
            return new Color(g * 1.05f, g * 0.7f, g * 0.55f);
        }

        private static Color MakePlaster(float u, float v)
        {
            float g = 0.72f + (MapAssetKit.Fbm(u, v, 5, 361) - 0.5f) * 0.18f;
            if (MapAssetKit.Noise(u, v, 4, 365) > 0.8f)
                g *= 0.7f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeRubble(float u, float v)
        {
            float g = 0.4f + MapAssetKit.Fbm(u, v, 6, 371) * 0.35f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeScorch(float u, float v)
        {
            float r = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
            float g = Mathf.Lerp(0.08f, 0.35f, Mathf.Clamp01(r * 2.2f));
            g += (MapAssetKit.Fbm(u, v, 4, 375) - 0.5f) * 0.08f;
            return MapAssetKit.Grey(Mathf.Clamp01(g));
        }

        private static Color MakeMetal(float u, float v)
        {
            float g = 0.45f + MapAssetKit.Fbm(u, v, 4, 381) * 0.2f;
            float scratch = Mathf.Abs(MapAssetKit.Noise(u * 2f, v, 6, 385) - 0.5f);
            if (scratch < 0.02f)
                g += 0.2f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeWood(float u, float v)
        {
            // Straight plank strips — no sine-wave grain (reads as squiggles when tiled).
            float plank = Mathf.Floor(u * 5f);
            float g = 0.48f + (MapAssetKit.Hash((int)plank, 0, 381) - 0.5f) * 0.12f;
            g += (MapAssetKit.Pixel(u, v, 383) - 0.5f) * 0.05f;
            if (Mathf.Abs((u * 5f % 1f) - 0.5f) > 0.46f)
                g *= 0.65f;
            return new Color(g * 1.05f, g * 0.82f, g * 0.55f);
        }

        private static Color MakeBoard(float u, float v)
        {
            float plank = Mathf.Floor(u * 6f);
            float g = 0.42f + (MapAssetKit.Hash((int)plank, 0, 391) - 0.5f) * 0.14f;
            g += (MapAssetKit.Pixel(u, v, 393) - 0.5f) * 0.06f;
            if (Mathf.Abs((u * 6f % 1f) - 0.5f) > 0.46f)
                g *= 0.7f;
            return new Color(g * 1.05f, g * 0.85f, g * 0.55f);
        }

        private static Color MakeAwning(float u, float v)
        {
            float stripe = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 8f));
            float g = 0.35f + stripe * 0.35f;
            return new Color(0.55f + g * 0.2f, 0.12f + g * 0.05f, 0.12f);
        }

        private static Color MakeGlass(float u, float v)
        {
            float g = 0.55f + MapAssetKit.Fbm(u, v, 2, 401) * 0.1f;
            // Crack lines for broken panes.
            float c1 = Mathf.Abs(u - v);
            float c2 = Mathf.Abs(u + v - 1f);
            if (c1 < 0.015f || c2 < 0.012f)
                g *= 0.35f;
            return new Color(g * 0.85f, g * 0.95f, g * 1.05f);
        }

        private static Color MakeSkyline(float u, float v)
        {
            float win = (Mathf.Sin(u * 40f) * Mathf.Sin(v * 28f) > 0.55f) ? 0.55f : 0.28f;
            float g = win + (MapAssetKit.Fbm(u, v, 3, 411) - 0.5f) * 0.08f;
            return MapAssetKit.Grey(g);
        }
    }
}
