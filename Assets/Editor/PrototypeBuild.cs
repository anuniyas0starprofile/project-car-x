using System;
using System.IO;
using Roadster;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RoadsterEditor
{
    public static class PrototypeBuild
    {
        public const string ScenePath = "Assets/Scenes/Switzerland/Brienz.unity";
        const string SkyPath = "Assets/Settings/AlpineSky.mat";
        const string VehiclePath = "Assets/Art/Vehicles/RoadsterBody.fbx";
        const string WebPath = "Builds/Web";
        const string AndroidPath = "Builds/Android/RoadsterWorldTour.apk";

        [MenuItem("Roadster/Open Swiss Prototype", priority = 1)]
        static void OpenScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(ScenePath)) CreateScene();
            else EditorSceneManager.OpenScene(ScenePath);
        }

        public static void PrepareBatch()
        {
            if (!File.Exists(ScenePath)) CreateScene();
            ConfigureWeb();
        }

        static void CreateScene()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader proceduralSky = Shader.Find("Skybox/Procedural");
            var car = AssetDatabase.LoadAssetAtPath<GameObject>(VehiclePath);
            if (!lit || !proceduralSky || !car)
                throw new InvalidOperationException("URP Lit, the procedural sky shader, and the roadster FBX must import before creating the scene.");
            Material sky = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
            if (!sky)
            {
                sky = new Material(proceduralSky) { name = "Alpine Sky" };
                sky.SetFloat("_AtmosphereThickness", .91f);
                sky.SetFloat("_SunSize", .029f);
                sky.SetFloat("_Exposure", 1.16f);
                sky.SetColor("_SkyTint", new Color(.64f, .79f, .9f));
                sky.SetColor("_GroundColor", new Color(.48f, .60f, .65f));
                AssetDatabase.CreateAsset(sky, SkyPath);
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Brienz Alpine Loop").AddComponent<SwissPrototype>().Configure(lit, sky, car);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException($"Unable to save {ScenePath}");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        static void ConfigureWeb()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.initialMemorySize = 128;
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.stripEngineCode = true;
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Roadster/Build Web Prototype", priority = 2)]
        public static void BuildWeb()
        {
            PrepareBatch();
            string outputPath = Environment.GetEnvironmentVariable("ROADSTER_WEB_OUTPUT");
            if (string.IsNullOrWhiteSpace(outputPath)) outputPath = WebPath;
            Directory.CreateDirectory(outputPath);
            var build = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = BuildTarget.WebGL,
                locationPathName = outputPath,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(build);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Web build {report.summary.result} ({report.summary.totalErrors} errors).");
            Debug.Log($"Roadster Web build ready at {report.summary.outputPath}. {report.summary.totalSize:N0} bytes.");
        }

        [MenuItem("Roadster/Build Android Prototype", priority = 3)]
        public static void BuildAndroid()
        {
            if (!File.Exists(ScenePath)) CreateScene();
            string outputPath = Environment.GetEnvironmentVariable("ROADSTER_ANDROID_OUTPUT");
            if (string.IsNullOrWhiteSpace(outputPath)) outputPath = AndroidPath;
            outputPath = Path.GetFullPath(outputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            EditorUserBuildSettings.buildAppBundle = false;
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                target = BuildTarget.Android,
                locationPathName = outputPath,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"Android build {report.summary.result} ({report.summary.totalErrors} errors).");
            Debug.Log($"Roadster Android APK ready at {report.summary.outputPath}. {report.summary.totalSize:N0} bytes.");
        }

        [PostProcessBuild]
        public static void ConfigureMobileCanvas(BuildTarget target, string outputPath)
        {
            if (target != BuildTarget.WebGL || PlayerSettings.WebGL.template != "APPLICATION:Default") return;
            string path = Path.Combine(outputPath, "index.html");
            string page = File.ReadAllText(path);
            const string mobileSetup = "canvas.className = \"unity-mobile\";";
            if (!page.Contains(mobileSetup))
                throw new InvalidOperationException("The default Web template's mobile canvas setup has changed.");
            page = page.Replace(mobileSetup,
                mobileSetup + "\n        canvas.style.touchAction = 'none';");
            page = page.Replace("if (/iPhone|iPad|iPod|Android/i.test(navigator.userAgent))",
                "if (/iPhone|iPad|iPod|Android/i.test(navigator.userAgent) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1))");
            page = page.Replace("script.onload = () => {",
                "script.onload = async () => {\n        const landscape = matchMedia('(orientation: landscape)');\n" +
                "        if (canvas.classList.contains('unity-mobile')) {\n" +
                "          if (!landscape.matches) await new Promise(resolve => landscape.addEventListener('change', resolve, { once: true }));\n" +
                "          const pixels = Math.max(1, canvas.clientWidth * canvas.clientHeight);\n" +
                "          config.devicePixelRatio = Math.max(1, Math.min(window.devicePixelRatio || 1, 1.6, Math.sqrt(1500000 / pixels)));\n" +
                "        }");
            page = page.Replace("</head>", "  <script src=\"roadster-browser.js\" defer></script>\n  </head>");
            const string unityReady = "}).then((unityInstance) => {";
            if (!page.Contains(unityReady))
                throw new InvalidOperationException("The default Web template's Unity startup callback has changed.");
            page = page.Replace(unityReady, unityReady +
                "\n          window.roadsterStartGame = () => unityInstance.SendMessage('Brienz Alpine Loop', 'Restart');" +
                "\n          window.roadsterRooms?.attachGame(window.roadsterStartGame);");
            File.WriteAllText(path, page);
            File.Copy("Assets/Plugins/RoadsterWeb/Browser.js.txt", Path.Combine(outputPath, "roadster-browser.js"), true);
            File.Copy("Assets/Resources/RaceRules.json", Path.Combine(outputPath, "race-rules.json"), true);
        }
    }
}

