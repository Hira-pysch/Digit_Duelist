using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Manages grounded 2.5D side-view combat positioning, analytical 2-bone leg IK stance,
    /// alert breathing and ready weight-shift sway, clear opponent facing, weapon/shield posing,
    /// forward attack lunges, guard blocks, damage recoil, victory triumph, defeat collapse,
    /// and synchronized Animator state transitions.
    /// </summary>
    [ExecuteAlways]
    public class CharacterDuelVisuals : MonoBehaviour
    {
        public const float DuelGroundY = StageBackgroundManager.BattleGroundY; // -2.28f on grassy platform
        public const float DuelOffsetX = 4.2f;
        public const float DuelScale = 1.3f;
        public const float PlayerFacingYaw = 104f;  // Faces RIGHT toward Enemy with 3/4 view
        public const float EnemyFacingYaw = -104f;  // Faces LEFT toward Player with 3/4 view

        [Header("Character Identity")]
        [SerializeField] private bool isPlayer = true;
        [SerializeField] private Transform weaponRightHand;
        [SerializeField] private Transform shieldLeftHand;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform opponentTarget;

        [Header("Procedural Idle & Readiness")]
        [SerializeField] private bool enableIdleBreathing = true;
        [SerializeField] private float breatheSpeed = 2.5f;
        [SerializeField] private float breatheHeight = 0.06f;
        [SerializeField] private float idleSwayAngle = 2.2f;
        [SerializeField] private ProceduralPoseMode poseMode = ProceduralPoseMode.Auto;
        [SerializeField] private bool autoBindDefaultAnimator = true;
        [SerializeField] private FighterStanceProfile stanceProfile;

        [Header("Combat Movement Settings")]
        [SerializeField] private float lungeDistance = 1.85f;
        [SerializeField] private float attackDuration = 0.48f;
        [SerializeField] private float recoilDistance = 0.45f;
        [SerializeField] private float guardDuration = 0.42f;

        private Vector3 defaultPosition;
        private Quaternion defaultRotation;
        private TrailRenderer weaponTrail;
        private GameObject groundShadowGo;

        private Renderer[] characterRenderers;
        private readonly List<Color> originalColors = new List<Color>();
        private Coroutine activeActionCoroutine;
        private bool isPerformingAction = false;
        private bool isDead = false;
        private bool isGuarding = false;
        private float combatReadiness = 1f;
        private float targetCombatReadiness = 1f;
        private float readySettleTimer = 0f;

        private CombatActionState poseState = CombatActionState.Ready;
        private float posePhase = 0f;
        private CombatPose currentBlendedPose;
        private bool hasBlendedPose = false;

        private readonly CombatAnimatorBridge animatorBridge = new CombatAnimatorBridge();

        // Cached Synty skeleton joints (full body: hips, spine, head, arms, legs, feet)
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
        private Transform ballL;
        private Transform upperLegR;
        private Transform lowerLegR;
        private Transform ankleR;
        private Transform ballR;

        // Cached rest-pose lower-body IK metrics (in character-local space)
        private Vector3 leftAnkleRestCharPos;
        private Vector3 rightAnkleRestCharPos;
        private Quaternion leftAnkleRestCharRot = Quaternion.identity;
        private Quaternion rightAnkleRestCharRot = Quaternion.identity;
        private float leftThighLength;
        private float leftShinLength;
        private float rightThighLength;
        private float rightShinLength;
        private bool legIkReady = false;
        private bool hasShieldMesh = false;

        // Canonical Synty PolygonKnights upright FBX rest-pose transforms (prevents Edit-Mode/reload/Animator drift)
        private static readonly Vector3 SyntyHipsBindPos = new Vector3(0f, 87.62761f, 0f);
        private static readonly Quaternion SyntyHipsBindRot = new Quaternion(0.46113664f, -0.5360532f, -0.46113664f, 0.5360532f);
        private static readonly Quaternion SyntySpine01BindRot = new Quaternion(0.9950197f, -0.09967895f, 0f, 0f);
        private static readonly Quaternion SyntySpine02BindRot = new Quaternion(0.99518615f, -0.098002784f, 0f, 0f);
        private static readonly Quaternion SyntySpine03BindRot = new Quaternion(0.9938103f, -0.11109032f, 0f, 0f);
        private static readonly Quaternion SyntyNeckBindRot = new Quaternion(0f, 0f, 0.04173335f, 0.9991288f);
        private static readonly Quaternion SyntyHeadBindRot = new Quaternion(0.458571f, -0.5382496f, 0.458571f, 0.5382496f);
        private static readonly Quaternion SyntyClavicleLBindRot = new Quaternion(-0.57854766f, 0.6324858f, -0.3525135f, -0.37547135f);
        private static readonly Quaternion SyntyClavicleRBindRot = new Quaternion(0.6324858f, 0.57854766f, 0.37547132f, -0.3525135f);
        private static readonly Quaternion SyntyShoulderBindRot = new Quaternion(0.0113281235f, 0.23685996f, 0.03380652f, 0.9708894f);
        private static readonly Quaternion SyntyElbowBindRot = new Quaternion(0.0016838326f, 0.040749595f, -0.041251875f, 0.99831605f);
        private static readonly Quaternion SyntyHandBindRot = new Quaternion(0f, -0.035830766f, 0f, 0.9993579f);
        private static readonly Quaternion SyntyUpperLegLBindRot = new Quaternion(-0.7058717f, 0.04177525f, -0.064159356f, 0.70419f);
        private static readonly Quaternion SyntyUpperLegRBindRot = new Quaternion(0.04177524f, 0.7058717f, -0.70419f, -0.06415935f);
        private static readonly Quaternion SyntyLowerLegBindRot = new Quaternion(0.64437777f, 0.024462728f, -0.00473771f, 0.7643013f);
        private static readonly Quaternion SyntyAnkleBindRot = new Quaternion(0.85767007f, 0.507213f, 0.039752707f, -0.0745436f);
        private static readonly Quaternion SyntyBallBindRot = new Quaternion(0f, 0f, -0.2700158f, 0.96285594f);

        private readonly Dictionary<Transform, Quaternion> bindRotations = new Dictionary<Transform, Quaternion>();
        private readonly Dictionary<Transform, Vector3> bindPositions = new Dictionary<Transform, Vector3>();
        private bool skeletonCached = false;

        public bool IsPlayer => isPlayer;
        public Vector3 DefaultPosition => defaultPosition;
        public Vector3 DefaultWorldPosition => transform.parent != null ? transform.parent.TransformPoint(defaultPosition) : defaultPosition;
        public Animator CharacterAnimator => animator;
        public CombatActionState CurrentActionState => poseState;
        public bool IsGuarding => isGuarding;
        public FighterStanceProfile StanceProfile => EnsureStanceProfile();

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

        private void Start()
        {
            InitializeCharacter();
        }

        private FighterStanceProfile EnsureStanceProfile()
        {
            if (stanceProfile == null || !stanceProfile.initialized || stanceProfile.readyWeaponUpDir.sqrMagnitude < 0.01f)
            {
                stanceProfile = isPlayer
                    ? FighterStanceProfile.CreatePlayerKnightPreset()
                    : FighterStanceProfile.CreateEnemyChallengerPreset();
            }
            return stanceProfile;
        }

        private void InitializeCharacter()
        {
            EnsureStanceProfile();
            EnforceGroundedDuelPlacement();
            CacheSkeletonAndBindPose();
            EnsureWeaponAndShieldScale();
            animatorBridge.Bind(animator, autoBindDefaultAnimator);

            if (Application.isPlaying)
            {
                ResolveOpponentIfMissing();
                SetupWeaponTrail();
                EnsureGroundContactShadow();
                CacheRenderers();
            }

            hasBlendedPose = false;
        }

        /// <summary>
        /// Refreshes cached skeleton, weapons, renderers, and Animator bindings (e.g. after cosmetic skin swap).
        /// </summary>
        public void RefreshVisualBindings()
        {
            skeletonCached = false;
            hasBlendedPose = false;
            InitializeCharacter();
            ApplyCombatStanceFrame(0f, snapPose: true);
        }

        /// <summary>
        /// Explicitly binds the opposing fighter transform so both duelists keep clear facing & visor lock.
        /// </summary>
        public void SetOpponentTarget(Transform opponent)
        {
            opponentTarget = opponent;
            EnforceGroundedDuelPlacement();
        }

        /// <summary>
        /// Adjusts subtle combat alertness/readiness tempo (0.75 = calm, 1.0 = normal, 1.3 = intense/boss/streak).
        /// </summary>
        public void SetCombatReadiness(float readiness)
        {
            targetCombatReadiness = Mathf.Clamp(readiness, 0.7f, 1.35f);
        }

        private void ResolveOpponentIfMissing()
        {
            if (opponentTarget != null) return;

            CharacterDuelVisuals[] fighters = FindObjectsByType<CharacterDuelVisuals>();
            for (int i = 0; i < fighters.Length; i++)
            {
                if (fighters[i] != null && fighters[i] != this && fighters[i].IsPlayer != isPlayer)
                {
                    opponentTarget = fighters[i].transform;
                    break;
                }
            }
        }

        /// <summary>
        /// Computes the grounded 3/4 side-view facing rotation cleanly toward the opponent.
        /// </summary>
        private Quaternion ComputeDefaultFacingRotation()
        {
            FighterStanceProfile profile = EnsureStanceProfile();
            bool faceRight = isPlayer;

            if (opponentTarget != null)
            {
                float dx = opponentTarget.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.25f)
                {
                    faceRight = dx > 0f;
                }
            }

            float bias = Mathf.Clamp(profile.threeQuarterCameraBiasDeg, 0f, 30f);
            float yaw = faceRight ? (90f + bias) : (-90f - bias);
            return Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>
        /// Ensures Player_Knight stands firmly on the left facing right, and Enemy_Challenger
        /// stands firmly on the right facing left, both grounded at the grassy platform surface
        /// with clear horizontal margin outside the center math question panel and answer buttons.
        /// </summary>
        public void EnforceGroundedDuelPlacement()
        {
            FighterStanceProfile profile = EnsureStanceProfile();
            float offsetX = profile.duelOffsetX > 1f ? profile.duelOffsetX : DuelOffsetX;
            Vector3 targetPos = new Vector3(isPlayer ? -offsetX : offsetX, DuelGroundY, 0f);
            Quaternion targetRot = ComputeDefaultFacingRotation();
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

            if (skeletonCached && hips != null && shoulderR != null && handR != null)
            {
                return;
            }

            RestoreBindPose();
            bindRotations.Clear();
            bindPositions.Clear();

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
                    case "Ball_L": ballL = t; break;
                    case "UpperLeg_R": upperLegR = t; break;
                    case "LowerLeg_R": lowerLegR = t; break;
                    case "Ankle_R": ankleR = t; break;
                    case "Ball_R": ballR = t; break;
                }
            }

            // Auto-locate attached weapon/shield meshes if not explicitly wired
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

            hasShieldMesh = shieldLeftHand != null &&
                            shieldLeftHand != handL &&
                            shieldLeftHand.GetComponentInChildren<MeshRenderer>() != null;

            // Cache every skeleton bone under Root (including fingers & toes) before Animator ticks
            if (rootBone != null)
            {
                Transform[] rigTransforms = rootBone.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < rigTransforms.Length; i++)
                {
                    Transform bone = rigTransforms[i];
                    if (bone == null || bone == rootBone) continue;
                    if (IsAttachedEquipmentTransform(bone)) continue;
                    RegisterBindBone(bone);
                }
            }

            // Synty PolygonKnights characters share identical FBX rest-pose transforms; enforcing
            // canonical rest quaternions and hip height guarantees zero drift across reloads/Animator ticks.
            bool isSyntyRig = rootBone != null && hips != null && spine01 != null && spine01.parent == hips;
            if (isSyntyRig)
            {
                RegisterCanonicalBindBone(hips, SyntyHipsBindRot, SyntyHipsBindPos);
                RegisterCanonicalBindBone(spine01, SyntySpine01BindRot);
                RegisterCanonicalBindBone(spine02, SyntySpine02BindRot);
                RegisterCanonicalBindBone(spine03, SyntySpine03BindRot);
                RegisterCanonicalBindBone(neck, SyntyNeckBindRot);
                RegisterCanonicalBindBone(head, SyntyHeadBindRot);
                RegisterCanonicalBindBone(clavicleL, SyntyClavicleLBindRot);
                RegisterCanonicalBindBone(clavicleR, SyntyClavicleRBindRot);
                RegisterCanonicalBindBone(shoulderL, SyntyShoulderBindRot);
                RegisterCanonicalBindBone(elbowL, SyntyElbowBindRot);
                RegisterCanonicalBindBone(handL, SyntyHandBindRot);
                RegisterCanonicalBindBone(shoulderR, SyntyShoulderBindRot);
                RegisterCanonicalBindBone(elbowR, SyntyElbowBindRot);
                RegisterCanonicalBindBone(handR, SyntyHandBindRot);
                RegisterCanonicalBindBone(upperLegL, SyntyUpperLegLBindRot);
                RegisterCanonicalBindBone(lowerLegL, SyntyLowerLegBindRot);
                RegisterCanonicalBindBone(ankleL, SyntyAnkleBindRot);
                RegisterCanonicalBindBone(ballL, SyntyBallBindRot);
                RegisterCanonicalBindBone(upperLegR, SyntyUpperLegRBindRot);
                RegisterCanonicalBindBone(lowerLegR, SyntyLowerLegBindRot);
                RegisterCanonicalBindBone(ankleR, SyntyAnkleBindRot);
                RegisterCanonicalBindBone(ballR, SyntyBallBindRot);
            }
            else
            {
                RegisterBindBone(hips, capturePosition: true);
                RegisterBindBone(spine01);
                RegisterBindBone(spine02);
                RegisterBindBone(spine03);
                RegisterBindBone(neck);
                RegisterBindBone(head);
                RegisterBindBone(clavicleL);
                RegisterBindBone(clavicleR);
                RegisterBindBone(shoulderL);
                RegisterBindBone(elbowL);
                RegisterBindBone(handL);
                RegisterBindBone(shoulderR);
                RegisterBindBone(elbowR);
                RegisterBindBone(handR);
                RegisterBindBone(upperLegL);
                RegisterBindBone(lowerLegL);
                RegisterBindBone(ankleL);
                RegisterBindBone(ballL);
                RegisterBindBone(upperLegR);
                RegisterBindBone(lowerLegR);
                RegisterBindBone(ankleR);
                RegisterBindBone(ballR);
            }

            CacheRestLegMetrics();
            skeletonCached = (hips != null && shoulderR != null && handR != null);
        }

        private bool IsAttachedEquipmentTransform(Transform t)
        {
            if (weaponRightHand != null && weaponRightHand != handR && (t == weaponRightHand || t.IsChildOf(weaponRightHand)))
            {
                return true;
            }
            if (shieldLeftHand != null && shieldLeftHand != handL && (t == shieldLeftHand || t.IsChildOf(shieldLeftHand)))
            {
                return true;
            }
            if (groundShadowGo != null && (t == groundShadowGo.transform || t.IsChildOf(groundShadowGo.transform)))
            {
                return true;
            }
            return false;
        }

        private void CacheRestLegMetrics()
        {
            legIkReady = false;
            if (upperLegL == null || lowerLegL == null || ankleL == null ||
                upperLegR == null || lowerLegR == null || ankleR == null)
            {
                return;
            }

            Vector3 hipL = transform.InverseTransformPoint(upperLegL.position);
            Vector3 kneeL = transform.InverseTransformPoint(lowerLegL.position);
            leftAnkleRestCharPos = transform.InverseTransformPoint(ankleL.position);
            leftAnkleRestCharRot = Quaternion.Inverse(transform.rotation) * ankleL.rotation;
            leftThighLength = Vector3.Distance(hipL, kneeL);
            leftShinLength = Vector3.Distance(kneeL, leftAnkleRestCharPos);

            Vector3 hipR = transform.InverseTransformPoint(upperLegR.position);
            Vector3 kneeR = transform.InverseTransformPoint(lowerLegR.position);
            rightAnkleRestCharPos = transform.InverseTransformPoint(ankleR.position);
            rightAnkleRestCharRot = Quaternion.Inverse(transform.rotation) * ankleR.rotation;
            rightThighLength = Vector3.Distance(hipR, kneeR);
            rightShinLength = Vector3.Distance(kneeR, rightAnkleRestCharPos);

            legIkReady = leftThighLength > 0.05f && leftShinLength > 0.05f &&
                         rightThighLength > 0.05f && rightShinLength > 0.05f;
        }

        private void RegisterBindBone(Transform bone, bool capturePosition = false)
        {
            if (bone == null) return;
            if (!bindRotations.ContainsKey(bone))
            {
                bindRotations[bone] = bone.localRotation;
            }
            if (capturePosition && !bindPositions.ContainsKey(bone))
            {
                bindPositions[bone] = bone.localPosition;
            }
        }

        private void RegisterCanonicalBindBone(Transform bone, Quaternion canonicalLocalRot, Vector3? canonicalLocalPos = null)
        {
            if (bone == null) return;
            bindRotations[bone] = canonicalLocalRot;
            bone.localRotation = canonicalLocalRot;

            if (canonicalLocalPos.HasValue)
            {
                bindPositions[bone] = canonicalLocalPos.Value;
                bone.localPosition = canonicalLocalPos.Value;
            }
        }

        private void RestoreBindPose()
        {
            foreach (KeyValuePair<Transform, Vector3> kvp in bindPositions)
            {
                if (kvp.Key != null)
                {
                    kvp.Key.localPosition = kvp.Value;
                }
            }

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

            if (hasShieldMesh && shieldLeftHand != null && shieldLeftHand != handL)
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
                groundShadowGo.transform.localPosition = new Vector3(0f, 0.012f, 0f);
                groundShadowGo.transform.localRotation = Quaternion.identity;
                groundShadowGo.transform.localScale = new Vector3(0.92f, 0.004f, 0.56f);

                Collider col = groundShadowGo.GetComponent<Collider>();
                if (col != null) Destroy(col);

                Renderer r = groundShadowGo.GetComponent<Renderer>();
                if (r != null)
                {
                    Shader shadowShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                    Material shadowMat = new Material(shadowShader);
                    Color shadowCol = new Color(0.02f, 0.05f, 0.02f, 0.42f);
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

            float dt = Application.isPlaying ? Time.deltaTime : 0f;
            if (Application.isPlaying)
            {
                combatReadiness = Mathf.MoveTowards(combatReadiness, targetCombatReadiness, dt * 1.6f);
                if (readySettleTimer > 0f)
                {
                    readySettleTimer = Mathf.Max(0f, readySettleTimer - dt);
                }
            }

            // Keep feet firmly planted and facing locked toward opponent during Ready/Guard idle
            if (!isPerformingAction && !isDead)
            {
                defaultRotation = ComputeDefaultFacingRotation();
                poseState = isGuarding ? CombatActionState.Guard : CombatActionState.Ready;
                transform.localPosition = defaultPosition;
                transform.localRotation = defaultRotation;
            }

            if (Application.isPlaying)
            {
                animatorBridge.UpdateRuntimeParameters(combatReadiness, posePhase, !isDead);
            }

            ApplyCombatStanceFrame(dt, snapPose: !Application.isPlaying);
            UpdateGroundContactShadow();
        }

        private void UpdateGroundContactShadow()
        {
            if (groundShadowGo == null) return;

            if (isDead)
            {
                groundShadowGo.transform.localPosition = new Vector3(0f, 0.01f, 0f);
                return;
            }

            // Anchor shadow cleanly to the grassy ground plane directly beneath the fighter's hips
            float worldHeightAboveGround = Mathf.Max(0f, transform.localPosition.y - DuelGroundY);
            float scaleComp = Mathf.Clamp(1f - worldHeightAboveGround * 0.4f, 0.72f, 1.05f);
            float stanceShiftZ = hasBlendedPose ? currentBlendedPose.hipOffset.z * 0.45f : 0f;

            groundShadowGo.transform.localPosition = new Vector3(0f, 0.012f - (worldHeightAboveGround / Mathf.Max(0.1f, DuelScale)), stanceShiftZ);
            groundShadowGo.transform.localRotation = Quaternion.identity;
            groundShadowGo.transform.localScale = new Vector3(0.94f * scaleComp, 0.004f, 0.58f * scaleComp);
        }

        private void ApplyCombatStanceFrame(float dt, bool snapPose)
        {
            if (!skeletonCached || poseMode == ProceduralPoseMode.AnimatorOnly)
            {
                return;
            }

            bool useAdditiveOnly = poseMode == ProceduralPoseMode.AdditiveOverAnimator ||
                                   (poseMode == ProceduralPoseMode.Auto && animatorBridge.HasActiveAnimationClip());

            if (useAdditiveOnly)
            {
                ApplyAdditiveAnimatorPolish();
                return;
            }

            CombatPose targetPose = EvaluateTargetCombatPose();

            if (!hasBlendedPose || snapPose || dt <= 0f)
            {
                currentBlendedPose = targetPose;
                hasBlendedPose = true;
            }
            else
            {
                FighterStanceProfile profile = EnsureStanceProfile();
                float sharpness = poseState == CombatActionState.Ready
                    ? (readySettleTimer > 0f ? profile.recoveryBlendSharpness : profile.idleBlendSharpness)
                    : (poseState == CombatActionState.AttackRecover ? profile.recoveryBlendSharpness : profile.actionBlendSharpness);

                float blendAlpha = 1f - Mathf.Exp(-sharpness * dt);
                currentBlendedPose = CombatPose.Lerp(currentBlendedPose, targetPose, blendAlpha);
            }

            ApplyProceduralSkeletonPose(in currentBlendedPose);
        }

        /// <summary>
        /// When custom Humanoid animation clips are assigned to the Animator Controller, preserves
        /// the clip's skeletal motion and adds only subtle combat breathing & opponent visor lock.
        /// </summary>
        private void ApplyAdditiveAnimatorPolish()
        {
            if (isDead) return;

            FighterStanceProfile profile = EnsureStanceProfile();
            float motionScale = GetComfortMotionScale();
            float phaseOffset = isPlayer ? 0f : 2.15f;
            float time = (Application.isPlaying ? Time.time : 0f) * breatheSpeed * combatReadiness + phaseOffset;
            float breath = (enableIdleBreathing && Application.isPlaying) ? Mathf.Sin(time) * motionScale : 0f;

            RotateBoneInCharacterSpace(spine02, new Vector3(breath * profile.breathTorsoPitchDeg * 0.45f, 0f, 0f));
            float visorCompYaw = isPlayer ? -profile.threeQuarterCameraBiasDeg * 0.45f : profile.threeQuarterCameraBiasDeg * 0.45f;
            RotateBoneInCharacterSpace(head, new Vector3(-breath * 0.5f, visorCompYaw, 0f));
        }

        private float GetComfortMotionScale()
        {
            if (SettingsManager.Instance != null && SettingsManager.Instance.ReduceScreenEffects)
            {
                return 0.55f;
            }
            return 1f;
        }

        private CombatPose BuildReadyStancePose(float breath, float secondaryBreath, float sway, float settlePulse)
        {
            FighterStanceProfile profile = EnsureStanceProfile();
            float heightFactor = Mathf.Clamp(breatheHeight / 0.06f, 0.25f, 1.8f);
            float readinessScale = Mathf.Clamp(combatReadiness, 0.75f, 1.3f);

            // Subtle visor look compensation so helmet faces straight across at the opposing duelist
            float cameraBiasCompYaw = isPlayer
                ? -profile.threeQuarterCameraBiasDeg * 0.52f
                : profile.threeQuarterCameraBiasDeg * 0.52f;

            float hipBounceY = (breath * profile.breathHipBounce + secondaryBreath * (profile.breathHipBounce * 0.22f)) * heightFactor;
            float weightShiftZ = sway * profile.readyWeightShiftZ * readinessScale;
            float hipSettleDrop = settlePulse * profile.readySettleDip;

            float swayAngle = sway * idleSwayAngle * readinessScale;
            float pitchBreath = breath * profile.breathTorsoPitchDeg * heightFactor;
            float clavicleLift = (breath * 0.5f + 0.5f) * profile.breathClavicleLiftDeg * heightFactor;

            Vector3 rUpper = profile.rightUpperArmDir + new Vector3(0f, breath * 0.025f, breath * 0.03f + sway * 0.02f);
            Vector3 rFore = profile.rightForearmDir + new Vector3(0f, breath * 0.045f + settlePulse * 0.04f, sway * 0.02f);
            Vector3 lUpper = profile.leftUpperArmDir + new Vector3(0f, breath * 0.02f, sway * 0.025f);
            Vector3 lFore = profile.leftForearmDir + new Vector3(0f, breath * 0.035f + settlePulse * 0.04f, sway * 0.02f);
            Vector3 wUp = profile.readyWeaponUpDir + new Vector3(sway * 0.015f, breath * 0.03f, -breath * 0.025f - settlePulse * 0.04f);

            return new CombatPose
            {
                hipOffset = new Vector3(0f, -profile.readyCrouchDrop - hipSettleDrop + hipBounceY, profile.readyHipForwardBias + weightShiftZ),
                hipYaw = profile.readyHipYaw + swayAngle * 0.45f,
                hipPitch = 2.5f + sway * 0.9f,
                hipRoll = sway * 1.1f,

                torsoPitch = profile.readyTorsoForwardLean + pitchBreath + settlePulse * 2.4f,
                torsoTwist = profile.readyTorsoCounterTwist + swayAngle * 0.65f,
                torsoRoll = -sway * 0.8f,
                headPitchOffset = -profile.readyTorsoForwardLean * 0.72f - pitchBreath * 0.75f,
                headYawOffset = -(profile.readyHipYaw + profile.readyTorsoCounterTwist) * 0.65f + cameraBiasCompYaw - swayAngle * 0.75f,

                clavicleLiftL = clavicleLift,
                clavicleLiftR = clavicleLift,

                leftFootOffset = profile.leadFootOffset,
                rightFootOffset = profile.rearFootOffset,
                leftFootYaw = profile.leadFootYaw,
                rightFootYaw = profile.rearFootYaw,
                footGroundLockWeight = 1f,

                rightUpperArmDir = rUpper.normalized,
                rightForearmDir = rFore.normalized,
                leftUpperArmDir = lUpper.normalized,
                leftForearmDir = lFore.normalized,

                weaponUpDir = wUp.normalized,
                weaponFaceDir = profile.readyWeaponFaceDir.normalized,
                shieldOutwardDir = profile.readyShieldOutwardDir.normalized,
                shieldUpDir = profile.readyShieldUpDir.normalized
            };
        }

        private CombatPose BuildGuardPose(in CombatPose readyPose, float impactPulse)
        {
            CombatPose guard = readyPose;

            // Deep, solidly braced combat guard: low center of mass, planted feet, tucked torso
            guard.hipOffset = readyPose.hipOffset + new Vector3(0f, -0.042f - impactPulse * 0.018f, -0.055f - impactPulse * 0.03f);
            guard.hipYaw = readyPose.hipYaw - 8f;
            guard.hipPitch = 4.5f;
            guard.torsoPitch = readyPose.torsoPitch + 6.5f - impactPulse * 5f;
            guard.torsoTwist = readyPose.torsoTwist + 10f;
            guard.headPitchOffset = readyPose.headPitchOffset - 4.5f;
            guard.clavicleLiftL = 7f + impactPulse * 3f;
            guard.clavicleLiftR = 5f + impactPulse * 2f;

            guard.leftFootOffset = readyPose.leftFootOffset + new Vector3(-0.02f, 0f, 0.03f);
            guard.rightFootOffset = readyPose.rightFootOffset + new Vector3(0.03f, 0f, -0.05f);

            if (hasShieldMesh)
            {
                // Knight Heater Shield snaps squarely across torso/visor while broadsword tucks ready to riposte
                guard.leftUpperArmDir = new Vector3(-0.18f, -0.34f, 0.92f).normalized;
                guard.leftForearmDir = new Vector3(0.46f, 0.36f + impactPulse * 0.08f, 0.81f).normalized;
                guard.rightUpperArmDir = new Vector3(0.46f, -0.64f, 0.34f).normalized;
                guard.rightForearmDir = new Vector3(0.08f, 0.42f, 0.90f).normalized;
                guard.weaponUpDir = new Vector3(0.16f, 0.94f, 0.24f).normalized;
                guard.weaponFaceDir = new Vector3(0.25f, 0f, 0.96f).normalized;
                guard.shieldOutwardDir = new Vector3(-0.08f, 0.14f + impactPulse * 0.06f, 0.98f).normalized;
                guard.shieldUpDir = new Vector3(0.08f, 0.99f, -0.14f).normalized;
            }
            else
            {
                // Polearm / Halberd defensive cross-parry across the chest
                guard.rightUpperArmDir = new Vector3(0.32f, -0.45f, 0.82f).normalized;
                guard.rightForearmDir = new Vector3(-0.30f, 0.48f, 0.82f).normalized;
                guard.leftUpperArmDir = new Vector3(-0.24f, -0.38f, 0.89f).normalized;
                guard.leftForearmDir = new Vector3(0.54f, 0.38f, 0.75f).normalized;
                guard.weaponUpDir = new Vector3(-0.42f, 0.86f, 0.26f).normalized;
                guard.weaponFaceDir = new Vector3(-0.25f, 0f, 0.96f).normalized;
            }

            return guard;
        }

        private CombatPose EvaluateTargetCombatPose()
        {
            FighterStanceProfile profile = EnsureStanceProfile();
            float motionScale = GetComfortMotionScale();
            float phaseOffset = isPlayer ? 0f : 2.15f;
            float time = (Application.isPlaying ? Time.time : 0f) * breatheSpeed * combatReadiness + phaseOffset;

            float breath = (enableIdleBreathing && Application.isPlaying) ? Mathf.Sin(time) * motionScale : 0f;
            float secondaryBreath = (enableIdleBreathing && Application.isPlaying) ? Mathf.Sin(time * 2f + 0.5f) * motionScale : 0f;
            float sway = (enableIdleBreathing && Application.isPlaying) ? Mathf.Sin(time * profile.swayFrequencyRatio + 0.65f) * motionScale : 0f;

            float settlePulse = 0f;
            if (readySettleTimer > 0f && profile.readySettleDuration > 0.001f)
            {
                float settleNorm = 1f - Mathf.Clamp01(readySettleTimer / profile.readySettleDuration);
                settlePulse = Mathf.Sin(settleNorm * Mathf.PI);
            }

            CombatPose readyPose = BuildReadyStancePose(breath, secondaryBreath, sway, settlePulse);

            switch (poseState)
            {
                case CombatActionState.Ready:
                    return readyPose;

                case CombatActionState.Guard:
                {
                    CombatPose guardPose = BuildGuardPose(in readyPose, impactPulse: isPerformingAction ? Mathf.Sin(Mathf.Clamp01(posePhase) * Mathf.PI) : 0f);
                    if (!isPerformingAction)
                    {
                        // Sustained Bubble Shield / guard-ready posture with alive breathing
                        return CombatPose.Lerp(readyPose, guardPose, 0.82f);
                    }

                    // Active guard-block animation: crisp snap-in -> impact absorb -> crisp return to ready
                    float t = Mathf.Clamp01(posePhase);
                    float guardWeight;
                    if (t < 0.22f)
                    {
                        guardWeight = Mathf.SmoothStep(0f, 1f, t / 0.22f);
                    }
                    else if (t < 0.62f)
                    {
                        guardWeight = 1f;
                    }
                    else
                    {
                        float recoverT = (t - 0.62f) / 0.38f;
                        float endWeight = isGuarding ? 0.82f : 0f;
                        guardWeight = Mathf.Lerp(1f, endWeight, Mathf.SmoothStep(0f, 1f, recoverT));
                    }

                    return CombatPose.Lerp(readyPose, guardPose, guardWeight);
                }

                case CombatActionState.AttackWindup:
                {
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(posePhase));
                    CombatPose windup = readyPose;
                    windup.hipOffset = readyPose.hipOffset + new Vector3(0f, -0.045f, -0.07f);
                    windup.hipYaw = readyPose.hipYaw - 16f;
                    windup.torsoPitch = -11f;
                    windup.torsoTwist = -24f;
                    windup.clavicleLiftR = 9f;
                    windup.clavicleLiftL = 4f;
                    windup.leftFootOffset = readyPose.leftFootOffset + new Vector3(0f, 0f, -0.03f);
                    windup.rightFootOffset = readyPose.rightFootOffset + new Vector3(0.03f, 0f, -0.06f);
                    windup.rightUpperArmDir = new Vector3(0.48f, 0.36f, -0.22f).normalized;
                    windup.rightForearmDir = new Vector3(0.14f, 0.86f, -0.24f).normalized;
                    windup.leftUpperArmDir = new Vector3(-0.46f, -0.52f, 0.58f).normalized;
                    windup.leftForearmDir = new Vector3(-0.08f, 0.26f, 0.92f).normalized;
                    windup.weaponUpDir = new Vector3(0.10f, 0.78f, -0.60f).normalized;
                    windup.weaponFaceDir = new Vector3(0.15f, 0f, 0.98f).normalized;
                    windup.shieldOutwardDir = new Vector3(-0.42f, 0.10f, 0.90f).normalized;
                    return CombatPose.Lerp(readyPose, windup, t);
                }

                case CombatActionState.AttackStrike:
                {
                    float t = Mathf.Clamp01(posePhase);
                    CombatPose windup = readyPose;
                    windup.hipOffset = readyPose.hipOffset + new Vector3(0f, -0.045f, -0.07f);
                    windup.hipYaw = readyPose.hipYaw - 16f;
                    windup.torsoPitch = -11f;
                    windup.torsoTwist = -24f;
                    windup.rightUpperArmDir = new Vector3(0.48f, 0.36f, -0.22f).normalized;
                    windup.rightForearmDir = new Vector3(0.14f, 0.86f, -0.24f).normalized;
                    windup.leftUpperArmDir = new Vector3(-0.46f, -0.52f, 0.58f).normalized;
                    windup.leftForearmDir = new Vector3(-0.08f, 0.26f, 0.92f).normalized;
                    windup.weaponUpDir = new Vector3(0.10f, 0.78f, -0.60f).normalized;

                    CombatPose cleave = readyPose;
                    cleave.hipOffset = readyPose.hipOffset + new Vector3(0f, -0.055f, 0.09f);
                    cleave.hipYaw = readyPose.hipYaw + 18f;
                    cleave.torsoPitch = 18f;
                    cleave.torsoTwist = 26f;
                    cleave.clavicleLiftR = -4f;
                    cleave.leftFootOffset = readyPose.leftFootOffset + new Vector3(-0.02f, 0f, 0.09f);
                    cleave.rightFootOffset = readyPose.rightFootOffset + new Vector3(0.02f, 0f, -0.06f);
                    cleave.rightUpperArmDir = new Vector3(0.18f, -0.22f, 0.96f).normalized;
                    cleave.rightForearmDir = new Vector3(-0.14f, -0.28f, 0.95f).normalized;
                    cleave.leftUpperArmDir = new Vector3(-0.56f, -0.62f, 0.26f).normalized;
                    cleave.leftForearmDir = new Vector3(-0.22f, 0.12f, 0.88f).normalized;
                    cleave.weaponUpDir = new Vector3(-0.06f, -0.22f, 0.97f).normalized;
                    cleave.weaponFaceDir = new Vector3(0.25f, 0.85f, 0.45f).normalized;
                    cleave.shieldOutwardDir = new Vector3(-0.62f, 0.05f, 0.78f).normalized;

                    return CombatPose.Lerp(windup, cleave, t);
                }

                case CombatActionState.AttackRecover:
                {
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(posePhase));
                    CombatPose cleave = readyPose;
                    cleave.hipOffset = readyPose.hipOffset + new Vector3(0f, -0.055f, 0.09f);
                    cleave.hipYaw = readyPose.hipYaw + 18f;
                    cleave.torsoPitch = 18f;
                    cleave.torsoTwist = 26f;
                    cleave.leftFootOffset = readyPose.leftFootOffset + new Vector3(-0.02f, 0f, 0.09f);
                    cleave.rightFootOffset = readyPose.rightFootOffset + new Vector3(0.02f, 0f, -0.06f);
                    cleave.rightUpperArmDir = new Vector3(0.18f, -0.22f, 0.96f).normalized;
                    cleave.rightForearmDir = new Vector3(-0.14f, -0.28f, 0.95f).normalized;
                    cleave.leftUpperArmDir = new Vector3(-0.56f, -0.62f, 0.26f).normalized;
                    cleave.leftForearmDir = new Vector3(-0.22f, 0.12f, 0.88f).normalized;
                    cleave.weaponUpDir = new Vector3(-0.06f, -0.22f, 0.97f).normalized;
                    cleave.weaponFaceDir = new Vector3(0.25f, 0.85f, 0.45f).normalized;
                    cleave.shieldOutwardDir = new Vector3(-0.62f, 0.05f, 0.78f).normalized;

                    CombatPose targetEnd = isGuarding ? BuildGuardPose(in readyPose, 0f) : readyPose;
                    return CombatPose.Lerp(cleave, targetEnd, t);
                }

                case CombatActionState.HitRecoil:
                {
                    float t = Mathf.Clamp01(posePhase);
                    CombatPose hitPose = readyPose;
                    hitPose.hipOffset = readyPose.hipOffset + new Vector3(0f, -0.035f, -0.085f);
                    hitPose.hipYaw = readyPose.hipYaw - 10f;
                    hitPose.torsoPitch = -17f;
                    hitPose.torsoTwist = -18f;
                    hitPose.headPitchOffset = -12f;
                    hitPose.clavicleLiftL = 8f;
                    hitPose.clavicleLiftR = 8f;
                    hitPose.leftFootOffset = readyPose.leftFootOffset + new Vector3(0f, 0.015f, -0.04f);
                    hitPose.rightFootOffset = readyPose.rightFootOffset + new Vector3(0.02f, 0f, -0.06f);
                    hitPose.rightUpperArmDir = new Vector3(0.65f, -0.35f, -0.25f).normalized;
                    hitPose.rightForearmDir = new Vector3(0.35f, 0.45f, 0.55f).normalized;
                    hitPose.leftUpperArmDir = new Vector3(-0.55f, -0.30f, 0.45f).normalized;
                    hitPose.leftForearmDir = new Vector3(0.15f, 0.50f, 0.75f).normalized;
                    hitPose.weaponUpDir = new Vector3(0.35f, 0.85f, -0.20f).normalized;
                    hitPose.shieldOutwardDir = new Vector3(-0.50f, 0.25f, 0.82f).normalized;

                    return CombatPose.Lerp(readyPose, hitPose, t);
                }

                case CombatActionState.Victory:
                {
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(posePhase));
                    CombatPose victoryPose = readyPose;
                    victoryPose.hipOffset = new Vector3(0f, -0.025f, 0f);
                    victoryPose.hipYaw = -6f;
                    victoryPose.torsoPitch = -7f;
                    victoryPose.torsoTwist = 4f;
                    victoryPose.headPitchOffset = -6f;
                    victoryPose.clavicleLiftR = 12f;
                    victoryPose.rightUpperArmDir = new Vector3(0.25f, 0.85f, 0.25f).normalized;
                    victoryPose.rightForearmDir = new Vector3(0.05f, 0.98f, 0.15f).normalized;
                    victoryPose.leftUpperArmDir = new Vector3(-0.45f, -0.45f, 0.65f).normalized;
                    victoryPose.leftForearmDir = new Vector3(0.15f, 0.35f, 0.88f).normalized;
                    victoryPose.weaponUpDir = new Vector3(0f, 1f, 0.08f).normalized;
                    return CombatPose.Lerp(readyPose, victoryPose, t);
                }

                case CombatActionState.Defeat:
                {
                    CombatPose defeatPose = readyPose;
                    defeatPose.hipOffset = Vector3.zero;
                    defeatPose.hipYaw = 0f;
                    defeatPose.torsoPitch = 8f;
                    defeatPose.torsoTwist = 0f;
                    defeatPose.footGroundLockWeight = 0f;
                    defeatPose.rightUpperArmDir = new Vector3(0.45f, -0.85f, 0.20f).normalized;
                    defeatPose.rightForearmDir = new Vector3(0.20f, -0.75f, 0.55f).normalized;
                    defeatPose.leftUpperArmDir = new Vector3(-0.45f, -0.85f, 0.20f).normalized;
                    defeatPose.leftForearmDir = new Vector3(-0.20f, -0.75f, 0.55f).normalized;
                    defeatPose.weaponUpDir = new Vector3(0.2f, 0.15f, 0.95f).normalized;
                    return CombatPose.Lerp(readyPose, defeatPose, Mathf.Clamp01(posePhase));
                }

                default:
                    return readyPose;
            }
        }

        /// <summary>
        /// Applies the blended CombatPose to hips, grounded 2-bone leg IK, spine, head visor lock,
        /// clavicles, arms, shield, and weapon.
        /// </summary>
        private void ApplyProceduralSkeletonPose(in CombatPose pose)
        {
            if (!skeletonCached) return;

            RestoreBindPose();

            // 1. Apply grounded hip height, weight-shift, and subtle combat pelvis orientation
            if (hips != null && bindPositions.TryGetValue(hips, out Vector3 hipsBindLocalPos))
            {
                if (hips.parent != null)
                {
                    Vector3 localDelta = hips.parent.InverseTransformVector(transform.TransformVector(pose.hipOffset));
                    hips.localPosition = hipsBindLocalPos + localDelta;
                }
                RotateBoneInCharacterSpace(hips, new Vector3(pose.hipPitch, pose.hipYaw, pose.hipRoll));
            }

            // 2. Solve analytical 2-bone leg IK so both feet stay firmly planted on the ground with bent knees
            if (legIkReady && pose.footGroundLockWeight > 0.01f)
            {
                Vector3 leftTarget = leftAnkleRestCharPos + pose.leftFootOffset;
                Vector3 rightTarget = rightAnkleRestCharPos + pose.rightFootOffset;

                Quaternion hipYawRot = Quaternion.Euler(0f, pose.hipYaw * 0.5f, 0f);
                Vector3 leftPole = hipYawRot * new Vector3(-0.16f, 0.08f, 1f).normalized;
                Vector3 rightPole = hipYawRot * new Vector3(0.22f, 0.08f, 1f).normalized;

                SolveTwoBoneLegIK(upperLegL, lowerLegL, ankleL, leftTarget, leftPole, leftThighLength, leftShinLength, leftAnkleRestCharRot, pose.leftFootYaw, pose.footGroundLockWeight);
                SolveTwoBoneLegIK(upperLegR, lowerLegR, ankleR, rightTarget, rightPole, rightThighLength, rightShinLength, rightAnkleRestCharRot, pose.rightFootYaw, pose.footGroundLockWeight);
            }

            // 3. Apply distributed alert spine lean, twist, and visor head-tracking
            RotateBoneInCharacterSpace(spine01, new Vector3(pose.torsoPitch * 0.40f, pose.torsoTwist * 0.40f, pose.torsoRoll * 0.40f));
            RotateBoneInCharacterSpace(spine02, new Vector3(pose.torsoPitch * 0.35f, pose.torsoTwist * 0.35f, pose.torsoRoll * 0.35f));
            RotateBoneInCharacterSpace(spine03, new Vector3(pose.torsoPitch * 0.25f, pose.torsoTwist * 0.25f, pose.torsoRoll * 0.25f));
            RotateBoneInCharacterSpace(neck, new Vector3(pose.headPitchOffset * 0.35f, pose.headYawOffset * 0.35f, 0f));
            RotateBoneInCharacterSpace(head, new Vector3(pose.headPitchOffset * 0.65f, pose.headYawOffset * 0.65f, -pose.torsoRoll * 0.5f));

            // 4. Subtle clavicle breathing / guard brace lift
            RotateBoneInCharacterSpace(clavicleL, new Vector3(0f, 0f, -pose.clavicleLiftL));
            RotateBoneInCharacterSpace(clavicleR, new Vector3(0f, 0f, pose.clavicleLiftR));

            // 5. Pose Right Arm (Weapon Arm)
            AimLimb(shoulderR, elbowR, pose.rightUpperArmDir);
            AimLimb(elbowR, handR, pose.rightForearmDir);

            // 6. Pose Left Arm (Shield / Off-hand Support Arm)
            AimLimb(shoulderL, elbowL, pose.leftUpperArmDir);
            AimLimb(elbowL, handL, pose.leftForearmDir);

            // 7. Orient Right-Hand Weapon (Broadsword / Halberd extends along local +Y)
            if (weaponRightHand != null && weaponRightHand != handR)
            {
                Vector3 worldBladeUp = transform.TransformDirection(pose.weaponUpDir.normalized);
                Vector3 worldBladeFace = transform.TransformDirection(pose.weaponFaceDir.normalized);
                if (Vector3.Cross(worldBladeFace, worldBladeUp).sqrMagnitude < 0.001f)
                {
                    worldBladeFace = transform.TransformDirection(Vector3.right);
                }
                weaponRightHand.rotation = Quaternion.LookRotation(worldBladeFace, worldBladeUp);
            }

            // 8. Orient Left-Hand Shield (Heater Shield faces forward/outward on left forearm)
            if (hasShieldMesh && shieldLeftHand != null && shieldLeftHand != handL)
            {
                Vector3 shieldOutward = transform.TransformDirection(pose.shieldOutwardDir.normalized);
                Vector3 shieldUp = transform.TransformDirection(pose.shieldUpDir.normalized);
                if (Vector3.Cross(shieldOutward, shieldUp).sqrMagnitude < 0.001f)
                {
                    shieldUp = transform.TransformDirection(Vector3.up);
                }
                shieldLeftHand.rotation = Quaternion.LookRotation(shieldOutward, shieldUp) * Quaternion.Euler(0f, 90f, 0f);
            }
        }

        /// <summary>
        /// Analytical 2-bone leg IK in character space. Bends knees cleanly forward along poleDir
        /// and keeps boots flat on the ground surface at the desired horizontal footYaw.
        /// </summary>
        private void SolveTwoBoneLegIK(
            Transform upperLeg,
            Transform lowerLeg,
            Transform ankle,
            Vector3 targetAnkleCharPos,
            Vector3 poleCharDir,
            float thighLen,
            float shinLen,
            Quaternion restAnkleCharRot,
            float footYawDeg,
            float weight)
        {
            if (upperLeg == null || lowerLeg == null || ankle == null) return;

            Vector3 hipPos = transform.InverseTransformPoint(upperLeg.position);
            Vector3 toTarget = targetAnkleCharPos - hipPos;
            float rawDist = toTarget.magnitude;
            if (rawDist < 0.0001f) return;

            float minDist = Mathf.Abs(thighLen - shinLen) + 0.015f;
            float maxDist = (thighLen + shinLen) - 0.004f;
            float clampedDist = Mathf.Clamp(rawDist, minDist, maxDist);

            Vector3 dir = toTarget / rawDist;
            float cosAlpha = Mathf.Clamp(
                (thighLen * thighLen + clampedDist * clampedDist - shinLen * shinLen) / (2f * thighLen * clampedDist),
                -1f, 1f);
            float sinAlpha = Mathf.Sqrt(Mathf.Max(0f, 1f - cosAlpha * cosAlpha));

            Vector3 bendDir = Vector3.ProjectOnPlane(poleCharDir, dir);
            if (bendDir.sqrMagnitude < 0.0001f)
            {
                bendDir = Vector3.ProjectOnPlane(Vector3.forward, dir);
            }
            if (bendDir.sqrMagnitude < 0.0001f) return;
            bendDir.Normalize();

            Vector3 kneePos = hipPos + dir * (thighLen * cosAlpha) + bendDir * (thighLen * sinAlpha);
            Vector3 finalAnklePos = hipPos + dir * clampedDist;

            Vector3 thighDir = (kneePos - hipPos).normalized;
            Vector3 shinDir = (finalAnklePos - kneePos).normalized;

            Quaternion origUpperRot = upperLeg.rotation;
            Quaternion origLowerRot = lowerLeg.rotation;
            Quaternion origAnkleRot = ankle.rotation;

            AimLimb(upperLeg, lowerLeg, thighDir);
            AimLimb(lowerLeg, ankle, shinDir);

            // Lock boot flat on the grass plane oriented along footYawDeg
            Quaternion flatFootWorldRot = transform.rotation * Quaternion.Euler(0f, footYawDeg, 0f) * restAnkleCharRot;
            ankle.rotation = flatFootWorldRot;

            if (weight < 0.999f)
            {
                upperLeg.rotation = Quaternion.Slerp(origUpperRot, upperLeg.rotation, weight);
                lowerLeg.rotation = Quaternion.Slerp(origLowerRot, lowerLeg.rotation, weight);
                ankle.rotation = Quaternion.Slerp(origAnkleRot, ankle.rotation, weight);
            }
        }

        private void RotateBoneInCharacterSpace(Transform bone, Vector3 charSpaceEuler)
        {
            if (bone == null || charSpaceEuler.sqrMagnitude < 0.000001f) return;
            Quaternion worldDelta = transform.rotation * Quaternion.Euler(charSpaceEuler) * Quaternion.Inverse(transform.rotation);
            bone.rotation = worldDelta * bone.rotation;
        }

        private void AimLimb(Transform joint, Transform childJoint, Vector3 targetCharSpaceDir)
        {
            if (joint == null || childJoint == null || targetCharSpaceDir.sqrMagnitude < 0.0001f) return;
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
            poseState = isGuarding ? CombatActionState.Guard : CombatActionState.Ready;
            posePhase = 0f;
            transform.localPosition = defaultPosition;
            transform.localRotation = defaultRotation;
        }

        private void ReturnCrisplyToReady()
        {
            FighterStanceProfile profile = EnsureStanceProfile();
            transform.localPosition = defaultPosition;
            transform.localRotation = defaultRotation;
            poseState = isGuarding ? CombatActionState.Guard : CombatActionState.Ready;
            posePhase = 0f;
            isPerformingAction = false;
            activeActionCoroutine = null;
            readySettleTimer = profile.readySettleDuration;

            if (!isGuarding)
            {
                animatorBridge.TriggerReturnToReady();
            }
        }

        /// <summary>
        /// Toggles sustained defensive guard-ready posture (e.g. while Bubble Shield is active)
        /// and crisply returns to standard ready stance when disabled.
        /// </summary>
        public void SetGuarding(bool guarding)
        {
            if (isDead) return;
            if (isGuarding == guarding) return;

            isGuarding = guarding;

            if (!isPerformingAction)
            {
                animatorBridge.SetGuarding(guarding);
                poseState = isGuarding ? CombatActionState.Guard : CombatActionState.Ready;
                if (!isGuarding)
                {
                    readySettleTimer = EnsureStanceProfile().readySettleDuration;
                }
            }
            else if (!guarding)
            {
                // Update IsGuarding bool without firing Ready mid-action; ReturnCrisplyToReady will transition Animator.
                animatorBridge.SetGuardingFlagOnly(false);
            }
        }

        /// <summary>
        /// Plays a crisp defensive guard/shield-brace animation (with subtle impact pushback)
        /// and smoothly transitions back to ready stance.
        /// </summary>
        public void PlayGuard(Vector3 incomingDirection = default, float durationOverride = -1f)
        {
            if (isDead) return;
            StopActiveAction();

            animatorBridge.TriggerGuard(isGuarding);

            Vector3 pushBackDir = isPlayer ? Vector3.left : Vector3.right;
            Vector3 horizontalIncoming = new Vector3(incomingDirection.x, 0f, 0f);
            if (horizontalIncoming.sqrMagnitude > 0.001f && Vector3.Dot(horizontalIncoming.normalized, pushBackDir) > 0f)
            {
                pushBackDir = horizontalIncoming.normalized;
            }

            float duration = durationOverride > 0.05f ? durationOverride : guardDuration;
            activeActionCoroutine = StartCoroutine(GuardRoutine(pushBackDir, duration));
        }

        private IEnumerator GuardRoutine(Vector3 braceBackDir, float duration)
        {
            isPerformingAction = true;
            poseState = CombatActionState.Guard;

            Vector3 startPos = defaultPosition;
            Vector3 bracePos = startPos + (braceBackDir * 0.16f);
            bracePos.y = defaultPosition.y;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                posePhase = t;

                // Crisp micro-pushback on guard impact, then firm re-plant onto duel mark
                float braceCurve = t < 0.35f
                    ? Mathf.SmoothStep(0f, 1f, t / 0.35f)
                    : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.35f) / 0.65f);

                Vector3 pos = Vector3.Lerp(startPos, bracePos, braceCurve);
                pos.y = defaultPosition.y;
                transform.localPosition = pos;
                transform.localRotation = defaultRotation;
                yield return null;
            }

            ReturnCrisplyToReady();
        }

        /// <summary>
        /// Executes a grounded, non-overlapping forward attack lunge with weapon slash against opponent
        /// and crisply returns to ready stance.
        /// </summary>
        public void PlayAttack(Vector3 targetDirection, Action onImpactCallback)
        {
            if (isDead) return;
            StopActiveAction();

            animatorBridge.TriggerAttack();

            Vector3 horizontalDir = new Vector3(targetDirection.x, 0f, 0f);
            if (horizontalDir.sqrMagnitude < 0.001f)
            {
                horizontalDir = isPlayer ? Vector3.right : Vector3.left;
            }
            else
            {
                horizontalDir.Normalize();
            }

            activeActionCoroutine = StartCoroutine(AttackRoutine(horizontalDir, onImpactCallback));
        }

        private IEnumerator AttackRoutine(Vector3 direction, Action onImpactCallback)
        {
            isPerformingAction = true;
            FighterStanceProfile profile = EnsureStanceProfile();
            float safeLunge = Mathf.Min(lungeDistance, profile.maxSafeLungeDistance);

            Vector3 startPos = defaultPosition;
            Vector3 windupPos = startPos - (direction * 0.28f);
            Vector3 lungePos = startPos + (direction * safeLunge);
            windupPos.y = defaultPosition.y;
            lungePos.y = defaultPosition.y;

            // 1. Wind-up step back & chamber weapon
            poseState = CombatActionState.AttackWindup;
            float windupTime = attackDuration * 0.24f;
            float elapsed = 0f;
            while (elapsed < windupTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / windupTime);
                posePhase = t;
                Vector3 pos = Vector3.Lerp(startPos, windupPos, Mathf.SmoothStep(0f, 1f, t));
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
            poseState = CombatActionState.AttackStrike;
            float strikeTime = attackDuration * 0.30f;
            elapsed = 0f;
            while (elapsed < strikeTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / strikeTime);
                float easeIn = t * t;
                posePhase = easeIn;
                Vector3 pos = Vector3.Lerp(windupPos, lungePos, easeIn);
                pos.y = defaultPosition.y;
                transform.localPosition = pos;
                yield return null;
            }

            posePhase = 1f;

            // Impact trigger (applies damage, updates health bar, and triggers target HitReaction or Guard)
            onImpactCallback?.Invoke();

            if (weaponTrail != null)
            {
                weaponTrail.emitting = false;
            }

            // 3. Brief impact follow-through hold
            yield return new WaitForSeconds(0.07f);

            // 4. Crisp recovery back to original duel mark & ready stance
            poseState = CombatActionState.AttackRecover;
            float returnTime = attackDuration * 0.38f;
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

            ReturnCrisplyToReady();
        }

        /// <summary>
        /// Plays hit recoil, red damage flash, and grounded recovery back to ready stance.
        /// </summary>
        public void PlayHitReaction(Vector3 hitFromDirection)
        {
            if (isDead) return;
            StopActiveAction();

            animatorBridge.TriggerHit();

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
            poseState = CombatActionState.HitRecoil;

            Vector3 startPos = defaultPosition;
            Vector3 pushBackDir = isPlayer ? Vector3.left : Vector3.right;
            if (Vector3.Dot(hitDirection, pushBackDir) > 0f)
            {
                pushBackDir = hitDirection;
            }

            float safeRecoil = Mathf.Clamp(recoilDistance, 0.2f, 0.55f);
            Vector3 recoilPos = startPos + (pushBackDir * safeRecoil);
            recoilPos.y = defaultPosition.y;

            SetHitFlash(true);

            // 1. Snappy recoil back along the ground
            float recoilTime = 0.11f;
            float elapsed = 0f;
            while (elapsed < recoilTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / recoilTime);
                posePhase = Mathf.Sin(t * Mathf.PI * 0.5f);
                Vector3 pos = Vector3.Lerp(startPos, recoilPos, posePhase);
                pos.y = defaultPosition.y;
                transform.localPosition = pos;
                yield return null;
            }

            SetHitFlash(false);

            // 2. Damped shake & crisp recovery to ready stance
            float recoverTime = 0.24f;
            float shakeScale = (SettingsManager.Instance != null && SettingsManager.Instance.ReduceScreenEffects) ? 0.35f : 1f;
            elapsed = 0f;
            while (elapsed < recoverTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / recoverTime);
                float smoothBack = Mathf.SmoothStep(0f, 1f, t);
                posePhase = 1f - smoothBack;

                float shakeX = Mathf.Sin(elapsed * 42f) * (1f - t) * 0.09f * shakeScale;
                Vector3 pos = Vector3.Lerp(recoilPos, startPos, smoothBack) + new Vector3(shakeX, 0f, 0f);
                pos.y = defaultPosition.y;
                transform.localPosition = pos;
                yield return null;
            }

            ReturnCrisplyToReady();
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
            isGuarding = false;

            animatorBridge.TriggerVictory();
            activeActionCoroutine = StartCoroutine(VictoryRoutine());
        }

        private IEnumerator VictoryRoutine()
        {
            isPerformingAction = true;
            poseState = CombatActionState.Victory;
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
                float hop = Mathf.Abs(Mathf.Sin(timer)) * 0.16f;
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
            isGuarding = false;
            isDead = true;

            animatorBridge.TriggerDefeat();
            activeActionCoroutine = StartCoroutine(DefeatRoutine());
        }

        private IEnumerator DefeatRoutine()
        {
            isPerformingAction = true;
            poseState = CombatActionState.Defeat;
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
        /// Resets character stance, guard state, Animator state, and grounded placement for a new duel.
        /// </summary>
        public void ResetStance()
        {
            isDead = false;
            isGuarding = false;
            combatReadiness = 1f;
            targetCombatReadiness = 1f;
            readySettleTimer = 0f;

            StopActiveAction();
            ResolveOpponentIfMissing();
            EnforceGroundedDuelPlacement();

            if (weaponTrail != null)
            {
                weaponTrail.emitting = false;
                weaponTrail.Clear();
            }

            animatorBridge.Bind(animator, autoBindDefaultAnimator);
            animatorBridge.ResetToCombatIdle();

            hasBlendedPose = false;
            ApplyCombatStanceFrame(0f, snapPose: true);
        }
    }
}
