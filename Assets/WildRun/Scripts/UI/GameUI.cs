using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WildRun
{
    public struct RunResult
    {
        public int Score;
        public float Distance;
        public int Coins;
        public int Gems;
        public int BestScore;
        public bool IsNewBest;
        public string Cause;
    }

    /// <summary>Main menu, ready countdown, HUD, pause and game-over screens for the runner scene.</summary>
    public sealed class GameUI : MonoBehaviour
    {
        private readonly List<RectTransform> _interactive = new List<RectTransform>();

        private GameObject _menu;
        private GameObject _ready;
        private GameObject _hud;
        private GameObject _pause;
        private GameObject _gameOver;

        private Text _menuBest;
        private Text _countdown;
        private Text _hint;
        private Text _score;
        private Text _distance;
        private Text _coins;
        private Text _gems;
        private Text _toast;
        private Text _overCause;
        private Text _overScore;
        private Text _overStats;
        private Text _overBest;
        private CanvasGroup _gameOverGroup;
        private RectTransform _gameOverCard;

        private int _shownScore = -1;
        private int _shownDistance = -1;
        private int _shownCoins = -1;
        private int _shownGems = -1;
        private float _countdownPunch;
        private float _toastTime;
        private float _hintTime;
        private float _gameOverTime = -1f;

        public event Action PlayClicked;
        public event Action PauseClicked;
        public event Action ResumeClicked;
        public event Action RestartClicked;
        public event Action MenuClicked;

        public bool GameOverReady => _gameOver.activeSelf && _gameOverTime > 0.6f;

        public static GameUI Create(Transform parent)
        {
            UIFactory.EnsureEventSystem(parent);
            Canvas canvas = UIFactory.CreateCanvas(parent);
            var ui = canvas.gameObject.AddComponent<GameUI>();
            RectTransform safe = UIFactory.Stretch("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeAreaFitter>();
            ui.Build(safe);
            return ui;
        }

        private void Build(RectTransform root)
        {
            BuildMenu(root);
            BuildReady(root);
            BuildHud(root);
            BuildPause(root);
            BuildGameOver(root);
            _toast = UIFactory.CreateText("Toast", root, "", 54, TextAnchor.MiddleCenter, UIFactory.Ember, new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(900f, 90f));
            HideAll();
        }

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        private void BuildMenu(RectTransform root)
        {
            _menu = UIFactory.Stretch("MainMenu", root).gameObject;
            Transform m = _menu.transform;

            RectTransform shade = UIFactory.Rect("Shade", m, new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            UIFactory.CreateImage(shade, new Color(0.02f, 0.06f, 0.02f, 0.55f));

            UIFactory.CreateText("Title", m, "WILD RUN", 150, TextAnchor.MiddleLeft, UIFactory.Gold, new Vector2(0.06f, 0.74f), new Vector2(0f, 0f), new Vector2(900f, 170f));
            UIFactory.CreateText("Subtitle", m, "ANIMAL KINGDOM ADVENTURE", 44, TextAnchor.MiddleLeft, UIFactory.Cream, new Vector2(0.06f, 0.63f), new Vector2(6f, 0f), new Vector2(900f, 60f));

            Button play = UIFactory.CreateButton("Play", m, "RUN!", UIFactory.Leaf, new Vector2(0.2f, 0.42f), Vector2.zero, new Vector2(420f, 150f), () => PlayClicked?.Invoke(), 72);
            _interactive.Add((RectTransform)play.transform);

            _menuBest = UIFactory.CreateText("Best", m, "", 40, TextAnchor.MiddleLeft, UIFactory.Cream, new Vector2(0.06f, 0.27f), new Vector2(6f, 0f), new Vector2(800f, 50f));
            UIFactory.CreateText("Character", m, "Bengal Tiger  •  Jungle Kingdom", 34, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.85f), new Vector2(0.06f, 0.2f), new Vector2(6f, 0f), new Vector2(800f, 44f), FontStyle.Normal);
            UIFactory.CreateText("Controls", m,
                "Swipe left/right: change lane   Swipe up: jump   Swipe down: slide\nKeyboard: ← → / A D   ↑ W Space   ↓ S   Esc/P pause",
                26, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.75f), new Vector2(0.06f, 0.05f), new Vector2(6f, 0f), new Vector2(1300f, 80f), FontStyle.Normal);
        }

        private void BuildReady(RectTransform root)
        {
            _ready = UIFactory.Stretch("Ready", root).gameObject;
            _countdown = UIFactory.CreateText("Countdown", _ready.transform, "3", 200, TextAnchor.MiddleCenter, UIFactory.Gold, Center, new Vector2(0f, 60f), new Vector2(600f, 260f));
            UIFactory.CreateText("ReadyHint", _ready.transform, "Swipe ← → to switch lanes  •  ↑ jump  •  ↓ slide", 38, TextAnchor.MiddleCenter, UIFactory.Cream, new Vector2(0.5f, 0.25f), Vector2.zero, new Vector2(1400f, 60f));
        }

        private void BuildHud(RectTransform root)
        {
            _hud = UIFactory.Stretch("HUD", root).gameObject;
            Transform h = _hud.transform;

            RectTransform scorePanel = UIFactory.Rect("ScorePanel", h, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(420f, 150f));
            UIFactory.CreateImage(scorePanel, UIFactory.Panel, UIFactory.Rounded);
            UIFactory.CreateText("ScoreLabel", scorePanel, "SCORE", 26, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.7f), new Vector2(0f, 1f), new Vector2(26f, -14f), new Vector2(200f, 34f));
            _score = UIFactory.CreateText("Score", scorePanel, "0", 64, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 0.5f), new Vector2(26f, -4f), new Vector2(380f, 70f));
            _distance = UIFactory.CreateText("Distance", scorePanel, "0 m", 32, TextAnchor.LowerLeft, UIFactory.Cream, new Vector2(0f, 0f), new Vector2(26f, 14f), new Vector2(300f, 40f));

            RectTransform loot = UIFactory.Rect("LootPanel", h, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-170f, -24f), new Vector2(330f, 150f));
            UIFactory.CreateImage(loot, UIFactory.Panel, UIFactory.Rounded);
            RectTransform coinIcon = UIFactory.Rect("CoinIcon", loot, new Vector2(0f, 0.72f), new Vector2(0f, 0.72f), Center, new Vector2(46f, 0f), new Vector2(42f, 42f));
            UIFactory.CreateImage(coinIcon, UIFactory.Gold, UIFactory.Circle);
            _coins = UIFactory.CreateText("Coins", loot, "0", 44, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 0.72f), new Vector2(86f, 0f), new Vector2(220f, 50f));
            RectTransform gemIcon = UIFactory.Rect("GemIcon", loot, new Vector2(0f, 0.28f), new Vector2(0f, 0.28f), Center, new Vector2(46f, 0f), new Vector2(34f, 34f));
            gemIcon.localRotation = Quaternion.Euler(0f, 0f, 45f);
            UIFactory.CreateImage(gemIcon, new Color(0.2f, 0.95f, 0.5f), UIFactory.Rounded);
            _gems = UIFactory.CreateText("Gems", loot, "0", 44, TextAnchor.MiddleLeft, Color.white, new Vector2(0f, 0.28f), new Vector2(86f, 0f), new Vector2(220f, 50f));

            Button pause = UIFactory.CreateButton("Pause", h, "II", UIFactory.Panel, new Vector2(1f, 1f), new Vector2(-84f, -99f), new Vector2(120f, 150f), () => PauseClicked?.Invoke(), 56);
            _interactive.Add((RectTransform)pause.transform);

            _hint = UIFactory.CreateText("Hint", h, "Swipe to move  •  Up to jump  •  Down to slide", 36, TextAnchor.MiddleCenter, UIFactory.Cream, new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(1400f, 60f));
        }

        private void BuildPause(RectTransform root)
        {
            _pause = UIFactory.Stretch("Pause", root).gameObject;
            UIFactory.CreateImage((RectTransform)_pause.transform, new Color(0f, 0f, 0f, 0.55f), null, raycast: true);
            RectTransform card = UIFactory.Rect("Card", _pause.transform, Center, Center, Center, Vector2.zero, new Vector2(640f, 620f));
            UIFactory.CreateImage(card, UIFactory.Panel, UIFactory.Rounded);
            UIFactory.CreateText("Title", card, "PAUSED", 84, TextAnchor.MiddleCenter, UIFactory.Gold, new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(600f, 100f));
            AddCardButton(card, "Resume", "RESUME", UIFactory.Leaf, 60f, () => ResumeClicked?.Invoke());
            AddCardButton(card, "Restart", "RESTART", UIFactory.Ember, -80f, () => RestartClicked?.Invoke());
            AddCardButton(card, "Menu", "MAIN MENU", new Color(0.35f, 0.38f, 0.33f), -220f, () => MenuClicked?.Invoke());
        }

        private void BuildGameOver(RectTransform root)
        {
            _gameOver = UIFactory.Stretch("GameOver", root).gameObject;
            _gameOverGroup = _gameOver.AddComponent<CanvasGroup>();
            UIFactory.CreateImage((RectTransform)_gameOver.transform, new Color(0f, 0f, 0f, 0.45f), null, raycast: true);
            _gameOverCard = UIFactory.Rect("Card", _gameOver.transform, Center, Center, Center, Vector2.zero, new Vector2(820f, 800f));
            UIFactory.CreateImage(_gameOverCard, UIFactory.Panel, UIFactory.Rounded);
            UIFactory.CreateText("Title", _gameOverCard, "RUN OVER", 90, TextAnchor.MiddleCenter, UIFactory.Gold, new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(780f, 110f));
            _overCause = UIFactory.CreateText("Cause", _gameOverCard, "", 34, TextAnchor.MiddleCenter, UIFactory.Cream, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(780f, 50f), FontStyle.Normal);
            _overScore = UIFactory.CreateText("Score", _gameOverCard, "0", 110, TextAnchor.MiddleCenter, Color.white, new Vector2(0.5f, 1f), new Vector2(0f, -250f), new Vector2(780f, 130f));
            _overStats = UIFactory.CreateText("Stats", _gameOverCard, "", 36, TextAnchor.MiddleCenter, UIFactory.Cream, new Vector2(0.5f, 1f), new Vector2(0f, -350f), new Vector2(780f, 50f), FontStyle.Normal);
            _overBest = UIFactory.CreateText("Best", _gameOverCard, "", 40, TextAnchor.MiddleCenter, UIFactory.Gold, new Vector2(0.5f, 1f), new Vector2(0f, -415f), new Vector2(780f, 56f));
            AddCardButton(_gameOverCard, "Restart", "RUN AGAIN", UIFactory.Leaf, -170f, () => RestartClicked?.Invoke());
            AddCardButton(_gameOverCard, "Menu", "MAIN MENU", new Color(0.35f, 0.38f, 0.33f), -310f, () => MenuClicked?.Invoke());
        }

        private void AddCardButton(RectTransform card, string name, string label, Color color, float y, UnityEngine.Events.UnityAction onClick)
        {
            Button b = UIFactory.CreateButton(name, card, label, color, Center, new Vector2(0f, y), new Vector2(480f, 118f), onClick, 52);
            _interactive.Add((RectTransform)b.transform);
        }

        private void HideAll()
        {
            _menu.SetActive(false);
            _ready.SetActive(false);
            _hud.SetActive(false);
            _pause.SetActive(false);
            _gameOver.SetActive(false);
            _toast.text = string.Empty;
        }

        public void ShowMainMenu(int bestScore)
        {
            HideAll();
            _menu.SetActive(true);
            _menuBest.text = bestScore > 0 ? "Best score: " + bestScore.ToString("N0") : "Run as far as you can!";
        }

        public void ShowReady()
        {
            HideAll();
            _ready.SetActive(true);
            _hud.SetActive(true);
            _hint.gameObject.SetActive(false);
            UpdateHud(0, 0f, 0, 0);
        }

        public void SetCountdown(string text)
        {
            if (_countdown.text == text) return;
            _countdown.text = text;
            _countdownPunch = 1f;
        }

        public void ShowRunning(bool showHint)
        {
            _menu.SetActive(false);
            _ready.SetActive(false);
            _pause.SetActive(false);
            _gameOver.SetActive(false);
            _hud.SetActive(true);
            _hint.gameObject.SetActive(showHint);
            _hintTime = showHint ? 4f : 0f;
        }

        public void ShowPaused()
        {
            _pause.SetActive(true);
        }

        public void HidePaused()
        {
            _pause.SetActive(false);
        }

        public void UpdateHud(int score, float distance, int coins, int gems)
        {
            if (score != _shownScore) { _shownScore = score; _score.text = score.ToString("N0"); }
            int d = Mathf.FloorToInt(distance);
            if (d != _shownDistance) { _shownDistance = d; _distance.text = d.ToString("N0") + " m"; }
            if (coins != _shownCoins) { _shownCoins = coins; _coins.text = coins.ToString("N0"); }
            if (gems != _shownGems) { _shownGems = gems; _gems.text = gems.ToString("N0"); }
        }

        public void ShowGameOver(RunResult result)
        {
            _pause.SetActive(false);
            _hud.SetActive(false);
            _gameOver.SetActive(true);
            _gameOverTime = 0f;
            _gameOverGroup.alpha = 0f;
            _overCause.text = result.Cause;
            _overScore.text = result.Score.ToString("N0");
            _overStats.text = string.Format("{0:N0} m   •   {1:N0} coins   •   {2:N0} gems", Mathf.FloorToInt(result.Distance), result.Coins, result.Gems);
            _overBest.text = result.IsNewBest ? "NEW BEST SCORE!" : "Best: " + result.BestScore.ToString("N0");
        }

        public void ShowToast(string text)
        {
            _toast.text = text;
            _toastTime = 1.1f;
        }

        /// <summary>True if the screen point is over a visible button (swipes starting there are ignored).</summary>
        public bool IsOverInteractive(Vector2 screenPoint)
        {
            for (int i = 0; i < _interactive.Count; i++)
            {
                RectTransform rt = _interactive[i];
                if (rt.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rt, screenPoint, null))
                {
                    return true;
                }
            }

            return false;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_countdownPunch > 0f)
            {
                _countdownPunch = Mathf.Max(0f, _countdownPunch - dt * 3f);
                _countdown.rectTransform.localScale = Vector3.one * (1f + _countdownPunch * _countdownPunch * 0.6f);
            }

            if (_toastTime > 0f)
            {
                _toastTime -= dt;
                Color c = _toast.color;
                c.a = Mathf.Clamp01(_toastTime / 0.3f);
                _toast.color = c;
                if (_toastTime <= 0f) _toast.text = string.Empty;
            }

            if (_hintTime > 0f)
            {
                _hintTime -= dt;
                if (_hintTime <= 0f) _hint.gameObject.SetActive(false);
            }

            if (_gameOver.activeSelf && _gameOverTime >= 0f)
            {
                _gameOverTime += dt;
                float t = Mathf.Clamp01(_gameOverTime / 0.35f);
                _gameOverGroup.alpha = t;
                _gameOverGroup.interactable = t >= 1f;
                _gameOverCard.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, 1f - (1f - t) * (1f - t));
            }
        }
    }
}
