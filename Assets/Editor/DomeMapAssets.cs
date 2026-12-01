using System.IO;
using UnityEditor;
using UnityEngine;

namespace FpsMaps.Dome.EditorTools
{
    /// <summary>Generates every texture, material and mesh asset used by the Dome map (no external art).</summary>
    public static class DomeMapAssets
    {
        public const string TextureDir = DomeLayout.RootFolder + "/Textures";
        public const string MaterialDir = DomeLayout.RootFolder + "/Materials";
        public const string MeshDir = DomeLayout.RootFolder + "/Meshes";

        private const float HexAspect = 1.7320508f;
        private static readonly Color Amber = new Color(0.95f, 0.55f, 0.15f);
        private static readonly Color WorkWhite = new Color(0.78f, 0.85f, 0.8f);
        private static readonly Color TerminalGreen = new Color(0.40f, 0.85f, 0.55f);

        public static Material Floor { get; private set; }
        public static Material FloorDisc { get; private set; }
        public static Material Wall { get; private set; }
        public static Material Drum { get; private set; }
        public static Material Platform { get; private set; }
        public static Material Cargo { get; private set; }
        public static Material Vehicle { get; private set; }
        public static Material Hazard { get; private set; }
        public static Material Explosive { get; private set; }
        public static Material Beacon { get; private set; }
        public static Material Cable { get; private set; }
        public static Material TrimAmber { get; private set; }
        public static Material TrimWhite { get; private set; }
        public static Material Glass { get; private set; }
        public static Material HoloBars { get; private set; }
        public static Material HoloRadar { get; private set; }
        public static Material HoloGlobe { get; private set; }
        public static Material Skybox { get; private set; }

        public static Mesh GlassMesh { get; private set; }
        public static Mesh StrutMesh { get; private set; }
        public static Mesh ShellColliderMesh { get; private set; }
        public static Mesh HexPrismMesh { get; private set; }
        public static int PanelCount { get; private set; }

