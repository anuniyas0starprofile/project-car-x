using UnityEngine;

namespace Roadster
{
    public sealed partial class TourHud : MonoBehaviour
    {
        static readonly Color Ink = new(.028f, .062f, .092f, .94f);
        static readonly Color Rule = new(.27f, .45f, .53f, .85f);
        static readonly Color Sky = new(.57f, .87f, .92f);
        static readonly Color White = new(.94f, .975f, .99f);
        static readonly Color Muted = new(.68f, .77f, .81f);
        static readonly Color Amber = new(1f, .76f, .46f);
        static readonly Color Warning = new(1f, .49f, .42f);
        static readonly Color FuelStopColor = new(1f, .60f, .69f);
        static readonly Color ButtonDark = new(.070f, .145f, .200f, .98f);
        static readonly Color ButtonHover = new(.14f, .27f, .33f, 1);
        static readonly string[] RouteNames = { "Brienz Lakeside", "Axalp Pass", "Meiringen Valley", "Interlaken", "Zürich Quarter", "Sandstone Dunes", "Summit Hairpins" };
        static readonly string[] RouteDescriptions = { "Lake road, bridge and tunnel", "Switchbacks and an alpine lookout",
            "Open meadows and a chalet village", "Station district and town green", "City avenues and fountain square",
            "Sandy ridges and an off-road valley", "Hairpin bends and a sunrise lookout" };
        static readonly Color[] RoadColors = { new(.50f, .86f, .93f), new(.85f, .70f, .98f), new(.53f, .90f, .64f),
            new(1f, .81f, .49f) };
        SwissPrototype game;
        GUIStyle title, display, heading, paragraph, small, button, secondaryButton, right, warning, routeTitle, touchLabel;
        Texture2D routeMap, stickDisc;
        float width, height;
        float scale;
        bool displaySettings;

        public void Configure(SwissPrototype prototype)
        {
            game = prototype;
            routeMap = BuildMap();
            stickDisc = BuildStickDisc();
        }

        void OnDestroy()
        {
            Destroy(routeMap);
            Destroy(stickDisc);
        }

        void OnGUI()
        {
            if (title == null) CreateStyles();
            scale = Mathf.Clamp(Mathf.Min(Screen.width / 1060f, Screen.height / 620f), .55f, 1.55f);
#if UNITY_ANDROID && !UNITY_EDITOR
            scale = Mathf.Clamp(scale, .7f * TouchDrive.ControlDensity,
                Mathf.Max(.7f, Mathf.Min(Screen.safeArea.width / 550f, Screen.safeArea.height / 540f)));
#endif
            width = Screen.width / scale;
            height = Screen.height / scale;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            switch (game.State)
            {
                case SwissPrototype.SessionState.Arrival: ShowArrivalMenu(); break;
                case SwissPrototype.SessionState.Driving: arrivalPage = ArrivalPage.Home; Driving(); break;
                case SwissPrototype.SessionState.Paused: Driving(false); Paused(); break;
                case SwissPrototype.SessionState.AudioSettings: AudioSettings(); break;
            }
            GUI.matrix = previous;
        }

        void CreateStyles()
        {
            title = Style(58, FontStyle.Bold, White);
            display = Style(54, FontStyle.Bold, White);
            heading = Style(24, FontStyle.Bold, White);
            paragraph = Style(15, FontStyle.Normal, Muted);
            small = Style(12, FontStyle.Bold, Sky);
            warning = Style(12, FontStyle.Bold, Warning);
            routeTitle = Style(17, FontStyle.Bold, White);
            right = Style(12, FontStyle.Bold, White);
            right.alignment = TextAnchor.MiddleRight;
            button = Style(14, FontStyle.Bold, Ink);
            button.alignment = TextAnchor.MiddleCenter;
            button.hover.textColor = Ink;
            button.active.textColor = Ink;
            secondaryButton = Style(14, FontStyle.Bold, White);
            secondaryButton.alignment = TextAnchor.MiddleCenter;
            secondaryButton.hover.textColor = White;
            secondaryButton.active.textColor = White;
            touchLabel = Style(13, FontStyle.Bold, White);
            touchLabel.alignment = TextAnchor.MiddleCenter;
        }

