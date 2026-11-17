using UnityEngine;
using UnityEngine.EventSystems;

namespace PostApoRobot
{
    /// <summary>
    /// Ekranowy wirtualny joystick dla sterowania dotykowego w Unity UI.
    /// Udostępnia znormalizowany kierunek ruchu InputDirection w zakresie [-1, 1].
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Referencje UI")]
        [Tooltip("Tło joysticka określające obszar ruchu gałki.")]
        [SerializeField] private RectTransform background;

        [Tooltip("Ruchoma gałka joysticka wewnątrz tła.")]
        [SerializeField] private RectTransform handle = null;

        [Header("Parametry Joysticka")]
        [Tooltip("Maksymalny wychył gałki względem promienia tła (1 = dokładnie do krawędzi tła).")]
        [SerializeField, Range(0.1f, 1.5f)] private float handleRange = 1f;

        [Tooltip("Martwa strefa ignorująca bardzo drobne drgania palca w środku.")]
        [SerializeField, Range(0f, 0.5f)] private float deadZone = 0.05f;

        [Tooltip("Prędkość płynnego przesuwania gałki oraz jej powrotu na środek.")]
        [SerializeField, Min(1f)] private float handleSmoothSpeed = 20f;

        /// <summary>
        /// Znormalizowany wektor kierunku ruchu w zakresie od -1 do 1 na każdej osi (długość <= 1).
        /// </summary>
        public Vector2 InputDirection { get; private set; }

        private Vector2 targetHandlePosition;
        private bool isDragging;
        private int activePointerId = int.MinValue;

        private void Awake()
        {
            if (background == null)
            {
                background = GetComponent<RectTransform>();
            }
        }

        private void Reset()
        {
            background = GetComponent<RectTransform>();
        }

        private void Update()
        {
            if (handle == null)
            {
                return;
            }

            float t = 1f - Mathf.Exp(-handleSmoothSpeed * Time.unscaledDeltaTime);
            handle.anchoredPosition = Vector2.Lerp(handle.anchoredPosition, targetHandlePosition, t);
        }

        private void OnDisable()
        {
            ResetJoystick();
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (isDragging && eventData.pointerId != activePointerId)
            {
                return;
            }

            isDragging = true;
            activePointerId = eventData.pointerId;
            UpdateJoystickInput(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!isDragging || eventData.pointerId != activePointerId)
            {
                return;
            }

            UpdateJoystickInput(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!isDragging || eventData.pointerId != activePointerId)
            {
                return;
            }

            ResetJoystick();
        }

        private void UpdateJoystickInput(PointerEventData eventData)
        {
            if (background == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    background,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 localPoint))
            {
                return;
            }

            Vector2 halfSize = background.rect.size * 0.5f;
            if (halfSize.x <= 0.001f || halfSize.y <= 0.001f)
            {
                return;
            }

            Vector2 offset = localPoint - background.rect.center;
            Vector2 normalized = new Vector2(offset.x / halfSize.x, offset.y / halfSize.y);

            if (normalized.sqrMagnitude > 1f)
            {
                normalized.Normalize();
            }

            if (normalized.magnitude < deadZone)
            {
                InputDirection = Vector2.zero;
                targetHandlePosition = Vector2.zero;
                return;
            }

            InputDirection = normalized;
            targetHandlePosition = new Vector2(
                normalized.x * halfSize.x * handleRange,
                normalized.y * halfSize.y * handleRange);
        }

        private void ResetJoystick()
        {
            isDragging = false;
            activePointerId = int.MinValue;
            InputDirection = Vector2.zero;
            targetHandlePosition = Vector2.zero;
        }
    }
}
