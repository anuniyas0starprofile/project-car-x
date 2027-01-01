#if UNITY_STANDALONE_WIN
using System.Collections.Generic;
using UnityEngine;

namespace Roadster
{
    sealed class PcCityDetails
    {
        sealed class Block
        {
            public readonly StageGeometry Windows = new(), Shops = new(), Stone = new(), Metal = new();
        }

        readonly Dictionary<Vector2Int, Block> blocks = new();
        static Material windowFinish, shopFinish, stoneFinish, metalFinish;
        readonly bool shutters;

        public PcCityDetails(bool shutters = false) => this.shutters = shutters;

        public void AddBuilding(Vector3 origin, float width, float depth, int stories)
        {
            var key = new Vector2Int(Mathf.FloorToInt(origin.x / 76), Mathf.FloorToInt(origin.z / 65));
            if (!blocks.TryGetValue(key, out var block)) blocks.Add(key, block = new Block());
            float height = stories * 2.85f;
            block.Stone.Box(origin + Vector3.up * (height - .18f), new Vector3(width + .27f, .24f, depth + .27f),
                Quaternion.identity);
            block.Stone.Box(origin + Vector3.up * .40f, new Vector3(width + .15f, .75f, depth + .15f),
                Quaternion.identity);

            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 normal = Vector3.forward * side;
                Vector3 facade = origin + normal * (depth * .5f);
                if (side > 0)
                {
                    for (int entrance = -1; entrance <= 1; entrance++)
                    {
                        Vector3 at = facade + Vector3.right * (entrance * width * .225f);
                        Pane(block.Shops, at + normal * .086f + Vector3.up * 1.30f, normal, width * .221f, 2.33f);
                        block.Metal.Box(at + normal * .37f + Vector3.up * 2.72f,
                            new Vector3(width * .213f, .14f, .68f), Quaternion.identity);
                    }
                }
                else
                {
                    Pane(block.Shops, facade + normal * .091f + Vector3.up * 1.30f, normal,
                        Mathf.Min(3.4f, width * .24f), 2.30f);
                }

                for (int floor = 1; floor < stories; floor++)
                {
                    float y = floor * 2.85f + 1.42f;
                    for (int bay = -2; bay <= 2; bay++)
                        Window(block, facade + new Vector3(bay * width * .17f, y, 0), normal,
                            width * .127f, shutters, side < 0 && bay == 0 && floor % 2 == 1);
                }

                Vector3 flank = origin + Vector3.right * (width * .5f * side);
                for (int floor = 1; floor < stories; floor++)
                for (int bay = -1; bay <= 1; bay += 2)
                    Window(block, flank + new Vector3(0, floor * 2.85f + 1.42f, bay * depth * .25f),
                        Vector3.right * side, 1.83f, shutters, false);
            }
        }

        static void Window(Block block, Vector3 center, Vector3 normal, float width, bool shutters, bool balcony)
        {
            Vector3 tangent = Vector3.Cross(Vector3.up, normal);
            Quaternion angle = Quaternion.LookRotation(normal);
            Pane(block.Windows, center + normal * .084f, normal, width, 1.48f);
            block.Stone.Box(center + normal * .165f - Vector3.up * .733f,
                new Vector3(width + .18f, .095f, .22f), angle);
            if (shutters)
            {
                for (int side = -1; side <= 1; side += 2)
                    block.Metal.Box(center + tangent * (side * (width * .5f + .155f)) + normal * .133f,
                        new Vector3(.26f, 1.32f, .10f), angle);
            }
            if (!balcony) return;
            Vector3 railing = center + normal * .53f - Vector3.up * .47f;
            block.Metal.Box(railing, new Vector3(width + .24f, .046f, .048f), angle);
            for (int post = -2; post <= 2; post++)
                block.Metal.Box(railing + tangent * (post * width * .23f) - Vector3.up * .21f,
                    new Vector3(.034f, .44f, .034f), angle);
        }

        static void Pane(StageGeometry mesh, Vector3 center, Vector3 normal, float width, float height)
        {
            Vector3 x = Vector3.Cross(Vector3.up, normal) * (width * .5f);
            Vector3 y = Vector3.up * (height * .5f);
            mesh.TexturedQuad(center - x - y, center + x - y, center + x + y, center - x + y,
                Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        }

        public void Create(Transform district, Shader shader)
        {
            if (!windowFinish)
            {
                windowFinish = GlassFinish(shader, false);
                shopFinish = GlassFinish(shader, true);
                stoneFinish = Finish(shader, "Cut limestone surrounds", new Color32(169, 155, 129, 255), .22f);
                PcUrbanMaterials.Apply(stoneFinish);
                metalFinish = Finish(shader, "Painted zinc and shutters", new Color32(57, 67, 67, 255), .37f);
            }
            foreach (var entry in blocks)
            {
                var group = new GameObject($"Façades {entry.Key.x}, {entry.Key.y}").transform;
                group.SetParent(district, false);
                Block block = entry.Value;
                block.Windows.Create("Recessed masonry windows", group, windowFinish, shadows: false);
                block.Shops.Create("Framed shop entrances", group, shopFinish, shadows: false);
                block.Stone.Create("Cut stone cornices", group, stoneFinish, shadows: false);
                block.Metal.Create("Balconies and shutters", group, metalFinish, shadows: false);
            }
        }

        static Material GlassFinish(Shader shader, bool shop)
        {
            const int size = 96;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int edge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                float reflectedSky = y / (float)size * .6f + Mathf.PerlinNoise(x * .034f, y * .019f) * .4f;
                Color32 color;
                if (edge < 3) color = new Color32(95, 89, 78, 39);
                else if (edge < 7) color = new Color32(175, 166, 145, 49);
                else if (edge < 9 || Mathf.Abs(x - size / 2) <= 1 || Mathf.Abs(y - (shop ? 73 : 62)) <= 1)
                    color = new Color32(50, 54, 51, 54);
                else if (shop && y >= 12 && y < 43 && (x + y * 2) % 33 < 8)
                    color = new Color32(104, 96, 70, 112);
                else
                    color = new Color32((byte)(24 + reflectedSky * 37), (byte)(37 + reflectedSky * 45),
                        (byte)(42 + reflectedSky * 57), 222);
                pixels[y * size + x] = color;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
                { name = shop ? "Shop glass with joinery" : "Glazing, lintels and mullions", wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(true, Application.isPlaying);
            var template = Resources.Load<Material>("PcCityGlazing");
            var material = template ? new Material(template) : new Material(shader);
            material.name = texture.name;
            material.SetFloat("_Smoothness", .71f);
            material.mainTexture = texture;
            material.SetFloat("_SmoothnessTextureChannel", 1);
            material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            return material;
        }

        public static Material Finish(Shader shader, string name, Color color, float smoothness)
        {
            var material = new Material(shader) { name = name, color = color };
            material.SetFloat("_Smoothness", smoothness);
            return material;
        }
    }
}
#endif
