using System;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// High-level combat pose states shared across procedural posing and Animator synchronization.
    /// </summary>
    public enum CombatActionState
    {
        Ready = 0,
        AttackWindup = 1,
        AttackStrike = 2,
        AttackRecover = 3,
        HitRecoil = 4,
        Guard = 5,
        Victory = 6,
        Defeat = 7
    }

    /// <summary>
    /// Controls how procedural combat stance posing interacts with Unity's Animator clips.
    /// </summary>
    public enum ProceduralPoseMode
    {
        /// <summary>
        /// Uses full procedural stance when the active Animator state has no animation clip,
        /// and automatically switches to subtle additive polish when custom clips are assigned.
        /// </summary>
        Auto = 0,

        /// <summary>
        /// Always drives the complete grounded combat skeleton procedurally in LateUpdate.
        /// </summary>
        FullProcedural = 1,

        /// <summary>
        /// Preserves Animator clip poses and layers only subtle breathing/facing readiness polish.
        /// </summary>
        AdditiveOverAnimator = 2,

        /// <summary>
        /// Disables procedural bone overrides so the Animator Controller has 100% control.
        /// </summary>
        AnimatorOnly = 3
    }

    /// <summary>
    /// Complete character-space combat posture snapshot used for smooth, glitch-free blending
    /// between idle readiness, attack, hit-react, guard, victory, and defeat states.
    /// Character space uses +X right, +Y up, +Z forward toward opponent.
    /// </summary>
    public struct CombatPose
    {
        // Pelvis / Center of mass (meters in character-local space; root scale 0.01 handled automatically)
        public Vector3 hipOffset;
        public float hipYaw;
        public float hipPitch;
        public float hipRoll;

        // Spine & head
        public float torsoPitch;
        public float torsoTwist;
        public float torsoRoll;
        public float headPitchOffset;
        public float headYawOffset;

        // Shoulder clavicles
        public float clavicleLiftL;
        public float clavicleLiftR;

        // Grounded lower-body foot placement relative to bind ankle positions
        public Vector3 leftFootOffset;
        public Vector3 rightFootOffset;
        public float leftFootYaw;
        public float rightFootYaw;
        public float footGroundLockWeight;

        // Arms (target character-space limb directions)
        public Vector3 rightUpperArmDir;
        public Vector3 rightForearmDir;
        public Vector3 leftUpperArmDir;
        public Vector3 leftForearmDir;

        // Held weapon & shield orientation
        public Vector3 weaponUpDir;
        public Vector3 weaponFaceDir;
        public Vector3 shieldOutwardDir;
        public Vector3 shieldUpDir;

        public static CombatPose Lerp(in CombatPose a, in CombatPose b, float t)
        {
            t = Mathf.Clamp01(t);
            return new CombatPose
            {
                hipOffset = Vector3.Lerp(a.hipOffset, b.hipOffset, t),
                hipYaw = Mathf.Lerp(a.hipYaw, b.hipYaw, t),
                hipPitch = Mathf.Lerp(a.hipPitch, b.hipPitch, t),
                hipRoll = Mathf.Lerp(a.hipRoll, b.hipRoll, t),

                torsoPitch = Mathf.Lerp(a.torsoPitch, b.torsoPitch, t),
                torsoTwist = Mathf.Lerp(a.torsoTwist, b.torsoTwist, t),
                torsoRoll = Mathf.Lerp(a.torsoRoll, b.torsoRoll, t),
                headPitchOffset = Mathf.Lerp(a.headPitchOffset, b.headPitchOffset, t),
                headYawOffset = Mathf.Lerp(a.headYawOffset, b.headYawOffset, t),

                clavicleLiftL = Mathf.Lerp(a.clavicleLiftL, b.clavicleLiftL, t),
                clavicleLiftR = Mathf.Lerp(a.clavicleLiftR, b.clavicleLiftR, t),

                leftFootOffset = Vector3.Lerp(a.leftFootOffset, b.leftFootOffset, t),
                rightFootOffset = Vector3.Lerp(a.rightFootOffset, b.rightFootOffset, t),
                leftFootYaw = Mathf.Lerp(a.leftFootYaw, b.leftFootYaw, t),
                rightFootYaw = Mathf.Lerp(a.rightFootYaw, b.rightFootYaw, t),
                footGroundLockWeight = Mathf.Lerp(a.footGroundLockWeight, b.footGroundLockWeight, t),

                rightUpperArmDir = SafeDirLerp(a.rightUpperArmDir, b.rightUpperArmDir, t),
                rightForearmDir = SafeDirLerp(a.rightForearmDir, b.rightForearmDir, t),
                leftUpperArmDir = SafeDirLerp(a.leftUpperArmDir, b.leftUpperArmDir, t),
                leftForearmDir = SafeDirLerp(a.leftForearmDir, b.leftForearmDir, t),

                weaponUpDir = SafeDirLerp(a.weaponUpDir, b.weaponUpDir, t),
                weaponFaceDir = SafeDirLerp(a.weaponFaceDir, b.weaponFaceDir, t),
                shieldOutwardDir = SafeDirLerp(a.shieldOutwardDir, b.shieldOutwardDir, t),
                shieldUpDir = SafeDirLerp(a.shieldUpDir, b.shieldUpDir, t)
            };
        }

        private static Vector3 SafeDirLerp(Vector3 from, Vector3 to, float t)
        {
            Vector3 a = from.sqrMagnitude > 0.0001f ? from.normalized : Vector3.forward;
            Vector3 b = to.sqrMagnitude > 0.0001f ? to.normalized : Vector3.forward;
            Vector3 blended = Vector3.Slerp(a, b, t);
            return blended.sqrMagnitude > 0.0001f ? blended.normalized : b;
        }
    }

    /// <summary>
    /// Modular, inspectable configuration defining a fighter's grounded battle stance,
    /// idle breathing/sway cadence, weapon/shield guard vectors, and transition feel.
    /// Keeps Player (Knight) and Enemy (Squire Calculator / Halberdier / Boss) stances
    /// distinct, alert, and compact enough to never overlap the center math panel.
    /// </summary>
    [Serializable]
    public class FighterStanceProfile
    {
        [HideInInspector]
        public bool initialized = false;

        [Header("Arena Framing & Facing (Non-Overlapping 2.5D)")]
        [Tooltip("Horizontal distance from center (0) on the grassy battle platform.")]
        public float duelOffsetX = 4.2f;

        [Tooltip("3/4 yaw turn toward camera from pure side-facing (+/-90 deg) so torso & gear stay readable.")]
        [Range(0f, 30f)]
        public float threeQuarterCameraBiasDeg = 14f;

        [Tooltip("Upper bound on forward attack lunge so fighters stay clear of the center math card.")]
        public float maxSafeLungeDistance = 1.95f;

        [Header("Grounded Lower-Body Stance")]
        [Tooltip("Vertical hip drop (meters) in ready stance to create an athletic knee bend.")]
        [Range(0f, 0.16f)]
        public float readyCrouchDrop = 0.062f;

        [Tooltip("Forward/back pelvis offset in ready stance.")]
        public float readyHipForwardBias = 0.02f;

        [Tooltip("Pelvis yaw (deg) for side-angled duelist posture.")]
        public float readyHipYaw = -12f;

        [Tooltip("Lead (left) foot offset from rest ankle (character space: +X right, +Z forward).")]
        public Vector3 leadFootOffset = new Vector3(-0.04f, 0f, 0.155f);

        [Tooltip("Rear (right) foot offset from rest ankle (character space: +X right, +Z forward).")]
        public Vector3 rearFootOffset = new Vector3(0.06f, 0f, -0.155f);

        [Tooltip("Horizontal toe turn (deg) for lead and rear feet.")]
        public float leadFootYaw = 4f;
        public float rearFootYaw = 24f;

        [Header("Alert Torso & Ready Breathing / Sway")]
        [Tooltip("Alert forward torso lean (positive = forward toward opponent).")]
        public float readyTorsoForwardLean = 6.5f;

        [Tooltip("Counter-twist on spine so chest stays squared in 3/4 combat readiness.")]
        public float readyTorsoCounterTwist = 9f;

        [Tooltip("Vertical hip micro-bounce from breathing (meters).")]
        public float breathHipBounce = 0.013f;

        [Tooltip("Forward/back weight shift sway amplitude along stance line (meters).")]
        public float readyWeightShiftZ = 0.028f;

        [Tooltip("Relative frequency of weight-shift sway compared to breathing.")]
        public float swayFrequencyRatio = 0.58f;

        [Tooltip("Subtle torso pitch breath amplitude (deg).")]
        public float breathTorsoPitchDeg = 1.8f;

        [Tooltip("Subtle shoulder/clavicle rise during inhale (deg).")]
        public float breathClavicleLiftDeg = 2.4f;

        [Header("Ready Guard Arms & Compact Weapon Framing")]
        public Vector3 rightUpperArmDir = new Vector3(0.38f, -0.76f, 0.42f);
        public Vector3 rightForearmDir = new Vector3(-0.04f, 0.28f, 0.94f);
        public Vector3 leftUpperArmDir = new Vector3(-0.34f, -0.62f, 0.68f);
        public Vector3 leftForearmDir = new Vector3(0.28f, 0.22f, 0.92f);

        [Tooltip("Weapon blade/shaft up direction in ready stance (tall & disciplined to avoid center UI overlap).")]
        public Vector3 readyWeaponUpDir = new Vector3(0.06f, 0.92f, 0.36f);
        public Vector3 readyWeaponFaceDir = new Vector3(0.12f, 0f, 0.99f);

        [Tooltip("Shield outward normal in ready stance.")]
        public Vector3 readyShieldOutwardDir = new Vector3(-0.30f, 0.08f, 0.95f);
        public Vector3 readyShieldUpDir = new Vector3(0.05f, 0.99f, -0.08f);

        [Header("Crisp Recovery & Transition Feel")]
        [Tooltip("Exponential pose damping sharpness during calm idle ready stance.")]
        public float idleBlendSharpness = 16f;

        [Tooltip("Exponential pose damping sharpness during active attack/guard/hit transitions.")]
        public float actionBlendSharpness = 30f;

        [Tooltip("Exponential pose damping sharpness when snapping back to ready stance.")]
        public float recoveryBlendSharpness = 24f;

        [Tooltip("Duration (sec) of the subtle grounded settle pulse right as a fighter re-enters ready stance.")]
        public float readySettleDuration = 0.18f;

        [Tooltip("Extra hip settle dip (meters) on re-planting into ready stance.")]
        public float readySettleDip = 0.022f;

        public static FighterStanceProfile CreatePlayerKnightPreset()
        {
            return new FighterStanceProfile
            {
                initialized = true,
                duelOffsetX = 4.2f,
                threeQuarterCameraBiasDeg = 14f,
                maxSafeLungeDistance = 1.90f,

                readyCrouchDrop = 0.062f,
                readyHipForwardBias = 0.02f,
                readyHipYaw = -12f,
                leadFootOffset = new Vector3(-0.04f, 0f, 0.155f),
                rearFootOffset = new Vector3(0.06f, 0f, -0.155f),
                leadFootYaw = 3f,
                rearFootYaw = 24f,

                readyTorsoForwardLean = 6.5f,
                readyTorsoCounterTwist = 9f,
                breathHipBounce = 0.013f,
                readyWeightShiftZ = 0.026f,
                swayFrequencyRatio = 0.58f,
                breathTorsoPitchDeg = 1.8f,
                breathClavicleLiftDeg = 2.4f,

                // Disciplined Knight Sword-and-Shield guard: shield forward-chest, broadsword poised upright-diagonal
                rightUpperArmDir = new Vector3(0.38f, -0.76f, 0.40f),
                rightForearmDir = new Vector3(-0.02f, 0.30f, 0.93f),
                leftUpperArmDir = new Vector3(-0.34f, -0.60f, 0.70f),
                leftForearmDir = new Vector3(0.30f, 0.24f, 0.91f),
                readyWeaponUpDir = new Vector3(0.06f, 0.93f, 0.35f),
                readyWeaponFaceDir = new Vector3(0.10f, 0f, 0.99f),
                readyShieldOutwardDir = new Vector3(-0.28f, 0.08f, 0.95f),
                readyShieldUpDir = new Vector3(0.04f, 0.99f, -0.08f),

                idleBlendSharpness = 16f,
                actionBlendSharpness = 30f,
                recoveryBlendSharpness = 24f,
                readySettleDuration = 0.18f,
                readySettleDip = 0.022f
            };
        }

        public static FighterStanceProfile CreateEnemyChallengerPreset()
        {
            return new FighterStanceProfile
            {
                initialized = true,
                duelOffsetX = 4.2f,
                threeQuarterCameraBiasDeg = 14f,
                maxSafeLungeDistance = 1.90f,

                readyCrouchDrop = 0.068f,
                readyHipForwardBias = 0.025f,
                readyHipYaw = -15f,
                leadFootOffset = new Vector3(-0.05f, 0f, 0.165f),
                rearFootOffset = new Vector3(0.07f, 0f, -0.165f),
                leadFootYaw = 5f,
                rearFootYaw = 26f,

                readyTorsoForwardLean = 7.5f,
                readyTorsoCounterTwist = 11f,
                breathHipBounce = 0.015f,
                readyWeightShiftZ = 0.030f,
                swayFrequencyRatio = 0.54f,
                breathTorsoPitchDeg = 2.0f,
                breathClavicleLiftDeg = 2.6f,

                // Grounded Polearm / Halberd ready stance: upright blade stays well clear of center UI panel
                rightUpperArmDir = new Vector3(0.36f, -0.74f, 0.44f),
                rightForearmDir = new Vector3(-0.10f, 0.26f, 0.94f),
                leftUpperArmDir = new Vector3(-0.22f, -0.58f, 0.78f),
                leftForearmDir = new Vector3(0.46f, 0.20f, 0.86f),
                readyWeaponUpDir = new Vector3(-0.05f, 0.96f, 0.25f),
                readyWeaponFaceDir = new Vector3(-0.08f, 0f, 0.99f),
                readyShieldOutwardDir = new Vector3(-0.30f, 0.08f, 0.95f),
                readyShieldUpDir = new Vector3(0.04f, 0.99f, -0.08f),

                idleBlendSharpness = 16f,
                actionBlendSharpness = 30f,
                recoveryBlendSharpness = 24f,
                readySettleDuration = 0.18f,
                readySettleDip = 0.024f
            };
        }
    }
}
