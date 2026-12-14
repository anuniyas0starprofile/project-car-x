using UnityEngine;

namespace Roadster
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class FlightRig : MonoBehaviour
    {
        public enum DriveMode { Road, Jump, Experimental, Landing, Unpowered }

        [SerializeField, Min(1)] float launchSpeed = 8.5f;
        [SerializeField, Range(.1f, 1)] float jumpCharge = .58f;
        [SerializeField, Min(.01f)] float chargePerSecond = .27f;
        [SerializeField, Min(1)] float flightSpeed = 22;
        [SerializeField, Min(1)] float climbSpeed = 7;
        [SerializeField, Min(1)] float landingSpeed = 6;
        [SerializeField, Min(10)] float ceiling = 110;
        [SerializeField, Min(1)] float turnRate = 64;
        [SerializeField, Min(.1f)] float attitudeStrength = 18;
        [SerializeField, Min(1)] float hoverSecondsPerTank = 55;

        const float BatteryReserve = .02f;
        const int SceneryLayer = 1 << 0;
        Rigidbody body;
        DriveInput input;
        Transform exhaust;
        float holdAltitude, heading, jumpTime, thrust;
        bool descentRequested;
        string feedback;
        float feedbackUntil;
        public DriveMode Mode { get; private set; }
        public float Charge { get; private set; } = 1;
        public float Fuel { get; private set; } = 1;
        public float ThrustLevel => thrust;
        public float HeightAboveGround { get; private set; }
        public string Notice => feedbackUntil > Time.time ? feedback : null;

        void Awake() => body = GetComponent<Rigidbody>();

        public void Configure(DriveInput controls, Transform effect)
        {
            input = controls;
            exhaust = effect;
            exhaust.gameObject.SetActive(false);
        }

        public bool Step(int groundedWheels, float battery, out float watts)
        {
            input.ConsumeFlightCommands(out bool jump, out bool flight);
            bool onGround = groundedWheels > 0;
            watts = 0;
            thrust = 0;
            HeightAboveGround = 0;

            if (Mode == DriveMode.Road)
            {
                if (onGround) Charge = Mathf.MoveTowards(Charge, 1, chargePerSecond * Time.fixedDeltaTime);
                if (flight)
                {
                    if (CanLaunch(battery, true)) BeginFlight();
                }
                else if (jump && onGround && Charge >= jumpCharge && CanLaunch(battery, false))
                {
                    Mode = DriveMode.Jump;
                    heading = transform.eulerAngles.y;
                    jumpTime = 0;
                    Charge -= jumpCharge;
                    float lift = launchSpeed - Mathf.Min(body.linearVelocity.y, launchSpeed);
                    body.AddForce(Vector3.up * lift, ForceMode.VelocityChange);
                }
                else if (jump && Charge < jumpCharge) Show("THRUSTERS RECHARGING");
                else if (jump && !onGround) Show("TOUCH DOWN BEFORE JUMPING");
            }
            else if (flight && Mode == DriveMode.Jump && CanLaunch(battery, true)) BeginFlight();
            else if (flight && Mode == DriveMode.Experimental) descentRequested = !descentRequested;
            else if (flight && Mode == DriveMode.Landing && battery > BatteryReserve) BeginFlight(0);

            if (Mode == DriveMode.Road) return false;
            bool landingSurface = ProbeGround(out float clearance);
            HeightAboveGround = clearance;
            if (Mode == DriveMode.Unpowered)
            {
                if (onGround && Mathf.Abs(body.linearVelocity.y) < 2 && clearance <= .8f)
                {
                    ResetToRoad();
                    return false;
                }
                return true;
            }
            if (Mode == DriveMode.Jump)
            {
                jumpTime += Time.fixedDeltaTime;
                if (onGround && jumpTime > .32f && body.linearVelocity.y < .6f)
                {
                    ResetToRoad();
                    return false;
                }
                Stabilize(input.Steering, input.Pedal, .48f);
                Vector3 forward = Quaternion.Euler(0, heading, 0) * Vector3.forward;
                body.AddForce(forward * (input.Pedal * 2.5f), ForceMode.Acceleration);
                thrust = Mathf.Clamp01(1 - jumpTime / .48f);
                watts = 420000 * thrust + 400;
                return true;
            }

            descentRequested |= battery <= BatteryReserve;
            if (descentRequested && !landingSurface)
            {
                if (Mode == DriveMode.Landing) holdAltitude = body.position.y;
                Mode = DriveMode.Experimental;
                Show("MOVE OVER LAND TO LAND");
            }
            else if (descentRequested) Mode = DriveMode.Landing;

            if (Mode == DriveMode.Landing && onGround && clearance <= .8f && body.linearVelocity.y <= .6f)
            {
                ResetToRoad();
                return false;
            }
            bool landing = Mode == DriveMode.Landing;
            float steer = input.Steering;
            float pedal = landing ? input.Pedal * .15f : input.Pedal;
            float verticalSpeed = landing ? -Mathf.Clamp((clearance - .15f) * 1.2f, .7f, landingSpeed)
                : VerticalTarget(clearance);
            float liftAcceleration = Mathf.Clamp((verticalSpeed - body.linearVelocity.y) * 4.5f - Physics.gravity.y, 0, 24);
            float burn = .72f + .28f * liftAcceleration / 9.81f + .22f * Mathf.Abs(pedal);
            Fuel = Mathf.Max(0, Fuel - burn * Time.fixedDeltaTime / hoverSecondsPerTank);
            if (Fuel <= 0 || battery <= 0)
            {
                // Leave the Rigidbody under gravity, with no lift or steering force.
                Mode = DriveMode.Unpowered;
                feedbackUntil = 0;
                return true;
            }

            Stabilize(steer, pedal, landing ? .2f : 1);
            Vector3 forwardFlight = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            Vector3 desiredHorizontal = forwardFlight * (flightSpeed * pedal);
            Vector3 flatPosition = Vector3.ProjectOnPlane(body.position, Vector3.up);
            Vector3 safePosition = new(Mathf.Clamp(flatPosition.x, AlpineNetwork.MinX + 22, AlpineNetwork.MaxX - 22), 0,
                Mathf.Clamp(flatPosition.z, AlpineNetwork.MinZ + 22, AlpineNetwork.MaxZ - 22));
            Vector3 inward = safePosition - flatPosition;
            float edge = Mathf.Clamp01(inward.magnitude / 22);
            desiredHorizontal = Vector3.Lerp(desiredHorizontal, inward.normalized * 8, edge);
            Vector3 horizontalVelocity = Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up);
            body.AddForce(Vector3.ClampMagnitude((desiredHorizontal - horizontalVelocity) * 2.5f, 13),
                ForceMode.Acceleration);

            body.AddForce(Vector3.up * liftAcceleration, ForceMode.Acceleration);
            thrust = Mathf.Clamp01(liftAcceleration / 21);
            watts = 155000 + 10300 * liftAcceleration + 32000 * Mathf.Abs(pedal);
            return true;
        }

        float VerticalTarget(float clearance)
        {
            if (input.Elevation != 0 && !descentRequested)
            {
                float upwardLimit = Mathf.Clamp((ceiling - body.position.y) * 1.7f, 0, climbSpeed);
                float downwardLimit = Mathf.Clamp((clearance - 1.15f) * 2, 0, climbSpeed);
                float requested = input.Elevation > 0 ? upwardLimit : -downwardLimit;
                holdAltitude = Mathf.Min(ceiling, body.position.y + body.linearVelocity.y * .18f);
                return requested;
            }
            return Mathf.Clamp((holdAltitude - body.position.y) * 1.8f, -climbSpeed, climbSpeed);
        }

        void Stabilize(float steering, float pedal, float authority)
        {
            heading += steering * turnRate * authority * Time.fixedDeltaTime;
            Quaternion target = Quaternion.Euler(pedal * 12 * authority, heading, -steering * 17 * authority);
            Quaternion error = target * Quaternion.Inverse(body.rotation);
            error.ToAngleAxis(out float angle, out Vector3 axis);
            if (angle > 180) angle -= 360;
            Vector3 correction = axis * (angle * Mathf.Deg2Rad * attitudeStrength) - body.angularVelocity * 7;
            body.AddTorque(Vector3.ClampMagnitude(correction, 16), ForceMode.Acceleration);
        }

        bool CanLaunch(float battery, bool sustained)
        {
            if (sustained && Fuel <= 0) Show("TANK EMPTY · FIND A FLIGHT FUEL STOP");
            else if (battery <= BatteryReserve) Show("BATTERY TOO LOW FOR TAKEOFF");
            else if (Physics.Raycast(body.position + Vector3.up * .5f, Vector3.up, 3.6f, SceneryLayer,
                         QueryTriggerInteraction.Ignore)) Show("TAKEOFF NEEDS OPEN SKY");
            else
            {
                feedbackUntil = 0;
                return true;
            }
            return false;
        }

        bool ProbeGround(out float clearance)
        {
            Vector3 origin = body.position + Vector3.up * .65f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 175, SceneryLayer, QueryTriggerInteraction.Ignore))
            {
                // The water is render-only. Use its level when there is submerged terrain below the car.
                clearance = Mathf.Max(0, body.position.y - Mathf.Max(hit.point.y, AlpineNetwork.WaterLevel));
                return hit.point.y > AlpineNetwork.WaterLevel && hit.normal.y > .7f;
            }
            clearance = Mathf.Max(0, body.position.y - AlpineNetwork.WaterLevel);
            return false;
        }

        void Show(string message)
        {
            feedback = message;
            feedbackUntil = Time.time + 1.7f;
        }

        void BeginFlight(float rise = 5)
        {
            Mode = DriveMode.Experimental;
            descentRequested = false;
            holdAltitude = Mathf.Min(ceiling, body.position.y + rise);
            heading = transform.eulerAngles.y;
        }

        public void ResetToRoad()
        {
            Mode = DriveMode.Road;
            descentRequested = false;
            thrust = HeightAboveGround = 0;
            feedbackUntil = 0;
        }

        public void Recharge()
        {
            Charge = 1;
            Fuel = 1;
        }

        public void RefillFuel(float amount) => Fuel = Mathf.MoveTowards(Fuel, 1, amount);

        void LateUpdate()
        {
            exhaust.gameObject.SetActive(thrust > .04f);
            exhaust.localScale = new Vector3(1, .34f + thrust * .9f, 1);
        }
    }
}
