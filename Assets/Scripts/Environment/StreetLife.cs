using System.Collections.Generic;
using UnityEngine;

namespace Roadster
{
    public sealed class StreetLife : MonoBehaviour
    {
        sealed class Traffic
        {
            public Transform body;
            public TrafficContact contact;
            public AlpineRoute road;
            public float distance, speed, cruise;
            public int direction;
            public Vector3 position;
            public Quaternion heading;
            public bool initialized, needsPlacement;
            public int[] visits;
            public Vector3 turnFrom;
            public float turnRemaining;
            public CyclistVisual cyclist;
            public float rolled;
#if UNITY_STANDALONE_WIN
            public Pose previousRidePose;
            public float previousRoll, previousSpeed, lastRideSample, rideInterval, turnSpeed;
#endif
        }

        readonly List<Traffic> traffic = new();
        SwissPrototype game;
        PedestrianLife pedestrians;
        Material dark, window, lamp, silver, trim, headlamps;
        GameObject rider;
        GameObject[] fleet;
        TrafficNetwork navigation;
        readonly System.Random trafficChoices = new(7426);
        Material[] colors;
        float timer;
        bool nightLights;

        public void Configure(SwissPrototype prototype, Shader shader)
        {
            game = prototype;
            navigation = new TrafficNetwork(game.Network);
            Physics.IgnoreLayerCollision(TrafficContact.Layer, TrafficContact.Layer);
            dark = Paint(shader, new Color32(29, 34, 36, 255));
            window = Paint(shader, new Color32(45, 75, 89, 255));
            lamp = Paint(shader, new Color32(232, 80, 47, 255));
            silver = Paint(shader, new Color32(191, 196, 191, 255));
            rider = Resources.Load<GameObject>("StreetPeople/Models/03_Jogger");
            trim = Paint(shader, new Color32(36, 43, 46, 255));
            headlamps = Paint(shader, new Color32(219, 237, 246, 255));
            headlamps.EnableKeyword("_EMISSION");
            lamp.EnableKeyword("_EMISSION");
            window.SetFloat("_Smoothness", .77f);
            silver.SetFloat("_Metallic", .46f);
            fleet = new[] { Resources.Load<GameObject>("Traffic/TouringSedan"),
                Resources.Load<GameObject>("Traffic/DeliveryLorry"), Resources.Load<GameObject>("Traffic/CityBus") };
#if UNITY_STANDALONE_WIN
            var detailedCars = new[] { "TouringSedan", "DeliveryLorry", "CityBus" };
            for (int i = 0; i < detailedCars.Length; i++)
            {
                var detail = Resources.Load<GameObject>("PcVehicles/Traffic/" + detailedCars[i]);
                if (detail) fleet[i] = detail;
            }
#endif
            colors = new[]
            {
                Paint(shader, new Color32(50, 102, 136, 255)), Paint(shader, new Color32(144, 58, 55, 255)),
                Paint(shader, new Color32(218, 173, 76, 255)), Paint(shader, new Color32(184, 195, 171, 255)),
                Paint(shader, new Color32(89, 119, 98, 255))
            };
#if UNITY_STANDALONE_WIN
            foreach (var finish in colors)
            {
                finish.SetFloat("_Metallic", .41f);
                finish.SetFloat("_Smoothness", .62f);
            }
#endif
            for (int i = 0; i < 30; i++)
            {
                AlpineRoute road = game.Network.Roads[i % game.Network.Roads.Length];
                int kind = i % 9 == 7 ? 1 : i % 9 == 8 ? 2 : 0;
                var body = MakeVehicle(kind, i, out TrafficContact contact);
                var agent = new Traffic
                {
                    body = body,
                    contact = contact,
                    needsPlacement = true,
                    visits = new int[game.Network.Roads.Length],
                    road = road,
                    distance = Mathf.Lerp(13, road.Length - 10, Mathf.Repeat(.21f + i * .271f, 1)),
                    direction = i % 2 == 0 ? 1 : -1,
                    cruise = 12.5f - kind
                };
                agent.visits[i % game.Network.Roads.Length] = 1;
                traffic.Add(agent);
            }
            for (int i = 0; i < 14; i++)
            {
                var body = new GameObject("Cyclist").transform;
                body.SetParent(transform, false);
                int index = i * 2 % game.Network.Roads.Length;
                AlpineRoute road = game.Network.Roads[index];
                var cyclist = new Traffic
                {
                    body = body, road = road, distance = road.Length * (i == 0 ? .18f : .35f),
                    direction = i % 2 == 0 ? 1 : -1, cruise = 5.3f + i % 3 * .45f,
                    visits = new int[game.Network.Roads.Length],
                    cyclist = new CyclistVisual(body, rider, colors[i % colors.Length], silver, dark)
                };
                cyclist.visits[index] = 1;
                traffic.Add(cyclist);
            }
        }

