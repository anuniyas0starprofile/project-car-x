using UnityEngine;

namespace Roadster
{
    public sealed class DriveInput : MonoBehaviour
    {
        public float Pedal { get; private set; }
        public float Steering { get; private set; }
        public bool Locked { get; set; } = true;
        public bool FlightAllowed { get; set; } = true;
        public bool JumpAllowed { get; set; } = true;
        public bool ResetPressed { get; private set; }
        public bool CameraPressed { get; private set; }
        public bool RefuelPressed { get; private set; }
        public bool HandbrakeHeld { get; private set; }
        public float Elevation { get; private set; }
        public TouchDrive Touch { get; private set; }
        bool jumpRequested, flightRequested;
        FlightRig flightRig;
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern float RoadsterTiltSteering();
#endif

        public void Configure(FlightRig rig)
        {
            flightRig = rig;
            Touch = new TouchDrive();
        }

        void Update()
        {
            if (Touch == null) return;
            Touch.Read(Locked, flightRig.Mode);
            Pedal = Locked ? 0 : Mathf.Clamp(Input.GetAxisRaw("Vertical") + Touch.Pedal, -1, 1);
            float steering = Input.GetAxisRaw("Horizontal") + Touch.Steering;
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!Locked && Mathf.Abs(steering) < .01f) steering = RoadsterTiltSteering();
#endif
            Steering = Locked ? 0 : Mathf.Clamp(steering, -1, 1);
            ResetPressed = !Locked && (Input.GetKeyDown(KeyCode.R) || Touch.Recover);
            CameraPressed = !Locked && Input.GetKeyDown(KeyCode.C);
            RefuelPressed = !Locked && Input.GetKeyDown(KeyCode.G);
            HandbrakeHeld = !Locked && (Input.GetKey(KeyCode.H) || Touch.Handbrake);
            Elevation = Locked ? 0 : Mathf.Clamp((Input.GetKey(KeyCode.Q) ? 1 : 0) -
                (Input.GetKey(KeyCode.E) ? 1 : 0) + Touch.Elevation, -1, 1);
            if (Locked)
            {
                jumpRequested = flightRequested = false;
                return;
            }
            jumpRequested |= Input.GetKeyDown(KeyCode.Space) || Touch.Jump;
            flightRequested |= Input.GetKeyDown(KeyCode.F) || Touch.Flight;
        }

        public void ConsumeFlightCommands(out bool jump, out bool flight)
        {
            jump = !Locked && JumpAllowed && jumpRequested;
            flight = !Locked && FlightAllowed && flightRequested;
            jumpRequested = flightRequested = false;
        }
    }
}

