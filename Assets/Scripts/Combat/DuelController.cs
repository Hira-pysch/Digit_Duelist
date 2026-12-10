using System;
using System.Collections;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Manages the in-combat math duel loop: question delivery, answer verification,
    /// enemy health scaling, damage exchange, character combat animations, and win/loss triggers.
    /// </summary>
    public class DuelController : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private MathGenerator mathGenerator;

        [Header("Visual Characters")]
        [SerializeField] private CharacterDuelVisuals playerVisuals;
        [SerializeField] private CharacterDuelVisuals enemyVisuals;

        [Header("Asymmetric Enemy Scaling")]
        [SerializeField] private int enemyBaseHealth = 100;
        [SerializeField] private int enemyHealthPerLevel = 25;
        [SerializeField] private float bossHealthMultiplier = 1.75f;

        [Header("Player Combat Balance")]
        [SerializeField] private int playerBaseAttack = PlayerData.DefaultBaseAttack;
        [SerializeField] private int streakBonusMultiplier = 3;
        [SerializeField] private int maxStreakBonusDamage = 15;
        [SerializeField] private int missStreakPenalty = 2;
        [SerializeField, Range(0.1f, 0.5f)] private float consolationXpRatio = 0.28f;

        [Header("Enemy Stats")]
        [SerializeField] private string currentEnemyName = "Knight Challenger";
        [SerializeField] private int enemyMaxHealth = 100;
        [SerializeField] private int enemyCurrentHealth = 100;
        [SerializeField] private int enemyAttackPower = 15;

        [Header("Turn Timer Settings")]
        [SerializeField] private bool useTurnTimer = true;
        [SerializeField] private float timePerTurn = 12f;
        private float currentTurnTimeRemaining;
        private bool isTurnActive = false;

        [Header("Current Question")]
        private MathQuestion currentQuestion;
        private int currentStreak = 0;
        private int lastConsolationXpAwarded = 0;
        private bool hasPlayedEndingSfx = false;

        // Events for UI and Sound systems
        public event Action<MathQuestion> OnNewQuestionGenerated;
        public event Action<bool, int> OnAnswerEvaluated; // isCorrect, correctAnswer
        public event Action<int, int> OnPlayerHealthChanged; // current, max
        public event Action<int, int> OnEnemyHealthChanged;  // current, max
        public event Action<float, float> OnTimerTick;       // remaining, max
        public event Action<int> OnStreakChanged;
        public event Action<PlayerData> OnPlayerStatsChanged;

        public MathQuestion CurrentQuestion => currentQuestion;
        public int EnemyCurrentHealth => enemyCurrentHealth;
        public int EnemyMaxHealth => enemyMaxHealth;
        public string CurrentEnemyName => currentEnemyName;
        public int CurrentStreak => currentStreak;
        public int PlayerBaseAttack => playerBaseAttack;
        public int StreakBonusMultiplier => streakBonusMultiplier;
        public int MaxStreakBonusDamage => maxStreakBonusDamage;
        public int MissStreakPenalty => missStreakPenalty;
        public float ConsolationXpRatio => consolationXpRatio;
        public int LastConsolationXpAwarded => lastConsolationXpAwarded;
        public CharacterDuelVisuals PlayerVisuals => playerVisuals;
        public CharacterDuelVisuals EnemyVisuals => enemyVisuals;

        private void Awake()
        {
            if (mathGenerator == null)
            {
                mathGenerator = GetComponent<MathGenerator>() ?? FindFirstObjectByType<MathGenerator>();
            }

            FindCharacterVisuals();
        }

        public void FindCharacterVisuals()
        {
            if (playerVisuals == null || enemyVisuals == null)
            {
                CharacterDuelVisuals[] visuals = FindObjectsByType<CharacterDuelVisuals>(FindObjectsSortMode.None);
                foreach (var v in visuals)
                {
                    if (v.IsPlayer && playerVisuals == null) playerVisuals = v;
                    else if (!v.IsPlayer && enemyVisuals == null) enemyVisuals = v;
                }
            }
        }

        private void Update()
        {
            // If Zen Mode is active, turn timer is completely disabled
            bool zenMode = GameModeManager.Instance != null && GameModeManager.Instance.IsZenMode;
            if (!isTurnActive || !useTurnTimer || zenMode || UIManager.IsBattleModalOpen) return;
            if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameState.Gameplay) return;

            // Pause countdown if Time Freeze spell is currently active
            if (AssistSpellsController.Instance != null && AssistSpellsController.Instance.IsTimerFrozen)
            {
                return;
            }

            currentTurnTimeRemaining -= Time.deltaTime;
            OnTimerTick?.Invoke(Mathf.Max(0, currentTurnTimeRemaining), timePerTurn);

            if (currentTurnTimeRemaining <= 0f)
            {
                isTurnActive = false;
                HandleTimeout();
            }
        }

        /// <summary>
        /// Initializes combat for the current level and player stats.
        /// </summary>
        public void StartDuel(PlayerData playerData)
        {
            FindCharacterVisuals();

            int level = playerData != null ? playerData.currentLevel : 1;
            bool isBoss = (level > 0 && level % 5 == 0);

            // Update rotating stage background every 5 stages
            StageBackgroundManager bgMgr = StageBackgroundManager.Instance ?? FindFirstObjectByType<StageBackgroundManager>();
            if (bgMgr != null)
            {
                bgMgr.UpdateBackgroundForStage(level);
            }

            // Asymmetric Enemy Scaling Formula: BaseHP + ((currentLevel - 1) * healthPerLevel)
            int scaledEnemyHp = enemyBaseHealth + ((level - 1) * enemyHealthPerLevel);

            if (isBoss)
            {
                // Boss receives an extra health multiplier on top of the level scaling
                enemyMaxHealth = Mathf.RoundToInt(scaledEnemyHp * bossHealthMultiplier);
                enemyAttackPower = Mathf.RoundToInt((18 + (level * 3)) * 1.3f);
                currentEnemyName = $"👑 BOSS: {GetBossNameForLevel(level)}";
            }
            else
            {
                enemyMaxHealth = scaledEnemyHp;
                enemyAttackPower = 15 + ((level - 1) * 3);
                currentEnemyName = GetEnemyNameForLevel(level);
            }

            enemyCurrentHealth = enemyMaxHealth;
            currentStreak = 0;
            lastConsolationXpAwarded = 0;
            hasPlayedEndingSfx = false;

            // Refill assist spell charges at the start of every duel
            AssistSpellsController spells = AssistSpellsController.Instance;
            if (spells == null) spells = FindAnyObjectByType<AssistSpellsController>();
            if (spells != null)
            {
                spells.ResetCharges();
            }

            if (CombatFXController.Instance != null)
            {
                CombatFXController.Instance.ClearFloatingPopups();
            }

            if (KidAudioManager.Instance != null)
            {
                KidAudioManager.Instance.StopEndingAudio();
            }

            if (GameplayBGMController.ActiveInstance != null)
            {
                GameplayBGMController.ActiveInstance.ResumeGameplayBGM();
            }

            if (playerData != null)
            {
                playerData.ResetHealth();
                OnPlayerHealthChanged?.Invoke(playerData.playerHealth, playerData.maxHealth);
                OnPlayerStatsChanged?.Invoke(playerData);
            }

            OnEnemyHealthChanged?.Invoke(enemyCurrentHealth, enemyMaxHealth);
            OnStreakChanged?.Invoke(currentStreak);

            if (playerVisuals != null) playerVisuals.ResetStance();
            if (enemyVisuals != null) enemyVisuals.ResetStance();

            NextTurn(playerData);
        }

        /// <summary>
        /// Generates the next question and starts turn timer.
        /// </summary>
        public void NextTurn(PlayerData playerData)
        {
            int level = playerData != null ? playerData.currentLevel : 1;
            MathOperation mode = playerData != null ? playerData.chosenMode : MathOperation.Addition;

            if (mathGenerator == null)
            {
                mathGenerator = FindFirstObjectByType<MathGenerator>();
            }

            currentQuestion = mathGenerator.GenerateQuestion(mode, level);
            currentTurnTimeRemaining = timePerTurn;
            isTurnActive = true;

            // Trigger Boss Cognitive Disruption if Level 5 Boss encounter
            bool isBoss = (level > 0 && level % 5 == 0);
            if (BossChoiceFlipper.Instance != null)
            {
                BossChoiceFlipper.Instance.OnNewQuestionStarted(isBoss);
            }

            OnNewQuestionGenerated?.Invoke(currentQuestion);
        }

        /// <summary>
        /// Submits an answer choice and resolves damage & progression with visual choreography.
        /// </summary>
        public void SubmitAnswer(int chosenAnswer, PlayerData playerData)
        {
            if (!isTurnActive || UIManager.IsBattleModalOpen) return;
            isTurnActive = false;

            if (BossChoiceFlipper.Instance != null)
            {
                BossChoiceFlipper.Instance.OnTurnEnded();
            }

            bool isCorrect = (chosenAnswer == currentQuestion.correctAnswer);
            OnAnswerEvaluated?.Invoke(isCorrect, currentQuestion.correctAnswer);

            StartCoroutine(ResolveTurnRoutine(isCorrect, playerData));
        }

        private void HandleTimeout()
        {
            if (BossChoiceFlipper.Instance != null)
            {
                BossChoiceFlipper.Instance.OnTurnEnded();
            }

            OnAnswerEvaluated?.Invoke(false, currentQuestion.correctAnswer);
            PlayerData data = GameManager.Instance != null ? GameManager.Instance.CurrentPlayerData : null;
            StartCoroutine(ResolveTurnRoutine(false, data));
        }

        private IEnumerator ResolveTurnRoutine(bool isCorrect, PlayerData playerData)
        {
            FindCharacterVisuals();

            Vector3 playerPos = playerVisuals != null
                ? playerVisuals.DefaultWorldPosition
                : new Vector3(-CharacterDuelVisuals.DuelOffsetX, StageBackgroundManager.BattleGroundY, 0f);
            Vector3 enemyPos = enemyVisuals != null
                ? enemyVisuals.DefaultWorldPosition
                : new Vector3(CharacterDuelVisuals.DuelOffsetX, StageBackgroundManager.BattleGroundY, 0f);

            if (isCorrect)
            {
                currentStreak++;
                if (playerData != null && currentStreak > playerData.highestStreak)
                {
                    playerData.highestStreak = currentStreak;
                }

                int baseAttack = playerData != null ? playerData.attackPower : playerBaseAttack;
                int streakBonus = currentStreak >= 3
                    ? Mathf.Min((currentStreak - 2) * streakBonusMultiplier, maxStreakBonusDamage)
                    : 0;
                int damage = baseAttack + streakBonus;

                // 1. Player attacks enemy with dynamic lunge
                Vector3 attackDir = (enemyPos - playerPos).normalized;
                if (attackDir == Vector3.zero) attackDir = Vector3.right;

                bool impactHappened = false;
                if (playerVisuals != null)
                {
                    playerVisuals.PlayAttack(attackDir, () =>
                    {
                        impactHappened = true;
                        // On Impact:
                        enemyCurrentHealth = Mathf.Max(0, enemyCurrentHealth - damage);
                        OnEnemyHealthChanged?.Invoke(enemyCurrentHealth, enemyMaxHealth);

                        if (KidAudioManager.Instance != null)
                        {
                            KidAudioManager.Instance.PlaySwordClash();
                        }

                        if (enemyVisuals != null) enemyVisuals.PlayHitReaction(attackDir);

                        // Floating damage number & combat spark bursts
                        if (CombatFXController.Instance != null)
                        {
                            CombatFXController.Instance.ShakeCamera(0.28f, 0.22f);
                            bool isCrit = currentStreak >= 3;
                            if (isCrit)
                            {
                                CombatFXController.Instance.TriggerActionCamZoom(0.32f, 38f);
                            }

                            CombatFXController.Instance.SpawnHitSparks(enemyPos + Vector3.up * 1f, isCrit ? new Color(1f, 0.88f, 0.2f) : new Color(0.3f, 0.85f, 1f), isCrit ? 22 : 14);
                            CombatFXController.Instance.SpawnDamageIndicator(enemyPos, damage, isPlayerTarget: false, isCritical: isCrit);

                            if (currentStreak > 1)
                            {
                                CombatFXController.Instance.SpawnFloatingText(playerPos + Vector3.up * 0.6f, $"STREAK x{currentStreak}!", new Color(1f, 0.72f, 0.2f), 4.2f);
                            }
                        }
                    });
                }
                else
                {
                    enemyCurrentHealth = Mathf.Max(0, enemyCurrentHealth - damage);
                    OnEnemyHealthChanged?.Invoke(enemyCurrentHealth, enemyMaxHealth);
                    if (CombatFXController.Instance != null)
                    {
                        CombatFXController.Instance.SpawnDamageIndicator(enemyPos, damage, isPlayerTarget: false, isCritical: currentStreak >= 3);
                    }
                }

                // Wait for animation to finish
                yield return new WaitForSeconds(0.65f);

                // Add score & XP
                if (playerData != null)
                {
                    int xpReward = 15 + (playerData.currentLevel * 5) + (currentStreak * 2);
                    int scoreReward = 100 * (1 + (currentStreak / 2));
                    playerData.score += scoreReward;
                    bool leveledUp = playerData.AddXP(xpReward, out int levelsGained);

                    if (CombatFXController.Instance != null)
                    {
                        CombatFXController.Instance.SpawnFloatingText(playerPos, $"+{xpReward} XP", new Color(0.3f, 0.85f, 1f), 4f);
                    }

                    if (leveledUp)
                    {
                        HandleXpLevelUpFeedback(playerData, levelsGained, playerPos, playFanfare: enemyCurrentHealth > 0);
                    }

                    OnPlayerStatsChanged?.Invoke(playerData);
                }

                OnStreakChanged?.Invoke(currentStreak);

                // Check for milestone skin unlocks
                if (SkinCustomizationManager.Instance != null && playerData != null)
                {
                    SkinCustomizationManager.Instance.CheckUnlocks(playerData.currentLevel, currentStreak);
                }

                // Check if enemy defeated
                if (enemyCurrentHealth <= 0)
                {
                    if (!hasPlayedEndingSfx)
                    {
                        hasPlayedEndingSfx = true;
                        if (GameplayBGMController.ActiveInstance != null)
                        {
                            GameplayBGMController.ActiveInstance.PauseGameplayBGM();
                        }
                        if (KidAudioManager.Instance != null)
                        {
                            KidAudioManager.Instance.PlayVictory();
                        }
                    }

                    if (enemyVisuals != null) enemyVisuals.PlayDefeat();
                    if (playerVisuals != null) playerVisuals.PlayVictory();

                    if (CombatFXController.Instance != null)
                    {
                        CombatFXController.Instance.SpawnFloatingText(enemyPos, "VICTORY! 🌟", new Color(1f, 0.85f, 0.2f), 6f, true);
                    }

                    yield return new WaitForSeconds(0.8f);
                    if (GameManager.Instance != null)
                    {
                        GameManager.Instance.OnLevelComplete();
                    }
                    yield break;
                }
            }
            else
            {
                currentStreak = Mathf.Max(0, currentStreak - missStreakPenalty);
                OnStreakChanged?.Invoke(currentStreak);

                // Check if Bubble Shield absorbs the mistake
                bool shieldAbsorbed = (AssistSpellsController.Instance != null && AssistSpellsController.Instance.TryAbsorbDamageWithShield());

                if (shieldAbsorbed)
                {
                    // Shield completely absorbed the mistake! No health lost!
                    yield return new WaitForSeconds(0.45f);
                }
                else
                {
                    // 2. Enemy attacks player
                    Vector3 enemyAttackDir = (playerPos - enemyPos).normalized;
                    if (enemyAttackDir == Vector3.zero) enemyAttackDir = Vector3.left;

                    if (enemyVisuals != null)
                    {
                        enemyVisuals.PlayAttack(enemyAttackDir, () =>
                        {
                            int playerDef = playerData != null ? playerData.defense : 0;
                            int netDamage = Mathf.Max(5, enemyAttackPower - playerDef);
                            int blockedDamage = Mathf.Max(0, enemyAttackPower - netDamage);
                            bool tookDamage = false;

                            if (playerData != null)
                            {
                                int previousHealth = playerData.playerHealth;
                                playerData.playerHealth = Mathf.Max(0, playerData.playerHealth - netDamage);
                                tookDamage = playerData.playerHealth < previousHealth;
                                OnPlayerHealthChanged?.Invoke(playerData.playerHealth, playerData.maxHealth);
                            }

                            // Play Hit.ogg strictly when actual damage is received from enemy's strike
                            if (tookDamage && KidAudioManager.Instance != null)
                            {
                                KidAudioManager.Instance.PlayPlayerHit();
                            }

                            if (playerVisuals != null) playerVisuals.PlayHitReaction(enemyAttackDir);

                            if (CombatFXController.Instance != null)
                            {
                                CombatFXController.Instance.ShakeCamera(0.25f, 0.2f);
                                CombatFXController.Instance.SpawnHitSparks(playerPos + Vector3.up * 1f, new Color(1f, 0.35f, 0.2f), 14);
                                CombatFXController.Instance.SpawnDamageIndicator(
                                    playerPos,
                                    netDamage,
                                    isPlayerTarget: true,
                                    isCritical: false,
                                    blockedByDefense: blockedDamage);
                            }
                        },
                        onClashCallback: () =>
                        {
                            // Play randomized non-repeating sword clank synchronized with enemy's strike collision
                            if (KidAudioManager.Instance != null)
                            {
                                KidAudioManager.Instance.PlaySwordClash();
                            }
                        });
                    }
                    else if (playerData != null)
                    {
                        int playerDef = playerData.defense;
                        int netDamage = Mathf.Max(5, enemyAttackPower - playerDef);
                        int blockedDamage = Mathf.Max(0, enemyAttackPower - netDamage);
                        int previousHealth = playerData.playerHealth;
                        playerData.playerHealth = Mathf.Max(0, playerData.playerHealth - netDamage);
                        OnPlayerHealthChanged?.Invoke(playerData.playerHealth, playerData.maxHealth);

                        if (CombatFXController.Instance != null)
                        {
                            CombatFXController.Instance.SpawnDamageIndicator(
                                playerPos,
                                netDamage,
                                isPlayerTarget: true,
                                isCritical: false,
                                blockedByDefense: blockedDamage);
                        }

                        if (playerData.playerHealth < previousHealth && KidAudioManager.Instance != null)
                        {
                            KidAudioManager.Instance.PlayPlayerHit();
                        }
                    }

                    yield return new WaitForSeconds(0.65f);

                    // Check if player needs a practice break
                    if (playerData != null && playerData.playerHealth <= 0)
                    {
                        // Award consolation XP (~28% of normal win XP) so players still progress after a defeat
                        int estimatedWinXp = CalculateEstimatedWinXP(playerData.currentLevel, enemyMaxHealth, playerData.attackPower);
                        int consolationXp = Mathf.Max(5, Mathf.RoundToInt(estimatedWinXp * consolationXpRatio));
                        lastConsolationXpAwarded = consolationXp;
                        bool leveledUpOnDefeat = playerData.AddXP(consolationXp, out int defeatLevelsGained);

                        if (leveledUpOnDefeat)
                        {
                            // Keep HP at 0 on the defeat screen; Retry/Load restores to the new higher Max HP
                            playerData.playerHealth = 0;
                            HandleXpLevelUpFeedback(playerData, defeatLevelsGained, playerPos, playFanfare: false);
                        }

                        OnPlayerStatsChanged?.Invoke(playerData);

                        if (!hasPlayedEndingSfx)
                        {
                            hasPlayedEndingSfx = true;
                            if (GameplayBGMController.ActiveInstance != null)
                            {
                                GameplayBGMController.ActiveInstance.FadeOutAndStop();
                            }
                            if (KidAudioManager.Instance != null)
                            {
                                KidAudioManager.Instance.PlayDefeat();
                            }
                        }

                        if (BossChoiceFlipper.Instance != null) BossChoiceFlipper.Instance.ResetButtonsToDefaultHomePositions();
                        if (playerVisuals != null) playerVisuals.PlayDefeat();
                        if (enemyVisuals != null) enemyVisuals.PlayVictory();

                        if (CombatFXController.Instance != null)
                        {
                            CombatFXController.Instance.SpawnFloatingText(playerPos, "PRACTICE BREAK! 🌟", new Color(1f, 0.85f, 0.3f), 5.5f, true);
                            CombatFXController.Instance.SpawnFloatingText(playerPos + Vector3.up * 0.7f, $"+{consolationXp} Consolation XP", new Color(0.45f, 0.9f, 1f), 4.2f);
                        }

                        yield return new WaitForSeconds(0.8f);
                        if (GameManager.Instance != null)
                        {
                            GameManager.Instance.OnGameOver();
                        }
                        yield break;
                    }
                }
            }

            // Next question in duel
            yield return new WaitForSeconds(0.35f);
            NextTurn(playerData);
        }

        /// <summary>
        /// Broadcasts updated player health and stats to subscribed HUD listeners.
        /// </summary>
        public void SyncPlayerStatsUI(PlayerData playerData)
        {
            if (playerData == null) return;
            OnPlayerHealthChanged?.Invoke(playerData.playerHealth, playerData.maxHealth);
            OnPlayerStatsChanged?.Invoke(playerData);
        }

        /// <summary>
        /// Estimates the normal total XP earned from defeating the current enemy so consolation XP
        /// scales consistently at ~25–30% of a regular win.
        /// </summary>
        private int CalculateEstimatedWinXP(int level, int enemyHp, int playerAtk)
        {
            int effectiveAtk = Mathf.Max(1, playerAtk);
            int estimatedHits = Mathf.Max(1, Mathf.CeilToInt((float)enemyHp / effectiveAtk));
            int baseXpPerHit = 15 + (level * 5);
            int totalWinXp = 0;

            for (int hit = 1; hit <= estimatedHits; hit++)
            {
                totalWinXp += baseXpPerHit + (hit * 2);
            }

            return totalWinXp;
        }

        private void HandleXpLevelUpFeedback(PlayerData playerData, int levelsGained, Vector3 playerPos, bool playFanfare)
        {
            if (playerData == null || levelsGained <= 0) return;

            int totalAtk = levelsGained * PlayerData.XpLevelUpAttackBonus;
            int totalHp = levelsGained * PlayerData.XpLevelUpMaxHealthBonus;
            int totalDef = levelsGained * PlayerData.XpLevelUpDefenseBonus;

            OnPlayerHealthChanged?.Invoke(playerData.playerHealth, playerData.maxHealth);

            if (CombatFXController.Instance != null)
            {
                CombatFXController.Instance.SpawnFloatingText(
                    playerPos + Vector3.up * 1.4f,
                    $"LEVEL UP! +{totalAtk} ATK  +{totalHp} HP  +{totalDef} DEF",
                    new Color(1f, 0.9f, 0.25f),
                    4.5f,
                    true
                );
            }

            if (playFanfare && KidAudioManager.Instance != null)
            {
                KidAudioManager.Instance.PlayStreakFanfare();
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.Notify($"Level Up! +{totalAtk} ATK, +{totalHp} Max HP, +{totalDef} DEF!");
                GameManager.Instance.SaveCurrentGame(silent: true);
            }
        }

        private string GetEnemyNameForLevel(int level)
        {
            string[] titles = {
                "Squire Calculator", "Apprentice Arithmetician", "Knight of the Plus",
                "Division Duelist", "Baron of Algebra", "Grand Math Sorcerer", "Archmage Matrix"
            };
            int index = Mathf.Clamp(level - 1, 0, titles.Length - 1);
            return $"{titles[index]} (Lv. {level})";
        }

        private string GetBossNameForLevel(int level)
        {
            string[] bossTitles = {
                "Gargoyle of Arithmetic",
                "Archmage Calculus",
                "Titan of Multiplication",
                "Dragon of Division",
                "Grand Chancellor Matrix"
            };
            int bossIndex = Mathf.Clamp((level / 5) - 1, 0, bossTitles.Length - 1);
            return $"{bossTitles[bossIndex]} (Lv. {level})";
        }
    }
}