        Material Paint(Shader shader, Color color) => new(shader) { color = color };

        Transform MakeVehicle(int kind, int index, out TrafficContact contact)
        {
            var vehicle = new GameObject(kind == 1 ? "Traffic lorry" : kind == 2 ? "City bus" : "Traffic car").transform;
            vehicle.SetParent(transform, false);
            float length = kind == 0 ? 4.15f : kind == 1 ? 7.6f : 9;
            float width = kind == 0 ? 1.82f : 2.3f;
            contact = new TrafficContact(vehicle, width, kind == 0 ? 1.32f : 2.45f, length);
            var model = Instantiate(fleet[kind], vehicle, false);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = renderer.name switch
                {
                    "FleetPaint" => colors[index % colors.Length],
                    "Tinted glass" => window,
                    "Graphite trim" => trim,
                    "Tire rubber" => dark,
                    "Brushed alloy" => silver,
                    "Headlamps" => headlamps,
                    "Tail lamps" => lamp,
                    _ => renderer.sharedMaterial
                };
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return vehicle;
        }

        void Update()
        {
            bool lights = game.Conditions.NightLights;
            if (nightLights != lights)
            {
                nightLights = lights;
                headlamps.SetColor("_EmissionColor", lights ? new Color(1.4f, 1.9f, 2.7f) : Color.black);
                lamp.SetColor("_EmissionColor", lights ? new Color(1.6f, .08f, .035f) : Color.black);
            }
            timer += Time.deltaTime;
            if (timer < .075f) return;
            float step = Mathf.Min(timer, .25f);
            timer = 0;
            Vector3 player = game.Car.transform.position;
            foreach (Traffic agent in traffic) MoveTraffic(agent, player, step);
        }

        void FixedUpdate()
        {
            Vector3 player = game.Car.transform.position;
            foreach (Traffic agent in traffic)
            {
                if (!agent.initialized || !agent.body.gameObject.activeSelf) continue;
                if (agent.cyclist != null)
                {
#if !UNITY_STANDALONE_WIN
                    agent.body.SetPositionAndRotation(agent.position, agent.heading);
                    agent.cyclist.Animate(agent.rolled);
#endif
                    continue;
                }
                agent.contact.Move(new Pose(agent.position, agent.heading), player, agent.needsPlacement);
                agent.needsPlacement = false;
            }
        }

#if UNITY_STANDALONE_WIN
        void LateUpdate()
        {
            if (game.State != SwissPrototype.SessionState.Driving || game.InRace) return;
            Vector3 eye = game.Car.transform.position;
            foreach (Traffic agent in traffic)
            {
                if (agent.cyclist == null || !agent.initialized || !agent.body.gameObject.activeSelf) continue;
                float mix = Mathf.Clamp01((Time.time - agent.lastRideSample) / agent.rideInterval);
                Vector3 position = Vector3.Lerp(agent.previousRidePose.position, agent.position, mix);
                Quaternion heading = Quaternion.Slerp(agent.previousRidePose.rotation, agent.heading, mix);
                agent.body.SetPositionAndRotation(position, heading);
                agent.cyclist.AnimateStreet(Mathf.Lerp(agent.previousRoll, agent.rolled, mix),
                    Mathf.Lerp(agent.previousSpeed, agent.speed, mix), agent.turnSpeed, (position - eye).sqrMagnitude);
            }
        }

        internal int BicycleAnimationSamples
        {
            get
            {
                int total = 0;
                foreach (Traffic agent in traffic) total += agent.cyclist?.PoseUpdates ?? 0;
                return total;
            }
        }

        internal void StageCityCyclist(AlpineRoute road, float distance)
        {
            Traffic rider = traffic.Find(agent => agent.cyclist != null && agent.road == road) ??
                traffic.Find(agent => agent.cyclist != null);
            if (rider == null) return;
            rider.road = road;
            rider.distance = distance;
            rider.direction = 1;
            rider.speed = 2.7f;
            rider.turnRemaining = 0;
            rider.initialized = false;
        }
#endif

        public void BindPedestrians(PedestrianLife people) => pedestrians = people;

