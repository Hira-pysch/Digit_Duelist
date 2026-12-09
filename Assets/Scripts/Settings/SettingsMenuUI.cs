using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DigitDuelist
{
    /// <summary>
    /// Builds and drives the tactile medieval wooden-and-felt board-game Settings Menu.
    /// Preserves all existing SettingsManager, EyeCareReminderManager, GameManager, and
    /// KidAudioManager bindings while rendering procedural 9-slice wooden planks, embossed
    /// golden-tan icons, animated cream-gold pill toggle switches, wooden sliders/steppers,
    /// and a recessed mossy-olive felt footer with a pill-shaped "Close" button.
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        public static SettingsMenuUI Instance { get; private set; }

        private const float BaseCardWidth = 560f;
        private const float BaseCardHeight = 740f;
        private const float TopPlaqueOverflow = 22f;

        // Structural references
        private GameObject settingsRootPanel;
        private CanvasGroup modalCanvasGroup;
        private RectTransform cardContainer;
        private ScrollRect settingsScrollRect;
        private Vector2 lastViewportSize;
        private float currentFitScale = 1f;
        private bool isAnimating;
        private bool isClosing;
        private bool isInBattleContext;
        private Action onCloseCallback;
        private Coroutine transitionCoroutine;

        // Battle-context guarded Preview button
        private Button previewEyeBreakButton;
        private CanvasGroup previewEyeBreakGroup;
        private ShadowedText previewEyeBreakLabel;

        public bool IsOpen => settingsRootPanel != null && settingsRootPanel.activeSelf;
        public bool IsInBattleContext => isInBattleContext;

        // Audio Controls
        private WoodenPillToggle toggleMusic;
        private Slider sliderMusic;
        private ShadowedText labelMusicPercent;
        private CanvasGroup musicSliderGroup;

        private WoodenPillToggle toggleSfx;
        private Slider sliderSfx;
        private ShadowedText labelSfxPercent;
        private CanvasGroup sfxSliderGroup;

        // Eye Care Controls
        private WoodenPillToggle toggleEyeCare;
        private StepperOption[] intervalOptions;
        private WoodenPillToggle toggleEyeSound;
        private WoodenPillToggle toggleAutoPause;

        // Display & Comfort Controls
        private Slider sliderBrightness;
        private ShadowedText labelBrightnessPercent;
        private StepperOption[] uiScaleOptions;
        private StepperOption[] textSizeOptions;
        private WoodenPillToggle toggleReduceEffects;

        // Reduced Flashing Control
        private WoodenPillToggle toggleReduceFlashing;

        private struct ShadowedText
        {
            public TextMeshProUGUI main;
            public TextMeshProUGUI shadow;

            public void SetText(string value)
            {
                if (main != null) main.text = value;
                if (shadow != null) shadow.text = value;
            }

            public void SetColor(Color color)
            {
                if (main != null) main.color = color;
            }
        }

        private struct StepperOption
        {
            public Button button;
            public Image background;
            public ShadowedText label;
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            settingsRootPanel = gameObject;
            BuildSettingsUI();
        }

        private void OnEnable()
        {
            SyncUIFromSettings(immediate: true);
            UpdateBattleContextGuards();
            FitModalToViewport();
            if (settingsScrollRect != null)
            {
                settingsScrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void Update()
        {
            // Keep modal cleanly framed across screen resizes, aspect changes, or UI Scale changes
            if (isAnimating) return;
            RectTransform rootRt = settingsRootPanel != null ? settingsRootPanel.GetComponent<RectTransform>() : null;
            if (rootRt != null)
            {
                Vector2 currentSize = rootRt.rect.size;
                if ((currentSize - lastViewportSize).sqrMagnitude > 1f)
                {
                    FitModalToViewport();
                }
            }
        }

        public static SettingsMenuUI EnsureInstance(GameObject panelGo)
        {
            if (panelGo == null) return null;
            SettingsMenuUI ui = panelGo.GetComponent<SettingsMenuUI>();
            if (ui == null) ui = panelGo.AddComponent<SettingsMenuUI>();
            return ui;
        }

        /// <summary>
        /// Opens the reusable Settings modal for either Main Menu or Mid-Battle context.
        /// Guarantees top-layer sorting above the battle HUD (and below ScreenBrightnessOverlay),
        /// applies battle-safe guards (disables Eye Break Preview during duels), and animates
        /// using unscaledDeltaTime while respecting the Calm Transitions setting.
        /// </summary>
        public void OpenSettings(bool isInBattle, Action onClose = null)
        {
            if (settingsRootPanel == null) settingsRootPanel = gameObject;

            isInBattleContext = isInBattle;
            onCloseCallback = onClose;
            isClosing = false;

            settingsRootPanel.SetActive(true);
            UIManager.EnsureModalLayerOrder(settingsRootPanel.transform);

            if (modalCanvasGroup == null)
            {
                modalCanvasGroup = settingsRootPanel.GetComponent<CanvasGroup>();
                if (modalCanvasGroup == null) modalCanvasGroup = settingsRootPanel.AddComponent<CanvasGroup>();
            }
            modalCanvasGroup.blocksRaycasts = true;
            modalCanvasGroup.interactable = true;

            SyncUIFromSettings(immediate: true);
            UpdateBattleContextGuards();
            FitModalToViewport();

            if (settingsScrollRect != null)
            {
                settingsScrollRect.verticalNormalizedPosition = 1f;
            }

            if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
            transitionCoroutine = StartCoroutine(AnimateOpenRoutine());
        }

        /// <summary>
        /// Closes the Settings modal cleanly with unscaled animation and invokes the registered
        /// return callback (returning to Pause/Leave Duel modal without unpausing combat, or to Main Menu).
        /// </summary>
        public void CloseSettings()
        {
            if (isClosing) return;
            if (settingsRootPanel == null) settingsRootPanel = gameObject;

            Action callback = onCloseCallback;
            onCloseCallback = null;

            if (!settingsRootPanel.activeSelf)
            {
                if (callback != null) callback.Invoke();
                else GameManager.Instance?.CloseSettings();
                return;
            }

            isClosing = true;
            if (modalCanvasGroup != null)
            {
                modalCanvasGroup.interactable = false;
            }

            if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
            transitionCoroutine = StartCoroutine(AnimateCloseRoutine(() =>
            {
                isClosing = false;
                if (settingsRootPanel != null) settingsRootPanel.SetActive(false);
                if (modalCanvasGroup != null)
                {
                    modalCanvasGroup.alpha = 1f;
                    modalCanvasGroup.interactable = true;
                }

                if (callback != null)
                {
                    callback.Invoke();
                }
                else
                {
                    GameManager.Instance?.CloseSettings();
                }
            }));
        }

        /// <summary>
        /// Immediately hides the Settings panel without animation or firing callbacks (used on hard state resets).
        /// </summary>
        public void CloseImmediate()
        {
            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
                transitionCoroutine = null;
            }
            isAnimating = false;
            isClosing = false;
            onCloseCallback = null;
            isInBattleContext = false;
            if (settingsRootPanel != null) settingsRootPanel.SetActive(false);
            if (modalCanvasGroup != null)
            {
                modalCanvasGroup.alpha = 1f;
                modalCanvasGroup.interactable = true;
            }
        }

        private void UpdateBattleContextGuards()
        {
            if (previewEyeBreakButton != null)
            {
                previewEyeBreakButton.interactable = !isInBattleContext;
            }
            if (previewEyeBreakGroup != null)
            {
                previewEyeBreakGroup.alpha = isInBattleContext ? 0.48f : 1f;
            }
            previewEyeBreakLabel.SetText(isInBattleContext ? "In Duel" : "Preview");
        }

        private static bool UseCalmTransitions()
        {
            SettingsManager sm = SettingsManager.Instance;
            return sm != null && sm.ReduceScreenEffects;
        }

        private IEnumerator AnimateOpenRoutine()
        {
            isAnimating = true;
            bool calm = UseCalmTransitions();
            float elapsed = 0f;
            float duration = calm ? 0.16f : 0.20f;

            Vector3 endScale = Vector3.one * currentFitScale;
            Vector3 startScale = calm ? endScale : Vector3.one * (0.90f * currentFitScale);

            if (cardContainer != null) cardContainer.localScale = startScale;
            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (modalCanvasGroup != null) modalCanvasGroup.alpha = calm ? t : Mathf.Clamp01(t * 1.45f);
                if (!calm && cardContainer != null)
                {
                    float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);
                    cardContainer.localScale = Vector3.Lerp(startScale, endScale, easeOut);
                }

                yield return null;
            }

            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 1f;
            if (cardContainer != null) cardContainer.localScale = endScale;
            isAnimating = false;
            transitionCoroutine = null;
        }

        private IEnumerator AnimateCloseRoutine(Action onComplete)
        {
            isAnimating = true;
            bool calm = UseCalmTransitions();
            float elapsed = 0f;
            float duration = calm ? 0.14f : 0.15f;

            Vector3 startScale = Vector3.one * currentFitScale;
            Vector3 endScale = calm ? startScale : Vector3.one * (0.92f * currentFitScale);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (modalCanvasGroup != null) modalCanvasGroup.alpha = 1f - t;
                if (!calm && cardContainer != null)
                {
                    cardContainer.localScale = Vector3.Lerp(startScale, endScale, t);
                }

                yield return null;
            }

            if (modalCanvasGroup != null) modalCanvasGroup.alpha = 0f;
            isAnimating = false;
            transitionCoroutine = null;
            onComplete?.Invoke();
        }

        #region Hierarchy Construction

        private void BuildSettingsUI()
        {
            // 1. Backdrop Dimmer: Semi-transparent dark teal-slate overlay (#0B1A1E at 75% alpha)
            Image scrim = settingsRootPanel.GetComponent<Image>();
            if (scrim == null) scrim = settingsRootPanel.AddComponent<Image>();
            scrim.sprite = null;
            scrim.color = SettingsUIThemeBuilder.BackdropDimmer;
            scrim.raycastTarget = true;

            modalCanvasGroup = settingsRootPanel.GetComponent<CanvasGroup>();
            if (modalCanvasGroup == null) modalCanvasGroup = settingsRootPanel.AddComponent<CanvasGroup>();
            modalCanvasGroup.alpha = 1f;
            modalCanvasGroup.blocksRaycasts = true;
            modalCanvasGroup.interactable = true;

            // Deactivate any legacy scene placeholder children (TitleText, SubtitleText, Btn_SettingsBack)
            HideLegacyPlaceholders();

            // Rebuild modal cleanly if previously instantiated
            Transform oldCard = settingsRootPanel.transform.Find("SettingsModalCard");
            if (oldCard != null) Destroy(oldCard.gameObject);

            // 2. Outer Modal Frame: Vertical rounded-rectangle wooden board
            GameObject cardGo = CreateUIGameObject("SettingsModalCard", settingsRootPanel.transform);
            cardContainer = cardGo.GetComponent<RectTransform>();
            cardContainer.anchorMin = new Vector2(0.5f, 0.5f);
            cardContainer.anchorMax = new Vector2(0.5f, 0.5f);
            cardContainer.pivot = new Vector2(0.5f, 0.5f);
            cardContainer.anchoredPosition = new Vector2(0f, -8f);
            cardContainer.sizeDelta = new Vector2(BaseCardWidth, BaseCardHeight);

            // Soft drop shadow behind outer wooden board
            GameObject boardShadowGo = CreateUIGameObject("BoardDropShadow", cardGo.transform);
            RectTransform boardShadowRt = boardShadowGo.GetComponent<RectTransform>();
            boardShadowRt.anchorMin = Vector2.zero;
            boardShadowRt.anchorMax = Vector2.one;
            boardShadowRt.offsetMin = new Vector2(-18f, -24f);
            boardShadowRt.offsetMax = new Vector2(18f, 12f);
            Image boardShadowImg = boardShadowGo.AddComponent<Image>();
            boardShadowImg.sprite = SettingsUIThemeBuilder.SoftShadowSprite;
            boardShadowImg.type = Image.Type.Sliced;
            boardShadowImg.color = new Color(1f, 1f, 1f, 0.90f);
            boardShadowImg.raycastTarget = false;

            // Main wooden board body (#8C4A27 with #4A2311 stroke and #B86B3D inner highlight)
            GameObject boardVisualGo = CreateUIGameObject("WoodenBoardFrame", cardGo.transform);
            RectTransform boardVisualRt = boardVisualGo.GetComponent<RectTransform>();
            StretchFull(boardVisualRt);
            Image boardImg = boardVisualGo.AddComponent<Image>();
            boardImg.sprite = SettingsUIThemeBuilder.OuterFrameSprite;
            boardImg.type = Image.Type.Sliced;
            boardImg.color = Color.white;
            boardImg.raycastTarget = true;

            // 3. Deep Espresso-Brown Recessed Interior (#261409)
            GameObject interiorGo = CreateUIGameObject("RecessedInterior", boardVisualGo.transform);
            RectTransform interiorRt = interiorGo.GetComponent<RectTransform>();
            interiorRt.anchorMin = Vector2.zero;
            interiorRt.anchorMax = Vector2.one;
            interiorRt.offsetMin = new Vector2(18f, 18f);
            interiorRt.offsetMax = new Vector2(-18f, -20f);
            Image interiorImg = interiorGo.AddComponent<Image>();
            interiorImg.sprite = SettingsUIThemeBuilder.RecessedInteriorSprite;
            interiorImg.type = Image.Type.Sliced;
            interiorImg.color = Color.white;
            interiorImg.raycastTarget = false;

            // Small metallic/wooden corner rivets (#C9A679) in all four inner corners of recessed panel
            CreateRivet(interiorGo.transform, "TopLeftCornerRivet", new Vector2(0f, 1f), new Vector2(15f, -15f), 17f);
            CreateRivet(interiorGo.transform, "TopRightCornerRivet", new Vector2(1f, 1f), new Vector2(-15f, -15f), 17f);
            CreateRivet(interiorGo.transform, "BottomLeftCornerRivet", new Vector2(0f, 0f), new Vector2(15f, 15f), 17f);
            CreateRivet(interiorGo.transform, "BottomRightCornerRivet", new Vector2(1f, 0f), new Vector2(-15f, 15f), 17f);

            // 4. Scrollable Vertical Stack of Wooden Plank Row Cards
            BuildPlankScrollArea(interiorGo.transform);

            // 5. Recessed Mossy-Olive Felt Footer Strip & Wide Pill Wooden "Close" Button
            BuildFeltFooter(interiorGo.transform);

            // 6. Overlapping Top Header Plaque ("Settings") — built last so it sits crisply above the top frame border
            BuildHeaderPlaque(cardGo.transform);

            FitModalToViewport();
        }

        private void HideLegacyPlaceholders()
        {
            for (int i = 0; i < settingsRootPanel.transform.childCount; i++)
            {
                Transform child = settingsRootPanel.transform.GetChild(i);
                if (child == null) continue;
                if (child.name == "SettingsModalCard") continue;

                if (child.name == "TitleText" || child.name == "SubtitleText" || child.name == "Btn_SettingsBack")
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        private void BuildHeaderPlaque(Transform cardParent)
        {
            GameObject plaqueWrapper = CreateUIGameObject("HeaderPlaqueWrapper", cardParent);
            RectTransform wrapperRt = plaqueWrapper.GetComponent<RectTransform>();
            wrapperRt.anchorMin = new Vector2(0.5f, 1f);
            wrapperRt.anchorMax = new Vector2(0.5f, 1f);
            wrapperRt.pivot = new Vector2(0.5f, 0.5f);
            wrapperRt.anchoredPosition = new Vector2(0f, 2f);
            wrapperRt.sizeDelta = new Vector2(276f, 60f);

            // Subtle drop shadow under plaque
            GameObject plaqueShadow = CreateUIGameObject("PlaqueShadow", plaqueWrapper.transform);
            RectTransform shadowRt = plaqueShadow.GetComponent<RectTransform>();
            shadowRt.anchorMin = Vector2.zero;
            shadowRt.anchorMax = Vector2.one;
            shadowRt.offsetMin = new Vector2(-10f, -12f);
            shadowRt.offsetMax = new Vector2(10f, 4f);
            Image shadowImg = plaqueShadow.AddComponent<Image>();
            shadowImg.sprite = SettingsUIThemeBuilder.SoftShadowSprite;
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = new Color(1f, 1f, 1f, 0.85f);
            shadowImg.raycastTarget = false;

            // Plaque wooden plate (#6E351A fill, #A65B33 raised inner rim)
            GameObject plaqueGo = CreateUIGameObject("HeaderPlaque", plaqueWrapper.transform);
            RectTransform plaqueRt = plaqueGo.GetComponent<RectTransform>();
            StretchFull(plaqueRt);
            Image plaqueImg = plaqueGo.AddComponent<Image>();
            plaqueImg.sprite = SettingsUIThemeBuilder.HeaderPlaqueSprite;
            plaqueImg.type = Image.Type.Sliced;
            plaqueImg.color = Color.white;
            plaqueImg.raycastTarget = false;

            // Bolted wooden nameplate bolts on left and right sides
            CreateRivet(plaqueGo.transform, "LeftPlaqueBolt", new Vector2(0f, 0.5f), new Vector2(20f, 0f), 14f);
            CreateRivet(plaqueGo.transform, "RightPlaqueBolt", new Vector2(1f, 0.5f), new Vector2(-20f, 0f), 14f);

            // Clean plain white title text
            ShadowedText title = CreateShadowedLabel(
                plaqueGo.transform,
                "SettingsTitle",
                "Settings",
                30f,
                FontStyles.Bold,
                Color.white,
                TextAlignmentOptions.Center,
                Vector2.zero
            );
            if (title.main != null) title.main.characterSpacing = 0f;
            if (title.shadow != null) title.shadow.characterSpacing = 0f;
        }

        private static void CreateRivet(Transform parent, string name, Vector2 anchor, Vector2 anchoredPos, float size)
        {
            GameObject rivetGo = CreateUIGameObject(name, parent);
            RectTransform rivetRt = rivetGo.GetComponent<RectTransform>();
            rivetRt.anchorMin = anchor;
            rivetRt.anchorMax = anchor;
            rivetRt.pivot = new Vector2(0.5f, 0.5f);
            rivetRt.anchoredPosition = anchoredPos;
            rivetRt.sizeDelta = new Vector2(size, size);

            Image rivetImg = rivetGo.AddComponent<Image>();
            rivetImg.sprite = SettingsUIThemeBuilder.RivetSprite;
            rivetImg.preserveAspect = true;
            rivetImg.raycastTarget = false;
        }

        private void BuildPlankScrollArea(Transform interiorParent)
        {
            // Scroll Container occupying space between top header plaque and bottom felt footer
            GameObject scrollGo = CreateUIGameObject("SettingsScrollView", interiorParent);
            RectTransform scrollRt = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchorMin = Vector2.zero;
            scrollRt.anchorMax = Vector2.one;
            scrollRt.offsetMin = new Vector2(10f, 106f);
            scrollRt.offsetMax = new Vector2(-10f, -34f);

            settingsScrollRect = scrollGo.AddComponent<ScrollRect>();
            settingsScrollRect.horizontal = false;
            settingsScrollRect.vertical = true;
            settingsScrollRect.movementType = ScrollRect.MovementType.Clamped;
            settingsScrollRect.inertia = true;
            settingsScrollRect.decelerationRate = 0.135f;
            settingsScrollRect.scrollSensitivity = 36f;

            // Viewport with RectMask2D for sharp clipping
            GameObject viewportGo = CreateUIGameObject("Viewport", scrollGo.transform);
            RectTransform viewportRt = viewportGo.GetComponent<RectTransform>();
            viewportRt.anchorMin = Vector2.zero;
            viewportRt.anchorMax = Vector2.one;
            viewportRt.offsetMin = new Vector2(0f, 0f);
            viewportRt.offsetMax = new Vector2(-12f, 0f);
            viewportGo.AddComponent<RectMask2D>();
            Image viewportHitImg = viewportGo.AddComponent<Image>();
            viewportHitImg.color = new Color(0f, 0f, 0f, 0f);
            viewportHitImg.raycastTarget = true;

            // Content stack
            GameObject contentGo = CreateUIGameObject("PlankListContent", viewportGo.transform);
            RectTransform contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;
            contentRt.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = contentGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 9f;
            vlg.padding = new RectOffset(4, 6, 4, 10);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            ContentSizeFitter csf = contentGo.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Subtle wooden scrollbar along the right inner edge
            GameObject scrollbarGo = CreateUIGameObject("WoodenScrollbar", scrollGo.transform);
            RectTransform sbRt = scrollbarGo.GetComponent<RectTransform>();
            sbRt.anchorMin = new Vector2(1f, 0f);
            sbRt.anchorMax = new Vector2(1f, 1f);
            sbRt.pivot = new Vector2(1f, 0.5f);
            sbRt.anchoredPosition = new Vector2(-1f, 0f);
            sbRt.sizeDelta = new Vector2(8f, -8f);

            Image sbTrackImg = scrollbarGo.AddComponent<Image>();
            sbTrackImg.color = new Color(0.08f, 0.04f, 0.02f, 0.55f);
            sbTrackImg.raycastTarget = true;

            GameObject slideAreaGo = CreateUIGameObject("SlidingArea", scrollbarGo.transform);
            RectTransform slideRt = slideAreaGo.GetComponent<RectTransform>();
            StretchFull(slideRt);

            GameObject handleGo = CreateUIGameObject("Handle", slideAreaGo.transform);
            RectTransform handleRt = handleGo.GetComponent<RectTransform>();
            StretchFull(handleRt);
            Image handleImg = handleGo.AddComponent<Image>();
            handleImg.sprite = SettingsUIThemeBuilder.ScrollThumbSprite;
            handleImg.type = Image.Type.Sliced;
            handleImg.color = Color.white;
            handleImg.raycastTarget = true;

            Scrollbar scrollbar = scrollbarGo.AddComponent<Scrollbar>();
            scrollbar.handleRect = handleRt;
            scrollbar.targetGraphic = handleImg;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            settingsScrollRect.viewport = viewportRt;
            settingsScrollRect.content = contentRt;
            settingsScrollRect.verticalScrollbar = scrollbar;
            settingsScrollRect.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            // Populate all existing settings as tactile stacked wooden plank cards
            BuildAllSettingPlanks(contentGo.transform);
        }

        private void BuildAllSettingPlanks(Transform listParent)
        {
            // 1. Background Music (Toggle + Volume Slider)
            BuildToggleAndSliderPlank(
                listParent,
                "Plank_Music",
                SettingsUIThemeBuilder.SettingIconType.MusicNote,
                "Background Music",
                "Toggle_Music",
                "Slider_Music",
                OnToggleMusicClicked,
                OnMusicSliderChanged,
                out toggleMusic,
                out sliderMusic,
                out labelMusicPercent,
                out musicSliderGroup
            );

            // 2. Sound Effects (Toggle + Volume Slider)
            BuildToggleAndSliderPlank(
                listParent,
                "Plank_SFX",
                SettingsUIThemeBuilder.SettingIconType.Speaker,
                "Sound Effects",
                "Toggle_SFX",
                "Slider_SFX",
                OnToggleSfxClicked,
                OnSfxSliderChanged,
                out toggleSfx,
                out sliderSfx,
                out labelSfxPercent,
                out sfxSliderGroup
            );

            // 3. Eye Care Reminder (20-20-20 Rule)
            toggleEyeCare = BuildTogglePlank(
                listParent,
                "Plank_EyeCare",
                SettingsUIThemeBuilder.SettingIconType.Eye,
                "Eye Care Reminder",
                "Toggle_EyeCare",
                OnToggleEyeCareClicked
            );

            // 4. Reminder Interval (15m / 20m / 30m)
            intervalOptions = BuildStepperPlank(
                listParent,
                "Plank_EyeInterval",
                SettingsUIThemeBuilder.SettingIconType.Clock,
                "Break Interval",
                new[] { "15m", "20m", "30m" },
                new UnityEngine.Events.UnityAction[]
                {
                    () => OnSelectInterval(15),
                    () => OnSelectInterval(20),
                    () => OnSelectInterval(30)
                }
            );

            // 5. Reminder Sound (Gentle Chime)
            toggleEyeSound = BuildTogglePlank(
                listParent,
                "Plank_EyeSound",
                SettingsUIThemeBuilder.SettingIconType.Bell,
                "Reminder Chime",
                "Toggle_EyeSound",
                OnToggleEyeSoundClicked
            );

            // 6. Auto-Pause Duel on Break
            toggleAutoPause = BuildTogglePlank(
                listParent,
                "Plank_AutoPause",
                SettingsUIThemeBuilder.SettingIconType.Pause,
                "Auto-Pause Duel",
                "Toggle_AutoPause",
                OnToggleAutoPauseClicked
            );

            // 7. Reduced Flashing Effects
            toggleReduceFlashing = BuildTogglePlank(
                listParent,
                "Plank_ReduceFlashing",
                SettingsUIThemeBuilder.SettingIconType.Shield,
                "Reduce Flashing",
                "Toggle_ReduceFlashing",
                OnToggleReduceFlashingClicked
            );

            // 8. Calm Screen Effects
            toggleReduceEffects = BuildTogglePlank(
                listParent,
                "Plank_CalmEffects",
                SettingsUIThemeBuilder.SettingIconType.Sparkle,
                "Calm Transitions",
                "Toggle_ScreenEffects",
                OnToggleReduceEffectsClicked
            );

            // 9. Display Brightness Slider (50% - 100%)
            BuildSliderOnlyPlank(
                listParent,
                "Plank_Brightness",
                SettingsUIThemeBuilder.SettingIconType.Sun,
                "Brightness",
                "Slider_Brightness",
                0.5f,
                1.0f,
                OnBrightnessSliderChanged,
                out sliderBrightness,
                out labelBrightnessPercent
            );

            // 10. UI Scale (Small / Med / Large)
            uiScaleOptions = BuildStepperPlank(
                listParent,
                "Plank_UiScale",
                SettingsUIThemeBuilder.SettingIconType.Resize,
                "UI Scale",
                new[] { "S", "M", "L" },
                new UnityEngine.Events.UnityAction[]
                {
                    () => OnSelectUiScale(0),
                    () => OnSelectUiScale(1),
                    () => OnSelectUiScale(2)
                }
            );

            // 11. Quiz Text Size (Small / Med / Large)
            textSizeOptions = BuildStepperPlank(
                listParent,
                "Plank_TextSize",
                SettingsUIThemeBuilder.SettingIconType.Book,
                "Quiz Text Size",
                new[] { "S", "M", "L" },
                new UnityEngine.Events.UnityAction[]
                {
                    () => OnSelectTextSize(0),
                    () => OnSelectTextSize(1),
                    () => OnSelectTextSize(2)
                }
            );

            // 12. Preview 20-Sec Eye Rest Screen (dimmed/disabled during active duels for battle safety)
            BuildActionPlank(
                listParent,
                "Plank_PreviewEyeBreak",
                SettingsUIThemeBuilder.SettingIconType.Eye,
                "Eye Break Screen",
                "Btn_TestEyeBreak",
                "Preview",
                OnTestBreakScreenClicked,
                out previewEyeBreakButton,
                out previewEyeBreakGroup,
                out previewEyeBreakLabel
            );

            // 13. Reset Defaults
            BuildActionPlank(
                listParent,
                "Plank_ResetDefaults",
                SettingsUIThemeBuilder.SettingIconType.Refresh,
                "Reset to Defaults",
                "Btn_ResetDefaults",
                "Reset",
                OnResetDefaultsClicked,
                out _,
                out _,
                out _
            );
        }

        private void BuildFeltFooter(Transform interiorParent)
        {
            // Recessed mossy-olive felt strip (#4D5928 with #333C18 inner border)
            GameObject feltGo = CreateUIGameObject("FeltFooterStrip", interiorParent);
            RectTransform feltRt = feltGo.GetComponent<RectTransform>();
            feltRt.anchorMin = new Vector2(0f, 0f);
            feltRt.anchorMax = new Vector2(1f, 0f);
            feltRt.pivot = new Vector2(0.5f, 0f);
            feltRt.offsetMin = new Vector2(10f, 10f);
            feltRt.offsetMax = new Vector2(-10f, 98f);

            Image feltImg = feltGo.AddComponent<Image>();
            feltImg.sprite = SettingsUIThemeBuilder.FeltFooterSprite;
            feltImg.type = Image.Type.Sliced;
            feltImg.color = Color.white;
            feltImg.raycastTarget = false;

            // Centered wide pill-shaped raised wooden "Close" button
            GameObject closeWrapper = CreateUIGameObject("CloseButtonWrapper", feltGo.transform);
            RectTransform wrapRt = closeWrapper.GetComponent<RectTransform>();
            wrapRt.anchorMin = new Vector2(0.5f, 0.5f);
            wrapRt.anchorMax = new Vector2(0.5f, 0.5f);
            wrapRt.pivot = new Vector2(0.5f, 0.5f);
            wrapRt.anchoredPosition = Vector2.zero;
            wrapRt.sizeDelta = new Vector2(276f, 54f);

            // Drop shadow under Close pill button
            GameObject btnShadowGo = CreateUIGameObject("CloseShadow", closeWrapper.transform);
            RectTransform btnShadowRt = btnShadowGo.GetComponent<RectTransform>();
            btnShadowRt.anchorMin = Vector2.zero;
            btnShadowRt.anchorMax = Vector2.one;
            btnShadowRt.offsetMin = new Vector2(-8f, -10f);
            btnShadowRt.offsetMax = new Vector2(8f, 3f);
            Image btnShadowImg = btnShadowGo.AddComponent<Image>();
            btnShadowImg.sprite = SettingsUIThemeBuilder.SoftShadowSprite;
            btnShadowImg.type = Image.Type.Sliced;
            btnShadowImg.color = new Color(1f, 1f, 1f, 0.80f);
            btnShadowImg.raycastTarget = false;

            GameObject closeBtnGo = CreateUIGameObject("Btn_SettingsClose", closeWrapper.transform);
            RectTransform closeRt = closeBtnGo.GetComponent<RectTransform>();
            StretchFull(closeRt);

            Image closeImg = closeBtnGo.AddComponent<Image>();
            closeImg.sprite = SettingsUIThemeBuilder.PillWoodButtonSprite;
            closeImg.type = Image.Type.Sliced;
            closeImg.color = Color.white;
            closeImg.raycastTarget = true;

            Button closeBtn = closeBtnGo.AddComponent<Button>();
            ConfigureButtonTint(closeBtn, closeImg);
            closeBtn.onClick.AddListener(OnBackClicked);
            closeBtnGo.AddComponent<TactileButtonFeedback>();

            ShadowedText closeText = CreateShadowedLabel(
                closeBtnGo.transform,
                "CloseLabel",
                "Close",
                24f,
                FontStyles.Bold,
                Color.white,
                TextAlignmentOptions.Center,
                Vector2.zero
            );
            if (closeText.main != null) closeText.main.characterSpacing = 0f;
            if (closeText.shadow != null) closeText.shadow.characterSpacing = 0f;
        }

        #endregion

        #region Wooden Plank Card Builders

        private GameObject CreatePlankBase(Transform parent, string name, float height)
        {
            GameObject plankGo = CreateUIGameObject(name, parent);
            RectTransform rt = plankGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(0f, height);

            LayoutElement le = plankGo.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            Image img = plankGo.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.PlankCardSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = false;

            return plankGo;
        }

        private void AddPlankIconAndLabel(Transform plank, SettingsUIThemeBuilder.SettingIconType iconType, string labelText, float yOffset, float rightMargin = 114f)
        {
            // Left engraved golden-tan icon (#D9A76A with #4A2311 shadow baked in)
            GameObject iconGo = CreateUIGameObject("Icon", plank);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(34f, yOffset);
            iconRt.sizeDelta = new Vector2(34f, 34f);

            Image iconImg = iconGo.AddComponent<Image>();
            iconImg.sprite = SettingsUIThemeBuilder.GetIconSprite(iconType);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Center-Left warm cream label (#F2DEC0 with dark brown shadow)
            GameObject labelHolder = CreateUIGameObject("LabelHolder", plank);
            RectTransform lblRt = labelHolder.GetComponent<RectTransform>();
            lblRt.anchorMin = new Vector2(0f, 0.5f);
            lblRt.anchorMax = new Vector2(1f, 0.5f);
            lblRt.pivot = new Vector2(0f, 0.5f);
            lblRt.offsetMin = new Vector2(62f, yOffset - 18f);
            lblRt.offsetMax = new Vector2(-rightMargin, yOffset + 18f);

            CreateShadowedLabel(
                labelHolder.transform,
                "Label",
                labelText,
                21f,
                FontStyles.Bold,
                SettingsUIThemeBuilder.HighContrastIvory,
                TextAlignmentOptions.Left,
                new Vector2(0f, -2.0f)
            );
        }

        private WoodenPillToggle BuildTogglePlank(
            Transform parent,
            string plankName,
            SettingsUIThemeBuilder.SettingIconType iconType,
            string labelText,
            string toggleName,
            UnityEngine.Events.UnityAction onClick)
        {
            GameObject plank = CreatePlankBase(parent, plankName, 62f);
            AddPlankIconAndLabel(plank.transform, iconType, labelText, 0f);
            return CreateWoodenPillToggle(plank.transform, toggleName, new Vector2(-16f, 0f), onClick);
        }

        private void BuildToggleAndSliderPlank(
            Transform parent,
            string plankName,
            SettingsUIThemeBuilder.SettingIconType iconType,
            string labelText,
            string toggleName,
            string sliderName,
            UnityEngine.Events.UnityAction onToggleClick,
            UnityEngine.Events.UnityAction<float> onSliderChanged,
            out WoodenPillToggle toggleCtrl,
            out Slider sliderCtrl,
            out ShadowedText percentText,
            out CanvasGroup sliderCanvasGroup)
        {
            GameObject plank = CreatePlankBase(parent, plankName, 94f);
            AddPlankIconAndLabel(plank.transform, iconType, labelText, 17f);
            toggleCtrl = CreateWoodenPillToggle(plank.transform, toggleName, new Vector2(-16f, 17f), onToggleClick);

            // Bottom row: wooden slider + percentage readout
            GameObject sliderRow = CreateUIGameObject("SliderRow", plank.transform);
            RectTransform rowRt = sliderRow.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 0f);
            rowRt.anchorMax = new Vector2(1f, 0f);
            rowRt.pivot = new Vector2(0.5f, 0f);
            rowRt.offsetMin = new Vector2(22f, 10f);
            rowRt.offsetMax = new Vector2(-18f, 38f);
            sliderCanvasGroup = sliderRow.AddComponent<CanvasGroup>();

            sliderCtrl = CreateWoodenSlider(sliderRow.transform, sliderName, 0f, 1f, onSliderChanged);

            GameObject pctHolder = CreateUIGameObject("PercentHolder", sliderRow.transform);
            RectTransform pctRt = pctHolder.GetComponent<RectTransform>();
            pctRt.anchorMin = new Vector2(1f, 0f);
            pctRt.anchorMax = new Vector2(1f, 1f);
            pctRt.pivot = new Vector2(1f, 0.5f);
            pctRt.anchoredPosition = Vector2.zero;
            pctRt.sizeDelta = new Vector2(56f, 0f);

            percentText = CreateShadowedLabel(
                pctHolder.transform,
                "Percent",
                "70%",
                19f,
                FontStyles.Bold,
                Color.white,
                TextAlignmentOptions.Right,
                new Vector2(0f, -1.8f)
            );
        }

        private void BuildSliderOnlyPlank(
            Transform parent,
            string plankName,
            SettingsUIThemeBuilder.SettingIconType iconType,
            string labelText,
            string sliderName,
            float minVal,
            float maxVal,
            UnityEngine.Events.UnityAction<float> onSliderChanged,
            out Slider sliderCtrl,
            out ShadowedText percentText)
        {
            GameObject plank = CreatePlankBase(parent, plankName, 84f);
            AddPlankIconAndLabel(plank.transform, iconType, labelText, 15f);

            // Right-aligned % readout on top row
            GameObject pctHolder = CreateUIGameObject("PercentHolder", plank.transform);
            RectTransform pctRt = pctHolder.GetComponent<RectTransform>();
            pctRt.anchorMin = new Vector2(1f, 0.5f);
            pctRt.anchorMax = new Vector2(1f, 0.5f);
            pctRt.pivot = new Vector2(1f, 0.5f);
            pctRt.anchoredPosition = new Vector2(-20f, 15f);
            pctRt.sizeDelta = new Vector2(68f, 30f);

            percentText = CreateShadowedLabel(
                pctHolder.transform,
                "Percent",
                "100%",
                19f,
                FontStyles.Bold,
                Color.white,
                TextAlignmentOptions.Right,
                new Vector2(0f, -1.8f)
            );

            // Full-width recessed wooden slider along lower half
            GameObject sliderRow = CreateUIGameObject("SliderRow", plank.transform);
            RectTransform rowRt = sliderRow.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0f, 0f);
            rowRt.anchorMax = new Vector2(1f, 0f);
            rowRt.pivot = new Vector2(0.5f, 0f);
            rowRt.offsetMin = new Vector2(22f, 10f);
            rowRt.offsetMax = new Vector2(-20f, 36f);

            sliderCtrl = CreateWoodenSlider(sliderRow.transform, sliderName, minVal, maxVal, onSliderChanged, rightPadding: 0f);
        }

        private StepperOption[] BuildStepperPlank(
            Transform parent,
            string plankName,
            SettingsUIThemeBuilder.SettingIconType iconType,
            string labelText,
            string[] optionLabels,
            UnityEngine.Events.UnityAction[] optionActions)
        {
            GameObject plank = CreatePlankBase(parent, plankName, 62f);
            AddPlankIconAndLabel(plank.transform, iconType, labelText, 0f, 200f);

            // Recessed dark wooden stepper trough on the right
            GameObject troughGo = CreateUIGameObject("StepperTrough", plank.transform);
            RectTransform troughRt = troughGo.GetComponent<RectTransform>();
            troughRt.anchorMin = new Vector2(1f, 0.5f);
            troughRt.anchorMax = new Vector2(1f, 0.5f);
            troughRt.pivot = new Vector2(1f, 0.5f);
            troughRt.anchoredPosition = new Vector2(-14f, 0f);
            troughRt.sizeDelta = new Vector2(178f, 38f);

            Image troughImg = troughGo.AddComponent<Image>();
            troughImg.sprite = SettingsUIThemeBuilder.StepperTroughSprite;
            troughImg.type = Image.Type.Sliced;
            troughImg.color = Color.white;
            troughImg.raycastTarget = false;

            HorizontalLayoutGroup hlg = troughGo.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(4, 4, 4, 4);
            hlg.spacing = 4f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            StepperOption[] options = new StepperOption[optionLabels.Length];
            for (int i = 0; i < optionLabels.Length; i++)
            {
                GameObject optGo = CreateUIGameObject($"Opt_{optionLabels[i]}", troughGo.transform);
                Image optImg = optGo.AddComponent<Image>();
                optImg.sprite = SettingsUIThemeBuilder.StepperInactiveSprite;
                optImg.type = Image.Type.Sliced;
                optImg.color = Color.white;
                optImg.raycastTarget = true;

                Button optBtn = optGo.AddComponent<Button>();
                ConfigureButtonTint(optBtn, optImg);
                if (i < optionActions.Length && optionActions[i] != null)
                {
                    optBtn.onClick.AddListener(optionActions[i]);
                }
                optGo.AddComponent<TactileButtonFeedback>();

                ShadowedText optTxt = CreateShadowedLabel(
                    optGo.transform,
                    "Label",
                    optionLabels[i],
                    16.5f,
                    FontStyles.Bold,
                    Color.white,
                    TextAlignmentOptions.Center,
                    Vector2.zero
                );

                options[i] = new StepperOption
                {
                    button = optBtn,
                    background = optImg,
                    label = optTxt
                };
            }

            return options;
        }

        private void BuildActionPlank(
            Transform parent,
            string plankName,
            SettingsUIThemeBuilder.SettingIconType iconType,
            string labelText,
            string buttonName,
            string buttonCaption,
            UnityEngine.Events.UnityAction onClick,
            out Button actionButton,
            out CanvasGroup buttonGroup,
            out ShadowedText captionLabel)
        {
            GameObject plank = CreatePlankBase(parent, plankName, 62f);
            AddPlankIconAndLabel(plank.transform, iconType, labelText, 0f, 142f);

            GameObject btnGo = CreateUIGameObject(buttonName, plank.transform);
            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1f, 0.5f);
            btnRt.anchorMax = new Vector2(1f, 0.5f);
            btnRt.pivot = new Vector2(1f, 0.5f);
            btnRt.anchoredPosition = new Vector2(-14f, 0f);
            btnRt.sizeDelta = new Vector2(118f, 38f);

            buttonGroup = btnGo.AddComponent<CanvasGroup>();

            Image btnImg = btnGo.AddComponent<Image>();
            btnImg.sprite = SettingsUIThemeBuilder.PillWoodButtonSprite;
            btnImg.type = Image.Type.Sliced;
            btnImg.color = Color.white;
            btnImg.raycastTarget = true;

            actionButton = btnGo.AddComponent<Button>();
            ConfigureButtonTint(actionButton, btnImg);
            actionButton.onClick.AddListener(onClick);
            btnGo.AddComponent<TactileButtonFeedback>();

            captionLabel = CreateShadowedLabel(
                btnGo.transform,
                "Label",
                buttonCaption,
                17f,
                FontStyles.Bold,
                Color.white,
                TextAlignmentOptions.Center,
                new Vector2(0f, -1.8f)
            );
        }

        #endregion

        #region Custom Wooden Controls (Pill Toggle, Slider, Shadowed Labels)

        private WoodenPillToggle CreateWoodenPillToggle(Transform parent, string name, Vector2 rightAnchoredPos, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreateUIGameObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.anchoredPosition = rightAnchoredPos;
            rt.sizeDelta = new Vector2(82f, 38f);

            // Recessed dark pill track (#23140B OFF / soft olive-moss tint ON)
            Image trackImg = go.AddComponent<Image>();
            trackImg.sprite = SettingsUIThemeBuilder.ToggleTrackOnSprite;
            trackImg.type = Image.Type.Sliced;
            trackImg.color = Color.white;
            trackImg.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(onClick);

            // Subtle ON/OFF micro text inside the open side of the recessed track
            GameObject stateTxtGo = CreateUIGameObject("StateText", go.transform);
            RectTransform stateRt = stateTxtGo.GetComponent<RectTransform>();
            stateRt.anchorMin = Vector2.zero;
            stateRt.anchorMax = Vector2.one;
            stateRt.offsetMin = new Vector2(12f, 0f);
            stateRt.offsetMax = new Vector2(-11f, 0f);
            TextMeshProUGUI stateTmp = stateTxtGo.AddComponent<TextMeshProUGUI>();
            stateTmp.text = "ON";
            stateTmp.fontSize = 12f;
            stateTmp.fontStyle = FontStyles.Bold;
            stateTmp.alignment = TextAlignmentOptions.Left;
            stateTmp.color = Color.white;
            stateTmp.raycastTarget = false;

            // Circular warm cream-gold knob (#F5E0A3 with #B88B4A rim)
            GameObject knobGo = CreateUIGameObject("Knob", go.transform);
            RectTransform knobRt = knobGo.GetComponent<RectTransform>();
            knobRt.anchorMin = new Vector2(0.5f, 0.5f);
            knobRt.anchorMax = new Vector2(0.5f, 0.5f);
            knobRt.pivot = new Vector2(0.5f, 0.5f);
            knobRt.anchoredPosition = new Vector2(21f, 0f);
            knobRt.sizeDelta = new Vector2(32f, 32f);

            Image knobImg = knobGo.AddComponent<Image>();
            knobImg.sprite = SettingsUIThemeBuilder.KnobCircleSprite;
            knobImg.preserveAspect = true;
            knobImg.raycastTarget = false;

            WoodenPillToggle toggle = go.AddComponent<WoodenPillToggle>();
            toggle.Initialize(trackImg, knobRt, stateTmp, 21f);
            return toggle;
        }

        private Slider CreateWoodenSlider(
            Transform parent,
            string name,
            float min,
            float max,
            UnityEngine.Events.UnityAction<float> onValueChanged,
            float rightPadding = 64f)
        {
            GameObject sliderGo = CreateUIGameObject(name, parent);
            RectTransform rt = sliderGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.offsetMin = new Vector2(0f, 0f);
            rt.offsetMax = new Vector2(-rightPadding, 0f);

            Slider slider = sliderGo.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.direction = Slider.Direction.LeftToRight;
            slider.transition = Selectable.Transition.None;

            // Recessed groove track (#23140B)
            GameObject bgGo = CreateUIGameObject("Background", sliderGo.transform);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(1f, 0.5f);
            bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.sizeDelta = new Vector2(0f, 14f);
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = SettingsUIThemeBuilder.SliderTrackSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = Color.white;
            bgImg.raycastTarget = true;

            // Golden-tan fill bar
            GameObject fillArea = CreateUIGameObject("Fill Area", sliderGo.transform);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.5f);
            faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.pivot = new Vector2(0.5f, 0.5f);
            faRt.sizeDelta = new Vector2(-4f, 12f);

            GameObject fill = CreateUIGameObject("Fill", fillArea.transform);
            RectTransform fillRt = fill.GetComponent<RectTransform>();
            fillRt.sizeDelta = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = SettingsUIThemeBuilder.SliderFillSprite;
            fillImg.type = Image.Type.Sliced;
            fillImg.color = Color.white;
            fillImg.raycastTarget = false;

            // Circular cream-gold handle knob
            GameObject handleArea = CreateUIGameObject("Handle Slide Area", sliderGo.transform);
            RectTransform haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(12f, 0f);
            haRt.offsetMax = new Vector2(-12f, 0f);

            GameObject handle = CreateUIGameObject("Handle", handleArea.transform);
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(26f, 26f);
            Image hImg = handle.AddComponent<Image>();
            hImg.sprite = SettingsUIThemeBuilder.KnobCircleSprite;
            hImg.preserveAspect = true;
            hImg.raycastTarget = true;
            handle.AddComponent<TactileButtonFeedback>();

            slider.targetGraphic = hImg;
            slider.fillRect = fillRt;
            slider.handleRect = hRt;
            slider.onValueChanged.AddListener(onValueChanged);
            return slider;
        }

        private static ShadowedText CreateShadowedLabel(
            Transform parent,
            string name,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment,
            Vector2 shadowOffset)
        {
            Transform existingShadow = parent.Find($"{name}_Shadow");
            if (existingShadow != null) Destroy(existingShadow.gameObject);

            GameObject mainGo = CreateUIGameObject(name, parent);
            RectTransform mainRt = mainGo.GetComponent<RectTransform>();
            StretchFull(mainRt);

            TextMeshProUGUI mainTmp = mainGo.AddComponent<TextMeshProUGUI>();
            mainTmp.text = text;
            mainTmp.fontSize = fontSize;
            mainTmp.fontStyle = style;
            mainTmp.alignment = alignment;
            mainTmp.textWrappingMode = TextWrappingModes.NoWrap;
            mainTmp.overflowMode = TextOverflowModes.Ellipsis;
            mainTmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(mainTmp, Color.white, 0f);

            return new ShadowedText { main = mainTmp, shadow = null };
        }

        private static void ConfigureButtonTint(Button btn, Image targetImg)
        {
            btn.targetGraphic = targetImg;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = SettingsUIThemeBuilder.ButtonHoverTint;
            cb.pressedColor = new Color(0.90f, 0.86f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.65f, 0.60f, 0.55f, 0.75f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
        }

        private static GameObject CreateUIGameObject(string name, Transform parent = null)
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

        private void FitModalToViewport()
        {
            if (cardContainer == null || settingsRootPanel == null) return;
            RectTransform rootRt = settingsRootPanel.GetComponent<RectTransform>();
            if (rootRt == null) return;

            Vector2 viewSize = rootRt.rect.size;
            if (viewSize.x <= 1f || viewSize.y <= 1f) return;

            lastViewportSize = viewSize;

            currentFitScale = SettingsUIThemeBuilder.FitModalToViewport(
                cardContainer,
                rootRt,
                new Vector2(BaseCardWidth, BaseCardHeight),
                TopPlaqueOverflow,
                10f,
                0.36f
            );
        }

        private static SettingsManager ResolveSettingsManager()
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) sm = FindAnyObjectByType<SettingsManager>();
            return sm;
        }

        #endregion

        #region UI Synchronization

        /// <summary>
        /// Reads all stored preferences from SettingsManager and updates controls and labels.
        /// </summary>
        public void SyncUIFromSettings()
        {
            SyncUIFromSettings(immediate: false);
        }

        private void SyncUIFromSettings(bool immediate)
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;

            // Audio
            if (toggleMusic != null) toggleMusic.SetState(sm.MusicEnabled, immediate);
            if (sliderMusic != null) sliderMusic.SetValueWithoutNotify(sm.MusicVolume);
            labelMusicPercent.SetText($"{Mathf.RoundToInt(sm.MusicVolume * 100f)}%");
            if (musicSliderGroup != null) musicSliderGroup.alpha = sm.MusicEnabled ? 1f : 0.58f;

            if (toggleSfx != null) toggleSfx.SetState(sm.SfxEnabled, immediate);
            if (sliderSfx != null) sliderSfx.SetValueWithoutNotify(sm.SfxVolume);
            labelSfxPercent.SetText($"{Mathf.RoundToInt(sm.SfxVolume * 100f)}%");
            if (sfxSliderGroup != null) sfxSliderGroup.alpha = sm.SfxEnabled ? 1f : 0.58f;

            // Eye Care
            if (toggleEyeCare != null) toggleEyeCare.SetState(sm.EyeCareEnabled, immediate);
            UpdateIntervalButtons(sm.EyeCareIntervalMinutes);
            if (toggleEyeSound != null) toggleEyeSound.SetState(sm.EyeCareSoundEnabled, immediate);
            if (toggleAutoPause != null) toggleAutoPause.SetState(sm.EyeCareAutoPause, immediate);

            // Display & Comfort
            if (sliderBrightness != null) sliderBrightness.SetValueWithoutNotify(sm.BrightnessLevel);
            labelBrightnessPercent.SetText($"{Mathf.RoundToInt(sm.BrightnessLevel * 100f)}%");
            UpdateStepperVisuals(uiScaleOptions, sm.UiScaleIndex);
            UpdateStepperVisuals(textSizeOptions, sm.TextSizeIndex);
            if (toggleReduceEffects != null) toggleReduceEffects.SetState(sm.ReduceScreenEffects, immediate);

            // Reduced Flashing
            if (toggleReduceFlashing != null) toggleReduceFlashing.SetState(sm.ReduceFlashing, immediate);
        }

        private void UpdateIntervalButtons(int interval)
        {
            int idx = interval == 15 ? 0 : (interval == 30 ? 2 : 1);
            UpdateStepperVisuals(intervalOptions, idx);
        }

        private static void UpdateStepperVisuals(StepperOption[] options, int activeIndex)
        {
            if (options == null) return;
            for (int i = 0; i < options.Length; i++)
            {
                bool active = (i == activeIndex);
                if (options[i].background != null)
                {
                    options[i].background.sprite = active
                        ? SettingsUIThemeBuilder.StepperActiveSprite
                        : SettingsUIThemeBuilder.StepperInactiveSprite;
                    options[i].background.color = Color.white;
                }
                options[i].label.SetColor(Color.white);
            }
        }

        #endregion

        #region User Event Handlers (Strict Preservation of All Existing Bindings)

        private void OnToggleMusicClicked()
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.MusicEnabled = !sm.MusicEnabled;
            if (toggleMusic != null) toggleMusic.SetState(sm.MusicEnabled);
            if (musicSliderGroup != null) musicSliderGroup.alpha = sm.MusicEnabled ? 1f : 0.58f;
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnMusicSliderChanged(float val)
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.MusicVolume = val;
            labelMusicPercent.SetText($"{Mathf.RoundToInt(val * 100f)}%");
        }

        private void OnToggleSfxClicked()
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.SfxEnabled = !sm.SfxEnabled;
            if (toggleSfx != null) toggleSfx.SetState(sm.SfxEnabled);
            if (sfxSliderGroup != null) sfxSliderGroup.alpha = sm.SfxEnabled ? 1f : 0.58f;
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnSfxSliderChanged(float val)
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.SfxVolume = val;
            labelSfxPercent.SetText($"{Mathf.RoundToInt(val * 100f)}%");
        }

        private void OnToggleEyeCareClicked()
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.EyeCareEnabled = !sm.EyeCareEnabled;
            if (toggleEyeCare != null) toggleEyeCare.SetState(sm.EyeCareEnabled);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnSelectInterval(int minutes)
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.EyeCareIntervalMinutes = minutes;
            UpdateIntervalButtons(minutes);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnToggleEyeSoundClicked()
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.EyeCareSoundEnabled = !sm.EyeCareSoundEnabled;
            if (toggleEyeSound != null) toggleEyeSound.SetState(sm.EyeCareSoundEnabled);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnToggleAutoPauseClicked()
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.EyeCareAutoPause = !sm.EyeCareAutoPause;
            if (toggleAutoPause != null) toggleAutoPause.SetState(sm.EyeCareAutoPause);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnTestBreakScreenClicked()
        {
            if (isInBattleContext) return;

            KidAudioManager.Instance?.PlayButtonClick();
            EyeCareReminderManager rem = EyeCareReminderManager.Instance;
            if (rem == null) rem = FindAnyObjectByType<EyeCareReminderManager>();
            if (rem != null)
            {
                rem.TriggerReminder(true);
            }
        }

        private void OnBrightnessSliderChanged(float val)
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.BrightnessLevel = val;
            labelBrightnessPercent.SetText($"{Mathf.RoundToInt(val * 100f)}%");
        }

        private void OnSelectUiScale(int index)
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.UiScaleIndex = index;
            UpdateStepperVisuals(uiScaleOptions, index);
            KidAudioManager.Instance?.PlayButtonClick();
            FitModalToViewport();
        }

        private void OnSelectTextSize(int index)
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.TextSizeIndex = index;
            UpdateStepperVisuals(textSizeOptions, index);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnToggleReduceEffectsClicked()
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.ReduceScreenEffects = !sm.ReduceScreenEffects;
            if (toggleReduceEffects != null) toggleReduceEffects.SetState(sm.ReduceScreenEffects);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnToggleReduceFlashingClicked()
        {
            SettingsManager sm = ResolveSettingsManager();
            if (sm == null) return;
            sm.ReduceFlashing = !sm.ReduceFlashing;
            if (toggleReduceFlashing != null) toggleReduceFlashing.SetState(sm.ReduceFlashing);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnResetDefaultsClicked()
        {
            KidAudioManager.Instance?.PlayButtonClick();
            SettingsManager sm = ResolveSettingsManager();
            if (sm != null)
            {
                sm.ResetToDefaults();
                SyncUIFromSettings(immediate: false);
                FitModalToViewport();
                GameManager.Instance?.Notify("Settings reset to default values!");
            }
        }

        private void OnBackClicked()
        {
            KidAudioManager.Instance?.PlayButtonClick();
            CloseSettings();
        }

        #endregion
    }
}
