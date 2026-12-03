using System;
using System.Collections.Generic;
using NUnit.Framework;
using WildRun.Logic;

namespace WildRun.Tests
{
    /// <summary>
    /// Plays generated runs with a simple autopilot using the real motor, difficulty curve, track planner and the
    /// same hitboxes the Unity colliders use. If the generator ever produced a sequence that is physically
    /// impossible at the current speed, the autopilot would crash.
    /// </summary>
    public class FairnessSimulationTests
    {
        private const float Dt = 1f / 60f;

        private sealed class Simulation
        {
            public readonly MotorSettings Motor = new MotorSettings();
            public readonly DifficultySettings Difficulty = new DifficultySettings();
            public readonly CollisionSettings Collision = new CollisionSettings();
            public readonly List<ObstacleRow> Rows = new List<ObstacleRow>();
            public readonly DifficultyModel Model;
            public readonly TrackPlanner Planner;
            public readonly RunnerMotor Runner;
            public float Z;

            public Simulation(int seed)
            {
                Model = new DifficultyModel(Difficulty, Motor);
                Planner = new TrackPlanner(Model, Motor, new CollectibleSettings(), new SeededRandom(seed));
                Runner = new RunnerMotor(Motor);
            }

            public void PlanAhead()
            {
                var scratch = new ObstacleRow();
                while (Planner.TryPlanNext(Z + 150f, scratch, null))
                {
                    var row = new ObstacleRow();
                    row.CopyFrom(scratch);
                    Rows.Add(row);
                }
            }

            public float RowEnd(ObstacleRow row)
            {
                float end = row.Z;
                for (int lane = 0; lane < LaneMath.LaneCount; lane++)
                {
                    if (row[lane] == ObstacleKind.None) continue;
                    end = Math.Max(end, ObstacleGeometry.WorldHitbox(row[lane], lane, row.Z, Motor.laneWidth).MaxZ);
                }

                return end;
            }

            /// <summary>Advances one frame; returns the obstacle hit, or null.</summary>
            public string Step()
            {
                float speed = Model.SpeedAt(Z);
                float previousZ = Z;
                Runner.Step(Dt);
                Z += speed * Dt;
                Box hitbox = Collision.SweptHitbox(Runner.X, Runner.Y, Z, previousZ, Runner.IsSliding);

                foreach (ObstacleRow row in Rows)
                {
                    if (row.Z > Z + 10f || RowEnd(row) < Z - 10f) continue;
                    for (int lane = 0; lane < LaneMath.LaneCount; lane++)
                    {
                        ObstacleKind kind = row[lane];
                        if (kind == ObstacleKind.None) continue;
                        if (ObstacleGeometry.WorldHitbox(kind, lane, row.Z, Motor.laneWidth).Overlaps(hitbox))
                        {
                            return string.Format("{0} in lane {1} of {2} at speed {3:0.0} (runner lane {4}, y {5:0.00}, sliding {6})",
                                kind, lane, row, speed, Runner.Lane, Runner.Y, Runner.IsSliding);
                        }

                        if (row.IsFullWidth) break;
                    }
                }

                return null;
            }
        }

        private static int ChooseLane(ObstacleRow row, int current)
        {
            int best = -1;
            int bestCost = int.MaxValue;
            for (int lane = 0; lane < LaneMath.LaneCount; lane++)
            {
                Clearance c = ObstacleRules.GetClearance(row[lane]);
                if (c == Clearance.Avoid) continue;
                int cost = Math.Abs(lane - current) * 10 + (c == Clearance.Free ? 0 : 1);
                if (cost < bestCost)
                {
                    bestCost = cost;
                    best = lane;
                }
            }

            return best;
        }

        [Test]
        public void AutopilotSurvivesGeneratedRuns([Range(1, 12)] int seed)
        {
            var sim = new Simulation(seed);
            const float targetDistance = 9000f;
            int rowIndex = 0;
            int targetLane = LaneMath.CenterLane;
            bool rowStarted = false;
            bool actionDone = false;

            while (sim.Z < targetDistance)
            {
                sim.PlanAhead();
                while (rowIndex < sim.Rows.Count && sim.RowEnd(sim.Rows[rowIndex]) < sim.Z - sim.Collision.hitboxBack)
                {
                    rowIndex++;
                    rowStarted = false;
                }

                ObstacleRow row = sim.Rows[rowIndex];
                if (!rowStarted)
                {
                    rowStarted = true;
                    actionDone = false;
                    targetLane = ChooseLane(row, sim.Runner.Lane);
                    Assert.GreaterOrEqual(targetLane, 0, "generator produced a row with no passable lane: " + row);
                }

                if (sim.Runner.Lane < targetLane) sim.Runner.Apply(RunnerCommand.MoveRight);
                else if (sim.Runner.Lane > targetLane) sim.Runner.Apply(RunnerCommand.MoveLeft);

                float speed = sim.Model.SpeedAt(sim.Z);
                float distance = row.Z - sim.Z;
                Clearance clearance = ObstacleRules.GetClearance(row[targetLane]);
                if (!actionDone && clearance == Clearance.Jump && distance <= speed * sim.Motor.jumpAirTime * 0.5f)
                {
                    sim.Runner.Apply(RunnerCommand.Jump);
                    actionDone = true;
                }
                else if (!actionDone && clearance == Clearance.Slide && distance <= speed * 0.25f + sim.Collision.hitboxFront)
                {
                    sim.Runner.Apply(RunnerCommand.Slide);
                    actionDone = true;
                }

                string hit = sim.Step();
                if (hit != null)
                {
                    Assert.Fail("Autopilot crashed at {0:0} m (seed {1}): {2}", sim.Z, seed, hit);
                }
            }

            Assert.Greater(sim.Rows.Count, 200);
            Assert.AreEqual(sim.Difficulty.maxSpeed, sim.Model.SpeedAt(sim.Z), 0.01f, "the run reached full speed");
        }

        [Test]
        public void PassiveRunnerCrashesQuickly()
        {
            // Control: proves the collision check in the simulation is meaningful.
            var sim = new Simulation(5);
            string hit = null;
            while (hit == null && sim.Z < 2000f)
            {
                sim.PlanAhead();
                hit = sim.Step();
            }

            Assert.IsNotNull(hit, "a runner that never reacts must hit something");
            Assert.Less(sim.Z, 1000f);
        }
    }
}
