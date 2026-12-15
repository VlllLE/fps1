using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports high-poly player skin FBXs from an external uploads folder into a gitignored project path and
/// wires them into <see cref="PlayerSkinCatalog"/>. Low-poly variants are listed in the manifest only.
/// </summary>
public static class PlayerSkinSetup
{
    public const string CatalogPath = "Assets/Resources/Characters/PlayerSkinCatalog.asset";
    // No trailing '~' — Unity ignores folders ending in '~', which left catalog model refs null.
    public const string ImportedRoot = "Assets/Characters/PlayerSkins/Imported";
    public const string ManifestPath = "Assets/Characters/PlayerSkins/player-skins.manifest.json";

    private const string EnvUploads = "PLAYER_SKIN_UPLOADS_DIR";

    private static readonly SkinSpec[] HighSkins =
    {
        new SkinSpec("Luma", "Luma-High.fbx", 1.872f),
        new SkinSpec("Khepri", "Khepri-High.fbx", 1.854f),
        new SkinSpec("Vesper", "Vesper-High.fbx", 1.785f),
        new SkinSpec("Vesper-Fox", "Vesper-Fox-High.fbx", 1.851f)
    };

    private readonly struct SkinSpec
    {
        public readonly string id;
        public readonly string sourceFile;
        public readonly float height;

        public SkinSpec(string id, string sourceFile, float height)
        {
            this.id = id;
            this.sourceFile = sourceFile;
            this.height = height;
        }
    }

    [MenuItem("Tools/Characters/Import Player Skins (High)")]
    public static void Run()
    {
        string uploads = ResolveUploadsDirectory();
        if (string.IsNullOrEmpty(uploads) || !Directory.Exists(uploads))
        {
            Debug.LogError("[PlayerSkinSetup] Set " + EnvUploads + " or place FBXs under Assets/Characters/PlayerSkins/Uploads~");
            return;
        }

        EnsureFolder("Assets/Characters");
        EnsureFolder("Assets/Characters/PlayerSkins");
        EnsureFolder(ImportedRoot);
        EnsureFolder("Assets/Resources/Characters");

        var catalog = AssetDatabase.LoadAssetAtPath<PlayerSkinCatalog>(CatalogPath);
        if (catalog == null)
        {
            catalog = ScriptableObject.CreateInstance<PlayerSkinCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
        }

        var entries = new CharacterLookEntry[HighSkins.Length];
        for (int i = 0; i < HighSkins.Length; i++)
        {
            SkinSpec spec = HighSkins[i];
            string source = Path.Combine(uploads, spec.sourceFile);
            if (!File.Exists(source))
            {
                Debug.LogWarning("[PlayerSkinSetup] Missing " + source);
                entries[i] = catalog.Get(spec.id) ?? new CharacterLookEntry { id = spec.id, displayName = spec.id, height = spec.height };
                continue;
            }

            string skinDir = ImportedRoot + "/" + spec.id;
            EnsureFolder(skinDir);
            string destFbx = skinDir + "/" + spec.id + ".fbx";
            File.Copy(source, destFbx, true);
            AssetDatabase.ImportAsset(destFbx, ImportAssetOptions.ForceUpdate);
            ConfigureImporter(destFbx);

            entries[i] = new CharacterLookEntry
            {
                id = spec.id,
                displayName = spec.id,
                model = AssetDatabase.LoadAssetAtPath<GameObject>(destFbx),
                height = spec.height
            };
            Debug.Log("[PlayerSkinSetup] " + spec.id + " <- " + source);
        }

        catalog.skins = entries;
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[PlayerSkinSetup] Catalog updated at " + CatalogPath);
    }

    public static string ResolveUploadsDirectory()
    {
        string env = System.Environment.GetEnvironmentVariable(EnvUploads);
        if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(env))
            return env;

        const string projectUploads = "Assets/Characters/PlayerSkins/Uploads~";
        if (Directory.Exists(projectUploads))
            return Path.GetFullPath(projectUploads);

        return null;
    }

    private static void ConfigureImporter(string fbxPath)
    {
        var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
        if (importer == null)
            return;

        importer.isReadable = true;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importBlendShapes = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.meshCompression = ModelImporterMeshCompression.Off;
        importer.optimizeGameObjects = false;
        importer.addCollider = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        importer.SaveAndReimport();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
            return;
        string parent = Path.GetDirectoryName(path).Replace("\\", "/");
        string folder = Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, folder);
    }
}