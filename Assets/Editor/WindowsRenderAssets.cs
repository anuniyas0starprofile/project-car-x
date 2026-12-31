using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RoadsterEditor
{
    static class WindowsRenderAssets
    {
        const string DirectoryPath = "Assets/Settings/Windows";

        public static void Prepare()
        {
            const string pipelinePath = DirectoryPath + "/RoadsterWindowsURP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (!pipeline)
            {
                if (!AssetDatabase.IsValidFolder(DirectoryPath)) AssetDatabase.CreateFolder("Assets/Settings", "Windows");
                if (GraphicsSettings.defaultRenderPipeline is not UniversalRenderPipelineAsset source ||
                    source.rendererDataList.Length == 0 || source.rendererDataList[0] is not UniversalRendererData sourceRenderer)
                    throw new InvalidOperationException("The source project must use the URP forward renderer.");

                var renderer = UnityEngine.Object.Instantiate(sourceRenderer);
                renderer.name = "Roadster Windows Forward";
                AssetDatabase.CreateAsset(renderer, DirectoryPath + "/RoadsterWindowsRenderer.asset");
                AddEffects(renderer);
                pipeline = UnityEngine.Object.Instantiate(source);
                pipeline.name = "Roadster Windows URP";
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
                var properties = new SerializedObject(pipeline);
                properties.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                properties.FindProperty("m_SoftShadowsSupported").boolValue = true;
                properties.FindProperty("m_SoftShadowQuality").intValue = (int)SoftShadowQuality.Low;
                properties.FindProperty("m_RequireDepthTexture").boolValue = true;
                properties.ApplyModifiedPropertiesWithoutUndo();
            }

            var renderSettings = new SerializedObject(pipeline);
            renderSettings.FindProperty("m_OpaqueDownsampling").intValue = (int)Downsampling._2xBilinear;
            renderSettings.ApplyModifiedPropertiesWithoutUndo();
            var settings = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("ProjectSettings/QualitySettings.asset"));
            var levels = settings.FindProperty("m_QualitySettings");
            for (int i = 0; i < levels.arraySize; i++)
            {
                var level = levels.GetArrayElementAtIndex(i);
                if (level.FindPropertyRelative("name").stringValue == "PC")
                    level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipeline;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            PlayerSettings.productName = "Roadster World Tour PC";
            AssetDatabase.SaveAssets();
        }

        static void AddEffects(UniversalRendererData renderer)
        {
            var ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
            ao.name = "Half-resolution ambient occlusion";
            AssetDatabase.AddObjectToAsset(ao, renderer);
            var settings = new SerializedObject(ao).FindProperty("m_Settings");
            settings.FindPropertyRelative("Downsample").boolValue = true;
            settings.FindPropertyRelative("Source").enumValueIndex = 0;
            settings.FindPropertyRelative("NormalSamples").enumValueIndex = 0;
            settings.FindPropertyRelative("Samples").enumValueIndex = 2;
            settings.FindPropertyRelative("BlurQuality").enumValueIndex = 1;
            settings.FindPropertyRelative("Intensity").floatValue = .85f;
            settings.FindPropertyRelative("DirectLightingStrength").floatValue = .17f;
            settings.FindPropertyRelative("Radius").floatValue = .22f;
            settings.FindPropertyRelative("Falloff").floatValue = 78;
            settings.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            renderer.rendererFeatures.Add(ao);

            Shader shader = Shader.Find("Roadster/PC Atmospheric Shafts");
            if (!shader) throw new InvalidOperationException("The PC atmospheric shaft shader did not import.");
            var shafts = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            shafts.name = "Depth-filtered sunlight";
            shafts.passMaterial = new Material(shader) { name = "Alpine light scattering" };
            shafts.fetchColorBuffer = false;
            shafts.requirements = ScriptableRenderPassInput.Depth;
            shafts.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            AssetDatabase.AddObjectToAsset(shafts, renderer);
            AssetDatabase.AddObjectToAsset(shafts.passMaterial, renderer);
            renderer.rendererFeatures.Add(shafts);
            var serialized = new SerializedObject(renderer);
            var map = serialized.FindProperty("m_RendererFeatureMap");
            map.arraySize = renderer.rendererFeatures.Count;
            for (int i = 0; i < renderer.rendererFeatures.Count; i++)
            {
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(renderer.rendererFeatures[i], out _, out long id);
                map.GetArrayElementAtIndex(i).longValue = id;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
        }
    }
}
