using System;

namespace WildRun.Logic
{
    public enum SwipeDirection
    {
        None = 0,
        Left,
        Right,
        Up,
        Down
    }

    /// <summary>
    /// Detects swipes from pointer samples in screen pixels (y up). A swipe fires as soon as the finger has moved
    /// far enough, without waiting for release, which keeps touch controls responsive. A new swipe can be chained
    /// in the same touch by continuing to drag from the point where the last swipe fired.
    /// </summary>
    public sealed class SwipeDetector
    {
        private bool _tracking;
        private float _originX;
        private float _originY;
        private float _originTime;

        public SwipeDetector(float minDistancePixels, float maxDurationSeconds = 0.5f)
        {
            MinDistance = minDistancePixels;
            MaxDuration = maxDurationSeconds;
        }

        public float MinDistance { get; set; }
        public float MaxDuration { get; set; }
        public bool IsTracking => _tracking;

        public void Begin(float x, float y, float time)
        {
            _tracking = true;
            _originX = x;
            _originY = y;
            _originTime = time;
        }

        public SwipeDirection Move(float x, float y, float time)
        {
            if (!_tracking)
            {
                return SwipeDirection.None;
            }

            if (time - _originTime > MaxDuration)
            {
                // Slow drags restart the gesture from the current point instead of firing late.
                Begin(x, y, time);
                return SwipeDirection.None;
            }

            SwipeDirection direction = Classify(x - _originX, y - _originY, MinDistance);
            if (direction != SwipeDirection.None)
            {
                Begin(x, y, time);
            }

            return direction;
        }

        public SwipeDirection End(float x, float y, float time)
        {
            SwipeDirection direction = Move(x, y, time);
            _tracking = false;
            return direction;
        }

        public void Cancel()
        {
            _tracking = false;
        }

        public static SwipeDirection Classify(float dx, float dy, float minDistance)
        {
            float ax = Math.Abs(dx);
            float ay = Math.Abs(dy);
            if (Math.Max(ax, ay) < minDistance)
            {
                return SwipeDirection.None;
            }

            if (ax > ay)
            {
                return dx > 0f ? SwipeDirection.Right : SwipeDirection.Left;
            }

            return dy > 0f ? SwipeDirection.Up : SwipeDirection.Down;
        }

        public static RunnerCommand ToCommand(SwipeDirection direction)
        {
            switch (direction)
            {
                case SwipeDirection.Left: return RunnerCommand.MoveLeft;
                case SwipeDirection.Right: return RunnerCommand.MoveRight;
                case SwipeDirection.Up: return RunnerCommand.Jump;
                case SwipeDirection.Down: return RunnerCommand.Slide;
                default: return RunnerCommand.None;
            }
        }
    }
}
