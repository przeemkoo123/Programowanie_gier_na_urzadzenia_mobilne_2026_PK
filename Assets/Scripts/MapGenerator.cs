using System.Collections.Generic;
using UnityEngine;

namespace PostApoRobot
{
    /// <summary>
    /// Generator mapy 2D Top-Down: układa bezszwową siatkę kafelków tła oraz losowo
    /// rozmieszcza przeszkody i śmieci z zachowaniem strefy bezpiecznej i minimalnych odstępów.
    /// </summary>
    public class MapGenerator : MonoBehaviour
    {
        private const string GroundContainerName = "GroundContainer";
        private const string SpawnedObjectsContainerName = "SpawnedObjectsContainer";
        private const string BackgroundSortingLayerName = "Background";
        private const string LastSpawnXKey = "PostApoRobot_LastSpawnX";
        private const string LastSpawnYKey = "PostApoRobot_LastSpawnY";
        private const string HasLastSpawnKey = "PostApoRobot_HasLastSpawn";
        private const int MaxPlayerSpawnAttempts = 30;

        [Header("Tło Mapy")]
        [Tooltip("Prefab pojedynczego kafelka tła (zawierający SpriteRenderer z bezszwową grafiką).")]
        [SerializeField] private GameObject groundPrefab = null;

        [Tooltip("Rozmiar całej mapy w jednostkach świata (np. 100 x 100 = od -50 do +50).")]
        [SerializeField] private Vector2 mapSize = new Vector2(100f, 100f);

        [Tooltip("Rozmiar pojedynczego kafelka tła w jednostkach świata.")]
        [SerializeField, Min(0.1f)] private float tileSize = 20f;

        [Header("Zasady Rozmieszczania")]
        [Tooltip("Promień bezpiecznej strefy wokół wylosowanego punktu startowego robota, wolny od przeszkód i śmieci.")]
        [SerializeField, Min(0f)] private float safeStartRadius = 5f;

        [Tooltip("Minimalny odstęp między dowolnymi dwoma obiektami na mapie.")]
        [SerializeField, Min(0f)] private float minDistanceBetweenObjects = 3f;

        [Tooltip("Margines od krawędzi mapy, wewnątrz którego mogą pojawiać się obiekty.")]
        [SerializeField, Min(0f)] private float edgeMargin = 2f;

        [Tooltip("Maksymalna liczba prób wylosowania poprawnej pozycji dla pojedynczego obiektu.")]
        [SerializeField, Min(1)] private int maxSpawnAttemptsPerObject = 50;

        [Header("Losowość i Spawn Robota")]
        [Tooltip("Czy losować nowe ziarno generatora przed każdą rundą i uruchomieniem gry.")]
        [SerializeField] private bool useRandomSeed = true;

        [Tooltip("Minimalny margines od krawędzi mapy przy losowaniu punktu startowego robota.")]
        [SerializeField, Min(0f)] private float playerSpawnEdgeMargin = 6f;

        [Tooltip("Minimalny dystans od poprzedniego punktu startowego robota (również między uruchomieniami gry).")]
        [SerializeField, Min(0f)] private float minDistanceFromPreviousSpawn = 15f;

        [Header("Śmieci do Zebrania")]
        [Tooltip("Tablica prefabów śmieci możliwych do wylosowania na mapie.")]
        [SerializeField] private GameObject[] trashPrefabs = System.Array.Empty<GameObject>();

        [Tooltip("Docelowa liczba śmieci do wygenerowania na mapie.")]
        [SerializeField, Min(0)] private int totalTrashToSpawn = 60;

        [Header("Przeszkody")]
        [Tooltip("Tablica prefabów przeszkód możliwych do wylosowania na mapie.")]
        [SerializeField] private GameObject[] obstaclePrefabs = System.Array.Empty<GameObject>();

        [Tooltip("Docelowa liczba przeszkód do wygenerowania na mapie.")]
        [SerializeField, Min(0)] private int totalObstaclesToSpawn = 80;

        [Header("Uruchamianie")]
        [Tooltip("Czy automatycznie wygenerować mapę przy starcie sceny.")]
        [SerializeField] private bool generateOnStart = true;

        public Vector2 PlayerSpawnPosition { get; private set; }

        private static int generationCounter;
        private Transform groundContainer;
        private Transform spawnedObjectsContainer;
        private bool hasLastPlayerSpawn;
        private Vector2 lastPlayerSpawn;

        private void Start()
        {
            if (generateOnStart)
            {
                GenerateMap();

                if (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Menu)
                {
                    RobotController robot = FindAnyObjectByType<RobotController>();
                    if (robot != null)
                    {
                        robot.ResetRobot(PlayerSpawnPosition);
                    }

                    CameraFollow camFollow = FindAnyObjectByType<CameraFollow>();
                    if (camFollow != null)
                    {
                        camFollow.SnapToTarget();
                    }
                }
            }
        }

