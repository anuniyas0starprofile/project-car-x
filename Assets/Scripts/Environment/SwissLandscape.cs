using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roadster
{
    public sealed partial class SwissLandscape
    {
        readonly AlpineNetwork network;
        readonly Transform root;
        readonly Shader shader;
        readonly System.Random random = new(8119);
        readonly StageGeometry lampPoles = new(), lampBulbs = new();
        public readonly List<Pose> LampPositions = new();
        public Material LampLens { get; private set; }
        public Material RoadSurface { get; private set; }
#if UNITY_STANDALONE_WIN
        public Material LakeSurface { get; private set; }
        Vector3[,] meadowGrid;
        internal void ConfigureGrass(PcRoadsideGrass grass, Camera camera) => grass.Configure(network, MeadowHeight, camera);

        float MeadowHeight(float x, float z)
        {
            Vector3 first = meadowGrid[0, 0];
            float spacing = meadowGrid[1, 0].x - first.x;
            float u = Mathf.Clamp((x - first.x) / spacing, 0, meadowGrid.GetLength(0) - 1.001f);
            float v = Mathf.Clamp((z - first.z) / spacing, 0, meadowGrid.GetLength(1) - 1.001f);
            int ix = Mathf.FloorToInt(u), iz = Mathf.FloorToInt(v);
            float a = u - ix, b = v - iz;
            float y = meadowGrid[ix, iz].y;
            float diagonal = meadowGrid[ix + 1, iz + 1].y;
            return a >= b
                ? y * (1 - a) + meadowGrid[ix + 1, iz].y * (a - b) + diagonal * b
                : y * (1 - b) + meadowGrid[ix, iz + 1].y * (b - a) + diagonal * a;
        }
#endif
        public Pose RaceBoardPose()
        {
            Pose roadside = network.Roads[0].GetPose(11);
            Vector3 side = roadside.rotation * Vector3.right;
            side.y = 0;
            Vector3 position = roadside.position + side * 12.5f;
            position.y = Surface(position.x, position.z);
            return new Pose(position, Quaternion.LookRotation(side.normalized));
        }

        sealed class PineMeshes
        {
            public readonly StageGeometry Trunks = new();
            public readonly StageGeometry Shade = new();
            public readonly StageGeometry Tips = new();
            public readonly StageGeometry Distance = new();
#if UNITY_STANDALONE_WIN
            public readonly StageGeometry Bark = new();
#endif
        }

        public SwissLandscape(AlpineNetwork network, Transform root, Shader shader)
        {
            this.network = network;
            this.root = root;
            this.shader = shader;
        }

        Material Paint(string name, string color, float smooth = .12f)
        {
            ColorUtility.TryParseHtmlString("#" + color, out Color tint);
            var material = new Material(shader) { name = name, color = tint };
            material.SetFloat("_Smoothness", smooth);
#if UNITY_STANDALONE_WIN
            PcSurfaceLibrary.Enhance(material);
#endif
            return material;
        }

        public void Generate()
        {
            RoadSurface = Paint("Asphalt", "333A43");
            LampLens = Paint("Street lamp lenses", "E3D3B4");
            LampLens.EnableKeyword("_EMISSION");
            Terrain();
            Peaks();
            foreach (var road in network.Roads) Road(road);
            Water();
            TreesAndVillage();
            ScenicStops();
            BuildFuelStops();
            BuildCity();
            BuildMetro();
            BuildOldTown();
            BuildRoadsideLamps();
        }

        void BuildRoadsideLamps()
        {
            foreach (AlpineRoute route in network.Roads)
            {
                float spacing = route.IsUrban ? 47 : 83;
                for (float distance = 24; distance < route.Length - 16; distance += spacing)
                {
                    if (route.OnBridge(route.IndexAtDistance(distance))) continue;
                    Pose road = route.PoseAtDistance(distance);
                    Vector3 side = Vector3.ProjectOnPlane(road.rotation * Vector3.right, Vector3.up).normalized;
                    Vector3 post = road.position + side * 7.4f;
                    if (network.Nearby(post, out var nearest) && nearest.Distance < 5.7f) continue;
                    post.y = Surface(post.x, post.z);
                    RoadLamp(post, -side);
                }
            }
            lampPoles.Create("Road and lookout lamp posts", root, Paint("Powder-coated lamp steel", "313E46"), shadows: false);
            lampBulbs.Create("Road and lookout lamp lenses", root, LampLens, shadows: false);
        }

        void RoadLamp(Vector3 position, Vector3 towardRoad)
        {
            Vector3 lens = position + Vector3.up * 4.9f + towardRoad * 1.05f;
            Quaternion angle = Quaternion.LookRotation(towardRoad);
            lampPoles.Box(position + Vector3.up * 2.45f, new Vector3(.15f, 4.9f, .15f), angle);
            lampPoles.Box(position + Vector3.up * 4.9f + towardRoad * .51f,
                new Vector3(.12f, .13f, 1.08f), angle);
            lampBulbs.Box(lens, new Vector3(.43f, .13f, .7f), angle);
            LampPositions.Add(new Pose(lens - Vector3.up * .16f,
                Quaternion.LookRotation(towardRoad * .44f - Vector3.up)));
        }

        float Surface(float x, float z)
        {
            float radial = Mathf.Sqrt(x * x / (93 * 93) + z * z / (77 * 77));
            float noise = Mathf.PerlinNoise(x * .027f + 12, z * .027f + 48);
            float land = (noise - .42f) * 9
                + Hill(x, z, -105, 228, 119, 108, 33)
                + Hill(x, z, 77, 222, 82, 103, 16)
                + Hill(x, z, 280, 89, 115, 105, 11)
                + Hill(x, z, -225, -154, 77, 120, 24);
            float basin = Mathf.SmoothStep(-5.7f, Mathf.Max(-.9f, land), Mathf.InverseLerp(.66f, .99f, radial));
            float dune = AlpineNetwork.DuneWeight(x, z);
            float crest = Mathf.Sin(x * .12f + z * .031f + Mathf.Sin(z * .10f));
            basin = Mathf.Lerp(basin, 5 + (crest * crest) * 12 + noise * 3, dune);
            basin = Mathf.SmoothStep(AlpineNetwork.CityLevel - .67f, basin,
                Mathf.InverseLerp(8, 47, AlpineNetwork.CityDistance(x, z)));
            if (!network.Nearby(new Vector3(x, 0, z), out var road)) return basin;
            if (road.Road.OnBridge(road.Index) && road.Distance < 13)
                return Mathf.Lerp(-4.7f, basin, Mathf.InverseLerp(6, 13, road.Distance));
            float bank = road.Elevation - .67f;
            FlightFuelStop fuelStop = network.FuelStopFor(road.Road);
            float shoulder = fuelStop?.PavementEdge(road.Index) ?? AlpineRoute.HalfWidth;
            return Mathf.Lerp(bank, basin, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(shoulder + 4, 31, road.Distance)));
        }

        static float Hill(float x, float z, float cx, float cz, float width, float depth, float height)
        {
            float nx = (x - cx) / width, nz = (z - cz) / depth;
            float falloff = Mathf.Clamp01(1 - nx * nx - nz * nz);
            return height * falloff * falloff;
        }

        void Terrain()
        {
            const int xCells = 320, zCells = 192, tile = 32;
            const float step = 4;
            var grid = new Vector3[xCells + 1, zCells + 1];
#if UNITY_STANDALONE_WIN
            meadowGrid = grid;
#endif
            for (int x = 0; x <= xCells; x++)
            for (int z = 0; z <= zCells; z++)
            {
                float px = AlpineNetwork.MinX - 75 + x * step;
                float pz = AlpineNetwork.MinZ - 65 + z * step;
                grid[x, z] = new Vector3(px, Surface(px, pz), pz);
            }
            Material[] meadow = { Paint("Meadow shade", "557D51"), Paint("Meadow", "658655"),
                Paint("Sunny meadow", "769663"), Paint("Sandstone dunes", "BD9160") };
            int[] collisionTriangles = TerrainIndices(tile);
#if UNITY_STANDALONE_WIN
            Vector3 basePoint = grid[0, 0];
            Vector3 TerrainNormal(Vector3 p)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt((p.x - basePoint.x) / step), 1, xCells - 1);
                int z = Mathf.Clamp(Mathf.RoundToInt((p.z - basePoint.z) / step), 1, zCells - 1);
                return new Vector3(grid[x - 1, z].y - grid[x + 1, z].y, 2 * step,
                    grid[x, z - 1].y - grid[x, z + 1].y).normalized;
            }
