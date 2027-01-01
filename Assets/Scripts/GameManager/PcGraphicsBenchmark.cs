#if UNITY_STANDALONE_WIN
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Roadster
{
    [DefaultExecutionOrder(100)]
    sealed class PcGraphicsBenchmark : MonoBehaviour
    {
        readonly List<float> frameTimes = new List<float>(2048);
        string output;
        string screenshot;
        bool highOnly;
        bool reportWritten;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfRequested()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-roadster-benchmark");
            if (index < 0 || index + 1 >= arguments.Length) return;
            var game = FindAnyObjectByType<SwissPrototype>();
            if (!game) return;
            var run = game.gameObject.AddComponent<PcGraphicsBenchmark>();
            run.output = arguments[index + 1];
            run.highOnly = Array.IndexOf(arguments, "-roadster-high-only") >= 0;
            int image = Array.IndexOf(arguments, "-roadster-screenshot");
            if (image >= 0 && image + 1 < arguments.Length) run.screenshot = Path.GetFullPath(arguments[image + 1]);
        }

        IEnumerator Start()
        {
            output = Path.GetFullPath(output);
            StartCoroutine(Timeout());
            var game = GetComponent<SwissPrototype>();
            if (!game.Car || game.Car.GetComponentsInChildren<WheelCollider>().Length != 4)
                throw new InvalidOperationException("The original four-wheel vehicle did not initialize.");
            game.StartRoute(0);
            yield return new WaitForSecondsRealtime(1.5f);
            game.ChangeCamera();
            if (game.CameraView != "BONNET") throw new InvalidOperationException("Bonnet camera failed.");
            game.ChangeCamera();
            if (game.CameraView != "COCKPIT") throw new InvalidOperationException("Cockpit camera failed.");
            game.ChangeCamera();
            game.SetRoomRace("benchmark-smoke", 0, 0, 0, false, "ridge", 0, 4, 1, 2);
            yield return new WaitForSecondsRealtime(.5f);
            if (!game.InRace || game.Car.GetComponent<Rigidbody>().position.x >= -1400)
                throw new InvalidOperationException("The original race route did not initialize.");
            yield return new WaitForSecondsRealtime(2);
            game.SetRoomRace(null, 0, 0, 0, false, "ridge", 0, 4, 0, 0);
            yield return new WaitForSecondsRealtime(.5f);
            if (game.InRace || game.Car.GetComponent<Rigidbody>().position.x <= -1400)
                throw new InvalidOperationException("The original free-drive route did not recover.");
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Application.runInBackground = true;
            game.Conditions.SetBenchmarkDaylight();
            var density = game.People.Population;
            if (density == PedestrianLife.Density.Off) game.People.SetBenchmarkDensity(PedestrianLife.Density.Standard);
            File.WriteAllText(output, $"{SystemInfo.processorType} | {SystemInfo.graphicsDeviceName} | " +
                $"{SystemInfo.systemMemorySize} MB | {Screen.width}x{Screen.height} | Brienz and Ridge smoke passed\n");
            CheckBake();
            CheckScenery(game);
            CheckSurfaces(game);
            CheckUrbanDetails();
            var savedQuality = game.Graphics;
            if (highOnly) SelectHigh(game);
            for (int i = 0; i < (highOnly ? 1 : 3); i++)
            {
                if (!highOnly) game.CycleGraphics();
                yield return Measure(game, 0);
                yield return Measure(game, 4);
            }
            if (!string.IsNullOrEmpty(screenshot))
            {
                SelectHigh(game);
                yield return Capture(game);
            }
            CheckStreetMotion(game);
            if (density == PedestrianLife.Density.Off) game.People.SetBenchmarkDensity(density);
            while (game.Graphics != savedQuality) game.CycleGraphics();
            yield return CheckWeather(game);
            reportWritten = true;
            Application.Quit();
        }

        void CheckStreetMotion(SwissPrototype game)
        {
            int steps = game.People.GroundedAnimationFrames;
            int rides = game.GetComponent<StreetLife>().BicycleAnimationSamples;
            if (steps == 0 || rides == 0)
                throw new InvalidOperationException("Pedestrian foot placement or cyclist pose animation did not run.");
            File.AppendAllText(output, $"{steps} planted-foot pose corrections and {rides} cyclist pose updates.\n");
        }

        void CheckScenery(SwissPrototype game)
        {
            var mountain = GameObject.Find("Eroded Alpine peak 1");
            var forest = GameObject.Find("Detailed spruce boughs");
            bool rear = Array.Exists(game.Car.GetComponentsInChildren<MeshRenderer>(),
                renderer => renderer.name.StartsWith("Rear LED lens", StringComparison.Ordinal));
            if (!mountain || !forest || !rear ||
                !Resources.Load<GameObject>("PcVehicles/Traffic/TouringSedan"))
                throw new InvalidOperationException("One of the detailed PC models did not load.");
            if (mountain.GetComponent<MeshCollider>() || forest.GetComponent<MeshCollider>() ||
                game.Car.GetComponentsInChildren<WheelCollider>().Length != 4)
                throw new InvalidOperationException("The visual upgrade affected the expected collision configuration.");
            File.AppendAllText(output, "Detailed mountain, spruce, Roadster and traffic meshes loaded.\n");
        }

        void CheckSurfaces(SwissPrototype game)
        {
            var meadow = game.GetComponent<PcRoadsideGrass>();
            var baked = FindAnyObjectByType<PcBakedWorld>();
            var road = GameObject.Find("Driveable asphalt")?.GetComponent<MeshRenderer>();
            var water = GameObject.Find("Lake Brienz")?.GetComponent<MeshRenderer>();
            bool texturedMeadow = Array.Exists(baked.GetComponentsInChildren<MeshRenderer>(), renderer =>
                renderer.name == "Alpine terrain" && renderer.sharedMaterial.mainTexture &&
                renderer.sharedMaterial.mainTexture.name == "Meadow, dry grass and exposed soil");
            if (!meadow || meadow.ClusterCount == 0 || !texturedMeadow || !road ||
                !road.sharedMaterial.IsKeywordEnabled("_DETAIL_MULX2") ||
                !water || !water.sharedMaterial.GetTexture("_RippleMap"))
                throw new InvalidOperationException("The upgraded meadow, asphalt or lake materials failed to load.");
            File.AppendAllText(output, $"Meadow textures, {meadow.ClusterCount} grass clusters, asphalt detail and lake ripple normals loaded.\n");
        }

        void CheckUrbanDetails()
        {
            foreach (string name in new[] { "Framed shop entrances", "Recessed masonry windows",
                "Granite curb stone edging", "Storm drain plates", "Bridge steel stringers", "Bridge deck fascia and pier caps" })
            {
                var detail = GameObject.Find(name);
                if (!detail || !detail.GetComponent<MeshRenderer>() || detail.GetComponent<Collider>())
                    throw new InvalidOperationException($"Expected render-only mesh is missing: {name}.");
            }
            File.AppendAllText(output, "City façade, curb, drainage and bridge meshes loaded without additional colliders.\n");
        }

        void CheckBake()
        {
            var baked = FindAnyObjectByType<PcBakedWorld>();
            var probes = LightmapSettings.lightProbes;
            int lightmaps = LightmapSettings.lightmaps.Length;
            if (!baked || !probes || probes.count == 0 || lightmaps == 0)
                throw new InvalidOperationException("The player did not load the Windows lightmaps and light probes.");
            int litRenderers = 0;
            foreach (var renderer in baked.GetComponentsInChildren<MeshRenderer>())
                if (renderer.lightmapIndex >= 0 && renderer.lightmapIndex < lightmaps) litRenderers++;
            if (litRenderers == 0 || !Camera.main || !Camera.main.useOcclusionCulling)
                throw new InvalidOperationException("The baked scenery or camera occlusion is inactive.");
            LightProbes.GetInterpolatedProbe(Camera.main.transform.position, null, out var lighting);
            if (!float.IsFinite(lighting[0, 0]) || lighting[0, 0] <= 0)
                throw new InvalidOperationException("The roadside light probes returned no indirect light.");
            File.AppendAllText(output, $"Loaded {lightmaps} lightmaps, {litRenderers} lightmapped renderers and " +
                $"{probes.count} light probes. Camera occlusion enabled.\n");
        }

        static void SelectHigh(SwissPrototype game)
        {
            while (game.GraphicsLabel != "HIGH") game.CycleGraphics();
        }

        IEnumerator Capture(SwissPrototype game)
        {
            game.StartRoute(4);
            AlpineRoute road = game.Network.Roads[12];
            Pose pose = road.PoseAtDistance(62);
            Transform car = game.Car.transform;
            game.Car.Recover(pose.position + pose.rotation * Vector3.right * 2.12f + Vector3.up * .19f, pose.rotation);
            yield return new WaitForSecondsRealtime(1.8f);
            game.GetComponent<StreetLife>().StageCityCyclist(road, 68.7f);
            car.GetComponent<Rigidbody>().linearVelocity = pose.rotation * Vector3.forward * 10;
            yield return new WaitForSecondsRealtime(.4f);
            var camera = Camera.main;
            var chase = camera.GetComponent<ChaseRig>();
            chase.enabled = false;
            Vector3 forward = pose.rotation * Vector3.forward;
            Vector3 side = pose.rotation * Vector3.right;
            Vector3 target = car.position + forward * 3.6f + Vector3.up * 1.3f;
            Vector3 sidewalk = car.position + side * 5.75f - forward * 4.6f + Vector3.up * 2.5f;
            Vector3 alongView = sidewalk - target;
            const int captureLayers = 1 | (1 << TrafficContact.Layer);
            if (Physics.SphereCast(target, .19f, alongView.normalized, out var obstacle,
                alongView.magnitude, captureLayers, QueryTriggerInteraction.Ignore))
                sidewalk = target + alongView.normalized * Mathf.Max(1, obstacle.distance - .31f) + Vector3.up * .5f;
            camera.transform.SetPositionAndRotation(sidewalk, Quaternion.LookRotation(target - sidewalk));
            camera.fieldOfView = 61;
            yield return null;
            ScreenCapture.CaptureScreenshot(screenshot);
            float expires = Time.unscaledTime + 5;
            while (!File.Exists(screenshot) && Time.unscaledTime < expires) yield return null;
            chase.enabled = true;
            if (!File.Exists(screenshot)) throw new IOException("The Windows player could not save the screenshot.");
        }

        IEnumerator Timeout()
        {
            yield return new WaitForSecondsRealtime(120);
            Debug.LogError("Roadster benchmark timed out.");
            Application.Quit(1);
        }

        IEnumerator Measure(SwissPrototype game, int roadIndex)
        {
            AlpineRoute route = roadIndex == 4 ? game.Network.Roads[12] : game.Network.StartRoad(roadIndex);
            game.StartRoute(roadIndex);
            frameTimes.Clear();
            float start = Time.unscaledTime;
            float duration = 9;
            while (Time.unscaledTime - start < duration)
            {
                float elapsed = Time.unscaledTime - start;
                Pose pose = route.PoseAtDistance(10 + elapsed * 14);
                Vector3 offset = pose.rotation * Vector3.right * 2.12f + Vector3.up * .19f;
                game.Car.Recover(pose.position + offset, pose.rotation);
                if (elapsed >= 3) frameTimes.Add(Time.unscaledDeltaTime * 1000);
                yield return null;
            }
            if (frameTimes.Count < 10) throw new InvalidOperationException("Insufficient frame samples.");
            frameTimes.Sort();
            float median = frameTimes[frameTimes.Count / 2];
            float p95 = frameTimes[(int)((frameTimes.Count - 1) * .95f)];
            File.AppendAllText(output, FormattableString.Invariant(
                $"{game.GraphicsLabel} | {route.Name} | median {median:F1} ms ({1000 / median:F1} FPS) | p95 {p95:F1} ms | {frameTimes.Count} frames\n"));
        }

        IEnumerator CheckWeather(SwissPrototype game)
        {
            game.StartRoute(0);
            foreach ((float sample, string caption) in new[] { (1.52f, "Rain"), (2.66f, "Fog"), (3.6f, "Snowfall") })
            {
                game.Conditions.SetBenchmarkWeather(sample);
                yield return new WaitForSecondsRealtime(.8f);
                if (!game.Conditions.Caption.Contains(caption))
                    throw new InvalidOperationException("Weather smoke test failed to display " + caption);
            }
            File.AppendAllText(output, "Rain, fog and snowfall transitions passed.\n");
        }

        void OnApplicationQuit()
        {
            if (!reportWritten && !string.IsNullOrEmpty(output))
                File.AppendAllText(output, "Benchmark interrupted.\n");
        }
    }
}
#endif
