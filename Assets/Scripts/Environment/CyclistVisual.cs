using UnityEngine;

namespace Roadster
{
    sealed class CyclistVisual
    {
        const float WheelRadius = .335f;
        const float CrankRadius = .126f;
        readonly Transform root, front, rear, crank;
        readonly Transform[] pedals = new Transform[2];
        readonly Limb[] arms = new Limb[2], legs = new Limb[2];
        readonly Vector3 handle = new(.27f, .99f, .47f);

        readonly struct Limb
        {
            readonly Transform start, middle, end;
            readonly float upper, lower;
            readonly Quaternion startRest, middleRest;

            public Limb(Transform start, Transform middle, Transform end)
            {
                this.start = start;
                this.middle = middle;
                this.end = end;
                upper = start && middle ? Vector3.Distance(start.position, middle.position) : 0;
                lower = middle && end ? Vector3.Distance(middle.position, end.position) : 0;
                startRest = start ? start.localRotation : Quaternion.identity;
                middleRest = middle ? middle.localRotation : Quaternion.identity;
            }

            public void Aim(Vector3 target, Vector3 bend)
            {
                if (upper < .01f || lower < .01f) return;
                start.localRotation = startRest;
                middle.localRotation = middleRest;
                Vector3 delta = target - start.position;
                if (delta.sqrMagnitude < .001f) return;
                Vector3 line = delta.normalized;
                Vector3 knee = Vector3.ProjectOnPlane(bend, line).normalized;
                float length = Mathf.Clamp(delta.magnitude, Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
                float along = (upper * upper + length * length - lower * lower) / (2 * length);
                float height = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
                Vector3 joint = start.position + line * along + knee * height;
                start.rotation = Quaternion.FromToRotation(middle.position - start.position, joint - start.position) * start.rotation;
                Vector3 goal = start.position + line * length;
                middle.rotation = Quaternion.FromToRotation(end.position - middle.position, goal - middle.position) * middle.rotation;
            }
        }

        public CyclistVisual(Transform root, GameObject riderModel, Material paint, Material steel, Material rubber)
        {
            this.root = root;
            front = Wheel(root, .58f, steel, rubber);
            rear = Wheel(root, -.58f, steel, rubber);
            var frame = new StageGeometry();
            var trim = new StageGeometry();
            Vector3 bottom = new(0, .42f, 0), seat = new(0, .94f, -.19f), head = new(0, .87f, .43f);
            Beam(frame, bottom, seat, .045f);
            Beam(frame, seat, head, .04f);
            Beam(frame, head, bottom, .058f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 back = new(side * .042f, WheelRadius, -.58f);
                Beam(frame, back, seat, .028f);
                Beam(frame, back, bottom, .028f);
                Beam(trim, new Vector3(side * .035f, WheelRadius, .58f), head, .027f);
            }
            Beam(trim, head, new Vector3(0, handle.y, handle.z), .034f);
            Beam(trim, new(-handle.x, handle.y, handle.z), handle, .038f);
            trim.Box(seat, new Vector3(.15f, .075f, .23f), Quaternion.identity);
            frame.Create("Bicycle frame", root, paint, shadows: false);
            trim.Create("Fork, saddle and handlebar", root, rubber, shadows: false);
            crank = Child("Pedal crank", root, bottom);
            var crankArt = new StageGeometry();
            Beam(crankArt, new(-.13f, -CrankRadius, 0), new(.13f, CrankRadius, 0), .025f);
            crankArt.Create("Crank arms", crank, steel, shadows: false);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                pedals[i] = Child("Pedal", crank, new(side * .13f, side * CrankRadius, 0));
                var platform = new StageGeometry();
                platform.Box(Vector3.zero, new Vector3(.11f, .025f, .083f), Quaternion.identity);
                platform.Create("Pedal platform", pedals[i], rubber, shadows: false);
            }

            var rider = Object.Instantiate(riderModel, root, false);
            rider.name = "Rigged rider";
            rider.GetComponent<Animator>().enabled = false;
            foreach (LODGroup lod in rider.GetComponentsInChildren<LODGroup>())
                lod.enabled = false;
            foreach (var renderer in rider.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.enabled = renderer.name.Contains("_LOD1");
                if (!renderer.enabled) continue;
                Bounds bounds = renderer.localBounds;
                bounds.Expand(.7f);
                renderer.localBounds = bounds;
                renderer.updateWhenOffscreen = true;
            }
            var bones = rider.GetComponentsInChildren<Transform>();
            Transform Find(string name) => System.Array.Find(bones,
                bone => bone.name.EndsWith(name, System.StringComparison.OrdinalIgnoreCase));
            Transform hips = Find("Hips"), spine = Find("Spine");
            if (!hips || !spine) return;
            rider.transform.localPosition += seat + Vector3.up * .105f - root.InverseTransformPoint(hips.position);
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "Left" : "Right";
                arms[i] = new Limb(Find(side + "Arm"), Find(side + "ForeArm"), Find(side + "Hand"));
                legs[i] = new Limb(Find(side + "UpLeg"), Find(side + "Leg"), Find(side + "Foot"));
            }
            spine.rotation = Quaternion.AngleAxis(28, root.right) * spine.rotation;
        }

