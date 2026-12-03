using NUnit.Framework;
using WildRun.Logic;

namespace WildRun.Tests
{
    public class RunnerMotorTests
    {
        private const float Dt = 1f / 60f;
        private MotorSettings _settings;
        private RunnerMotor _motor;

        [SetUp]
        public void SetUp()
        {
            _settings = new MotorSettings();
            _motor = new RunnerMotor(_settings);
        }

        private void Simulate(float seconds)
        {
            int steps = (int)System.Math.Ceiling(seconds / Dt);
            for (int i = 0; i < steps; i++) _motor.Step(Dt);
        }

        [Test]
        public void StartsGroundedInCentreLane()
        {
            Assert.AreEqual(LaneMath.CenterLane, _motor.Lane);
            Assert.AreEqual(0f, _motor.X, 1e-5f);
            Assert.IsTrue(_motor.IsGrounded);
            Assert.IsFalse(_motor.IsSliding);
        }

        [Test]
        public void MoveLeftAndRightChangeLaneAndReachLaneCentre()
        {
            Assert.IsTrue(_motor.Apply(RunnerCommand.MoveLeft));
            Assert.AreEqual(0, _motor.Lane);
            Simulate(_settings.laneChangeDuration + 0.05f);
            Assert.AreEqual(-_settings.laneWidth, _motor.X, 1e-4f);

            Assert.IsTrue(_motor.Apply(RunnerCommand.MoveRight));
            Assert.IsTrue(_motor.Apply(RunnerCommand.MoveRight));
            Assert.AreEqual(2, _motor.Lane);
            Simulate(2f * _settings.laneChangeDuration + 0.05f);
            Assert.AreEqual(_settings.laneWidth, _motor.X, 1e-4f);
        }

        [Test]
        public void CannotMovePastOuterLanes()
        {
            _motor.Apply(RunnerCommand.MoveLeft);
            Assert.IsFalse(_motor.Apply(RunnerCommand.MoveLeft));
            Assert.AreEqual(0, _motor.Lane);

            _motor.Reset(2);
            Assert.IsFalse(_motor.Apply(RunnerCommand.MoveRight));
            Assert.AreEqual(2, _motor.Lane);
        }

        [Test]
        public void LaneChangeIsSmoothNotInstant()
        {
            _motor.Apply(RunnerCommand.MoveRight);
            _motor.Step(Dt);
            Assert.Greater(_motor.X, 0f);
            Assert.Less(_motor.X, _settings.laneWidth);
            Assert.IsTrue(_motor.IsChangingLane);
        }

        [Test]
        public void JumpReachesConfiguredHeightAndLandsAfterAirTime()
        {
            int jumped = 0, landed = 0;
            _motor.Jumped += () => jumped++;
            _motor.Landed += () => landed++;

            _motor.Apply(RunnerCommand.Jump);
            Assert.IsFalse(_motor.IsGrounded);
            Assert.AreEqual(1, jumped);

            float peak = 0f;
            float time = 0f;
            while (!_motor.IsGrounded && time < 5f)
            {
                _motor.Step(Dt);
                time += Dt;
                if (_motor.Y > peak) peak = _motor.Y;
            }

            Assert.AreEqual(1, landed);
            Assert.AreEqual(_settings.jumpHeight, peak, 0.05f);
            Assert.AreEqual(_settings.jumpAirTime, time, 2f * Dt);
            Assert.AreEqual(0f, _motor.Y);
        }

        [Test]
        public void CannotDoubleJump()
        {
            int jumps = 0;
            _motor.Jumped += () => jumps++;
            _motor.Apply(RunnerCommand.Jump);
            Simulate(0.2f);
            _motor.Apply(RunnerCommand.Jump);
            Simulate(0.05f);
            Assert.AreEqual(1, jumps);
        }

        [Test]
        public void JumpPressedJustBeforeLandingIsBuffered()
        {
            int jumps = 0;
            _motor.Jumped += () => jumps++;
            _motor.Apply(RunnerCommand.Jump);
            Simulate(_settings.jumpAirTime - 0.08f);
            Assert.IsFalse(_motor.IsGrounded);

            _motor.Apply(RunnerCommand.Jump);
            Simulate(0.12f);
            Assert.AreEqual(2, jumps, "buffered jump should fire on landing");
        }

        [Test]
        public void SlideLastsConfiguredDuration()
        {
            _motor.Apply(RunnerCommand.Slide);
            Assert.IsTrue(_motor.IsSliding);
            Simulate(_settings.slideDuration - 0.1f);
            Assert.IsTrue(_motor.IsSliding);
            Simulate(0.15f);
            Assert.IsFalse(_motor.IsSliding);
        }

        [Test]
        public void JumpCancelsSlide()
        {
            _motor.Apply(RunnerCommand.Slide);
            _motor.Step(Dt);
            _motor.Apply(RunnerCommand.Jump);
            Assert.IsFalse(_motor.IsSliding);
            Assert.IsFalse(_motor.IsGrounded);
        }

        [Test]
        public void SlideInAirFastFallsAndSlidesOnLanding()
        {
            _motor.Apply(RunnerCommand.Jump);
            Simulate(0.1f);
            _motor.Apply(RunnerCommand.Slide);

            float time = 0f;
            while (!_motor.IsGrounded && time < 2f)
            {
                _motor.Step(Dt);
                time += Dt;
            }

            Assert.Less(time + 0.1f, _settings.jumpAirTime, "fast fall should land earlier than a normal jump");
            Assert.IsTrue(_motor.IsSliding);
        }

        [Test]
        public void CanChangeLaneWhileAirborne()
        {
            _motor.Apply(RunnerCommand.Jump);
            _motor.Apply(RunnerCommand.MoveLeft);
            Simulate(0.3f);
            Assert.AreEqual(-_settings.laneWidth, _motor.X, 1e-4f);
            Assert.IsFalse(_motor.IsGrounded);
        }

        [Test]
        public void RevertLaneReturnsToPreviousLane()
        {
            _motor.Apply(RunnerCommand.MoveRight);
            _motor.Step(Dt);
            _motor.RevertLane();
            Assert.AreEqual(1, _motor.Lane);
            Simulate(0.5f);
            Assert.AreEqual(0f, _motor.X, 1e-4f);
        }

        [Test]
        public void ResetRestoresInitialState()
        {
            _motor.Apply(RunnerCommand.MoveLeft);
            _motor.Apply(RunnerCommand.Jump);
            Simulate(0.2f);
            _motor.Reset();
            Assert.AreEqual(1, _motor.Lane);
            Assert.AreEqual(0f, _motor.X);
            Assert.AreEqual(0f, _motor.Y);
            Assert.IsTrue(_motor.IsGrounded);
        }
    }
}
