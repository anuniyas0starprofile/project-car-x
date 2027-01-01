#if UNITY_STANDALONE_WIN
using System.Collections.Generic;
using UnityEngine;

namespace Roadster
{
    static class PcUrbanMaterials
    {
        enum Finish { Limestone, Brick, Plaster, Roof, Paving, Concrete }
        const int Size = 192;
        static readonly Dictionary<Finish, Texture2D> textures = new();

        public static bool Apply(Material material)
        {
            Finish? selected = material.name switch
            {
                "Station limestone" or "Metro limestone" or "Lucerne masonry" or "Cut limestone surrounds" => Finish.Limestone,
                "Metro brick" => Finish.Brick,
                "Townhouse rose" or "Townhouse ochre" or "Townhouse sage" or "Lucerne plaster" or "Warm plaster" => Finish.Plaster,
                "Metro slate" or "Terracotta tiles" or "Lucerne roof tiles" or "City roof tiles" => Finish.Roof,
                "Paving stone" or "Metro paving" or "Granite paving" or "Lucerne cobbles" or "Granite curb blocks" => Finish.Paving,
                "Bridge concrete" or "Bridge bearing concrete" => Finish.Concrete,
                _ => null
            };
            if (!selected.HasValue) return false;
            Finish finish = selected.Value;
            if (!textures.TryGetValue(finish, out Texture2D texture) || !texture)
                textures[finish] = texture = CreateTexture(finish);
            material.mainTexture = texture;
            material.mainTextureScale = Vector2.one * (finish == Finish.Plaster ? .28f : finish == Finish.Concrete ? .46f :
                finish == Finish.Roof ? .72f : .53f);
            return true;
        }

        static Texture2D CreateTexture(Finish finish)
        {
            int rows = finish == Finish.Brick ? 12 : finish == Finish.Roof ? 8 : finish == Finish.Paving ? 4 : 5;
            int columns = finish == Finish.Brick ? 7 : finish == Finish.Limestone ? 3 : 5;
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x * columns / (float)Size, v = y * rows / (float)Size;
                int row = (int)v;
                if ((row & 1) != 0 && finish != Finish.Paving) u += .5f;
                int column = (int)u % columns;
                float fx = u - (int)u, fy = v - row;
                float seam = Mathf.Min(Mathf.Min(fx, 1 - fx), Mathf.Min(fy, 1 - fy));
                float grain = Hash(x, y);
                float patch = Mathf.PerlinNoise(x * .047f + 8, y * .051f + (int)finish * 17);
                float variation = Hash(column + (int)finish * 17, row + 97);
                float stone = 203 + (grain - .5f) * 19 + (patch - .5f) * 30 + variation * 24;
                if (finish == Finish.Plaster)
                    stone += Mathf.Pow(Mathf.Sin(x * Mathf.PI / Size), 2) * (patch - .7f) * 19;
                else if (finish == Finish.Concrete)
                    stone -= Mathf.Pow(1 - Mathf.Abs(2 * fx - 1), 9) * (5 + patch * 11);
                else if (finish == Finish.Roof)
                    stone += Mathf.Sin(fx * Mathf.PI) * 17 - (fy < .09f ? 43 : 0);
                else
                    stone -= seam < .037f ? finish == Finish.Brick ? 28 : 53 : seam < .071f ? 10 : 0;
                byte gray = (byte)Mathf.Clamp(stone, 0, 255);
                pixels[y * Size + x] = new Color32(gray, gray, gray, 255);
            }
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                name = "Urban " + finish,
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, Application.isPlaying);
            return texture;
        }

        static float Hash(int x, int y)
        {
            uint value = unchecked((uint)((x + 79) * 16381 + (y + 19) * 21841));
            value = unchecked((value ^ (value >> 13)) * 1274126177);
            return (value & 65535) / 65535f;
        }
    }
}
#endif
