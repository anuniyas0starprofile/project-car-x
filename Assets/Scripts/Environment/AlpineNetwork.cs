using System.Collections.Generic;
using UnityEngine;

namespace Roadster
{
    public sealed class AlpineNetwork
    {
        public const float WaterLevel = -1.25f;
        public const float MinX = -511, MaxX = 656, MinZ = -328, MaxZ = 310;
        public const float CityWest = -430, CityEast = -270, CitySouth = -85, CityNorth = 35, CityLevel = 6;
        public const float MetroWest = 394, MetroEast = 594, MetroSouth = -56, MetroNorth = 94;
        public const float OldTownWest = 412, OldTownEast = 568, OldTownSouth = 164, OldTownNorth = 276;
        public static readonly Vector2 DuneCenter = new(490, -218);
        static readonly int[] StartingRoads = { 0, 1, 2, 3, 11, 18, 27 };
        const float CellSize = 24;
        const float RoadInfluence = 34;
        readonly Dictionary<Vector2Int, List<Section>> cells = new();
        readonly List<Section> sections = new();
        public AlpineRoute[] Roads { get; }
        public int StartCount => StartingRoads.Length;
        public FlightFuelStop[] FuelStops { get; }
        public Vector3[] Junctions { get; }
        public float Length { get; }
        public AlpineRoute SummitRoad => Roads[27];
        public int SummitIndex { get; }

        readonly struct Section
        {
            public readonly AlpineRoute Road;
            public readonly int Index;
            public readonly Vector2 Start, Delta;
            public readonly float InverseLengthSquared;

            public Section(AlpineRoute road, int index)
            {
                Road = road;
                Index = index;
                Start = GroundPoint(road.Center[index]);
                Delta = GroundPoint(road.Center[index + 1]) - Start;
                InverseLengthSquared = 1 / Delta.sqrMagnitude;
            }
        }

        public readonly struct RoadHit
        {
            public readonly AlpineRoute Road;
            public readonly int Index;
            public readonly float Progress, Distance;
            public float Elevation => Mathf.Lerp(Road.Center[Index].y, Road.Center[Index + 1].y, Progress);
            public Pose Pose => Road.GetPose(Index, Progress);

            public RoadHit(AlpineRoute road, int index, float progress, float distance)
            {
                Road = road;
                Index = index;
                Progress = progress;
                Distance = distance;
            }
        }

