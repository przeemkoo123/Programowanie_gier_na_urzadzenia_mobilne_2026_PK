using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PostApoRobot
{
    /// <summary>
    /// Menedżer interfejsu użytkownika dla gry SCRAP BOT (Unity UI + TextMeshProUGUI).
    /// Obsługuje Menu główne, HUD (śmieci, HP, timer, joystick, radar ostatnich śmieci)
    /// oraz ekran końca gry (Victory / GameOver).
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        private const string GameTitleText = "SCRAP BOT";
        private const string VictoryHeaderText = "MISJA UKOŃCZONA! Zebrano wszystkie śmieci";
        private const string GameOverHeaderText = "ROBOT USZKODZONY";

        [Header("Główne Panele")]
        [Tooltip("Panel menu startowego.")]
        [SerializeField] private GameObject menuPanel = null;

        [Tooltip("Panel HUD widoczny podczas rozgrywki.")]
        [SerializeField] private GameObject hudPanel = null;

        [Tooltip("Panel podsumowania po zwycięstwie lub przegranej.")]
        [SerializeField] private GameObject endPanel = null;

        [Header("Menu Główne")]
        [Tooltip("Tekst tytułu gry w MenuPanel.")]
        [SerializeField] private TextMeshProUGUI menuTitleText = null;

        [Tooltip("Przycisk START uruchamiający rozgrywkę.")]
        [SerializeField] private Button startButton = null;

        [Header("HUD")]
        [Tooltip("Licznik zebranych śmieci w formacie 'Śmieci: X / Y'.")]
        [SerializeField] private TextMeshProUGUI trashCounterText = null;

        [Tooltip("Tekstowy wyświetlacz wytrzymałości robota (np. 'HP: 3 / 3').")]
        [SerializeField] private TextMeshProUGUI healthText = null;

        [Tooltip("Opcjonalna tablica ikon wytrzymałości (np. serduszka / ogniwa).")]
        [SerializeField] private Image[] healthIcons = System.Array.Empty<Image>();

        [Tooltip("Timer misji w formacie '00:00'.")]
        [SerializeField] private TextMeshProUGUI timerText = null;

        [Tooltip("Wirtualny joystick umieszczony w lewym dolnym rogu HUD.")]
        [SerializeField] private VirtualJoystick virtualJoystick = null;

        [Header("Radar Ostatnich Śmieci")]
        [Tooltip("Strzałka wskazująca kierunek najbliższego śmiecia po zebraniu ponad 50% celu.")]
        [SerializeField] private RectTransform trashRadarArrow = null;

        [Tooltip("Korekta kąta obrotu strzałki radaru (-90 jeśli ikona strzałki wskazuje w górę, 0 w prawo).")]
        [SerializeField] private float radarArrowAngleOffset = -90f;

        [Tooltip("Prędkość obrotu strzałki radaru w stopniach na sekundę.")]
        [SerializeField, Min(60f)] private float radarRotationSpeed = 540f;

        [Header("Ekran Końcowy")]
        [Tooltip("Dynamiczny nagłówek ekranu końca gry.")]
        [SerializeField] private TextMeshProUGUI endTitleText = null;

        [Tooltip("Podsumowanie zebranych śmieci i czasu rundy.")]
        [SerializeField] private TextMeshProUGUI endSummaryText = null;

        [Tooltip("Przycisk 'ZAGRAJ PONOWNIE' uruchamiający nową rundę.")]
        [SerializeField] private Button replayButton = null;

        [Tooltip("Przycisk 'MENU' powracający do ekranu startowego.")]
        [SerializeField] private Button menuButton = null;

        private void Awake()
        {
            if (menuTitleText != null)
            {
                menuTitleText.text = GameTitleText;
            }

            if (startButton != null)
            {
                startButton.onClick.AddListener(HandleStartClicked);
            }

            if (replayButton != null)
            {
                replayButton.onClick.AddListener(HandleReplayClicked);
            }

            if (menuButton != null)
            {
                menuButton.onClick.AddListener(HandleMenuClicked);
            }

            SetRadarArrowActive(false);
        }

        private void Update()
        {
            UpdateTrashRadar();
        }

        private void OnDestroy()
        {
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(HandleStartClicked);
            }

            if (replayButton != null)
            {
                replayButton.onClick.RemoveListener(HandleReplayClicked);
            }

            if (menuButton != null)
            {
                menuButton.onClick.RemoveListener(HandleMenuClicked);
            }
        }

        /// <summary>
        /// Wyświetla ekran menu głównego i ukrywa pozostałe panele.
        /// </summary>
        public void ShowMenu()
        {
            SetPanelsActive(menu: true, hud: false, end: false);
            SetRadarArrowActive(false);
        }

        /// <summary>
        /// Wyświetla HUD rozgrywki wraz z wirtualnym joystickiem.
        /// </summary>
        public void ShowHUD()
        {
            SetPanelsActive(menu: false, hud: true, end: false);
            if (virtualJoystick != null)
            {
                virtualJoystick.gameObject.SetActive(true);
            }
            SetRadarArrowActive(false);
        }

        /// <summary>
        /// Wyświetla ekran końcowy z komunikatem zwycięstwa lub porażki oraz podsumowaniem.
        /// </summary>
        public void ShowEndPanel(bool isVictory, int collectedTrash, int totalTrash, float elapsedTime)
        {
            SetPanelsActive(menu: false, hud: false, end: true);
            SetRadarArrowActive(false);

            if (endTitleText != null)
            {
                endTitleText.text = isVictory ? VictoryHeaderText : GameOverHeaderText;
            }

            if (endSummaryText != null)
            {
                string formattedTime = FormatTime(elapsedTime);
                endSummaryText.text = $"Zebrane śmieci: {collectedTrash} / {totalTrash}\nCzas misji: {formattedTime}";
            }
        }

        /// <summary>
        /// Aktualizuje licznik śmieci w HUD.
        /// </summary>
        public void UpdateTrashCount(int collected, int total)
        {
            if (trashCounterText != null)
            {
                trashCounterText.text = $"Śmieci: {collected} / {total}";
            }
        }

        /// <summary>
        /// Aktualizuje wskaźnik wytrzymałości robota (tekst oraz opcjonalne ikony).
        /// </summary>
        public void UpdateHealth(int currentHealth, int maxHealth)
        {
            int clampedCurrent = Mathf.Clamp(currentHealth, 0, Mathf.Max(0, maxHealth));

            if (healthText != null)
            {
                healthText.text = $"HP: {clampedCurrent} / {maxHealth}";
            }

            if (healthIcons != null)
            {
                for (int i = 0; i < healthIcons.Length; i++)
                {
                    if (healthIcons[i] != null)
                    {
                        healthIcons[i].enabled = i < clampedCurrent;
                    }
                }
            }
        }

        /// <summary>
        /// Aktualizuje stoper misji w formacie MM:SS.
        /// </summary>
        public void UpdateTimer(float elapsedTime)
        {
            if (timerText != null)
            {
                timerText.text = FormatTime(elapsedTime);
            }
        }

        private void UpdateTrashRadar()
        {
            if (trashRadarArrow == null)
            {
                return;
            }

            GameManager gm = GameManager.Instance;
            if (gm == null || gm.CurrentState != GameState.Playing)
            {
                SetRadarArrowActive(false);
                return;
            }

            int total = gm.TotalTrashCount;
            int collected = gm.CollectedTrashCount;
            bool overHalfCollected = total > 0 && (collected * 2 > total);

            if (!overHalfCollected || gm.PlayerRobot == null)
            {
                SetRadarArrowActive(false);
                return;
            }

            TrashItem nearestTrash = FindNearestTrash(gm.PlayerRobot.transform.position);
            if (nearestTrash == null)
            {
                SetRadarArrowActive(false);
                return;
            }

            SetRadarArrowActive(true);

            Vector2 direction = (Vector2)nearestTrash.transform.position - (Vector2)gm.PlayerRobot.transform.position;
            if (direction.sqrMagnitude > 0.0001f)
            {
                float targetAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + radarArrowAngleOffset;
                Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetAngle);
                trashRadarArrow.localRotation = Quaternion.RotateTowards(
                    trashRadarArrow.localRotation,
                    targetRotation,
                    radarRotationSpeed * Time.deltaTime);
            }
        }

        private static TrashItem FindNearestTrash(Vector3 origin)
        {
            TrashItem nearest = null;
            float bestSqrDist = float.MaxValue;

            foreach (TrashItem item in TrashItem.ActiveItems)
            {
                if (item == null)
                {
                    continue;
                }

                Vector2 delta = (Vector2)item.transform.position - (Vector2)origin;
                float sqrDist = delta.sqrMagnitude;
                if (sqrDist < bestSqrDist)
                {
                    bestSqrDist = sqrDist;
                    nearest = item;
                }
            }

            return nearest;
        }

        private void SetPanelsActive(bool menu, bool hud, bool end)
        {
            if (menuPanel != null) menuPanel.SetActive(menu);
            if (hudPanel != null) hudPanel.SetActive(hud);
            if (endPanel != null) endPanel.SetActive(end);
        }

        private void SetRadarArrowActive(bool active)
        {
            if (trashRadarArrow != null && trashRadarArrow.gameObject.activeSelf != active)
            {
                trashRadarArrow.gameObject.SetActive(active);
            }
        }

        private static string FormatTime(float timeSeconds)
        {
            int totalSeconds = Mathf.Max(0, Mathf.FloorToInt(timeSeconds));
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"{minutes:00}:{seconds:00}";
        }

        private static void HandleStartClicked()
        {
            GameManager.Instance?.StartGame();
        }

        private static void HandleReplayClicked()
        {
            GameManager.Instance?.StartGame();
        }

        private static void HandleMenuClicked()
        {
            GameManager.Instance?.ReturnToMenu();
        }
    }
}
