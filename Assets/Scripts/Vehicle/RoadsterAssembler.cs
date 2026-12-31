using UnityEngine;

namespace Roadster
{
    public static class RoadsterAssembler
    {
        public static RoadVehicle Create(Transform parent, GameObject bodyModel, Shader shader, DriveInput input, Pose spawn)
        {
#if UNITY_STANDALONE_WIN
            var detailedBody = Resources.Load<GameObject>("PcVehicles/RoadsterBody");
            if (detailedBody) bodyModel = detailedBody;
#endif
            var root = new GameObject("Roadster prototype") { layer = 2 };
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            var visual = Object.Instantiate(bodyModel, root.transform, false);
            visual.name = "Blender coachwork";
            DressCoachwork(visual.transform, CoachworkMaterials(shader));

            var physics = root.AddComponent<Rigidbody>();
            physics.mass = 1275;
            physics.interpolation = RigidbodyInterpolation.Interpolate;
            physics.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            physics.linearDamping = .035f;
            physics.angularDamping = .52f;
            var shell = root.AddComponent<BoxCollider>();
            shell.center = new Vector3(0, .63f, 0);
            shell.size = new Vector3(1.76f, .61f, 3.9f);
            var roof = root.AddComponent<BoxCollider>();
            roof.center = new Vector3(0, 1.07f, .01f);
            roof.size = new Vector3(1.23f, .42f, 1.61f);

            var rubber = Paint(shader, "Tire rubber", "141C23", 0, .27f);
#if UNITY_STANDALONE_WIN
            PcSurfaceLibrary.EnhanceTire(rubber);
#endif
            var alloy = Paint(shader, "Machined alloy", "78858C", .58f, .53f);
            var carbon = Paint(shader, "Carbon trim", "202B32", .02f, .43f);
            var frontLamp = Paint(shader, "LED headlight", "CAEEFF", 0, .4f, new Color(.61f, 1.3f, 2f));
            var tail = Paint(shader, "Rear markers", "B92036", 0, .52f, new Color(.75f, .014f, .035f));
            var brake = Paint(shader, "Brake lights", "FFA394", 0, .52f, new Color(2.8f, .11f, .07f));

            var trim = new StageGeometry();
            trim.Box(new Vector3(0, .29f, 1.93f), new Vector3(1.57f, .10f, .42f), Quaternion.identity);
            trim.Box(new Vector3(0, .37f, -1.96f), new Vector3(1.66f, .16f, .29f), Quaternion.identity);
            trim.Create("Front splitter and rear diffuser", root.transform, carbon);
            var headlights = new StageGeometry();
            var taillights = new StageGeometry();
            for (int side = -1; side <= 1; side += 2)
            {
                headlights.Box(new Vector3(side * .647f, .622f, 2.079f),
                    new Vector3(.38f, .071f, .076f), Quaternion.Euler(0, side * 14, side * 8));
                taillights.Box(new Vector3(side * .45f, .698f, -2.109f),
                    new Vector3(.82f, .059f, .041f), Quaternion.Euler(0, side * -5, 0));
            }
            MeshRenderer[] rear = null;
#if UNITY_STANDALONE_WIN
            if (detailedBody)
            {
                var redLenses = new System.Collections.Generic.List<MeshRenderer>(2);
                int frontLenses = 0;
                foreach (MeshRenderer lens in visual.GetComponentsInChildren<MeshRenderer>())
                {
                    if (lens.name.StartsWith("Rear LED lens"))
                    {
                        lens.sharedMaterial = tail;
                        redLenses.Add(lens);
                    }
                    else if (lens.name.StartsWith("Front LED lens"))
                    {
                        lens.sharedMaterial = frontLamp;
                        frontLenses++;
                    }
                }
                if (redLenses.Count != 0) rear = redLenses.ToArray();
                if (frontLenses == 0) headlights.Create("Headlights", root.transform, frontLamp);
            }
            else
#endif
                headlights.Create("Headlights", root.transform, frontLamp);
            rear ??= new[] { taillights.Create("Tail and brake lights", root.transform, tail) };

            var wheels = new RoadVehicle.Wheel[4];
            for (int i = 0; i < wheels.Length; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                bool steers = i < 2;
                var attachment = new GameObject(steers ? "Front wheel" : "Rear wheel") { layer = 2 };
                attachment.transform.SetParent(root.transform, false);
                attachment.transform.localPosition = new Vector3(side * .9f, .37f, steers ? 1.32f : -1.29f);
                var contact = attachment.AddComponent<WheelCollider>();
                contact.radius = .36f;
                contact.mass = 23;
                contact.suspensionDistance = .24f;
                contact.forceAppPointDistance = .17f;
                contact.wheelDampingRate = .62f;
                contact.suspensionSpring = new JointSpring { spring = 35500, damper = 4800, targetPosition = .53f };
                contact.forwardFriction = TireFriction(1.34f);
                contact.sidewaysFriction = TireFriction(1.52f);
                if (i == 0) contact.ConfigureVehicleSubsteps(7, 4, 2);

                var wheelArt = new GameObject("Tire and alloy");
                wheelArt.transform.SetParent(root.transform, false);
                Tube("Tread", .249f, .36f, .127f, wheelArt.transform, rubber);
                Tube("Rim", .206f, .251f, .131f, wheelArt.transform, alloy);
                var spokes = new StageGeometry();
                for (int spoke = 0; spoke < 10; spoke++)
                {
                    var bearing = Quaternion.AngleAxis(spoke * 36, Vector3.right);
                    spokes.Box(bearing * (Vector3.up * .128f), new Vector3(.263f, .219f, .024f), bearing);
                }
                spokes.Box(Vector3.zero, new Vector3(.275f, .12f, .12f), Quaternion.identity);
                spokes.Create("Spokes", wheelArt.transform, alloy);
                wheels[i] = new RoadVehicle.Wheel
                {
                    collider = contact, visual = wheelArt.transform, steers = steers, handbrake = !steers
                };
            }
            var exhaust = new GameObject("Thruster exhaust").transform;
            exhaust.SetParent(root.transform, false);
            exhaust.localPosition = Vector3.up * .27f;
            var plume = new StageGeometry();
            for (int side = -1; side <= 1; side += 2)
            {
                plume.Cone(new Vector3(side * .52f, 0, -.88f), .17f, 1.15f, 8);
                plume.Cone(new Vector3(side * .52f, 0, .78f), .17f, 1.15f, 8);
            }
            exhaust.localRotation = Quaternion.Euler(180, 0, 0);
            plume.Create("Ion plumes", exhaust, Paint(shader, "Thruster exhaust", "59DDFF", 0, 0,
                new Color(.1f, 1.45f, 2.8f)), shadows: false);
            var flight = root.AddComponent<FlightRig>();
            flight.Configure(input, exhaust);
            var controller = root.AddComponent<RoadVehicle>();
            controller.Configure(input, wheels, rear, tail, brake, flight);
            var cabin = new GameObject("Cockpit").transform;
            cabin.SetParent(root.transform, false);
            var dash = new StageGeometry();
            dash.Box(new Vector3(0, .96f, .81f), new Vector3(1.25f, .18f, .32f), Quaternion.identity);
            dash.Box(new Vector3(0, .78f, .24f), new Vector3(.22f, .22f, .78f), Quaternion.identity);
            dash.Create("Dashboard and console", cabin, carbon, shadows: false);
            var instrument = new StageGeometry();
            instrument.Box(new Vector3(0, 1.02f, .64f), new Vector3(.29f, .12f, .012f), Quaternion.identity);
            instrument.Create("Instrument display", cabin, Paint(shader, "Backlit display", "255D6C", 0, .35f,
                new Color(.09f, .36f, .48f)), shadows: false);
            var column = new GameObject("Steering wheel").transform;
            column.SetParent(cabin, false);
            column.localPosition = new Vector3(-.27f, .985f, .52f);
            var rim = new GameObject("Steering rim").transform;
            rim.SetParent(column, false);
            rim.localRotation = Quaternion.Euler(0, 90, 0);
            Tube("Grip", .144f, .172f, .022f, rim, rubber);
            var hub = new StageGeometry();
            hub.Box(Vector3.zero, new Vector3(.28f, .025f, .046f), Quaternion.identity);
            hub.Box(Vector3.zero, new Vector3(.093f, .078f, .06f), Quaternion.identity);
            hub.Create("Steering hub", column, alloy, shadows: false);
            controller.ConfigureCockpit(cabin, column);
            return controller;
        }

