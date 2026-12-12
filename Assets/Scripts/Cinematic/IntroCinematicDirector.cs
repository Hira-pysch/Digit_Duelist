using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace DigitDuelist
{
    /// <summary>
    /// Coroutine-based Wargroove-style 2.5D opening cinematic director for DIGIT DUELIST (~35-40s).
    /// Orchestrates 6 Inspector-tunable beats before loading LoadingScene:
    ///   1. Map Establishing Pan (0:00 - 0:08)
    ///   2. Hero Knight Reveal   (0:08 - 0:15)
    ///   3. Rival Knights Montage (0:15 - 0:23)
    ///   4. The Clash            (0:23 - 0:31)
    ///   5. Title Slam           (0:31 - 0:38)
    ///   6. Fade Out & Load      (0:38 - 0:40)
    ///
    /// Supports both Perspective (FOV) and Orthographic (orthographicSize) cameras,
    /// keeps camera angles front-facing to preserve 2.5D depth layering, and never
    /// touches gameplay, combat, math, or AI systems.
    /// </summary>
    public class IntroCinematicDirector : MonoBehaviour
    {
        public enum RivalCutAction
        {
            Taunt,
            Attack
        }

        [Serializable]
        public class CameraWaypoint
        {
            [Tooltip("Optional scene Transform marker (drag in Scene View to fine-tune framing).")]
            public Transform marker;

            [Tooltip("Fallback world position used if marker is unassigned.")]
            public Vector3 fallbackPosition = new Vector3(0f, 0f, -8f);

            [Tooltip("Target Field of View when camera is Perspective.")]
            [Range(15f, 90f)]
            public float fieldOfView = 48f;

            [Tooltip("Target Orthographic Size when camera is Orthographic.")]
            [Range(1f, 20f)]
            public float orthographicSize = 5f;

            public Vector3 Position => marker != null ? marker.position : fallbackPosition;
            public Quaternion Rotation => marker != null ? marker.rotation : Quaternion.identity;
        }

        [Serializable]
        public class RivalCutBeat
        {
            public string beatLabel = "Rival Knight";
            public CinematicKnightActor actor;
            public CameraWaypoint startShot = new CameraWaypoint();
            public CameraWaypoint endShot = new CameraWaypoint();

            [Tooltip("Duration of this montage cut in seconds (recommended 2.3 - 3.0s).")]
            [Range(1.0f, 5.0f)]
            public float duration = 2.65f;

            public RivalCutAction action = RivalCutAction.Taunt;

            [Tooltip("Delay after cut begins before triggering the actor's Taunt or Attack.")]
            public float actionDelay = 0.25f;

            [Tooltip("Beat/impact SFX played in sync with this rival's pose peak.")]
            public AudioClip accentSfx;

            [Tooltip("Optional subtle 2.5D camera thump intensity when the accent hits.")]
            [Range(0f, 0.35f)]
            public float microShakeIntensity = 0.12f;
        }

        [Header("Scene Flow")]
        [Tooltip("Next scene loaded automatically at the end of the intro or when skipped.")]
        [SerializeField] private string nextSceneName = SceneLoader.LoadingSceneName;

        [Tooltip("Fallback scene if nextSceneName is missing from Build Settings.")]
        [SerializeField] private string fallbackSceneName = SceneLoader.DefaultTargetSceneName;

        [Header("Camera (2.5D Front-Facing)")]
        [SerializeField] private Camera targetCamera;

        [Tooltip("Keeps the camera strictly front-facing (0 yaw/pitch/roll) so 2.5D depth layers never skew or clip.")]
        [SerializeField] private bool lockFrontFacingRotation = true;

        [Header("Cutscene Actors (POLYGON - Sampler Pack Knights)")]
        [SerializeField] private CinematicKnightActor heroKnight;
        [SerializeField] private CinematicKnightActor bossRivalKnight;

        [Header("Beat 1: Map Establishing Pan (0:00 - 0:08)")]
        [SerializeField] private float beat1Duration = 8.0f;
        [SerializeField] private float openingFadeInDuration = 0.9f;
        [SerializeField] private CameraWaypoint panStartWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(9.5f, 0.20f, -8.2f),
            fieldOfView = 48f,
            orthographicSize = 5.4f
        };
        [SerializeField] private CameraWaypoint panEndWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(-4.8f, 0.05f, -8.0f),
            fieldOfView = 45f,
            orthographicSize = 5.0f
        };
        [TextArea(2, 3)]
        [SerializeField] private string beat1Subtitle = "In the Kingdom of Numeria, a sharp mind is the deadliest blade.";

        [Header("Beat 2: Hero Knight Reveal (0:08 - 0:15)")]
        [SerializeField] private float beat2Duration = 7.0f;
        [SerializeField] private float heroDrawDelay = 1.85f;
        [SerializeField] private float heroDrawDuration = 1.65f;
        [SerializeField] private CameraWaypoint heroRevealStartWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(-4.8f, 0.05f, -8.0f),
            fieldOfView = 45f,
            orthographicSize = 5.0f
        };
        [SerializeField] private CameraWaypoint heroRevealCloseWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(-4.8f, -0.78f, -5.2f),
            fieldOfView = 34f,
            orthographicSize = 3.2f
        };
        [TextArea(2, 3)]
        [SerializeField] private string beat2Subtitle = "Every strike is fueled by logic and unbroken streaks.";

        [Header("Beat 3: Rival Knights Montage (0:15 - 0:23)")]
        [SerializeField] private RivalCutBeat[] rivalCuts = new RivalCutBeat[0];

        [Header("Beat 4: The Clash (0:23 - 0:31)")]
        [SerializeField] private float beat4Duration = 8.0f;
        [SerializeField] private float clashStandoffDuration = 1.75f;
        [SerializeField] private float clashRunDuration = 2.05f;
        [SerializeField] private float clashWindupDuration = 0.28f;
        [SerializeField] private float clashStrikeDuration = 0.22f;
        [SerializeField] private float clashHeroStartX = -5.4f;
        [SerializeField] private float clashBossStartX = 5.4f;
        [SerializeField] private float clashHeroStrikeX = -1.05f;
        [SerializeField] private float clashBossStrikeX = 1.05f;
        [SerializeField] private float clashDepthZ = 0f;
        [SerializeField] private CameraWaypoint clashWideWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(0f, -0.25f, -8.4f),
            fieldOfView = 46f,
            orthographicSize = 5.0f
        };
        [SerializeField] private CameraWaypoint clashImpactWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(0f, -0.82f, -5.3f),
            fieldOfView = 34f,
            orthographicSize = 3.3f
        };
        [SerializeField] private float clashShakeIntensity = 0.32f;
        [SerializeField] private float clashShakeDuration = 0.42f;
        [Range(0.2f, 1f)]
        [SerializeField] private float whiteFlashPeakAlpha = 0.96f;

        [Header("Beat 5: Title Slam - DIGIT DUELIST (0:31 - 0:38)")]
        [SerializeField] private float beat5Duration = 7.0f;
        [SerializeField] private float titleSlamDuration = 0.34f;
        [SerializeField] private float titleStartScale = 2.35f;
        [SerializeField] private float titleBackdropMaxAlpha = 0.88f;
        [SerializeField] private float titleSlamShakeIntensity = 0.16f;
        [SerializeField] private float titleSlamShakeDuration = 0.24f;

        [Header("Beat 6: Fade Out & Transition (0:38 - 0:40)")]
        [SerializeField] private float beat6Duration = 2.0f;
        [SerializeField] private float skipFadeOutDuration = 0.45f;

        [Header("UI References (Auto-Wired by IntroCinematicSetup)")]
        [SerializeField] private CanvasGroup subtitleCanvasGroup;
        [SerializeField] private Image subtitlePlaqueImage;
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private CanvasGroup whiteFlashGroup;
        [SerializeField] private CanvasGroup titleBackdropGroup;
        [SerializeField] private CanvasGroup titleSlamGroup;
        [SerializeField] private RectTransform titleSlamRect;
        [SerializeField] private Image titleLogoImage;
        [SerializeField] private TextMeshProUGUI titleFallbackText;
        [SerializeField] private CanvasGroup titleTaglineGroup;
        [SerializeField] private CanvasGroup blackFadeGroup;
        [SerializeField] private Button skipButton;
        [SerializeField] private Image skipButtonImage;
        [SerializeField] private CanvasGroup skipButtonGroup;
        [SerializeField] private RectTransform topLetterboxBar;
        [SerializeField] private RectTransform bottomLetterboxBar;

        [Header("UI Animation & Subtitle Timing")]
        [SerializeField] private float subtitleFadeDuration = 0.55f;
        [SerializeField] private bool showCinematicLetterbox = true;
        [SerializeField] private float letterboxBarHeight = 56f;

        [Header("Audio Sources & Clips")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip introBgmClip;
        [SerializeField] private AudioClip heroDrawSfx;
        [SerializeField] private AudioClip clashSwordSfx;
        [SerializeField] private AudioClip clashImpactSfx;
        [SerializeField] private AudioClip titleChimeSfx;
        [SerializeField] private AudioClip titleMetallicAccentSfx;
        [SerializeField] private AudioClip skipClickSfx;

        [Header("Audio Mix")]
        [Range(0f, 1f)] [SerializeField] private float bgmTargetVolume = 0.72f;
        [Range(0f, 1f)] [SerializeField] private float sfxTargetVolume = 0.88f;
        [SerializeField] private float bgmFadeInDuration = 1.8f;

        // Runtime state
        private Coroutine mainSequenceCoroutine;
        private Coroutine cameraMoveCoroutine;
        private Coroutine subtitleCoroutine;
        private Coroutine shakeCoroutine;
        private Coroutine bgmFadeCoroutine;

        private Vector3 currentCameraBasePos;
        private Vector3 currentShakeOffset;
        private Quaternion currentCameraBaseRot = Quaternion.identity;

        private bool isTransitioningToNextScene = false;
        private bool musicEnabled = true;
        private float musicSettingsScale = 1f;
        private bool sfxEnabled = true;
        private float sfxSettingsScale = 1f;
        private Sprite cachedVignetteSprite;

        private void Awake()
        {
            Time.timeScale = 1f;

            if (targetCamera == null)
            {
                targetCamera = Camera.main ?? FindAnyObjectByType<Camera>();
            }

            if (targetCamera != null)
            {
                currentCameraBasePos = targetCamera.transform.position;
                currentCameraBaseRot = lockFrontFacingRotation ? Quaternion.identity : targetCamera.transform.rotation;
            }

            ReadSavedAudioPreferences();
            EnsureAudioSourcesAndFallbackClips();
            SilenceAnyPersistentGameplayBgm();
            ApplyDigitDuelistThemePolish();
            WireSkipButton();
            InitializeUIState();
        }

        private void Start()
        {
            mainSequenceCoroutine = StartCoroutine(PlayCinematicSequence());
        }

        private void Update()
        {
            if (isTransitioningToNextScene) return;

            if (WasSkipKeyPressedThisFrame())
            {
                SkipIntro();
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null) return;

            targetCamera.transform.position = currentCameraBasePos + currentShakeOffset;
            targetCamera.transform.rotation = lockFrontFacingRotation ? Quaternion.identity : currentCameraBaseRot;
        }

        private void OnDestroy()
        {
            if (cachedVignetteSprite != null)
            {
                if (cachedVignetteSprite.texture != null) Destroy(cachedVignetteSprite.texture);
                Destroy(cachedVignetteSprite);
                cachedVignetteSprite = null;
            }
        }

        /// <summary>
        /// Immediately skips the opening cinematic with a clean fade-to-black & audio fade-out,
        /// loading LoadingScene. Protected by a double-load guard flag.
        /// </summary>
        public void SkipIntro()
        {
            if (isTransitioningToNextScene) return;
            isTransitioningToNextScene = true;

            if (skipButton != null)
            {
                skipButton.interactable = false;
            }

            PlaySfx(skipClickSfx, 0.7f);

            // Stop all running beat, camera, flash, opening-fade, and BGM-fade-in coroutines
            // so nothing can compete with the clean skip fade-out transition.
            StopAllCoroutines();
            mainSequenceCoroutine = null;
            cameraMoveCoroutine = null;
            subtitleCoroutine = null;
            shakeCoroutine = null;
            bgmFadeCoroutine = null;
            currentShakeOffset = Vector3.zero;

            StartCoroutine(FadeOutAndLoadNextSceneRoutine(skipFadeOutDuration));
        }

        #region Storyboard Sequence (~35-40 Seconds)

        private IEnumerator PlayCinematicSequence()
        {
            // Reset actors into crisp idle positions on the 2.5D plane
            if (heroKnight != null) heroKnight.PlayIdle();
            if (bossRivalKnight != null) bossRivalKnight.PlayIdle();
            if (rivalCuts != null)
            {
                for (int i = 0; i < rivalCuts.Length; i++)
                {
                    if (rivalCuts[i] != null && rivalCuts[i].actor != null)
                    {
                        rivalCuts[i].actor.PlayIdle();
                    }
                }
            }

            // Animate subtle Wargroove-style letterbox bars in
            if (showCinematicLetterbox)
            {
                StartCoroutine(AnimateLetterboxBars(0f, letterboxBarHeight, 0.75f));
            }

            // 1. Map Establishing Pan (0:00 - 0:08)
            yield return StartCoroutine(Beat1_MapEstablishingPan());

            // 2. Hero Knight Reveal (0:08 - 0:15)
            yield return StartCoroutine(Beat2_HeroKnightReveal());

            // 3. Rival Knights Montage (0:15 - 0:23)
            yield return StartCoroutine(Beat3_RivalKnightsMontage());

            // 4. The Clash (0:23 - 0:31)
            yield return StartCoroutine(Beat4_TheClash());

            // 5. Title Slam - "DIGIT DUELIST" (0:31 - 0:38)
            yield return StartCoroutine(Beat5_TitleSlam());

            // 6. Fade Out & Transition (0:38 - 0:40)
            yield return StartCoroutine(Beat6_FadeOutAndTransition());
        }

        /// <summary>
        /// Beat 1 (0:00 - 0:08): Slow, smooth horizontal camera pan across the 2.5D map to showcase
        /// parallax depth while fading in medieval/fantasy BGM and centered lore subtitle.
        /// </summary>
        private IEnumerator Beat1_MapEstablishingPan()
        {
            SnapCameraToWaypoint(panStartWaypoint);
            StartIntroBgmWithFadeIn();

            // Begin smooth full-beat horizontal pan
            StartCameraTransition(panStartWaypoint, panEndWaypoint, beat1Duration, EaseInOutSine);

            // Fade in from black during first ~0.9s
            StartCoroutine(FadeCanvasGroup(blackFadeGroup, 1f, 0f, openingFadeInDuration));

            // Show centered subtitle cleanly over the mid-portion of the pan
            if (!string.IsNullOrWhiteSpace(beat1Subtitle))
            {
                float subHold = Mathf.Max(2.0f, beat1Duration - 2.6f);
                StartSubtitle(beat1Subtitle, delayBeforeShow: 1.0f, holdDuration: subHold);
            }

            yield return new WaitForSeconds(beat1Duration);
        }

        /// <summary>
        /// Beat 2 (0:08 - 0:15): Camera glides and zooms smoothly toward the Player Knight while staying
        /// front-facing; Hero plays Idle -> Ready/Draw flourish with centered tagline subtitle.
        /// </summary>
        private IEnumerator Beat2_HeroKnightReveal()
        {
            if (heroKnight != null)
            {
                heroKnight.SetFacing(true);
                heroKnight.PlayIdle();
            }

            // If Beat 1 already landed near heroRevealStartWaypoint, zoom seamlessly without pausing;
            // otherwise smoothly glide into Hero framing first before pushing in.
            CameraWaypoint currentSnapshot = CaptureCurrentCameraWaypoint();
            float distToHeroStart = Vector3.Distance(currentSnapshot.Position, heroRevealStartWaypoint.Position);
            float glideDuration = distToHeroStart > 0.25f ? Mathf.Min(1.25f, beat2Duration * 0.22f) : 0f;
            float zoomDuration = Mathf.Max(1.0f, beat2Duration - glideDuration);

            if (glideDuration > 0.01f)
            {
                yield return StartCoroutine(MoveCameraRoutine(currentSnapshot, heroRevealStartWaypoint, glideDuration, EaseInOutCubic));
            }

            // Begin smooth front-facing zoom toward Hero Knight
            CameraWaypoint zoomOrigin = glideDuration > 0.01f ? heroRevealStartWaypoint : currentSnapshot;
            StartCameraTransition(zoomOrigin, heroRevealCloseWaypoint, zoomDuration, EaseOutCubic);

            if (!string.IsNullOrWhiteSpace(beat2Subtitle))
            {
                float subHold = Mathf.Max(1.8f, zoomDuration - 1.6f);
                StartSubtitle(beat2Subtitle, delayBeforeShow: 0.35f, holdDuration: subHold);
            }

            // Wait briefly in Idle, then trigger Hero Draw/Ready flourish
            float waitBeforeDraw = Mathf.Clamp(heroDrawDelay - glideDuration, 0.35f, zoomDuration * 0.6f);
            yield return new WaitForSeconds(waitBeforeDraw);

            if (heroKnight != null)
            {
                heroKnight.PlayReadyDraw(heroDrawDuration, onPeakCallback: () =>
                {
                    PlaySfx(heroDrawSfx, 0.9f);
                });
            }

            float remaining = Mathf.Max(0.1f, zoomDuration - waitBeforeDraw);
            yield return new WaitForSeconds(remaining);
        }

        /// <summary>
        /// Beat 3 (0:15 - 0:23): 2-3 snappy front-facing camera cuts showing Rival Knights positioned
        /// across different areas of the 2.5D map performing Attack or Taunt animations synced with SFX.
        /// </summary>
        private IEnumerator Beat3_RivalKnightsMontage()
        {
            HideSubtitleImmediate();

            if (rivalCuts == null || rivalCuts.Length == 0)
            {
                yield break;
            }

            for (int i = 0; i < rivalCuts.Length; i++)
            {
                RivalCutBeat cut = rivalCuts[i];
                if (cut == null) continue;

                float cutDuration = Mathf.Max(0.8f, cut.duration);

                // Crisp Wargroove-style front-facing hard cut to this rival's vantage point
                SnapCameraToWaypoint(cut.startShot);
                StartCameraTransition(cut.startShot, cut.endShot, cutDuration, EaseOutCubic);

                float delay = Mathf.Clamp(cut.actionDelay, 0f, cutDuration * 0.5f);
                if (delay > 0f)
                {
                    yield return new WaitForSeconds(delay);
                }

                if (cut.actor != null)
                {
                    Action accentCallback = () =>
                    {
                        PlaySfx(cut.accentSfx != null ? cut.accentSfx : clashImpactSfx, 0.92f);
                        if (cut.microShakeIntensity > 0.005f)
                        {
                            TriggerCameraShake(cut.microShakeIntensity, 0.16f);
                        }
                    };

                    if (cut.action == RivalCutAction.Attack)
                    {
                        cut.actor.PlayAttackFlourish(Mathf.Min(1.05f, cutDuration - delay), 0.55f, accentCallback);
                    }
                    else
                    {
                        cut.actor.PlayTaunt(Mathf.Min(1.65f, cutDuration - delay), accentCallback);
                    }
                }
                else
                {
                    PlaySfx(cut.accentSfx != null ? cut.accentSfx : clashImpactSfx, 0.9f);
                }

                float remaining = Mathf.Max(0.1f, cutDuration - delay);
                yield return new WaitForSeconds(remaining);
            }
        }

        /// <summary>
        /// Beat 4 (0:23 - 0:31): Classic 1v1 side-view framing in the center of the arena;
        /// Player Knight (left) and Boss/Rival Knight (right) sprint along the X-axis and
        /// trigger synchronized Attacks, culminating in white flash, camera shake, sparks, and sword clash SFX.
        /// </summary>
        private IEnumerator Beat4_TheClash()
        {
            HideSubtitleImmediate();

            // Stage Hero on left, Boss Rival on right on the exact 2.5D combat line (Z = clashDepthZ)
            if (heroKnight != null)
            {
                heroKnight.SetPositionOn25DPlane(clashHeroStartX, faceRight: true, overrideZ: clashDepthZ);
                heroKnight.PlayIdle();
            }

            if (bossRivalKnight != null)
            {
                bossRivalKnight.SetPositionOn25DPlane(clashBossStartX, faceRight: false, overrideZ: clashDepthZ);
                bossRivalKnight.PlayIdle();
            }

            // Crisp cut to classic 1v1 side-view arena framing
            SnapCameraToWaypoint(clashWideWaypoint);

            // Brief tense standoff before the charge
            float standoff = Mathf.Clamp(clashStandoffDuration, 0.3f, beat4Duration * 0.35f);
            yield return new WaitForSeconds(standoff);

            // Fast camera push-in toward center impact point while both knights charge along X-axis
            float pushInDuration = clashRunDuration + clashWindupDuration + clashStrikeDuration;
            StartCameraTransition(clashWideWaypoint, clashImpactWaypoint, pushInDuration, EaseInCubic);

            // Calculate X stop positions right before sword-windup lunge
            float heroRunEndX = clashHeroStrikeX - 0.55f;
            float bossRunEndX = clashBossStrikeX + 0.55f;

            Coroutine heroRunCo = null;
            Coroutine bossRunCo = null;

            if (heroKnight != null)
            {
                heroRunCo = StartCoroutine(heroKnight.MoveAlongXCoroutine(heroRunEndX, clashRunDuration));
            }
            if (bossRivalKnight != null)
            {
                bossRunCo = StartCoroutine(bossRivalKnight.MoveAlongXCoroutine(bossRunEndX, clashRunDuration));
            }

            if (heroRunCo != null) yield return heroRunCo;
            if (bossRunCo != null) yield return bossRunCo;

            // Synchronized dual Attack windup & cleave strike!
            bool impactHandled = false;
            Action onClashImpact = () =>
            {
                if (impactHandled) return;
                impactHandled = true;
                HandleClashImpactEffects();
            };

            Coroutine heroStrikeCo = null;
            Coroutine bossStrikeCo = null;

            if (heroKnight != null)
            {
                heroStrikeCo = StartCoroutine(heroKnight.ClashStrikeCoroutine(
                    clashHeroStrikeX,
                    clashWindupDuration,
                    clashStrikeDuration,
                    onClashImpact));
            }

            if (bossRivalKnight != null)
            {
                bossStrikeCo = StartCoroutine(bossRivalKnight.ClashStrikeCoroutine(
                    clashBossStrikeX,
                    clashWindupDuration,
                    clashStrikeDuration,
                    heroKnight == null ? onClashImpact : null));
            }

            if (heroStrikeCo != null) yield return heroStrikeCo;
            if (bossStrikeCo != null) yield return bossStrikeCo;

            if (!impactHandled)
            {
                onClashImpact();
            }

            // Hold dramatic locked-blade clash aftermath, then swell white flash into Beat 5 Title Slam
            float elapsedBeat4 = standoff + pushInDuration;
            float remainingHold = Mathf.Max(0.75f, beat4Duration - elapsedBeat4);

            float sparkHold = Mathf.Clamp(remainingHold * 0.55f, 0.45f, 2.0f);
            yield return new WaitForSeconds(sparkHold);

            float remainingAfterHold = Mathf.Max(0.35f, remainingHold - sparkHold);
            float flashRamp = remainingAfterHold * 0.72f;
            yield return StartCoroutine(FadeCanvasGroup(whiteFlashGroup, whiteFlashGroup != null ? whiteFlashGroup.alpha : 0f, whiteFlashPeakAlpha, flashRamp));
            yield return new WaitForSeconds(Mathf.Max(0.05f, remainingAfterHold - flashRamp));
        }

        private void HandleClashImpactEffects()
        {
            // 1. Crisp metallic sword clash + impact punch SFX
            PlaySfx(clashSwordSfx, 1.0f);
            PlaySfx(clashImpactSfx, 0.85f);

            // 2. Punchy 2.5D X/Y camera shake (Z = 0)
            TriggerCameraShake(clashShakeIntensity, clashShakeDuration);

            // 3. Initial sharp white impact flash pop
            StartCoroutine(ClashImpactFlashPopRoutine());

            // 4. Spawn metallic spark burst right between the colliding blades
            float midX = (clashHeroStrikeX + clashBossStrikeX) * 0.5f;
            float midY = (heroKnight != null ? heroKnight.GroundY : StageBackgroundManager.BattleGroundY) + 1.25f;
            SpawnClashSparks(new Vector3(midX, midY, clashDepthZ - 0.35f));
        }

        private IEnumerator ClashImpactFlashPopRoutine()
        {
            if (whiteFlashGroup == null) yield break;

            // Instant white peak on blade contact, then brief quick decay so the spark-filled clash silhouette reads!
            whiteFlashGroup.alpha = whiteFlashPeakAlpha;
            yield return new WaitForSeconds(0.08f);
            yield return StartCoroutine(FadeCanvasGroup(whiteFlashGroup, whiteFlashPeakAlpha, 0.22f, 0.28f));
        }

        /// <summary>
        /// Beat 5 (0:31 - 0:38): Dissolves from the white impact flash into a dark vignette backdrop
        /// while slamming the DIGIT DUELIST title logo into the center with metallic chime SFX.
        /// </summary>
        private IEnumerator Beat5_TitleSlam()
        {
            // Raise dark medieval vignette backdrop behind the white flash before lifting the flash
            if (titleBackdropGroup != null)
            {
                titleBackdropGroup.alpha = titleBackdropMaxAlpha;
            }

            // Smoothly dissolve the white flash to reveal the dark vignette stage
            Coroutine flashClear = StartCoroutine(FadeCanvasGroup(whiteFlashGroup, whiteFlashGroup != null ? whiteFlashGroup.alpha : 0f, 0f, 0.55f));

            // Prepare Title Slam Group off-scale
            if (titleSlamGroup != null)
            {
                titleSlamGroup.alpha = 0f;
            }
            if (titleSlamRect != null)
            {
                titleSlamRect.localScale = Vector3.one * titleStartScale;
            }
            if (titleTaglineGroup != null)
            {
                titleTaglineGroup.alpha = 0f;
            }

            yield return new WaitForSeconds(0.14f);

            // Metallic title slam chime SFX!
            PlaySfx(titleChimeSfx, 0.95f);
            PlaySfx(titleMetallicAccentSfx, 0.72f);

            // Slam scale animation: 2.35 -> 0.93 -> 1.03 -> 1.00
            float slamTime = Mathf.Max(0.15f, titleSlamDuration);
            float elapsed = 0f;
            while (elapsed < slamTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / slamTime);
                float easeIn = t * t * t;
                float scale = Mathf.Lerp(titleStartScale, 0.93f, easeIn);
                if (titleSlamRect != null) titleSlamRect.localScale = Vector3.one * scale;
                if (titleSlamGroup != null) titleSlamGroup.alpha = Mathf.Clamp01(t * 2.8f);
                yield return null;
            }

            // Impact settle punch!
            if (titleSlamGroup != null) titleSlamGroup.alpha = 1f;
            TriggerCameraShake(titleSlamShakeIntensity, titleSlamShakeDuration);

            // Crisp elastic settle bounce (0.93 -> 1.04 -> 1.00)
            float settleTime = 0.24f;
            elapsed = 0f;
            while (elapsed < settleTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / settleTime);
                float scale = t < 0.5f
                    ? Mathf.Lerp(0.93f, 1.04f, t * 2f)
                    : Mathf.Lerp(1.04f, 1.0f, (t - 0.5f) * 2f);
                if (titleSlamRect != null) titleSlamRect.localScale = Vector3.one * scale;
                yield return null;
            }

            if (titleSlamRect != null) titleSlamRect.localScale = Vector3.one;
            if (flashClear != null) yield return flashClear;

            // Fade in crisp tagline beneath the logo
            if (titleTaglineGroup != null)
            {
                StartCoroutine(FadeCanvasGroup(titleTaglineGroup, 0f, 1f, 0.65f));
            }

            // Gentle heroic breathing scale pulse while holding the title card
            float holdTime = Mathf.Max(1.0f, beat5Duration - (0.14f + slamTime + settleTime));
            elapsed = 0f;
            while (elapsed < holdTime)
            {
                elapsed += Time.deltaTime;
                if (titleSlamRect != null)
                {
                    float pulse = 1f + Mathf.Sin(elapsed * 1.9f) * 0.014f;
                    titleSlamRect.localScale = Vector3.one * pulse;
                }
                yield return null;
            }
        }

        /// <summary>
        /// Beat 6 (0:38 - 0:40): Smooth fade to black, fade out BGM, and automatically load LoadingScene.
        /// </summary>
        private IEnumerator Beat6_FadeOutAndTransition()
        {
            if (isTransitioningToNextScene) yield break;
            isTransitioningToNextScene = true;

            if (skipButton != null)
            {
                skipButton.interactable = false;
            }

            yield return StartCoroutine(FadeOutAndLoadNextSceneRoutine(beat6Duration));
        }

        private IEnumerator FadeOutAndLoadNextSceneRoutine(float duration)
        {
            float safeDuration = Mathf.Max(0.2f, duration);

            // Fade Skip button away cleanly alongside fade to black
            if (skipButtonGroup != null)
            {
                StartCoroutine(FadeCanvasGroup(skipButtonGroup, skipButtonGroup.alpha, 0f, safeDuration * 0.5f));
            }

            // Fade out BGM simultaneously
            FadeOutBgm(safeDuration * 0.9f);

            // Smooth fade to black
            float startAlpha = blackFadeGroup != null ? blackFadeGroup.alpha : 0f;
            yield return StartCoroutine(FadeCanvasGroup(blackFadeGroup, startAlpha, 1f, safeDuration));

            if (bgmSource != null && bgmSource.isPlaying)
            {
                bgmSource.Stop();
            }

            LoadTargetNextScene();
        }

        private void LoadTargetNextScene()
        {
            Time.timeScale = 1f;

            string sceneToLoad = string.IsNullOrWhiteSpace(nextSceneName)
                ? SceneLoader.LoadingSceneName
                : nextSceneName;

            if (Application.CanStreamedLevelBeLoaded(sceneToLoad))
            {
                SceneManager.LoadScene(sceneToLoad, LoadSceneMode.Single);
                return;
            }

            Debug.LogWarning(
                $"[IntroCinematicDirector] Scene '{sceneToLoad}' is not enabled in Build Settings. " +
                $"Falling back to '{fallbackSceneName}'. Run Tools > Digit Duelist > Setup Intro Cinematic Scene to register scenes.");

            if (!string.IsNullOrWhiteSpace(fallbackSceneName) && Application.CanStreamedLevelBeLoaded(fallbackSceneName))
            {
                SceneManager.LoadScene(fallbackSceneName, LoadSceneMode.Single);
            }
            else
            {
                Debug.LogError("[IntroCinematicDirector] Neither LoadingScene nor fallback scene could be loaded. Check Build Settings.");
            }
        }

        #endregion

        #region 2.5D-Safe Camera Engine (Perspective & Orthographic)

        private void SnapCameraToWaypoint(CameraWaypoint wp)
        {
            if (cameraMoveCoroutine != null)
            {
                StopCoroutine(cameraMoveCoroutine);
                cameraMoveCoroutine = null;
            }

            if (targetCamera == null || wp == null) return;

            currentCameraBasePos = wp.Position;
            currentCameraBaseRot = lockFrontFacingRotation ? Quaternion.identity : wp.Rotation;

            if (targetCamera.orthographic)
            {
                targetCamera.orthographicSize = wp.orthographicSize;
            }
            else
            {
                targetCamera.fieldOfView = wp.fieldOfView;
            }

            targetCamera.transform.position = currentCameraBasePos + currentShakeOffset;
            targetCamera.transform.rotation = currentCameraBaseRot;
        }

        private CameraWaypoint CaptureCurrentCameraWaypoint()
        {
            return new CameraWaypoint
            {
                fallbackPosition = currentCameraBasePos,
                fieldOfView = targetCamera != null ? targetCamera.fieldOfView : 48f,
                orthographicSize = targetCamera != null ? targetCamera.orthographicSize : 5f
            };
        }

        private void StartCameraTransition(CameraWaypoint from, CameraWaypoint to, float duration, Func<float, float> easeFunc)
        {
            if (cameraMoveCoroutine != null)
            {
                StopCoroutine(cameraMoveCoroutine);
            }
            cameraMoveCoroutine = StartCoroutine(MoveCameraRoutine(from, to, duration, easeFunc));
        }

        private IEnumerator MoveCameraRoutine(CameraWaypoint from, CameraWaypoint to, float duration, Func<float, float> easeFunc)
        {
            if (targetCamera == null || from == null || to == null) yield break;

            Vector3 startPos = from.Position;
            Vector3 endPos = to.Position;
            Quaternion startRot = lockFrontFacingRotation ? Quaternion.identity : from.Rotation;
            Quaternion endRot = lockFrontFacingRotation ? Quaternion.identity : to.Rotation;

            float startFov = from.fieldOfView;
            float endFov = to.fieldOfView;
            float startOrtho = from.orthographicSize;
            float endOrtho = to.orthographicSize;

            float safeDuration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float rawT = Mathf.Clamp01(elapsed / safeDuration);
                float t = easeFunc != null ? easeFunc(rawT) : rawT;

                currentCameraBasePos = Vector3.LerpUnclamped(startPos, endPos, t);
                currentCameraBaseRot = lockFrontFacingRotation ? Quaternion.identity : Quaternion.Slerp(startRot, endRot, t);

                if (targetCamera.orthographic)
                {
                    targetCamera.orthographicSize = Mathf.LerpUnclamped(startOrtho, endOrtho, t);
                }
                else
                {
                    targetCamera.fieldOfView = Mathf.LerpUnclamped(startFov, endFov, t);
                }

                yield return null;
            }

            currentCameraBasePos = endPos;
            currentCameraBaseRot = endRot;

            if (targetCamera.orthographic)
            {
                targetCamera.orthographicSize = endOrtho;
            }
            else
            {
                targetCamera.fieldOfView = endFov;
            }

            cameraMoveCoroutine = null;
        }

        public void TriggerCameraShake(float intensity, float duration)
        {
            if (intensity <= 0.001f || duration <= 0.01f) return;

            if (shakeCoroutine != null)
            {
                StopCoroutine(shakeCoroutine);
            }
            shakeCoroutine = StartCoroutine(CameraShakeRoutine(intensity, duration));
        }

        private IEnumerator CameraShakeRoutine(float intensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float decay = 1f - Mathf.Clamp01(elapsed / duration);
                float mag = intensity * decay * decay;
                Vector2 rand = UnityEngine.Random.insideUnitCircle * mag;
                currentShakeOffset = new Vector3(rand.x, rand.y, 0f); // Strictly X/Y for 2.5D stability
                yield return null;
            }

            currentShakeOffset = Vector3.zero;
            shakeCoroutine = null;
        }

        #endregion

        #region Subtitles, UI Overlays & Clash Sparks VFX

        private void StartSubtitle(string text, float delayBeforeShow, float holdDuration)
        {
            if (subtitleCoroutine != null)
            {
                StopCoroutine(subtitleCoroutine);
            }
            subtitleCoroutine = StartCoroutine(SubtitleRoutine(text, delayBeforeShow, holdDuration));
        }

        private void HideSubtitleImmediate()
        {
            if (subtitleCoroutine != null)
            {
                StopCoroutine(subtitleCoroutine);
                subtitleCoroutine = null;
            }
            if (subtitleCanvasGroup != null)
            {
                subtitleCanvasGroup.alpha = 0f;
            }
        }

        private IEnumerator SubtitleRoutine(string text, float delayBeforeShow, float holdDuration)
        {
            if (subtitleCanvasGroup == null || subtitleText == null) yield break;

            if (delayBeforeShow > 0f)
            {
                yield return new WaitForSeconds(delayBeforeShow);
            }

            subtitleText.text = text;
            yield return StartCoroutine(FadeCanvasGroup(subtitleCanvasGroup, subtitleCanvasGroup.alpha, 1f, subtitleFadeDuration));

            if (holdDuration > 0f)
            {
                yield return new WaitForSeconds(holdDuration);
            }

            yield return StartCoroutine(FadeCanvasGroup(subtitleCanvasGroup, subtitleCanvasGroup.alpha, 0f, subtitleFadeDuration));
            subtitleCoroutine = null;
        }

        private IEnumerator FadeCanvasGroup(CanvasGroup group, float fromAlpha, float toAlpha, float duration)
        {
            if (group == null) yield break;

            float safeDuration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;
            group.alpha = fromAlpha;

            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                group.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
                yield return null;
            }

            group.alpha = toAlpha;
        }

        private IEnumerator AnimateLetterboxBars(float fromHeight, float toHeight, float duration)
        {
            if (topLetterboxBar == null && bottomLetterboxBar == null) yield break;

            float safeDuration = Mathf.Max(0.05f, duration);
            float elapsed = 0f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.deltaTime;
                float t = EaseOutCubic(Mathf.Clamp01(elapsed / safeDuration));
                float h = Mathf.Lerp(fromHeight, toHeight, t);
                SetLetterboxHeight(h);
                yield return null;
            }

            SetLetterboxHeight(toHeight);
        }

        private void SetLetterboxHeight(float height)
        {
            if (topLetterboxBar != null)
            {
                Vector2 sd = topLetterboxBar.sizeDelta;
                sd.y = height;
                topLetterboxBar.sizeDelta = sd;
            }

            if (bottomLetterboxBar != null)
            {
                Vector2 sd = bottomLetterboxBar.sizeDelta;
                sd.y = height;
                bottomLetterboxBar.sizeDelta = sd;
            }
        }

        private void SpawnClashSparks(Vector3 worldPos)
        {
            GameObject sparkGo = new GameObject("ClashSparksVFX");
            sparkGo.SetActive(false);
            sparkGo.transform.position = worldPos;

            ParticleSystem ps = sparkGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.45f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.58f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 11.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.94f, 0.52f, 1f),
                new Color(1f, 0.65f, 0.18f, 1f));
            main.gravityModifier = 0.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 34) });

            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.18f;

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            ParticleSystemRenderer renderer = sparkGo.GetComponent<ParticleSystemRenderer>();
            if (renderer != null)
            {
                Shader sparkShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                    ?? Shader.Find("Universal Render Pipeline/Unlit")
                    ?? Shader.Find("Sprites/Default");
                Material mat = new Material(sparkShader);
                Color sparkColor = new Color(1f, 0.90f, 0.42f, 1f);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", sparkColor);
                else if (mat.HasProperty("_Color")) mat.color = sparkColor;
                renderer.material = mat;
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 2.2f;
            }

            sparkGo.SetActive(true);
            ps.Play();
        }

        private void ApplyDigitDuelistThemePolish()
        {
            // Match exact medieval board-game UI visuals from MainMenuUI & SettingsUIThemeBuilder
            if (skipButtonImage != null)
            {
                skipButtonImage.sprite = SettingsUIThemeBuilder.RivetedWoodPlankSprite;
                skipButtonImage.type = Image.Type.Sliced;
                skipButtonImage.color = Color.white;
            }

            if (skipButton != null)
            {
                if (skipButtonImage != null) skipButton.targetGraphic = skipButtonImage;
                skipButton.transition = Selectable.Transition.ColorTint;
                ColorBlock cb = skipButton.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = SettingsUIThemeBuilder.ButtonHoverTint;
                cb.pressedColor = new Color(0.88f, 0.80f, 0.74f, 1f);
                cb.selectedColor = Color.white;
                cb.disabledColor = new Color(0.65f, 0.60f, 0.55f, 0.65f);
                cb.fadeDuration = 0.08f;
                skipButton.colors = cb;

                if (skipButton.GetComponent<TactileButtonFeedback>() == null)
                {
                    skipButton.gameObject.AddComponent<TactileButtonFeedback>();
                }
            }

            if (subtitlePlaqueImage != null)
            {
                subtitlePlaqueImage.sprite = SettingsUIThemeBuilder.RecessedInteriorSprite;
                subtitlePlaqueImage.type = Image.Type.Sliced;
                subtitlePlaqueImage.color = new Color(1f, 1f, 1f, 0.88f);
            }

            // Apply soft radial vignette sprite to TitleBackdrop_Panel so the clashing arena glimmers subtly behind the title
            if (titleBackdropGroup != null)
            {
                Image backdropImg = titleBackdropGroup.GetComponent<Image>();
                if (backdropImg != null && backdropImg.sprite == null)
                {
                    cachedVignetteSprite = CreateRadialVignetteSprite();
                    backdropImg.sprite = cachedVignetteSprite;
                    backdropImg.type = Image.Type.Simple;
                    backdropImg.color = Color.white;
                }
            }

            // Ensure pixel-art DIGIT DUELIST logo sprite is loaded cleanly (with TMP gold fallback if missing)
            if (titleLogoImage != null)
            {
                if (titleLogoImage.sprite == null)
                {
                    titleLogoImage.sprite = Resources.Load<Sprite>("UI/DigitDuelist_Logo");
                }

                bool hasLogoSprite = titleLogoImage.sprite != null;
                titleLogoImage.gameObject.SetActive(hasLogoSprite);
                if (titleFallbackText != null)
                {
                    titleFallbackText.gameObject.SetActive(!hasLogoSprite);
                }
            }
        }

        private void InitializeUIState()
        {
            if (subtitleCanvasGroup != null)
            {
                subtitleCanvasGroup.alpha = 0f;
                subtitleCanvasGroup.blocksRaycasts = false;
                subtitleCanvasGroup.interactable = false;
            }

            if (whiteFlashGroup != null)
            {
                whiteFlashGroup.alpha = 0f;
                whiteFlashGroup.blocksRaycasts = false;
                whiteFlashGroup.interactable = false;
            }

            if (titleBackdropGroup != null)
            {
                titleBackdropGroup.alpha = 0f;
                titleBackdropGroup.blocksRaycasts = false;
                titleBackdropGroup.interactable = false;
            }

            if (titleSlamGroup != null)
            {
                titleSlamGroup.alpha = 0f;
                titleSlamGroup.blocksRaycasts = false;
                titleSlamGroup.interactable = false;
            }

            if (titleTaglineGroup != null)
            {
                titleTaglineGroup.alpha = 0f;
                titleTaglineGroup.blocksRaycasts = false;
                titleTaglineGroup.interactable = false;
            }

            if (blackFadeGroup != null)
            {
                blackFadeGroup.alpha = 1f;
                blackFadeGroup.blocksRaycasts = false;
                blackFadeGroup.interactable = false;
            }

            if (skipButtonGroup != null)
            {
                skipButtonGroup.alpha = 1f;
                skipButtonGroup.blocksRaycasts = true;
                skipButtonGroup.interactable = true;
            }

            if (topLetterboxBar != null) topLetterboxBar.gameObject.SetActive(showCinematicLetterbox);
            if (bottomLetterboxBar != null) bottomLetterboxBar.gameObject.SetActive(showCinematicLetterbox);
            SetLetterboxHeight(0f);
        }

        private void WireSkipButton()
        {
            if (skipButton == null) return;

            // Avoid duplicating a persistent Editor-wired SkipIntro listener
            bool hasPersistentSkip = false;
            int persistentCount = skipButton.onClick.GetPersistentEventCount();
            for (int i = 0; i < persistentCount; i++)
            {
                if (skipButton.onClick.GetPersistentTarget(i) == this &&
                    skipButton.onClick.GetPersistentMethodName(i) == nameof(SkipIntro))
                {
                    hasPersistentSkip = true;
                    break;
                }
            }

            if (!hasPersistentSkip)
            {
                skipButton.onClick.RemoveListener(SkipIntro);
                skipButton.onClick.AddListener(SkipIntro);
            }
        }

        private static Sprite CreateRadialVignetteSprite()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Proc_IntroTitleVignette",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Deep Digit Duelist slate-teal (#0B1A1E) darkening to near-black edges
            Color centerCol = new Color(11f / 255f, 26f / 255f, 30f / 255f, 0.76f);
            Color edgeCol = new Color(4f / 255f, 10f / 255f, 14f / 255f, 0.98f);

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float dist = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) / 1.15f);
                    float smooth = dist * dist * (3f - 2f * dist);
                    tex.SetPixel(x, y, Color.Lerp(centerCol, edgeCol, smooth));
                }
            }

            tex.Apply(false, false);
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        #endregion

        #region Audio & Input Helpers

        private void ReadSavedAudioPreferences()
        {
            musicEnabled = PlayerPrefs.GetInt(SettingsManager.KeyMusicEnabled, SettingsManager.DefaultMusicEnabled ? 1 : 0) == 1;
            musicSettingsScale = Mathf.Clamp01(PlayerPrefs.GetFloat(SettingsManager.KeyMusicVolume, SettingsManager.DefaultMusicVolume));
            sfxEnabled = PlayerPrefs.GetInt(SettingsManager.KeySfxEnabled, SettingsManager.DefaultSfxEnabled ? 1 : 0) == 1;
            sfxSettingsScale = Mathf.Clamp01(PlayerPrefs.GetFloat(SettingsManager.KeySfxVolume, SettingsManager.DefaultSfxVolume));
        }

        private void EnsureAudioSourcesAndFallbackClips()
        {
            if (bgmSource == null)
            {
                bgmSource = gameObject.AddComponent<AudioSource>();
            }
            bgmSource.playOnAwake = false;
            bgmSource.loop = true;
            bgmSource.spatialBlend = 0f;

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;

            // Load project .ogg assets from Resources/Audio if any Inspector slot was left empty
            if (introBgmClip == null) introBgmClip = Resources.Load<AudioClip>("Audio/Main Menu Music");
            if (heroDrawSfx == null) heroDrawSfx = Resources.Load<AudioClip>("Audio/Sword Clanking 3");
            if (clashSwordSfx == null) clashSwordSfx = Resources.Load<AudioClip>("Audio/Sword Clanking 0_1");
            if (clashImpactSfx == null) clashImpactSfx = Resources.Load<AudioClip>("Audio/Hit");
            if (titleChimeSfx == null) titleChimeSfx = Resources.Load<AudioClip>("Audio/Victory");
            if (titleMetallicAccentSfx == null) titleMetallicAccentSfx = Resources.Load<AudioClip>("Audio/Sword Clanking 9");
            if (skipClickSfx == null) skipClickSfx = Resources.Load<AudioClip>("Audio/Correct-Answer");
        }

        private void SilenceAnyPersistentGameplayBgm()
        {
            if (GameplayBGMController.ActiveInstance != null &&
                GameplayBGMController.ActiveInstance.BgmAudioSource != null &&
                GameplayBGMController.ActiveInstance.BgmAudioSource.isPlaying)
            {
                GameplayBGMController.ActiveInstance.BgmAudioSource.Stop();
            }
        }

        private void StartIntroBgmWithFadeIn()
        {
            if (bgmSource == null || introBgmClip == null || !musicEnabled) return;

            bgmSource.Stop();
            bgmSource.clip = introBgmClip;
            bgmSource.time = 0f;
            bgmSource.volume = 0f;
            bgmSource.Play();

            float targetVol = bgmTargetVolume * musicSettingsScale;
            if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = StartCoroutine(FadeAudioVolumeRoutine(bgmSource, 0f, targetVol, bgmFadeInDuration));
        }

        private void FadeOutBgm(float duration)
        {
            if (bgmSource == null || !bgmSource.isPlaying) return;

            if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = StartCoroutine(FadeAudioVolumeRoutine(bgmSource, bgmSource.volume, 0f, duration));
        }

        private IEnumerator FadeAudioVolumeRoutine(AudioSource src, float fromVol, float toVol, float duration)
        {
            if (src == null) yield break;
            float safeDuration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;
            src.volume = fromVol;

            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / safeDuration);
                src.volume = Mathf.Lerp(fromVol, toVol, t);
                yield return null;
            }

            src.volume = toVol;
            bgmFadeCoroutine = null;
        }

        private void PlaySfx(AudioClip clip, float volumeScale = 1f)
        {
            if (!sfxEnabled || clip == null || sfxSource == null) return;
            float vol = Mathf.Clamp01(sfxTargetVolume * sfxSettingsScale * volumeScale);
            if (vol <= 0.001f) return;
            sfxSource.PlayOneShot(clip, vol);
        }

        private static bool WasSkipKeyPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                if (Keyboard.current.spaceKey.wasPressedThisFrame ||
                    Keyboard.current.escapeKey.wasPressedThisFrame)
                {
                    return true;
                }
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            try
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Escape))
                {
                    return true;
                }
            }
            catch
            {
                // Ignore if legacy input is disabled in Player Settings.
            }
#endif
            return false;
        }

        #endregion

        #region Easing Helpers

        private static float EaseInOutSine(float t)
        {
            return -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;
        }

        private static float EaseInOutCubic(float t)
        {
            return t < 0.5f
                ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }

        private static float EaseOutCubic(float t)
        {
            return 1f - Mathf.Pow(1f - t, 3f);
        }

        private static float EaseInCubic(float t)
        {
            return t * t * t;
        }

        #endregion
    }
}
