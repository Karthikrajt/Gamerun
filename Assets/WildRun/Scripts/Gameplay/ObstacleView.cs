using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>A pooled obstacle instance. Its trigger colliders are found by the player's overlap query.</summary>
    public sealed class ObstacleView : MonoBehaviour
    {
        [SerializeField] private ObstacleKind kind;

        public ObstacleKind Kind => kind;
        public Clearance Clearance => ObstacleRules.GetClearance(kind);
        public int Lane { get; private set; }
        public float RowZ { get; private set; }

        /// <summary>Furthest point along the track; used to recycle the obstacle once the player has passed it.</summary>
        public float EndZ { get; private set; }

        public void Initialize(ObstacleKind obstacleKind)
        {
            kind = obstacleKind;
        }

        public void Place(int lane, float x, float z)
        {
            Lane = lane;
            RowZ = z;
            transform.position = new Vector3(x, 0f, z);
            EndZ = z + 3f;
        }

        public string DescribeCrash()
        {
            switch (kind)
            {
                case ObstacleKind.Rock: return "Smashed into a boulder!";
                case ObstacleKind.FallenTree: return "Tripped over a fallen tree!";
                case ObstacleKind.WoodenBarrier: return "Crashed through a wooden barrier!";
                case ObstacleKind.Fire: return "Singed by the campfire!";
                case ObstacleKind.Pit: return "Fell into a deep pit!";
                case ObstacleKind.HangingVines: return "Tangled in hanging vines!";
                case ObstacleKind.BrokenBridge: return "Fell through the broken bridge!";
                default: return "Crashed!";
            }
        }

        public bool IsFall => kind == ObstacleKind.Pit || kind == ObstacleKind.BrokenBridge;
    }
}
