using System.Collections.Generic;
using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>Keeps a continuous path of pooled segments in front of the player and recycles the ones behind.</summary>
    public sealed class TrackManager : MonoBehaviour
    {
        private readonly List<TrackSegmentView> _active = new List<TrackSegmentView>(16);
        private readonly List<ComponentPool<TrackSegmentView>> _pools = new List<ComponentPool<TrackSegmentView>>();

        private RunnerConfig _config;
        private SegmentSequencer _sequencer;
        private float _nextStartZ;

        public IReadOnlyList<TrackSegmentView> Active => _active;
        public float FirstStartZ => _active.Count > 0 ? _active[0].StartZ : 0f;
        public float LastEndZ => _active.Count > 0 ? _active[_active.Count - 1].EndZ : 0f;

        public void Initialize(RunnerConfig config, MaterialLibrary materials, IRandom random)
        {
            _config = config;
            var builder = new JungleSegmentBuilder(materials, config.motor.laneWidth);
            float length = config.track.segmentLength;

            float[] weights = new float[JungleSegmentBuilder.ConfigurationCount];
            for (int i = 0; i < weights.Length; i++)
            {
                weights[i] = config.track.configurationWeights != null && i < config.track.configurationWeights.Length
                    ? config.track.configurationWeights[i]
                    : 1f;
            }

            _sequencer = new SegmentSequencer(weights, random, config.track.calmStartSegments);
            for (int i = 0; i < JungleSegmentBuilder.ConfigurationCount; i++)
            {
                int configuration = i;
                _pools.Add(new ComponentPool<TrackSegmentView>(() => builder.Build(configuration, length, transform), prewarm: 2));
            }
        }

        /// <summary>Clears the track and lays it out again from just behind the start line.</summary>
        public void ResetTrack()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _pools[_active[i].Configuration].Release(_active[i]);
            }

            _active.Clear();
            _sequencer.Reset();
            _nextStartZ = -_config.track.segmentLength;
            Tick(0f);
        }

        public void Tick(float playerZ)
        {
            float length = _config.track.segmentLength;
            float aheadZ = playerZ + length * Mathf.Max(2, _config.track.segmentsAhead);
            while (_nextStartZ < aheadZ)
            {
                int configuration = _sequencer.Next();
                TrackSegmentView segment = _pools[configuration].Get();
                segment.Place(_nextStartZ);
                _active.Add(segment);
                _nextStartZ += length;
            }

            float recycleZ = playerZ - _config.track.recycleBehind;
            while (_active.Count > 0 && _active[0].EndZ < recycleZ)
            {
                _pools[_active[0].Configuration].Release(_active[0]);
                _active.RemoveAt(0);
            }
        }

        /// <summary>True when there is no gap between consecutive active segments (used by tests).</summary>
        public bool IsContinuous()
        {
            for (int i = 1; i < _active.Count; i++)
            {
                if (Mathf.Abs(_active[i].StartZ - _active[i - 1].EndZ) > 0.001f) return false;
            }

            return true;
        }
    }
}
