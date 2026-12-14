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
            public bool handbrake;
        }

        [SerializeField] DriveInput input;
        [SerializeField] Wheel[] wheels;
        [SerializeField] Renderer[] brakeLights;
        [SerializeField] Material tail, braking;
        [SerializeField] Vector3 centerOfMass = new(0, .34f, 0);
        [SerializeField] float driveTorque = 535;
        [SerializeField] float brakeTorque = 2350;
        [SerializeField, Min(0)] float handbrakeTorque = 2950;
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
        WheelFrictionCurve[] normalGrip;
        ParticleSystem smoke;
        Material smokeMaterial;
        Texture2D smokeTexture;
        Transform coachwork;
        public bool Drifting { get; private set; }
        public bool BurningOut { get; private set; }
        public float SpeedKph => body ? body.linearVelocity.magnitude * 3.6f : 0;
        public float MotorLoad { get; private set; }
        public bool HandbrakeEngaged { get; private set; }
        public bool StoppedOnWheels => groundedWheels >= 2 && SpeedKph < 2.5f && Vector3.Dot(transform.up, Vector3.up) > .6f;
        public float Battery => Mathf.Clamp01(1 - usedKWh / batteryCapacityKWh);
        public bool Reversing => body && Vector3.Dot(transform.forward, body.linearVelocity) < -.65f;

        FlightRig flight;
        int groundedWheels;

        public void Configure(DriveInput controls, Wheel[] axles, Renderer[] lamps, Material dim, Material bright, FlightRig flightRig)
        {
            input = controls;
            wheels = axles;
            brakeLights = lamps;
            tail = dim;
            braking = bright;
            flight = flightRig;
            normalGrip = new WheelFrictionCurve[wheels.Length];
            for (int i = 0; i < wheels.Length; i++) normalGrip[i] = wheels[i].collider.sidewaysFriction;
            coachwork = transform.Find("Blender coachwork");
            smoke = new GameObject("Rear tire smoke").AddComponent<ParticleSystem>();
            smoke.transform.SetParent(transform, false);
            smoke.transform.localPosition = new Vector3(0, .3f, -1.3f);
            smoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = smoke.main;
            main.playOnAwake = false;
            main.maxParticles = 34;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = .7f;
            main.startLifetime = .58f;
            main.startSize = new ParticleSystem.MinMaxCurve(.22f, .64f);
            var shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(1.8f, .12f, .22f);
            var emission = smoke.emission;
            emission.rateOverTime = 0;
            smokeMaterial = new Material(tail.shader);
            smokeMaterial.SetColor("_BaseColor", new Color(.66f, .69f, .72f, .41f));
            smokeMaterial.SetFloat("_Surface", 1);
            smokeMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            smokeMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            smokeMaterial.SetFloat("_ZWrite", 0);
            smokeMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            smokeMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            const int size = 32;
            smokeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            smokeTexture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float falloff = 1 - Mathf.Clamp01(new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f).magnitude * 2);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(falloff * falloff * 255));
            }
            smokeTexture.SetPixels32(pixels);
            smokeTexture.Apply(false, true);
            smokeMaterial.SetTexture("_BaseMap", smokeTexture);
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = smokeMaterial;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.centerOfMass = centerOfMass;
        }

        void FixedUpdate()
        {
            groundedWheels = 0;
            foreach (Wheel wheel in wheels)
                if (wheel.collider.isGrounded) groundedWheels++;

            if (flight.Step(groundedWheels, Battery, out float flightWatts))
            {
                Drifting = BurningOut = false;
                MotorLoad = 0;
                HandbrakeEngaged = false;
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
            HandbrakeEngaged = !input.Locked && input.HandbrakeHeld;
            bool poweredHandbrake = HandbrakeEngaged && pedal > .2f && groundedWheels >= 2 && Battery > 0;
            BurningOut = poweredHandbrake && SpeedKph < 5;
            Drifting = poweredHandbrake && !BurningOut && Mathf.Abs(input.Steering) > .08f;
            float torque = brakingNow || (HandbrakeEngaged && !poweredHandbrake) || Battery <= 0
                ? 0 : pedal * driveTorque * taper;
            if (Drifting)
                body.AddTorque(transform.up * (input.Steering * 2.7f - body.angularVelocity.y * 1.5f), ForceMode.Acceleration);
            MotorLoad = Mathf.Abs(torque) / Mathf.Max(1, driveTorque);
            float steeringLimit = Mathf.Lerp(steeringDegrees, highSpeedSteering, Mathf.Clamp01(SpeedKph / 132));
            steering = Mathf.MoveTowards(steering, input.Steering * steeringLimit, steeringResponse * Time.fixedDeltaTime);

            float powerWatts = 0;
            for (int i = 0; i < wheels.Length; i++)
            {
                Wheel wheel = wheels[i];
                var axle = wheel.collider;
                axle.steerAngle = wheel.steers ? steering : 0;
                axle.motorTorque = BurningOut ? wheel.handbrake ? torque * 1.4f : 0 : torque;
                axle.brakeTorque = brakingNow ? brakeTorque : Mathf.Abs(pedal) < .01f ? 38 : 0;
                if (BurningOut && !wheel.handbrake) axle.brakeTorque = brakeTorque;
                if (HandbrakeEngaged && wheel.handbrake)
                    axle.brakeTorque = Mathf.Max(axle.brakeTorque, BurningOut ? 0 : Drifting ? handbrakeTorque * .24f : handbrakeTorque);
                var grip = normalGrip[i];
                if (Drifting && wheel.handbrake) grip.stiffness *= .35f;
                if (Mathf.Abs(axle.sidewaysFriction.stiffness - grip.stiffness) > .01f) axle.sidewaysFriction = grip;
                powerWatts += Mathf.Abs(torque * axle.rpm) * (2 * Mathf.PI / 60);
            }
            if (groundedWheels > 0)
                body.AddForce(-transform.up * body.linearVelocity.sqrMagnitude * downforce / 4 * groundedWheels);
            ConsumePower(powerWatts / driveEfficiency + 400);
            SetBrakeLights(brakingNow || HandbrakeEngaged);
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
            var emission = smoke.emission;
            emission.rateOverTime = BurningOut ? 25 : Drifting ? 14 : 0;
            if (BurningOut || Drifting)
            {
                if (!smoke.isPlaying) smoke.Play();
            }
            if (coachwork)
            {
                Quaternion wiggle = BurningOut ? Quaternion.Euler(0, Mathf.Sin(Time.time * 16) * 2.8f,
                    Mathf.Sin(Time.time * 16) * 1.4f) : Quaternion.identity;
                coachwork.localRotation = Quaternion.Slerp(coachwork.localRotation, wiggle, Time.deltaTime * 18);
            }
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
            groundedWheels = 0;
            HandbrakeEngaged = false;
            Drifting = BurningOut = false;
        }

        public void Recharge()
        {
            usedKWh = 0;
            flight.Recharge();
        }

        void OnDestroy()
        {
            Destroy(smokeMaterial);
            Destroy(smokeTexture);
        }
    }
}


