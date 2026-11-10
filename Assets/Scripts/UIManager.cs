using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AppleCatch
{
    /// <summary>
    /// Zarządza interfejsem użytkownika (UI) w oparciu o Unity UI (uGUI / TextMeshPro).
    /// Odpowiada za płynne przełączanie paneli (Start, HUD, Game Over), aktualizację liczników
    /// oraz automatyczną konfigurację skalowania ekranu Canvas Scaler (1080x1920, Match = 0.5).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Główne Panele UI")]
        [Tooltip("Panel menu głównego/startowego.")]
        [SerializeField] private GameObject startPanel;

        [Tooltip("Panel HUD wyświetlany podczas rozgrywki (wynik, życia).")]
        [SerializeField] private GameObject hudPanel;

        [Tooltip("Panel końca gry z podsumowaniem wyniku.")]
        [SerializeField] private GameObject gameOverPanel;

        [Header("HUD")]
        [Tooltip("Tekst aktualnego wyniku zebranych jabłek (TextMeshProUGUI).")]
        [SerializeField] private TextMeshProUGUI scoreText;

        [Tooltip("Tekst licznika pozostałych żyć (TextMeshProUGUI).")]
        [SerializeField] private TextMeshProUGUI livesText;

        [Tooltip("Opcjonalny tekst timera rozgrywki.")]
        [SerializeField] private TextMeshProUGUI timerText;

        [Header("Menu Start")]
        [Tooltip("Przycisk rozpoczęcia gry.")]
        [SerializeField] private Button startButton;

        [Tooltip("Logo lub grafika tytułowa gry.")]
        [SerializeField] private Image gameLogo;

        [Header("Panel Game Over")]
        [Tooltip("Tekst podsumowujący ostateczny wynik zebranych jabłek.")]
        [SerializeField] private TextMeshProUGUI finalScoreText;

        [Tooltip("Opcjonalny tekst najlepszego wyniku (High Score).")]
        [SerializeField] private TextMeshProUGUI bestScoreText;

        [Tooltip("Przycisk ponownego uruchomienia gry.")]
        [SerializeField] private Button restartButton;

        [Tooltip("Przycisk powrotu do Menu Start.")]
        [SerializeField] private Button menuButton;

        [Header("Przycisk Pauzy")]
        [Tooltip("Przycisk pauzy/wznowienia w lewym dolnym rogu ekranu.")]
        [SerializeField] private Button pauseButton;

        [Tooltip("Komponent Image ikony przycisku pauzy/wznowienia.")]
        [SerializeField] private Image pauseButtonIcon;

        [Tooltip("Sprite ikony pauzy.")]
        [SerializeField] private Sprite pauseSprite;

        [Tooltip("Sprite ikony wznowienia (play).")]
        [SerializeField] private Sprite resumeSprite;

        [Tooltip("Opcjonalna nakładka przyciemniająca ekran podczas pauzy.")]
        [SerializeField] private GameObject pauseOverlay;

        [Tooltip("Opcjonalny przycisk wznowienia na nakładce pauzy.")]
        [SerializeField] private Button overlayResumeButton;

        [Header("Konfiguracja Canvas Scaler")]
        [Tooltip("Referencja do głównego Canvasa gry (jeśli pusta, wyszuka automatycznie).")]
        [SerializeField] private Canvas targetCanvas;

        [Tooltip("Czy automatycznie konfigurować Canvas Scaler do rozdzielczości 1080x1920 (Match 0.5)?")]
        [SerializeField] private bool autoConfigureCanvasScaler = true;

        [Header("Płynne Przejścia")]
        [Tooltip("Czas trwania płynnego przejścia przezroczystości paneli (jeśli posiadają CanvasGroup).")]
        [SerializeField] private float fadeDuration = 0.2f;

        [Header("Testowy Tryb OnGUI")]
        [Tooltip("Automatyczny fallback OnGUI w przypadku braku skonfigurowanego Canvasa w scenie.")]
        [SerializeField] private bool useFallbackOnGUI = true;

        // Właściwości publiczne
        public GameObject StartPanel => startPanel;
        public GameObject HudPanel => hudPanel;
        public GameObject GameOverPanel => gameOverPanel;

        private Coroutine activeFadeRoutine;
        private GUIStyle guiTitleStyle;
        private GUIStyle guiLabelStyle;
        private GUIStyle guiButtonStyle;
        private GUIStyle guiBoxStyle;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (autoConfigureCanvasScaler)
            {
                ConfigureCanvasScaler();
            }
        }

        private void OnEnable()
        {
            SubscribeToGameManager();
            HookButtons();
        }

        private void OnDisable()
        {
            UnsubscribeFromGameManager();
            UnhookButtons();
        }

        private void Start()
        {
            SubscribeToGameManager();

            if (GameManager.Instance != null)
            {
                UpdateScoreText(GameManager.Instance.CurrentScore);
                UpdateLivesText(GameManager.Instance.CurrentLives);
                HandleGameStateChanged(GameManager.Instance.CurrentState);
                UpdatePauseVisuals(GameManager.Instance.IsPaused);
            }
            else
            {
                ShowStartMenu(instant: true);
            }
        }

        /// <summary>
        /// Konfiguruje CanvasScaler do orientacji pionowej (Portrait 9:16)
        /// Scale With Screen Size, Reference Resolution: 1080x1920, Match: 0.5.
        /// </summary>
        public void ConfigureCanvasScaler()
        {
            if (targetCanvas == null)
            {
                targetCanvas = GetComponentInParent<Canvas>();
                if (targetCanvas == null)
                {
                    targetCanvas = FindAnyObjectByType<Canvas>();
                }
            }

            if (targetCanvas == null) return;

            CanvasScaler scaler = targetCanvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                scaler = targetCanvas.gameObject.AddComponent<CanvasScaler>();
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            Debug.Log("[UIManager] Skonfigurowano CanvasScaler: 1080x1920, Match Width/Height = 0.5.");
        }

        private void SubscribeToGameManager()
        {
            if (GameManager.Instance == null) return;

            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;

            GameManager.Instance.OnPauseToggled -= HandlePauseToggled;
            GameManager.Instance.OnPauseToggled += HandlePauseToggled;

            GameManager.Instance.OnScoreChanged -= UpdateScoreText;
            GameManager.Instance.OnScoreChanged += UpdateScoreText;

            GameManager.Instance.OnLivesChanged -= UpdateLivesText;
            GameManager.Instance.OnLivesChanged += UpdateLivesText;

            GameManager.Instance.OnTimerUpdated -= UpdateTimerText;
            GameManager.Instance.OnTimerUpdated += UpdateTimerText;
        }

        private void UnsubscribeFromGameManager()
        {
            if (GameManager.Instance == null) return;

            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            GameManager.Instance.OnPauseToggled -= HandlePauseToggled;
            GameManager.Instance.OnScoreChanged -= UpdateScoreText;
            GameManager.Instance.OnLivesChanged -= UpdateLivesText;
            GameManager.Instance.OnTimerUpdated -= UpdateTimerText;
        }

        private void HookButtons()
        {
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(OnStartButtonClicked);
                if (startButton.onClick.GetPersistentEventCount() == 0)
                {
                    startButton.onClick.AddListener(OnStartButtonClicked);
                }
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartButtonClicked);
                if (restartButton.onClick.GetPersistentEventCount() == 0)
                {
                    restartButton.onClick.AddListener(OnRestartButtonClicked);
                }
            }

            if (menuButton != null)
            {
                menuButton.onClick.RemoveListener(OnMenuButtonClicked);
                if (menuButton.onClick.GetPersistentEventCount() == 0)
                {
                    menuButton.onClick.AddListener(OnMenuButtonClicked);
                }
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
                if (pauseButton.onClick.GetPersistentEventCount() == 0)
                {
                    pauseButton.onClick.AddListener(OnPauseButtonClicked);
                }
            }

            if (overlayResumeButton != null)
            {
                overlayResumeButton.onClick.RemoveListener(OnResumeButtonClicked);
                if (overlayResumeButton.onClick.GetPersistentEventCount() == 0)
                {
                    overlayResumeButton.onClick.AddListener(OnResumeButtonClicked);
                }
            }
        }

        private void UnhookButtons()
        {
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(OnStartButtonClicked);
            }

            if (restartButton != null)
            {
                restartButton.onClick.RemoveListener(OnRestartButtonClicked);
            }

            if (menuButton != null)
            {
                menuButton.onClick.RemoveListener(OnMenuButtonClicked);
            }

            if (pauseButton != null)
            {
                pauseButton.onClick.RemoveListener(OnPauseButtonClicked);
            }

            if (overlayResumeButton != null)
            {
                overlayResumeButton.onClick.RemoveListener(OnResumeButtonClicked);
            }
        }

        // ==========================================
        // Obsługa kliknięć przycisków
        // ==========================================

        public void OnStartButtonClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartGame();
            }
        }

        public void OnRestartButtonClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartGame();
            }
        }

        public void OnMenuButtonClicked()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.GoToMenu();
            }
        }

        public void OnPauseButtonClicked()
        {
            GameManager.Instance?.TogglePause();
        }

        public void OnResumeButtonClicked()
        {
            GameManager.Instance?.ResumeGame();
        }

        private void HandlePauseToggled(bool isPaused)
        {
            UpdatePauseVisuals(isPaused);
        }

        public void UpdatePauseVisuals(bool isPaused)
        {
            if (pauseButtonIcon != null)
            {
                if (isPaused && resumeSprite != null)
                {
                    pauseButtonIcon.sprite = resumeSprite;
                }
                else if (!isPaused && pauseSprite != null)
                {
                    pauseButtonIcon.sprite = pauseSprite;
                }
            }

            if (pauseOverlay != null)
            {
                pauseOverlay.SetActive(isPaused);
            }
        }

        // ==========================================
        // Reakcja na stany gry i przełączanie paneli
        // ==========================================

        private void HandleGameStateChanged(GameState state)
        {
            if (pauseButton != null)
            {
                pauseButton.gameObject.SetActive(state == GameState.Playing);
            }

            if (pauseOverlay != null && state != GameState.Playing)
            {
                pauseOverlay.SetActive(false);
            }

            if (state == GameState.Playing)
            {
                UpdatePauseVisuals(GameManager.Instance != null && GameManager.Instance.IsPaused);
            }

            switch (state)
            {
                case GameState.Menu:
                    ShowStartMenu();
                    break;

                case GameState.Playing:
                    ShowHUD();
                    break;

                case GameState.GameOver:
                    ShowGameOver();
                    break;
            }
        }

        public void ShowStartMenu(bool instant = false)
        {
            SwitchPanels(targetActivePanel: startPanel, instant: instant);
        }

        public void ShowHUD(bool instant = false)
        {
            SwitchPanels(targetActivePanel: hudPanel, instant: instant);
        }

        public void ShowGameOver(bool instant = false)
        {
            if (GameManager.Instance != null)
            {
                if (finalScoreText != null)
                {
                    finalScoreText.text = $"Zebrane jabłka: {GameManager.Instance.CurrentScore}";
                }

                if (bestScoreText != null)
                {
                    bestScoreText.text = $"Najlepszy Wynik: {GameManager.Instance.HighScore}";
                }
            }

            SwitchPanels(targetActivePanel: gameOverPanel, instant: instant);
        }

        /// <summary>
        /// Płynnie lub natychmiastowo przełącza aktywny panel.
        /// Jeśli panele posiadają komponent CanvasGroup, następuje płynne przenikanie (fade).
        /// </summary>
        private void SwitchPanels(GameObject targetActivePanel, bool instant = false)
        {
            GameObject[] allPanels = new GameObject[] { startPanel, hudPanel, gameOverPanel };

            if (activeFadeRoutine != null)
            {
                StopCoroutine(activeFadeRoutine);
            }

            if (instant || fadeDuration <= 0.01f)
            {
                foreach (var panel in allPanels)
                {
                    if (panel != null)
                    {
                        bool isActive = (panel == targetActivePanel);
                        panel.SetActive(isActive);

                        CanvasGroup cg = panel.GetComponent<CanvasGroup>();
                        if (cg != null)
                        {
                            cg.alpha = isActive ? 1f : 0f;
                            cg.interactable = isActive;
                            cg.blocksRaycasts = isActive;
                        }
                    }
                }
            }
            else
            {
                activeFadeRoutine = StartCoroutine(SmoothPanelTransitionRoutine(targetActivePanel, allPanels));
            }
        }

        private IEnumerator SmoothPanelTransitionRoutine(GameObject targetPanel, GameObject[] allPanels)
        {
            // Aktywujemy panel docelowy i przygotowujemy CanvasGroup
            CanvasGroup targetCg = null;
            if (targetPanel != null)
            {
                targetPanel.SetActive(true);
                targetCg = targetPanel.GetComponent<CanvasGroup>();
            }

            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeDuration);

                foreach (var panel in allPanels)
                {
                    if (panel == null || !panel.activeSelf) continue;

                    CanvasGroup cg = panel.GetComponent<CanvasGroup>();
                    if (cg != null)
                    {
                        if (panel == targetPanel)
                        {
                            cg.alpha = t;
                        }
                        else
                        {
                            cg.alpha = 1f - t;
                        }
                    }
                }
                yield return null;
            }

            // Końcowe wyłączenie nieaktywnych paneli
            foreach (var panel in allPanels)
            {
                if (panel != null)
                {
                    bool isTarget = (panel == targetPanel);
                    panel.SetActive(isTarget);

                    CanvasGroup cg = panel.GetComponent<CanvasGroup>();
                    if (cg != null)
                    {
                        cg.alpha = isTarget ? 1f : 0f;
                        cg.interactable = isTarget;
                        cg.blocksRaycasts = isTarget;
                    }
                }
            }

            activeFadeRoutine = null;
        }

        // ==========================================
        // Aktualizacja tekstów
        // ==========================================

        public void UpdateScoreText(int score)
        {
            if (scoreText != null)
            {
                scoreText.text = $"Wynik: {score}";
                if (score > 0 && JuiceEffects.Instance != null)
                {
                    RectTransform targetRt = (scoreText.transform.parent is RectTransform parentRt && parentRt.name == "ScoreBadge")
                        ? parentRt
                        : scoreText.rectTransform;
                    JuiceEffects.Instance.PunchScaleUI(targetRt, 1.15f, 0.12f);
                }
            }
        }

        public void UpdateLivesText(int lives)
        {
            if (livesText != null)
            {
                livesText.text = $"Życia: {lives}";
                if (JuiceEffects.Instance != null)
                {
                    RectTransform targetRt = (livesText.transform.parent is RectTransform parentRt && parentRt.name == "LivesBadge")
                        ? parentRt
                        : livesText.rectTransform;
                    JuiceEffects.Instance.PunchScaleUI(targetRt, 1.18f, 0.14f);
                }
            }
        }

        public void UpdateTimerText(float seconds)
        {
            if (timerText != null)
            {
                int mins = Mathf.FloorToInt(seconds / 60f);
                int secs = Mathf.FloorToInt(seconds % 60f);
                timerText.text = $"Czas: {mins:00}:{secs:00}";
            }
        }

        // ==========================================
        // Fallback OnGUI (wsparcie bez Canvasa)
        // ==========================================

        private void OnGUI()
        {
            if (!useFallbackOnGUI) return;
            if (startPanel != null || hudPanel != null || gameOverPanel != null) return;
            if (GameManager.Instance == null) return;

            InitGUIStyles();

            float screenW = Screen.width;
            float screenH = Screen.height;

            switch (GameManager.Instance.CurrentState)
            {
                case GameState.Menu:
                    DrawMenuGUI(screenW, screenH);
                    break;

                case GameState.Playing:
                    DrawPlayingGUI(screenW, screenH);
                    break;

                case GameState.GameOver:
                    DrawGameOverGUI(screenW, screenH);
                    break;
            }
        }

        private void DrawMenuGUI(float screenW, float screenH)
        {
            float boxW = Mathf.Min(400f, screenW * 0.85f);
            float boxH = 270f;
            float startX = (screenW - boxW) * 0.5f;
            float startY = (screenH - boxH) * 0.4f;

            GUI.Box(new Rect(startX, startY, boxW, boxH), GUIContent.none, guiBoxStyle);

            GUI.Label(new Rect(startX, startY + 20f, boxW, 50f), "ŁAP JABŁKA!", guiTitleStyle);
            GUI.Label(new Rect(startX, startY + 75f, boxW, 40f), "Klikaj jabłka (+1)\nUnikaj szyszek!", guiLabelStyle);
            GUI.Label(new Rect(startX, startY + 125f, boxW, 30f), $"Rekord: {GameManager.Instance.HighScore}", guiLabelStyle);

            if (GUI.Button(new Rect(startX + (boxW - 220f) * 0.5f, startY + 180f, 220f, 55f), "GRAJ", guiButtonStyle))
            {
                GameManager.Instance.StartGame();
            }
        }

        private void DrawPlayingGUI(float screenW, float screenH)
        {
            GUI.Box(new Rect(15f, 15f, screenW - 30f, 65f), GUIContent.none, guiBoxStyle);

            string scoreStr = $"Wynik: {GameManager.Instance.CurrentScore}";
            string livesStr = $"Życia: {GameManager.Instance.CurrentLives}";
            string timeStr = $"Czas: {Mathf.FloorToInt(GameManager.Instance.ElapsedPlayTime)}s";

            GUI.Label(new Rect(25f, 25f, 200f, 40f), scoreStr, guiLabelStyle);
            GUI.Label(new Rect(screenW - 220f, 25f, 200f, 40f), livesStr, guiLabelStyle);
            GUI.Label(new Rect((screenW - 120f) * 0.5f, 25f, 120f, 40f), timeStr, guiLabelStyle);

            // Przycisk pauzy w lewym dolnym rogu (fallback OnGUI)
            bool isPaused = GameManager.Instance.IsPaused;
            if (GUI.Button(new Rect(20f, screenH - 80f, 140f, 60f), isPaused ? "WZNÓW" : "PAUZA", guiButtonStyle))
            {
                GameManager.Instance.TogglePause();
            }

            if (isPaused)
            {
                GUI.Box(new Rect(0f, 0f, screenW, screenH), GUIContent.none, guiBoxStyle);
                GUI.Label(new Rect((screenW - 300f) * 0.5f, screenH * 0.4f, 300f, 50f), "PAUZA", guiTitleStyle);
                if (GUI.Button(new Rect((screenW - 220f) * 0.5f, screenH * 0.4f + 70f, 220f, 55f), "WZNÓW GRĘ", guiButtonStyle))
                {
                    GameManager.Instance.ResumeGame();
                }
            }
        }

        private void DrawGameOverGUI(float screenW, float screenH)
        {
            float boxW = Mathf.Min(400f, screenW * 0.85f);
            float boxH = 340f;
            float startX = (screenW - boxW) * 0.5f;
            float startY = (screenH - boxH) * 0.4f;

            GUI.Box(new Rect(startX, startY, boxW, boxH), GUIContent.none, guiBoxStyle);

            GUI.Label(new Rect(startX, startY + 20f, boxW, 45f), "KONIEC GRY!", guiTitleStyle);
            GUI.Label(new Rect(startX, startY + 75f, boxW, 40f), $"Zebrane jabłka: {GameManager.Instance.CurrentScore}", guiTitleStyle);
            GUI.Label(new Rect(startX, startY + 125f, boxW, 35f), $"Najlepszy Wynik: {GameManager.Instance.HighScore}", guiLabelStyle);

            float btnW = 220f;
            float btnH = 50f;
            float btnX = startX + (boxW - btnW) * 0.5f;

            if (GUI.Button(new Rect(btnX, startY + 180f, btnW, btnH), "ZAGRAJ PONOWNIE", guiButtonStyle))
            {
                GameManager.Instance.RestartGame();
            }

            if (GUI.Button(new Rect(btnX, startY + 245f, btnW, btnH), "MENU", guiButtonStyle))
            {
                GameManager.Instance.GoToMenu();
            }
        }

        private void InitGUIStyles()
        {
            if (guiTitleStyle != null) return;

            guiTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 24,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            guiTitleStyle.normal.textColor = Color.white;

            guiLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            guiLabelStyle.normal.textColor = Color.white;

            guiButtonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            guiBoxStyle = new GUIStyle(GUI.skin.box);
        }
    }
}