        /// <summary>
        /// Czyści poprzednią mapę, losuje nową pozycję startową robota,
        /// buduje siatkę bezszwowego tła oraz losuje przeszkody i śmieci.
        /// Zwraca dokładną liczbę utworzonych obiektów śmieci w tej rundzie.
        /// </summary>
        public int GenerateMap()
        {
            if (useRandomSeed)
            {
                InitializeRandomSeed();
            }

            EnsureContainers();
            ClearContainer(groundContainer);
            ClearContainer(spawnedObjectsContainer);

            BuildGroundGrid();

            PlayerSpawnPosition = PickRandomPlayerSpawn();

            List<Vector2> placedPositions = new List<Vector2>(totalObstaclesToSpawn + totalTrashToSpawn);

            SpawnRandomObjects(
                obstaclePrefabs,
                totalObstaclesToSpawn,
                randomZRotation: true,
                PlayerSpawnPosition,
                placedPositions,
                spawnedObjectsContainer);

            int spawnedTrashCount = SpawnRandomObjects(
                trashPrefabs,
                totalTrashToSpawn,
                randomZRotation: false,
                PlayerSpawnPosition,
                placedPositions,
                spawnedObjectsContainer);

            return spawnedTrashCount;
        }

        private static void InitializeRandomSeed()
        {
            int seed = unchecked(System.Environment.TickCount ^ System.Guid.NewGuid().GetHashCode() ^ (++generationCounter * 7919));
            Random.InitState(seed);
        }

        private Vector2 PickRandomPlayerSpawn()
        {
            if (Application.isPlaying && !hasLastPlayerSpawn && PlayerPrefs.GetInt(HasLastSpawnKey, 0) == 1)
            {
                lastPlayerSpawn = new Vector2(
                    PlayerPrefs.GetFloat(LastSpawnXKey, 0f),
                    PlayerPrefs.GetFloat(LastSpawnYKey, 0f));
                hasLastPlayerSpawn = true;
            }

            float margin = Mathf.Max(edgeMargin, playerSpawnEdgeMargin);
            float halfWidth = Mathf.Max(0f, mapSize.x * 0.5f - margin);
            float halfHeight = Mathf.Max(0f, mapSize.y * 0.5f - margin);
            float minPrevSqr = minDistanceFromPreviousSpawn * minDistanceFromPreviousSpawn;

            Vector2 chosen = Vector2.zero;
            Vector2 bestCandidate = Vector2.zero;
            float bestSqrDist = -1f;

            for (int attempt = 0; attempt < MaxPlayerSpawnAttempts; attempt++)
            {
                Vector2 candidate = new Vector2(
                    Random.Range(-halfWidth, halfWidth),
                    Random.Range(-halfHeight, halfHeight));

                if (!hasLastPlayerSpawn)
                {
                    chosen = candidate;
                    break;
                }

                float sqrDist = (candidate - lastPlayerSpawn).sqrMagnitude;
                if (sqrDist > bestSqrDist)
                {
                    bestSqrDist = sqrDist;
                    bestCandidate = candidate;
                }

                if (sqrDist >= minPrevSqr)
                {
                    chosen = candidate;
                    break;
                }

                if (attempt == MaxPlayerSpawnAttempts - 1)
                {
                    chosen = bestCandidate;
                }
            }

            hasLastPlayerSpawn = true;
            lastPlayerSpawn = chosen;

            if (Application.isPlaying)
            {
                PlayerPrefs.SetFloat(LastSpawnXKey, chosen.x);
                PlayerPrefs.SetFloat(LastSpawnYKey, chosen.y);
                PlayerPrefs.SetInt(HasLastSpawnKey, 1);
                PlayerPrefs.Save();
            }

            return chosen;
        }

        private void EnsureContainers()
        {
            groundContainer = GetOrCreateContainer(groundContainer, GroundContainerName);
            spawnedObjectsContainer = GetOrCreateContainer(spawnedObjectsContainer, SpawnedObjectsContainerName);
        }

        private Transform GetOrCreateContainer(Transform cached, string containerName)
        {
            if (cached != null)
            {
                return cached;
            }

            Transform existing = transform.Find(containerName);
            if (existing != null)
            {
                return existing;
            }

            GameObject containerObject = new GameObject(containerName);
            containerObject.transform.SetParent(transform, false);
            return containerObject.transform;
        }

        private static void ClearContainer(Transform container)
        {
            if (container == null)
            {
                return;
            }

            for (int i = container.childCount - 1; i >= 0; i--)
            {
                GameObject child = container.GetChild(i).gameObject;
                // Odpięcie przed Destroy gwarantuje, że childCount od razu spada do 0 w tej samej klatce.
                child.transform.SetParent(null);
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    DestroyImmediate(child);
                    continue;
                }
#endif
                Destroy(child);
            }
        }

