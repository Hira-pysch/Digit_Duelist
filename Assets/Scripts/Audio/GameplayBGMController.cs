using System.Collections;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Controls the scene-local GameplayBGM AudioSource in SampleScene:
    /// - Plays "In-Game-Background.ogg" continuously on loop during active gameplay.
    /// - Connects live to SettingsManager's Background Music toggle and volume slider
    ///   (including while paused at Time.timeScale == 0).
    /// - Persists and restores volume immediately via PlayerPrefs on Awake so SampleScene
    ///   never blasts at volume 1.0 on scene load.
    /// - Smoothly fades out and stops when the duel ends (Victory / Defeat) and cleanly
    ///   resumes when a new match begins.
    /// - Stays strictly scene-scoped (no DontDestroyOnLoad) so LoadingScene remains silent.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public class GameplayBGMController : MonoBehaviour
    {
        public static GameplayBGMController ActiveInstance { get; private set; }

        public const string DefaultBgmResourcePath = "Audio/In-Game-Background";
        private const string FallbackBgmResourcePath = "Audio/In-Game Background";

        /// <summary>
        /// True when a dedicated GameplayBGMController with a valid AudioSource and assigned
        /// Audio Resource/Clip is active in the current scene.
        /// </summary>
        public static bool HasActiveSceneBGM =>
            ActiveInstance != null &&
            ActiveInstance.isActiveAndEnabled &&
            ActiveInstance.HasAssignedAudio;

        [Header("Scene BGM Reference")]
        [Tooltip("AudioSource on GameplayBGM. Auto-resolved from this GameObject if left unassigned.")]
        [SerializeField] private AudioSource bgmAudioSource;

        [Header("Mix Balance")]
        [Tooltip("Balances BGM relative to SFX so combat and answer cues remain crisp and clear.")]
        [Range(0.2f, 1f)]
        [SerializeField] private float bgmMixScale = 0.72f;

        [Tooltip("Default fade duration (unscaled seconds) when stopping on Victory/Defeat or resuming gameplay.")]
        [SerializeField] private float transitionFadeDuration = 0.35f;

        private SettingsManager boundSettingsManager;
        private GameManager boundGameManager;
        private Coroutine fadeCoroutine;

        private bool musicEnabled = SettingsManager.DefaultMusicEnabled;
        private float musicVolume = SettingsManager.DefaultMusicVolume;
        private float currentFadeMultiplier = 1f;
        private bool isStoppedForEnding = false;

        public AudioSource BgmAudioSource => bgmAudioSource;

        public bool HasAssignedAudio =>
            bgmAudioSource != null &&
            (bgmAudioSource.resource != null || bgmAudioSource.clip != null);

        private void Awake()
        {
            if (bgmAudioSource == null)
            {
                bgmAudioSource = GetComponent<AudioSource>();
            }

            ActiveInstance = this;
            EnsureInGameBackgroundClip();

            // Immediately apply saved PlayerPrefs/SettingsManager BGM volume before first audio mix
            // so SampleScene never jumps to 1.0 when loaded from LoadingScene.
            ApplyInitialVolume();

            // Notify KidAudioManager (if already awake) so its procedural fallback BGM does not overlap.
            if (KidAudioManager.Instance != null)
            {
                KidAudioManager.Instance.SyncWithSceneBGM();
            }
        }

        private void OnEnable()
        {
            if (bgmAudioSource == null)
            {
                bgmAudioSource = GetComponent<AudioSource>();
            }

            ActiveInstance = this;
            EnsureInGameBackgroundClip();
            TryBindSettingsManager();
            TryBindGameManager();
        }

        private void Start()
        {
            TryBindSettingsManager();
            TryBindGameManager();

            if (KidAudioManager.Instance != null)
            {
                KidAudioManager.Instance.SyncWithSceneBGM();
            }
        }

        private void Update()
        {
            // Runs even when Time.timeScale == 0 so managers created dynamically on Awake
            // bind immediately with zero per-frame cost once connected.
            if (boundSettingsManager == null)
            {
                TryBindSettingsManager();
            }

            if (boundGameManager == null)
            {
                TryBindGameManager();
            }
        }

        private void OnDisable()
        {
            StopActiveFade();
            UnbindSettingsManager();
            UnbindGameManager();
        }

        private void OnDestroy()
        {
            StopActiveFade();
            UnbindSettingsManager();
            UnbindGameManager();

            if (ActiveInstance == this)
            {
                ActiveInstance = null;
            }
        }

        private void EnsureInGameBackgroundClip()
        {
            if (bgmAudioSource == null) return;

            // Keep 2D looping enabled for continuous background playback
            bgmAudioSource.loop = true;
            bgmAudioSource.spatialBlend = 0f;

            // Load "In-Game-Background.ogg" from Resources/Audio if not already assigned in Inspector
            if (bgmAudioSource.resource == null && bgmAudioSource.clip == null)
            {
                AudioClip bgmClip = Resources.Load<AudioClip>(DefaultBgmResourcePath)
                                    ?? Resources.Load<AudioClip>(FallbackBgmResourcePath);
                if (bgmClip != null)
                {
                    bgmAudioSource.clip = bgmClip;
                }
            }
        }

        /// <summary>
        /// Smoothly fades out and stops BGM when a duel/game ends (Victory or Defeat)
        /// so ending sound effects play cleanly without clashing.
        /// </summary>
        public void FadeOutAndStop(float duration = -1f)
        {
            if (bgmAudioSource == null) return;

            isStoppedForEnding = true;
            float fadeTime = duration >= 0f ? duration : transitionFadeDuration;

            StopActiveFade();
            if (!gameObject.activeInHierarchy || fadeTime <= 0.01f || !bgmAudioSource.isPlaying)
            {
                currentFadeMultiplier = 0f;
                bgmAudioSource.volume = 0f;
                if (bgmAudioSource.isPlaying) bgmAudioSource.Stop();
                return;
            }

            fadeCoroutine = StartCoroutine(FadeRoutine(currentFadeMultiplier, 0f, fadeTime, stopOnComplete: true));
        }

        /// <summary>
        /// Cleanly resumes looping In-Game-Background music when gameplay starts or restarts.
        /// </summary>
        public void ResumeGameplayBGM(float fadeInDuration = -1f)
        {
            if (bgmAudioSource == null)
            {
                bgmAudioSource = GetComponent<AudioSource>();
                if (bgmAudioSource == null) return;
            }

            EnsureInGameBackgroundClip();
            bool wasStopped = isStoppedForEnding || !bgmAudioSource.isPlaying;
            isStoppedForEnding = false;

            if (!musicEnabled || !HasAssignedAudio)
            {
                currentFadeMultiplier = 1f;
                ApplyEffectiveOutputVolume();
                return;
            }

            if (!bgmAudioSource.isPlaying)
            {
                bgmAudioSource.loop = true;
                bgmAudioSource.Play();
            }

            float fadeTime = fadeInDuration >= 0f ? fadeInDuration : transitionFadeDuration;
            StopActiveFade();

            if (wasStopped && gameObject.activeInHierarchy && fadeTime > 0.01f)
            {
                currentFadeMultiplier = 0f;
                ApplyEffectiveOutputVolume();
                fadeCoroutine = StartCoroutine(FadeRoutine(0f, 1f, fadeTime, stopOnComplete: false));
            }
            else
            {
                currentFadeMultiplier = 1f;
                ApplyEffectiveOutputVolume();
            }
        }

        /// <summary>
        /// Re-reads the current music toggle and volume from SettingsManager (or PlayerPrefs)
        /// and applies them immediately to the GameplayBGM AudioSource.
        /// </summary>
        public void RefreshFromSettings()
        {
            if (boundSettingsManager != null)
            {
                ApplyBgmSettings(boundSettingsManager.MusicEnabled, boundSettingsManager.MusicVolume);
                return;
            }

            ApplyInitialVolume();
        }

        /// <summary>
        /// Applies BGM mute state and linear volume (0..1) immediately in real time
        /// (works even while Time.timeScale == 0 in Pause/Settings).
        /// </summary>
        public void ApplyBgmSettings(bool enabled, float volume)
        {
            if (bgmAudioSource == null)
            {
                bgmAudioSource = GetComponent<AudioSource>();
                if (bgmAudioSource == null) return;
            }

            musicEnabled = enabled;
            musicVolume = Mathf.Clamp01(volume);

            ApplyEffectiveOutputVolume();

            // Resume playback when unmuted during active gameplay/menus (not while stopped for Victory/Defeat)
            if (musicEnabled && !isStoppedForEnding && !bgmAudioSource.isPlaying && HasAssignedAudio)
            {
                bgmAudioSource.loop = true;
                bgmAudioSource.Play();
            }
        }

        private void ApplyEffectiveOutputVolume()
        {
            if (bgmAudioSource == null) return;

            bool effectiveMuted = !musicEnabled;
            bgmAudioSource.mute = effectiveMuted;
            bgmAudioSource.volume = effectiveMuted ? 0f : (musicVolume * bgmMixScale * currentFadeMultiplier);
        }

        private IEnumerator FadeRoutine(float fromMult, float toMult, float duration, bool stopOnComplete)
        {
            float elapsed = 0f;
            currentFadeMultiplier = fromMult;
            ApplyEffectiveOutputVolume();

            while (elapsed < duration)
            {
                // Unscaled delta ensures smooth transitions even while paused
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                currentFadeMultiplier = Mathf.Lerp(fromMult, toMult, t);
                ApplyEffectiveOutputVolume();
                yield return null;
            }

            currentFadeMultiplier = toMult;
            ApplyEffectiveOutputVolume();

            if (stopOnComplete && bgmAudioSource != null && bgmAudioSource.isPlaying)
            {
                bgmAudioSource.Stop();
            }

            fadeCoroutine = null;
        }

        private void StopActiveFade()
        {
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
                fadeCoroutine = null;
            }
        }

        private void ApplyInitialVolume()
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm != null)
            {
                ApplyBgmSettings(sm.MusicEnabled, sm.MusicVolume);
                return;
            }

            bool savedEnabled = PlayerPrefs.GetInt(
                SettingsManager.KeyMusicEnabled,
                SettingsManager.DefaultMusicEnabled ? 1 : 0) == 1;
            float savedVolume = PlayerPrefs.GetFloat(
                SettingsManager.KeyMusicVolume,
                SettingsManager.DefaultMusicVolume);

            ApplyBgmSettings(savedEnabled, savedVolume);
        }

        private void TryBindSettingsManager()
        {
            SettingsManager sm = SettingsManager.Instance ?? FindAnyObjectByType<SettingsManager>();
            if (sm == null) return;

            if (boundSettingsManager == sm)
            {
                ApplyBgmSettings(sm.MusicEnabled, sm.MusicVolume);
                return;
            }

            UnbindSettingsManager();

            boundSettingsManager = sm;
            boundSettingsManager.OnMusicSettingsChanged += HandleMusicSettingsChanged;
            ApplyBgmSettings(boundSettingsManager.MusicEnabled, boundSettingsManager.MusicVolume);
        }

        private void UnbindSettingsManager()
        {
            if (boundSettingsManager != null)
            {
                boundSettingsManager.OnMusicSettingsChanged -= HandleMusicSettingsChanged;
                boundSettingsManager = null;
            }
        }

        private void TryBindGameManager()
        {
            GameManager gm = GameManager.Instance ?? FindAnyObjectByType<GameManager>();
            if (gm == null || boundGameManager == gm) return;

            UnbindGameManager();

            boundGameManager = gm;
            boundGameManager.OnStateChanged += HandleGameStateChanged;
        }

        private void UnbindGameManager()
        {
            if (boundGameManager != null)
            {
                boundGameManager.OnStateChanged -= HandleGameStateChanged;
                boundGameManager = null;
            }
        }

        private void HandleMusicSettingsChanged(bool enabled, float volume)
        {
            ApplyBgmSettings(enabled, volume);
        }

        private void HandleGameStateChanged(GameState newState)
        {
            switch (newState)
            {
                case GameState.LevelComplete:
                case GameState.GameOver:
                    FadeOutAndStop(transitionFadeDuration);
                    break;

                case GameState.Gameplay:
                case GameState.MainMenu:
                case GameState.ModeSelection:
                    if (isStoppedForEnding || (bgmAudioSource != null && !bgmAudioSource.isPlaying && musicEnabled))
                    {
                        ResumeGameplayBGM(transitionFadeDuration);
                    }
                    break;
            }
        }
    }
}
