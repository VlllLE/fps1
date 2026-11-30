using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FpsMaps.EditorTools
{
    /// <summary>Procedural texture / world-tiled material helper shared by the generated tactical maps (no external art).</summary>
    public sealed class MapAssetKit
    {
        public const int Size = 256;

        private readonly string root;
        private readonly string shaderAsset;
        private readonly string shaderName;
        private readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();
        private Shader shader;

        public MapAssetKit(string root, string shaderAsset, string shaderName)
        {
            this.root = root;
            this.shaderAsset = shaderAsset;
            this.shaderName = shaderName;
        }

        public string TextureDir => root + "/Textures";
        public string MaterialDir => root + "/Materials";

        public void Begin()
        {
            EnsureFolder(root);
            EnsureFolder(TextureDir);
            EnsureFolder(MaterialDir);
            materials.Clear();
            shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderAsset);
            if (shader == null)
                shader = Shader.Find(shaderName);
            if (shader == null)
                shader = Shader.Find("Standard");
        }

        public Material For(int surface, string label)
        {
            if (materials.TryGetValue(surface, out Material m) && m != null)
                return m;
            throw new InvalidOperationException("Map assets must be generated before requesting " + label);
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

        public void Add(int surface, string name, Texture2D albedo, Texture2D emission, Color tint, Color emissionColor, float tileSize, float smoothness, float metallic)
        {
            string path = MaterialDir + "/Mat_" + name + ".mat";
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

            SetTexture(mat, "_MainTex", albedo);
            SetTexture(mat, "_EmissionMap", emission);
            SetColor(mat, "_Color", tint);
            SetColor(mat, "_EmissionColor", emissionColor);
            SetFloat(mat, "_TileSize", tileSize);
            SetFloat(mat, "_TileAspect", 1f);
            SetFloat(mat, "_Glossiness", smoothness);
            SetFloat(mat, "_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            materials[surface] = mat;
        }

        public Material EnsureMaterial(string name, Shader customShader)
        {
            string path = MaterialDir + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(customShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = customShader;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        public Material ProceduralSky(string name, Color skyTint, Color ground, float atmosphere, float exposure, float sunSize)
        {
            Material mat = EnsureMaterial(name, Shader.Find("Skybox/Procedural"));
            SetFloat(mat, "_SunSize", sunSize);
            SetFloat(mat, "_SunSizeConvergence", 4f);
            SetFloat(mat, "_AtmosphereThickness", atmosphere);
            SetColor(mat, "_SkyTint", skyTint);
            SetColor(mat, "_GroundColor", ground);
            SetFloat(mat, "_Exposure", exposure);
            return mat;
        }

        public static void SetTexture(Material mat, string prop, Texture tex)
        {
            if (mat.HasProperty(prop))
                mat.SetTexture(prop, tex);
        }

        public static void SetColor(Material mat, string prop, Color color)
        {
            if (mat.HasProperty(prop))
                mat.SetColor(prop, color);
        }

        public static void SetFloat(Material mat, string prop, float value)
        {
            if (mat.HasProperty(prop))
                mat.SetFloat(prop, value);
        }

        public Texture2D WriteTexture(string name, Func<float, float, Color> fill)
        {
            string path = TextureDir + "/" + name + ".png";
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                    pixels[y * Size + x] = fill((x + 0.5f) / Size, (y + 0.5f) / Size);
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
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
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 144665423);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        private static float Lattice(int x, int y, int freq, int seed)
        {
            x = ((x % freq) + freq) % freq;
            y = ((y % freq) + freq) % freq;
            return Hash(x, y, seed);
        }

        /// <summary>Tileable value noise in 0..1.</summary>
        public static float Noise(float u, float v, int freq, int seed)
        {
            float x = u * freq;
            float y = v * freq;
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float fx = x - x0;
            float fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Lattice(x0, y0, freq, seed);
            float b = Lattice(x0 + 1, y0, freq, seed);
            float c = Lattice(x0, y0 + 1, freq, seed);
            float d = Lattice(x0 + 1, y0 + 1, freq, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float Fbm(float u, float v, int baseFreq, int seed)
        {
            return (Noise(u, v, baseFreq, seed) + 0.5f * Noise(u, v, baseFreq * 2, seed + 1) + 0.25f * Noise(u, v, baseFreq * 4, seed + 2)) / 1.75f;
        }

        public static float Pixel(float u, float v, int seed)
        {
            return Hash(Mathf.FloorToInt(u * Size), Mathf.FloorToInt(v * Size), seed);
        }

        public static Color Grey(float g)
        {
            g = Mathf.Clamp01(g);
            return new Color(g, g, g, 1f);
        }

        public static Color MakeWhite(float u, float v)
        {
            return Color.white;
        }

        public static Color MakeConcrete(float u, float v)
        {
            float g = 0.72f + (Fbm(u, v, 6, 31) - 0.5f) * 0.3f + (Pixel(u, v, 5) - 0.5f) * 0.05f;
            float seam = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            if (seam < 0.008f)
                g *= 0.72f;
            float stain = Noise(u, v * 0.25f, 4, 41);
            g *= Mathf.Lerp(1f, 0.82f, Mathf.Clamp01((stain - 0.55f) * 3f));
            return Grey(g);
        }

        public static Color MakeCorrugated(float u, float v)
        {
            float ridge = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 2f * 8f);
            float g = 0.55f + ridge * 0.28f + (Fbm(u, v, 4, 81) - 0.5f) * 0.18f;
            float streak = Noise(u * 6f, v * 0.3f, 6, 91);
            g *= Mathf.Lerp(1f, 0.72f, Mathf.Clamp01((streak - 0.55f) * 2.5f));
            return Grey(g);
        }

        public static Color MakeHazard(float u, float v)
        {
            float d = Mathf.Repeat(u + v, 0.25f) / 0.25f;
            bool dark = d < 0.5f;
            float g = dark ? 0.12f : 0.95f;
            g += (Pixel(u, v, 17) - 0.5f) * 0.05f;
            return new Color(g, g * (dark ? 1f : 0.82f), dark ? g : g * 0.15f, 1f);
        }

        public static Color MakeWood(float u, float v)
        {
            float plank = Mathf.Floor(u * 4f);
            float grain = 0.5f + 0.5f * Mathf.Sin((v * 3f + Noise(u, v, 4, 101) * 1.4f) * Mathf.PI * 2f * 3f);
            float g = 0.62f + grain * 0.14f + (Hash((int)plank, 0, 5) - 0.5f) * 0.16f + (Pixel(u, v, 3) - 0.5f) * 0.04f;
            if (Mathf.Abs(Mathf.Repeat(u * 4f, 1f) - 0.0f) < 0.02f)
                g *= 0.6f;
            return Grey(g);
        }

        public static Color MakeCrate(float u, float v)
        {
            float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            float g = 0.74f + (Fbm(u, v * 0.5f, 5, 111) - 0.5f) * 0.2f;
            if (edge < 0.1f)
                g *= 0.78f;
            if (Mathf.Abs(u - v) < 0.035f || Mathf.Abs(u - (1f - v)) < 0.035f)
                g *= 0.82f;
            return Grey(g);
        }
    }
}
