using UnityEngine;

namespace Roadster
{
    public sealed class SwissPrototype : MonoBehaviour
    {
        [SerializeField] Shader surfaceShader;
        [SerializeField] Material alpineSky;
        [SerializeField] GameObject bodyModel;

        DriveInput input;
        ChaseRig chase;
        RoadVehicle car;
        AlpineNetwork network;
        int startRoad;
        float nextRoadReadout;
        SessionState audioReturnState;
        bool refueling;
        InvitationTrack track;
        string raceId;
        Pose raceReturn;
        int raceLane, raceGates, raceTotal, racePosition, raceDrivers;
        float raceCountdown;
        bool raceFinished;

        public RoadVehicle Car => car;
        public FlightRig Flight { get; private set; }
        public TourAudio Audio { get; private set; }
        public PedestrianLife People { get; private set; }
        public FriendRooms Rooms { get; private set; }
        public WorldConditions Conditions { get; private set; }
        public TouchDrive Touch => input.Touch;
        public AlpineNetwork Network => network;
        public string CurrentRoad { get; private set; }
        public string CameraView => chase.ViewName;
        public SessionState State { get; private set; }
        public bool InRace => !string.IsNullOrEmpty(raceId);
        public string RaceCaption => raceFinished ? "Finished · Results in Friends" : raceCountdown > 0
            ? "Start in " + Mathf.CeilToInt(raceCountdown) : $"P{racePosition}/{raceDrivers} · Gate {raceGates + 1}/{raceTotal}";
        public Vector2 RaceMapRadius => track.MapRadius;
        public FuelService FuelStatus { get; private set; }
        public enum SessionState { Arrival, Driving, Paused, AudioSettings }
        public enum FuelService { Away, Park, Ready, Refueling, Full }
        public enum VisualQuality { Auto, Sharp, Smooth }
        public VisualQuality Graphics { get; private set; }
#if UNITY_STANDALONE_WIN
        PcTourGraphics pcGraphics;
        public string GraphicsLabel => Graphics == VisualQuality.Auto ? "LOW" :
            Graphics == VisualQuality.Sharp ? "MEDIUM" : "HIGH";
#else
        public string GraphicsLabel => Graphics.ToString().ToUpperInvariant();
#endif

