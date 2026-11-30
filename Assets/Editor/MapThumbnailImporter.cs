using UnityEditor;

/// <summary>Keeps the map picker thumbnails (Assets/Resources/MapThumbs) small, clamped and mip-free.</summary>
public class MapThumbnailImporter : AssetPostprocessor
{
    public const string Folder = "Assets/Resources/MapThumbs/";

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder))
            return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 512;
        importer.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        importer.filterMode = UnityEngine.FilterMode.Bilinear;
        importer.alphaSource = TextureImporterAlphaSource.None;
        importer.isReadable = false;
    }
}
