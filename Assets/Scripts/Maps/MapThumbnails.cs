using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Card thumbnails for the map picker. Real images live in Assets/Resources/MapThumbs/&lt;scene&gt;.jpg; a map without one gets a
/// generated gradient placeholder so a new catalog entry never shows an empty card.
/// </summary>
public static class MapThumbnails
{
    private static readonly Dictionary<string, Texture2D> Loaded = new Dictionary<string, Texture2D>();
    private static readonly Dictionary<string, Texture2D> Placeholders = new Dictionary<string, Texture2D>();

    public static Texture2D Load(MapEntry map)
    {
        if (Loaded.TryGetValue(map.SceneName, out Texture2D cached) && cached != null)
            return cached;

        Texture2D texture = Resources.Load<Texture2D>(map.ThumbnailResource);
        if (texture != null)
            Loaded[map.SceneName] = texture;
        return texture;
    }

    public static bool HasThumbnail(MapEntry map)
    {
        return Load(map) != null;
    }

    /// <summary>The map's thumbnail, or its placeholder when the image is missing.</summary>
    public static Texture2D Get(MapEntry map)
    {
        Texture2D texture = Load(map);
        return texture != null ? texture : Placeholder(map.SceneName);
    }

    public static Texture2D Placeholder(string sceneName)
    {
        sceneName = sceneName ?? string.Empty;
        if (Placeholders.TryGetValue(sceneName, out Texture2D cached) && cached != null)
            return cached;

        int hash = 17;
        foreach (char c in sceneName)
            hash = hash * 31 + c;
        float hue = (hash & 0xFFFF) / 65535f;
        Color top = Color.HSVToRGB(hue, 0.35f, 0.55f);
        Color bottom = Color.HSVToRGB(hue, 0.55f, 0.18f);

        const int w = 16;
        const int h = 9;
        var texture = new Texture2D(w, h, TextureFormat.RGB24, false)
        {
            name = "MapPlaceholder_" + sceneName,
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        for (int y = 0; y < h; y++)
        {
            Color row = Color.Lerp(bottom, top, y / (float)(h - 1));
            for (int x = 0; x < w; x++)
                texture.SetPixel(x, y, row);
        }

        texture.Apply(false, true);
        Placeholders[sceneName] = texture;
        return texture;
    }
}