        public void Configure(Shader shader, Material sky, GameObject vehicle)
        {
            surfaceShader = shader;
            alpineSky = sky;
            bodyModel = vehicle;
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
#if UNITY_STANDALONE_WIN
            Graphics = (VisualQuality)Mathf.Clamp(PlayerPrefs.GetInt("Roadster.PC.Graphics", 1), 0, 2);
#else
            Graphics = (VisualQuality)Mathf.Clamp(PlayerPrefs.GetInt("Roadster.Graphics"), 0, 2);
#endif
#if (!UNITY_WEBGL || UNITY_EDITOR) && !UNITY_STANDALONE_WIN
            ApplyVisualQuality();
#endif
            Time.timeScale = 1;
            RenderSettings.skybox = new Material(alpineSky);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.64f, .77f, .86f);
            RenderSettings.ambientEquatorColor = new Color(.55f, .63f, .66f);
            RenderSettings.ambientGroundColor = new Color(.32f, .39f, .40f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .00165f;
            RenderSettings.fogColor = new Color(.61f, .76f, .85f);

            network = new AlpineNetwork();
            var landscape = new SwissLandscape(network, transform, surfaceShader);
            landscape.Generate();
#if UNITY_STANDALONE_WIN
            var bakedWorld = FindAnyObjectByType<PcBakedWorld>();
            Light bakedSun = bakedWorld ? bakedWorld.Bind(transform) : null;
#endif
            input = gameObject.AddComponent<DriveInput>();
            CurrentRoad = network.Roads[0].Name;
            car = RoadsterAssembler.Create(transform, bodyModel, surfaceShader, input, StartPose());
            Flight = car.GetComponent<FlightRig>();
            input.Configure(Flight);
            var cameraObject = new GameObject("Drive camera");
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = .15f;
            camera.farClipPlane = 810;
            cameraObject.AddComponent<AudioListener>();
            chase = cameraObject.AddComponent<ChaseRig>();
            chase.Configure(car);
            chase.Snap();

#if UNITY_STANDALONE_WIN
            var light = bakedSun ? bakedSun : new GameObject("Alpine afternoon").AddComponent<Light>();
#else
            var light = new GameObject("Alpine afternoon").AddComponent<Light>();
#endif
            light.type = LightType.Directional;
            light.color = new Color(1, .92f, .80f);
            light.intensity = 1.24f;
            light.shadows = LightShadows.Soft;
            light.shadowBias = .12f;
            light.shadowNormalBias = .3f;
            light.transform.rotation = Quaternion.Euler(29, -43, 0);
            RenderSettings.sun = light;
            Rooms = gameObject.AddComponent<FriendRooms>();
            Rooms.Configure(this, bodyModel, surfaceShader, camera);
            var raceBoard = new GameObject("Lakeside Race Board").AddComponent<LakesideRaceBoard>();
            raceBoard.transform.SetParent(transform, false);
            raceBoard.Configure(landscape.RaceBoardPose(), Rooms, car.transform, surfaceShader);
            Conditions = gameObject.AddComponent<WorldConditions>();
            Conditions.Configure(Rooms, light, camera, landscape.RoadSurface, surfaceShader);
            Conditions.SetStreetLamps(landscape.LampPositions, landscape.LampLens);
            Conditions.FollowCar(car.transform);
            car.UseWeather(Conditions);
            var streets = gameObject.AddComponent<StreetLife>();
            streets.Configure(this, surfaceShader);

            Audio = gameObject.AddComponent<TourAudio>();
            Audio.Configure(this);
            People = gameObject.AddComponent<PedestrianLife>();
            People.Configure(this, streets, surfaceShader);
            streets.BindPedestrians(People);
            gameObject.AddComponent<TourHud>().Configure(this);
#if UNITY_STANDALONE_WIN
            var grass = gameObject.AddComponent<PcRoadsideGrass>();
            landscape.ConfigureGrass(grass, camera);
            pcGraphics = gameObject.AddComponent<PcTourGraphics>();
            pcGraphics.Configure(camera, light, Conditions, car, landscape.LakeSurface, grass);
            ApplyVisualQuality();
#endif
            SetState(SessionState.Arrival);
#if UNITY_WEBGL && !UNITY_EDITOR
            gameObject.AddComponent<WebRenderBudget>().Configure(this);
#endif
        }

