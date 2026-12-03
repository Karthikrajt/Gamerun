using NUnit.Framework;
using WildRun.Logic;

namespace WildRun.Tests
{
    public class FlowAndDifficultyTests
    {
        [Test]
        public void SpeedIncreasesMonotonicallyAndIsCapped()
        {
            var settings = new DifficultySettings();
            var model = new DifficultyModel(settings, new MotorSettings());
            float last = model.SpeedAt(0f);
            Assert.AreEqual(settings.startSpeed, last, 1e-4f);
            for (float d = 50f; d <= 20000f; d += 50f)
            {
                float speed = model.SpeedAt(d);
                Assert.GreaterOrEqual(speed, last);
                Assert.LessOrEqual(speed, settings.maxSpeed + 1e-4f);
                last = speed;
            }

            Assert.AreEqual(settings.maxSpeed, model.SpeedAt(settings.speedRampDistance), 1e-3f);
        }

        [Test]
        public void ObstaclesGetDenserButNeverUnfair()
        {
            var motor = new MotorSettings();
            var model = new DifficultyModel(new DifficultySettings(), motor);
            float early = model.NominalRowGap(100f) / model.SpeedAt(100f);
            float late = model.NominalRowGap(4000f) / model.SpeedAt(4000f);
            Assert.Less(late, early, "time between obstacles should shrink");
            Assert.GreaterOrEqual(model.NominalRowGap(20000f), model.MinimumRowGap(model.SpeedAt(20000f)) - 1e-3f);
            Assert.Greater(model.PatternDifficultyAt(4000f), model.PatternDifficultyAt(500f));
            Assert.AreEqual(0f, model.PatternDifficultyAt(0f));
        }

        [Test]
        public void MaxLaneShiftShrinksWithLessTime()
        {
            var model = new DifficultyModel(new DifficultySettings(), new MotorSettings());
            Assert.AreEqual(2, model.MaxLaneShift(40f, 13f));
            Assert.AreEqual(0, model.MaxLaneShift(5f, 30f));
        }

        [Test]
        public void StateMachineFollowsTheGameFlow()
        {
            var sm = new GameStateMachine();
            Assert.AreEqual(GameState.Initializing, sm.Current);
            Assert.IsTrue(sm.TryTransition(GameState.MainMenu));
            Assert.IsTrue(sm.TryTransition(GameState.Ready));
            Assert.IsTrue(sm.TryTransition(GameState.Running));
            Assert.IsTrue(sm.TryTransition(GameState.Paused));
            Assert.IsTrue(sm.TryTransition(GameState.Running));
            Assert.IsTrue(sm.TryTransition(GameState.GameOver));
            Assert.IsTrue(sm.TryTransition(GameState.Restarting));
            Assert.IsTrue(sm.TryTransition(GameState.Ready));
        }

        [Test]
        public void StateMachineRejectsIllegalTransitions()
        {
            var sm = new GameStateMachine();
            int events = 0;
            sm.StateChanged += (a, b) => events++;
            Assert.IsFalse(sm.TryTransition(GameState.Running));
            Assert.IsFalse(sm.TryTransition(GameState.GameOver));
            Assert.AreEqual(GameState.Initializing, sm.Current);
            Assert.AreEqual(0, events);

            sm.TryTransition(GameState.MainMenu);
            Assert.IsFalse(sm.TryTransition(GameState.GameOver));
            Assert.IsFalse(sm.TryTransition(GameState.MainMenu), "self transitions are not allowed");
        }

        [Test]
        public void SwipeClassification()
        {
            Assert.AreEqual(SwipeDirection.None, SwipeDetector.Classify(10f, 5f, 50f));
            Assert.AreEqual(SwipeDirection.Left, SwipeDetector.Classify(-80f, 20f, 50f));
            Assert.AreEqual(SwipeDirection.Right, SwipeDetector.Classify(80f, -30f, 50f));
            Assert.AreEqual(SwipeDirection.Up, SwipeDetector.Classify(20f, 90f, 50f));
            Assert.AreEqual(SwipeDirection.Down, SwipeDetector.Classify(-20f, -90f, 50f));
        }

        [Test]
        public void SwipeFiresDuringDragAndCanChain()
        {
            var swipe = new SwipeDetector(50f, 0.5f);
            swipe.Begin(100f, 100f, 0f);
            Assert.AreEqual(SwipeDirection.None, swipe.Move(120f, 100f, 0.02f));
            Assert.AreEqual(SwipeDirection.Right, swipe.Move(160f, 100f, 0.05f));
            Assert.AreEqual(SwipeDirection.None, swipe.Move(170f, 100f, 0.06f), "must not fire twice for one motion");
            Assert.AreEqual(SwipeDirection.Up, swipe.Move(170f, 170f, 0.1f), "a second motion in the same touch chains");
        }

        [Test]
        public void SlowDragDoesNotFire()
        {
            var swipe = new SwipeDetector(50f, 0.3f);
            swipe.Begin(0f, 0f, 0f);
            Assert.AreEqual(SwipeDirection.None, swipe.Move(30f, 0f, 0.4f));
            Assert.AreEqual(SwipeDirection.None, swipe.End(60f, 0f, 0.8f));
        }

        [Test]
        public void SwipeMapsToCommands()
        {
            Assert.AreEqual(RunnerCommand.MoveLeft, SwipeDetector.ToCommand(SwipeDirection.Left));
            Assert.AreEqual(RunnerCommand.MoveRight, SwipeDetector.ToCommand(SwipeDirection.Right));
            Assert.AreEqual(RunnerCommand.Jump, SwipeDetector.ToCommand(SwipeDirection.Up));
            Assert.AreEqual(RunnerCommand.Slide, SwipeDetector.ToCommand(SwipeDirection.Down));
        }
    }
}
