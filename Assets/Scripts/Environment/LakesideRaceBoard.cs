using UnityEngine;

namespace Roadster
{
    public sealed class LakesideRaceBoard : MonoBehaviour
    {
        const int Width = 192, Height = 96;
        static readonly Color32 Background = new(12, 26, 39, 255);
        static readonly Color32 Track = new(102, 158, 178, 255);
        readonly Color32[] pixels = new Color32[Width * Height];
        Texture2D screen;
        Material display, housing;
        Mesh displayMesh;
        TextMesh heading, standings, roomCount;
        FriendRooms.WatchState frame;
        FriendRooms rooms;
        Transform driver;
        float nextFrame;
        int displayedCount = -1;
        string displayedNames;

        public void Configure(Pose position, FriendRooms multiplayer, Transform player, Shader shader)
        {
            transform.SetPositionAndRotation(position.position, position.rotation);
            rooms = multiplayer;
            driver = player;
            var hull = new StageGeometry();
            hull.Box(new Vector3(0, 3.36f, .08f), new Vector3(7.5f, 3.55f, .27f), Quaternion.identity);
            hull.Box(new Vector3(-2.47f, 1.16f, .1f), new Vector3(.21f, 2.32f, .26f), Quaternion.identity);
            hull.Box(new Vector3(2.47f, 1.16f, .1f), new Vector3(.21f, 2.32f, .26f), Quaternion.identity);
            housing = new Material(shader) { color = new Color32(37, 47, 55, 255) };
            hull.Create("Lakeside race board housing", transform, housing, true);
            screen = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            display = new Material(shader);
            display.SetTexture("_BaseMap", screen);
            display.SetTexture("_EmissionMap", screen);
            display.SetColor("_EmissionColor", Color.white * .64f);
            display.EnableKeyword("_EMISSION");
            var surface = new GameObject("Live circuit map");
            surface.transform.SetParent(transform, false);
            surface.transform.localPosition = new Vector3(-1.78f, 3.16f, -.073f);
            displayMesh = new Mesh
            {
                vertices = new[] { new Vector3(-1.65f, -.79f, 0), new Vector3(-1.65f, .79f, 0),
                    new Vector3(1.65f, .79f, 0), new Vector3(1.65f, -.79f, 0) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
                normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }
            };
            surface.AddComponent<MeshFilter>().sharedMesh = displayMesh;
            surface.AddComponent<MeshRenderer>().sharedMaterial = display;
            heading = Label(new Vector3(-3.37f, 4.74f, -.078f), .098f);
            standings = Label(new Vector3(.13f, 4.05f, -.078f), .081f);
            roomCount = Label(new Vector3(-3.37f, 2.24f, -.078f), .069f);
            Draw(null);
        }

        TextMesh Label(Vector3 position, float size)
        {
            var text = new GameObject("Race board caption").AddComponent<TextMesh>();
            text.transform.SetParent(transform, false);
            text.transform.localPosition = position;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.fontSize = 48;
            text.characterSize = size;
            text.anchor = TextAnchor.UpperLeft;
            text.color = new Color32(205, 237, 243, 255);
            return text;
        }

        void Update()
        {
            if (!driver || (transform.position - driver.position).sqrMagnitude > 90 * 90 ||
                Time.unscaledTime < nextFrame) return;
            nextFrame = Time.unscaledTime + .22f;
            if (frame == rooms.LiveRace && displayedCount == rooms.PlayerCount && displayedNames == rooms.PlayerNames) return;
            frame = rooms.LiveRace;
            Draw(frame);
        }

        void Draw(FriendRooms.WatchState watch)
        {
            System.Array.Fill(pixels, Background);
            for (int i = 0; i < 150; i++)
            {
                float angle = i * Mathf.PI * 2 / 150;
                Plot(Width / 2 + (int)(Mathf.Cos(angle) * 72), Height / 2 + (int)(Mathf.Sin(angle) * 36), 1, Track);
            }
            heading.text = watch?.drivers == null ? "LAKESIDE RACE BOARD" :
                watch.countdown > 0 ? $"LIVE · START IN {watch.countdown}" : "LIVE · RIDGE CIRCUIT";
            displayedCount = rooms.PlayerCount;
            displayedNames = rooms.PlayerNames;
            roomCount.text = displayedCount == 1 ? "1 DRIVER ONLINE" : $"{displayedCount} DRIVERS ONLINE";
            if (watch?.drivers == null) standings.text = displayedCount == 0 ? "No live race" : displayedNames;
            else
            {
                var lines = new System.Text.StringBuilder();
                for (int i = 0; i < watch.drivers.Length; i++)
                {
                    var racer = watch.drivers[i];
                    int x = Width / 2 + (int)((racer.x + 1600) * 72 / 112);
                    int y = Height / 2 + (int)(racer.z * 36 / 70);
                    Plot(x, y, 3, FriendRooms.PaintFor(racer.color));
                    string name = racer.name ?? "Driver";
                    if (name.Length > 12) name = name.Substring(0, 12);
                    lines.Append(i + 1).Append("  ").Append(name).Append(racer.finished >= 0 ? "  " : "  Gate ")
                        .AppendLine(racer.finished >= 0 ? $"{racer.finished:F1}s" : $"{racer.gate}/4");
                }
                standings.text = lines.ToString();
            }
            screen.SetPixels32(pixels);
            screen.Apply(false, false);
        }

        void Plot(int x, int y, int radius, Color32 color)
        {
            for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
                if (dx * dx + dy * dy <= radius * radius &&
                    (uint)(x + dx) < Width && (uint)(y + dy) < Height)
                    pixels[(y + dy) * Width + x + dx] = color;
        }

        void OnDestroy()
        {
            Destroy(screen);
            Destroy(display);
            Destroy(housing);
            Destroy(displayMesh);
        }
    }
}
