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
        }

        sealed class StreetActor
        {
            public Transform body, leftLeg, rightLeg, arm;
            public Vector3 start, end;
            public float phase;
            public int activity;
        }

        readonly List<Traffic> traffic = new();
        readonly List<StreetActor> actors = new();
        SwissPrototype game;
        PedestrianLife pedestrians;
        Material dark, window, lamp, skin, silver;
        Material[] colors;
        float timer;

        public void Configure(SwissPrototype prototype, Shader shader)
        {
            game = prototype;
            Physics.IgnoreLayerCollision(TrafficContact.Layer, TrafficContact.Layer);
            dark = Paint(shader, new Color32(29, 34, 36, 255));
            window = Paint(shader, new Color32(45, 75, 89, 255));
            lamp = Paint(shader, new Color32(232, 80, 47, 255));
            silver = Paint(shader, new Color32(191, 196, 191, 255));
            skin = Paint(shader, new Color32(213, 163, 121, 255));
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
                    road = road,
                    distance = Mathf.Lerp(13, road.Length - 10, Mathf.Repeat(.21f + i * .271f, 1)),
                    direction = i % 2 == 0 ? 1 : -1,
                    cruise = (road.IsUrban ? 7.5f : 12.5f) - kind
                };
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
            var shell = new StageGeometry();
            var windows = new StageGeometry();
            var tires = new StageGeometry();
            var lights = new StageGeometry();
            float size = kind == 0 ? 4.15f : kind == 1 ? 7.6f : 9;
            float width = kind == 0 ? 1.72f : 2.22f;
            contact = new TrafficContact(vehicle, width, kind == 0 ? 1.35f : 2.40f, size);
            shell.Box(new Vector3(0, .65f, 0), new Vector3(width, .7f, size), Quaternion.identity);
            if (kind == 1)
            {
                shell.Box(new Vector3(0, 1.69f, -1.0f), new Vector3(width, 1.94f, size - 2.03f), Quaternion.identity);
                shell.Box(new Vector3(0, 1.37f, 2.97f), new Vector3(width, 1.39f, 1.64f), Quaternion.identity);
                windows.Box(new Vector3(0, 1.66f, 3.80f), new Vector3(1.76f, .53f, .028f), Quaternion.identity);
            }
            else
            {
                float height = kind == 0 ? .52f : 1.61f;
                windows.Box(new Vector3(0, 1.0f + height * .5f, .09f),
                    new Vector3(width * .85f, height, size * (kind == 0 ? .48f : .97f)), Quaternion.identity);
                if (kind == 2)
                    for (int pane = -3; pane <= 3; pane++)
                        shell.Box(new Vector3(0, 1.78f, pane * 1.13f), new Vector3(width, 1.55f, .09f), Quaternion.identity);
                shell.Box(new Vector3(0, 1.02f + height, .09f), new Vector3(width * .92f, .15f, size * (kind == 0 ? .47f : .98f)), Quaternion.identity);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int axle = -1; axle <= 1; axle += 2)
                    tires.Box(new Vector3(side * width * .43f, .30f, axle * size * .32f),
                        new Vector3(.28f, .59f, .67f), Quaternion.identity);
                lights.Box(new Vector3(side * width * .34f, .69f, -size * .5f), new Vector3(.32f, .13f, .025f), Quaternion.identity);
                windows.Box(new Vector3(side * width * .34f, .68f, size * .5f), new Vector3(.27f, .13f, .025f), Quaternion.identity);
            }
            shell.Create("Vehicle body", vehicle, colors[index % colors.Length], shadows: false);
            windows.Create("Windows", vehicle, window, shadows: false);
            tires.Create("Tires", vehicle, dark, shadows: false);
            lights.Create("Rear lamps", vehicle, lamp, shadows: false);
            return vehicle;
        }

        void MakeStreetActors(float west, float east, float south, float north)
        {
            for (int i = 0; i < 2; i++)
            {
                float x = Mathf.Lerp(west + 14, east - 35, i);
                float z = i == 0 ? north - 8 : south + 8;
                AddActor(new Vector3(x, AlpineNetwork.CityLevel + .08f, z),
                    new Vector3(x + 22, AlpineNetwork.CityLevel + .08f, z), 1, i);
            }
        }

        void AddActor(Vector3 start, Vector3 end, int activity, int index)
        {
            var body = new GameObject(activity == 1 ? "Cyclist" : activity == 2 ? "Talking pedestrian" : "Walking pedestrian").transform;
            body.SetParent(transform, false);
            var actor = new StreetActor { body = body, start = start, end = end, phase = index * 2.3f, activity = activity };
            float lift = activity == 1 ? .34f : 0;
            Part(body, "Jacket", colors[(index + 1) % colors.Length], new Vector3(0, 1.08f + lift, 0),
                new Vector3(.36f, .54f, .22f));
            Part(body, "Head", skin, new Vector3(0, 1.51f + lift, .03f), new Vector3(.22f, .24f, .21f));
            actor.leftLeg = Part(body, "Left leg", dark, new Vector3(-.095f, .41f + lift, 0), new Vector3(.13f, .69f, .15f));
            actor.rightLeg = Part(body, "Right leg", dark, new Vector3(.095f, .41f + lift, 0), new Vector3(.13f, .69f, .15f));
            actor.arm = Part(body, "Gesture", colors[(index + 1) % colors.Length],
                new Vector3(.24f, 1.04f + lift, .025f), new Vector3(.13f, .45f, .13f));
            if (activity == 1)
            {
                var wheel = new StageGeometry();
                for (int wheelIndex = -1; wheelIndex <= 1; wheelIndex += 2)
                for (int spoke = 0; spoke < 10; spoke++)
                {
                    var angle = Quaternion.Euler(36 * spoke, 0, 0);
                    wheel.Box(new Vector3(0, .33f, wheelIndex * .55f) + angle * Vector3.up * .29f,
                        new Vector3(.078f, .085f, .2f), angle);
                }
                wheel.Create("Bicycle wheels", body, dark, shadows: false);
                Part(body, "Bicycle frame", silver, new Vector3(0, .48f, 0), new Vector3(.08f, .11f, 1.16f));
            }
            actors.Add(actor);
        }

        static Transform Part(Transform parent, string name, Material material, Vector3 position, Vector3 size)
        {
            var part = new StageGeometry();
            part.Box(Vector3.zero, size, Quaternion.identity);
            Transform renderer = part.Create(name, parent, material, shadows: false).transform;
            renderer.localPosition = position;
            return renderer;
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
            agent.speed = Mathf.MoveTowards(agent.speed, yielding ? 0 : agent.cruise, step * (yielding ? 9 : 4));
            agent.distance += agent.direction * step * agent.speed;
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
            var endpoint = agent.direction == 1 ? agent.road.Center[^1] : agent.road.Center[0];
            AlpineRoute selected = null;
            int direction = 1;
            foreach (AlpineRoute road in game.Network.Roads)
            {
                if (road == agent.road || road.IsLoop) continue;
                if ((road.Center[0] - endpoint).sqrMagnitude < .4f) { selected = road; break; }
                if ((road.Center[^1] - endpoint).sqrMagnitude < .4f) { selected = road; direction = -1; break; }
            }
            if (selected != null) { agent.road = selected; agent.direction = direction; }
            else agent.direction *= -1;
            agent.distance = agent.direction == 1 ? 2.5f : agent.road.Length - 2.5f;
        }

        static void MoveActor(StreetActor actor, Vector3 player, float seconds)
        {
            bool talking = actor.activity == 2;
            float cycle = (seconds + actor.phase) * (actor.activity == 1 ? .23f : .089f);
            Vector3 position = Vector3.Lerp(actor.start, actor.end, Mathf.PingPong(cycle, 1));
            bool visible = (player - position).sqrMagnitude < 95 * 95;
            if (actor.body.gameObject.activeSelf != visible) actor.body.gameObject.SetActive(visible);
            if (!visible) return;
            if (talking) actor.body.rotation = Quaternion.Euler(0, actor.phase == 0 ? 90 : -90, 0);
            else actor.body.rotation = Quaternion.LookRotation(((int)cycle % 2 == 0 ? 1 : -1) * (actor.end - actor.start));
            actor.body.position = position;
            float stride = talking ? 0 : Mathf.Sin(seconds * (actor.activity == 1 ? 10 : 8) + actor.phase) * 30;
            actor.leftLeg.localRotation = Quaternion.Euler(stride, 0, 0);
            actor.rightLeg.localRotation = Quaternion.Euler(-stride, 0, 0);
            actor.arm.localRotation = Quaternion.Euler(talking ? -28 + Mathf.Sin(seconds * 3 + actor.phase) * 24 : -stride * .55f, 0, 0);
        }

    }
}
