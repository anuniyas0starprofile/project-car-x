using UnityEngine;

namespace Roadster
{
    public sealed class InvitationTrack
    {
        const float Center = -1600;
        const float Elevation = 16;
        const float RadiusX = 112, RadiusZ = 70;
        const int Segments = 192;
        readonly Transform track;

        public InvitationTrack(Transform root, Shader shader)
        {
            track = new GameObject("Private Ridge Circuit").transform;
            track.SetParent(root, false);
            var asphalt = new StageGeometry();
            var banks = new StageGeometry();
            var markings = new StageGeometry();
            var turf = new StageGeometry();
            Vector3 origin = new(Center, Elevation - .53f, 0);
            turf.Quad(origin + new Vector3(-155, 0, -108), origin + new Vector3(-155, 0, 108),
                origin + new Vector3(155, 0, 108), origin + new Vector3(155, 0, -108));
            for (int i = 0; i < Segments; i++)
            {
                float a = i * 2 * Mathf.PI / Segments, b = (i + 1) * 2 * Mathf.PI / Segments;
                Edge(asphalt, a, b, -7, 7, 0);
                Edge(banks, a, b, -9, -7, -.1f);
                Edge(banks, a, b, 7, 9, -.1f);
                Edge(markings, a, b, -6.6f, -6.4f, .02f);
                Edge(markings, a, b, 6.4f, 6.6f, .02f);
                if (i % 6 < 3) Edge(markings, a, b, -.10f, .10f, .02f);
                if (i % 8 == 0)
                {
                    Pose pose = At(a);
                    banks.Box(pose.position + pose.rotation * new Vector3(8.7f, .39f, 0),
                        new Vector3(.17f, .82f, .23f), pose.rotation);
                }
            }
            for (int checkpoint = 0; checkpoint < 4; checkpoint++)
            {
                Pose pose = At(checkpoint * Mathf.PI * .5f);
                for (int side = -1; side <= 1; side += 2)
                    banks.Box(pose.position + pose.rotation * new Vector3(8 * side, 2.8f, 0),
                        new Vector3(.6f, 5.6f, .6f), pose.rotation);
                banks.Box(pose.position + Vector3.up * 5.4f, new Vector3(16.7f, .6f, .65f), pose.rotation);
                for (int tile = -4; tile <= 4; tile++)
                    markings.Box(pose.position + pose.rotation * new Vector3(tile * 1.4f, .024f, 0),
                        new Vector3(.68f, .015f, .64f), pose.rotation);
            }
            asphalt.Create("Circuit asphalt", track, Material(shader, new Color32(48, 53, 60, 255)), true);
            turf.Create("Circuit infield", track, Material(shader, new Color32(101, 114, 78, 255)), true, false);
            banks.Create("Circuit shoulders and gates", track, Material(shader, new Color32(165, 107, 75, 255)), true);
            markings.Create("Checkpoint paint", track, Material(shader, new Color32(230, 231, 221, 255)), shadows: false);
        }

        static Material Material(Shader shader, Color color) => new(shader) { color = color };

        static Pose At(float angle)
        {
            var point = new Vector3(Center + Mathf.Cos(angle) * RadiusX, Elevation, Mathf.Sin(angle) * RadiusZ);
            var forward = new Vector3(-Mathf.Sin(angle) * RadiusX, 0, Mathf.Cos(angle) * RadiusZ);
            return new Pose(point, Quaternion.LookRotation(forward));
        }

        static void Edge(StageGeometry mesh, float a, float b, float left, float right, float height)
        {
            Pose first = At(a), next = At(b);
            Vector3 start = first.position + Vector3.up * height, end = next.position + Vector3.up * height;
            Vector3 firstRight = first.rotation * Vector3.right, nextRight = next.rotation * Vector3.right;
            mesh.Quad(start + firstRight * left, end + nextRight * left, end + nextRight * right, start + firstRight * right);
        }

        public static bool Outside(Vector3 position) => position.y < 11 ||
            Mathf.Abs(position.x - Center) > 150 || Mathf.Abs(position.z) > 103;

        public Pose Spawn(int lane, int gates)
        {
            Pose pose = At(gates == 0 ? -.15f : Mathf.Min(gates, 4) * Mathf.PI * .5f + .13f);
            return new Pose(pose.position + pose.rotation * new Vector3(lane == 0 ? -2.4f : 2.4f, .19f, 0), pose.rotation);
        }

        public void SetVisible(bool visible) => track.gameObject.SetActive(visible);
    }
}