#endif
            for (int tileX = 0; tileX < xCells; tileX += tile)
            for (int tileZ = 0; tileZ < zCells; tileZ += tile)
            {
                var geometry = new[] { new StageGeometry(), new StageGeometry(), new StageGeometry(), new StageGeometry() };
                for (int x = tileX; x < tileX + tile; x++)
                for (int z = tileZ; z < tileZ + tile; z++)
                {
#if UNITY_STANDALONE_WIN
                    int shade = 1;
#else
                    float noise = Mathf.PerlinNoise((x - 64) * .18f + 5, z * .18f + 12);
                    int shade = noise < .43f ? 0 : noise < .58f ? 1 : 2;
#endif
                    if (AlpineNetwork.DuneWeight(grid[x, z].x, grid[x, z].z) > .3f) shade = 3;
                    geometry[shade].Quad(grid[x, z], grid[x, z + 1], grid[x + 1, z + 1], grid[x + 1, z]);
                }
                for (int i = 0; i < meadow.Length; i++)
#if UNITY_STANDALONE_WIN
                    geometry[i].Create("Alpine terrain", root, meadow[i], shadows: false, normalAt: TerrainNormal);
#else
                    geometry[i].Create("Alpine terrain", root, meadow[i], shadows: false);
#endif
                TerrainCollider(grid, tileX, tileZ, tile, collisionTriangles);
            }
        }

        static int[] TerrainIndices(int tile)
        {
            var triangles = new int[tile * tile * 6];
            int stride = tile + 1;
            int index = 0;
            for (int x = 0; x < tile; x++)
            for (int z = 0; z < tile; z++)
            {
                int a = x * stride + z;
                triangles[index++] = a;
                triangles[index++] = a + 1;
                triangles[index++] = a + stride + 1;
                triangles[index++] = a;
                triangles[index++] = a + stride + 1;
                triangles[index++] = a + stride;
            }
            return triangles;
        }

        void TerrainCollider(Vector3[,] grid, int tileX, int tileZ, int tile, int[] triangles)
        {
            int stride = tile + 1;
            var points = new Vector3[stride * stride];
            for (int x = 0; x <= tile; x++)
            for (int z = 0; z <= tile; z++)
                points[x * stride + z] = grid[tileX + x, tileZ + z];

            var surface = new Mesh { name = "Indexed alpine terrain", vertices = points, triangles = triangles };
            var obj = new GameObject("Alpine terrain collision");
            obj.transform.SetParent(root, false);
            var collider = obj.AddComponent<MeshCollider>();
            // The indexed grid already shares edge vertices and has no degenerate triangles.
            collider.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation |
                MeshColliderCookingOptions.UseFastMidphase;
            collider.sharedMesh = surface;
        }

        void Peaks()
        {
            var rock = new StageGeometry();
            var dark = new StageGeometry();
            var snow = new StageGeometry();
            const int sides = 13;
            float[] radius = { 1f, .66f, .36f, .14f, .009f };
            float[] height = { 0, .285f, .57f, .79f, 1 };
            for (int peak = 0; peak < 20; peak++)
            {
                float angle = peak * 2 * Mathf.PI / 20;
                float distance = 402 + 84 * Next();
                float east = Mathf.Cos(angle);
                distance += Mathf.Max(0, -east - .3f) * 300;
                distance += Mathf.Max(0, east - .28f) * 430;
                var origin = new Vector3(east * distance, -11, Mathf.Sin(angle) * distance);
                float span = 64 + 76 * Next();
                float altitude = 92 + 104 * Next();
#if UNITY_STANDALONE_WIN
                PcAlpineRidge.Create(root, origin, span, altitude, peak);
#endif
                var rings = new Vector3[radius.Length, sides];
                for (int row = 0; row < radius.Length; row++)
                for (int column = 0; column < sides; column++)
                {
                    float bearing = column * 2 * Mathf.PI / sides + row * .085f;
                    float r = radius[row] * span * (.68f + .55f * Next());
                    float y = height[row] * altitude + (Next() - .5f) * altitude * .16f;
                    rings[row, column] = origin + new Vector3(Mathf.Cos(bearing) * r + row * 3, y,
                        Mathf.Sin(bearing) * r - row * 2);
                }
                for (int row = 0; row < radius.Length - 1; row++)
                for (int column = 0; column < sides; column++)
                {
                    int next = (column + 1) % sides;
                    bool snowPatch = row >= 3 || (row == 2 && Next() > .38f);
                    var first = snowPatch ? snow : Next() > .5f ? rock : dark;
                    var second = row >= 2 && Next() > .25f ? snow : first;
                    first.Triangle(rings[row, column], rings[row + 1, column], rings[row, next]);
                    second.Triangle(rings[row, next], rings[row + 1, column], rings[row + 1, next]);
                }
            }
#if UNITY_STANDALONE_WIN
            rock.Create("Granite ridges", root, Paint("Granite", "718790"), collision: true, shadows: false).enabled = false;
            dark.Create("Granite scree", root, Paint("Scree", "4E6577"), collision: true, shadows: false).enabled = false;
            snow.Create("Permanent snow", root, Paint("Snow", "E8F4FA"), collision: true, shadows: false).enabled = false;
#else
            rock.Create("Granite ridges", root, Paint("Granite", "718790"), collision: true, shadows: false);
            dark.Create("Granite scree", root, Paint("Scree", "4E6577"), collision: true, shadows: false);
            snow.Create("Permanent snow", root, Paint("Snow", "E8F4FA"), collision: true, shadows: false);
#endif
        }

        static Vector3 Edge(AlpineRoute route, int i, float lateral, float height) =>
            route.Center[i] + route.Shoulder[i] * lateral + Vector3.up * height;

        static void Ribbon(AlpineRoute route, StageGeometry mesh, int i, float left, float right, float level)
        {
            mesh.Quad(Edge(route, i, left, level), Edge(route, i + 1, left, level),
                Edge(route, i + 1, right, level), Edge(route, i, right, level));
        }

        void Road(AlpineRoute route)
        {
            var asphalt = new StageGeometry();
            var shoulder = new StageGeometry();
            var verge = new StageGeometry();
            var white = new StageGeometry();
            var center = new StageGeometry();
            var rails = new StageGeometry();
            var posts = new StageGeometry();
            var tunnel = new StageGeometry();
            var tunnelLight = new StageGeometry();
#if UNITY_STANDALONE_WIN
            var streetDetails = new PcRoadStructures();
#endif
            FlightFuelStop fuelStop = network.FuelStopFor(route);
            for (int i = 0; i < route.SegmentCount; i++)
            {
                Pose pose = route.GetPose(i);
                bool junction = network.IsJunction(pose.position, 12);
                float level = route.IsLoop ? 0 : -.007f;
                float rightEdge = fuelStop?.PavementEdge(i) ?? AlpineRoute.HalfWidth;
                float nextRightEdge = fuelStop?.PavementEdge(i + 1) ?? AlpineRoute.HalfWidth;
                bool bayOpening = Mathf.Max(rightEdge, nextRightEdge) > AlpineRoute.HalfWidth;
                Vector3 pavementStartLeft = Edge(route, i, -4.5f, level);
                Vector3 pavementEndLeft = Edge(route, i + 1, -4.5f, level);
                Vector3 pavementEndRight = Edge(route, i + 1, nextRightEdge, level);
                Vector3 pavementStartRight = Edge(route, i, rightEdge, level);
#if UNITY_STANDALONE_WIN
                float first = route.Distance[i] / 15, second = route.Distance[i + 1] / 15;
                asphalt.TexturedQuad(pavementStartLeft, pavementEndLeft, pavementEndRight, pavementStartRight,
                    new Vector2(0, first), new Vector2(0, second),
                    new Vector2((4.5f + nextRightEdge) / 9, second), new Vector2((4.5f + rightEdge) / 9, first));
#else
                asphalt.Quad(pavementStartLeft, pavementEndLeft, pavementEndRight, pavementStartRight);
#endif
                if (!route.OnBridge(i))
                {
                    bool sidewalk = route.IsUrban && !network.IsJunction(
                        (route.Center[i] + route.Center[i + 1]) * .5f, 7.3f);
                    float left = sidewalk ? -7 : -AlpineRoute.HalfWidth;
                    float right = sidewalk ? 7 : rightEdge;
                    float nextRight = sidewalk ? 7 : nextRightEdge;
                    AddRoadVerge(route, verge, i, left, left, -1, level);
                    AddRoadVerge(route, verge, i, right, nextRight, 1, level);
                }
                if (route.IsUrban)
                {
                    BuildStreetSegment(route, i, pose, shoulder, white, center
#if UNITY_STANDALONE_WIN
                        , streetDetails
#endif
                    );
                    continue;
                }
                if (!junction)
                {
                    Ribbon(route, white, i, -4.11f, -4.00f, level + .016f);
                    if (!bayOpening)
                    {
                        Ribbon(route, white, i, 4.00f, 4.11f, level + .016f);
                    }
                    if (route.Distance[i] % 9 < 3.8f)
                        Ribbon(route, center, i, -.075f, .075f, level + .017f);
                }
                bool bridge = route.OnBridge(i);
                bool inTunnel = route.InTunnel(i);
                bool mountainRail = !route.IsLoop && pose.position.y > 19;

                if (!junction && (bridge || mountainRail || route.IsLoop && i % 67 is >= 38 and < 61))
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if ((mountainRail && side < 0) || (bayOpening && side > 0)) continue;
                        float lateral = side * 4.77f;
                        Vector3 a = Edge(route, i, lateral, .74f);
                        Vector3 b = Edge(route, i + 1, lateral, .74f);
                        rails.Box((a + b) * .5f, new Vector3(.14f, .24f, Vector3.Distance(a, b) + .07f), pose.rotation);
                        if (i % 2 == 0)
                            posts.Box(a - Vector3.up * .34f, new Vector3(.15f, .87f, .15f), pose.rotation);
                        AddBarrier((a + b) * .5f - Vector3.up * .24f, pose.rotation, Vector3.Distance(a, b));
                    }
                    if (bridge)
                    {
#if UNITY_STANDALONE_WIN
                        streetDetails.Bridge(route, i);
#endif
                        Ribbon(route, posts, i, -5.0f, 5.0f, -.42f);
                        if (i % 4 == 0)
                            posts.Box(Edge(route, i, 0, -5), new Vector3(2.6f, 9.9f, 1.3f), pose.rotation);
                    }
                }
                else if (!junction && !inTunnel && i % 6 == 0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        if (bayOpening && side > 0) continue;
                        Vector3 marker = Edge(route, i, 4.94f * side, .29f);
                        white.Box(marker, new Vector3(.115f, .66f, .17f), pose.rotation);
                        center.Box(marker + Vector3.up * .21f, new Vector3(.13f, .12f, .18f), pose.rotation);
                    }
                }

                if (!inTunnel) continue;
                for (int arch = 0; arch < 12; arch++)
                {
                    float angle = arch * Mathf.PI / 12;
                    float end = (arch + 1) * Mathf.PI / 12;
                    Vector3 a = Edge(route, i, 5.15f * Mathf.Cos(angle), 4.65f * Mathf.Sin(angle));
                    Vector3 b = Edge(route, i + 1, 5.15f * Mathf.Cos(angle), 4.65f * Mathf.Sin(angle));
                    Vector3 c = Edge(route, i + 1, 5.15f * Mathf.Cos(end), 4.65f * Mathf.Sin(end));
                    Vector3 d = Edge(route, i, 5.15f * Mathf.Cos(end), 4.65f * Mathf.Sin(end));
                    tunnel.Quad(a, b, c, d);
                    tunnel.Quad(d, c, b, a);
                }
                if (i % 3 == 0)
                    tunnelLight.Box(Edge(route, i, 0, 4.49f), new Vector3(1.3f, .12f, .36f), pose.rotation);
            }
            asphalt.Create("Driveable asphalt", root, RoadSurface, true);
            verge.Create("Graded roadside", root, Paint("Roadside gravel", "73756A"), true, false);
            shoulder.Create(route.IsUrban ? "City sidewalks" : "Road shoulders", root,
                route.IsUrban ? Paint("Paving stone", "A9A3A0") : Paint("Shoulder", "7F7F72"), true);
            white.Create("Edge lines and bollards", root, Paint("Porcelain", "D7E2E4"), shadows: false);
            center.Create("Lane markings", root, Paint("Painted amber", "F4C66E"), shadows: false);
            rails.Create("Steel guardrails", root, Paint("Galvanized steel", "819DA2", .32f));
            posts.Create("Bridge structure and posts", root, Paint("Bridge concrete", "677B80"));