        public static void EnsureAll()
        {
            EnsureFolder(DomeLayout.RootFolder);
            EnsureFolder(TextureDir);
            EnsureFolder(MaterialDir);
            EnsureFolder(MeshDir);

            Texture2D floorAlbedo = WriteTexture("Floor_Concrete_Albedo", 512, 512, MakeConcreteAlbedo, true, TextureWrapMode.Repeat);
            Texture2D plateAlbedo = WriteTexture("Floor_Plate_Albedo", 256, 256, MakeTreadPlateAlbedo, true, TextureWrapMode.Repeat);
            Texture2D wallAlbedo = WriteTexture("Wall_Plating_Albedo", 512, 512, MakeWallPlatingAlbedo, true, TextureWrapMode.Repeat);
            Texture2D gratingAlbedo = WriteTexture("Platform_Grating_Albedo", 256, 256, MakeGratingAlbedo, true, TextureWrapMode.Repeat);
            Texture2D crateAlbedo = WriteTexture("Cargo_Crate_Albedo", 256, 256, MakeCrateAlbedo, true, TextureWrapMode.Repeat);
            Texture2D containerAlbedo = WriteTexture("Container_Corrugated_Albedo", 256, 256, MakeContainerAlbedo, true, TextureWrapMode.Repeat);
            Texture2D holoBars = WriteTexture("Holo_Bars", 256, 256, MakeHoloBars, true, TextureWrapMode.Clamp);
            Texture2D holoRadar = WriteTexture("Holo_Radar", 256, 256, MakeHoloRadar, true, TextureWrapMode.Clamp);
            Texture2D holoGlobe = WriteTexture("Holo_Globe", 256, 256, MakeHoloGlobe, true, TextureWrapMode.Repeat);
            Texture2D hazardAlbedo = WriteTexture("Hazard_Albedo", 256, 256, MakeHazardAlbedo, true, TextureWrapMode.Repeat);
            Texture2D sky = WriteTexture("Sky_Overcast", 1024, 512, MakeSky, true, TextureWrapMode.Clamp);

            Shader tiled = LoadShader("Assets/Maps/Dome/Shaders/DomeWorldTiled.shader", "Dome/WorldTiled");
            Shader glass = LoadShader("Assets/Maps/Dome/Shaders/DomeEnergyGlass.shader", "Dome/EnergyGlass");
            Shader holo = LoadShader("Assets/Maps/Dome/Shaders/DomeHoloDisplay.shader", "Dome/HoloDisplay");
            Shader standard = Shader.Find("Standard");

            Floor = ConfigureTiled("Mat_Floor", tiled, floorAlbedo, null, Color.white, Color.black, 8f, 1f, 0.16f, 0f, 0f);
            FloorDisc = ConfigureTiled("Mat_FloorDisc", tiled, plateAlbedo, null, new Color(0.95f, 0.97f, 1f), Color.black, 4f, 1f, 0.4f, 0.35f, 0f);
            Wall = ConfigureTiled("Mat_Wall", tiled, wallAlbedo, null, Color.white, Color.black, 6.4f, 1f, 0.28f, 0.35f, 0f);
            SetTop(Wall, floorAlbedo, 8f);
            Drum = ConfigureTiled("Mat_Drum", tiled, floorAlbedo, null, new Color(0.96f, 0.93f, 0.86f), Color.black, 3f, 1f, 0.1f, 0f, 0f);
            Platform = ConfigureTiled("Mat_Platform", tiled, wallAlbedo, null, new Color(0.78f, 0.8f, 0.83f), Color.black, 4f, 1f, 0.35f, 0.4f, 0f);
            SetTop(Platform, gratingAlbedo, 3f);
            Cargo = ConfigureTiled("Mat_Cargo", tiled, crateAlbedo, null, Color.white, Color.black, 2f, 1f, 0.18f, 0.05f, 0f);
            Vehicle = ConfigureTiled("Mat_Vehicle", tiled, containerAlbedo, null, Color.white, Color.black, 2.4f, 1f, 0.3f, 0.3f, 0f);

            Hazard = ConfigureTiled("Mat_Hazard", tiled, hazardAlbedo, null, Color.white, Color.black, 1.2f, 1f, 0.2f, 0.1f, 0f);
            Explosive = ConfigureStandardEmissive("Mat_Explosive", standard, new Color(0.5f, 0.12f, 0.07f), new Color(0.22f, 0.03f, 0.01f));
            Beacon = ConfigureStandardEmissive("Mat_Beacon", standard, new Color(0.35f, 0.25f, 0.05f), Amber * 1.5f);
            Cable = ConfigureStandardEmissive("Mat_Cable", standard, new Color(0.05f, 0.05f, 0.055f), Color.black);
            SetFloat(Cable, "_Metallic", 0f);
            SetFloat(Cable, "_Glossiness", 0.35f);

            TrimAmber = ConfigureStandardEmissive("Mat_Trim_Amber", standard, new Color(0.08f, 0.06f, 0.04f), Amber * 0.95f);
            TrimWhite = ConfigureStandardEmissive("Mat_Trim_White", standard, new Color(0.08f, 0.08f, 0.08f), WorkWhite * 0.7f);

            Glass = ConfigureGlass("Mat_EnergyGlass", glass);
            HoloBars = ConfigureHolo("Mat_Holo_Bars", holo, holoBars, Amber, 1.4f);
            HoloRadar = ConfigureHolo("Mat_Holo_Radar", holo, holoRadar, TerminalGreen, 1.5f);
            HoloGlobe = ConfigureHolo("Mat_Holo_Globe", holo, holoGlobe, new Color(0.6f, 0.9f, 0.72f), 1.2f);
            Skybox = ConfigureSkybox("Mat_Skybox_Overcast", sky);

            RemoveLegacyAssets();
            BuildMeshes();
            AssetDatabase.SaveAssets();
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        #region Meshes

        private static void BuildMeshes()
        {
            var panels = DomeGeometry.BuildPanels(
                DomeLayout.GeodesicFrequency,
                DomeLayout.DomeRadius,
                DomeLayout.DomeHeightScale,
                0.6f,
                DomeLayout.DoorAzimuthsDeg,
                DomeLayout.DoorClearHeight,
                DomeLayout.DoorHalfAngleDeg);
            PanelCount = panels.Count;

            GlassMesh = SaveMesh(DomeGeometry.BuildGlassMesh(panels, 0.94f), MeshDir + "/DomeGlass.asset");
            StrutMesh = SaveMesh(DomeGeometry.BuildStrutMesh(panels, 0.22f), MeshDir + "/DomeStruts.asset");
            ShellColliderMesh = SaveMesh(DomeGeometry.BuildShellColliderMesh(panels), MeshDir + "/DomeShellCollider.asset");
            HexPrismMesh = SaveMesh(DomeGeometry.BuildPrism(6, 0f), MeshDir + "/HexPrism.asset");
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        #endregion

        #region Materials

        private static Shader LoadShader(string path, string fallbackName)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (shader == null)
                shader = Shader.Find(fallbackName);
            if (shader == null)
                shader = Shader.Find("Standard");
            return shader;
        }

        private static Material LoadOrCreate(string name, Shader shader)
        {
            string path = MaterialDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            return mat;
        }

        private static Material ConfigureTiled(
            string name, Shader shader, Texture2D albedo, Texture2D emission, Color tint, Color emissionColor,
            float tileSize, float aspect, float smoothness, float metallic, float pulse)
        {
            Material mat = LoadOrCreate(name, shader);
            SetTexture(mat, "_MainTex", albedo);
            SetTexture(mat, "_EmissionMap", emission);
            SetColor(mat, "_Color", tint);
            SetColor(mat, "_EmissionColor", emissionColor);
            SetFloat(mat, "_TileSize", tileSize);
            SetFloat(mat, "_TileAspect", aspect);
            SetFloat(mat, "_Glossiness", smoothness);
            SetFloat(mat, "_Metallic", metallic);
            SetFloat(mat, "_PulseAmount", pulse);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetTop(Material mat, Texture2D top, float tile)
        {
            SetTexture(mat, "_TopTex", top);
            SetFloat(mat, "_TopTile", tile);
            SetFloat(mat, "_UseTop", 1f);
            EditorUtility.SetDirty(mat);
        }

        private static void RemoveLegacyAssets()
        {
            string[] legacy =
            {
                TextureDir + "/Floor_Albedo.png", TextureDir + "/Floor_Circuit_Emission.png", TextureDir + "/Wall_Hex_Albedo.png",
                TextureDir + "/Wall_Hex_Emission.png", TextureDir + "/Cargo_Albedo.png", TextureDir + "/Cargo_Emission.png",
                TextureDir + "/Sky_Nebula.png", MaterialDir + "/Mat_Trim_Teal.mat", MaterialDir + "/Mat_Trim_Violet.mat",
                MaterialDir + "/Mat_Skybox_Nebula.mat"
            };
            foreach (string path in legacy)
                AssetDatabase.DeleteAsset(path);
        }

        private static Material ConfigureStandardEmissive(string name, Shader standard, Color albedo, Color emission)
        {
            Material mat = LoadOrCreate(name, standard);
            SetColor(mat, "_Color", albedo);
            SetFloat(mat, "_Metallic", 0.3f);
            SetFloat(mat, "_Glossiness", 0.75f);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            SetColor(mat, "_EmissionColor", emission);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material ConfigureGlass(string name, Shader shader)
        {
            Material mat = LoadOrCreate(name, shader);
            SetColor(mat, "_TintColor", new Color(0.32f, 0.38f, 0.35f, 0.1f));
            SetColor(mat, "_RimColor", new Color(0.62f, 0.7f, 0.64f, 1f));
            SetColor(mat, "_PulseColor", new Color(0.9f, 0.7f, 0.4f, 1f));
            SetFloat(mat, "_HexScale", 3f);
            SetFloat(mat, "_HexWidth", 0.06f);
            SetFloat(mat, "_RimPower", 2.4f);
            SetFloat(mat, "_RimIntensity", 0.6f);
            SetFloat(mat, "_PulseSpeed", 0.2f);
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material ConfigureHolo(string name, Shader shader, Texture2D map, Color tint, float intensity)
        {
            Material mat = LoadOrCreate(name, shader);
            SetTexture(mat, "_MainTex", map);
            SetColor(mat, "_Color", new Color(tint.r, tint.g, tint.b, 1f));
            SetFloat(mat, "_Intensity", intensity);
            SetFloat(mat, "_ScanSpeed", 2.5f);
            SetFloat(mat, "_ScanDensity", 220f);
            SetFloat(mat, "_Flicker", 0.25f);
            mat.renderQueue = 3100;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material ConfigureSkybox(string name, Texture2D sky)
        {
            Shader shader = Shader.Find("Skybox/Panoramic");
            if (shader == null)
                shader = Shader.Find("Skybox/Procedural");
            Material mat = LoadOrCreate(name, shader);
            SetTexture(mat, "_MainTex", sky);
            SetFloat(mat, "_Exposure", 1f);
            SetFloat(mat, "_Rotation", 40f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void SetTexture(Material mat, string prop, Texture tex)
        {
            if (mat.HasProperty(prop))
                mat.SetTexture(prop, tex);
        }

        private static void SetColor(Material mat, string prop, Color color)
        {
            if (mat.HasProperty(prop))
                mat.SetColor(prop, color);
        }

        private static void SetFloat(Material mat, string prop, float value)
        {
            if (mat.HasProperty(prop))
                mat.SetFloat(prop, value);
        }

        #endregion

        #region Textures

        private delegate void PixelFill(Color32[] pixels, int width, int height);

        private static Texture2D WriteTexture(
            string name, int width, int height, PixelFill fill, bool mipmaps, TextureWrapMode wrap)
        {
            string path = TextureDir + "/" + name + ".png";
            var pixels = new Color32[width * height];
            fill(pixels, width, height);

            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.wrapMode = wrap;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = mipmaps;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.anisoLevel = 4;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        internal static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144665423);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        private static int Mod(int v, int m)
        {
            int r = v % m;
            return r < 0 ? r + m : r;
        }

        private static Color32 ToColor32(Color c)
        {
            return new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(c.r) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(c.g) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(c.b) * 255f),
                255);
        }

        private static void Fill(Color32[] px, Color color)
        {
            Color32 c = ToColor32(color);
            for (int i = 0; i < px.Length; i++)
                px[i] = c;
        }

        private static void MaxPaint(Color32[] px, int w, int h, int x, int y, Color c)
        {
            x = Mod(x, w);
            y = Mod(y, h);
            int i = y * w + x;
            Color32 o = px[i];
            Color32 n = ToColor32(c);
            px[i] = new Color32(
                (byte)Mathf.Max(o.r, n.r),
                (byte)Mathf.Max(o.g, n.g),
                (byte)Mathf.Max(o.b, n.b),
                255);
        }

        private static float TileNoise(float u, float v, int cellsX, int cellsY, int seed)
        {
            float fx = u * cellsX;
            float fy = v * cellsY;
            int x0 = Mathf.FloorToInt(fx);
            int y0 = Mathf.FloorToInt(fy);
            float tx = fx - x0;
            float ty = fy - y0;
            tx = tx * tx * (3f - 2f * tx);
            ty = ty * ty * (3f - 2f * ty);
            int x1 = Mod(x0 + 1, cellsX);
            int y1 = Mod(y0 + 1, cellsY);
            x0 = Mod(x0, cellsX);
            y0 = Mod(y0, cellsY);
            float a = Mathf.Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), tx);
            float b = Mathf.Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), tx);
            return Mathf.Lerp(a, b, ty);
        }

        private static float Fbm(float u, float v, int baseCells, int seed)
        {
            return TileNoise(u, v, baseCells, baseCells, seed) * 0.55f
                + TileNoise(u, v, baseCells * 2, baseCells * 2, seed + 1) * 0.3f
                + TileNoise(u, v, baseCells * 4, baseCells * 4, seed + 2) * 0.15f;
        }

        private static Color Mul(Color c, float k)
        {
            return new Color(c.r * k, c.g * k, c.b * k, 1f);
        }

        private static void MakeHazardAlbedo(Color32[] px, int w, int h)
        {
            Color yellowPaint = new Color(0.84f, 0.64f, 0.1f);
            Color blackPaint = new Color(0.07f, 0.07f, 0.075f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float v = (y + 0.5f) / h;
                    float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                    bool yellow = Mathf.Repeat((u + v) * 4f, 1f) < 0.5f;
                    float wear = 0.82f + 0.18f * Fbm(u, v, 6, 41) + (Hash(x, y, 42) - 0.5f) * 0.06f;
                    Color c = edge < 0.035f || !yellow ? blackPaint : yellowPaint;
                    if (yellow && edge >= 0.035f && Fbm(u, v, 9, 43) > 0.72f)
                        c = Color.Lerp(c, new Color(0.35f, 0.3f, 0.22f), 0.55f);
                    px[y * w + x] = ToColor32(Mul(c, wear));
                }
            }
        }

