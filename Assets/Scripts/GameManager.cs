using System;
using UnityEngine;

namespace AppleCatch
{
    /// <summary>
    /// Stany rozgrywki.
    /// </summary>
    public enum GameState
    {
        Menu,
        Playing,
        GameOver
    }

    /// <summary>
    /// Główny menedżer rozgrywki (Singleton).
    /// Zarządza stanami gry, punktacją, życiami, czasem oraz progresją trudności.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Stan Początkowy")]
        [Tooltip("Czy gra powinna automatycznie wystartować po załadowaniu sceny (dobre do szybkich testów)?")]
        [SerializeField] private bool autoStartGame = false;

        [Header("Ustawienia Żyć i Punktacji")]
        [Tooltip("Początkowa liczba żyć gracza.")]
        [SerializeField] private int initialLives = 3;

        [Header("Opcjonalny Timer Rozgrywki")]
        [Tooltip("Czy włączyć ogranicznik czasu (tryb na czas)? Jeśli wyłączony, timer liczy czas w górę.")]
        [SerializeField] private bool enableCountdownTimer = false;

        [Tooltip("Początkowy czas gry w sekundach (dla trybu odliczania w dół).")]
        [SerializeField] private float countdownDuration = 60f;

        [Header("Progresja Trudności")]
        [Tooltip("Bazowa prędkość spadania elementów (jednostki na sekundę).")]
        [SerializeField] private float baseFallSpeed = 4.0f;

        [Tooltip("Maksymalna prędkość spadania elementów.")]
        [SerializeField] private float maxFallSpeed = 12.0f;

        [Tooltip("O ile wzrasta prędkość spadania z każdym zdobytym punktem.")]
        [SerializeField] private float speedIncreasePerPoint = 0.15f;

        [Tooltip("Bazowy interwał spawnu w sekundach (im mniejszy, tym częściej).")]
        [SerializeField] private float baseSpawnInterval = 1.3f;

        [Tooltip("Minimalny dozwolony interwał spawnu (maksymalna częstotliwość).")]
        [SerializeField] private float minSpawnInterval = 0.35f;

        [Tooltip("O ile sekund skraca się interwał spawnu z każdym zdobytym punktem.")]
        [SerializeField] private float intervalDecreasePerPoint = 0.025f;

        // Klucz do zapisu najlepszego wyniku w PlayerPrefs
        private const string HighScoreKey = "AppleCatch_HighScore";

        // Stan gry
        public GameState CurrentState { get; private set; } = GameState.Menu;
        public bool IsPaused { get; private set; } = false;
        public int CurrentScore { get; private set; } = 0;
        public int CurrentLives { get; private set; } = 3;
        public int HighScore { get; private set; } = 0;
        public float ElapsedPlayTime { get; private set; } = 0f;
        public float RemainingTime { get; private set; } = 0f;

        // Progresja trudności - właściwości publiczne odczytywane przez FallingItem i Spawner
        public float CurrentFallSpeed => Mathf.Min(maxFallSpeed, baseFallSpeed + (CurrentScore * speedIncreasePerPoint));
        public float CurrentSpawnInterval => Mathf.Max(minSpawnInterval, baseSpawnInterval - (CurrentScore * intervalDecreasePerPoint));
        public float CurrentSpeedMultiplier => baseFallSpeed > 0.001f ? (CurrentFallSpeed / baseFallSpeed) : 1f;

        // Zdarzenia (Events) dla UI i systemów pomocniczych
        public event Action<GameState> OnGameStateChanged;
        public event Action<bool> OnPauseToggled;
        public event Action<int> OnScoreChanged;
        public event Action<int> OnLivesChanged;
        public event Action<float> OnTimerUpdated;
        public event Action OnGameRestarted;

        private void Awake()
        {
            // Implementacja wzorca Singleton
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning($"[GameManager] Wykryto duplikat GameManager na obiekcie '{gameObject.name}'. Niszczenie duplikatu.");
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // Odczyt najlepszego wyniku z pamięci urządzenia
            HighScore = PlayerPrefs.GetInt(HighScoreKey, 0);
        }

        private void Start()
        {
            if (autoStartGame)
            {
                StartGame();
            }
            else
            {
                SetState(GameState.Menu);
            }
        }

