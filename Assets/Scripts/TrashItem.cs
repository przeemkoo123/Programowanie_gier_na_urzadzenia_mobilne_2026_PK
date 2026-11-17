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

        private Collider2D triggerCollider;
        private bool isCollected;

        private void Awake()
        {
            triggerCollider = GetComponent<Collider2D>();
            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }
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

            if (!IsRobot(other))
            {
                return;
            }

            isCollected = true;
            activeItems.Remove(this);
            if (triggerCollider != null)
            {
                triggerCollider.enabled = false;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.CollectTrash();
            }

            StartCoroutine(PlayCollectScaleAndDestroy());
        }

        private static bool IsRobot(Collider2D other)
        {
            return other.CompareTag("Player") || other.GetComponentInParent<RobotController>() != null;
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
    }
}
