using UnityEngine;

namespace Roadster
{
    public sealed class FlightFuelStop
    {
        public const float BayEdge = 10.7f;
        public AlpineRoute Road { get; }
        public int Index { get; }
        public Pose RoadPose { get; }
        public Vector3 Marker => RoadPose.position + Road.Shoulder[Index] * 7.2f;

        public FlightFuelStop(AlpineRoute road, int index)
        {
            Road = road;
            Index = index;
            RoadPose = road.GetPose(index);
        }

        public float PavementEdge(int index)
        {
            float difference = Road.Distance[index] - Road.Distance[Index];
            if (Road.IsLoop)
                difference = Mathf.Repeat(difference + Road.Length * .5f, Road.Length) - Road.Length * .5f;
            float taper = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 7, Mathf.Abs(difference)));
            return Mathf.Lerp(AlpineRoute.HalfWidth, BayEdge, taper);
        }

        public bool Contains(Vector3 position)
        {
            Vector3 offset = position - RoadPose.position;
            Vector3 right = Road.Shoulder[Index];
            float lateral = Vector3.Dot(offset, right);
            float along = Vector3.Dot(offset, Vector3.Cross(right, Vector3.up));
            return lateral >= 1.4f && lateral <= BayEdge && Mathf.Abs(along) <= 8
                && Mathf.Abs(offset.y) <= 1.8f;
        }
    }
}
