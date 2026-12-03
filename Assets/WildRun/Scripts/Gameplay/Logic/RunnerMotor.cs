using System;

namespace WildRun.Logic
{
    public enum RunnerCommand
    {
        None = 0,
        MoveLeft,
        MoveRight,
        Jump,
        Slide
    }

    [Serializable]
    public class MotorSettings
    {
        public float laneWidth = 2.6f;

        /// <summary>Seconds needed to cross exactly one lane.</summary>
        public float laneChangeDuration = 0.14f;

        public float jumpHeight = 2.3f;

        /// <summary>Total time in the air for a full jump.</summary>
        public float jumpAirTime = 0.72f;

        public float slideDuration = 0.75f;

        /// <summary>A jump or slide pressed this long before it becomes possible is still executed.</summary>
        public float inputBufferTime = 0.18f;

        /// <summary>Gravity multiplier when the player swipes down while airborne.</summary>
        public float fastFallMultiplier = 3.5f;

        public float Gravity
        {
            get { return 8f * jumpHeight / (jumpAirTime * jumpAirTime); }
        }

        public float JumpVelocity
        {
            get { return 4f * jumpHeight / jumpAirTime; }
        }

        public float LateralSpeed
        {
            get { return laneWidth / laneChangeDuration; }
        }
    }

    /// <summary>
    /// Engine-independent movement model of a lane runner: lateral lane position, vertical jump arc and
    /// slide timer. Forward motion is handled separately because it depends on difficulty.
    /// </summary>
    public sealed class RunnerMotor
    {
        private readonly MotorSettings _settings;

        private float _bufferedJumpTimer;
        private float _bufferedSlideTimer;
        private bool _fastFalling;
        private bool _slideOnLanding;

        public RunnerMotor(MotorSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Reset();
        }

        public event Action Jumped;
        public event Action Landed;
        public event Action SlideStarted;
        public event Action<int, int> LaneChanged;

        public MotorSettings Settings => _settings;
        public int Lane { get; private set; }
        public int PreviousLane { get; private set; }
        public float X { get; private set; }
        public float Y { get; private set; }
        public float VerticalVelocity { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsSliding => SlideTimeRemaining > 0f;
        public float SlideTimeRemaining { get; private set; }
        public bool IsJumping => !IsGrounded;
        public float TargetX => LaneMath.LaneToX(Lane, _settings.laneWidth);
        public bool IsChangingLane => Math.Abs(X - TargetX) > 0.0001f;

        /// <summary>Signed lateral velocity during the last step (useful for leaning visuals).</summary>
        public float LateralVelocity { get; private set; }

        public void Reset(int lane = LaneMath.CenterLane)
        {
            Lane = LaneMath.ClampLane(lane);
            PreviousLane = Lane;
            X = TargetX;
            Y = 0f;
            VerticalVelocity = 0f;
            IsGrounded = true;
            SlideTimeRemaining = 0f;
            LateralVelocity = 0f;
            _bufferedJumpTimer = 0f;
            _bufferedSlideTimer = 0f;
            _fastFalling = false;
            _slideOnLanding = false;
        }

        /// <summary>Applies a command immediately (lane changes) or buffers it (jump/slide).</summary>
        /// <returns>False when the command could not be applied, e.g. moving left in the left lane.</returns>
        public bool Apply(RunnerCommand command)
        {
            switch (command)
            {
                case RunnerCommand.MoveLeft:
                    return ChangeLane(-1);
                case RunnerCommand.MoveRight:
                    return ChangeLane(+1);
                case RunnerCommand.Jump:
                    _bufferedJumpTimer = _settings.inputBufferTime;
                    _bufferedSlideTimer = 0f;
                    TryStartBufferedActions();
                    return true;
                case RunnerCommand.Slide:
                    _bufferedSlideTimer = _settings.inputBufferTime;
                    _bufferedJumpTimer = 0f;
                    TryStartBufferedActions();
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Sends the runner back to the lane it came from (used after a side collision).</summary>
        public void RevertLane()
        {
            if (PreviousLane == Lane)
            {
                return;
            }

            int from = Lane;
            Lane = PreviousLane;
            PreviousLane = from;
            LaneChanged?.Invoke(from, Lane);
        }

        public void Step(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            float previousX = X;
            X = LaneMath.MoveTowards(X, TargetX, _settings.LateralSpeed * deltaTime);
            LateralVelocity = (X - previousX) / deltaTime;

            if (_bufferedJumpTimer > 0f) _bufferedJumpTimer -= deltaTime;
            if (_bufferedSlideTimer > 0f) _bufferedSlideTimer -= deltaTime;

            if (!IsGrounded)
            {
                float gravity = _settings.Gravity * (_fastFalling ? _settings.fastFallMultiplier : 1f);
                // Exact integration for constant gravity: the arc is identical at any frame rate.
                Y += VerticalVelocity * deltaTime - 0.5f * gravity * deltaTime * deltaTime;
                VerticalVelocity -= gravity * deltaTime;
                if (Y <= 0f)
                {
                    Land();
                }
            }
            else if (SlideTimeRemaining > 0f)
            {
                SlideTimeRemaining -= deltaTime;
                if (SlideTimeRemaining < 0f) SlideTimeRemaining = 0f;
            }

            TryStartBufferedActions();
        }

        private bool ChangeLane(int direction)
        {
            int target = Lane + direction;
            if (!LaneMath.IsValidLane(target))
            {
                return false;
            }

            PreviousLane = Lane;
            Lane = target;
            LaneChanged?.Invoke(PreviousLane, Lane);
            return true;
        }

        private void TryStartBufferedActions()
        {
            if (_bufferedJumpTimer > 0f && IsGrounded)
            {
                _bufferedJumpTimer = 0f;
                StartJump();
            }
            else if (_bufferedSlideTimer > 0f)
            {
                _bufferedSlideTimer = 0f;
                if (IsGrounded)
                {
                    StartSlide();
                }
                else
                {
                    // Swipe down in the air: dive to the ground and slide on landing.
                    _fastFalling = true;
                    _slideOnLanding = true;
                    if (VerticalVelocity > 0f) VerticalVelocity = 0f;
                }
            }
        }

        private void StartJump()
        {
            SlideTimeRemaining = 0f;
            IsGrounded = false;
            _fastFalling = false;
            _slideOnLanding = false;
            VerticalVelocity = _settings.JumpVelocity;
            Jumped?.Invoke();
        }

        private void StartSlide()
        {
            SlideTimeRemaining = _settings.slideDuration;
            SlideStarted?.Invoke();
        }

        private void Land()
        {
            Y = 0f;
            VerticalVelocity = 0f;
            IsGrounded = true;
            _fastFalling = false;
            Landed?.Invoke();
            if (_slideOnLanding)
            {
                _slideOnLanding = false;
                StartSlide();
            }
        }
    }
}
