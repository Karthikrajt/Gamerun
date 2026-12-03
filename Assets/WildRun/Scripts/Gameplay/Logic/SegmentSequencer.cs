using System;

namespace WildRun.Logic
{
    /// <summary>Chooses which track configuration (segment variant) comes next.</summary>
    public sealed class SegmentSequencer
    {
        private readonly float[] _weights;
        private readonly IRandom _random;
        private readonly int _calmStartSegments;
        private int _issued;

        /// <param name="weights">Relative weight of each configuration; index 0 is the calm "start" configuration.</param>
        /// <param name="calmStartSegments">Number of initial segments that always use configuration 0.</param>
        public SegmentSequencer(float[] weights, IRandom random, int calmStartSegments = 2)
        {
            if (weights == null || weights.Length == 0) throw new ArgumentException("At least one configuration is required.", nameof(weights));
            _weights = weights;
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _calmStartSegments = Math.Max(0, calmStartSegments);
            Reset();
        }

        public int Last { get; private set; }

        public void Reset()
        {
            _issued = 0;
            Last = -1;
        }

        public int Next()
        {
            int result;
            if (_issued < _calmStartSegments || _weights.Length == 1)
            {
                result = 0;
            }
            else
            {
                result = PickWeighted(Last);
            }

            _issued++;
            Last = result;
            return result;
        }

        private int PickWeighted(int exclude)
        {
            float total = 0f;
            for (int i = 0; i < _weights.Length; i++)
            {
                if (i != exclude) total += Math.Max(0f, _weights[i]);
            }

            if (total <= 0f)
            {
                return exclude == 0 && _weights.Length > 1 ? 1 : 0;
            }

            float roll = _random.Value() * total;
            for (int i = 0; i < _weights.Length; i++)
            {
                if (i == exclude) continue;
                roll -= Math.Max(0f, _weights[i]);
                if (roll < 0f) return i;
            }

            for (int i = _weights.Length - 1; i >= 0; i--)
            {
                if (i != exclude && _weights[i] > 0f) return i;
            }

            return 0;
        }
    }
}
