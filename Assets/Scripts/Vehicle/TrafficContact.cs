using UnityEngine;

namespace Roadster
{
    public sealed class TrafficContact
    {
        public const int Layer = 6;
        readonly Rigidbody body;
        readonly BoxCollider shape;
        readonly float activationClearance;

        public TrafficContact(Transform root, float width, float height, float length)
        {
            root.gameObject.layer = Layer;
            shape = root.gameObject.AddComponent<BoxCollider>();
            shape.size = new Vector3(width, height, length);
            shape.center = Vector3.up * (.23f + height * .5f);
            shape.enabled = false;
            activationClearance = length * .5f + 2.95f;

            body = root.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        public void Move(Pose target, Vector3 player, bool reset = false)
        {
            float distance = (target.position - player).sqrMagnitude;
            bool teleported = reset || (body.position - target.position).sqrMagnitude > 64;
            if (teleported || distance > 70 * 70)
            {
                shape.enabled = false;
                body.position = target.position;
                body.rotation = target.rotation;
                return;
            }
            if (!shape.enabled && distance > activationClearance * activationClearance)
                shape.enabled = true;
            body.MovePosition(target.position);
            body.MoveRotation(target.rotation);
        }
    }
}
