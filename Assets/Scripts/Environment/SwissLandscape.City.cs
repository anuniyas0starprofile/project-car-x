using UnityEngine;

namespace Roadster
{
    public sealed partial class SwissLandscape
    {
#if UNITY_STANDALONE_WIN
        PcCityDetails cityDetail;
#endif
        void BuildStreetSegment(AlpineRoute route, int index, Pose pose, StageGeometry sidewalk,
            StageGeometry white, StageGeometry center
#if UNITY_STANDALONE_WIN
            , PcRoadStructures details
#endif
            )
        {
            Vector3 midpoint = (route.Center[index] + route.Center[index + 1]) * .5f;
            if (!network.IsJunction(midpoint, 7.3f))
            {
                AddCityCurb(route, index, -7, -4.5f, sidewalk);
                AddCityCurb(route, index, 4.5f, 7, sidewalk);
#if UNITY_STANDALONE_WIN
                details.Curb(route, index, -4.5f, CurbHeight(route, index, -5.75f), CurbHeight(route, index + 1, -5.75f));
                details.Curb(route, index, 4.5f, CurbHeight(route, index, 5.75f), CurbHeight(route, index + 1, 5.75f));
#endif
            }
            if (network.IsJunction(pose.position, 10.1f) && !network.IsJunction(pose.position, 8.1f))
            {
                for (int stripe = -4; stripe <= 4; stripe++)
                    white.Box(pose.position + pose.rotation * new Vector3(stripe * .83f, .018f, 0),
                        new Vector3(.46f, .012f, 2.2f), pose.rotation);
            }
            if (!network.IsJunction(midpoint, 12) && route.Distance[index] % 10 < 3)
                Ribbon(route, center, index, -.065f, .065f, .018f);
        }

        void AddCityCurb(AlpineRoute route, int index, float left, float right, StageGeometry sidewalk)
        {
            float nearHeight = CurbHeight(route, index, (left + right) * .5f);
            float farHeight = CurbHeight(route, index + 1, (left + right) * .5f);
            sidewalk.Quad(Edge(route, index, left, nearHeight), Edge(route, index + 1, left, farHeight),
                Edge(route, index + 1, right, farHeight), Edge(route, index, right, nearHeight));
        }

        float CurbHeight(AlpineRoute route, int index, float side)
        {
            Vector3 point = Edge(route, index, side, 0);
            if (!network.Nearby(point, out AlpineNetwork.RoadHit connection) || connection.Road == route)
                return .09f;
            return Mathf.SmoothStep(-.04f, .09f, Mathf.InverseLerp(4.9f, 5.7f, connection.Distance));
        }

