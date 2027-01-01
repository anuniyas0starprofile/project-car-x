using System.Collections.Generic;
using UnityEngine;

namespace Roadster
{
    public sealed class PedestrianLife : MonoBehaviour
    {
        enum Activity { Walk, Wait, Talk, Phone, Bench }
        public enum Density { Off, Low, Standard, High }
        const string DensityKey = "Roadster.PeopleDensity";
        static readonly string[] Models = { "01_Sundress", "02_Resort", "03_Jogger", "04_Business", "05_Older", "06_Denim" };
        static readonly string[] Conversations = { "I’ll meet you by the station.", "The old town is just across the crossing.",
            "Shall we get a coffee?", "I think that’s our bus." };
        static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");
        static readonly int WalkState = Animator.StringToHash("Locomotion");
        static readonly int ChatState = Animator.StringToHash("Talk");
        static readonly int PhoneState = Animator.StringToHash("Phone");
        static readonly int BenchState = Animator.StringToHash("Sit");
        static readonly int FleeState = Animator.StringToHash("Flee");
        const float ThinkInterval = .12f;

        sealed class Person
        {
            public Transform Body;
            public Animator Animator;
            public CityFootpaths Area;
            public readonly List<int> Route = new();
            public int Variant, Node, Index, Destination, Signal = -1, State = -1;
            public Activity Activity;
            public Vector3 Target, Look;
            public float Pace, Speed, Ground, Until, StepTime;
            public bool Crossing, Blocked, Startled;
            public Transform[] UpperArms, Forearms, Hands, Feet;
#if UNITY_STANDALONE_WIN
            public PcPedestrianPose Visual;
#endif
        }

        readonly List<Person> people = new();
        readonly List<CityFootpaths> districts = new();
        readonly GameObject[] models = new GameObject[Models.Length];
        readonly HashSet<int> occupied = new();
        SwissPrototype game;
        StreetLife streets;
        Rigidbody driver;
        Camera view;
        AudioClip footfall;
        AudioSource[] channels;
        RuntimeAnimatorController controller;
        CityFootpaths district;
        float nextThink, nextPopulation;
        int serial, audioChannel;
        public Density Population { get; private set; }
#if UNITY_STANDALONE_WIN
        internal int GroundedAnimationFrames
        {
            get
            {
                int frames = 0;
                foreach (Person person in people) frames += person.Visual?.GroundedFrames ?? 0;
                return frames;
            }
        }

        internal void SetBenchmarkDensity(Density density)
        {
            Population = density;
            nextPopulation = 0;
        }
#endif

        public void Configure(SwissPrototype prototype, StreetLife streetTraffic, Shader shader)
        {
            game = prototype;
            streets = streetTraffic;
            driver = game.Car.GetComponent<Rigidbody>();
            view = Camera.main;
            Population = (Density)Mathf.Clamp(PlayerPrefs.GetInt(DensityKey, 2), 0, 3);
            controller = Resources.Load<RuntimeAnimatorController>("StreetPeople/StreetAnimator");
            for (int i = 0; i < Models.Length; i++)
                models[i] = Resources.Load<GameObject>("StreetPeople/Models/" + Models[i]);
            if (!controller || !models[0]) { enabled = false; return; }
            districts.Add(new CityFootpaths(AlpineNetwork.CityWest, AlpineNetwork.CityEast,
                AlpineNetwork.CitySouth, AlpineNetwork.CityNorth, 10, transform, shader, station: true));
            districts.Add(new CityFootpaths(AlpineNetwork.MetroWest, AlpineNetwork.MetroEast,
                AlpineNetwork.MetroSouth, AlpineNetwork.MetroNorth, 15, transform, shader));
            districts.Add(new CityFootpaths(AlpineNetwork.OldTownWest, AlpineNetwork.OldTownEast,
                AlpineNetwork.OldTownSouth, AlpineNetwork.OldTownNorth, 8, transform, shader));
            AlpineRoute pass = game.Network.Roads[1];
            int highest = 0;
            for (int i = 1; i < pass.SegmentCount; i++)
                if (pass.Center[i].y > pass.Center[highest].y) highest = i;
            districts.Add(new CityFootpaths(pass.GetPose(highest)));
            footfall = Resources.Load<AudioClip>("StreetPeople/Footstep");
            channels = new AudioSource[2];
            for (int i = 0; i < channels.Length; i++)
            {
                var source = new GameObject("Nearby pedestrian footsteps").AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                source.spatialBlend = 1;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 1;
                source.maxDistance = 12;
                channels[i] = source;
            }
        }

