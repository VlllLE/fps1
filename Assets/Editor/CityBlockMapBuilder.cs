using FpsMaps.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FpsMaps.CityBlock.EditorTools
{
    /// <summary>Builds Assets/Scenes/CityBlock.unity from <see cref="CityBlockLayout"/>: a war-torn downtown square under an overcast sky.</summary>
    public static class CityBlockMapBuilder
    {
        [MenuItem("Tools/Maps/Build City Block")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Build();
        }

        [MenuItem("Tools/Maps/Open City Block")]
        public static void OpenFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CityBlockLayout.ScenePath) == null)
            {
                BuildFromMenu();
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(CityBlockLayout.ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tools/Maps/Enter City Block Play Mode")]
        public static void OpenAndPlay()
        {
            OpenFromMenu();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(CityBlockLayout.ScenePath) != null)
                EditorApplication.isPlaying = true;
        }

        /// <summary>CLI: -batchmode -executeMethod FpsMaps.CityBlock.EditorTools.CityBlockMapBuilder.BuildBatch</summary>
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
            CityBlockMapAssets.EnsureAll();
            var cfg = new TacticalSceneConfig
            {
                Name = "CityBlock",
                ScenePath = CityBlockLayout.ScenePath,
                Data = CityBlockLayout.Create(),
                MaterialOf = b => CityBlockMapAssets.For((CityBlockSurface)b.Surface),
                CastsShadow = b => (CityBlockSurface)b.Surface != CityBlockSurface.Skyline
                    && (CityBlockSurface)b.Surface != CityBlockSurface.Lamp
                    && (CityBlockSurface)b.Surface != CityBlockSurface.Beacon
                    && (CityBlockSurface)b.Surface != CityBlockSurface.Glass
                    && (CityBlockSurface)b.Surface != CityBlockSurface.GlassBroken,
                Lighting = BuildLighting
            };
            return TacticalSceneBuilder.Build(cfg);
        }

        private static void BuildLighting(Transform g)
        {
            RenderSettings.skybox = CityBlockMapAssets.Skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.5f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.48f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.2f, 0.18f);
            RenderSettings.ambientIntensity = 0.85f;
            RenderSettings.reflectionIntensity = 0.4f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0048f;
            RenderSettings.fogColor = new Color(0.55f, 0.54f, 0.52f);

            Light sun = TacticalSceneBuilder.AddSun(g, "Overcast Sun", new Vector3(38f, 200f, 0f), new Color(1f, 0.92f, 0.82f), 0.95f, true);
            RenderSettings.sun = sun;
            TacticalSceneBuilder.AddSun(g, "Sky Fill Light", new Vector3(50f, 40f, 0f), new Color(0.55f, 0.6f, 0.7f), 0.35f, false);
        }
    }
}
