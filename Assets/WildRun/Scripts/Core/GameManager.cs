using UnityEngine;
using WildRun.Logic;

namespace WildRun
{
    /// <summary>References to the scene systems built by <see cref="GameBootstrap"/>.</summary>
    public struct GameSystems
    {
        public SeededRandom Random;
        public DifficultyModel Difficulty;
        public TrackManager Track;
        public ObstacleSpawner Obstacles;
        public CollectibleSpawner Collectibles;
        public TigerController Player;
        public FollowCamera Camera;
        public AudioService Audio;
        public GameUI UI;
    }

    /// <summary>
    /// Owns the game flow (<see cref="GameStateMachine"/>) and drives every system in a fixed order each frame.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        public const float CountdownSeconds = 2.4f;
        private const float MaxFrameDelta = 1f / 20f;

        private readonly GameStateMachine _state = new GameStateMachine();
        private RunnerConfig _config;
        private GameSystems _s;
        private PlayerInputReader _input;
        private ScoreTracker _score;

        private float _countdown;
        private float _runTime;
        private float _deathTimer;
        private bool _gameOverShown;
        private int _stumbles;
        private float _lastStumbleTime = -999f;
        private ObstacleView _lastBumped;
        private string _crashCause = string.Empty;
        private string _countdownLabel;
        private int _runsStarted;

        public GameState State => _state.Current;
        public GameStateMachine StateMachine => _state;
        public ScoreTracker Score => _score;
        public TigerController Player => _s.Player;
        public TrackManager Track => _s.Track;
        public ObstacleSpawner Obstacles => _s.Obstacles;
        public CollectibleSpawner Collectibles => _s.Collectibles;
        public FollowCamera CameraRig => _s.Camera;
        public DifficultyModel Difficulty => _s.Difficulty;
        public string CrashCause => _crashCause;
        public int Stumbles => _stumbles;

        /// <summary>When true, Update does nothing and tests advance the game with <see cref="Step"/>.</summary>
        public bool ManualStepping { get; set; }

        public void Initialize(RunnerConfig config, GameSystems systems)
        {
            _config = config;
            _s = systems;
            _input = new PlayerInputReader();
            _score = new ScoreTracker(config.score);

            _s.Player.ObstacleHit += OnObstacleHit;
            _s.Player.CollectibleTouched += OnCollectibleTouched;
            _s.Player.Motor.Jumped += () => _s.Audio.Play(Sfx.Jump, 0.5f);
            _s.Player.Motor.SlideStarted += () => _s.Audio.Play(Sfx.Slide, 0.6f);
            _s.Player.Motor.LaneChanged += (from, to) => _s.Audio.Play(Sfx.Lane, 0.35f, 1f + (to - from) * 0.05f);

            _s.UI.PlayClicked += () => { Click(); StartRun(); };
            _s.UI.PauseClicked += () => { Click(); Pause(); };
            _s.UI.ResumeClicked += () => { Click(); Resume(); };
            _s.UI.RestartClicked += () => { Click(); Restart(); };
            _s.UI.MenuClicked += () => { Click(); GoToMainMenu(); };

            ResetWorld();
            _state.TryTransition(GameState.MainMenu);
            _s.Camera.SetShowcase(true, instant: true);
            _s.Camera.Snap();
            _s.UI.ShowMainMenu(BestScoreStore.BestScore);
        }

        private void Click()
        {
            _s.Audio.Play(Sfx.Click, 0.6f);
        }

        // ---------------- Flow ----------------

        public void StartRun()
        {
            if (!_state.TryTransition(GameState.Ready)) return;
            BeginCountdown();
        }

        private void BeginCountdown()
        {
            _countdown = CountdownSeconds;
            _s.Camera.SetShowcase(false);
            _s.UI.ShowReady();
            _countdownLabel = "3";
            _s.UI.SetCountdown(_countdownLabel);
            _s.Audio.Play(Sfx.CountdownTick, 0.6f);
        }