        private void Update()
        {
            if (CurrentState != GameState.Playing || IsPaused)
            {
                return;
            }

            // Obsługa timera
            ElapsedPlayTime += Time.deltaTime;

            if (enableCountdownTimer)
            {
                RemainingTime -= Time.deltaTime;
                if (RemainingTime <= 0f)
                {
                    RemainingTime = 0f;
                    OnTimerUpdated?.Invoke(RemainingTime);
                    EndGame();
                    return;
                }
                OnTimerUpdated?.Invoke(RemainingTime);
            }
            else
            {
                OnTimerUpdated?.Invoke(ElapsedPlayTime);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Rozpoczyna nową rozgrywkę: resetuje punkty, życia, timer i zmienia stan na Playing.
        /// </summary>
        public void StartGame()
        {
            if (IsPaused)
            {
                SetPaused(false);
            }

            CurrentScore = 0;
            CurrentLives = Mathf.Max(1, initialLives);
            ElapsedPlayTime = 0f;
            RemainingTime = countdownDuration;

            // Usunięcie ewentualnych obiektów z poprzedniej gry
            FallingItem.DestroyAllActive();

            SetState(GameState.Playing);

            OnScoreChanged?.Invoke(CurrentScore);
            OnLivesChanged?.Invoke(CurrentLives);
            OnTimerUpdated?.Invoke(enableCountdownTimer ? RemainingTime : ElapsedPlayTime);

            Debug.Log("[GameManager] Rozgrywka wystartowała!");
        }

        /// <summary>
        /// Kończy bieżącą rozgrywkę i przełącza w stan GameOver.
        /// </summary>
        public void EndGame()
        {
            if (CurrentState == GameState.GameOver)
            {
                return;
            }

            if (IsPaused)
            {
                SetPaused(false);
            }

            SetState(GameState.GameOver);

            // Audiowizualny mikro-feedback końca gry
            SoundManager.Instance?.PlayGameOverSound();
            JuiceEffects.Instance?.TriggerCameraShake(0.35f, 0.35f);

            // Zapis nowego rekordu, jeśli został pobity
            if (CurrentScore > HighScore)
            {
                HighScore = CurrentScore;
                PlayerPrefs.SetInt(HighScoreKey, HighScore);
                PlayerPrefs.Save();
                Debug.Log($"[GameManager] Nowy rekord: {HighScore}!");
            }

            Debug.Log($"[GameManager] Koniec gry! Końcowy wynik: {CurrentScore}");
        }

        /// <summary>
        /// Restartuje rozgrywkę od nowa.
        /// </summary>
        public void RestartGame()
        {
            if (IsPaused)
            {
                SetPaused(false);
            }

            OnGameRestarted?.Invoke();
            StartGame();
        }

        /// <summary>
        /// Przechodzi do menu głównego, czyści obiekty w grze i zmienia stan na Menu.
        /// </summary>
        public void GoToMenu()
        {
            if (IsPaused)
            {
                SetPaused(false);
            }

            FallingItem.DestroyAllActive();
            SetState(GameState.Menu);
            Debug.Log("[GameManager] Przejście do Menu.");
        }

        private int lastPauseToggleFrame = -1;

        /// <summary>
        /// Przełącza stan pauzy (pauza / wznowienie).
        /// Zawiera zabezpieczenie przed wielokrotnym wywołaniem w tej samej klatce.
        /// </summary>
        public void TogglePause()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            if (Time.frameCount == lastPauseToggleFrame)
            {
                return;
            }
            lastPauseToggleFrame = Time.frameCount;

            SetPaused(!IsPaused);
        }

        /// <summary>
        /// Wstrzymuje rozgrywkę.
        /// </summary>
        public void PauseGame()
        {
            if (CurrentState != GameState.Playing)
            {
                return;
            }

            lastPauseToggleFrame = Time.frameCount;
            SetPaused(true);
        }

        /// <summary>
        /// Wznawia zapauzowaną rozgrywkę.
        /// </summary>
        public void ResumeGame()
        {
            lastPauseToggleFrame = Time.frameCount;
            SetPaused(false);
        }

        /// <summary>
        /// Ustawia stan pauzy i skalę czasu.
        /// </summary>
        public void SetPaused(bool paused)
        {
            if (CurrentState != GameState.Playing && paused)
            {
                return;
            }

            if (IsPaused == paused)
            {
                return;
            }

            IsPaused = paused;
            Time.timeScale = IsPaused ? 0f : 1f;
            OnPauseToggled?.Invoke(IsPaused);
            Debug.Log(IsPaused ? "[GameManager] Gra zapauzowana (Time.timeScale = 0)." : "[GameManager] Gra wznowiona (Time.timeScale = 1).");
        }

        /// <summary>
        /// Dodaje punkty do aktualnego wyniku i aktualizuje rekord.
        /// </summary>
        /// <param name="amount">Liczba punktów do dodania.</param>
        public void AddScore(int amount = 1)
        {
            if (CurrentState != GameState.Playing || amount <= 0)
            {
                return;
            }

            CurrentScore += amount;

            if (CurrentScore > HighScore)
            {
                HighScore = CurrentScore;
                PlayerPrefs.SetInt(HighScoreKey, HighScore);
            }

            OnScoreChanged?.Invoke(CurrentScore);
        }

        /// <summary>
        /// Odejmuje życia graczowi. Gdy liczba żyć spadnie do zera, gra się kończy.
        /// </summary>
        /// <param name="amount">Liczba żyć do odjęcia.</param>
        public void LoseLife(int amount = 1)
        {
            if (CurrentState != GameState.Playing || amount <= 0)
            {
                return;
            }

            CurrentLives = Mathf.Max(0, CurrentLives - amount);
            OnLivesChanged?.Invoke(CurrentLives);

            // Mikro-feedback utraty życia: drżenie kamery i dźwięk błędu
            JuiceEffects.Instance?.TriggerCameraShake(0.22f, 0.28f);
            if (CurrentLives > 0)
            {
                SoundManager.Instance?.PlayPineconeErrorSound();
            }

            Debug.Log($"[GameManager] Stracono życie! Pozostało żyć: {CurrentLives}");

            if (CurrentLives <= 0)
            {
                EndGame();
            }
        }

        /// <summary>
        /// Ustawia stan gry i powiadamia subskrybentów.
        /// </summary>
        private void SetState(GameState newState)
        {
            CurrentState = newState;
            OnGameStateChanged?.Invoke(CurrentState);
        }
    }
}
