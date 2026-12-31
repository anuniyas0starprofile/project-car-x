using UnityEngine;
using System.Collections.Generic;

namespace Roadster
{
    public sealed class WorldConditions : MonoBehaviour
    {
        const float LightPeriod = 75, WeatherPeriod = 47, SampleTime = .16f;
        static readonly string[] Times = { "Sunrise", "Morning", "Afternoon", "Sunset", "Night" };
        static readonly float[] SunStrength = { .82f, 1.13f, 1.31f, .76f, .022f };
        static readonly float[] SunPitch = { 5f, 29f, 51f, 6f, -18f };
        static readonly float[] SunBearing = { -95f, -61f, 24f, 94f, 155f };
        static readonly Color[] SunColor = { new(1f, .64f, .40f), new(1f, .9f, .76f), new(1f, .96f, .87f),
            new(1f, .49f, .24f), new(.42f, .54f, .81f) };
        static readonly Color[] SkyColor = { new(.75f, .57f, .56f), new(.64f, .76f, .87f), new(.61f, .76f, .85f),
            new(.78f, .43f, .38f), new(.07f, .11f, .22f) };
        FriendRooms rooms;
        Light sun, headlights;
        Camera view;
        Material road, rainMaterial, cloudMaterial;
        Transform clouds;
        IReadOnlyList<Pose> lampPositions;
        Material lampLens;
        readonly Light[] nearbyLamps = new Light[3];
        readonly int[] lampIndices = new int[3];
        ParticleSystem rain;
        float nextUpdate, timeOffset, weatherOffset, cloudCover = .19f, rainfall, fog;
        public string Caption { get; private set; } = "Morning · Clear";
        public float RoadWetness { get; private set; }
        public bool NightLights { get; private set; }
#if UNITY_STANDALONE_WIN
        public float RainIntensity => rainfall;
        public float SnowIntensity { get; private set; }
        float? benchmarkClock;

        internal void SetBenchmarkDaylight()
        {
            benchmarkClock = 90;
            SetBenchmarkWeather(.23f);
        }

        internal void SetBenchmarkWeather(float sample)
        {
            weatherOffset = sample * WeatherPeriod - (benchmarkClock ?? Time.unscaledTime);
            cloudCover = sample > 1 && sample < 2 ? .94f : .19f;
            rainfall = sample > 1 && sample < 2 ? .50f : 0;
            fog = sample > 2 && sample < 3 ? .38f : 0;
            SnowIntensity = sample > 3 ? .12f : 0;
        }
#endif

        public void Configure(FriendRooms friends, Light source, Camera camera, Material pavement, Shader shader)
        {
            rooms = friends;
            sun = source;
            view = camera;
            road = pavement;
            var bank = new StageGeometry();
            bank.Quad(new Vector3(-740, 0, -740), new Vector3(-740, 0, 740),
                new Vector3(740, 0, 740), new Vector3(740, 0, -740));
            cloudMaterial = new Material(Resources.Load<Shader>("ScenicClouds"));
            clouds = bank.Create("Moving cloud banks", transform, cloudMaterial, shadows: false).transform;
            var emitter = new GameObject("Local rain");
            emitter.transform.SetParent(camera.transform, false);
            emitter.transform.localPosition = new Vector3(0, 4, 6);
            rain = emitter.AddComponent<ParticleSystem>();
            rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = rain.main;
            main.playOnAwake = false;
            main.maxParticles = 160;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = .61f;
            main.startSpeed = 0;
            main.startSize3D = true;
            main.startSizeX = .025f;
            main.startSizeY = .43f;
            main.startSizeZ = .025f;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(14, 4, 13);
            var velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.y = new ParticleSystem.MinMaxCurve(-12);
#if UNITY_STANDALONE_WIN
            main.startSizeX = .008f;
            main.startSizeY = .22f;
            main.startSizeZ = .008f;
            velocity.x = new ParticleSystem.MinMaxCurve(1.15f);
#endif
            var emission = rain.emission;
            emission.rateOverTime = 140;
            rainMaterial = new Material(shader) { color = new Color(.66f, .78f, .85f) };
            emitter.GetComponent<ParticleSystemRenderer>().sharedMaterial = rainMaterial;
            headlights = new GameObject("Automatic headlights").AddComponent<Light>();
            headlights.transform.SetParent(transform, false);
            headlights.type = LightType.Spot;
            headlights.range = 32;
            headlights.spotAngle = 73;
            headlights.intensity = 3.3f;
            headlights.shadows = LightShadows.None;
            headlights.enabled = false;
        }