#if UNITY_STANDALONE_WIN
            streetDetails.Create(root, route.IsUrban, shader);
#endif
            if (!route.IsLoop) return;
            tunnel.Create("Tunnel shell", root, Paint("Slate tunnel lining", "536067"), true);
            Material lamps = Paint("Warm tunnel lights", "FFC389");
            lamps.EnableKeyword("_EMISSION");
            lamps.SetColor("_EmissionColor", new Color(1.6f, .84f, .38f));
            tunnelLight.Create("Tunnel lights", root, lamps, shadows: false);
        }

        void AddRoadVerge(AlpineRoute route, StageGeometry mesh, int index, float first, float last, int side, float level)
        {
            Vector3 innerA = VergePoint(route, index, first - side * .035f, level, true);
            Vector3 innerB = VergePoint(route, index + 1, last - side * .035f, level, true);
            Vector3 outerA = VergePoint(route, index, first + side * 3.6f, level, false);
            Vector3 outerB = VergePoint(route, index + 1, last + side * 3.6f, level, false);
            if (side < 0) mesh.Quad(outerA, outerB, innerB, innerA);
            else mesh.Quad(innerA, innerB, outerB, outerA);
        }

        Vector3 VergePoint(AlpineRoute route, int index, float lateral, float level, bool inner)
        {
            Vector3 point = Edge(route, index, lateral, level - .018f);
            if (inner && route.IsUrban && Mathf.Abs(lateral) > 6.5f)
                point.y = Edge(route, index, lateral, CurbHeight(route, index, Mathf.Sign(lateral) * 5.75f) - .025f).y;
            if (!inner) point.y = Surface(point.x, point.z) - .13f;
            if (network.Nearby(point, out var nearest) && nearest.Road != route && nearest.Distance < 4.6f)
                point.y = Mathf.Min(point.y, nearest.Elevation - .08f);
            return point;
        }

        void AddBarrier(Vector3 position, Quaternion rotation, float depth)
        {
            var obj = new GameObject("Guardrail collider");
            obj.transform.SetParent(root, false);
            obj.transform.SetPositionAndRotation(position, rotation);
            obj.AddComponent<BoxCollider>().size = new Vector3(.19f, 1, depth + .18f);
        }

        void Water()
        {
            var lake = new StageGeometry();
            const int sides = 64;
            Vector3 origin = Vector3.up * AlpineNetwork.WaterLevel;
            for (int i = 0; i < sides; i++)
            {
                float a = i * 2 * Mathf.PI / sides;
                float b = (i + 1) * 2 * Mathf.PI / sides;
                Vector3 first = origin + new Vector3(120 * Mathf.Cos(a), 0, 100 * Mathf.Sin(a));
                Vector3 second = origin + new Vector3(120 * Mathf.Cos(b), 0, 100 * Mathf.Sin(b));
                lake.Triangle(origin, second, first);
            }
            Material water = Paint("Glacial turquoise", "258999", .85f);
#if UNITY_STANDALONE_WIN
            Shader lakeShader = Resources.Load<Shader>("PcLake");
            if (lakeShader)
            {
                LakeSurface = water;
                water.shader = lakeShader;
                PcSurfaceLibrary.EnhanceLake(water);
            }
#endif
            MeshRenderer lakeRenderer = lake.Create("Lake Brienz", root, water, shadows: false);
#if UNITY_STANDALONE_WIN
            if (LakeSurface) lakeRenderer.gameObject.layer = 2;
#endif
            var ripples = new StageGeometry();
            for (int i = 0; i < 256; i++)
            {
                float x = (Next() - .5f) * 179;
                float z = (Next() - .5f) * 137;
                if (Surface(x, z) > AlpineNetwork.WaterLevel - .08f) continue;
                Vector3 point = new(x, AlpineNetwork.WaterLevel + .018f, z);
                float length = .5f + 2.8f * Next();
                ripples.Triangle(point, point + new Vector3(0, 0, .20f), point + Vector3.right * length);
            }
#if UNITY_STANDALONE_WIN
            if (LakeSurface) return;
#endif
            ripples.Create("Lake ripples", root, Paint("Pale lake ripples", "72BBC0"), shadows: false);
        }

        void TreesAndVillage()
        {
            const float groveSize = 96;
            var groves = new Dictionary<Vector2Int, PineMeshes>();
#if UNITY_STANDALONE_WIN
            Material spruce = PcPineVisual.Foliage(false);
#endif
            for (int i = 0; i < 1950; i++)
            {
                float x = Mathf.Lerp(-273, AlpineNetwork.MaxX + 18, Next());
                float z = Mathf.Lerp(-212, AlpineNetwork.MaxZ + 24, Next());
                float y = Surface(x, z);
                bool nearRoad = network.Nearby(new Vector3(x, 0, z), out var hit) && hit.Distance < 9;
                bool village = x > 124 && x < 150 && z > -31 && z < 24;
                bool meiringen = x > 243 && x < 286 && z > -98 && z < -55;
                if (y < -.88f || nearRoad || village || meiringen || NearFuelStop(x, z) ||
                    AlpineNetwork.CityDistance(x, z) < 9) continue;
                Vector3 point = new(x, y - .25f, z);
                float treeHeight = 2.2f + 5.9f * Next();
                var sector = new Vector2Int(Mathf.FloorToInt(x / groveSize), Mathf.FloorToInt(z / groveSize));
                if (!groves.TryGetValue(sector, out PineMeshes grove))
                {
                    grove = new PineMeshes();
                    groves.Add(sector, grove);
                }
                grove.Trunks.Box(point + Vector3.up * treeHeight * .24f, new Vector3(.28f, treeHeight * .49f, .28f),
                    Quaternion.identity);
#if UNITY_STANDALONE_WIN
                if (spruce)
                {
                    PcPineVisual.Add(grove.Bark, grove.Shade, grove.Distance, point, treeHeight);
                    continue;
                }
#endif
                grove.Shade.Cone(point + Vector3.up * treeHeight * .23f, treeHeight * .22f, treeHeight * .57f, 7);
                grove.Tips.Cone(point + Vector3.up * treeHeight * .44f, treeHeight * .166f, treeHeight * .44f, 7);
                grove.Shade.Cone(point + Vector3.up * treeHeight * .62f, treeHeight * .123f, treeHeight * .40f, 7);
                grove.Distance.Cone(point + Vector3.up * treeHeight * .19f, treeHeight * .21f, treeHeight * .83f, 5);
            }
            Material bark = Paint("Pine bark", "51463D");
            Material shade = Paint("Pine needles", "224D43");
            Material tips = Paint("Pine tips", "336451");
            foreach (var entry in groves)
            {
                var groveRoot = new GameObject($"Pine grove {entry.Key.x}, {entry.Key.y}");
                groveRoot.transform.SetParent(root, false);
                PineMeshes grove = entry.Value;
#if UNITY_STANDALONE_WIN
                if (spruce)
                {
                    grove.Trunks.Create("Pine trunks", groveRoot.transform, bark, collision: true, shadows: false).enabled = false;
                    var barkRenderer = grove.Bark.Create("Tapered spruce bark", groveRoot.transform, bark);
                    var branches = grove.Shade.Create("Detailed spruce boughs", groveRoot.transform, spruce);
                    var crown = grove.Distance.Create("Crossed spruce crown", groveRoot.transform, PcPineVisual.Foliage(true), shadows: false);
                    var spruceLod = groveRoot.AddComponent<LODGroup>();
                    spruceLod.SetLODs(new[] { new LOD(.38f, new Renderer[] { barkRenderer, branches }),
                        new LOD(.028f, new Renderer[] { crown }) });
                    spruceLod.RecalculateBounds();
                    continue;
                }
#endif
                Renderer[] detail =
                {
                    grove.Trunks.Create("Pine trunks", groveRoot.transform, bark, collision: true, shadows: false),
                    grove.Shade.Create("Pine canopy", groveRoot.transform, shade),
                    grove.Tips.Create("Sunlit pine branches", groveRoot.transform, tips, shadows: false)
                };
                Renderer distant = grove.Distance.Create("Distant pines", groveRoot.transform, shade, shadows: false);
                var lod = groveRoot.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(.44f, detail), new LOD(.04f, new[] { distant }) });
                lod.RecalculateBounds();
            }

            var walls = new StageGeometry();
            var timbers = new StageGeometry();
            var roof = new StageGeometry();
            var windows = new StageGeometry();
            for (int i = 0; i < 26; i++)
            {
                int chalet = i < 10 ? i : i - 10;
                float x = i < 10 ? 129 + (chalet / 5) * 13 + Next() * 3
                    : 245 + (chalet / 4) * 10 + Next() * 3;
                float z = i < 10 ? -26 + (chalet % 5) * 11 + Next() * 3
                    : -96 + (chalet % 4) * 10 + Next() * 3;
                float y = Surface(x, z);
                if (NearFuelStop(x, z)) continue;
                if (network.Nearby(new Vector3(x, y, z), out var road) && road.Distance < 9) continue;
                Vector3 b = new(x, y - .45f, z);
                float width = 2.3f + Next();
                float length = 2.2f + Next();
                walls.Box(b + Vector3.up * 1.35f, new Vector3(width * 2, 2.7f, length * 2), Quaternion.identity);
                timbers.Box(b + Vector3.up * 2.53f, new Vector3(width * 2 + .16f, .35f, length * 2 + .14f), Quaternion.identity);
                Vector3 eave = b + Vector3.up * 2.7f;
                Vector3 a = eave + new Vector3(-width - .32f, 0, -length - .34f);
                Vector3 c = eave + new Vector3(width + .32f, 0, -length - .34f);
                Vector3 ridge = eave + new Vector3(0, 1.65f, -length - .34f);
                Vector3 depth = Vector3.forward * (length * 2 + .68f);
                roof.Quad(a, a + depth, ridge + depth, ridge);
                roof.Quad(ridge, ridge + depth, c + depth, c);
                timbers.Triangle(a, ridge, c);
                timbers.Triangle(c + depth, ridge + depth, a + depth);
                for (int pane = -1; pane <= 1; pane++)
                    windows.Box(b + new Vector3(-width, 1.65f, pane * .99f), new Vector3(.07f, .65f, .54f),
                        Quaternion.identity);
            }
            walls.Create("Chalet walls", root, Paint("Warm plaster", "D8C6A9"), true);
            timbers.Create("Chalet timber", root, Paint("Stained larch", "693F32"));
            roof.Create("Chalet roofs", root, Paint("Terracotta tiles", "783F32"));
            windows.Create("Chalet windows", root, Paint("Window glazing", "336174", .62f));
        }

        bool NearFuelStop(float x, float z)
        {
            foreach (FlightFuelStop stop in network.FuelStops)
            {
                Vector3 marker = stop.Marker;
                float dx = x - marker.x, dz = z - marker.z;
                if (dx * dx + dz * dz < 14 * 14) return true;
            }
            return false;
        }

        void BuildFuelStops()
        {
            Material casePaint = Paint("Flight fuel pump", "293C4B");
            Material accent = Paint("Flight fuel station coral", "E18D93", .32f);
            foreach (FlightFuelStop stop in network.FuelStops)
            {
                AlpineRoute road = stop.Road;
                int index = stop.Index;
                Quaternion direction = Quaternion.Euler(0, stop.RoadPose.rotation.eulerAngles.y, 0);
                int pumpIndex = road.IndexAtDistance(road.Distance[index] + 6.5f);
                Vector3 pump = Edge(road, pumpIndex, stop.PavementEdge(pumpIndex) - .55f, 0);
                var pumpGeometry = new StageGeometry();
                pumpGeometry.Box(pump + Vector3.up * .59f, new Vector3(.7f, 1.18f, .58f), direction);
                pumpGeometry.Create("Flight fuel pump", root, casePaint, true);

                var markers = new StageGeometry();
                markers.Box(pump + Vector3.up * 1.22f, new Vector3(.76f, .16f, .64f), direction);
                for (int i = index - 2; i < index + 2; i++)
                {
                    float edge = stop.PavementEdge(i) - .18f;
                    if (edge > 8 && stop.PavementEdge(i + 1) > 8)
                        Ribbon(road, markers, i, edge - .15f, edge, .025f);
                }
                markers.Create("Fuel bay paint", root, accent, shadows: false);
                RouteSign(new Pose(stop.RoadPose.position + road.Shoulder[index] * 8.6f -
                    direction * Vector3.forward * 5, direction), "FLIGHT FUEL / G", accent);
            }
        }

        void ScenicStops()
        {
            Material blue = Paint("Route sign blue", "245D8B");
            Material stone = Paint("Viewpoint stone", "7B8588");
            Material gravel = Paint("Viewpoint gravel", "A29479");
            var lakeside = network.Roads[0];
            for (int i = 1; i <= 2; i++)
            {
                var road = network.Roads[i];
                RouteSign(road.GetPose(road.IndexAtDistance(18)), road.Name, blue);
                Pose end = road.GetPose(road.IndexAtDistance(road.Length - 19));
                end.rotation *= Quaternion.Euler(0, 180, 0);
                RouteSign(end, road.Name, blue);
                for (int junction = (i - 1) * 2; junction < i * 2; junction++)
                {
                    LakeTurnSign(lakeside, junction, junction % 2 == 0 ? road.Center[6] : road.Center[^7], road.Name, blue);
                }
            }
            for (int i = 3; i <= 4; i++)
            {
                var approach = network.Roads[i];
                LakeTurnSign(lakeside, i + 1, approach.Center[6], "Interlaken", blue);
                RouteSign(approach.GetPose(approach.IndexAtDistance(approach.Length - 13)), "Interlaken", blue);
                Pose exit = approach.GetPose(approach.IndexAtDistance(approach.Length - 38));
                exit.rotation *= Quaternion.Euler(0, 180, 0);
                RouteSign(exit, "Brienz", blue);
            }
            RouteSign(network.Roads[11].GetPose(network.Roads[11].IndexAtDistance(29)), "Zürich Quarter", blue);
            RouteSign(network.Roads[18].GetPose(network.Roads[18].IndexAtDistance(128)), "Sandstone Dunes", blue);
            RouteSign(network.Roads[19].GetPose(network.Roads[19].IndexAtDistance(15)), "Lucerne Old Town", blue);
            RouteSign(network.Roads[20].GetPose(network.Roads[20].IndexAtDistance(40)), "Lucerne Old Town", blue);
            foreach (AlpineRoute road in network.Roads)
                if (road.IsUrban || road.IsLoop)
                    RouteSign(road.GetPose(road.IndexAtDistance(24)), road.IsUrban ? "50 KM/H" : "80 KM/H", blue);

            var pass = network.Roads[1];
            int lookout = 0;
            for (int i = 1; i < pass.SegmentCount; i++)
                if (pass.Center[i].y > pass.Center[lookout].y) lookout = i;
            BuildLookout(pass, lookout, "Axalp viewpoint", blue, stone, gravel);
            BuildLookout(network.SummitRoad, network.SummitIndex, "Sunrise & sunset lookout", blue, stone, gravel);
            RouteSign(lakeside.GetPose(4), "LAKESIDE RACE SCREEN", blue);
        }

        void BuildLookout(AlpineRoute route, int lookout, string name, Material blue, Material stone, Material gravel)
        {
            Pose view = route.GetPose(lookout);
            Quaternion level = Quaternion.Euler(0, view.rotation.eulerAngles.y, 0);
            Vector3 right = level * Vector3.right;
            Vector3 forward = level * Vector3.forward;
            var deck = new StageGeometry();
            var wall = new StageGeometry();
            for (int i = lookout - 5; i < lookout + 5; i++)
            {
                float a = LookoutEdge(i, lookout), b = LookoutEdge(i + 1, lookout);
                Vector3 outer = Edge(route, i, a, -.013f), nextOuter = Edge(route, i + 1, b, -.013f);
                deck.Quad(outer, nextOuter, Edge(route, i + 1, -4.49f, -.013f), Edge(route, i, -4.49f, -.013f));
                if (i < lookout - 3 || i >= lookout + 3) continue;
                Quaternion facing = Quaternion.LookRotation(nextOuter - outer, Vector3.up);
                wall.Box((outer + nextOuter) * .5f + Vector3.up * .32f,
                    new Vector3(.42f, .8f, Vector3.Distance(outer, nextOuter) + .18f), facing);
            }
            deck.Create(name + " pullout", root, gravel, true);
            wall.Create(name + " wall", root, stone, true);
            RoadLamp(view.position - right * 8.9f, right);
            RouteSign(new Pose(view.position - forward * 12 - right * 11.6f, level), name, blue);
        }

        static float LookoutEdge(int sample, int overlook) =>
            Mathf.Lerp(-10.65f, -4.57f, Mathf.InverseLerp(3, 5, Mathf.Abs(sample - overlook)));

        void LakeTurnSign(AlpineRoute lakeside, int junction, Vector3 branchPoint, string label, Material blue)
        {
            var position = network.Junctions[junction];
            int closest = 0;
            for (int sample = 1; sample < lakeside.SegmentCount; sample++)
                if ((lakeside.Center[sample] - position).sqrMagnitude <
                    (lakeside.Center[closest] - position).sqrMagnitude) closest = sample;
            Pose approach = lakeside.GetPose(Mathf.Max(0, closest - 5));
            bool turnsRight = Vector3.Dot(approach.rotation * Vector3.right, branchPoint - position) > 0;
            RouteSign(approach, turnsRight ? label + "  >" : "<  " + label, blue);
        }

        void RouteSign(Pose pose, string label, Material blue)
        {
            // Signs face drivers coming toward them in the pose's forward direction.
            pose.rotation = Quaternion.Euler(0, pose.rotation.eulerAngles.y, 0);
            if (!FindSignPosition(pose, out Vector3 position)) return;
            var sign = new GameObject(label + " sign").transform;
            sign.SetParent(root, false);
            sign.SetPositionAndRotation(position, pose.rotation);
            var face = new StageGeometry();
            face.Box(new Vector3(0, 1.9f, 0), new Vector3(3.9f, .84f, .12f), Quaternion.identity);
            face.Box(new Vector3(-1.3f, .77f, 0), new Vector3(.11f, 1.6f, .11f), Quaternion.identity);
            face.Box(new Vector3(1.3f, .77f, 0), new Vector3(.11f, 1.6f, .11f), Quaternion.identity);
            face.Create("Sign panel and posts", sign, blue, true);
            var caption = new GameObject("Route name");
            caption.transform.SetParent(sign, false);
            caption.transform.localPosition = new Vector3(0, 1.9f, -.065f);
            var text = caption.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            caption.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.text = label;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.characterSize = .095f;
            text.fontSize = 42;
            text.color = Color.white;
        }

        static readonly float[] SignAdvances = { 0, 6, -6, 12 };
        static readonly float[] SignSideOffsets = { 6.9f, 9.2f, -6.9f, -9.2f, 12.3f, -12.3f };

        bool FindSignPosition(Pose pose, out Vector3 position)
        {
            Vector3 right = pose.rotation * Vector3.right;
            foreach (float advance in SignAdvances)
            foreach (float lateral in SignSideOffsets)
            {
                position = pose.position + pose.rotation * new Vector3(lateral, 0, advance);
                position.y = Surface(position.x, position.z);
                if (SignClearance(position - right * 1.96f) && SignClearance(position) &&
                    SignClearance(position + right * 1.96f)) return true;
            }
            position = default;
            return false;
        }

        bool SignClearance(Vector3 point) => !network.Nearby(point, out var road) ||
            road.Distance > 4.72f || Mathf.Abs(road.Elevation - point.y) > 4.5f;

        float Next() => (float)random.NextDouble();
    }
}

