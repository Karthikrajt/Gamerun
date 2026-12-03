using System;

namespace WildRun.Logic
{
    [Serializable]
    public class ScoreSettings
    {
        public float pointsPerMetre = 1f;
        public int pointsPerCoin = 10;
        public int pointsPerGem = 50;
    }

    public sealed class ScoreTracker
    {
        private readonly ScoreSettings _settings;

        public ScoreTracker(ScoreSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public event Action Changed;

        public float Distance { get; private set; }
        public int Coins { get; private set; }
        public int Gems { get; private set; }
        public int Score { get; private set; }

        /// <summary>Score multiplier (power-ups and upgrades will raise this in later milestones).</summary>
        public int Multiplier { get; private set; } = 1;

        public void Reset()
        {
            Distance = 0f;
            Coins = 0;
            Gems = 0;
            Multiplier = 1;
            Recalculate();
        }

        public void AddDistance(float metres)
        {
            if (metres <= 0f) return;
            Distance += metres;
            Recalculate();
        }

        public void AddCoins(int amount = 1)
        {
            if (amount <= 0) return;
            Coins += amount;
            Recalculate();
        }

        public void AddGems(int amount = 1)
        {
            if (amount <= 0) return;
            Gems += amount;
            Recalculate();
        }

        public void SetMultiplier(int multiplier)
        {
            Multiplier = Math.Max(1, multiplier);
            Recalculate();
        }

        private void Recalculate()
        {
            long raw = (long)Math.Floor(Distance * _settings.pointsPerMetre)
                       + (long)Coins * _settings.pointsPerCoin
                       + (long)Gems * _settings.pointsPerGem;
            raw *= Multiplier;
            Score = raw > int.MaxValue ? int.MaxValue : (int)raw;
            Changed?.Invoke();
        }
    }
}