        void BuildCity()
        {
#if UNITY_STANDALONE_WIN
            cityDetail = new PcCityDetails(shutters: true);
#endif
            const float west = AlpineNetwork.CityWest, east = AlpineNetwork.CityEast;
            const float north = AlpineNetwork.CityNorth, south = AlpineNetwork.CitySouth;
            const float middleX = (west + east) * .5f, middleZ = (north + south) * .5f;
            Material[] plaster = { Paint("Station limestone", "D9CBAC"), Paint("Townhouse rose", "BA846F"),
                Paint("Townhouse ochre", "CFAD72"), Paint("Townhouse sage", "9CAEA1") };
            var walls = new[] { new StageGeometry(), new StageGeometry(), new StageGeometry(), new StageGeometry() };
            var roofs = new StageGeometry();
            var windows = new StageGeometry();
            var paving = new StageGeometry();
            var grass = new StageGeometry();
            var paths = new StageGeometry();
            var steel = new StageGeometry();
            var lights = new StageGeometry();
            var trees = new StageGeometry();
            var posts = new StageGeometry();
            var district = new GameObject("Interlaken district").transform;
            district.SetParent(root, false);

            for (int row = 0; row < 2; row++)
            for (int column = 0; column < 2; column++)
            {
                float x = (column == 0 ? west : middleX) + 40;
                float z = (row == 0 ? middleZ : south) + 30;
                BlockSlab(paving, x, z, 67, 47, .04f);
                for (int lamp = -1; lamp <= 1; lamp += 2)
                {
                    CityLamp(x + lamp * 29, z + 24, steel, lights);
                    CityLamp(x + lamp * 29, z - 24, steel, lights);
                }
            }

            for (int row = 0; row < 2; row++)
            for (int i = 0; i < 3; i++)
            {
                float z = (row == 0 ? north : middleZ) - 17;
                float x = west + 18 + i * 22;
                CityBuilding(x, z, 17, 16, 3 + (row + i) % 2, walls[(row + i) % walls.Length], roofs, windows);
                CityBuilding(x, z - 24, 16, 12, 2 + i % 2, walls[(row + i + 2) % walls.Length], roofs, windows);
            }
            CityBuilding(east - 42, north - 23, 40, 19, 3, walls[0], roofs, windows);
            CityBuilding(middleX + 15, north - 44, 13, 12, 2, walls[3], roofs, windows);
            CityBuilding(east - 15, north - 44, 13, 13, 2, walls[2], roofs, windows);
            float stationZ = north - 10;
            steel.Box(AlpineNetwork.CityPoint(east - 42, stationZ) + Vector3.up * 3.6f,
                new Vector3(39, .23f, 6.5f), Quaternion.identity);
            for (int bay = -2; bay <= 2; bay++)
                steel.Box(AlpineNetwork.CityPoint(east - 42 + bay * 8, stationZ + 2) + Vector3.up * 1.8f,
                    new Vector3(.22f, 3.6f, .22f), Quaternion.identity);
            CityCaption(district, "INTERLAKEN OST", AlpineNetwork.CityPoint(east - 42, stationZ + 3.3f) + Vector3.up * 3.6f,
                Quaternion.Euler(0, 180, 0), .26f);

            float parkX = middleX + 38, parkZ = south + 30;
            BlockSlab(grass, parkX, parkZ, 56, 39, .08f);
            BlockSlab(paths, parkX, parkZ, 55, 3, .105f);
            BlockSlab(paths, parkX, parkZ, 3, 39, .105f);
            for (int i = -1; i <= 1; i++)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 tree = AlpineNetwork.CityPoint(parkX + 18 * i, parkZ + side * 14);
                posts.Box(tree + Vector3.up * 1.1f, new Vector3(.39f, 2.4f, .39f), Quaternion.identity);
                trees.Cone(tree + Vector3.up * 1.6f, 2.5f, 4.0f, 9);
                trees.Cone(tree + Vector3.up * 2.5f, 1.95f, 3.8f, 9);
            }
            steel.Box(AlpineNetwork.CityPoint(parkX, middleZ - 8) + Vector3.up * .5f,
                new Vector3(5.7f, 1, .24f), Quaternion.identity);
            CityCaption(district, "HÖHEMATTE", AlpineNetwork.CityPoint(parkX, middleZ - 7.86f) + Vector3.up * .55f,
                Quaternion.Euler(0, 180, 0), .16f);

            for (int i = 0; i < walls.Length; i++) walls[i].Create("Interlaken buildings", district, plaster[i], true);
            roofs.Create("Pitched tile roofs", district, Paint("City roof tiles", "754B46"), true);
            windows.Create("Storefronts and windows", district, Paint("City glass", "314D59", .48f), shadows: false);
            paving.Create("Paved city blocks", district, Paint("Granite paving", "98908C"), true, false);
            grass.Create("Höhematte green", district, Paint("Park grass", "608858"), shadows: false);
            paths.Create("Park paths", district, Paint("Gravel paths", "C3AE91"), shadows: false);
            steel.Create("Station canopy and street lamps", district, Paint("Street ironwork", "3D5359"), true);
            lights.Create("Street lamp glass", district, LampLens, shadows: false);
            trees.Create("Park trees", district, Paint("Park foliage", "42694D"));
            posts.Create("Park tree trunks", district, Paint("Park bark", "665247"), true);
#if UNITY_STANDALONE_WIN
            cityDetail.Create(district, shader);
#endif
        }

