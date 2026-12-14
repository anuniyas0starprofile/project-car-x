using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roadster
{
    public sealed class StageGeometry
    {
        static readonly Dictionary<int, Vector3[]> coneRings = new();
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
            PlanarFace(top - x - z, top - x + z, top + x + z, top + x - z);
            PlanarFace(bottom - x + z, bottom - x - z, bottom + x - z, bottom + x + z);
            PlanarFace(bottom + x - z, top + x - z, top + x + z, bottom + x + z);
            PlanarFace(bottom - x + z, top - x + z, top - x - z, bottom - x - z);
            PlanarFace(bottom - x - z, top - x - z, top + x - z, bottom + x - z);
            PlanarFace(bottom + x + z, top + x + z, top - x + z, bottom - x + z);
        }

        void PlanarFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int first = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            indices.Add(first);
            indices.Add(first + 1);
            indices.Add(first + 2);
            indices.Add(first);
            indices.Add(first + 2);
            indices.Add(first + 3);
        }

        public void Cone(Vector3 center, float radius, float height, int sides)
        {
            if (!coneRings.TryGetValue(sides, out Vector3[] ring))
            {
                ring = new Vector3[sides + 1];
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * 2 * Mathf.PI / sides;
                    ring[i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                }
                ring[sides] = ring[0];
                coneRings.Add(sides, ring);
            }
            Vector3 tip = center + Vector3.up * height;
            for (int i = 0; i < sides; i++)
                Triangle(center + ring[i] * radius, tip, center + ring[i + 1] * radius);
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
            else mesh.UploadMeshData(true);
            return renderer;
        }
    }
}

