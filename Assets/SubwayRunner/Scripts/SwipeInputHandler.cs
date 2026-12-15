using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace SubwayRunner
{
    public class SwipeInputHandler : MonoBehaviour
    {
        [Header("Swipe Settings")]
        [SerializeField] private float minSwipeDistance = 50f;

        public event Action OnSwipeLeft;
        public event Action OnSwipeRight;
        public event Action OnSwipeUp;
        public event Action OnSwipeDown;

        private Vector2 startTouchPosition;
        private bool isTrackingSwipe;

        private void Update()
        {
            HandleKeyboardInput();
            HandlePointerAndTouchInput();
        }

        private void HandleKeyboardInput()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame)
            {
                OnSwipeLeft?.Invoke();
            }
            else if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
            {
                OnSwipeRight?.Invoke();
            }
            else if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            {
                OnSwipeUp?.Invoke();
            }
            else if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame)
            {
                OnSwipeDown?.Invoke();
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            {
                OnSwipeLeft?.Invoke();
            }
            else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            {
                OnSwipeRight?.Invoke();
            }
            else if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            {
                OnSwipeUp?.Invoke();
            }
            else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            {
                OnSwipeDown?.Invoke();
            }
#endif
        }

        private void HandlePointerAndTouchInput()
        {
#if ENABLE_INPUT_SYSTEM
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var primaryTouch = touchscreen.primaryTouch;

                if (primaryTouch.press.wasPressedThisFrame)
                {
                    startTouchPosition = primaryTouch.position.ReadValue();
                    isTrackingSwipe = true;
                }
                else if (isTrackingSwipe && primaryTouch.press.isPressed)
                {
                    Vector2 currentPosition = primaryTouch.position.ReadValue();
                    EvaluateSwipe(currentPosition - startTouchPosition);
                }
                else if (primaryTouch.press.wasReleasedThisFrame)
                {
                    isTrackingSwipe = false;
                }
            }

            // Mouse drag fallback for convenient testing in the Unity Editor
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    startTouchPosition = mouse.position.ReadValue();
                    isTrackingSwipe = true;
                }
                else if (isTrackingSwipe && mouse.leftButton.isPressed)
                {
                    Vector2 currentPosition = mouse.position.ReadValue();
                    EvaluateSwipe(currentPosition - startTouchPosition);
                }
                else if (mouse.leftButton.wasReleasedThisFrame)
                {
                    isTrackingSwipe = false;
                }
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);

                if (touch.phase == TouchPhase.Began)
                {
                    startTouchPosition = touch.position;
                    isTrackingSwipe = true;
                }
                else if (isTrackingSwipe && (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary))
                {
                    EvaluateSwipe(touch.position - startTouchPosition);
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    isTrackingSwipe = false;
                }
            }
            else if (Input.GetMouseButtonDown(0))
            {
                startTouchPosition = Input.mousePosition;
                isTrackingSwipe = true;
            }
            else if (isTrackingSwipe && Input.GetMouseButton(0))
            {
                EvaluateSwipe((Vector2)Input.mousePosition - startTouchPosition);
            }
            else if (Input.GetMouseButtonUp(0))
            {
                isTrackingSwipe = false;
            }
#endif
        }

        private void EvaluateSwipe(Vector2 delta)
        {
            if (delta.magnitude < minSwipeDistance) return;

            isTrackingSwipe = false;

            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                if (delta.x > 0f)
                {
                    OnSwipeRight?.Invoke();
                }
                else
                {
                    OnSwipeLeft?.Invoke();
                }
            }
            else
            {
                if (delta.y > 0f)
                {
                    OnSwipeUp?.Invoke();
                }
                else
                {
                    OnSwipeDown?.Invoke();
                }
            }
        }
    }
}
