#if UNITY_STANDALONE_WIN
using UnityEngine;
using UnityEngine.Rendering;

namespace Roadster
{
    sealed class PcWeatherDetails : MonoBehaviour
    {
        Camera view;
        RoadVehicle car;
        FlightRig flight;
        WorldConditions conditions;
        ParticleSystem snow, debris, leaves, spray;
        Material particles, contactMaterial;
        Texture2D softDot;
        readonly Transform[] contact = new Transform[4];
        WheelCollider[] wheels;
        float nextSample;
        int quality;

        public void Configure(RoadVehicle vehicle, WorldConditions world, Camera camera)
        {
            car = vehicle;
            flight = car.GetComponent<FlightRig>();
            view = camera;
            conditions = world;
            Shader shader = Resources.Load<Shader>("PcTranslucent");
            if (!shader) return;
            softDot = new Texture2D(32, 32, TextureFormat.RGBA32, false, true);
            var pixels = new Color[32 * 32];
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float distance = new Vector2((x - 15.5f) / 15.5f, (y - 15.5f) / 15.5f).sqrMagnitude;
                pixels[y * 32 + x] = new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - distance), 2));
            }
            softDot.wrapMode = TextureWrapMode.Clamp;
            softDot.SetPixels(pixels);
            softDot.Apply(false, true);
            particles = new Material(shader) { name = "Weather particle feather" };
            particles.SetTexture("_BaseMap", softDot);
            contactMaterial = new Material(particles) { name = "Tire contact falloff", renderQueue = 2985 };
            contactMaterial.SetColor("_Tint", new Color(.09f, .11f, .14f, .30f));
            wheels = car.GetComponentsInChildren<WheelCollider>();
            for (int i = 0; i < contact.Length; i++)
            {
                var obj = new GameObject("Visual tire contact");
                obj.transform.SetParent(transform, false);
                obj.AddComponent<MeshFilter>().sharedMesh = ContactQuad();
                var renderer = obj.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = contactMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                contact[i] = obj.transform;
            }
            snow = Emitter("Wind-driven snow", 270, 2.4f, .023f,
                new Vector3(15, 1.8f, 15), new Vector3(.85f, -1.65f, .31f), new Color(.80f, .90f, .99f, .61f));
            debris = Emitter("Airborne pollen and dust", 82, 3.8f, .018f,
                new Vector3(14, 4, 17), new Vector3(.72f, -.09f, .2f), new Color(.93f, .82f, .59f, .31f));
            leaves = Emitter("Tumbling alpine leaves", 28, 3.1f, .075f,
                new Vector3(11, 2, 13), new Vector3(2.2f, -.64f, .68f), new Color(.54f, .39f, .15f, .84f));
            var tumble = leaves.rotationOverLifetime;
            tumble.enabled = true;
            tumble.z = new ParticleSystem.MinMaxCurve(-3.1f, 3.1f);
            var leafAppearance = leaves.main;
            leafAppearance.startSize3D = true;
            leafAppearance.startSizeX = new ParticleSystem.MinMaxCurve(.025f, .051f);
            leafAppearance.startSizeY = new ParticleSystem.MinMaxCurve(.046f, .077f);
            leafAppearance.startSizeZ = .013f;
            spray = Emitter("Tire mist and dust", 120, .62f, .22f,
                new Vector3(1.4f, .16f, .43f), new Vector3(0, .58f, 0), new Color(.63f, .73f, .76f, .15f));
            var size = spray.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .28f, 1, 1));
        }

        Mesh contactQuad;
        Mesh ContactQuad()
        {
            if (contactQuad) return contactQuad;
            contactQuad = new Mesh { name = "Soft tire contact quad" };
            contactQuad.vertices = new[] { new Vector3(-.44f, 0, -.68f), new Vector3(-.44f, 0, .68f),
                new Vector3(.44f, 0, .68f), new Vector3(.44f, 0, -.68f) };
            contactQuad.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            contactQuad.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            contactQuad.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            return contactQuad;
        }

        ParticleSystem Emitter(string label, int limit, float lifetime, float size, Vector3 box, Vector3 wind, Color tint)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = limit;
            main.startSpeed = 0;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * .65f, lifetime);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size * 1.4f);
            main.startColor = tint;
            main.useUnscaledTime = false;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;
            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(wind.x);
            velocity.y = new ParticleSystem.MinMaxCurve(wind.y);
            velocity.z = new ParticleSystem.MinMaxCurve(wind.z);
            var fading = system.colorOverLifetime;
            fading.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .20f),
                    new GradientAlphaKey(.55f, .67f), new GradientAlphaKey(0, 1) });
            fading.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particles;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            SetRate(system, 0);
            return system;
        }

        public void SetLevel(int level) => quality = level;

        void LateUpdate()
        {
            if (!snow) return;
            Vector3 eye = view.transform.position;
            snow.transform.position = eye + Vector3.up * 3.3f + view.transform.forward * 4;
            debris.transform.position = eye + view.transform.forward * 5;
            leaves.transform.position = eye + Vector3.up * 2.5f + view.transform.forward * 7;
            Vector3 rear = car.transform.TransformPoint(0, .26f, -1.28f);
            spray.transform.position = rear;
            if (Time.unscaledTime < nextSample) return;
            nextSample = Time.unscaledTime + .065f;
            UpdateContacts();
            float movement = Mathf.InverseLerp(14, 100, car.SpeedKph);
            float wet = conditions.RoadWetness;
            bool inShallows = rear.y < AlpineNetwork.WaterLevel + .22f &&
                new Vector2(rear.x / 92, rear.z / 76).sqrMagnitude < 1;
            SetRate(snow, conditions.SnowIntensity * (quality == 0 ? 36 : quality == 1 ? 70 : 110));
            SetRate(debris, quality == 0 ? 0 : (1 - Mathf.Max(conditions.RainIntensity, conditions.SnowIntensity)) *
                (quality == 1 ? 7 : 13));
            SetRate(leaves, quality == 2 ? (1 - conditions.SnowIntensity) * (1.3f + conditions.RainIntensity * 1.7f) : 0);
            float splash = inShallows ? 1 : wet;
            var main = spray.main;
            main.startColor = Color.Lerp(new Color(.68f, .57f, .41f, .12f),
                new Color(.68f, .79f, .84f, .23f), splash);
            SetRate(spray, flight.Mode == FlightRig.DriveMode.Road ?
                movement * Mathf.Lerp(6, 64, splash) * (quality == 0 ? .38f : 1) : 0);
        }

        void UpdateContacts()
        {
            for (int i = 0; i < contact.Length; i++)
            {
                bool grounded = wheels[i].GetGroundHit(out WheelHit hit);
                contact[i].gameObject.SetActive(grounded);
                if (!grounded) continue;
                Vector3 direction = Vector3.ProjectOnPlane(car.transform.forward, hit.normal).normalized;
                if (direction.sqrMagnitude < .1f) continue;
                contact[i].SetPositionAndRotation(hit.point + hit.normal * .018f, Quaternion.LookRotation(direction, hit.normal));
            }
        }

        static void SetRate(ParticleSystem system, float rate)
        {
            var emission = system.emission;
            emission.rateOverTime = rate;
            if (rate > .1f && !system.isEmitting) system.Play();
            if (rate <= .1f && system.isEmitting) system.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void OnDestroy()
        {
            Destroy(contactQuad);
            Destroy(softDot);
            Destroy(particles);
            Destroy(contactMaterial);
        }
    }
}
#endif
