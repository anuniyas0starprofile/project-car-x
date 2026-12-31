#if UNITY_STANDALONE_WIN
using UnityEngine;

namespace Roadster
{
    static class PcPineVisual
    {
        const int Size = 128;
        static Material branches, crowns;
        static readonly Vector2 BottomLeft = Vector2.zero, TopLeft = Vector2.up,
            TopRight = Vector2.one, BottomRight = Vector2.right;

        public static Material Foliage(bool distant)
        {
            if (!branches)
            {
                var template = Resources.Load<Material>("PcPineCutout");
                if (!template) return null;
                branches = new Material(template) { name = "Individual spruce needle sprays" };
                branches.mainTexture = Texture(false);
                crowns = new Material(template) { name = "Layered distant spruce crowns" };
                crowns.mainTexture = Texture(true);
            }
            return distant ? crowns : branches;
        }

        public static void Add(StageGeometry bark, StageGeometry foliage, StageGeometry distant, Vector3 position, float height)
        {
            float phase = position.x * .227f + position.z * .119f;
            float width = (.20f + Mathf.Sin(phase) * .034f) * height;
            for (int side = 0; side < 7; side++)
            {
                Vector3 a = Bearing(phase + side * (Mathf.PI * 2 / 7));
                Vector3 b = Bearing(phase + (side + 1) * (Mathf.PI * 2 / 7));
                float baseRadius = Mathf.Clamp(height * .024f, .055f, .16f);
                Vector3 upper = position + Vector3.up * (height * .80f);
                bark.Quad(position + a * baseRadius, upper + a * .021f, upper + b * .021f, position + b * baseRadius);
            }
            for (int level = 0; level < 7; level++)
            {
                float fraction = level / 7f;
                float bough = width * (1 - fraction * .84f);
                int sprays = level > 4 ? 5 : 7;
                for (int i = 0; i < sprays; i++)
                {
                    float angle = phase + i * (2 * Mathf.PI / sprays) + fraction * 4.2f;
                    Vector3 forward = Bearing(angle), side = Bearing(angle + Mathf.PI / 2);
                    float variation = .82f + .28f * Mathf.Sin(angle * 2.81f + fraction);
                    Vector3 start = position + Vector3.up * (height * (.23f + .108f * level + Mathf.Sin(angle) * .021f));
                    Vector3 tip = start + forward * (bough * 1.18f * variation) +
                        Vector3.up * ((level > 3 ? .14f : -.09f) * bough);
                    float widthAtTip = bough * .37f;
                    foliage.TexturedQuad(start - side * bough * .17f, tip - side * widthAtTip,
                        tip + side * widthAtTip, start + side * bough * .17f, BottomLeft, TopLeft, TopRight, BottomRight);
                    Vector3 raised = Vector3.up * bough * .47f + side * bough * .15f;
                    foliage.TexturedQuad(start + raised * .26f, tip + raised, tip - raised,
                        start - raised * .26f, BottomLeft, TopLeft, TopRight, BottomRight);
                }
            }
            for (int card = 0; card < 3; card++)
            {
                Vector3 axis = Bearing(phase + card * Mathf.PI / 3) * (width * 1.35f);
                Vector3 top = position + Vector3.up * (height * 1.02f);
                distant.TexturedQuad(position - axis, top - axis, top + axis, position + axis,
                    BottomLeft, TopLeft, TopRight, BottomRight);
            }
        }

        static Vector3 Bearing(float angle) => new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));

        static Texture2D Texture(bool distant)
        {
            var pixels = new Color32[Size * Size];
            var random = new System.Random(distant ? 719 : 278);
            if (distant)
            {
                Line(pixels, 64, 0, 64, 115, 2, new Color32(61, 54, 39, 255));
                for (int level = 0; level < 17; level++)
                {
                    int y = 20 + level * 6;
                    int reach = Mathf.RoundToInt(52 * (1 - level / 17f));
                    for (int side = -1; side <= 1; side += 2)
                    for (int spray = 0; spray < 8; spray++)
                    {
                        int x = 64 + side * (int)(reach * (.48 + random.NextDouble() * .50));
                        int end = y - 5 + random.Next(11);
                        Line(pixels, 64, y + 8, x, end, 2 + (spray % 3 == 0 ? 1 : 0), Leaf(random));
                    }
                }
            }
            else
            {
                Line(pixels, 64, 1, 69, 116, 2, new Color32(73, 64, 40, 255));
                for (int y = 7; y < 120; y++)
                for (int side = -1; side <= 1; side += 2)
                {
                    float fraction = y / 120f;
                    int center = 64 + Mathf.RoundToInt(fraction * 5);
                    int reach = Mathf.RoundToInt((14 + 42 * Mathf.Sin(fraction * Mathf.PI)) *
                        (.57f + .43f * (float)random.NextDouble()));
                    int endY = Mathf.Min(127, y + random.Next(4, 22));
                    Line(pixels, center, y, center + side * reach, endY, y % 4 == 1 ? 1 : 0, Leaf(random));
                }
            }
            // Keep transparent pixels foliage-coloured so texture mips retain green edges.
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i].a == 0) pixels[i] = new Color32(53, 73, 48, 0);
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                name = distant ? "Spruce crown coverage" : "Needle spray coverage",
                wrapMode = TextureWrapMode.Clamp, anisoLevel = 2, filterMode = FilterMode.Trilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, Application.isPlaying);
            return texture;
        }

        static Color32 Leaf(System.Random random)
        {
            int shade = random.Next(0, 43);
            return new Color32((byte)(30 + shade), (byte)(53 + shade), (byte)(29 + shade / 2), 255);
        }

        static void Line(Color32[] pixels, int x, int y, int toX, int toY, int brush, Color32 color)
        {
            int steps = Mathf.Max(1, Mathf.Max(Mathf.Abs(toX - x), Mathf.Abs(toY - y)));
            for (int i = 0; i <= steps; i++)
            {
                int px = x + (toX - x) * i / steps, py = y + (toY - y) * i / steps;
                for (int dy = -brush; dy <= brush; dy++)
                for (int dx = -brush; dx <= brush; dx++)
                    if ((uint)(px + dx) < Size && (uint)(py + dy) < Size)
                        pixels[(py + dy) * Size + px + dx] = color;
            }
        }
    }
}
#endif
