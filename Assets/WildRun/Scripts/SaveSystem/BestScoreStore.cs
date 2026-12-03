using UnityEngine;

namespace WildRun
{
    /// <summary>
    /// Minimal local persistence for Milestone 1 (best score and distance). Phase 7 replaces this with the versioned
    /// profile save; these keys will be migrated into it.
    /// </summary>
    public static class BestScoreStore
    {
        private const string BestScoreKey = "wildrun.m1.bestScore";
        private const string BestDistanceKey = "wildrun.m1.bestDistance";

        public static int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);
        public static float BestDistance => PlayerPrefs.GetFloat(BestDistanceKey, 0f);

        /// <summary>Records a finished run. Returns true if it set a new best score.</summary>
        public static bool Submit(int score, float distance)
        {
            bool newBest = score > BestScore;
            if (newBest) PlayerPrefs.SetInt(BestScoreKey, score);
            if (distance > BestDistance) PlayerPrefs.SetFloat(BestDistanceKey, distance);
            PlayerPrefs.Save();
            return newBest;
        }
    }
}
