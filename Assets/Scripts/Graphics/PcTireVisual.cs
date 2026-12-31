#if UNITY_STANDALONE_WIN
using UnityEngine;

namespace Roadster
{
    static class PcTireVisual
    {
        static Mesh tire;

        public static void Create(Transform parent, Material material, float inner, float radius, float halfWidth)
        {
            if (!tire) tire = MakeMesh(inner, radius, halfWidth);
            var go = new GameObject("Rounded tire and sidewall");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = tire;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        static Mesh MakeMesh(float inner, float radius, float halfWidth)
        {
            const int sides = 52;
            Vector2[] section =
            {
                new(-halfWidth * .92f, inner), new(-halfWidth * 1.03f, radius * .88f),
                new(-halfWidth * .95f, radius * .965f), new(-halfWidth * .66f, radius),
                new(0, radius * 1.003f), new(halfWidth * .66f, radius),
                new(halfWidth * .95f, radius * .965f), new(halfWidth * 1.03f, radius * .88f),
                new(halfWidth * .92f, inner)
            };
            var vertices = new Vector3[(sides + 1) * section.Length];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[sides * (section.Length - 1) * 6];
            int write = 0;
            for (int s = 0; s <= sides; s++)
            for (int row = 0; row < section.Length; row++)
            {
                float angle = 2 * Mathf.PI * s / sides;
                Vector3 radial = new(0, Mathf.Cos(angle), Mathf.Sin(angle));
                int index = s * section.Length + row;
                vertices[index] = Vector3.right * section[row].x + radial * section[row].y;
                Vector2 tangent = section[Mathf.Min(row + 1, section.Length - 1)] - section[Mathf.Max(row - 1, 0)];
                normals[index] = (-Vector3.right * tangent.y + radial * tangent.x).normalized;
                uv[index] = new Vector2(row / (float)(section.Length - 1), s / (float)sides);
                if (s == sides || row == section.Length - 1) continue;
                int next = index + section.Length;
                indices[write++] = index; indices[write++] = next; indices[write++] = next + 1;
                indices[write++] = index; indices[write++] = next + 1; indices[write++] = index + 1;
            }
            var mesh = new Mesh
            {
                name = "Rounded radial tire", vertices = vertices, normals = normals, uv = uv, triangles = indices
            };
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
#endif