        public void CycleDensity()
        {
            Population = (Density)(((int)Population + 1) % 4);
            PlayerPrefs.SetInt(DensityKey, (int)Population);
            nextPopulation = 0;
        }

        void Update()
        {
            float time = Time.time;
            bool think = time >= nextThink;
            if (think)
            {
                nextThink = time + ThinkInterval;
                foreach (var area in districts) area.UpdateSignals(time);
            }
            if (game.State != SwissPrototype.SessionState.Driving || game.InRace || Population == Density.Off)
            {
                if (district != null) ClearDistrict();
                return;
            }
            if (time >= nextPopulation)
            {
                nextPopulation = time + .55f;
                UpdatePopulation();
            }
            if (district == null) return;
            if (think)
                foreach (Person person in people) if (person.Area != null) Think(person, time);
            foreach (Person person in people) if (person.Area != null) Move(person, time);
        }

        void UpdatePopulation()
        {
            Vector3 position = driver.position;
            CityFootpaths area = null;
            float best = float.MaxValue;
            foreach (CityFootpaths choice in districts)
            {
                float distance = (position - choice.Center).sqrMagnitude;
                if (distance < best && distance <= choice.Radius * choice.Radius)
                {
                    area = choice;
                    best = distance;
                }
            }
            if (area != district)
            {
                ClearDistrict();
                district = area;
            }
            if (district == null) return;
            int target = Population == Density.Low ? Mathf.CeilToInt(district.Population * .55f) :
                Population == Density.High ? Mathf.Min(22, Mathf.CeilToInt(district.Population * 1.4f)) : district.Population;
            int active = 0;
            occupied.Clear();
            foreach (Person person in people)
            {
                if (person.Area == null) continue;
                if (active >= target)
                {
                    person.Area = null;
                    person.Body.gameObject.SetActive(false);
                    continue;
                }
                occupied.Add(person.Node);
                active++;
            }
            for (int i = active; i < target; i++)
            {
                int pick = SelectSpawn(i, position);
                if (pick < 0) break;
                occupied.Add(pick);
                Spawn(pick, i);
            }
        }

        int SelectSpawn(int index, Vector3 player)
        {
            int count = district.Destinations.Count;
            if (count == 0) return -1;
            int offset = (index * 7 + 3) % count;
            int best = -1;
            float score = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                int node = district.Destinations[(offset + i) % count];
                if (occupied.Contains(node)) continue;
                float distance = (district.Nodes[node].Position - player).sqrMagnitude;
                if (distance < 28) continue;
                float weighted = distance * (1 + i * .018f);
                if (weighted >= score) continue;
                score = weighted;
                best = node;
            }
            return best;
        }

        void Spawn(int node, int index)
        {
            int variant = serial++ % Models.Length;
            Person person = null;
            foreach (Person candidate in people)
                if (candidate.Area == null && candidate.Variant == variant) { person = candidate; break; }
            if (person == null && people.Count < 22 && models[variant])
            {
                var body = Instantiate(models[variant], transform, false);
                body.name = "Pedestrian " + Models[variant];
                var animator = body.GetComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                ConfigureLods(body);
                var bones = body.GetComponentsInChildren<Transform>();
                Transform Find(string name) => System.Array.Find(bones, bone =>
                    bone.name.EndsWith(name, System.StringComparison.OrdinalIgnoreCase));
                people.Add(person = new Person
                {
                    Body = body.transform, Animator = animator, Variant = variant,
                    UpperArms = new[] { Find("LeftArm"), Find("RightArm") },
                    Forearms = new[] { Find("LeftForeArm"), Find("RightForeArm") },
                    Hands = new[] { Find("LeftHand"), Find("RightHand") },
                    Feet = new[] { Find("LeftFoot"), Find("RightFoot") }
                });
#if UNITY_STANDALONE_WIN
                person.Visual = new PcPedestrianPose(body.transform, bones, variant);
#endif
            }
            if (person == null)
                foreach (Person candidate in people)
                    if (candidate.Area == null) { person = candidate; break; }
            if (person == null) return;
            person.Area = district;
            person.Node = node;
            person.Route.Clear();
            person.Destination = -1;
            person.Index = 0;
            person.Crossing = person.Blocked = person.Startled = false;
            person.Signal = -1;
            person.Speed = 0;
            person.Pace = (person.Variant == 4 ? .86f : 1.02f) + index % 5 * .135f;
            float size = .96f + index % 6 * .033f;
            person.Body.localScale = new Vector3(size * (.94f + index % 3 * .05f), size, size);
            person.Body.SetPositionAndRotation(district.Nodes[node].Position, Quaternion.identity);
            person.Ground = Ground(person.Body.position);
            person.Target = person.Body.position;
            person.Body.gameObject.SetActive(true);
            person.State = -1;
            Arrive(person, Time.time, index);
        }

