using System;
using System.Collections.Generic;
using NUnit.Framework;
using WildRun.Logic;

namespace WildRun.Tests
{
    public class CollectibleAndScoreTests
    {
        [Test]
        public void CoinsNeverOverlapRocks([Values(11, 12, 13)] int seed)
        {
            var motor = new MotorSettings();
            var settings = new CollectibleSettings();
            var difficulty = new DifficultyModel(new DifficultySettings(), motor);
            var planner = new TrackPlanner(difficulty, motor, settings, new SeededRandom(seed));
            var row = new ObstacleRow();
            var coins = new List<CollectiblePlacement>();
            var rows = new List<ObstacleRow>();

            while (planner.TryPlanNext(15000f, row, coins))
            {
                var copy = new ObstacleRow();
                copy.CopyFrom(row);
                rows.Add(copy);
            }

            Assert.Greater(coins.Count, 500);
            const float rockHalfDepth = 1.2f;
            foreach (CollectiblePlacement coin in coins)
            {
                Assert.That(coin.Lane, Is.InRange(0, 2));
                foreach (ObstacleRow r in rows)
                {
                    if (r[coin.Lane] == ObstacleKind.Rock)
                    {
                        Assert.Greater(Math.Abs(coin.Z - r.Z), rockHalfDepth, "coin at z={0} inside rock at {1}", coin.Z, r.Z);
                    }
                }
            }
        }

        [Test]
        public void CoinsArcOverJumpableObstacles()
        {
            var motor = new MotorSettings();
            var settings = new CollectibleSettings { emptyStretchChance = 0f, gemChance = 0f };
            var planner = new CollectiblePlanner(settings, motor, new SeededRandom(2));
            var previous = new ObstacleRow { Z = 0f };
            var next = new ObstacleRow { Z = 40f };
            next.Fill(ObstacleKind.FallenTree);
            var coins = new List<CollectiblePlacement>();

            planner.Plan(previous, next, 15f, coins);

            CollectiblePlacement highest = coins[0];
            foreach (CollectiblePlacement c in coins) if (c.Height > highest.Height) highest = c;
            Assert.Greater(highest.Height, settings.groundHeight + motor.jumpHeight * 0.8f);
            Assert.AreEqual(next.Z, highest.Z, 2.5f);
        }

        [Test]
        public void CoinsGoUnderVinesAtSlideHeight()
        {
            var motor = new MotorSettings();
            var settings = new CollectibleSettings { emptyStretchChance = 0f, gemChance = 0f };
            var planner = new CollectiblePlanner(settings, motor, new SeededRandom(3));
            var previous = new ObstacleRow { Z = 0f };
            var next = new ObstacleRow { Z = 40f };
            next.Fill(ObstacleKind.HangingVines);
            var coins = new List<CollectiblePlacement>();

            planner.Plan(previous, next, 15f, coins);

            foreach (CollectiblePlacement c in coins)
            {
                if (Math.Abs(c.Z - next.Z) < 1f)
                {
                    Assert.AreEqual(settings.slideHeight, c.Height, 1e-4f);
                }
            }
        }

        [Test]
        public void ScoreCombinesDistanceCoinsAndGems()
        {
            var score = new ScoreTracker(new ScoreSettings { pointsPerMetre = 1f, pointsPerCoin = 10, pointsPerGem = 50 });
            score.Reset();
            score.AddDistance(123.9f);
            score.AddCoins(3);
            score.AddGems(1);
            Assert.AreEqual(123 + 30 + 50, score.Score);
            Assert.AreEqual(3, score.Coins);
            Assert.AreEqual(1, score.Gems);
        }

        [Test]
        public void ScoreRaisesChangedAndResets()
        {
            var score = new ScoreTracker(new ScoreSettings());
            int changes = 0;
            score.Changed += () => changes++;
            score.AddCoins();
            Assert.AreEqual(1, changes);
            score.Reset();
            Assert.AreEqual(0, score.Score);
            Assert.AreEqual(0f, score.Distance);
        }

        [Test]
        public void ScoreIgnoresNegativeInput()
        {
            var score = new ScoreTracker(new ScoreSettings());
            score.AddDistance(-5f);
            score.AddCoins(-2);
            Assert.AreEqual(0, score.Score);
        }
    }
}