        void BuildMetro()
        {
#if UNITY_STANDALONE_WIN
            cityDetail = new PcCityDetails();
#endif
            var district = new GameObject("Zürich Quarter").transform;
            district.SetParent(root, false);
            var cream = new StageGeometry();
            var stone = new StageGeometry();
            var roof = new StageGeometry();
            var glass = new StageGeometry();
            var paving = new StageGeometry();
            var ledges = new StageGeometry();
            var lamps = new StageGeometry();
            for (int row = 0; row < 2; row++)
            for (int col = 0; col < 2; col++)
            {
                float centerX = AlpineNetwork.MetroWest + 50 + col * 100;
                float centerZ = AlpineNetwork.MetroSouth + 37.5f + row * 75;
                BlockSlab(paving, centerX, centerZ, 86, 61, .04f);
                for (int side = -1; side <= 1; side += 2)
                for (int i = -1; i <= 1; i++)
                {
                    if (row == 1 && col == 1 && side == 1 && i == 0) continue;
                    float x = centerX + i * 27;
                    float z = centerZ + side * 18;
                    int stories = 3 + Mathf.Abs(i + col + side + row) * 2;
                    CityBuilding(x, z, 22, 19, stories, side < 0 ? cream : stone, roof, glass);
                    ledges.Box(AlpineNetwork.CityPoint(x, z) + Vector3.up * 2.9f,
                        new Vector3(22.6f, .35f, 19.6f), Quaternion.identity);
                    CityLamp(x, centerZ + side * 31, ledges, lamps);
                }
            }
            float squareX = AlpineNetwork.MetroEast - 50, squareZ = AlpineNetwork.MetroNorth - 13;
            ledges.Box(AlpineNetwork.CityPoint(squareX, squareZ) + Vector3.up * .36f,
                new Vector3(9, .72f, 7), Quaternion.identity);
            glass.Box(AlpineNetwork.CityPoint(squareX, squareZ) + Vector3.up * .75f,
                new Vector3(8, .08f, 6), Quaternion.identity);
            ledges.Box(AlpineNetwork.CityPoint(squareX, squareZ) + Vector3.up * 2,
                new Vector3(1.6f, 3, 1.6f), Quaternion.identity);
            CityCaption(district, "ZÜRICH QUARTER", AlpineNetwork.CityPoint(squareX, squareZ + 4) + Vector3.up * 1.45f,
                Quaternion.Euler(0, 180, 0), .22f);
            cream.Create("Metro limestone", district, Paint("Metro limestone", "B8ADA0"), true);
            stone.Create("Metro brick", district, Paint("Metro brick", "A47261"), true);
            roof.Create("Metro roofs", district, Paint("Metro slate", "665E60"), true);
            glass.Create("Metro glazing and fountain", district, Paint("Metro glazing", "355969", .55f), shadows: false);
            paving.Create("Metro sidewalks and plazas", district, Paint("Metro paving", "A69F99"), true, false);
            ledges.Create("Metro stone details", district, Paint("Metro trim", "747C83"), true);
            lamps.Create("Metro lamp glass", district, LampLens, shadows: false);
#if UNITY_STANDALONE_WIN
            cityDetail.Create(district, shader);
#endif
        }

        void BuildOldTown()
        {
#if UNITY_STANDALONE_WIN
            cityDetail = new PcCityDetails(shutters: true);
#endif
            var district = new GameObject("Lucerne Old Town").transform;
            district.SetParent(root, false);
            var plaster = new StageGeometry();
            var timber = new StageGeometry();
            var roofs = new StageGeometry();
            var glass = new StageGeometry();
            var paving = new StageGeometry();
            var masonry = new StageGeometry();
            const float west = AlpineNetwork.OldTownWest, south = AlpineNetwork.OldTownSouth;
            for (int row = 0; row < 2; row++)
            for (int col = 0; col < 2; col++)
            {
                float x = west + 39 + 78 * col, z = south + 28 + 56 * row;
                BlockSlab(paving, x, z, 65, 43, .04f);
                for (int i = -1; i <= 1; i++)
                {
                    if (row == 0 || col == 0)
                        CityBuilding(x + 20 * i, z + 11, 15.4f, 15, 2 + Mathf.Abs(i), plaster, roofs, glass);
                    CityBuilding(x + 20 * i, z - 12, 14, 13, 2, timber, roofs, glass);
                }
            }
            Vector3 tower = AlpineNetwork.CityPoint(west + 116, south + 84);
            masonry.Box(tower + Vector3.up * 8, new Vector3(8, 16.2f, 8), Quaternion.identity);
            masonry.Box(tower + Vector3.up * 16, new Vector3(9, 1.3f, 9), Quaternion.identity);
            for (int side = -1; side <= 1; side += 2)
            {
                glass.Box(tower + new Vector3(0, 13.6f, side * 4), new Vector3(2.15f, 2.6f, .13f), Quaternion.identity);
                glass.Box(tower + new Vector3(side * 4, 13.6f, 0), new Vector3(.13f, 2.6f, 2.15f), Quaternion.identity);
            }
            roofs.Cone(tower + Vector3.up * 16.5f, 6.4f, 5.4f, 8);
            plaster.Create("Old town plaster", district, Paint("Lucerne plaster", "D8B995"), true);
            timber.Create("Old town timber", district, Paint("Lucerne timber", "916D56"), true);
            roofs.Create("Old town roofs", district, Paint("Lucerne roof tiles", "76433C"), true);
            glass.Create("Old town windows", district, Paint("Lucerne glass", "41606C", .5f), shadows: false);
            paving.Create("Old town cobbles", district, Paint("Lucerne cobbles", "9C9184"), true, false);
            masonry.Create("Lucerne watchtower", district, Paint("Lucerne masonry", "B6A28A"), true);
#if UNITY_STANDALONE_WIN
            cityDetail.Create(district, shader);
            cityDetail = null;
#endif
        }

