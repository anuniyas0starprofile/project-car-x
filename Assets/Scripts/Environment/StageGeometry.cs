using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roadster
{
    public sealed class StageGeometry
    {
        readonly List<Vector3> vertices = new();
        readonly List<int> indices = new();

        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            int index = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            indices.Add(index);
            indices.Add(index + 1);
            indices.Add(index + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(a, b, c);
            Triangle(a, c, d);
        }

        public void Box(Vector3 center, Vector3 dimensions, Quaternion rotation)
        {
            Vector3 x = rotation * Vector3.right * dimensions.x * .5f;
            Vector3 y = rotation * Vector3.up * dimensions.y * .5f;
            Vector3 z = rotation * Vector3.forward * dimensions.z * .5f;
            Vector3 bottom = center - y;
            Vector3 top = center + y;
            Quad(top - x - z, top - x + z, top + x + z, top + x - z);
            Quad(bottom - x + z, bottom - x - z, bottom + x - z, bottom + x + z);
            Quad(bottom + x - z, top + x - z, top + x + z, bottom + x + z);
            Quad(bottom - x + z, top - x + z, top - x - z, bottom - x - z);
            Quad(bottom - x - z, top - x - z, top + x - z, bottom + x - z);
            Quad(bottom + x + z, top + x + z, top - x + z, bottom - x + z);
        }

        public void Cone(Vector3 center, float radius, float height, int sides)
        {
            Vector3 tip = center + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float start = i * 2 * Mathf.PI / sides;
                float end = (i + 1) * 2 * Mathf.PI / sides;
                Vector3 a = center + new Vector3(Mathf.Cos(start), 0, Mathf.Sin(start)) * radius;
                Vector3 b = center + new Vector3(Mathf.Cos(end), 0, Mathf.Sin(end)) * radius;
                Triangle(a, tip, b);
            }
        }

        public MeshRenderer Create(string name, Transform parent, Material material, bool collision = false,
            bool shadows = true)
        {
            if (vertices.Count == 0) return null;
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (collision) obj.AddComponent<MeshCollider>().sharedMesh = mesh;
            return renderer;
        }
    }
}

