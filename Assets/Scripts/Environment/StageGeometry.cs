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
#if UNITY_STANDALONE_WIN
        List<Vector2> mapped;

        public void TexturedQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d,
            Vector2 first, Vector2 second, Vector2 third, Vector2 fourth)
        {
            mapped ??= new List<Vector2>();
            Quad(a, b, c, d);
            mapped.Add(first); mapped.Add(second); mapped.Add(third);
            mapped.Add(first); mapped.Add(third); mapped.Add(fourth);
        }

#endif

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
            bool shadows = true, System.Func<Vector3, Vector3> normalAt = null)
        {
            if (vertices.Count == 0) return null;
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            if (normalAt == null) mesh.RecalculateNormals();
            else
            {
                var normals = new Vector3[vertices.Count];
                for (int i = 0; i < vertices.Count; i++) normals[i] = normalAt(vertices[i]);
                mesh.normals = normals;
            }
#if UNITY_STANDALONE_WIN
            if (mapped != null && mapped.Count == vertices.Count)
            {
                mesh.SetUVs(0, mapped);
                mesh.RecalculateTangents();
            }
            else if (PcSurfaceLibrary.UsesDetail(material))
            {
                var coordinates = new Vector2[vertices.Count];
                Vector3[] meshNormals = mesh.normals;
                bool rock = material.name == "Granite" || material.name == "Scree" || material.name == "Snow";
                for (int i = 0; i < vertices.Count; i++)
                {
                    Vector3 point = vertices[i];
                    Vector3 normal = meshNormals[i];
                    if (rock) coordinates[i] = new Vector2(point.x + .4f * point.z, point.y + .27f * point.z);
                    else if (Mathf.Abs(normal.y) > .65f) coordinates[i] = new Vector2(point.x, point.z);
                    else coordinates[i] = new Vector2(Mathf.Abs(normal.x) > .7f ? point.z : point.x, point.y);
                }
                mesh.uv = coordinates;
                if (material.IsKeywordEnabled("_NORMALMAP")) mesh.RecalculateTangents();
            }
#endif
            mesh.RecalculateBounds();
            var obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = obj.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            if (collision) obj.AddComponent<MeshCollider>().sharedMesh = mesh;
            else if (Application.isPlaying) mesh.UploadMeshData(true);
            return renderer;
        }
    }
}

