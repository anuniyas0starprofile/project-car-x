using System;
using UnityEngine;

namespace Roadster
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class RoadVehicle : MonoBehaviour
    {
        [Serializable]
        public struct Wheel
        {
            public WheelCollider collider;
            public Transform visual;
            public bool steers;
        }

        [SerializeField] DriveInput input;
        [SerializeField] Wheel[] wheels;
        [SerializeField] Renderer[] brakeLights;
        [SerializeField] Material tail, braking;
        [SerializeField] Vector3 centerOfMass = new(0, .34f, 0);
        [SerializeField] float driveTorque = 535;
        [SerializeField] float brakeTorque = 2350;
        [SerializeField] float maximumSpeedKph = 186;
        [SerializeField] float reverseLimitKph = 32;
        [SerializeField] float steeringDegrees = 33;
        [SerializeField] float highSpeedSteering = 9;
        [SerializeField] float steeringResponse = 105;
        [SerializeField] float downforce = 8;
        [SerializeField] float batteryCapacityKWh = 80;
        [SerializeField] float driveEfficiency = .85f;

        Rigidbody body;
        float steering, usedKWh;
        bool brakeActive;
        public float SpeedKph => body ? body.linearVelocity.magnitude * 3.6f : 0;
        public float MotorLoad { get; private set; }
        public float Battery => Mathf.Clamp01(1 - usedKWh / batteryCapacityKWh);
        public bool Reversing => body && Vector3.Dot(transform.forward, body.linearVelocity) < -.65f;

        FlightRig flight;

        public void Configure(DriveInput controls, Wheel[] axles, Renderer[] lamps, Material dim, Material bright, FlightRig flightRig)
        {
            input = controls;
            wheels = axles;
            brakeLights = lamps;
            tail = dim;
            braking = bright;
            flight = flightRig;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.centerOfMass = centerOfMass;
        }

        void FixedUpdate()
        {
            int grounded = 0;
            foreach (Wheel wheel in wheels)
                if (wheel.collider.isGrounded) grounded++;

            if (flight.Step(grounded, Battery, out float flightWatts))
            {
                MotorLoad = 0;
                foreach (Wheel wheel in wheels)
                {
                    wheel.collider.motorTorque = 0;
                    wheel.collider.brakeTorque = 0;
                    wheel.collider.steerAngle = 0;
                }
                steering = 0;
                SetBrakeLights(false);
                ConsumePower(flightWatts);
                return;
            }

            float pedal = input.Locked ? 0 : input.Pedal;
            float signedSpeed = Vector3.Dot(transform.forward, body.linearVelocity) * 3.6f;
            float speedLimit = pedal < 0 ? reverseLimitKph : maximumSpeedKph;
            float taper = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(speedLimit * .25f, speedLimit, Mathf.Abs(signedSpeed)));
            bool changingDirection = Mathf.Abs(signedSpeed) > 1.3f && pedal * signedSpeed < 0;
            bool brakingNow = input.Locked || changingDirection;
            float torque = brakingNow || Battery <= 0 ? 0 : pedal * driveTorque * taper;
            MotorLoad = Mathf.Abs(torque) / Mathf.Max(1, driveTorque);
            float steeringLimit = Mathf.Lerp(steeringDegrees, highSpeedSteering, Mathf.Clamp01(SpeedKph / 132));
            steering = Mathf.MoveTowards(steering, input.Steering * steeringLimit, steeringResponse * Time.fixedDeltaTime);

            float powerWatts = 0;
            foreach (Wheel wheel in wheels)
            {
                var axle = wheel.collider;
                axle.steerAngle = wheel.steers ? steering : 0;
                axle.motorTorque = torque;
                axle.brakeTorque = brakingNow ? brakeTorque : Mathf.Abs(pedal) < .01f ? 38 : 0;
                powerWatts += Mathf.Abs(torque * axle.rpm) * (2 * Mathf.PI / 60);
            }
            if (grounded > 0)
                body.AddForce(-transform.up * body.linearVelocity.sqrMagnitude * downforce / 4 * grounded);
            ConsumePower(powerWatts / driveEfficiency + 400);
            SetBrakeLights(brakingNow);
        }

        void ConsumePower(float watts) =>
            usedKWh = Mathf.Min(batteryCapacityKWh, usedKWh + watts * Time.fixedDeltaTime / 3600000);

        void SetBrakeLights(bool brakingNow)
        {
            if (brakingNow == brakeActive) return;
            brakeActive = brakingNow;
            foreach (var lamp in brakeLights) lamp.sharedMaterial = brakingNow ? braking : tail;
        }

        void LateUpdate()
        {
            foreach (Wheel wheel in wheels)
            {
                wheel.collider.GetWorldPose(out Vector3 position, out Quaternion rotation);
                wheel.visual.SetPositionAndRotation(position, rotation);
            }
        }

        public void Recover(Vector3 position, Quaternion rotation)
        {
            flight.ResetToRoad();
            body.position = position;
            body.rotation = rotation;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.WakeUp();
            steering = 0;
        }

        public void Recharge()
        {
            usedKWh = 0;
            flight.Recharge();
        }
    }
}


