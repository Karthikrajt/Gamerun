using System;

namespace WildRun.Logic
{
    [Serializable]
    public class DifficultySettings
    {
        public float startSpeed = 13f;
        public float maxSpeed = 30f;

        /// <summary>Distance (m) at which the maximum speed is reached.</summary>
        public float speedRampDistance = 5000f;

        /// <summary>Distance (m) at which obstacle patterns reach full difficulty.</summary>
        public float patternRampDistance = 3000f;

        /// <summary>Spacing between obstacle rows at the start and at full difficulty (before speed safety limits).</summary>
        public float startRowGap = 34f;
        public float endRowGap = 17f;

        /// <summary>Relative random variation applied to the row gap.</summary>
        public float rowGapJitter = 0.2f;

        /// <summary>Obstacle-free run-up at the start of a run.</summary>
        public float safeStartDistance = 55f;

        /// <summary>Time a player needs to notice an obstacle before reacting.</summary>
        public float reactionTime = 0.3f;

        /// <summary>Minimum time between landing from one row and reaching the next.</summary>
        public float recoveryTime = 0.32f;
    }

    /// <summary>Maps distance travelled to speed, obstacle density and pattern complexity.</summary>
    public sealed class DifficultyModel
    {
        private readonly DifficultySettings _settings;
        private readonly MotorSettings _motor;

        public DifficultyModel(DifficultySettings settings, MotorSettings motor)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _motor = motor ?? throw new ArgumentNullException(nameof(motor));
        }

        public DifficultySettings Settings => _settings;

        /// <summary>Running speed (m/s); eases out towards the maximum.</summary>
        public float SpeedAt(float distance)
        {
            float t = LaneMath.Clamp01(distance / Math.Max(1f, _settings.speedRampDistance));
            float eased = t * (2f - t);
            return _settings.startSpeed + (_settings.maxSpeed - _settings.startSpeed) * eased;
        }

        /// <summary>0..1 factor used to choose obstacle combinations.</summary>
        public float PatternDifficultyAt(float distance)
        {
            float d = Math.Max(0f, distance - _settings.safeStartDistance);
            return LaneMath.Clamp01(d / Math.Max(1f, _settings.patternRampDistance));
        }

        /// <summary>Smallest safe gap at a given speed: a full jump plus time to recover.</summary>
        public float MinimumRowGap(float speed)
        {
            return speed * (_motor.jumpAirTime + _settings.recoveryTime);
        }

        /// <summary>Nominal (un-jittered) gap between obstacle rows at a distance.</summary>
        public float NominalRowGap(float distance)
        {
            float t = PatternDifficultyAt(distance);
            float gap = LaneMath.Lerp(_settings.startRowGap, _settings.endRowGap, t);
            return Math.Max(gap, MinimumRowGap(SpeedAt(distance)));
        }

        public float RowGap(float distance, IRandom random)
        {
            float nominal = NominalRowGap(distance);
            float jitter = 1f + random.Range(-_settings.rowGapJitter, _settings.rowGapJitter);
            return Math.Max(nominal * jitter, MinimumRowGap(SpeedAt(distance)));
        }

        /// <summary>How many lanes a player can cross between two rows separated by <paramref name="gap"/>.</summary>
        public int MaxLaneShift(float gap, float speed)
        {
            if (speed <= 0f) return LaneMath.LaneCount - 1;
            float available = gap / speed - _settings.reactionTime;
            if (available <= 0f) return 0;
            int lanes = (int)Math.Floor(available / Math.Max(0.01f, _motor.laneChangeDuration));
            return Math.Min(LaneMath.LaneCount - 1, Math.Max(0, lanes));
        }
    }
}
