using UnityEngine;

namespace Roadster
{
    public sealed class DriveInput : MonoBehaviour
    {
        public float Pedal { get; private set; }
        public float Steering { get; private set; }
        public bool Locked { get; set; } = true;
        public bool ResetPressed { get; private set; }
        public bool CameraPressed { get; private set; }
        public float Elevation { get; private set; }
        bool jumpRequested, flightRequested;

        void Update()
        {
            Pedal = Locked ? 0 : Input.GetAxisRaw("Vertical");
            Steering = Locked ? 0 : Input.GetAxisRaw("Horizontal");
            ResetPressed = !Locked && Input.GetKeyDown(KeyCode.R);
            CameraPressed = !Locked && Input.GetKeyDown(KeyCode.C);
            Elevation = Locked ? 0 : (Input.GetKey(KeyCode.Q) ? 1 : 0) - (Input.GetKey(KeyCode.E) ? 1 : 0);
            if (Locked)
            {
                jumpRequested = flightRequested = false;
                return;
            }
            jumpRequested |= Input.GetKeyDown(KeyCode.Space);
            flightRequested |= Input.GetKeyDown(KeyCode.F);
        }

        public void ConsumeFlightCommands(out bool jump, out bool flight)
        {
            jump = !Locked && jumpRequested;
            flight = !Locked && flightRequested;
            jumpRequested = flightRequested = false;
        }
    }
}

