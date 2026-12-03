using System;
using System.Collections.Generic;

namespace WildRun.Logic
{
    public enum CollectibleKind
    {
        Coin = 0,
        Gem = 1
    }

    public struct CollectiblePlacement
    {
        public int Lane;
        public float Z;
        public float Height;
        public CollectibleKind Kind;

        public CollectiblePlacement(int lane, float z, float height, CollectibleKind kind)
        {
            Lane = lane;
            Z = z;
            Height = height;
            Kind = kind;
        }
    }

    [Serializable]
    public class CollectibleSettings
    {
        public float coinSpacing = 2.2f;
        public float groundHeight = 0.9f;
        public float slideHeight = 0.55f;

        /// <summary>Distance kept between ground coins and an obstacle row.</summary>
        public float obstacleClearance = 3.2f;

        /// <summary>Probability that a stretch between rows has no coins.</summary>
        public float emptyStretchChance = 0.2f;

        /// <summary>Probability that a coin stretch contains one gem.</summary>
        public float gemChance = 0.06f;

        public int maxCoinsPerStretch = 14;
    }

    /// <summary>Places coin trails between two obstacle rows, with arcs over jumpable obstacles.</summary>
    public sealed class CollectiblePlanner
    {
        private readonly CollectibleSettings _settings;
        private readonly MotorSettings _motor;
        private readonly IRandom _random;
        private readonly List<int> _lanes = new List<int>(LaneMath.LaneCount);

        public CollectiblePlanner(CollectibleSettings settings, MotorSettings motor, IRandom random)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _motor = motor ?? throw new ArgumentNullException(nameof(motor));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Appends placements for the stretch between <paramref name="previous"/> and <paramref name="next"/>.</summary>
        public void Plan(ObstacleRow previous, ObstacleRow next, float speed, List<CollectiblePlacement> output)
        {
            if (_random.Chance(_settings.emptyStretchChance))
            {
                return;
            }

            _lanes.Clear();
            int nextSafe = next.SafeMask;
            for (int lane = 0; lane < LaneMath.LaneCount; lane++)
            {
                if (LaneMath.MaskHasLane(nextSafe, lane)) _lanes.Add(lane);
            }

            if (_lanes.Count == 0)
            {
                return;
            }

            int chosen = _lanes[_random.Range(0, _lanes.Count)];
            int startIndex = output.Count;
            float jumpDistance = Math.Max(1f, speed * _motor.jumpAirTime);
            float spacing = Math.Max(0.5f, _settings.coinSpacing);

            // Start of the trail: after the previous row (and after a whole jump if it had to be jumped).
            float start = previous.Z + _settings.obstacleClearance;
            if (ObstacleRules.GetClearance(previous[chosen]) == Clearance.Jump)
            {
                start = Math.Max(start, previous.Z + jumpDistance * 0.5f + spacing);
            }

            Clearance nextClearance = ObstacleRules.GetClearance(next[chosen]);
            float end = next.Z - _settings.obstacleClearance;
            if (nextClearance == Clearance.Jump)
            {
                end = Math.Min(end, next.Z - jumpDistance * 0.5f - spacing);
            }
            else if (nextClearance == Clearance.Free)
            {
                end = next.Z;
            }

            int count = 0;
            for (float z = start; z <= end && count < _settings.maxCoinsPerStretch; z += spacing, count++)
            {
                output.Add(new CollectiblePlacement(chosen, z, _settings.groundHeight, CollectibleKind.Coin));
            }

            if (nextClearance == Clearance.Jump)
            {
                AddJumpArc(chosen, next.Z, jumpDistance, spacing, output);
            }
            else if (nextClearance == Clearance.Slide)
            {
                for (float z = next.Z - spacing; z <= next.Z + spacing + 0.01f; z += spacing)
                {
                    output.Add(new CollectiblePlacement(chosen, z, _settings.slideHeight, CollectibleKind.Coin));
                }
            }

            int added = output.Count - startIndex;
            if (added > 2 && _random.Chance(_settings.gemChance))
            {
                int gemIndex = startIndex + added / 2;
                CollectiblePlacement gem = output[gemIndex];
                gem.Kind = CollectibleKind.Gem;
                output[gemIndex] = gem;
            }
        }

        private void AddJumpArc(int lane, float centreZ, float jumpDistance, float spacing, List<CollectiblePlacement> output)
        {
            int steps = Math.Max(2, (int)Math.Round(jumpDistance / spacing));
            float start = centreZ - jumpDistance * 0.5f;
            for (int i = 1; i < steps; i++)
            {
                float u = i / (float)steps;
                float height = _settings.groundHeight + _motor.jumpHeight * 4f * u * (1f - u);
                output.Add(new CollectiblePlacement(lane, start + jumpDistance * u, height, CollectibleKind.Coin));
            }
        }
    }
}