        /// <summary>Ends the countdown immediately (also used by tests).</summary>
        public void BeginRunning()
        {
            if (!_state.TryTransition(GameState.Running)) return;
            _runsStarted++;
            _s.UI.ShowRunning(_runsStarted == 1);
            _s.Audio.Play(Sfx.CountdownGo, 0.7f);
        }

        public void Pause()
        {
            if (!_state.TryTransition(GameState.Paused)) return;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            _s.UI.ShowPaused();
        }

        public void Resume()
        {
            if (_state.Current != GameState.Paused) return;
            if (!_state.TryTransition(_state.Previous)) return;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            _s.UI.HidePaused();
        }

        public void Restart()
        {
            if (!_state.TryTransition(GameState.Restarting)) return;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            ResetWorld();
            _state.TryTransition(GameState.Ready);
            BeginCountdown();
        }

        public void GoToMainMenu()
        {
            if (!_state.TryTransition(GameState.MainMenu)) return;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            ResetWorld();
            _s.Camera.SetShowcase(true);
            _s.UI.ShowMainMenu(BestScoreStore.BestScore);
        }

        private void ResetWorld()
        {
            int seed = _config.randomSeed != 0 ? _config.randomSeed : System.Environment.TickCount;
            _s.Random.Reseed(seed);
            _s.Obstacles.ResetSpawner();
            _s.Collectibles.ResetSpawner();
            _s.Track.ResetTrack();
            // Pre-spawn the first stretch so the track ahead is populated during the menu and countdown.
            _s.Obstacles.Tick(0f);
            _s.Player.ResetRunner();
            _score.Reset();
            _runTime = 0f;
            _deathTimer = 0f;
            _gameOverShown = false;
            _stumbles = 0;
            _lastStumbleTime = -999f;
            _lastBumped = null;
            _crashCause = string.Empty;
            _s.Camera.SetSpeedFactor(0f);
            _s.Camera.Snap();
        }

        // ---------------- Frame update ----------------

        private void Update()
        {
            if (ManualStepping) return;
            _input.Poll(_s.UI.IsOverInteractive);
            HandleInput();
            Step(Time.deltaTime);
        }

        private void HandleInput()
        {
            switch (_state.Current)
            {
                case GameState.MainMenu:
                    if (_input.ConfirmPressed) StartRun();
                    break;
                case GameState.Ready:
                    if (_input.PausePressed) Pause();
                    break;
                case GameState.Running:
                    if (_input.PausePressed)
                    {
                        Pause();
                        break;
                    }

                    for (int i = 0; i < _input.Commands.Count; i++)
                    {
                        _s.Player.Apply(_input.Commands[i]);
                    }

                    break;
                case GameState.Paused:
                    if (_input.PausePressed) Resume();
                    break;
                case GameState.GameOver:
                    if (_s.UI.GameOverReady && (_input.ConfirmPressed || _input.RestartPressed)) Restart();
                    break;
            }
        }

        /// <summary>Applies a runner command as if it came from input (used by tests).</summary>
        public bool SendCommand(RunnerCommand command)
        {
            return _state.Current == GameState.Running && _s.Player.Apply(command);
        }

        /// <summary>Advances the game by one frame of <paramref name="deltaTime"/> seconds.</summary>
        public void Step(float deltaTime)
        {
            float dt = Mathf.Min(deltaTime, MaxFrameDelta);
            switch (_state.Current)
            {
                case GameState.MainMenu:
                    _s.Player.TickIdle(dt);
                    _s.Collectibles.Tick(dt, _s.Player.transform.position);
                    break;
                case GameState.Ready:
                    TickCountdown(dt);
                    break;
                case GameState.Running:
                    TickRunning(dt);
                    break;
                case GameState.GameOver:
                    TickGameOver(dt);
                    break;
            }
        }

        private void TickCountdown(float dt)
        {
            _countdown -= dt;
            _s.Player.TickIdle(dt);
            _s.Collectibles.Tick(dt, _s.Player.transform.position);
            if (_countdown <= 0f)
            {
                _s.UI.SetCountdown("GO!");
                BeginRunning();
                return;
            }

            string label = Mathf.CeilToInt(_countdown / (CountdownSeconds / 3f)).ToString();
            if (label != _countdownLabel)
            {
                _countdownLabel = label;
                _s.UI.SetCountdown(label);
                _s.Audio.Play(Sfx.CountdownTick, 0.6f);
            }
        }

