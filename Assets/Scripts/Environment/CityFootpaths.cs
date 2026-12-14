using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roadster
{
    public sealed class CityFootpaths
    {
        public enum Place { Sidewalk, Shop, Transit, Square, Bench, Station, Lookout }

        public readonly struct Link
        {
            public readonly int To, Signal;
            public Link(int to, int signal) { To = to; Signal = signal; }
        }

        public sealed class Node
        {
            public readonly Vector3 Position;
            public readonly List<Link> Links = new();
            public Place Use;
            public Vector3 Facing;
            public Node(Vector3 position) { Position = position; }
        }

        public readonly List<Node> Nodes = new();
        public readonly List<int> Destinations = new();
        public readonly Vector3 Center;
        public readonly int Population;
        public readonly float Radius;
        readonly MeshRenderer[] green = new MeshRenderer[2], red = new MeshRenderer[2];
        int[] previous, queue;

        public CityFootpaths(float west, float east, float south, float north, int population,
            Transform root, Shader shader, bool station = false)
        {
            Population = population;
            Center = Position((west + east) * .5f, (south + north) * .5f);
            Radius = Mathf.Max(east - west, north - south) * .57f + 44;
            var blocks = new int[2, 2, 8];
            float width = (east - west) * .5f, depth = (north - south) * .5f;
            for (int x = 0; x < 2; x++)
            for (int z = 0; z < 2; z++)
                AddBlock(blocks, x, z, west + x * width, south + z * depth, width, depth);

            var pole = new StageGeometry();
            var greenLamps = new[] { new StageGeometry(), new StageGeometry() };
            var redLamps = new[] { new StageGeometry(), new StageGeometry() };
            for (int i = 0; i < 2; i++)
            {
                Crossing(blocks[0, i, 4], blocks[1, i, 1], 0, pole, greenLamps[0], redLamps[0]);
                Crossing(blocks[0, i, 5], blocks[1, i, 0], 0, pole, greenLamps[0], redLamps[0]);
                Crossing(blocks[i, 0, 2], blocks[i, 1, 7], 1, pole, greenLamps[1], redLamps[1]);
                Crossing(blocks[i, 0, 3], blocks[i, 1, 6], 1, pole, greenLamps[1], redLamps[1]);
            }
            var benches = new StageGeometry();
            for (int x = 0; x < 2; x++)
            for (int z = 0; z < 2; z++)
            {
                Mark(blocks[x, z, 5], Place.Shop, Vector3.right);
                Mark(blocks[x, z, 1], z == 1 && station ? Place.Station : Place.Transit, Vector3.left);
                int square = blocks[x, z, 3];
                Mark(square, Place.Square, Vector3.right);
                int companion = Add(Nodes[square].Position + Vector3.left * 1.55f);
                Join(square, companion);
                Mark(companion, Place.Square, Vector3.left);
            }
            // The green and forecourt have room behind the paving for a bench and its approach.
            BenchAt(blocks[1, 0, 6], new Vector3(-.4f, 0, 1.55f), Vector3.back, benches);
            BenchAt(blocks[0, 1, 2], new Vector3(.4f, 0, -1.55f), Vector3.forward, benches);
            pole.Create("Pedestrian signal poles", root, Paint(shader, new Color32(49, 61, 65, 255)), shadows: false);
            benches.Create("Public benches", root, Paint(shader, new Color32(129, 93, 66, 255)), shadows: false);
            Material go = Paint(shader, new Color32(102, 222, 173, 255));
            Material stop = Paint(shader, new Color32(245, 113, 91, 255));
            foreach (Material lamp in new[] { go, stop })
            {
                lamp.EnableKeyword("_EMISSION");
                lamp.SetColor("_EmissionColor", lamp.color * .48f);
            }
            for (int i = 0; i < 2; i++)
            {
                green[i] = greenLamps[i].Create("Walk lights", root, go, shadows: false);
                red[i] = redLamps[i].Create("Wait lights", root, stop, shadows: false);
            }
            InitSearch();
        }

        public CityFootpaths(Pose lookout)
        {
            Vector3 across = Vector3.Cross(Vector3.up, lookout.rotation * Vector3.forward).normalized;
            Vector3 along = Vector3.Cross(across, Vector3.up);
            Center = lookout.position - across * 8.2f;
            Radius = 44;
            Population = 2;
            for (int i = 0; i < 3; i++)
                Mark(Add(Center + along * (i - 1) * 3.2f), Place.Lookout, -across);
            Join(0, 1);
            Join(1, 2);
            InitSearch();
        }

        static Vector3 Position(float x, float z) => new(x, AlpineNetwork.CityLevel + .08f, z);
        static Material Paint(Shader shader, Color color) => new(shader) { color = color };

        void InitSearch()
        {
            queue = new int[Nodes.Count];
            previous = new int[Nodes.Count];
        }

        int Add(Vector3 point)
        {
            Nodes.Add(new Node(point));
            return Nodes.Count - 1;
        }

        void Mark(int node, Place place, Vector3 facing)
        {
            Nodes[node].Use = place;
            Nodes[node].Facing = facing;
            Destinations.Add(node);
        }

        void Join(int a, int b, int signal = -1)
        {
            Nodes[a].Links.Add(new Link(b, signal));
            Nodes[b].Links.Add(new Link(a, signal));
        }

        void AddBlock(int[,,] blocks, int col, int row, float x, float z, float width, float depth)
        {
            const float offset = 5.8f, cross = 10;
            Vector3[] corners = { Position(x + offset, z + cross), Position(x + offset, z + depth - cross),
                Position(x + cross, z + depth - offset), Position(x + width - cross, z + depth - offset),
                Position(x + width - offset, z + depth - cross), Position(x + width - offset, z + cross),
                Position(x + width - cross, z + offset), Position(x + cross, z + offset) };
            for (int i = 0; i < corners.Length; i++) blocks[col, row, i] = Add(corners[i]);
            for (int i = 0; i < corners.Length; i++) Join(blocks[col, row, i], blocks[col, row, (i + 1) % corners.Length]);
        }

        void Crossing(int a, int b, int axis, StageGeometry poles, StageGeometry go, StageGeometry stop)
        {
            Join(a, b, axis);
            Vector3 sideways = Vector3.Cross(Vector3.up, Nodes[b].Position - Nodes[a].Position).normalized;
            for (int side = 0; side <= 1; side++)
            {
                Vector3 at = Nodes[side == 0 ? a : b].Position + sideways * 1.7f;
                poles.Box(at + Vector3.up * 1.18f, new Vector3(.1f, 2.36f, .1f), Quaternion.identity);
                poles.Box(at + Vector3.up * 2.23f, new Vector3(.25f, .38f, .25f), Quaternion.identity);
                Vector3 face = (Nodes[side == 0 ? b : a].Position - at).normalized * .12f;
                go.Box(at + Vector3.up * 2.17f + face, new Vector3(.135f, .126f, .135f), Quaternion.identity);
                stop.Box(at + Vector3.up * 2.31f + face, new Vector3(.135f, .126f, .135f), Quaternion.identity);
            }
        }

        void BenchAt(int approach, Vector3 offset, Vector3 facing, StageGeometry benches)
        {
            int seat = Add(Nodes[approach].Position + offset);
            Join(approach, seat);
            Mark(seat, Place.Bench, facing);
            Vector3 back = Nodes[seat].Position - facing * .23f;
            Quaternion orientation = Quaternion.LookRotation(facing);
            benches.Box(back + Vector3.up * .42f, new Vector3(1.68f, .11f, .52f), orientation);
            benches.Box(back - facing * .2f + Vector3.up * .68f, new Vector3(1.68f, .36f, .085f), orientation);
            for (int i = -1; i <= 1; i += 2)
                benches.Box(back + orientation * Vector3.right * (i * .63f) + Vector3.up * .2f,
                    new Vector3(.11f, .4f, .38f), orientation);
        }

        public static bool Green(int axis, float time)
        {
            return axis < 0 || Mathf.Repeat(time + axis * 9, 18) < 7;
        }

        public void UpdateSignals(float time)
        {
            for (int i = 0; i < 2; i++)
            {
                if (!green[i]) continue;
                bool walk = Green(i, time);
                green[i].enabled = walk;
                red[i].enabled = !walk;
            }
        }

        public bool Route(int from, int to, List<int> route)
        {
            route.Clear();
            if (from == to) return true;
            Array.Fill(previous, -1);
            int head = 0, tail = 1;
            queue[0] = from;
            previous[from] = from;
            while (head < tail)
            {
                int source = queue[head++];
                foreach (var link in Nodes[source].Links)
                {
                    if (previous[link.To] >= 0) continue;
                    previous[link.To] = source;
                    queue[tail++] = link.To;
                }
                if (previous[to] < 0) continue;
                for (int step = to; step != from; step = previous[step]) route.Add(step);
                route.Reverse();
                return true;
            }
            return false;
        }

        public int Signal(int from, int to)
        {
            foreach (Link link in Nodes[from].Links) if (link.To == to) return link.Signal;
            return -1;
        }
    }
}
