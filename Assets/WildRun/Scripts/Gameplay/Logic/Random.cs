using System;

namespace WildRun.Logic
{
    /// <summary>Random source abstraction so generators are deterministic and testable.</summary>
    public interface IRandom
    {
        /// <summary>Uniform value in [0, 1).</summary>
        float Value();

        /// <summary>Uniform integer in [minInclusive, maxExclusive).</summary>
        int Range(int minInclusive, int maxExclusive);
    }

    public sealed class SeededRandom : IRandom
    {
        private Random _random;

        public SeededRandom(int seed)
        {
            Reseed(seed);
        }

        public void Reseed(int seed)
        {
            _random = new Random(seed);
        }

        public float Value()
        {
            return (float)_random.NextDouble();
        }

        public int Range(int minInclusive, int maxExclusive)
        {
            return _random.Next(minInclusive, maxExclusive);
        }
    }

    public static class RandomExtensions
    {
        public static float Range(this IRandom random, float min, float max)
        {
            return min + (max - min) * random.Value();
        }

        public static bool Chance(this IRandom random, float probability)
        {
            return random.Value() < probability;
        }
    }
}
