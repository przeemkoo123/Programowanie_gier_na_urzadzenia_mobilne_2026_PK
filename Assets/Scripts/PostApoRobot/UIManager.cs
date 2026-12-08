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

        private bool menuStyled;
        private bool hudStyled;
        private bool endStyled;

        /// <summary>
        /// Wyświetla ekran menu głównego i ukrywa pozostałe panele.
        /// </summary>
        public void ShowMenu()
        {
            SetPanelsActive(menu: true, hud: false, end: false);
            SetRadarArrowActive(false);
            ApplyMenuStyling();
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
            ApplyHudStyling();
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

            ApplyEndStyling();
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
            GameManager gm = GameManager.Instance ?? FindAnyObjectByType<GameManager>();
            gm?.StartGame();
        }

        private static void HandleReplayClicked()
        {
            GameManager gm = GameManager.Instance ?? FindAnyObjectByType<GameManager>();
            gm?.StartGame();
        }

        private static void HandleMenuClicked()
        {
            GameManager gm = GameManager.Instance ?? FindAnyObjectByType<GameManager>();
            gm?.ReturnToMenu();
        }

        private void ApplyMenuStyling()
        {
            if (menuStyled)
            {
                return;
            }

            menuStyled = true;
            StyleTextOutline(menuTitleText, 0.22f);
            StyleButtonBorder(startButton);
        }

        private void ApplyHudStyling()
        {
            if (hudStyled)
            {
                return;
            }

            hudStyled = true;
            Color badgeFill = new Color(0.05f, 0.07f, 0.09f, 0.80f);
            Color badgeBorder = new Color(0.96f, 0.75f, 0.25f, 0.55f);

            ConfigureHudLabel(
                trashCounterText,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(32f, -32f),
                new Vector2(360f, 84f),
                TextAlignmentOptions.Center,
                badgeFill,
                badgeBorder);

            ConfigureHudLabel(
                timerText,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -32f),
                new Vector2(210f, 84f),
                TextAlignmentOptions.Center,
                badgeFill,
                badgeBorder);

            ConfigureHudLabel(
                healthText,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-32f, -32f),
                new Vector2(250f, 84f),
                TextAlignmentOptions.Center,
                badgeFill,
                badgeBorder);

            if (trashRadarArrow != null)
            {
                trashRadarArrow.anchorMin = new Vector2(0.5f, 1f);
                trashRadarArrow.anchorMax = new Vector2(0.5f, 1f);
                trashRadarArrow.pivot = new Vector2(0.5f, 0.5f);
                trashRadarArrow.anchoredPosition = new Vector2(0f, -185f);
                trashRadarArrow.sizeDelta = new Vector2(104f, 104f);

                Image radarImg = trashRadarArrow.GetComponent<Image>();
                if (radarImg != null)
                {
                    radarImg.color = new Color(0.25f, 1f, 0.45f, 1f);
                    EnsureUiOutline(trashRadarArrow.gameObject, new Color(0f, 0f, 0f, 0.9f), 3f);
                }
            }

            if (virtualJoystick != null)
            {
                Image joyBg = virtualJoystick.GetComponent<Image>();
                if (joyBg != null)
                {
                    joyBg.color = new Color(0.15f, 0.18f, 0.22f, 0.82f);
                    EnsureUiOutline(virtualJoystick.gameObject, new Color(0.96f, 0.75f, 0.25f, 0.55f), 2.5f);
                }
            }
        }

        private void ApplyEndStyling()
        {
            if (endStyled)
            {
                return;
            }

            endStyled = true;
            StyleTextOutline(endTitleText, 0.22f);
            StyleTextOutline(endSummaryText, 0.16f);
            StyleButtonBorder(replayButton);
            StyleButtonBorder(menuButton);
        }

        private static void ConfigureHudLabel(
            TextMeshProUGUI label,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            TextAlignmentOptions alignment,
            Color badgeFill,
            Color badgeBorder)
        {
            if (label == null)
            {
                return;
            }

            RectTransform rt = label.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            label.alignment = alignment;
            label.fontStyle |= FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            StyleTextOutline(label, 0.2f);

            if (rt.parent == null)
            {
                return;
            }

            string backdropName = $"{label.gameObject.name}_Backdrop";
            Transform existing = rt.parent.Find(backdropName);
            GameObject backdropGo = existing != null ? existing.gameObject : new GameObject(backdropName, typeof(RectTransform));
            if (existing == null)
            {
                backdropGo.transform.SetParent(rt.parent, false);
            }

            RectTransform bgRt = backdropGo.GetComponent<RectTransform>();
            bgRt.anchorMin = anchorMin;
            bgRt.anchorMax = anchorMax;
            bgRt.pivot = pivot;
            bgRt.anchoredPosition = anchoredPos;
            bgRt.sizeDelta = sizeDelta;

            Image bgImg = backdropGo.GetComponent<Image>();
            if (bgImg == null)
            {
                bgImg = backdropGo.AddComponent<Image>();
            }
            bgImg.color = badgeFill;
            bgImg.raycastTarget = false;

            EnsureUiOutline(backdropGo, badgeBorder, 2f);

            int labelIndex = rt.GetSiblingIndex();
            bgRt.SetSiblingIndex(labelIndex);
        }

        private static void StyleTextOutline(TextMeshProUGUI tmp, float width)
        {
            if (tmp == null || !tmp.gameObject.activeInHierarchy)
            {
                return;
            }

            tmp.outlineWidth = width;
            tmp.outlineColor = new Color32(8, 10, 14, 240);
        }

        private static void StyleButtonBorder(Button button)
        {
            if (button == null)
            {
                return;
            }

            EnsureUiOutline(button.gameObject, new Color(1f, 1f, 1f, 0.35f), 2.5f);
        }

        private static void EnsureUiOutline(GameObject target, Color color, float distance)
        {
            Outline outline = target.GetComponent<Outline>();
            if (outline == null)
            {
                outline = target.AddComponent<Outline>();
            }
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
        }
    }
}
