using System;
using System.Collections.Generic;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Central sound effects & fallback audio manager for Digit Duelist.
    /// Integrates all renamed .ogg sound effect files from Resources/Audio:
    /// - Correct-Answer.ogg / Incorrect-Answer.ogg (Answering system)
    /// - Hit.ogg (Player damage received)
    /// - Sword Clanking 0_1, 2, 3, (4), 5, 6, 7, 8, 9.ogg (Non-repeating randomized combat sword clashes)
    /// - Victory.ogg / Defeat.ogg (One-shot game ending audio)
    /// Falls back cleanly to procedural audio if any optional asset is missing, while respecting
    /// SettingsManager's SFX/Music toggles and volume sliders.
    /// </summary>
    public class KidAudioManager : MonoBehaviour
    {
        public static KidAudioManager Instance { get; private set; }

        private const string ResourceAudioFolder = "Audio/";

        private static readonly string[] SwordClashResourceNames = new string[]
        {
            "Sword Clanking 0_1",
            "Sword Clanking 2",
            "Sword Clanking 3",
            "Sword Clanking 4",
            "Sword Clanking 5",
            "Sword Clanking 6",
            "Sword Clanking 7",
            "Sword Clanking 8",
            "Sword Clanking 9"
        };

        [Header("Audio Sources")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource swordClashSource;
        [SerializeField] private AudioSource hitSource;
        [SerializeField] private AudioSource endingSource;

        [Header("Custom Audio Clips (Auto-Loaded from Resources/Audio)")]
        [SerializeField] private AudioClip customMainMenuMusic;
        [SerializeField] private AudioClip customBackgroundMusic;
        [SerializeField] private AudioClip customCorrectChime;
        [SerializeField] private AudioClip customWrongBoing;
        [SerializeField] private AudioClip customPlayerHit;
        [SerializeField] private AudioClip[] customSwordClashClips;
        [SerializeField] private AudioClip customVictoryClip;
        [SerializeField] private AudioClip customDefeatClip;
        [SerializeField] private AudioClip customStreakFanfare;
        [SerializeField] private AudioClip customBubblePop;
        [SerializeField] private AudioClip customFreezeSound;
        [SerializeField] private AudioClip customButtonClick;
        [SerializeField] private AudioClip customEyeCareChime;

        [Header("Volume Settings (0.0 to 1.0)")]
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.80f;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.70f;
        [SerializeField] private bool sfxMuted = false;
        [SerializeField] private bool musicMuted = false;

        [Header("SFX Balance & Overlap Prevention")]
        [Range(0.2f, 1f)] [SerializeField] private float answerSfxScale = 0.92f;
        [Range(0.2f, 1f)] [SerializeField] private float hitSfxScale = 0.95f;
        [Range(0.2f, 1f)] [SerializeField] private float swordClashSfxScale = 0.86f;
        [Range(0.2f, 1f)] [SerializeField] private float endingSfxScale = 0.95f;
        [SerializeField] private float swordClashMinCooldown = 0.10f;
        [SerializeField] private float answerSfxMinCooldown = 0.08f;

        // Loaded .ogg clip arrays & anti-repetition shuffle bag
        private readonly List<AudioClip> loadedSwordClashClips = new List<AudioClip>(9);
        private readonly List<int> swordClashBag = new List<int>(9);
        private int lastSwordClashIndex = -1;
        private float lastSwordClashTime = -10f;
        private float lastAnswerSfxTime = -10f;
        private float lastHitSfxTime = -10f;
        private bool isFallbackBgmPausedForLevelComplete = false;

        // Cached procedural fallback clips (used only for UI/spells or if an .ogg is missing)
        private AudioClip proceduralMusic;
        private AudioClip proceduralChime;
        private AudioClip proceduralBoing;
        private AudioClip proceduralFanfare;
        private AudioClip proceduralBubblePop;
        private AudioClip proceduralFreeze;
        private AudioClip proceduralClick;
        private AudioClip proceduralEyeCareChime;

        private const int SampleRate = 44100;

        public float SfxVolume
        {
            get => sfxVolume;
            set
            {
                sfxVolume = Mathf.Clamp01(value);
                ApplySfxSourceVolumes();
                PlayerPrefs.SetFloat("KidAudio_SFXVolume", sfxVolume);
            }
        }

        public float MusicVolume
        {
            get => musicVolume;
            set
            {
                musicVolume = Mathf.Clamp01(value);
                if (musicSource != null && !GameplayBGMController.HasActiveSceneBGM)
                {
                    musicSource.volume = musicMuted ? 0f : musicVolume;
                }
                PlayerPrefs.SetFloat("KidAudio_MusicVolume", musicVolume);
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            EnsureAudioSources();
            LoadProjectOggAudioAssets();
            GenerateProceduralClips();
            HookSettingsManager();
            StartBackgroundMusic();
        }

        private void Start()
        {
            HookSettingsManager();
            StartBackgroundMusic();
        }

        private void OnDestroy()
        {
            if (SettingsManager.Instance != null)
            {
                SettingsManager.Instance.OnMusicSettingsChanged -= HandleMusicSettingsChanged;
                SettingsManager.Instance.OnSfxSettingsChanged -= HandleSfxSettingsChanged;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleGameStateChanged;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Loads all renamed .ogg sound effect files from Assets/Resources/Audio using their exact filenames.
        /// Preserves any clips already assigned manually in the Inspector.
        /// </summary>
        private void LoadProjectOggAudioAssets()
        {
            if (customMainMenuMusic == null)
            {
                customMainMenuMusic = Resources.Load<AudioClip>(ResourceAudioFolder + "Main Menu Music")
                                      ?? Resources.Load<AudioClip>(ResourceAudioFolder + "Main Menu");
            }

            if (customBackgroundMusic == null)
            {
                customBackgroundMusic = Resources.Load<AudioClip>(ResourceAudioFolder + "Gameplay Background Music");
            }

            if (customCorrectChime == null)
            {
                customCorrectChime = Resources.Load<AudioClip>(ResourceAudioFolder + "Correct-Answer");
            }

            if (customWrongBoing == null)
            {
                customWrongBoing = Resources.Load<AudioClip>(ResourceAudioFolder + "Incorrect-Answer");
            }

            if (customPlayerHit == null)
            {
                customPlayerHit = Resources.Load<AudioClip>(ResourceAudioFolder + "Hit");
            }

            if (customVictoryClip == null)
            {
                customVictoryClip = Resources.Load<AudioClip>(ResourceAudioFolder + "Victory");
            }

            if (customDefeatClip == null)
            {
                customDefeatClip = Resources.Load<AudioClip>(ResourceAudioFolder + "Defeat");
            }

            loadedSwordClashClips.Clear();

            if (customSwordClashClips != null && customSwordClashClips.Length > 0)
            {
                for (int i = 0; i < customSwordClashClips.Length; i++)
                {
                    if (customSwordClashClips[i] != null)
                    {
                        loadedSwordClashClips.Add(customSwordClashClips[i]);
                    }
                }
            }

            if (loadedSwordClashClips.Count == 0)
            {
                for (int i = 0; i < SwordClashResourceNames.Length; i++)
                {
                    AudioClip clip = Resources.Load<AudioClip>(ResourceAudioFolder + SwordClashResourceNames[i]);
                    if (clip != null)
                    {
                        loadedSwordClashClips.Add(clip);
                    }
                }

                if (loadedSwordClashClips.Count > 0)
                {
                    customSwordClashClips = loadedSwordClashClips.ToArray();
                }
            }

            RefillSwordClashBag();
        }

        private void RefillSwordClashBag()
        {
            swordClashBag.Clear();
            int count = loadedSwordClashClips.Count;
            if (count == 0) return;

            for (int i = 0; i < count; i++)
            {
                swordClashBag.Add(i);
            }

            // Fisher-Yates shuffle
            for (int i = swordClashBag.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                int temp = swordClashBag[i];
                swordClashBag[i] = swordClashBag[j];
                swordClashBag[j] = temp;
            }

            // Prevent the next bag's first clip from repeating the previous bag's last clip
            if (count > 1 && swordClashBag[0] == lastSwordClashIndex)
            {
                int swapIdx = UnityEngine.Random.Range(1, count);
                int temp = swordClashBag[0];
                swordClashBag[0] = swordClashBag[swapIdx];
                swordClashBag[swapIdx] = temp;
            }
        }

        private void HookSettingsManager()
        {
            SettingsManager sm = SettingsManager.Instance ?? FindAnyObjectByType<SettingsManager>();
            if (sm != null)
            {
                sm.OnMusicSettingsChanged -= HandleMusicSettingsChanged;
                sm.OnMusicSettingsChanged += HandleMusicSettingsChanged;
                sm.OnSfxSettingsChanged -= HandleSfxSettingsChanged;
                sm.OnSfxSettingsChanged += HandleSfxSettingsChanged;

                HandleMusicSettingsChanged(sm.MusicEnabled, sm.MusicVolume);
                HandleSfxSettingsChanged(sm.SfxEnabled, sm.SfxVolume);
            }
            else
            {
                LoadVolumePreferences();
            }
        }

        /// <summary>
        /// Yields fallback BGM playback whenever a dedicated scene GameplayBGMController
        /// is active so two BGM tracks never overlap, while keeping all SFX intact.
        /// </summary>
        public void SyncWithSceneBGM()
        {
            if (musicSource == null) return;

            if (GameplayBGMController.HasActiveSceneBGM)
            {
                musicSource.volume = 0f;
                if (musicSource.isPlaying)
                {
                    musicSource.Stop();
                }
            }
        }

        private void HandleMusicSettingsChanged(bool enabled, float volume)
        {
            musicMuted = !enabled;
            musicVolume = volume;
            if (musicSource != null)
            {
                if (GameplayBGMController.HasActiveSceneBGM)
                {
                    musicSource.volume = 0f;
                    if (musicSource.isPlaying)
                    {
                        musicSource.Stop();
                    }
                    return;
                }

                musicSource.volume = musicMuted ? 0f : musicVolume;
                if (enabled && !musicSource.isPlaying && !isFallbackBgmPausedForLevelComplete)
                {
                    musicSource.UnPause();
                    if (!musicSource.isPlaying && musicSource.clip != null)
                    {
                        musicSource.Play();
                    }
                }
                else if (!enabled && musicSource.isPlaying)
                {
                    musicSource.Pause();
                }
            }
        }

        private void HandleSfxSettingsChanged(bool enabled, float volume)
        {
            sfxMuted = !enabled;
            sfxVolume = volume;
            ApplySfxSourceVolumes();
        }

        private void ApplySfxSourceVolumes()
        {
            float baseVol = sfxMuted ? 0f : sfxVolume;

            if (sfxSource != null)
            {
                sfxSource.mute = sfxMuted;
                sfxSource.volume = baseVol;
            }

            if (swordClashSource != null)
            {
                swordClashSource.mute = sfxMuted;
                swordClashSource.volume = baseVol * swordClashSfxScale;
            }

            if (hitSource != null)
            {
                hitSource.mute = sfxMuted;
                hitSource.volume = baseVol * hitSfxScale;
            }

            if (endingSource != null)
            {
                endingSource.mute = sfxMuted;
                endingSource.volume = baseVol * endingSfxScale;
            }
        }

        private void StartBackgroundMusic()
        {
            if (musicSource == null) return;

            if (GameplayBGMController.HasActiveSceneBGM)
            {
                musicSource.volume = 0f;
                if (musicSource.isPlaying)
                {
                    musicSource.Stop();
                }
                return;
            }

            AudioClip clipToPlay = ResolveFallbackBgmClip();
            bool clipChanged = clipToPlay != null && musicSource.clip != clipToPlay;
            if (clipChanged)
            {
                isFallbackBgmPausedForLevelComplete = false;
                musicSource.Stop();
                musicSource.clip = clipToPlay;
                musicSource.time = 0f;
                musicSource.loop = true;
            }

            HookGameManagerForFallbackBGM();

            SettingsManager sm = SettingsManager.Instance;
            bool shouldPlay = sm == null ? true : sm.MusicEnabled;
            float vol = sm == null ? musicVolume : sm.MusicVolume;

            musicSource.volume = shouldPlay ? vol : 0f;
            musicSource.loop = true;

            if (isFallbackBgmPausedForLevelComplete) return;

            if (shouldPlay && !musicSource.isPlaying && musicSource.clip != null)
            {
                musicSource.UnPause();
                if (!musicSource.isPlaying)
                {
                    musicSource.Play();
                }
            }
        }

        private AudioClip ResolveFallbackBgmClip()
        {
            GameManager gm = GameManager.Instance;
            bool inGameplaySession = gm != null &&
                (gm.IsInBattleContext ||
                 gm.CurrentState == GameState.LevelComplete ||
                 (gm.CurrentState == GameState.Settings && gm.PreviousState == GameState.LevelComplete));
            if (inGameplaySession)
            {
                return customBackgroundMusic != null ? customBackgroundMusic : proceduralMusic;
            }

            if (customMainMenuMusic != null) return customMainMenuMusic;
            return customBackgroundMusic != null ? customBackgroundMusic : proceduralMusic;
        }

        private void HookGameManagerForFallbackBGM()
        {
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                gm.OnStateChanged -= HandleGameStateChanged;
                gm.OnStateChanged += HandleGameStateChanged;
            }
        }

        private void HandleGameStateChanged(GameState newState)
        {
            if (musicSource == null || GameplayBGMController.HasActiveSceneBGM) return;

            if (newState == GameState.GameOver)
            {
                isFallbackBgmPausedForLevelComplete = false;
                if (musicSource.isPlaying) musicSource.Stop();
                return;
            }

            if (newState == GameState.LevelComplete)
            {
                isFallbackBgmPausedForLevelComplete = true;
                if (musicSource.isPlaying) musicSource.Pause();
                return;
            }

            if (newState == GameState.LoadGame) return;

            isFallbackBgmPausedForLevelComplete = false;
            StartBackgroundMusic();
        }

        private void EnsureAudioSources()
        {
            if (sfxSource == null)
            {
                sfxSource = Create2DAudioSource(loop: false);
            }

            if (musicSource == null)
            {
                musicSource = Create2DAudioSource(loop: true);
            }

            if (swordClashSource == null)
            {
                swordClashSource = Create2DAudioSource(loop: false);
            }

            if (hitSource == null)
            {
                hitSource = Create2DAudioSource(loop: false);
            }

            if (endingSource == null)
            {
                endingSource = Create2DAudioSource(loop: false);
            }

            ApplySfxSourceVolumes();
            musicSource.volume = musicMuted ? 0f : musicVolume;
        }

        private AudioSource Create2DAudioSource(bool loop)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        private void LoadVolumePreferences()
        {
            sfxEnabledFallback();
            ApplySfxSourceVolumes();
        }

        private void sfxEnabledFallback()
        {
            sfxMuted = PlayerPrefs.GetInt(SettingsManager.KeySfxEnabled, SettingsManager.DefaultSfxEnabled ? 1 : 0) == 0;
            sfxVolume = PlayerPrefs.GetFloat(SettingsManager.KeySfxVolume, SettingsManager.DefaultSfxVolume);
            musicMuted = PlayerPrefs.GetInt(SettingsManager.KeyMusicEnabled, SettingsManager.DefaultMusicEnabled ? 1 : 0) == 0;
            musicVolume = PlayerPrefs.GetFloat(SettingsManager.KeyMusicVolume, SettingsManager.DefaultMusicVolume);
        }

        #region Public Playback API

        public void PlayEyeCareChime()
        {
            PlayClip(customEyeCareChime != null ? customEyeCareChime : proceduralEyeCareChime, 0.85f);
        }

        /// <summary>
        /// Plays Correct-Answer.ogg whenever the player selects the correct answer.
        /// </summary>
        public void PlayCorrectAnswer()
        {
            if (Time.unscaledTime - lastAnswerSfxTime < answerSfxMinCooldown) return;
            lastAnswerSfxTime = Time.unscaledTime;
            PlayClip(customCorrectChime != null ? customCorrectChime : proceduralChime, answerSfxScale);
        }

        /// <summary>
        /// Plays Incorrect-Answer.ogg whenever the player selects an incorrect answer.
        /// </summary>
        public void PlayWrongAnswer()
        {
            if (Time.unscaledTime - lastAnswerSfxTime < answerSfxMinCooldown) return;
            lastAnswerSfxTime = Time.unscaledTime;
            PlayClip(customWrongBoing != null ? customWrongBoing : proceduralBoing, answerSfxScale);
        }

        /// <summary>
        /// Plays Hit.ogg ONLY when the enemy's strike successfully lands and decreases player health.
        /// </summary>
        public void PlayPlayerHit()
        {
            if (sfxMuted || hitSource == null) return;
            if (Time.unscaledTime - lastHitSfxTime < 0.08f) return;
            lastHitSfxTime = Time.unscaledTime;

            AudioClip clip = customPlayerHit != null ? customPlayerHit : proceduralBoing;
            if (clip == null) return;

            hitSource.Stop();
            hitSource.clip = clip;
            hitSource.pitch = 1f;
            hitSource.volume = sfxVolume * hitSfxScale;
            hitSource.Play();
        }

        /// <summary>
        /// Randomly selects one of the Sword Clanking .ogg clips (0_1, 2, 3, [4], 5, 6, 7, 8, 9)
        /// without immediate repeats and prevents overlapping sword-clashing sounds from playing simultaneously.
        /// </summary>
        public void PlaySwordClash()
        {
            if (sfxMuted || swordClashSource == null) return;
            if (Time.unscaledTime - lastSwordClashTime < swordClashMinCooldown) return;

            if (loadedSwordClashClips.Count == 0)
            {
                LoadProjectOggAudioAssets();
            }

            if (loadedSwordClashClips.Count == 0) return;

            if (swordClashBag.Count == 0)
            {
                RefillSwordClashBag();
            }

            int nextIdx = swordClashBag[0];
            swordClashBag.RemoveAt(0);

            if (loadedSwordClashClips.Count > 1 && nextIdx == lastSwordClashIndex)
            {
                nextIdx = (nextIdx + 1) % loadedSwordClashClips.Count;
            }

            lastSwordClashIndex = nextIdx;
            lastSwordClashTime = Time.unscaledTime;

            AudioClip clashClip = loadedSwordClashClips[nextIdx];
            if (clashClip == null) return;

            // Dedicated non-overlapping source: ensures only one sword-clank plays at a time
            swordClashSource.Stop();
            swordClashSource.clip = clashClip;
            swordClashSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            swordClashSource.volume = sfxVolume * swordClashSfxScale;
            swordClashSource.Play();
        }

        /// <summary>
        /// Plays Victory.ogg once when the player wins/completes the duel.
        /// </summary>
        public void PlayVictory()
        {
            PlayEndingClip(customVictoryClip != null ? customVictoryClip : proceduralFanfare);
        }

        /// <summary>
        /// Plays Defeat.ogg once when the player's health reaches zero / loses the duel.
        /// </summary>
        public void PlayDefeat()
        {
            PlayEndingClip(customDefeatClip != null ? customDefeatClip : proceduralBoing);
        }

        /// <summary>
        /// Stops any currently playing Victory/Defeat clip (e.g. when starting the next duel).
        /// </summary>
        public void StopEndingAudio()
        {
            if (endingSource != null && endingSource.isPlaying)
            {
                endingSource.Stop();
            }
        }

        public void PlayStreakFanfare()
        {
            PlayClip(customStreakFanfare != null ? customStreakFanfare : proceduralFanfare, 0.78f);
        }

        public void PlayBubbleShield()
        {
            PlayClip(customBubblePop != null ? customBubblePop : proceduralBubblePop, 0.85f);
        }

        public void PlayFreezeSpell()
        {
            PlayClip(customFreezeSound != null ? customFreezeSound : proceduralFreeze, 0.85f);
        }

        public void PlayButtonClick()
        {
            PlayClip(customButtonClick != null ? customButtonClick : proceduralClick, 0.72f);
        }

        private void PlayEndingClip(AudioClip clip)
        {
            if (sfxMuted || endingSource == null || clip == null) return;

            endingSource.Stop();
            endingSource.clip = clip;
            endingSource.pitch = 1f;
            endingSource.volume = sfxVolume * endingSfxScale;
            endingSource.Play();
        }

        private void PlayClip(AudioClip clip, float scale = 1f)
        {
            if (sfxMuted || clip == null || sfxSource == null) return;
            sfxSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * scale));
        }

        #endregion

        #region Procedural Audio Synthesis (Fallbacks for UI / Spells)

        private void GenerateProceduralClips()
        {
            proceduralChime = CreateArpeggioChime("KidChime", new float[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.45f);
            proceduralBoing = CreateCartoonBoing("KidBoing", 340f, 120f, 0.45f);
            proceduralFanfare = CreateTriumphFanfare("KidFanfare", 0.65f);
            proceduralBubblePop = CreateBubblePop("KidBubble", 0.22f);
            proceduralFreeze = CreateSparkleFreeze("KidFreeze", 0.5f);
            proceduralClick = CreateSoftClick("KidClick", 0.08f);
            proceduralEyeCareChime = CreateEyeCareGentleChime("KidEyeCareChime", 1.2f);
            proceduralMusic = CreateGentleFantasyBGM("KidFantasyBGM", 6.4f);
        }

        private AudioClip CreateEyeCareGentleChime(string name, float duration)
        {
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];
            float[] chordFreqs = new float[] { 523.25f, 659.25f, 783.99f, 1046.50f };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / totalSamples;
                float envelope = Mathf.Exp(-norm * 3.8f);

                float wave = 0f;
                for (int c = 0; c < chordFreqs.Length; c++)
                {
                    float delay = c * 0.08f;
                    if (t >= delay)
                    {
                        float localT = t - delay;
                        float noteEnv = Mathf.Exp(-localT * 3.2f);
                        wave += Mathf.Sin(2f * Mathf.PI * chordFreqs[c] * localT) * noteEnv;
                        wave += 0.35f * Mathf.Sin(4f * Mathf.PI * chordFreqs[c] * localT) * noteEnv;
                    }
                }

                samples[i] = (wave / chordFreqs.Length) * envelope * 0.75f;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateGentleFantasyBGM(string name, float duration)
        {
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            float[] melody = new float[]
            {
                293.66f, 349.23f, 440.00f, 523.25f,
                392.00f, 440.00f, 349.23f, 293.66f,
                261.63f, 329.63f, 392.00f, 523.25f,
                440.00f, 392.00f, 349.23f, 293.66f
            };

            float noteDuration = duration / melody.Length;
            int noteSamples = Mathf.CeilToInt(SampleRate * noteDuration);

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                int noteIdx = Mathf.Clamp(i / noteSamples, 0, melody.Length - 1);
                float freq = melody[noteIdx];

                float noteLocalT = (i % noteSamples) / (float)SampleRate;
                float noteEnv = Mathf.Exp(-noteLocalT * 4.2f) * Mathf.Sin(Mathf.Clamp01(noteLocalT * 120f) * Mathf.PI * 0.5f);

                float s1 = Mathf.Sin(2f * Mathf.PI * freq * t);
                float s2 = 0.35f * Mathf.Sin(4f * Mathf.PI * freq * t);
                float s3 = 0.18f * Mathf.Sin(6f * Mathf.PI * freq * t);

                float edgeFade = 1f;
                float edgeSamples = SampleRate * 0.05f;
                if (i < edgeSamples) edgeFade = i / edgeSamples;
                else if (i > totalSamples - edgeSamples) edgeFade = (totalSamples - i) / edgeSamples;

                samples[i] = (s1 + s2 + s3) * noteEnv * edgeFade * 0.40f;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateArpeggioChime(string name, float[] freqs, float duration)
        {
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];
            float noteDuration = duration / freqs.Length;
            int noteSamples = Mathf.CeilToInt(SampleRate * noteDuration);

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                int noteIndex = Mathf.Clamp(i / noteSamples, 0, freqs.Length - 1);
                float freq = freqs[noteIndex];

                float noteT = (i % noteSamples) / (float)noteSamples;
                float envelope = Mathf.Exp(-noteT * 3.5f);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
                float overtone = 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);

                samples[i] = (wave + overtone) * envelope * 0.7f;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateCartoonBoing(string name, float startFreq, float endFreq, float duration)
        {
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / totalSamples;

                float currentFreq = Mathf.Lerp(startFreq, endFreq, norm * norm);
                float vibrato = Mathf.Sin(2f * Mathf.PI * 18f * t) * (1f - norm) * 25f;
                float freqWithVibrato = Mathf.Max(50f, currentFreq + vibrato);

                float wave = Mathf.Sin(2f * Mathf.PI * freqWithVibrato * t);
                float envelope = Mathf.Sin(norm * Mathf.PI * 0.5f) * Mathf.Exp(-norm * 2.8f);

                samples[i] = wave * envelope * 0.65f;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateTriumphFanfare(string name, float duration)
        {
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];
            float[] chordFreqs = new float[] { 392f, 523.25f, 659.25f, 783.99f };

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / totalSamples;
                float wave = 0f;

                foreach (float f in chordFreqs)
                {
                    wave += Mathf.Sin(2f * Mathf.PI * f * t);
                }
                wave /= chordFreqs.Length;

                float tremolo = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 12f * t);
                float envelope = Mathf.Sin(Mathf.Clamp01(norm * 4f) * Mathf.PI * 0.5f) * (1f - norm * 0.7f);

                samples[i] = wave * tremolo * envelope * 0.8f;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateBubblePop(string name, float duration)
        {
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / totalSamples;

                float freq = Mathf.Lerp(450f, 1300f, norm);
                float wave = Mathf.Sin(2f * Mathf.PI * freq * t);
                float envelope = Mathf.Exp(-norm * 8f);

                samples[i] = wave * envelope * 0.75f;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateSparkleFreeze(string name, float duration)
        {
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / totalSamples;

                float highChime1 = Mathf.Sin(2f * Mathf.PI * 1760f * t);
                float highChime2 = Mathf.Sin(2f * Mathf.PI * 2637f * t);
                float chime = (highChime1 + highChime2) * 0.5f;

                float envelope = Mathf.Sin(norm * Mathf.PI) * (1f - norm * 0.5f);
                samples[i] = chime * envelope * 0.5f;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private AudioClip CreateSoftClick(string name, float duration)
        {
            int totalSamples = Mathf.CeilToInt(SampleRate * duration);
            float[] samples = new float[totalSamples];

            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / SampleRate;
                float norm = (float)i / totalSamples;
                float wave = Mathf.Sin(2f * Mathf.PI * 800f * t);
                float envelope = Mathf.Exp(-norm * 25f);
                samples[i] = wave * envelope * 0.5f;
            }

            AudioClip clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        #endregion
    }
}
