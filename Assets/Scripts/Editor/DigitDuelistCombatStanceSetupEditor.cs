#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DigitDuelist.Editor
{
    /// <summary>
    /// Modular Editor utility that ensures the DuelFighter Animator Controller exists with all
    /// combat states/parameters/transitions and configures Player (Knight) and Enemy fighters
    /// in the active scene with grounded, alert, non-overlapping 2.5D combat stances.
    /// </summary>
    public static class DigitDuelistCombatStanceSetupEditor
    {
        public const string ControllerAssetPath = "Assets/Resources/Animators/DuelFighter.controller";

        [MenuItem("Tools/Digit Duelist/Configure Combat Stance & Animator", false, 3)]
        public static void ConfigureCombatStanceAndAnimator()
        {
            AnimatorController controller = EnsureDuelFighterController();

            CharacterDuelVisuals[] fighters = Object.FindObjectsByType<CharacterDuelVisuals>();
            if (fighters == null || fighters.Length == 0)
            {
                Debug.LogWarning("[DigitDuelist] No CharacterDuelVisuals found in the open scene. Build the 3D Arena first.");
                return;
            }

            CharacterDuelVisuals player = null;
            CharacterDuelVisuals enemy = null;

            foreach (CharacterDuelVisuals fighter in fighters)
            {
                if (fighter == null) continue;
                Undo.RecordObject(fighter, "Configure Combat Stance");
                Undo.RecordObject(fighter.transform, "Configure Fighter Grounded Placement");

                Animator anim = fighter.GetComponentInChildren<Animator>();
                if (anim != null)
                {
                    Undo.RecordObject(anim, "Assign DuelFighter AnimatorController");
                    if (anim.runtimeAnimatorController == null && controller != null)
                    {
                        anim.runtimeAnimatorController = controller;
                    }
                    anim.applyRootMotion = false;
                    EditorUtility.SetDirty(anim);
                }

                SetPrivateField(fighter, "animator", anim);
                SetPrivateField(fighter, "stanceProfile", fighter.IsPlayer
                    ? FighterStanceProfile.CreatePlayerKnightPreset()
                    : FighterStanceProfile.CreateEnemyChallengerPreset());
                SetPrivateField(fighter, "lungeDistance", 1.85f);
                SetPrivateField(fighter, "attackDuration", 0.48f);
                SetPrivateField(fighter, "recoilDistance", 0.45f);
                SetPrivateField(fighter, "guardDuration", 0.42f);

                if (fighter.IsPlayer) player = fighter;
                else enemy = fighter;
            }

            if (player != null && enemy != null)
            {
                player.SetOpponentTarget(enemy.transform);
                enemy.SetOpponentTarget(player.transform);
            }

            foreach (CharacterDuelVisuals fighter in fighters)
            {
                if (fighter == null) continue;
                fighter.EnforceGroundedDuelPlacement();
                fighter.RefreshVisualBindings();
                EditorUtility.SetDirty(fighter);
                EditorUtility.SetDirty(fighter.gameObject);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();

            Debug.Log("<color=green>[DigitDuelist]</color> Configured grounded 2.5D combat stances and DuelFighter Animator Controller on all fighters!");
        }

        /// <summary>
        /// Loads or generates the DuelFighter AnimatorController with standard combat states,
        /// parameters, and crisp return-to-ready transitions.
        /// </summary>
        public static AnimatorController EnsureDuelFighterController()
        {
            AnimatorController existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerAssetPath);
            if (existing != null)
            {
                return existing;
            }

            string dir = Path.GetDirectoryName(ControllerAssetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerAssetPath);

            // Parameters
            controller.AddParameter(new AnimatorControllerParameter { name = CombatAnimatorBridge.ParamInCombat, type = AnimatorControllerParameterType.Bool, defaultBool = true });
            controller.AddParameter(new AnimatorControllerParameter { name = CombatAnimatorBridge.ParamIsGuarding, type = AnimatorControllerParameterType.Bool, defaultBool = false });
            controller.AddParameter(new AnimatorControllerParameter { name = CombatAnimatorBridge.ParamReadiness, type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            controller.AddParameter(new AnimatorControllerParameter { name = CombatAnimatorBridge.ParamStancePhase, type = AnimatorControllerParameterType.Float, defaultFloat = 0f });
            controller.AddParameter(CombatAnimatorBridge.ParamAttack, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CombatAnimatorBridge.ParamHit, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CombatAnimatorBridge.ParamGuard, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CombatAnimatorBridge.ParamReady, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CombatAnimatorBridge.ParamVictory, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CombatAnimatorBridge.ParamDefeat, AnimatorControllerParameterType.Trigger);
            controller.AddParameter(CombatAnimatorBridge.ParamResetStance, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            AnimatorState idleState = sm.AddState("CombatIdle", new Vector3(260f, 120f, 0f));
            idleState.iKOnFeet = true;
            idleState.tag = "Ready";
            sm.defaultState = idleState;

            AnimatorState attackState = sm.AddState("Attack", new Vector3(540f, 20f, 0f));
            attackState.iKOnFeet = true;
            attackState.tag = "Action";

            AnimatorState hitState = sm.AddState("HitReact", new Vector3(540f, 110f, 0f));
            hitState.iKOnFeet = true;
            hitState.tag = "Action";

            AnimatorState guardState = sm.AddState("Guard", new Vector3(540f, 200f, 0f));
            guardState.iKOnFeet = true;
            guardState.tag = "Guard";

            AnimatorState victoryState = sm.AddState("Victory", new Vector3(540f, 290f, 0f));
            victoryState.iKOnFeet = true;
            victoryState.tag = "End";

            AnimatorState defeatState = sm.AddState("Defeat", new Vector3(540f, 380f, 0f));
            defeatState.iKOnFeet = true;
            defeatState.tag = "End";

            // AnyState transitions into action states
            AddAnyStateTriggerTransition(sm, attackState, CombatAnimatorBridge.ParamAttack, 0.05f, canTransitionToSelf: true);
            AddAnyStateTriggerTransition(sm, hitState, CombatAnimatorBridge.ParamHit, 0.04f, canTransitionToSelf: true);
            AddAnyStateTriggerTransition(sm, guardState, CombatAnimatorBridge.ParamGuard, 0.05f, canTransitionToSelf: true);
            AddAnyStateTriggerTransition(sm, victoryState, CombatAnimatorBridge.ParamVictory, 0.10f, canTransitionToSelf: false);
            AddAnyStateTriggerTransition(sm, defeatState, CombatAnimatorBridge.ParamDefeat, 0.08f, canTransitionToSelf: false);
            AddAnyStateTriggerTransition(sm, idleState, CombatAnimatorBridge.ParamResetStance, 0.08f, canTransitionToSelf: false);

            // Sustained Guard entry from CombatIdle
            AnimatorStateTransition idleToGuard = idleState.AddTransition(guardState);
            idleToGuard.hasExitTime = false;
            idleToGuard.hasFixedDuration = true;
            idleToGuard.duration = 0.08f;
            idleToGuard.AddCondition(AnimatorConditionMode.If, 0f, CombatAnimatorBridge.ParamIsGuarding);

            // Crisp returns back to CombatIdle (both ExitTime for custom clips and Ready trigger for synced return)
            AddReturnToIdleTransitions(attackState, idleState, 0.88f, requireNotGuarding: false);
            AddReturnToIdleTransitions(hitState, idleState, 0.85f, requireNotGuarding: false);
            AddReturnToIdleTransitions(guardState, idleState, 0.85f, requireNotGuarding: true);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void AddAnyStateTriggerTransition(
            AnimatorStateMachine sm,
            AnimatorState targetState,
            string triggerName,
            float duration,
            bool canTransitionToSelf)
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(targetState);
            t.hasExitTime = false;
            t.hasFixedDuration = true;
            t.duration = duration;
            t.canTransitionToSelf = canTransitionToSelf;
            t.AddCondition(AnimatorConditionMode.If, 0f, triggerName);
        }

        private static void AddReturnToIdleTransitions(
            AnimatorState sourceState,
            AnimatorState idleState,
            float exitTime,
            bool requireNotGuarding)
        {
            AnimatorStateTransition exitReturn = sourceState.AddTransition(idleState);
            exitReturn.hasExitTime = true;
            exitReturn.exitTime = exitTime;
            exitReturn.hasFixedDuration = true;
            exitReturn.duration = 0.10f;
            if (requireNotGuarding)
            {
                exitReturn.AddCondition(AnimatorConditionMode.IfNot, 0f, CombatAnimatorBridge.ParamIsGuarding);
            }

            AnimatorStateTransition readyReturn = sourceState.AddTransition(idleState);
            readyReturn.hasExitTime = false;
            readyReturn.hasFixedDuration = true;
            readyReturn.duration = 0.08f;
            if (requireNotGuarding)
            {
                readyReturn.AddCondition(AnimatorConditionMode.IfNot, 0f, CombatAnimatorBridge.ParamIsGuarding);
            }
            readyReturn.AddCondition(AnimatorConditionMode.If, 0f, CombatAnimatorBridge.ParamReady);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (fi != null)
            {
                fi.SetValue(target, value);
            }
        }
    }
}
#endif
