using FpsMaps.EditorTools;
using UnityEditor;
using UnityEngine;

namespace FpsMaps.Wasteland.EditorTools
{
    /// <summary>Generates the procedural blast-zone textures, world-tiled materials and orange-brown sky of the Wasteland map.</summary>
    public static class WastelandMapAssets
    {
        public const string TextureDir = WastelandLayout.RootFolder + "/Textures";
        public const string MaterialDir = WastelandLayout.RootFolder + "/Materials";

        private static readonly MapAssetKit Kit = new MapAssetKit(WastelandLayout.RootFolder, WastelandLayout.RootFolder + "/Shaders/WastelandWorldTiled.shader", "Wasteland/WorldTiled");

        public static Material Skybox { get; private set; }

        public static Material For(WastelandSurface surface)
        {
            return Kit.For((int)surface, surface.ToString());
        }

        private static Material BuildSky()
        {
            const string path = MaterialDir + "/Mat_Skybox_Wasteland.mat";
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(WastelandLayout.RootFolder + "/Shaders/WastelandSky.shader");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.SetColor("_Top", new Color(0.36f, 0.2f, 0.12f));
            mat.SetColor("_Mid", new Color(0.66f, 0.38f, 0.2f));
            mat.SetColor("_Horizon", new Color(0.78f, 0.5f, 0.28f));
            mat.SetColor("_Bottom", new Color(0.5f, 0.32f, 0.18f));
            mat.SetColor("_SunColor", new Color(1f, 0.72f, 0.4f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void EnsureAll()
        {
            MapAssetKit k = Kit;
            k.Begin();

            Texture2D sand = k.WriteTexture("Sand", MakeSand);
            Texture2D rock = k.WriteTexture("Rock", MakeRock);
            Texture2D concrete = k.WriteTexture("Concrete", MapAssetKit.MakeConcrete);
            Texture2D asphalt = k.WriteTexture("Asphalt", MakeAsphalt);
            Texture2D rubble = k.WriteTexture("Rubble", MakeRubble);
            Texture2D rust = k.WriteTexture("RustMetal", MakeRust);
            Texture2D wood = k.WriteTexture("Wood", MapAssetKit.MakeWood);
            Texture2D crate = k.WriteTexture("Crate", MapAssetKit.MakeCrate);
            Texture2D hazard = k.WriteTexture("Hazard", MapAssetKit.MakeHazard);
            Texture2D skyline = k.WriteTexture("Skyline", MakeSkyline);
            Texture2D glow = k.WriteTexture("Glow", MakeGlow);
            Texture2D glowEmission = k.WriteTexture("Glow_Emission", MakeGlowEmission);
            Texture2D sandbag = k.WriteTexture("Sandbag", MakeSandbag);
            Texture2D white = k.WriteTexture("White", MapAssetKit.MakeWhite);

            k.Add((int)WastelandSurface.Sand, "Sand", sand, null, new Color(0.88f, 0.66f, 0.42f), Color.black, 7f, 0.04f, 0f);
            k.Add((int)WastelandSurface.SandDark, "SandDark", sand, null, new Color(0.34f, 0.24f, 0.16f), Color.black, 5f, 0.05f, 0f);
            k.Add((int)WastelandSurface.Rock, "Rock", rock, null, new Color(0.72f, 0.5f, 0.36f), Color.black, 6f, 0.05f, 0f);
            k.Add((int)WastelandSurface.Concrete, "Concrete", concrete, null, new Color(0.82f, 0.72f, 0.6f), Color.black, 3f, 0.08f, 0f);
            k.Add((int)WastelandSurface.ConcreteDark, "ConcreteDark", concrete, null, new Color(0.5f, 0.43f, 0.38f), Color.black, 3f, 0.08f, 0f);
            k.Add((int)WastelandSurface.Asphalt, "Asphalt", asphalt, null, new Color(0.7f, 0.64f, 0.6f), Color.black, 4f, 0.12f, 0f);
            k.Add((int)WastelandSurface.Rubble, "Rubble", rubble, null, new Color(0.78f, 0.66f, 0.54f), Color.black, 2.2f, 0.05f, 0f);
            k.Add((int)WastelandSurface.RustRed, "RustRed", rust, null, new Color(0.7f, 0.3f, 0.2f), Color.black, 2.4f, 0.3f, 0.45f);
            k.Add((int)WastelandSurface.RustBlue, "RustBlue", rust, null, new Color(0.34f, 0.46f, 0.58f), Color.black, 2.4f, 0.3f, 0.45f);
            k.Add((int)WastelandSurface.RustYellow, "RustYellow", rust, null, new Color(0.82f, 0.64f, 0.22f), Color.black, 2.4f, 0.3f, 0.45f);
            k.Add((int)WastelandSurface.RustGrey, "RustGrey", rust, null, new Color(0.56f, 0.5f, 0.46f), Color.black, 2.4f, 0.35f, 0.5f);
            k.Add((int)WastelandSurface.RustGreen, "RustGreen", rust, null, new Color(0.36f, 0.46f, 0.3f), Color.black, 2.4f, 0.3f, 0.45f);
            k.Add((int)WastelandSurface.Wood, "Wood", wood, null, new Color(0.7f, 0.55f, 0.4f), Color.black, 2f, 0.1f, 0f);
            k.Add((int)WastelandSurface.Crate, "Crate", crate, null, new Color(0.8f, 0.64f, 0.46f), Color.black, 1.2f, 0.1f, 0f);
            k.Add((int)WastelandSurface.Hazard, "Hazard", hazard, null, Color.white, Color.black, 1f, 0.15f, 0f);
            k.Add((int)WastelandSurface.Skyline, "Skyline", skyline, null, new Color(0.38f, 0.27f, 0.22f), Color.black, 16f, 0.05f, 0f);
            k.Add((int)WastelandSurface.Glow, "Glow", glow, glowEmission, new Color(0.3f, 0.6f, 0.25f), new Color(0.35f, 1f, 0.25f) * 2.2f, 4f, 0.7f, 0f);
            k.Add((int)WastelandSurface.Lamp, "Lamp", white, white, new Color(0.25f, 0.2f, 0.15f), new Color(1f, 0.6f, 0.25f) * 2.4f, 1f, 0.3f, 0f);
            k.Add((int)WastelandSurface.Tire, "Tire", white, null, new Color(0.08f, 0.07f, 0.07f), Color.black, 1f, 0.2f, 0f);
            k.Add((int)WastelandSurface.Sandbag, "Sandbag", sandbag, null, new Color(0.78f, 0.66f, 0.46f), Color.black, 1.2f, 0.04f, 0f);

            k.Add((int)WastelandSurface.Explosive, "Explosive", white, null, new Color(0.82f, 0.1f, 0.07f), Color.black, 1f, 0.45f, 0.35f);
            k.Add((int)WastelandSurface.Beacon, "Beacon", white, white, new Color(1f, 0.78f, 0.2f), new Color(1f, 0.7f, 0.12f) * 2.6f, 1f, 0.3f, 0f);
            k.Add((int)WastelandSurface.PaintWhite, "PaintWhite", white, null, new Color(0.8f, 0.78f, 0.72f), Color.black, 4f, 0.2f, 0f);
            k.Add((int)WastelandSurface.PaintAttack, "PaintAttack", white, null, new Color(0.95f, 0.5f, 0.12f), Color.black, 4f, 0.2f, 0f);
            k.Add((int)WastelandSurface.PaintDefend, "PaintDefend", white, null, new Color(0.18f, 0.5f, 0.9f), Color.black, 4f, 0.2f, 0f);
            k.Add((int)WastelandSurface.PaintPlant, "PaintPlant", white, null, new Color(0.95f, 0.82f, 0.15f), Color.black, 4f, 0.2f, 0f);

            Skybox = BuildSky();
            AssetDatabase.SaveAssets();
        }

        private static Color MakeSand(float u, float v)
        {
            float ripple = 0.5f + 0.5f * Mathf.Sin((v * 6f + MapAssetKit.Noise(u, v, 4, 201) * 2.5f) * Mathf.PI * 2f);
            float g = 0.68f + ripple * 0.1f + (MapAssetKit.Fbm(u, v, 6, 211) - 0.5f) * 0.22f + (MapAssetKit.Pixel(u, v, 9) - 0.5f) * 0.08f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeRock(float u, float v)
        {
            float strata = 0.5f + 0.5f * Mathf.Sin((v * 9f + MapAssetKit.Noise(u, v, 3, 221) * 3f) * Mathf.PI * 2f);
            float g = 0.55f + strata * 0.2f + (MapAssetKit.Fbm(u, v, 5, 231) - 0.5f) * 0.3f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeAsphalt(float u, float v)
        {
            float g = 0.2f + MapAssetKit.Fbm(u, v, 8, 241) * 0.12f;
            if (MapAssetKit.Pixel(u, v, 3) > 0.96f)
                g += 0.15f;
            float crack = Mathf.Abs(MapAssetKit.Noise(u, v, 5, 251) - 0.5f);
            if (crack < 0.018f)
                g *= 0.45f;
            return MapAssetKit.Grey(g * 1.7f);
        }

        private static Color MakeRubble(float u, float v)
        {
            float g = 0.62f + (MapAssetKit.Fbm(u, v, 7, 261) - 0.5f) * 0.4f + (MapAssetKit.Pixel(u, v, 15) - 0.5f) * 0.2f;
            if (MapAssetKit.Noise(u, v, 9, 271) > 0.72f)
                g *= 0.6f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeRust(float u, float v)
        {
            float ridge = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f * 6f);
            float g = 0.62f + ridge * 0.14f + (MapAssetKit.Fbm(u, v, 4, 281) - 0.5f) * 0.2f;
            float patch = MapAssetKit.Fbm(u, v, 5, 291);
            if (patch > 0.55f)
                g *= Mathf.Lerp(1f, 0.5f, Mathf.Clamp01((patch - 0.55f) * 4f));
            float streak = MapAssetKit.Noise(u * 8f, v * 0.3f, 8, 301);
            g *= Mathf.Lerp(1f, 0.7f, Mathf.Clamp01((streak - 0.55f) * 2.5f));
            return MapAssetKit.Grey(g);
        }

        private static Color MakeSkyline(float u, float v)
        {
            float g = 0.7f + (MapAssetKit.Fbm(u, v, 5, 311) - 0.5f) * 0.3f;
            float cx = Mathf.Repeat(u * 8f, 1f);
            float cy = Mathf.Repeat(v * 12f, 1f);
            if (cx > 0.2f && cx < 0.75f && cy > 0.25f && cy < 0.8f && MapAssetKit.Hash(Mathf.FloorToInt(u * 8f), Mathf.FloorToInt(v * 12f), 7) > 0.35f)
                g *= 0.28f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeGlow(float u, float v)
        {
            float g = 0.45f + MapAssetKit.Fbm(u, v, 6, 321) * 0.4f;
            return new Color(g * 0.6f, g, g * 0.5f, 1f);
        }

        private static Color MakeGlowEmission(float u, float v)
        {
            float swirl = MapAssetKit.Fbm(u + MapAssetKit.Noise(u, v, 3, 331) * 0.3f, v, 5, 341);
            float g = Mathf.Clamp01(0.35f + swirl * 0.9f);
            return new Color(g * 0.6f, g, g * 0.45f, 1f);
        }

        private static Color MakeSandbag(float u, float v)
        {
            float row = v * 4f;
            float off = Mathf.Floor(row) % 2f == 0f ? 0f : 0.5f;
            float fu = Mathf.Repeat(u * 3f + off, 1f);
            float fv = Mathf.Repeat(row, 1f);
            float g = 0.75f + (MapAssetKit.Pixel(u, v, 21) - 0.5f) * 0.12f;
            float edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            if (edge < 0.08f)
                g *= 0.6f;
            return MapAssetKit.Grey(g);
        }
    }
}