        public void Animate(float distance)
        {
            Quaternion rolling = Quaternion.Euler(distance / WheelRadius * Mathf.Rad2Deg, 0, 0);
            front.localRotation = rear.localRotation = rolling;
            crank.localRotation = Quaternion.Euler(distance * 2.3f * Mathf.Rad2Deg, 0, 0);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                pedals[i].rotation = root.rotation;
                arms[i].Aim(root.TransformPoint(new Vector3(side * handle.x, handle.y, handle.z)),
                    root.TransformDirection(new Vector3(side * .25f, -.8f, -.45f)));
                legs[i].Aim(pedals[i].position + root.up * .05f, root.forward);
            }
        }

        static Transform Wheel(Transform root, float z, Material steel, Material rubber)
        {
            Transform result = Child("Rolling wheel", root, new Vector3(0, WheelRadius, z));
            var tire = new StageGeometry();
            var metal = new StageGeometry();
            const int segments = 24;
            for (int i = 0; i < segments; i++)
            {
                float a = i * 360f / segments, b = (i + 1) * 360f / segments;
                Vector3 first = Quaternion.Euler(a, 0, 0) * Vector3.up, last = Quaternion.Euler(b, 0, 0) * Vector3.up;
                CutRing(tire, first, last, WheelRadius, .297f, .025f);
                CutRing(metal, first, last, .299f, .284f, .016f);
                if (i % 2 == 0) Beam(metal, Vector3.zero, first * .29f, .008f);
            }
            tire.Create("Rounded bicycle tire", result, rubber, shadows: false);
            metal.Create("Rim and spokes", result, steel, shadows: false);
            return result;
        }

        static void CutRing(StageGeometry mesh, Vector3 a, Vector3 b, float outer, float inner, float halfWidth)
        {
            Vector3 x = Vector3.right * halfWidth;
            mesh.Quad(a * outer + x, b * outer + x, b * outer - x, a * outer - x);
            mesh.Quad(a * inner + x, b * inner + x, b * outer + x, a * outer + x);
            mesh.Quad(b * inner - x, a * inner - x, a * outer - x, b * outer - x);
            mesh.Quad(a * inner - x, b * inner - x, b * inner + x, a * inner + x);
        }

        static Transform Child(string name, Transform parent, Vector3 at)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = at;
            return child;
        }

        static void Beam(StageGeometry mesh, Vector3 from, Vector3 to, float width) =>
            mesh.Box((from + to) * .5f, new Vector3(width, width, Vector3.Distance(from, to)),
                Quaternion.LookRotation(to - from));
    }
}
