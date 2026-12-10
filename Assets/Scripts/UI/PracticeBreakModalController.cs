using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DigitDuelist
{
    /// <summary>
    /// Modular controller for the straight-centered PRACTICE BREAK summary modal.
    /// Features:
    /// - Single centered VerticalLayoutGroup stack (Subtitle, Tiered Final Score, Progress, Tip, Action Buttons)
    /// - Dynamic Bronze / Silver / Gold score-tier highlight card with metallic gradient, emblem, glow, and shimmer
    /// - Uniform action buttons (TRY AGAIN, MAIN MENU) with HorizontalLayoutGroup centered Icon + Label pairs
    /// - Unscaled-time score count-up, tier-badge pop-in, and ambient glow respecting Calm Transitions
    /// </summary>
    public class PracticeBreakModalController : MonoBehaviour
    {
        public static PracticeBreakModalController Instance { get; private set; }

        public static readonly Vector2 BaseCardSize = new Vector2(580f, 588f);
        private const float TopPlaqueOverflow = 26f;

        [Header("Score Tier Configuration")]
        [Tooltip("Optional ScriptableObject overriding Bronze / Silver / Gold thresholds and visual profiles.")]
        [SerializeField] private ScoreTierConfig scoreTierConfig = null;
        [SerializeField] private int fallbackSilverThreshold = ScoreTierStyler.DefaultSilverThreshold;
        [SerializeField] private int fallbackGoldThreshold = ScoreTierStyler.DefaultGoldThreshold;

        [Header("Animation Settings (Unscaled Time)")]
        [SerializeField] private float scoreCountUpDuration = 0.75f;
        [SerializeField] private float shimmerSweepInterval = 2.6f;

        [Header("Modal & Layout References")]
        [SerializeField] private RectTransform modalCardRect;
        [SerializeField] private CanvasGroup modalCanvasGroup;
        [SerializeField] private RectTransform contentStackRect;

        [Header("Tiered Score Banner References")]
        [SerializeField] private Image scoreBannerBgImage;
        [SerializeField] private Image scoreGlowImage;
        [SerializeField] private RectTransform scoreShimmerRect;
        [SerializeField] private Image scoreShimmerImage;
        [SerializeField] private Image medalIconImage;
        [SerializeField] private TextMeshProUGUI finalScoreLabelText;
        [SerializeField] private TextMeshProUGUI finalScoreValueText;
        [SerializeField] private TextMeshProUGUI finalScoreShadowText;

        [Header("Progress, Tip & Button References")]
        [SerializeField] private TextMeshProUGUI subtitleText;
        [SerializeField] private TextMeshProUGUI progressHeaderText;
        [SerializeField] private TextMeshProUGUI progressValueText;
        [SerializeField] private TextMeshProUGUI tipText;
        [SerializeField] private Button tryAgainButton;
        [SerializeField] private Button mainMenuButton;

        private bool isBuilt;
        private bool isOpening;
        private float currentFitScale = 1f;
        private Vector2 lastViewportSize;
        private ScoreTierVisualProfile activeTierProfile = ScoreTierStyler.DefaultBronzeProfile;
        private Coroutine presentCoroutine;
        private Coroutine ambientGlowCoroutine;

        private static TMP_FontAsset cachedDisplayFont;
        private static bool displayFontChecked;

        public RectTransform ModalCardRect => modalCardRect;
        public ScoreTierConfig TierConfig => scoreTierConfig;

        private static readonly string[] PracticeTips = new string[]
        {
            "Tip: Accuracy beats speed - take your time!",
            "Tip: Build a 3-answer streak for bonus critical damage!",
            "Tip: Every practice duel earns XP to grow stronger!",
            "Tip: Break big numbers into friendly tens to solve faster!"
        };

        private void Awake()
        {
            if (Instance == null) Instance = this;
            EnsureModalBuilt();
        }

        private void OnDisable()
        {
            StopAllAnimations();
        }

        private void Update()
        {
            if (isOpening || modalCardRect == null) return;
            RectTransform rootRt = GetComponent<RectTransform>();
            if (rootRt != null && (rootRt.rect.size - lastViewportSize).sqrMagnitude > 1f)
            {
                FitModalToViewport();
            }
        }

        public static PracticeBreakModalController EnsureInstance(GameObject gameOverPanel)
        {
            if (gameOverPanel == null) return null;

            PracticeBreakModalController ctrl = gameOverPanel.GetComponent<PracticeBreakModalController>();
            if (ctrl == null)
            {
                ctrl = gameOverPanel.AddComponent<PracticeBreakModalController>();
            }

            ctrl.EnsureModalBuilt();
            return ctrl;
        }

        /// <summary>
        /// Populates all straight-centered PRACTICE BREAK stats, applies Bronze/Silver/Gold
        /// score-tier visuals, and launches unscaled count-up & shimmer animations.
        /// </summary>
        public void PresentSummary(int finalScore, int currentLevel, int currentXp, int xpToNextLevel, int consolationXpAwarded)
        {
            EnsureModalBuilt();

            if (!gameObject.activeSelf) gameObject.SetActive(true);
            UIManager.EnsureModalLayerOrder(transform);

            int safeScore = Mathf.Max(0, finalScore);
            int safeLevel = Mathf.Max(1, currentLevel);
            int safeXp = Mathf.Max(0, currentXp);
            int safeNextXp = Mathf.Max(1, xpToNextLevel);
            int safeConsolation = Mathf.Max(0, consolationXpAwarded);

            if (subtitleText != null)
            {
                subtitleText.text = "Great effort! Review your math steps and try again.";
            }

            if (progressHeaderText != null)
            {
                progressHeaderText.text = "PROGRESS";
            }

            if (progressValueText != null)
            {
                string xpSegment = safeConsolation > 0
                    ? $"<color=#7ED6FF>+{safeConsolation} XP</color>  <size=15><color=#E8DFD0>({safeXp}/{safeNextXp})</color></size>"
                    : $"<size=16><color=#E8DFD0>XP: {safeXp}/{safeNextXp}</color></size>";
                progressValueText.text = $"<b>Level {safeLevel}</b>   |   {xpSegment}";
            }

            if (tipText != null)
            {
                tipText.text = PracticeTips[UnityEngine.Random.Range(0, PracticeTips.Length)];
            }

            // Force layout pass before fitting/animating so Horizontal & Vertical layout groups settle immediately
            if (modalCardRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(modalCardRect);
            }
            FitModalToViewport();

            StopAllAnimations();
            presentCoroutine = StartCoroutine(PresentRoutine(safeScore));
        }

        /// <summary>
        /// Refits the modal card responsively inside safe viewport bounds, keeping it centered at (0, 0).
        /// </summary>
        public void FitModalToViewport()
        {
            if (modalCardRect == null) return;
            RectTransform rootRt = GetComponent<RectTransform>();
            if (rootRt == null || rootRt.rect.width <= 1f) return;

            lastViewportSize = rootRt.rect.size;
            currentFitScale = SettingsUIThemeBuilder.FitModalToViewport(
                modalCardRect,
                rootRt,
                BaseCardSize,
                TopPlaqueOverflow,
                14f,
                0.36f);

            SettingsUIThemeBuilder.GetCanvasSafePadding(rootRt, out float safeLeft, out float safeRight, out float safeTop, out float safeBottom);
            modalCardRect.anchoredPosition = new Vector2((safeLeft - safeRight) * 0.5f, (safeBottom - safeTop) * 0.5f);
        }

        #region Hierarchy Construction (Straight-Centered VerticalLayoutGroup)

        public void EnsureModalBuilt()
        {
            if (isBuilt && modalCardRect != null && contentStackRect != null) return;

            // 1. Full-screen dimmed raycast-blocking backdrop
            Image scrim = GetComponent<Image>();
            if (scrim == null) scrim = gameObject.AddComponent<Image>();
            scrim.sprite = null;
            scrim.color = SettingsUIThemeBuilder.PauseBackdropDimmer;
            scrim.raycastTarget = true;

            modalCanvasGroup = GetComponent<CanvasGroup>();
            if (modalCanvasGroup == null) modalCanvasGroup = gameObject.AddComponent<CanvasGroup>();
            modalCanvasGroup.alpha = 1f;
            modalCanvasGroup.blocksRaycasts = true;
            modalCanvasGroup.interactable = true;

            // Locate existing scene buttons BEFORE cleaning legacy containers so references stay intact
            Button existingRetry = FindChildButton("Btn_Retry");
            Button existingMenu = FindChildButton("Btn_GameOverMenu");
            Transform legacyTitle = FindChildRecursive(transform, "TitleText");
            Transform legacySubtitle = FindChildRecursive(transform, "SubtitleText");

            // Hide legacy loose text placeholders that were previously inside BattleReportTray
            HideLegacyLooseElements(existingRetry != null ? existingRetry.transform : null, existingMenu != null ? existingMenu.transform : null, legacyTitle, legacySubtitle);

            // 2. Centered Wooden Modal Frame (580 x 588, Anchor/Pivot 0.5, 0.5, Pos 0, 0)
            Transform oldCard = transform.Find("DefeatModalCard");
            if (oldCard != null)
            {
                // Preserve buttons before rebuilding the card shell cleanly
                if (existingRetry != null && existingRetry.transform.IsChildOf(oldCard)) existingRetry.transform.SetParent(transform, false);
                if (existingMenu != null && existingMenu.transform.IsChildOf(oldCard)) existingMenu.transform.SetParent(transform, false);
                if (legacyTitle != null && legacyTitle.IsChildOf(oldCard)) legacyTitle.SetParent(transform, false);
                if (legacySubtitle != null && legacySubtitle.IsChildOf(oldCard)) legacySubtitle.SetParent(transform, false);
                Destroy(oldCard.gameObject);
            }

            GameObject cardGo = CreateUI("DefeatModalCard", transform);
            modalCardRect = cardGo.GetComponent<RectTransform>();
            modalCardRect.anchorMin = new Vector2(0.5f, 0.5f);
            modalCardRect.anchorMax = new Vector2(0.5f, 0.5f);
            modalCardRect.pivot = new Vector2(0.5f, 0.5f);
            modalCardRect.anchoredPosition = Vector2.zero;
            modalCardRect.sizeDelta = BaseCardSize;

            // Drop shadow behind modal frame
            GameObject shadowGo = CreateUI("ModalShadow", cardGo.transform);
            RectTransform shRt = shadowGo.GetComponent<RectTransform>();
            shRt.anchorMin = Vector2.zero;
            shRt.anchorMax = Vector2.one;
            shRt.offsetMin = new Vector2(-16f, -22f);
            shRt.offsetMax = new Vector2(16f, 10f);
            Image shImg = shadowGo.AddComponent<Image>();
            shImg.sprite = SettingsUIThemeBuilder.SoftShadowSprite;
            shImg.type = Image.Type.Sliced;
            shImg.color = new Color(1f, 1f, 1f, 0.70f);
            shImg.raycastTarget = false;

            Image cardImg = cardGo.AddComponent<Image>();
            cardImg.sprite = SettingsUIThemeBuilder.OuterFrameSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;
            cardImg.raycastTarget = true;

            // Recessed espresso interior (#261409)
            GameObject innerGo = CreateUI("InnerBody", cardGo.transform);
            RectTransform innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(18f, 18f);
            innerRt.offsetMax = new Vector2(-18f, -18f);
            Image innerImg = innerGo.AddComponent<Image>();
            innerImg.sprite = SettingsUIThemeBuilder.RecessedInteriorSprite;
            innerImg.type = Image.Type.Sliced;
            innerImg.color = Color.white;
            innerImg.raycastTarget = false;

            // Corner brass rivets
            CreateCornerRivet(cardGo.transform, "Rivet_TL", new Vector2(0f, 1f), new Vector2(22f, -22f));
            CreateCornerRivet(cardGo.transform, "Rivet_TR", new Vector2(1f, 1f), new Vector2(-22f, -22f));
            CreateCornerRivet(cardGo.transform, "Rivet_BL", new Vector2(0f, 0f), new Vector2(22f, 22f));
            CreateCornerRivet(cardGo.transform, "Rivet_BR", new Vector2(1f, 0f), new Vector2(-22f, 22f));

            // Recessed mossy-olive felt bottom accent strip
            GameObject feltGo = CreateUI("FeltBottomAccent", cardGo.transform);
            RectTransform feltRt = feltGo.GetComponent<RectTransform>();
            feltRt.anchorMin = new Vector2(0.5f, 0.5f);
            feltRt.anchorMax = new Vector2(0.5f, 0.5f);
            feltRt.pivot = new Vector2(0.5f, 0.5f);
            feltRt.anchoredPosition = new Vector2(0f, -256f);
            feltRt.sizeDelta = new Vector2(536f, 34f);
            Image feltImg = feltGo.AddComponent<Image>();
            feltImg.sprite = SettingsUIThemeBuilder.FeltFooterSprite;
            feltImg.type = Image.Type.Sliced;
            feltImg.color = Color.white;
            feltImg.raycastTarget = false;

            // 3. Single Straight-Centered VerticalLayoutGroup ContentStack
            GameObject stackGo = CreateUI("ContentStack", cardGo.transform);
            contentStackRect = stackGo.GetComponent<RectTransform>();
            contentStackRect.anchorMin = new Vector2(0.5f, 0.5f);
            contentStackRect.anchorMax = new Vector2(0.5f, 0.5f);
            contentStackRect.pivot = new Vector2(0.5f, 0.5f);
            contentStackRect.anchoredPosition = new Vector2(0f, -6f);
            contentStackRect.sizeDelta = new Vector2(484f, 466f);

            VerticalLayoutGroup stackVlg = stackGo.AddComponent<VerticalLayoutGroup>();
            stackVlg.childAlignment = TextAnchor.MiddleCenter;
            stackVlg.spacing = 12f;
            stackVlg.padding = new RectOffset(0, 0, 4, 4);
            stackVlg.childControlWidth = true;
            stackVlg.childControlHeight = true;
            stackVlg.childForceExpandWidth = true;
            stackVlg.childForceExpandHeight = false;

            // Row 1: Encouragement Subtitle (strictly Center + Middle)
            BuildSubtitleRow(stackGo.transform, legacySubtitle);

            // Row 2: Tiered FINAL SCORE Highlight Banner (Bronze / Silver / Gold)
            BuildTieredScoreBanner(stackGo.transform);

            // Row 3: Centered PROGRESS Card (Level + Consolation XP)
            BuildProgressCard(stackGo.transform);

            // Row 4: Centered Tip Banner
            BuildTipBanner(stackGo.transform);

            // Row 5: Uniform Action Buttons Container (TRY AGAIN, MAIN MENU with centered Icon + Text)
            BuildActionButtons(stackGo.transform, existingRetry, existingMenu);

            // 4. Overlapping Top Header Plaque ("PRACTICE BREAK", strictly centered at Pos X = 0)
            BuildHeaderPlaque(cardGo.transform, legacyTitle);

            LayoutRebuilder.ForceRebuildLayoutImmediate(modalCardRect);
            FitModalToViewport();
            isBuilt = true;
        }

        private void HideLegacyLooseElements(Transform keepRetry, Transform keepMenu, Transform keepTitle, Transform keepSubtitle)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child == null) continue;
                if (child == keepRetry || child == keepMenu || child == keepTitle || child == keepSubtitle) continue;
                if (child.name == "DefeatModalCard") continue;

                // Deactivate legacy GameOverScoreText / GameOverLevelText placeholders so they never bleed through
                child.gameObject.SetActive(false);
            }
        }

        private void BuildHeaderPlaque(Transform cardParent, Transform existingTitle)
        {
            GameObject plaqueGo = CreateUI("HeaderPlaque", cardParent);
            RectTransform plaqueRt = plaqueGo.GetComponent<RectTransform>();
            plaqueRt.anchorMin = new Vector2(0.5f, 0.5f);
            plaqueRt.anchorMax = new Vector2(0.5f, 0.5f);
            plaqueRt.pivot = new Vector2(0.5f, 0.5f);
            plaqueRt.anchoredPosition = new Vector2(0f, 284f);
            plaqueRt.sizeDelta = new Vector2(360f, 64f);

            Image plaqueImg = plaqueGo.AddComponent<Image>();
            plaqueImg.sprite = SettingsUIThemeBuilder.HeaderPlaqueSprite;
            plaqueImg.type = Image.Type.Sliced;
            plaqueImg.color = Color.white;
            plaqueImg.raycastTarget = false;

            CreateCornerRivet(plaqueGo.transform, "Rivet_TL", new Vector2(0f, 1f), new Vector2(14f, -14f), 9.5f);
            CreateCornerRivet(plaqueGo.transform, "Rivet_TR", new Vector2(1f, 1f), new Vector2(-14f, -14f), 9.5f);
            CreateCornerRivet(plaqueGo.transform, "Rivet_BL", new Vector2(0f, 0f), new Vector2(14f, 14f), 9.5f);
            CreateCornerRivet(plaqueGo.transform, "Rivet_BR", new Vector2(1f, 0f), new Vector2(-14f, 14f), 9.5f);

            GameObject titleGo;
            if (existingTitle != null)
            {
                existingTitle.SetParent(plaqueGo.transform, false);
                existingTitle.gameObject.SetActive(true);
                titleGo = existingTitle.gameObject;
            }
            else
            {
                titleGo = CreateUI("TitleText", plaqueGo.transform);
            }

            RectTransform tRt = titleGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(18f, 4f);
            tRt.offsetMax = new Vector2(-18f, -4f);

            TextMeshProUGUI tmp = titleGo.GetComponent<TextMeshProUGUI>();
            if (tmp == null) tmp = titleGo.AddComponent<TextMeshProUGUI>();
            tmp.text = "PRACTICE BREAK";
            tmp.fontSize = 29f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center; // Center + Middle
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(tmp, Color.white, 0f);

            plaqueGo.transform.SetAsLastSibling();
        }

        private void BuildSubtitleRow(Transform stackParent, Transform existingSubtitle)
        {
            GameObject subGo;
            if (existingSubtitle != null)
            {
                existingSubtitle.SetParent(stackParent, false);
                existingSubtitle.gameObject.SetActive(true);
                subGo = existingSubtitle.gameObject;
            }
            else
            {
                subGo = CreateUI("SubtitleText", stackParent);
            }

            LayoutElement le = subGo.GetComponent<LayoutElement>();
            if (le == null) le = subGo.AddComponent<LayoutElement>();
            le.preferredHeight = 28f;
            le.minHeight = 26f;

            subtitleText = subGo.GetComponent<TextMeshProUGUI>();
            if (subtitleText == null) subtitleText = subGo.AddComponent<TextMeshProUGUI>();
            subtitleText.text = "Great effort! Review your math steps and try again.";
            subtitleText.fontSize = 18.5f;
            subtitleText.fontStyle = FontStyles.Bold;
            subtitleText.alignment = TextAlignmentOptions.Center; // Center + Middle
            subtitleText.textWrappingMode = TextWrappingModes.Normal;
            subtitleText.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(subtitleText, Color.white, 0f);
        }

        private void BuildTieredScoreBanner(Transform stackParent)
        {
            GameObject bannerRoot = CreateUI("FinalScoreBanner", stackParent);
            LayoutElement bannerLe = bannerRoot.AddComponent<LayoutElement>();
            bannerLe.preferredHeight = 128f;
            bannerLe.minHeight = 124f;

            // Soft ambient glow halo behind the score card
            GameObject glowGo = CreateUI("ScoreGlow", bannerRoot.transform);
            RectTransform glowRt = glowGo.GetComponent<RectTransform>();
            glowRt.anchorMin = Vector2.zero;
            glowRt.anchorMax = Vector2.one;
            glowRt.offsetMin = new Vector2(-16f, -14f);
            glowRt.offsetMax = new Vector2(16f, 14f);
            scoreGlowImage = glowGo.AddComponent<Image>();
            scoreGlowImage.sprite = ScoreTierStyler.GlowHaloSprite;
            scoreGlowImage.type = Image.Type.Sliced;
            scoreGlowImage.color = new Color(1f, 0.8f, 0.2f, 0.25f);
            scoreGlowImage.raycastTarget = false;

            // Metallic vertical-gradient tier banner surface
            GameObject cardBgGo = CreateUI("ScoreBannerSurface", bannerRoot.transform);
            StretchFull(cardBgGo.GetComponent<RectTransform>());
            scoreBannerBgImage = cardBgGo.AddComponent<Image>();
            scoreBannerBgImage.sprite = ScoreTierStyler.GetBannerSprite(ScoreTierStyler.DefaultBronzeProfile);
            scoreBannerBgImage.type = Image.Type.Sliced;
            scoreBannerBgImage.color = Color.white;
            scoreBannerBgImage.raycastTarget = false;

            // Clipped diagonal specular shimmer overlay
            GameObject maskGo = CreateUI("ShimmerMask", cardBgGo.transform);
            RectTransform maskRt = maskGo.GetComponent<RectTransform>();
            maskRt.anchorMin = Vector2.zero;
            maskRt.anchorMax = Vector2.one;
            maskRt.offsetMin = new Vector2(6f, 6f);
            maskRt.offsetMax = new Vector2(-6f, -6f);
            maskGo.AddComponent<RectMask2D>();

            GameObject shimmerGo = CreateUI("ScoreShimmer", maskGo.transform);
            scoreShimmerRect = shimmerGo.GetComponent<RectTransform>();
            scoreShimmerRect.anchorMin = new Vector2(0.5f, 0.5f);
            scoreShimmerRect.anchorMax = new Vector2(0.5f, 0.5f);
            scoreShimmerRect.pivot = new Vector2(0.5f, 0.5f);
            scoreShimmerRect.sizeDelta = new Vector2(180f, 140f);
            scoreShimmerRect.anchoredPosition = new Vector2(-360f, 0f);
            scoreShimmerImage = shimmerGo.AddComponent<Image>();
            scoreShimmerImage.sprite = ScoreTierStyler.ShimmerSweepSprite;
            scoreShimmerImage.color = new Color(1f, 1f, 1f, 0f);
            scoreShimmerImage.raycastTarget = false;

            // Straight-centered vertical stack inside the score banner
            // Control Child Size: Width = false, Height = true; Spacing = 8px between header and numeric score
            GameObject innerStackGo = CreateUI("ScoreBannerContent", cardBgGo.transform);
            StretchFull(innerStackGo.GetComponent<RectTransform>());
            VerticalLayoutGroup innerVlg = innerStackGo.AddComponent<VerticalLayoutGroup>();
            innerVlg.childAlignment = TextAnchor.MiddleCenter;
            innerVlg.spacing = 8f;
            innerVlg.padding = new RectOffset(16, 16, 12, 12);
            innerVlg.childControlWidth = false;
            innerVlg.childControlHeight = true;
            innerVlg.childForceExpandWidth = false;
            innerVlg.childForceExpandHeight = false;

            // Header row: [Medal Icon] + FINAL SCORE (tightly paired & dead-center via HLG + ContentSizeFitter)
            GameObject headerRowGo = CreateUI("ScoreHeaderRow", innerStackGo.transform);
            LayoutElement hdrLe = headerRowGo.AddComponent<LayoutElement>();
            hdrLe.preferredHeight = 30f;
            HorizontalLayoutGroup hdrHlg = headerRowGo.AddComponent<HorizontalLayoutGroup>();
            hdrHlg.childAlignment = TextAnchor.MiddleCenter;
            hdrHlg.spacing = 9f;
            hdrHlg.padding = new RectOffset(0, 0, 0, 0);
            hdrHlg.childControlWidth = true;
            hdrHlg.childControlHeight = true;
            hdrHlg.childForceExpandWidth = false;
            hdrHlg.childForceExpandHeight = false;
            ContentSizeFitter hdrCsf = headerRowGo.AddComponent<ContentSizeFitter>();
            hdrCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            hdrCsf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            // Bronze / Silver / Gold medal emblem sprite (Image, zero missing font glyphs)
            GameObject medalGo = CreateUI("MedalIcon", headerRowGo.transform);
            LayoutElement medalLe = medalGo.AddComponent<LayoutElement>();
            medalLe.preferredWidth = 28f;
            medalLe.preferredHeight = 28f;
            medalLe.minWidth = 28f;
            medalLe.minHeight = 28f;
            medalLe.flexibleWidth = 0f;
            medalLe.flexibleHeight = 0f;
            medalIconImage = medalGo.AddComponent<Image>();
            medalIconImage.sprite = ScoreTierStyler.GetBadgeSprite(ScoreTierStyler.DefaultBronzeProfile);
            medalIconImage.preserveAspect = true;
            medalIconImage.raycastTarget = false;

            GameObject titleLblGo = CreateUI("FinalScoreLabel", headerRowGo.transform);
            finalScoreLabelText = titleLblGo.AddComponent<TextMeshProUGUI>();
            finalScoreLabelText.text = "FINAL SCORE";
            finalScoreLabelText.fontSize = 19f;
            finalScoreLabelText.fontStyle = FontStyles.Bold;
            finalScoreLabelText.characterSpacing = 1.4f;
            finalScoreLabelText.alignment = TextAlignmentOptions.Center; // Center + Middle
            finalScoreLabelText.textWrappingMode = TextWrappingModes.NoWrap;
            finalScoreLabelText.color = Color.white;
            finalScoreLabelText.raycastTarget = false;

            // Big straight-centered numeric score directly beneath the centered header row
            GameObject valueWrapGo = CreateUI("FinalScoreValueWrap", innerStackGo.transform);
            RectTransform valueWrapRt = valueWrapGo.GetComponent<RectTransform>();
            valueWrapRt.sizeDelta = new Vector2(440f, 58f);
            LayoutElement valLe = valueWrapGo.AddComponent<LayoutElement>();
            valLe.preferredHeight = 58f;
            valLe.minHeight = 54f;

            TMP_FontAsset displayFont = ResolveDisplayFont();

            GameObject valShadowGo = CreateUI("FinalScoreValue_Shadow", valueWrapGo.transform);
            RectTransform vsRt = valShadowGo.GetComponent<RectTransform>();
            StretchFull(vsRt);
            vsRt.anchoredPosition = new Vector2(0f, -3f);
            finalScoreShadowText = valShadowGo.AddComponent<TextMeshProUGUI>();
            if (displayFont != null) finalScoreShadowText.font = displayFont;
            finalScoreShadowText.text = "0";
            finalScoreShadowText.fontSize = 50f;
            finalScoreShadowText.fontStyle = FontStyles.Bold;
            finalScoreShadowText.characterSpacing = 1.4f;
            finalScoreShadowText.alignment = TextAlignmentOptions.Center; // Center + Middle
            finalScoreShadowText.textWrappingMode = TextWrappingModes.NoWrap;
            finalScoreShadowText.color = new Color(0f, 0f, 0f, 0.78f);
            finalScoreShadowText.raycastTarget = false;

            GameObject valMainGo = CreateUI("FinalScoreValue", valueWrapGo.transform);
            StretchFull(valMainGo.GetComponent<RectTransform>());
            finalScoreValueText = valMainGo.AddComponent<TextMeshProUGUI>();
            if (displayFont != null) finalScoreValueText.font = displayFont;
            finalScoreValueText.text = "0";
            finalScoreValueText.fontSize = 50f;
            finalScoreValueText.fontStyle = FontStyles.Bold;
            finalScoreValueText.characterSpacing = 1.4f;
            finalScoreValueText.alignment = TextAlignmentOptions.Center; // Center + Middle
            finalScoreValueText.textWrappingMode = TextWrappingModes.NoWrap;
            finalScoreValueText.color = Color.white;
            finalScoreValueText.raycastTarget = false;
        }

        private void BuildProgressCard(Transform stackParent)
        {
            GameObject progGo = CreateUI("ProgressCard", stackParent);
            LayoutElement le = progGo.AddComponent<LayoutElement>();
            le.preferredHeight = 76f;
            le.minHeight = 72f;

            Image bg = progGo.AddComponent<Image>();
            bg.sprite = SettingsUIThemeBuilder.WoodenBarTroughSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = false;

            VerticalLayoutGroup vlg = progGo.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.spacing = 2f;
            vlg.padding = new RectOffset(16, 16, 8, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            GameObject hdrGo = CreateUI("ProgressHeader", progGo.transform);
            LayoutElement hdrLe = hdrGo.AddComponent<LayoutElement>();
            hdrLe.preferredHeight = 22f;
            progressHeaderText = hdrGo.AddComponent<TextMeshProUGUI>();
            progressHeaderText.text = "PROGRESS";
            progressHeaderText.fontSize = 15f;
            progressHeaderText.fontStyle = FontStyles.Bold;
            progressHeaderText.characterSpacing = 1.2f;
            progressHeaderText.alignment = TextAlignmentOptions.Center; // Center + Middle
            progressHeaderText.color = new Color(0.92f, 0.85f, 0.72f, 1f);
            progressHeaderText.raycastTarget = false;

            GameObject valGo = CreateUI("ProgressValue", progGo.transform);
            LayoutElement valLe = valGo.AddComponent<LayoutElement>();
            valLe.preferredHeight = 32f;
            progressValueText = valGo.AddComponent<TextMeshProUGUI>();
            progressValueText.text = "<b>Level 1</b>";
            progressValueText.fontSize = 21f;
            progressValueText.fontStyle = FontStyles.Bold;
            progressValueText.alignment = TextAlignmentOptions.Center; // Center + Middle
            progressValueText.textWrappingMode = TextWrappingModes.NoWrap;
            progressValueText.overflowMode = TextOverflowModes.Ellipsis;
            progressValueText.color = Color.white;
            progressValueText.raycastTarget = false;
        }

        private void BuildTipBanner(Transform stackParent)
        {
            GameObject tipGo = CreateUI("TipBanner", stackParent);
            LayoutElement le = tipGo.AddComponent<LayoutElement>();
            le.preferredHeight = 40f;
            le.minHeight = 38f;

            Image bg = tipGo.AddComponent<Image>();
            bg.sprite = SettingsUIThemeBuilder.PlankCardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = false;

            GameObject txtGo = CreateUI("TipText", tipGo.transform);
            RectTransform tRt = txtGo.GetComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = new Vector2(14f, 2f);
            tRt.offsetMax = new Vector2(-14f, -2f);

            tipText = txtGo.AddComponent<TextMeshProUGUI>();
            tipText.text = PracticeTips[0];
            tipText.fontSize = 16.5f;
            tipText.fontStyle = FontStyles.Bold;
            tipText.alignment = TextAlignmentOptions.Center; // Center + Middle
            tipText.textWrappingMode = TextWrappingModes.NoWrap;
            tipText.enableAutoSizing = true;
            tipText.fontSizeMin = 12f;
            tipText.fontSizeMax = 16.5f;
            tipText.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(tipText, Color.white, 0f);
        }

        private void BuildActionButtons(Transform stackParent, Button existingRetry, Button existingMenu)
        {
            GameObject btnContainerGo = CreateUI("ActionButtonsContainer", stackParent);
            LayoutElement containerLe = btnContainerGo.AddComponent<LayoutElement>();
            containerLe.preferredHeight = 132f;
            containerLe.minHeight = 132f;

            VerticalLayoutGroup vlg = btnContainerGo.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.spacing = 12f;
            vlg.padding = new RectOffset(34, 34, 0, 0); // Uniform 416px centered button width
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            tryAgainButton = ConfigureCenteredActionButton(
                btnContainerGo.transform,
                existingRetry,
                "Btn_Retry",
                "TRY AGAIN",
                SettingsUIThemeBuilder.WoodResumePlankSprite,
                SettingsUIThemeBuilder.SettingIconType.Refresh,
                23f,
                () => GameManager.Instance?.OnRetryLevelPressed());

            mainMenuButton = ConfigureCenteredActionButton(
                btnContainerGo.transform,
                existingMenu,
                "Btn_GameOverMenu",
                "MAIN MENU",
                SettingsUIThemeBuilder.RivetedWoodPlankSprite,
                SettingsUIThemeBuilder.SettingIconType.BackArrow,
                22f,
                () => GameManager.Instance?.OnGameOverReturnToMenuPressed());
        }

        private static Button ConfigureCenteredActionButton(
            Transform parent,
            Button existingBtn,
            string buttonName,
            string caption,
            Sprite plankSprite,
            SettingsUIThemeBuilder.SettingIconType iconType,
            float fontSize,
            UnityEngine.Events.UnityAction fallbackClickAction)
        {
            GameObject btnGo;
            Button btn;

            if (existingBtn != null)
            {
                btn = existingBtn;
                btnGo = existingBtn.gameObject;
                btnGo.transform.SetParent(parent, false);
                btnGo.SetActive(true);

                // Clear legacy left-pinned icon/label children so we build a clean centered HorizontalLayoutGroup
                for (int i = btnGo.transform.childCount - 1; i >= 0; i--)
                {
                    Destroy(btnGo.transform.GetChild(i).gameObject);
                }
            }
            else
            {
                btnGo = CreateUI(buttonName, parent);
                btn = btnGo.AddComponent<Button>();
                btn.onClick.AddListener(fallbackClickAction);
            }

            LayoutElement le = btnGo.GetComponent<LayoutElement>();
            if (le == null) le = btnGo.AddComponent<LayoutElement>();
            le.preferredHeight = 60f;
            le.minHeight = 60f;

            Image bgImg = btnGo.GetComponent<Image>();
            if (bgImg == null) bgImg = btnGo.AddComponent<Image>();
            bgImg.sprite = plankSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = Color.white;
            bgImg.raycastTarget = true;

            btn.targetGraphic = bgImg;
            btn.transition = Selectable.Transition.None;

            TactileButtonFeedback fb = btnGo.GetComponent<TactileButtonFeedback>();
            if (fb == null) fb = btnGo.AddComponent<TactileButtonFeedback>();
            fb.Configure(1.02f, 0.95f);

            // Centered HorizontalLayoutGroup wrapping Icon sprite + TMP label (Spacing: 10, PreferredSize)
            GameObject contentGo = CreateUI("ContentGroup", btnGo.transform);
            RectTransform cRt = contentGo.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = new Vector2(0f, 60f);

            HorizontalLayoutGroup hlg = contentGo.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 10f;
            hlg.padding = new RectOffset(0, 0, 0, 0);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            GameObject iconGo = CreateUI("Icon", contentGo.transform);
            LayoutElement iconLe = iconGo.AddComponent<LayoutElement>();
            iconLe.preferredWidth = 24f;
            iconLe.preferredHeight = 24f;
            iconLe.minWidth = 24f;
            iconLe.minHeight = 24f;
            iconLe.flexibleWidth = 0f;
            iconLe.flexibleHeight = 0f;

            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = SettingsUIThemeBuilder.GetIconSprite(iconType);
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            GameObject lblGo = CreateUI("Label", contentGo.transform);
            TextMeshProUGUI lblTmp = lblGo.AddComponent<TextMeshProUGUI>();
            lblTmp.text = caption;
            lblTmp.fontSize = fontSize;
            lblTmp.fontStyle = FontStyles.Bold;
            lblTmp.alignment = TextAlignmentOptions.Center; // Center + Middle
            lblTmp.textWrappingMode = TextWrappingModes.NoWrap;
            lblTmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(lblTmp, Color.white, 0f);

            return btn;
        }

        #endregion

        #region Unscaled-Time Count-Up, Tier Pop-In & Shimmer Animations

        private static bool IsCalmTransitionsEnabled()
        {
            SettingsManager sm = SettingsManager.Instance;
            return sm != null && sm.ReduceScreenEffects;
        }

        private void StopAllAnimations()
        {
            if (presentCoroutine != null)
            {
                StopCoroutine(presentCoroutine);
                presentCoroutine = null;
            }
            if (ambientGlowCoroutine != null)
            {
                StopCoroutine(ambientGlowCoroutine);
                ambientGlowCoroutine = null;
            }
            isOpening = false;
        }

        private IEnumerator PresentRoutine(int targetScore)
        {
            isOpening = true;
            bool calm = IsCalmTransitionsEnabled();

            ScoreTier finalTier = ScoreTierStyler.EvaluateTier(targetScore, scoreTierConfig, fallbackSilverThreshold, fallbackGoldThreshold);
            ScoreTierVisualProfile finalProfile = ScoreTierStyler.GetProfile(finalTier, scoreTierConfig);

            if (calm)
            {
                // Calm Transitions ON: clean static alpha fade, final score & tier shown directly without bounce/shimmer
                activeTierProfile = finalProfile;
                ApplyTierVisuals(finalProfile, calmMode: true);
                SetDisplayedScore(targetScore);

                if (medalIconImage != null) medalIconImage.transform.localScale = Vector3.one;
                if (scoreShimmerImage != null) scoreShimmerImage.color = new Color(1f, 1f, 1f, 0f);
                if (modalCardRect != null) modalCardRect.localScale = Vector3.one * currentFitScale;

                float fadeDuration = 0.18f;
                float elapsed = 0f;
                if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;

                while (elapsed < fadeDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    if (modalCanvasGroup != null) modalCanvasGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
                    yield return null;
                }

                if (modalCanvasGroup != null) modalCanvasGroup.alpha = 1f;
                isOpening = false;
                presentCoroutine = null;
                yield break;
            }

            // Standard animated presentation (all driven by Time.unscaledDeltaTime)
            ScoreTier currentDisplayedTier = ScoreTier.Bronze;
            activeTierProfile = ScoreTierStyler.GetProfile(currentDisplayedTier, scoreTierConfig);
            ApplyTierVisuals(activeTierProfile, calmMode: false);
            SetDisplayedScore(0);

            // 1. Crisp modal fade + slight scale ease-out
            float openDuration = 0.22f;
            float openElapsed = 0f;
            Vector3 endScale = Vector3.one * currentFitScale;
            Vector3 startScale = endScale * 0.90f;

            if (modalCardRect != null) modalCardRect.localScale = startScale;
            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;

            while (openElapsed < openDuration)
            {
                openElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(openElapsed / openDuration);
                float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);

                if (modalCanvasGroup != null) modalCanvasGroup.alpha = Mathf.Clamp01(t * 1.45f);
                if (modalCardRect != null) modalCardRect.localScale = Vector3.Lerp(startScale, endScale, easeOut);
                yield return null;
            }

            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 1f;
            if (modalCardRect != null) modalCardRect.localScale = endScale;
            isOpening = false;

            // 2. Smooth unscaled score count-up with live Bronze -> Silver -> Gold tier promotion
            float countDuration = targetScore > 0 ? Mathf.Max(0.25f, scoreCountUpDuration) : 0f;
            float countElapsed = 0f;

            while (countElapsed < countDuration)
            {
                countElapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(countElapsed / countDuration);
                float eased = 1f - Mathf.Pow(1f - t, 2.6f);
                int displayed = Mathf.RoundToInt(Mathf.Lerp(0f, targetScore, eased));
                SetDisplayedScore(displayed);

                ScoreTier steppedTier = ScoreTierStyler.EvaluateTier(displayed, scoreTierConfig, fallbackSilverThreshold, fallbackGoldThreshold);
                if (steppedTier != currentDisplayedTier)
                {
                    currentDisplayedTier = steppedTier;
                    activeTierProfile = ScoreTierStyler.GetProfile(steppedTier, scoreTierConfig);
                    ApplyTierVisuals(activeTierProfile, calmMode: false);
                    StartCoroutine(BadgePopRoutine());
                }

                yield return null;
            }

            // Ensure exact final score and tier
            SetDisplayedScore(targetScore);
            activeTierProfile = finalProfile;
            ApplyTierVisuals(finalProfile, calmMode: false);
            yield return StartCoroutine(BadgePopRoutine());

            // 3. Start gentle unscaled glow pulse & metallic shimmer loop
            ambientGlowCoroutine = StartCoroutine(AmbientGlowAndShimmerRoutine());
            presentCoroutine = null;
        }

        private IEnumerator BadgePopRoutine()
        {
            if (medalIconImage == null || IsCalmTransitionsEnabled()) yield break;

            Transform badgeTrans = medalIconImage.transform;
            float elapsed = 0f;
            float duration = 0.24f;

            while (elapsed < duration && badgeTrans != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float scale = t < 0.5f
                    ? Mathf.Lerp(0.65f, 1.26f, t / 0.5f)
                    : Mathf.Lerp(1.26f, 1.0f, (t - 0.5f) / 0.5f);
                badgeTrans.localScale = Vector3.one * scale;
                yield return null;
            }

            if (badgeTrans != null) badgeTrans.localScale = Vector3.one;
        }

        private IEnumerator AmbientGlowAndShimmerRoutine()
        {
            float glowPhase = 0f;
            float shimmerTimer = 0.6f;

            while (gameObject.activeInHierarchy)
            {
                if (IsCalmTransitionsEnabled())
                {
                    // Immediately honor toggling Calm Transitions mid-view
                    if (scoreGlowImage != null)
                    {
                        scoreGlowImage.color = new Color(
                            activeTierProfile.glowColor.r,
                            activeTierProfile.glowColor.g,
                            activeTierProfile.glowColor.b,
                            activeTierProfile.glowMinAlpha);
                    }
                    if (scoreShimmerImage != null) scoreShimmerImage.color = new Color(1f, 1f, 1f, 0f);
                    yield return null;
                    continue;
                }

                float dt = Time.unscaledDeltaTime;

                // Soft pulsing ambient glow
                glowPhase += dt * activeTierProfile.glowPulseSpeed;
                if (scoreGlowImage != null)
                {
                    float wave = 0.5f + 0.5f * Mathf.Sin(glowPhase);
                    float alpha = Mathf.Lerp(activeTierProfile.glowMinAlpha, activeTierProfile.glowMaxAlpha, wave);
                    scoreGlowImage.color = new Color(
                        activeTierProfile.glowColor.r,
                        activeTierProfile.glowColor.g,
                        activeTierProfile.glowColor.b,
                        alpha);
                }

                // Periodic diagonal metallic sheen sweep (most prominent on Silver and Gold)
                if (scoreShimmerRect != null && scoreShimmerImage != null && activeTierProfile.shimmerOpacity > 0.01f)
                {
                    shimmerTimer += dt;
                    float sweepDuration = 0.65f;
                    float cycle = Mathf.Max(1.4f, shimmerSweepInterval);

                    if (shimmerTimer >= cycle)
                    {
                        float sweepT = (shimmerTimer - cycle) / sweepDuration;
                        if (sweepT <= 1f)
                        {
                            float xPos = Mathf.Lerp(-340f, 340f, sweepT);
                            scoreShimmerRect.anchoredPosition = new Vector2(xPos, 0f);
                            float alphaEnvelope = Mathf.Sin(sweepT * Mathf.PI) * activeTierProfile.shimmerOpacity;
                            scoreShimmerImage.color = new Color(1f, 1f, 1f, alphaEnvelope);
                        }
                        else
                        {
                            scoreShimmerImage.color = new Color(1f, 1f, 1f, 0f);
                            shimmerTimer = 0f;
                        }
                    }
                    else
                    {
                        scoreShimmerImage.color = new Color(1f, 1f, 1f, 0f);
                    }
                }

                yield return null;
            }
        }

        private void ApplyTierVisuals(ScoreTierVisualProfile profile, bool calmMode)
        {
            ScoreTierStyler.ApplyToHighlightBanner(
                profile,
                scoreBannerBgImage,
                scoreGlowImage,
                medalIconImage,
                finalScoreLabelText,
                finalScoreValueText,
                calmMode);

            if (modalCardRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(modalCardRect);
            }
        }

        private void SetDisplayedScore(int score)
        {
            string formatted = score.ToString("N0");
            if (finalScoreValueText != null) finalScoreValueText.text = formatted;
            if (finalScoreShadowText != null) finalScoreShadowText.text = formatted;
        }

        #endregion

        #region Helpers

        private static TMP_FontAsset ResolveDisplayFont()
        {
            if (!displayFontChecked)
            {
                displayFontChecked = true;
                cachedDisplayFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF");
                if (cachedDisplayFont == null)
                {
                    cachedDisplayFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF");
                }
            }
            return cachedDisplayFont;
        }

        private Button FindChildButton(string buttonName)
        {
            Button[] buttons = GetComponentsInChildren<Button>(true);
            foreach (Button b in buttons)
            {
                if (b != null && b.gameObject.name.Equals(buttonName, StringComparison.OrdinalIgnoreCase))
                {
                    return b;
                }
            }
            return null;
        }

        private static Transform FindChildRecursive(Transform root, string name)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (c.name.Equals(name, StringComparison.OrdinalIgnoreCase)) return c;
                Transform nested = FindChildRecursive(c, name);
                if (nested != null) return nested;
            }
            return null;
        }

        private static GameObject CreateUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void CreateCornerRivet(Transform parent, string name, Vector2 anchor, Vector2 pos, float diameter = 13f)
        {
            GameObject go = CreateUI(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(diameter, diameter);
            Image img = go.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.RivetSprite;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        #endregion
    }
}
