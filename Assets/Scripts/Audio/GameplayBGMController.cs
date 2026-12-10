using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DigitDuelist
{
    /// <summary>
    /// Persistent singleton controller managing Digit Duelist's background music:
    /// - Plays "Main Menu Music.ogg" on loop while on the Main Menu / Mode Selection screens.
    /// - Switches cleanly to "Gameplay Background Music.ogg" on loop when actual gameplay begins,
    ///   stopping the Main Menu music completely.
    /// - Loops "Gameplay Background Music.ogg" automatically whenever it reaches the end of the file.
    /// - Immediately PAUSES "Gameplay Background Music.ogg" when a level is completed (preserving
    ///   exact playback position throughout the victory animation, score display, and milestone screens).
    /// - RESUMES "Gameplay Background Music.ogg" from its exact paused position when NEXT LEVEL begins,
    ///   never resetting or restarting the track across all levels (including Level 5, 10, 15, 20, ...).
    /// - Stops Gameplay music cleanly only when returning to the Main Menu or ending the session
    ///   (Game Over / LoadingScene).
    /// - Connects live to SettingsManager's Background Music toggle and volume slider
    ///   (including while paused at Time.timeScale == 0).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public class GameplayBGMController : MonoBehaviour
    {
        public enum BgmTrack
        {
            None,
            MainMenu,
            Gameplay
        }

        public static GameplayBGMController ActiveInstance { get; private set; }

        public const string MainMenuBgmResourcePath = "Audio/Main Menu Music";
        private const string MainMenuBgmFallbackPath = "Audio/Main Menu";
        public const string GameplayBgmResourcePath = "Audio/Gameplay Background Music";
        public const string DefaultBgmResourcePath = GameplayBgmResourcePath;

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

        [Header("Soundtrack Clips (Auto-Loaded from Resources/Audio)")]
        [Tooltip("Plays on the Main Menu / Mode Selection screens before gameplay begins.")]
        [SerializeField] private AudioClip mainMenuBgmClip;

        [Tooltip("Loops during gameplay, pauses on Level Complete, and resumes from the exact position on Next Level.")]
        [SerializeField] private AudioClip gameplayBgmClip;

        [Header("Mix Balance")]
        [Tooltip("Balances BGM relative to SFX so combat and answer cues remain crisp and clear.")]
        [Range(0.2f, 1f)]
        [SerializeField] private float bgmMixScale = 0.72f;

        [Tooltip("Default fade duration (unscaled seconds) when switching between Main Menu and Gameplay or stopping on Game Over.")]
        [SerializeField] private float transitionFadeDuration = 0.35f;

        private SettingsManager boundSettingsManager;
        private GameManager boundGameManager;
        private Coroutine fadeCoroutine;

        private bool musicEnabled = SettingsManager.DefaultMusicEnabled;
        private float musicVolume = SettingsManager.DefaultMusicVolume;
        private float currentFadeMultiplier = 1f;
        private bool isStoppedForEnding = false;
        private bool isPausedForLevelComplete = false;
        private bool isAudioSourcePaused = false;
        private float pausedGameplayTime = 0f;
        private BgmTrack currentTrack = BgmTrack.None;
        private BgmTrack targetTrack = BgmTrack.None;
        private bool isDuplicateInstance = false;

        public AudioSource BgmAudioSource => bgmAudioSource;
        public BgmTrack CurrentTrack => currentTrack;
        public BgmTrack TargetTrack => targetTrack;
        public bool IsPausedForLevelComplete => isPausedForLevelComplete;

        public bool HasAssignedAudio =>
            bgmAudioSource != null &&
            (mainMenuBgmClip != null ||
             gameplayBgmClip != null ||
             bgmAudioSource.resource != null ||
             bgmAudioSource.clip != null);

        private void Awake()
        {
            if (bgmAudioSource == null)
            {
                bgmAudioSource = GetComponent<AudioSource>();
            }

            // Enforce a single shared persistent BGM instance so duplicate AudioSources never play or restart music.
            if (ActiveInstance != null && ActiveInstance != this)
            {
                isDuplicateInstance = true;
                if (bgmAudioSource != null)
                {
                    bgmAudioSource.mute = true;
                    bgmAudioSource.volume = 0f;
                    if (bgmAudioSource.isPlaying) bgmAudioSource.Stop();
                }

                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            ActiveInstance = this;
            if (transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            SceneManager.sceneLoaded += HandleSceneLoaded;

            EnsureBgmClipsLoaded();

            // Immediately apply saved PlayerPrefs/SettingsManager BGM volume before first audio mix
            // so SampleScene never jumps to 1.0 when loaded from LoadingScene.
            ApplyInitialVolume();

            // Start on Main Menu Music (or Gameplay Music if entering directly into battle context).
            BgmTrack initialTrack = (GameManager.Instance != null && GameManager.Instance.IsInBattleContext)
                ? BgmTrack.Gameplay
                : BgmTrack.MainMenu;

            ApplyTrackImmediate(initialTrack, restartIfSame: false);

            // Notify KidAudioManager (if already awake) so its fallback BGM does not overlap.
            if (KidAudioManager.Instance != null)
            {
                KidAudioManager.Instance.SyncWithSceneBGM();
            }
        }

        private void OnEnable()
        {
            if (isDuplicateInstance || (ActiveInstance != null && ActiveInstance != this))
            {
                return;
            }

            if (bgmAudioSource == null)
            {
                bgmAudioSource = GetComponent<AudioSource>();
            }

            ActiveInstance = this;
            EnsureBgmClipsLoaded();
            TryBindSettingsManager();
            TryBindGameManager();
        }

        private void Start()
        {
            if (isDuplicateInstance || ActiveInstance != this) return;

            TryBindSettingsManager();
            TryBindGameManager();

            if (KidAudioManager.Instance != null)
            {
                KidAudioManager.Instance.SyncWithSceneBGM();
            }
        }

        private void Update()
        {
            if (isDuplicateInstance || ActiveInstance != this) return;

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
            if (isDuplicateInstance) return;

            StopActiveFade();
            UnbindSettingsManager();
            UnbindGameManager();
        }

        private void OnDestroy()
        {
            if (isDuplicateInstance) return;

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            StopActiveFade();
            UnbindSettingsManager();
            UnbindGameManager();

            if (ActiveInstance == this)
            {
                ActiveInstance = null;
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (isDuplicateInstance || ActiveInstance != this) return;

            // Keep LoadingScene completely silent if the application ever returns to it.
            if (string.Equals(scene.name, SceneLoader.LoadingSceneName, StringComparison.OrdinalIgnoreCase))
            {
                StopActiveFade();
                isStoppedForEnding = false;
                ClearPausedGameplayState();
                currentTrack = BgmTrack.None;
                targetTrack = BgmTrack.None;
                if (bgmAudioSource != null && bgmAudioSource.isPlaying)
                {
                    bgmAudioSource.Stop();
                }
                return;
            }

            // Re-bind managers in the loaded scene without resetting Gameplay BGM playback position.
            TryBindSettingsManager();
            TryBindGameManager();

            if (KidAudioManager.Instance != null)
            {
                KidAudioManager.Instance.SyncWithSceneBGM();
            }
        }

        private void EnsureBgmClipsLoaded()
        {
            if (bgmAudioSource != null)
            {
                // Keep 2D automatic looping enabled for continuous background playback
                bgmAudioSource.loop = true;
                bgmAudioSource.spatialBlend = 0f;
            }

            if (mainMenuBgmClip == null)
            {
                mainMenuBgmClip = Resources.Load<AudioClip>(MainMenuBgmResourcePath)
                                  ?? Resources.Load<AudioClip>(MainMenuBgmFallbackPath);
            }

            if (gameplayBgmClip == null)
            {
                gameplayBgmClip = Resources.Load<AudioClip>(GameplayBgmResourcePath);
            }
        }

        private AudioClip GetClipForTrack(BgmTrack track)
        {
            EnsureBgmClipsLoaded();
            switch (track)
            {
                case BgmTrack.MainMenu:
                    return mainMenuBgmClip;
                case BgmTrack.Gameplay:
                    return gameplayBgmClip;
                default:
                    return null;
            }
        }

        private void ClearPausedGameplayState()
        {
            isPausedForLevelComplete = false;
            isAudioSourcePaused = false;
            pausedGameplayTime = 0f;
        }

        private void ApplyTrackImmediate(BgmTrack track, bool restartIfSame)
        {
            if (bgmAudioSource == null) return;

            AudioClip clip = GetClipForTrack(track);
            targetTrack = track;
            currentTrack = track;
            isStoppedForEnding = false;
            ClearPausedGameplayState();
            currentFadeMultiplier = 1f;

            if (clip == null)
            {
                if (bgmAudioSource.isPlaying) bgmAudioSource.Stop();
                ApplyEffectiveOutputVolume();
                return;
            }

            bool clipChanged = bgmAudioSource.clip != clip;
            if (clipChanged || restartIfSame)
            {
                if (bgmAudioSource.isPlaying)
                {
                    bgmAudioSource.Stop();
                }

                bgmAudioSource.clip = clip;
                bgmAudioSource.time = 0f;
            }

            bgmAudioSource.loop = true;
            bgmAudioSource.spatialBlend = 0f;
            ApplyEffectiveOutputVolume();

            if (musicEnabled)
            {
                if (!bgmAudioSource.isPlaying)
                {
                    bgmAudioSource.Play();
                }
            }
            else if (bgmAudioSource.isPlaying)
            {
                bgmAudioSource.Stop();
            }
        }

        /// <summary>
        /// Transitions cleanly to the Main Menu background music, stopping Gameplay music if active.
        /// </summary>
        public void PlayMainMenuBGM(float fadeDuration = -1f)
        {
            SwitchToTrack(BgmTrack.MainMenu, fadeDuration);
        }

        /// <summary>
        /// Immediately pauses Gameplay Background Music on level completion while preserving its
        /// exact playback position across Level Complete, Score Display, Victory, and Milestone screens.
        /// Never stops or resets the playback position.
        /// </summary>
        public void PauseGameplayBGM()
        {
            if (bgmAudioSource == null)
            {
                bgmAudioSource = GetComponent<AudioSource>();
                if (bgmAudioSource == null) return;
            }

            EnsureBgmClipsLoaded();

            // Already paused on Gameplay BGM: preserve existing exact playback position.
            if (isPausedForLevelComplete && currentTrack == BgmTrack.Gameplay && bgmAudioSource.clip == gameplayBgmClip)
            {
                if (bgmAudioSource.isPlaying)
                {
                    pausedGameplayTime = bgmAudioSource.time;
                    bgmAudioSource.Pause();
                    isAudioSourcePaused = true;
                }
                return;
            }

            StopActiveFade();
            isPausedForLevelComplete = true;
            isStoppedForEnding = false;
            targetTrack = BgmTrack.Gameplay;

            if (gameplayBgmClip == null) return;

            // If we were still fading out of Main Menu when level completed, switch cleanly to Gameplay clip paused at 0.
            if (currentTrack != BgmTrack.Gameplay || bgmAudioSource.clip != gameplayBgmClip)
            {
                if (bgmAudioSource.isPlaying) bgmAudioSource.Stop();
                bgmAudioSource.clip = gameplayBgmClip;
                bgmAudioSource.time = 0f;
                bgmAudioSource.loop = true;
                currentTrack = BgmTrack.Gameplay;
                pausedGameplayTime = 0f;
                isAudioSourcePaused = false;
                return;
            }

            bgmAudioSource.loop = true;
            if (bgmAudioSource.isPlaying)
            {
                pausedGameplayTime = bgmAudioSource.time;
                bgmAudioSource.Pause();
                isAudioSourcePaused = true;
            }
        }

        /// <summary>
        /// Starts or resumes Gameplay Background Music on automatic loop.
        /// If paused for level completion, resumes from the exact preserved playback position via UnPause()
        /// without resetting or restarting the track.
        /// </summary>
        public void PlayGameplayBGM(float fadeDuration = -1f)
        {
            SwitchToTrack(BgmTrack.Gameplay, fadeDuration);
        }

        /// <summary>
        /// Resumes Gameplay Background Music from its exact paused position when NEXT LEVEL is clicked,
        /// or starts it cleanly when entering Gameplay from Main Menu / Game Over.
        /// </summary>
        public void ResumeGameplayBGM(float fadeInDuration = -1f)
        {
            PlayGameplayBGM(fadeInDuration);
        }

        private void ResumePausedGameplayTrack()
        {
            if (bgmAudioSource == null || gameplayBgmClip == null) return;

            StopActiveFade();
            isPausedForLevelComplete = false;
            isStoppedForEnding = false;
            currentTrack = BgmTrack.Gameplay;
            targetTrack = BgmTrack.Gameplay;
            bgmAudioSource.loop = true;
            bgmAudioSource.spatialBlend = 0f;

            // Keep paused while muted so unmuting later resumes from the exact preserved position.
            if (!musicEnabled)
            {
                currentFadeMultiplier = 1f;
                ApplyEffectiveOutputVolume();
                return;
            }

            currentFadeMultiplier = 1f;
            ApplyEffectiveOutputVolume();

            if (isAudioSourcePaused)
            {
                bgmAudioSource.UnPause();
                isAudioSourcePaused = false;

                // Safety fallback if the audio backend cleared the paused state (e.g., audio device reset).
                if (!bgmAudioSource.isPlaying)
                {
                    float safeTime = (gameplayBgmClip.length > 0.05f && pausedGameplayTime < gameplayBgmClip.length - 0.02f)
                        ? Mathf.Max(0f, pausedGameplayTime)
                        : 0f;
                    bgmAudioSource.time = safeTime;
                    bgmAudioSource.Play();
                }
                return;
            }

            if (!bgmAudioSource.isPlaying)
            {
                float safeTime = (gameplayBgmClip.length > 0.05f && pausedGameplayTime > 0f && pausedGameplayTime < gameplayBgmClip.length - 0.02f)
                    ? pausedGameplayTime
                    : 0f;
                bgmAudioSource.time = safeTime;
                bgmAudioSource.Play();
            }
        }

        /// <summary>
        /// Switches playback to the requested BGM track, pausing/resuming Gameplay BGM without
        /// resetting playback position across level transitions, and stopping old tracks cleanly
        /// only when switching between Main Menu and Gameplay.
        /// </summary>
        private void SwitchToTrack(BgmTrack desiredTrack, float fadeDuration = -1f)
        {
            if (bgmAudioSource == null)
            {
                bgmAudioSource = GetComponent<AudioSource>();
                if (bgmAudioSource == null) return;
            }

            AudioClip desiredClip = GetClipForTrack(desiredTrack);
            if (desiredClip == null) return;

            // Exact pause/resume path for Gameplay BGM when advancing to NEXT LEVEL.
            if (desiredTrack == BgmTrack.Gameplay &&
                currentTrack == BgmTrack.Gameplay &&
                bgmAudioSource.clip == desiredClip &&
                !isStoppedForEnding &&
                (isPausedForLevelComplete || isAudioSourcePaused))
            {
                ResumePausedGameplayTrack();
                return;
            }

            bool alreadyPlayingSameClip =
                currentTrack == desiredTrack &&
                targetTrack == desiredTrack &&
                !isStoppedForEnding &&
                !isPausedForLevelComplete &&
                !isAudioSourcePaused &&
                bgmAudioSource.clip == desiredClip &&
                bgmAudioSource.isPlaying &&
                fadeCoroutine == null;

            bool alreadyTransitioningToTarget =
                targetTrack == desiredTrack &&
                !isStoppedForEnding &&
                !isPausedForLevelComplete &&
                fadeCoroutine != null;

            bool alreadyPreparedWhileMuted =
                !musicEnabled &&
                currentTrack == desiredTrack &&
                targetTrack == desiredTrack &&
                !isStoppedForEnding &&
                !isPausedForLevelComplete &&
                bgmAudioSource.clip == desiredClip;

            if (alreadyPlayingSameClip || alreadyTransitioningToTarget || alreadyPreparedWhileMuted)
            {
                bgmAudioSource.loop = true;
                return;
            }

            bool wasStopped = isStoppedForEnding || isPausedForLevelComplete || isAudioSourcePaused || !bgmAudioSource.isPlaying;
            bool isDifferentTrack = currentTrack != desiredTrack || bgmAudioSource.clip != desiredClip;

            targetTrack = desiredTrack;
            isStoppedForEnding = false;
            ClearPausedGameplayState();

            float totalFade = fadeDuration >= 0f ? fadeDuration : transitionFadeDuration;
            StopActiveFade();

            // If music is disabled, immediately stop old track and swap clip so unmuting plays the right track.
            if (!musicEnabled)
            {
                if (bgmAudioSource.isPlaying)
                {
                    bgmAudioSource.Stop();
                }

                bgmAudioSource.clip = desiredClip;
                bgmAudioSource.time = 0f;
                bgmAudioSource.loop = true;
                currentTrack = desiredTrack;
                currentFadeMultiplier = 1f;
                ApplyEffectiveOutputVolume();
                return;
            }

            if (!gameObject.activeInHierarchy || totalFade <= 0.01f)
            {
                ApplyTrackImmediate(desiredTrack, restartIfSame: wasStopped || isDifferentTrack);
                return;
            }

            if (isDifferentTrack && !wasStopped && bgmAudioSource.isPlaying)
            {
                float halfFade = Mathf.Max(0.05f, totalFade * 0.5f);
                fadeCoroutine = StartCoroutine(SwitchTrackFadeRoutine(desiredTrack, desiredClip, halfFade, halfFade));
                return;
            }

            // Stopped (e.g. after Game Over / returning to Main Menu from paused LevelComplete): assign and fade in cleanly.
            bgmAudioSource.Stop();
            bgmAudioSource.clip = desiredClip;
            bgmAudioSource.time = 0f;
            bgmAudioSource.loop = true;
            currentTrack = desiredTrack;
            currentFadeMultiplier = 0f;
            ApplyEffectiveOutputVolume();
            bgmAudioSource.Play();

            fadeCoroutine = StartCoroutine(FadeRoutine(0f, 1f, totalFade, stopOnComplete: false));
        }

        /// <summary>
        /// Smoothly fades out and stops BGM when a gameplay session actually ends (Game Over / Defeat)
        /// so defeat audio plays cleanly without clashing.
        /// </summary>
        public void FadeOutAndStop(float duration = -1f)
        {
            if (bgmAudioSource == null) return;

            if (isStoppedForEnding && (fadeCoroutine != null || !bgmAudioSource.isPlaying))
            {
                return;
            }

            isStoppedForEnding = true;
            ClearPausedGameplayState();
            float fadeTime = duration >= 0f ? duration : transitionFadeDuration;

            StopActiveFade();
            if (!gameObject.activeInHierarchy || fadeTime <= 0.01f || !bgmAudioSource.isPlaying)
            {
                currentFadeMultiplier = 0f;
                bgmAudioSource.volume = 0f;
                bgmAudioSource.Stop();
                return;
            }

            fadeCoroutine = StartCoroutine(FadeRoutine(currentFadeMultiplier, 0f, fadeTime, stopOnComplete: true));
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
        /// Never unpauses Gameplay BGM while paused on the Level Complete / Score screen.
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

            // Resume playback when unmuted during active gameplay/menus (never while stopped for Game Over or paused on Level Complete)
            if (musicEnabled && !isStoppedForEnding && !isPausedForLevelComplete && fadeCoroutine == null && !bgmAudioSource.isPlaying)
            {
                if (isAudioSourcePaused && currentTrack == BgmTrack.Gameplay && bgmAudioSource.clip == gameplayBgmClip)
                {
                    ResumePausedGameplayTrack();
                    return;
                }

                BgmTrack trackToResume = targetTrack != BgmTrack.None ? targetTrack : BgmTrack.MainMenu;
                AudioClip clip = GetClipForTrack(trackToResume);
                if (clip != null)
                {
                    if (bgmAudioSource.clip != clip)
                    {
                        bgmAudioSource.clip = clip;
                        bgmAudioSource.time = 0f;
                    }

                    currentTrack = trackToResume;
                    targetTrack = trackToResume;
                    currentFadeMultiplier = 1f;
                    bgmAudioSource.loop = true;
                    ApplyEffectiveOutputVolume();
                    bgmAudioSource.Play();
                }
            }
        }

        private void ApplyEffectiveOutputVolume()
        {
            if (bgmAudioSource == null) return;

            bool effectiveMuted = !musicEnabled;
            bgmAudioSource.mute = effectiveMuted;
            bgmAudioSource.volume = effectiveMuted ? 0f : (musicVolume * bgmMixScale * currentFadeMultiplier);
        }

        private IEnumerator SwitchTrackFadeRoutine(BgmTrack nextTrack, AudioClip nextClip, float fadeOutDuration, float fadeInDuration)
        {
            // 1. Fade out previous track completely
            float startMult = currentFadeMultiplier;
            float elapsed = 0f;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeOutDuration);
                currentFadeMultiplier = Mathf.Lerp(startMult, 0f, t);
                ApplyEffectiveOutputVolume();
                yield return null;
            }

            currentFadeMultiplier = 0f;
            ApplyEffectiveOutputVolume();

            // 2. Stop previous track and switch to new track
            if (bgmAudioSource != null)
            {
                bgmAudioSource.Stop();
                bgmAudioSource.clip = nextClip;
                bgmAudioSource.time = 0f;
                bgmAudioSource.loop = true;
                currentTrack = nextTrack;

                if (!musicEnabled)
                {
                    currentFadeMultiplier = 1f;
                    ApplyEffectiveOutputVolume();
                    fadeCoroutine = null;
                    yield break;
                }

                bgmAudioSource.Play();
            }

            // 3. Fade in new track
            elapsed = 0f;
            while (elapsed < fadeInDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / fadeInDuration);
                currentFadeMultiplier = Mathf.Lerp(0f, 1f, t);
                ApplyEffectiveOutputVolume();
                yield return null;
            }

            currentFadeMultiplier = 1f;
            ApplyEffectiveOutputVolume();
            fadeCoroutine = null;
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

            // Sync immediately with the GameManager's current state upon binding
            HandleGameStateChanged(boundGameManager.CurrentState);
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
                case GameState.GameOver:
                    FadeOutAndStop(transitionFadeDuration);
                    break;

                case GameState.LevelComplete:
                    // Pause Gameplay BGM immediately and preserve its exact playback position
                    // across the Level Complete, Score Display, Victory, and Milestone screens.
                    PauseGameplayBGM();
                    break;

                case GameState.Gameplay:
                case GameState.Paused:
                    // Resume from the exact paused position when NEXT LEVEL begins,
                    // or start fresh when entering Gameplay from Main Menu / Game Over.
                    PlayGameplayBGM(transitionFadeDuration);
                    break;

                case GameState.MainMenu:
                case GameState.ModeSelection:
                    PlayMainMenuBGM(transitionFadeDuration);
                    break;

                case GameState.Settings:
                    if (boundGameManager != null && boundGameManager.PreviousState == GameState.LevelComplete)
                    {
                        PauseGameplayBGM();
                    }
                    else if (boundGameManager != null && boundGameManager.IsInBattleContext)
                    {
                        PlayGameplayBGM(transitionFadeDuration);
                    }
                    else
                    {
                        PlayMainMenuBGM(transitionFadeDuration);
                    }
                    break;

                case GameState.LoadGame:
                    // Transitional state that immediately routes to Gameplay or ModeSelection.
                    break;
            }
        }
    }
}
