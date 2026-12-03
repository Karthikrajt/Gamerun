using UnityEngine;

namespace WildRun
{
    /// <summary>A pooled piece of track. Its geometry is merged per material when it is first built.</summary>
    public sealed class TrackSegmentView : MonoBehaviour
    {
        public int Configuration { get; private set; }
        public float StartZ { get; private set; }
        public float Length { get; private set; }
        public float EndZ => StartZ + Length;

        public void Initialize(int configuration, float length)
        {
            Configuration = configuration;
            Length = length;
        }

        public void Place(float startZ)
        {
            StartZ = startZ;
            transform.position = new Vector3(0f, 0f, startZ);
        }
    }
}
