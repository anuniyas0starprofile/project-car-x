#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Roadster
{
    public sealed class PcBakedWorld : MonoBehaviour
    {
        [SerializeField] Light mixedSun;
        [SerializeField] int sceneryCount;

        public static bool SupportsBake(MeshRenderer renderer) => renderer.enabled && (renderer.name switch
        {
            "Alpine terrain" or "Chalet walls" or "Chalet timber" or "Chalet roofs" or
            "Interlaken buildings" or "Pitched tile roofs" or "Paved city blocks" or "Höhematte green" or
            "Park paths" or "Metro limestone" or "Metro brick" or "Metro roofs" or "Metro sidewalks and plazas" or
            "Metro stone details" or "Old town plaster" or "Old town timber" or "Old town roofs" or
            "Old town cobbles" or "Lucerne watchtower" or "Bridge structure and posts" or "Tunnel shell" => true,
            _ => false
        });

        public void Configure(Light sun, int count)
        {
            mixedSun = sun;
            sceneryCount = count;
        }

        public Light Bind(Transform runtimeWorld)
        {
            var originals = new List<MeshRenderer>(sceneryCount);
            foreach (var renderer in runtimeWorld.GetComponentsInChildren<MeshRenderer>())
                if (SupportsBake(renderer)) originals.Add(renderer);
            if (originals.Count != sceneryCount)
                throw new InvalidOperationException("The Windows scenery changed. Rebuild the Brienz lighting and occlusion bake.");

#if UNITY_STANDALONE_WIN
            // The texture changes only the albedo sampled by the existing lightmapped terrain.
            var surfaceFinishes = new HashSet<Material>();
            foreach (var renderer in GetComponentsInChildren<MeshRenderer>())
            {
                Material finish = renderer.sharedMaterial;
                if (!surfaceFinishes.Add(finish)) continue;
                if (renderer.name == "Alpine terrain" || renderer.name == "Höhematte green")
                    PcSurfaceLibrary.Enhance(finish);
                else
                    PcUrbanMaterials.Apply(finish);
            }
#endif
            foreach (var renderer in originals)
            {
                renderer.enabled = false;
                var filter = renderer.GetComponent<MeshFilter>();
                if (!renderer.TryGetComponent<MeshCollider>(out _))
                {
                    Destroy(filter.sharedMesh);
                    filter.sharedMesh = null;
                }
            }
            return mixedSun;
        }
    }
}
#endif