        static void BlockSlab(StageGeometry mesh, float x, float z, float width, float depth, float height)
        {
            Vector3 center = AlpineNetwork.CityPoint(x, z) + Vector3.up * height;
            Vector3 a = Vector3.right * (width * .5f), b = Vector3.forward * (depth * .5f);
            mesh.Quad(center - a - b, center - a + b, center + a + b, center + a - b);
        }

        void CityLamp(float x, float z, StageGeometry steel, StageGeometry lamps)
        {
            Vector3 point = AlpineNetwork.CityPoint(x, z);
            steel.Box(point + Vector3.up * 2.35f, new Vector3(.14f, 4.7f, .14f), Quaternion.identity);
            lamps.Box(point + Vector3.up * 4.65f, new Vector3(.49f, .18f, .49f), Quaternion.identity);
            LampPositions.Add(new Pose(point + Vector3.up * 4.52f, Quaternion.Euler(90, 0, 0)));
        }

        void CityBuilding(float x, float z, float width, float depth, int stories,
            StageGeometry walls, StageGeometry roof, StageGeometry glass)
        {
            Vector3 center = AlpineNetwork.CityPoint(x, z);
#if UNITY_STANDALONE_WIN
            cityDetail.AddBuilding(center, width, depth, stories);
#endif
            float height = stories * 2.85f;
            walls.Box(center + Vector3.up * (height * .5f - .3f), new Vector3(width, height + .7f, depth), Quaternion.identity);
            glass.Box(center + new Vector3(0, 1.32f, depth * .5f), new Vector3(width * .67f, 2.3f, .13f), Quaternion.identity);
            for (int level = 1; level < stories; level++)
            for (int bay = -2; bay <= 2; bay++)
            {
                float windowX = bay * width * .17f;
                float windowY = level * 2.85f + 1.42f;
                for (int side = -1; side <= 1; side += 2)
                    glass.Box(center + new Vector3(windowX, windowY, depth * .5f * side),
                        new Vector3(width * .12f, 1.31f, .13f), Quaternion.identity);
                if (bay is -1 or 1)
                {
                    glass.Box(center + new Vector3(-width * .5f, windowY, bay * depth * .25f),
                        new Vector3(.13f, 1.31f, 1.7f), Quaternion.identity);
                    glass.Box(center + new Vector3(width * .5f, windowY, bay * depth * .25f),
                        new Vector3(.13f, 1.31f, 1.7f), Quaternion.identity);
                }
            }
            Vector3 eave = center + Vector3.up * height;
            Vector3 overhang = Vector3.right * (width * .5f + .35f);
            Vector3 hip = Vector3.forward * (depth * .5f + .38f);
            Vector3 ridge = eave + Vector3.up * (depth * .23f);
            roof.Quad(eave - overhang + hip, eave + overhang + hip, ridge + overhang, ridge - overhang);
            roof.Quad(eave + overhang - hip, eave - overhang - hip, ridge - overhang, ridge + overhang);
            walls.Triangle(eave - overhang - hip, eave - overhang + hip, ridge - overhang);
            walls.Triangle(eave + overhang + hip, eave + overhang - hip, ridge + overhang);
        }

        static void CityCaption(Transform parent, string label, Vector3 position, Quaternion rotation, float size)
        {
            var sign = new GameObject(label);
            sign.transform.SetParent(parent, false);
            sign.transform.SetPositionAndRotation(position, rotation);
            var text = sign.AddComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            sign.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.text = label;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.characterSize = size;
            text.fontSize = 48;
            text.color = Color.white;
        }
    }
}
