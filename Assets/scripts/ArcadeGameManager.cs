using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ArcadeGameManager : MonoBehaviour
{
    [SerializeField] private Collider platformCollider;
    [SerializeField] private PhysicsMaterial targetPhysicsMaterial;
    [SerializeField, Min(10)] private int roundLengthSeconds = 60;
    [SerializeField, Min(0.2f)] private float spawnInterval = 1.4f;
    [SerializeField, Min(1)] private int startingTargets = 4;
    [SerializeField, Min(1)] private int maximumTargets = 12;

    private static readonly Color[] TargetColors =
    {
        new Color(1f, 0.28f, 0.22f),
        new Color(1f, 0.72f, 0.18f),
        new Color(0.28f, 0.9f, 0.62f),
        new Color(0.34f, 0.68f, 1f),
        new Color(0.82f, 0.4f, 1f)
    };

    private readonly HashSet<Playerball> activeTargets = new HashSet<Playerball>();
    private readonly List<Playerball> targetBuffer = new List<Playerball>();
    private bool gameActive;
    private bool gameFinished;
    private int score;
    private float timeRemaining;
    private float timeUntilSpawn;
    private int highScore;
    private float nextShotTime;
    private GUIStyle titleStyle;
    private GUIStyle labelStyle;
    private GUIStyle buttonStyle;
    private GUIStyle messageStyle;

    private const string HighScoreKey = "ArcadeGame.HighScore";

    private void Awake()
    {
        if (platformCollider == null)
        {
            GameObject platform = GameObject.Find("Plane");
            if (platform != null)
            {
                platformCollider = platform.GetComponent<Collider>();
            }
        }

        if (platformCollider == null)
        {
            Debug.LogError("ArcadeGameManager requires a platform Collider.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        highScore = PlayerPrefs.GetInt(HighScoreKey, 0);
    }

    private void Update()
    {
        if (!gameActive)
        {
            return;
        }

        timeRemaining -= Time.deltaTime;
        if (timeRemaining <= 0f)
        {
            FinishGame();
            return;
        }

        timeUntilSpawn -= Time.deltaTime;
        if (timeUntilSpawn <= 0f && activeTargets.Count < maximumTargets)
        {
            SpawnTarget();
            timeUntilSpawn = spawnInterval;
        }

        HandleShooting();
    }

    public void RegisterHit(Playerball target, int points)
    {
        if (!gameActive || !activeTargets.Remove(target))
        {
            return;
        }

        score += points;
    }

    private void HandleShooting()
    {
        Vector2 pointerPosition;

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pointerPosition = Mouse.current.position.ReadValue();
        }
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pointerPosition = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        else
        {
            return;
        }

        if (Time.time < nextShotTime || pointerPosition.y > Screen.height - 110f)
        {
            return;
        }

        nextShotTime = Time.time + 0.2f;
        Camera gameCamera = Camera.main;
        if (gameCamera == null)
        {
            Debug.LogError("ArcadeGameManager could not find the Main Camera.", this);
            return;
        }

        Ray ray = gameCamera.ScreenPointToRay(pointerPosition);
        RaycastHit[] hits = Physics.RaycastAll(ray, 200f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));

        foreach (RaycastHit hit in hits)
        {
            Playerball target = hit.collider.GetComponentInParent<Playerball>();
            if (target != null)
            {
                target.TryHit();
                return;
            }
        }
    }

    private void StartGame()
    {
        Playerball[] existingTargets = FindObjectsByType<Playerball>();
        foreach (Playerball target in existingTargets)
        {
            Destroy(target.gameObject);
        }

        activeTargets.Clear();
        score = 0;
        timeRemaining = roundLengthSeconds;
        timeUntilSpawn = 0f;
        gameFinished = false;
        gameActive = true;

        for (int i = 0; i < startingTargets; i++)
        {
            SpawnTarget();
        }

        timeUntilSpawn = spawnInterval;
    }

    private void SpawnTarget()
    {
        Bounds bounds = platformCollider.bounds;
        float size = Random.Range(0.65f, 1.35f);
        float margin = size * 0.6f + 0.3f;
        float minX = bounds.min.x + margin;
        float maxX = bounds.max.x - margin;
        float minZ = bounds.min.z + margin;
        float maxZ = bounds.max.z - margin;

        GameObject targetObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        targetObject.name = "Falling Target";
        targetObject.transform.position = new Vector3(
            Random.Range(minX, maxX),
            bounds.max.y + Random.Range(5f, 8f),
            Random.Range(minZ, maxZ));
        targetObject.transform.localScale = Vector3.one * size;

        Rigidbody body = targetObject.AddComponent<Rigidbody>();
        body.mass = size;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        Playerball target = targetObject.AddComponent<Playerball>();
        int points = size < 0.85f ? 3 : size < 1.1f ? 2 : 1;
        target.Initialize(this, targetPhysicsMaterial, TargetColors[Random.Range(0, TargetColors.Length)], points);
        target.BeginFalling(new Vector3(Random.Range(-2f, 2f), Random.Range(-1f, 0f), Random.Range(-2f, 2f)));
        activeTargets.Add(target);
    }

    private void FinishGame()
    {
        gameActive = false;
        gameFinished = true;
        timeRemaining = 0f;

        targetBuffer.Clear();
        targetBuffer.AddRange(activeTargets);
        foreach (Playerball target in targetBuffer)
        {
            if (target != null)
            {
                target.Freeze();
            }
        }

        if (score > highScore)
        {
            highScore = score;
            PlayerPrefs.SetInt(HighScoreKey, highScore);
            PlayerPrefs.Save();
        }
    }

    private void OnGUI()
    {
        EnsureStyles();

        if (gameActive)
        {
            DrawHud();
            return;
        }

        float panelWidth = Mathf.Min(520f, Screen.width - 32f);
        float panelHeight = Mathf.Min(350f, Screen.height - 24f);
        Rect panel = new Rect(
            (Screen.width - panelWidth) * 0.5f,
            (Screen.height - panelHeight) * 0.5f,
            panelWidth,
            panelHeight);

        GUI.Box(panel, GUIContent.none);
        GUI.Label(new Rect(panel.x + 16f, panel.y + 24f, panel.width - 32f, 60f), "BALL BLASTER", titleStyle);

        string description = gameFinished
            ? $"Czas minął! Wynik: {score} pkt"
            : $"Zestrzel jak najwięcej spadających piłek w ciągu {roundLengthSeconds} sekund.";
        GUI.Label(new Rect(panel.x + 24f, panel.y + 100f, panel.width - 48f, 55f), description, messageStyle);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 166f, panel.width - 48f, 35f), $"Rekord: {highScore} pkt", labelStyle);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 202f, panel.width - 48f, 48f), "Dotknij lub kliknij piłkę, aby ją zestrzelić.\nMałe piłki dają więcej punktów.", messageStyle);

        string buttonText = gameFinished ? "ZAGRAJ PONOWNIE" : "START";
        if (GUI.Button(new Rect(panel.x + 48f, panel.y + panel.height - 76f, panel.width - 96f, 52f), buttonText, buttonStyle))
        {
            StartGame();
        }
    }

    private void DrawHud()
    {
        GUI.Box(new Rect(12f, 12f, 300f, 94f), GUIContent.none);
        GUI.Label(new Rect(26f, 20f, 270f, 34f), $"WYNIK  {score} pkt", labelStyle);
        GUI.Label(new Rect(26f, 54f, 270f, 30f), $"CZAS  {Mathf.CeilToInt(timeRemaining)} s     REKORD  {highScore}", messageStyle);
    }

    private void EnsureStyles()
    {
        if (titleStyle != null)
        {
            return;
        }

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.width / 24, 24, 42),
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };
        labelStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.width / 40, 20, 30),
            fontStyle = FontStyle.Bold,
            normal = { textColor = Color.white }
        };
        messageStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Clamp(Screen.width / 65, 14, 21),
            wordWrap = true,
            normal = { textColor = new Color(0.86f, 0.92f, 1f) }
        };
        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = Mathf.Clamp(Screen.width / 45, 18, 28),
            fontStyle = FontStyle.Bold
        };
    }
}
