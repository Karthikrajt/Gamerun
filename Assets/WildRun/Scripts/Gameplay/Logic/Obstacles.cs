using System;
using System.Collections.Generic;

namespace WildRun.Logic
{
    public enum ObstacleKind
    {
        None = 0,
        FallenTree,
        Rock,
        WoodenBarrier,
        Fire,
        Pit,
        HangingVines,
        BrokenBridge
    }

    /// <summary>How the player gets past an obstacle.</summary>
    public enum Clearance
    {
        /// <summary>Nothing to clear.</summary>
        Free = 0,

        /// <summary>Cannot be jumped or slid under; the lane must be changed.</summary>
        Avoid,

        Jump,
        Slide
    }

    public static class ObstacleRules
    {
        public static Clearance GetClearance(ObstacleKind kind)
        {
            switch (kind)
            {
                case ObstacleKind.None: return Clearance.Free;
                case ObstacleKind.Rock: return Clearance.Avoid;
                case ObstacleKind.HangingVines: return Clearance.Slide;
                case ObstacleKind.FallenTree:
                case ObstacleKind.WoodenBarrier:
                case ObstacleKind.Fire:
                case ObstacleKind.Pit:
                case ObstacleKind.BrokenBridge:
                    return Clearance.Jump;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        /// <summary>Full-width obstacles span all three lanes as a single object.</summary>
        public static bool IsFullWidth(ObstacleKind kind)
        {
            return kind == ObstacleKind.FallenTree || kind == ObstacleKind.BrokenBridge;
        }

        public static bool IsPassable(ObstacleKind kind)
        {
            return GetClearance(kind) != Clearance.Avoid;
        }
    }

    /// <summary>A line of obstacles across the three lanes at one distance along the track.</summary>
    public sealed class ObstacleRow
    {
        private readonly ObstacleKind[] _lanes = new ObstacleKind[LaneMath.LaneCount];

        public float Z { get; set; }

        public ObstacleKind this[int lane]
        {
            get { return _lanes[lane]; }
            set { _lanes[lane] = value; }
        }

        public bool IsEmpty
        {
            get
            {
                for (int i = 0; i < _lanes.Length; i++)
                {
                    if (_lanes[i] != ObstacleKind.None) return false;
                }

                return true;
            }
        }

        public bool IsFullWidth => _lanes[0] != ObstacleKind.None && ObstacleRules.IsFullWidth(_lanes[0]);

        /// <summary>Bit mask of lanes the player can get through (by running, jumping or sliding).</summary>
        public int SafeMask
        {
            get
            {
                int mask = 0;
                for (int i = 0; i < _lanes.Length; i++)
                {
                    if (ObstacleRules.IsPassable(_lanes[i])) mask |= LaneMath.LaneBit(i);
                }

                return mask;
            }
        }

        public int ObstacleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _lanes.Length; i++)
                {
                    if (_lanes[i] != ObstacleKind.None) count++;
                }

                return count;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _lanes.Length; i++) _lanes[i] = ObstacleKind.None;
        }

        public void CopyFrom(ObstacleRow other)
        {
            Z = other.Z;
            for (int i = 0; i < _lanes.Length; i++) _lanes[i] = other._lanes[i];
        }

        public void Fill(ObstacleKind kind)
        {
            for (int i = 0; i < _lanes.Length; i++) _lanes[i] = kind;
        }

