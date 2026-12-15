using System.Collections.Generic;
using UnityEngine;

namespace Roadster
{
    public sealed class TrafficNetwork
    {
        public readonly struct Leg
        {
            public readonly AlpineRoute Road;
            public readonly float Distance;
            public readonly int Direction, RouteIndex;

            public Leg(AlpineRoute road, float distance, int direction, int routeIndex)
            {
                Road = road;
                Distance = distance;
                Direction = direction;
                RouteIndex = routeIndex;
            }
        }

        sealed class Junction
        {
            public readonly List<Leg> Exits = new();
        }

        readonly Dictionary<AlpineRoute, List<(float distance, Junction junction)>> access = new();

        public TrafficNetwork(AlpineNetwork network)
        {
            foreach (AlpineRoute road in network.Roads) access.Add(road, new());
            foreach (Vector3 location in network.Junctions)
            {
                var junction = new Junction();
                for (int index = 0; index < network.Roads.Length; index++)
                {
                    AlpineRoute road = network.Roads[index];
                    float best = .16f, along = 0;
                    for (int i = 0; i < road.SegmentCount; i++)
                    {
                        Vector3 delta = road.Center[i + 1] - road.Center[i];
                        float t = Mathf.Clamp01(Vector3.Dot(location - road.Center[i], delta) / delta.sqrMagnitude);
                        float error = (road.Center[i] + delta * t - location).sqrMagnitude;
                        if (error >= best) continue;
                        best = error;
                        along = Mathf.Lerp(road.Distance[i], road.Distance[i + 1], t);
                    }
                    if (best >= .16f) continue;
                    access[road].Add((along, junction));
                    if (road.IsLoop || along < road.Length - .3f) junction.Exits.Add(new Leg(road, along, 1, index));
                    if (road.IsLoop || along > .3f) junction.Exits.Add(new Leg(road, along, -1, index));
                }
            }
        }

        public bool Choose(AlpineRoute road, int direction, float before, float after, int[] visits,
            System.Random choice, out Leg selected, out float travelPastJunction)
        {
            selected = default;
            travelPastJunction = 0;
            Junction reached = null;
            float first = float.MaxValue;
            foreach (var anchor in access[road])
            {
                float gap = (anchor.distance - before) * direction;
                if (gap <= 0 || gap > Mathf.Abs(after - before) || gap >= first) continue;
                reached = anchor.junction;
                first = gap;
            }
            if (reached == null) return false;
            int fewest = int.MaxValue, tied = 0;
            foreach (Leg exit in reached.Exits)
            {
                if (exit.Road == road && exit.Direction != direction) continue;
                int count = visits[exit.RouteIndex];
                if (count > fewest) continue;
                if (count < fewest) { fewest = count; tied = 0; }
                if (choice.Next(++tied) == 0) selected = exit;
            }
            travelPastJunction = Mathf.Abs(after - before) - first;
            return tied > 0;
        }
    }
}
