#if UNITY_STANDALONE_WIN
using UnityEngine;
using UnityEngine.Rendering;

namespace Roadster
{
    static class PcAlpineRidge
    {
        const int Steps = 45;
        static Material shared;

        public static void Create(Transform parent, Vector3 origin, float span, float height, int peak)
        {
            var shader = Resources.Load<Shader>("PcAlpineRidge");
            if (!shader) return;
            if (!shared) shared = new Material(shader) { name = "Alpine rock and windblown snow" };
            int stride = Steps + 1;
            var points = new Vector3[stride * stride];
            var colors = new Color[points.Length];
            var faces = new int[Steps * Steps * 6];
            float rotation = peak * 1.91f;
            float seed = 37 + peak * 17.17f;
            for (int z = 0; z <= Steps; z++)
            for (int x = 0; x <= Steps; x++)
            {
                float u = (x / (float)Steps - .5f) * 2.75f;
                float v = (z / (float)Steps - .5f) * 2.75f;
                float warpedX = u + .21f * Noise(u * 3.4f, v * 3.4f, seed);
                float warpedZ = v + .20f * Noise(u * 3.1f, v * 3.1f, seed + 28);
                float phase = Mathf.Atan2(warpedZ, warpedX) + rotation;
                float ridge = Mathf.Pow(.5f + .5f * Mathf.Cos(phase * 5 + v * 1.8f), 3);
                float distance = new Vector2(warpedX, warpedZ).magnitude;
                float face = Mathf.Clamp01(1 - distance * (1.25f - ridge * .38f));
                float shoulder = Mathf.Clamp01(1 - new Vector2((u + .43f) * 1.5f, (v - .19f) * 1.8f).magnitude) * .61f;
                float spur = Mathf.Clamp01(1 - new Vector2((u - .55f) * 1.3f, (v + .23f) * 1.9f).magnitude) * .48f;
                float section = Mathf.Max(Mathf.Pow(face, 1.18f), Mathf.Max(shoulder, spur));
                float cuts = Mathf.Abs(Noise(u * 12, v * 12, seed + 9));
                section = Mathf.Clamp01(section + (Noise(u * 7, v * 7, seed) * .16f - cuts * .12f) *
                    Mathf.SmoothStep(0, 1, section * 4));
                points[z * stride + x] = new Vector3(u * span, section * height - 6, v * span);
            }
            int index = 0;
            for (int z = 0; z < Steps; z++)
            for (int x = 0; x < Steps; x++)
            {
                int a = z * stride + x;
                faces[index++] = a; faces[index++] = a + stride; faces[index++] = a + stride + 1;
                faces[index++] = a; faces[index++] = a + stride + 1; faces[index++] = a + 1;
            }
            var mesh = new Mesh { name = "Eroded Alpine ridge", vertices = points, triangles = faces };
            mesh.RecalculateNormals();
            var normals = mesh.normals;
            var granite = new Color(.19f, .219f, .239f);
            var slate = new Color(.075f, .096f, .117f);
            var snow = new Color(.73f, .80f, .84f);
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = points[i];
                float weathering = Mathf.PerlinNoise(p.x * .027f + seed, p.z * .029f);
                float strata = Noise(p.x * .043f + p.y * .081f, p.z * .046f, seed + 28) * .21f;
                float slope = normals[i].y;
                float frost = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.47f, .67f,
                    p.y / height + (weathering - .5f) * .44f + slope * .10f)) *
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.29f, .64f, slope));
                Color stone = Color.Lerp(slate, granite, Mathf.Clamp01(weathering + strata + slope * .15f));
                colors[i] = Color.Lerp(stone, snow * (.81f + .19f * weathering), frost);
            }
            mesh.colors = colors;
            mesh.RecalculateBounds();
            var ridgeObject = new GameObject("Eroded Alpine peak " + (peak + 1));
            ridgeObject.transform.SetParent(parent, false);
            ridgeObject.transform.localPosition = origin;
            ridgeObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = ridgeObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shared;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            mesh.UploadMeshData(Application.isPlaying);
        }

        static float Noise(float x, float z, float seed) => Mathf.PerlinNoise(x + seed, z + seed * .48f) - .5f;
    }
}
#endif
