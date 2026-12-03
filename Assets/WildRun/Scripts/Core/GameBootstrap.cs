using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>
    /// Entry point of the JungleRunner scene. Builds lighting, track, obstacles, collectibles, the tiger, camera,
    /// audio and UI from the <see cref="RunnerConfig"/>, then hands control to the <see cref="GameManager"/>.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private RunnerConfig config;

        public RunnerConfig Config => config;
        public GameManager Game { get; private set; }

        /// <summary>Sets the configuration before Awake runs (create the GameObject inactive, configure, activate).</summary>
        public void Configure(RunnerConfig runnerConfig)
        {
            config = runnerConfig;
        }

        private void Awake()
        {
            if (config == null)
            {
                Debug.LogWarning("[WildRun] No RunnerConfig assigned to GameBootstrap; using defaults.");
                config = RunnerConfig.CreateDefault();
            }

            ConfigurePlatform();
            Build();
        }

        private void ConfigurePlatform()
        {
            Application.targetFrameRate = config.targetFrameRate;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            if (!Application.isEditor) Screen.orientation = ScreenOrientation.AutoRotation;
#if ENABLE_LEGACY_INPUT_MANAGER
            Input.multiTouchEnabled = false;
#endif
        }

        private void Build()
        {
            // The runner builds its own camera; disable any camera already in the scene to avoid double rendering.
#if UNITY_2023_1_OR_NEWER
            UnityEngine.Camera[] cameras = FindObjectsByType<UnityEngine.Camera>(FindObjectsSortMode.None);
#else
            UnityEngine.Camera[] cameras = FindObjectsOfType<UnityEngine.Camera>();
#endif
            foreach (UnityEngine.Camera existing in cameras)
            {
                existing.gameObject.SetActive(false);
            }

            var materials = new MaterialLibrary();
            EnvironmentSetup.Apply(transform);

            var random = new SeededRandom(config.randomSeed);
            var difficulty = new DifficultyModel(config.difficulty, config.motor);
            var planner = new TrackPlanner(difficulty, config.motor, config.collectibles, random);

            var track = CreateChild<TrackManager>("Track");
            track.Initialize(config, materials, random);

            var collectibles = CreateChild<CollectibleSpawner>("Collectibles");
            collectibles.Initialize(config, materials);

            var obstacles = CreateChild<ObstacleSpawner>("Obstacles");
            obstacles.Initialize(config, materials, planner, collectibles);

            TigerController player = TigerController.Create(config, materials, transform);
            FollowCamera cameraRig = FollowCamera.Create(config.cameraRig, player.transform, transform);
            AudioService audioService = AudioService.Create(transform);
            GameUI ui = GameUI.Create(transform);

            Game = gameObject.AddComponent<GameManager>();
            Game.Initialize(config, new GameSystems
            {
                Random = random,
                Difficulty = difficulty,
                Track = track,
                Obstacles = obstacles,
                Collectibles = collectibles,
                Player = player,
                Camera = cameraRig,
                Audio = audioService,
                UI = ui
            });
        }

        private T CreateChild<T>(string childName) where T : Component
        {
            var go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }
    }
}