        private static void MakeConcreteAlbedo(Color32[] px, int w, int h)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float v = (y + 0.5f) / h;
                    float n = Fbm(u, v, 4, 21) * 0.55f + Fbm(u, v, 16, 24) * 0.25f + Hash(x, y, 23) * 0.2f;
                    float slab = (Hash(x / 128, y / 128, 27) - 0.5f) * 0.05f;
                    float value = 0.39f + (n - 0.5f) * 0.17f + slab;
                    int lx = x % 128;
                    int ly = y % 128;
                    int joint = Mathf.Min(lx, ly);
                    if (joint < 2)
                        value *= 0.42f;
                    else if (joint < 5)
                        value *= 0.9f;
                    if (Hash(x, y, 25) > 0.997f)
                        value *= 0.55f;
                    if (Fbm(u, v, 3, 26) > 0.66f)
                        value *= 0.84f;
                    px[y * w + x] = ToColor32(new Color(value * 1.0f, value * 0.985f, value * 0.94f));
                }
            }
        }

        private static void MakeTreadPlateAlbedo(Color32[] px, int w, int h)
        {
            const int cell = 16;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float v = (y + 0.5f) / h;
                    float cx = x % cell - 7.5f;
                    float cy = y % cell - 7.5f;
                    bool parity = (((x / cell) + (y / cell)) & 1) == 0;
                    float across = Mathf.Abs(parity ? cx - cy : cx + cy);
                    float along = Mathf.Abs(parity ? cx + cy : cx - cy);
                    float value = 0.31f + (Fbm(u, v, 4, 51) - 0.5f) * 0.1f + (Hash(x, y, 52) - 0.5f) * 0.03f;
                    if (across < 1.7f && along < 9.5f)
                        value += 0.09f;
                    else if (across < 2.6f && along < 10.5f)
                        value -= 0.04f;

                    int px128 = x % 128;
                    int py128 = y % 128;
                    int seam = Mathf.Min(Mathf.Min(px128, py128), Mathf.Min(127 - px128, 127 - py128));
                    if (seam < 2)
                        value *= 0.4f;
                    px[y * w + x] = ToColor32(new Color(value * 0.96f, value * 1.0f, value * 1.02f));
                }
            }
        }

        private static void MakeWallPlatingAlbedo(Color32[] px, int w, int h)
        {
            const int panel = 128;
            int[] rivetLine = { 9, 31, 53, 75, 97, 118 };
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float v = (y + 0.5f) / h;
                    int pi = x / panel;
                    int pj = y / panel;
                    int lx = x % panel;
                    int ly = y % panel;

                    float value = 0.36f + (Hash(pi, pj, 31) - 0.5f) * 0.07f
                        + (Hash(x, y, 32) - 0.5f) * 0.03f + (Fbm(u, v, 8, 33) - 0.5f) * 0.07f;
                    Color tint = new Color(0.94f, 1.0f, 0.98f);

                    int edge = Mathf.Min(Mathf.Min(lx, ly), Mathf.Min(panel - 1 - lx, panel - 1 - ly));
                    if (edge < 2)
                        value *= 0.42f;
                    else if (edge < 4)
                        value *= 1.12f;

                    float rivet = 0f;
                    for (int k = 0; k < rivetLine.Length; k++)
                    {
                        for (int s = 0; s < 2; s++)
                        {
                            int edgePos = s == 0 ? 9 : 118;
                            rivet = Mathf.Max(rivet, RivetShade(lx - rivetLine[k], ly - edgePos));
                            rivet = Mathf.Max(rivet, RivetShade(lx - edgePos, ly - rivetLine[k]));
                        }
                    }

                    if (rivet > 0f)
                        value *= rivet;

                    float rustStreak = TileNoise(u, v, 28, 3, 34);
                    if (rustStreak > 0.6f && edge > 3)
                    {
                        float k = Mathf.Clamp01((rustStreak - 0.6f) * 2.2f) * 0.55f;
                        tint = Color.Lerp(tint, new Color(1.25f, 0.8f, 0.55f), k);
                        value *= 1f - k * 0.18f;
                    }

                    Color c = new Color(value * tint.r, value * tint.g, value * tint.b);

                    if (pj == 1)
                    {
                        bool conduit = ly >= 58 && ly < 68;
                        bool cableA = ly >= 74 && ly < 77;
                        bool cableB = ly >= 80 && ly < 83;
                        if (conduit)
                        {
                            float shade = 0.16f + (ly == 59 ? 0.1f : 0f) + (lx % 64 < 6 ? 0.2f : 0f);
                            c = new Color(shade, shade * 1.02f, shade * 1.04f);
                        }
                        else if (cableA || cableB)
                        {
                            float shade = cableA ? 0.06f : 0.1f;
                            c = new Color(shade, shade, shade * 1.1f);
                        }

                        if ((cableA || cableB) && lx % 64 >= 30 && lx % 64 < 36)
                            c = new Color(0.36f, 0.37f, 0.38f);
                    }

                    px[y * w + x] = ToColor32(c);
                }
            }
        }

        private static float RivetShade(int dx, int dy)
        {
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d <= 2.2f)
                return (dx + dy) < 0 ? 1.5f : 1.2f;
            if (d <= 3.2f)
                return 0.55f;
            return 0f;
        }

        private static void MakeGratingAlbedo(Color32[] px, int w, int h)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float v = (y + 0.5f) / h;
                    int lx = x % 128;
                    int ly = y % 128;
                    int frame = Mathf.Min(Mathf.Min(lx, ly), Mathf.Min(127 - lx, 127 - ly));

                    float value;
                    if (frame < 7)
                    {
                        value = 0.4f + (Hash(x, y, 61) - 0.5f) * 0.04f;
                        if (frame < 1)
                            value = 0.12f;
                    }
                    else
                    {
                        bool bar = x % 16 < 4;
                        bool rod = y % 32 < 2;
                        value = bar ? 0.46f : rod ? 0.34f : 0.035f;
                        if (bar)
                            value += (Hash(x, y, 62) - 0.5f) * 0.04f;
                    }

                    value *= 0.88f + 0.2f * Fbm(u, v, 5, 63);
                    px[y * w + x] = ToColor32(new Color(value * 0.97f, value * 1.0f, value * 1.0f));
                }
            }
        }

        private static void MakeCrateAlbedo(Color32[] px, int w, int h)
        {
            Color paint = new Color(0.5f, 0.45f, 0.32f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float v = (y + 0.5f) / h;
                    int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
                    float grain = 0.88f + 0.2f * Fbm(u, v, 6, 71) + (Hash(x, y, 72) - 0.5f) * 0.05f;
                    Color c = paint;
                    if (edge < 14)
                        c = Mul(paint, 0.72f);
                    if (edge < 2)
                        c = Mul(paint, 0.35f);
                    if (edge >= 14 && (Mathf.Abs(x - y) < 6 || Mathf.Abs(x + y - (w - 1)) < 6))
                        c = Mul(paint, 0.8f);

                    int bolt = Mathf.Min(Mathf.Min(Mathf.Abs(x - 7), Mathf.Abs(x - (w - 8))), 99) + Mathf.Min(Mathf.Min(Mathf.Abs(y - 7), Mathf.Abs(y - (h - 8))), 99);
                    if (bolt < 3)
                        c = Mul(paint, 1.15f);

                    bool label = x >= 92 && x < 164 && y >= 112 && y < 144;
                    if (label)
                    {
                        c = new Color(0.66f, 0.64f, 0.56f);
                        bool text = (y >= 120 && y < 124 && x % 10 < 6 && x >= 98 && x < 158) || (y >= 130 && y < 133 && x % 7 < 4 && x >= 98 && x < 150);
                        if (text)
                            c = new Color(0.12f, 0.12f, 0.1f);
                    }

                    px[y * w + x] = ToColor32(Mul(c, grain));
                }
            }
        }

        private static void MakeContainerAlbedo(Color32[] px, int w, int h)
        {
            Color paint = new Color(0.36f, 0.4f, 0.35f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w;
                    float v = (y + 0.5f) / h;
                    float rib = 0.5f + 0.5f * Mathf.Cos(x / 16f * Mathf.PI * 2f);
                    float k = 0.78f + 0.28f * rib;
                    float grain = 0.9f + 0.18f * Fbm(u, v, 5, 81) + (Hash(x, y, 82) - 0.5f) * 0.05f;
                    Color c = Mul(paint, k);
                    int frame = Mathf.Min(y, h - 1 - y);
                    if (frame < 12)
                        c = Mul(paint, 0.55f);
                    if (frame < 2)
                        c = Mul(paint, 0.3f);

                    if (x >= 70 && x < 186 && y >= 104 && y < 138)
                    {
                        c = new Color(0.62f, 0.6f, 0.52f);
                        if ((y >= 112 && y < 118 && x % 12 < 7 && x >= 78 && x < 178) || (y >= 124 && y < 128 && x % 9 < 5 && x >= 78 && x < 170))
                            c = new Color(0.12f, 0.12f, 0.1f);
                    }

                    if (Fbm(u, v, 10, 83) > 0.7f && frame >= 12)
                        c = Color.Lerp(c, new Color(0.42f, 0.27f, 0.17f), 0.4f);

                    px[y * w + x] = ToColor32(Mul(c, grain));
                }
            }
        }

        private static void SetMask(Color32[] px, int w, int h, int x, int y, float v)
        {
            if (x < 0 || y < 0 || x >= w || y >= h)
                return;
            byte b = (byte)Mathf.RoundToInt(Mathf.Clamp01(v) * 255f);
            int i = y * w + x;
            if (b > px[i].r)
                px[i] = new Color32(b, b, b, 255);
        }

        private static void MakeHoloBars(Color32[] px, int w, int h)
        {
            Fill(px, Color.black);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float v = 0f;
                    if (x < 4 || y < 4 || x >= w - 4 || y >= h - 4)
                        v = 0.9f;
                    else if (y > h - 40 && y < h - 12 && x > 14 && x < w - 14)
                        v = 0.45f + 0.2f * Hash(x / 6, 1, 2);
                    else if (x % 32 == 0 || y % 32 == 0)
                        v = 0.12f;

                    int bar = (x - 20) / 18;
                    if (x >= 20 && x < 20 + 12 * 18 && (x - 20) % 18 < 13 && y > 20 && y < h - 50)
                    {
                        float height = 20f + Hash(bar, 0, 7) * (h - 100f);
                        if (y - 20 < height)
                            v = Mathf.Max(v, 0.55f + 0.35f * Hash(bar, 3, 8));
                    }

                    SetMask(px, w, h, x, y, v);
                }
            }
        }

        private static void MakeHoloRadar(Color32[] px, int w, int h)
        {
            Fill(px, Color.black);
            float cx = w * 0.5f;
            float cy = h * 0.5f;
            var rng = new System.Random(77);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float v = 0f;
                    foreach (float ring in new[] { 30f, 60f, 90f, 120f })
                    {
                        if (Mathf.Abs(d - ring) < 1.6f)
                            v = Mathf.Max(v, ring > 100f ? 0.9f : 0.6f);
                    }

                    if (Mathf.Abs(dx) < 1f || Mathf.Abs(dy) < 1f)
                        v = Mathf.Max(v, d < 125f ? 0.3f : 0f);

                    if (d < 120f && dx > 0f && dy > 0f)
                    {
                        float ang = Mathf.Atan2(dy, dx);
                        float sweep = Mathf.Clamp01(1f - ang / 1.1f);
                        v = Mathf.Max(v, sweep * sweep * 0.45f);
                    }

                    SetMask(px, w, h, x, y, v);
                }
            }

            for (int b = 0; b < 9; b++)
            {
                float a = (float)(rng.NextDouble() * Mathf.PI * 2f);
                float r = 20f + (float)rng.NextDouble() * 95f;
                int bx = Mathf.RoundToInt(cx + Mathf.Cos(a) * r);
                int by = Mathf.RoundToInt(cy + Mathf.Sin(a) * r);
                for (int oy = -3; oy <= 3; oy++)
                {
                    for (int ox = -3; ox <= 3; ox++)
                    {
                        if (ox * ox + oy * oy <= 9)
                            SetMask(px, w, h, bx + ox, by + oy, 1f);
                    }
                }
            }
        }

        private static void MakeHoloGlobe(Color32[] px, int w, int h)
        {
            Fill(px, Color.black);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float v = 0.06f;
                    if (x % 32 < 2)
                        v = 0.85f;
                    if (y % 32 < 2)
                        v = Mathf.Max(v, 0.85f);
                    float land = Mathf.PerlinNoise(x * 0.035f + 3f, y * 0.06f + 7f);
                    if (land > 0.58f)
                        v = Mathf.Max(v, 0.45f);
                    SetMask(px, w, h, x, y, v);
                }
            }
        }

        private static void MakeSky(Color32[] px, int w, int h)
        {
            Color horizon = new Color(0.62f, 0.56f, 0.47f);
            Color mid = new Color(0.47f, 0.49f, 0.5f);
            Color zenith = new Color(0.3f, 0.34f, 0.38f);
            Color ground = new Color(0.2f, 0.19f, 0.18f);

            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    Color c;
                    if (t < 0f)
                    {
                        c = Color.Lerp(horizon * 0.8f, ground, Mathf.Clamp01(-t * 3f));
                    }
                    else
                    {
                        float a = Mathf.Clamp01(t / 0.35f);
                        c = Color.Lerp(horizon, mid, Mathf.Sqrt(a));
                        c = Color.Lerp(c, zenith, Mathf.Clamp01((t - 0.3f) / 0.7f));
                    }

                    float n = SeamlessNoise(u, t, 4f) * 0.6f + SeamlessNoise(u, t, 9f) * 0.4f;
                    c = Mul(c, 0.88f + 0.24f * n);
                    px[y * w + x] = ToColor32(c);
                }
            }
        }

        private static float SeamlessNoise(float u, float v, float freq)
        {
            float a = Mathf.PerlinNoise(u * freq, v * freq + 11f);
            float b = Mathf.PerlinNoise((u - 1f) * freq, v * freq + 11f);
            return Mathf.Lerp(a, b, u);
        }

        #endregion
    }
}
