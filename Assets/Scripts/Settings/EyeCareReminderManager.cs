using System;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Automatic Eye-Rest Reminder system implementing the 20-20-20 rule for children.
    /// Tracks actual elapsed gameplay time (only during active combat duels; never during menus,
    /// pauses, or break screens). Automatically pauses gameplay if enabled and displays
    /// the peaceful EyeCareBreakUI screen.
    /// </summary>
    public class EyeCareReminderManager : MonoBehaviour
    {
        public static EyeCareReminderManager Instance { get; private set; }

        [Header("State Tracking")]
        [SerializeField] private float elapsedGameplaySeconds = 0f;
        [SerializeField] private bool isReminderActive = false;

        private GameManager gameManager;
        private SettingsManager settingsManager;

        public float ElapsedGameplaySeconds => elapsedGameplaySeconds;
        public bool IsReminderActive => isReminderActive;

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
        }

        private void Start()
        {
            gameManager = GameManager.Instance ?? FindFirstObjectByType<GameManager>();
            settingsManager = SettingsManager.Instance ?? FindFirstObjectByType<SettingsManager>();
        }

        private void Update()
        {
            // Allow parent/tester to preview the Eye Care Break Screen with F8
            if (GameInput.GetKeyDown(KeyCode.F8))
            {
                Debug.Log("[EyeCareReminderManager] F8 pressed: Triggering Test Eye Care Break Screen!");
                TriggerReminder(true);
                return;
            }

            if (settingsManager == null) settingsManager = SettingsManager.Instance;
            if (gameManager == null) gameManager = GameManager.Instance;

            // Only track when Eye Care is enabled in settings
            if (settingsManager == null || !settingsManager.EyeCareEnabled)
            {
                return;
            }

            // Must NOT track time if reminder screen is already active
            if (isReminderActive)
            {
                return;
            }

            // Must ONLY track actual active gameplay (not MainMenu, Settings, Paused, GameOver, LevelComplete)
            if (gameManager != null && gameManager.CurrentState == GameState.Gameplay)
            {
                // Must NOT track if paused manually (Time.timeScale == 0)
                if (Time.timeScale > 0f)
                {
                    // Accumulate elapsed active duel time
                    elapsedGameplaySeconds += Time.unscaledDeltaTime;

                    float targetSeconds = settingsManager.EyeCareIntervalMinutes * 60f;
                    if (elapsedGameplaySeconds >= targetSeconds)
                    {
                        TriggerReminder(false);
                    }
                }
            }
        }

        /// <summary>
        /// Triggers the Eye Care reminder break screen, pauses gameplay if enabled,
        /// and plays a gentle notification chime.
        /// </summary>
        public void TriggerReminder(bool isTest = false)
        {
            if (isReminderActive) return;

            isReminderActive = true;
            Debug.Log($"[EyeCareReminderManager] Eye Care Reminder Triggered! (Test: {isTest}, Elapsed: {elapsedGameplaySeconds:F1}s)");

            // 1. Play gentle reminder sound if enabled
            if (settingsManager == null || settingsManager.EyeCareSoundEnabled)
            {
                KidAudioManager.Instance?.PlayEyeCareChime();
            }

            // 2. Pause gameplay if auto-pause is enabled, remembering if a battle modal was already pausing combat
            bool wasAlreadyPaused = Time.timeScale <= 0f || UIManager.IsBattleModalOpen;
            bool shouldPause = settingsManager == null || settingsManager.EyeCareAutoPause;
            if (shouldPause)
            {
                Time.timeScale = 0f;
            }

            // 3. Display dedicated Eye Care Break UI
            EyeCareBreakUI breakUI = EyeCareBreakUI.EnsureInstance();
            breakUI.ShowBreakScreen(
                onCompleted: () =>
                {
                    // Player finished the 20s rest and pressed "Continue Playing"
                    isReminderActive = false;
                    elapsedGameplaySeconds = 0f;

                    // Never unpause combat if a battle Pause / Leave Duel / Settings modal is still open
                    if (shouldPause && !wasAlreadyPaused && !UIManager.IsBattleModalOpen
                        && (gameManager == null || gameManager.CurrentState == GameState.Gameplay))
                    {
                        Time.timeScale = 1f;
                    }

                    Debug.Log("[EyeCareReminderManager] Eye care break completed.");
                },
                onMenuExit: () =>
                {
                    // Player or parent pressed "Return to Main Menu"
                    isReminderActive = false;
                    elapsedGameplaySeconds = 0f;
                    if (UIManager.Instance != null) UIManager.Instance.ClearBattleModalStack();
                    Time.timeScale = 1f;

                    if (gameManager != null)
                    {
                        gameManager.ChangeState(GameState.MainMenu);
                    }

                    Debug.Log("[EyeCareReminderManager] Player exited to Main Menu from Eye Care Break.");
                }
            );
        }

        /// <summary>
        /// Resets the elapsed gameplay time counter back to zero.
        /// </summary>
        public void ResetTimer()
        {
            elapsedGameplaySeconds = 0f;
        }
    }
}

