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
        public bool Preview { get; set; }
        public string ViewName => perspective == 0 ? "CHASE" : perspective == 1 ? "BONNET" : "COCKPIT";

        public void Configure(RoadVehicle vehicle) => car = vehicle;
        public void Cycle()
        {
            perspective = (perspective + 1) % 3;
            Snap();
        }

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
            bool mounted = !Preview && perspective != 0;
            car.ShowCockpit(mounted && perspective == 2);
            view.nearClipPlane = mounted ? .045f : .15f;
            if (mounted) transform.SetPositionAndRotation(pose.position, pose.rotation);
            else
            {
                transform.position = Vector3.Lerp(transform.position, pose.position, 1 - Mathf.Exp(-positionDamping * dt));
                transform.rotation = Quaternion.Slerp(transform.rotation, pose.rotation, 1 - Mathf.Exp(-rotationDamping * dt));
            }
            float targetFov = Preview ? 50 : Mathf.Lerp(perspective == 0 ? 58 : 63, 74, Mathf.Clamp01(car.SpeedKph / 180));
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, targetFov, 1 - Mathf.Exp(-3 * dt));
        }

        Pose GetPose()
        {
            Transform target = car.transform;
            if (!Preview && perspective == 1)
                return new Pose(target.TransformPoint(0, 1.27f, .78f), target.rotation);
            if (!Preview && perspective == 2)
                return new Pose(target.TransformPoint(-.27f, 1.19f, .08f), target.rotation * Quaternion.Euler(4, 0, 0));

            Vector3 focus = target.TransformPoint(0, 1.0f, Preview ? 0 : 1.55f);
            Vector3 position;
            if (Preview)
            {
                float angle = 151 + 17 * Mathf.Sin(Time.unscaledTime * .18f);
                Vector3 offsetFromCar = Quaternion.Euler(0, angle, 0) * Vector3.forward * 6.1f;
                position = target.TransformPoint(offsetFromCar + Vector3.up * 1.83f);
            }
            else position = target.TransformPoint(0, chaseHeight, -chaseDistance);
            Vector3 offset = position - focus;
            if (Physics.SphereCast(focus, obstacleRadius, offset.normalized, out RaycastHit hit,
                    offset.magnitude, 1 << 0, QueryTriggerInteraction.Ignore))
                position = focus + offset.normalized * Mathf.Max(.35f, hit.distance - .12f);
            if (Preview) focus -= Vector3.Cross(Vector3.up, focus - position).normalized * 2.15f;
            return new Pose(position, Quaternion.LookRotation(focus - position, Vector3.up));
        }
    }
}

