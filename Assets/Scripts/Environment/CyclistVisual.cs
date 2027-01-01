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
#if UNITY_STANDALONE_WIN
        readonly Transform steer;
        readonly Vector3 steerOrigin;
        float cadence, previousDistance, previousSpeed, nextRigUpdate;
        bool setDistance;
        public int PoseUpdates { get; private set; }
#endif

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
#if UNITY_STANDALONE_WIN
            root = Child("Banking bicycle and rider", root, Vector3.zero);
#endif
            this.root = root;
            front = Wheel(root, .58f, steel, rubber);
            rear = Wheel(root, -.58f, steel, rubber);
            var frame = new StageGeometry();
            var trim = new StageGeometry();
            Vector3 bottom = new(0, .42f, 0), seat = new(0, .94f, -.19f), head = new(0, .87f, .43f);
#if UNITY_STANDALONE_WIN
            var controls = new StageGeometry();
            steerOrigin = head;
            steer = Child("Steering fork and bars", root, head);
            front.SetParent(steer, true);
#else
            StageGeometry controls = trim;
#endif
            Beam(frame, bottom, seat, .045f);
            Beam(frame, seat, head, .04f);
            Beam(frame, head, bottom, .058f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 back = new(side * .042f, WheelRadius, -.58f);
                Beam(frame, back, seat, .028f);
                Beam(frame, back, bottom, .028f);
#if UNITY_STANDALONE_WIN
                Beam(controls, new Vector3(side * .035f, WheelRadius, .58f) - head, Vector3.zero, .027f);
#else
                Beam(controls, new Vector3(side * .035f, WheelRadius, .58f), head, .027f);
#endif
            }
#if UNITY_STANDALONE_WIN
            Beam(controls, Vector3.zero, new Vector3(0, handle.y, handle.z) - head, .034f);
            Beam(controls, new Vector3(-handle.x, handle.y, handle.z) - head, handle - head, .038f);
            controls.Create("Round fork, stem and handlebars", steer, steel, shadows: false);
            var drivetrain = new StageGeometry();
            Beam(drivetrain, new Vector3(.075f, bottom.y + .057f, .006f),
                new Vector3(.075f, WheelRadius + .032f, -.58f), .014f);
            Beam(drivetrain, new Vector3(.075f, bottom.y - .057f, .006f),
                new Vector3(.075f, WheelRadius - .032f, -.58f), .014f);
            drivetrain.Create("Bicycle chain", root, rubber, shadows: false);
#else
            Beam(controls, head, new Vector3(0, handle.y, handle.z), .034f);
            Beam(controls, new(-handle.x, handle.y, handle.z), handle, .038f);
#endif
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
#if UNITY_STANDALONE_WIN
            var levels = new[] { new System.Collections.Generic.List<Renderer>(),
                new System.Collections.Generic.List<Renderer>(), new System.Collections.Generic.List<Renderer>() };
#endif
            foreach (var renderer in rider.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
#if UNITY_STANDALONE_WIN
                levels[renderer.name.Contains("_LOD2") ? 2 : renderer.name.Contains("_LOD1") ? 1 : 0].Add(renderer);
                renderer.enabled = true;
#else
                renderer.enabled = renderer.name.Contains("_LOD1");
                if (!renderer.enabled) continue;
#endif
                Bounds bounds = renderer.localBounds;
                bounds.Expand(.7f);
                renderer.localBounds = bounds;
#if UNITY_STANDALONE_WIN
                renderer.updateWhenOffscreen = false;
#else
                renderer.updateWhenOffscreen = true;
#endif
            }
#if UNITY_STANDALONE_WIN
            var detail = rider.GetComponent<LODGroup>();
            if (!detail) detail = rider.AddComponent<LODGroup>();
            detail.SetLODs(new[] { new LOD(.095f, levels[0].ToArray()), new LOD(.042f, levels[1].ToArray()),
                new LOD(.016f, levels[2].ToArray()) });
            detail.localReferencePoint = Vector3.up * 1.15f;
            detail.size = 1.65f;
            detail.enabled = true;
#endif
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
#if UNITY_STANDALONE_WIN
            Transform skull = Find("Head");
            if (skull) AddHelmet(skull, root, paint);
#endif
        }

        public void Animate(float distance)
        {
            Quaternion rolling = Quaternion.Euler(distance / WheelRadius * Mathf.Rad2Deg, 0, 0);
            front.localRotation = rear.localRotation = rolling;
            crank.localRotation = Quaternion.Euler(distance * 2.3f * Mathf.Rad2Deg, 0, 0);
            SolveLimbs();
        }

