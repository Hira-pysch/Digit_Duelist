using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Manages grounded 2D/2.5D RPG battle positioning, skeletal combat stances,
    /// idle breathing, forward attack lunges, weapon slashes, damage recoil,
    /// hit flashes, victory triumph, and defeat collapse.
    /// </summary>
    [ExecuteAlways]
    public class CharacterDuelVisuals : MonoBehaviour
    {
        public const float DuelGroundY = StageBackgroundManager.BattleGroundY; // -2.28f on grassy platform
        public const float DuelOffsetX = 4.1f;
        public const float DuelScale = 1.3f;
        public const float PlayerFacingYaw = 105f;  // Faces RIGHT toward Enemy with 3/4 view
        public const float EnemyFacingYaw = -105f;  // Faces LEFT toward Player with 3/4 view

        private enum ActionPoseState
        {
            Idle,
            AttackWindup,
            AttackStrike,
            AttackRecover,
            HitRecoil,
            Victory,
            Defeat
        }

        [Header("Character Identity")]
        [SerializeField] private bool isPlayer = true;
        [SerializeField] private Transform weaponRightHand;
        [SerializeField] private Transform shieldLeftHand;
        [SerializeField] private Animator animator;

        [Header("Procedural Idle")]
        [SerializeField] private bool enableIdleBreathing = true;
        [SerializeField] private float breatheSpeed = 2.4f;
        [SerializeField] private float breatheHeight = 0.06f;
        [SerializeField] private float idleSwayAngle = 2.2f;

        [Header("Combat Movement Settings")]
        [SerializeField] private float lungeDistance = 4.2f;
        [SerializeField] private float attackDuration = 0.48f;
        [SerializeField] private float recoilDistance = 0.55f;

        private Vector3 defaultPosition;
        private Quaternion defaultRotation;
        private TrailRenderer weaponTrail;
        private GameObject groundShadowGo;

        private Renderer[] characterRenderers;
        private readonly List<Color> originalColors = new List<Color>();
        private Coroutine activeActionCoroutine;
        private bool isPerformingAction = false;
        private bool isDead = false;

        private ActionPoseState poseState = ActionPoseState.Idle;
        private float posePhase = 0f;

        // Cached Synty skeleton joints for grounded RPG combat stance (prevents T-pose)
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

        // Canonical Synty PolygonKnights upright FBX rest-pose rotations (prevents Edit-Mode/reload compounding)
        private static readonly Quaternion SyntyHipsBindRot = new Quaternion(0.46113664f, -0.5360532f, -0.46113664f, 0.5360532f);
        private static readonly Quaternion SyntySpine01BindRot = new Quaternion(0.9950197f, -0.09967895f, 0f, 0f);
        private static readonly Quaternion SyntySpine02BindRot = new Quaternion(0.99518615f, -0.098002784f, 0f, 0f);
        private static readonly Quaternion SyntySpine03BindRot = new Quaternion(0.9938103f, -0.11109032f, 0f, 0f);
        private static readonly Quaternion SyntyNeckBindRot = new Quaternion(0f, 0f, 0.04173335f, 0.9991288f);
        private static readonly Quaternion SyntyHeadBindRot = new Quaternion(0.458571f, -0.5382496f, 0.458571f, 0.5382496f);
        private static readonly Quaternion SyntyClavicleLBindRot = new Quaternion(-0.57854766f, 0.6324858f, -0.3525135f, -0.37547135f);
        private static readonly Quaternion SyntyClavicleRBindRot = new Quaternion(0.6324858f, 0.57854766f, 0.37547132f, -0.3525135f);

        private readonly Dictionary<Transform, Quaternion> bindRotations = new Dictionary<Transform, Quaternion>();
        private bool skeletonCached = false;

        public bool IsPlayer => isPlayer;
        public Vector3 DefaultPosition => defaultPosition;
        public Vector3 DefaultWorldPosition => transform.parent != null ? transform.parent.TransformPoint(defaultPosition) : defaultPosition;
        public Animator CharacterAnimator => animator;

        private void Awake()
        {
            InitializeCharacter();
        }

        private void OnEnable()
        {
            InitializeCharacter();
        }

        private void OnDisable()
        {
            RestoreBindPose();
        }

        private void InitializeCharacter()
        {
            EnforceGroundedDuelPlacement();
            CacheSkeletonAndBindPose();
            EnsureWeaponAndShieldScale();

            if (Application.isPlaying)
            {
                SetupWeaponTrail();
                EnsureGroundContactShadow();
                CacheRenderers();
            }
        }

        /// <summary>
        /// Ensures Player_Knight stands firmly on the left facing right, and Enemy_Challenger
        /// stands firmly on the right facing left, both grounded at the exact grassy platform surface.
        /// </summary>
        public void EnforceGroundedDuelPlacement()
        {
            Vector3 targetPos = new Vector3(isPlayer ? -DuelOffsetX : DuelOffsetX, DuelGroundY, 0f);
            Quaternion targetRot = Quaternion.Euler(0f, isPlayer ? PlayerFacingYaw : EnemyFacingYaw, 0f);
            Vector3 targetScale = Vector3.one * DuelScale;

            defaultPosition = targetPos;
            defaultRotation = targetRot;

            if (!isPerformingAction && !isDead)
            {
                transform.localPosition = defaultPosition;
                transform.localRotation = defaultRotation;
            }

            if ((transform.localScale - targetScale).sqrMagnitude > 0.001f)
            {
                transform.localScale = targetScale;
            }
        }

        private void CacheSkeletonAndBindPose()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            // Disable broken Animator controller if clips/controller are missing so it never forces T-pose
            if (animator != null)
            {
                bool hasValidController = animator.runtimeAnimatorController != null;
                if (!hasValidController && animator.enabled)
                {
                    animator.enabled = false;
                }
            }

            if (skeletonCached && hips != null && shoulderR != null && handR != null)
            {
                return;
            }

            RestoreBindPose();
            bindRotations.Clear();

            Transform[] allTransforms = GetComponentsInChildren<Transform>(true);
            foreach (Transform t in allTransforms)
            {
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
                }
            }

            // Synty PolygonKnights characters share identical FBX rest-pose spine rotations; using the
            // canonical rest quaternions guarantees zero posture drift even after Edit-Mode reloads.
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
            }

            RegisterBindBone(shoulderL);
            RegisterBindBone(elbowL);
            RegisterBindBone(handL);
            RegisterBindBone(shoulderR);
            RegisterBindBone(elbowR);
            RegisterBindBone(handR);

            // Auto-locate weapon/shield meshes if not explicitly wired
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

            skeletonCached = (hips != null && shoulderR != null && handR != null);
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

        /// <summary>
        /// Fixes the 0.01 Synty Root bone scale compensation on attached weapons & shields
        /// so weapons render at 1:1 character scale instead of 1% scale.
        /// Never scales actual hand bones if shieldLeftHand/weaponRightHand points to a bone.
        /// </summary>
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

        private void EnsureGroundContactShadow()
        {
            if (!Application.isPlaying) return;
            if (groundShadowGo == null)
            {
                Transform existing = transform.Find("GroundContactShadow");
                if (existing != null)
                {
                    groundShadowGo = existing.gameObject;
                }
            }

            if (groundShadowGo == null)
            {
                groundShadowGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                groundShadowGo.name = "GroundContactShadow";
                groundShadowGo.transform.SetParent(transform, false);
                groundShadowGo.transform.localPosition = new Vector3(0f, 0.01f, 0f);
                groundShadowGo.transform.localRotation = Quaternion.identity;
                groundShadowGo.transform.localScale = new Vector3(0.82f, 0.004f, 0.46f);

                Collider col = groundShadowGo.GetComponent<Collider>();
                if (col != null) Destroy(col);

                Renderer r = groundShadowGo.GetComponent<Renderer>();
                if (r != null)
                {
                    Shader shadowShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                    Material shadowMat = new Material(shadowShader);
                    Color shadowCol = new Color(0.02f, 0.05f, 0.02f, 0.38f);
                    if (shadowMat.HasProperty("_BaseColor")) shadowMat.SetColor("_BaseColor", shadowCol);
                    if (shadowMat.HasProperty("_Color")) shadowMat.color = shadowCol;
                    r.material = shadowMat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                }
            }
        }

        private void SetupWeaponTrail()
        {
            if (!Application.isPlaying || weaponRightHand == null) return;
            weaponTrail = weaponRightHand.GetComponentInChildren<TrailRenderer>();
            if (weaponTrail == null)
            {
                GameObject trailGo = new GameObject("WeaponTrailVFX");
                trailGo.transform.SetParent(weaponRightHand, false);
                trailGo.transform.localPosition = new Vector3(0f, 0.75f, 0f);

                weaponTrail = trailGo.AddComponent<TrailRenderer>();
                weaponTrail.time = 0.2f;
                weaponTrail.startWidth = 0.24f;
                weaponTrail.endWidth = 0.01f;
                weaponTrail.minVertexDistance = 0.04f;

                Material trailMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Mobile/Particles/Additive") ?? Shader.Find("Sprites/Default"));
                Color trailCol = isPlayer ? new Color(0.2f, 0.88f, 1f, 0.9f) : new Color(1f, 0.45f, 0.15f, 0.9f);
                if (trailMat.HasProperty("_BaseColor")) trailMat.SetColor("_BaseColor", trailCol);
                else if (trailMat.HasProperty("_Color")) trailMat.color = trailCol;

                weaponTrail.material = trailMat;
                weaponTrail.startColor = trailCol;
                weaponTrail.endColor = new Color(trailCol.r, trailCol.g, trailCol.b, 0f);
                weaponTrail.emitting = false;
            }
        }

        private void Start()
        {
            InitializeCharacter();
        }

        private void CacheRenderers()
        {
            if (!Application.isPlaying) return;
            characterRenderers = GetComponentsInChildren<Renderer>();
            originalColors.Clear();
            foreach (var r in characterRenderers)
            {
                if (r == null || (groundShadowGo != null && r.gameObject == groundShadowGo) || (weaponTrail != null && r == weaponTrail))
                {
                    originalColors.Add(Color.white);
                    continue;
                }

                if (r.material != null && r.material.HasProperty("_BaseColor"))
                {
                    originalColors.Add(r.material.GetColor("_BaseColor"));
                }
                else if (r.material != null && r.material.HasProperty("_Color"))
                {
                    originalColors.Add(r.material.color);
                }
                else
                {
                    originalColors.Add(Color.white);
                }
            }
        }

        private void LateUpdate()
        {
            if (!skeletonCached)
            {
                CacheSkeletonAndBindPose();
            }

            EnsureWeaponAndShieldScale();

            // Keep feet firmly planted on the ground during Idle
            if (!isPerformingAction && !isDead)
            {
                poseState = ActionPoseState.Idle;
                transform.localPosition = defaultPosition;
                transform.localRotation = defaultRotation;
            }

            ApplyProceduralSkeletonPose();
        }

        /// <summary>
        /// Poses the character's spine, head, arms, shield, and weapon so the fighter stands in a
        /// natural RPG battle guard stance with feet planted on the ground (replacing the T-pose).
        /// </summary>
        private void ApplyProceduralSkeletonPose()
        {
            if (!skeletonCached) return;

            RestoreBindPose();

            float phaseOffset = isPlayer ? 0f : 1.7f;
            float time = (Application.isPlaying ? Time.time : 0f) * breatheSpeed + phaseOffset;
            float breath = (enableIdleBreathing && Application.isPlaying) ? Mathf.Sin(time) : 0f;
            float sway = (enableIdleBreathing && Application.isPlaying) ? Mathf.Sin(time * 0.75f) : 0f;

            // Default RPG guard stance vectors in character-local space (+X right, +Y up, +Z forward)
            Vector3 rightUpperArmDir;
            Vector3 rightForearmDir;
            Vector3 leftUpperArmDir;
            Vector3 leftForearmDir;
            Vector3 bladeUpDir;
            float torsoPitch = 0f;
            float torsoTwist = 0f;

            if (isPlayer)
            {
                // Knight upright sword & shield guard stance
                rightUpperArmDir = new Vector3(0.42f, -0.78f, 0.32f + breath * 0.04f);
                rightForearmDir = new Vector3(0.05f, 0.24f + breath * 0.06f, 0.92f);
                leftUpperArmDir = new Vector3(-0.36f, -0.68f, 0.56f);
                leftForearmDir = new Vector3(0.24f, 0.16f + breath * 0.04f, 0.92f);
                bladeUpDir = new Vector3(0.04f, 0.84f + breath * 0.05f, 0.54f);
                torsoPitch = -1.5f + breath * (breatheHeight * 22f);
                torsoTwist = sway * idleSwayAngle;
            }
            else
            {
                // Challenger upright halberd ready stance
                rightUpperArmDir = new Vector3(0.45f, -0.72f, 0.36f + breath * 0.04f);
                rightForearmDir = new Vector3(-0.08f, 0.30f + breath * 0.06f, 0.92f);
                leftUpperArmDir = new Vector3(-0.38f, -0.66f, 0.62f);
                leftForearmDir = new Vector3(0.32f, 0.12f + breath * 0.04f, 0.90f);
                bladeUpDir = new Vector3(-0.05f, 0.90f + breath * 0.04f, 0.42f);
                torsoPitch = -1.5f + breath * (breatheHeight * 22f);
                torsoTwist = sway * idleSwayAngle;
            }

            switch (poseState)
            {
                case ActionPoseState.AttackWindup:
                {
                    float t = Mathf.Clamp01(posePhase);
                    rightUpperArmDir = Vector3.Lerp(rightUpperArmDir, new Vector3(0.50f, 0.35f, -0.20f), t);
                    rightForearmDir = Vector3.Lerp(rightForearmDir, new Vector3(0.15f, 0.85f, -0.25f), t);
                    leftUpperArmDir = Vector3.Lerp(leftUpperArmDir, new Vector3(-0.48f, -0.55f, 0.55f), t);
                    leftForearmDir = Vector3.Lerp(leftForearmDir, new Vector3(-0.10f, 0.25f, 0.92f), t);
                    bladeUpDir = Vector3.Lerp(bladeUpDir, new Vector3(0.10f, 0.78f, -0.62f), t);
                    torsoPitch = Mathf.Lerp(torsoPitch, -14f, t);
                    torsoTwist = Mathf.Lerp(torsoTwist, -24f, t);
                    break;
                }
                case ActionPoseState.AttackStrike:
                {
                    float t = Mathf.Clamp01(posePhase);
                    Vector3 windUpper = new Vector3(0.50f, 0.35f, -0.20f);
                    Vector3 windFore = new Vector3(0.15f, 0.85f, -0.25f);
                    Vector3 windBlade = new Vector3(0.10f, 0.78f, -0.62f);

                    Vector3 cleaveUpper = new Vector3(0.18f, -0.25f, 0.95f);
                    Vector3 cleaveFore = new Vector3(-0.12f, -0.32f, 0.94f);
                    Vector3 cleaveBlade = new Vector3(-0.05f, -0.28f, 0.96f);

                    rightUpperArmDir = Vector3.Lerp(windUpper, cleaveUpper, t);
                    rightForearmDir = Vector3.Lerp(windFore, cleaveFore, t);
                    leftUpperArmDir = new Vector3(-0.55f, -0.65f, 0.25f);
                    leftForearmDir = new Vector3(-0.20f, 0.10f, 0.85f);
                    bladeUpDir = Vector3.Slerp(windBlade, cleaveBlade, t);
                    torsoPitch = Mathf.Lerp(-14f, 18f, t);
                    torsoTwist = Mathf.Lerp(-24f, 26f, t);
                    break;
                }
                case ActionPoseState.AttackRecover:
                {
                    float t = Mathf.Clamp01(posePhase);
                    Vector3 cleaveUpper = new Vector3(0.18f, -0.25f, 0.95f);
                    Vector3 cleaveFore = new Vector3(-0.12f, -0.32f, 0.94f);
                    Vector3 cleaveBlade = new Vector3(-0.05f, -0.28f, 0.96f);

                    rightUpperArmDir = Vector3.Lerp(cleaveUpper, rightUpperArmDir, t);
                    rightForearmDir = Vector3.Lerp(cleaveFore, rightForearmDir, t);
                    bladeUpDir = Vector3.Slerp(cleaveBlade, bladeUpDir, t);
                    torsoPitch = Mathf.Lerp(18f, torsoPitch, t);
                    torsoTwist = Mathf.Lerp(26f, torsoTwist, t);
                    break;
                }
                case ActionPoseState.HitRecoil:
                {
                    float t = Mathf.Clamp01(posePhase);
                    rightUpperArmDir = Vector3.Lerp(rightUpperArmDir, new Vector3(0.65f, -0.35f, -0.25f), t);
                    rightForearmDir = Vector3.Lerp(rightForearmDir, new Vector3(0.35f, 0.45f, 0.55f), t);
                    leftUpperArmDir = Vector3.Lerp(leftUpperArmDir, new Vector3(-0.55f, -0.30f, 0.45f), t);
                    leftForearmDir = Vector3.Lerp(leftForearmDir, new Vector3(0.15f, 0.50f, 0.75f), t);
                    bladeUpDir = Vector3.Lerp(bladeUpDir, new Vector3(0.35f, 0.85f, -0.20f), t);
                    torsoPitch = Mathf.Lerp(torsoPitch, -18f, t);
                    torsoTwist = Mathf.Lerp(torsoTwist, -18f, t);
                    break;
                }
                case ActionPoseState.Victory:
                {
                    float t = Mathf.Clamp01(posePhase);
                    rightUpperArmDir = Vector3.Lerp(rightUpperArmDir, new Vector3(0.25f, 0.85f, 0.25f), t);
                    rightForearmDir = Vector3.Lerp(rightForearmDir, new Vector3(0.05f, 0.98f, 0.15f), t);
                    leftUpperArmDir = Vector3.Lerp(leftUpperArmDir, new Vector3(-0.45f, -0.45f, 0.65f), t);
                    leftForearmDir = Vector3.Lerp(leftForearmDir, new Vector3(0.15f, 0.35f, 0.88f), t);
                    bladeUpDir = Vector3.Lerp(bladeUpDir, new Vector3(0.0f, 1.0f, 0.08f), t);
                    torsoPitch = Mathf.Lerp(torsoPitch, -8f, t);
                    break;
                }
                case ActionPoseState.Defeat:
                {
                    rightUpperArmDir = new Vector3(0.45f, -0.85f, 0.20f);
                    rightForearmDir = new Vector3(0.20f, -0.75f, 0.55f);
                    leftUpperArmDir = new Vector3(-0.45f, -0.85f, 0.20f);
                    leftForearmDir = new Vector3(-0.20f, -0.75f, 0.55f);
                    bladeUpDir = new Vector3(0.2f, 0.15f, 0.95f);
                    break;
                }
            }

            // Apply subtle upper-body breathing & combat lean (feet remain 100% locked on ground)
            RotateBoneInCharacterSpace(spine01, new Vector3(torsoPitch * 0.40f, torsoTwist * 0.4f, 0f));
            RotateBoneInCharacterSpace(spine02, new Vector3(torsoPitch * 0.35f, torsoTwist * 0.35f, 0f));
            RotateBoneInCharacterSpace(spine03, new Vector3(torsoPitch * 0.25f, torsoTwist * 0.25f, 0f));
            RotateBoneInCharacterSpace(head, new Vector3(-torsoPitch * 0.85f, -torsoTwist * 0.65f, 0f));

            // Pose Right Arm (Weapon Arm)
            AimLimb(shoulderR, elbowR, rightUpperArmDir);
            AimLimb(elbowR, handR, rightForearmDir);

            // Pose Left Arm (Shield / Off-hand Arm)
            AimLimb(shoulderL, elbowL, leftUpperArmDir);
            AimLimb(elbowL, handL, leftForearmDir);

            // Orient Right-Hand Weapon (Broadsword / Halberd blade extends along local +Y)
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

            // Orient Left-Hand Shield (Heater Shield faces forward/outward on left forearm)
            if (shieldLeftHand != null && shieldLeftHand != handL && shieldLeftHand.GetComponentInChildren<MeshRenderer>() != null)
            {
                Vector3 shieldOutward = transform.TransformDirection(new Vector3(-0.32f, 0.06f, 0.94f).normalized);
                Vector3 shieldUp = transform.TransformDirection(Vector3.up);
                shieldLeftHand.rotation = Quaternion.LookRotation(shieldOutward, shieldUp) * Quaternion.Euler(0f, 90f, 0f);
            }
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

        private void StopActiveAction()
        {
            if (activeActionCoroutine != null)
            {
                StopCoroutine(activeActionCoroutine);
                activeActionCoroutine = null;
            }

            if (weaponTrail != null)
            {
                weaponTrail.emitting = false;
            }

            SetHitFlash(false);
            isPerformingAction = false;
            poseState = ActionPoseState.Idle;
            posePhase = 0f;
            transform.localPosition = defaultPosition;
            transform.localRotation = defaultRotation;
        }

        /// <summary>
        /// Executes forward attack lunge across the grassy ground with weapon slash against opponent.
        /// Optional onClashCallback fires synchronized with the forward blade clash animation.
        /// </summary>
        public void PlayAttack(Vector3 targetDirection, Action onImpactCallback, Action onClashCallback = null)
        {
            if (isDead) return;
            StopActiveAction();

            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger("Attack");
            }

            Vector3 horizontalDir = new Vector3(targetDirection.x, 0f, 0f);
            if (horizontalDir.sqrMagnitude < 0.001f)
            {
                horizontalDir = isPlayer ? Vector3.right : Vector3.left;
            }
            else
            {
                horizontalDir.Normalize();
            }

            activeActionCoroutine = StartCoroutine(AttackRoutine(horizontalDir, onImpactCallback, onClashCallback));
        }

        private IEnumerator AttackRoutine(Vector3 direction, Action onImpactCallback, Action onClashCallback)
        {
            isPerformingAction = true;
            Vector3 startPos = defaultPosition;
            Vector3 windupPos = startPos - (direction * 0.35f);
            Vector3 lungePos = startPos + (direction * lungeDistance);
            windupPos.y = defaultPosition.y;
            lungePos.y = defaultPosition.y;

            // 1. Wind-up step back & raise weapon over shoulder
            poseState = ActionPoseState.AttackWindup;
            float windupTime = attackDuration * 0.26f;
            float elapsed = 0f;
            while (elapsed < windupTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / windupTime);
                posePhase = t;
                Vector3 pos = Vector3.Lerp(startPos, windupPos, t);
                pos.y = defaultPosition.y;
                transform.localPosition = pos;
                yield return null;
            }

            // Enable weapon trail arc
            if (weaponTrail != null)
            {
                weaponTrail.Clear();
                weaponTrail.emitting = true;
            }

            // 2. Swift Forward Lunge & Cleave Strike along the ground
            poseState = ActionPoseState.AttackStrike;
            float strikeTime = attackDuration * 0.34f;
            elapsed = 0f;
            bool clashTriggered = false;
            while (elapsed < strikeTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / strikeTime);
                float easeIn = t * t;
                posePhase = easeIn;
                Vector3 pos = Vector3.Lerp(windupPos, lungePos, easeIn);
                pos.y = defaultPosition.y;
                transform.localPosition = pos;

                // Trigger blade-clash sound synchronized with the forward fencing collision
                if (!clashTriggered && t >= 0.62f)
                {
                    clashTriggered = true;
                    onClashCallback?.Invoke();
                }

                yield return null;
            }

            if (!clashTriggered)
            {
                onClashCallback?.Invoke();
            }

            posePhase = 1f;

            // Impact trigger (applies damage, updates health bar, and triggers target HitReaction)
            onImpactCallback?.Invoke();

            // Disable trail after impact
            if (weaponTrail != null)
            {
                weaponTrail.emitting = false;
            }

            // 3. Brief Impact hold
            yield return new WaitForSeconds(0.09f);

            // 4. Return smoothly to original battle position & guard stance
            poseState = ActionPoseState.AttackRecover;
            float returnTime = attackDuration * 0.40f;
            elapsed = 0f;
            while (elapsed < returnTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / returnTime);
                float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);
                posePhase = easeOut;
                Vector3 pos = Vector3.Lerp(lungePos, startPos, easeOut);
                pos.y = defaultPosition.y;
                transform.localPosition = pos;
                yield return null;
            }

            transform.localPosition = defaultPosition;
            transform.localRotation = defaultRotation;
            poseState = ActionPoseState.Idle;
            posePhase = 0f;
            isPerformingAction = false;
            activeActionCoroutine = null;
        }

        /// <summary>
        /// Plays hit recoil, red damage flash, and character shake upon receiving damage.
        /// </summary>
        public void PlayHitReaction(Vector3 hitFromDirection)
        {
            if (isDead) return;
            StopActiveAction();

            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger("Hit");
            }

            Vector3 horizontalDir = new Vector3(hitFromDirection.x, 0f, 0f);
            if (horizontalDir.sqrMagnitude < 0.001f)
            {
                horizontalDir = isPlayer ? Vector3.left : Vector3.right;
            }
            else
            {
                horizontalDir.Normalize();
            }

            activeActionCoroutine = StartCoroutine(HitReactionRoutine(horizontalDir));
        }

        private IEnumerator HitReactionRoutine(Vector3 hitDirection)
        {
            isPerformingAction = true;
            poseState = ActionPoseState.HitRecoil;

            Vector3 startPos = defaultPosition;
            // Push the character backward along the ground away from the incoming blow
            Vector3 pushBackDir = isPlayer ? Vector3.left : Vector3.right;
            if (Vector3.Dot(hitDirection, pushBackDir) > 0f)
            {
                pushBackDir = hitDirection;
            }
            Vector3 recoilPos = startPos + (pushBackDir * recoilDistance);
            recoilPos.y = defaultPosition.y;

            // Flash character red/white
            SetHitFlash(true);

            // Recoil back along the ground
            float recoilTime = 0.13f;
            float elapsed = 0f;
            while (elapsed < recoilTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / recoilTime);
                posePhase = t;
                Vector3 pos = Vector3.Lerp(startPos, recoilPos, t);
                pos.y = defaultPosition.y;
                transform.localPosition = pos;
                yield return null;
            }

            SetHitFlash(false);

            // Shake & recover to original battle position
            float recoverTime = 0.26f;
            elapsed = 0f;
            while (elapsed < recoverTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / recoverTime);
                posePhase = 1f - t;
                float shakeX = Mathf.Sin(elapsed * 45f) * (1f - t) * 0.12f;
                Vector3 pos = Vector3.Lerp(recoilPos, startPos, t) + new Vector3(shakeX, 0f, 0f);
                pos.y = defaultPosition.y;
                transform.localPosition = pos;
                yield return null;
            }

            transform.localPosition = defaultPosition;
            transform.localRotation = defaultRotation;
            poseState = ActionPoseState.Idle;
            posePhase = 0f;
            isPerformingAction = false;
            activeActionCoroutine = null;
        }

        private void SetHitFlash(bool flash)
        {
            if (!Application.isPlaying || characterRenderers == null) return;

            bool isFlashingReduced = SettingsManager.Instance != null && SettingsManager.Instance.ReduceFlashing;

            for (int i = 0; i < characterRenderers.Length; i++)
            {
                var r = characterRenderers[i];
                if (r == null || (groundShadowGo != null && r.gameObject == groundShadowGo) || (weaponTrail != null && r == weaponTrail))
                {
                    continue;
                }

                if (r.material != null)
                {
                    Color hitColor = isFlashingReduced ? new Color(0.95f, 0.82f, 0.82f, 1f) : new Color(1f, 0.32f, 0.32f, 1f);
                    Color targetCol = flash ? hitColor : (i < originalColors.Count ? originalColors[i] : Color.white);
                    if (r.material.HasProperty("_BaseColor"))
                        r.material.SetColor("_BaseColor", targetCol);
                    else if (r.material.HasProperty("_Color"))
                        r.material.color = targetCol;
                }
            }
        }

        /// <summary>
        /// Plays triumphant victory pose (weapon raised high).
        /// </summary>
        public void PlayVictory()
        {
            if (isDead) return;
            StopActiveAction();

            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger("Victory");
            }
            activeActionCoroutine = StartCoroutine(VictoryRoutine());
        }

        private IEnumerator VictoryRoutine()
        {
            isPerformingAction = true;
            poseState = ActionPoseState.Victory;
            float elapsed = 0f;
            while (elapsed < 0.35f)
            {
                elapsed += Time.deltaTime;
                posePhase = Mathf.Clamp01(elapsed / 0.35f);
                yield return null;
            }

            posePhase = 1f;

            // Celebratory hop while weapon is raised high
            float timer = 0f;
            while (true)
            {
                timer += Time.deltaTime * 5.5f;
                float hop = Mathf.Abs(Mathf.Sin(timer)) * 0.18f;
                transform.localPosition = defaultPosition + new Vector3(0f, hop, 0f);
                yield return null;
            }
        }

        /// <summary>
        /// Plays defeat collapse when health is depleted.
        /// </summary>
        public void PlayDefeat()
        {
            StopActiveAction();
            isDead = true;
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger("Defeat");
            }
            activeActionCoroutine = StartCoroutine(DefeatRoutine());
        }

        private IEnumerator DefeatRoutine()
        {
            isPerformingAction = true;
            poseState = ActionPoseState.Defeat;
            float elapsed = 0f;
            float duration = 0.45f;
            Quaternion fallRot = defaultRotation * Quaternion.Euler(-78f, 0f, 0f);
            Vector3 groundPos = defaultPosition + new Vector3(0f, 0.12f, 0f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeIn = t * t;
                posePhase = easeIn;

                transform.localPosition = Vector3.Lerp(defaultPosition, groundPos, easeIn);
                transform.localRotation = Quaternion.Slerp(defaultRotation, fallRot, easeIn);
                yield return null;
            }

            transform.localPosition = groundPos;
            transform.localRotation = fallRot;
        }

        /// <summary>
        /// Resets character stance and grounded placement for a new duel.
        /// </summary>
        public void ResetStance()
        {
            isDead = false;
            StopActiveAction();
            EnforceGroundedDuelPlacement();

            if (weaponTrail != null)
            {
                weaponTrail.emitting = false;
                weaponTrail.Clear();
            }

            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.Rebind();
                animator.Update(0f);
            }

            ApplyProceduralSkeletonPose();
        }
    }
}
