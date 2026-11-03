using UnityEngine;

namespace AppleCatch
{
    /// <summary>
    /// Zarządza efektami dźwiękowymi w grze (Game Feel / Audio Feedback).
    /// Obsługuje opcjonalne przypisanie AudioClipów w Inspektorze.
    /// Posiada wbudowany generator dźwięków proceduralnych (fallback), dzięki czemu
    /// gra odtwarza satysfakcjonujące efekty dźwiękowe nawet przed zaimportowaniem plików audio.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [DefaultExecutionOrder(-60)]
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        [Header("Dźwięki Rozgrywki (AudioClip)")]
        [Tooltip("Dźwięk udanego kliknięcia w jabłko (pop / crunch / plink).")]
        [SerializeField] private AudioClip appleClickSound;

        [Tooltip("Dźwięk błędu przy kliknięciu w szyszkę (przeszkodę).")]
        [SerializeField] private AudioClip pineconeErrorSound;

        [Tooltip("Dźwięk utraty życia / spadnięcia jabłka na ziemię.")]
        [SerializeField] private AudioClip missSound;

        [Tooltip("Dźwięk zakończenia gry (Game Over).")]
        [SerializeField] private AudioClip gameOverSound;

        [Header("Ustawienia Audio")]
        [Range(0f, 1f)]
        [SerializeField] private float sfxVolume = 0.85f;

        [Tooltip("Losowe zróżnicowanie wysokości tonu (pitch), zapobiegające powtarzalności dźwięków.")]
        [Range(0f, 0.25f)]
        [SerializeField] private float pitchVariation = 0.08f;

        [Tooltip("Czy generować proceduralne dźwięki w pamięci, gdy pole AudioClip w Inspektorze jest puste?")]
        [SerializeField] private bool useProceduralAudioFallback = true;

        private AudioSource audioSource;

        // Klipy wygenerowane proceduralnie (fallback)
        private AudioClip proceduralAppleClip;
        private AudioClip proceduralPineconeClip;
        private AudioClip proceduralGameOverClip;
        private AudioClip proceduralMissClip;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            audioSource = GetComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.loop = false;

            if (useProceduralAudioFallback)
            {
                GenerateProceduralClips();
            }
        }

        // ==========================================
        // Publiczne Metody Odtwarzania
        // ==========================================

        /// <summary>
        /// Odtwarza dźwięk udanego kliknięcia/zebrania jabłka (z losowym pitch).
        /// </summary>
        public void PlayAppleClickSound()
        {
            AudioClip clip = appleClickSound != null ? appleClickSound : proceduralAppleClip;
            PlayClipWithPitchVariation(clip, sfxVolume, 1.0f);
        }

        /// <summary>
        /// Odtwarza dźwięk błędu/kary po kliknięciu w szyszkę.
        /// </summary>
        public void PlayPineconeErrorSound()
        {
            AudioClip clip = pineconeErrorSound != null ? pineconeErrorSound : proceduralPineconeClip;
            PlayClipWithPitchVariation(clip, sfxVolume, 0.95f);
        }

        /// <summary>
        /// Odtwarza dźwięk przegapienia jabłka (spadek na ziemię).
        /// </summary>
        public void PlayMissSound()
        {
            AudioClip clip = missSound != null ? missSound : (proceduralMissClip ?? proceduralPineconeClip);
            PlayClipWithPitchVariation(clip, sfxVolume * 0.9f, 0.85f);
        }

        /// <summary>
        /// Odtwarza dźwięk końca gry (GameOver).
        /// </summary>
        public void PlayGameOverSound()
        {
            AudioClip clip = gameOverSound != null ? gameOverSound : proceduralGameOverClip;
            PlayClip(clip, sfxVolume);
        }

        /// <summary>
        /// Uniwersalne odtwarzanie dźwięku z losową wariacją tonu (pitch).
        /// </summary>
        public void PlayClipWithPitchVariation(AudioClip clip, float volume, float basePitch = 1.0f)
        {
            if (clip == null || audioSource == null) return;

            float randomPitch = basePitch + Random.Range(-pitchVariation, pitchVariation);
            audioSource.pitch = Mathf.Clamp(randomPitch, 0.5f, 2.0f);
            audioSource.PlayOneShot(clip, volume);
        }

        /// <summary>
        /// Odtwarzanie dźwięku ze standardowym tonem.
        /// </summary>
        public void PlayClip(AudioClip clip, float volume)
        {
            if (clip == null || audioSource == null) return;

            audioSource.pitch = 1.0f;
            audioSource.PlayOneShot(clip, volume);
        }

        // ==========================================
        // Proceduralny Syntezator Efektów Dźwiękowych
        // ==========================================

        private void GenerateProceduralClips()
        {
            proceduralAppleClip = CreateToneClip("Proc_ApplePop", 0.08f, 44100, (t, dur) =>
            {
                // Przyjemny, szybko wznoszący się 'pop' (550Hz -> 880Hz) z miękkim zanikiem
                float freq = Mathf.Lerp(550f, 950f, t / dur);
                float env = 1f - Mathf.Pow(t / dur, 0.6f);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env;
            });

            proceduralPineconeClip = CreateToneClip("Proc_PineconeBuzz", 0.18f, 44100, (t, dur) =>
            {
                // Niski, basowy 'thud' z lekkim przesterem (160Hz -> 75Hz)
                float freq = Mathf.Lerp(160f, 75f, t / dur);
                float env = 1f - (t / dur);
                float raw = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.35f * Mathf.Sin(4f * Mathf.PI * freq * t);
                return Mathf.Clamp(raw * 1.4f, -1f, 1f) * env;
            });

            proceduralMissClip = CreateToneClip("Proc_MissBoop", 0.14f, 44100, (t, dur) =>
            {
                // Krótki opadający 'boop' (320Hz -> 180Hz)
                float freq = Mathf.Lerp(320f, 180f, t / dur);
                float env = 1f - (t / dur);
                return Mathf.Sin(2f * Mathf.PI * freq * t) * env;
            });

            proceduralGameOverClip = CreateToneClip("Proc_GameOver", 0.45f, 44100, (t, dur) =>
            {
                // Klasyczny opadający arpeggio/dźwięk końca gry (480Hz -> 180Hz)
                float freq = Mathf.Lerp(480f, 180f, Mathf.Pow(t / dur, 0.7f));
                float env = 1f - (t / dur);
                float vibrato = 1f + 0.08f * Mathf.Sin(2f * Mathf.PI * 12f * t);
                return Mathf.Sin(2f * Mathf.PI * freq * vibrato * t) * env;
            });
        }

        private AudioClip CreateToneClip(string clipName, float durationSeconds, int sampleRate, System.Func<float, float, float> sampleFunc)
        {
            int totalSamples = Mathf.FloorToInt(sampleRate * durationSeconds);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                samples[i] = sampleFunc(t, durationSeconds);
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
