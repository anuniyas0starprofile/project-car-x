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
        }

        sealed class StreetActor
        {
            public Transform body;
            public CyclistVisual visual;
            public Vector3 start, end;
            public float phase;
        }

        readonly List<Traffic> traffic = new();
        readonly List<StreetActor> actors = new();
        SwissPrototype game;
        PedestrianLife pedestrians;
        Material dark, window, lamp, silver, trim, headlamps;
        GameObject rider;
        GameObject[] fleet;
        TrafficNetwork navigation;
        readonly System.Random trafficChoices = new(7426);
        Material[] colors;
        float timer;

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
            window.SetFloat("_Smoothness", .77f);
            silver.SetFloat("_Metallic", .46f);
            fleet = new[] { Resources.Load<GameObject>("Traffic/TouringSedan"),
                Resources.Load<GameObject>("Traffic/DeliveryLorry"), Resources.Load<GameObject>("Traffic/CityBus") };
            colors = new[]
            {
                Paint(shader, new Color32(50, 102, 136, 255)), Paint(shader, new Color32(144, 58, 55, 255)),
                Paint(shader, new Color32(218, 173, 76, 255)), Paint(shader, new Color32(184, 195, 171, 255)),
                Paint(shader, new Color32(89, 119, 98, 255))
            };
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
            MakeStreetActors(AlpineNetwork.CityWest, AlpineNetwork.CityEast,
                AlpineNetwork.CitySouth, AlpineNetwork.CityNorth);
            MakeStreetActors(AlpineNetwork.MetroWest, AlpineNetwork.MetroEast,
                AlpineNetwork.MetroSouth, AlpineNetwork.MetroNorth);
            MakeStreetActors(AlpineNetwork.OldTownWest, AlpineNetwork.OldTownEast,
                AlpineNetwork.OldTownSouth, AlpineNetwork.OldTownNorth);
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

        void MakeStreetActors(float west, float east, float south, float north)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = Mathf.Lerp(west + 14, east - 35, i);
                float z = i == 0 ? north - 4.72f : south + 4.72f;
                var bike = new GameObject("Cyclist").transform;
                bike.SetParent(transform, false);
                var start = new Vector3(x, AlpineNetwork.CityLevel + .08f, z);
                actors.Add(new StreetActor
                {
                    body = bike, start = start, end = start + Vector3.right * 22, phase = i * 2.3f,
                    visual = new CyclistVisual(bike, rider, colors[(i + 1) % colors.Length], silver, dark)
                });
            }
        }

        void Update()
        {
            timer += Time.deltaTime;
            if (timer < .075f) return;
            float step = Mathf.Min(timer, .25f);
            timer = 0;
            Vector3 player = game.Car.transform.position;
            foreach (Traffic agent in traffic) MoveTraffic(agent, player, step);
            foreach (StreetActor actor in actors) MoveActor(actor, player, Time.time);
        }

        void FixedUpdate()
        {
            Vector3 player = game.Car.transform.position;
            foreach (Traffic agent in traffic)
            {
                if (!agent.initialized || !agent.body.gameObject.activeSelf) continue;
                agent.contact.Move(new Pose(agent.position, agent.heading), player, agent.needsPlacement);
                agent.needsPlacement = false;
            }
        }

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
            Vector3 position = pose.position + facing * Vector3.right * 2.05f;
            if (agent.turnRemaining > 0)
            {
                position = Vector3.Lerp(position, agent.turnFrom, Mathf.SmoothStep(0, 1, agent.turnRemaining / 4));
                facing = Quaternion.RotateTowards(agent.heading, facing, step * 100);
            }
            Vector3 relative = Quaternion.Inverse(facing) * (player - position);
            bool yielding = Mathf.Abs(relative.x) < 3.1f && Mathf.Abs(relative.y) < 3 && relative.z > -1 && relative.z < 11;
            agent.position = position;
            agent.heading = facing;
            agent.initialized = true;
            if (pedestrians && pedestrians.CrossingAhead(position, facing)) yielding = true;
            foreach (Traffic other in traffic)
            {
                if (other == agent || other.road != agent.road || other.direction != agent.direction) continue;
                float gap = (other.distance - agent.distance) * agent.direction;
                if (gap > 0 && gap < 11) { yielding = true; break; }
            }
            float target = agent.road.IsUrban ? Mathf.Min(8, agent.cruise) : agent.cruise;
            if (agent.turnRemaining > 0) target = Mathf.Min(target, 5);
            agent.speed = Mathf.MoveTowards(agent.speed, yielding ? 0 : target, step * (yielding ? 9 : 4));
            float movement = step * agent.speed;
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
            bool visible = (player - position).sqrMagnitude < 175 * 175;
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

        static void MoveActor(StreetActor actor, Vector3 player, float seconds)
        {
            float cycle = (seconds + actor.phase) * .18f;
            Vector3 position = Vector3.Lerp(actor.start, actor.end, Mathf.PingPong(cycle, 1));
            bool visible = (player - position).sqrMagnitude < 100 * 100;
            if (actor.body.gameObject.activeSelf != visible) actor.body.gameObject.SetActive(visible);
            if (!visible) return;
            if (Physics.Raycast(position + Vector3.up * .5f, Vector3.down, out var contact, 1.35f, 1,
                    QueryTriggerInteraction.Ignore))
                position.y = contact.point.y + .012f;
            Vector3 direction = ((int)cycle % 2 == 0 ? 1 : -1) * (actor.end - actor.start);
            actor.body.SetPositionAndRotation(position,
                Quaternion.RotateTowards(actor.body.rotation, Quaternion.LookRotation(direction), 19));
            actor.visual.Animate(cycle * Vector3.Distance(actor.start, actor.end));
        }
    }
}
