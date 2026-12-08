using UnityEngine;

namespace PostApoRobot
{
    /// <summary>
    /// Animuje sprite'a robota z arkusza robot.png:
    /// obsługuje 8 kierunków jazdy, proceduralne kołysanie/pulsowanie gąsienic podczas ruchu
    /// oraz 4-klatkową animację zbierania śmieci.
    /// </summary>
    [RequireComponent(typeof(RobotController))]
    public class RobotAnimator : MonoBehaviour
    {
        [Header("Referencje")]
        [Tooltip("SpriteRenderer wyświetlający aktualną klatkę robota.")]
        [SerializeField] private SpriteRenderer spriteRenderer = null;

        [Tooltip("Transform warstwy wizualnej (najlepiej obiekt podrzędny, aby animacja nie przesuwała Collidera).")]
        [SerializeField] private Transform visualTransform = null;

        [Header("Sprite'y 8-Kierunkowe")]
        [SerializeField] private Sprite spriteUp = null;
        [SerializeField] private Sprite spriteUpRight = null;
        [SerializeField] private Sprite spriteRight = null;
        [SerializeField] private Sprite spriteDownRight = null;
        [SerializeField] private Sprite spriteDown = null;
        [SerializeField] private Sprite spriteDownLeft = null;
        [SerializeField] private Sprite spriteLeft = null;
        [SerializeField] private Sprite spriteUpLeft = null;

        [Tooltip("Odbija lustrzanie sprite'a ukośnego w dół dla kierunku prawy-dół (S+D), aby robot patrzył w prawo-dół.")]
        [SerializeField] private bool flipDownRightSprite = true;

        [Header("Animacja Zbierania Śmieci")]
        [Tooltip("Sekwencja klatek animacji podnoszenia śmiecia (dolny rząd arkusza robot.png).")]
        [SerializeField] private Sprite[] collectFrames = System.Array.Empty<Sprite>();

        [Tooltip("Czas wyświetlania pojedynczej klatki animacji zbierania (w sekundach).")]
        [SerializeField, Min(0.02f)] private float collectFrameDuration = 0.085f;

        [Tooltip("Dodatkowe powiększenie (squash & stretch) przy podnoszeniu śmiecia.")]
        [SerializeField, Range(1f, 1.4f)] private float collectPopScale = 1.14f;

        [Header("Animacja Ruchu i Spoczynku")]
        [Tooltip("Częstotliwość lekkiego kołysania na biegu jałowym.")]
        [SerializeField, Min(0f)] private float idleBreathSpeed = 2.6f;

        [Tooltip("Amplituda pulsowania skali na postoju.")]
        [SerializeField, Range(0f, 0.15f)] private float idleScaleAmplitude = 0.025f;

        [Tooltip("Częstotliwość drgań/pracy gąsienic podczas jazdy.")]
        [SerializeField, Min(0f)] private float moveBobSpeed = 15f;

        [Tooltip("Wysokość podskoku gąsienic (tylko gdy visualTransform jest osobnym obiektem podrzędnym).")]
        [SerializeField, Range(0f, 0.25f)] private float moveBobHeight = 0.06f;

        [Tooltip("Maksymalny kąt przechyłu bocznego podczas jazdy (w stopniach).")]
        [SerializeField, Range(0f, 15f)] private float moveTiltAngle = 3.5f;

        [Tooltip("Amplituda spłaszczania i rozciągania podczas jazdy.")]
        [SerializeField, Range(0f, 0.2f)] private float moveSquashAmplitude = 0.055f;

        [Header("Cień pod Robotem")]
        [Tooltip("Czy wyświetlać miękki cień pod robotem.")]
        [SerializeField] private bool enableShadow = true;

        [Tooltip("Opcjonalny własny SpriteRenderer cienia (tworzony automatycznie, jeśli pusty).")]
        [SerializeField] private SpriteRenderer shadowRenderer = null;

        [Tooltip("Opcjonalny sprite cienia (domyślnie miękki owal proceduralny).")]
        [SerializeField] private Sprite shadowSprite = null;

        [Tooltip("Kolor i przezroczystość cienia pod robotem.")]
        [SerializeField] private Color shadowColor = new Color(0f, 0f, 0f, 0.42f);

        [Tooltip("Przesunięcie cienia względem środka robota (pod gąsienice).")]
        [SerializeField] private Vector2 shadowOffset = new Vector2(0f, -0.82f);

