#if UNITY_STANDALONE_WIN
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Roadster
{
    [DefaultExecutionOrder(120)]
    sealed class PcTourGraphics : MonoBehaviour
    {
        UniversalRenderPipelineAsset pipeline;
        RenderPipelineAsset previousOverride;
        UniversalAdditionalCameraData cameraData;
        Camera view;
        Light sun;
        Volume volume;
        Bloom bloom;
        ColorAdjustments grading;
        WhiteBalance balance;
        MotionBlur motionBlur;
        ReflectionProbe lakeProbe;
        Material lake;
        PcWeatherDetails weather;
        PcRoadsideGrass grass;
        WorldConditions conditions;
        RoadVehicle car;
        int level;
        int reflectionRequest = -1;
        bool lakeRefraction;
        bool fpsVisible;
        float nextRefresh, frameTime, nextFps, measuredFrameTime;
        public bool FpsVisible => fpsVisible;

        public void Configure(Camera camera, Light mainLight, WorldConditions world, RoadVehicle vehicle,
            Material water, PcRoadsideGrass roadsideGrass)
        {
            sun = mainLight;
            car = vehicle;
            lake = water;
            grass = roadsideGrass;
            conditions = world;
            view = camera;
            QualitySettings.vSyncCount = 0;
            cameraData = camera.GetUniversalAdditionalCameraData();
            camera.allowHDR = true;
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset current)
            {
                Debug.LogError("Roadster Windows graphics requires a URP asset in the active quality level.");
                return;
            }
            previousOverride = QualitySettings.renderPipeline;
            pipeline = Instantiate(current);
            pipeline.name = "Roadster Windows adaptive settings";
            QualitySettings.renderPipeline = pipeline;
            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = Resources.Load<VolumeProfile>("PcVolume");
            VolumeProfile profile = volume.profile;
            if (!profile.TryGet<Tonemapping>(out var tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.value = TonemappingMode.Neutral;
            if (!profile.TryGet(out grading)) grading = profile.Add<ColorAdjustments>(true);
            grading.contrast.value = 7;
            grading.saturation.value = -6;
            if (!profile.TryGet(out balance)) balance = profile.Add<WhiteBalance>(true);
            if (!profile.TryGet(out bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = 1.15f;
            bloom.scatter.value = .55f;
            bloom.maxIterations.value = 3;
            if (!profile.TryGet(out motionBlur)) motionBlur = profile.Add<MotionBlur>(true);
            motionBlur.intensity.value = .075f;
            motionBlur.clamp.value = .018f;
            lakeProbe = new GameObject("Brienz environment reflection").AddComponent<ReflectionProbe>();
            lakeProbe.transform.SetParent(transform, false);
            lakeProbe.transform.position = new Vector3(0, AlpineNetwork.WaterLevel + 1.2f, 0);
            lakeProbe.mode = ReflectionProbeMode.Realtime;
            lakeProbe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            lakeProbe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            lakeProbe.size = new Vector3(355, 75, 280);
            lakeProbe.center = new Vector3(0, 12, 0);
            lakeProbe.intensity = 1.05f;
            lakeProbe.hdr = true;
            lakeProbe.cullingMask = 1;
            lakeProbe.farClipPlane = 570;
            lakeProbe.shadowDistance = 0;
            lakeProbe.enabled = false;
            cameraData.GetComponent<Camera>().useOcclusionCulling = true;
            weather = gameObject.AddComponent<PcWeatherDetails>();
            weather.Configure(car, conditions, camera);
            gameObject.AddComponent<PcWindshield>().Configure(car, conditions);
            fpsVisible = PlayerPrefs.GetInt("Roadster.PC.FrameTimes") != 0;
        }

        public void SetLevel(int preset)
        {
            if (!pipeline) return;
            level = preset;
            pipeline.renderScale = level == 0 ? .76f : level == 1 ? .88f : 1;
            pipeline.supportsHDR = level != 0;
            pipeline.msaaSampleCount = 1;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.supportsCameraDepthTexture = level == 2;
            pipeline.mainLightShadowmapResolution = level == 2 ? 2048 : 1024;
            pipeline.shadowDistance = level == 0 ? 43 : level == 1 ? 72 : 105;
            pipeline.shadowCascadeCount = level == 0 ? 1 : level == 1 ? 2 : 3;
            pipeline.cascadeBorder = .24f;
            pipeline.maxAdditionalLightsCount = level == 2 ? 4 : 2;
            sun.shadows = level == 0 ? LightShadows.Hard : LightShadows.Soft;
            sun.shadowBias = .07f;
            sun.shadowNormalBias = .26f;
            cameraData.antialiasing = level == 0 ? AntialiasingMode.None : AntialiasingMode.FastApproximateAntialiasing;
            cameraData.renderPostProcessing = level != 0;
            grading.postExposure.value = level == 2 ? .10f : .02f;
            bloom.active = level == 2;
            bloom.intensity.value = .18f;
            motionBlur.active = level == 2;
            foreach (var renderer in pipeline.rendererDataList)
                foreach (var feature in renderer.rendererFeatures)
                    if (feature is ScreenSpaceAmbientOcclusion || feature is FullScreenPassRendererFeature)
                        feature.SetActive(level == 2);
            if (lake)
            {
                if (level == 2) lake.EnableKeyword("ROADSTER_WATER_DEPTH");
                else lake.DisableKeyword("ROADSTER_WATER_DEPTH");
                lake.DisableKeyword("ROADSTER_LAKE_PROBE");
            }
            lakeProbe.resolution = level == 2 ? 128 : 64;
            lakeProbe.enabled = level != 0;
            reflectionRequest = -1;
            SetLakeRefraction(false);
            nextRefresh = Time.unscaledTime + 2;
            weather.SetLevel(level);
            if (grass) grass.SetLevel(level);
        }

        void Update()
        {
            if (!pipeline) return;
            if (Input.GetKeyDown(KeyCode.F3)) ToggleFps();
            float milliseconds = Time.unscaledDeltaTime * 1000;
            frameTime = Mathf.Lerp(frameTime > 0 ? frameTime : milliseconds, milliseconds, .10f);
            if (Time.unscaledTime >= nextFps)
            {
                measuredFrameTime = frameTime;
                nextFps = Time.unscaledTime + .35f;
            }
            if (level == 0) return;
            if (Time.unscaledTime >= nextRefresh)
            {
                if ((car.transform.position - lakeProbe.transform.position).sqrMagnitude < 210 * 210)
                {
                    reflectionRequest = lakeProbe.RenderProbe();
                    nextRefresh = Time.unscaledTime + 42;
                }
                else nextRefresh = Time.unscaledTime + 3;
                balance.temperature.value = Mathf.Lerp(-5, 7, Mathf.Clamp01(sun.color.r - sun.color.b + .2f));
            }
            if (lake)
            {
                lake.SetFloat("_Ripple", .43f + conditions.RainIntensity * .40f);
                Vector3 eye = view.transform.position;
                SetLakeRefraction(level == 2 && eye.y < 45 && new Vector2(eye.x, eye.z).sqrMagnitude < 154 * 154);
                if (reflectionRequest >= 0 && lakeProbe.IsFinishedRendering(reflectionRequest))
                {
                    reflectionRequest = -1;
                    if (lakeProbe.realtimeTexture)
                    {
                        lake.SetTexture("_LakeCube", lakeProbe.realtimeTexture);
                        lake.EnableKeyword("ROADSTER_LAKE_PROBE");
                    }
                }
            }
            if (level == 2)
            {
                Vector3 towardSun = -sun.transform.forward;
                Vector3 uv = view.WorldToViewportPoint(view.transform.position + towardSun * 200);
                float strength = uv.z > 0 && towardSun.y > .04f ? Mathf.Clamp01(sun.intensity) *
                    (1 - conditions.RainIntensity) * (1 - conditions.SnowIntensity) * .14f : 0;
                Shader.SetGlobalVector("_RoadsterSunScreen", new Vector4(uv.x, uv.y, strength, 0));
                Shader.SetGlobalColor("_RoadsterShaftColor", sun.color);
            }
        }

        void SetLakeRefraction(bool enabled)
        {
            if (lakeRefraction == enabled) return;
            lakeRefraction = enabled;
            cameraData.requiresColorOption = enabled ? CameraOverrideOption.On : CameraOverrideOption.Off;
            if (enabled) lake.EnableKeyword("ROADSTER_WATER_REFRACTION");
            else if (lake) lake.DisableKeyword("ROADSTER_WATER_REFRACTION");
        }

        void ToggleFps()
        {
            fpsVisible = !fpsVisible;
            PlayerPrefs.SetInt("Roadster.PC.FrameTimes", fpsVisible ? 1 : 0);
        }

        void OnGUI()
        {
            if (!fpsVisible || measuredFrameTime <= 0 || Event.current.type != EventType.Repaint) return;
            GUI.Box(new Rect(Screen.width * .5f - 106, 10, 212, 25),
                $"{1000 / measuredFrameTime:0} FPS  |  {measuredFrameTime:0.0} ms  |  F3");
        }

        void OnDestroy()
        {
            if (!pipeline) return;
            if (QualitySettings.renderPipeline == pipeline) QualitySettings.renderPipeline = previousOverride;
            if (volume && volume.HasInstantiatedProfile())
            {
                foreach (VolumeComponent component in volume.profile.components) Destroy(component);
                Destroy(volume.profile);
            }
            Destroy(pipeline);
        }
    }
}
#endif
