using UnityEngine;

namespace WildRun
{
    public enum RunnerPose
    {
        Idle = 0,
        Running,
        Dead
    }

    public enum DeathStyle
    {
        KnockedOver = 0,
        Fall
    }

    /// <summary>Everything a visual needs to animate the runner. Filled by <see cref="TigerController"/> each frame.</summary>
    public struct RunnerVisualState
    {
        public RunnerPose Pose;
        public float Speed;
        public bool IsGrounded;
        public bool IsSliding;
        public float VerticalVelocity;
        public float LateralVelocity;
        public float StumbleTime;
        public DeathStyle DeathStyle;
        public float DeathTime;
    }

    /// <summary>
    /// Presentation layer of a runner. The procedural tiger implements this now; a rigged model with an Animator
    /// can implement the same contract in Milestone 5 without touching gameplay code.
    /// </summary>
    public abstract class RunnerVisual : MonoBehaviour
    {
        public abstract void Build(MaterialLibrary materials);

        public abstract void Tick(in RunnerVisualState state, float deltaTime);

        /// <summary>Snap back to the neutral pose (used on restart).</summary>
        public abstract void ResetPose();
    }
}