        void LateUpdate()
        {
            foreach (Person person in people)
            {
#if UNITY_STANDALONE_WIN
                if (person.Area != null && (person.Body.position - driver.position).sqrMagnitude <= 24 * 24)
                {
                    Vector3 look = person.Startled ? driver.position - person.Body.position : person.Look;
                    person.Visual?.Apply(person.Speed, person.Activity == Activity.Walk && !person.Blocked &&
                        person.Speed > .22f, look, Time.time);
                }
#endif
                if (person.Area == null || person.Activity != Activity.Walk || person.Speed < .22f ||
                    (person.Body.position - driver.position).sqrMagnitude > 55 * 55 ||
                    !person.Feet[0] || !person.Feet[1]) continue;
                float stride = Vector3.Dot(person.Feet[1].position - person.Feet[0].position, person.Body.forward);
                for (int side = 0; side < 2; side++)
                {
                    Transform shoulder = person.UpperArms[side], elbow = person.Forearms[side], hand = person.Hands[side];
                    if (!shoulder || !elbow || !hand) continue;
                    float sign = side == 0 ? 1 : -1;
                    float swing = Mathf.Clamp(stride * sign * 1.3f, -.56f, .56f);
                    float weight = Mathf.InverseLerp(.22f, .84f, person.Speed);
                    Vector3 hanging = person.Body.TransformDirection(new Vector3(-sign * .18f, -1, swing));
                    AlignArm(shoulder, elbow.position, hanging, weight);
                    Vector3 bend = person.Body.TransformDirection(new Vector3(sign * .08f, -1, swing + .24f));
                    AlignArm(elbow, hand.position, bend, weight);
                }
            }
        }

