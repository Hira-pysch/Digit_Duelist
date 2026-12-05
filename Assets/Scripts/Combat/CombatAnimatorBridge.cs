using System.Collections.Generic;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Modular, warning-free bridge between CharacterDuelVisuals and Unity's Animator Controller.
    /// - Preserves any custom RuntimeAnimatorController assigned in the Inspector.
    /// - Optionally auto-binds the default Resources/Animators/DuelFighter controller when missing.
    /// - Validates every parameter before writing so custom controllers never log missing-parameter warnings.
    /// - Clears stale buffered triggers for crisp Attack / HitReact / Guard -> CombatIdle transitions.
    /// </summary>
    public class CombatAnimatorBridge
    {
        public const string DefaultControllerResourcePath = "Animators/DuelFighter";

        // Canonical Animator parameter names (matched in DuelFighter.controller)
        public const string ParamInCombat = "InCombat";
        public const string ParamIsGuarding = "IsGuarding";
        public const string ParamReadiness = "Readiness";
        public const string ParamStancePhase = "StancePhase";
        public const string ParamAttack = "Attack";
        public const string ParamHit = "Hit";
        public const string ParamGuard = "Guard";
        public const string ParamReady = "Ready";
        public const string ParamVictory = "Victory";
        public const string ParamDefeat = "Defeat";
        public const string ParamResetStance = "ResetStance";

        private static readonly int HashInCombat = Animator.StringToHash(ParamInCombat);
        private static readonly int HashIsGuarding = Animator.StringToHash(ParamIsGuarding);
        private static readonly int HashReadiness = Animator.StringToHash(ParamReadiness);
        private static readonly int HashStancePhase = Animator.StringToHash(ParamStancePhase);
        private static readonly int HashAttack = Animator.StringToHash(ParamAttack);
        private static readonly int HashHit = Animator.StringToHash(ParamHit);
        private static readonly int HashGuard = Animator.StringToHash(ParamGuard);
        private static readonly int HashReady = Animator.StringToHash(ParamReady);
        private static readonly int HashVictory = Animator.StringToHash(ParamVictory);
        private static readonly int HashDefeat = Animator.StringToHash(ParamDefeat);
        private static readonly int HashResetStance = Animator.StringToHash(ParamResetStance);

        private Animator animator;
        private RuntimeAnimatorController cachedController;
        private readonly Dictionary<int, AnimatorControllerParameterType> parameterTypes =
            new Dictionary<int, AnimatorControllerParameterType>();
        private readonly List<AnimatorClipInfo> clipInfoBuffer = new List<AnimatorClipInfo>(4);

        public Animator BoundAnimator => animator;
        public bool IsAnimatorUsable =>
            animator != null &&
            animator.isActiveAndEnabled &&
            animator.runtimeAnimatorController != null;

        public void Bind(Animator targetAnimator, bool autoAssignDefaultController = true)
        {
            animator = targetAnimator;
            if (animator == null)
            {
                cachedController = null;
                parameterTypes.Clear();
                return;
            }

            if (autoAssignDefaultController && animator.runtimeAnimatorController == null)
            {
                RuntimeAnimatorController defaultController =
                    Resources.Load<RuntimeAnimatorController>(DefaultControllerResourcePath);
                if (defaultController != null)
                {
                    animator.runtimeAnimatorController = defaultController;
                }
            }

            // Disable broken Animator only if no controller exists at all so Unity never forces T-pose
            bool hasController = animator.runtimeAnimatorController != null;
            if (!hasController && animator.enabled)
            {
                animator.enabled = false;
            }
            else if (hasController && Application.isPlaying && !animator.enabled)
            {
                animator.enabled = true;
            }

            // Never let root motion drift characters off their grounded 2.5D duel marks
            if (animator.applyRootMotion)
            {
                animator.applyRootMotion = false;
            }

            RefreshParameterCacheIfNeeded();

            if (IsAnimatorUsable && Application.isPlaying)
            {
                SetBool(HashInCombat, true);
                SetFloat(HashReadiness, 1f);
            }
        }

        private void RefreshParameterCacheIfNeeded()
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                cachedController = null;
                parameterTypes.Clear();
                return;
            }

            if (cachedController == animator.runtimeAnimatorController && parameterTypes.Count > 0)
            {
                return;
            }

            cachedController = animator.runtimeAnimatorController;
            parameterTypes.Clear();

            if (!animator.isInitialized)
            {
                return;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                parameterTypes[parameters[i].nameHash] = parameters[i].type;
            }
        }

        /// <summary>
        /// Returns true if the Animator is actively playing a non-null AnimationClip on layer 0.
        /// Used by ProceduralPoseMode.Auto to avoid overwriting real custom/mocap clips.
        /// </summary>
        public bool HasActiveAnimationClip()
        {
            if (!IsAnimatorUsable || !Application.isPlaying || !animator.isInitialized)
            {
                return false;
            }

            clipInfoBuffer.Clear();
            animator.GetCurrentAnimatorClipInfo(0, clipInfoBuffer);
            for (int i = 0; i < clipInfoBuffer.Count; i++)
            {
                if (clipInfoBuffer[i].clip != null && clipInfoBuffer[i].weight > 0.01f)
                {
                    return true;
                }
            }

            return false;
        }

        public void TriggerAttack()
        {
            if (!IsAnimatorUsable || !Application.isPlaying) return;
            RefreshParameterCacheIfNeeded();
            ResetTrigger(HashReady);
            ResetTrigger(HashHit);
            ResetTrigger(HashGuard);
            SetBool(HashIsGuarding, false);
            SetTrigger(HashAttack);
        }

        public void TriggerHit()
        {
            if (!IsAnimatorUsable || !Application.isPlaying) return;
            RefreshParameterCacheIfNeeded();
            ResetTrigger(HashReady);
            ResetTrigger(HashAttack);
            ResetTrigger(HashGuard);
            SetBool(HashIsGuarding, false);
            SetTrigger(HashHit);
        }

        public void TriggerGuard(bool sustained)
        {
            if (!IsAnimatorUsable || !Application.isPlaying) return;
            RefreshParameterCacheIfNeeded();
            ResetTrigger(HashReady);
            ResetTrigger(HashAttack);
            ResetTrigger(HashHit);
            SetBool(HashIsGuarding, sustained);
            SetTrigger(HashGuard);
        }

        public void SetGuarding(bool isGuarding)
        {
            if (!IsAnimatorUsable || !Application.isPlaying) return;
            RefreshParameterCacheIfNeeded();
            SetBool(HashIsGuarding, isGuarding);
            if (!isGuarding)
            {
                SetTrigger(HashReady);
            }
            else
            {
                ResetTrigger(HashReady);
            }
        }

        public void SetGuardingFlagOnly(bool isGuarding)
        {
            if (!IsAnimatorUsable || !Application.isPlaying) return;
            RefreshParameterCacheIfNeeded();
            SetBool(HashIsGuarding, isGuarding);
        }

        public void TriggerReturnToReady()
        {
            if (!IsAnimatorUsable || !Application.isPlaying) return;
            RefreshParameterCacheIfNeeded();
            ResetTrigger(HashAttack);
            ResetTrigger(HashHit);
            ResetTrigger(HashGuard);
            SetTrigger(HashReady);
        }

        public void TriggerVictory()
        {
            if (!IsAnimatorUsable || !Application.isPlaying) return;
            RefreshParameterCacheIfNeeded();
            ResetTrigger(HashReady);
            SetBool(HashIsGuarding, false);
            SetTrigger(HashVictory);
        }

        public void TriggerDefeat()
        {
            if (!IsAnimatorUsable || !Application.isPlaying) return;
            RefreshParameterCacheIfNeeded();
            ResetTrigger(HashReady);
            SetBool(HashIsGuarding, false);
            SetBool(HashInCombat, false);
            SetTrigger(HashDefeat);
        }

        public void ResetToCombatIdle()
        {
            if (!IsAnimatorUsable || !Application.isPlaying) return;
            RefreshParameterCacheIfNeeded();
            ResetTrigger(HashAttack);
            ResetTrigger(HashHit);
            ResetTrigger(HashGuard);
            ResetTrigger(HashVictory);
            ResetTrigger(HashDefeat);
            ResetTrigger(HashReady);
            SetBool(HashInCombat, true);
            SetBool(HashIsGuarding, false);
            SetFloat(HashReadiness, 1f);
            SetFloat(HashStancePhase, 0f);

            if (HasParameter(HashResetStance, AnimatorControllerParameterType.Trigger))
            {
                animator.SetTrigger(HashResetStance);
            }
            else
            {
                animator.Rebind();
                animator.Update(0f);
            }
        }

        public void UpdateRuntimeParameters(float readiness, float stancePhase, bool inCombat)
        {
            if (!IsAnimatorUsable || !Application.isPlaying) return;
            RefreshParameterCacheIfNeeded();
            SetBool(HashInCombat, inCombat);
            SetFloat(HashReadiness, readiness);
            SetFloat(HashStancePhase, stancePhase);
        }

        private bool HasParameter(int hash, AnimatorControllerParameterType expectedType)
        {
            return parameterTypes.TryGetValue(hash, out AnimatorControllerParameterType type) && type == expectedType;
        }

        private void SetTrigger(int hash)
        {
            if (HasParameter(hash, AnimatorControllerParameterType.Trigger))
            {
                animator.SetTrigger(hash);
            }
        }

        private void ResetTrigger(int hash)
        {
            if (HasParameter(hash, AnimatorControllerParameterType.Trigger))
            {
                animator.ResetTrigger(hash);
            }
        }

        private void SetBool(int hash, bool value)
        {
            if (HasParameter(hash, AnimatorControllerParameterType.Bool))
            {
                animator.SetBool(hash, value);
            }
        }

        private void SetFloat(int hash, float value)
        {
            if (HasParameter(hash, AnimatorControllerParameterType.Float))
            {
                animator.SetFloat(hash, value);
            }
        }
    }
}
