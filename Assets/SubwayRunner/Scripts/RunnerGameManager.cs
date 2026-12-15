using UnityEngine;

namespace SubwayRunner
{
    public enum RunnerState
    {
        Menu,
        Playing,
        GameOver
    }

    public class RunnerGameManager : MonoBehaviour
    {
        private const string BestScoreKey = "SubwayRunner_BestScore";

        public static RunnerGameManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private RunnerPlayerController player;
        [SerializeField] private TrackGenerator trackGenerator;
        [SerializeField] private RunnerUIManager uiManager;

        [Header("Scoring")]
        [SerializeField] private float scoreMultiplier = 1f;
        [SerializeField] private int coinBonusPoints = 10;

        public RunnerState CurrentState { get; private set; } = RunnerState.Menu;
        public int Score { get; private set; }
        public int Coins { get; private set; }
        public int BestScore { get; private set; }

        private int bonusScore;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (player == null)
            {
                player = FindFirstObjectByType<RunnerPlayerController>();
            }

            if (trackGenerator == null)
            {
                trackGenerator = FindFirstObjectByType<TrackGenerator>();
            }

            if (uiManager == null)
            {
                uiManager = FindFirstObjectByType<RunnerUIManager>();
            }
        }

        private void Start()
        {
            BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
            CurrentState = RunnerState.Menu;

            if (player != null)
            {
                player.enabled = false;
            }

            if (uiManager != null)
            {
                uiManager.ShowMenu(BestScore);
            }
        }

        private void Update()
        {
            if (CurrentState != RunnerState.Playing || player == null) return;

            int newScore = CalculateTotalScore();
            if (newScore != Score)
            {
                Score = newScore;
                if (uiManager != null)
                {
                    uiManager.UpdateHUD(Score, Coins);
                }
            }
        }

        public void StartGame()
        {
            Score = 0;
            Coins = 0;
            bonusScore = 0;

            if (trackGenerator != null)
            {
                trackGenerator.ResetTrack();
            }

            if (player != null)
            {
                player.ResetPlayer();
                player.enabled = true;
            }

            CurrentState = RunnerState.Playing;

            if (uiManager != null)
            {
                uiManager.ShowHUD(Score, Coins);
            }
        }

        public void GameOver()
        {
            if (CurrentState != RunnerState.Playing) return;

            CurrentState = RunnerState.GameOver;

            if (player != null)
            {
                player.enabled = false;
            }

            bool isNewBest = false;
            if (Score > BestScore)
            {
                BestScore = Score;
                PlayerPrefs.SetInt(BestScoreKey, BestScore);
                PlayerPrefs.Save();
                isNewBest = true;
            }

            if (uiManager != null)
            {
                uiManager.ShowGameOver(Score, Coins, BestScore, isNewBest);
            }
        }

        public void AddCoin()
        {
            if (CurrentState != RunnerState.Playing) return;

            Coins++;
            bonusScore += coinBonusPoints;
            Score = CalculateTotalScore();

            if (uiManager != null)
            {
                uiManager.UpdateHUD(Score, Coins);
            }
        }

        private int CalculateTotalScore()
        {
            float distanceZ = player != null ? Mathf.Max(0f, player.transform.position.z) : 0f;
            int distanceScore = Mathf.FloorToInt(distanceZ * scoreMultiplier);
            return distanceScore + bonusScore;
        }
    }
}
