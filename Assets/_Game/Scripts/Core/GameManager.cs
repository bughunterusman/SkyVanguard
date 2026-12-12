using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SkyVanguard
{
    public enum GameState { Menu, Playing, Paused, Won, Lost }

    public sealed class GameManager : MonoBehaviour
    {
        public FlightController player;
        [Min(1)] public float halfMapSize = 10000f;
        [Min(1)] public float returnTime = 10f;

        public static GameManager Current { get; private set; }
        public GameState State { get; private set; }
        public string Message { get; private set; }
        public float OutsideSeconds { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int Score { get; private set; }

        public event Action<GameState> StateChanged;
        public event Action<int> ScoreChanged;

        private bool resultDispatched;

        private void Awake()
        {
            Current = this;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SetState(GameState.Playing, string.Empty);
        }

        private void OnEnable()
        {
            if (player != null) player.Crashed += Lose;
        }

        private void OnDisable()
        {
            if (player != null) player.Crashed -= Lose;
        }

        private void FixedUpdate()
        {
            if (State != GameState.Playing || player == null) return;
            ElapsedSeconds += Time.fixedDeltaTime;
            Vector3 p = player.transform.position;
            bool outside = Mathf.Abs(p.x) > halfMapSize || Mathf.Abs(p.z) > halfMapSize;
            OutsideSeconds = outside ? OutsideSeconds + Time.fixedDeltaTime : 0f;
            if (OutsideSeconds >= returnTime) Lose("Left the flight range");
        }

        public void RegisterPlayer(FlightController newPlayer)
        {
            if (player != null) player.Crashed -= Lose;
            player = newPlayer;
            if (player != null && isActiveAndEnabled) player.Crashed += Lose;
        }

        public void AddScore(int points)
        {
            if (points <= 0 || State != GameState.Playing) return;
            Score += points;
            ScoreChanged?.Invoke(Score);
        }

        public void Pause(string reason)
        {
            if (State == GameState.Playing) SetState(GameState.Paused, reason);
        }

        public void TogglePause()
        {
            if (State == GameState.Paused) SetState(GameState.Playing, string.Empty);
            else if (State == GameState.Playing) Pause("Flight paused");
        }

        public void Win(string message)
        {
            if (resultDispatched) return;
            resultDispatched = true;
            SetState(GameState.Won, message);
        }

        public void Lose(string reason)
        {
            if (resultDispatched) return;
            resultDispatched = true;
            SetState(GameState.Lost, reason);
        }

        private void SetState(GameState next, string message)
        {
            State = next;
            Message = message;
            bool stopped = next == GameState.Paused || next == GameState.Lost;
            Time.timeScale = stopped ? 0f : 1f;
            AudioListener.pause = stopped;
            StateChanged?.Invoke(next);
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene("MainMenu");
        }

        public void GoToResults()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene("Results");
        }

        private void OnDestroy()
        {
            if (Current != this) return;
            Current = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}
