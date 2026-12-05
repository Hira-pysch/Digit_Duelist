using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DigitDuelist
{
    /// <summary>
    /// Controls the dedicated Digit Duelist pixel-art Loading Screen scene.
    /// Displays the full-screen pixel-art key visual, animates the dynamic status dots and
    /// pixel-styled progress bar, enforces a minimum display duration so local loads never
    /// flicker away instantaneously, and asynchronously activates the target scene.
    /// </summary>
    public class LoadingScreenController : MonoBehaviour
    {
        [Header("Scene Loading")]
        [Tooltip("Target scene loaded when LoadingScene starts directly without a queued SceneLoader target.")]
        [SerializeField] private string defaultTargetSceneName = SceneLoader.DefaultTargetSceneName;

        [Tooltip("Minimum time (in unscaled seconds) the loading screen stays visible so transitions feel intentional.")]
        [Range(0.5f, 5.0f)]
        [SerializeField] private float minDisplayDuration = 1.5f;

        [Tooltip("How smoothly the displayed progress bar catches up to actual loading progress.")]
        [SerializeField] private float progressSmoothSpeed = 4.5f;

        [Header("Visual Polish & Fade")]
        [Tooltip("Optional fade-in duration from black when the loading screen opens.")]
        [SerializeField] private float fadeInDuration = 0.25f;

        [Tooltip("Optional fade-out duration to black right before activating the loaded scene.")]
        [SerializeField] private float fadeOutDuration = 0.25f;

        [Header("Dynamic Status & Progress Bar")]
        [Tooltip("Show the animated status text above the pixel progress bar.")]
        [SerializeField] private bool showDynamicStatusText = true;

        [Tooltip("Show the subtle pixel-styled progress bar along the lower grass margin.")]
        [SerializeField] private bool showProgressBar = true;

        [Tooltip("Base text animated with cycling dots (e.g., 'LOADING.', 'LOADING..', 'LOADING...').")]
        [SerializeField] private string statusBaseLabel = "LOADING";

        [Tooltip("Optional secondary phrase appended when desired; kept concise to complement the artwork.")]
        [SerializeField] private bool showPercentageReadout = true;

        [Tooltip("Seconds between each animated dot step (1 -> 2 -> 3 dots).")]
        [SerializeField] private float dotAnimationInterval = 0.35f;

        [Header("UI References (Auto-Wired by LoadingScene)")]
        [SerializeField] private Image backgroundArtImage;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Image progressBarFrameImage;
        [SerializeField] private Image progressBarFillImage;
        [SerializeField] private GameObject progressBarContainer;
        [SerializeField] private CanvasGroup fadeOverlayGroup;

        private float displayedProgress;
        private float dotTimer;
        private int dotCount = 1;
        private bool isLoadingRoutineActive;

        // Cached crisp Point-filtered runtime sprites for the pixel progress bar
        private Sprite cachedBarFrameSprite;
        private Sprite cachedBarFillSprite;

        private void Awake()
        {
            // Ensure unscaled time and active visuals even if entering from a paused gameplay menu.
            Time.timeScale = 1f;
            ApplyPixelProgressBarSprites();
            ApplyInitialVisualState();
        }

        private void Start()
        {
            if (!isLoadingRoutineActive)
            {
                StartCoroutine(LoadTargetSceneRoutine());
            }
        }

        private void OnDestroy()
        {
            if (cachedBarFrameSprite != null)
            {
                if (cachedBarFrameSprite.texture != null) Destroy(cachedBarFrameSprite.texture);
                Destroy(cachedBarFrameSprite);
            }

            if (cachedBarFillSprite != null)
            {
                if (cachedBarFillSprite.texture != null) Destroy(cachedBarFillSprite.texture);
                Destroy(cachedBarFillSprite);
            }
        }

        /// <summary>
        /// Public entry point if you want to trigger a specific scene load manually on an
        /// active LoadingScreenController instance.
        /// </summary>
        public void BeginLoad(string targetSceneName, float? minDurationOverride = null)
        {
            if (isLoadingRoutineActive) return;

            defaultTargetSceneName = string.IsNullOrWhiteSpace(targetSceneName)
                ? SceneLoader.DefaultTargetSceneName
                : targetSceneName;

            if (minDurationOverride.HasValue)
            {
                minDisplayDuration = Mathf.Max(0.1f, minDurationOverride.Value);
            }

            StartCoroutine(LoadTargetSceneRoutine());
        }

        private void ApplyInitialVisualState()
        {
            displayedProgress = 0f;
            dotCount = 1;
            dotTimer = 0f;

            if (progressBarContainer != null)
            {
                progressBarContainer.SetActive(showProgressBar);
            }

            if (statusText != null)
            {
                statusText.gameObject.SetActive(showDynamicStatusText);
                statusText.color = Color.white;
                UpdateStatusLabel(0f);
            }

            if (progressBarFillImage != null)
            {
                progressBarFillImage.type = Image.Type.Filled;
                progressBarFillImage.fillMethod = Image.FillMethod.Horizontal;
                progressBarFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                progressBarFillImage.fillAmount = 0f;
            }

            if (fadeOverlayGroup != null)
            {
                fadeOverlayGroup.alpha = fadeInDuration > 0.01f ? 1f : 0f;
                fadeOverlayGroup.blocksRaycasts = false;
                fadeOverlayGroup.interactable = false;
            }
        }

        private IEnumerator LoadTargetSceneRoutine()
        {
            isLoadingRoutineActive = true;

            string targetScene = SceneLoader.ConsumeTargetScene(defaultTargetSceneName);
            float effectiveMinDuration = SceneLoader.ConsumeMinDisplayDuration(minDisplayDuration);

            // Prevent accidental self-load loop if misconfigured.
            if (string.Equals(targetScene, SceneLoader.LoadingSceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning("[LoadingScreenController] Target scene matched LoadingScene; falling back to SampleScene.");
                targetScene = SceneLoader.DefaultTargetSceneName;
            }

            // Smooth fade-in from black
            if (fadeOverlayGroup != null && fadeInDuration > 0.01f)
            {
                yield return StartCoroutine(FadeOverlayRoutine(1f, 0f, fadeInDuration));
            }

            if (!Application.CanStreamedLevelBeLoaded(targetScene))
            {
                Debug.LogError(
                    $"[LoadingScreenController] Cannot load scene '{targetScene}'. " +
                    "Verify that it is added and enabled in File > Build Profiles / Build Settings.");

                if (statusText != null)
                {
                    statusText.gameObject.SetActive(true);
                    statusText.text = $"SCENE NOT IN BUILD SETTINGS: {targetScene}";
                }

                SceneLoader.NotifyLoadCompleted();
                isLoadingRoutineActive = false;
                yield break;
            }

            AsyncOperation loadOp = SceneManager.LoadSceneAsync(targetScene, LoadSceneMode.Single);
            if (loadOp == null)
            {
                Debug.LogError($"[LoadingScreenController] SceneManager.LoadSceneAsync returned null for '{targetScene}'.");
                SceneLoader.NotifyLoadCompleted();
                isLoadingRoutineActive = false;
                yield break;
            }

            // Hold activation until both real async loading AND minimum display duration finish.
            loadOp.allowSceneActivation = false;

            float elapsed = 0f;

            while (true)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;

                // Unity reports loadOp.progress from 0.0 to 0.9 while allowSceneActivation is false.
                float asyncNormalized = Mathf.Clamp01(loadOp.progress / 0.9f);
                float timeNormalized = effectiveMinDuration > 0.001f
                    ? Mathf.Clamp01(elapsed / effectiveMinDuration)
                    : 1f;

                // Gate visual progress by the slower of real async progress and minimum display time.
                float targetVisualProgress = Mathf.Min(asyncNormalized, timeNormalized);

                displayedProgress = Mathf.MoveTowards(
                    displayedProgress,
                    targetVisualProgress,
                    Mathf.Max(0.45f, progressSmoothSpeed * dt));

                if (progressBarFillImage != null)
                {
                    progressBarFillImage.fillAmount = displayedProgress;
                }

                // Animate cycling dots ("." -> ".." -> "...")
                dotTimer += dt;
                if (dotTimer >= dotAnimationInterval)
                {
                    dotTimer -= dotAnimationInterval;
                    dotCount = (dotCount % 3) + 1;
                }

                UpdateStatusLabel(displayedProgress);

                bool asyncReady = loadOp.progress >= 0.9f;
                bool minTimeReached = elapsed >= effectiveMinDuration;
                bool barFilled = displayedProgress >= 0.995f;

                if (asyncReady && minTimeReached && barFilled)
                {
                    if (progressBarFillImage != null) progressBarFillImage.fillAmount = 1f;
                    UpdateStatusLabel(1f);
                    break;
                }

                yield return null;
            }

            // Smooth fade-out right before activating the target scene
            if (fadeOverlayGroup != null && fadeOutDuration > 0.01f)
            {
                yield return StartCoroutine(FadeOverlayRoutine(0f, 1f, fadeOutDuration));
            }

            SceneLoader.NotifyLoadCompleted();
            loadOp.allowSceneActivation = true;

            while (!loadOp.isDone)
            {
                yield return null;
            }

            isLoadingRoutineActive = false;
        }

        private void UpdateStatusLabel(float normalizedProgress)
        {
            if (statusText == null || !showDynamicStatusText) return;

            string dots = dotCount == 1 ? "." : (dotCount == 2 ? ".." : "...");
            if (showPercentageReadout)
            {
                int percent = Mathf.Clamp(Mathf.RoundToInt(normalizedProgress * 100f), 0, 100);
                statusText.text = $"{statusBaseLabel}{dots}  {percent}%";
            }
            else
            {
                statusText.text = $"{statusBaseLabel}{dots}";
            }
        }

        private IEnumerator FadeOverlayRoutine(float fromAlpha, float toAlpha, float duration)
        {
            if (fadeOverlayGroup == null) yield break;

            float elapsed = 0f;
            fadeOverlayGroup.alpha = fromAlpha;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                fadeOverlayGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, t);
                yield return null;
            }

            fadeOverlayGroup.alpha = toAlpha;
        }

        /// <summary>
        /// Generates crisp Point-filtered pixel-art textures for the progress bar frame and golden fill
        /// so the progress bar harmonizes with the 16-bit pixel art at any screen resolution.
        /// </summary>
        private void ApplyPixelProgressBarSprites()
        {
            if (progressBarFrameImage != null && progressBarFrameImage.sprite == null)
            {
                cachedBarFrameSprite = CreatePixelBorderFrameSprite();
                progressBarFrameImage.sprite = cachedBarFrameSprite;
                progressBarFrameImage.type = Image.Type.Sliced;
                progressBarFrameImage.color = Color.white;
            }

            if (progressBarFillImage != null && progressBarFillImage.sprite == null)
            {
                cachedBarFillSprite = CreatePixelGoldFillSprite();
                progressBarFillImage.sprite = cachedBarFillSprite;
                progressBarFillImage.type = Image.Type.Filled;
                progressBarFillImage.fillMethod = Image.FillMethod.Horizontal;
                progressBarFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                progressBarFillImage.color = Color.white;
            }
        }

        private static Sprite CreatePixelBorderFrameSprite()
        {
            const int size = 12;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Proc_PixelBarFrame",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color outerBorder = new Color(0.11f, 0.06f, 0.04f, 0.96f);  // Deep pixel-art outline brown/black
            Color innerRim = new Color(0.55f, 0.34f, 0.16f, 0.96f);     // Warm wood/bronze rim matching title outline
            Color troughBg = new Color(0.08f, 0.12f, 0.14f, 0.88f);     // Dark recessed trough

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isCornerCut = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);
                    if (isCornerCut)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool isOuterEdge = x == 0 || x == size - 1 || y == 0 || y == size - 1;
                    bool isInnerEdge = x == 1 || x == size - 2 || y == 1 || y == size - 2;

                    if (isOuterEdge)
                        tex.SetPixel(x, y, outerBorder);
                    else if (isInnerEdge)
                        tex.SetPixel(x, y, innerRim);
                    else
                        tex.SetPixel(x, y, troughBg);
                }
            }

            tex.Apply(false, false);
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(3f, 3f, 3f, 3f));
        }

        private static Sprite CreatePixelGoldFillSprite()
        {
            const int w = 4;
            const int h = 8;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Proc_PixelBarFill",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color topHighlight = new Color(1.00f, 0.92f, 0.48f, 1f); // Bright gold top sheen matching DIGIT DUELIST logo
            Color midGold = new Color(0.95f, 0.72f, 0.19f, 1f);      // Rich golden fill
            Color bottomShade = new Color(0.76f, 0.45f, 0.11f, 1f);  // Deep amber shade along bottom

            for (int y = 0; y < h; y++)
            {
                Color rowColor = y >= h - 2 ? topHighlight : (y <= 1 ? bottomShade : midGold);
                for (int x = 0; x < w; x++)
                {
                    tex.SetPixel(x, y, rowColor);
                }
            }

            tex.Apply(false, false);
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, w, h),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                Vector4.zero);
        }
    }
}
