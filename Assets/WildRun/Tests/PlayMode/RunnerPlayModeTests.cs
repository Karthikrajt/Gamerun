using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using WildRun.Logic;

namespace WildRun.Tests
{
    /// <summary>
    /// Boots the real game (tiger, track, spawners, UI) and drives it frame by frame through GameManager.Step,
    /// so results do not depend on the machine's frame rate.
    /// </summary>
    public class RunnerPlayModeTests
    {
        private const float Dt = 1f / 60f;

        private GameObject _root;
        private GameManager _game;
        private RunnerConfig _config;

        private TigerController Player => _game.Player;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            _config = RunnerConfig.CreateDefault();
            _config.randomSeed = 1234;
            // No generated obstacles: each test places exactly what it needs.
            _config.difficulty.safeStartDistance = 1000000f;

            _root = new GameObject("TestBootstrap");
            _root.SetActive(false);
            var bootstrap = _root.AddComponent<GameBootstrap>();
            bootstrap.Configure(_config);
            _root.SetActive(true);
            _game = bootstrap.Game;
            _game.ManualStepping = true;
            yield return null;

            Assert.AreEqual(GameState.MainMenu, _game.State);
            _game.StartRun();
            _game.BeginRunning();
            Assert.AreEqual(GameState.Running, _game.State);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Object.Destroy(_root);
            Object.Destroy(_config);
            Time.timeScale = 1f;
            yield return null;
        }