        public void FollowCar(Transform car)
        {
            headlights.transform.SetParent(car, false);
            headlights.transform.localPosition = new Vector3(0, .7f, 2.03f);
            headlights.transform.localRotation = Quaternion.Euler(5, 0, 0);
        }

        public void SetStreetLamps(IReadOnlyList<Pose> positions, Material lenses)
        {
            lampPositions = positions;
            lampLens = lenses;
            for (int i = 0; i < nearbyLamps.Length; i++)
            {
                Light light = new GameObject("Nearby street lamp").AddComponent<Light>();
                light.transform.SetParent(transform, false);
                light.type = LightType.Spot;
                light.spotAngle = 97;
                light.range = 19;
                light.color = new Color(1, .8f, .55f);
                light.intensity = 4.2f;
                light.shadows = LightShadows.None;
                light.enabled = false;
                nearbyLamps[i] = light;
            }
        }

        void UpdateStreetLights(Vector3 viewer, bool on)
        {
            if (lampPositions == null) return;
            if (NightLights != on)
                lampLens.SetColor("_EmissionColor", on ? new Color(2.2f, 1.55f, .84f) : Color.black);
            NightLights = on;
            for (int i = 0; i < nearbyLamps.Length; i++)
            {
                int nearest = -1;
                float range = 58 * 58;
                if (on)
                    for (int j = 0; j < lampPositions.Count; j++)
                    {
                        float distance = (viewer - lampPositions[j].position).sqrMagnitude;
                        if (distance >= range || System.Array.IndexOf(lampIndices, j, 0, i) >= 0) continue;
                        range = distance;
                        nearest = j;
                    }
                lampIndices[i] = nearest;
                Light light = nearbyLamps[i];
                light.enabled = nearest >= 0;
                if (nearest >= 0)
                    light.transform.SetPositionAndRotation(lampPositions[nearest].position, lampPositions[nearest].rotation);
            }
        }

