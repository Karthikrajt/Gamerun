using System;
using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>All tuning values for a run. Edit the asset in ScriptableObjects/Config to tweak the game.</summary>
    [CreateAssetMenu(fileName = "RunnerConfig", menuName = "Wild Run/Runner Config")]
    public sealed class RunnerConfig : ScriptableObject
    {
        public MotorSettings motor = new MotorSettings();
        public DifficultySettings difficulty = new DifficultySettings();
        public CollectibleSettings collectibles = new CollectibleSettings();
        public ScoreSettings score = new ScoreSettings();
        public TrackSettings track = new TrackSettings();
        public CameraSettings cameraRig = new CameraSettings();
        public CollisionSettings collision = new CollisionSettings();

        [Tooltip("0 = new random layout every run.")]
        public int randomSeed;

        public int targetFrameRate = 60;

        public static RunnerConfig CreateDefault()
        {
            RunnerConfig config = CreateInstance<RunnerConfig>();
            config.name = "RunnerConfig (Defaults)";
            return config;
        }
    }

    [Serializable]
    public class TrackSettings
    {
        public float segmentLength = 40f;

        [Tooltip("Track segments kept in front of the player.")]
        public int segmentsAhead = 5;

        [Tooltip("Metres behind the player before segments, obstacles and coins are recycled.")]
        public float recycleBehind = 25f;

        [Tooltip("How far ahead obstacle rows and coins are spawned.")]
        public float spawnAhead = 150f;

        [Tooltip("Relative weights of the track configurations: Jungle Trail, Dense Canopy, River Bank, Ancient Ruins.")]
        public float[] configurationWeights = { 1f, 1f, 0.8f, 0.7f };

        public int calmStartSegments = 2;
    }

    [Serializable]
    public class CameraSettings
    {
        public float distance = 6.2f;
        public float height = 3.1f;
        public float lookAhead = 7f;
        public float lookHeight = 1.1f;
        public float followSharpness = 12f;

        [Range(0f, 1f)] public float lateralFollow = 0.75f;
        [Range(0f, 1f)] public float verticalFollow = 0.35f;

        public float baseFieldOfView = 58f;
        public float maxSpeedFieldOfView = 68f;

        public float shakeMagnitude = 0.45f;
        public float shakeFrequency = 22f;
        public float traumaDecay = 1.6f;
    }
}