        static void AlignArm(Transform bone, Vector3 joint, Vector3 direction, float weight)
        {
            Quaternion correction = Quaternion.FromToRotation(joint - bone.position, direction);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, correction, weight) * bone.rotation;
        }

        static void ConfigureLods(GameObject body)
        {
            var meshes = body.GetComponentsInChildren<SkinnedMeshRenderer>();
            var groups = new[] { new List<Renderer>(), new List<Renderer>(), new List<Renderer>() };
            foreach (var mesh in meshes)
            {
                mesh.updateWhenOffscreen = false;
                int level = mesh.name.Contains("_LOD2") ? 2 : mesh.name.Contains("_LOD1") ? 1 : 0;
                groups[level].Add(mesh);
            }
            var lod = body.GetComponent<LODGroup>();
            if (!lod) lod = body.AddComponent<LODGroup>();
#if UNITY_STANDALONE_WIN
            lod.SetLODs(new[] { new LOD(.095f, groups[0].ToArray()), new LOD(.044f, groups[1].ToArray()),
                new LOD(.017f, groups[2].ToArray()) });
#else
            lod.SetLODs(new[] { new LOD(.13f, groups[0].ToArray()), new LOD(.054f, groups[1].ToArray()),
                new LOD(.017f, groups[2].ToArray()) });
#endif
            lod.localReferencePoint = Vector3.up * .85f;
            lod.size = 1.85f;
        }

        void ClearDistrict()
        {
            foreach (Person person in people)
            {
                if (person.Area == null) continue;
                person.Body.gameObject.SetActive(false);
                person.Area = null;
            }
            district = null;
        }

        void Arrive(Person person, float time, int seed)
        {
            var node = district.Nodes[person.Node];
            person.Signal = -1;
            person.Crossing = person.Blocked = person.Startled = false;
            person.Until = time + 3 + seed % 6;
            person.Target = node.Position;
            person.Look = node.Facing;
            person.Activity = node.Use switch
            {
                CityFootpaths.Place.Bench => Activity.Bench,
                CityFootpaths.Place.Square or CityFootpaths.Place.Shop => Activity.Talk,
                CityFootpaths.Place.Station when seed % 2 == 0 => Activity.Phone,
                CityFootpaths.Place.Transit when seed % 3 == 0 => Activity.Phone,
                _ => Activity.Wait
            };
            if (person.Activity == Activity.Talk)
            {
                foreach (Person partner in people)
                {
                    Vector3 direction = partner.Body.position - person.Body.position;
                    if (partner == person || partner.Area != district || direction.sqrMagnitude > 5 ||
                        partner.Activity == Activity.Walk || direction.sqrMagnitude < .5f) continue;
                    person.Look = direction;
                    partner.Look = -direction;
                    if (partner.Activity == Activity.Wait) partner.Activity = Activity.Talk;
                    break;
                }
            }
        }

        void Think(Person person, float time)
        {
            Vector3 position = person.Body.position;
            person.Ground = Ground(position);
            if (person.Activity != Activity.Walk)
            {
                if (Threat(position, .9f))
                {
                    person.Look = driver.position - position;
                    person.Until = Mathf.Min(person.Until, time + .55f);
                }
                if (time < person.Until) return;
                ChooseDestination(person, time);
                if (person.Activity != Activity.Walk) return;
            }

            int destination = person.Route[person.Index];
            var next = district.Nodes[destination];
            Vector3 flat = next.Position - position;
            flat.y = 0;
            if (flat.sqrMagnitude < .0625f)
            {
                person.Node = destination;
                person.Crossing = false;
                if (++person.Index >= person.Route.Count)
                {
                    Arrive(person, time, serial + destination + Mathf.FloorToInt(time));
                    return;
                }
                destination = person.Route[person.Index];
                next = district.Nodes[destination];
                flat = next.Position - position;
                flat.y = 0;
            }

            Vector3 direction = flat.normalized;
            person.Signal = district.Signal(person.Node, destination);
            Vector3 crossCenter = (district.Nodes[person.Node].Position + next.Position) * .5f;
            bool unsafeCrossing = person.Signal >= 0 && !person.Crossing &&
                (!CityFootpaths.Green(person.Signal, time) || Threat(crossCenter, 1.1f) ||
                    streets.TrafficApproaches(crossCenter, direction));
            if (person.Signal >= 0 && !unsafeCrossing) person.Crossing = true;
            person.Startled = Threat(position, .5f);
            Vector3 side = Vector3.Cross(Vector3.up, direction) * (person.Variant % 2 == 0 ? -.57f : .57f);
            Vector3 corridor = Vector3.Lerp(position, next.Position, Mathf.Clamp01(.9f / Mathf.Max(.05f, flat.magnitude)));
            bool blocked = Threat(corridor, .35f) || Physics.SphereCast(position + Vector3.up * .61f, .23f,
                direction, out _, .58f, 1 | (1 << TrafficContact.Layer), QueryTriggerInteraction.Ignore);
            bool passer = false;
            foreach (Person other in people)
            {
                if (person == other || other.Area == null || (other.Body.position - corridor).sqrMagnitude > .6f) continue;
                passer = true;
                break;
            }
            person.Target = passer && person.Signal < 0 && flat.sqrMagnitude > 3 ? next.Position + side : next.Position;
            person.Look = unsafeCrossing ? new Vector3(direction.z, 0, -direction.x) : direction;
            person.Blocked = unsafeCrossing || blocked;
        }

        void ChooseDestination(Person person, float time)
        {
            var choices = district.Destinations;
            int offset = (person.Node + serial + Mathf.FloorToInt(time)) % choices.Count;
            for (int i = 0; i < choices.Count; i++)
            {
                int proposed = choices[(offset + i) % choices.Count];
                if (proposed == person.Node || (district.Nodes[proposed].Use == CityFootpaths.Place.Bench &&
                    people.Exists(other => other != person && other.Area == district &&
                        (other.Node == proposed || other.Destination == proposed)))) continue;
                if (!district.Route(person.Node, proposed, person.Route) || person.Route.Count == 0) continue;
                person.Destination = proposed;
                person.Index = 0;
                person.Blocked = false;
                person.Activity = Activity.Walk;
                return;
            }
            person.Until = time + 1.2f;
        }

        void Move(Person person, float time)
        {
            Vector3 position = person.Body.position;
            bool walking = person.Activity == Activity.Walk && !person.Blocked;
            float want = walking ? person.Pace * (person.Startled && person.Variant != 4 ? 1.64f : 1) : 0;
            person.Speed = Mathf.MoveTowards(person.Speed, want, Time.deltaTime * (want > person.Speed ? 2 : 5));
            Vector3 target = person.Target;
            target.y = position.y;
            if (!person.Blocked) position = Vector3.MoveTowards(position, target, person.Speed * Time.deltaTime);
            position.y = Mathf.Lerp(position.y, person.Ground, Mathf.Min(1, Time.deltaTime * 12));
            person.Body.position = position;
            Vector3 look = person.Look;
            look.y = 0;
            if (look.sqrMagnitude > .015f)
                person.Body.rotation = Quaternion.RotateTowards(person.Body.rotation, Quaternion.LookRotation(look), 178 * Time.deltaTime);
            int state = person.Activity switch
            {
                Activity.Talk => ChatState,
                Activity.Phone => PhoneState,
                Activity.Bench => BenchState,
                _ => person.Startled && walking && person.Speed > 1.55f ? FleeState : WalkState
            };
            if (person.State != state)
            {
#if UNITY_STANDALONE_WIN
                float phase = state == WalkState ? (person.Variant * .193f + person.Node * .017f) % 1 : 0;
                person.Animator.CrossFade(state, .20f, 0, phase);
#else
                person.Animator.CrossFadeInFixedTime(state, .23f);
#endif
                person.State = state;
            }
            person.Animator.SetFloat(MoveSpeed, person.Speed, .17f, Time.deltaTime);
#if UNITY_STANDALONE_WIN
            person.Animator.speed = state == WalkState && person.Speed > .25f
                ? Mathf.Clamp(.81f + person.Speed * .18f, .86f, 1.19f) : 1;
#endif
            if (walking && person.Speed > .42f && time > person.StepTime)
            {
                person.StepTime = time + Mathf.Lerp(.61f, .32f, Mathf.InverseLerp(.7f, 2.2f, person.Speed));
                StepAudio(position, person.Variant, time);
            }
        }

        float Ground(Vector3 position)
        {
            return Physics.Raycast(position + Vector3.up * .7f, Vector3.down, out RaycastHit ground, 1.45f, 1,
                QueryTriggerInteraction.Ignore) ? ground.point.y + .018f : position.y;
        }

        bool Threat(Vector3 position, float horizon)
        {
            Vector3 relative = driver.transform.InverseTransformPoint(position);
            if (Mathf.Abs(relative.y) > 2.3f) return false;
            if (Mathf.Abs(relative.x) < 1.45f && Mathf.Abs(relative.z) < 3.1f) return true;
            Vector3 velocity = driver.transform.InverseTransformDirection(driver.linearVelocity);
            Vector2 offset = new(relative.x, relative.z), movement = new(velocity.x, velocity.z);
            if (movement.sqrMagnitude < .65f) return false;
            float contact = Mathf.Clamp(Vector2.Dot(offset, movement) / movement.sqrMagnitude, 0, horizon);
            Vector2 closest = offset - movement * contact;
            return Mathf.Abs(closest.x) < 1.6f && Mathf.Abs(closest.y) < 3.25f;
        }

        public bool CrossingAhead(Vector3 position, Quaternion facing)
        {
            foreach (Person person in people)
            {
                if (person.Area == null || !person.Crossing) continue;
                Vector3 offset = Quaternion.Inverse(facing) * (person.Body.position - position);
                if (Mathf.Abs(offset.x) < 3.2f && offset.z > -1.5f && offset.z < 12.5f) return true;
            }
            return false;
        }

        void StepAudio(Vector3 position, int variant, float time)
        {
            if (!footfall || game.Audio == null || game.Audio.Muted || (position - driver.position).sqrMagnitude > 135) return;
            AudioSource source = channels[audioChannel++ % channels.Length];
            if (source.isPlaying) return;
            source.transform.position = position + Vector3.up * .12f;
            source.pitch = .93f + .028f * variant + Mathf.Sin(time * 3) * .043f;
            source.PlayOneShot(footfall, game.Audio.Master * game.Audio.Ambience * .27f);
        }

        void OnGUI()
        {
            if (district == null || game.State != SwissPrototype.SessionState.Driving || game.Car.SpeedKph > 14) return;
            foreach (Person person in people)
            {
                if (person.Area == null || person.Activity != Activity.Talk ||
                    (person.Body.position - driver.position).sqrMagnitude > 121) continue;
                Vector3 point = view.WorldToScreenPoint(person.Body.position + Vector3.up * 1.95f);
                if (point.z < 0) continue;
                GUI.Box(new Rect(point.x - 117, Screen.height - point.y - 27, 234, 23),
                    Conversations[(person.Variant + (int)(Time.time / 5)) % Conversations.Length]);
                break;
            }
        }
    }
}