        /// <summary>Steps until the time elapses or the run stops.</summary>
        private void StepFor(float seconds)
        {
            int frames = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < frames && _game.State == GameState.Running; i++)
            {
                _game.Step(Dt);
            }
        }

        private float AheadOfNose(float seconds)
        {
            return Player.Z + _config.collision.hitboxFront + _game.Difficulty.SpeedAt(Player.Z) * seconds;
        }

        [Test]
        public void RunsForwardAutomatically()
        {
            float start = Player.Z;
            StepFor(1f);
            Assert.AreEqual(_config.difficulty.startSpeed, Player.Z - start, 0.5f);
            Assert.Greater(_game.Score.Distance, 0f);
        }

        [Test]
        public void SwitchesLanes()
        {
            Assert.IsTrue(_game.SendCommand(RunnerCommand.MoveLeft));
            StepFor(0.3f);
            Assert.AreEqual(-_config.motor.laneWidth, Player.transform.position.x, 0.01f);

            _game.SendCommand(RunnerCommand.MoveRight);
            _game.SendCommand(RunnerCommand.MoveRight);
            StepFor(0.5f);
            Assert.AreEqual(_config.motor.laneWidth, Player.transform.position.x, 0.01f);
            Assert.IsFalse(_game.SendCommand(RunnerCommand.MoveRight), "cannot leave the track");
        }

        [Test]
        public void JumpsAndLands()
        {
            _game.SendCommand(RunnerCommand.Jump);
            StepFor(_config.motor.jumpAirTime * 0.5f);
            Assert.Greater(Player.transform.position.y, _config.motor.jumpHeight * 0.9f);
            StepFor(_config.motor.jumpAirTime * 0.5f + 0.05f);
            Assert.AreEqual(0f, Player.transform.position.y, 0.001f);
            Assert.IsTrue(Player.Motor.IsGrounded);
        }

        [Test]
        public void SlideLowersHitboxThenRecovers()
        {
            _game.SendCommand(RunnerCommand.Slide);
            StepFor(0.1f);
            Assert.AreEqual(_config.collision.slidingHeight, Player.HitboxHeight, 1e-4f);
            StepFor(_config.motor.slideDuration);
            Assert.AreEqual(_config.collision.standingHeight, Player.HitboxHeight, 1e-4f);
        }

        [Test]
        public void RunningIntoRockEndsRun()
        {
            _game.Obstacles.SpawnObstacle(ObstacleKind.Rock, LaneMath.CenterLane, AheadOfNose(0.5f) + 1f);
            StepFor(2f);
            Assert.AreEqual(GameState.GameOver, _game.State);
            StringAssert.Contains("boulder", _game.CrashCause);
            Assert.IsFalse(Player.IsAlive);
        }

        [Test]
        public void ChangingLaneAvoidsRock()
        {
            _game.Obstacles.SpawnObstacle(ObstacleKind.Rock, LaneMath.CenterLane, AheadOfNose(1f) + 1f);
            _game.SendCommand(RunnerCommand.MoveLeft);
            StepFor(2f);
            Assert.AreEqual(GameState.Running, _game.State);
        }

        [Test]
        public void JumpClearsBarrierFireAndPit([Values(ObstacleKind.WoodenBarrier, ObstacleKind.Fire, ObstacleKind.Pit, ObstacleKind.FallenTree, ObstacleKind.BrokenBridge)] ObstacleKind kind)
        {
            // Placed so the tiger is near the top of its jump when it crosses the obstacle.
            _game.Obstacles.SpawnObstacle(kind, LaneMath.CenterLane, AheadOfNose(_config.motor.jumpAirTime * 0.5f));
            _game.SendCommand(RunnerCommand.Jump);
            StepFor(2f);
            Assert.AreEqual(GameState.Running, _game.State, kind + " should be cleared by jumping");
        }

        [Test]
        public void JumpObstaclesEndRunWithoutJumping([Values(ObstacleKind.WoodenBarrier, ObstacleKind.Fire, ObstacleKind.Pit, ObstacleKind.FallenTree, ObstacleKind.BrokenBridge)] ObstacleKind kind)
        {
            _game.Obstacles.SpawnObstacle(kind, LaneMath.CenterLane, AheadOfNose(0.5f) + 2f);
            StepFor(2f);
            Assert.AreEqual(GameState.GameOver, _game.State, kind + " should end the run");
        }

        [Test]
        public void SlidePassesUnderVines()
        {
            _game.Obstacles.SpawnObstacle(ObstacleKind.HangingVines, LaneMath.CenterLane, AheadOfNose(0.3f));
            _game.SendCommand(RunnerCommand.Slide);
            StepFor(1.5f);
            Assert.AreEqual(GameState.Running, _game.State);
        }

        [Test]
        public void StandingIntoVinesEndsRun()
        {
            _game.Obstacles.SpawnObstacle(ObstacleKind.HangingVines, LaneMath.CenterLane, AheadOfNose(0.5f) + 2f);
            StepFor(2f);
            Assert.AreEqual(GameState.GameOver, _game.State);
        }

        [Test]
        public void SideBumpStumblesAndSecondBumpEndsRun()
        {
            // A rock already alongside the tiger in the left lane.
            _game.Obstacles.SpawnObstacle(ObstacleKind.Rock, 0, Player.Z + 0.3f);
            _game.SendCommand(RunnerCommand.MoveLeft);
            StepFor(0.5f);
            Assert.AreEqual(GameState.Running, _game.State, "first side bump is forgiven");
            Assert.AreEqual(1, _game.Stumbles);
            Assert.AreEqual(LaneMath.CenterLane, Player.Motor.Lane, "tiger bounces back to its lane");

            _game.Obstacles.SpawnObstacle(ObstacleKind.Rock, 2, Player.Z + 0.3f);
            _game.SendCommand(RunnerCommand.MoveRight);
            StepFor(0.5f);
            Assert.AreEqual(GameState.GameOver, _game.State, "second bump within the window ends the run");
        }

        [Test]
        public void CollectsCoinsAndGems()
        {
            float z = Player.Z + 6f;
            _game.Collectibles.Spawn(new List<CollectiblePlacement>
            {
                new CollectiblePlacement(LaneMath.CenterLane, z, 0.9f, CollectibleKind.Coin),
                new CollectiblePlacement(LaneMath.CenterLane, z + 2f, 0.9f, CollectibleKind.Coin),
                new CollectiblePlacement(LaneMath.CenterLane, z + 4f, 0.9f, CollectibleKind.Gem),
                new CollectiblePlacement(0, z + 4f, 0.9f, CollectibleKind.Coin) // other lane: not collected
            });

            StepFor(1.5f);
            Assert.AreEqual(2, _game.Score.Coins);
            Assert.AreEqual(1, _game.Score.Gems);
            int expected = Mathf.FloorToInt(_game.Score.Distance * _config.score.pointsPerMetre)
                           + 2 * _config.score.pointsPerCoin + _config.score.pointsPerGem;
            Assert.AreEqual(expected, _game.Score.Score);
        }

        [Test]
        public void TrackStaysContinuousAndRecyclesSegments()
        {
            for (int second = 0; second < 30; second++)
            {
                StepFor(1f);
                Assert.IsTrue(_game.Track.IsContinuous());
                Assert.LessOrEqual(_game.Track.FirstStartZ, Player.Z);
                Assert.GreaterOrEqual(_game.Track.LastEndZ, Player.Z + _config.track.segmentLength * 2f);
                Assert.LessOrEqual(_game.Track.Active.Count, _config.track.segmentsAhead + 3);
            }
        }

        [Test]
        public void GeneratedObstaclesSpawnAheadAndRecycle()
        {
            _config.difficulty.safeStartDistance = 55f;
            _game.Obstacles.ResetSpawner();
            int maxActive = 0;
            for (float z = 0f; z < 4000f; z += 5f)
            {
                _game.Obstacles.Tick(z);
                maxActive = Mathf.Max(maxActive, _game.Obstacles.ActiveCount);
                foreach (ObstacleView view in _game.Obstacles.Active)
                {
                    Assert.Greater(view.EndZ, z - _config.track.recycleBehind - 0.01f);
                }
            }

            Assert.Greater(maxActive, 0);
            Assert.Less(maxActive, 60, "obstacles behind the player must be recycled");
        }

        [Test]
        public void SpeedIncreasesOverTime()
        {
            StepFor(1f);
            float early = Player.Speed;
            StepFor(20f);
            Assert.Greater(Player.Speed, early + 1f);
        }

        [Test]
        public void PauseFreezesAndResumeContinues()
        {
            _game.Pause();
            Assert.AreEqual(GameState.Paused, _game.State);
            Assert.AreEqual(0f, Time.timeScale);
            float z = Player.Z;
            _game.Step(Dt);
            Assert.AreEqual(z, Player.Z, "no movement while paused");
            _game.Resume();
            Assert.AreEqual(GameState.Running, _game.State);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void RestartResetsTheRun()
        {
            _game.Collectibles.Spawn(new List<CollectiblePlacement> { new CollectiblePlacement(1, Player.Z + 4f, 0.9f, CollectibleKind.Coin) });
            StepFor(1f);
            _game.Obstacles.SpawnObstacle(ObstacleKind.Rock, LaneMath.CenterLane, AheadOfNose(0.3f) + 1f);
            StepFor(2f);
            Assert.AreEqual(GameState.GameOver, _game.State);

            _game.Restart();
            Assert.AreEqual(GameState.Ready, _game.State);
            Assert.AreEqual(0f, Player.Z);
            Assert.IsTrue(Player.IsAlive);
            Assert.AreEqual(0, _game.Score.Score);
            Assert.AreEqual(0, _game.Score.Coins);
            Assert.AreEqual(0, _game.Obstacles.ActiveCount);

            _game.BeginRunning();
            StepFor(0.5f);
            Assert.AreEqual(GameState.Running, _game.State);
            Assert.Greater(Player.Z, 0f);
        }

        [Test]
        public void MainMenuAfterGameOver()
        {
            _game.Obstacles.SpawnObstacle(ObstacleKind.Rock, LaneMath.CenterLane, AheadOfNose(0.3f) + 1f);
            StepFor(2f);
            _game.GoToMainMenu();
            Assert.AreEqual(GameState.MainMenu, _game.State);
            _game.StartRun();
            Assert.AreEqual(GameState.Ready, _game.State);
        }
    }
}
