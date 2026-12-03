using System;
using System.Collections.Generic;

namespace WildRun.Logic
{
    /// <summary>
    /// Plans the endless run ahead of the player: where obstacle rows go, which obstacles they contain and where
    /// collectibles are placed. The Unity layer only turns these plans into pooled objects.
    /// </summary>
    public sealed class TrackPlanner
    {
        private readonly DifficultyModel _difficulty;
        private readonly ObstaclePatternGenerator _generator;
        private readonly CollectiblePlanner _collectibles;
        private readonly IRandom _random;
        private readonly ObstacleRow _previous = new ObstacleRow();

        private float _startZ;

        public TrackPlanner(DifficultyModel difficulty, MotorSettings motor, CollectibleSettings collectibleSettings, IRandom random)
        {
            _difficulty = difficulty ?? throw new ArgumentNullException(nameof(difficulty));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _generator = new ObstaclePatternGenerator(random);
            _collectibles = new CollectiblePlanner(collectibleSettings, motor, random);
            Reset(0f);
        }

        /// <summary>Z of the next row that will be planned.</summary>
        public float NextRowZ { get; private set; }

        public int RowsPlanned { get; private set; }
        public ObstacleRow PreviousRow => _previous;
        public ObstaclePatternGenerator Generator => _generator;

        public void Reset(float startZ)
        {
            _startZ = startZ;
            _previous.Clear();
            _previous.Z = startZ;
            NextRowZ = startZ + _difficulty.Settings.safeStartDistance;
            RowsPlanned = 0;
        }

        /// <summary>Plans the next row if it lies before <paramref name="horizonZ"/>.</summary>
        /// <param name="row">Receives the planned row.</param>
        /// <param name="collectibles">Collectibles for the stretch leading up to the row are appended.</param>
        public bool TryPlanNext(float horizonZ, ObstacleRow row, List<CollectiblePlacement> collectibles)
        {
            if (NextRowZ > horizonZ)
            {
                return false;
            }

            float distance = NextRowZ - _startZ;
            float speed = _difficulty.SpeedAt(distance);
            float gapFromPrevious = NextRowZ - _previous.Z;
            int maxShift = _difficulty.MaxLaneShift(gapFromPrevious, speed);
            int previousSafe = _previous.IsEmpty ? LaneMath.AllLanesMask : _previous.SafeMask;

            _generator.Generate(row, _difficulty.PatternDifficultyAt(distance), previousSafe, maxShift);
            row.Z = NextRowZ;

            if (collectibles != null)
            {
                _collectibles.Plan(_previous, row, speed, collectibles);
            }

            _previous.CopyFrom(row);
            RowsPlanned++;
            NextRowZ += _difficulty.RowGap(distance, _random);
            return true;
        }
    }
}