        [Tooltip("Rozmiar owalnego cienia (szerokość, wysokość).")]
        [SerializeField] private Vector2 shadowScale = new Vector2(1.75f, 0.78f);

        private RobotController controller;
        private Vector3 baseLocalPosition;
        private Vector3 baseLocalScale = Vector3.one;
        private Vector3 baseShadowScale = Vector3.one;
        private float animTimer;
        private float collectTimer;
        private bool isPlayingCollect;

        private void Awake()
        {
            controller = GetComponent<RobotController>();

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (visualTransform == null)
            {
                visualTransform = spriteRenderer != null ? spriteRenderer.transform : transform;
            }

            baseLocalPosition = visualTransform.localPosition;
            baseLocalScale = visualTransform.localScale;

            InitializeShadow();
        }

        private void Update()
        {
            if (spriteRenderer == null || controller == null)
            {
                return;
            }

            animTimer += Time.deltaTime;

            if (isPlayingCollect)
            {
                UpdateCollectAnimation();
                return;
            }

            UpdateDirectionalSprite();
            UpdateProceduralMotion();
        }

        /// <summary>
        /// Odtwarza 4-klatkową animację zbierania śmieci.
        /// </summary>
        public void PlayCollectAnimation()
        {
            if (collectFrames == null || collectFrames.Length == 0)
            {
                return;
            }

            isPlayingCollect = true;
            collectTimer = 0f;
            spriteRenderer.flipX = false;
            spriteRenderer.sprite = collectFrames[0];
        }

        /// <summary>
        /// Resetuje animację robota do domyślnej pozy spoczynkowej.
        /// </summary>
        public void ResetAnimation()
        {
            isPlayingCollect = false;
            collectTimer = 0f;
            animTimer = 0f;

            if (visualTransform != null)
            {
                if (visualTransform != transform)
                {
                    visualTransform.localPosition = baseLocalPosition;
                }
                visualTransform.localRotation = Quaternion.identity;
                visualTransform.localScale = baseLocalScale;
            }

            UpdateShadowTransform(0f);
            UpdateDirectionalSprite();
        }

        private void UpdateCollectAnimation()
        {
            if (collectFrames == null || collectFrames.Length == 0)
            {
                isPlayingCollect = false;
                return;
            }

            collectTimer += Time.deltaTime;
            float totalDuration = collectFrames.Length * collectFrameDuration;

            if (collectTimer >= totalDuration)
            {
                isPlayingCollect = false;
                UpdateDirectionalSprite();
                return;
            }

            int frameIndex = Mathf.Clamp(
                Mathf.FloorToInt(collectTimer / collectFrameDuration),
                0,
                collectFrames.Length - 1);

            if (collectFrames[frameIndex] != null)
            {
                spriteRenderer.sprite = collectFrames[frameIndex];
            }

            float normalized = collectTimer / totalDuration;
            float pop = Mathf.Sin(normalized * Mathf.PI) * (collectPopScale - 1f);
            ApplyVisualTransform(
                yOffset: Mathf.Sin(normalized * Mathf.PI) * moveBobHeight,
                tiltZ: 0f,
                scaleX: 1f + pop,
                scaleY: 1f - pop * 0.4f);
        }

        private void UpdateDirectionalSprite()
        {
            Vector2 dir = controller.FacingDirection;
            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = Vector2.down;
            }

            Sprite chosen = SelectDirectionalSprite(dir, out bool flipX);
            spriteRenderer.flipX = flipX;
            if (chosen != null)
            {
                spriteRenderer.sprite = chosen;
            }
        }

        private Sprite SelectDirectionalSprite(Vector2 dir, out bool flipX)
        {
            flipX = false;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            if (angle >= -22.5f && angle < 22.5f) return spriteRight ?? spriteDownRight ?? spriteDown;
            if (angle >= 22.5f && angle < 67.5f) return spriteUpRight ?? spriteRight ?? spriteUp;
            if (angle >= 67.5f && angle < 112.5f) return spriteUp ?? spriteUpRight ?? spriteUpLeft;
            if (angle >= 112.5f && angle < 157.5f) return spriteUpLeft ?? spriteLeft ?? spriteUp;
            if (angle >= 157.5f || angle < -157.5f) return spriteLeft ?? spriteDownLeft ?? spriteDown;
            if (angle >= -157.5f && angle < -112.5f) return spriteDownLeft ?? spriteDown ?? spriteLeft;
            if (angle >= -112.5f && angle < -67.5f) return spriteDown ?? spriteDownLeft ?? spriteDownRight;

            // Prawy dół (S + D): arkusz robot.png ma w drugim slocie pozę patrzącą w lewo-dół,
            // więc odbijamy ją poziomo, aby robot był zwrócony zgodnie z kierunkiem ruchu.
            flipX = flipDownRightSprite;
            return spriteDownLeft ?? spriteDownRight ?? spriteDown ?? spriteRight;
        }