        public AlpineNetwork()
        {
            var ring = new Vector3[289];
            for (int i = 0; i < ring.Length; i++)
            {
                float t = i * (2 * Mathf.PI / (ring.Length - 1));
                ring[i] = new Vector3(113 * Mathf.Cos(t) - 15 * Mathf.Sin(t * 3) + 6 * Mathf.Sin(t * 5),
                    3.2f + 2.4f * Mathf.Sin(t * 2 + .2f) + 1.4f * Mathf.Sin(t + .15f),
                    90 * Mathf.Sin(t) + 8 * Mathf.Sin(t * 2));
            }
            ring[^1] = ring[0];
            var junctions = new List<Vector3> { ring[70], ring[100], ring[272], ring[41], ring[129], ring[205] };
            float middleX = (CityWest + CityEast) * .5f;
            float middleZ = (CitySouth + CityNorth) * .5f;
            foreach (float x in new[] { CityWest, middleX, CityEast })
            foreach (float z in new[] { CitySouth, middleZ, CityNorth })
                junctions.Add(CityPoint(x, z));
            var valleyNorth = new Vector3(300, 7, 24);
            var valleySouth = new Vector3(264, 5, -124);
            var valleyHill = new Vector3(252, 9, 69);
            var axalpFork = new Vector3(-144, 38, 187);
            junctions.Add(valleyNorth);
            junctions.Add(valleySouth);
            float metroX = (MetroWest + MetroEast) * .5f, metroZ = (MetroSouth + MetroNorth) * .5f;
            foreach (float x in new[] { MetroWest, metroX, MetroEast })
            foreach (float z in new[] { MetroSouth, metroZ, MetroNorth })
                junctions.Add(CityPoint(x, z));
            float oldX = (OldTownWest + OldTownEast) * .5f, oldZ = (OldTownSouth + OldTownNorth) * .5f;
            junctions.Add(valleyHill);
            foreach (float x in new[] { OldTownWest, oldX, OldTownEast })
            foreach (float z in new[] { OldTownSouth, oldZ, OldTownNorth })
                junctions.Add(CityPoint(x, z));
            junctions.Add(axalpFork);
            Junctions = junctions.ToArray();
            for (int i = 0; i < ring.Length; i++) ring[i] = FlattenJunctions(ring[i]);

            Roads = new[]
            {
                new AlpineRoute("Brienz Lakeside", ring, true),
                Branch("Axalp Pass", Junctions[0],
                    new(26, 5.3f, 112), new(46, 7.6f, 143), new(79, 10, 162), new(70, 16, 211),
                    new(26, 23, 251), new(-42, 31, 253), new(-109, 38, 223),
                    axalpFork, new(-132, 32, 157), new(-87, 21, 145),
                    new(-61, 13, 126), new(-80, 6, 94), Junctions[1]),
                Branch("Meiringen Valley", Junctions[2],
                    new(137, 2, -40), new(174, 3, -71), new(218, 4, -109),
                    new(264, 5, -124), new(306, 6, -90), new(319, 6, -33),
                    new(300, 7, 24), new(252, 9, 69), new(191, 12, 99),
                    new(129, 10, 116), new(91, 8, 110), new(68, 7, 96), Junctions[3]),
                Branch("Interlaken Approach", Junctions[4], new(-152, 4.1f, 32), new(-185, 5.2f, CityNorth),
                    CityPoint(-220, CityNorth), CityPoint(CityEast, CityNorth)),
                Branch("South Valley Road", Junctions[5], new(-100, 3.1f, -109), new(-161, 5, -123),
                    new(-207, 6, -105), CityPoint(-237, CitySouth), CityPoint(CityEast, CitySouth)),
                Street("Höheweg", CityEast, CityNorth, CityWest, CityNorth),
                Street("Market Street", CityEast, middleZ, CityWest, middleZ),
                Street("Jungfrau Road", CityEast, CitySouth, CityWest, CitySouth),
                Street("Stationstrasse", CityEast, CityNorth, CityEast, CitySouth),
                Street("Kirchstrasse", middleX, CityNorth, middleX, CitySouth),
                Street("West Ring", CityWest, CityNorth, CityWest, CitySouth),
                Branch("Zürich Approach", valleyNorth, new(330, 6.8f, 26), CityPoint(362, metroZ),
                    CityPoint(MetroWest, metroZ)),
                Street("Bahnhofstrasse", MetroWest, metroZ, MetroEast, metroZ),
                Street("Central Avenue", MetroWest, MetroNorth, MetroEast, MetroNorth),
                Street("Lake District Avenue", MetroWest, MetroSouth, MetroEast, MetroSouth),
                Street("West Boulevard", MetroWest, MetroSouth, MetroWest, MetroNorth),
                Street("Tramway Street", metroX, MetroSouth, metroX, MetroNorth),
                Street("East Boulevard", MetroEast, MetroSouth, MetroEast, MetroNorth),
                Branch("Sandstone Trail", valleySouth, new(319, 6, -142), new(362, 7, -174), new(411, 8, -207),
                    new(452, 10, -261), new(512, 11, -283), new(580, 9, -244), new(610, 8, -180),
                    new(580, 7, -121), new(535, 6, -86), CityPoint(metroX, MetroSouth)),
                Branch("Lucerne Link", CityPoint(metroX, MetroNorth), CityPoint(494, 121), CityPoint(oldX, OldTownSouth)),
                Branch("Hill Country Road", valleyHill, new(294, 8, 96), new(337, 7, 132), new(371, 6, 181),
                    CityPoint(392, oldZ), CityPoint(OldTownWest, oldZ)),
                Street("Market Quay", OldTownWest, oldZ, OldTownEast, oldZ),
                Street("Old Town North", OldTownWest, OldTownNorth, OldTownEast, OldTownNorth),
                Street("Old Town South", OldTownWest, OldTownSouth, OldTownEast, OldTownSouth),
                Street("Watchtower Lane", oldX, OldTownSouth, oldX, OldTownNorth),
                Street("West Gate", OldTownWest, OldTownSouth, OldTownWest, OldTownNorth),
                Street("East Gate", OldTownEast, OldTownSouth, OldTownEast, OldTownNorth),
                Branch("Summit Hairpins", axalpFork, new(-163, 40, 200), new(-191, 44, 230),
                    new(-212, 46, 243), new(-230, 48, 237), new(-235, 50, 221), new(-219, 52, 207),
                    new(-192, 53, 199), new(-190, 54, 182), new(-214, 56, 173), new(-239, 57, 169),
                    new(-259, 55, 158), new(-265, 48, 137), new(-254, 37, 116), new(-247, 28, 98),
                    new(-248, 19, 82), new(-259, 12.6f, 66), new(-268, 7.1f, 52), CityPoint(CityEast, CityNorth))
            };
            int summit = 1;
            for (int i = 2; i < SummitRoad.SegmentCount; i++)
                if (SummitRoad.Center[i].y > SummitRoad.Center[summit].y) summit = i;
            SummitIndex = summit;
            FuelStops = new[]
            {
                new FlightFuelStop(Roads[0], 4),
                new FlightFuelStop(Roads[1], Roads[1].IndexAtDistance(37)),
                new FlightFuelStop(Roads[2], Roads[2].IndexAtDistance(37)),
                new FlightFuelStop(Roads[3], Roads[3].IndexAtDistance(Roads[3].Length - 27)),
                new FlightFuelStop(Roads[11], Roads[11].IndexAtDistance(Roads[11].Length - 25))
            };
            foreach (var road in Roads)
            {
                Length += road.Length;
                for (int i = 0; i < road.SegmentCount; i++) AddSection(new Section(road, i));
            }
        }

