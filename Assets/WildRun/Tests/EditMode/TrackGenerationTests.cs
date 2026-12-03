using System.Collections.Generic;
using NUnit.Framework;
using WildRun.Logic;

namespace WildRun.Tests
{
    public class TrackGenerationTests
    {
        private static ObstacleRow Row(ObstacleKind a, ObstacleKind b, ObstacleKind c)
        {
            var row = new ObstacleRow();
            row[0] = a;
            row[1] = b;
            row[2] = c;
            return row;
        }

        [Test]
        public void ThreeRocksAreRejected()
        {
            Assert.IsFalse(ObstacleRowValidator.IsPassable(Row(ObstacleKind.Rock, ObstacleKind.Rock, ObstacleKind.Rock)));
        }

        [Test]
        public void FullRowsWithJumpOrSlidePathArePassable()
        {
            Assert.IsTrue(ObstacleRowValidator.IsPassable(Row(ObstacleKind.Rock, ObstacleKind.Rock, ObstacleKind.Fire)));
            Assert.IsTrue(ObstacleRowValidator.IsPassable(Row(ObstacleKind.Rock, ObstacleKind.HangingVines, ObstacleKind.Rock)));
            var tree = new ObstacleRow();
            tree.Fill(ObstacleKind.FallenTree);
            Assert.IsTrue(ObstacleRowValidator.IsPassable(tree));
        }

        [Test]
        public void ReachabilityRespectsLaneShift()
        {
            int left = LaneMath.LaneBit(0);
            int right = LaneMath.LaneBit(2);
            Assert.IsFalse(ObstacleRowValidator.IsReachable(left, right, 1));
            Assert.IsTrue(ObstacleRowValidator.IsReachable(left, right, 2));
            Assert.IsTrue(ObstacleRowValidator.IsReachable(left, left, 0));
        }

        [Test]
        public void GeneratorNeverProducesImpossibleRows([Values(1, 2, 3, 42, 1234)] int seed)
        {
            var generator = new ObstaclePatternGenerator(new SeededRandom(seed));
            var random = new SeededRandom(seed * 7);
            var row = new ObstacleRow();
            int previousSafe = LaneMath.AllLanesMask;

            for (int i = 0; i < 5000; i++)
            {
                float difficulty = (i % 100) / 99f;
                int maxShift = random.Range(0, 3);
                generator.Generate(row, difficulty, previousSafe, maxShift);

                Assert.IsTrue(ObstacleRowValidator.IsPassable(row), "row {0} has no passable lane: {1}", i, row);
                Assert.IsTrue(ObstacleRowValidator.IsReachable(previousSafe, row.SafeMask, maxShift),
                    "row {0} unreachable from mask {1} with shift {2}: {3}", i, previousSafe, maxShift, row);
                previousSafe = row.IsEmpty ? LaneMath.AllLanesMask : row.SafeMask;
            }
        }

        [Test]
        public void HarderRowsContainMoreObstacles()
        {
            var generator = new ObstaclePatternGenerator(new SeededRandom(5));
            var row = new ObstacleRow();
            int easy = 0, hard = 0;
            for (int i = 0; i < 3000; i++)
            {
                generator.Generate(row, 0f, LaneMath.AllLanesMask, 2);
                easy += row.ObstacleCount;
                generator.Generate(row, 1f, LaneMath.AllLanesMask, 2);
                hard += row.ObstacleCount;
            }

            Assert.Greater(hard, easy * 1.2f);
        }

        [Test]
        public void FullWidthRowsUseOneKindAcrossAllLanes()
        {
            var generator = new ObstaclePatternGenerator(new SeededRandom(9));
            var row = new ObstacleRow();
            int seen = 0;
            for (int i = 0; i < 2000; i++)
            {
                generator.Generate(row, 1f, LaneMath.AllLanesMask, 2);
                if (!row.IsFullWidth) continue;
                seen++;
                Assert.AreEqual(row[0], row[1]);
                Assert.AreEqual(row[0], row[2]);
            }

            Assert.Greater(seen, 0);
        }

        [Test]
        public void PlannerRowsAreOrderedSpacedAndSafe([Values(3, 77)] int seed)
        {
            var motor = new MotorSettings();
            var difficulty = new DifficultyModel(new DifficultySettings(), motor);
            var planner = new TrackPlanner(difficulty, motor, new CollectibleSettings(), new SeededRandom(seed));
            var row = new ObstacleRow();
            var coins = new List<CollectiblePlacement>();
            var previous = new ObstacleRow();
            previous.Z = 0f;
            int previousSafe = LaneMath.AllLanesMask;

            Assert.IsTrue(planner.TryPlanNext(10000f, row, coins));
            Assert.GreaterOrEqual(row.Z, difficulty.Settings.safeStartDistance - 0.01f, "no obstacles in the safe start");
            previous.CopyFrom(row);
            previousSafe = row.SafeMask;

            int rows = 1;
            while (planner.TryPlanNext(20000f, row, coins))
            {
                float gap = row.Z - previous.Z;
                float speed = difficulty.SpeedAt(previous.Z);
                Assert.GreaterOrEqual(gap, difficulty.MinimumRowGap(speed) - 0.01f, "rows too close at z={0}", row.Z);
                Assert.IsTrue(ObstacleRowValidator.IsPassable(row));
                Assert.IsTrue(ObstacleRowValidator.IsReachable(previousSafe, row.SafeMask, difficulty.MaxLaneShift(gap, difficulty.SpeedAt(row.Z))));
                previous.CopyFrom(row);
                previousSafe = row.SafeMask;
                rows++;
            }

            Assert.Greater(rows, 400);
            Assert.IsFalse(planner.TryPlanNext(0f, row, coins), "nothing is planned behind the horizon");
        }

        [Test]
        public void PlannerResetStartsAgainFromSafeStart()
        {
            var motor = new MotorSettings();
            var difficulty = new DifficultyModel(new DifficultySettings(), motor);
            var planner = new TrackPlanner(difficulty, motor, new CollectibleSettings(), new SeededRandom(1));
            var row = new ObstacleRow();
            while (planner.TryPlanNext(800f, row, null)) { }
            planner.Reset(0f);
            Assert.AreEqual(0, planner.RowsPlanned);
            Assert.AreEqual(difficulty.Settings.safeStartDistance, planner.NextRowZ, 1e-4f);
        }

        [Test]
        public void SegmentSequencerStartsCalmAndAvoidsRepeats()
        {
            var sequencer = new SegmentSequencer(new[] { 1f, 1f, 1f }, new SeededRandom(4), calmStartSegments: 2);
            Assert.AreEqual(0, sequencer.Next());
            Assert.AreEqual(0, sequencer.Next());
            int last = sequencer.Next();
            for (int i = 0; i < 500; i++)
            {
                int next = sequencer.Next();
                Assert.AreNotEqual(last, next);
                Assert.That(next, Is.InRange(0, 2));
                last = next;
            }
        }
    }
}
