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
            Texture2D concrete = k.WriteTexture("Concrete", MapAssetKit.MakeConcrete);
            Texture2D brick = k.WriteTexture("Brick", MakeBrick);
            Texture2D plaster = k.WriteTexture("Plaster", MakePlaster);
            Texture2D rubble = k.WriteTexture("Rubble", MakeRubble);
            Texture2D metal = k.WriteTexture("Metal", MakeMetal);
            Texture2D wood = k.WriteTexture("Wood", MapAssetKit.MakeWood);
            Texture2D crate = k.WriteTexture("Crate", MapAssetKit.MakeCrate);
            Texture2D hazard = k.WriteTexture("Hazard", MapAssetKit.MakeHazard);
            Texture2D skyline = k.WriteTexture("Skyline", MakeSkyline);
            Texture2D white = k.WriteTexture("White", MapAssetKit.MakeWhite);

            k.Add((int)CityBlockSurface.Asphalt, "Asphalt", asphalt, null, new Color(0.42f, 0.42f, 0.44f), Color.black, 5f, 0.12f, 0f);
            k.Add((int)CityBlockSurface.Cobble, "Cobble", cobble, null, new Color(0.62f, 0.58f, 0.52f), Color.black, 3.5f, 0.08f, 0f);
            k.Add((int)CityBlockSurface.Concrete, "Concrete", concrete, null, new Color(0.72f, 0.72f, 0.7f), Color.black, 3f, 0.08f, 0f);
            k.Add((int)CityBlockSurface.ConcreteDark, "ConcreteDark", concrete, null, new Color(0.4f, 0.4f, 0.42f), Color.black, 3f, 0.08f, 0f);
            k.Add((int)CityBlockSurface.Brick, "Brick", brick, null, new Color(0.62f, 0.36f, 0.28f), Color.black, 2.4f, 0.06f, 0f);
            k.Add((int)CityBlockSurface.BrickDark, "BrickDark", brick, null, new Color(0.38f, 0.24f, 0.2f), Color.black, 2.4f, 0.06f, 0f);
            k.Add((int)CityBlockSurface.Plaster, "Plaster", plaster, null, new Color(0.78f, 0.74f, 0.66f), Color.black, 3f, 0.05f, 0f);
            k.Add((int)CityBlockSurface.PlasterBurnt, "PlasterBurnt", plaster, null, new Color(0.42f, 0.34f, 0.28f), Color.black, 3f, 0.05f, 0f);
            k.Add((int)CityBlockSurface.Rubble, "Rubble", rubble, null, new Color(0.58f, 0.54f, 0.48f), Color.black, 2.2f, 0.05f, 0f);
            k.Add((int)CityBlockSurface.Metal, "Metal", metal, null, new Color(0.55f, 0.56f, 0.58f), Color.black, 2.5f, 0.4f, 0.55f);
            k.Add((int)CityBlockSurface.Rust, "Rust", metal, null, new Color(0.55f, 0.3f, 0.18f), Color.black, 2.4f, 0.3f, 0.4f);
            k.Add((int)CityBlockSurface.Wood, "Wood", wood, null, new Color(0.55f, 0.42f, 0.3f), Color.black, 2f, 0.1f, 0f);
            k.Add((int)CityBlockSurface.Crate, "Crate", crate, null, new Color(0.7f, 0.58f, 0.4f), Color.black, 1.2f, 0.1f, 0f);
            k.Add((int)CityBlockSurface.Glass, "Glass", white, null, new Color(0.45f, 0.55f, 0.6f), Color.black, 1f, 0.85f, 0.1f);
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
            float g = 0.22f + MapAssetKit.Fbm(u, v, 8, 301) * 0.12f;
            if (MapAssetKit.Pixel(u, v, 4) > 0.97f)
                g += 0.12f;
            float crack = Mathf.Abs(MapAssetKit.Noise(u, v, 5, 311) - 0.5f);
            if (crack < 0.016f)
                g *= 0.5f;
            return MapAssetKit.Grey(g * 1.6f);
        }

        private static Color MakeCobble(float u, float v)
        {
            float cell = Mathf.Abs(Mathf.Sin(u * 18f) * Mathf.Sin(v * 18f));
            float g = 0.45f + cell * 0.18f + (MapAssetKit.Fbm(u, v, 4, 321) - 0.5f) * 0.15f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeBrick(float u, float v)
        {
            float row = Mathf.Floor(v * 14f);
            float offset = (row % 2f) * 0.5f;
            float bx = Mathf.Abs(((u * 10f + offset) % 1f) - 0.5f);
            float by = Mathf.Abs((v * 14f % 1f) - 0.5f);
            float mortar = (bx > 0.42f || by > 0.42f) ? 0.35f : 0.7f;
            float g = mortar + (MapAssetKit.Fbm(u, v, 3, 331) - 0.5f) * 0.12f;
            return new Color(g * 1.05f, g * 0.7f, g * 0.55f);
        }

        private static Color MakePlaster(float u, float v)
        {
            float g = 0.72f + (MapAssetKit.Fbm(u, v, 5, 341) - 0.5f) * 0.18f;
            if (MapAssetKit.Noise(u, v, 4, 351) > 0.82f)
                g *= 0.75f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeRubble(float u, float v)
        {
            float g = 0.4f + MapAssetKit.Fbm(u, v, 6, 361) * 0.35f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeMetal(float u, float v)
        {
            float g = 0.45f + MapAssetKit.Fbm(u, v, 4, 371) * 0.2f;
            float scratch = Mathf.Abs(MapAssetKit.Noise(u * 2f, v, 6, 381) - 0.5f);
            if (scratch < 0.02f)
                g += 0.2f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeSkyline(float u, float v)
        {
            float win = (Mathf.Sin(u * 40f) * Mathf.Sin(v * 28f) > 0.55f) ? 0.55f : 0.28f;
            float g = win + (MapAssetKit.Fbm(u, v, 3, 391) - 0.5f) * 0.08f;
            return MapAssetKit.Grey(g);
        }
    }
}
