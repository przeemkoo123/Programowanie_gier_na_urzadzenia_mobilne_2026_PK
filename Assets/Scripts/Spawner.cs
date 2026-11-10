using System.Collections;
using UnityEngine;

namespace AppleCatch
{
    /// <summary>
    /// Odpowiada za losowe generowanie spadających jabłek oraz szyszek powyżej górnej krawędzi kamery.
    /// Dopasowuje współrzędne X do widoku kamery w orientacji portretowej (9:16).
    /// Działa wyłącznie w stanie GameManager.GameState.Playing.
    /// </summary>
    public class Spawner : MonoBehaviour
    {
        [Header("Prefabrykaty Obiektów")]
        [Tooltip("Prefab spadającego jabłka (punktowanego).")]
        [SerializeField] private FallingItem applePrefab;

        [Tooltip("Prefab spadającej szyszki (przeszkody).")]
        [SerializeField] private FallingItem pineconePrefab;

        [Header("Szansa i Częstotliwość Spawnu")]
        [Tooltip("Szansa procentowa (0-100%) na pojawienie się szyszki zamiast jabłka.")]
        [Range(0f, 100f)]
        [SerializeField] private float pineconeChancePercent = 25f;

        [Tooltip("Domyślny/bazowy interwał spawnu w sekundach (nadpisywany dynamicznie przez progresję GameManager).")]
        [SerializeField] private float spawnInterval = 1.3f;

        [Header("Granice Ekranu i Pozycja Spawnu")]
        [Tooltip("Czy automatycznie obliczać minX, maxX oraz pozycję Y na podstawie Camera.main?")]
        [SerializeField] private bool autoCalculateCameraBounds = true;

        [Tooltip("Margines boczny od lewej i prawej krawędzi ekranu (zapobiega pojawianiu się obiektów poza widokiem).")]
        [SerializeField] private float horizontalPadding = 0.6f;

        [Tooltip("Odległość powyżej górnej krawędzi ekranu, w której pojawiają się obiekty.")]
        [SerializeField] private float spawnYOffset = 1.2f;

        [Tooltip("Ręczna wartość minX (używana tylko gdy autoCalculateCameraBounds = false).")]
        [SerializeField] private float minX = -2.2f;

        [Tooltip("Ręczna wartość maxX (używana tylko gdy autoCalculateCameraBounds = false).")]
        [SerializeField] private float maxX = 2.2f;

        [Tooltip("Ręczna wartość Y spawnu (używana tylko gdy autoCalculateCameraBounds = false).")]
        [SerializeField] private float manualSpawnY = 6.0f;

        [Header("Hierarchia")]
        [Tooltip("Opcjonalny obiekt rodzic, do którego trafiają nowo utworzone obiekty (dla porządku w hierarchii).")]
        [SerializeField] private Transform itemsContainer;

        private Camera mainCamera;
        private Coroutine spawnCoroutine;

        public float SpawnInterval => spawnInterval;
        public float PineconeChancePercent => pineconeChancePercent;
        public float MinX => minX;
        public float MaxX => maxX;

        private void Awake()
        {
            mainCamera = Camera.main;

            if (itemsContainer == null)
            {
                // Tworzymy kontener pomocniczy, jeśli nie został przypisany w Inspektorze
                GameObject container = new GameObject("--- SpawnedItems ---");
                itemsContainer = container.transform;
            }
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;

                // Jeśli gra już trwa przy włączeniu komponentu, startujemy spawn
                if (GameManager.Instance.CurrentState == GameState.Playing)
                {
                    StartSpawning();
                }
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            }

            StopSpawning();
        }

