using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Dedicated non-gameplay cutscene actor controller for Synty POLYGON - Sampler Pack
    /// medieval knights used inside the Digit Duelist opening cinematic.
    ///
    /// Supports both:
    /// 1. Standard Unity Animator triggers/parameters (if a RuntimeAnimatorController is assigned), AND
    /// 2. Built-in procedural Synty skeletal posing (Idle guard, Draw/Ready flourish, Taunt,
    ///    X-axis Run stride with pumping legs/arms, Windup/Cleave Attack, and Clash Hold) when
    ///    the Sampler Pack prefab has no AnimatorController assigned (preventing T-pose).
    ///
    /// Keeps all movement strictly along the 2.5D X-axis while preserving each actor's ground Y
    /// and Z-depth layering, and never touches combat, math, or gameplay systems.
    /// </summary>
    [ExecuteAlways]
    public class CinematicKnightActor : MonoBehaviour
    {
        public enum CinematicPoseState
        {
            Idle,
            ReadyDraw,
            Taunt,
            Run,
            AttackWindup,
            AttackStrike,
            ClashHold,
            AttackRecover
        }

        [Header("Actor Identity & 2.5D Placement")]
        [SerializeField] private bool faceRightByDefault = true;
        [SerializeField] private float groundY = StageBackgroundManager.BattleGroundY;
        [SerializeField] private float rightFacingYaw = CharacterDuelVisuals.PlayerFacingYaw;   // 105 deg (3/4 right)
        [SerializeField] private float leftFacingYaw = CharacterDuelVisuals.EnemyFacingYaw;     // -105 deg (3/4 left)
        [SerializeField] private Color weaponTrailColor = new Color(0.25f, 0.88f, 1f, 0.92f);

        [Header("Equipment & Optional Animator")]
        [SerializeField] private Transform weaponRightHand;
        [SerializeField] private Transform shieldLeftHand;
        [SerializeField] private Animator animator;

        [Header("Optional Animator Parameters (Used if RuntimeAnimatorController is Assigned)")]
        [SerializeField] private string idleTriggerName = "Idle";
        [SerializeField] private string readyTriggerName = "Ready";
        [SerializeField] private string tauntTriggerName = "Taunt";
        [SerializeField] private string runBoolName = "IsRunning";
        [SerializeField] private string runTriggerName = "Run";
        [SerializeField] private string attackTriggerName = "Attack";

        [Header("Procedural Motion Tuning")]
        [SerializeField] private float breatheSpeed = 2.4f;
        [SerializeField] private float breatheHeight = 0.06f;
        [SerializeField] private float idleSwayAngle = 2.2f;
        [SerializeField] private float runCycleSpeed = 12.5f;
        [SerializeField] private float runStrideBob = 0.11f;

        // Runtime pose state
        private CinematicPoseState poseState = CinematicPoseState.Idle;
        private float posePhase = 0f;
        private float runCyclePhase = 0f;
        private float idleTimeOffset = 0f;
        private float baseGroundY;
        private float lockedZ;
        private bool facingRight;

        private TrailRenderer weaponTrail;
        private GameObject groundShadowGo;
        private Coroutine activePoseRoutine;

        // Cached Synty PolygonKnights skeleton bones
        private Transform rootBone;
        private Transform hips;
        private Transform spine01;
        private Transform spine02;
        private Transform spine03;
        private Transform neck;
        private Transform head;
        private Transform clavicleL;
        private Transform shoulderL;
        private Transform elbowL;
        private Transform handL;
        private Transform clavicleR;
        private Transform shoulderR;
        private Transform elbowR;
        private Transform handR;
        private Transform upperLegL;
        private Transform lowerLegL;
        private Transform ankleL;
        private Transform upperLegR;
        private Transform lowerLegR;
        private Transform ankleR;

        // Canonical Synty PolygonKnights FBX rest-pose rotations (prevents Edit-Mode / reload drift)
        private static readonly Quaternion SyntyHipsBindRot = new Quaternion(0.46113664f, -0.5360532f, -0.46113664f, 0.5360532f);
        private static readonly Quaternion SyntySpine01BindRot = new Quaternion(0.9950197f, -0.09967895f, 0f, 0f);
        private static readonly Quaternion SyntySpine02BindRot = new Quaternion(0.99518615f, -0.098002784f, 0f, 0f);
        private static readonly Quaternion SyntySpine03BindRot = new Quaternion(0.9938103f, -0.11109032f, 0f, 0f);
        private static readonly Quaternion SyntyNeckBindRot = new Quaternion(0f, 0f, 0.04173335f, 0.9991288f);
        private static readonly Quaternion SyntyHeadBindRot = new Quaternion(0.458571f, -0.5382496f, 0.458571f, 0.5382496f);
        private static readonly Quaternion SyntyClavicleLBindRot = new Quaternion(-0.57854766f, 0.6324858f, -0.3525135f, -0.37547135f);
        private static readonly Quaternion SyntyClavicleRBindRot = new Quaternion(0.6324858f, 0.57854766f, 0.37547132f, -0.3525135f);

        private static readonly Quaternion SyntyUpperLegRBindRot = new Quaternion(0.04177524f, 0.7058717f, -0.70419f, -0.06415935f);
        private static readonly Quaternion SyntyLowerLegRBindRot = new Quaternion(0.64437777f, 0.024462728f, -0.00473771f, 0.7643013f);
        private static readonly Quaternion SyntyAnkleRBindRot = new Quaternion(0.85767007f, 0.507213f, 0.039752707f, -0.0745436f);
        private static readonly Quaternion SyntyUpperLegLBindRot = new Quaternion(-0.7058717f, 0.04177525f, -0.064159356f, 0.70419f);
        private static readonly Quaternion SyntyLowerLegLBindRot = new Quaternion(0.64437777f, 0.024462728f, -0.00473771f, 0.7643013f);
        private static readonly Quaternion SyntyAnkleLBindRot = new Quaternion(0.85767007f, 0.507213f, 0.039752707f, -0.0745436f);

        private readonly Dictionary<Transform, Quaternion> bindRotations = new Dictionary<Transform, Quaternion>();
        private readonly HashSet<int> cachedAnimatorParamHashes = new HashSet<int>();
        private bool skeletonCached = false;

        public Animator ActorAnimator => animator;
        public CinematicPoseState CurrentPose => poseState;
        public bool HasValidAnimatorController => animator != null && animator.runtimeAnimatorController != null;
        public float GroundY => baseGroundY;
        public float DepthZ => lockedZ;

        private void Awake()
        {
            InitializeActor();
        }

        private void OnEnable()
        {
            InitializeActor();
        }

        private void Start()
        {
            InitializeActor();
        }

        private void OnDisable()
        {
            RestoreBindPose();
        }

        private void OnValidate()
        {
            facingRight = faceRightByDefault;
            baseGroundY = groundY;
        }

        private void InitializeActor()
        {
            facingRight = faceRightByDefault;
            baseGroundY = groundY;
            lockedZ = transform.position.z;
            idleTimeOffset = ((uint)((gameObject.name ?? string.Empty).GetHashCode()) % 100u) * 0.13f;

            CacheSkeletonAndBindPose();
            EnsureWeaponAndShieldScale();

            if (Application.isPlaying)
            {
                SetupWeaponTrail();
                EnsureGroundContactShadow();
            }
        }

        /// <summary>
        /// Sets the actor's facing direction strictly along the 2.5D left/right 3/4 view yaw.
        /// </summary>
        public void SetFacing(bool faceRight)
        {
            facingRight = faceRight;
            transform.rotation = Quaternion.Euler(0f, faceRight ? rightFacingYaw : leftFacingYaw, 0f);
        }

        /// <summary>
        /// Teleports the actor cleanly to an exact X coordinate while locking Ground Y and Z depth.
        /// </summary>
        public void SetPositionOn25DPlane(float worldX, bool faceRight, float? overrideZ = null)
        {
            if (overrideZ.HasValue)
            {
                lockedZ = overrideZ.Value;
            }
            else
            {
                lockedZ = transform.position.z;
            }

            baseGroundY = groundY;
            transform.position = new Vector3(worldX, baseGroundY, lockedZ);
            SetFacing(faceRight);
        }

        /// <summary>
        /// Transitions actor into Idle guard stance.
        /// </summary>
        public void PlayIdle()
        {
            StopPoseRoutine();
            poseState = CinematicPoseState.Idle;
            posePhase = 0f;
            SetWeaponTrailEmitting(false);

            Vector3 p = transform.position;
            p.y = baseGroundY;
            p.z = lockedZ;
            transform.position = p;

            SetAnimatorBool(runBoolName, false);
            TriggerAnimator(idleTriggerName);
        }

        /// <summary>
        /// Plays a heroic weapon-draw / battle-ready flourish (used in Beat 2 Hero Reveal).
        /// </summary>
        public void PlayReadyDraw(float duration = 1.35f, Action onPeakCallback = null)
        {
            StopPoseRoutine();
            SetAnimatorBool(runBoolName, false);
            TriggerAnimator(readyTriggerName);

            if (Application.isPlaying)
            {
                activePoseRoutine = StartCoroutine(ReadyDrawRoutine(duration, onPeakCallback));
            }
        }

        /// <summary>
        /// Plays a confident rival taunt / weapon raise flourish (used in Beat 3 Montage).
        /// </summary>
        public void PlayTaunt(float duration = 1.5f, Action onAccentCallback = null)
        {
            StopPoseRoutine();
            SetAnimatorBool(runBoolName, false);
            TriggerAnimator(tauntTriggerName);

            if (Application.isPlaying)
            {
                activePoseRoutine = StartCoroutine(TauntRoutine(duration, onAccentCallback));
            }
        }

        /// <summary>
        /// Plays a single dramatic stationary/step-forward weapon slash (used in Beat 3 Montage).
        /// </summary>
        public void PlayAttackFlourish(float duration = 0.85f, float stepForwardX = 0.65f, Action onStrikePeak = null)
        {
            StopPoseRoutine();
            SetAnimatorBool(runBoolName, false);
            TriggerAnimator(attackTriggerName);

            if (Application.isPlaying)
            {
                activePoseRoutine = StartCoroutine(AttackFlourishRoutine(duration, stepForwardX, onStrikePeak));
            }
        }

        /// <summary>
        /// Enters running animation state for X-axis locomotion.
        /// </summary>
        public void StartRunning()
        {
            StopPoseRoutine();
            poseState = CinematicPoseState.Run;
            posePhase = 0f;
            SetWeaponTrailEmitting(false);

            SetAnimatorBool(runBoolName, true);
            TriggerAnimator(runTriggerName);
        }

        /// <summary>
        /// Smoothly moves the knight strictly along the X-axis at constant ground Y and Z depth
        /// while animating a grounded procedural running stride.
        /// </summary>
        public IEnumerator MoveAlongXCoroutine(float targetX, float duration, AnimationCurve easeCurve = null)
        {
            Vector3 startPos = transform.position;
            float startX = startPos.x;
            lockedZ = startPos.z;
            baseGroundY = groundY;

            if (Mathf.Abs(targetX - startX) > 0.01f)
            {
                SetFacing(targetX > startX);
            }

            StartRunning();

            float safeDuration = Mathf.Max(0.05f, duration);
            float elapsed = 0f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                float eased = easeCurve != null ? easeCurve.Evaluate(t) : (t * t * (3f - 2f * t));

                runCyclePhase += Time.deltaTime * runCycleSpeed;
                float bob = Mathf.Abs(Mathf.Sin(runCyclePhase)) * runStrideBob;
                float x = Mathf.Lerp(startX, targetX, eased);

                transform.position = new Vector3(x, baseGroundY + bob, lockedZ);
                yield return null;
            }

            transform.position = new Vector3(targetX, baseGroundY, lockedZ);
        }

        /// <summary>
        /// Executes the windup + cleave strike synchronized with the Beat 4 center-arena clash,
        /// ending in a locked blade clash pose on impact.
        /// </summary>
        public IEnumerator ClashStrikeCoroutine(
            float strikeTargetX,
            float windupDuration,
            float strikeDuration,
            Action onImpactCallback = null)
        {
            StopPoseRoutine();
            SetAnimatorBool(runBoolName, false);
            TriggerAnimator(attackTriggerName);

            float startX = transform.position.x;
            float dir = facingRight ? 1f : -1f;
            float windupX = startX - dir * 0.25f;

            // 1. Overhead wind-up
            poseState = CinematicPoseState.AttackWindup;
            float safeWindup = Mathf.Max(0.05f, windupDuration);
            float elapsed = 0f;
            while (elapsed < safeWindup)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeWindup);
                posePhase = t;
                float x = Mathf.Lerp(startX, windupX, t);
                transform.position = new Vector3(x, baseGroundY, lockedZ);
                yield return null;
            }

            // 2. Explosive forward cleave with weapon trail
            SetWeaponTrailEmitting(true);
            poseState = CinematicPoseState.AttackStrike;
            float safeStrike = Mathf.Max(0.05f, strikeDuration);
            elapsed = 0f;
            bool impactFired = false;

            while (elapsed < safeStrike)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeStrike);
                float easeIn = t * t;
                posePhase = easeIn;
                float x = Mathf.Lerp(windupX, strikeTargetX, easeIn);
                transform.position = new Vector3(x, baseGroundY, lockedZ);

                if (!impactFired && t >= 0.85f)
                {
                    impactFired = true;
                    onImpactCallback?.Invoke();
                }

                yield return null;
            }

            if (!impactFired)
            {
                onImpactCallback?.Invoke();
            }

            // 3. Dramatic blade-lock hold at impact point
            transform.position = new Vector3(strikeTargetX, baseGroundY, lockedZ);
            poseState = CinematicPoseState.ClashHold;
            posePhase = 1f;
            SetWeaponTrailEmitting(false);
        }

        private IEnumerator ReadyDrawRoutine(float duration, Action onPeakCallback)
        {
            poseState = CinematicPoseState.ReadyDraw;
            posePhase = 0f;
            SetWeaponTrailEmitting(true);

            float safeDuration = Mathf.Max(0.2f, duration);
            float elapsed = 0f;
            bool peakFired = false;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                posePhase = t;

                if (!peakFired && t >= 0.45f)
                {
                    peakFired = true;
                    onPeakCallback?.Invoke();
                }

                if (t >= 0.72f)
                {
                    SetWeaponTrailEmitting(false);
                }

                yield return null;
            }

            SetWeaponTrailEmitting(false);
            poseState = CinematicPoseState.Idle;
            posePhase = 0f;
            activePoseRoutine = null;
        }

        private IEnumerator TauntRoutine(float duration, Action onAccentCallback)
        {
            poseState = CinematicPoseState.Taunt;
            posePhase = 0f;

            float safeDuration = Mathf.Max(0.3f, duration);
            float elapsed = 0f;
            bool accentFired = false;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                posePhase = t;

                if (!accentFired && t >= 0.30f)
                {
                    accentFired = true;
                    SetWeaponTrailEmitting(true);
                    onAccentCallback?.Invoke();
                }

                if (t >= 0.75f)
                {
                    SetWeaponTrailEmitting(false);
                }

                yield return null;
            }

            SetWeaponTrailEmitting(false);
            poseState = CinematicPoseState.Idle;
            posePhase = 0f;
            activePoseRoutine = null;
        }

        private IEnumerator AttackFlourishRoutine(float duration, float stepForwardX, Action onStrikePeak)
        {
            float homeX = transform.position.x;
            float dir = facingRight ? 1f : -1f;
            float windupX = homeX - dir * 0.22f;
            float lungeX = homeX + dir * stepForwardX;

            // Windup
            poseState = CinematicPoseState.AttackWindup;
            float windupTime = duration * 0.28f;
            float elapsed = 0f;
            while (elapsed < windupTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / windupTime);
                posePhase = t;
                transform.position = new Vector3(Mathf.Lerp(homeX, windupX, t), baseGroundY, lockedZ);
                yield return null;
            }

            // Strike
            SetWeaponTrailEmitting(true);
            poseState = CinematicPoseState.AttackStrike;
            float strikeTime = duration * 0.32f;
            elapsed = 0f;
            bool peakFired = false;
            while (elapsed < strikeTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / strikeTime);
                float ease = t * t;
                posePhase = ease;
                transform.position = new Vector3(Mathf.Lerp(windupX, lungeX, ease), baseGroundY, lockedZ);

                if (!peakFired && t >= 0.65f)
                {
                    peakFired = true;
                    onStrikePeak?.Invoke();
                }

                yield return null;
            }

            if (!peakFired) onStrikePeak?.Invoke();
            SetWeaponTrailEmitting(false);

            // Recover back to guard stance
            poseState = CinematicPoseState.AttackRecover;
            float recoverTime = duration * 0.40f;
            elapsed = 0f;
            while (elapsed < recoverTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / recoverTime);
                float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);
                posePhase = easeOut;
                transform.position = new Vector3(Mathf.Lerp(lungeX, homeX, easeOut), baseGroundY, lockedZ);
                yield return null;
            }

            transform.position = new Vector3(homeX, baseGroundY, lockedZ);
            poseState = CinematicPoseState.Idle;
            posePhase = 0f;
            activePoseRoutine = null;
        }

        private void StopPoseRoutine()
        {
            if (activePoseRoutine != null)
            {
                StopCoroutine(activePoseRoutine);
                activePoseRoutine = null;
            }
        }

        private void LateUpdate()
        {
            if (!skeletonCached)
            {
                CacheSkeletonAndBindPose();
            }

            EnsureWeaponAndShieldScale();

            // If user assigned a real AnimatorController with clips, let Unity's Animator drive the rig.
            if (HasValidAnimatorController && animator.enabled)
            {
                return;
            }

            ApplyProceduralSkeletonPose();
        }

        private void CacheSkeletonAndBindPose()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            cachedAnimatorParamHashes.Clear();
            if (animator != null)
            {
                bool hasValidController = animator.runtimeAnimatorController != null;
                if (!hasValidController)
                {
                    if (animator.enabled) animator.enabled = false;
                }
                else if (Application.isPlaying)
                {
                    AnimatorControllerParameter[] parameters = animator.parameters;
                    for (int i = 0; i < parameters.Length; i++)
                    {
                        cachedAnimatorParamHashes.Add(parameters[i].nameHash);
                    }
                }
            }

            if (skeletonCached && hips != null && shoulderR != null && handR != null)
            {
                return;
            }

            RestoreBindPose();
            bindRotations.Clear();

            Transform[] allTransforms = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform t = allTransforms[i];
                if (t == null) continue;
                switch (t.name)
                {
                    case "Root": rootBone = t; break;
                    case "Hips": hips = t; break;
                    case "Spine_01": spine01 = t; break;
                    case "Spine_02": spine02 = t; break;
                    case "Spine_03": spine03 = t; break;
                    case "Neck": neck = t; break;
                    case "Head": head = t; break;
                    case "Clavicle_L": clavicleL = t; break;
                    case "Shoulder_L": shoulderL = t; break;
                    case "Elbow_L": elbowL = t; break;
                    case "Hand_L": handL = t; break;
                    case "Clavicle_R": clavicleR = t; break;
                    case "Shoulder_R": shoulderR = t; break;
                    case "Elbow_R": elbowR = t; break;
                    case "Hand_R": handR = t; break;
                    case "UpperLeg_L": upperLegL = t; break;
                    case "LowerLeg_L": lowerLegL = t; break;
                    case "Ankle_L": ankleL = t; break;
                    case "UpperLeg_R": upperLegR = t; break;
                    case "LowerLeg_R": lowerLegR = t; break;
                    case "Ankle_R": ankleR = t; break;
                }
            }

            bool isSyntyRig = rootBone != null && hips != null && spine01 != null && spine01.parent == hips;
            if (isSyntyRig)
            {
                RegisterCanonicalBindBone(hips, SyntyHipsBindRot);
                RegisterCanonicalBindBone(spine01, SyntySpine01BindRot);
                RegisterCanonicalBindBone(spine02, SyntySpine02BindRot);
                RegisterCanonicalBindBone(spine03, SyntySpine03BindRot);
                RegisterCanonicalBindBone(neck, SyntyNeckBindRot);
                RegisterCanonicalBindBone(head, SyntyHeadBindRot);
                RegisterCanonicalBindBone(clavicleL, SyntyClavicleLBindRot);
                RegisterCanonicalBindBone(clavicleR, SyntyClavicleRBindRot);
                RegisterCanonicalBindBone(upperLegR, SyntyUpperLegRBindRot);
                RegisterCanonicalBindBone(lowerLegR, SyntyLowerLegRBindRot);
                RegisterCanonicalBindBone(ankleR, SyntyAnkleRBindRot);
                RegisterCanonicalBindBone(upperLegL, SyntyUpperLegLBindRot);
                RegisterCanonicalBindBone(lowerLegL, SyntyLowerLegLBindRot);
                RegisterCanonicalBindBone(ankleL, SyntyAnkleLBindRot);
            }
            else
            {
                RegisterBindBone(hips);
                RegisterBindBone(spine01);
                RegisterBindBone(spine02);
                RegisterBindBone(spine03);
                RegisterBindBone(neck);
                RegisterBindBone(head);
                RegisterBindBone(clavicleL);
                RegisterBindBone(clavicleR);
                RegisterBindBone(upperLegR);
                RegisterBindBone(lowerLegR);
                RegisterBindBone(ankleR);
                RegisterBindBone(upperLegL);
                RegisterBindBone(lowerLegL);
                RegisterBindBone(ankleL);
            }

            RegisterBindBone(shoulderL);
            RegisterBindBone(elbowL);
            RegisterBindBone(handL);
            RegisterBindBone(shoulderR);
            RegisterBindBone(elbowR);
            RegisterBindBone(handR);

            // Auto-locate attached weapon/shield under Hand_R / Hand_L
            if (handR != null && (weaponRightHand == null || weaponRightHand == handR))
            {
                for (int i = 0; i < handR.childCount; i++)
                {
                    Transform child = handR.GetChild(i);
                    if (child.GetComponentInChildren<MeshRenderer>() != null)
                    {
                        weaponRightHand = child;
                        break;
                    }
                }
            }

            if (handL != null && (shieldLeftHand == null || shieldLeftHand == handL))
            {
                for (int i = 0; i < handL.childCount; i++)
                {
                    Transform child = handL.GetChild(i);
                    if (child.GetComponentInChildren<MeshRenderer>() != null)
                    {
                        shieldLeftHand = child;
                        break;
                    }
                }
            }

            skeletonCached = hips != null && shoulderR != null && handR != null;
        }

        private void RegisterBindBone(Transform bone)
        {
            if (bone != null && !bindRotations.ContainsKey(bone))
            {
                bindRotations[bone] = bone.localRotation;
            }
        }

        private void RegisterCanonicalBindBone(Transform bone, Quaternion canonicalLocalRot)
        {
            if (bone != null)
            {
                bindRotations[bone] = canonicalLocalRot;
                bone.localRotation = canonicalLocalRot;
            }
        }

        private void RestoreBindPose()
        {
            foreach (KeyValuePair<Transform, Quaternion> kvp in bindRotations)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.localRotation = kvp.Value;
                }
            }
        }

        private void EnsureWeaponAndShieldScale()
        {
            float rootScaleFactor = (rootBone != null && rootBone.localScale.x > 0.0001f && rootBone.localScale.x < 0.1f)
                ? (1f / rootBone.localScale.x)
                : 100f;

            if (weaponRightHand != null && weaponRightHand != handR && weaponRightHand.GetComponentInChildren<MeshRenderer>() != null)
            {
                if (weaponRightHand.parent != null && weaponRightHand.parent.lossyScale.x < 0.05f)
                {
                    weaponRightHand.localScale = Vector3.one * rootScaleFactor;
                }
                weaponRightHand.localPosition = new Vector3(3.2f, 0f, 0f);
            }

            if (shieldLeftHand != null && shieldLeftHand != handL && shieldLeftHand.GetComponentInChildren<MeshRenderer>() != null)
            {
                if (shieldLeftHand.parent != null && shieldLeftHand.parent.lossyScale.x < 0.05f)
                {
                    shieldLeftHand.localScale = Vector3.one * rootScaleFactor;
                }
                shieldLeftHand.localPosition = new Vector3(-3.2f, 0f, 0f);
            }
        }

        private void ApplyProceduralSkeletonPose()
        {
            if (!skeletonCached) return;

            RestoreBindPose();

            float time = (Application.isPlaying ? Time.time : 0f) * breatheSpeed + idleTimeOffset;
            float breath = Application.isPlaying ? Mathf.Sin(time) : 0f;
            float sway = Application.isPlaying ? Mathf.Sin(time * 0.75f) : 0f;

            // Heroic upright RPG guard stance vectors in character-local space (+X right, +Y up, +Z forward)
            Vector3 rightUpperArmDir = new Vector3(0.42f, -0.76f, 0.34f + breath * 0.04f);
            Vector3 rightForearmDir = new Vector3(0.05f, 0.24f + breath * 0.06f, 0.92f);
            Vector3 leftUpperArmDir = new Vector3(-0.36f, -0.68f, 0.56f);
            Vector3 leftForearmDir = new Vector3(0.24f, 0.16f + breath * 0.04f, 0.92f);
            Vector3 bladeUpDir = new Vector3(0.04f, 0.85f + breath * 0.05f, 0.52f);
            float torsoPitch = -1.5f + breath * (breatheHeight * 22f);
            float torsoTwist = sway * idleSwayAngle;

            bool animateLegs = false;
            float rThighPitchDeg = 0f;
            float rShinPitchDeg = 0f;
            float lThighPitchDeg = 0f;
            float lShinPitchDeg = 0f;

            switch (poseState)
            {
                case CinematicPoseState.ReadyDraw:
                {
                    // Smooth draw-and-salute flourish: pull blade low-left -> sweep up into gleaming hero salute -> settle
                    float t = Mathf.Clamp01(posePhase);
                    float lift = Mathf.Sin(t * Mathf.PI);
                    rightUpperArmDir = Vector3.Lerp(rightUpperArmDir, new Vector3(0.32f, 0.42f, 0.72f), lift);
                    rightForearmDir = Vector3.Lerp(rightForearmDir, new Vector3(-0.08f, 0.82f, 0.55f), lift);
                    leftUpperArmDir = Vector3.Lerp(leftUpperArmDir, new Vector3(-0.32f, -0.45f, 0.80f), lift);
                    leftForearmDir = Vector3.Lerp(leftForearmDir, new Vector3(0.32f, 0.28f, 0.88f), lift);
                    bladeUpDir = Vector3.Slerp(bladeUpDir, new Vector3(-0.08f, 0.96f, 0.25f), lift);
                    torsoPitch = Mathf.Lerp(torsoPitch, -10f, lift);
                    torsoTwist = Mathf.Lerp(torsoTwist, -14f, lift);
                    break;
                }

                case CinematicPoseState.Taunt:
                {
                    // Rival battle-cry pump: raise weapon high & pump twice
                    float t = Mathf.Clamp01(posePhase);
                    float env = Mathf.Sin(t * Mathf.PI);
                    float pump = 0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 3.0f);
                    float k = Mathf.Clamp01(env * (0.7f + 0.3f * pump));
                    rightUpperArmDir = Vector3.Lerp(rightUpperArmDir, new Vector3(0.35f, 0.78f, 0.28f), k);
                    rightForearmDir = Vector3.Lerp(rightForearmDir, new Vector3(0.05f, 0.96f, 0.18f), k);
                    leftUpperArmDir = Vector3.Lerp(leftUpperArmDir, new Vector3(-0.52f, -0.35f, 0.65f), k);
                    leftForearmDir = Vector3.Lerp(leftForearmDir, new Vector3(0.18f, 0.32f, 0.88f), k);
                    bladeUpDir = Vector3.Slerp(bladeUpDir, new Vector3(0.05f, 0.98f, 0.14f), k);
                    torsoPitch = Mathf.Lerp(torsoPitch, -12f, k);
                    torsoTwist = Mathf.Lerp(torsoTwist, 16f * Mathf.Sin(t * Mathf.PI * 2f), env);
                    break;
                }

                case CinematicPoseState.Run:
                {
                    // Dynamic forward sprint along X-axis with pumping arms and alternating leg stride
                    animateLegs = true;
                    float s = Mathf.Sin(runCyclePhase);
                    float c = Mathf.Cos(runCyclePhase);

                    rThighPitchDeg = s * 40f;
                    float rKneeFlex = Mathf.Clamp01(0.5f - 0.5f * Mathf.Cos(runCyclePhase - 0.55f)) * 58f;
                    rShinPitchDeg = rThighPitchDeg - rKneeFlex;

                    float lPhase = runCyclePhase + Mathf.PI;
                    lThighPitchDeg = Mathf.Sin(lPhase) * 40f;
                    float lKneeFlex = Mathf.Clamp01(0.5f - 0.5f * Mathf.Cos(lPhase - 0.55f)) * 58f;
                    lShinPitchDeg = lThighPitchDeg - lKneeFlex;

                    // Aggressive forward charge lean; weapon swept back ready to cleave, shield raised forward
                    torsoPitch = 16f + Mathf.Abs(c) * 3f;
                    torsoTwist = -s * 12f;

                    rightUpperArmDir = new Vector3(0.48f, -0.58f, -0.32f - s * 0.22f);
                    rightForearmDir = new Vector3(0.18f, -0.10f, 0.85f - s * 0.18f);
                    leftUpperArmDir = new Vector3(-0.42f, -0.52f, 0.65f + s * 0.22f);
                    leftForearmDir = new Vector3(0.28f, 0.22f, 0.90f);
                    bladeUpDir = new Vector3(0.12f, 0.60f, -0.78f);
                    break;
                }

                case CinematicPoseState.AttackWindup:
                {
                    float t = Mathf.Clamp01(posePhase);
                    rightUpperArmDir = Vector3.Lerp(rightUpperArmDir, new Vector3(0.50f, 0.38f, -0.22f), t);
                    rightForearmDir = Vector3.Lerp(rightForearmDir, new Vector3(0.15f, 0.88f, -0.26f), t);
                    leftUpperArmDir = Vector3.Lerp(leftUpperArmDir, new Vector3(-0.48f, -0.52f, 0.58f), t);
                    leftForearmDir = Vector3.Lerp(leftForearmDir, new Vector3(-0.10f, 0.25f, 0.92f), t);
                    bladeUpDir = Vector3.Slerp(bladeUpDir, new Vector3(0.10f, 0.78f, -0.62f), t);
                    torsoPitch = Mathf.Lerp(torsoPitch, -14f, t);
                    torsoTwist = Mathf.Lerp(torsoTwist, -26f, t);
                    break;
                }

                case CinematicPoseState.AttackStrike:
                case CinematicPoseState.ClashHold:
                {
                    float t = poseState == CinematicPoseState.ClashHold ? 1f : Mathf.Clamp01(posePhase);
                    Vector3 windUpper = new Vector3(0.50f, 0.38f, -0.22f);
                    Vector3 windFore = new Vector3(0.15f, 0.88f, -0.26f);
                    Vector3 windBlade = new Vector3(0.10f, 0.78f, -0.62f);

                    Vector3 cleaveUpper = new Vector3(0.16f, -0.18f, 0.96f);
                    Vector3 cleaveFore = new Vector3(-0.10f, -0.18f, 0.96f);
                    Vector3 cleaveBlade = new Vector3(-0.04f, 0.16f, 0.98f);

                    rightUpperArmDir = Vector3.Lerp(windUpper, cleaveUpper, t);
                    rightForearmDir = Vector3.Lerp(windFore, cleaveFore, t);
                    leftUpperArmDir = new Vector3(-0.55f, -0.60f, 0.30f);
                    leftForearmDir = new Vector3(-0.18f, 0.12f, 0.86f);
                    bladeUpDir = Vector3.Slerp(windBlade, cleaveBlade, t);
                    torsoPitch = Mathf.Lerp(-14f, 18f, t);
                    torsoTwist = Mathf.Lerp(-26f, 28f, t);

                    // Braced wide lunge stance for legs during strike/clash
                    animateLegs = true;
                    rThighPitchDeg = Mathf.Lerp(0f, 22f, t);
                    rShinPitchDeg = Mathf.Lerp(0f, -6f, t);
                    lThighPitchDeg = Mathf.Lerp(0f, -20f, t);
                    lShinPitchDeg = Mathf.Lerp(0f, -26f, t);
                    break;
                }

                case CinematicPoseState.AttackRecover:
                {
                    float t = Mathf.Clamp01(posePhase);
                    Vector3 cleaveUpper = new Vector3(0.16f, -0.18f, 0.96f);
                    Vector3 cleaveFore = new Vector3(-0.10f, -0.18f, 0.96f);
                    Vector3 cleaveBlade = new Vector3(-0.04f, 0.16f, 0.98f);

                    rightUpperArmDir = Vector3.Lerp(cleaveUpper, rightUpperArmDir, t);
                    rightForearmDir = Vector3.Lerp(cleaveFore, rightForearmDir, t);
                    bladeUpDir = Vector3.Slerp(cleaveBlade, bladeUpDir, t);
                    torsoPitch = Mathf.Lerp(18f, torsoPitch, t);
                    torsoTwist = Mathf.Lerp(28f, torsoTwist, t);
                    break;
                }
            }

            // Spine & head lean / counter-rotation so gaze stays locked on target
            RotateBoneInCharacterSpace(spine01, new Vector3(torsoPitch * 0.40f, torsoTwist * 0.40f, 0f));
            RotateBoneInCharacterSpace(spine02, new Vector3(torsoPitch * 0.35f, torsoTwist * 0.35f, 0f));
            RotateBoneInCharacterSpace(spine03, new Vector3(torsoPitch * 0.25f, torsoTwist * 0.25f, 0f));
            RotateBoneInCharacterSpace(head, new Vector3(-torsoPitch * 0.80f, -torsoTwist * 0.65f, 0f));

            // Arms
            AimLimb(shoulderR, elbowR, rightUpperArmDir);
            AimLimb(elbowR, handR, rightForearmDir);
            AimLimb(shoulderL, elbowL, leftUpperArmDir);
            AimLimb(elbowL, handL, leftForearmDir);

            // Legs (during Run & Clash lunge)
            if (animateLegs)
            {
                AimLimb(upperLegR, lowerLegR, PitchDegToDownwardDir(rThighPitchDeg, 0.04f));
                AimLimb(lowerLegR, ankleR, PitchDegToDownwardDir(rShinPitchDeg, 0.03f));
                AimLimb(upperLegL, lowerLegL, PitchDegToDownwardDir(lThighPitchDeg, -0.04f));
                AimLimb(lowerLegL, ankleL, PitchDegToDownwardDir(lShinPitchDeg, -0.03f));
            }

            // Right-Hand Weapon Orientation
            if (weaponRightHand != null && weaponRightHand != handR)
            {
                Vector3 worldBladeUp = transform.TransformDirection(bladeUpDir.normalized);
                Vector3 worldBladeFace = transform.TransformDirection(Vector3.forward);
                if (Vector3.Cross(worldBladeFace, worldBladeUp).sqrMagnitude < 0.001f)
                {
                    worldBladeFace = transform.TransformDirection(Vector3.right);
                }
                weaponRightHand.rotation = Quaternion.LookRotation(worldBladeFace, worldBladeUp);
            }

            // Left-Hand Shield Orientation
            if (shieldLeftHand != null && shieldLeftHand != handL && shieldLeftHand.GetComponentInChildren<MeshRenderer>() != null)
            {
                Vector3 shieldOutward = transform.TransformDirection(new Vector3(-0.32f, 0.06f, 0.94f).normalized);
                Vector3 shieldUp = transform.TransformDirection(Vector3.up);
                shieldLeftHand.rotation = Quaternion.LookRotation(shieldOutward, shieldUp) * Quaternion.Euler(0f, 90f, 0f);
            }
        }

        private static Vector3 PitchDegToDownwardDir(float forwardPitchDeg, float lateralX)
        {
            float rad = forwardPitchDeg * Mathf.Deg2Rad;
            return new Vector3(lateralX, -Mathf.Cos(rad), Mathf.Sin(rad)).normalized;
        }

        private void RotateBoneInCharacterSpace(Transform bone, Vector3 charSpaceEuler)
        {
            if (bone == null) return;
            Quaternion worldDelta = transform.rotation * Quaternion.Euler(charSpaceEuler) * Quaternion.Inverse(transform.rotation);
            bone.rotation = worldDelta * bone.rotation;
        }

        private void AimLimb(Transform joint, Transform childJoint, Vector3 targetCharSpaceDir)
        {
            if (joint == null || childJoint == null) return;
            Vector3 currentWorldDir = (childJoint.position - joint.position).normalized;
            if (currentWorldDir.sqrMagnitude < 0.0001f) return;

            Vector3 targetWorldDir = transform.TransformDirection(targetCharSpaceDir.normalized);
            Quaternion deltaWorldRot = Quaternion.FromToRotation(currentWorldDir, targetWorldDir);
            joint.rotation = deltaWorldRot * joint.rotation;
        }

        private void TriggerAnimator(string triggerName)
        {
            if (!Application.isPlaying || !HasValidAnimatorController || !animator.enabled || string.IsNullOrEmpty(triggerName))
            {
                return;
            }

            int hash = Animator.StringToHash(triggerName);
            if (cachedAnimatorParamHashes.Contains(hash))
            {
                animator.SetTrigger(hash);
            }
        }

        private void SetAnimatorBool(string boolName, bool value)
        {
            if (!Application.isPlaying || !HasValidAnimatorController || !animator.enabled || string.IsNullOrEmpty(boolName))
            {
                return;
            }

            int hash = Animator.StringToHash(boolName);
            if (cachedAnimatorParamHashes.Contains(hash))
            {
                animator.SetBool(hash, value);
            }
        }

        private void SetWeaponTrailEmitting(bool emitting)
        {
            if (weaponTrail == null) return;
            if (emitting)
            {
                weaponTrail.Clear();
            }
            weaponTrail.emitting = emitting;
        }

        private void SetupWeaponTrail()
        {
            if (!Application.isPlaying || weaponRightHand == null) return;
            weaponTrail = weaponRightHand.GetComponentInChildren<TrailRenderer>();
            if (weaponTrail != null) return;

            GameObject trailGo = new GameObject("CinematicWeaponTrailVFX");
            trailGo.transform.SetParent(weaponRightHand, false);
            trailGo.transform.localPosition = new Vector3(0f, 0.78f, 0f);

            weaponTrail = trailGo.AddComponent<TrailRenderer>();
            weaponTrail.time = 0.24f;
            weaponTrail.startWidth = 0.26f;
            weaponTrail.endWidth = 0.01f;
            weaponTrail.minVertexDistance = 0.04f;

            Shader trailShader = Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");
            Material trailMat = new Material(trailShader);
            if (trailMat.HasProperty("_BaseColor")) trailMat.SetColor("_BaseColor", weaponTrailColor);
            else if (trailMat.HasProperty("_Color")) trailMat.color = weaponTrailColor;

            weaponTrail.material = trailMat;
            weaponTrail.startColor = weaponTrailColor;
            weaponTrail.endColor = new Color(weaponTrailColor.r, weaponTrailColor.g, weaponTrailColor.b, 0f);
            weaponTrail.emitting = false;
        }

        private void EnsureGroundContactShadow()
        {
            if (!Application.isPlaying) return;
            if (groundShadowGo == null)
            {
                Transform existing = transform.Find("GroundContactShadow");
                if (existing != null) groundShadowGo = existing.gameObject;
            }

            if (groundShadowGo != null) return;

            groundShadowGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            groundShadowGo.name = "GroundContactShadow";
            groundShadowGo.transform.SetParent(transform, false);
            groundShadowGo.transform.localPosition = new Vector3(0f, 0.01f, 0f);
            groundShadowGo.transform.localRotation = Quaternion.identity;
            groundShadowGo.transform.localScale = new Vector3(0.84f, 0.004f, 0.48f);

            Collider col = groundShadowGo.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Renderer r = groundShadowGo.GetComponent<Renderer>();
            if (r != null)
            {
                Shader shadowShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                Material shadowMat = new Material(shadowShader);
                Color shadowCol = new Color(0.02f, 0.05f, 0.02f, 0.40f);
                if (shadowMat.HasProperty("_BaseColor")) shadowMat.SetColor("_BaseColor", shadowCol);
                if (shadowMat.HasProperty("_Color")) shadowMat.color = shadowCol;
                r.material = shadowMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
        }
    }
}
