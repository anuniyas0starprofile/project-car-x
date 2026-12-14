using UnityEngine;

namespace Roadster
{
    public sealed class AlpineRoute
    {
        public const float HalfWidth = 4.5f;
        public string Name { get; }
        public Vector3[] Center { get; }
        public Vector3[] Shoulder { get; }
        public float[] Distance { get; }
        public bool IsLoop { get; }
        public bool IsUrban { get; }
        public int SegmentCount => Center.Length - 1;
        public float Length => Distance[SegmentCount];

        public AlpineRoute(string name, Vector3[] center, bool loop = false, bool urban = false)
        {
            Name = name;
            Center = center;
            IsLoop = loop;
            IsUrban = urban;
            Shoulder = new Vector3[center.Length];
            Distance = new float[center.Length];
            for (int i = 0; i < center.Length; i++)
            {
                int previous = i > 0 ? i - 1 : loop ? center.Length - 2 : 0;
                int next = i < SegmentCount ? i + 1 : loop ? 1 : SegmentCount;
                Shoulder[i] = Vector3.Cross(Vector3.up, center[next] - center[previous]).normalized;
                if (i > 0) Distance[i] = Distance[i - 1] + Vector3.Distance(center[i - 1], center[i]);
            }
        }

        public Pose GetPose(int index, float fraction = 0)
        {
            Vector3 position = Vector3.Lerp(Center[index], Center[index + 1], fraction);
            return new Pose(position, Quaternion.LookRotation(Center[index + 1] - Center[index], Vector3.up));
        }

        public int IndexAtDistance(float distance)
        {
            int index = System.Array.BinarySearch(Distance, distance);
            return Mathf.Clamp(index >= 0 ? index : ~index - 1, 0, SegmentCount - 1);
        }

        public Pose PoseAtDistance(float distance)
        {
            int index = IndexAtDistance(distance);
            return GetPose(index, Mathf.InverseLerp(Distance[index], Distance[index + 1], distance));
        }

        public bool OnBridge(int index) => IsLoop && index is >= 17 and <= 33;
        public bool InTunnel(int index) => IsLoop && index is >= 165 and <= 186;
    }
}
