using UnityEngine;

namespace PostApoRobot
{
    /// <summary>
    /// Kamera 2D płynnie podążająca za robotem z zachowaniem stałej głębi Z = -10
    /// oraz przycinaniem widoku do granic mapy na podstawie rozmiaru ortograficznego.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [Header("Cel Podążania")]
        [Tooltip("Transform obiektu, za którym podąża kamera (domyślnie wyszukuje RobotController).")]
        [SerializeField] private Transform target;

        [Tooltip("Przesunięcie kamery względem celu w osiach X i Y.")]
        [SerializeField] private Vector2 offset = Vector2.zero;

        [Tooltip("Stała pozycja Z kamery.")]
        [SerializeField] private float fixedZ = -10f;

        [Tooltip("Czas wygładzania ruchu kamery (mniejsza wartość = szybsza reakcja).")]
        [SerializeField, Min(0.01f)] private float smoothTime = 0.15f;

        [Header("Granice Mapy")]
        [Tooltip("Czy przycinać pozycję kamery do granic mapy.")]
        [SerializeField] private bool clampToMapBounds = true;

        [Tooltip("Jeśli zaznaczone i cel ma RobotController, używa granic mapy z robota.")]
        [SerializeField] private bool syncBoundsWithTarget = true;

        [Tooltip("Granice mapy używane do ograniczania widoku kamery.")]
        [SerializeField] private MapBounds mapBounds = new MapBounds(-25f, 25f, -25f, 25f);

        private Camera cam;
        private RobotController targetRobot;
        private Vector3 velocity;

        private void Awake()
        {
            cam = GetComponent<Camera>();
        }

        private void Start()
        {
            ResolveTarget();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desiredPosition = new Vector3(
                target.position.x + offset.x,
                target.position.y + offset.y,
                fixedZ);

            Vector3 smoothedPosition = Vector3.SmoothDamp(
                transform.position,
                desiredPosition,
                ref velocity,
                smoothTime);

            smoothedPosition.z = fixedZ;

            if (clampToMapBounds)
            {
                smoothedPosition = ClampToCameraBounds(smoothedPosition);
            }

            transform.position = smoothedPosition;
        }

        /// <summary>
        /// Ustawia nowy cel podążania kamery.
        /// </summary>
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            targetRobot = newTarget != null ? newTarget.GetComponent<RobotController>() : null;
        }

        /// <summary>
        /// Natychmiast ustawia kamerę nad celem (bez wygładzania) i resetuje prędkość SmoothDamp.
        /// </summary>
        public void SnapToTarget()
        {
            if (cam == null)
            {
                cam = GetComponent<Camera>();
            }

            ResolveTarget();
            if (target == null)
            {
                return;
            }

            velocity = Vector3.zero;
            Vector3 snapped = new Vector3(
                target.position.x + offset.x,
                target.position.y + offset.y,
                fixedZ);

            if (clampToMapBounds)
            {
                snapped = ClampToCameraBounds(snapped);
            }

            transform.position = snapped;
        }

        private void ResolveTarget()
        {
            if (target == null)
            {
                RobotController robot = FindAnyObjectByType<RobotController>();
                if (robot != null)
                {
                    target = robot.transform;
                    targetRobot = robot;
                }
            }
            else if (targetRobot == null)
            {
                targetRobot = target.GetComponent<RobotController>();
            }
        }

        private Vector3 ClampToCameraBounds(Vector3 position)
        {
            MapBounds activeBounds = (syncBoundsWithTarget && targetRobot != null)
                ? targetRobot.Bounds
                : mapBounds;

            float halfHeight = cam.orthographic ? cam.orthographicSize : 5f;
            float halfWidth = halfHeight * cam.aspect;

            float minCamX = activeBounds.minX + halfWidth;
            float maxCamX = activeBounds.maxX - halfWidth;
            float minCamY = activeBounds.minY + halfHeight;
            float maxCamY = activeBounds.maxY - halfHeight;

            position.x = minCamX > maxCamX
                ? (activeBounds.minX + activeBounds.maxX) * 0.5f
                : Mathf.Clamp(position.x, minCamX, maxCamX);

            position.y = minCamY > maxCamY
                ? (activeBounds.minY + activeBounds.maxY) * 0.5f
                : Mathf.Clamp(position.y, minCamY, maxCamY);

            position.z = fixedZ;
            return position;
        }

        private void OnDrawGizmosSelected()
        {
            if (!clampToMapBounds)
            {
                return;
            }

            Gizmos.color = new Color(0.2f, 0.65f, 1f, 0.85f);
            Vector3 center = new Vector3(
                (mapBounds.minX + mapBounds.maxX) * 0.5f,
                (mapBounds.minY + mapBounds.maxY) * 0.5f,
                0f);
            Vector3 size = new Vector3(
                Mathf.Abs(mapBounds.maxX - mapBounds.minX),
                Mathf.Abs(mapBounds.maxY - mapBounds.minY),
                0f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
