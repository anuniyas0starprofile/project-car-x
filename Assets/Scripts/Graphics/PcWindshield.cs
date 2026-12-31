#if UNITY_STANDALONE_WIN
using UnityEngine;

namespace Roadster
{
    sealed class PcWindshield : MonoBehaviour
    {
        WorldConditions world;
        Material glass;
        Texture2D drops;
        float nextUpdate;

        public void Configure(RoadVehicle car, WorldConditions conditions)
        {
            world = conditions;
            foreach (Renderer part in car.GetComponentsInChildren<Renderer>(true))
            {
                if (!part.sharedMaterial || part.sharedMaterial.name != "Tinted glass") continue;
                glass = part.sharedMaterial;
                break;
            }
            if (!glass) return;
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(128, 128, 255, 255);
            var random = new System.Random(8517);
            for (int i = 0; i < 36; i++)
            {
                int cx = random.Next(5, size - 5), cy = random.Next(5, size - 5);
                int radius = random.Next(1, 4);
                for (int y = -radius; y <= radius; y++)
                for (int x = -radius; x <= radius; x++)
                {
                    float nx = (float)x / radius, ny = (float)y / radius;
                    float magnitude = nx * nx + ny * ny;
                    if (magnitude >= 1) continue;
                    pixels[(cy + y) * size + cx + x] = new Color(
                        .5f - nx * .48f, .5f - ny * .46f, .5f + Mathf.Sqrt(1 - magnitude) * .5f, 1);
                }
            }
            drops = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
                { name = "Windshield water beads", wrapMode = TextureWrapMode.Repeat };
            drops.SetPixels32(pixels);
            drops.Apply(true, true);
            glass.SetTexture("_BumpMap", drops);
            glass.EnableKeyword("_NORMALMAP");
            glass.SetFloat("_BumpScale", 0);
        }

        void Update()
        {
            if (!glass || Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + .15f;
            glass.SetFloat("_BumpScale", world.RainIntensity * .78f);
            glass.SetTextureOffset("_BaseMap", new Vector2(0, Mathf.Repeat(Time.time * world.RainIntensity * .014f, 1)));
        }

        void OnDestroy() => Destroy(drops);
    }
}
#endif
