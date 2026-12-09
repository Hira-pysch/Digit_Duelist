using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DigitDuelist
{
    /// <summary>
    /// Displays the 3-choice "MILESTONE REWARD!" modal when reaching a 5-level milestone.
    /// Styled in the unified DIGIT DUELIST medieval wooden plaque & dark-slate pixel-RPG aesthetic:
    /// - Heavy dimmed backdrop preventing underlying panel bleed-through
    /// - Dark slate/navy container framed in warm beveled wood with brass corner rivets
    /// - Overlapping top milestone wood plaque + Oswald Bold gold-amber gradient header with pixel trophy
    /// - Three textured mahogany/walnut wooden reward cards (Crimson Attack, Emerald Health, Royal Defense)
    ///   with crisp pixel-art icons, gold stat callouts, and riveted wooden/amber-gold CHOOSE buttons.
    /// </summary>
    public class UpgradeSelectionUI : MonoBehaviour
    {
        public static UpgradeSelectionUI Instance { get; private set; }

        private static readonly Vector2 BaseModalSize = new Vector2(960f, 610f);
        private const float TopPlaqueOverflow = 28f;

        [Header("Root & Backdrop")]
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform cardContainer;

        [Header("Header Text")]
        [SerializeField] private TextMeshProUGUI headerTitleText;
        [SerializeField] private TextMeshProUGUI headerSubtitleText;

        [Header("3 Upgrade Option Cards")]
        [SerializeField] private Button[] optionButtons = new Button[3];
        [SerializeField] private TextMeshProUGUI[] optionTitleTexts = new TextMeshProUGUI[3];
        [SerializeField] private TextMeshProUGUI[] optionDescTexts = new TextMeshProUGUI[3];
        [SerializeField] private TextMeshProUGUI[] optionBadgeTexts = new TextMeshProUGUI[3];
        [SerializeField] private Image[] optionBgImages = new Image[3];

        // Styled sub-element references (auto-created with the modal)
        private TextMeshProUGUI topBannerText;
        private TextMeshProUGUI headerTitleShadowText;
        private RectTransform headerTitleWrapperRect;
        private readonly Image[] optionIconImages = new Image[3];
        private readonly Image[] optionIconShadowImages = new Image[3];
        private readonly TextMeshProUGUI[] optionBadgeShadowTexts = new TextMeshProUGUI[3];
        private readonly Image[] optionGlowImages = new Image[3];
        private readonly MilestoneChooseHoverFeedback[] optionHoverControllers = new MilestoneChooseHoverFeedback[3];

        private Action<UpgradeBuffType> onSelectionMade;
        private float responsiveFitScale = 1f;
        private Vector2 lastViewportSize;
        private bool isAnimating;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (modalRoot == null) modalRoot = gameObject;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>() ?? modalRoot.AddComponent<CanvasGroup>();
            modalRoot.SetActive(false);
        }

        private void Update()
        {
            if (modalRoot == null || !modalRoot.activeInHierarchy || cardContainer == null) return;

            RectTransform rootRt = modalRoot.GetComponent<RectTransform>();
            if (rootRt == null) return;

            Vector2 currentSize = rootRt.rect.size;
            if ((currentSize - lastViewportSize).sqrMagnitude > 1f)
            {
                ComputeResponsiveFitScale();
                if (!isAnimating)
                {
                    cardContainer.localScale = Vector3.one * responsiveFitScale;
                }
            }
        }

        /// <summary>
        /// Guarantees that an UpgradeSelectionUI instance exists in the scene, building the
        /// medieval wooden RPG modal dynamically if missing.
        /// </summary>
        public static UpgradeSelectionUI EnsureInstance()
        {
            if (Instance != null) return Instance;

            UpgradeSelectionUI existing = FindAnyObjectByType<UpgradeSelectionUI>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGo = new GameObject("DigitDuelist_Canvas");
                canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                canvasGo.AddComponent<GraphicRaycaster>();
            }

            GameObject panelGo = CreateUIGameObject("UpgradeSelection_Panel", canvas.transform);
            RectTransform rootRt = panelGo.GetComponent<RectTransform>();
            StretchFull(rootRt);

            // 1. Heavy dimmed backdrop overlay so underlying PostLevel ("LEVEL X COMPLETE!") panel never bleeds through
            Image backdrop = panelGo.AddComponent<Image>();
            backdrop.sprite = null;
            backdrop.color = MilestoneRewardThemeBuilder.ModalBackdropColor;
            backdrop.raycastTarget = true;

            CanvasGroup cg = panelGo.AddComponent<CanvasGroup>();

            // 2. Dark Slate/Navy Modal Container framed in warm beveled wood with corner brass rivets
            GameObject containerGo = CreateUIGameObject("CardContainer", panelGo.transform);
            RectTransform containerRt = containerGo.GetComponent<RectTransform>();
            containerRt.anchorMin = new Vector2(0.5f, 0.5f);
            containerRt.anchorMax = new Vector2(0.5f, 0.5f);
            containerRt.pivot = new Vector2(0.5f, 0.5f);
            containerRt.anchoredPosition = new Vector2(0f, -8f);
            containerRt.sizeDelta = BaseModalSize;

            // Soft drop shadow behind outer modal frame
            CreateSoftShadow(containerGo.transform, "ModalDropShadow", new Vector2(-24f, -28f), new Vector2(24f, 14f), 0.88f);

            Image containerBg = containerGo.AddComponent<Image>();
            containerBg.sprite = MilestoneRewardThemeBuilder.SlateModalContainerSprite;
            containerBg.type = Image.Type.Sliced;
            containerBg.color = Color.white;
            containerBg.raycastTarget = true;

            // 3. Top Overlapping Wooden Banner Plaque ("LEVEL X COMPLETE!" / "MILESTONE REACHED!")
            TextMeshProUGUI bannerTmp = BuildTopBannerPlaque(containerGo.transform);

            // 4. Stylized Header Row: Crisp Pixel-Art Gold Trophy + Gold-Amber Gradient "MILESTONE REWARD!"
            TMP_FontAsset fantasyTitleFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF");

            GameObject headerRowGo = CreateUIGameObject("HeaderRow", containerGo.transform);
            RectTransform headerRowRt = headerRowGo.GetComponent<RectTransform>();
            headerRowRt.anchorMin = new Vector2(0.5f, 1f);
            headerRowRt.anchorMax = new Vector2(0.5f, 1f);
            headerRowRt.pivot = new Vector2(0.5f, 1f);
            headerRowRt.anchoredPosition = new Vector2(0f, -44f);
            headerRowRt.sizeDelta = new Vector2(860f, 76f);

            HorizontalLayoutGroup headerLayout = headerRowGo.AddComponent<HorizontalLayoutGroup>();
            headerLayout.spacing = 22f;
            headerLayout.childAlignment = TextAnchor.MiddleCenter;
            headerLayout.childControlWidth = false;
            headerLayout.childControlHeight = false;
            headerLayout.childForceExpandWidth = false;
            headerLayout.childForceExpandHeight = false;

            // Trophy pixel icon slot placed cleanly to the left of the gold header title with zero overlap
            GameObject trophySlotGo = CreateUIGameObject("HeaderTrophySlot", headerRowGo.transform);
            RectTransform trophySlotRt = trophySlotGo.GetComponent<RectTransform>();
            trophySlotRt.sizeDelta = new Vector2(60f, 60f);

            GameObject trophyShadowGo = CreateUIGameObject("HeaderTrophyShadow", trophySlotGo.transform);
            RectTransform trophyShadowRt = trophyShadowGo.GetComponent<RectTransform>();
            trophyShadowRt.anchorMin = new Vector2(0.5f, 0.5f);
            trophyShadowRt.anchorMax = new Vector2(0.5f, 0.5f);
            trophyShadowRt.pivot = new Vector2(0.5f, 0.5f);
            trophyShadowRt.anchoredPosition = new Vector2(0f, -4f);
            trophyShadowRt.sizeDelta = new Vector2(60f, 60f);
            Image trophyShadowImg = trophyShadowGo.AddComponent<Image>();
            trophyShadowImg.sprite = MilestoneRewardThemeBuilder.TrophyIconSprite;
            trophyShadowImg.preserveAspect = true;
            trophyShadowImg.color = new Color(0f, 0f, 0f, 0.52f);
            trophyShadowImg.raycastTarget = false;

            GameObject trophyGo = CreateUIGameObject("HeaderTrophyIcon", trophySlotGo.transform);
            RectTransform trophyRt = trophyGo.GetComponent<RectTransform>();
            trophyRt.anchorMin = new Vector2(0.5f, 0.5f);
            trophyRt.anchorMax = new Vector2(0.5f, 0.5f);
            trophyRt.pivot = new Vector2(0.5f, 0.5f);
            trophyRt.anchoredPosition = new Vector2(0f, 1f);
            trophyRt.sizeDelta = new Vector2(60f, 60f);
            Image trophyImg = trophyGo.AddComponent<Image>();
            trophyImg.sprite = MilestoneRewardThemeBuilder.TrophyIconSprite;
            trophyImg.preserveAspect = true;
            trophyImg.color = Color.white;
            trophyImg.raycastTarget = false;

            GameObject titleWrapGo = CreateUIGameObject("TitleWrapper", headerRowGo.transform);
            RectTransform titleWrapRt = titleWrapGo.GetComponent<RectTransform>();
            titleWrapRt.sizeDelta = new Vector2(540f, 74f);

            TextMeshProUGUI titleTmp = CreateGoldFantasyText(
                titleWrapGo.transform,
                "TitleText",
                "MILESTONE REWARD!",
                56f,
                2.0f,
                new Vector2(0f, -4.5f),
                fantasyTitleFont,
                out TextMeshProUGUI titleShadowTmp);

            Vector2 preferredTitleSize = titleTmp.GetPreferredValues("MILESTONE REWARD!");
            titleWrapRt.sizeDelta = new Vector2(Mathf.Clamp(preferredTitleSize.x + 12f, 360f, 720f), 74f);

            // Subtitle underneath
            GameObject subGo = CreateUIGameObject("SubtitleText", containerGo.transform);
            RectTransform subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 1f);
            subRt.anchorMax = new Vector2(0.5f, 1f);
            subRt.pivot = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -120f);
            subRt.sizeDelta = new Vector2(820f, 34f);

            TextMeshProUGUI subTmp = subGo.AddComponent<TextMeshProUGUI>();
            subTmp.text = "Choose 1 Permanent Stat Buff for your hero:";
            subTmp.fontSize = 22f;
            subTmp.fontStyle = FontStyles.Bold;
            subTmp.alignment = TextAlignmentOptions.Center;
            subTmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(subTmp, Color.white, 0f);

            // 5. Three Textured Wooden Plaque Reward Cards (Attack, Health, Defense)
            Button[] optionBtns = new Button[3];
            TextMeshProUGUI[] optionTitles = new TextMeshProUGUI[3];
            TextMeshProUGUI[] optionDescs = new TextMeshProUGUI[3];
            TextMeshProUGUI[] optionBadges = new TextMeshProUGUI[3];
            TextMeshProUGUI[] optionBadgeShadows = new TextMeshProUGUI[3];
            Image[] optionBgs = new Image[3];
            Image[] optionIcons = new Image[3];
            Image[] optionIconShadows = new Image[3];
            Image[] optionGlows = new Image[3];
            MilestoneChooseHoverFeedback[] hoverCtrls = new MilestoneChooseHoverFeedback[3];

            float[] xOffsets = { -298f, 0f, 298f };
            UpgradeBuffType[] defaultTypes =
            {
                UpgradeBuffType.AttackBoost,
                UpgradeBuffType.HealthBoost,
                UpgradeBuffType.DefenseBoost
            };

            for (int i = 0; i < 3; i++)
            {
                UpgradeBuffType buffType = defaultTypes[i];

                // Card root
                GameObject cardGo = CreateUIGameObject($"UpgradeCard_{i}", containerGo.transform);
                RectTransform cardRt = cardGo.GetComponent<RectTransform>();
                cardRt.anchorMin = new Vector2(0.5f, 0.5f);
                cardRt.anchorMax = new Vector2(0.5f, 0.5f);
                cardRt.pivot = new Vector2(0.5f, 0.5f);
                cardRt.anchoredPosition = new Vector2(xOffsets[i], -62f);
                cardRt.sizeDelta = new Vector2(276f, 362f);

                // Drop shadow behind card
                CreateSoftShadow(cardGo.transform, "CardShadow", new Vector2(-12f, -15f), new Vector2(12f, 6f), 0.72f);

                // Soft thematic rim glow (illuminates cleanly on hover/focus)
                GameObject glowGo = CreateUIGameObject("CardHoverGlow", cardGo.transform);
                RectTransform glowRt = glowGo.GetComponent<RectTransform>();
                glowRt.anchorMin = Vector2.zero;
                glowRt.anchorMax = Vector2.one;
                glowRt.offsetMin = new Vector2(-14f, -14f);
                glowRt.offsetMax = new Vector2(14f, 14f);
                Image glowImg = glowGo.AddComponent<Image>();
                glowImg.sprite = MilestoneRewardThemeBuilder.CardGlowHaloSprite;
                glowImg.type = Image.Type.Sliced;
                Color baseGlow = MilestoneRewardThemeBuilder.GetBuffGlowColor(buffType);
                glowImg.color = new Color(baseGlow.r, baseGlow.g, baseGlow.b, 0f);
                glowImg.raycastTarget = false;
                optionGlows[i] = glowImg;

                // Textured dark walnut/mahogany wooden plaque card surface
                GameObject plaqueGo = CreateUIGameObject("WoodPlaqueSurface", cardGo.transform);
                StretchFull(plaqueGo.GetComponent<RectTransform>());
                Image cardImg = plaqueGo.AddComponent<Image>();
                cardImg.sprite = MilestoneRewardThemeBuilder.GetThemedWoodCardSprite(buffType);
                cardImg.type = Image.Type.Sliced;
                cardImg.color = Color.white;
                cardImg.raycastTarget = true;
                optionBgs[i] = cardImg;

                // Crisp pixel-art icon with subtle drop shadow
                GameObject iconShadowGo = CreateUIGameObject("CardIconShadow", cardGo.transform);
                RectTransform iconShadowRt = iconShadowGo.GetComponent<RectTransform>();
                iconShadowRt.anchorMin = new Vector2(0.5f, 0.5f);
                iconShadowRt.anchorMax = new Vector2(0.5f, 0.5f);
                iconShadowRt.pivot = new Vector2(0.5f, 0.5f);
                iconShadowRt.anchoredPosition = new Vector2(0f, 118f);
                iconShadowRt.sizeDelta = new Vector2(62f, 62f);
                Image iconShadowImg = iconShadowGo.AddComponent<Image>();
                iconShadowImg.sprite = MilestoneRewardThemeBuilder.GetBuffIconSprite(buffType);
                iconShadowImg.preserveAspect = true;
                iconShadowImg.color = new Color(0f, 0f, 0f, 0.48f);
                iconShadowImg.raycastTarget = false;
                optionIconShadows[i] = iconShadowImg;

                GameObject iconGo = CreateUIGameObject("CardIcon", cardGo.transform);
                RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0.5f, 0.5f);
                iconRt.anchorMax = new Vector2(0.5f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = new Vector2(0f, 122f);
                iconRt.sizeDelta = new Vector2(62f, 62f);
                Image iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = MilestoneRewardThemeBuilder.GetBuffIconSprite(buffType);
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
                iconImg.raycastTarget = false;
                optionIcons[i] = iconImg;

                // Card Title ("ATTACK BOOST", "HEALTH BOOST", "DEFENSE BOOST")
                GameObject cTitleGo = CreateUIGameObject("CardTitle", cardGo.transform);
                RectTransform cTitleRt = cTitleGo.GetComponent<RectTransform>();
                cTitleRt.anchorMin = new Vector2(0.5f, 0.5f);
                cTitleRt.anchorMax = new Vector2(0.5f, 0.5f);
                cTitleRt.pivot = new Vector2(0.5f, 0.5f);
                cTitleRt.anchoredPosition = new Vector2(0f, 68f);
                cTitleRt.sizeDelta = new Vector2(240f, 36f);
                TextMeshProUGUI cTitleTmp = cTitleGo.AddComponent<TextMeshProUGUI>();
                cTitleTmp.text = "UPGRADE";
                cTitleTmp.fontSize = 23f;
                cTitleTmp.fontStyle = FontStyles.Bold;
                cTitleTmp.alignment = TextAlignmentOptions.Center;
                cTitleTmp.textWrappingMode = TextWrappingModes.NoWrap;
                cTitleTmp.overflowMode = TextOverflowModes.Ellipsis;
                cTitleTmp.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(cTitleTmp, Color.white, 0f);
                optionTitles[i] = cTitleTmp;

                // Card Description & Stat Calculation Preview (Current: X -> Y)
                GameObject cDescGo = CreateUIGameObject("CardDesc", cardGo.transform);
                RectTransform cDescRt = cDescGo.GetComponent<RectTransform>();
                cDescRt.anchorMin = new Vector2(0.5f, 0.5f);
                cDescRt.anchorMax = new Vector2(0.5f, 0.5f);
                cDescRt.pivot = new Vector2(0.5f, 0.5f);
                cDescRt.anchoredPosition = new Vector2(0f, 8f);
                cDescRt.sizeDelta = new Vector2(236f, 84f);
                TextMeshProUGUI cDescTmp = cDescGo.AddComponent<TextMeshProUGUI>();
                cDescTmp.text = "Description";
                cDescTmp.fontSize = 16.5f;
                cDescTmp.fontStyle = FontStyles.Normal;
                cDescTmp.lineSpacing = 4f;
                cDescTmp.alignment = TextAlignmentOptions.Center;
                cDescTmp.textWrappingMode = TextWrappingModes.Normal;
                cDescTmp.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(cDescTmp, new Color(0.95f, 0.93f, 0.88f, 1f), 0f);
                optionDescs[i] = cDescTmp;

                // Bold Gold/Amber Pixel-RPG Stat Bonus Callout ("+10 ATK", "+30 HP", "+5 DEF")
                GameObject badgeWrapGo = CreateUIGameObject("CardBadgeWrap", cardGo.transform);
                RectTransform badgeWrapRt = badgeWrapGo.GetComponent<RectTransform>();
                badgeWrapRt.anchorMin = new Vector2(0.5f, 0.5f);
                badgeWrapRt.anchorMax = new Vector2(0.5f, 0.5f);
                badgeWrapRt.pivot = new Vector2(0.5f, 0.5f);
                badgeWrapRt.anchoredPosition = new Vector2(0f, -58f);
                badgeWrapRt.sizeDelta = new Vector2(228f, 48f);

                TextMeshProUGUI badgeTmp = CreateGoldFantasyText(
                    badgeWrapGo.transform,
                    "CardBadge",
                    "+BONUS",
                    36f,
                    1.2f,
                    new Vector2(0f, -3f),
                    fantasyTitleFont,
                    out TextMeshProUGUI badgeShadowTmp);
                optionBadges[i] = badgeTmp;
                optionBadgeShadows[i] = badgeShadowTmp;

                // Beveled, Riveted Wooden "CHOOSE" Action Button with Warm Amber-Orange Hover Glow
                GameObject btnGo = CreateUIGameObject($"Btn_SelectUpgrade_{i}", cardGo.transform);
                RectTransform btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(0.5f, 0.5f);
                btnRt.anchorMax = new Vector2(0.5f, 0.5f);
                btnRt.pivot = new Vector2(0.5f, 0.5f);
                btnRt.anchoredPosition = new Vector2(0f, -124f);
                btnRt.sizeDelta = new Vector2(218f, 52f);

                CreateSoftShadow(btnGo.transform, "BtnShadow", new Vector2(-8f, -10f), new Vector2(8f, 2f), 0.72f);

                Image btnImg = btnGo.AddComponent<Image>();
                btnImg.sprite = MilestoneRewardThemeBuilder.ChooseButtonNormalSprite;
                btnImg.type = Image.Type.Sliced;
                btnImg.color = Color.white;
                btnImg.raycastTarget = true;

                Button btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = btnImg;
                btn.transition = Selectable.Transition.None;
                optionBtns[i] = btn;

                TactileButtonFeedback tactile = btnGo.AddComponent<TactileButtonFeedback>();
                tactile.Configure(1.04f, 0.95f);

                GameObject btnLabel = CreateUIGameObject("Label", btnGo.transform);
                StretchFull(btnLabel.GetComponent<RectTransform>());

                TextMeshProUGUI lblTmp = btnLabel.AddComponent<TextMeshProUGUI>();
                lblTmp.text = "CHOOSE";
                lblTmp.fontSize = 23f;
                lblTmp.fontStyle = FontStyles.Bold;
                lblTmp.characterSpacing = 1.2f;
                lblTmp.alignment = TextAlignmentOptions.Center;
                lblTmp.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(lblTmp, Color.white, 0f);

                // Hover/Focus feedback controller attached to the card so hovering anywhere on the card
                // or focusing the CHOOSE button swaps to the warm amber-orange wood glow + rim halo
                MilestoneChooseHoverFeedback hoverCtrl = cardGo.AddComponent<MilestoneChooseHoverFeedback>();
                hoverCtrl.Configure(
                    btnImg,
                    MilestoneRewardThemeBuilder.ChooseButtonNormalSprite,
                    MilestoneRewardThemeBuilder.ChooseButtonHoverSprite,
                    cardRt,
                    glowImg,
                    baseGlow);
                hoverCtrls[i] = hoverCtrl;

                MilestoneButtonSelectProxy selectProxy = btnGo.AddComponent<MilestoneButtonSelectProxy>();
                selectProxy.Bind(hoverCtrl);
            }

            // Ensure top banner plaque renders crisp above the upper wood border
            Transform topPlaque = containerGo.transform.Find("TopMilestonePlaque");
            if (topPlaque != null) topPlaque.SetAsLastSibling();

            UpgradeSelectionUI ui = panelGo.AddComponent<UpgradeSelectionUI>();
            ui.modalRoot = panelGo;
            ui.canvasGroup = cg;
            ui.cardContainer = containerRt;
            ui.headerTitleText = titleTmp;
            ui.headerTitleShadowText = titleShadowTmp;
            ui.headerTitleWrapperRect = titleWrapRt;
            ui.headerSubtitleText = subTmp;
            ui.topBannerText = bannerTmp;
            ui.optionButtons = optionBtns;
            ui.optionTitleTexts = optionTitles;
            ui.optionDescTexts = optionDescs;
            ui.optionBadgeTexts = optionBadges;
            ui.optionBgImages = optionBgs;

            for (int i = 0; i < 3; i++)
            {
                ui.optionIconImages[i] = optionIcons[i];
                ui.optionIconShadowImages[i] = optionIconShadows[i];
                ui.optionBadgeShadowTexts[i] = optionBadgeShadows[i];
                ui.optionGlowImages[i] = optionGlows[i];
                ui.optionHoverControllers[i] = hoverCtrls[i];
            }

            Instance = ui;
            panelGo.SetActive(false);
            return ui;
        }

        /// <summary>
        /// Populates and animates the 3-choice Milestone Reward modal while preserving all
        /// existing stat calculations, descriptions, and selection callbacks.
        /// </summary>
        public void DisplayUpgradePrompt(UpgradeBuffOption[] options, Action<UpgradeBuffType> callback)
        {
            if (modalRoot == null) modalRoot = gameObject;
            onSelectionMade = callback;

            EnsureTopLayerOrder();
            modalRoot.SetActive(true);

            // Update top wooden banner plaque with exact completed milestone level
            if (topBannerText != null)
            {
                int completedLevel = GetCompletedMilestoneLevel();
                topBannerText.text = completedLevel > 0
                    ? $"LEVEL {completedLevel} COMPLETE!"
                    : "MILESTONE REACHED!";
            }

            SetHeaderTitle("MILESTONE REWARD!");
            if (headerSubtitleText != null)
            {
                headerSubtitleText.text = "Choose 1 Permanent Stat Buff for your hero:";
            }

            for (int i = 0; i < options.Length && i < optionButtons.Length; i++)
            {
                UpgradeBuffOption opt = options[i];
                string cleanTitle = MilestoneRewardThemeBuilder.StripMissingGlyphEmojis(opt.title).ToUpperInvariant();
                if (string.IsNullOrEmpty(cleanTitle))
                {
                    cleanTitle = opt.type == UpgradeBuffType.AttackBoost ? "ATTACK BOOST"
                        : (opt.type == UpgradeBuffType.HealthBoost ? "HEALTH BOOST" : "DEFENSE BOOST");
                }

                if (optionTitleTexts != null && i < optionTitleTexts.Length && optionTitleTexts[i] != null)
                {
                    optionTitleTexts[i].text = cleanTitle;
                }

                if (optionDescTexts != null && i < optionDescTexts.Length && optionDescTexts[i] != null)
                {
                    optionDescTexts[i].text = MilestoneRewardThemeBuilder.StripMissingGlyphEmojis(opt.description);
                }

                string cleanBonus = MilestoneRewardThemeBuilder.StripMissingGlyphEmojis(opt.bonusValueText);
                if (optionBadgeTexts != null && i < optionBadgeTexts.Length && optionBadgeTexts[i] != null)
                {
                    optionBadgeTexts[i].text = cleanBonus;
                }
                if (optionBadgeShadowTexts[i] != null)
                {
                    optionBadgeShadowTexts[i].text = cleanBonus;
                }

                // Apply textured wooden plaque card sprite & crisp pixel-art icon for this buff type
                if (optionBgImages != null && i < optionBgImages.Length && optionBgImages[i] != null)
                {
                    optionBgImages[i].sprite = MilestoneRewardThemeBuilder.GetThemedWoodCardSprite(opt.type);
                    optionBgImages[i].type = Image.Type.Sliced;
                    optionBgImages[i].color = Color.white;
                }

                Sprite iconSprite = MilestoneRewardThemeBuilder.GetBuffIconSprite(opt.type);
                if (optionIconImages[i] != null)
                {
                    optionIconImages[i].sprite = iconSprite;
                }
                if (optionIconShadowImages[i] != null)
                {
                    optionIconShadowImages[i].sprite = iconSprite;
                }

                Color glowCol = MilestoneRewardThemeBuilder.GetBuffGlowColor(opt.type);
                if (optionHoverControllers[i] != null)
                {
                    optionHoverControllers[i].SetGlowColor(glowCol);
                    optionHoverControllers[i].ResetVisualState();
                }

                if (optionButtons != null && i < optionButtons.Length && optionButtons[i] != null)
                {
                    optionButtons[i].interactable = true;
                    optionButtons[i].onClick.RemoveAllListeners();
                    optionButtons[i].onClick.AddListener(() => OnOptionClicked(opt.type));
                }
            }

            ComputeResponsiveFitScale();
            StopAllCoroutines();
            StartCoroutine(AnimateOpenRoutine());
        }

        private void SetHeaderTitle(string title)
        {
            string clean = MilestoneRewardThemeBuilder.StripMissingGlyphEmojis(title);
            if (headerTitleText != null)
            {
                headerTitleText.text = clean;
                if (headerTitleWrapperRect != null)
                {
                    Vector2 preferred = headerTitleText.GetPreferredValues(clean);
                    headerTitleWrapperRect.sizeDelta = new Vector2(Mathf.Clamp(preferred.x + 12f, 360f, 720f), 74f);
                }
            }
            if (headerTitleShadowText != null) headerTitleShadowText.text = clean;
        }

        private static int GetCompletedMilestoneLevel()
        {
            if (GameManager.Instance == null || GameManager.Instance.CurrentPlayerData == null)
            {
                return 0;
            }

            int completed = GameManager.Instance.CurrentPlayerData.currentLevel - 1;
            if (completed > 0 && completed % 5 == 0)
            {
                return completed;
            }

            return 0;
        }

        /// <summary>
        /// Places UpgradeSelection_Panel directly above PostLevel_Panel (and right below
        /// ScreenBrightnessOverlay if present) so underlying screens never overlap or bleed through.
        /// </summary>
        private void EnsureTopLayerOrder()
        {
            if (modalRoot == null || modalRoot.transform.parent == null) return;

            Transform canvasParent = modalRoot.transform.parent;
            Transform brightnessOverlay = canvasParent.Find("ScreenBrightnessOverlay");
            modalRoot.transform.SetAsLastSibling();
            if (brightnessOverlay != null)
            {
                brightnessOverlay.SetAsLastSibling();
            }
        }

        private void ComputeResponsiveFitScale()
        {
            if (modalRoot == null || cardContainer == null)
            {
                responsiveFitScale = 1f;
                return;
            }

            RectTransform rootRt = modalRoot.GetComponent<RectTransform>();
            if (rootRt == null) return;

            Vector2 viewSize = rootRt.rect.size;
            if (viewSize.x <= 1f || viewSize.y <= 1f)
            {
                responsiveFitScale = 1f;
                return;
            }

            lastViewportSize = viewSize;
            SettingsUIThemeBuilder.FitModalToViewport(cardContainer, rootRt, BaseModalSize, TopPlaqueOverflow, 18f, 0.36f);
            responsiveFitScale = cardContainer.localScale.x;
        }

        private void OnOptionClicked(UpgradeBuffType type)
        {
            KidAudioManager.Instance?.PlayButtonClick();

            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (optionButtons[i] != null) optionButtons[i].interactable = false;
            }

            StopAllCoroutines();
            StartCoroutine(AnimateCloseRoutine(() =>
            {
                if (modalRoot != null) modalRoot.SetActive(false);
                onSelectionMade?.Invoke(type);
            }));
        }

        private IEnumerator AnimateOpenRoutine()
        {
            isAnimating = true;
            float elapsed = 0f;
            float duration = 0.32f;

            float targetScale = responsiveFitScale > 0.05f ? responsiveFitScale : 1f;
            float startScale = targetScale * 0.78f;

            if (cardContainer != null) cardContainer.localScale = Vector3.one * startScale;
            if (canvasGroup != null) canvasGroup.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);

                if (canvasGroup != null) canvasGroup.alpha = Mathf.Clamp01(t * 1.6f);
                if (cardContainer != null)
                {
                    cardContainer.localScale = Vector3.one * Mathf.Lerp(startScale, targetScale, easeOut);
                }

                yield return null;
            }

            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (cardContainer != null) cardContainer.localScale = Vector3.one * targetScale;
            isAnimating = false;
        }

        private IEnumerator AnimateCloseRoutine(Action onComplete)
        {
            isAnimating = true;
            float elapsed = 0f;
            float duration = 0.18f;
            float startScale = responsiveFitScale > 0.05f ? responsiveFitScale : 1f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (canvasGroup != null) canvasGroup.alpha = 1f - t;
                if (cardContainer != null)
                {
                    cardContainer.localScale = Vector3.one * Mathf.Lerp(startScale, startScale * 0.88f, t);
                }

                yield return null;
            }

            isAnimating = false;
            onComplete?.Invoke();
        }

        #region UI Construction Helpers

        private static TextMeshProUGUI BuildTopBannerPlaque(Transform containerParent)
        {
            GameObject plaqueGo = CreateUIGameObject("TopMilestonePlaque", containerParent);
            RectTransform rt = plaqueGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 2f);
            rt.sizeDelta = new Vector2(364f, 54f);

            CreateSoftShadow(plaqueGo.transform, "PlaqueShadow", new Vector2(-10f, -12f), new Vector2(10f, 3f), 0.78f);

            Image img = plaqueGo.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.HeaderPlaqueSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = false;

            CreateCornerRivet(plaqueGo.transform, "LeftTopRivet", new Vector2(0f, 1f), new Vector2(16f, -13f), 11f);
            CreateCornerRivet(plaqueGo.transform, "LeftBotRivet", new Vector2(0f, 0f), new Vector2(16f, 13f), 11f);
            CreateCornerRivet(plaqueGo.transform, "RightTopRivet", new Vector2(1f, 1f), new Vector2(-16f, -13f), 11f);
            CreateCornerRivet(plaqueGo.transform, "RightBotRivet", new Vector2(1f, 0f), new Vector2(-16f, 13f), 11f);

            GameObject lblGo = CreateUIGameObject("BannerLabel", plaqueGo.transform);
            RectTransform lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = new Vector2(26f, 4f);
            lblRt.offsetMax = new Vector2(-26f, -4f);

            TextMeshProUGUI tmp = lblGo.AddComponent<TextMeshProUGUI>();
            tmp.text = "MILESTONE REACHED!";
            tmp.fontSize = 26f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.characterSpacing = 1.0f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(tmp, Color.white, 0f);
            return tmp;
        }

        private static TextMeshProUGUI CreateGoldFantasyText(
            Transform parent,
            string name,
            string text,
            float fontSize,
            float letterSpacing,
            Vector2 shadowOffset,
            TMP_FontAsset fontAsset,
            out TextMeshProUGUI shadowOut)
        {
            GameObject shadowGo = CreateUIGameObject($"{name}_Shadow", parent);
            RectTransform shRt = shadowGo.GetComponent<RectTransform>();
            StretchFull(shRt);
            shRt.anchoredPosition = shadowOffset;

            TextMeshProUGUI shTmp = shadowGo.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) shTmp.font = fontAsset;
            shTmp.text = text;
            shTmp.fontSize = fontSize;
            shTmp.fontStyle = FontStyles.Bold;
            shTmp.characterSpacing = letterSpacing;
            shTmp.alignment = TextAlignmentOptions.Center;
            shTmp.textWrappingMode = TextWrappingModes.NoWrap;
            shTmp.extraPadding = true;
            shTmp.color = MilestoneRewardThemeBuilder.GoldDropShadow;
            shTmp.raycastTarget = false;
            shadowOut = shTmp;

            GameObject mainGo = CreateUIGameObject(name, parent);
            StretchFull(mainGo.GetComponent<RectTransform>());

            TextMeshProUGUI mainTmp = mainGo.AddComponent<TextMeshProUGUI>();
            if (fontAsset != null) mainTmp.font = fontAsset;
            mainTmp.text = text;
            mainTmp.fontSize = fontSize;
            mainTmp.fontStyle = FontStyles.Bold;
            mainTmp.characterSpacing = letterSpacing;
            mainTmp.alignment = TextAlignmentOptions.Center;
            mainTmp.textWrappingMode = TextWrappingModes.NoWrap;
            mainTmp.extraPadding = true;
            mainTmp.raycastTarget = false;
            mainTmp.color = Color.white;
            mainTmp.enableVertexGradient = true;
            mainTmp.colorGradient = new VertexGradient(
                MilestoneRewardThemeBuilder.GoldTop,
                MilestoneRewardThemeBuilder.GoldTop,
                MilestoneRewardThemeBuilder.GoldBottom,
                MilestoneRewardThemeBuilder.GoldBottom);

            if (mainTmp.fontSharedMaterial != null)
            {
                mainTmp.fontMaterial = new Material(mainTmp.fontSharedMaterial);
                mainTmp.outlineColor = MilestoneRewardThemeBuilder.GoldOutline;
                mainTmp.outlineWidth = 0.26f;
            }

            return mainTmp;
        }

        private static void CreateSoftShadow(Transform parent, string name, Vector2 offsetMin, Vector2 offsetMax, float alpha)
        {
            GameObject go = CreateUIGameObject(name, parent);
            go.transform.SetAsFirstSibling();
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            Image img = go.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.SoftShadowSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(1f, 1f, 1f, alpha);
            img.raycastTarget = false;
        }

        private static void CreateCornerRivet(Transform parent, string name, Vector2 anchor, Vector2 pos, float size)
        {
            GameObject go = CreateUIGameObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);

            Image img = go.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.RivetSprite;
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        private static GameObject CreateUIGameObject(string name, Transform parent)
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

        #endregion
    }

    /// <summary>
    /// Handles crisp hover/focus feedback on Milestone Reward "CHOOSE" buttons:
    /// swaps to the warm amber-orange riveted wood sprite (matching active MDAS)
    /// and illuminates the parent reward card's thematic glow border using unscaledDeltaTime.
    /// </summary>
    public class MilestoneChooseHoverFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        private Image buttonImage;
        private Sprite normalSprite;
        private Sprite hoverSprite;
        private RectTransform parentCardRect;
        private Image cardGlowImage;
        private Color targetGlowColor;

        private bool isHighlighted;
        private float glowAlpha;

        public void Configure(
            Image btnImg,
            Sprite normal,
            Sprite hover,
            RectTransform cardRect,
            Image glowImg,
            Color glowColor)
        {
            buttonImage = btnImg;
            normalSprite = normal;
            hoverSprite = hover;
            parentCardRect = cardRect;
            cardGlowImage = glowImg;
            targetGlowColor = glowColor;
            ResetVisualState();
        }

        public void SetGlowColor(Color glowColor)
        {
            targetGlowColor = glowColor;
            if (cardGlowImage != null)
            {
                cardGlowImage.color = new Color(glowColor.r, glowColor.g, glowColor.b, glowAlpha);
            }
        }

        public void ResetVisualState()
        {
            isHighlighted = false;
            glowAlpha = 0f;
            if (buttonImage != null && normalSprite != null) buttonImage.sprite = normalSprite;
            if (parentCardRect != null) parentCardRect.localScale = Vector3.one;
            if (cardGlowImage != null)
            {
                cardGlowImage.color = new Color(targetGlowColor.r, targetGlowColor.g, targetGlowColor.b, 0f);
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => SetHighlighted(true);
        public void OnPointerExit(PointerEventData eventData) => SetHighlighted(false);
        public void OnSelect(BaseEventData eventData) => SetHighlighted(true);
        public void OnDeselect(BaseEventData eventData) => SetHighlighted(false);

        private void OnDisable() => ResetVisualState();

        public void SetHighlighted(bool highlighted)
        {
            isHighlighted = highlighted;
            if (buttonImage != null)
            {
                buttonImage.sprite = isHighlighted && hoverSprite != null ? hoverSprite : normalSprite;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float goalAlpha = isHighlighted ? targetGlowColor.a : 0f;
            glowAlpha = Mathf.MoveTowards(glowAlpha, goalAlpha, dt * 6.5f);

            if (cardGlowImage != null)
            {
                cardGlowImage.color = new Color(targetGlowColor.r, targetGlowColor.g, targetGlowColor.b, glowAlpha);
            }

            if (parentCardRect != null)
            {
                Vector3 goalScale = isHighlighted ? Vector3.one * 1.032f : Vector3.one;
                parentCardRect.localScale = Vector3.Lerp(parentCardRect.localScale, goalScale, Mathf.Clamp01(dt * 14f));
            }
        }
    }

    /// <summary>
    /// Forwards keyboard/controller Select & Deselect events from the CHOOSE button
    /// to its parent card's MilestoneChooseHoverFeedback controller.
    /// </summary>
    public class MilestoneButtonSelectProxy : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        private MilestoneChooseHoverFeedback target;

        public void Bind(MilestoneChooseHoverFeedback hoverController)
        {
            target = hoverController;
        }

        public void OnSelect(BaseEventData eventData) => target?.SetHighlighted(true);
        public void OnDeselect(BaseEventData eventData) => target?.SetHighlighted(false);
    }
}
