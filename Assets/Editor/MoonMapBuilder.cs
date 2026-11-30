using FpsMaps.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FpsMaps.Moon.EditorTools
{
    /// <summary>Builds Assets/Scenes/Moon.unity from <see cref="MoonLayout"/>: a regolith base, comms crater and crashed spaceship under a ringed gas giant.</summary>
    public static class MoonMapBuilder
    {
        [MenuItem("Tools/Maps/Build Moon")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Build();
        }

        [MenuItem("Tools/Maps/Open Moon")]
        public static void OpenFromMenu()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MoonLayout.ScenePath) == null)
            {
                BuildFromMenu();
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(MoonLayout.ScenePath, OpenSceneMode.Single);
        }

        [MenuItem("Tools/Maps/Enter Moon Play Mode")]
        public static void OpenAndPlay()
        {
            OpenFromMenu();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MoonLayout.ScenePath) != null)
                EditorApplication.isPlaying = true;
        }

        /// <summary>CLI: -batchmode -executeMethod FpsMaps.Moon.EditorTools.MoonMapBuilder.BuildBatch</summary>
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
            MoonMapAssets.EnsureAll();
            var cfg = new TacticalSceneConfig
            {
                Name = "Moon",
                ScenePath = MoonLayout.ScenePath,
                Data = MoonLayout.Create(),
                MaterialOf = b => MoonMapAssets.For((MoonSurface)b.Surface),
                CastsShadow = b =>
                {
                    var s = (MoonSurface)b.Surface;
                    return s != MoonSurface.Mountain && s != MoonSurface.Lamp && s != MoonSurface.Beacon && s != MoonSurface.Cyan && s != MoonSurface.Red;
                },
                Lighting = BuildLighting,
                Extras = BuildSky
            };
            return TacticalSceneBuilder.Build(cfg);
        }

        private static void BuildLighting(Transform g)
        {
            RenderSettings.skybox = MoonMapAssets.Skybox;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.3f, 0.32f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.25f, 0.26f, 0.34f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.12f, 0.15f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.reflectionIntensity = 0.35f;
            RenderSettings.fog = false;

            Light sun = TacticalSceneBuilder.AddSun(g, "Sun", Quaternion.LookRotation(-MoonLayout.SunDirection).eulerAngles, new Color(1f, 0.97f, 0.92f), 1.45f, true);
            RenderSettings.sun = sun;
            TacticalSceneBuilder.AddSun(g, "Gas Giant Glow", Quaternion.LookRotation(-MoonLayout.PlanetDirection).eulerAngles, new Color(1f, 0.74f, 0.5f), 0.18f, false);
        }

        private static void BuildSky(Transform sky)
        {
            var comets = new GameObject("Sky Comets");
            comets.transform.SetParent(sky, false);
            comets.AddComponent<MoonSkyComets>().Configure(MoonMapAssets.Comet);

            var dust = new GameObject("Drifting Dust");
            dust.transform.SetParent(sky, false);
            dust.transform.position = new Vector3(0f, 6f, 0f);
            var ps = dust.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 12f;
            main.startLifetime = 16f;
            main.startSpeed = 0.04f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = new Color(0.75f, 0.78f, 0.88f, 0.45f);
            main.gravityModifier = 0.004f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 350;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 22f;

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(100f, 12f, 140f);

            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = MoonMapAssets.Comet;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play();
        }
    }
}