        static GUIStyle Style(int size, FontStyle weight, Color color) => new(GUIStyle.none)
        {
            font = GUI.skin.font, fontSize = size, fontStyle = weight, alignment = TextAnchor.MiddleLeft,
            normal = { textColor = color }
        };

        void Destinations(float x, float y)
        {
            Label("Choose a destination", x + 24, y + 72, 410, 38, heading);
            Label($"Switzerland · {game.Network.Length / 1000f:F2} km of connected roads", x + 24, y + 112, 414, 24, paragraph);
            for (int i = 0; i < game.Network.StartCount; i++)
            {
                float row = y + 146 + i * 51;
                Rect card = new(x + 23, row, 390, 49);
                Fill(card, card.Contains(Event.current.mousePosition) ? ButtonHover : ButtonDark);
                Label(RouteNames[i], x + 40, row + 4, 300, 23, routeTitle);
                Label(RouteDescriptions[i], x + 40, row + 26, 300, 17, small);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none)) game.StartRoute(i);
            }
        }

        void Driving(bool interactive = true)
        {
            if (game.Touch.Active)
            {
                MobileDriving(interactive);
                return;
            }
            Panel(new Rect(24, 24, 271, 65));
            Label("SWITZERLAND   /   " + game.Conditions.Caption, 39, 29, 239, 22, small);
            Label(game.CurrentRoad, 39, 50, 241, 30, heading);

            float y = height - 231;
            var flight = game.Flight;
            string mode = flight.Mode switch
            {
                FlightRig.DriveMode.Jump => "THRUSTER JUMP",
                FlightRig.DriveMode.Experimental => "EXPERIMENTAL FLIGHT",
                FlightRig.DriveMode.Landing => "LANDING ASSIST",
                FlightRig.DriveMode.Unpowered => "FREE FALL",
                _ => game.Car.BurningOut ? "BURNOUT" : game.Car.Drifting ? "DRIFT" :
                    game.Car.HandbrakeEngaged ? "HANDBRAKE" : game.Car.Reversing ? "REVERSE" : "ROAD MODE"
            };
            Panel(new Rect(24, y, 252, 207));
            Label(mode, 40, y + 9, 220, 22, flight.Mode == FlightRig.DriveMode.Unpowered ? warning : small);
            Label(Mathf.RoundToInt(game.Car.SpeedKph).ToString("000"), 37, y + 24, 121, 58, display);
            Label("KM/H", 150, y + 53, 89, 24, small);
            Gauge("DRIVE BATTERY", $"{game.Car.Battery:P1}", game.Car.Battery, y + 84, Sky);
            Gauge("JUMP CHARGE", $"{flight.Charge:P0}", flight.Charge, y + 121, RoadColors[1]);
            Gauge("FLIGHT FUEL", $"{Mathf.CeilToInt(flight.Fuel * 100)}%", flight.Fuel, y + 158,
                flight.Fuel <= .2f ? Warning : Amber);

            float right = width - 234;
            float mapY = height - 243;
            Panel(new Rect(right, mapY, 210, 219));
            Label("ROUTE MAP", right + 15, mapY + 8, 168, 22, small);
            Map(new Rect(right + 18, mapY + 36, 174, 100));
            string[] labels = MapLegend;
            for (int i = 0; i < labels.Length; i++)
            {
                float left = right + 14 + i % 3 * 61;
                float top = mapY + 133 + i / 3 * 19;
                Fill(new Rect(left, top + 9, 5, 5), i == RoadColors.Length ? FuelStopColor : RoadColors[i]);
                Label(labels[i], left + 8, top, 52, 22, small);
            }
            if (interactive && Action($"{game.CameraView}  /  C", new Rect(right + 14, mapY + 179, 182, 27)))
                game.ChangeCamera();
            if (interactive && Action("PAUSE  /  ESC", new Rect(width - 163, 24, 139, 34))) game.Pause();
            if (interactive && Action(game.Audio.Muted ? "SOUND OFF  /  M" : "SOUND ON  /  M",
                    new Rect(width - 321, 24, 146, 34), false)) game.Audio.ToggleMute();
            bool airborne = flight.Mode != FlightRig.DriveMode.Road;
            bool critical = flight.Mode == FlightRig.DriveMode.Unpowered || flight.Fuel <= .2f;
            string status = flight.Notice ?? (airborne ? $"{flight.HeightAboveGround:F1} M ABOVE SURFACE"
                : flight.Fuel <= 0 ? "TANK EMPTY · FIND A FLIGHT FUEL STOP" : "SPACE  JUMP     F  FLIGHT");
            SwissPrototype.FuelService service = game.FuelStatus;
            if (!airborne && flight.Notice == null)
            {
                status = service switch
                {
                    SwissPrototype.FuelService.Park => "FLIGHT FUEL STOP · PARK TO REFUEL",
                    SwissPrototype.FuelService.Ready => "FLIGHT FUEL STOP",
                    SwissPrototype.FuelService.Refueling => "REFUELING · KEEP THE CAR STOPPED",
                    _ => status
                };
            }
            if (game.InRace) status = game.RaceCaption;
            const float flightPanelWidth = 386;
            float center = (width - flightPanelWidth) * .5f;
            Panel(new Rect(center, height - 76, flightPanelWidth, 52));
            Label(status, center + 13, height - 74, flightPanelWidth - 26, 23, critical ? warning : small);
            string controls = flight.Mode switch
            {
                FlightRig.DriveMode.Jump => "W A S D  STEER     F  FLIGHT     R  RECOVER",
                FlightRig.DriveMode.Experimental => "Q  ASCEND     E  DESCEND     F  LAND     R  RECOVER",
                FlightRig.DriveMode.Landing => "W A S D  GUIDE LANDING     F  HOVER     R  RECOVER",
                FlightRig.DriveMode.Unpowered => "THRUST LOST     R  RECOVER TO ROAD",
                _ => "WASD  DRIVE     H  HANDBRAKE     R  RECOVER"
            };
            if (flight.Mode == FlightRig.DriveMode.Experimental && flight.Fuel <= .2f)
                controls = "LOW FLIGHT FUEL     F  LAND     R  RECOVER";
            Label(controls, center + 13, height - 50, flightPanelWidth - 26, 21, critical ? warning : small);
            if (interactive && service == SwissPrototype.FuelService.Ready &&
                Action("REFUEL  /  G", new Rect(center + flightPanelWidth - 131, height - 72, 118, 23), false))
                game.StartRefueling();
        }

        void MobileDriving(bool interactive)
        {
            var pad = game.Touch.Controls;
            Rect safe = Logical(pad.Safe);
            float x = safe.xMin + 12, y = safe.yMin + 12;
            float rightEdge = safe.xMax - 12;
            Panel(new Rect(x, y, 228, 46));
            Label(game.CurrentRoad, x + 10, y + 3, 210, 40, routeTitle);
            float resetLeft = Logical(pad.Recover).xMin;
            if (interactive && Action("PAUSE", new Rect(resetLeft - 81, y, 72, 42))) game.Pause();
            if (interactive && Action("VIEW", new Rect(resetLeft - 152, y, 64, 42), false)) game.ChangeCamera();

            var flight = game.Flight;
            float dash = y + 54;
            Panel(new Rect(x, dash, 205, 125));
            Label($"{Mathf.RoundToInt(game.Car.SpeedKph)} KM/H", x + 10, dash + 5, 182, 36, heading);
            Label($"BATTERY  {game.Car.Battery:P0}", x + 10, dash + 43, 182, 20, small);
            Label($"JUMP CHARGE  {flight.Charge:P0}", x + 10, dash + 64, 182, 20, small);
            GUIStyle fuelStyle = flight.Fuel <= .2f ? warning : small;
            Label($"FLIGHT FUEL  {Mathf.CeilToInt(flight.Fuel * 100)}%", x + 10, dash + 86, 182, 20, fuelStyle);
            Fill(new Rect(x + 10, dash + 110, 185, 4), Rule);
            Fill(new Rect(x + 10, dash + 110, 185 * flight.Fuel, 4), flight.Fuel <= .2f ? Warning : Amber);

            float mapY = Mathf.Max(dash, Logical(pad.Recover).yMax + 8);
            Panel(new Rect(rightEdge - 166, mapY, 166, 125));
            Label(game.Conditions.Caption, rightEdge - 155, mapY + 3, 145, 21, small);
            Map(new Rect(rightEdge - 154, mapY + 30, 141, 82));

            if (!interactive) return;
            float statusWidth = Mathf.Clamp(Logical(pad.Handbrake).xMin - Logical(pad.Accelerate).xMax - 16, 118, 235);
            float center = safe.center.x - statusWidth * .5f;
            float modeY = safe.yMax - 36;
            Panel(new Rect(center, modeY, statusWidth, 27));
            string status = flight.Mode switch
            {
                FlightRig.DriveMode.Unpowered => "THRUST LOST · RESET",
                FlightRig.DriveMode.Experimental => flight.Fuel <= .2f ? "LOW FUEL · LAND"
                    : $"FLIGHT · {flight.HeightAboveGround:F1} M",
                FlightRig.DriveMode.Landing => "LANDING ASSIST",
                FlightRig.DriveMode.Jump => "THRUSTER JUMP",
                _ => game.FuelStatus switch
                {
                    SwissPrototype.FuelService.Refueling => "REFUELING · STAY STOPPED",
                    SwissPrototype.FuelService.Park => "FUEL STOP · PARK TO REFUEL",
                    _ => game.Car.BurningOut ? "BURNOUT" : game.Car.Drifting ? "DRIFT" :
                        game.Car.HandbrakeEngaged ? "HANDBRAKE" : "ROAD MODE"
                }
            };
            if (game.InRace) status = game.RaceCaption;
            if (game.FuelStatus == SwissPrototype.FuelService.Ready)
            {
                if (Action("REFUEL", new Rect(center, modeY - 5, statusWidth, 34)))
                    game.StartRefueling();
            }
            else Label(status, center + 6, modeY + 1, statusWidth - 12, 25, fuelStyle);
            if (!string.IsNullOrEmpty(flight.Notice))
                Label(flight.Notice, center - 32, modeY - 29, statusWidth + 64, 23, warning);

            DrawStick(pad.Steer, new Vector2(game.Touch.Steering, 0), "STEER");
            TouchButton(pad.Accelerate, "GO", game.Touch.Accelerating);
            TouchButton(pad.Brake, "BRAKE", game.Touch.Braking);
            bool sustained = flight.Mode is FlightRig.DriveMode.Experimental or FlightRig.DriveMode.Landing;
            TouchButton(pad.Jump, sustained ? "UP" : "JUMP", sustained && game.Touch.Elevation > 0);
            TouchButton(pad.Flight, flight.Mode == FlightRig.DriveMode.Landing ? "HOVER" : sustained ? "LAND" : "FLIGHT", false);
            TouchButton(pad.Handbrake, sustained ? "DOWN" : "H BRAKE",
                sustained ? game.Touch.Elevation < 0 : game.Touch.Handbrake);
            TouchButton(pad.Recover, "RESET", false);
        }

        Rect Logical(Rect screen) => new(screen.x / scale, screen.y / scale, screen.width / scale, screen.height / scale);

        void TouchButton(Rect screen, string text, bool held)
        {
            Rect rect = Logical(screen);
            if (Event.current.type == EventType.Repaint)
            {
                Color previous = GUI.color;
                GUI.color = held ? Sky : Rule;
                GUI.DrawTexture(rect, stickDisc);
                GUI.color = held ? ButtonHover : Ink;
                GUI.DrawTexture(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4), stickDisc);
                GUI.color = previous;
            }
            GUI.Label(rect, text, touchLabel);
        }

        void DrawStick(Rect screen, Vector2 direction, string label)
        {
            if (Event.current.type != EventType.Repaint) return;
            Rect rect = Logical(screen);
            Color previous = GUI.color;
            GUI.color = Ink;
            GUI.DrawTexture(rect, stickDisc);
            float diameter = rect.width * .43f;
            Vector2 center = rect.center + direction * (rect.width * .25f);
            GUI.color = direction.sqrMagnitude > .01f ? Sky : Rule;
            GUI.DrawTexture(new Rect(center.x - diameter * .5f, center.y - diameter * .5f, diameter, diameter), stickDisc);
            GUI.color = previous;
            Label(label, rect.x + 11, rect.y + 6, rect.width - 22, 16, touchLabel);
        }

        static Texture2D BuildStickDisc()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x + .5f - size * .5f, y + .5f - size * .5f).magnitude;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(size * .5f - distance)));
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        void Gauge(string name, string reading, float fraction, float y, Color color)
        {
            Label(name, 40, y, 145, 23, small);
            Label(reading, 194, y, 65, 23, right);
            Fill(new Rect(40, y + 25, 219, 4), Rule);
            Fill(new Rect(40, y + 25, 219 * fraction, 4), color);
        }

        static readonly string[] MapLegend = { "LAKE", "PASS", "VALLEY", "CITY", "FUEL" };

        void Map(Rect area)
        {
            if (game.InRace)
            {
                for (int i = 0; i < 42; i++)
                {
                    float angle = i * (2 * Mathf.PI / 42);
                    Vector2 dot = area.center + new Vector2(Mathf.Cos(angle) * area.width * .37f,
                        -Mathf.Sin(angle) * area.height * .34f);
                    Fill(new Rect(dot.x - 2, dot.y - 2, 4, 4), Sky);
                }
                Vector3 p = game.Car.transform.position;
                Vector2 radius = game.RaceMapRadius;
                Vector2 racer = area.center + new Vector2((p.x + 1600) / radius.x * area.width * .37f,
                    -p.z / radius.y * area.height * .34f);
                Fill(new Rect(racer.x - 4, racer.y - 4, 8, 8), Amber);
                return;
            }
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(area, routeMap);
            foreach (FlightFuelStop stop in game.Network.FuelStops)
            {
                Vector2 point = Point(stop.Marker, area);
                Fill(new Rect(point.x - 3, point.y - 1, 6, 2), FuelStopColor);
                Fill(new Rect(point.x - 1, point.y - 3, 2, 6), FuelStopColor);
            }
            Vector2 marker = Point(game.Car.transform.position, area);
            Vector3 forward = Vector3.ProjectOnPlane(game.Car.transform.forward, Vector3.up).normalized;
            Vector2 ahead = Point(game.Car.transform.position + forward * 35, area);
            Vector2 direction = (ahead - marker).normalized;
            Vector2 tip = marker + direction * 10;
            Fill(new Rect(tip.x - 2, tip.y - 2, 4, 4), White);
            Fill(new Rect(marker.x - 4, marker.y - 4, 8, 8), Amber);
        }

        Texture2D BuildMap()
        {
            const int mapWidth = 348;
            const int mapHeight = 224;
            var pixels = new Color32[mapWidth * mapHeight];
            var bounds = new Rect(0, 0, mapWidth - 3, mapHeight - 3);
            for (int roadIndex = 0; roadIndex < game.Network.Roads.Length; roadIndex++)
            {
                var road = game.Network.Roads[roadIndex];
                Color32 lineColor = RoadColors[Mathf.Min(roadIndex, RoadColors.Length - 1)];
                Vector2 previous = Point(road.Center[0], bounds);
                for (int i = 1; i <= road.SegmentCount; i++)
                {
                    Vector2 current = Point(road.Center[i], bounds);
                    int steps = Mathf.CeilToInt(Vector2.Distance(previous, current)) + 1;
                    for (int step = 0; step <= steps; step++)
                    {
                        Vector2 point = Vector2.Lerp(previous, current, (float)step / steps);
                        int x = Mathf.RoundToInt(point.x);
                        int y = mapHeight - 1 - Mathf.RoundToInt(point.y);
                        int index = y * mapWidth + x;
                        pixels[index] = lineColor;
                        pixels[index + 1] = lineColor;
                        pixels[index - mapWidth] = lineColor;
                        pixels[index - mapWidth + 1] = lineColor;
                    }
                    previous = current;
                }
            }
            var texture = new Texture2D(mapWidth, mapHeight, TextureFormat.RGBA32, false)
            {
                name = "Bernese Alps route map",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        static Vector2 Point(Vector3 position, Rect area)
        {
            Vector2 uv = AlpineNetwork.MapPosition(position);
            return area.position + Vector2.Scale(uv, area.size);
        }

        void Paused()
        {
            Fill(new Rect(0, 0, width, height), new Color(0, .03f, .06f, .58f));
            float x = (width - 362) * .5f;
            float y = (height - 325) * .5f;
            Panel(new Rect(x, y, 362, 325));
            Label(game.CurrentRoad.ToUpperInvariant(), x + 23, y + 16, 316, 21, small);
            Label("Drive paused", x + 23, y + 43, 316, 34, heading);
            if (Action("RESUME DRIVE", new Rect(x + 23, y + 91, 316, 43))) game.Begin();
            if (Action("SETTINGS", new Rect(x + 23, y + 145, 316, 40), false)) game.OpenAudioSettings();
            if (Action("RESTART ROUTE", new Rect(x + 23, y + 195, 316, 40), false)) game.Restart();
            if (Action("RETURN TO TITLE", new Rect(x + 23, y + 245, 316, 40), false)) game.ReturnToTitle();
        }

        void AudioSettings()
        {
            Fill(new Rect(0, 0, width, height), new Color(0, .03f, .06f, .60f));
            float x = (width - 428) * .5f;
            float y = (height - 523) * .5f;
            Panel(new Rect(x, y, 428, 523));
            Label("Settings", x + 26, y + 20, 172, 36, heading);
            if (Action("SOUND", new Rect(x + 205, y + 22, 84, 32), !displaySettings)) displaySettings = false;
            if (Action("DRIVING", new Rect(x + 295, y + 22, 106, 32), displaySettings)) displaySettings = true;
            if (displaySettings)
            {
                DrivingSettings(x, y);
                if (Action("DONE", new Rect(x + 225, y + 455, 177, 43))) game.CloseAudioSettings();
                return;
            }
            game.Audio.Master = Volume("MASTER VOLUME", game.Audio.Master, x + 26, y + 76);
            game.Audio.Vehicle = Volume("MOTOR AND THRUSTERS", game.Audio.Vehicle, x + 26, y + 143);
            game.Audio.Ambience = Volume("ALPINE AMBIENCE", game.Audio.Ambience, x + 26, y + 210);
            game.Audio.Music = Volume("BACKGROUND MUSIC", game.Audio.Music, x + 26, y + 277);
            Label("MOBILE JOYSTICKS", x + 26, y + 349, 229, 38, small);
            if (Action(game.Touch.Mode.ToString().ToUpperInvariant(), new Rect(x + 269, y + 349, 133, 38), false))
                game.Touch.SetMode((TouchDrive.Preference)(((int)game.Touch.Mode + 1) % 3));
            Label("PEDESTRIAN DENSITY", x + 26, y + 397, 229, 38, small);
            if (Action(game.People.Population.ToString().ToUpperInvariant(), new Rect(x + 269, y + 397, 133, 38), false))
                game.People.CycleDensity();
            if (Action(game.Audio.Muted ? "UNMUTE" : "MUTE ALL", new Rect(x + 26, y + 455, 176, 43), false))
                game.Audio.ToggleMute();
            if (Action("DONE", new Rect(x + 225, y + 455, 177, 43))) game.CloseAudioSettings();
        }

        void DrivingSettings(float x, float y)
        {
            Label("GRAPHICS QUALITY", x + 26, y + 86, 230, 38, small);
            if (Action(game.GraphicsLabel, new Rect(x + 269, y + 86, 133, 38), false))
                game.CycleGraphics();
            Label("CAMERA VIEW", x + 26, y + 153, 229, 38, small);
            if (Action(game.CameraView, new Rect(x + 269, y + 153, 133, 38), false)) game.ChangeCamera();
            Label("WASD  DRIVE    H  HANDBRAKE    R  RECOVER", x + 26, y + 223, 376, 28, small);
            Label("SPACE  JUMP    F  FLIGHT    Q/E  ALTITUDE", x + 26, y + 254, 376, 28, small);
            Label("Touch: steer right, GO and BRAKE left.", x + 26, y + 315, 376, 27, paragraph);
#if UNITY_STANDALONE_WIN
            Label("F3   Toggle FPS and frame time", x + 26, y + 349, 376, 27, paragraph);
#endif
        }

        float Volume(string name, float current, float x, float y)
        {
            Label(name, x, y, 267, 22, small);
            Label($"{current:P0}", x + 280, y, 96, 22, right);
            return GUI.HorizontalSlider(new Rect(x, y + 24, 376, 26), current, 0, 1);
        }

        void Label(string text, float x, float y, float w, float h, GUIStyle style) =>
            GUI.Label(new Rect(x, y, w, h), text, style);

        bool Action(string text, Rect rect, bool primary = true)
        {
            bool hover = rect.Contains(Event.current.mousePosition);
            Fill(rect, primary ? hover ? White : Sky : hover ? ButtonHover : ButtonDark);
            return GUI.Button(rect, text, primary ? button : secondaryButton);
        }

        static void Panel(Rect rect)
        {
            Fill(rect, Ink);
            Fill(new Rect(rect.x, rect.y, rect.width, 1), Rule);
        }

        static void Fill(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}

