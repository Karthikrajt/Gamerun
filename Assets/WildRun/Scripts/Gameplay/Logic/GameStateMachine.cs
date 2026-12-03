using System;

namespace WildRun.Logic
{
    public enum GameState
    {
        Initializing = 0,
        MainMenu,
        Ready,
        Running,
        Paused,
        GameOver,
        Restarting
    }

    /// <summary>Validated game-flow state machine. Illegal transitions are rejected instead of silently applied.</summary>
    public sealed class GameStateMachine
    {
        public GameStateMachine()
        {
            Current = GameState.Initializing;
            Previous = GameState.Initializing;
        }

        /// <summary>Raised after a transition with (from, to).</summary>
        public event Action<GameState, GameState> StateChanged;

        public GameState Current { get; private set; }
        public GameState Previous { get; private set; }

        public static bool IsAllowed(GameState from, GameState to)
        {
            switch (from)
            {
                case GameState.Initializing:
                    return to == GameState.MainMenu;
                case GameState.MainMenu:
                    return to == GameState.Ready;
                case GameState.Ready:
                    return to == GameState.Running || to == GameState.MainMenu || to == GameState.Paused;
                case GameState.Running:
                    return to == GameState.Paused || to == GameState.GameOver;
                case GameState.Paused:
                    return to == GameState.Running || to == GameState.Ready || to == GameState.Restarting || to == GameState.MainMenu;
                case GameState.GameOver:
                    return to == GameState.Restarting || to == GameState.MainMenu;
                case GameState.Restarting:
                    return to == GameState.Ready;
                default:
                    return false;
            }
        }

        public bool CanTransitionTo(GameState next)
        {
            return IsAllowed(Current, next);
        }

        public bool TryTransition(GameState next)
        {
            if (!IsAllowed(Current, next))
            {
                return false;
            }

            Previous = Current;
            Current = next;
            StateChanged?.Invoke(Previous, Current);
            return true;
        }
    }
}
