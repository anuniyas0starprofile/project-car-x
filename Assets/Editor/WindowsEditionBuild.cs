using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RoadsterEditor
{
    public static class WindowsEditionBuild
    {
        public static void Build()
        {
            if (!File.Exists(WindowsWorldBake.ScenePath))
                throw new InvalidOperationException("Bake the Windows scenery from the Roadster menu before building.");
            string output = Environment.GetEnvironmentVariable("ROADSTER_PC_OUTPUT") ??
                "Builds/StreetLifeWindows/RoadsterWorldTour.exe";
            output = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                target = BuildTarget.StandaloneWindows64,
                scenes = new[] { WindowsWorldBake.ScenePath },
                locationPathName = output
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Windows build failed: {report.summary.totalErrors} errors.");
            Debug.Log($"Windows build succeeded at {output}");
        }

        [MenuItem("Roadster/Build Windows Edition", priority = 4)]
        public static void BuildCinematic()
        {
            WindowsRenderAssets.Prepare();
            const string path = "Assets/Resources/PcClearCoat.mat";
            var shader = Shader.Find("Universal Render Pipeline/Complex Lit");
            if (!shader) throw new InvalidOperationException("URP Complex Lit is unavailable.");
            if (!AssetDatabase.LoadAssetAtPath<Material>(path))
            {
                var clearCoat = new Material(shader);
                clearCoat.EnableKeyword("_CLEARCOAT");
                clearCoat.SetFloat("_ClearCoatMask", .85f);
                clearCoat.SetFloat("_ClearCoatSmoothness", .91f);
                AssetDatabase.CreateAsset(clearCoat, path);
                AssetDatabase.SaveAssets();
            }
            AddLitVariants();
            AddPostProcessingProfile();
            Build();
        }

        static void AddPostProcessingProfile()
        {
            const string path = "Assets/Resources/PcVolume.asset";
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(path)) return;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.Neutral;
            var color = profile.Add<ColorAdjustments>(true);
            color.contrast.value = 7;
            color.saturation.value = -6;
            profile.Add<WhiteBalance>(true);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = .18f;
            bloom.threshold.value = 1.15f;
            bloom.scatter.value = .55f;
            bloom.maxIterations.value = 3;
            var motion = profile.Add<MotionBlur>(true);
            motion.intensity.value = .075f;
            motion.clamp.value = .018f;
            foreach (VolumeComponent component in profile.components)
                AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        static void AddLitVariants()
        {
            const string glassPath = "Assets/Resources/PcGlass.mat";
            const string asphaltPath = "Assets/Resources/PcAsphalt.mat";
            const string pinePath = "Assets/Resources/PcPineCutout.mat";
            const string meadowPath = "Assets/Resources/PcMeadowTufts.mat";
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            if (!lit) throw new InvalidOperationException("URP Lit is unavailable.");
            if (!AssetDatabase.LoadAssetAtPath<Material>(glassPath))
            {
                var glass = new Material(lit);
                glass.SetFloat("_Surface", 1);
                glass.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One);
                glass.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                glass.SetFloat("_ZWrite", 0);
                glass.SetOverrideTag("RenderType", "Transparent");
                glass.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                glass.EnableKeyword("_NORMALMAP");
                glass.SetShaderPassEnabled("ShadowCaster", false);
                AssetDatabase.CreateAsset(glass, glassPath);
            }
            var asphalt = AssetDatabase.LoadAssetAtPath<Material>(asphaltPath);
            if (!asphalt)
            {
                asphalt = new Material(lit);
                AssetDatabase.CreateAsset(asphalt, asphaltPath);
            }
            if (!asphalt.IsKeywordEnabled("_DETAIL_MULX2"))
            {
                asphalt.EnableKeyword("_NORMALMAP");
                asphalt.EnableKeyword("_METALLICSPECGLOSSMAP");
                asphalt.EnableKeyword("_DETAIL_MULX2");
                EditorUtility.SetDirty(asphalt);
            }
            if (!AssetDatabase.LoadAssetAtPath<Material>(pinePath))
            {
                var pine = new Material(lit);
                pine.SetFloat("_AlphaClip", 1);
                pine.SetFloat("_Cutoff", .26f);
                pine.SetFloat("_Cull", (float)CullMode.Off);
                pine.SetFloat("_Smoothness", .18f);
                pine.SetOverrideTag("RenderType", "TransparentCutout");
                pine.EnableKeyword("_ALPHATEST_ON");
                pine.renderQueue = (int)RenderQueue.AlphaTest;
                AssetDatabase.CreateAsset(pine, pinePath);
            }
            if (!AssetDatabase.LoadAssetAtPath<Material>(meadowPath))
            {
                Shader grass = Shader.Find("Roadster/PC Alpine Grass");
                if (!grass) throw new InvalidOperationException("The alpine grass shader did not import.");
                var tufts = new Material(grass) { enableInstancing = true };
                AssetDatabase.CreateAsset(tufts, meadowPath);
            }
            const string glazingPath = "Assets/Resources/PcCityGlazing.mat";
            if (!AssetDatabase.LoadAssetAtPath<Material>(glazingPath))
            {
                var glazing = new Material(lit);
                glazing.SetFloat("_SmoothnessTextureChannel", 1);
                glazing.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                AssetDatabase.CreateAsset(glazing, glazingPath);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
