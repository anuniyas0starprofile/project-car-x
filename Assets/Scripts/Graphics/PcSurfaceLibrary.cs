#if UNITY_STANDALONE_WIN
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roadster
{
    static class PcSurfaceLibrary
    {
        const int Size = 128;
        static readonly Dictionary<int, Texture2D> geology = new();
        static Texture2D aggregate, normals, asphaltGloss, gravelDetail, gravelNormal, rubber, meadow, roadPaint, lakeRipples;

        public static void Enhance(Material material)
        {
            if (PcUrbanMaterials.Apply(material)) return;
            string name = material.name;
            if (name == "Asphalt")
            {
                if (!aggregate) MakeAsphalt();
                material.SetTexture("_BaseMap", aggregate);
                material.SetTexture("_BumpMap", normals);
                material.SetFloat("_BumpScale", .32f);
                material.EnableKeyword("_NORMALMAP");
                material.SetTexture("_MetallicGlossMap", asphaltGloss);
                material.EnableKeyword("_METALLICSPECGLOSSMAP");
                material.SetTexture("_DetailAlbedoMap", gravelDetail);
                material.SetTexture("_DetailNormalMap", gravelNormal);
                material.SetTextureScale("_DetailAlbedoMap", new Vector2(36, 60));
                material.SetFloat("_DetailNormalMapScale", .62f);
                material.EnableKeyword("_DETAIL_MULX2");
                return;
            }
            if (name == "Porcelain" || name == "Painted amber")
            {
                if (!roadPaint) roadPaint = MakeRoadPaint();
                material.SetTexture("_BaseMap", roadPaint);
                material.SetTextureScale("_BaseMap", Vector2.one * 2.3f);
                return;
            }
            if (name.StartsWith("Meadow") || name == "Sunny meadow" || name == "Park grass")
            {
                if (!meadow) meadow = MakeMeadow();
                material.SetTexture("_BaseMap", meadow);
                material.SetTextureScale("_BaseMap", Vector2.one * .185f);
                return;
            }

            int type = name.StartsWith("Meadow") || name.StartsWith("Pine") || name.Contains("grass") ? 0 :
                name == "Granite" || name == "Scree" || name == "Snow" ? 1 :
                name.Contains("brick") || name.Contains("cobbles") || name.Contains("tiles") ? 3 :
                name.Contains("concrete") || name.Contains("stone") || name.Contains("gravel") ||
                name.Contains("plaster") || name.EndsWith("paving") || name.Contains("masonry") ? 2 : -1;
            if (type < 0) return;
            if (!geology.TryGetValue(type, out var texture) || !texture)
                geology[type] = texture = MakeGeology(type);
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", Vector2.one * (type == 1 ? .031f : type == 0 ? .064f : .52f));
        }

        public static void EnhanceCoachwork(Material[] materials)
        {
            var coatAsset = Resources.Load<Material>("PcClearCoat");
            Shader coat = coatAsset ? coatAsset.shader : null;
            if (coat)
            {
                Material paint = materials[0];
                Color tint = paint.color;
                paint.shader = coat;
                paint.SetColor("_BaseColor", tint);
                paint.SetFloat("_Metallic", .66f);
                paint.SetFloat("_Smoothness", .72f);
                paint.SetFloat("_ClearCoatMask", .85f);
                paint.SetFloat("_ClearCoatSmoothness", .91f);
                paint.EnableKeyword("_CLEARCOAT");
            }
            Material glass = materials[3];
            glass.SetColor("_BaseColor", new Color(.08f, .16f, .22f, .74f));
            glass.SetFloat("_Metallic", .08f);
            glass.SetFloat("_Smoothness", .94f);
            glass.SetFloat("_Surface", 1);
            glass.SetFloat("_SrcBlend", (float)BlendMode.One);
            glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0);
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.renderQueue = (int)RenderQueue.Transparent;
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            glass.SetShaderPassEnabled("ShadowCaster", false);
        }

        public static bool UsesDetail(Material material) => material.mainTexture &&
            material.mainTexture.name != "white";

        public static void EnhanceTire(Material material)
        {
            if (!rubber)
            {
                var pixels = new Color32[Size * Size];
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int tread = (y + Mathf.Abs(x - Size / 2) / 3) % 16;
                    byte shade = (byte)(tread < 2 || x % 32 < 2 ? 105 : 196 + Hash(x, y) * 48);
                    pixels[y * Size + x] = new Color32(shade, shade, shade, 255);
                }
                rubber = Texture("Directional rubber tread", pixels);
            }
            material.SetTexture("_BaseMap", rubber);
            material.SetTextureScale("_BaseMap", new Vector2(1, 8));
        }

        static void MakeAsphalt()
        {
            var basePixels = new Color32[Size * Size];
            var bumpPixels = new Color32[basePixels.Length];
            var glossPixels = new Color32[basePixels.Length];
            var height = new float[basePixels.Length];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = (float)x / Size;
                float v = (float)y / Size;
                float grain = TiledNoise(x, y, 13, 31);
                float rut = Mathf.Pow(.5f + .5f * Mathf.Cos(8 * Mathf.PI * (u - .12f)), 11);
                float rib = TiledNoise(x, y, 9, 319);
                float fissure = u - .49f - (TiledNoise(0, y, 8, 7) - .50f) * .15f;
                bool crack = Mathf.Abs(fissure) < .0065f && rib > .55f;
                float pool = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.51f, .77f,
                    TiledNoise(x, y, 5, 57) * .77f + rib * .23f));
                float shoulder = Mathf.SmoothStep(0, 1, Mathf.Abs(u - .5f) * 2f) * .14f;
                int i = y * Size + x;
                height[i] = .12f * grain - (crack ? .09f : 0) - rut * .025f;
                byte value = (byte)Mathf.Clamp(224 + grain * 25 - rut * (13 + 8 * rib) - (crack ? 34 : 0) +
                    shoulder * (22 + 24 * Hash(x, y)), 0, 255);
                basePixels[i] = new Color32(value, value, (byte)Mathf.Min(255, value + 2), 255);
                glossPixels[i] = new Color32(0, 0, 0, (byte)(106 + 107 * pool + 29 * rut));
            }
            WriteNormals(height, bumpPixels, 1.4f);
            aggregate = Texture("Asphalt wear, asphalt repairs and tar", basePixels);
            normals = Texture("Asphalt micro-normal", bumpPixels, true);
            asphaltGloss = Texture("Asphalt puddle roughness", glossPixels, true);
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float fragment = TiledNoise(x, y, 47, 9);
                float bitumen = Hash(x + 22, y);
                int pixel = y * Size + x;
                height[pixel] = Mathf.SmoothStep(.12f, .67f, fragment) * .34f + bitumen * .07f;
                byte shade = (byte)(94 + Mathf.SmoothStep(0, 1, fragment) * 53 + bitumen * 13);
                basePixels[pixel] = new Color32(shade, shade, (byte)(shade + 1), 255);
            }
            WriteNormals(height, bumpPixels, 2.2f);
            gravelDetail = Texture("Crushed stone and bitumen", basePixels, true);
            gravelNormal = Texture("Millimetre aggregate normals", bumpPixels, true);
        }

        static Texture2D MakeMeadow()
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float patch = TiledNoise(x, y, 5, 127) * .62f + TiledNoise(x, y, 23, 68) * .38f;
                float litter = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.64f, .83f, TiledNoise(x, y, 14, 9)));
                float shoots = TiledNoise(x, (y + x / 7) % Size, 51, 19);
                float grass = 193 + 51 * patch + 32 * shoots + Hash(x, y) * 11;
                pixels[y * Size + x] = new Color32(
                    (byte)Mathf.Clamp(grass + 24 * litter - 12, 0, 255),
                    (byte)Mathf.Clamp(grass - 12 * litter, 0, 255),
                    (byte)Mathf.Clamp(grass - 19 - 30 * litter, 0, 255), 255);
            }
            return Texture("Meadow, dry grass and exposed soil", pixels);
        }

        static Texture2D MakeRoadPaint()
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float fleck = TiledNoise(x, y, 36, 117);
                byte shade = (byte)(203 + 50 * Hash(x, y) - Mathf.Max(0, fleck - .62f) * 170);
                pixels[y * Size + x] = new Color32(shade, shade, shade, 255);
            }
            return Texture("Weathered road paint", pixels);
        }

        public static void EnhanceLake(Material material)
        {
            if (!lakeRipples)
            {
                var height = new float[Size * Size];
                var pixels = new Color32[height.Length];
                for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float warp = TiledNoise(x, y, 7, 17);
                    height[y * Size + x] = TiledNoise((x + Mathf.RoundToInt(warp * 14)) % Size, y, 12, 87) * .56f +
                        TiledNoise(x, y, 29, 11) * .17f + warp * .18f;
                }
                WriteNormals(height, pixels, 2.3f);
                lakeRipples = Texture("Interleaved lake ripple normals", pixels, true);
            }
            material.SetTexture("_RippleMap", lakeRipples);
        }

        static void WriteNormals(float[] height, Color32[] pixels, float strength)
        {
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = height[y * Size + (x + Size - 1) % Size] - height[y * Size + (x + 1) % Size];
                float dy = height[((y + Size - 1) % Size) * Size + x] - height[((y + 1) % Size) * Size + x];
                Vector3 n = new Vector3(dx * strength, dy * strength, 1).normalized * .5f + Vector3.one * .5f;
                pixels[y * Size + x] = new Color(n.x, n.y, n.z, 1);
            }
        }
        static Texture2D MakeGeology(int type)
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float broad = TiledNoise(x, y, 4, type * 11);
                float detail = TiledNoise(x, y, 16, 41 + type);
                float fine = TiledNoise(x, y, 32, 21 + type);
                float pattern = (broad - .5f) * 1.1f + (detail - .5f) * .56f + (fine - .5f) * .21f;
                if (type == 3)
                {
                    int row = y / 16;
                    int column = (x + (row % 2) * 16) % 32;
                    pattern = y % 16 < 2 || column < 2 ? -.95f : .35f * Mathf.Sin(row * 2.1f + x * .08f);
                }
                byte shade = (byte)(187 + 28 * pattern + Hash(x, y) * 37);
                pixels[y * Size + x] = new Color32(shade, shade, shade, 255);
            }
            return Texture("Alpine surface detail " + type, pixels);
        }

        static float TiledNoise(int x, int y, int cells, int seed)
        {
            float px = x * cells / (float)Size, py = y * cells / (float)Size;
            int ix = (int)px, iy = (int)py;
            int nx = (ix + 1) % cells, ny = (iy + 1) % cells;
            float fx = Mathf.SmoothStep(0, 1, px - ix), fy = Mathf.SmoothStep(0, 1, py - iy);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix + seed, iy), Hash(nx + seed, iy), fx),
                Mathf.Lerp(Hash(ix + seed, ny), Hash(nx + seed, ny), fx), fy);
        }

        static float Hash(int x, int y)
        {
            uint bits = unchecked((uint)(x * 1619 + y * 31337 + 6971));
            bits = unchecked((bits ^ (bits >> 13)) * 1274126177);
            return (bits & 65535) / 65535f;
        }

        static Texture2D Texture(string label, Color32[] pixels, bool linear = false)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, linear)
            {
                name = label, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, Application.isPlaying);
            return texture;
        }
    }
}
#endif