        public override string ToString()
        {
            return string.Format("Row(z={0:0.0}: {1} | {2} | {3})", Z, _lanes[0], _lanes[1], _lanes[2]);
        }
    }

    public static class ObstacleRowValidator
    {
        /// <summary>A row is passable when at least one lane can be cleared by running, jumping or sliding.</summary>
        public static bool IsPassable(ObstacleRow row)
        {
            return row.SafeMask != 0;
        }

        /// <summary>
        /// True when, starting from any lane in <paramref name="fromSafeMask"/>, the player can reach a safe lane
        /// of the next row by changing at most <paramref name="maxLaneShift"/> lanes.
        /// </summary>
        public static bool IsReachable(int fromSafeMask, int toSafeMask, int maxLaneShift)
        {
            for (int from = 0; from < LaneMath.LaneCount; from++)
            {
                if (!LaneMath.MaskHasLane(fromSafeMask, from)) continue;
                for (int to = 0; to < LaneMath.LaneCount; to++)
                {
                    if (LaneMath.MaskHasLane(toSafeMask, to) && Math.Abs(to - from) <= maxLaneShift)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Every lane reachable from the safe lanes of the previous row is a valid entry lane.</summary>
        public static int ReachableMask(int fromSafeMask, int toSafeMask, int maxLaneShift)
        {
            int result = 0;
            for (int to = 0; to < LaneMath.LaneCount; to++)
            {
                if (!LaneMath.MaskHasLane(toSafeMask, to)) continue;
                for (int from = 0; from < LaneMath.LaneCount; from++)
                {
                    if (LaneMath.MaskHasLane(fromSafeMask, from) && Math.Abs(to - from) <= maxLaneShift)
                    {
                        result |= LaneMath.LaneBit(to);
                        break;
                    }
                }
            }

            return result;
        }
    }

    /// <summary>
    /// Produces obstacle rows whose difficulty grows with a 0..1 factor while guaranteeing that every row
    /// can be cleared and can be reached from the lanes that were safe in the previous row.
    /// </summary>
    public sealed class ObstaclePatternGenerator
    {
        private static readonly ObstacleKind[] SingleLaneKinds =
        {
            ObstacleKind.Rock, ObstacleKind.WoodenBarrier, ObstacleKind.Fire, ObstacleKind.Pit, ObstacleKind.HangingVines
        };

        private const int MaxAttempts = 12;

        private readonly IRandom _random;
        private readonly List<int> _scratchLanes = new List<int>(LaneMath.LaneCount);

        public ObstaclePatternGenerator(IRandom random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Number of rows rejected by validation so far (diagnostics/tests).</summary>
        public int RejectedRows { get; private set; }

        /// <param name="row">Row to fill (re-used to avoid allocations).</param>
        /// <param name="difficulty">0 = easiest, 1 = hardest.</param>
        /// <param name="previousSafeMask">Safe lanes of the previous row (use <see cref="LaneMath.AllLanesMask"/> at the start).</param>
        /// <param name="maxLaneShift">Lanes the player can cross between the previous row and this one.</param>
        public void Generate(ObstacleRow row, float difficulty, int previousSafeMask, int maxLaneShift)
        {
            difficulty = LaneMath.Clamp01(difficulty);
            if (previousSafeMask == 0) previousSafeMask = LaneMath.AllLanesMask;
            if (maxLaneShift < 0) maxLaneShift = 0;

            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                BuildCandidate(row, difficulty);
                if (ObstacleRowValidator.IsPassable(row) &&
                    ObstacleRowValidator.IsReachable(previousSafeMask, row.SafeMask, maxLaneShift))
                {
                    return;
                }

                RejectedRows++;
            }

            BuildFallback(row, previousSafeMask, maxLaneShift);
        }

        private void BuildCandidate(ObstacleRow row, float t)
        {
            row.Clear();

            float wSingle = LaneMath.Lerp(0.70f, 0.22f, t);
            float wDouble = LaneMath.Lerp(0.22f, 0.36f, t);
            float wTriple = LaneMath.Lerp(0.00f, 0.22f, t);
            float wFull = LaneMath.Lerp(0.08f, 0.20f, t);
            float roll = _random.Value() * (wSingle + wDouble + wTriple + wFull);

            if (roll < wSingle)
            {
                row[_random.Range(0, LaneMath.LaneCount)] = PickSingleLaneKind(t);
            }
            else if (roll < wSingle + wDouble)
            {
                int free = _random.Range(0, LaneMath.LaneCount);
                for (int lane = 0; lane < LaneMath.LaneCount; lane++)
                {
                    if (lane != free) row[lane] = PickSingleLaneKind(t);
                }
            }
            else if (roll < wSingle + wDouble + wTriple)
            {
                for (int lane = 0; lane < LaneMath.LaneCount; lane++)
                {
                    row[lane] = PickSingleLaneKind(t);
                }
            }
            else
            {
                float pick = _random.Value();
                if (pick < 0.45f) row.Fill(ObstacleKind.FallenTree);
                else if (pick < 0.75f) row.Fill(ObstacleKind.HangingVines);
                else row.Fill(ObstacleKind.BrokenBridge);
            }
        }

        private ObstacleKind PickSingleLaneKind(float t)
        {
            // Rocks dominate early (easy to read); jump/slide hazards become more common later.
            float rock = LaneMath.Lerp(0.40f, 0.26f, t);
            float barrier = 0.20f;
            float fire = LaneMath.Lerp(0.10f, 0.18f, t);
            float pit = LaneMath.Lerp(0.10f, 0.18f, t);
            float vines = LaneMath.Lerp(0.20f, 0.18f, t);
            float roll = _random.Value() * (rock + barrier + fire + pit + vines);

            if ((roll -= rock) < 0f) return SingleLaneKinds[0];
            if ((roll -= barrier) < 0f) return SingleLaneKinds[1];
            if ((roll -= fire) < 0f) return SingleLaneKinds[2];
            if ((roll -= pit) < 0f) return SingleLaneKinds[3];
            return SingleLaneKinds[4];
        }

        /// <summary>A single jumpable obstacle placed away from a reachable lane; always valid.</summary>
        private void BuildFallback(ObstacleRow row, int previousSafeMask, int maxLaneShift)
        {
            row.Clear();
            _scratchLanes.Clear();
            int reachable = ObstacleRowValidator.ReachableMask(previousSafeMask, LaneMath.AllLanesMask, maxLaneShift);
            for (int lane = 0; lane < LaneMath.LaneCount; lane++)
            {
                if (LaneMath.MaskHasLane(reachable, lane)) _scratchLanes.Add(lane);
            }

            if (_scratchLanes.Count == 0)
            {
                return; // Leave an empty row: trivially valid.
            }

            int lane0 = _scratchLanes[_random.Range(0, _scratchLanes.Count)];
            row[lane0] = ObstacleKind.WoodenBarrier;
        }
    }
}
