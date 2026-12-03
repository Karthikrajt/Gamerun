using System;

namespace WildRun.Logic
{
    /// <summary>Lane indices are 0 (left), 1 (centre), 2 (right).</summary>
    public static class LaneMath
    {
        public const int LaneCount = 3;
        public const int CenterLane = 1;
        public const int AllLanesMask = (1 << LaneCount) - 1;

        public static float LaneToX(int lane, float laneWidth)
        {
            return (lane - CenterLane) * laneWidth;
        }

        public static int ClampLane(int lane)
        {
            return lane < 0 ? 0 : (lane >= LaneCount ? LaneCount - 1 : lane);
        }

        public static bool IsValidLane(int lane)
        {
            return lane >= 0 && lane < LaneCount;
        }

        public static int LaneBit(int lane)
        {
            return 1 << lane;
        }

        public static bool MaskHasLane(int mask, int lane)
        {
            return (mask & LaneBit(lane)) != 0;
        }

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            float delta = target - current;
            if (Math.Abs(delta) <= maxDelta)
            {
                return target;
            }

            return current + Math.Sign(delta) * maxDelta;
        }

        public static float Clamp01(float value)
        {
            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp01(t);
        }
    }
}
