using System;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Holds player progression data, stats, and run status.
    /// Serialized directly to JSON by SaveManager.
    /// </summary>
    [Serializable]
    public class PlayerData
    {
        public const int DefaultMaxHealth = 145;
        public const int DefaultBaseAttack = 32;
        public const int DefaultDefense = 0;
        public const int DefaultXpToNextLevel = 100;

        public const int XpLevelUpAttackBonus = 3;
        public const int XpLevelUpMaxHealthBonus = 15;
        public const int XpLevelUpDefenseBonus = 2;

        public int currentLevel = 1;
        public int playerHealth = DefaultMaxHealth;
        public int maxHealth = DefaultMaxHealth;
        public int attackPower = DefaultBaseAttack;
        public int defense = DefaultDefense;
        public int xp = 0;
        public int xpToNextLevel = DefaultXpToNextLevel;
        public int score = 0;
        public int highestStreak = 0;
        public MathOperation chosenMode = MathOperation.Addition;

        public PlayerData()
        {
            ResetToDefaults();
        }

        public void ResetToDefaults()
        {
            currentLevel = 1;
            maxHealth = DefaultMaxHealth; // Baseline Max Health
            playerHealth = maxHealth;
            attackPower = DefaultBaseAttack;
            defense = DefaultDefense;
            xp = 0;
            xpToNextLevel = DefaultXpToNextLevel;
            score = 0;
            highestStreak = 0;
            chosenMode = MathOperation.Addition;
        }

        public void ApplyAttackBoost(int amount = 8)
        {
            attackPower += amount;
        }

        public void ApplyHealthBoost(int maxHpAmount = 55, int healAmount = 30)
        {
            maxHealth += maxHpAmount;
            playerHealth = Mathf.Clamp(playerHealth + healAmount, 0, maxHealth);
        }

        public void ApplyDefenseBoost(int amount = 8)
        {
            defense += amount;
        }

        /// <summary>
        /// Adds XP, rolls over the XP threshold bar (1.25x scaling), and grants permanent
        /// stat increases (+3 ATK, +15 Max HP + full heal, +2 DEF) on every XP level-up
        /// without advancing stage/duel currentLevel.
        /// Stage progression (currentLevel) advances strictly by +1 via LevelUp() only when
        /// the current enemy is defeated in GameManager.OnLevelComplete(), preventing skipped
        /// levels and ensuring 5-level Milestone Rewards always trigger on levels 5, 10, 15, etc.
        /// </summary>
        public bool AddXP(int amount)
        {
            return AddXP(amount, out _);
        }

        public bool AddXP(int amount, out int levelsGained)
        {
            levelsGained = 0;
            if (amount <= 0) return false;

            xp += amount;

            while (xp >= xpToNextLevel && xpToNextLevel > 0)
            {
                xp -= xpToNextLevel;
                xpToNextLevel = Mathf.RoundToInt(xpToNextLevel * 1.25f);
                levelsGained++;

                attackPower += XpLevelUpAttackBonus;
                maxHealth += XpLevelUpMaxHealthBonus;
                playerHealth = maxHealth;
                defense += XpLevelUpDefenseBonus;
            }

            return levelsGained > 0;
        }

        /// <summary>
        /// Advances to the next duel level by exactly +1 and restores player health to current Max Health.
        /// Called strictly when the current duel level is completed.
        /// Asymmetric scaling: Max Health does NOT grow automatically on level up;
        /// it ONLY increases when the player selects the Health Boost upgrade.
        /// </summary>
        public void LevelUp()
        {
            currentLevel++;
            playerHealth = maxHealth; // Full heal to current max health
        }

        public void ResetHealth()
        {
            playerHealth = maxHealth;
        }

        public PlayerData Clone()
        {
            return (PlayerData)this.MemberwiseClone();
        }
    }
}
