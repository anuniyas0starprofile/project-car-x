#if UNITY_STANDALONE_WIN
using System;
using UnityEngine;

namespace Roadster
{
    sealed class PcPedestrianPose
    {
        sealed class Leg
        {
            public Transform Hip, Knee, Ankle;
            public float RestHeight, Weight;
            public Vector3 Support;
            public bool Grounded;
        }

        readonly Transform root, head;
        readonly Leg[] legs;
        static Material canvas, trim;
        float nextGroundSample;
        public int GroundedFrames { get; private set; }

        public PcPedestrianPose(Transform root, Transform[] bones, int variant)
        {
            this.root = root;
            Transform Bone(string name) => Array.Find(bones, bone => bone.name.EndsWith(name, StringComparison.OrdinalIgnoreCase));
            head = Bone("Head");
            legs = new[] { MakeLeg("Left"), MakeLeg("Right") };
            Transform chest = Bone("Spine1");
            if (chest && variant is 2 or 5) AddBackpack(chest, root);

            Leg MakeLeg(string side)
            {
                var leg = new Leg { Hip = Bone(side + "UpLeg"), Knee = Bone(side + "Leg"), Ankle = Bone(side + "Foot") };
                if (leg.Ankle) leg.RestHeight = Mathf.Clamp(root.InverseTransformPoint(leg.Ankle.position).y, .045f, .145f);
                return leg;
            }
        }

        static void AddBackpack(Transform chest, Transform root)
        {
            if (!canvas)
            {
                Shader lit = Shader.Find("Universal Render Pipeline/Lit");
                canvas = PcCityDetails.Finish(lit, "Woven canvas", new Color32(70, 76, 56, 255), .16f);
                trim = PcCityDetails.Finish(lit, "Backpack strap and zipper", new Color32(47, 49, 43, 255), .26f);
            }
            var bag = new GameObject("Commuter backpack").transform;
            bag.SetPositionAndRotation(chest.position + root.up * .085f - root.forward * .145f, root.rotation);
            bag.SetParent(chest, true);
            var pack = new StageGeometry();
            pack.Box(Vector3.zero, new Vector3(.246f, .32f, .122f), Quaternion.identity);
            pack.Box(new Vector3(0, -.056f, -.063f), new Vector3(.176f, .148f, .044f), Quaternion.identity);
            pack.Create("Canvas day pack", bag, canvas, shadows: false);
            var straps = new StageGeometry();
            for (int side = -1; side <= 1; side += 2)
                straps.Box(new Vector3(side * .092f, .13f, .064f), new Vector3(.046f, .032f, .26f), Quaternion.identity);
            straps.Box(new Vector3(0, -.006f, -.088f), new Vector3(.145f, .011f, .012f), Quaternion.identity);
            straps.Create("Stitched straps and pocket zipper", bag, trim, shadows: false);
        }

        public void Apply(float speed, bool stepping, Vector3 attention, float time)
        {
            if (head && attention.sqrMagnitude > .04f)
            {
                float yaw = Mathf.Clamp(Vector3.SignedAngle(root.forward,
                    Vector3.ProjectOnPlane(attention, Vector3.up), Vector3.up), -36, 36);
                float glance = speed > .3f ? .42f : .72f;
                head.rotation = Quaternion.AngleAxis(yaw * glance + Mathf.Sin(time * 2.4f) * 1.35f, root.up) *
                    Quaternion.AngleAxis(Mathf.Sin(time * 1.8f) * 1.2f, root.right) * head.rotation;
            }

            bool sample = time >= nextGroundSample;
            if (sample) nextGroundSample = time + .065f;
            float dt = Time.deltaTime;
            foreach (var leg in legs)
            {
                if (!leg.Hip || !leg.Knee || !leg.Ankle) continue;
                Vector3 ankle = leg.Ankle.position;
                float restHeight = leg.RestHeight * root.lossyScale.y;
                float lift = ankle.y - root.position.y - restHeight;
                float stance = stepping ? 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.022f, .114f, lift)) : 0;
                if (sample)
                {
                    RaycastHit hit = default;
                    leg.Grounded = stance > .12f && Physics.Raycast(ankle + Vector3.up * .20f,
                        Vector3.down, out hit, .45f, 1, QueryTriggerInteraction.Ignore);
                    if (leg.Grounded)
                    {
                        var ground = new Vector3(ankle.x, hit.point.y + restHeight, ankle.z);
                        if (leg.Weight < .20f || Vector3.Distance(leg.Support, ground) > .30f) leg.Support = ground;
                        else leg.Support.y = ground.y;
                    }
                }
                leg.Weight = Mathf.MoveTowards(leg.Weight, leg.Grounded ? stance : 0, dt * 13);
                if (leg.Weight < .035f) continue;
                Vector3 offset = Vector3.ClampMagnitude(leg.Support - ankle, .15f);
                Quaternion ankleRotation = leg.Ankle.rotation;
                if (Solve(leg.Hip, leg.Knee, leg.Ankle, ankle + offset * (leg.Weight * .84f), root.forward))
                {
                    leg.Ankle.rotation = ankleRotation;
                    GroundedFrames++;
                }
            }
        }

        static bool Solve(Transform hip, Transform knee, Transform ankle, Vector3 target, Vector3 forward)
        {
            Vector3 a = knee.position - hip.position, b = ankle.position - knee.position;
            float upper = a.magnitude, lower = b.magnitude;
            Vector3 delta = target - hip.position;
            if (upper < .04f || lower < .04f || delta.sqrMagnitude < .0025f) return false;
            Vector3 line = delta.normalized;
            Vector3 bent = Vector3.ProjectOnPlane(a, line);
            Vector3 bend = bent.sqrMagnitude > .0002f ? bent.normalized : Vector3.ProjectOnPlane(forward, line).normalized;
            float length = Mathf.Clamp(delta.magnitude, Mathf.Abs(upper - lower) + .001f, upper + lower - .001f);
            float projection = (upper * upper + length * length - lower * lower) / (2 * length);
            Vector3 joint = line * projection + bend * Mathf.Sqrt(Mathf.Max(0, upper * upper - projection * projection));
            hip.rotation = Quaternion.FromToRotation(a, joint) * hip.rotation;
            knee.rotation = Quaternion.FromToRotation(ankle.position - knee.position,
                hip.position + line * length - knee.position) * knee.rotation;
            return true;
        }
    }
}
#endif
