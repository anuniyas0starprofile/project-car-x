using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Roadster
{
    public sealed class FriendRooms : MonoBehaviour
    {
        [Serializable]
        sealed class Peer
        {
            public string id, name, color;
            public float x, y, z, qx, qy, qz, qw;
            public float poseTime;
        }

        [Serializable]
        sealed class RaceState
        {
            public string id, route;
            public int lane, gate, start, total, position, drivers;
            public float countdown;
            public bool finished;
        }

        [Serializable]
        sealed class Snapshot
        {
            public Peer[] peers;
            public Peer[] drivers;
            public LobbyState lobby;
            public RaceState race;
            public int count;
            public float seconds;
            public float transit;
            public WatchState watch;
        }

        [Serializable]
        sealed class LobbyState
        {
            public Peer self;
        }

        [Serializable]
        public sealed class WatchState
        {
            public int countdown;
            public WatchDriver[] drivers;
        }

        [Serializable]
        public sealed class WatchDriver
        {
            public string name, color;
            public float x, z, finished;
            public int gate;
        }

        sealed class RemoteCar
        {
            public Transform model;
            public TrafficContact contact;
            public string name;
            public Vector3 position;
            public Vector3 velocity;
            public float sampleTime, sampleAge;
            public Quaternion orientation;
            public int color = -1;
            public Renderer[] shell;
        }

        static readonly string[] PaintNames = { "silver", "cyan", "red", "gold", "blue", "green" };
        static readonly Color32[] PaintColors = { new(174, 191, 200, 255), new(35, 170, 175, 255),
            new(198, 45, 50, 255), new(233, 171, 45, 255), new(66, 109, 203, 255), new(56, 143, 97, 255) };
        readonly Dictionary<string, RemoteCar> cars = new();
        readonly List<string> removed = new();
        readonly HashSet<string> seen = new();
        SwissPrototype game;
        GameObject body;
        Material rubber, wheelAlloy;
        Material headlamps, tailLamps;
        Material[] coachworkMaterials;
        Camera view;
        Renderer[] localShell;
        MaterialPropertyBlock properties;
        int chosenColor = -1;
        bool nightLights;
        GUIStyle nameTag;
        float nextSend, lastReply, clockOffset;
        public int PaintIndex => chosenColor;
        public int PaintCount => PaintNames.Length;
        public bool Connected { get; private set; }
        public int PlayerCount { get; private set; }
        public string PlayerNames { get; private set; } = "";
        public WatchState LiveRace { get; private set; }
        public float RoomSeconds => Time.unscaledTime + clockOffset;

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void RoadsterRoomsSync(int active, float x, float y, float z,
            float qx, float qy, float qz, float qw);
        [DllImport("__Internal")] static extern IntPtr RoadsterRoomsReceive();
        [DllImport("__Internal")] static extern void RoadsterRoomsFree(IntPtr buffer);
        [DllImport("__Internal")] static extern int RoadsterRoomsColor();
        [DllImport("__Internal")] static extern void RoadsterRoomsSelectColor(int color);
        [DllImport("__Internal")] static extern void RoadsterOpenLobby();
        [DllImport("__Internal")] static extern void RoadsterJoinMultiplayer();
        [DllImport("__Internal")] static extern void RoadsterLeaveLobby();
#endif

        public void Configure(SwissPrototype prototype, GameObject model, Shader shader, Camera camera)
        {
            game = prototype;
            body = model;
            view = camera;
            coachworkMaterials = RoadsterAssembler.CoachworkMaterials(shader);
            rubber = new Material(shader) { color = new Color(.055f, .06f, .071f) };
            wheelAlloy = new Material(shader) { color = new Color(.35f, .39f, .43f) };
            headlamps = new Material(shader) { color = new Color(.73f, .86f, .91f) };
            tailLamps = new Material(shader) { color = new Color(.66f, .035f, .07f) };
            headlamps.EnableKeyword("_EMISSION");
            tailLamps.EnableKeyword("_EMISSION");
            localShell = game.Car.transform.Find("Blender coachwork").GetComponentsInChildren<Renderer>();
            properties = new MaterialPropertyBlock();
            SelectPaint(Mathf.Clamp(PlayerPrefs.GetInt("Roadster.GaragePaint"), 0, PaintNames.Length - 1));
#if UNITY_WEBGL && !UNITY_EDITOR
            WebGLInput.captureAllKeyboardInput = false;
            Application.runInBackground = true;
#endif
        }

        public string PaintLabel(int index) => PaintNames[index];
        public Color PaintSwatch(int index) => PaintColors[index];
        public static Color32 PaintFor(string name) => PaintColors[Mathf.Max(0, Array.IndexOf(PaintNames, name))];

        public void SelectPaint(int index)
        {
            chosenColor = index;
            SetPaint(localShell, index);
            PlayerPrefs.SetInt("Roadster.GaragePaint", index);
#if UNITY_WEBGL && !UNITY_EDITOR
            RoadsterRoomsSelectColor(index);
#endif
        }

        public void OpenLobby()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            RoadsterOpenLobby();
#endif
        }

        public void JoinMultiplayer()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            RoadsterJoinMultiplayer();
#endif
        }

        public void LeaveLobby()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            RoadsterLeaveLobby();
