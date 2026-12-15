using UnityEngine;

namespace Roadster
{
    public sealed class WorldConditions : MonoBehaviour
    {
        static readonly string[] Times = { "Morning", "Afternoon", "Evening", "Night" };
        static readonly string[] Weather = { "Clear", "Rain", "Fog", "Clear" };
        static readonly float[] SunStrength = { .95f, 1.28f, .70f, .04f };
        static readonly Color[] SunColor = { new(1f, .82f, .63f), new(1f, .95f, .85f),
            new(1f, .62f, .37f), new(.49f, .62f, .86f) };
        static readonly Color[] SkyColor = { new(.64f, .76f, .87f), new(.61f, .76f, .85f),
            new(.75f, .48f, .39f), new(.07f, .11f, .22f) };
        FriendRooms rooms;
        Light sun, headlights;
        Camera view;
        Material road, rainMaterial;
        ParticleSystem rain;
        float nextUpdate, timeOffset, weatherOffset;
        public string Caption { get; private set; } = "Morning · Clear";
        public float RoadWetness { get; private set; }

        public void Configure(FriendRooms friends, Light source, Camera camera, Material pavement, Shader shader)
        {
            rooms = friends;
            sun = source;
            view = camera;
            road = pavement;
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

        void Update()
        {
            if (!rooms.Connected)
            {
                if (Input.GetKeyDown(KeyCode.T)) timeOffset += 75;
                if (Input.GetKeyDown(KeyCode.Y)) weatherOffset += 47;
            }
            if (Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + .16f;
            float seconds = rooms.Connected ? rooms.RoomSeconds : Time.unscaledTime;
            float time = Mathf.Repeat((seconds + (rooms.Connected ? 0 : timeOffset)) / 75, 4);
            int period = (int)time;
            int next = (period + 1) % 4;
            float blend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.72f, 1, time - period));
            int weather = (int)Mathf.Repeat((seconds + (rooms.Connected ? 0 : weatherOffset)) / 47, 4);
            bool wet = weather == 1;
            RoadWetness = Mathf.MoveTowards(RoadWetness, wet ? 1 : 0, wet ? .065f : .035f);
            bool fog = weather == 2;
            Caption = Times[period] + " · " + Weather[weather];
            Color sky = Color.Lerp(SkyColor[period], SkyColor[next], blend);
            sun.intensity = Mathf.Lerp(SunStrength[period], SunStrength[next], blend) * (wet || fog ? .57f : 1);
            sun.color = Color.Lerp(SunColor[period], SunColor[next], blend);
            sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(12, 54, Mathf.Clamp01(sun.intensity)), -43 + time * 42, 0);
            RenderSettings.ambientSkyColor = sky * .85f;
            RenderSettings.ambientEquatorColor = sky * .65f;
            RenderSettings.ambientGroundColor = sky * .43f;
            RenderSettings.fogDensity = fog ? .009f : wet ? .004f : .00165f;
            RenderSettings.fogColor = Color.Lerp(sky, new Color(.48f, .57f, .62f), fog ? .52f : wet ? .3f : 0);
            RenderSettings.skybox.SetColor("_SkyTint", sky);
            RenderSettings.skybox.SetFloat("_Exposure", Mathf.Lerp(.26f, 1.18f, Mathf.Clamp01(sun.intensity)));
            road.SetFloat("_Smoothness", Mathf.Lerp(.12f, .68f, RoadWetness));
            road.color = wet ? new Color32(33, 43, 50, 255) : new Color32(51, 58, 67, 255);
            headlights.enabled = sun.intensity < .35f || fog;
            if (wet && !rain.isPlaying) rain.Play();
            else if (!wet && rain.isPlaying) rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        void OnDestroy()
        {
            Destroy(rainMaterial);
            if (RenderSettings.skybox) Destroy(RenderSettings.skybox);
        }
    }
}