        private void BuildGroundGrid()
        {
            if (groundPrefab == null)
            {
                Debug.LogWarning("[MapGenerator] Brak przypisanego groundPrefab. Pomijanie generowania tła.", this);
                return;
            }

            float safeTileSize = Mathf.Max(0.1f, tileSize);
            int columns = Mathf.Max(1, Mathf.CeilToInt(mapSize.x / safeTileSize));
            int rows = Mathf.Max(1, Mathf.CeilToInt(mapSize.y / safeTileSize));

            float startX = -((columns - 1) * safeTileSize) * 0.5f;
            float startY = -((rows - 1) * safeTileSize) * 0.5f;

            for (int row = 0; row < rows; row++)
            {
                float posY = startY + row * safeTileSize;
                for (int col = 0; col < columns; col++)
                {
                    float posX = startX + col * safeTileSize;
                    Vector3 tilePosition = new Vector3(posX, posY, 0f);

                    GameObject tile = Instantiate(groundPrefab, tilePosition, Quaternion.identity, groundContainer);
                    tile.name = $"GroundTile_{col}_{row}";
                    ConfigureGroundSorting(tile);
                }
            }
        }

        private static void ConfigureGroundSorting(GameObject tile)
        {
            SpriteRenderer[] renderers = tile.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sortingLayerName = BackgroundSortingLayerName;
                renderers[i].sortingOrder = 0;
            }
        }

        private int SpawnRandomObjects(
            GameObject[] prefabs,
            int targetCount,
            bool randomZRotation,
            Vector2 safeCenter,
            List<Vector2> placedPositions,
            Transform parent)
        {
            if (targetCount <= 0)
            {
                return 0;
            }

            List<GameObject> validPrefabs = CollectValidPrefabs(prefabs);
            if (validPrefabs.Count == 0)
            {
                return 0;
            }

            float spawnHalfWidth = Mathf.Max(0f, mapSize.x * 0.5f - edgeMargin);
            float spawnHalfHeight = Mathf.Max(0f, mapSize.y * 0.5f - edgeMargin);
            float safeStartSqr = safeStartRadius * safeStartRadius;
            float minDistSqr = minDistanceBetweenObjects * minDistanceBetweenObjects;

            int spawnedCount = 0;
            for (int i = 0; i < targetCount; i++)
            {
                if (!TryFindValidPosition(
                        spawnHalfWidth,
                        spawnHalfHeight,
                        safeCenter,
                        safeStartSqr,
                        minDistSqr,
                        placedPositions,
                        out Vector2 spawnPosition))
                {
                    continue;
                }

                GameObject prefab = validPrefabs[Random.Range(0, validPrefabs.Count)];
                Quaternion rotation = randomZRotation
                    ? Quaternion.Euler(0f, 0f, Random.Range(0f, 360f))
                    : Quaternion.identity;

                Instantiate(prefab, new Vector3(spawnPosition.x, spawnPosition.y, 0f), rotation, parent);
                placedPositions.Add(spawnPosition);
                spawnedCount++;
            }

            return spawnedCount;
        }

        private bool TryFindValidPosition(
            float halfWidth,
            float halfHeight,
            Vector2 safeCenter,
            float safeStartSqr,
            float minDistSqr,
            List<Vector2> placedPositions,
            out Vector2 validPosition)
        {
            for (int attempt = 0; attempt < maxSpawnAttemptsPerObject; attempt++)
            {
                Vector2 candidate = new Vector2(
                    Random.Range(-halfWidth, halfWidth),
                    Random.Range(-halfHeight, halfHeight));

                if ((candidate - safeCenter).sqrMagnitude < safeStartSqr)
                {
                    continue;
                }

                if (IsTooCloseToExisting(candidate, minDistSqr, placedPositions))
                {
                    continue;
                }

                validPosition = candidate;
                return true;
            }

            validPosition = Vector2.zero;
            return false;
        }

        private static bool IsTooCloseToExisting(Vector2 candidate, float minDistSqr, List<Vector2> placedPositions)
        {
            for (int i = 0; i < placedPositions.Count; i++)
            {
                if ((candidate - placedPositions[i]).sqrMagnitude < minDistSqr)
                {
                    return true;
                }
            }

            return false;
        }

        private static List<GameObject> CollectValidPrefabs(GameObject[] prefabs)
        {
            List<GameObject> valid = new List<GameObject>();
            if (prefabs == null)
            {
                return valid;
            }

            for (int i = 0; i < prefabs.Length; i++)
            {
                if (prefabs[i] != null)
                {
                    valid.Add(prefabs[i]);
                }
            }

            return valid;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.75f, 0.2f, 0.85f);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(mapSize.x, mapSize.y, 0f));

            float innerWidth = Mathf.Max(0f, mapSize.x - edgeMargin * 2f);
            float innerHeight = Mathf.Max(0f, mapSize.y - edgeMargin * 2f);
            Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(innerWidth, innerHeight, 0f));

            Gizmos.color = new Color(0.2f, 0.9f, 0.4f, 0.85f);
            Vector3 safeCenter = Application.isPlaying ? (Vector3)PlayerSpawnPosition : Vector3.zero;
            Gizmos.DrawWireSphere(safeCenter, safeStartRadius);
        }
    }
}
