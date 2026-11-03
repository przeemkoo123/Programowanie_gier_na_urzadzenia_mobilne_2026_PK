using System;
using System.Collections;
using UnityEngine;

namespace AppleCatch
{
    /// <summary>
    /// Odpowiada za mikro-feedback audiowizualny (Game Feel / 'Juice'):
    /// - Płynny efekt animacji 'pop' (powiększenie i zniknięcie) z czystym Lerpem.
    /// - Drżenie kamery (Camera Shake) przy omyłkowym kliknięciu w szyszkę lub utracie życia.
    /// - Lekki błysk ekranu (Damage Flash) przy otrzymaniu kary.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class JuiceEffects : MonoBehaviour
    {
        public static JuiceEffects Instance { get; private set; }

        [Header("Konfiguracja Camera Shake")]
        [Tooltip("Kamera poddawana efektowi drżenia (jeśli pusta, wyszuka Camera.main).")]
        [SerializeField] private Camera targetCamera;

        [Tooltip("Domyślny czas trwania drżenia kamery w sekundach.")]
        [SerializeField] private float defaultShakeDuration = 0.22f;

        [Tooltip("Domyślna siła/amplituda drżenia kamery.")]
        [SerializeField] private float defaultShakeMagnitude = 0.28f;

        [Header("Konfiguracja Efektu Pop")]
        [Tooltip("Mnożnik powiększenia (punch scale) podczas kliknięcia w jabłko.")]
        [SerializeField] private float defaultPopPunchScale = 1.35f;

        [Tooltip("Czas trwania animacji pop w sekundach.")]
        [SerializeField] private float defaultPopDuration = 0.16f;

        private Vector3 originalCameraLocalPos;
        private Coroutine activeShakeRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            EnsureCameraReference();
        }

        private void Start()
        {
            EnsureCameraReference();
        }

        private void EnsureCameraReference()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (targetCamera != null)
            {
                originalCameraLocalPos = targetCamera.transform.localPosition;
            }
        }

        // ==========================================
        // 1. Camera Shake (Drżenie kamery)
        // ==========================================

        /// <summary>
        /// Wywołuje drżenie kamery o domyślnych parametrach.
        /// </summary>
        public void TriggerCameraShake()
        {
            TriggerCameraShake(defaultShakeDuration, defaultShakeMagnitude);
        }

        /// <summary>
        /// Wywołuje drżenie kamery o zadanym czasie trwania i sile.
        /// </summary>
        /// <param name="duration">Czas trwania w sekundach.</param>
        /// <param name="magnitude">Maksymalne wychylenie kamery.</param>
        public void TriggerCameraShake(float duration, float magnitude)
        {
            EnsureCameraReference();
            if (targetCamera == null) return;

            if (activeShakeRoutine != null)
            {
                StopCoroutine(activeShakeRoutine);
                targetCamera.transform.localPosition = originalCameraLocalPos;
            }

            activeShakeRoutine = StartCoroutine(CameraShakeRoutine(duration, magnitude));
        }

        private IEnumerator CameraShakeRoutine(float duration, float magnitude)
        {
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                // Wygaszanie siły drżenia (damper od 1 do 0)
                float damper = 1f - progress;
                float damperSq = damper * damper;

                // Losowe przesunięcie w płaszczyźnie 2D
                float offsetX = UnityEngine.Random.Range(-1f, 1f) * magnitude * damperSq;
                float offsetY = UnityEngine.Random.Range(-1f, 1f) * magnitude * damperSq;

                targetCamera.transform.localPosition = new Vector3(
                    originalCameraLocalPos.x + offsetX,
                    originalCameraLocalPos.y + offsetY,
                    originalCameraLocalPos.z
                );

                yield return null;
            }

            targetCamera.transform.localPosition = originalCameraLocalPos;
            activeShakeRoutine = null;
        }

        // ==========================================
        // 2. Efekt Pop (Punch Scale i zniknięcie)
        // ==========================================

        /// <summary>
        /// Animuje obiekt z efektem 'pop' (szybkie powiększenie i zniknięcie z płynnym Lerpem w C#).
        /// </summary>
        /// <param name="target">Transform animowanego obiektu.</param>
        /// <param name="onComplete">Opcjonalne wywołanie zwrotne po zakończeniu (np. Destroy obiektu).</param>
        public void PlayPopEffect(Transform target, Action onComplete = null)
        {
            PlayPopEffect(target, defaultPopPunchScale, defaultPopDuration, onComplete);
        }

        /// <summary>
        /// Animuje obiekt z efektem 'pop' o niestandardowej skali i czasie trwania.
        /// </summary>
        public void PlayPopEffect(Transform target, float punchScaleMultiplier, float duration, Action onComplete = null)
        {
            if (target == null)
            {
                onComplete?.Invoke();
                return;
            }

            StartCoroutine(PopRoutine(target, punchScaleMultiplier, duration, onComplete));
        }

        private IEnumerator PopRoutine(Transform target, float punchScaleMultiplier, float duration, Action onComplete)
        {
            if (target == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            Vector3 startScale = target.localScale;
            Vector3 peakScale = startScale * punchScaleMultiplier;
            SpriteRenderer sr = target.GetComponent<SpriteRenderer>();
            Color startColor = (sr != null) ? sr.color : Color.white;

            float punchTime = duration * 0.35f;
            float shrinkTime = Mathf.Max(0.01f, duration - punchTime);

            // Faza 1: Szybki punch (powiększenie z krzywą wygładzania EaseOut)
            float elapsed = 0f;
            while (elapsed < punchTime)
            {
                if (target == null) yield break;

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / punchTime);
                float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);

                target.localScale = Vector3.Lerp(startScale, peakScale, easeOut);
                yield return null;
            }

            // Faza 2: Skurczenie do zera ze zniknięciem alpha
            elapsed = 0f;
            while (elapsed < shrinkTime)
            {
                if (target == null) yield break;

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / shrinkTime);
                float easeIn = t * t;

                target.localScale = Vector3.Lerp(peakScale, Vector3.zero, easeIn);

                if (sr != null)
                {
                    Color c = startColor;
                    c.a = Mathf.Lerp(startColor.a, 0f, t);
                    sr.color = c;
                }

                yield return null;
            }

            onComplete?.Invoke();
        }

        /// <summary>
        /// Krótkie powiększenie elementu UI (np. licznika punktów) po zdobyciu punktu.
        /// </summary>
        public void PunchScaleUI(RectTransform uiElement, float punchScale = 1.25f, float duration = 0.15f)
        {
            if (uiElement == null) return;
            StartCoroutine(UIPunchRoutine(uiElement, punchScale, duration));
        }

        private IEnumerator UIPunchRoutine(RectTransform rt, float punchScale, float duration)
        {
            if (rt == null) yield break;

            Vector3 baseScale = Vector3.one;
            Vector3 targetScale = baseScale * punchScale;
            float halfDuration = duration * 0.5f;

            float elapsed = 0f;
            while (elapsed < halfDuration)
            {
                if (rt == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / halfDuration);
                rt.localScale = Vector3.Lerp(baseScale, targetScale, Mathf.Sin(t * Mathf.PI * 0.5f));
                yield return null;
            }

            elapsed = 0f;
            while (elapsed < halfDuration)
            {
                if (rt == null) yield break;
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / halfDuration);
                rt.localScale = Vector3.Lerp(targetScale, baseScale, t * t);
                yield return null;
            }

            if (rt != null) rt.localScale = baseScale;
        }
    }
}
