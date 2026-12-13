using System;
using System.Collections;
using System.Collections.Generic;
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
    /// Coroutine-based Wargroove-style 2.5D opening cinematic director for DIGIT DUELIST.
    /// Orchestrates 3 narrative scenes + synchronized multi-exchange sword clash before Title Slam & LoadingScene:
    ///   Scene 1 - The Kingdom of Numeria (Narrator voice-over + environmental kingdom pan; no knight focus)
    ///   Scene 2 - The Rival's Challenge  (Rival Knight & Player Knight focused confrontation dialogue + body language)
    ///   Scene 3 - The Duel Begins        (Narrator wide battlefield shot -> sword prep -> multi-hit sword clashing duel)
    ///   Beat 5  - Key Art & Title Slam   (White flash -> key-art map -> DIGIT DUELIST title logo)
    ///   Beat 6  - Fade Out & Transition  (Smooth fade to black -> LoadingScene -> gameplay)
    ///
    /// Supports both Perspective (FOV) and Orthographic (orthographicSize) cameras,
    /// keeps camera angles front-facing to preserve 2.5D depth layering, prevents overlapping
    /// dialogue, and triggers non-repeating preloaded Sword Clanking audio at exact blade-contact frames.
    /// </summary>
    public class IntroCinematicDirector : MonoBehaviour
    {
        public enum DialogueSpeaker
        {
            Narrator,
            RivalKnight,
            PlayerKnight
        }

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

        [Header("Scene 1: The Kingdom of Numeria (Narrator Voice-Over, Environmental View)")]
        [SerializeField] private float openingFadeInDuration = 0.85f;
        [SerializeField] private float scene1Duration = 7.4f;
        [SerializeField] private CameraWaypoint scene1EnvStartWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(-2.4f, 4.6f, -7.6f),
            fieldOfView = 44f,
            orthographicSize = 4.6f
        };
        [SerializeField] private CameraWaypoint scene1EnvEndWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(2.2f, 4.1f, -7.8f),
            fieldOfView = 45f,
            orthographicSize = 4.8f
        };
        [TextArea(2, 4)]
        [SerializeField] private string scene1NarratorDialogue =
            "Long ago, in the Kingdom of Numeria, knights were known not only for their strength but also for their wisdom and intelligence.";
        [SerializeField] private AudioClip scene1NarratorVoiceClip;

        [Header("Scene 2: The Rival's Challenge (Speaker-Focused Confrontation)")]
        [SerializeField] private float sceneTransitionPanDuration = 0.90f;
        [SerializeField] private float scene2RivalDuration = 5.4f;
        [SerializeField] private float scene2PlayerDuration = 5.2f;
        [SerializeField] private CameraWaypoint rivalFocusStartWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(3.55f, -0.58f, -5.8f),
            fieldOfView = 42f,
            orthographicSize = 3.5f
        };
        [SerializeField] private CameraWaypoint rivalFocusCloseWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(3.60f, -0.76f, -5.1f),
            fieldOfView = 39f,
            orthographicSize = 3.2f
        };
        [TextArea(2, 4)]
        [SerializeField] private string scene2RivalDialogue =
            "You dare challenge me? Then prove that your mind is as sharp as your sword!";
        [SerializeField] private AudioClip scene2RivalVoiceClip;

        [SerializeField] private CameraWaypoint playerFocusStartWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(-3.55f, -0.58f, -5.8f),
            fieldOfView = 42f,
            orthographicSize = 3.5f
        };
        [SerializeField] private CameraWaypoint playerFocusCloseWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(-3.60f, -0.76f, -5.1f),
            fieldOfView = 39f,
            orthographicSize = 3.2f
        };
        [TextArea(2, 4)]
        [SerializeField] private string scene2PlayerDialogue =
            "I accept your challenge! I shall prove my worth on this battlefield!";
        [SerializeField] private AudioClip scene2PlayerVoiceClip;

        [Header("Scene 3: The Duel Begins & Synchronized Sword Clashing")]
        [SerializeField] private float scene3NarratorDuration = 10.6f;
        [SerializeField] private CameraWaypoint battlefieldWideStartWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(0f, 0.42f, -8.7f),
            fieldOfView = 48f,
            orthographicSize = 5.2f
        };
        [SerializeField] private CameraWaypoint battlefieldWideEndWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(0f, -0.02f, -8.3f),
            fieldOfView = 48f,
            orthographicSize = 5.0f
        };
        [TextArea(3, 5)]
        [SerializeField] private string scene3NarratorDialogue =
            "The battlefield awaits! Solve each mathematical challenge and choose the correct answer to strike your opponent. With every level, stronger knights await and greater challenges lie ahead. Let the battle begin!";
        [SerializeField] private AudioClip scene3NarratorVoiceClip;

        [Header("Scene 3 Duel Choreography (Multi-Exchange Sword Clashing)")]
        [SerializeField] private float duelPrepDuration = 1.05f;
        [SerializeField] private float clashRunDuration = 1.15f;
        [SerializeField] private float clashWindupDuration = 0.26f;
        [SerializeField] private float clashStrikeDuration = 0.18f;
        [SerializeField] private float clashHeroStartX = -3.9f;
        [SerializeField] private float clashBossStartX = 3.9f;
        [SerializeField] private float clashHeroStrikeX = -0.82f;
        [SerializeField] private float clashBossStrikeX = 0.82f;
        [SerializeField] private float clashDepthZ = 0f;
        [SerializeField] private CameraWaypoint clashWideWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(0f, -0.05f, -7.8f),
            fieldOfView = 47f,
            orthographicSize = 4.8f
        };
        [SerializeField] private CameraWaypoint clashExchangeWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(0f, -0.52f, -6.1f),
            fieldOfView = 43f,
            orthographicSize = 3.8f
        };
        [SerializeField] private CameraWaypoint clashImpactWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(0f, -0.68f, -5.5f),
            fieldOfView = 42f,
            orthographicSize = 3.5f
        };
        [SerializeField] private float clashShakeIntensity = 0.30f;
        [SerializeField] private float clashShakeDuration = 0.38f;
        [Range(0.2f, 1f)]
        [SerializeField] private float whiteFlashPeakAlpha = 1.0f;

        [Header("Legacy Inspector Compatibility (Waypoints & Subtitles)")]
        [HideInInspector] [SerializeField] private CameraWaypoint panStartWaypoint = new CameraWaypoint { fallbackPosition = new Vector3(-2.4f, 4.6f, -7.6f), fieldOfView = 44f, orthographicSize = 4.6f };
        [HideInInspector] [SerializeField] private CameraWaypoint panEndWaypoint = new CameraWaypoint { fallbackPosition = new Vector3(2.2f, 4.1f, -7.8f), fieldOfView = 45f, orthographicSize = 4.8f };
        [HideInInspector] [SerializeField] private CameraWaypoint heroRevealStartWaypoint = new CameraWaypoint { fallbackPosition = new Vector3(-3.55f, -0.58f, -5.8f), fieldOfView = 42f, orthographicSize = 3.5f };
        [HideInInspector] [SerializeField] private CameraWaypoint heroRevealCloseWaypoint = new CameraWaypoint { fallbackPosition = new Vector3(-3.60f, -0.76f, -5.1f), fieldOfView = 39f, orthographicSize = 3.2f };
        [HideInInspector] [SerializeField] private RivalCutBeat[] rivalCuts = new RivalCutBeat[0];
        [HideInInspector] [SerializeField] private float beat1Duration = 7.4f;
        [HideInInspector] [SerializeField] private float beat2Duration = 5.4f;
        [HideInInspector] [SerializeField] private float beat4Duration = 6.5f;
        [HideInInspector] [SerializeField] private bool hideBackgroundRivalsDuringClash = false;

        [Header("Beat 5: Title Slam - DIGIT DUELIST (0:31 - 0:38)")]
        [SerializeField] private float beat5Duration = 7.4f;
        [SerializeField] private float titleKeyArtRevealDelay = 0.48f;
        [SerializeField] private float titleKeyArtStartScale = 1.045f;
        [SerializeField] private float titleSlamDuration = 0.34f;
        [SerializeField] private float titleStartScale = 2.35f;
        [Range(0f, 1f)]
        [SerializeField] private float titleBackdropMaxAlpha = 0.65f;
        [Tooltip("Hides all 3D knight actors and clash sparks during the white flash before revealing the title key art.")]
        [SerializeField] private bool hideActorsOnTitle = true;
        [SerializeField] private bool resetCameraToMapViewOnTitle = true;
        [SerializeField] private CameraWaypoint titleMapWaypoint = new CameraWaypoint
        {
            fallbackPosition = new Vector3(0f, 0f, -8.0f),
            fieldOfView = 48f,
            orthographicSize = 5.0f
        };
        [Tooltip("Plays Victory / chime audio during Beat 5 Title Slam. Disabled by default so Main Menu music continues cleanly.")]
        [SerializeField] private bool playTitleVictoryMusic = false;
        [Tooltip("Stops the intro/main-menu BGM before Beat 5 when Victory music is enabled.")]
        [SerializeField] private bool stopBgmBeforeTitle = false;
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
        [SerializeField] private Image titleKeyArtImage;
        [SerializeField] private RectTransform titleKeyArtRect;
        [SerializeField] private Image titleVignetteOverlayImage;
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
        [SerializeField] private bool showCinematicLetterbox = false;
        [SerializeField] private float letterboxBarHeight = 56f;

        [Header("Audio Sources & Clips")]
        [SerializeField] private AudioSource bgmSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource dialogueVoiceSource;
        [SerializeField] private AudioSource swordClashSource;
        [SerializeField] private AudioClip introBgmClip;
        [SerializeField] private AudioClip heroDrawSfx;
        [SerializeField] private AudioClip clashSwordSfx;
        [SerializeField] private AudioClip[] swordClashClips = new AudioClip[0];
        [SerializeField] private AudioClip clashImpactSfx;
        [SerializeField] private AudioClip titleChimeSfx;
        [SerializeField] private AudioClip titleMetallicAccentSfx;
        [SerializeField] private AudioClip skipClickSfx;

        [Header("Audio Mix")]
        [Range(0f, 1f)] [SerializeField] private float bgmTargetVolume = 0.64f;
        [Range(0f, 1f)] [SerializeField] private float bgmVoiceDuckScale = 0.58f;
        [Range(0f, 1f)] [SerializeField] private float voiceTargetVolume = 0.96f;
        [Range(0f, 1f)] [SerializeField] private float swordClashVolumeScale = 0.95f;
        [Range(0f, 1f)] [SerializeField] private float sfxTargetVolume = 0.88f;
        [SerializeField] private float bgmFadeInDuration = 1.6f;

        // Runtime state
        private Coroutine mainSequenceCoroutine;
        private Coroutine cameraMoveCoroutine;
        private Coroutine subtitleCoroutine;
        private Coroutine shakeCoroutine;
        private Coroutine bgmFadeCoroutine;

        private readonly List<int> swordClashBag = new List<int>(8);
        private int lastSwordClashIdx = -1;

        private Vector3 currentCameraBasePos;
        private Vector3 currentShakeOffset;
        private Quaternion currentCameraBaseRot = Quaternion.identity;

        private bool isTransitioningToNextScene = false;
        private bool musicEnabled = true;
        private float musicSettingsScale = 1f;
        private bool sfxEnabled = true;
        private float sfxSettingsScale = 1f;
        private bool reusingPersistentMainMenuBgm = false;
        private Sprite cachedVignetteSprite;
        private Sprite cachedRuntimeKeyArtSprite;
        private GameObject activeClashSparksGo;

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
            AlignLegacyFloatingSetupIfPresent();
            ApplyDigitDuelistThemePolish();
            WireSkipButton();
            InitializeUIState();
        }

        private void AlignLegacyFloatingSetupIfPresent()
        {
            GameObject backdrop = GameObject.Find("Layer0_SkyBackdrop");
            if (backdrop != null && Mathf.Abs(backdrop.transform.localScale.y - 33.6f) < 0.25f)
            {
                // Align Plains_1 grass horizon (v ~ 0.175) directly beneath Z=0 feet (Y = -2.28 -> projected Y = -7.41 at Z = +18)
                backdrop.transform.position = new Vector3(0f, 1.73f, 18f);
                backdrop.transform.localScale = new Vector3(50f, 28.125f, 1f);
            }

            if (GameObject.Find("WP_Scene1_EnvStart") == null)
            {
                clashHeroStartX = -3.9f;
                clashBossStartX = 3.9f;
                clashHeroStrikeX = -0.82f;
                clashBossStrikeX = 0.82f;
                clashRunDuration = 1.15f;
                clashWideWaypoint = new CameraWaypoint { fallbackPosition = new Vector3(0f, -0.05f, -7.8f), fieldOfView = 47f, orthographicSize = 4.8f };
                clashImpactWaypoint = new CameraWaypoint { fallbackPosition = new Vector3(0f, -0.68f, -5.5f), fieldOfView = 42f, orthographicSize = 3.5f };
            }

            if (heroKnight != null) heroKnight.SetGroundShadowEnabled(true);
            if (bossRivalKnight != null) bossRivalKnight.SetGroundShadowEnabled(true);

            // Position flanking background ranks wide along Z = +1.9 so they frame the wide battlefield shot
            // without ever crowding the Hero vs Rival confrontation or close-up sword duel!
            if (rivalCuts != null)
            {
                for (int i = 0; i < rivalCuts.Length; i++)
                {
                    RivalCutBeat cut = rivalCuts[i];
                    if (cut == null || cut.actor == null) continue;
                    if (cut.actor == heroKnight || cut.actor == bossRivalKnight) continue;

                    cut.actor.SetGroundShadowEnabled(true);
                    if (cut.actor.transform.position.z > 0.5f)
                    {
                        cut.actor.SetGroundY(-2.76f);
                        float curX = cut.actor.transform.position.x;
                        if (Mathf.Abs(curX) < 3.0f)
                        {
                            float flankX = curX <= 0f ? -5.6f : 5.6f;
                            cut.actor.SetPositionOn25DPlane(flankX, curX <= 0f, cut.actor.transform.position.z);
                        }
                    }
                }
            }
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

            if (cachedRuntimeKeyArtSprite != null)
            {
                Destroy(cachedRuntimeKeyArtSprite);
                cachedRuntimeKeyArtSprite = null;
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

            // Stop any running voice or sword-clank channel cleanly alongside coroutines
            if (dialogueVoiceSource != null && dialogueVoiceSource.isPlaying)
            {
                dialogueVoiceSource.Stop();
            }
            if (swordClashSource != null && swordClashSource.isPlaying)
            {
                swordClashSource.Stop();
            }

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
            if (heroKnight != null)
            {
                heroKnight.gameObject.SetActive(true);
                heroKnight.PlayIdle();
            }
            if (bossRivalKnight != null)
            {
                bossRivalKnight.gameObject.SetActive(true);
                bossRivalKnight.PlayIdle();
            }
            if (rivalCuts != null)
            {
                for (int i = 0; i < rivalCuts.Length; i++)
                {
                    if (rivalCuts[i] != null && rivalCuts[i].actor != null)
                    {
                        rivalCuts[i].actor.gameObject.SetActive(true);
                        rivalCuts[i].actor.PlayIdle();
                    }
                }
            }

            // Animate subtle Wargroove-style letterbox bars in
            if (showCinematicLetterbox)
            {
                StartCoroutine(AnimateLetterboxBars(0f, letterboxBarHeight, 0.75f));
            }

            // Scene 1: The Kingdom of Numeria (Narrator voice-over + environmental kingdom pan; zero knight focus)
            yield return StartCoroutine(Scene1_KingdomOfNumeria());

            // Scene 2: The Rival's Challenge (Speaker-focused confrontation between Rival Knight & Player Knight)
            yield return StartCoroutine(Scene2_RivalsChallenge());

            // Scene 3: The Duel Begins (Narrator wide battlefield shot -> sword prep -> multi-exchange sword clash)
            yield return StartCoroutine(Scene3_TheDuelBeginsAndClash());

            // Finale: Title Slam over duel key art ("DIGIT DUELIST") -> Smooth fade out to LoadingScene -> Gameplay
            yield return StartCoroutine(Beat5_TitleSlam());
            yield return StartCoroutine(Beat6_FadeOutAndTransition());
        }

        /// <summary>
        /// Scene 1: Establishes the Kingdom of Numeria through a smooth high environmental pan across
        /// the sky and pine forest horizon while the Narrator speaks as an off-screen voice-over.
        /// Camera never focuses directly on any knight during narration.
        /// </summary>
        private IEnumerator Scene1_KingdomOfNumeria()
        {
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

            SnapCameraToWaypoint(scene1EnvStartWaypoint);
            StartIntroBgmWithFadeIn();

            float dialogueHold = GetDialogueDuration(scene1Duration, scene1NarratorVoiceClip);
            StartCameraTransition(scene1EnvStartWaypoint, scene1EnvEndWaypoint, dialogueHold, EaseInOutSine);
            StartCoroutine(FadeCanvasGroup(blackFadeGroup, 1f, 0f, openingFadeInDuration));

            yield return new WaitForSeconds(0.55f);
            yield return StartCoroutine(PlayDialogueSegment(
                DialogueSpeaker.Narrator,
                scene1NarratorDialogue,
                scene1NarratorVoiceClip,
                Mathf.Max(3.0f, dialogueHold - 0.85f)));

            yield return new WaitForSeconds(0.25f);
        }

        /// <summary>
        /// Scene 2: Smoothly transitions camera to focus directly on the Rival Knight while speaking
        /// with confident body language, then pans across the battlefield to the Player Knight's
        /// determined response without any black screen or sudden jump cuts.
        /// </summary>
        private IEnumerator Scene2_RivalsChallenge()
        {
            HideSubtitleImmediate();

            // 1. Glide smoothly from the kingdom vista straight onto the Rival Knight (confident stance)
            CameraWaypoint fromScene1 = CaptureCurrentCameraWaypoint();
            yield return StartCoroutine(MoveCameraRoutine(fromScene1, rivalFocusStartWaypoint, sceneTransitionPanDuration, EaseInOutCubic));

            // 2. Rival Knight speaks while camera stays strictly on the Rival Knight
            float rivalSpeakDur = GetDialogueDuration(scene2RivalDuration, scene2RivalVoiceClip);
            StartCameraTransition(rivalFocusStartWaypoint, rivalFocusCloseWaypoint, rivalSpeakDur, EaseInOutSine);
            if (bossRivalKnight != null)
            {
                bossRivalKnight.SetFacing(false);
                bossRivalKnight.PlayDialogueChallenge(rivalSpeakDur);
            }

            yield return StartCoroutine(PlayDialogueSegment(
                DialogueSpeaker.RivalKnight,
                scene2RivalDialogue,
                scene2RivalVoiceClip,
                rivalSpeakDur));

            if (bossRivalKnight != null)
            {
                bossRivalKnight.PlayIdle();
            }

            // 3. Smooth confrontation pan across the arena to the Player Knight
            HideSubtitleImmediate();
            CameraWaypoint fromRival = CaptureCurrentCameraWaypoint();
            yield return StartCoroutine(MoveCameraRoutine(fromRival, playerFocusStartWaypoint, sceneTransitionPanDuration, EaseInOutCubic));

            // 4. Player Knight responds while camera stays strictly on the Player Knight
            float playerSpeakDur = GetDialogueDuration(scene2PlayerDuration, scene2PlayerVoiceClip);
            StartCameraTransition(playerFocusStartWaypoint, playerFocusCloseWaypoint, playerSpeakDur, EaseInOutSine);
            if (heroKnight != null)
            {
                heroKnight.SetFacing(true);
                heroKnight.PlayDialogueDetermined(playerSpeakDur);
            }

            yield return StartCoroutine(PlayDialogueSegment(
                DialogueSpeaker.PlayerKnight,
                scene2PlayerDialogue,
                scene2PlayerVoiceClip,
                playerSpeakDur));

            if (heroKnight != null)
            {
                heroKnight.PlayIdle();
            }
        }

        /// <summary>
        /// Scene 3: Pulls out to a wide centered battlefield shot while the Narrator introduces the duel
        /// (never targeting either knight directly), transitions immediately into synchronized weapon
        /// draws and a multi-exchange sword-clashing duel with exact collision-frame audio and sparks.
        /// </summary>
        private IEnumerator Scene3_TheDuelBeginsAndClash()
        {
            HideSubtitleImmediate();

            // 1. Smooth pull-back to wide environmental battlefield shot centered between both fighters
            CameraWaypoint fromPlayer = CaptureCurrentCameraWaypoint();
            yield return StartCoroutine(MoveCameraRoutine(fromPlayer, battlefieldWideStartWaypoint, sceneTransitionPanDuration, EaseInOutCubic));

            float narratorDur = GetDialogueDuration(scene3NarratorDuration, scene3NarratorVoiceClip);
            StartCameraTransition(battlefieldWideStartWaypoint, battlefieldWideEndWaypoint, narratorDur, EaseInOutSine);

            yield return StartCoroutine(PlayDialogueSegment(
                DialogueSpeaker.Narrator,
                scene3NarratorDialogue,
                scene3NarratorVoiceClip,
                narratorDur));

            // 2. Immediately after "Let the battle begin!", transition into weapon preparation & duel
            HideSubtitleImmediate();

            CameraWaypoint fromWide = CaptureCurrentCameraWaypoint();
            float prepMoveTime = Mathf.Max(0.45f, duelPrepDuration * 0.6f);
            StartCameraTransition(fromWide, clashWideWaypoint, prepMoveTime, EaseInOutCubic);

            // Both knights raise and prepare their weapons together before charging into the clash
            if (heroKnight != null)
            {
                heroKnight.SetPositionOn25DPlane(clashHeroStartX, faceRight: true, overrideZ: clashDepthZ);
                heroKnight.PlayReadyDraw(duelPrepDuration);
            }
            if (bossRivalKnight != null)
            {
                bossRivalKnight.SetPositionOn25DPlane(clashBossStartX, faceRight: false, overrideZ: clashDepthZ);
                bossRivalKnight.PlayReadyDraw(duelPrepDuration);
            }

            yield return new WaitForSeconds(duelPrepDuration);

            // 3. Advance together along X-axis while pushing camera into dynamic duel framing
            StartCameraTransition(clashWideWaypoint, clashExchangeWaypoint, clashRunDuration, EaseInOutCubic);

            Coroutine heroRun = heroKnight != null ? StartCoroutine(heroKnight.MoveAlongXCoroutine(-1.12f, clashRunDuration)) : null;
            Coroutine bossRun = bossRivalKnight != null ? StartCoroutine(bossRivalKnight.MoveAlongXCoroutine(1.12f, clashRunDuration)) : null;
            if (heroRun != null) yield return heroRun;
            if (bossRun != null) yield return bossRun;

            // --- Exchange 1: Player Knight overhead cleave -> Rival Knight blocks & recoils ---
            yield return StartCoroutine(RunAttackVsBlockExchange(
                attacker: heroKnight,
                defender: bossRivalKnight,
                attackerStrikeX: -0.78f,
                attackerRecoverX: -1.16f,
                defenderBraceX: 0.98f,
                defenderRecoilX: 1.26f,
                windupTime: 0.22f,
                strikeTime: 0.16f,
                holdTime: 0.14f,
                recoverTime: 0.28f,
                bladeTiltDeg: 14f,
                shakeStrength: 0.15f));

            // --- Exchange 2: Rival Knight fierce counter-cleave -> Player Knight shield/blade blocks & steps back ---
            yield return StartCoroutine(RunAttackVsBlockExchange(
                attacker: bossRivalKnight,
                defender: heroKnight,
                attackerStrikeX: 0.78f,
                attackerRecoverX: 1.34f,
                defenderBraceX: -0.96f,
                defenderRecoilX: -1.34f,
                windupTime: 0.24f,
                strikeTime: 0.16f,
                holdTime: 0.15f,
                recoverTime: 0.28f,
                bladeTiltDeg: -15f,
                shakeStrength: 0.18f));

            // --- Exchange 3: Crisp footwork surge & rapid cross-parry -> Climactic final clash! ---
            Coroutine heroStepIn = heroKnight != null ? StartCoroutine(heroKnight.StepFootworkXCoroutine(-1.05f, 0.22f)) : null;
            Coroutine bossStepIn = bossRivalKnight != null ? StartCoroutine(bossRivalKnight.StepFootworkXCoroutine(1.05f, 0.22f)) : null;
            if (heroStepIn != null) yield return heroStepIn;
            if (bossStepIn != null) yield return bossStepIn;

            yield return StartCoroutine(RunAttackVsBlockExchange(
                attacker: heroKnight,
                defender: bossRivalKnight,
                attackerStrikeX: -0.82f,
                attackerRecoverX: -1.48f,
                defenderBraceX: 0.94f,
                defenderRecoilX: 1.48f,
                windupTime: 0.18f,
                strikeTime: 0.15f,
                holdTime: 0.10f,
                recoverTime: 0.26f,
                bladeTiltDeg: -10f,
                shakeStrength: 0.16f));

            // Final Simultaneous Clash Surge!
            StartCameraTransition(clashExchangeWaypoint, clashImpactWaypoint, clashWindupDuration + clashStrikeDuration + 0.18f, EaseInCubic);

            bool finalImpactFired = false;
            Action onFinalClashImpact = () =>
            {
                if (finalImpactFired) return;
                finalImpactFired = true;
                HandleClashImpactEffects();
            };

            Coroutine heroFinalStrike = heroKnight != null
                ? StartCoroutine(heroKnight.ClashStrikeCoroutine(clashHeroStrikeX, clashWindupDuration, clashStrikeDuration, onFinalClashImpact))
                : null;
            Coroutine bossFinalStrike = bossRivalKnight != null
                ? StartCoroutine(bossRivalKnight.ClashStrikeCoroutine(clashBossStrikeX, clashWindupDuration, clashStrikeDuration, heroKnight == null ? onFinalClashImpact : null))
                : null;

            if (heroFinalStrike != null) yield return heroFinalStrike;
            if (bossFinalStrike != null) yield return bossFinalStrike;

            if (!finalImpactFired)
            {
                onFinalClashImpact();
            }

            // Hold trembling locked blades & sparks briefly, then swell into clean white flash for Title Reveal
            yield return new WaitForSeconds(0.62f);

            float flashRamp = 0.55f;
            float targetFlashAlpha = (hideActorsOnTitle || resetCameraToMapViewOnTitle) ? 1f : whiteFlashPeakAlpha;
            if (playTitleVictoryMusic && stopBgmBeforeTitle)
            {
                FadeOutBgm(flashRamp);
            }

            yield return StartCoroutine(FadeCanvasGroup(whiteFlashGroup, whiteFlashGroup != null ? whiteFlashGroup.alpha : 0f, targetFlashAlpha, flashRamp));
            yield return new WaitForSeconds(0.12f);
        }

        private IEnumerator RunAttackVsBlockExchange(
            CinematicKnightActor attacker,
            CinematicKnightActor defender,
            float attackerStrikeX,
            float attackerRecoverX,
            float defenderBraceX,
            float defenderRecoilX,
            float windupTime,
            float strikeTime,
            float holdTime,
            float recoverTime,
            float bladeTiltDeg,
            float shakeStrength)
        {
            // Synchronize block engagement duration to exact strike contact time (windup + ~88% of cleave)
            float exactEngageTime = windupTime + strikeTime * 0.88f;
            bool contactTriggered = false;

            Action onBladeContact = () =>
            {
                if (contactTriggered) return;
                contactTriggered = true;

                // Trigger non-repeating Sword Clanking audio AT THE EXACT CONTACT FRAME + spark burst at crossed blades!
                PlayNextSwordClashClip(1.0f);
                TriggerCameraShake(shakeStrength, 0.16f);

                Vector3 clashPos = GetExactBladeContactPoint(attacker, defender);
                SpawnClashSparks(clashPos);
            };

            Coroutine atkCo = attacker != null
                ? StartCoroutine(attacker.DuelExchangeStrikeCoroutine(
                    attackerStrikeX,
                    attackerRecoverX,
                    windupTime,
                    strikeTime,
                    holdTime,
                    recoverTime,
                    bladeTiltDeg,
                    onBladeContact))
                : null;

            Coroutine defCo = defender != null
                ? StartCoroutine(defender.DuelExchangeBlockCoroutine(
                    defenderBraceX,
                    defenderRecoilX,
                    exactEngageTime,
                    holdTime,
                    recoverTime,
                    attacker == null ? onBladeContact : null))
                : null;

            if (atkCo != null) yield return atkCo;
            if (defCo != null) yield return defCo;
        }

        private Vector3 GetExactBladeContactPoint(CinematicKnightActor a, CinematicKnightActor b)
        {
            if (a != null && b != null)
            {
                Vector3 mid = (a.GetWeaponClashWorldPoint() + b.GetWeaponClashWorldPoint()) * 0.5f;
                mid.z = clashDepthZ - 0.35f;
                return mid;
            }
            if (a != null) return a.GetWeaponClashWorldPoint() + new Vector3(0f, 0f, -0.35f);
            if (b != null) return b.GetWeaponClashWorldPoint() + new Vector3(0f, 0f, -0.35f);
            return new Vector3((clashHeroStrikeX + clashBossStrikeX) * 0.5f, StageBackgroundManager.BattleGroundY + 1.25f, clashDepthZ - 0.35f);
        }

        private void HandleClashImpactEffects()
        {
            // 1. Exact collision-frame Sword Clanking audio + heavy impact punch SFX
            PlayNextSwordClashClip(1.05f);
            PlaySfx(clashImpactSfx, 0.72f);

            // 2. Punchy 2.5D X/Y camera shake (Z = 0)
            TriggerCameraShake(clashShakeIntensity, clashShakeDuration);

            // 3. Initial sharp white impact flash pop
            StartCoroutine(ClashImpactFlashPopRoutine());

            // 4. Spawn metallic spark burst right where the blades visually lock
            SpawnClashSparks(GetExactBladeContactPoint(heroKnight, bossRivalKnight));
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
        /// Beat 5 (0:31 - 0:38): Under the white flash peak, hides 3D knights, dissolves the white light
        /// to reveal the illustrated duel key-art map, and slams the DIGIT DUELIST title logo while
        /// Main Menu music continues cleanly.
        /// </summary>
        private IEnumerator Beat5_TitleSlam()
        {
            // Stop intro BGM only if separate Victory music is explicitly enabled for Beat 5
            if (playTitleVictoryMusic && stopBgmBeforeTitle)
            {
                StopBgmImmediate();
            }

            // Under full white flash, hide all 3D knights & sparks so only the illustrated key-art backdrop shows
            if (hideActorsOnTitle || resetCameraToMapViewOnTitle)
            {
                if (whiteFlashGroup != null)
                {
                    whiteFlashGroup.alpha = 1f;
                }

                if (hideActorsOnTitle)
                {
                    HideAllActorsAndSparks();
                }

                if (resetCameraToMapViewOnTitle)
                {
                    SnapCameraToWaypoint(titleMapWaypoint);
                }
            }

            // Show the key-art backdrop container at full alpha (subtle vignette overlay uses titleBackdropMaxAlpha)
            if (titleBackdropGroup != null)
            {
                titleBackdropGroup.alpha = 1f;
            }
            if (titleKeyArtRect != null)
            {
                titleKeyArtRect.localScale = Vector3.one * titleKeyArtStartScale;
            }
            if (titleVignetteOverlayImage != null)
            {
                Color c = titleVignetteOverlayImage.color;
                c.a = titleBackdropMaxAlpha;
                titleVignetteOverlayImage.color = c;
            }

            // Prepare Title Slam Group off-scale while hidden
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

            // Hold white flash peak briefly, then dissolve light so the key-art map appears clearly first!
            yield return new WaitForSeconds(0.10f);
            float flashClearDuration = 0.50f;
            Coroutine flashClear = StartCoroutine(FadeCanvasGroup(whiteFlashGroup, whiteFlashGroup != null ? whiteFlashGroup.alpha : 0f, 0f, flashClearDuration));

            float revealDelay = Mathf.Max(0.25f, titleKeyArtRevealDelay);
            float elapsedReveal = 0f;
            while (elapsedReveal < revealDelay)
            {
                elapsedReveal += Time.deltaTime;
                UpdateTitleKeyArtZoom(elapsedReveal);
                yield return null;
            }

            // Wait for flash clear if needed, then trigger Title Slam over the artwork
            if (flashClear != null) yield return flashClear;

            if (playTitleVictoryMusic)
            {
                PlaySfx(titleChimeSfx, 1.0f);
                if (!stopBgmBeforeTitle)
                {
                    PlaySfx(titleMetallicAccentSfx, 0.45f);
                }
            }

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
                UpdateTitleKeyArtZoom(elapsedReveal + elapsed);
                yield return null;
            }

            // Impact settle punch!
            if (titleSlamGroup != null) titleSlamGroup.alpha = 1f;
            TriggerCameraShake(titleSlamShakeIntensity, titleSlamShakeDuration);

            // Crisp elastic settle bounce (0.93 -> 1.04 -> 1.00)
            float settleTime = 0.24f;
            float elapsedSettle = 0f;
            while (elapsedSettle < settleTime)
            {
                elapsedSettle += Time.deltaTime;
                float t = Mathf.Clamp01(elapsedSettle / settleTime);
                float scale = t < 0.5f
                    ? Mathf.Lerp(0.93f, 1.04f, t * 2f)
                    : Mathf.Lerp(1.04f, 1.0f, (t - 0.5f) * 2f);
                if (titleSlamRect != null) titleSlamRect.localScale = Vector3.one * scale;
                UpdateTitleKeyArtZoom(elapsedReveal + slamTime + elapsedSettle);
                yield return null;
            }

            if (titleSlamRect != null) titleSlamRect.localScale = Vector3.one;

            // Fade in crisp tagline beneath the logo
            if (titleTaglineGroup != null)
            {
                StartCoroutine(FadeCanvasGroup(titleTaglineGroup, 0f, 1f, 0.65f));
            }

            // Gentle heroic breathing scale pulse while holding the title card & easing key art zoom
            float usedBeat5 = 0.10f + Mathf.Max(flashClearDuration, revealDelay) + slamTime + settleTime;
            float holdTime = Mathf.Max(1.0f, beat5Duration - usedBeat5);
            elapsed = 0f;
            while (elapsed < holdTime)
            {
                elapsed += Time.deltaTime;
                if (titleSlamRect != null)
                {
                    float pulse = 1f + Mathf.Sin(elapsed * 1.9f) * 0.014f;
                    titleSlamRect.localScale = Vector3.one * pulse;
                }
                UpdateTitleKeyArtZoom(usedBeat5 + elapsed);
                yield return null;
            }
        }

        private void UpdateTitleKeyArtZoom(float elapsedBeat5)
        {
            if (titleKeyArtRect == null) return;
            float t = Mathf.Clamp01(elapsedBeat5 / Mathf.Max(1f, beat5Duration));
            float smooth = EaseOutCubic(t);
            float scale = Mathf.Lerp(titleKeyArtStartScale, 1.0f, smooth);
            titleKeyArtRect.localScale = Vector3.one * scale;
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

        #region Subtitles, Speaker Dialogue & Clash Sparks VFX

        private float GetDialogueDuration(float baseTextReadDuration, AudioClip voiceClip)
        {
            if (voiceClip != null && voiceClip.length > 0.2f)
            {
                return Mathf.Max(baseTextReadDuration, voiceClip.length + 0.55f);
            }
            return baseTextReadDuration;
        }

        private IEnumerator PlayDialogueSegment(DialogueSpeaker speaker, string rawLine, AudioClip voiceClip, float totalSegmentDuration)
        {
            // Prevent any overlapping dialogue or subtitle fade race
            if (subtitleCoroutine != null)
            {
                StopCoroutine(subtitleCoroutine);
                subtitleCoroutine = null;
            }
            if (dialogueVoiceSource != null && dialogueVoiceSource.isPlaying)
            {
                dialogueVoiceSource.Stop();
            }

            string speakerPrefix;
            string formattedText;
            switch (speaker)
            {
                case DialogueSpeaker.RivalKnight:
                    speakerPrefix = "<color=#FF9A52><b>RIVAL KNIGHT:</b></color> ";
                    formattedText = $"{speakerPrefix}\"{rawLine}\"";
                    break;
                case DialogueSpeaker.PlayerKnight:
                    speakerPrefix = "<color=#7BE3FF><b>PLAYER KNIGHT:</b></color> ";
                    formattedText = $"{speakerPrefix}\"{rawLine}\"";
                    break;
                default:
                    speakerPrefix = string.Empty;
                    formattedText = rawLine;
                    break;
            }

            float fadeTime = Mathf.Min(0.35f, subtitleFadeDuration);
            float safeTotal = Mathf.Max(fadeTime * 2f + 0.6f, totalSegmentDuration);

            if (subtitleText != null)
            {
                subtitleText.text = formattedText;
            }

            // Play assigned voice-over clip under speaker channel & gently duck BGM only while voice speaks
            bool hasVoiceAudio = sfxEnabled && voiceClip != null && dialogueVoiceSource != null;
            if (hasVoiceAudio)
            {
                if (voiceClip.loadState != AudioDataLoadState.Loaded) voiceClip.LoadAudioData();
                dialogueVoiceSource.clip = voiceClip;
                dialogueVoiceSource.volume = Mathf.Clamp01(voiceTargetVolume * sfxSettingsScale);
                dialogueVoiceSource.Play();
                DuckBgmForVoice(duck: true, 0.22f);
            }

            yield return StartCoroutine(FadeCanvasGroup(subtitleCanvasGroup, subtitleCanvasGroup != null ? subtitleCanvasGroup.alpha : 0f, 1f, fadeTime));

            float holdTime = Mathf.Max(0.4f, safeTotal - fadeTime * 2f);
            float elapsed = 0f;
            while (elapsed < holdTime || (hasVoiceAudio && dialogueVoiceSource.isPlaying))
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            if (hasVoiceAudio)
            {
                DuckBgmForVoice(duck: false, 0.35f);
            }

            yield return StartCoroutine(FadeCanvasGroup(subtitleCanvasGroup, subtitleCanvasGroup != null ? subtitleCanvasGroup.alpha : 0f, 0f, fadeTime));
        }

        private void HideSubtitleImmediate()
        {
            if (subtitleCoroutine != null)
            {
                StopCoroutine(subtitleCoroutine);
                subtitleCoroutine = null;
            }
            if (dialogueVoiceSource != null && dialogueVoiceSource.isPlaying)
            {
                dialogueVoiceSource.Stop();
                DuckBgmForVoice(duck: false, 0.25f);
            }
            if (subtitleCanvasGroup != null)
            {
                subtitleCanvasGroup.alpha = 0f;
            }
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

        private void HideAllActorsAndSparks()
        {
            if (heroKnight != null) heroKnight.gameObject.SetActive(false);
            if (bossRivalKnight != null) bossRivalKnight.gameObject.SetActive(false);
            if (rivalCuts != null)
            {
                for (int i = 0; i < rivalCuts.Length; i++)
                {
                    if (rivalCuts[i] != null && rivalCuts[i].actor != null)
                    {
                        rivalCuts[i].actor.gameObject.SetActive(false);
                    }
                }
            }

            if (activeClashSparksGo != null)
            {
                Destroy(activeClashSparksGo);
                activeClashSparksGo = null;
            }
        }

        private void SpawnClashSparks(Vector3 worldPos)
        {
            GameObject sparkGo = new GameObject("ClashSparksVFX");
            activeClashSparksGo = sparkGo;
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
                subtitlePlaqueImage.color = new Color(1f, 1f, 1f, 0.94f);
            }

            // Ensure Scene 3's full 3-line narration wraps and auto-sizes cleanly without clipping inside existing plaque
            if (subtitleCanvasGroup != null)
            {
                RectTransform subRt = subtitleCanvasGroup.GetComponent<RectTransform>();
                if (subRt != null && (subRt.sizeDelta.x < 1200f || subRt.sizeDelta.y < 112f))
                {
                    subRt.anchoredPosition = new Vector2(subRt.anchoredPosition.x, 26f);
                    subRt.sizeDelta = new Vector2(1240f, 118f);
                }
            }

            if (subtitleText != null)
            {
                subtitleText.textWrappingMode = TextWrappingModes.Normal;
                subtitleText.enableAutoSizing = true;
                subtitleText.fontSizeMin = 20f;
                subtitleText.fontSizeMax = 28f;
                subtitleText.fontSize = 27f;
            }

            // Build / ensure key-art illustration layer + subtle edge vignette inside TitleBackdrop_Panel
            if (titleBackdropGroup != null)
            {
                EnsureTitleKeyArtAndVignette();
            }

            // Frame TitleSlam_Group slightly above center so it sits cleanly in the sunset valley between both knights
            if (titleSlamRect != null && Mathf.Abs(titleSlamRect.anchoredPosition.y - 24f) < 1f)
            {
                titleSlamRect.anchoredPosition = new Vector2(titleSlamRect.anchoredPosition.x, 52f);
            }

            if (titleTaglineGroup != null && titleTaglineGroup.GetComponent<Shadow>() == null)
            {
                Shadow tagShadow = titleTaglineGroup.gameObject.AddComponent<Shadow>();
                tagShadow.effectColor = new Color(10f / 255f, 5f / 255f, 2f / 255f, 0.92f);
                tagShadow.effectDistance = new Vector2(2f, -2f);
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

        private void EnsureTitleKeyArtAndVignette()
        {
            if (titleBackdropGroup == null) return;

            Transform parent = titleBackdropGroup.transform;

            // Ensure parent panel itself is transparent if it previously held an Image directly
            Image rootImg = titleBackdropGroup.GetComponent<Image>();
            if (rootImg != null)
            {
                rootImg.sprite = null;
                rootImg.color = new Color(4f / 255f, 10f / 255f, 14f / 255f, 1f);
            }

            // 1. Key-art illustration image
            if (titleKeyArtImage == null)
            {
                Transform existingArt = parent.Find("TitleKeyArt_Image");
                if (existingArt != null)
                {
                    titleKeyArtImage = existingArt.GetComponent<Image>();
                    titleKeyArtRect = existingArt.GetComponent<RectTransform>();
                }
            }

            if (titleKeyArtImage == null)
            {
                GameObject artGo = new GameObject("TitleKeyArt_Image", typeof(RectTransform));
                artGo.layer = 5;
                artGo.transform.SetParent(parent, false);
                artGo.transform.SetAsFirstSibling();

                RectTransform rt = artGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                titleKeyArtRect = rt;
                titleKeyArtImage = artGo.AddComponent<Image>();
                titleKeyArtImage.raycastTarget = false;
            }

            if (titleKeyArtRect == null && titleKeyArtImage != null)
            {
                titleKeyArtRect = titleKeyArtImage.GetComponent<RectTransform>();
            }

            Sprite keyArtSprite = titleKeyArtImage.sprite != null ? titleKeyArtImage.sprite : LoadIntroTitleKeyArtSprite();
            if (keyArtSprite != null)
            {
                titleKeyArtImage.sprite = keyArtSprite;
                titleKeyArtImage.color = Color.white;
                titleKeyArtImage.preserveAspect = false;

                AspectRatioFitter fitter = titleKeyArtImage.GetComponent<AspectRatioFitter>()
                    ?? titleKeyArtImage.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = keyArtSprite.rect.height > 0f
                    ? keyArtSprite.rect.width / keyArtSprite.rect.height
                    : 16f / 9f;
            }

            // 2. Subtle radial vignette overlay on top of the key art so the edges stay framed cleanly
            if (titleVignetteOverlayImage == null)
            {
                Transform existingVignette = parent.Find("TitleVignette_Overlay");
                if (existingVignette != null)
                {
                    titleVignetteOverlayImage = existingVignette.GetComponent<Image>();
                }
            }

            if (titleVignetteOverlayImage == null)
            {
                GameObject vigGo = new GameObject("TitleVignette_Overlay", typeof(RectTransform));
                vigGo.layer = 5;
                vigGo.transform.SetParent(parent, false);
                vigGo.transform.SetAsLastSibling();

                RectTransform rt = vigGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                titleVignetteOverlayImage = vigGo.AddComponent<Image>();
                titleVignetteOverlayImage.raycastTarget = false;
            }

            if (titleVignetteOverlayImage.sprite == null)
            {
                cachedVignetteSprite = CreateRadialVignetteSprite();
                titleVignetteOverlayImage.sprite = cachedVignetteSprite;
                titleVignetteOverlayImage.type = Image.Type.Simple;
                titleVignetteOverlayImage.color = new Color(1f, 1f, 1f, titleBackdropMaxAlpha);
            }
        }

        private Sprite LoadIntroTitleKeyArtSprite()
        {
            Sprite spr = Resources.Load<Sprite>("UI/IntroTitle_KeyArt");
            if (spr != null) return spr;

            Texture2D tex = Resources.Load<Texture2D>("UI/IntroTitle_KeyArt");
            if (tex != null)
            {
                cachedRuntimeKeyArtSprite = Sprite.Create(
                    tex,
                    new Rect(0f, 0f, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                return cachedRuntimeKeyArtSprite;
            }

            return null;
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

            // Subtle radial vignette (#0B1A1E -> #040A0E) so the illustrated key art shines vividly while edges frame the title
            Color centerCol = new Color(11f / 255f, 26f / 255f, 30f / 255f, 0.14f);
            Color edgeCol = new Color(4f / 255f, 10f / 255f, 14f / 255f, 0.62f);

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

            if (dialogueVoiceSource == null)
            {
                GameObject voiceGo = new GameObject("Intro_Voice_Source");
                voiceGo.transform.SetParent(transform, false);
                dialogueVoiceSource = voiceGo.AddComponent<AudioSource>();
            }
            dialogueVoiceSource.playOnAwake = false;
            dialogueVoiceSource.loop = false;
            dialogueVoiceSource.spatialBlend = 0f;

            if (swordClashSource == null)
            {
                GameObject clashGo = new GameObject("Intro_SwordClash_Source");
                clashGo.transform.SetParent(transform, false);
                swordClashSource = clashGo.AddComponent<AudioSource>();
            }
            swordClashSource.playOnAwake = false;
            swordClashSource.loop = false;
            swordClashSource.spatialBlend = 0f;

            // Load optional narrator / character voice-over clips if placed in Resources/Audio/Voice/
            if (scene1NarratorVoiceClip == null) scene1NarratorVoiceClip = Resources.Load<AudioClip>("Audio/Voice/Scene1_Narrator");
            if (scene2RivalVoiceClip == null) scene2RivalVoiceClip = Resources.Load<AudioClip>("Audio/Voice/Scene2_RivalKnight");
            if (scene2PlayerVoiceClip == null) scene2PlayerVoiceClip = Resources.Load<AudioClip>("Audio/Voice/Scene2_PlayerKnight");
            if (scene3NarratorVoiceClip == null) scene3NarratorVoiceClip = Resources.Load<AudioClip>("Audio/Voice/Scene3_Narrator");

            // Load full non-repeating Sword Clanking collection and preload audio data for 0ms impact sync
            if (swordClashClips == null || swordClashClips.Length == 0)
            {
                string[] clashNames =
                {
                    "Audio/Sword Clanking 0_1",
                    "Audio/Sword Clanking 2",
                    "Audio/Sword Clanking 3",
                    "Audio/Sword Clanking 5",
                    "Audio/Sword Clanking 6",
                    "Audio/Sword Clanking 7",
                    "Audio/Sword Clanking 8",
                    "Audio/Sword Clanking 9"
                };

                List<AudioClip> loaded = new List<AudioClip>(clashNames.Length);
                for (int i = 0; i < clashNames.Length; i++)
                {
                    AudioClip c = Resources.Load<AudioClip>(clashNames[i]);
                    if (c != null) loaded.Add(c);
                }
                swordClashClips = loaded.ToArray();
            }

            if (swordClashClips != null)
            {
                for (int i = 0; i < swordClashClips.Length; i++)
                {
                    if (swordClashClips[i] != null && swordClashClips[i].loadState != AudioDataLoadState.Loaded)
                    {
                        swordClashClips[i].LoadAudioData();
                    }
                }
            }

            // Load project .ogg assets from Resources/Audio if any Inspector slot was left empty
            if (introBgmClip == null) introBgmClip = Resources.Load<AudioClip>("Audio/Main Menu Music");
            if (heroDrawSfx == null) heroDrawSfx = Resources.Load<AudioClip>("Audio/Sword Clanking 3");
            if (clashSwordSfx == null) clashSwordSfx = Resources.Load<AudioClip>("Audio/Sword Clanking 0_1");
            if (clashImpactSfx == null) clashImpactSfx = Resources.Load<AudioClip>("Audio/Hit");
            if (clashImpactSfx != null && clashImpactSfx.loadState != AudioDataLoadState.Loaded) clashImpactSfx.LoadAudioData();
            if (playTitleVictoryMusic)
            {
                if (titleChimeSfx == null) titleChimeSfx = Resources.Load<AudioClip>("Audio/Victory");
                if (titleMetallicAccentSfx == null) titleMetallicAccentSfx = Resources.Load<AudioClip>("Audio/Sword Clanking 9");
            }
            if (skipClickSfx == null) skipClickSfx = Resources.Load<AudioClip>("Audio/Correct-Answer");
        }

        private void SilenceAnyPersistentGameplayBgm()
        {
            if (GameplayBGMController.ActiveInstance == null) return;

            AudioSource persistentSrc = GameplayBGMController.ActiveInstance.BgmAudioSource;
            if (persistentSrc == null || !persistentSrc.isPlaying) return;

            // Preserve persistent Main Menu music without restarting it if it is already playing cleanly
            if (GameplayBGMController.ActiveInstance.CurrentTrack == GameplayBGMController.BgmTrack.MainMenu &&
                introBgmClip != null && persistentSrc.clip == introBgmClip)
            {
                reusingPersistentMainMenuBgm = true;
                bgmSource = persistentSrc;
                return;
            }

            persistentSrc.Stop();
        }

        private void StartIntroBgmWithFadeIn()
        {
            if (reusingPersistentMainMenuBgm) return;
            if (bgmSource == null || introBgmClip == null || !musicEnabled) return;

            if (bgmSource.isPlaying && bgmSource.clip == introBgmClip)
            {
                return;
            }

            bgmSource.Stop();
            bgmSource.clip = introBgmClip;
            bgmSource.time = 0f;
            bgmSource.volume = 0f;
            bgmSource.Play();

            float targetVol = bgmTargetVolume * musicSettingsScale;
            if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = StartCoroutine(FadeAudioVolumeRoutine(bgmSource, 0f, targetVol, bgmFadeInDuration));
        }

        private void DuckBgmForVoice(bool duck, float duration)
        {
            if (bgmSource == null || !bgmSource.isPlaying || !musicEnabled) return;

            float baseVol = bgmTargetVolume * musicSettingsScale;
            float targetVol = duck ? baseVol * bgmVoiceDuckScale : baseVol;
            if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = StartCoroutine(FadeAudioVolumeRoutine(bgmSource, bgmSource.volume, targetVol, duration));
        }

        private void PlayNextSwordClashClip(float volumeMultiplier = 1f)
        {
            if (!sfxEnabled || swordClashSource == null) return;

            AudioClip chosenClip = null;
            if (swordClashClips != null && swordClashClips.Length > 0)
            {
                if (swordClashBag.Count == 0)
                {
                    for (int i = 0; i < swordClashClips.Length; i++)
                    {
                        if (swordClashClips[i] != null) swordClashBag.Add(i);
                    }
                    // Shuffle Fisher-Yates for varied non-repeating sword clashes
                    for (int i = swordClashBag.Count - 1; i > 0; i--)
                    {
                        int swapIdx = UnityEngine.Random.Range(0, i + 1);
                        int tmp = swordClashBag[i];
                        swordClashBag[i] = swordClashBag[swapIdx];
                        swordClashBag[swapIdx] = tmp;
                    }
                }

                if (swordClashBag.Count > 0)
                {
                    int picked = swordClashBag[0];
                    swordClashBag.RemoveAt(0);
                    if (swordClashClips.Length > 1 && picked == lastSwordClashIdx)
                    {
                        picked = (picked + 1) % swordClashClips.Length;
                    }
                    lastSwordClashIdx = picked;
                    chosenClip = swordClashClips[picked];
                }
            }

            if (chosenClip == null) chosenClip = clashSwordSfx;
            if (chosenClip == null) return;

            swordClashSource.Stop();
            swordClashSource.clip = chosenClip;
            swordClashSource.pitch = UnityEngine.Random.Range(0.97f, 1.03f);
            swordClashSource.volume = Mathf.Clamp01(sfxTargetVolume * sfxSettingsScale * swordClashVolumeScale * volumeMultiplier);
            swordClashSource.Play();
        }

        private void FadeOutBgm(float duration)
        {
            if (bgmSource == null || !bgmSource.isPlaying) return;

            if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
            bgmFadeCoroutine = StartCoroutine(FadeAudioVolumeRoutine(bgmSource, bgmSource.volume, 0f, duration));
        }

        private void StopBgmImmediate()
        {
            if (bgmFadeCoroutine != null)
            {
                StopCoroutine(bgmFadeCoroutine);
                bgmFadeCoroutine = null;
            }

            if (bgmSource != null)
            {
                if (bgmSource.isPlaying)
                {
                    bgmSource.Stop();
                }
                bgmSource.volume = 0f;
            }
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
