using UnityEngine;

namespace Roadster
{
    public sealed class TourAudio : MonoBehaviour
    {
        const string SettingsKey = "Roadster.Audio.";
        SwissPrototype game;
        AudioSource motor, exhaust, ambience, ignition, music;
        FlightRig.DriveMode previousMode;
        bool enabledByPlayer;

        public float Master { get; set; }
        public float Vehicle { get; set; }
        public float Ambience { get; set; }
        public float Music { get; set; }
        public bool Muted { get; private set; }

        public void Configure(SwissPrototype prototype)
        {
            game = prototype;
            Master = Mathf.Clamp01(PlayerPrefs.GetFloat(SettingsKey + "Master", .82f));
            Vehicle = Mathf.Clamp01(PlayerPrefs.GetFloat(SettingsKey + "Vehicle", .78f));
            Ambience = Mathf.Clamp01(PlayerPrefs.GetFloat(SettingsKey + "Ambience", .62f));
            Music = Mathf.Clamp01(PlayerPrefs.GetFloat(SettingsKey + "Music", .60f));
            Muted = PlayerPrefs.GetInt(SettingsKey + "Muted", 0) != 0;
            motor = Source("ElectricMotor", true);
            exhaust = Source("SustainedThruster", true);
            ambience = Source("AlpineAmbience", true);
            ignition = Source("ThrusterIgnition", false);
            music = Source("VelvetOrbit", true);
#if !UNITY_WEBGL || UNITY_EDITOR
            music.Play();
#endif
        }

        AudioSource Source(string clipName, bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0;
            source.volume = 0;
            source.clip = Resources.Load<AudioClip>("RoadsterAudio/" + clipName);
            return source;
        }

        public void Enable()
        {
            if (enabledByPlayer) return;
            enabledByPlayer = true;
            motor.Play();
            exhaust.Play();
            ambience.Play();
            if (!music.isPlaying) music.Play();
        }

        public void ToggleMute()
        {
            Enable();
            Muted = !Muted;
            Save();
        }

        public void Save()
        {
            PlayerPrefs.SetFloat(SettingsKey + "Master", Master);
            PlayerPrefs.SetFloat(SettingsKey + "Vehicle", Vehicle);
            PlayerPrefs.SetFloat(SettingsKey + "Ambience", Ambience);
            PlayerPrefs.SetFloat(SettingsKey + "Music", Music);
            PlayerPrefs.SetInt(SettingsKey + "Muted", Muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        void Update()
        {
            float blend = 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime);
            float master = Muted ? 0 : Master;
            Mix(music, Music, master, 1, blend);
            if (!enabledByPlayer) return;
            bool driving = game.State == SwissPrototype.SessionState.Driving;
            var flight = game.Flight;
            float speed = Mathf.Clamp01(game.Car.SpeedKph / 150);
            float load = game.Car.MotorLoad;
            float motorGain = driving && flight.Mode == FlightRig.DriveMode.Road
                ? (.06f + .23f * Mathf.Sqrt(load) + .19f * speed) * Vehicle : 0;
            float exhaustGain = driving ? (.36f * flight.ThrustLevel + .16f * Mathf.Sqrt(flight.ThrustLevel)) * Vehicle : 0;
            float ambientGain = (.36f + (driving ? .21f * speed + .15f * Mathf.InverseLerp(0, 48, flight.HeightAboveGround) : 0))
                * Ambience;
            Mix(motor, motorGain, master, .80f + 1.12f * speed + .12f * load, blend);
            Mix(exhaust, exhaustGain, master, .88f + .27f * flight.ThrustLevel, blend);
            Mix(ambience, ambientGain, master, 1, blend);

            ignition.volume = driving ? .68f * Vehicle * master : 0;
            bool launching = flight.Mode == FlightRig.DriveMode.Jump ||
                flight.Mode == FlightRig.DriveMode.Experimental && previousMode == FlightRig.DriveMode.Road;
            if (driving && launching && flight.Mode != previousMode) ignition.Play();
            previousMode = flight.Mode;
        }

        static void Mix(AudioSource source, float gain, float master, float pitch, float blend)
        {
            source.volume = master > 0 ? Mathf.Lerp(source.volume, gain * master, blend) : 0;
            source.pitch = Mathf.Lerp(source.pitch, pitch, blend);
        }
    }
}