        private void Start()
        {
            // Ponowne wyszukanie kamery, jeśli nie została znaleziona w Awake
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            // Subskrypcja awaryjna jeśli GameManager pojawił się po OnEnable
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
                GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;

                if (GameManager.Instance.CurrentState == GameState.Playing && spawnCoroutine == null)
                {
                    StartSpawning();
                }
            }
        }

        /// <summary>
        /// Reaguje na zmianę stanu gry w GameManagerze.
        /// </summary>
        private void HandleGameStateChanged(GameState newState)
        {
            if (newState == GameState.Playing)
            {
                StartSpawning();
            }
            else
            {
                StopSpawning();
            }
        }

        /// <summary>
        /// Rozpoczyna pętlę generowania obiektów.
        /// </summary>
        public void StartSpawning()
        {
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
            }

            spawnCoroutine = StartCoroutine(SpawnRoutine());
            Debug.Log("[Spawner] Uruchomiono cykl spawnowania.");
        }

        /// <summary>
        /// Zatrzymuje pętlę generowania obiektów.
        /// </summary>
        public void StopSpawning()
        {
            if (spawnCoroutine != null)
            {
                StopCoroutine(spawnCoroutine);
                spawnCoroutine = null;
                Debug.Log("[Spawner] Zatrzymano cykl spawnowania.");
            }
        }

        /// <summary>
        /// Pętla coroutine odpowiadająca za okresowe generowanie obiektów z uwzględnieniem progresji trudności.
        /// </summary>
        private IEnumerator SpawnRoutine()
        {
            // Krótkie opóźnienie początkowe po starcie gry
            yield return new WaitForSeconds(0.4f);

            while (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                SpawnItem();

                // Odczyt interwału z GameManagera (z uwzględnieniem progresji trudności) lub lokalnego pola
                float currentInterval = GameManager.Instance != null
                    ? GameManager.Instance.CurrentSpawnInterval
                    : spawnInterval;

                yield return new WaitForSeconds(Mathf.Max(0.1f, currentInterval));
            }

            spawnCoroutine = null;
        }

        /// <summary>
        /// Generuje pojedynczy obiekt (jabłko lub szyszkę) w losowym punkcie X powyżej kamery.
        /// </summary>
        private void SpawnItem()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                return;
            }

            // Losowanie typu obiektu
            float roll = Random.Range(0f, 100f);
            FallingItem prefabToSpawn = (roll < pineconeChancePercent) ? pineconePrefab : applePrefab;

            // Fallback: jeśli wylosowany prefab jest pusty, bierzemy drugi
            if (prefabToSpawn == null)
            {
                prefabToSpawn = (prefabToSpawn == pineconePrefab) ? applePrefab : pineconePrefab;
            }

            if (prefabToSpawn == null)
            {
                Debug.LogWarning("[Spawner] Brak przypisanych prefabów FallingItem w Inspektorze!");
                return;
            }

            // Obliczenie granic i pozycji spawnu
            GetSpawnBounds(out float calculatedMinX, out float calculatedMaxX, out float calculatedSpawnY);

            float randomX = Random.Range(calculatedMinX, calculatedMaxX);
            Vector3 spawnPosition = new Vector3(randomX, calculatedSpawnY, 0f);

            // Instancjonowanie
            FallingItem spawnedInstance = Instantiate(prefabToSpawn, spawnPosition, Quaternion.identity, itemsContainer);
            spawnedInstance.name = $"{prefabToSpawn.name}_{Time.frameCount}";
        }

        /// <summary>
        /// Oblicza poziome granice spawnu oraz wysokość Y na podstawie widoku kamery lub pól manualnych.
        /// </summary>
        public void GetSpawnBounds(out float outMinX, out float outMaxX, out float outSpawnY)
        {
            if (autoCalculateCameraBounds)
            {
                if (mainCamera == null)
                {
                    mainCamera = Camera.main;
                }

                if (mainCamera != null)
                {
                    float cameraZ = Mathf.Abs(mainCamera.transform.position.z);

                    // Współrzędne lewej i prawej krawędzi widoku kamery
                    Vector3 leftEdge = mainCamera.ViewportToWorldPoint(new Vector3(0f, 1f, cameraZ));
                    Vector3 rightEdge = mainCamera.ViewportToWorldPoint(new Vector3(1f, 1f, cameraZ));
                    Vector3 topEdge = mainCamera.ViewportToWorldPoint(new Vector3(0.5f, 1f, cameraZ));

                    outMinX = leftEdge.x + horizontalPadding;
                    outMaxX = rightEdge.x - horizontalPadding;
                    outSpawnY = topEdge.y + spawnYOffset;

                    // Zabezpieczenie przed zbyt dużym paddingiem na bardzo wąskich ekranach
                    if (outMinX >= outMaxX)
                    {
                        float midX = (leftEdge.x + rightEdge.x) * 0.5f;
                        outMinX = midX - 0.2f;
                        outMaxX = midX + 0.2f;
                    }
                    return;
                }
            }

            // Wartości ręczne
            outMinX = minX;
            outMaxX = maxX;
            outSpawnY = manualSpawnY;
        }

        /// <summary>
        /// Rysuje pomocnicze linie spawnu w oknie sceny (Scene View).
        /// </summary>
        private void OnDrawGizmosSelected()
        {
            GetSpawnBounds(out float gizmoMinX, out float gizmoMaxX, out float gizmoY);

            Gizmos.color = Color.green;
            Vector3 leftPoint = new Vector3(gizmoMinX, gizmoY, 0f);
            Vector3 rightPoint = new Vector3(gizmoMaxX, gizmoY, 0f);

            Gizmos.DrawLine(leftPoint, rightPoint);
            Gizmos.DrawWireSphere(leftPoint, 0.2f);
            Gizmos.DrawWireSphere(rightPoint, 0.2f);
        }
    }
}
