using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FpsMaps.EditorTools
{
    public sealed class TacticalSceneConfig
    {
        public string Name;
        public string ScenePath;
        public TacticalMapData Data;
        public Func<MapBlock, Material> MaterialOf;
        public Func<MapBlock, bool> CastsShadow;

        /// <summary>Sets RenderSettings and creates sun / sky objects under the "Lighting" group.</summary>
        public Action<Transform> Lighting;

        /// <summary>Optional extra scene objects (sky props, ambient emitters, ...).</summary>
        public Action<Transform> Extras;
    }

    /// <summary>Turns a <see cref="TacticalMapData"/> into a saved scene: blocks, lights, trigger zones, spawns, waypoints and the player.</summary>
    public static class TacticalSceneBuilder
    {
        public static Scene Build(TacticalSceneConfig cfg)
        {
            MapAssetKit.EnsureFolder("Assets/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            TacticalMapData data = cfg.Data;

            Transform lighting = Group("Lighting");
            cfg.Lighting?.Invoke(lighting);
            for (int i = 0; i < data.Lights.Count; i++)
            {
                MapLight spec = data.Lights[i];
                var go = new GameObject(spec.Name);
                go.transform.SetParent(lighting, false);
                go.transform.position = spec.Position;
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = spec.Color;
                light.intensity = spec.Intensity;
                light.range = spec.Range;
                light.shadows = LightShadows.None;
            }

            int colliders = 0;
            var groups = new Dictionary<string, Transform>();
            for (int i = 0; i < data.Blocks.Count; i++)
            {
                MapBlock b = data.Blocks[i];
                string groupName = string.IsNullOrEmpty(b.Group) ? "Misc" : b.Group;
                if (!groups.TryGetValue(groupName, out Transform parent))
                {
                    parent = Group(groupName);
                    groups[groupName] = parent;
                }

                GameObject go = GameObject.CreatePrimitive(b.Round ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                go.name = b.Name;
                go.transform.SetParent(parent, false);
                go.transform.position = b.Center;
                go.transform.rotation = Quaternion.Euler(b.Euler);
                go.transform.localScale = b.Round ? new Vector3(b.Size.x, b.Size.y * 0.5f, b.Size.z) : b.Size;
                go.isStatic = true;

                var renderer = go.GetComponent<Renderer>();
                renderer.sharedMaterial = cfg.MaterialOf(b);
                if (b.Flat || !b.Solid || (cfg.CastsShadow != null && !cfg.CastsShadow(b)))
                    renderer.shadowCastingMode = ShadowCastingMode.Off;

                Collider collider = go.GetComponent<Collider>();
                if (!b.Solid)
                {
                    if (collider != null)
                        Object.DestroyImmediate(collider);
                }
                else
                {
                    colliders++;
                }
            }

            Transform zones = Group("Zones");
            for (int i = 0; i < data.Zones.Count; i++)
            {
                MapZone z = data.Zones[i];
                var go = new GameObject(z.Name);
                go.transform.SetParent(zones, false);
                go.transform.position = z.Bounds.center;
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = z.Bounds.size;
                go.AddComponent<TacticalMapZone>().Configure(z.Kind, z.Site);
            }

            Transform spawns = Group("Spawns");
            for (int i = 0; i < data.Spawns.Count; i++)
            {
                MapSpawn s = data.Spawns[i];
                var go = new GameObject(s.Name);
                go.transform.SetParent(spawns, false);
                go.transform.position = s.Position;
                go.transform.rotation = Quaternion.Euler(0f, s.Yaw, 0f);
                go.tag = "Respawn";
            }

            Transform waypoints = Group("Waypoints");
            for (int i = 0; i < data.Waypoints.Count; i++)
            {
                MapWaypoint w = data.Waypoints[i];
                var go = new GameObject(w.Name);
                go.transform.SetParent(waypoints, false);
                go.transform.position = w.Position;
                go.AddComponent<BotWaypoint>();
            }

            cfg.Extras?.Invoke(Group("Sky"));

            int defaultLayer = LayerMask.NameToLayer("Default");
            foreach (Collider c in Object.FindObjectsByType<Collider>())
                c.gameObject.layer = defaultLayer;

            ClassLoadoutMenu.CreateDefaultClassDefinitions();
            TestRangeWeaponLoadout.EnsureWeaponConfigsOnly();
            GameObject player = TestRangePlayerSetup.ReplaceScenePlayer();
            if (player == null)
                throw new InvalidOperationException(cfg.Name + ": failed to spawn PlayerCharacter.");
            TestRangePlayerSetup.WirePlayer(player);

            if (GameObject.Find("Player") == null)
            {
                var movement = Object.FindAnyObjectByType<MovementController>();
                if (movement == null)
                    throw new InvalidOperationException(cfg.Name + ": Player is missing from the active scene.");
                movement.gameObject.name = "Player";
            }

            if (!EditorSceneManager.SaveScene(scene, cfg.ScenePath))
                throw new InvalidOperationException(cfg.Name + ": failed to save " + cfg.ScenePath);

            EnsureInBuildSettings(cfg.ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(cfg.Name + " map built: " + cfg.ScenePath + " (" + data.Blocks.Count + " blocks, " + colliders + " environment colliders, "
                + data.Spawns.Count + " spawns, " + data.Waypoints.Count + " waypoints, " + data.Zones.Count + " zones).");
            return scene;
        }

        public static void EnsureInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path != scenePath)
                    continue;
                if (!scenes[i].enabled)
                {
                    scenes[i] = new EditorBuildSettingsScene(scenePath, true);
                    EditorBuildSettings.scenes = scenes.ToArray();
                }

                return;
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static Transform Group(string name)
        {
            var go = new GameObject(name);
            go.isStatic = true;
            return go.transform;
        }

        public static Light AddSun(Transform parent, string name, Vector3 euler, Color color, float intensity, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(euler);
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            if (shadows)
                light.shadowStrength = 0.9f;
            return light;
        }
    }
}