#endif
        }

        void Update()
        {
            if (nightLights != game.Conditions.NightLights)
            {
                nightLights = game.Conditions.NightLights;
                headlamps.SetColor("_EmissionColor", nightLights ? new Color(1.35f, 1.9f, 2.75f) : Color.black);
                tailLamps.SetColor("_EmissionColor", nightLights ? new Color(1.5f, .065f, .04f) : Color.black);
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            int localColor = Mathf.Clamp(RoadsterRoomsColor(), 0, PaintColors.Length - 1);
            if (localColor != chosenColor)
                SelectPaint(localColor);
            if (Time.unscaledTime >= nextSend)
            {
                nextSend = Time.unscaledTime + .16f;
                Transform car = game.Car.transform;
                Vector3 position = car.position;
                Quaternion rotation = car.rotation;
                RoadsterRoomsSync(game.State == SwissPrototype.SessionState.Arrival ? 0 : 1,
                    position.x, position.y, position.z, rotation.x, rotation.y, rotation.z, rotation.w);
            }
            IntPtr buffer = RoadsterRoomsReceive();
            if (buffer != IntPtr.Zero)
            {
                string json = Marshal.PtrToStringUTF8(buffer);
                RoadsterRoomsFree(buffer);
                Apply(JsonUtility.FromJson<Snapshot>(json));
            }
#endif
            if (Connected && !game.InRace && Time.unscaledTime - lastReply > 8) Apply(new Snapshot());
        }

        void FixedUpdate()
        {
            float blend = 1 - Mathf.Exp(-20 * Time.fixedDeltaTime);
            float sinceReply = Time.unscaledTime - lastReply;
            foreach (RemoteCar car in cars.Values)
            {
                Transform model = car.model;
                float prediction = Mathf.Clamp(car.sampleAge + sinceReply, 0, .25f);
                Vector3 target = car.position + car.velocity * prediction;
                float amount = (model.position - car.position).sqrMagnitude > 1600 ? 1 : blend;
                var pose = new Pose(Vector3.Lerp(model.position, target, amount),
                    Quaternion.Slerp(model.rotation, car.orientation, amount));
                car.contact.Move(pose, game.Car.transform.position);
            }
        }

        void Apply(Snapshot snapshot)
        {
            if (snapshot == null) return;
            lastReply = Time.unscaledTime;
            Connected = snapshot.count > 0;
            PlayerCount = snapshot.count;
            PlayerNames = BoardRoster(snapshot);
            LiveRace = snapshot.watch;
            if (Connected) clockOffset = snapshot.seconds - Time.unscaledTime;
            RaceState race = snapshot.race;
            game.SetRoomRace(race?.id, race?.lane ?? 0, race?.gate ?? 0, race?.countdown ?? 0,
                race?.finished ?? false, race?.route, race?.start ?? 0, race?.total ?? 4,
                race?.position ?? 0, race?.drivers ?? 0);
            seen.Clear();
            if (snapshot.peers != null)
            foreach (Peer peer in snapshot.peers)
            {
                var position = new Vector3(peer.x, peer.y, peer.z);
                var rotation = new Quaternion(peer.qx, peer.qy, peer.qz, peer.qw);
                if (!cars.TryGetValue(peer.id, out RemoteCar car))
                {
                    Transform model = CreateCar(peer.name, position, rotation);
                    car = new RemoteCar { model = model, name = peer.name, contact = new TrafficContact(model, 1.76f, 1.07f, 3.9f) };
                    car.shell = car.model.GetChild(0).GetComponentsInChildren<Renderer>();
                    cars.Add(peer.id, car);
                }
                else if (peer.poseTime != car.sampleTime)
                {
                    float elapsed = peer.poseTime - car.sampleTime;
                    Vector3 travel = position - car.position;
                    car.velocity = car.sampleTime > 0 && elapsed > .025f && elapsed < .8f &&
                        travel.sqrMagnitude <= Mathf.Pow(125 * elapsed, 2)
                        ? travel / elapsed : Vector3.zero;
                }
                car.sampleTime = peer.poseTime;
                car.sampleAge = peer.poseTime > 0 ? Mathf.Max(0, snapshot.seconds - peer.poseTime) + snapshot.transit : 0;
                int color = Mathf.Max(0, Array.IndexOf(PaintNames, peer.color));
                if (color != car.color)
                {
                    SetPaint(car.shell, color);
                    car.color = color;
                }
                car.position = position;
                car.orientation = rotation;
                car.name = peer.name;
                seen.Add(peer.id);
            }
            removed.Clear();
            foreach (string id in cars.Keys) if (!seen.Contains(id)) removed.Add(id);
            foreach (string id in removed)
            {
                Destroy(cars[id].model.gameObject);
                cars.Remove(id);
            }
        }

        static string BoardRoster(Snapshot snapshot)
        {
            if (snapshot.count == 0) return "";
            var names = new List<string>(4);
            if (snapshot.lobby?.self?.name is string self) names.Add(self);
            if (snapshot.drivers != null)
                foreach (Peer driver in snapshot.drivers)
                {
                    if (names.Count == 4) break;
                    names.Add(driver.name);
                }
            return string.Join("\n", names);
        }

        void SetPaint(Renderer[] shell, int color)
        {
            properties.SetColor("_BaseColor", PaintColors[color]);
            foreach (Renderer part in shell)
                if (RoadsterAssembler.IsPaintable(part)) part.SetPropertyBlock(properties);
        }

        Transform CreateCar(string driver, Vector3 position, Quaternion orientation)
        {
            var root = new GameObject("Friend car: " + driver).transform;
            root.SetParent(transform, false);
            root.SetPositionAndRotation(position, orientation);
            var coachwork = Instantiate(body, root, false);
            RoadsterAssembler.DressCoachwork(coachwork.transform, coachworkMaterials);
            foreach (var part in coachwork.GetComponentsInChildren<Collider>()) part.enabled = false;
            var tires = new StageGeometry();
            var hubs = new StageGeometry();
            for (int side = -1; side <= 1; side += 2)
            for (int axle = -1; axle <= 1; axle += 2)
            {
                var center = new Vector3(side * .89f, .36f, axle * 1.31f);
                RoadsterAssembler.AddWheelRing(tires, center, .249f, .36f, .127f);
                RoadsterAssembler.AddWheelRing(hubs, center, 0, .25f, .132f);
            }
            tires.Create("Friend car tires", root, rubber);
            hubs.Create("Friend car wheel hubs", root, wheelAlloy);
            var front = new StageGeometry();
            var back = new StageGeometry();
            for (int side = -1; side <= 1; side += 2)
            {
                front.Box(new Vector3(side * .647f, .622f, 2.079f),
                    new Vector3(.38f, .071f, .076f), Quaternion.Euler(0, side * 14, side * 8));
                back.Box(new Vector3(side * .45f, .698f, -2.109f),
                    new Vector3(.82f, .059f, .041f), Quaternion.identity);
            }
            front.Create("Friend car headlights", root, headlamps, shadows: false);
            back.Create("Friend car tail lamps", root, tailLamps, shadows: false);
            return root;
        }

        void OnGUI()
        {
            if (game.State != SwissPrototype.SessionState.Driving) return;
            nameTag ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };
            nameTag.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .023f), 13, 26);
            foreach (RemoteCar car in cars.Values)
            {
                Vector3 position = car.model.position;
                if ((position - view.transform.position).sqrMagnitude > 10000) continue;
                Vector3 point = view.WorldToScreenPoint(position + Vector3.up * 2.2f);
                if (point.z <= 0 || point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height) continue;
                var label = new GUIContent(car.name);
                float width = nameTag.CalcSize(label).x + 12;
                var box = new Rect(point.x - width * .5f, Screen.height - point.y - 14, width, 28);
                Color old = GUI.color;
                GUI.color = new Color(.055f, .11f, .15f, .85f);
                GUI.DrawTexture(box, Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(box, label, nameTag);
                GUI.color = old;
            }
        }

        void OnDestroy()
        {
            if (coachworkMaterials != null)
                foreach (Material material in coachworkMaterials) Destroy(material);
            Destroy(rubber);
            Destroy(wheelAlloy);
            Destroy(headlamps);
            Destroy(tailLamps);
        }
    }
}