        private void UpdateProceduralMotion()
        {
            if (controller.IsMoving)
            {
                float wave = Mathf.Sin(animTimer * moveBobSpeed);
                float bob = Mathf.Abs(wave) * moveBobHeight;
                float tilt = wave * moveTiltAngle;
                float squash = Mathf.Cos(animTimer * moveBobSpeed * 2f) * moveSquashAmplitude;

                ApplyVisualTransform(
                    yOffset: bob,
                    tiltZ: tilt,
                    scaleX: 1f - squash * 0.5f,
                    scaleY: 1f + squash);
            }
            else
            {
                float breath = Mathf.Sin(animTimer * idleBreathSpeed) * idleScaleAmplitude;
                ApplyVisualTransform(
                    yOffset: 0f,
                    tiltZ: 0f,
                    scaleX: 1f - breath * 0.5f,
                    scaleY: 1f + breath);
            }
        }

        private void ApplyVisualTransform(float yOffset, float tiltZ, float scaleX, float scaleY)
        {
            if (visualTransform == null)
            {
                return;
            }

            if (visualTransform != transform)
            {
                Vector3 targetPos = baseLocalPosition + new Vector3(0f, yOffset, 0f);
                visualTransform.localPosition = Vector3.Lerp(visualTransform.localPosition, targetPos, 18f * Time.deltaTime);
            }

            Quaternion targetRot = Quaternion.Euler(0f, 0f, tiltZ);
            visualTransform.localRotation = Quaternion.Slerp(visualTransform.localRotation, targetRot, 18f * Time.deltaTime);

            Vector3 targetScale = new Vector3(
                baseLocalScale.x * scaleX,
                baseLocalScale.y * scaleY,
                baseLocalScale.z);
            visualTransform.localScale = Vector3.Lerp(visualTransform.localScale, targetScale, 18f * Time.deltaTime);

            UpdateShadowTransform(yOffset);
        }

        private void InitializeShadow()
        {
            if (!enableShadow || spriteRenderer == null)
            {
                return;
            }

            if (shadowRenderer == null)
            {
                GameObject shadowGo = new GameObject("RobotShadow");
                shadowGo.transform.SetParent(transform, false);
                shadowRenderer = shadowGo.AddComponent<SpriteRenderer>();
            }

            shadowRenderer.sprite = shadowSprite != null ? shadowSprite : ProceduralSpriteUtility.GetSoftDiscSprite();
            shadowRenderer.sharedMaterial = spriteRenderer.sharedMaterial;
            shadowRenderer.color = shadowColor;
            shadowRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            shadowRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;

            float scaleFactor = visualTransform == transform ? 1f : baseLocalScale.x;
            baseShadowScale = new Vector3(shadowScale.x * scaleFactor, shadowScale.y * scaleFactor, 1f);
            shadowRenderer.transform.localScale = baseShadowScale;
            UpdateShadowTransform(0f);
        }

        private void UpdateShadowTransform(float liftOffset)
        {
            if (shadowRenderer == null)
            {
                return;
            }

            Transform shadowTf = shadowRenderer.transform;
            Vector3 offsetVec = new Vector3(shadowOffset.x, shadowOffset.y, 0f);
            if (visualTransform == transform)
            {
                Quaternion invRot = Quaternion.Inverse(transform.localRotation);
                shadowTf.localRotation = invRot;
                shadowTf.localPosition = invRot * offsetVec;
            }
            else
            {
                shadowTf.localRotation = Quaternion.identity;
                shadowTf.localPosition = offsetVec * baseLocalScale.x;
            }

            float liftShrink = 1f - Mathf.Clamp01(liftOffset * 2f) * 0.12f;
            shadowTf.localScale = baseShadowScale * liftShrink;
        }
    }
}
