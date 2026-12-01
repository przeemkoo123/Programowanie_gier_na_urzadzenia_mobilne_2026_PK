using System;
using UnityEngine;

namespace PostApoRobot
{
    /// <summary>
    /// Stany rozgrywki gry 2D Top-Down o robocie zbierającym śmieci.
    /// </summary>
    public enum GameState
    {
        Menu,
        Playing,
        Victory,
        GameOver
    }

    /// <summary>
    /// Główny menedżer rozgrywki (Singleton).
    /// Spaja pętlę gry: menu startowe, generowanie mapy, reset robota, liczenie czasu,
    /// zbieranie śmieci, wytrzymałość oraz ekrany zwycięstwa i porażki.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Referencje Sceny")]
        [Tooltip("Kontroler robota sterowanego przez gracza.")]
        [SerializeField] private RobotController playerRobot = null;

        [Tooltip("Generator mapy budujący tło, przeszkody i śmieci.")]
        [SerializeField] private MapGenerator mapGenerator = null;

        [Tooltip("Menedżer interfejsu użytkownika (Menu, HUD, Ekran Końcowy).")]
        [SerializeField] private UIManager uiManager = null;

        [Tooltip("Kamera podążająca za robotem (opcjonalnie wyszukiwana automatycznie).")]
        [SerializeField] private CameraFollow cameraFollow = null;

        [Header("Stan Rozgrywki (Podgląd)")]
        [SerializeField] private int totalTrashCount = 0;
        [SerializeField] private int collectedTrashCount = 0;
        [SerializeField] private float elapsedTime = 0f;

        public GameState CurrentState { get; private set; } = GameState.Menu;
        public RobotController PlayerRobot => playerRobot;
        public int TotalTrashCount => totalTrashCount;
        public int CollectedTrashCount => collectedTrashCount;
        public float ElapsedTime => elapsedTime;

        public event Action<GameState> OnGameStateChanged;
        public event Action<int, int> OnTrashCollected;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning($"[PostApoRobot.GameManager] Wykryto duplikat na '{gameObject.name}'. Niszczenie duplikatu.");
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (playerRobot == null)
            {
                playerRobot = FindAnyObjectByType<RobotController>();
            }

            if (mapGenerator == null)
            {
                mapGenerator = FindAnyObjectByType<MapGenerator>();
            }

            if (uiManager == null)
            {
                uiManager = FindAnyObjectByType<UIManager>();
            }

            if (cameraFollow == null)
            {
                cameraFollow = FindAnyObjectByType<CameraFollow>();
            }
        }

        private void Start()
        {
            ReturnToMenu();
        }

        private void Update()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            elapsedTime += Time.deltaTime;
            uiManager?.UpdateTimer(elapsedTime);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Rozpoczyna nową rundę: generuje mapę, resetuje liczniki oraz robota i przełącza UI na HUD.
        /// </summary>
        public void StartGame()
        {
            if (mapGenerator == null)
            {
                mapGenerator = FindAnyObjectByType<MapGenerator>();
            }

            if (playerRobot == null)
            {
                playerRobot = FindAnyObjectByType<RobotController>();
            }

            if (cameraFollow == null)
            {
                cameraFollow = FindAnyObjectByType<CameraFollow>();
            }

            totalTrashCount = mapGenerator != null ? mapGenerator.GenerateMap() : 0;
            collectedTrashCount = 0;
            elapsedTime = 0f;

            if (playerRobot != null)
            {
                Vector3 spawnPosition = mapGenerator != null
                    ? (Vector3)mapGenerator.PlayerSpawnPosition
                    : Vector3.zero;
                playerRobot.ResetRobot(spawnPosition);
            }

            cameraFollow?.SnapToTarget();

            SetState(GameState.Playing);

            if (uiManager != null)
            {
                uiManager.ShowHUD();
                uiManager.UpdateTrashCount(collectedTrashCount, totalTrashCount);
                uiManager.UpdateTimer(elapsedTime);
                int maxHealth = playerRobot != null ? playerRobot.MaxHealth : 3;
                int currentHealth = playerRobot != null ? playerRobot.CurrentHealth : maxHealth;
                uiManager.UpdateHealth(currentHealth, maxHealth);
            }

            OnTrashCollected?.Invoke(collectedTrashCount, totalTrashCount);
        }

        /// <summary>
        /// Rejestruje zebranie jednego śmiecia i sprawdza warunek zwycięstwa.
        /// </summary>
        public void CollectTrash()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            collectedTrashCount++;
            uiManager?.UpdateTrashCount(collectedTrashCount, totalTrashCount);
            OnTrashCollected?.Invoke(collectedTrashCount, totalTrashCount);

            if (totalTrashCount > 0 && collectedTrashCount >= totalTrashCount)
            {
                SetState(GameState.Victory);
                uiManager?.ShowEndPanel(true, collectedTrashCount, totalTrashCount, elapsedTime);
            }
        }

        /// <summary>
        /// Wywoływane po zniszczeniu robota — kończy rundę porażką.
        /// </summary>
        public void OnRobotDestroyed()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            SetState(GameState.GameOver);
            uiManager?.ShowEndPanel(false, collectedTrashCount, totalTrashCount, elapsedTime);
        }

        /// <summary>
        /// Aktualizuje wskaźnik wytrzymałości robota w UI.
        /// </summary>
        public void UpdateHealthUI(int currentHealth)
        {
            int maxHealth = playerRobot != null ? playerRobot.MaxHealth : 3;
            uiManager?.UpdateHealth(currentHealth, maxHealth);
        }

        /// <summary>
        /// Przełącza grę z powrotem do menu głównego.
        /// </summary>
        public void ReturnToMenu()
        {
            SetState(GameState.Menu);
            uiManager?.ShowMenu();
        }

        private void SetState(GameState newState)
        {
            CurrentState = newState;
            OnGameStateChanged?.Invoke(CurrentState);
        }
    }
}