        void LateUpdate()
        {
            if (Input.GetKeyDown(KeyCode.M)) Audio.ToggleMute();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (State == SessionState.AudioSettings)
                {
                    CloseAudioSettings();
                    return;
                }
                if (State == SessionState.Driving) SetState(SessionState.Paused);
                else if (State == SessionState.Paused) Begin();
            }
            if (State != SessionState.Driving)
            {
                if (State == SessionState.Arrival)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha1)) StartRoute(0);
                    else if (Input.GetKeyDown(KeyCode.Alpha2)) StartRoute(1);
                    else if (Input.GetKeyDown(KeyCode.Alpha3)) StartRoute(2);
                    else if (Input.GetKeyDown(KeyCode.Alpha4)) StartRoute(3);
                    else if (Input.GetKeyDown(KeyCode.Alpha5)) StartRoute(4);
                    else if (Input.GetKeyDown(KeyCode.Alpha6)) StartRoute(5);
                    else if (Input.GetKeyDown(KeyCode.Alpha7)) StartRoute(6);
                    else if (Input.GetKeyDown(KeyCode.Return)) StartRoute(0);
                }
                else if (State == SessionState.Paused && Input.GetKeyDown(KeyCode.Return)) Begin();
                return;
            }

            if (input.CameraPressed) ChangeCamera();
            if (InRace)
            {
                if (input.ResetPressed || InvitationTrack.Outside(car.transform.position)) Recover(track.Spawn(raceLane, raceGates));
                CurrentRoad = track.Title;
                return;
            }
            Vector3 position = car.transform.position;
            if (input.ResetPressed || position.y < AlpineNetwork.WaterLevel - 2 ||
                AlpineNetwork.Outside(position, 12))
            {
                var closest = network.Closest(position);
                Pose reference = closest.Pose;
                if (closest.Road.IsUrban)
                {
                    // At the end of a street, give both axles room on the pavement.
                    const float clearance = 6;
                    float along = Mathf.Lerp(closest.Road.Distance[closest.Index],
                        closest.Road.Distance[closest.Index + 1], closest.Progress);
                    reference = closest.Road.PoseAtDistance(
                        Mathf.Clamp(along, clearance, closest.Road.Length - clearance));
                }
                if (Vector3.Dot(car.transform.forward, reference.rotation * Vector3.forward) < 0)
                    reference.rotation *= Quaternion.Euler(0, 180, 0);
                Recover(ClearRoadPose(closest, reference));
            }
            UpdateFuelService();
            if (Time.time >= nextRoadReadout)
            {
                nextRoadReadout = Time.time + .22f;
                var closest = network.Closest(car.transform.position);
                CurrentRoad = closest.Distance <= 24 ? closest.Road.Name : "Swiss Alps";
            }
        }

        void UpdateFuelService()
        {
            FuelStatus = FuelService.Away;
            if (Flight.Mode == FlightRig.DriveMode.Road)
            {
                foreach (FlightFuelStop stop in network.FuelStops)
                {
                    if (!stop.Contains(car.transform.position)) continue;
                    FuelStatus = !car.StoppedOnWheels ? FuelService.Park
                        : Flight.Fuel >= 1 ? FuelService.Full : FuelService.Ready;
                    break;
                }
            }

            if (FuelStatus != FuelService.Ready)
            {
                refueling = false;
                return;
            }
            if (input.RefuelPressed) StartRefueling();
            if (!refueling) return;
            Flight.RefillFuel(Time.deltaTime / 2.5f);
            FuelStatus = Flight.Fuel >= 1 ? FuelService.Full : FuelService.Refueling;
        }

        public void StartRefueling()
        {
            if (State == SessionState.Driving && FuelStatus == FuelService.Ready) refueling = true;
        }

        Pose StartPose() => LanePose(network.StartPose(startRoad));

        static Pose LanePose(Pose pose)
        {
            Vector3 forward = pose.rotation * Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            pose.position += Vector3.up * .19f + right * 2.12f;
            return pose;
        }

        static readonly float[] RecoveryOffsets = { 7, -7, 14, -14 };

        static Pose ClearRoadPose(AlpineNetwork.RoadHit hit, Pose reference)
        {
            Pose original = LanePose(reference);
            if (ClearRecoverySpace(original)) return original;
            AlpineRoute road = hit.Road;
            float distance = Mathf.Lerp(road.Distance[hit.Index], road.Distance[hit.Index + 1], hit.Progress);
            foreach (float offset in RecoveryOffsets)
            {
                float sample = road.IsLoop ? Mathf.Repeat(distance + offset, road.Length) :
                    Mathf.Clamp(distance + offset, 6, road.Length - 6);
                Pose candidate = road.PoseAtDistance(sample);
                if (Vector3.Dot(candidate.rotation * Vector3.forward, reference.rotation * Vector3.forward) < 0)
                    candidate.rotation *= Quaternion.Euler(0, 180, 0);
                candidate = LanePose(candidate);
                if (ClearRecoverySpace(candidate)) return candidate;
            }
            return original;
        }

        static bool ClearRecoverySpace(Pose pose)
        {
            Vector3 center = pose.position + pose.rotation * Vector3.up * .76f;
            return !Physics.CheckBox(center, new Vector3(.9f, .57f, 1.96f), pose.rotation,
                1 | (1 << TrafficContact.Layer), QueryTriggerInteraction.Ignore);
        }

        void Recover(Pose pose)
        {
            refueling = false;
            FuelStatus = FuelService.Away;
            car.Recover(pose.position, pose.rotation);
            chase.Snap();
        }

        public void ChangeCamera() => chase.Cycle();

        public void CycleGraphics()
        {
            Graphics = (VisualQuality)(((int)Graphics + 1) % 3);
#if UNITY_STANDALONE_WIN
            PlayerPrefs.SetInt("Roadster.PC.Graphics", (int)Graphics);
#else
            PlayerPrefs.SetInt("Roadster.Graphics", (int)Graphics);
#endif
#if !UNITY_WEBGL || UNITY_EDITOR
            ApplyVisualQuality();
#endif
        }

        void ApplyVisualQuality()
        {
#if UNITY_STANDALONE_WIN
            pcGraphics?.SetLevel((int)Graphics);
#else
            if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is
                UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset pipeline)
                pipeline.renderScale = Graphics == VisualQuality.Sharp ? 1 : Graphics == VisualQuality.Smooth ? .69f : .8f;
