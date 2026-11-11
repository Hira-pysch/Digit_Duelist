using System;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Central manager for Game & Comfort Settings:
    /// 1. Audio (Music & SFX toggles and volume sliders)
    /// 2. Eye Care Reminder (20-20-20 rule, intervals, sound, auto-pause)
    /// 3. Display & Visual Comfort (Brightness, UI Scale, Text Size, Screen Effects)
    /// 4. Reduced Flashing Effects (Protects young eyes from strobes and harsh flashes)
    /// Persists all values in PlayerPrefs and dispatches immediate change events.
    /// </summary>
    public class SettingsManager : MonoBehaviour
    {
        public static SettingsManager Instance { get; private set; }

        #region PlayerPrefs Keys Constants
        private const string KeyMusicEnabled = "Settings_MusicEnabled";
        private const string KeyMusicVolume = "Settings_MusicVolume";
        private const string KeySfxEnabled = "Settings_SFXEnabled";
        private const string KeySfxVolume = "Settings_SFXVolume";

        private const string KeyEyeCareEnabled = "Settings_EyeCareEnabled";
        private const string KeyEyeCareInterval = "Settings_EyeCareInterval";
        private const string KeyEyeCareSound = "Settings_EyeCareSound";
        private const string KeyEyeCareAutoPause = "Settings_EyeCareAutoPause";

        private const string KeyBrightness = "Settings_Brightness";
        private const string KeyUiScale = "Settings_UIScale";
        private const string KeyTextSize = "Settings_TextSize";
        private const string KeyReduceScreenEffects = "Settings_ReduceScreenEffects";
        private const string KeyReduceFlashing = "Settings_ReduceFlashing";
        #endregion

        #region Default Values
        public const bool DefaultMusicEnabled = true;
        public const float DefaultMusicVolume = 0.70f;
        public const bool DefaultSfxEnabled = true;
        public const float DefaultSfxVolume = 0.80f;

        public const bool DefaultEyeCareEnabled = true;
        public const int DefaultEyeCareInterval = 20; // 20 minutes
        public const bool DefaultEyeCareSound = true;
        public const bool DefaultEyeCareAutoPause = true;

        public const float DefaultBrightness = 1.00f; // 100%
        public const int DefaultUiScale = 1;         // 0 = Small (85%), 1 = Medium (100%), 2 = Large (115%)
        public const int DefaultTextSize = 1;        // 0 = Small, 1 = Medium, 2 = Large
        public const bool DefaultReduceScreenEffects = true;
        public const bool DefaultReduceFlashing = true; // Default ON to protect children
        #endregion

        #region Runtime State
        [Header("Audio Settings")]
        [SerializeField] private bool musicEnabled = DefaultMusicEnabled;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = DefaultMusicVolume;
        [SerializeField] private bool sfxEnabled = DefaultSfxEnabled;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = DefaultSfxVolume;

        [Header("Eye Care Reminder Settings")]
        [SerializeField] private bool eyeCareEnabled = DefaultEyeCareEnabled;
        [SerializeField] private int eyeCareIntervalMinutes = DefaultEyeCareInterval;
        [SerializeField] private bool eyeCareSoundEnabled = DefaultEyeCareSound;
        [SerializeField] private bool eyeCareAutoPause = DefaultEyeCareAutoPause;

        [Header("Display & Visual Comfort Settings")]
        [Range(0.5f, 1f)] [SerializeField] private float brightnessLevel = DefaultBrightness;
        [SerializeField] private int uiScaleIndex = DefaultUiScale;
        [SerializeField] private int textSizeIndex = DefaultTextSize;
        [SerializeField] private bool reduceScreenEffects = DefaultReduceScreenEffects;
        [SerializeField] private bool reduceFlashing = DefaultReduceFlashing;
        #endregion

        #region Events
        public event Action<bool, float> OnMusicSettingsChanged;
        public event Action<bool, float> OnSfxSettingsChanged;
        public event Action<bool, int, bool, bool> OnEyeCareSettingsChanged;
        public event Action<float> OnBrightnessChanged;
        public event Action<int> OnUiScaleChanged;
        public event Action<int> OnTextSizeChanged;
        public event Action<bool> OnReduceScreenEffectsChanged;
        public event Action<bool> OnReduceFlashingChanged;
        public event Action OnSettingsReset;
        #endregion

        #region Public Properties with Immediate Persistence & Dispatch

        public bool MusicEnabled
        {
            get => musicEnabled;
            set
            {
                if (musicEnabled == value) return;
                musicEnabled = value;
                PlayerPrefs.SetInt(KeyMusicEnabled, musicEnabled ? 1 : 0);
                PlayerPrefs.Save();
                OnMusicSettingsChanged?.Invoke(musicEnabled, musicVolume);
            }
        }

        public float MusicVolume
        {
            get => musicVolume;
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(musicVolume, clamped)) return;
                musicVolume = clamped;
                PlayerPrefs.SetFloat(KeyMusicVolume, musicVolume);
                PlayerPrefs.Save();
                OnMusicSettingsChanged?.Invoke(musicEnabled, musicVolume);
            }
        }

        public bool SfxEnabled
        {
            get => sfxEnabled;
            set
            {
                if (sfxEnabled == value) return;
                sfxEnabled = value;
                PlayerPrefs.SetInt(KeySfxEnabled, sfxEnabled ? 1 : 0);
                PlayerPrefs.Save();
                OnSfxSettingsChanged?.Invoke(sfxEnabled, sfxVolume);
            }
        }

        public float SfxVolume
        {
            get => sfxVolume;
            set
            {
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Approximately(sfxVolume, clamped)) return;
                sfxVolume = clamped;
                PlayerPrefs.SetFloat(KeySfxVolume, sfxVolume);
                PlayerPrefs.Save();
                OnSfxSettingsChanged?.Invoke(sfxEnabled, sfxVolume);
            }
        }

        public bool EyeCareEnabled
        {
            get => eyeCareEnabled;
            set
            {
                if (eyeCareEnabled == value) return;
                eyeCareEnabled = value;
                PlayerPrefs.SetInt(KeyEyeCareEnabled, eyeCareEnabled ? 1 : 0);
                PlayerPrefs.Save();
                OnEyeCareSettingsChanged?.Invoke(eyeCareEnabled, eyeCareIntervalMinutes, eyeCareSoundEnabled, eyeCareAutoPause);
            }
        }

        public int EyeCareIntervalMinutes
        {
            get => eyeCareIntervalMinutes;
            set
            {
                // Supported intervals: 15, 20, 30 minutes
                int valid = (value == 15 || value == 30) ? value : 20;
                if (eyeCareIntervalMinutes == valid) return;
                eyeCareIntervalMinutes = valid;
                PlayerPrefs.SetInt(KeyEyeCareInterval, eyeCareIntervalMinutes);
                PlayerPrefs.Save();
                OnEyeCareSettingsChanged?.Invoke(eyeCareEnabled, eyeCareIntervalMinutes, eyeCareSoundEnabled, eyeCareAutoPause);
            }
        }

        public bool EyeCareSoundEnabled
        {
            get => eyeCareSoundEnabled;
            set
            {
                if (eyeCareSoundEnabled == value) return;
                eyeCareSoundEnabled = value;
                PlayerPrefs.SetInt(KeyEyeCareSound, eyeCareSoundEnabled ? 1 : 0);
                PlayerPrefs.Save();
                OnEyeCareSettingsChanged?.Invoke(eyeCareEnabled, eyeCareIntervalMinutes, eyeCareSoundEnabled, eyeCareAutoPause);
            }
        }

        public bool EyeCareAutoPause
        {
            get => eyeCareAutoPause;
            set
            {
                if (eyeCareAutoPause == value) return;
                eyeCareAutoPause = value;
                PlayerPrefs.SetInt(KeyEyeCareAutoPause, eyeCareAutoPause ? 1 : 0);
                PlayerPrefs.Save();
                OnEyeCareSettingsChanged?.Invoke(eyeCareEnabled, eyeCareIntervalMinutes, eyeCareSoundEnabled, eyeCareAutoPause);
            }
        }

        public float BrightnessLevel
        {
            get => brightnessLevel;
            set
            {
                float clamped = Mathf.Clamp(value, 0.50f, 1.00f);
                if (Mathf.Approximately(brightnessLevel, clamped)) return;
                brightnessLevel = clamped;
                PlayerPrefs.SetFloat(KeyBrightness, brightnessLevel);
                PlayerPrefs.Save();
                OnBrightnessChanged?.Invoke(brightnessLevel);
            }
        }

        public int UiScaleIndex
        {
            get => uiScaleIndex;
            set
            {
                int clamped = Mathf.Clamp(value, 0, 2);
                if (uiScaleIndex == clamped) return;
                uiScaleIndex = clamped;
                PlayerPrefs.SetInt(KeyUiScale, uiScaleIndex);
                PlayerPrefs.Save();
                OnUiScaleChanged?.Invoke(uiScaleIndex);
            }
        }

        public int TextSizeIndex
        {
            get => textSizeIndex;
            set
            {
                int clamped = Mathf.Clamp(value, 0, 2);
                if (textSizeIndex == clamped) return;
                textSizeIndex = clamped;
                PlayerPrefs.SetInt(KeyTextSize, textSizeIndex);
                PlayerPrefs.Save();
                OnTextSizeChanged?.Invoke(textSizeIndex);
            }
        }

        public bool ReduceScreenEffects
        {
            get => reduceScreenEffects;
            set
            {
                if (reduceScreenEffects == value) return;
                reduceScreenEffects = value;
                PlayerPrefs.SetInt(KeyReduceScreenEffects, reduceScreenEffects ? 1 : 0);
                PlayerPrefs.Save();
                OnReduceScreenEffectsChanged?.Invoke(reduceScreenEffects);
            }
        }

        public bool ReduceFlashing
        {
            get => reduceFlashing;
            set
            {
                if (reduceFlashing == value) return;
                reduceFlashing = value;
                PlayerPrefs.SetInt(KeyReduceFlashing, reduceFlashing ? 1 : 0);
                PlayerPrefs.Save();
                OnReduceFlashingChanged?.Invoke(reduceFlashing);
            }
        }

        #endregion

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

            LoadSettings();
        }

        private void Start()
        {
            ApplyAllSettings();
        }

        /// <summary>
        /// Loads saved settings from PlayerPrefs or falls back to defaults.
        /// </summary>
        public void LoadSettings()
        {
            musicEnabled = PlayerPrefs.GetInt(KeyMusicEnabled, DefaultMusicEnabled ? 1 : 0) == 1;
            musicVolume = PlayerPrefs.GetFloat(KeyMusicVolume, DefaultMusicVolume);
            sfxEnabled = PlayerPrefs.GetInt(KeySfxEnabled, DefaultSfxEnabled ? 1 : 0) == 1;
            sfxVolume = PlayerPrefs.GetFloat(KeySfxVolume, DefaultSfxVolume);

            eyeCareEnabled = PlayerPrefs.GetInt(KeyEyeCareEnabled, DefaultEyeCareEnabled ? 1 : 0) == 1;
            eyeCareIntervalMinutes = PlayerPrefs.GetInt(KeyEyeCareInterval, DefaultEyeCareInterval);
            eyeCareSoundEnabled = PlayerPrefs.GetInt(KeyEyeCareSound, DefaultEyeCareSound ? 1 : 0) == 1;
            eyeCareAutoPause = PlayerPrefs.GetInt(KeyEyeCareAutoPause, DefaultEyeCareAutoPause ? 1 : 0) == 1;

            brightnessLevel = PlayerPrefs.GetFloat(KeyBrightness, DefaultBrightness);
            uiScaleIndex = PlayerPrefs.GetInt(KeyUiScale, DefaultUiScale);
            textSizeIndex = PlayerPrefs.GetInt(KeyTextSize, DefaultTextSize);
            reduceScreenEffects = PlayerPrefs.GetInt(KeyReduceScreenEffects, DefaultReduceScreenEffects ? 1 : 0) == 1;
            reduceFlashing = PlayerPrefs.GetInt(KeyReduceFlashing, DefaultReduceFlashing ? 1 : 0) == 1;
        }

        /// <summary>
        /// Saves all current settings to PlayerPrefs.
        /// </summary>
        public void SaveSettings()
        {
            PlayerPrefs.SetInt(KeyMusicEnabled, musicEnabled ? 1 : 0);
            PlayerPrefs.SetFloat(KeyMusicVolume, musicVolume);
            PlayerPrefs.SetInt(KeySfxEnabled, sfxEnabled ? 1 : 0);
            PlayerPrefs.SetFloat(KeySfxVolume, sfxVolume);

            PlayerPrefs.SetInt(KeyEyeCareEnabled, eyeCareEnabled ? 1 : 0);
            PlayerPrefs.SetInt(KeyEyeCareInterval, eyeCareIntervalMinutes);
            PlayerPrefs.SetInt(KeyEyeCareSound, eyeCareSoundEnabled ? 1 : 0);
            PlayerPrefs.SetInt(KeyEyeCareAutoPause, eyeCareAutoPause ? 1 : 0);

            PlayerPrefs.SetFloat(KeyBrightness, brightnessLevel);
            PlayerPrefs.SetInt(KeyUiScale, uiScaleIndex);
            PlayerPrefs.SetInt(KeyTextSize, textSizeIndex);
            PlayerPrefs.SetInt(KeyReduceScreenEffects, reduceScreenEffects ? 1 : 0);
            PlayerPrefs.SetInt(KeyReduceFlashing, reduceFlashing ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Resets all settings to safe, comfortable child-friendly defaults without touching player level/progress data.
        /// </summary>
        public void ResetToDefaults()
        {
            musicEnabled = DefaultMusicEnabled;
            musicVolume = DefaultMusicVolume;
            sfxEnabled = DefaultSfxEnabled;
            sfxVolume = DefaultSfxVolume;

            eyeCareEnabled = DefaultEyeCareEnabled;
            eyeCareIntervalMinutes = DefaultEyeCareInterval;
            eyeCareSoundEnabled = DefaultEyeCareSound;
            eyeCareAutoPause = DefaultEyeCareAutoPause;

            brightnessLevel = DefaultBrightness;
            uiScaleIndex = DefaultUiScale;
            textSizeIndex = DefaultTextSize;
            reduceScreenEffects = DefaultReduceScreenEffects;
            reduceFlashing = DefaultReduceFlashing;

            SaveSettings();
            ApplyAllSettings();
            OnSettingsReset?.Invoke();

            Debug.Log("[SettingsManager] All settings restored to safe child-friendly defaults.");
        }

        /// <summary>
        /// Broadcasts all current settings to active listeners (Audio, UI, Display, EyeCare, CombatFX).
        /// </summary>
        public void ApplyAllSettings()
        {
            OnMusicSettingsChanged?.Invoke(musicEnabled, musicVolume);
            OnSfxSettingsChanged?.Invoke(sfxEnabled, sfxVolume);
            OnEyeCareSettingsChanged?.Invoke(eyeCareEnabled, eyeCareIntervalMinutes, eyeCareSoundEnabled, eyeCareAutoPause);
            OnBrightnessChanged?.Invoke(brightnessLevel);
            OnUiScaleChanged?.Invoke(uiScaleIndex);
            OnTextSizeChanged?.Invoke(textSizeIndex);
            OnReduceScreenEffectsChanged?.Invoke(reduceScreenEffects);
            OnReduceFlashingChanged?.Invoke(reduceFlashing);
        }
    }
}

