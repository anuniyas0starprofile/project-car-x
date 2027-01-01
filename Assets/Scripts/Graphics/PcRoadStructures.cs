#if UNITY_STANDALONE_WIN
using UnityEngine;

namespace Roadster
{
    sealed class PcRoadStructures
    {
        readonly StageGeometry stone = new(), metal = new(), drainage = new();
        static Material curbFinish, steelFinish, gutterFinish, bridgeFinish;

        static Vector3 Edge(AlpineRoute route, int index, float lateral, float height) =>
            route.Center[index] + route.Shoulder[index] * lateral + Vector3.up * height;

        public void Curb(AlpineRoute route, int index, float edge, float startHeight, float endHeight)
        {
            // The original sidewalk and its collider already occupy this profile.
            float inset = Mathf.Sign(edge) * .19f;
            Top(stone, Edge(route, index, edge, startHeight + .007f),
                Edge(route, index + 1, edge, endHeight + .007f),
                Edge(route, index + 1, edge + inset, endHeight + .007f),
                Edge(route, index, edge + inset, startHeight + .007f));
            if (Mathf.Max(startHeight, endHeight) > .018f)
            {
                Vector3 a = Edge(route, index, edge, .004f), b = Edge(route, index, edge, startHeight);
                Vector3 c = Edge(route, index + 1, edge, endHeight), d = Edge(route, index + 1, edge, .004f);
                if (edge < 0) stone.Quad(a, b, c, d);
                else stone.Quad(d, c, b, a);
            }

            if (route.Distance[index] % 18 > 1.8f || startHeight < .07f) return;
            Pose pose = route.GetPose(index, .5f);
            Vector3 grate = pose.position + pose.rotation * new Vector3(edge - Mathf.Sign(edge) * .28f, .014f, 0);
            drainage.Box(grate, new Vector3(.27f, .012f, .65f), pose.rotation);
            for (int bar = -2; bar <= 2; bar++)
                metal.Box(grate + pose.rotation * new Vector3(0, .007f, bar * .105f),
                    new Vector3(.23f, .007f, .018f), pose.rotation);
        }

        public void Bridge(AlpineRoute route, int index)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = Edge(route, index, side * 4.96f, -.48f);
                Vector3 b = Edge(route, index + 1, side * 4.96f, -.48f);
                Vector3 c = b - Vector3.up * .40f;
                Vector3 d = a - Vector3.up * .40f;
                if (side > 0) stone.Quad(a, b, c, d);
                else stone.Quad(d, c, b, a);
                float length = Vector3.Distance(a, b);
                Vector3 seam = (a + b) * .5f - Vector3.up * .28f;
                metal.Box(seam, new Vector3(.18f, .15f, length + .025f), Quaternion.LookRotation(b - a));
                float beam = side * 2.75f;
                Vector3 start = Edge(route, index, beam, -.99f), end = Edge(route, index + 1, beam, -.99f);
                Vector3 web = (start + end) * .5f;
                Quaternion bearing = Quaternion.LookRotation(end - start);
                metal.Box(web, new Vector3(.17f, .56f, length + .025f), bearing);
                metal.Box(web - Vector3.up * .29f, new Vector3(.46f, .09f, length + .025f), bearing);
            }
            if (index % 4 == 0)
            {
                Pose pier = route.GetPose(index);
                stone.Box(pier.position - Vector3.up * 1.48f, new Vector3(6.4f, .45f, 1.76f), pier.rotation);
            }
            if (!route.OnBridge(Mathf.Max(0, index - 1)) || index % 16 == 0)
            {
                Pose road = route.GetPose(index, .35f);
                drainage.Box(road.position + Vector3.up * .008f, new Vector3(8.85f, .012f, .072f), road.rotation);
            }
        }

        static void Top(StageGeometry geometry, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            if (Vector3.Cross(b - a, c - a).y > 0) geometry.Quad(a, b, c, d);
            else geometry.Quad(d, c, b, a);
        }

        public void Create(Transform root, bool urban, Shader shader)
        {
            if (!curbFinish)
            {
                curbFinish = PcCityDetails.Finish(shader, "Granite curb blocks", new Color32(167, 162, 151, 255), .24f);
                PcUrbanMaterials.Apply(curbFinish);
                bridgeFinish = PcCityDetails.Finish(shader, "Bridge bearing concrete", new Color32(148, 150, 144, 255), .18f);
                PcUrbanMaterials.Apply(bridgeFinish);
                steelFinish = PcCityDetails.Finish(shader, "Weathered galvanized bridge and drainage steel",
                    new Color32(101, 109, 104, 255), .48f);
                steelFinish.SetFloat("_Metallic", .53f);
                gutterFinish = PcCityDetails.Finish(shader, "Cast iron drainage and expansion joints",
                    new Color32(47, 54, 54, 255), .33f);
            }
            stone.Create(urban ? "Granite curb stone edging" : "Bridge deck fascia and pier caps", root,
                urban ? curbFinish : bridgeFinish, shadows: false);
            metal.Create(urban ? "Storm drain ribs" : "Bridge steel stringers", root, steelFinish, shadows: false);
            drainage.Create(urban ? "Storm drain plates" : "Bridge expansion joints", root, gutterFinish, shadows: false);
        }
    }
}
#endif
