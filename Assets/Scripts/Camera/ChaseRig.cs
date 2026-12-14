using UnityEngine;

namespace Roadster
{
    [RequireComponent(typeof(Camera))]
    public sealed class ChaseRig : MonoBehaviour
    {
        [SerializeField] float chaseDistance = 6.7f;
        [SerializeField] float chaseHeight = 2.7f;
        [SerializeField] float positionDamping = 7;
        [SerializeField] float rotationDamping = 8;
        [SerializeField] float obstacleRadius = .24f;
        [SerializeField] RoadVehicle car;
        Camera view;
        int perspective;
        public string ViewName => perspective == 0 ? "CHASE" : "BONNET";

        public void Configure(RoadVehicle vehicle) => car = vehicle;
        public void Cycle() => perspective = (perspective + 1) % 2;

        void Awake() => view = GetComponent<Camera>();

        public void Snap()
        {
            Pose pose = GetPose();
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }

        void LateUpdate()
        {
            Pose pose = GetPose();
            float dt = Time.unscaledDeltaTime;
            transform.position = Vector3.Lerp(transform.position, pose.position, 1 - Mathf.Exp(-positionDamping * dt));
            transform.rotation = Quaternion.Slerp(transform.rotation, pose.rotation, 1 - Mathf.Exp(-rotationDamping * dt));
            float targetFov = Mathf.Lerp(perspective == 0 ? 58 : 63, 74, Mathf.Clamp01(car.SpeedKph / 180));
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, targetFov, 1 - Mathf.Exp(-3 * dt));
        }

        Pose GetPose()
        {
            Transform target = car.transform;
            if (perspective == 1)
                return new Pose(target.TransformPoint(0, 1.27f, .78f), target.rotation);

            Vector3 focus = target.TransformPoint(0, 1.0f, 1.55f);
            Vector3 position = target.TransformPoint(0, chaseHeight, -chaseDistance);
            Vector3 offset = position - focus;
            if (Physics.SphereCast(focus, obstacleRadius, offset.normalized, out RaycastHit hit,
                    offset.magnitude, 1 << 0, QueryTriggerInteraction.Ignore))
                position = focus + offset.normalized * Mathf.Max(.35f, hit.distance - .12f);
            return new Pose(position, Quaternion.LookRotation(focus - position, Vector3.up));
        }
    }
}

