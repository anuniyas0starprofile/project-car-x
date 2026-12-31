using System;
using System.Collections.Generic;
using Roadster;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace RoadsterEditor
{
    public static class WindowsWorldBake
    {
        public const string ScenePath = "Assets/Scenes/Switzerland/BrienzPcBaked.unity";
        const string Folder = "Assets/Settings/Windows/BrienzBake";
        const string AssetsPath = Folder + "/Scenery.asset";
        const string SettingsPath = Folder + "/Lighting.asset";

        [MenuItem("Roadster/Bake Windows scenery", priority = 5)]
        public static void GenerateAndBake()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                throw new InvalidOperationException("Switch the Unity build target to Windows before generating this scene.");
            WindowsRenderAssets.Prepare();
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Settings/Windows", "BrienzBake");
            if (AssetDatabase.LoadMainAssetAtPath(AssetsPath) || AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                throw new InvalidOperationException("This bake already has scene assets. Use RebuildLighting to repeat the bake.");

            Scene scene = EditorSceneManager.OpenScene(PrototypeBuild.ScenePath, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Failed to save the separate Windows scene.");
            var source = new GameObject("Temporary scenery for baking");
            var baked = new GameObject("Baked Windows scenery").AddComponent<PcBakedWorld>();
            var roadShader = Shader.Find("Universal Render Pipeline/Lit");
            var network = new AlpineNetwork();
            new SwissLandscape(network, source.transform, roadShader).Generate();
            var settings = CreateLightingSettings();
            AssetDatabase.CreateAsset(settings, SettingsPath);
            Lightmapping.lightingSettings = settings;
            var asset = new Mesh { name = "Brienz baked scenery assets" };
            AssetDatabase.CreateAsset(asset, AssetsPath);
            var materials = new HashSet<Material>();
            var textures = new HashSet<Texture>();
            int count = 0;
            foreach (var original in source.GetComponentsInChildren<MeshRenderer>())
            {
                if (!PcBakedWorld.SupportsBake(original)) continue;
                CopyRenderer(original, baked.transform, materials, textures, ++count);
            }
            UnityEngine.Object.DestroyImmediate(source);
            AddProbes(network, baked.transform);
            CreateOcclusionArea(baked.transform, "Interlaken", new Vector3(-350, 15, -25), new Vector3(216, 34, 180));
            CreateOcclusionArea(baked.transform, "Zürich", new Vector3(494, 15, 19), new Vector3(250, 34, 192));
            CreateOcclusionArea(baked.transform, "Lucerne", new Vector3(490, 15, 220), new Vector3(208, 34, 156));
            CreateOcclusionArea(baked.transform, "Brienz lakeside", new Vector3(0, 12, 0), new Vector3(252, 28, 237));
            var sun = new GameObject("Alpine mixed sun").AddComponent<Light>();
            sun.transform.SetParent(baked.transform, false);
            sun.type = LightType.Directional;
            sun.lightmapBakeType = LightmapBakeType.Mixed;
            sun.intensity = .72f;
            sun.color = new Color(1, .94f, .84f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(38, -56, 0);
            RenderSettings.sun = sun;
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>("Assets/Settings/AlpineSky.mat");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = .74f;
            baked.Configure(sun, count);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Prepared {count} baked scenery renderers.");
            RebuildLighting();
        }

        public static void RebuildLighting()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (!Lightmapping.Bake())
                throw new InvalidOperationException("The Unity CPU lightmap bake failed.");
            if (!Lightmapping.lightingDataAsset)
                throw new InvalidOperationException("Unity did not save a lighting data asset.");
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene);
            StaticOcclusionCulling.smallestOccluder = 8;
            StaticOcclusionCulling.smallestHole = 1.5f;
            StaticOcclusionCulling.backfaceThreshold = 100;
            if (!StaticOcclusionCulling.Compute())
                throw new InvalidOperationException("Unity did not compute the static visibility data.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"Windows bake saved {LightmapSettings.lightmaps.Length} lightmaps.");
        }

#pragma warning disable CS0618 // The Intel UHD editor falls back from the GPU lightmapper.
        static LightingSettings CreateLightingSettings() => new LightingSettings
        {
            name = "Brienz baked indirect daylight",
            lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
            bakedGI = true,
            realtimeGI = false,
            mixedBakeMode = MixedLightingMode.IndirectOnly,
            directionalityMode = LightmapsMode.NonDirectional,
            lightmapResolution = 2,
            lightmapMaxSize = 1024,
            lightmapPadding = 2,
            directSampleCount = 16,
            indirectSampleCount = 32,
            environmentSampleCount = 16,
            maxBounces = 2,
            ao = true,
            aoMaxDistance = 2
        };
#pragma warning restore CS0618

        static void CopyRenderer(MeshRenderer original, Transform parent, HashSet<Material> materials,
            HashSet<Texture> textures, int id)
        {
            var obj = new GameObject(original.name);
            obj.transform.SetParent(parent, false);
            obj.transform.SetPositionAndRotation(original.transform.position, original.transform.rotation);
            obj.transform.localScale = original.transform.lossyScale;
            Mesh mesh = original.GetComponent<MeshFilter>().sharedMesh;
            mesh.name = $"{id:000} {original.name}";
            bool terrain = original.name == "Alpine terrain";
            if (terrain)
            {
                Bounds bounds = mesh.bounds;
                Vector3[] vertices = mesh.vertices;
                var secondary = new Vector2[vertices.Length];
                for (int i = 0; i < vertices.Length; i++)
                    secondary[i] = new Vector2(Mathf.InverseLerp(bounds.min.x, bounds.max.x, vertices[i].x),
                        Mathf.InverseLerp(bounds.min.z, bounds.max.z, vertices[i].z));
                mesh.uv2 = secondary;
            }
            else Unwrapping.GenerateSecondaryUVSet(mesh);
            AssetDatabase.AddObjectToAsset(mesh, AssetsPath);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            Material material = original.sharedMaterial;
            if (materials.Add(material))
            {
                foreach (string property in material.GetTexturePropertyNames())
                {
                    Texture texture = material.GetTexture(property);
                    if (texture && !AssetDatabase.Contains(texture) && textures.Add(texture))
                        AssetDatabase.AddObjectToAsset(texture, AssetsPath);
                }
                AssetDatabase.AddObjectToAsset(material, AssetsPath);
            }
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = original.shadowCastingMode;
            renderer.receiveGI = ReceiveGI.Lightmaps;
            renderer.scaleInLightmap = terrain ? .28f : .65f;
            StaticEditorFlags flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic;
            if (!terrain && original.shadowCastingMode != ShadowCastingMode.Off) flags |= StaticEditorFlags.OccluderStatic;
            GameObjectUtility.SetStaticEditorFlags(obj, flags);
        }

        static void AddProbes(AlpineNetwork network, Transform parent)
        {
            var probes = new GameObject("Roadside and city light probes").AddComponent<LightProbeGroup>();
            probes.transform.SetParent(parent, false);
            var positions = new List<Vector3>();
            var used = new HashSet<Vector2Int>();
            foreach (AlpineRoute road in network.Roads)
            for (float distance = 9; distance < road.Length - 6; distance += road.IsUrban ? 26 : 35)
            {
                Pose pose = road.PoseAtDistance(distance);
                Vector3 sideways = pose.rotation * Vector3.right;
                var cell = new Vector2Int(Mathf.RoundToInt(pose.position.x / 15), Mathf.RoundToInt(pose.position.z / 15));
                if (!used.Add(cell)) continue;
                positions.Add(pose.position - sideways * 3.1f + Vector3.up * .7f);
                positions.Add(pose.position + sideways * 3.1f + Vector3.up * 1.8f);
                positions.Add(pose.position + Vector3.up * 6.4f);
            }
            for (int i = 0; i < 4; i++)
            {
                var outer = new Vector3(i % 2 == 0 ? -530 : 675, 2, i < 2 ? -350 : 340);
                positions.Add(outer);
                positions.Add(outer + Vector3.up * 110);
            }
            probes.probePositions = positions.ToArray();
            Debug.Log($"Placed {positions.Count} light probes.");
        }

        static void CreateOcclusionArea(Transform parent, string label, Vector3 center, Vector3 size)
        {
            var area = new GameObject(label + " camera visibility volume").AddComponent<OcclusionArea>();
            area.transform.SetParent(parent, false);
            area.transform.position = center;
            area.size = size;
        }
    }
}