        public static bool IsPaintable(Renderer renderer) =>
            renderer.name.StartsWith("Silver body", System.StringComparison.OrdinalIgnoreCase);

        public static Material[] CoachworkMaterials(Shader shader)
        {
            var finishes = new[]
            {
                Paint(shader, "Glacier silver", "AEBFC8", .40f, .68f),
                Paint(shader, "Carbon composite", "17212C", .17f, .54f),
                Paint(shader, "Machined insert", "485660", .72f, .68f),
                Paint(shader, "Tinted glass", "183B50", .32f, .84f)
            };
#if UNITY_STANDALONE_WIN
            PcSurfaceLibrary.EnhanceCoachwork(finishes);
#endif
            return finishes;
        }

        public static void DressCoachwork(Transform visual, Material[] materials)
        {
            foreach (var part in visual.GetComponentsInChildren<Renderer>())
            {
                string name = part.name;
#if UNITY_STANDALONE_WIN
                if (name.StartsWith("Rear LED lens") || name.StartsWith("Front LED lens")) continue;
#endif
                int finish = IsPaintable(part) ? 0 : name.StartsWith("Carbon") ? 1 : name.StartsWith("Machined") ? 2 : 3;
                part.sharedMaterial = materials[finish];
            }
        }

        static WheelFrictionCurve TireFriction(float stiffness) => new()
        {
            extremumSlip = .29f,
            extremumValue = 1,
            asymptoteSlip = .65f,
            asymptoteValue = .65f,
            stiffness = stiffness
        };

