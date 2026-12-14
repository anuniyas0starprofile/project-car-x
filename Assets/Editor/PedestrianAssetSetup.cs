using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Roadster;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace RoadsterEditor
{
    public static class PedestrianAssetSetup
    {
        const string Root = "Assets/Resources/StreetPeople";
        static readonly string[] Variants = { "01_Sundress", "02_Resort", "03_Jogger", "04_Business", "05_Older", "06_Denim" };
        static readonly string[] Actions = { "idle", "walk", "run", "talk", "phone_talk", "sit", "flee_panic" };

        [MenuItem("Roadster/Prepare Pedestrian Assets", priority = 10)]
        public static void Prepare()
        {
            if (!AssetDatabase.IsValidFolder(Root + "/Materials")) AssetDatabase.CreateFolder(Root, "Materials");
            Dictionary<string, AnimationClip> motions = null;
            foreach (string variant in Variants)
            {
                string path = $"{Root}/Models/{variant}.fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.importAnimation = variant == Variants[0];
                importer.importCameras = false;
                importer.importLights = false;
                importer.animationCompression = ModelImporterAnimationCompression.Optimal;
                importer.optimizeGameObjects = false;
                importer.SaveAndReimport();

                Material material = PrepareMaterial(variant);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                    foreach (Material imported in renderer.sharedMaterials.Where(item => item).Distinct())
                        if (imported != material)
                            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), imported.name), material);
                ModelImporterClipAnimation[] clips = importer.importAnimation ? importer.defaultClipAnimations :
                    Array.Empty<ModelImporterClipAnimation>();
                foreach (var clip in clips)
                {
                    clip.name = ActionName(clip.name);
                    clip.loopTime = true;
                    clip.lockRootPositionXZ = true;
                    clip.lockRootHeightY = true;
                    clip.lockRootRotation = true;
                }
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
                if (motions == null)
                    motions = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                        .Where(clip => Actions.Contains(clip.name)).ToDictionary(clip => clip.name);
            }
            if (Actions.Any(action => !motions.ContainsKey(action)))
                throw new InvalidOperationException("Pedestrian animation takes missing: " +
                    string.Join(", ", Actions.Where(action => !motions.ContainsKey(action))));
            PrepareController(motions);
            AssetDatabase.SaveAssets();
            Validate();
        }

        public static void PrepareAndBuildWeb()
        {
            Prepare();
            PrototypeBuild.BuildWeb();
        }

        static string ActionName(string source)
        {
            string name = source.ToLowerInvariant();
            return Actions.OrderByDescending(action => action.Length)
                .FirstOrDefault(action => name == action || name.EndsWith("|" + action) || name.EndsWith("_" + action)) ?? source;
        }

        static Material PrepareMaterial(string variant)
        {
            string materialPath = $"{Root}/Materials/{variant}.mat";
            string normalPath = $"{Root}/Textures/{variant}_Normal.png";
            var normal = (TextureImporter)AssetImporter.GetAtPath(normalPath);
            if (normal.textureType != TextureImporterType.NormalMap)
            {
                normal.textureType = TextureImporterType.NormalMap;
                normal.SaveAndReimport();
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (!material)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = variant };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/{variant}_Base_Color.png"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath));
            material.SetFloat("_Smoothness", .24f);
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        static void PrepareController(Dictionary<string, AnimationClip> motion)
        {
            string path = Root + "/StreetAnimator.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller) return;
            controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine graph = controller.layers[0].stateMachine;
            var tree = new BlendTree { name = "Ground speed", blendParameter = "MoveSpeed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, controller);
            tree.AddChild(motion["idle"], 0);
            tree.AddChild(motion["walk"], 1.18f);
            tree.AddChild(motion["run"], 2.3f);
            graph.defaultState = graph.AddState("Locomotion");
            graph.defaultState.motion = tree;
            graph.AddState("Talk").motion = motion["talk"];
            graph.AddState("Phone").motion = motion["phone_talk"];
            graph.AddState("Sit").motion = motion["sit"];
            graph.AddState("Flee").motion = motion["flee_panic"];
        }

        public static void Validate()
        {
            foreach (string variant in Variants)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Root}/Models/{variant}.fbx");
                var meshes = model.GetComponentsInChildren<SkinnedMeshRenderer>();
                if (!model.GetComponent<Animator>() || meshes.Length != 3 ||
                    meshes.Any(mesh => mesh.bones.Length < 40 || mesh.sharedMesh.vertexCount < 100 ||
                        mesh.sharedMaterials.All(material => !material || !material.HasProperty("_BaseMap") ||
                            !material.GetTexture("_BaseMap"))))
                    throw new InvalidDataException($"{variant} requires three textured skinned meshes and an Animator.");
            }
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Root + "/StreetAnimator.controller");
            if (!controller || Actions.Any(action => !controller.animationClips.Any(clip => clip.name == action && clip.length > .2f)))
                throw new InvalidDataException("The street animator requires seven linked motions.");
            ValidateFootpaths();
            Debug.Log("Validated six pedestrian models with three skinned LODs each and seven animator motions.");
        }

        static void ValidateFootpaths()
        {
            var root = new GameObject("Pedestrian validation");
            try
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                var districts = new[]
                {
                    new CityFootpaths(AlpineNetwork.CityWest, AlpineNetwork.CityEast, AlpineNetwork.CitySouth,
                        AlpineNetwork.CityNorth, 10, root.transform, shader, station: true),
                    new CityFootpaths(AlpineNetwork.MetroWest, AlpineNetwork.MetroEast, AlpineNetwork.MetroSouth,
                        AlpineNetwork.MetroNorth, 15, root.transform, shader),
                    new CityFootpaths(AlpineNetwork.OldTownWest, AlpineNetwork.OldTownEast, AlpineNetwork.OldTownSouth,
                        AlpineNetwork.OldTownNorth, 8, root.transform, shader)
                };
                var route = new List<int>();
                int pairs = 0;
                foreach (var area in districts)
                {
                    int directedCrossings = area.Nodes.Sum(node => node.Links.Count(link => link.Signal >= 0));
                    if (directedCrossings != 16) throw new InvalidDataException("Expected eight crosswalks per city.");
                    foreach (int from in area.Destinations)
                    foreach (int to in area.Destinations)
                    {
                        if (!area.Route(from, to, route) || from != to && (route.Count == 0 || route[^1] != to))
                            throw new InvalidDataException("Two pedestrian destinations are disconnected.");
                        pairs++;
                    }
                }
                for (int step = 0; step < 72; step++)
                    if (CityFootpaths.Green(0, step * .25f) && CityFootpaths.Green(1, step * .25f))
                        throw new InvalidDataException("Conflicting pedestrian signal axes permit walking together.");
                Debug.Log($"Validated {pairs} destination pairs across three cities and 24 signalled crosswalks.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
