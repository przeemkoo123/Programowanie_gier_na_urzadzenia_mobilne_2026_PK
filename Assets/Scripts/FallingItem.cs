using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace AppleCatch
{
    /// <summary>
    /// Typ spadającego przedmiotu.
    /// </summary>
    public enum ItemType
    {
        Apple,      // Jabłko: kliknięcie daje punkt; minięcie dołu zabiera życie
        Pinecone    // Szyszka: kliknięcie zabiera życie/punkty; minięcie dołu bez konsekwencji
    }

    /// <summary>
    /// Tryb poruszania się spadającego obiektu.
    /// </summary>
    public enum MovementMode
    {
        TransformTranslate,
        Rigidbody2D
    }

    /// <summary>
    /// Komponent spadających elementów (jabłka, szyszki).
    /// Obsługuje ruch w dół, interakcję przez kliknięcie/tapnięcie oraz reakcję na wypadnięcie poza dolną krawędź ekranu.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class FallingItem : MonoBehaviour, IPointerDownHandler
    {
        [Header("Konfiguracja Przedmiotu")]
        [Tooltip("Typ przedmiotu: Jabłko (punktowane) lub Szyszka (przeszkoda).")]
        [SerializeField] private ItemType itemType = ItemType.Apple;

        [Tooltip("Tryb fizyki/ruchu w dół.")]
        [SerializeField] private MovementMode movementMode = MovementMode.TransformTranslate;

        [Tooltip("Mnożnik prędkości spadania dla tego konkretnego prefabu.")]
        [SerializeField] private float speedMultiplier = 1.0f;

        [Tooltip("Prędkość rotacji w stopniach na sekundę (dodaje naturalności spadaniu).")]
        [SerializeField] private float rotationSpeed = 25f;

        [Header("Wartości Punktów i Kar")]
        [Tooltip("Liczba punktów dodawana po kliknięciu (np. dla jabłka).")]
        [SerializeField] private int scoreGain = 1;

        [Tooltip("Liczba żyć odejmowana po kliknięciu (kara za kliknięcie przeszkody).")]
        [SerializeField] private int lifeLossOnHit = 1;

        [Tooltip("Opcjonalna liczba punktów odejmowana po kliknięciu szyszki.")]
        [SerializeField] private int scoreLossOnHit = 0;

        [Header("Granice Ekranu")]
        [Tooltip("Margines poniżej dolnej krawędzi ekranu, po osiągnięciu którego obiekt znika.")]
        [SerializeField] private float bottomDespawnOffset = 1.2f;

        [Header("Efekty Wizualne i Dźwiękowe")]
        [Tooltip("Czas trwania animacji znikania po kliknięciu.")]
        [SerializeField] private float disappearDuration = 0.15f;

        [Tooltip("Maksymalne powiększenie podczas 'tapnięcia' przed zniknięciem.")]
        [SerializeField] private float punchScaleFactor = 1.25f;

        [Tooltip("Opcjonalny prefab efektu cząsteczkowego (VFX) tworzony w miejscu kliknięcia.")]
        [SerializeField] private GameObject clickParticlePrefab;

        [Tooltip("Opcjonalny dźwięk odtwarzany po kliknięciu.")]
        [SerializeField] private AudioClip clickAudioClip;

        // Śledzenie wszystkich aktywnych obiektów w grze
        private static readonly HashSet<FallingItem> activeItems = new HashSet<FallingItem>();
        public static IReadOnlyCollection<FallingItem> ActiveItems => activeItems;

        private CircleCollider2D circleCollider;
        private Rigidbody2D rb2d;
        private SpriteRenderer spriteRenderer;
        private Camera targetCamera;
        private bool isInteracted;
        private bool isDisappearing;
        private Vector3 initialScale;
        private float randomRotationDir;

        public ItemType Type => itemType;

        private void Awake()
        {
            circleCollider = GetComponent<CircleCollider2D>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            rb2d = GetComponent<Rigidbody2D>();

            initialScale = transform.localScale;
            randomRotationDir = Random.value > 0.5f ? 1f : -1f;

            // Konfiguracja Rigidbody2D jeśli wybrany tryb fizyczny
            if (movementMode == MovementMode.Rigidbody2D && rb2d != null)
            {
                rb2d.bodyType = RigidbodyType2D.Kinematic;
                rb2d.gravityScale = 0f;
            }
        }

        private void OnEnable()
        {
            activeItems.Add(this);
            isInteracted = false;
            isDisappearing = false;
            transform.localScale = initialScale;

            if (circleCollider != null)
            {
                circleCollider.enabled = true;
            }
        }

        private void OnDisable()
        {
            activeItems.Remove(this);
        }

        private void Start()
        {
            targetCamera = Camera.main;
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.IsPaused)
            {
                return;
            }

            if (isDisappearing)
            {
                return;
            }

            // Ruch spadający
            UpdateMovement();

            // Delikatna rotacja wizualna
            if (Mathf.Abs(rotationSpeed) > 0.01f)
            {
                transform.Rotate(0f, 0f, rotationSpeed * randomRotationDir * Time.deltaTime);
            }

            // Weryfikacja dolnej krawędzi ekranu
            CheckBottomBoundary();
        }

        /// <summary>
        /// Obsługa ruchu w zależności od wybranego trybu.
        /// </summary>
        private void UpdateMovement()
        {
            float speed = (GameManager.Instance != null ? GameManager.Instance.CurrentFallSpeed : 4.0f) * speedMultiplier;

            if (movementMode == MovementMode.TransformTranslate)
            {
                transform.Translate(Vector3.down * (speed * Time.deltaTime), Space.World);
            }
            else if (movementMode == MovementMode.Rigidbody2D && rb2d != null)
            {
                #if UNITY_6000_0_OR_NEWER
                rb2d.linearVelocity = Vector2.down * speed;
                #else
                rb2d.velocity = Vector2.down * speed;
                #endif
            }
        }

        /// <summary>
        /// Sprawdza, czy obiekt przekroczył dolną granicę ekranu kamery.
        /// </summary>
        private void CheckBottomBoundary()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null)
                {
                    // Fallback jeśli brak kamery
                    if (transform.position.y < -6f)
                    {
                        HandleScreenExit();
                    }
                    return;
                }
            }

            float bottomWorldY = targetCamera.ViewportToWorldPoint(new Vector3(0.5f, 0f, 0f)).y - bottomDespawnOffset;

            if (transform.position.y < bottomWorldY)
            {
                HandleScreenExit();
            }
        }

        /// <summary>
        /// Obsługa minięcia dolnej granicy ekranu bez kliknięcia przez gracza.
        /// </summary>
        private void HandleScreenExit()
        {
            if (isInteracted || isDisappearing)
            {
                return;
            }

            isInteracted = true;

            // Tylko gdy gra jest w toku, naliczamy konsekwencje
            if (GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.Playing)
            {
                if (itemType == ItemType.Apple)
                {
                    // Jabłko spadło na ziemię: mikro-feedback i utrata życia
                    SoundManager.Instance?.PlayMissSound();
                    JuiceEffects.Instance?.TriggerCameraShake(0.18f, 0.22f);
                    GameManager.Instance.LoseLife(1);
                    Debug.Log("[FallingItem] Jabłko spadło na ziemię! Utrata 1 życia.");
                }
                else if (itemType == ItemType.Pinecone)
                {
                    // Szyszka minęła dolną krawędź bez konsekwencji
                    Debug.Log("[FallingItem] Szyszka bezpiecznie opuściła ekran.");
                }
            }

            Destroy(gameObject);
        }

        /// <summary>
        /// Obsługa zdarzenia IPointerDownHandler (używana przez EventSystem i Physics2DRaycaster).
        /// </summary>
        public void OnPointerDown(PointerEventData eventData)
        {
            Interact();
        }

        /// <summary>
        /// Obsługa zdarzenia OnMouseDown (używana przez silnik fizyki 2D).
        /// </summary>
        private void OnMouseDown()
        {
            Interact();
        }

        /// <summary>
        /// Główna metoda interakcji po kliknięciu/tapnięciu w obiekt.
        /// Może być wywoływana zarówno przez zdarzenia Unity, jak i zewnętrzne skrypty raycastingu.
        /// </summary>
        public void Interact()
        {
            if (isInteracted || isDisappearing)
            {
                return;
            }

            // Ignoruj kliknięcia poza stanem Playing lub podczas pauzy
            if (GameManager.Instance != null && (GameManager.Instance.CurrentState != GameState.Playing || GameManager.Instance.IsPaused))
            {
                return;
            }

            isInteracted = true;

            // Natychmiast wyłącz collider, by zapobiec wielokrotnemu kliknięciu
            if (circleCollider != null)
            {
                circleCollider.enabled = false;
            }

            // Zatrzymaj Rigidbody2D jeśli używane
            if (rb2d != null)
            {
                #if UNITY_6000_0_OR_NEWER
                rb2d.linearVelocity = Vector2.zero;
                #else
                rb2d.velocity = Vector2.zero;
                #endif
            }

            // Rozpatrzenie efektu kliknięcia wg typu obiektu
            ApplyItemEffects();

            // Efekty audiowizualne
            SpawnFeedbackEffects();

            // Uruchomienie animacji zniknięcia (przez JuiceEffects lub lokalną coroutine)
            if (JuiceEffects.Instance != null)
            {
                isDisappearing = true;
                JuiceEffects.Instance.PlayPopEffect(transform, punchScaleFactor, disappearDuration, () =>
                {
                    if (this != null && gameObject != null)
                    {
                        Destroy(gameObject);
                    }
                });
            }
            else
            {
                StartCoroutine(PopAndDisappearRoutine());
            }
        }

        /// <summary>
        /// Aplikuje punkty lub kary w zależności od typu przedmiotu.
        /// </summary>
        private void ApplyItemEffects()
        {
            if (GameManager.Instance == null)
            {
                return;
            }

            switch (itemType)
            {
                case ItemType.Apple:
                    SoundManager.Instance?.PlayAppleClickSound();
                    GameManager.Instance.AddScore(scoreGain);
                    break;

                case ItemType.Pinecone:
                    SoundManager.Instance?.PlayPineconeErrorSound();
                    JuiceEffects.Instance?.TriggerCameraShake(0.25f, 0.35f);

                    if (lifeLossOnHit > 0)
                    {
                        GameManager.Instance.LoseLife(lifeLossOnHit);
                    }
                    if (scoreLossOnHit > 0)
                    {
                        GameManager.Instance.AddScore(-scoreLossOnHit);
                    }
                    break;
            }
        }

        /// <summary>
        /// Odtwarza opcjonalne efekty cząsteczkowe i dźwiękowe.
        /// </summary>
        private void SpawnFeedbackEffects()
        {
            if (clickParticlePrefab != null)
            {
                Instantiate(clickParticlePrefab, transform.position, Quaternion.identity);
            }

            if (clickAudioClip != null)
            {
                AudioSource.PlayClipAtPoint(clickAudioClip, transform.position);
            }
        }

        /// <summary>
        /// Prosta, zoptymalizowana animacja 'pop & shrink' (lekkie powiększenie i szybkie skurczenie do zera z zanikaniem).
        /// </summary>
        private IEnumerator PopAndDisappearRoutine()
        {
            isDisappearing = true;
            float elapsed = 0f;
            Vector3 startScale = transform.localScale;
            Vector3 punchScale = startScale * punchScaleFactor;
            Color initialColor = spriteRenderer != null ? spriteRenderer.color : Color.white;

            // Faza 1: Szybki punch (powiększenie) - 30% czasu
            float punchDuration = disappearDuration * 0.3f;
            while (elapsed < punchDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / punchDuration);
                transform.localScale = Vector3.Lerp(startScale, punchScale, t);
                yield return null;
            }

            // Faza 2: Skurczenie do zera i zanik przezroczystości - 70% czasu
            elapsed = 0f;
            float shrinkDuration = Mathf.Max(0.01f, disappearDuration - punchDuration);
            while (elapsed < shrinkDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / shrinkDuration);

                transform.localScale = Vector3.Lerp(punchScale, Vector3.zero, t);

                if (spriteRenderer != null)
                {
                    Color c = initialColor;
                    c.a = Mathf.Lerp(initialColor.a, 0f, t);
                    spriteRenderer.color = c;
                }

                yield return null;
            }

            Destroy(gameObject);
        }

        /// <summary>
        /// Niszczy natychmiast wszystkie aktualnie aktywne spadające przedmioty na scenie (np. przy restarcie gry).
        /// </summary>
        public static void DestroyAllActive()
        {
            var itemsList = new List<FallingItem>(activeItems);
            foreach (var item in itemsList)
            {
                if (item != null && item.gameObject != null)
                {
                    Destroy(item.gameObject);
                }
            }
            activeItems.Clear();
        }
    }
}