        static Material Paint(Shader shader, string name, string color, float metallic, float smoothness,
            Color emission = default)
        {
            ColorUtility.TryParseHtmlString("#" + color, out Color tint);
            var material = new Material(shader) { name = name, color = tint };
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (emission.maxColorComponent > 0)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", emission);
            }
            return material;
        }

        static void Tube(string name, float inner, float outer, float halfWidth, Transform parent, Material mat)
        {
#if UNITY_STANDALONE_WIN
            if (name == "Tread")
            {
                PcTireVisual.Create(parent, mat, inner, outer, halfWidth);
                return;
            }
#endif
            var mesh = new StageGeometry();
            AddWheelRing(mesh, Vector3.zero, inner, outer, halfWidth);
            mesh.Create(name, parent, mat);
        }

        internal static void AddWheelRing(StageGeometry mesh, Vector3 center, float inner, float outer, float halfWidth)
        {
            const int sides = 28;
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Quaternion.AngleAxis(360f * i / sides, Vector3.right) * Vector3.up;
                Vector3 b = Quaternion.AngleAxis(360f * (i + 1) / sides, Vector3.right) * Vector3.up;
                Vector3 left = center + Vector3.left * halfWidth;
                Vector3 right = center + Vector3.right * halfWidth;
#if UNITY_STANDALONE_WIN
                float first = i / (float)sides, next = (i + 1) / (float)sides;
                mesh.TexturedQuad(left + a * outer, left + b * outer, right + b * outer, right + a * outer,
                    new Vector2(0, first), new Vector2(0, next), new Vector2(1, next), new Vector2(1, first));
                mesh.TexturedQuad(right + a * outer, right + b * outer, right + b * inner, right + a * inner,
                    new Vector2(.4f, first), new Vector2(.4f, next), new Vector2(.6f, next), new Vector2(.6f, first));
                mesh.TexturedQuad(left + b * outer, left + a * outer, left + a * inner, left + b * inner,
                    new Vector2(.4f, next), new Vector2(.4f, first), new Vector2(.6f, first), new Vector2(.6f, next));
#else
                mesh.Quad(left + a * outer, left + b * outer, right + b * outer, right + a * outer);
                mesh.Quad(right + a * outer, right + b * outer, right + b * inner, right + a * inner);
                mesh.Quad(left + b * outer, left + a * outer, left + a * inner, left + b * inner);
#endif
            }
        }
    }
}

