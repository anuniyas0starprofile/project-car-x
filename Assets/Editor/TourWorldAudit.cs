using Roadster;
using UnityEditor;
using UnityEngine;

namespace RoadsterEditor
{
    public static class TourWorldAudit
    {
        [MenuItem("Roadster/Audit Swiss Road Collisions", priority = 11)]
        public static void Run()
        {
            var root = new GameObject("Temporary Swiss world audit");
            try
            {
                var network = new AlpineNetwork();
                new SwissLandscape(network, root.transform, Shader.Find("Universal Render Pipeline/Lit")).Generate();
                Physics.SyncTransforms();
                int probes = 0, failures = 0, junctionFailures = 0;
                float worst = 0;
                foreach (AlpineRoute road in network.Roads)
                {
                    int misses = 0;
                    for (int i = 0; i < road.SegmentCount; i++)
                    {
                        Vector3 center = Vector3.Lerp(road.Center[i], road.Center[i + 1], .5f);
                        Vector3 shoulder = Vector3.Lerp(road.Shoulder[i], road.Shoulder[i + 1], .5f);
                        foreach (float lateral in LaneSamples)
                        {
                            probes++;
                            Vector3 sample = center + shoulder * lateral;
                            if (Pavement(sample, out RaycastHit hit))
                            {
                                worst = Mathf.Max(worst, Mathf.Abs(hit.point.y - sample.y));
                                continue;
                            }
                            misses++;
                            if (failures + misses <= 20)
                                Debug.LogWarning($"{road.Name} segment {i}, offset {lateral:F1}, at {sample}: " +
                                    (hit.collider ? $"{hit.collider.name} at {hit.point}" : "no collider"));
                        }
                    }
                    failures += misses;
                    if (misses > 0) Debug.LogWarning($"{road.Name} has {misses} failed pavement samples.");
                }
                foreach (Vector3 junction in network.Junctions)
                {
                    if (Pavement(junction, out _)) continue;
                    junctionFailures++;
                    Debug.LogWarning($"Junction centre at {junction} is missing asphalt collision.");
                }
                int pineGroves = 0, unprotectedPines = 0;
                foreach (MeshRenderer renderer in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if (renderer.name != "Pine trunks") continue;
                    pineGroves++;
                    if (!renderer.GetComponent<Collider>()) unprotectedPines++;
                }
                Debug.Log($"Swiss audit: {network.Roads.Length} roads over {network.Length:F1} m. " +
                    $"{probes - failures}/{probes} pavement samples, {network.Junctions.Length - junctionFailures}/" +
                    $"{network.Junctions.Length} junction centres, worst passing surface offset {worst:F3} m. " +
                    $"{unprotectedPines}/{pineGroves} pine-grove trunk meshes have no collider.");
                if (failures > 0 || junctionFailures > 0 || unprotectedPines > 0)
                    throw new System.InvalidOperationException("A road surface or pine collision probe failed.");
            }
            finally { Object.DestroyImmediate(root); }
        }

        public static void AuditAndBuildWeb()
        {
            Run();
            ValidateVehicleContact();
            PrototypeBuild.BuildWeb();
        }

        static void ValidateVehicleContact()
        {
            var root = new GameObject("Temporary vehicle contact audit");
            SimulationMode previous = Physics.simulationMode;
            try
            {
                Vector3 origin = new(10000, 100, 10000);
                var obstacle = new GameObject("Parked traffic probe").transform;
                obstacle.SetParent(root.transform);
                obstacle.position = origin;
                var contact = new TrafficContact(obstacle, 1.8f, 1.25f, 4.2f);
                var vehicle = new GameObject("Roadster contact probe") { layer = 2 };
                vehicle.transform.SetParent(root.transform);
                vehicle.transform.position = origin + Vector3.back * 10 + Vector3.up * .8f;
                vehicle.AddComponent<BoxCollider>().size = new Vector3(1.76f, .61f, 3.9f);
                var body = vehicle.AddComponent<Rigidbody>();
                body.mass = 1275;
                body.useGravity = false;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                body.linearVelocity = Vector3.forward * 25;
                Physics.simulationMode = SimulationMode.Script;
                contact.Move(new Pose(origin, Quaternion.identity), body.position);
                Physics.SyncTransforms();
                for (int i = 0; i < 30; i++) Physics.Simulate(.02f);
                if (body.position.z > origin.z - 3.6f || body.linearVelocity.z > 3f)
                    throw new System.InvalidOperationException("The moving Roadster passed through a traffic collider.");
                Debug.Log($"Vehicle contact audit stopped a 90 km/h test car, {origin.z - body.position.z:F2} m from the obstacle centre.");
            }
            finally
            {
                Physics.simulationMode = previous;
                Object.DestroyImmediate(root);
            }
        }

        static readonly float[] LaneSamples = { -4.2f, -2.1f, 0, 2.1f, 4.2f };

        [MenuItem("Roadster/Audit Race Starting Grids", priority = 12)]
        public static void RunRaceGrids()
        {
            string[] routes = { "ridge", "sprint", "mountain", "jump", "flight" };
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (string route in routes)
            for (int start = 0; start < 2; start++)
            {
                var root = new GameObject("Temporary race grid audit");
                try
                {
                    var track = new InvitationTrack(root.transform, shader, route, start);
                    Physics.SyncTransforms();
                    var grid = new Vector3[12];
                    for (int lane = 0; lane < grid.Length; lane++)
                    {
                        grid[lane] = track.Spawn(lane, 0).position;
                        if (!Physics.Raycast(grid[lane] + Vector3.up * .15f, Vector3.down, out RaycastHit hit,
                                .6f, 1, QueryTriggerInteraction.Ignore) || hit.collider.name != "Circuit asphalt")
                            throw new System.InvalidOperationException($"{route}/{start}, grid slot {lane + 1} has no starting pavement.");
                        for (int other = 0; other < lane; other++)
                            if (Vector3.Distance(grid[lane], grid[other]) < 2.15f)
                                throw new System.InvalidOperationException($"{route}/{start} has overlapping starting slots.");
                    }
                }
                finally { Object.DestroyImmediate(root); }
            }
            Debug.Log("Validated 120 starting slots on five race courses and both starting grids.");
        }

        static bool Pavement(Vector3 point, out RaycastHit hit)
        {
            return Physics.Raycast(point + Vector3.up * 1.3f, Vector3.down, out hit, 2.5f, 1, QueryTriggerInteraction.Ignore) &&
                hit.collider.name == "Driveable asphalt" && Mathf.Abs(hit.point.y - point.y) <= .18f;
        }
    }
}