        public bool TrafficApproaches(Vector3 crossing, Vector3 pedestrianAxis)
        {
            foreach (Traffic agent in traffic)
            {
                if (!agent.initialized ||
                    Mathf.Abs(Vector3.Dot(agent.heading * Vector3.forward, pedestrianAxis)) > .8f) continue;
                Vector3 relative = Quaternion.Inverse(agent.heading) * (crossing - agent.position);
                if (Mathf.Abs(relative.y) < 2.5f && Mathf.Abs(relative.x) < 4 &&
                    relative.z > -4.5f && relative.z < 6 + agent.speed * 1.5f) return true;
            }
            return false;
        }

        void MoveTraffic(Traffic agent, Vector3 player, float step)
        {
            Pose pose = agent.road.PoseAtDistance(agent.distance);
            Quaternion facing = agent.direction == 1 ? pose.rotation : pose.rotation * Quaternion.Euler(0, 180, 0);
            bool cyclist = agent.cyclist != null;
            Vector3 position = pose.position + facing * Vector3.right * (cyclist ? AlpineRoute.HalfWidth - .78f : 2.05f);
            if (cyclist) position += Vector3.up * .028f;
            if (agent.turnRemaining > 0)
            {
                position = Vector3.Lerp(position, agent.turnFrom, Mathf.SmoothStep(0, 1, agent.turnRemaining / 4));
                facing = Quaternion.RotateTowards(agent.heading, facing, step * 100);
            }
            Vector3 relative = Quaternion.Inverse(facing) * (player - position);
            bool yielding = Mathf.Abs(relative.x) < (cyclist ? 1.8f : 3.1f) && Mathf.Abs(relative.y) < 3 &&
                relative.z > -1 && relative.z < (cyclist ? 6 : 11);
#if UNITY_STANDALONE_WIN
            if (cyclist)
            {
                agent.rideInterval = Mathf.Max(.04f, step);
                agent.previousRidePose = agent.initialized ? new Pose(agent.position, agent.heading) : new Pose(position, facing);
                agent.previousRoll = agent.rolled;
                agent.previousSpeed = agent.speed;
                float rate = Vector3.SignedAngle(agent.previousRidePose.rotation * Vector3.forward,
                    facing * Vector3.forward, Vector3.up) / agent.rideInterval;
                agent.turnSpeed = Mathf.Lerp(agent.turnSpeed, Mathf.Clamp(rate, -95, 95), .58f);
                agent.lastRideSample = Time.time;
            }
#endif
            agent.position = position;
            agent.heading = facing;
            agent.initialized = true;
            if (pedestrians && pedestrians.CrossingAhead(position, facing)) yielding = true;
            foreach (Traffic other in traffic)
            {
                if (other == agent || other.road != agent.road || other.direction != agent.direction ||
                    (other.cyclist != null) != cyclist) continue;
                float gap = (other.distance - agent.distance) * agent.direction;
                if (gap > 0 && gap < 11) { yielding = true; break; }
            }
            float target = agent.road.IsUrban ? Mathf.Min(8, agent.cruise) : agent.cruise;
            if (agent.turnRemaining > 0) target = Mathf.Min(target, 5);
            agent.speed = Mathf.MoveTowards(agent.speed, yielding ? 0 : target, step * (yielding ? 9 : 4));
            float movement = step * agent.speed;
            if (cyclist) agent.rolled += movement;
            float previous = agent.distance;
            agent.distance += agent.direction * movement;
            agent.turnRemaining = Mathf.Max(0, agent.turnRemaining - movement);
            if (navigation.Choose(agent.road, agent.direction, previous, agent.distance, agent.visits, trafficChoices,
                    out TrafficNetwork.Leg exit, out float remaining))
            {
                if (exit.Road != agent.road)
                {
                    agent.turnFrom = position;
                    agent.turnRemaining = 4;
                }
                agent.visits[exit.RouteIndex]++;
                agent.road = exit.Road;
                agent.direction = exit.Direction;
                agent.distance = exit.Distance + exit.Direction * Mathf.Max(.04f, remaining);
            }
            if (agent.distance < 0 || agent.distance > agent.road.Length) TurnTraffic(agent);
            bool visible = (player - position).sqrMagnitude < (cyclist ? 140 * 140 : 175 * 175);
            if (agent.body.gameObject.activeSelf != visible)
            {
                agent.body.gameObject.SetActive(visible);
                agent.needsPlacement = true;
            }
        }

        void TurnTraffic(Traffic agent)
        {
            if (agent.road.IsLoop)
            {
                agent.distance = Mathf.Repeat(agent.distance, agent.road.Length);
                return;
            }
            agent.direction *= -1;
            agent.distance = agent.direction == 1 ? .05f : agent.road.Length - .05f;
            agent.turnFrom = agent.position;
            agent.turnRemaining = 4;
        }

    }
}
