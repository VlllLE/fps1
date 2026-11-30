using FpsMaps.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FpsMaps.Wasteland.EditorTools
{
    /// <summary>Builds Assets/Scenes/Wasteland.unity from <see cref="WastelandLayout"/>: a nuclear blast zone under an orange-brown dust sky.</summary>
    public static class WastelandMapBuilder
    {
        [MenuItem("Tools/Maps/Build Wasteland")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Build();
        }

        [MenuItem("Tools/Maps/Open Wasteland")]
        public static void OpenFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(WastelandLayout.ScenePath) == null)
            {
                BuildFromMenu();
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(WastelandLayout.ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tools/Maps/Enter Wasteland Play Mode")]
        public static void OpenAndPlay()
        {
            OpenFromMenu();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(WastelandLayout.ScenePath) != null)
                EditorApplication.isPlaying = true;
        }

        /// <summary>CLI: -batchmode -executeMethod FpsMaps.Wasteland.EditorTools.WastelandMapBuilder.BuildBatch</summary>
        public static void BuildBatch()
        {
            try
            {
                Build();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static Scene Build()
        {
            WastelandMapAssets.EnsureAll();
            var cfg = new TacticalSceneConfig
            {
                Name = "Wasteland",
                ScenePath = WastelandLayout.ScenePath,
                Data = WastelandLayout.Create(),
                MaterialOf = b => WastelandMapAssets.For((WastelandSurface)b.Surface),
                CastsShadow = b => (WastelandSurface)b.Surface != WastelandSurface.Skyline && (WastelandSurface)b.Surface != WastelandSurface.Lamp
                    && (WastelandSurface)b.Surface != WastelandSurface.Beacon && (WastelandSurface)b.Surface != WastelandSurface.Glow,
                Lighting = BuildLighting
            };
            return TacticalSceneBuilder.Build(cfg);
        }

        private static void BuildLighting(Transform g)
        {
            RenderSettings.skybox = WastelandMapAssets.Skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.4f, 0.26f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.38f, 0.26f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.18f, 0.12f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = 0.5f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0105f;
            RenderSettings.fogColor = new Color(0.74f, 0.47f, 0.27f);

            Light sun = TacticalSceneBuilder.AddSun(g, "Dust Sun", new Vector3(24f, 215f, 0f), new Color(1f, 0.6f, 0.3f), 1.35f, true);
            RenderSettings.sun = sun;
            TacticalSceneBuilder.AddSun(g, "Sky Fill Light", new Vector3(40f, 35f, 0f), new Color(0.72f, 0.5f, 0.38f), 0.3f, false);
        }
    }
}
