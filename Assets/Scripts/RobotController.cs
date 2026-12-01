using System;
using System.Collections;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PostApoRobot
{
    /// <summary>
    /// Prostokątne granice mapy 2D w przestrzeni świata.
    /// </summary>
    [Serializable]
    public struct MapBounds
    {
        public float minX;
        public float maxX;
        public float minY;
        public float maxY;

        public MapBounds(float minX, float maxX, float minY, float maxY)
        {
            this.minX = minX;
            this.maxX = maxX;
            this.minY = minY;
            this.maxY = maxY;
        }

        public Vector2 Clamp(Vector2 position)
        {
            return new Vector2(
                Mathf.Clamp(position.x, minX, maxX),
                Mathf.Clamp(position.y, minY, maxY));
        }
    }

    /// <summary>
    /// Kontroler gracza (robota) w grze 2D Top-Down.
    /// Obsługuje sterowanie wirtualnym joystickiem oraz klawiaturą (WASD / Strzałki),
    /// obrót grafiki w kierunku ruchu, granice mapy oraz wytrzymałość z odrzutem i nietykalnością.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class RobotController : MonoBehaviour
    {
        [Header("Sterowanie")]
        [Tooltip("Referencja do ekranowego joysticka dotykowego.")]
        [SerializeField] private VirtualJoystick virtualJoystick;

        [Tooltip("Prędkość poruszania się robota (jednostki na sekundę).")]
        [SerializeField, Min(0f)] private float moveSpeed = 5f;

        [Tooltip("Prędkość obrotu grafiki robota w stopniach na sekundę.")]
        [SerializeField, Min(0f)] private float rotationSpeed = 720f;

        [Tooltip("Transform z grafiką robota (jeśli pusty, obracany będzie główny obiekt).")]
        [SerializeField] private Transform graphicsTransform;

        [Tooltip("Korekta kąta obrotu zależna od orientacji bazowego sprite'a (-90 dla sprite'a skierowanego w górę, 0 w prawo).")]
        [SerializeField] private float spriteRotationOffset = -90f;

        [Tooltip("Czy obracać grafikę w kierunku ruchu (wyłączane automatycznie przy użyciu RobotAnimator ze sprite'ami kierunkowymi).")]
        [SerializeField] private bool rotateGraphicsWithMovement = true;

        [Header("Granice Mapy")]
        [Tooltip("Ograniczenia pozycji robota na mapie.")]
        [SerializeField] private MapBounds mapBounds = new MapBounds(-25f, 25f, -25f, 25f);

        [Header("Wytrzymałość i Obrażenia")]
        [Tooltip("Maksymalna wytrzymałość (liczba punktów zdrowia) robota.")]
        [SerializeField, Min(1)] private int maxHealth = 3;

        [Tooltip("Siła odepchnięcia (knockback) po kontakcie z niebezpieczną przeszkodą.")]
        [SerializeField, Min(0f)] private float knockbackForce = 8f;

        [Tooltip("Czas trwania impulsu odepchnięcia w sekundach.")]
        [SerializeField, Min(0.05f)] private float knockbackDuration = 0.2f;

        [Tooltip("Czas nietykalności po otrzymaniu obrażeń w sekundach.")]
        [SerializeField, Min(0f)] private float invincibilityDuration = 1.5f;

        [Tooltip("Odstęp czasu między mignięciami SpriteRenderera podczas nietykalności.")]
        [SerializeField, Min(0.02f)] private float blinkInterval = 0.1f;

        [Tooltip("Opcjonalna referencja do SpriteRenderera robota (automatycznie wyszukiwana, jeśli pusta).")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        public int MaxHealth => maxHealth;
        public int CurrentHealth { get; private set; }
        public bool IsInvincible { get; private set; }
        public bool IsAlive => CurrentHealth > 0;
        public MapBounds Bounds => mapBounds;
        public Vector2 MoveInput => moveInput;
        public Vector2 FacingDirection => lastMoveDirection;
        public bool IsMoving => CanControl && moveInput.sqrMagnitude > 0.001f;
        private bool CanControl => IsAlive && (GameManager.Instance == null || GameManager.Instance.CurrentState == GameState.Playing);

        public event Action<int, int> OnHealthChanged;
        public event Action OnRobotDestroyed;

        private Rigidbody2D rb;
        private RobotAnimator robotAnimator;
        private Vector2 moveInput;
        private Vector2 lastMoveDirection = Vector2.down;
        private Vector2 knockbackVelocity;
        private float knockbackTimer;
        private Coroutine invincibilityCoroutine;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            robotAnimator = GetComponent<RobotAnimator>();
            if (robotAnimator != null)
            {
                rotateGraphicsWithMovement = false;
            }

            if (graphicsTransform == null)
            {
                graphicsTransform = transform;
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (virtualJoystick == null)
            {
                virtualJoystick = FindAnyObjectByType<VirtualJoystick>();
            }

            CurrentHealth = maxHealth;
        }

        private void Reset()
        {
            Rigidbody2D body = GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.gravityScale = 0f;
                body.freezeRotation = true;
            }
        }

        private void Update()
        {
            if (!CanControl)
            {
                moveInput = Vector2.zero;
                return;
            }

            moveInput = ReadMovementInput();
            RotateGraphicsTowardsMovement();
        }

        private void FixedUpdate()
        {
            if (!CanControl)
            {
                knockbackTimer = 0f;
                knockbackVelocity = Vector2.zero;
                SetVelocity(Vector2.zero);
                return;
            }

            Vector2 currentPos = rb.position;
            Vector2 clampedPos = mapBounds.Clamp(currentPos);
            if (clampedPos != currentPos)
            {
                rb.position = clampedPos;
            }

            Vector2 desiredVelocity = moveInput * moveSpeed;

            if (knockbackTimer > 0f)
            {
                float progress = knockbackTimer / Mathf.Max(0.001f, knockbackDuration);
                desiredVelocity += knockbackVelocity * progress;
                knockbackTimer -= Time.fixedDeltaTime;
            }

            desiredVelocity = ClampVelocityToBounds(clampedPos, desiredVelocity, Time.fixedDeltaTime);
            SetVelocity(desiredVelocity);
        }

        /// <summary>
        /// Zadaje robotowi obrażenia, aplikuje odrzut i aktywuje czasową nietykalność.
        /// </summary>
        public void TakeDamage(int damage, Vector2 hazardPosition)
        {
            if (!CanControl || IsInvincible || damage <= 0)
            {
                return;
            }

            CurrentHealth = Mathf.Max(0, CurrentHealth - damage);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            GameManager.Instance?.UpdateHealthUI(CurrentHealth);

            ApplyKnockback(hazardPosition);

            if (CurrentHealth <= 0)
            {
                HandleDestruction();
                return;
            }

            if (invincibilityCoroutine != null)
            {
                StopCoroutine(invincibilityCoroutine);
            }
            invincibilityCoroutine = StartCoroutine(InvincibilityCoroutine());
        }

        /// <summary>
        /// Resetuje pozycję, prędkość, obrót oraz pełną wytrzymałość robota przed startem rundy.
        /// </summary>
        public void ResetRobot(Vector3 startPosition)
        {
            ResetHealth();

            moveInput = Vector2.zero;
            lastMoveDirection = Vector2.down;
            knockbackVelocity = Vector2.zero;
            knockbackTimer = 0f;

            Vector2 clampedStart = mapBounds.Clamp(startPosition);
            transform.position = new Vector3(clampedStart.x, clampedStart.y, startPosition.z);

            if (rb != null)
            {
                rb.position = clampedStart;
                SetVelocity(Vector2.zero);
            }

            if (graphicsTransform != null)
            {
                graphicsTransform.rotation = Quaternion.identity;
            }

            robotAnimator?.ResetAnimation();
        }

        /// <summary>
        /// Uruchamia animację zbierania śmieci, jeśli przypięty jest RobotAnimator.
        /// </summary>
        public void PlayCollectAnimation()
        {
            robotAnimator?.PlayCollectAnimation();
        }

        /// <summary>
        /// Przywraca pełną wytrzymałość robota i wyłącza ewentualną nietykalność.
        /// </summary>
        public void ResetHealth()
        {
            if (invincibilityCoroutine != null)
            {
                StopCoroutine(invincibilityCoroutine);
                invincibilityCoroutine = null;
            }

            IsInvincible = false;
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }

            CurrentHealth = maxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        private Vector2 ReadMovementInput()
        {
            if (virtualJoystick != null && virtualJoystick.InputDirection.sqrMagnitude > 0.001f)
            {
                Vector2 joystickDir = virtualJoystick.InputDirection;
                if (joystickDir.sqrMagnitude > 1f)
                {
                    joystickDir.Normalize();
                }
                return joystickDir;
            }

            Vector2 keyboardInput = ReadKeyboardInput();
            if (keyboardInput.sqrMagnitude > 1f)
            {
                keyboardInput.Normalize();
            }
            return keyboardInput;
        }

        private static Vector2 ReadKeyboardInput()
        {
            Vector2 input = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            input.x = Input.GetAxisRaw("Horizontal");
            input.y = Input.GetAxisRaw("Vertical");
#endif

            return input;
        }

        private void RotateGraphicsTowardsMovement()
        {
            if (moveInput.sqrMagnitude <= 0.001f)
            {
                return;
            }

            lastMoveDirection = moveInput.normalized;

            if (!rotateGraphicsWithMovement || graphicsTransform == null)
            {
                return;
            }

            float targetAngle = Mathf.Atan2(lastMoveDirection.y, lastMoveDirection.x) * Mathf.Rad2Deg + spriteRotationOffset;
            Quaternion targetRotation = Quaternion.Euler(0f, 0f, targetAngle);
            graphicsTransform.rotation = Quaternion.RotateTowards(
                graphicsTransform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime);
        }

        private Vector2 ClampVelocityToBounds(Vector2 position, Vector2 velocity, float dt)
        {
            if (dt <= 0.0001f)
            {
                return velocity;
            }

            float nextX = position.x + velocity.x * dt;
            if (nextX < mapBounds.minX)
            {
                velocity.x = (mapBounds.minX - position.x) / dt;
            }
            else if (nextX > mapBounds.maxX)
            {
                velocity.x = (mapBounds.maxX - position.x) / dt;
            }

            float nextY = position.y + velocity.y * dt;
            if (nextY < mapBounds.minY)
            {
                velocity.y = (mapBounds.minY - position.y) / dt;
            }
            else if (nextY > mapBounds.maxY)
            {
                velocity.y = (mapBounds.maxY - position.y) / dt;
            }

            return velocity;
        }

        private void ApplyKnockback(Vector2 hazardPosition)
        {
            Vector2 awayDirection = rb.position - hazardPosition;
            if (awayDirection.sqrMagnitude < 0.0001f)
            {
                awayDirection = -lastMoveDirection;
            }

            knockbackVelocity = awayDirection.normalized * knockbackForce;
            knockbackTimer = knockbackDuration;
        }

        private IEnumerator InvincibilityCoroutine()
        {
            IsInvincible = true;
            float elapsed = 0f;

            while (elapsed < invincibilityDuration)
            {
                if (spriteRenderer != null)
                {
                    spriteRenderer.enabled = !spriteRenderer.enabled;
                }

                yield return new WaitForSeconds(blinkInterval);
                elapsed += blinkInterval;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }

            IsInvincible = false;
            invincibilityCoroutine = null;
        }

        private void HandleDestruction()
        {
            if (invincibilityCoroutine != null)
            {
                StopCoroutine(invincibilityCoroutine);
                invincibilityCoroutine = null;
            }

            IsInvincible = false;
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }

            SetVelocity(Vector2.zero);
            OnRobotDestroyed?.Invoke();
            GameManager.Instance?.OnRobotDestroyed();
        }

        private void SetVelocity(Vector2 velocity)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = velocity;
#else
            rb.velocity = velocity;
#endif
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 0.85f, 0.4f, 0.85f);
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
