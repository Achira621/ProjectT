using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GridLegacy
{
    public enum GameState
    {
        Countdown,
        Playing,
        RoundOver
    }

    /// <summary>
    /// Manages match lifecycle, cycle spawning, team survival tracking, hit-stop, and instant restart.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Arena Bounds")]
        [SerializeField] private float arenaHalfSize = 180f;

        [Header("Match Settings")]
        [SerializeField] private int teamBlueCount = 1;
        [SerializeField] private int teamOrangeCount = 3;
        [SerializeField] private float hitStopDuration = 0.08f;

        [Header("Prefabs & References")]
        [SerializeField] private LightCycleController cyclePrefab;
        [SerializeField] private ArenaCameraController cameraController;

        public GameState CurrentState { get; private set; } = GameState.Playing;
        public float ArenaHalfSize => arenaHalfSize;

        private readonly List<LightCycleController> _activeCycles = new List<LightCycleController>();
        public event Action<int, int> OnTeamCountsChanged;
        public event Action<string> OnRoundEnded;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            StartMatch();
        }

        private void Update()
        {
            bool restartPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                restartPressed = true;
            if (Gamepad.current != null && Gamepad.current.selectButton.wasPressedThisFrame)
                restartPressed = true;
#else
            if (Input.GetKeyDown(KeyCode.R))
                restartPressed = true;
#endif

            if (restartPressed)
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        }

        public void StartMatch()
        {
            CurrentState = GameState.Playing;
            _activeCycles.Clear();

            if (cyclePrefab == null)
            {
                Debug.LogWarning("[GameManager] No cyclePrefab assigned. Assign a LightCycle prefab in the Inspector.");
                return;
            }

            // Spawn Team Blue (Player + optional allies)
            for (int i = 0; i < teamBlueCount; i++)
            {
                Vector3 pos = new Vector3(-60f + i * 16f, 0f, -100f);
                Quaternion rot = Quaternion.LookRotation(Vector3.forward);
                bool isPlayer = (i == 0);
                SpawnCycle(0, isPlayer, pos, rot, new Color(0f, 0.94f, 1f));
            }

            // Spawn Team Orange (AI Sentries)
            for (int i = 0; i < teamOrangeCount; i++)
            {
                Vector3 pos = new Vector3(-60f + i * 24f, 0f, 100f);
                Quaternion rot = Quaternion.LookRotation(Vector3.back);
                SpawnCycle(1, false, pos, rot, new Color(1f, 0.33f, 0f));
            }

            NotifyTeamCounts();
        }

        private void SpawnCycle(int teamId, bool isPlayer, Vector3 position, Quaternion rotation, Color neonColor)
        {
            LightCycleController cycle = Instantiate(cyclePrefab, position, rotation);
            cycle.Initialize(teamId, isPlayer, neonColor);
            cycle.OnDerezzed += HandleCycleDerezzed;
            _activeCycles.Add(cycle);

            if (isPlayer && cameraController != null)
            {
                cameraController.SetTarget(cycle);
            }
        }

        private void HandleCycleDerezzed(LightCycleController derezzedCycle)
        {
            derezzedCycle.OnDerezzed -= HandleCycleDerezzed;
            _activeCycles.Remove(derezzedCycle);

            if (derezzedCycle.IsPlayer)
            {
                StartCoroutine(TriggerHitStop());
            }

            NotifyTeamCounts();
            CheckWinCondition();
        }

        private void NotifyTeamCounts()
        {
            int blue = 0;
            int orange = 0;
            foreach (var c in _activeCycles)
            {
                if (c.TeamId == 0) blue++;
                else orange++;
            }
            OnTeamCountsChanged?.Invoke(blue, orange);
        }

        private void CheckWinCondition()
        {
            if (CurrentState != GameState.Playing) return;

            int blue = 0;
            int orange = 0;
            foreach (var c in _activeCycles)
            {
                if (c.TeamId == 0) blue++;
                else orange++;
            }

            if (blue == 0 || orange == 0)
            {
                CurrentState = GameState.RoundOver;
                string winner = blue > 0 ? "BLUE TEAM WINS" : (orange > 0 ? "ORANGE TEAM WINS" : "MUTUAL DEREZ");
                OnRoundEnded?.Invoke(winner);
                Debug.Log($"[GameManager] Round Over: {winner} (Press R to restart)");
            }
        }

        private IEnumerator TriggerHitStop()
        {
            Time.timeScale = 0.25f;
            yield return new WaitForSecondsRealtime(hitStopDuration);
            Time.timeScale = 1f;
        }
    }
}
