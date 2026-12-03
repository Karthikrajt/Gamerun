using System;
using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>
    /// The playable Bengal tiger. Movement comes from <see cref="RunnerMotor"/>; collisions use a swept overlap box
    /// each frame, so detection is frame-accurate and cannot tunnel through thin obstacles at high speed.
    /// </summary>
    public sealed class TigerController : MonoBehaviour
    {
        private readonly Collider[] _hits = new Collider[24];

        private RunnerConfig _config;
        private RunnerVisual _visual;
        private RunnerVisualState _visualState;
        private float _stumbleTimer;

        /// <summary>Raised with (obstacle, isSideHit).</summary>
        public event Action<ObstacleView, bool> ObstacleHit;
        public event Action<Collectible> CollectibleTouched;

        public RunnerMotor Motor { get; private set; }
        public float Z { get; private set; }
        public float Speed { get; private set; }
        public bool IsAlive { get; private set; } = true;
        public RunnerVisual Visual => _visual;

        public static TigerController Create(RunnerConfig config, MaterialLibrary materials, Transform parent)
        {
            var go = new GameObject("BengalTiger");
            go.transform.SetParent(parent, false);
            var controller = go.AddComponent<TigerController>();
            var visual = go.AddComponent<ProceduralTigerVisual>();
            visual.Build(materials);
            controller.Initialize(config, visual);
            return controller;
        }

        public void Initialize(RunnerConfig config, RunnerVisual visual)
        {
            _config = config;
            _visual = visual;
            Motor = new RunnerMotor(config.motor);
            ResetRunner();
        }

        public void ResetRunner()
        {
            Motor.Reset();
            Z = 0f;
            Speed = 0f;
            IsAlive = true;
            _stumbleTimer = 0f;
            _visualState = default;
            ApplyTransform();
            if (_visual != null) _visual.ResetPose();
        }

        public bool Apply(RunnerCommand command)
        {
            return IsAlive && Motor.Apply(command);
        }

        /// <summary>Advances the run by one frame and reports collisions through the events.</summary>
        public void TickRunning(float deltaTime, float speed)
        {
            if (!IsAlive) return;

            Speed = speed;
            float previousZ = Z;
            Motor.Step(deltaTime);
            Z += speed * deltaTime;
            ApplyTransform();

            if (_stumbleTimer > 0f) _stumbleTimer = Mathf.Max(0f, _stumbleTimer - deltaTime);
            DetectCollisions(previousZ);
            UpdateVisual(RunnerPose.Running, deltaTime);
        }

        public void TickIdle(float deltaTime)
        {
            UpdateVisual(RunnerPose.Idle, deltaTime);
        }

        public void TickDead(float deltaTime)
        {
            _visualState.DeathTime += deltaTime;
            UpdateVisual(RunnerPose.Dead, deltaTime);
        }

        public void PlayStumble()
        {
            _stumbleTimer = 0.45f;
        }

        public void Kill(DeathStyle style)
        {
            if (!IsAlive) return;
            IsAlive = false;
            _visualState.DeathStyle = style;
            _visualState.DeathTime = 0f;
        }

        private void ApplyTransform()
        {
            transform.position = new Vector3(Motor.X, Motor.Y, Z);
        }

        /// <summary>Current hitbox height: lower while sliding.</summary>
        public float HitboxHeight => Motor.IsSliding ? _config.collision.slidingHeight : _config.collision.standingHeight;

        private void DetectCollisions(float previousZ)
        {
            CollisionSettings c = _config.collision;
            Box box = c.SweptHitbox(Motor.X, Motor.Y, Z, previousZ, Motor.IsSliding);
            var center = new Vector3(box.CenterX, box.CenterY, box.CenterZ);
            var halfExtents = new Vector3(box.SizeX * 0.5f, box.SizeY * 0.5f, box.SizeZ * 0.5f);

            Physics.SyncTransforms();
            int count = Physics.OverlapBoxNonAlloc(center, halfExtents, _hits, Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
            float previousFront = previousZ + c.hitboxFront;

            for (int i = 0; i < count && IsAlive; i++)
            {
                Collider hit = _hits[i];
                var collectible = hit.GetComponent<Collectible>();
                if (collectible != null)
                {
                    CollectibleTouched?.Invoke(collectible);
                    continue;
                }

                var obstacle = hit.GetComponentInParent<ObstacleView>();
                if (obstacle != null)
                {
                    // A side bump happens only while changing lanes into an obstacle that is already alongside
                    // (its near face was behind the tiger's nose last frame). Anything else is a crash.
                    bool alongside = hit.bounds.min.z < previousFront - 0.05f;
                    bool sideHit = alongside && Motor.IsChangingLane && !ObstacleRules.IsFullWidth(obstacle.Kind);
                    ObstacleHit?.Invoke(obstacle, sideHit);
                }
            }
        }

        private void UpdateVisual(RunnerPose pose, float deltaTime)
        {
            if (_visual == null) return;
            _visualState.Pose = pose;
            _visualState.Speed = Speed;
            _visualState.IsGrounded = Motor.IsGrounded;
            _visualState.IsSliding = Motor.IsSliding;
            _visualState.VerticalVelocity = Motor.VerticalVelocity;
            _visualState.LateralVelocity = Motor.LateralVelocity;
            _visualState.StumbleTime = _stumbleTimer;
            _visual.Tick(_visualState, deltaTime);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (_config == null || Motor == null) return;
            CollisionSettings c = _config.collision;
            Box box = c.SweptHitbox(Motor.X, Motor.Y, Z, Z, Motor.IsSliding);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(new Vector3(box.CenterX, box.CenterY, box.CenterZ), new Vector3(box.SizeX, box.SizeY, box.SizeZ));
        }
#endif
    }
}
