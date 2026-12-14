using System.Collections.Generic;
using UnityEngine;

namespace Roadster
{
    public sealed class TouchDrive
    {
        const string PreferenceKey = "Roadster.TouchControls";
        const int MouseId = -1;
        enum Control { Steer, Pedal, Jump, Flight, Handbrake, Recover, Ascent, Descent }
        public enum Preference { Auto, On, Off }

        readonly Dictionary<int, Control> contacts = new();
        bool seenTouch, hadTouches;

        public Preference Mode { get; private set; } =
            (Preference)Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, 0), 0, 2);
        public bool Active => Mode == Preference.On || Mode == Preference.Auto &&
            (seenTouch || Application.isMobilePlatform || SystemInfo.deviceType == DeviceType.Handheld);
        public Layout Controls { get; private set; }
        public float Pedal { get; private set; }
        public float Steering { get; private set; }
        public float Elevation { get; private set; }
        public bool Handbrake { get; private set; }
        public bool Jump { get; private set; }
        public bool Flight { get; private set; }
        public bool Recover { get; private set; }

        public static float ControlDensity
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                // Keep the existing proportions in density-independent phone coordinates.
                float shortSide = Mathf.Min(Screen.safeArea.width, Screen.safeArea.height);
                return Mathf.Clamp(shortSide / 400f, 1f, Mathf.Max(1f, Screen.dpi / 160f));
#else
                return 1f;
#endif
            }
        }

        public readonly struct Layout
        {
            public readonly Rect Safe, Steer, Pedal, TopLeft, TopRight, BottomLeft, BottomRight;
            public float Top => Steer.yMin - 12;

            public Layout(Rect screen)
            {
                Safe = new Rect(screen.x, Screen.height - screen.yMax, screen.width, screen.height);
                float density = ControlDensity;
                float diameter = Mathf.Clamp(Mathf.Min(Safe.width, Safe.height) * .26f, 74 * density, 136 * density);
                float bottom = Safe.yMax - 12 * density;
                float side = 10 * density;
                Steer = new Rect(Safe.xMin + side, bottom - diameter, diameter, diameter);
                Pedal = new Rect(Safe.xMax - side - diameter, bottom - diameter, diameter, diameter);
                float gap = 7 * density;
                float buttonWidth = Mathf.Clamp((Pedal.xMin - Steer.xMax - gap * 3) * .5f, 40 * density, 76 * density);
                float buttonHeight = Mathf.Clamp(diameter * .39f, 31 * density, 45 * density);
                float left = Safe.center.x - buttonWidth - gap * .5f;
                float y = bottom - diameter * .5f - buttonHeight - gap * .5f;
                TopLeft = new Rect(left, y, buttonWidth, buttonHeight);
                TopRight = new Rect(left + buttonWidth + gap, y, buttonWidth, buttonHeight);
                BottomLeft = new Rect(left, y + buttonHeight + gap, buttonWidth, buttonHeight);
                BottomRight = new Rect(left + buttonWidth + gap, y + buttonHeight + gap, buttonWidth, buttonHeight);
            }
        }

        public void SetMode(Preference mode)
        {
            Mode = mode;
            contacts.Clear();
            PlayerPrefs.SetInt(PreferenceKey, (int)mode);
        }

        public void Read(bool locked, FlightRig.DriveMode mode)
        {
            int count = Input.touchCount;
            seenTouch |= count > 0;
            if (count == 0 && hadTouches) contacts.Clear();
            hadTouches = count > 0;
            Controls = new Layout(Screen.safeArea);
            Pedal = Steering = Elevation = 0;
            Jump = Flight = Recover = Handbrake = false;
            if (locked || !Active)
            {
                contacts.Clear();
                return;
            }

            bool flightControls = mode is FlightRig.DriveMode.Experimental or FlightRig.DriveMode.Landing;
            if (count == 0)
            {
                // Mouse input also lets desktop players preview the optional touch layout.
                if (Input.GetMouseButtonDown(0)) Begin(MouseId, ScreenPoint(Input.mousePosition), flightControls);
                if (Input.GetMouseButton(0)) Apply(MouseId, ScreenPoint(Input.mousePosition));
                else contacts.Remove(MouseId);
                return;
            }

            contacts.Remove(MouseId);
            for (int i = 0; i < count; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 position = ScreenPoint(touch.position);
                switch (touch.phase)
                {
                    case TouchPhase.Began: Begin(touch.fingerId, position, flightControls); break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled:
                        contacts.Remove(touch.fingerId);
                        continue;
                }
                Apply(touch.fingerId, position);
            }
        }

        static Vector2 ScreenPoint(Vector2 position) => new(position.x, Screen.height - position.y);

        void Begin(int id, Vector2 position, bool flightControls)
        {
            Control control;
            if (Controls.Steer.Contains(position)) control = Control.Steer;
            else if (Controls.Pedal.Contains(position)) control = Control.Pedal;
            else if (Controls.TopLeft.Contains(position)) control = flightControls ? Control.Ascent : Control.Jump;
            else if (Controls.TopRight.Contains(position)) control = Control.Flight;
            else if (Controls.BottomLeft.Contains(position)) control = flightControls ? Control.Descent : Control.Handbrake;
            else if (Controls.BottomRight.Contains(position)) control = Control.Recover;
            else return;
            if (contacts.ContainsValue(control)) return;
            contacts[id] = control;
            Jump |= control == Control.Jump;
            Flight |= control == Control.Flight;
            Recover |= control == Control.Recover;
        }

        void Apply(int id, Vector2 position)
        {
            if (!contacts.TryGetValue(id, out Control control)) return;
            switch (control)
            {
                case Control.Steer: Steering = Axis((position.x - Controls.Steer.center.x) / (Controls.Steer.width * .38f)); break;
                case Control.Pedal: Pedal = Axis((Controls.Pedal.center.y - position.y) / (Controls.Pedal.height * .38f)); break;
                case Control.Ascent: Elevation = Mathf.Min(1, Elevation + 1); break;
                case Control.Descent: Elevation = Mathf.Max(-1, Elevation - 1); break;
                case Control.Handbrake: Handbrake = true; break;
            }
        }

        static float Axis(float value)
        {
            float amount = Mathf.Clamp01((Mathf.Abs(value) - .1f) / .9f);
            return Mathf.Sign(value) * amount;
        }
    }
}
