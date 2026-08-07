using UnityEngine;
using Zenject;
using MyGame.Events;

namespace MyGame.Core
{
    public enum GameState
    {
        Playing,
        Paused,
        Cutscene
    }

    public struct GameStateChangedEvent
    {
        public GameState newGameState;
        public GameState previousGameState;
    }

    public class GameStateManager : MonoBehaviour
    {
        private InputReader _inputReader;
        private GameState _currentState = GameState.Playing;

        public GameState CurrentState => _currentState;

        [Inject]
        public void Construct(InputReader inputReader)
        {
            _inputReader = inputReader;
        }

        private void OnEnable()
        {
            if (_inputReader != null)
            {
                _inputReader.PauseEvent += OnPauseToggle;
            }
        }

        private void OnDisable()
        {
            if (_inputReader != null)
            {
                _inputReader.PauseEvent -= OnPauseToggle;
            }
        }

        public void SetState(GameState newState)
        {
            if (_currentState == newState) return;

            GameState previousState = _currentState;
            _currentState = newState;

            ApplyStateEffects(_currentState);

            EventBus<GameStateChangedEvent>.Raise(new GameStateChangedEvent
            {
                newGameState = _currentState,
                previousGameState = previousState
            });
        }

        public void TogglePause()
        {
            if (_currentState == GameState.Playing)
            {
                SetState(GameState.Paused);
            }
            else if (_currentState == GameState.Paused)
            {
                SetState(GameState.Playing);
            }
        }

        private void OnPauseToggle()
        {
            TogglePause();
        }

        private void ApplyStateEffects(GameState state)
        {
            switch (state)
            {
                case GameState.Playing:
                    Time.timeScale = 1f;
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                    break;
                case GameState.Paused:
                    Time.timeScale = 0f;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    break;
                case GameState.Cutscene:
                    Time.timeScale = 1f;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = false;
                    break;
            }
        }
    }
}