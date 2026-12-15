using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SubwayRunner
{
    public class RunnerUIManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject hudPanel;
        [SerializeField] private GameObject gameOverPanel;

        [Header("Menu UI")]
        [SerializeField] private TextMeshProUGUI menuTitleText;
        [SerializeField] private TextMeshProUGUI menuBestScoreText;
        [SerializeField] private Button playButton;

        [Header("HUD UI")]
        [SerializeField] private TextMeshProUGUI hudScoreText;
        [SerializeField] private TextMeshProUGUI hudCoinsText;

        [Header("Game Over UI")]
        [SerializeField] private TextMeshProUGUI gameOverScoreText;
        [SerializeField] private TextMeshProUGUI gameOverCoinsText;
        [SerializeField] private TextMeshProUGUI gameOverBestScoreText;
        [SerializeField] private Button retryButton;

        private void Awake()
        {
            if (menuTitleText != null)
            {
                menuTitleText.text = "SUBWAY RUNNER 3D";
            }

            if (playButton != null)
            {
                playButton.onClick.AddListener(HandleStartButtonClicked);
            }

            if (retryButton != null)
            {
                retryButton.onClick.AddListener(HandleStartButtonClicked);
            }
        }

        private void OnDestroy()
        {
            if (playButton != null)
            {
                playButton.onClick.RemoveListener(HandleStartButtonClicked);
            }

            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(HandleStartButtonClicked);
            }
        }

        public void ShowMenu(int bestScore)
        {
            SetPanelsActive(menu: true, hud: false, gameOver: false);

            if (menuTitleText != null)
            {
                menuTitleText.text = "SUBWAY RUNNER 3D";
            }

            if (menuBestScoreText != null)
            {
                menuBestScoreText.text = $"REKORD: {bestScore}";
            }
        }

        public void ShowHUD(int score, int coins)
        {
            SetPanelsActive(menu: false, hud: true, gameOver: false);
            UpdateHUD(score, coins);
        }

        public void UpdateHUD(int score, int coins)
        {
            if (hudScoreText != null)
            {
                hudScoreText.text = $"WYNIK: {score}";
            }

            if (hudCoinsText != null)
            {
                hudCoinsText.text = $"MONETY: {coins}";
            }
        }

        public void ShowGameOver(int score, int coins, int bestScore, bool isNewBest = false)
        {
            SetPanelsActive(menu: false, hud: false, gameOver: true);

            if (gameOverScoreText != null)
            {
                gameOverScoreText.text = $"WYNIK: {score}";
            }

            if (gameOverCoinsText != null)
            {
                gameOverCoinsText.text = $"MONETY: {coins}";
            }

            if (gameOverBestScoreText != null)
            {
                gameOverBestScoreText.text = isNewBest
                    ? $"NOWY REKORD: {bestScore}!"
                    : $"REKORD: {bestScore}";
            }
        }

        private void SetPanelsActive(bool menu, bool hud, bool gameOver)
        {
            if (menuPanel != null) menuPanel.SetActive(menu);
            if (hudPanel != null) hudPanel.SetActive(hud);
            if (gameOverPanel != null) gameOverPanel.SetActive(gameOver);
        }

        private void HandleStartButtonClicked()
        {
            if (RunnerGameManager.Instance != null)
            {
                RunnerGameManager.Instance.StartGame();
            }
        }
    }
}
