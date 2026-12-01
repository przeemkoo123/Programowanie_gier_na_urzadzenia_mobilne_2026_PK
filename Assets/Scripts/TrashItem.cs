using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PostApoRobot
{
    /// <summary>
    /// Obiekt śmiecia do zebrania przez robota.
    /// Posiada Trigger Collider2D; po wejściu robota wywołuje GameManager.Instance.CollectTrash(),
    /// odtwarza krótki efekt skali i niszczy obiekt.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class TrashItem : MonoBehaviour
    {
        private static readonly HashSet<TrashItem> activeItems = new HashSet<TrashItem>();

        /// <summary>
        /// Kolekcja wszystkich aktywnych (jeszcze nie zebranych) śmieci na scenie.
        /// </summary>
        public static IReadOnlyCollection<TrashItem> ActiveItems => activeItems;

        [Header("Efekt Zebrania")]
        [Tooltip("Łączny czas trwania animacji skali przed zniszczeniem obiektu.")]
        [SerializeField, Min(0.05f)] private float collectAnimDuration = 0.2f;

        [Tooltip("Chwilowe powiększenie na początku animacji zebrania.")]
        [SerializeField, Min(1f)] private float punchScaleMultiplier = 1.25f;

        [Header("Podświetlenie Przedmiotu")]
        [Tooltip("Czy wyświetlać pulsującą poświatę za śmieciem dla lepszej widoczności.")]
        [SerializeField] private bool enableHighlight = true;

        [Tooltip("Kolor i przezroczystość poświaty podświetlenia.")]
        [SerializeField] private Color highlightColor = new Color(1f, 0.9f, 0.42f, 0.42f);

        [Tooltip("Prędkość pulsowania poświaty.")]
        [SerializeField, Min(0f)] private float highlightPulseSpeed = 3.2f;

        [Tooltip("Amplituda zmiany skali podczas pulsowania.")]
        [SerializeField, Range(0f, 0.4f)] private float highlightPulseScale = 0.14f;

        [Tooltip("Mnożnik rozmiaru poświaty względem wielkości sprite'a śmiecia.")]
        [SerializeField, Range(0.5f, 2.5f)] private float highlightSizeMultiplier = 1.28f;

        private Collider2D triggerCollider;
        private SpriteRenderer itemRenderer;
        private SpriteRenderer highlightRenderer;
        private Vector3 highlightBaseScale = Vector3.one;
        private float pulsePhase;
        private bool isCollected;

        private void Awake()
        {
            triggerCollider = GetComponent<Collider2D>();
            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }

            itemRenderer = GetComponentInChildren<SpriteRenderer>();
            pulsePhase = Random.Range(0f, Mathf.PI * 2f);
            InitializeHighlight();
        }

        private void Update()
        {
            if (isCollected || highlightRenderer == null)
            {
                return;
            }

            float pulse = (Mathf.Sin(Time.time * highlightPulseSpeed + pulsePhase) + 1f) * 0.5f;
            float scaleMult = 1f + (pulse - 0.5f) * 2f * highlightPulseScale;
            highlightRenderer.transform.localScale = highlightBaseScale * scaleMult;

            Color c = highlightColor;
            c.a = highlightColor.a * (0.7f + 0.3f * pulse);
            highlightRenderer.color = c;
        }

        private void OnEnable()
        {
            if (!isCollected)
            {
                activeItems.Add(this);
            }
        }

        private void OnDisable()
        {
            activeItems.Remove(this);
        }

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isCollected)
            {
                return;
            }

            RobotController robot = other.GetComponentInParent<RobotController>();
            if (!other.CompareTag("Player") && robot == null)
            {
                return;
            }

            isCollected = true;
            activeItems.Remove(this);
            if (triggerCollider != null)
            {
                triggerCollider.enabled = false;
            }

            robot?.PlayCollectAnimation();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.CollectTrash();
            }

            StartCoroutine(PlayCollectScaleAndDestroy());
        }

        private IEnumerator PlayCollectScaleAndDestroy()
        {
            Vector3 initialScale = transform.localScale;
            Vector3 peakScale = initialScale * punchScaleMultiplier;

            float growDuration = collectAnimDuration * 0.35f;
            float shrinkDuration = Mathf.Max(0.01f, collectAnimDuration - growDuration);

            float elapsed = 0f;
            while (elapsed < growDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, growDuration));
                transform.localScale = Vector3.Lerp(initialScale, peakScale, t);
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < shrinkDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / shrinkDuration);
                transform.localScale = Vector3.Lerp(peakScale, Vector3.zero, t * t);
                yield return null;
            }

            Destroy(gameObject);
        }

        private void InitializeHighlight()
        {
            if (!enableHighlight || itemRenderer == null)
            {
                return;
            }

            GameObject glowGo = new GameObject("HighlightGlow");
            glowGo.transform.SetParent(transform, false);
            glowGo.transform.localPosition = Vector3.zero;

            highlightRenderer = glowGo.AddComponent<SpriteRenderer>();
            highlightRenderer.sprite = ProceduralSpriteUtility.GetSoftDiscSprite();
            highlightRenderer.sharedMaterial = itemRenderer.sharedMaterial;
            highlightRenderer.color = highlightColor;
            highlightRenderer.sortingLayerID = itemRenderer.sortingLayerID;
            highlightRenderer.sortingOrder = itemRenderer.sortingOrder - 1;

            float spriteSize = itemRenderer.sprite != null
                ? Mathf.Max(itemRenderer.sprite.bounds.size.x, itemRenderer.sprite.bounds.size.y)
                : 1f;
            float scaledSize = Mathf.Max(0.5f, spriteSize * highlightSizeMultiplier);
            highlightBaseScale = new Vector3(scaledSize, scaledSize, 1f);
            glowGo.transform.localScale = highlightBaseScale;
        }
    }
}
