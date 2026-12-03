using System;
using System.Collections.Generic;
using UnityEngine;
using WildRun.Logic;
#if ENABLE_INPUT_SYSTEM && WILDRUN_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace WildRun
{
    /// <summary>
    /// Reads keyboard (editor/desktop) and touch/mouse swipes (Android) into runner commands. Works with either the
    /// Input System package or the legacy Input Manager, whichever the project's Active Input Handling enables.
    /// </summary>
    public sealed class PlayerInputReader
    {
        private readonly List<RunnerCommand> _commands = new List<RunnerCommand>(4);
        private readonly SwipeDetector _swipe;
        private bool _pointerWasDown;
        private bool _pointerBlocked;

        public PlayerInputReader()
        {
            float dpi = Screen.dpi > 0f ? Screen.dpi : 160f;
            // About 0.2 inch, but never less than 3% of screen height.
            float minDistance = Mathf.Max(dpi * 0.2f, Screen.height * 0.03f);
            _swipe = new SwipeDetector(minDistance, 0.5f);
        }

        /// <summary>Commands produced this frame, in the order they happened.</summary>
        public IReadOnlyList<RunnerCommand> Commands => _commands;

        public bool PausePressed { get; private set; }
        public bool ConfirmPressed { get; private set; }
        public bool RestartPressed { get; private set; }

        /// <summary>True on the frame a touch or click starts outside UI elements (used to start a run).</summary>
        public bool TapStarted { get; private set; }

        /// <param name="isOverUi">Returns true if a screen point is over an interactive UI element.</param>
        public void Poll(Func<Vector2, bool> isOverUi)
        {
            _commands.Clear();
            PausePressed = false;
            ConfirmPressed = false;
            RestartPressed = false;
            TapStarted = false;

            ReadKeyboard();
            ReadPointer(isOverUi);
        }

        private void Add(RunnerCommand command)
        {
            if (command != RunnerCommand.None) _commands.Add(command);
        }

        private void HandlePointer(bool down, Vector2 position, Func<Vector2, bool> isOverUi)
        {
            float time = Time.unscaledTime;
            if (down && !_pointerWasDown)
            {
                _pointerBlocked = isOverUi != null && isOverUi(position);
                if (!_pointerBlocked)
                {
                    TapStarted = true;
                    _swipe.Begin(position.x, position.y, time);
                }
            }
            else if (down && !_pointerBlocked)
            {
                Add(SwipeDetector.ToCommand(_swipe.Move(position.x, position.y, time)));
            }
            else if (!down && _pointerWasDown && !_pointerBlocked)
            {
                Add(SwipeDetector.ToCommand(_swipe.End(position.x, position.y, time)));
            }

            _pointerWasDown = down;
        }

#if ENABLE_INPUT_SYSTEM && WILDRUN_INPUT_SYSTEM
        private void ReadKeyboard()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Add(RunnerCommand.MoveLeft);
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Add(RunnerCommand.MoveRight);
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) Add(RunnerCommand.Jump);
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Add(RunnerCommand.Slide);
            PausePressed = kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
            ConfirmPressed = kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            RestartPressed = kb.rKey.wasPressedThisFrame;
        }

        private void ReadPointer(Func<Vector2, bool> isOverUi)
        {
            Pointer pointer = Pointer.current;
            if (pointer == null) return;
            HandlePointer(pointer.press.isPressed, pointer.position.ReadValue(), isOverUi);
        }
#elif ENABLE_LEGACY_INPUT_MANAGER
        private void ReadKeyboard()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) Add(RunnerCommand.MoveLeft);
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) Add(RunnerCommand.MoveRight);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) Add(RunnerCommand.Jump);
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Add(RunnerCommand.Slide);
            // Escape is also the Android back button.
            PausePressed = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            ConfirmPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.KeypadEnter);
            RestartPressed = Input.GetKeyDown(KeyCode.R);
        }

        private void ReadPointer(Func<Vector2, bool> isOverUi)
        {
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                bool down = touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
                HandlePointer(down, touch.position, isOverUi);
                return;
            }

            HandlePointer(Input.GetMouseButton(0), Input.mousePosition, isOverUi);
        }
#else
        private void ReadKeyboard()
        {
        }

        private void ReadPointer(Func<Vector2, bool> isOverUi)
        {
        }
#endif
    }
}
