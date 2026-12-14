using UnityEngine;

namespace Roadster
{
    public sealed class TourHud : MonoBehaviour
    {
        static readonly Color Ink = new(.028f, .062f, .092f, .94f);
        static readonly Color Rule = new(.27f, .45f, .53f, .85f);
        static readonly Color Sky = new(.57f, .87f, .92f);
        static readonly Color White = new(.94f, .975f, .99f);
        static readonly Color Muted = new(.68f, .77f, .81f);
        static readonly Color Amber = new(1f, .76f, .46f);
        static readonly Color[] RoadColors = { new(.50f, .86f, .93f), new(.85f, .70f, .98f), new(.53f, .90f, .64f) };
        SwissPrototype game;
        GUIStyle title, display, heading, paragraph, small, button;
        Texture2D routeMap;
        float width, height;

        public void Configure(SwissPrototype prototype)
        {
            game = prototype;
            routeMap = BuildMap();
        }

        void OnDestroy() => Destroy(routeMap);

        void OnGUI()
        {
            if (title == null) CreateStyles();
            float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1060f, Screen.height / 620f), .55f, 1.55f);
            width = Screen.width / scale;
            height = Screen.height / scale;
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            switch (game.State)
            {
                case SwissPrototype.SessionState.Arrival: Arrival(); break;
                case SwissPrototype.SessionState.Driving: Driving(); break;
                case SwissPrototype.SessionState.Paused: Driving(false); Paused(); break;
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
            button = Style(14, FontStyle.Bold, Ink);
            button.alignment = TextAnchor.MiddleCenter;
            button.hover.textColor = Ink;
            button.active.textColor = Ink;
        }

        static GUIStyle Style(int size, FontStyle weight, Color color) => new(GUIStyle.none)
        {
            font = GUI.skin.font, fontSize = size, fontStyle = weight, alignment = TextAnchor.MiddleLeft,
            normal = { textColor = color }
        };

        void Arrival()
        {
            float y = Mathf.Max(32, (height - 432) * .48f);
            float x = 42;
            Panel(new Rect(x, y, 441, 432));
            Fill(new Rect(x, y, 4, 93), Sky);
            Label("SWITZERLAND   /   FREE DRIVE", x + 29, y + 24, 370, 20, small);
            Label("ROADSTER", x + 24, y + 45, 400, 66, title);
            Label("W O R L D   T O U R", x + 31, y + 111, 374, 37, heading);
            Fill(new Rect(x + 30, y + 167, 381, 1), Rule);
            Label("Explore the Bernese Alps", x + 30, y + 178, 370, 37, heading);
            Label($"{game.Network.Length / 1000f:F2} km of connected roads", x + 31, y + 215, 380, 27, paragraph);
            for (int i = 0; i < game.Network.Roads.Length; i++)
            {
                float row = y + 254 + i * 49;
                Fill(new Rect(x + 30, row, 4, 39), RoadColors[i]);
                if (Action($"{i + 1}    {game.Network.Roads[i].Name.ToUpperInvariant()}",
                        new Rect(x + 41, row, 318, 39))) game.StartRoute(i);
                if (i == 0) Label("ENTER", x + 369, row, 52, 39, small);
            }
            Label("W A S D  DRIVE     SPACE  JUMP     F  EXPERIMENTAL FLIGHT", x, y + 441, 590, 27, small);
            Label("C  CAMERA     R  RECOVER     ESC  PAUSE", x, y + 467, 540, 23, small);
        }

