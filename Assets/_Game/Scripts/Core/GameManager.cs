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
        public event Action<GameState> StateChanged;

        private void Awake()
        {
            Current = this;
            SetState(GameState.Playing, string.Empty);
        }

        private void OnEnable() => player.Crashed += Lose;
        private void OnDisable() => player.Crashed -= Lose;

        private void FixedUpdate()
        {
            if (State != GameState.Playing) return;
            Vector3 p = player.transform.position;
            bool outside = Mathf.Abs(p.x) > halfMapSize || Mathf.Abs(p.z) > halfMapSize;
            OutsideSeconds = outside ? OutsideSeconds + Time.fixedDeltaTime : 0f;
            if (OutsideSeconds >= returnTime) Lose("Left the flight range");
        }

        public void Pause(string reason)
        {
            if (State == GameState.Playing) SetState(GameState.Paused, reason);
        }

        public void TogglePause()
        {
            if (State == GameState.Paused) SetState(GameState.Playing, string.Empty);
            else Pause("Flight paused");
        }

        private void Lose(string reason) => SetState(GameState.Lost, reason);

        private void SetState(GameState next, string message)
        {
            State = next;
            Message = message;
            bool stopped = next != GameState.Playing;
            Time.timeScale = stopped ? 0f : 1f;
            AudioListener.pause = stopped;
            StateChanged?.Invoke(next);
        }

        public void Restart()
        {
            SceneManager.LoadScene(gameObject.scene.buildIndex);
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
