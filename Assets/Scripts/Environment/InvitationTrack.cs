using System;
using UnityEngine;

namespace Roadster
{
    public sealed class InvitationTrack
    {
        const float Center = -1600;
        const float Elevation = 16;
        const int Segments = 192;
        readonly Transform track;
        readonly Course rule;
        readonly int start;
        static CourseBook book;
        public string Route => rule.id;
        public int StartingPoint => start;
        public string Title => rule.title;
        public bool JumpAllowed => rule.jump || rule.flight;
        public bool FlightAllowed => rule.flight;

        [Serializable]
        sealed class CourseBook { public Course[] routes; }

        [Serializable]
        sealed class Course
        {
            public string id, title;
            public float radiusX, radiusZ, rise;
            public int checks;
            public bool jump, flight;
        }

        public InvitationTrack(Transform root, Shader shader, string route = "ridge", int startingPoint = 0)
        {
            book ??= JsonUtility.FromJson<CourseBook>(Resources.Load<TextAsset>("RaceRules").text);
            rule = Array.Find(book.routes, course => course.id == route) ?? book.routes[0];
            start = startingPoint;
            track = new GameObject("Private " + rule.title).transform;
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
            for (int checkpoint = 0; checkpoint < rule.checks; checkpoint++)
            {
                Pose pose = At(GateAngle(checkpoint));
                float targetHeight = HeightOfGate(checkpoint);
                if (targetHeight > 0)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        banks.Box(pose.position + pose.rotation * Vector3.right * (8 * side) +
                            Vector3.up * (targetHeight * .5f), new Vector3(.34f, targetHeight, .34f), pose.rotation);
                        markings.Box(pose.position + pose.rotation * Vector3.right * (8 * side) +
                            Vector3.up * targetHeight, new Vector3(.74f, .74f, .74f), pose.rotation);
                    }
                    markings.Box(pose.position + Vector3.up * (targetHeight + 1.5f),
                        new Vector3(16.7f, .28f, .45f), pose.rotation);
                    continue;
                }
                for (int side = -1; side <= 1; side += 2)
                    banks.Box(pose.position + pose.rotation * new Vector3(8 * side, 2.8f, 0),
                        new Vector3(.6f, 5.6f, .6f), pose.rotation);
                banks.Box(pose.position + Vector3.up * 5.4f, new Vector3(16.7f, .6f, .65f), pose.rotation);
                for (int tile = -4; tile <= 4; tile++)
                    markings.Box(pose.position + pose.rotation * new Vector3(tile * 1.4f, .024f, 0),
                        new Vector3(.68f, .015f, .64f), pose.rotation);
            }
            Material pavement = Material(shader, new Color32(48, 53, 60, 255));
#if UNITY_STANDALONE_WIN
            pavement.name = "Asphalt";
            PcSurfaceLibrary.Enhance(pavement);
#endif
            asphalt.Create("Circuit asphalt", track, pavement, true);
            turf.Create("Circuit infield", track, Material(shader, new Color32(101, 114, 78, 255)), true, false);
            banks.Create("Circuit shoulders and gates", track, Material(shader, new Color32(165, 107, 75, 255)), true);
            markings.Create("Checkpoint paint", track, Material(shader, new Color32(230, 231, 221, 255)), shadows: false);
        }

        static Material Material(Shader shader, Color color) => new(shader) { color = color };

        float GateAngle(int gate) => (gate % rule.checks + 1 + start * 2) * Mathf.PI * .5f;

        float HeightOfGate(int gate)
        {
            if (rule.flight) return gate switch { 0 => 6, 1 => 10, 2 => 15, _ => 8 };
            return rule.jump && gate == 1 ? 2.8f : 0;
        }

        float ElevationAt(float angle)
        {
            float height = Elevation + rule.rise * (1 - Mathf.Cos(angle)) * .5f;
            if (!rule.jump) return height;
            float before = Mathf.Repeat(GateAngle(1) - angle, 2 * Mathf.PI);
            float ramp = Mathf.Clamp01(1 - Mathf.Abs(before - .13f) / .115f);
            return height + 1.38f * Mathf.SmoothStep(0, 1, ramp);
        }

        Pose At(float angle)
        {
            var point = new Vector3(Center + Mathf.Cos(angle) * rule.radiusX, ElevationAt(angle),
                Mathf.Sin(angle) * rule.radiusZ);
            var forward = new Vector3(-Mathf.Sin(angle) * rule.radiusX,
                (ElevationAt(angle + .003f) - ElevationAt(angle - .003f)) / .006f,
                Mathf.Cos(angle) * rule.radiusZ);
            return new Pose(point, Quaternion.LookRotation(forward));
        }

        void Edge(StageGeometry mesh, float a, float b, float left, float right, float height)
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
            float angle = gates == 0 ? start * Mathf.PI - .15f - lane / 3 * .095f :
                GateAngle(gates - 1) + .13f;
            Pose pose = At(angle);
            float lateral = lane < 2 ? lane == 0 ? -2.4f : 2.4f : (lane % 3 - 1) * 3.6f;
            if (lane == 2 && gates == 0) lateral = 0;
            return new Pose(pose.position + pose.rotation * new Vector3(lateral, .19f, 0), pose.rotation);
        }

        public Vector2 MapRadius => new(rule.radiusX, rule.radiusZ);

        public void SetVisible(bool visible) => track.gameObject.SetActive(visible);
        public void Destroy() => UnityEngine.Object.Destroy(track.gameObject);
    }
}
