using FpsMaps.EditorTools;
using UnityEditor;
using UnityEngine;

namespace FpsMaps.Moon.EditorTools
{
    /// <summary>Generates the procedural regolith / hull textures, world-tiled materials, the gas-giant sky and the comet material of the Moon map.</summary>
    public static class MoonMapAssets
    {
        public const string TextureDir = MoonLayout.RootFolder + "/Textures";
        public const string MaterialDir = MoonLayout.RootFolder + "/Materials";
        public const string SkyShaderPath = MoonLayout.RootFolder + "/Shaders/MoonSky.shader";
        public const string CometShaderPath = MoonLayout.RootFolder + "/Shaders/MoonCometAdditive.shader";

        private static readonly MapAssetKit Kit = new MapAssetKit(MoonLayout.RootFolder, MoonLayout.RootFolder + "/Shaders/MoonWorldTiled.shader", "Moon/WorldTiled");

        public static Material Skybox { get; private set; }
        public static Material Comet { get; private set; }

        public static Material For(MoonSurface surface)
        {
            return Kit.For((int)surface, surface.ToString());
        }

        /// <summary>Ring axis: tilted away from the view direction so the rings open into a wide ellipse.</summary>
        public static Vector3 RingAxis()
        {
            Vector3 c = MoonLayout.PlanetDirection;
            Vector3 upPerp = (Vector3.up - c * Vector3.Dot(Vector3.up, c)).normalized;
            Vector3 rightPerp = Vector3.Cross(c, upPerp).normalized;
            return (c * 0.40f + upPerp * 0.88f + rightPerp * 0.25f).normalized;
        }