        private void TickRunning(float dt)
        {
            _runTime += dt;
            float z = _s.Player.Z;
            float speed = _s.Difficulty.SpeedAt(z);

            // Spawn ahead first so new colliders exist before the player's collision query.
            _s.Track.Tick(z);
            _s.Obstacles.Tick(z);

            _s.Player.TickRunning(dt, speed);
            if (_state.Current != GameState.Running)
            {
                return; // Crashed this frame.
            }

            _score.AddDistance(_s.Player.Z - z);
            _s.Collectibles.Tick(dt, _s.Player.transform.position);

            DifficultySettings d = _config.difficulty;
            _s.Camera.SetSpeedFactor(Mathf.InverseLerp(d.startSpeed, d.maxSpeed, speed));
            _s.UI.UpdateHud(_score.Score, _score.Distance, _score.Coins, _score.Gems);

            if (_lastBumped != null && _lastBumped.EndZ < _s.Player.Z - 2f)
            {
                _lastBumped = null;
            }
        }

        private void TickGameOver(float dt)
        {
            _deathTimer += dt;
            _s.Player.TickDead(dt);
            _s.Collectibles.Tick(dt, _s.Player.transform.position);
            if (!_gameOverShown && _deathTimer >= _config.collision.crashToGameOverDelay)
            {
                _gameOverShown = true;
                bool newBest = BestScoreStore.Submit(_score.Score, _score.Distance);
                _s.UI.ShowGameOver(new RunResult
                {
                    Score = _score.Score,
                    Distance = _score.Distance,
                    Coins = _score.Coins,
                    Gems = _score.Gems,
                    BestScore = BestScoreStore.BestScore,
                    IsNewBest = newBest,
                    Cause = _crashCause
                });
            }
        }

        // ---------------- Gameplay events ----------------

        private void OnObstacleHit(ObstacleView obstacle, bool sideHit)
        {
            if (_state.Current != GameState.Running) return;

            if (sideHit)
            {
                if (obstacle == _lastBumped) return;
                _lastBumped = obstacle;
                if (_runTime - _lastStumbleTime > _config.collision.stumbleWindow) _stumbles = 0;
                _stumbles++;
                _lastStumbleTime = _runTime;

                if (_stumbles > _config.collision.forgivenStumbles)
                {
                    Crash(obstacle);
                    return;
                }

                _s.Player.Motor.RevertLane();
                _s.Player.PlayStumble();
                _s.Camera.AddTrauma(0.35f);
                _s.Audio.Play(Sfx.Stumble, 0.8f);
                _s.UI.ShowToast("Careful!");
                return;
            }

            Crash(obstacle);
        }

        private void Crash(ObstacleView obstacle)
        {
            if (!_state.TryTransition(GameState.GameOver)) return;
            _s.Player.Kill(obstacle.IsFall ? DeathStyle.Fall : DeathStyle.KnockedOver);
            _crashCause = obstacle.DescribeCrash();
            _deathTimer = 0f;
            _gameOverShown = false;
            _s.Camera.AddTrauma(0.85f);
            _s.Audio.Play(Sfx.Crash, 0.9f);
#if UNITY_ANDROID && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

        private void OnCollectibleTouched(Collectible collectible)
        {
            if (!_s.Collectibles.TryCollect(collectible)) return;
            if (collectible.Kind == CollectibleKind.Gem)
            {
                _score.AddGems();
                _s.Audio.Play(Sfx.Gem, 0.7f);
            }
            else
            {
                _score.AddCoins();
                _s.Audio.PlayCoin();
            }
        }

        // ---------------- Application lifecycle ----------------

        private void OnApplicationPause(bool paused)
        {
            if (paused && (_state.Current == GameState.Running || _state.Current == GameState.Ready)) Pause();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && !Application.isEditor && (_state.Current == GameState.Running || _state.Current == GameState.Ready)) Pause();
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}
