using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Connects the scene-local GameplayBGM AudioSource in SampleScene to SettingsManager's
    /// Background Music toggle and volume slider (including while paused at Time.timeScale == 0).
    /// - Persists and restores volume immediately via PlayerPrefs on Awake so SampleScene
    ///   never blasts at volume 1.0 on scene start.
    /// - Preserves the AudioSource's Inspector-assigned Audio Resource, playOnAwake, loop,
    ///   and spatialBlend settings without overwriting them.
    /// - Stays strictly scene-scoped (no DontDestroyOnLoad) so LoadingScene remains silent.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public class GameplayBGMController : MonoBehaviour
    {
        public static GameplayBGMController ActiveInstance { get; private set; }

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

        private SettingsManager boundSettingsManager;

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
            TryBindSettingsManager();
        }

        private void Start()
        {
            TryBindSettingsManager();

            if (KidAudioManager.Instance != null)
            {
                KidAudioManager.Instance.SyncWithSceneBGM();
            }
        }

        private void Update()
        {
            // Runs even when Time.timeScale == 0 so SettingsManager created dynamically on Awake
            // is guaranteed to bind immediately with zero per-frame cost once connected.
            if (boundSettingsManager == null)
            {
                TryBindSettingsManager();
            }
        }

        private void OnDisable()
        {
            UnbindSettingsManager();
        }

        private void OnDestroy()
        {
            UnbindSettingsManager();

            if (ActiveInstance == this)
            {
                ActiveInstance = null;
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
        /// Applies BGM mute state and linear volume (0..1) immediately in real time,
        /// without modifying AudioSource.resource, clip, playOnAwake, loop, or spatialBlend.
        /// </summary>
        public void ApplyBgmSettings(bool musicEnabled, float musicVolume)
        {
            if (bgmAudioSource == null)
            {
                bgmAudioSource = GetComponent<AudioSource>();
                if (bgmAudioSource == null) return;
            }

            float clampedVolume = Mathf.Clamp01(musicVolume);
            bool effectiveMuted = !musicEnabled;

            bgmAudioSource.mute = effectiveMuted;
            bgmAudioSource.volume = effectiveMuted ? 0f : clampedVolume;

            // If unmuted while not currently playing (e.g. paused externally), resume playback
            // without touching the assigned Audio Resource/Clip or playback settings.
            if (!effectiveMuted && !bgmAudioSource.isPlaying && HasAssignedAudio)
            {
                bgmAudioSource.Play();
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
            if (sm == null)
            {
                return;
            }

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

        private void HandleMusicSettingsChanged(bool enabled, float volume)
        {
            ApplyBgmSettings(enabled, volume);
        }
    }
}