        void Update()
        {
            if (!rooms.Connected)
            {
                if (Input.GetKeyDown(KeyCode.T)) timeOffset += LightPeriod;
                if (Input.GetKeyDown(KeyCode.Y)) weatherOffset += WeatherPeriod;
            }
            if (Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + SampleTime;
            float seconds = rooms.Connected ? rooms.RoomSeconds : Time.unscaledTime;
#if UNITY_STANDALONE_WIN
            if (benchmarkClock.HasValue) seconds = benchmarkClock.Value;
#endif
            float time = Mathf.Repeat(1 + (seconds + (rooms.Connected ? 0 : timeOffset)) / LightPeriod, Times.Length);
            int period = (int)time;
            int next = (period + 1) % Times.Length;
            float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, 1, time - period));
            float weather = Mathf.Repeat((seconds + (rooms.Connected ? 0 : weatherOffset)) / WeatherPeriod, 4);
            float storm = Ramp(weather, .68f, 1.05f) * (1 - Ramp(weather, 1.85f, 2.34f));
            float rainTarget = Ramp(weather, 1.06f, 1.32f) * (1 - Ramp(weather, 1.76f, 2.04f));
            cloudCover = Mathf.MoveTowards(cloudCover, Mathf.Lerp(.19f, .98f, storm), SampleTime * .085f);
            rainfall = Mathf.MoveTowards(rainfall, rainTarget * Ramp(cloudCover, .53f, .81f), SampleTime * .09f);
            fog = Mathf.MoveTowards(fog, Ramp(weather, 2.16f, 2.49f) * (1 - Ramp(weather, 2.83f, 3.13f)), SampleTime * .07f);
#if UNITY_STANDALONE_WIN
            float snowTarget = Ramp(weather, 3.08f, 3.36f) * (1 - Ramp(weather, 3.76f, 3.98f));
            SnowIntensity = Mathf.MoveTowards(SnowIntensity, snowTarget, SampleTime * .13f);
            cloudCover = Mathf.Max(cloudCover, .19f + .54f * SnowIntensity);
#endif
            RoadWetness = Mathf.MoveTowards(RoadWetness, Mathf.Clamp01(rainfall * 1.6f), SampleTime * (rainfall > .05f ? .12f : .035f));
            string skyState = rainfall > .55f ? "Rain" : rainfall > .035f ? "Light rain" :
                fog > .32f ? "Fog" : cloudCover > .42f ? "Overcast" : "Clear";
#if UNITY_STANDALONE_WIN
            if (SnowIntensity > .1f) skyState = "Snowfall";
#endif
            Caption = Times[period] + " · " + skyState;
            Color sky = Color.Lerp(SkyColor[period], SkyColor[next], blend);
            float dim = Mathf.Clamp01(Mathf.Max((cloudCover - .19f) * .89f, fog * .65f));
            sun.intensity = Mathf.Lerp(SunStrength[period], SunStrength[next], blend) * Mathf.Lerp(1, .32f, dim);
            sun.color = Color.Lerp(SunColor[period], SunColor[next], blend);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(SunPitch[period], SunPitch[next], blend),
                Mathf.LerpAngle(SunBearing[period], SunBearing[next], blend), 0);
            sky = Color.Lerp(sky, new Color(.28f, .33f, .41f), dim * .64f);
            Vector3 eye = view.transform.position;
            UpdateStreetLights(eye, period == 4 || period == 3 && blend > .68f);
            clouds.position = new Vector3(eye.x, Mathf.Max(127, eye.y + 40), eye.z);
            cloudMaterial.SetFloat("_Cover", cloudCover);
            cloudMaterial.SetFloat("_Wind", seconds * 2.4f);
            cloudMaterial.SetColor("_CloudTint", Color.Lerp(sky * 1.24f, new Color(.27f, .32f, .39f), dim));
            RenderSettings.ambientSkyColor = sky * .85f;
            RenderSettings.ambientEquatorColor = sky * .65f;
            RenderSettings.ambientGroundColor = sky * .43f;
            RenderSettings.fogDensity = .00165f + fog * .00735f + rainfall * .00235f;
#if UNITY_STANDALONE_WIN
            RenderSettings.fogDensity += SnowIntensity * .0023f;
#endif
            RenderSettings.fogColor = Color.Lerp(sky, new Color(.48f, .57f, .62f), Mathf.Max(fog * .52f, rainfall * .3f));
            RenderSettings.skybox.SetColor("_SkyTint", sky);
            RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(.26f, 1.18f, Mathf.Clamp01(sun.intensity)));
            road.SetFloat("_Smoothness", Mathf.Lerp(.12f, .68f, RoadWetness));
            road.color = Color.Lerp(new Color32(51, 58, 67, 255), new Color32(33, 43, 50, 255), RoadWetness);
            headlights.enabled = sun.intensity < .35f || fog > .35f;
            var emission = rain.emission;
            emission.rateOverTime = rainfall * 140;
            if (rainfall > .008f && !rain.isEmitting) rain.Play();
            else if (rainfall <= .008f && rain.isEmitting) rain.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        static float Ramp(float value, float start, float end) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));

        void OnDestroy()
        {
            Destroy(rainMaterial);
            Destroy(cloudMaterial);
            if (RenderSettings.skybox) Destroy(RenderSettings.skybox);
        }
    }
}
