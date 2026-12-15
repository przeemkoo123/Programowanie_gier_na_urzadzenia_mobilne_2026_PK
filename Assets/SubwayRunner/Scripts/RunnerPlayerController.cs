using UnityEngine;

namespace SubwayRunner
{
    [RequireComponent(typeof(CharacterController))]
    public class RunnerPlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SwipeInputHandler inputHandler;

        [Header("Forward Movement")]
        [SerializeField] private float forwardSpeed = 12f;
        [SerializeField] private float maxForwardSpeed = 26f;
        [SerializeField] private float speedIncreaseRate = 0.25f;

        [Header("Lanes")]
        [SerializeField] private float laneDistance = 2.5f;
        [SerializeField] private float laneChangeSpeed = 12f;

        [Header("Jump & Gravity")]
        [SerializeField] private float jumpForce = 9f;
        [SerializeField] private float gravity = -26f;

        [Header("Slide & Fast Fall")]
        [SerializeField] private float slideDuration = 0.65f;
        [SerializeField] private float fastFallVelocity = -28f;

        private CharacterController characterController;
        private int currentLane = 1; // 0 = Left (-2.5), 1 = Middle (0), 2 = Right (+2.5)
        private float currentForwardSpeed;
        private float verticalVelocity;

        private bool isSliding;
        private float slideTimer;

        private float originalColliderHeight;
        private Vector3 originalColliderCenter;
        private Vector3 originalLocalScale;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();

            if (inputHandler == null)
            {
                inputHandler = GetComponent<SwipeInputHandler>();
                if (inputHandler == null)
                {
                    inputHandler = FindFirstObjectByType<SwipeInputHandler>();
                }
            }

            originalColliderHeight = characterController.height;
            originalColliderCenter = characterController.center;
            originalLocalScale = transform.localScale;

            currentForwardSpeed = forwardSpeed;
        }

        private void OnEnable()
        {
            if (inputHandler == null) return;

            inputHandler.OnSwipeLeft += HandleSwipeLeft;
            inputHandler.OnSwipeRight += HandleSwipeRight;
            inputHandler.OnSwipeUp += HandleSwipeUp;
            inputHandler.OnSwipeDown += HandleSwipeDown;
        }

        private void OnDisable()
        {
            if (inputHandler == null) return;

            inputHandler.OnSwipeLeft -= HandleSwipeLeft;
            inputHandler.OnSwipeRight -= HandleSwipeRight;
            inputHandler.OnSwipeUp -= HandleSwipeUp;
            inputHandler.OnSwipeDown -= HandleSwipeDown;
        }

        private void Update()
        {
            UpdateSpeed();
            UpdateSlideTimer();
            MovePlayer();
        }

        private void UpdateSpeed()
        {
            if (currentForwardSpeed < maxForwardSpeed)
            {
                currentForwardSpeed = Mathf.Min(maxForwardSpeed, currentForwardSpeed + speedIncreaseRate * Time.deltaTime);
            }
        }

        private void UpdateSlideTimer()
        {
            if (!isSliding) return;

            slideTimer -= Time.deltaTime;
            if (slideTimer <= 0f)
            {
                EndSlide();
            }
        }

        private void MovePlayer()
        {
            if (characterController.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            verticalVelocity += gravity * Time.deltaTime;

            float targetX = (currentLane - 1) * laneDistance;
            float nextX = Mathf.Lerp(transform.position.x, targetX, laneChangeSpeed * Time.deltaTime);
            float deltaX = nextX - transform.position.x;

            Vector3 moveDelta = new Vector3(
                deltaX,
                verticalVelocity * Time.deltaTime,
                currentForwardSpeed * Time.deltaTime
            );

            characterController.Move(moveDelta);
        }

        private void HandleSwipeLeft()
        {
            if (currentLane > 0)
            {
                currentLane--;
            }
        }

        private void HandleSwipeRight()
        {
            if (currentLane < 2)
            {
                currentLane++;
            }
        }

        private void HandleSwipeUp()
        {
            if (!characterController.isGrounded) return;

            if (isSliding)
            {
                EndSlide();
            }

            verticalVelocity = jumpForce;
        }

        private void HandleSwipeDown()
        {
            if (!characterController.isGrounded)
            {
                verticalVelocity = Mathf.Min(verticalVelocity, fastFallVelocity);
            }

            StartSlide();
        }

        private void StartSlide()
        {
            slideTimer = slideDuration;
            if (isSliding) return;

            isSliding = true;
            characterController.height = originalColliderHeight * 0.5f;
            characterController.center = new Vector3(
                originalColliderCenter.x,
                originalColliderCenter.y - originalColliderHeight * 0.25f,
                originalColliderCenter.z
            );
            transform.localScale = new Vector3(
                originalLocalScale.x,
                originalLocalScale.y * 0.5f,
                originalLocalScale.z
            );
        }

        private void EndSlide()
        {
            if (!isSliding) return;

            isSliding = false;
            slideTimer = 0f;
            characterController.height = originalColliderHeight;
            characterController.center = originalColliderCenter;
            transform.localScale = originalLocalScale;
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (hit.collider.GetComponent<RunnerObstacle>() != null)
            {
                RunnerGameManager.Instance.GameOver();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<RunnerCoin>() != null)
            {
                RunnerGameManager.Instance.AddCoin();
                Destroy(other.gameObject);
            }
            else if (other.GetComponent<RunnerObstacle>() != null)
            {
                RunnerGameManager.Instance.GameOver();
            }
        }

        public void ResetPlayer()
        {
            EndSlide();

            currentLane = 1;
            currentForwardSpeed = forwardSpeed;
            verticalVelocity = 0f;

            characterController.enabled = false;
            transform.position = new Vector3(0f, 1f, 0f);
            characterController.enabled = true;
        }
    }
}