        private static Material BuildSky()
        {
            const string path = MaterialDir + "/Mat_Skybox_Moon.mat";
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(SkyShaderPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.SetVector("_SunDir", MoonLayout.SunDirection);
            mat.SetVector("_PlanetDir", MoonLayout.PlanetDirection);
            mat.SetVector("_RingAxis", RingAxis());
            mat.SetFloat("_PlanetRadius", 0.22f);
            mat.SetFloat("_SunSize", 0.0001f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildComet()
        {
            const string path = MaterialDir + "/Mat_Comet.mat";
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(CometShaderPath);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static void EnsureAll()
        {
            MapAssetKit k = Kit;
            k.Begin();

            Texture2D regolith = k.WriteTexture("Regolith", MakeRegolith);
            Texture2D rock = k.WriteTexture("Rock", MakeRock);
            Texture2D panel = k.WriteTexture("Panel", MakePanel);
            Texture2D hull = k.WriteTexture("Hull", MakeHull);
            Texture2D grating = k.WriteTexture("Grating", MakeGrating);
            Texture2D solar = k.WriteTexture("Solar", MakeSolar);
            Texture2D crate = k.WriteTexture("Crate", MapAssetKit.MakeCrate);
            Texture2D hazard = k.WriteTexture("Hazard", MapAssetKit.MakeHazard);
            Texture2D white = k.WriteTexture("White", MapAssetKit.MakeWhite);

            k.Add((int)MoonSurface.Regolith, "Regolith", regolith, null, new Color(0.62f, 0.62f, 0.64f), Color.black, 8f, 0.02f, 0f);
            k.Add((int)MoonSurface.RegolithDark, "RegolithDark", regolith, null, new Color(0.3f, 0.3f, 0.33f), Color.black, 6f, 0.02f, 0f);
            k.Add((int)MoonSurface.RegolithLight, "RegolithLight", regolith, null, new Color(0.86f, 0.86f, 0.87f), Color.black, 7f, 0.02f, 0f);
            k.Add((int)MoonSurface.Rock, "Rock", rock, null, new Color(0.55f, 0.55f, 0.58f), Color.black, 5f, 0.04f, 0f);
            k.Add((int)MoonSurface.Mountain, "Mountain", rock, null, new Color(0.38f, 0.38f, 0.42f), Color.black, 22f, 0.02f, 0f);
            k.Add((int)MoonSurface.Panel, "Panel", panel, null, new Color(0.86f, 0.88f, 0.9f), Color.black, 3f, 0.4f, 0.15f);
            k.Add((int)MoonSurface.PanelDark, "PanelDark", panel, null, new Color(0.34f, 0.37f, 0.42f), Color.black, 3f, 0.45f, 0.35f);
            k.Add((int)MoonSurface.Hull, "Hull", hull, null, new Color(0.82f, 0.84f, 0.88f), Color.black, 4f, 0.45f, 0.2f);
            k.Add((int)MoonSurface.HullBurnt, "HullBurnt", hull, null, new Color(0.3f, 0.27f, 0.26f), Color.black, 4f, 0.3f, 0.3f);
            k.Add((int)MoonSurface.HullStripe, "HullStripe", white, null, new Color(0.95f, 0.45f, 0.1f), Color.black, 3f, 0.35f, 0.1f);
            k.Add((int)MoonSurface.Grating, "Grating", grating, null, new Color(0.55f, 0.58f, 0.62f), Color.black, 2f, 0.35f, 0.4f);
            k.Add((int)MoonSurface.Solar, "Solar", solar, null, new Color(0.6f, 0.75f, 1f), Color.black, 2.4f, 0.75f, 0.3f);
            k.Add((int)MoonSurface.Crate, "Crate", crate, null, new Color(0.7f, 0.72f, 0.78f), Color.black, 1.2f, 0.15f, 0f);
            k.Add((int)MoonSurface.Hazard, "Hazard", hazard, null, Color.white, Color.black, 1f, 0.2f, 0f);
            k.Add((int)MoonSurface.Cyan, "Cyan", white, white, new Color(0.15f, 0.4f, 0.45f), new Color(0.3f, 0.9f, 1f) * 2.4f, 1f, 0.6f, 0f);
            k.Add((int)MoonSurface.Lamp, "Lamp", white, white, new Color(0.7f, 0.75f, 0.8f), new Color(0.85f, 0.93f, 1f) * 2.6f, 1f, 0.4f, 0f);
            k.Add((int)MoonSurface.Red, "Red", white, white, new Color(0.4f, 0.08f, 0.06f), new Color(1f, 0.2f, 0.12f) * 2.2f, 1f, 0.4f, 0f);

            k.Add((int)MoonSurface.Explosive, "Explosive", white, null, new Color(0.85f, 0.12f, 0.08f), Color.black, 1f, 0.45f, 0.35f);
            k.Add((int)MoonSurface.Beacon, "Beacon", white, white, new Color(1f, 0.78f, 0.2f), new Color(1f, 0.7f, 0.12f) * 2.6f, 1f, 0.3f, 0f);
            k.Add((int)MoonSurface.PaintWhite, "PaintWhite", white, null, new Color(0.88f, 0.88f, 0.9f), Color.black, 4f, 0.2f, 0f);
            k.Add((int)MoonSurface.PaintAttack, "PaintAttack", white, null, new Color(0.95f, 0.5f, 0.12f), Color.black, 4f, 0.2f, 0f);
            k.Add((int)MoonSurface.PaintDefend, "PaintDefend", white, null, new Color(0.18f, 0.5f, 0.9f), Color.black, 4f, 0.2f, 0f);
            k.Add((int)MoonSurface.PaintPlant, "PaintPlant", white, null, new Color(0.95f, 0.82f, 0.15f), Color.black, 4f, 0.2f, 0f);

            Skybox = BuildSky();
            Comet = BuildComet();
            AssetDatabase.SaveAssets();
        }

        private static Color MakeRegolith(float u, float v)
        {
            float g = 0.62f + (MapAssetKit.Fbm(u, v, 5, 401) - 0.5f) * 0.4f + (MapAssetKit.Pixel(u, v, 11) - 0.5f) * 0.12f;
            float pit = MapAssetKit.Noise(u, v, 11, 411);
            if (pit > 0.8f)
                g *= Mathf.Lerp(1f, 0.55f, Mathf.Clamp01((pit - 0.8f) * 6f));
            else if (pit < 0.1f)
                g *= Mathf.Lerp(1.12f, 1f, pit * 10f);
            return MapAssetKit.Grey(g);
        }

        private static Color MakeRock(float u, float v)
        {
            float g = 0.55f + (MapAssetKit.Fbm(u, v, 4, 421) - 0.5f) * 0.55f;
            float crack = Mathf.Abs(MapAssetKit.Noise(u, v, 6, 431) - 0.5f);
            if (crack < 0.02f)
                g *= 0.5f;
            g += (MapAssetKit.Pixel(u, v, 17) - 0.5f) * 0.1f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakePanel(float u, float v)
        {
            float pu = Mathf.Repeat(u * 2f, 1f);
            float pv = Mathf.Repeat(v * 2f, 1f);
            int ix = Mathf.FloorToInt(u * 2f), iy = Mathf.FloorToInt(v * 2f);
            float g = 0.8f + (MapAssetKit.Hash(ix, iy, 31) - 0.5f) * 0.14f + (MapAssetKit.Fbm(u, v, 6, 441) - 0.5f) * 0.12f;
            float edge = Mathf.Min(Mathf.Min(pu, 1f - pu), Mathf.Min(pv, 1f - pv));
            if (edge < 0.025f)
                g *= 0.55f;
            float rivetU = Mathf.Abs(Mathf.Repeat(pu * 4f, 1f) - 0.5f);
            float rivetV = Mathf.Min(pv, 1f - pv);
            if (rivetV < 0.08f && rivetV > 0.04f && rivetU < 0.08f)
                g *= 0.7f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeHull(float u, float v)
        {
            float pu = Mathf.Repeat(u * 2f, 1f);
            float pv = Mathf.Repeat(v * 3f, 1f);
            int ix = Mathf.FloorToInt(u * 2f), iy = Mathf.FloorToInt(v * 3f);
            float g = 0.82f + (MapAssetKit.Hash(ix, iy, 41) - 0.5f) * 0.16f + (MapAssetKit.Fbm(u, v, 5, 451) - 0.5f) * 0.14f;
            float edge = Mathf.Min(Mathf.Min(pu, 1f - pu), Mathf.Min(pv, 1f - pv));
            if (edge < 0.02f)
                g *= 0.5f;
            float streak = MapAssetKit.Noise(u * 10f, v * 0.4f, 8, 461);
            g *= Mathf.Lerp(1f, 0.62f, Mathf.Clamp01((streak - 0.5f) * 2.2f));
            return MapAssetKit.Grey(g);
        }

        private static Color MakeGrating(float u, float v)
        {
            float fu = Mathf.Repeat(u * 8f, 1f);
            float fv = Mathf.Repeat(v * 8f, 1f);
            bool hole = fu > 0.22f && fu < 0.78f && fv > 0.22f && fv < 0.78f;
            float g = hole ? 0.1f : 0.82f + (MapAssetKit.Pixel(u, v, 3) - 0.5f) * 0.12f;
            return MapAssetKit.Grey(g);
        }

        private static Color MakeSolar(float u, float v)
        {
            float fu = Mathf.Repeat(u * 6f, 1f);
            float fv = Mathf.Repeat(v * 4f, 1f);
            float edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            if (edge < 0.05f)
                return new Color(0.72f, 0.74f, 0.78f, 1f);
            float busbar = Mathf.Abs(fu - 0.5f) < 0.015f ? 0.65f : 1f;
            float shade = (0.45f + MapAssetKit.Fbm(u, v, 4, 471) * 0.35f + fv * 0.15f) * busbar;
            return new Color(shade * 0.55f, shade * 0.75f, shade, 1f);
        }
    }
}