#endif
        }

        public void ExitTour()
        {
            Audio.Save();
            Rooms.LeaveLobby();
#if !UNITY_WEBGL && !UNITY_EDITOR
            Application.Quit();
#endif
        }

        public void SetRoomRace(string id, int lane, int gates, float countdown, bool finished,
            string route, int start, int total, int position, int drivers)
        {
            if (string.IsNullOrEmpty(id))
            {
                if (!InRace) return;
                track.SetVisible(false);
                raceId = null;
                input.FlightAllowed = true;
                input.JumpAllowed = true;
                Recover(raceReturn);
                Begin();
                return;
            }
            raceLane = lane;
            raceGates = gates;
            raceCountdown = countdown;
            raceFinished = finished;
            raceTotal = total;
            racePosition = position;
            raceDrivers = drivers;
            if (id != raceId)
            {
                raceReturn = new Pose(car.transform.position, car.transform.rotation);
                raceId = id;
                if (track == null || track.Route != route || track.StartingPoint != start)
                {
                    track?.Destroy();
                    track = new InvitationTrack(transform, surfaceShader, route ?? "ridge", start);
                }
                track.SetVisible(true);
                input.FlightAllowed = track.FlightAllowed;
                input.JumpAllowed = track.JumpAllowed;
                if (track.FlightAllowed || track.JumpAllowed) Flight.RefillFuel(1);
                chase.Preview = false;
                Recover(track.Spawn(raceLane, 0));
                Begin();
            }
            input.Locked = State != SessionState.Driving || raceCountdown > 0;
        }
        public void Begin()
        {
            Audio.Enable();
            SetState(SessionState.Driving);
        }
        public void Pause() => SetState(SessionState.Paused);

        public void OpenAudioSettings()
        {
            audioReturnState = State;
            Audio.Enable();
            SetState(SessionState.AudioSettings);
        }

        public void CloseAudioSettings()
        {
            Audio.Save();
            SetState(audioReturnState);
        }
        public void StartRoute(int index)
        {
            startRoad = index;
            Restart();
        }

        public void Restart()
        {
            if (InRace)
            {
                Recover(track.Spawn(raceLane, raceGates));
                Begin();
                return;
            }
            chase.Preview = false;
            Recover(StartPose());
            CurrentRoad = network.StartRoad(startRoad).Name;
            nextRoadReadout = 0;
            car.Recharge();
            Begin();
        }
        public void ReturnToTitle()
        {
            if (InRace) { Begin(); return; }
            Recover(StartPose());
            car.Recharge();
            SetState(SessionState.Arrival);
        }

        void SetState(SessionState next)
        {
            State = next;
            chase.Preview = next == SessionState.Arrival ||
                next == SessionState.AudioSettings && audioReturnState == SessionState.Arrival;
            input.Locked = next != SessionState.Driving || InRace && raceCountdown > 0;
            bool paused = next == SessionState.Paused ||
                next == SessionState.AudioSettings && audioReturnState == SessionState.Paused;
            Time.timeScale = paused ? 0 : 1;
        }

        void OnDestroy() => Time.timeScale = 1;
    }
}


