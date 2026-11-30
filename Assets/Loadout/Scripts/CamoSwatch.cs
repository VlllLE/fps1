using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The small preview tile shown next to a camo name in the loadout menu. A static camo shows its own texture, an animated
/// one (procedural shader, no pattern texture) shows a gradient of its base and accent colours, and "Default" is neutral
/// gunmetal.
/// </summary>
public static class CamoSwatch
{
    public const string StaticShaderName = "Skins/TriplanarStatic";

    private static readonly Dictionary<WeaponSkinDefinition, Texture2D> Gradients = new Dictionary<WeaponSkinDefinition, Texture2D>();
    private static Texture2D defaultTile;

    /// <summary>The pattern texture of a static camo (icon sprite first, then the material's main texture), else null.</summary>
    public static Texture PatternTexture(WeaponSkinDefinition skin, out Rect uv)
    {
        uv = new Rect(0f, 0f, 1f, 1f);
        if (skin == null)
            return null;

        if (skin.icon != null && skin.icon.texture != null)
        {
            Texture atlas = skin.icon.texture;
            Rect r = skin.icon.textureRect;
            uv = new Rect(r.x / atlas.width, r.y / atlas.height, r.width / atlas.width, r.height / atlas.height);
            return atlas;
        }

        Material material = skin.material;
        if (material != null && material.shader != null && material.shader.name == StaticShaderName && material.mainTexture != null)
            return material.mainTexture;

        return null;
    }

    /// <summary>The texture to draw as the tile of this camo (never null). <paramref name="uv"/> is the part of it to draw.</summary>
    public static Texture TileTexture(WeaponSkinDefinition skin, out Rect uv)
    {
        Texture pattern = PatternTexture(skin, out uv);
        if (pattern != null)
            return pattern;

        uv = new Rect(0f, 0f, 1f, 1f);
        return skin == null ? DefaultTile() : Gradient(skin);
    }

    public static bool HasPatternTexture(WeaponSkinDefinition skin)
    {
        return PatternTexture(skin, out _) != null;
    }

    private static Texture2D DefaultTile()
    {
        if (defaultTile == null)
            defaultTile = BuildGradient(new Color(0.22f, 0.23f, 0.25f), new Color(0.38f, 0.4f, 0.43f));
        return defaultTile;
    }

    private static Texture2D Gradient(WeaponSkinDefinition skin)
    {
        if (Gradients.TryGetValue(skin, out Texture2D cached) && cached != null)
            return cached;

        Color from = new Color(skin.skinColor.r, skin.skinColor.g, skin.skinColor.b, 1f);
        Color to = new Color(skin.accentColor.r, skin.accentColor.g, skin.accentColor.b, 1f);
        Texture2D built = BuildGradient(from, to);
        Gradients[skin] = built;
        return built;
    }

    private static Texture2D BuildGradient(Color from, Color to)
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float t = (x + y) / (2f * (size - 1));
                texture.SetPixel(x, y, Color.Lerp(from, to, t));
            }
        }

        texture.Apply(false, true);
        return texture;
    }
}
