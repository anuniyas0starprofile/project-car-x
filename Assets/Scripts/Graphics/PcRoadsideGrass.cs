#if UNITY_STANDALONE_WIN
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Roadster
{
    sealed class PcRoadsideGrass : MonoBehaviour
    {
        const int Tile = 22;
        readonly Dictionary<Vector2Int, Matrix4x4[]> clusters = new();
        Mesh tuft, distantTuft;
        Material material;
        Camera view;
        int level;
        public int ClusterCount => clusters.Count;

        public void Configure(AlpineNetwork map, Func<float, float, float> elevation, Camera camera)
        {
            var tufts = Resources.Load<Material>("PcMeadowTufts");
            if (!tufts || !SystemInfo.supportsInstancing) return;
            view = camera;
            material = new Material(tufts) { name = "Wind moving alpine meadow" };
            tuft = CreateTuft(7, true);
            distantTuft = CreateTuft(4, false);
            var random = new System.Random(3582);
            var placement = new Dictionary<Vector2Int, List<Matrix4x4>>();
            var occupied = new HashSet<Vector2Int>();

            void Plant(Vector3 position, float minClearance, float size)
            {
                position.y = elevation(position.x, position.z) - .018f;
                if (position.y < AlpineNetwork.WaterLevel + .035f) return;
                if (map.Nearby(position, out var hit))
                {
                    float turnout = map.FuelStopFor(hit.Road)?.PavementEdge(hit.Index) ?? 0;
                    if (hit.Distance < Mathf.Max(minClearance, turnout + .6f)) return;
                }
                var occupiedCell = new Vector2Int(Mathf.FloorToInt(position.x * 1.33f), Mathf.FloorToInt(position.z * 1.33f));
                if (!occupied.Add(occupiedCell)) return;
                var key = Key(position);
                if (!placement.TryGetValue(key, out var list))
                    placement[key] = list = new List<Matrix4x4>();
                if (list.Count >= 296) return;
                float scale = size * (.64f + (float)random.NextDouble() * .70f);
                list.Add(Matrix4x4.TRS(position, Quaternion.Euler(0, (float)random.NextDouble() * 360, 0),
                    Vector3.one * scale));
            }

            foreach (AlpineRoute route in map.Roads)
            {
                if (route.IsUrban) continue;
                for (float metres = 3; metres < route.Length - 4; metres += 3.3f)
                {
                    if (route.OnBridge(route.IndexAtDistance(metres))) continue;
                    Pose lane = route.PoseAtDistance(metres);
                    Vector3 right = lane.rotation * Vector3.right;
                    Vector3 forward = lane.rotation * Vector3.forward;
                    for (int i = 0; i < 15; i++)
                    {
                        float width = 6.55f + (float)random.NextDouble() * (i < 9 ? 3.2f : 16);
                        Vector3 p = lane.position + right * (i % 2 == 0 ? width : -width) +
                            forward * ((float)random.NextDouble() * 4.4f - 2.2f);
                        Plant(p, 6.48f, i < 9 ? .88f : 1.1f);
                    }
                }
            }
            for (int i = 0; i < 200; i++)
            {
                float angle = i * (2 * Mathf.PI / 200);
                if (Mathf.Sin(angle * 13.3f) + Mathf.Sin(angle * 6.8f) < -.52f) continue;
                Vector3 along = new Vector3(Mathf.Cos(angle) * 93, 0, Mathf.Sin(angle) * 77);
                for (float shoreline = .67f; shoreline <= 1.14f; shoreline += .019f)
                {
                    Vector3 p = along * shoreline;
                    if (elevation(p.x, p.z) < AlpineNetwork.WaterLevel + .13f) continue;
                    for (int shoot = 0; shoot < 9; shoot++)
                    {
                        Vector3 spread = new Vector3((float)random.NextDouble() - .5f, 0,
                            (float)random.NextDouble() - .5f) * 3.4f;
                        Plant(p + spread, 6.5f, 1.43f);
                    }
                    break;
                }
            }
            foreach (var entry in placement) clusters.Add(entry.Key, entry.Value.ToArray());
        }

        public void SetLevel(int value) => level = value;
        static Vector2Int Key(Vector3 point) => new(Mathf.FloorToInt(point.x / Tile), Mathf.FloorToInt(point.z / Tile));

        void LateUpdate()
        {
            if (!material || level == 0) return;
            Vector2Int origin = Key(view.transform.position);
            int radius = level == 1 ? 1 : 2;
            var draw = new RenderParams(material)
            {
                camera = view, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off
            };
            for (int z = -radius; z <= radius; z++)
            for (int x = -radius; x <= radius; x++)
            {
                int tilesAway = Mathf.Abs(x) + Mathf.Abs(z);
                if (tilesAway > 3) continue;
                if (clusters.TryGetValue(origin + new Vector2Int(x, z), out var matrices))
                {
                    bool near = level == 2 && tilesAway <= 1;
                    Graphics.RenderMeshInstanced(draw, near ? tuft : distantTuft, 0, matrices,
                        level == 1 ? (matrices.Length + 1) / 2 : matrices.Length);
                }
            }
        }

        static Mesh CreateTuft(int blades, bool curved)
        {
            var mesh = new Mesh { name = "Instanced meadow tuft" };
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            for (int i = 0; i < blades; i++)
            {
                float phase = i * 2.39996f;
                Vector3 normal = new(Mathf.Cos(phase), 0, Mathf.Sin(phase));
                Vector3 tangent = Vector3.Cross(Vector3.up, normal);
                Vector3 root = normal * (.025f + .014f * i);
                int first = vertices.Count;
                float height = .23f + i % 4 * .054f;
                vertices.Add(root - tangent * .024f);
                vertices.Add(root + tangent * .024f);
                indices.Add(first);
                indices.Add(first + 1);
                indices.Add(first + 2);
                if (curved)
                {
                    Vector3 bend = root + Vector3.up * (height * .57f) + normal * .045f;
                    vertices.Add(bend - tangent * .014f);
                    vertices.Add(bend + tangent * .014f);
                    indices.Add(first + 2); indices.Add(first + 1); indices.Add(first + 3);
                    indices.Add(first + 2); indices.Add(first + 3); indices.Add(first + 4);
                }
                vertices.Add(root + Vector3.up * height + normal * .15f);
            }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            Bounds bounds = mesh.bounds;
            bounds.Expand(.36f);
            mesh.bounds = bounds;
            return mesh;
        }

        void OnDestroy()
        {
            Destroy(material);
            Destroy(tuft);
            Destroy(distantTuft);
        }
    }
}
#endif