        public Pose StartPose(int index)
        {
            AlpineRoute road = StartRoad(index);
            float distance = index == 3 || index == 4 ? road.Length - 30 : index == 5 ? 215 :
                index == 6 ? road.Distance[SummitIndex] - 22 : 29;
            return road.GetPose(index == 0 ? 2 : road.IndexAtDistance(distance));
        }

        public AlpineRoute StartRoad(int index) => Roads[StartingRoads[index]];

        public static float CityDistance(float x, float z)
        {
            return Mathf.Min(Mathf.Min(DistanceToBlock(x, z, CityWest, CityEast, CitySouth, CityNorth),
                    DistanceToBlock(x, z, MetroWest, MetroEast, MetroSouth, MetroNorth)),
                DistanceToBlock(x, z, OldTownWest, OldTownEast, OldTownSouth, OldTownNorth));
        }

        static float DistanceToBlock(float x, float z, float west, float east, float south, float north)
        {
            float dx = Mathf.Max(0, Mathf.Max(west - x, x - east));
            float dz = Mathf.Max(0, Mathf.Max(south - z, z - north));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static float DuneWeight(float x, float z)
        {
            float dx = (x - DuneCenter.x) / 146, dz = (z - DuneCenter.y) / 102;
            return 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.66f, 1.12f, dx * dx + dz * dz));
        }

        public static Vector3 CityPoint(float x, float z) => new(x, CityLevel, z);

        static AlpineRoute Street(string name, float x0, float z0, float x1, float z1)
        {
            Vector3 first = CityPoint(x0, z0), last = CityPoint(x1, z1);
            // Sample on whole two-metre steps so the nine grid intersections share vertices.
            int segments = Mathf.RoundToInt(Vector3.Distance(first, last) / 2);
            var points = new Vector3[segments + 1];
            for (int i = 0; i <= segments; i++) points[i] = Vector3.Lerp(first, last, (float)i / segments);
            return new AlpineRoute(name, points, urban: true);
        }

        public FlightFuelStop FuelStopFor(AlpineRoute road)
        {
            foreach (var stop in FuelStops)
                if (stop.Road == road) return stop;
            return null;
        }

