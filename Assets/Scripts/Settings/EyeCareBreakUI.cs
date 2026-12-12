using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DigitDuelist
{
    /// <summary>
    /// Dedicated Eye Care Break Screen adhering to the 20-20-20 rule:
    /// "Look at something approximately 20 feet (6 meters) away for 20 seconds."
    /// Styled in the unified DIGIT DUELIST medieval wooden-and-felt board-game aesthetic:
    /// - Dimmed slate backdrop + soft drop shadow + beveled wood board frame with brass corner rivets
    /// - Bolted top wooden header plaque with embossed eye icon & Oswald Bold title
    /// - Recessed espresso interior with centered encouragement, 20-20-20 rule, and wooden timer card
    /// - Beveled wooden trough progress bar with emerald fill & unscaled 20s countdown
    /// - Uniform riveted wooden action buttons (MAIN MENU & locked/unlocked Continue Playing)
    /// </summary>
    public class EyeCareBreakUI : MonoBehaviour
    {
        public static EyeCareBreakUI Instance { get; private set; }

        private const float RequiredBreakSeconds = 20f;
        private static readonly Vector2 BaseCardSize = new Vector2(640f, 456f);
        private const float TopPlaqueOverflow = 26f;

        private static TMP_FontAsset cachedHeadingFont;
        private static TMP_FontAsset cachedBodyFont;

        private GameObject breakScreenRoot;
        private RectTransform cardContainer;
        private CanvasGroup canvasGroup;
        private Image progressBarFill;
        private TextMeshProUGUI timerText;
        private TextMeshProUGUI tipText;
        private Image tipIconImage;
        private Button continueButton;
        private TextMeshProUGUI continueButtonText;
        private Image continueButtonImage;
        private Image continueButtonIcon;
        private Button mainMenuButton;

        private Coroutine countdownCoroutine;
        private Action onBreakCompletedCallback;
        private Action onReturnToMenuCallback;
        private bool isCountingDown = false;
        private Vector2 lastViewportSize;

        public bool IsScreenActive => breakScreenRoot != null && breakScreenRoot.activeSelf;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            BuildUIHierarchy();
        }

        private void Update()
        {
            if (breakScreenRoot == null || !breakScreenRoot.activeInHierarchy || cardContainer == null) return;

            RectTransform rootRt = breakScreenRoot.GetComponent<RectTransform>();
            if (rootRt != null && (rootRt.rect.size - lastViewportSize).sqrMagnitude > 1f)
            {
                FitModalToViewport();
            }
        }

        /// <summary>
        /// Ensures an instance exists in the scene on the main canvas.
        /// </summary>
        public static EyeCareBreakUI EnsureInstance()
        {
            if (Instance != null) return Instance;

            EyeCareBreakUI existing = FindAnyObjectByType<EyeCareBreakUI>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            Canvas canvas = FindAnyObjectByType<Canvas>();
            GameObject hostGo = new GameObject("EyeCareBreak_System");
            if (canvas != null) hostGo.transform.SetParent(canvas.transform, false);

            Instance = hostGo.AddComponent<EyeCareBreakUI>();
            return Instance;
        }

        private static GameObject CreateUIGameObject(string name, Transform parent = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        private static void EnsureFontsLoaded()
        {
            if (cachedHeadingFont == null)
            {
                cachedHeadingFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF")
                    ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF")
                    ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }

            if (cachedBodyFont == null)
            {
                cachedBodyFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF")
                    ?? Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            }
        }

        private void BuildUIHierarchy()
        {
            if (breakScreenRoot != null) return;

            EnsureFontsLoaded();

            Transform canvasTransform = transform.parent != null && transform.parent.GetComponent<Canvas>() != null
                ? transform.parent
                : (FindAnyObjectByType<Canvas>()?.transform ?? transform);

            // 1. Root Screen Panel (fills entire canvas, dimmed backdrop matching Settings & Leave Duel modals)
            breakScreenRoot = CreateUIGameObject("EyeCareBreak_Screen", canvasTransform);
            breakScreenRoot.transform.SetAsLastSibling();

            RectTransform rootRt = breakScreenRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.sizeDelta = Vector2.zero;
            rootRt.anchoredPosition = Vector2.zero;

            canvasGroup = breakScreenRoot.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;
            canvasGroup.blocksRaycasts = true;

            Image bgScrim = breakScreenRoot.AddComponent<Image>();
            bgScrim.color = SettingsUIThemeBuilder.PauseBackdropDimmer;
            bgScrim.raycastTarget = true;

            // Subtle ambient nature art overlay at low opacity so the wooden board stays calm and legible
            Sprite natureBg = Resources.Load<Sprite>("Background/Plains_1") ?? Resources.Load<Sprite>("Background/Forest_2");
            if (natureBg != null)
            {
                GameObject bgArtGo = CreateUIGameObject("NatureBackdrop", breakScreenRoot.transform);
                RectTransform artRt = bgArtGo.GetComponent<RectTransform>();
                artRt.anchorMin = Vector2.zero;
                artRt.anchorMax = Vector2.one;
                artRt.sizeDelta = Vector2.zero;

                Image artImg = bgArtGo.AddComponent<Image>();
                artImg.sprite = natureBg;
                artImg.preserveAspect = false;
                artImg.color = new Color(0.32f, 0.44f, 0.38f, 0.18f);
                artImg.raycastTarget = false;
            }

            // 2. Central Wooden Board Modal Container
            GameObject cardGo = CreateUIGameObject("EyeCareCard", breakScreenRoot.transform);
            cardContainer = cardGo.GetComponent<RectTransform>();
            cardContainer.anchorMin = new Vector2(0.5f, 0.5f);
            cardContainer.anchorMax = new Vector2(0.5f, 0.5f);
            cardContainer.pivot = new Vector2(0.5f, 0.5f);
            cardContainer.anchoredPosition = Vector2.zero;
            cardContainer.sizeDelta = BaseCardSize;

            // Soft drop shadow behind outer modal frame
            GameObject shadowGo = CreateUIGameObject("ModalShadow", cardGo.transform);
            RectTransform shadowRt = shadowGo.GetComponent<RectTransform>();
            shadowRt.anchorMin = Vector2.zero;
            shadowRt.anchorMax = Vector2.one;
            shadowRt.offsetMin = new Vector2(-18f, -24f);
            shadowRt.offsetMax = new Vector2(18f, 10f);
            Image shadowImg = shadowGo.AddComponent<Image>();
            shadowImg.sprite = SettingsUIThemeBuilder.SoftShadowSprite;
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = new Color(1f, 1f, 1f, 0.78f);
            shadowImg.raycastTarget = false;

            // Outer warm beveled wooden board frame
            Image cardFrameImg = cardGo.AddComponent<Image>();
            cardFrameImg.sprite = SettingsUIThemeBuilder.OuterFrameSprite;
            cardFrameImg.type = Image.Type.Sliced;
            cardFrameImg.color = Color.white;
            cardFrameImg.raycastTarget = true;

            // Recessed espresso interior (#261409)
            GameObject innerGo = CreateUIGameObject("CardInner", cardGo.transform);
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

            // Corner brass rivets matching Settings & Leave Duel modals
            CreateCornerRivet(cardGo.transform, "Rivet_TL", new Vector2(0f, 1f), new Vector2(22f, -22f));
            CreateCornerRivet(cardGo.transform, "Rivet_TR", new Vector2(1f, 1f), new Vector2(-22f, -22f));
            CreateCornerRivet(cardGo.transform, "Rivet_BL", new Vector2(0f, 0f), new Vector2(22f, 22f));
            CreateCornerRivet(cardGo.transform, "Rivet_BR", new Vector2(1f, 0f), new Vector2(-22f, 22f));

            // 3. Structured Vertical Content Column inside Recessed Interior (balanced spacing, zero dead gaps)
            GameObject contentColGo = CreateUIGameObject("ContentColumn", innerGo.transform);
            RectTransform contentColRt = contentColGo.GetComponent<RectTransform>();
            contentColRt.anchorMin = Vector2.zero;
            contentColRt.anchorMax = Vector2.one;
            contentColRt.offsetMin = Vector2.zero;
            contentColRt.offsetMax = Vector2.zero;

            VerticalLayoutGroup colLayout = contentColGo.AddComponent<VerticalLayoutGroup>();
            colLayout.childAlignment = TextAnchor.UpperCenter;
            colLayout.padding = new RectOffset(28, 28, 42, 22);
            colLayout.spacing = 14f;
            colLayout.childControlWidth = true;
            colLayout.childControlHeight = false;
            colLayout.childForceExpandWidth = true;
            colLayout.childForceExpandHeight = false;

            // 3a. Encouragement Subtitle
            GameObject subGo = CreateUIGameObject("EncouragementText", contentColGo.transform);
            LayoutElement subLe = subGo.AddComponent<LayoutElement>();
            subLe.preferredHeight = 28f;
            subLe.minHeight = 28f;

            TextMeshProUGUI subTmp = subGo.AddComponent<TextMeshProUGUI>();
            if (cachedBodyFont != null) subTmp.font = cachedBodyFont;
            subTmp.text = "Great job, little warrior! Your eyes deserve a little rest.";
            subTmp.fontSize = 20f;
            subTmp.fontStyle = FontStyles.Bold;
            subTmp.alignment = TextAlignmentOptions.Center;
            subTmp.color = SettingsUIThemeBuilder.ToggleKnobFace; // #F5E0A3 warm cream-gold
            subTmp.extraPadding = true;
            subTmp.raycastTarget = false;

            // 3b. 20-20-20 Rule Instruction
            GameObject ruleGo = CreateUIGameObject("RuleExplanationText", contentColGo.transform);
            LayoutElement ruleLe = ruleGo.AddComponent<LayoutElement>();
            ruleLe.preferredHeight = 50f;
            ruleLe.minHeight = 50f;

            TextMeshProUGUI ruleTmp = ruleGo.AddComponent<TextMeshProUGUI>();
            if (cachedBodyFont != null) ruleTmp.font = cachedBodyFont;
            ruleTmp.text = "Look at something approximately <b>20 feet (6 meters) away</b>\nfor <b>20 seconds</b>. Look out a window or across the room!";
            ruleTmp.fontSize = 17.5f;
            ruleTmp.alignment = TextAlignmentOptions.Center;
            ruleTmp.textWrappingMode = TextWrappingModes.Normal;
            ruleTmp.color = Color.white;
            ruleTmp.extraPadding = true;
            ruleTmp.raycastTarget = false;

            // 3c. Inner Wooden Plank Timer Container
            GameObject timerBoxGo = CreateUIGameObject("TimerContainer", contentColGo.transform);
            LayoutElement timerLe = timerBoxGo.AddComponent<LayoutElement>();
            timerLe.preferredHeight = 108f;
            timerLe.minHeight = 108f;

            Image timerBoxBg = timerBoxGo.AddComponent<Image>();
            timerBoxBg.sprite = SettingsUIThemeBuilder.PlankCardSprite;
            timerBoxBg.type = Image.Type.Sliced;
            timerBoxBg.color = Color.white;
            timerBoxBg.raycastTarget = false;

            // Countdown Heading ("Resting Eyes: 20s")
            GameObject timerTextGo = CreateUIGameObject("CountdownLabel", timerBoxGo.transform);
            RectTransform timerTextRt = timerTextGo.GetComponent<RectTransform>();
            timerTextRt.anchorMin = new Vector2(0.5f, 1f);
            timerTextRt.anchorMax = new Vector2(0.5f, 1f);
            timerTextRt.pivot = new Vector2(0.5f, 1f);
            timerTextRt.anchoredPosition = new Vector2(0f, -12f);
            timerTextRt.sizeDelta = new Vector2(510f, 44f);

            timerText = timerTextGo.AddComponent<TextMeshProUGUI>();
            if (cachedHeadingFont != null) timerText.font = cachedHeadingFont;
            timerText.text = "Resting Eyes: <b>20s</b>";
            timerText.fontSize = 31f;
            timerText.fontStyle = FontStyles.Bold;
            timerText.characterSpacing = 0.8f;
            timerText.alignment = TextAlignmentOptions.Center;
            timerText.color = Color.white;
            timerText.extraPadding = true;
            timerText.raycastTarget = false;

            // Beveled Wooden Progress Bar Trough + Emerald Fill
            GameObject barBgGo = CreateUIGameObject("ProgressBarBg", timerBoxGo.transform);
            RectTransform barBgRt = barBgGo.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0.5f, 0f);
            barBgRt.anchorMax = new Vector2(0.5f, 0f);
            barBgRt.pivot = new Vector2(0.5f, 0f);
            barBgRt.anchoredPosition = new Vector2(0f, 16f);
            barBgRt.sizeDelta = new Vector2(490f, 24f);

            Image barBgImg = barBgGo.AddComponent<Image>();
            barBgImg.sprite = SettingsUIThemeBuilder.WoodenBarTroughSprite;
            barBgImg.type = Image.Type.Sliced;
            barBgImg.color = Color.white;
            barBgImg.raycastTarget = false;

            GameObject barFillGo = CreateUIGameObject("ProgressBarFill", barBgGo.transform);
            RectTransform barFillRt = barFillGo.GetComponent<RectTransform>();
            barFillRt.anchorMin = Vector2.zero;
            barFillRt.anchorMax = Vector2.one;
            barFillRt.offsetMin = new Vector2(4f, 4f);
            barFillRt.offsetMax = new Vector2(-4f, -4f);

            progressBarFill = barFillGo.AddComponent<Image>();
            progressBarFill.sprite = SettingsUIThemeBuilder.HpGreenFillSprite;
            progressBarFill.color = Color.white;
            progressBarFill.type = Image.Type.Filled;
            progressBarFill.fillMethod = Image.FillMethod.Horizontal;
            progressBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressBarFill.fillAmount = 0f;
            progressBarFill.raycastTarget = false;

            // 3d. Calming Eye Comfort Tip Row (Sparkle Sprite Icon + Clean Text, zero emojis)
            GameObject tipRowGo = CreateUIGameObject("EyeTipRow", contentColGo.transform);
            LayoutElement tipRowLe = tipRowGo.AddComponent<LayoutElement>();
            tipRowLe.preferredHeight = 34f;
            tipRowLe.minHeight = 34f;

            HorizontalLayoutGroup tipHlg = tipRowGo.AddComponent<HorizontalLayoutGroup>();
            tipHlg.childAlignment = TextAnchor.MiddleCenter;
            tipHlg.spacing = 8f;
            tipHlg.padding = new RectOffset(8, 8, 0, 0);
            tipHlg.childControlWidth = false;
            tipHlg.childControlHeight = false;
            tipHlg.childForceExpandWidth = false;
            tipHlg.childForceExpandHeight = false;

            GameObject tipIconGo = CreateUIGameObject("TipIcon", tipRowGo.transform);
            tipIconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(20f, 20f);
            tipIconImage = tipIconGo.AddComponent<Image>();
            tipIconImage.sprite = SettingsUIThemeBuilder.GetIconSprite(SettingsUIThemeBuilder.SettingIconType.Sparkle);
            tipIconImage.preserveAspect = true;
            tipIconImage.color = SettingsUIThemeBuilder.IconGoldenTan;
            tipIconImage.raycastTarget = false;

            GameObject tipGo = CreateUIGameObject("EyeTipText", tipRowGo.transform);
            tipGo.GetComponent<RectTransform>().sizeDelta = new Vector2(500f, 32f);

            tipText = tipGo.AddComponent<TextMeshProUGUI>();
            if (cachedBodyFont != null) tipText.font = cachedBodyFont;
            tipText.text = "<i>Tip: Blink softly, roll your eyes gently, and take a deep breath.</i>";
            tipText.fontSize = 15.5f;
            tipText.alignment = TextAlignmentOptions.Center;
            tipText.textWrappingMode = TextWrappingModes.NoWrap;
            tipText.overflowMode = TextOverflowModes.Ellipsis;
            tipText.color = SettingsUIThemeBuilder.ToggleKnobFace;
            tipText.extraPadding = true;
            tipText.raycastTarget = false;

            ContentSizeFitter tipTextFitter = tipGo.AddComponent<ContentSizeFitter>();
            tipTextFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            tipTextFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            // 3e. Uniform Action Buttons Row (Strictly aligned, uniform height, matching game's wooden buttons)
            GameObject btnRowGo = CreateUIGameObject("ButtonRow", contentColGo.transform);
            LayoutElement btnRowLe = btnRowGo.AddComponent<LayoutElement>();
            btnRowLe.preferredHeight = 64f;
            btnRowLe.minHeight = 64f;

            HorizontalLayoutGroup btnHlg = btnRowGo.AddComponent<HorizontalLayoutGroup>();
            btnHlg.childAlignment = TextAnchor.MiddleCenter;
            btnHlg.spacing = 16f;
            btnHlg.padding = new RectOffset(0, 0, 4, 0);
            btnHlg.childControlWidth = false;
            btnHlg.childControlHeight = false;
            btnHlg.childForceExpandWidth = false;
            btnHlg.childForceExpandHeight = false;

            const float uniformBtnHeight = 58f;

            // Left Button: MAIN MENU (always enabled, stone-wood block with BackArrow icon)
            GameObject menuBtnGo = CreateStyledButton(
                btnRowGo.transform,
                "Btn_EyeCareMenu",
                "MAIN MENU",
                new Vector2(214f, uniformBtnHeight),
                SettingsUIThemeBuilder.StoneWoodBlockSprite,
                SettingsUIThemeBuilder.SettingIconType.BackArrow,
                out Button menuBtn,
                out _,
                out _,
                out _);
            mainMenuButton = menuBtn;
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);

            // Right Button: Continue Playing (starts locked during countdown with Clock icon)
            GameObject contBtnGo = CreateStyledButton(
                btnRowGo.transform,
                "Btn_ContinuePlaying",
                "Resting Eyes... (20s)",
                new Vector2(306f, uniformBtnHeight),
                SettingsUIThemeBuilder.AgedWoodPlankSprite,
                SettingsUIThemeBuilder.SettingIconType.Clock,
                out continueButton,
                out continueButtonImage,
                out continueButtonIcon,
                out continueButtonText);
            continueButton.interactable = false;
            continueButton.onClick.AddListener(OnContinueClicked);

            // 4. Bolted Wooden Header Plaque overlapping top frame ("TIME FOR AN EYE CARE BREAK!")
            BuildHeaderPlaque(cardGo.transform);

            LayoutRebuilder.ForceRebuildLayoutImmediate(cardContainer);
            FitModalToViewport();
            breakScreenRoot.SetActive(false);
        }

        private void BuildHeaderPlaque(Transform cardParent)
        {
            GameObject plaqueGo = CreateUIGameObject("HeaderBanner", cardParent);
            RectTransform plaqueRt = plaqueGo.GetComponent<RectTransform>();
            plaqueRt.anchorMin = new Vector2(0.5f, 1f);
            plaqueRt.anchorMax = new Vector2(0.5f, 1f);
            plaqueRt.pivot = new Vector2(0.5f, 0.5f);
            plaqueRt.anchoredPosition = new Vector2(0f, -6f);
            plaqueRt.sizeDelta = new Vector2(516f, 64f);

            Image plaqueImg = plaqueGo.AddComponent<Image>();
            plaqueImg.sprite = SettingsUIThemeBuilder.HeaderPlaqueSprite;
            plaqueImg.type = Image.Type.Sliced;
            plaqueImg.color = Color.white;
            plaqueImg.raycastTarget = false;

            GameObject rowGo = CreateUIGameObject("HeaderContent", plaqueGo.transform);
            RectTransform rowRt = rowGo.GetComponent<RectTransform>();
            rowRt.anchorMin = Vector2.zero;
            rowRt.anchorMax = Vector2.one;
            rowRt.offsetMin = new Vector2(18f, 4f);
            rowRt.offsetMax = new Vector2(-18f, -4f);

            HorizontalLayoutGroup hlg = rowGo.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 12f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Left Eye Icon Sprite
            GameObject iconGo = CreateUIGameObject("HeaderEyeIcon", rowGo.transform);
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(28f, 28f);
            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = SettingsUIThemeBuilder.GetIconSprite(SettingsUIThemeBuilder.SettingIconType.Eye);
            iconImg.preserveAspect = true;
            iconImg.color = SettingsUIThemeBuilder.ToggleKnobFace;
            iconImg.raycastTarget = false;

            // Title Text
            GameObject titleGo = CreateUIGameObject("TitleText", rowGo.transform);
            titleGo.GetComponent<RectTransform>().sizeDelta = new Vector2(410f, 44f);
            TextMeshProUGUI titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
            if (cachedHeadingFont != null) titleTmp.font = cachedHeadingFont;
            titleTmp.text = "TIME FOR AN EYE CARE BREAK!";
            titleTmp.fontSize = 27f;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.characterSpacing = 1.2f;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.textWrappingMode = TextWrappingModes.NoWrap;
            titleTmp.color = Color.white;
            titleTmp.extraPadding = true;
            titleTmp.raycastTarget = false;

            ContentSizeFitter csf = titleGo.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            plaqueGo.transform.SetAsLastSibling();
        }

        private GameObject CreateStyledButton(
            Transform parent,
            string name,
            string label,
            Vector2 size,
            Sprite plankSprite,
            SettingsUIThemeBuilder.SettingIconType iconType,
            out Button buttonOut,
            out Image bgImageOut,
            out Image iconImageOut,
            out TextMeshProUGUI labelOut)
        {
            GameObject btnGo = CreateUIGameObject(name, parent);
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.sizeDelta = size;

            LayoutElement le = btnGo.AddComponent<LayoutElement>();
            le.preferredWidth = size.x;
            le.minWidth = size.x;
            le.preferredHeight = size.y;
            le.minHeight = size.y;

            // Soft drop shadow matching MainMenuUI & InGameExitDialog
            GameObject shGo = CreateUIGameObject("PlankShadow", btnGo.transform);
            RectTransform shRt = shGo.GetComponent<RectTransform>();
            shRt.anchorMin = Vector2.zero;
            shRt.anchorMax = Vector2.one;
            shRt.offsetMin = new Vector2(-8f, -10f);
            shRt.offsetMax = new Vector2(8f, 2f);
            Image shImg = shGo.AddComponent<Image>();
            shImg.sprite = SettingsUIThemeBuilder.SoftShadowSprite;
            shImg.type = Image.Type.Sliced;
            shImg.color = new Color(1f, 1f, 1f, 0.72f);
            shImg.raycastTarget = false;

            bgImageOut = btnGo.AddComponent<Image>();
            bgImageOut.sprite = plankSprite;
            bgImageOut.type = Image.Type.Sliced;
            bgImageOut.color = Color.white;
            bgImageOut.raycastTarget = true;

            buttonOut = btnGo.AddComponent<Button>();
            buttonOut.targetGraphic = bgImageOut;
            buttonOut.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = buttonOut.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = SettingsUIThemeBuilder.ButtonHoverTint;
            cb.pressedColor = new Color(0.88f, 0.80f, 0.74f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.68f, 0.65f, 0.62f, 0.85f);
            cb.fadeDuration = 0.08f;
            buttonOut.colors = cb;

            TactileButtonFeedback fb = btnGo.AddComponent<TactileButtonFeedback>();
            fb.Configure(1.02f, 0.95f);

            // Centered Icon + Label Row
            GameObject contentGo = CreateUIGameObject("ContentGroup", btnGo.transform);
            RectTransform contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0.5f, 0.5f);
            contentRt.anchorMax = new Vector2(0.5f, 0.5f);
            contentRt.pivot = new Vector2(0.5f, 0.5f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(size.x - 24f, size.y);

            HorizontalLayoutGroup hlg = contentGo.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 10f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            GameObject iconGo = CreateUIGameObject("Icon", contentGo.transform);
            iconGo.GetComponent<RectTransform>().sizeDelta = new Vector2(22f, 22f);
            iconImageOut = iconGo.AddComponent<Image>();
            iconImageOut.sprite = SettingsUIThemeBuilder.GetIconSprite(iconType);
            iconImageOut.preserveAspect = true;
            iconImageOut.color = Color.white;
            iconImageOut.raycastTarget = false;

            GameObject lblGo = CreateUIGameObject("Label", contentGo.transform);
            lblGo.GetComponent<RectTransform>().sizeDelta = new Vector2(size.x - 64f, 36f);
            labelOut = lblGo.AddComponent<TextMeshProUGUI>();
            if (cachedBodyFont != null) labelOut.font = cachedBodyFont;
            labelOut.text = label;
            labelOut.fontSize = 19f;
            labelOut.fontStyle = FontStyles.Bold;
            labelOut.alignment = TextAlignmentOptions.Center;
            labelOut.textWrappingMode = TextWrappingModes.NoWrap;
            labelOut.overflowMode = TextOverflowModes.Ellipsis;
            labelOut.color = Color.white;
            labelOut.extraPadding = true;
            labelOut.raycastTarget = false;

            ContentSizeFitter lblFitter = lblGo.AddComponent<ContentSizeFitter>();
            lblFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            lblFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;

            return btnGo;
        }

        private static void CreateCornerRivet(Transform parent, string name, Vector2 anchor, Vector2 pos)
        {
            GameObject go = CreateUIGameObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(13f, 13f);

            Image img = go.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.RivetSprite;
            img.color = Color.white;
            img.raycastTarget = false;
        }

        private void FitModalToViewport()
        {
            if (breakScreenRoot == null || cardContainer == null) return;
            RectTransform rootRt = breakScreenRoot.GetComponent<RectTransform>();
            if (rootRt == null || rootRt.rect.width <= 1f) return;

            lastViewportSize = rootRt.rect.size;
            SettingsUIThemeBuilder.FitModalToViewport(cardContainer, rootRt, BaseCardSize, TopPlaqueOverflow, 12f, 0.36f);

            SettingsUIThemeBuilder.GetCanvasSafePadding(rootRt, out float safeLeft, out float safeRight, out float safeTop, out float safeBottom);
            cardContainer.anchoredPosition = new Vector2((safeLeft - safeRight) * 0.5f, (safeBottom - safeTop) * 0.5f);
        }

        /// <summary>
        /// Displays the Eye Care Break screen, begins 20s unscaled countdown,
        /// and disables the continue button until timer reaches zero.
        /// </summary>
        public void ShowBreakScreen(Action onCompleted, Action onMenuExit)
        {
            BuildUIHierarchy();

            onBreakCompletedCallback = onCompleted;
            onReturnToMenuCallback = onMenuExit;

            breakScreenRoot.SetActive(true);
            UIManager.EnsureModalLayerOrder(breakScreenRoot.transform);
            LayoutRebuilder.ForceRebuildLayoutImmediate(cardContainer);
            FitModalToViewport();

            if (countdownCoroutine != null) StopCoroutine(countdownCoroutine);
            countdownCoroutine = StartCoroutine(BreakCountdownRoutine());
        }

        private IEnumerator BreakCountdownRoutine()
        {
            isCountingDown = true;
            float remaining = RequiredBreakSeconds;

            // Reset UI state to locked wooden plank
            if (continueButton != null) continueButton.interactable = false;
            if (continueButtonImage != null)
            {
                continueButtonImage.sprite = SettingsUIThemeBuilder.AgedWoodPlankSprite;
                continueButtonImage.color = new Color(0.82f, 0.78f, 0.74f, 0.90f);
            }
            if (continueButtonIcon != null)
            {
                continueButtonIcon.sprite = SettingsUIThemeBuilder.GetIconSprite(SettingsUIThemeBuilder.SettingIconType.Clock);
                continueButtonIcon.color = new Color(1f, 1f, 1f, 0.75f);
            }
            if (continueButtonText != null)
            {
                continueButtonText.color = new Color(1f, 1f, 1f, 0.80f);
            }
            if (tipIconImage != null)
            {
                tipIconImage.sprite = SettingsUIThemeBuilder.GetIconSprite(SettingsUIThemeBuilder.SettingIconType.Sparkle);
                tipIconImage.color = SettingsUIThemeBuilder.IconGoldenTan;
            }
            if (progressBarFill != null) progressBarFill.fillAmount = 0f;

            string[] calmTips = new string[]
            {
                "<i>Tip: Look out a window or at the farthest corner of the room.</i>",
                "<i>Tip: Blink softly 5 times to refresh your eyes.</i>",
                "<i>Tip: Take a deep breath and relax your shoulders.</i>",
                "<i>Tip: Looking far away relaxes your eye focus muscles!</i>"
            };

            int tipIndex = 0;
            float tipTimer = 0f;
            if (tipText != null) tipText.text = calmTips[0];

            while (remaining > 0f)
            {
                // Must use unscaledDeltaTime because gameplay may be paused (timeScale = 0)
                float delta = Time.unscaledDeltaTime;
                remaining -= delta;
                if (remaining < 0f) remaining = 0f;

                float progress = 1f - (remaining / RequiredBreakSeconds);
                if (progressBarFill != null) progressBarFill.fillAmount = progress;

                int secondsInt = Mathf.CeilToInt(remaining);
                if (timerText != null)
                {
                    timerText.text = $"Resting Eyes: <b>{secondsInt}s</b>";
                }

                if (continueButtonText != null)
                {
                    continueButtonText.text = $"Resting Eyes... ({secondsInt}s)";
                }

                tipTimer += delta;
                if (tipTimer >= 5f)
                {
                    tipTimer = 0f;
                    tipIndex = (tipIndex + 1) % calmTips.Length;
                    if (tipText != null) tipText.text = calmTips[tipIndex];
                }

                yield return null;
            }

            // Countdown Complete! Unlock button with unified mossy-felt wooden plank feedback
            isCountingDown = false;
            if (progressBarFill != null) progressBarFill.fillAmount = 1f;

            if (timerText != null)
            {
                timerText.text = "<b>EYES RESTED & READY!</b>";
            }

            if (tipText != null)
            {
                tipText.text = "<b>Awesome job! You are ready to continue your adventure!</b>";
            }

            if (continueButton != null)
            {
                continueButton.interactable = true;
            }

            if (continueButtonImage != null)
            {
                continueButtonImage.sprite = SettingsUIThemeBuilder.WoodFeltSavePlankSprite;
                continueButtonImage.color = Color.white;
            }

            if (continueButtonIcon != null)
            {
                continueButtonIcon.sprite = SettingsUIThemeBuilder.GetIconSprite(SettingsUIThemeBuilder.SettingIconType.Sparkle);
                continueButtonIcon.color = Color.white;
            }

            if (continueButtonText != null)
            {
                continueButtonText.text = "CONTINUE PLAYING";
                continueButtonText.color = Color.white;
            }

            // Play rewarding chime if audio manager available
            KidAudioManager.Instance?.PlayCorrectAnswer();

            countdownCoroutine = null;
        }

        private void OnContinueClicked()
        {
            if (isCountingDown) return;

            KidAudioManager.Instance?.PlayButtonClick();
            CloseScreen();
            onBreakCompletedCallback?.Invoke();
        }

        private void OnMainMenuClicked()
        {
            KidAudioManager.Instance?.PlayButtonClick();
            if (countdownCoroutine != null) StopCoroutine(countdownCoroutine);
            CloseScreen();
            onReturnToMenuCallback?.Invoke();
        }

        public void CloseScreen()
        {
            if (breakScreenRoot != null)
            {
                breakScreenRoot.SetActive(false);
            }
        }
    }
}
