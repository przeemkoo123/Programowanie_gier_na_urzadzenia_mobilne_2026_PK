using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AppleCatch
{
    /// <summary>
    /// Obsługuje kliknięcia i tapnięcia na urządzeniach mobilnych oraz w edytorze za pomocą 2D Raycastingu.
    /// Zapewnia natychmiastowe działanie dotyku na CircleCollider2D zarówno z nowym pakietem Input System,
    /// jak i starszym systemem Input, eliminując problemy z brakującym EventSystem lub Physics2DRaycaster.
    /// </summary>
    public class TouchRaycastHandler : MonoBehaviour
    {
        [Header("Konfiguracja Raycastu")]
        [Tooltip("Kamera używana do przeliczania punktów ekranowych na pozycję w świecie gry (domyślnie Camera.main).")]
        [SerializeField] private Camera targetCamera;

        [Tooltip("Maska warstw kolizji sprawdzana przez Raycast 2D.")]
        [SerializeField] private LayerMask itemLayerMask = ~0;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }
        }

        private void Update()
        {
            // Ignoruj dotyk, jeśli gra nie jest w toku lub jest zapauzowana
            if (GameManager.Instance != null && (GameManager.Instance.CurrentState != GameState.Playing || GameManager.Instance.IsPaused))
            {
                return;
            }

            CheckInput();
        }

        /// <summary>
        /// Odczytuje pozycję kliknięcia/tapnięcia z aktywnego systemu sterowania.
        /// </summary>
        private void CheckInput()
        {
            // Nie przepuszczaj kliknięć do świata 2D, jeśli dotknięto elementu interfejsu UI (np. przycisku pauzy)
            if (IsPointerOverUI())
            {
                return;
            }

#if ENABLE_INPUT_SYSTEM
            // Obsługa dotyku na ekranie telefonu (Nowy Input System)
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            {
                Vector2 screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
                ProcessPointerAt(screenPos);
                return;
            }

            // Obsługa kliknięcia myszą (w edytorze / na PC)
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 screenPos = Mouse.current.position.ReadValue();
                ProcessPointerAt(screenPos);
                return;
            }
#else
            // Obsługa dotyku na telefonie (Legacy Input)
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    ProcessPointerAt(touch.position);
                    return;
                }
            }

            // Obsługa kliknięcia myszą (Legacy Input)
            if (Input.GetMouseButtonDown(0))
            {
                ProcessPointerAt(Input.mousePosition);
            }
#endif
        }

        /// <summary>
        /// Wykonuje Physics2D.Raycast w punkcie dotyku i uruchamia interakcję w trafionym obiekcie FallingItem.
        /// </summary>
        /// <param name="screenPosition">Pozycja dotyku/kursora w pikselach ekranu.</param>
        public void ProcessPointerAt(Vector2 screenPosition)
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null) return;
            }

            // Przeliczenie punktu z ekranu na współrzędne świata 2D
            Vector3 worldPoint = targetCamera.ScreenToWorldPoint(new Vector3(
                screenPosition.x,
                screenPosition.y,
                Mathf.Abs(targetCamera.transform.position.z)
            ));
            Vector2 worldPoint2D = new Vector2(worldPoint.x, worldPoint.y);

            // 1. Sprawdzenie dokładnego punktu kliknięcia (OverlapPoint)
            Collider2D col = Physics2D.OverlapPoint(worldPoint2D, itemLayerMask);

            // 2. Jeśli nie trafiono dokładnie, sprawdzenie bufora promienia dotyku (wygoda na ekranach dotykowych)
            if (col == null)
            {
                col = Physics2D.OverlapCircle(worldPoint2D, 0.45f, itemLayerMask);
            }

            // 3. Fallback: Raycast 2D
            if (col == null)
            {
                RaycastHit2D hit = Physics2D.Raycast(worldPoint2D, Vector2.zero, Mathf.Infinity, itemLayerMask);
                if (hit.collider != null)
                {
                    col = hit.collider;
                }
            }

            if (col != null)
            {
                // Sprawdzamy czy trafiony collider to FallingItem
                if (col.TryGetComponent<FallingItem>(out var item))
                {
                    item.Interact();
                }
            }
        }

        private bool IsPointerOverUI()
        {
            if (UnityEngine.EventSystems.EventSystem.current == null) return false;

#if ENABLE_INPUT_SYSTEM
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                int touchId = Touchscreen.current.primaryTouch.touchId.ReadValue();
                return UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(touchId);
            }
#endif

            return UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        }
    }
}