        AlpineRoute Branch(string name, params Vector3[] anchors)
        {
            var points = new List<Vector3> { anchors[0] };
            for (int i = 0; i < anchors.Length - 1; i++)
            {
                Vector3 start = anchors[i], end = anchors[i + 1];
                Vector3 before = i > 0 ? anchors[i - 1] : 2 * start - end;
                Vector3 after = i + 2 < anchors.Length ? anchors[i + 2] : 2 * end - start;
                Vector3 firstTangent = (end - before).normalized * Vector3.Distance(start, end) * .88f;
                Vector3 lastTangent = (after - start).normalized * Vector3.Distance(start, end) * .88f;
                int samples = Mathf.CeilToInt(Vector3.Distance(start, end) / 2.4f);
                for (int step = 1; step <= samples; step++)
                {
                    float t = (float)step / samples, tt = t * t, ttt = tt * t;
                    Vector3 point = (2 * ttt - 3 * tt + 1) * start + (ttt - 2 * tt + t) * firstTangent
                        + (-2 * ttt + 3 * tt) * end + (ttt - tt) * lastTangent;
                    points.Add(FlattenJunctions(point));
                }
            }
            return new AlpineRoute(name, points.ToArray());
        }

        Vector3 FlattenJunctions(Vector3 point)
        {
            foreach (var junction in Junctions)
            {
                float distance = (GroundPoint(point) - GroundPoint(junction)).magnitude;
                if (distance >= 24) continue;
                point.y = Mathf.Lerp(junction.y, point.y, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(10, 24, distance)));
            }
            return point;
        }

        public bool IsJunction(Vector3 point, float radius)
        {
            foreach (var junction in Junctions)
                if ((GroundPoint(point) - GroundPoint(junction)).sqrMagnitude < radius * radius) return true;
            return false;
        }

        void AddSection(Section section)
        {
            sections.Add(section);
            Vector2 end = section.Start + section.Delta;
            Vector2 bounds = Vector2.one * RoadInfluence;
            Vector2Int min = Cell(Vector2.Min(section.Start, end) - bounds);
            Vector2Int max = Cell(Vector2.Max(section.Start, end) + bounds);
            for (int x = min.x; x <= max.x; x++)
            for (int z = min.y; z <= max.y; z++)
            {
                var key = new Vector2Int(x, z);
                if (!cells.TryGetValue(key, out var entries))
                    cells.Add(key, entries = new List<Section>());
                entries.Add(section);
            }
        }

        public bool Nearby(Vector3 position, out RoadHit hit)
        {
            Vector2 flat = GroundPoint(position);
            if (cells.TryGetValue(Cell(flat), out var entries))
            {
                hit = Nearest(flat, entries);
                return true;
            }
            hit = default;
            return false;
        }

        public RoadHit Closest(Vector3 position) =>
            Nearby(position, out RoadHit nearby) && nearby.Distance < RoadInfluence
                ? nearby : Nearest(GroundPoint(position), sections);

        static RoadHit Nearest(Vector2 flat, List<Section> entries)
        {
            Section best = default;
            float fraction = 0, distance = float.PositiveInfinity;
            foreach (Section section in entries)
            {
                Vector2 offset = flat - section.Start;
                float progress = Mathf.Clamp01(Vector2.Dot(offset, section.Delta) * section.InverseLengthSquared);
                float candidate = (offset - section.Delta * progress).sqrMagnitude;
                if (candidate >= distance) continue;
                best = section;
                fraction = progress;
                distance = candidate;
            }
            return new RoadHit(best.Road, best.Index, fraction, Mathf.Sqrt(distance));
        }

        public static bool Outside(Vector3 p, float margin = 0) =>
            p.x < MinX - margin || p.x > MaxX + margin || p.z < MinZ - margin || p.z > MaxZ + margin;

        public static Vector2 MapPosition(Vector3 p) => new(
            Mathf.InverseLerp(MinX, MaxX, p.x), Mathf.InverseLerp(MaxZ, MinZ, p.z));

        static Vector2 GroundPoint(Vector3 p) => new(p.x, p.z);
        static Vector2Int Cell(Vector2 p) => new(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.y / CellSize));
    }
}