#if UNITY_STANDALONE_WIN
        public void AnimateStreet(float distance, float speed, float turnSpeed, float viewDistanceSquared)
        {
            float dt = Mathf.Max(.0001f, Time.deltaTime);
            float acceleration = (speed - previousSpeed) / dt;
            float bank = Mathf.Clamp(-Mathf.Atan(speed * turnSpeed * Mathf.Deg2Rad / 9.81f) * Mathf.Rad2Deg, -17, 17);
            float steerAngle = Mathf.Clamp(turnSpeed * (speed < 2 ? .37f : .15f), -27, 27);
            root.localRotation = Quaternion.Slerp(root.localRotation, Quaternion.Euler(
                Mathf.Clamp(-acceleration * .20f, -3, 3), 0, bank), Mathf.Min(1, dt * 7));
            steer.localRotation = Quaternion.Slerp(steer.localRotation, Quaternion.Euler(0, steerAngle, 0), Mathf.Min(1, dt * 11));
            Quaternion rolling = Quaternion.Euler(distance / WheelRadius * Mathf.Rad2Deg, 0, 0);
            front.localRotation = rear.localRotation = rolling;
            if (setDistance && speed > .52f && acceleration > -.8f)
                cadence = Mathf.Repeat(cadence + Mathf.Clamp(distance - previousDistance, 0, .7f) * 1.63f * Mathf.Rad2Deg, 360);
            crank.localRotation = Quaternion.Euler(cadence, 0, 0);
            previousDistance = distance;
            previousSpeed = speed;
            setDistance = true;
            if (Time.time < nextRigUpdate) return;
            nextRigUpdate = Time.time + (viewDistanceSquared < 32 * 32 ? 0 : viewDistanceSquared < 58 * 58 ? .040f : .12f);
            SolveLimbs();
            PoseUpdates++;
        }

        static void AddHelmet(Transform skull, Transform bike, Material paint)
        {
            var shell = new StageGeometry();
            const int slices = 16, layers = 6;
            Vector3 Vertex(float angle, float height) => new(Mathf.Cos(angle) * (.115f * Mathf.Cos(height)),
                Mathf.Sin(height) * .102f, Mathf.Sin(angle) * (.149f * Mathf.Cos(height)));
            for (int ring = 0; ring < layers; ring++)
            for (int edge = 0; edge < slices; edge++)
            {
                float a = edge * (2 * Mathf.PI / slices), b = (edge + 1) * (2 * Mathf.PI / slices);
                float h0 = ring * (1.54f / layers), h1 = (ring + 1) * (1.54f / layers);
                shell.Quad(Vertex(a, h0), Vertex(a, h1), Vertex(b, h1), Vertex(b, h0));
            }
            var helmet = new GameObject("Cycling helmet").transform;
            helmet.SetPositionAndRotation(skull.position + bike.up * .103f - bike.forward * .012f, bike.rotation);
            helmet.SetParent(skull, true);
            shell.Create("Rounded helmet shell", helmet, paint, shadows: false);
        }
#endif

        void SolveLimbs()
        {
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                pedals[i].rotation = root.rotation;
                Vector3 grip = new(side * handle.x, handle.y, handle.z);
#if UNITY_STANDALONE_WIN
                grip = steer.TransformPoint(grip - steerOrigin);
#else
                grip = root.TransformPoint(grip);
#endif
                arms[i].Aim(grip,
                    root.TransformDirection(new Vector3(side * .25f, -.8f, -.45f)));
                legs[i].Aim(pedals[i].position + root.up * .05f, root.forward);
            }
        }

        static Transform Wheel(Transform root, float z, Material steel, Material rubber)
        {
            Transform result = Child("Rolling wheel", root, new Vector3(0, WheelRadius, z));
            var tire = new StageGeometry();
            var metal = new StageGeometry();
#if UNITY_STANDALONE_WIN
            const int segments = 40;
#else
            const int segments = 24;
#endif
            for (int i = 0; i < segments; i++)
            {
                float a = i * 360f / segments, b = (i + 1) * 360f / segments;
                Vector3 first = Quaternion.Euler(a, 0, 0) * Vector3.up, last = Quaternion.Euler(b, 0, 0) * Vector3.up;
                CutRing(tire, first, last, WheelRadius, .297f, .025f);
                CutRing(metal, first, last, .299f, .284f, .016f);
                if (i % 2 == 0) Beam(metal, Vector3.zero, first * .29f, .008f);
            }
#if UNITY_STANDALONE_WIN
            Beam(metal, Vector3.left * .045f, Vector3.right * .045f, .096f);
#endif
            tire.Create("Rounded bicycle tire", result, rubber, shadows: false);
            metal.Create("Rim and spokes", result, steel, shadows: false);
            return result;
        }

        static void CutRing(StageGeometry mesh, Vector3 a, Vector3 b, float outer, float inner, float halfWidth)
        {
            Vector3 x = Vector3.right * halfWidth;
            Face(a * outer + x, b * outer + x, b * outer - x, a * outer - x);
            Face(a * inner + x, b * inner + x, b * outer + x, a * outer + x);
            Face(b * inner - x, a * inner - x, a * outer - x, b * outer - x);
            Face(a * inner - x, b * inner - x, b * inner + x, a * inner + x);

            void Face(Vector3 first, Vector3 second, Vector3 third, Vector3 fourth)
            {
#if UNITY_STANDALONE_WIN
                mesh.Quad(fourth, third, second, first);
#else
                mesh.Quad(first, second, third, fourth);
#endif
            }
        }

        static Transform Child(string name, Transform parent, Vector3 at)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = at;
            return child;
        }

        static void Beam(StageGeometry mesh, Vector3 from, Vector3 to, float width)
        {
            Quaternion angle = Quaternion.LookRotation(to - from);
#if UNITY_STANDALONE_WIN
            int sides = width < .018f ? 4 : 8;
            for (int i = 0; i < sides; i++)
            {
                float a = i * (2 * Mathf.PI / sides), b = (i + 1) * (2 * Mathf.PI / sides);
                Vector3 first = angle * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * (width * .5f);
                Vector3 second = angle * new Vector3(Mathf.Cos(b), Mathf.Sin(b), 0) * (width * .5f);
                mesh.Quad(from + first, from + second, to + second, to + first);
            }
#else
            mesh.Box((from + to) * .5f, new Vector3(width, width, Vector3.Distance(from, to)), angle);
#endif
        }
    }
}
