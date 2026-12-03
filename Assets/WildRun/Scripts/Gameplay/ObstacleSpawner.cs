using System.Collections.Generic;
using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>Turns <see cref="TrackPlanner"/> rows into pooled obstacles and hands coin placements to the collectibles.</summary>
    public sealed class ObstacleSpawner : MonoBehaviour
    {
        private static readonly ObstacleKind[] AllKinds =
        {
            ObstacleKind.FallenTree, ObstacleKind.Rock, ObstacleKind.WoodenBarrier, ObstacleKind.Fire,
            ObstacleKind.Pit, ObstacleKind.HangingVines, ObstacleKind.BrokenBridge
        };

        private readonly Dictionary<ObstacleKind, ComponentPool<ObstacleView>> _pools = new Dictionary<ObstacleKind, ComponentPool<ObstacleView>>();
        private readonly List<ObstacleView> _active = new List<ObstacleView>(64);
        private readonly ObstacleRow _row = new ObstacleRow();
        private readonly List<CollectiblePlacement> _placements = new List<CollectiblePlacement>(64);

        private RunnerConfig _config;
        private TrackPlanner _planner;
        private CollectibleSpawner _collectibles;

        public int ActiveCount => _active.Count;
        public IReadOnlyList<ObstacleView> Active => _active;

        public void Initialize(RunnerConfig config, MaterialLibrary materials, TrackPlanner planner, CollectibleSpawner collectibles)
        {
            _config = config;
            _planner = planner;
            _collectibles = collectibles;
            var factory = new ObstacleFactory(materials, config.motor.laneWidth, transform);
            foreach (ObstacleKind kind in AllKinds)
            {
                ObstacleKind captured = kind;
                _pools[kind] = new ComponentPool<ObstacleView>(() => factory.Create(captured), prewarm: 3);
            }
        }

        public void ResetSpawner()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                _pools[_active[i].Kind].Release(_active[i]);
            }

            _active.Clear();
            _planner.Reset(0f);
        }

        public void Tick(float playerZ)
        {
            float horizon = playerZ + _config.track.spawnAhead;
            while (_planner.TryPlanNext(horizon, _row, _placements))
            {
                SpawnRow(_row);
                _collectibles.Spawn(_placements);
                _placements.Clear();
            }

            float recycleZ = playerZ - _config.track.recycleBehind;
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ObstacleView view = _active[i];
                if (view.EndZ < recycleZ)
                {
                    _pools[view.Kind].Release(view);
                    _active.RemoveAt(i);
                }
            }
        }

        private void SpawnRow(ObstacleRow row)
        {
            if (row.IsFullWidth)
            {
                Spawn(row[0], LaneMath.CenterLane, 0f, row.Z);
                return;
            }

            for (int lane = 0; lane < LaneMath.LaneCount; lane++)
            {
                ObstacleKind kind = row[lane];
                if (kind == ObstacleKind.None) continue;
                Spawn(kind, lane, LaneMath.LaneToX(lane, _config.motor.laneWidth), row.Z);
            }
        }

        /// <summary>Places one obstacle directly (full-width kinds ignore the lane). Used by tests and tools.</summary>
        public ObstacleView SpawnObstacle(ObstacleKind kind, int lane, float z)
        {
            float x = ObstacleRules.IsFullWidth(kind) ? 0f : LaneMath.LaneToX(lane, _config.motor.laneWidth);
            return Spawn(kind, ObstacleRules.IsFullWidth(kind) ? LaneMath.CenterLane : lane, x, z);
        }

        private ObstacleView Spawn(ObstacleKind kind, int lane, float x, float z)
        {
            ObstacleView view = _pools[kind].Get();
            view.Place(lane, x, z);
            _active.Add(view);
            return view;
        }
    }
}