        void Driving(bool interactive = true)
        {
            Panel(new Rect(24, 24, 271, 65));
            Label("SWITZERLAND   /   FREE DRIVE", 39, 29, 239, 22, small);
            Label(game.CurrentRoad, 39, 50, 241, 30, heading);

            float y = height - 188;
            var flight = game.Flight;
            string mode = flight.Mode switch
            {
                FlightRig.DriveMode.Jump => "THRUSTER JUMP",
                FlightRig.DriveMode.Experimental => "EXPERIMENTAL FLIGHT",
                FlightRig.DriveMode.Landing => "LANDING ASSIST",
                _ => game.Car.Reversing ? "REVERSE" : "ROAD MODE"
            };
            Panel(new Rect(24, y, 243, 164));
            Label(mode, 40, y + 9, 211, 22, small);
            Label(Mathf.RoundToInt(game.Car.SpeedKph).ToString("000"), 37, y + 24, 121, 58, display);
            Label("KM/H", 150, y + 53, 89, 24, small);
            Label($"BATTERY  {game.Car.Battery:P1}", 40, y + 84, 195, 23, small);
            Fill(new Rect(40, y + 112, 208, 3), Rule);
            Fill(new Rect(40, y + 112, 208 * game.Car.Battery, 3), Sky);
            Label($"JUMP CHARGE  {flight.Charge:P0}", 40, y + 120, 195, 23, small);
            Fill(new Rect(40, y + 145, 208, 3), Rule);
            Fill(new Rect(40, y + 145, 208 * flight.Charge, 3), Amber);

            float right = width - 234;
            float mapY = height - 243;
            Panel(new Rect(right, mapY, 210, 219));
            Label("ROUTE MAP", right + 15, mapY + 8, 168, 22, small);
            Map(new Rect(right + 18, mapY + 38, 174, 112));
            string[] labels = MapLegend;
            for (int i = 0; i < labels.Length; i++)
            {
                float left = right + 15 + i * 61;
                Fill(new Rect(left, mapY + 160, 5, 5), RoadColors[i]);
                Label(labels[i], left + 9, mapY + 151, 48, 22, small);
            }
            if (interactive && Action($"{game.CameraView}  /  C", new Rect(right + 14, mapY + 179, 182, 27)))
                game.ChangeCamera();
            if (interactive && Action("PAUSE  /  ESC", new Rect(width - 163, 24, 139, 34))) game.Pause();
            bool airborne = flight.Mode != FlightRig.DriveMode.Road;
            string status = flight.Notice ?? (airborne ? $"{flight.HeightAboveGround:F1} M ABOVE SURFACE" : "SPACE  JUMP     F  FLIGHT");
            const float flightPanelWidth = 386;
            float center = (width - flightPanelWidth) * .5f;
            Panel(new Rect(center, height - 76, flightPanelWidth, 52));
            Label(status, center + 13, height - 74, flightPanelWidth - 26, 23, small);
            string controls = flight.Mode switch
            {
                FlightRig.DriveMode.Jump => "W A S D  STEER     F  FLIGHT     R  RECOVER",
                FlightRig.DriveMode.Experimental => "Q  ASCEND     E  DESCEND     F  LAND     R  RECOVER",
                FlightRig.DriveMode.Landing => "W A S D  GUIDE LANDING     F  HOVER     R  RECOVER",
                _ => "W A S D  DRIVE     R  RECOVER"
            };
            Label(controls, center + 13, height - 50, flightPanelWidth - 26, 21, small);
        }

        static readonly string[] MapLegend = { "LAKE", "PASS", "VALLEY" };

        void Map(Rect area)
        {
            if (Event.current.type == EventType.Repaint) GUI.DrawTexture(area, routeMap);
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
                Color32 lineColor = RoadColors[roadIndex];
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
            float x = (width - 330) * .5f;
            float y = (height - 280) * .5f;
            Panel(new Rect(x, y, 330, 280));
            Label(game.CurrentRoad.ToUpperInvariant(), x + 21, y + 15, 274, 22, small);
            Label("Drive paused", x + 21, y + 41, 274, 33, heading);
            if (Action("RESUME DRIVE", new Rect(x + 21, y + 92, 288, 41))) game.Begin();
            if (Action("RESTART ROUTE", new Rect(x + 21, y + 146, 288, 41))) game.Restart();
            if (Action("RETURN TO TITLE", new Rect(x + 21, y + 200, 288, 41))) game.ReturnToTitle();
        }

        void Label(string text, float x, float y, float w, float h, GUIStyle style) =>
            GUI.Label(new Rect(x, y, w, h), text, style);

        bool Action(string text, Rect rect)
        {
            Fill(rect, rect.Contains(Event.current.mousePosition) ? White : Sky);
            return GUI.Button(rect, text, button);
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

