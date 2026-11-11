using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DigitDuelist
{
    /// <summary>
    /// Builds and drives the child-friendly, pixel-art fantasy RPG Settings Menu.
    /// Provides four clean, colorful sections accessible via header tabs:
    /// 1. 🎵 Audio Settings (Music on/off + 0-100% volume, SFX on/off + 0-100% volume)
    /// 2. 👁️ Eye Care Reminder (20-20-20 rule, 15/20/30 min intervals, sound toggle, auto-pause toggle, test break button)
    /// 3. 🖥️ Display & Comfort (Brightness slider 50-100%, UI Scale Small/Med/Large, Text Size Small/Med/Large, Screen Effects toggle)
    /// 4. 🛡️ Reduced Flashing (Dedicated eye protection toggle for calming strobes & hit flashes)
    /// Footer: Reset to Defaults and Back buttons.
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        public static SettingsMenuUI Instance { get; private set; }

        private enum SettingsTab
        {
            Audio,
            EyeCare,
            Display,
            Flashing
        }

        private SettingsTab activeTab = SettingsTab.Audio;

        // Parent card references
        private GameObject settingsRootPanel;
        private RectTransform cardContainer;
        private RectTransform contentContainer;

        // Tab Buttons
        private Button tabAudioBtn;
        private Button tabEyeCareBtn;
        private Button tabDisplayBtn;
        private Button tabFlashingBtn;
        private Image tabAudioImg;
        private Image tabEyeCareImg;
        private Image tabDisplayImg;
        private Image tabFlashingImg;

        // Section Panels
        private GameObject panelAudio;
        private GameObject panelEyeCare;
        private GameObject panelDisplay;
        private GameObject panelFlashing;

        // Audio Controls
        private Button toggleMusicBtn;
        private TextMeshProUGUI toggleMusicTxt;
        private Slider sliderMusic;
        private TextMeshProUGUI labelMusicPercent;

        private Button toggleSfxBtn;
        private TextMeshProUGUI toggleSfxTxt;
        private Slider sliderSfx;
        private TextMeshProUGUI labelSfxPercent;

        // Eye Care Controls
        private Button toggleEyeCareBtn;
        private TextMeshProUGUI toggleEyeCareTxt;
        private Button btnInterval15;
        private Button btnInterval20;
        private Button btnInterval30;
        private Image imgInterval15;
        private Image imgInterval20;
        private Image imgInterval30;
        private Button toggleEyeSoundBtn;
        private TextMeshProUGUI toggleEyeSoundTxt;
        private Button toggleAutoPauseBtn;
        private TextMeshProUGUI toggleAutoPauseTxt;

        // Display Controls
        private Slider sliderBrightness;
        private TextMeshProUGUI labelBrightnessPercent;
        private Button btnUiScaleSmall;
        private Button btnUiScaleMed;
        private Button btnUiScaleLarge;
        private Image imgUiScaleSmall;
        private Image imgUiScaleMed;
        private Image imgUiScaleLarge;

        private Button btnTextSmall;
        private Button btnTextMed;
        private Button btnTextLarge;
        private Image imgTextSmall;
        private Image imgTextMed;
        private Image imgTextLarge;

        private Button toggleReduceEffectsBtn;
        private TextMeshProUGUI toggleReduceEffectsTxt;

        // Reduced Flashing Controls
        private Button toggleReduceFlashingBtn;
        private TextMeshProUGUI toggleReduceFlashingTxt;
        private Image imgReduceFlashingBanner;

        // Visual Colors for Fantasy RPG Aesthetic
        private readonly Color colCardBorder = new Color(0.35f, 0.55f, 0.85f, 0.95f); // Arcane blue crest
        private readonly Color colCardBody = new Color(0.08f, 0.12f, 0.18f, 0.98f);   // Dark slate
        private readonly Color colActiveTab = new Color(0.24f, 0.48f, 0.78f, 1f);
        private readonly Color colInactiveTab = new Color(0.14f, 0.18f, 0.26f, 1f);
        private readonly Color colToggleOn = new Color(0.18f, 0.65f, 0.35f, 1f);      // Emerald ON
        private readonly Color colToggleOff = new Color(0.68f, 0.22f, 0.22f, 1f);     // Ruby OFF
        private readonly Color colSegmentActive = new Color(0.22f, 0.52f, 0.82f, 1f);
        private readonly Color colSegmentInactive = new Color(0.16f, 0.22f, 0.32f, 1f);

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(gameObject); return; }

            settingsRootPanel = gameObject;
            BuildSettingsUI();
        }

        private void OnEnable()
        {
            SyncUIFromSettings();
            SwitchTab(activeTab);
        }

        public static SettingsMenuUI EnsureInstance(GameObject panelGo)
        {
            if (panelGo == null) return null;
            SettingsMenuUI ui = panelGo.GetComponent<SettingsMenuUI>() ?? panelGo.AddComponent<SettingsMenuUI>();
            return ui;
        }

        #region Hierarchy Construction

        private void BuildSettingsUI()
        {
            // Dimmed atmospheric background scrim
            Image scrim = settingsRootPanel.GetComponent<Image>() ?? settingsRootPanel.AddComponent<Image>();
            scrim.color = new Color(0.04f, 0.06f, 0.10f, 0.92f);
            scrim.raycastTarget = true;

            // Remove or reuse old incomplete children
            Transform oldCard = settingsRootPanel.transform.Find("SettingsModalCard");
            if (oldCard != null) Destroy(oldCard.gameObject);

            // 1. Central Modal Dialog Card
            GameObject cardGo = CreateUIGameObject("SettingsModalCard", settingsRootPanel.transform);
            cardContainer = cardGo.GetComponent<RectTransform>();
            cardContainer.anchorMin = new Vector2(0.5f, 0.5f);
            cardContainer.anchorMax = new Vector2(0.5f, 0.5f);
            cardContainer.pivot = new Vector2(0.5f, 0.5f);
            cardContainer.anchoredPosition = Vector2.zero;
            cardContainer.sizeDelta = new Vector2(760f, 620f);

            Image borderImg = cardGo.AddComponent<Image>();
            borderImg.color = colCardBorder;
            borderImg.raycastTarget = false;

            // Inner body plate
            GameObject innerGo = CreateUIGameObject("CardInner", cardGo.transform);
            RectTransform innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(4f, 4f);
            innerRt.offsetMax = new Vector2(-4f, -4f);

            Image innerImg = innerGo.AddComponent<Image>();
            innerImg.color = colCardBody;
            innerImg.raycastTarget = false;

            // 2. Header Title Banner
            GameObject bannerGo = CreateUIGameObject("HeaderBanner", innerGo.transform);
            RectTransform bannerRt = bannerGo.GetComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0.5f, 1f);
            bannerRt.anchorMax = new Vector2(0.5f, 1f);
            bannerRt.pivot = new Vector2(0.5f, 1f);
            bannerRt.anchoredPosition = new Vector2(0f, -14f);
            bannerRt.sizeDelta = new Vector2(710f, 58f);

            Image bannerImg = bannerGo.AddComponent<Image>();
            bannerImg.color = new Color(0.18f, 0.28f, 0.44f, 1f);
            bannerImg.raycastTarget = false;

            GameObject titleTextGo = CreateUIGameObject("TitleLabel", bannerGo.transform);
            RectTransform titleRt = titleTextGo.GetComponent<RectTransform>();
            titleRt.anchorMin = Vector2.zero;
            titleRt.anchorMax = Vector2.one;
            titleRt.sizeDelta = Vector2.zero;

            TextMeshProUGUI titleTmp = titleTextGo.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "⚙️ GAME & COMFORT SETTINGS";
            titleTmp.fontSize = 25;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = Color.white;
            titleTmp.raycastTarget = false;

            // 3. Navigation Tab Bar (4 tabs)
            GameObject tabRowGo = CreateUIGameObject("TabNavigationRow", innerGo.transform);
            RectTransform tabRowRt = tabRowGo.GetComponent<RectTransform>();
            tabRowRt.anchorMin = new Vector2(0.5f, 1f);
            tabRowRt.anchorMax = new Vector2(0.5f, 1f);
            tabRowRt.pivot = new Vector2(0.5f, 1f);
            tabRowRt.anchoredPosition = new Vector2(0f, -80f);
            tabRowRt.sizeDelta = new Vector2(710f, 48f);

            tabAudioBtn = CreateTabButton(tabRowRt, "Tab_Audio", "🎵 Audio", new Vector2(-267f, 0f), out tabAudioImg, () => SwitchTab(SettingsTab.Audio));
            tabEyeCareBtn = CreateTabButton(tabRowRt, "Tab_EyeCare", "👁️ Eye Care", new Vector2(-89f, 0f), out tabEyeCareImg, () => SwitchTab(SettingsTab.EyeCare));
            tabDisplayBtn = CreateTabButton(tabRowRt, "Tab_Display", "🖥️ Display", new Vector2(89f, 0f), out tabDisplayImg, () => SwitchTab(SettingsTab.Display));
            tabFlashingBtn = CreateTabButton(tabRowRt, "Tab_Flashing", "🛡️ Flashing", new Vector2(267f, 0f), out tabFlashingImg, () => SwitchTab(SettingsTab.Flashing));

            // 4. Central Content Viewport
            GameObject contentGo = CreateUIGameObject("SettingsContent", innerGo.transform);
            contentContainer = contentGo.GetComponent<RectTransform>();
            contentContainer.anchorMin = new Vector2(0.5f, 0.5f);
            contentContainer.anchorMax = new Vector2(0.5f, 0.5f);
            contentContainer.pivot = new Vector2(0.5f, 0.5f);
            contentContainer.anchoredPosition = new Vector2(0f, -22f);
            contentContainer.sizeDelta = new Vector2(710f, 380f);

            // Construct 4 section containers inside contentContainer
            BuildAudioSection(contentContainer);
            BuildEyeCareSection(contentContainer);
            BuildDisplaySection(contentContainer);
            BuildFlashingSection(contentContainer);

            // 5. Permanent Footer: Reset to Defaults and Back buttons
            GameObject footerGo = CreateUIGameObject("FooterBar", innerGo.transform);
            RectTransform footerRt = footerGo.GetComponent<RectTransform>();
            footerRt.anchorMin = new Vector2(0.5f, 0f);
            footerRt.anchorMax = new Vector2(0.5f, 0f);
            footerRt.pivot = new Vector2(0.5f, 0f);
            footerRt.anchoredPosition = new Vector2(0f, 18f);
            footerRt.sizeDelta = new Vector2(710f, 54f);

            // Reset Button
            GameObject resetBtnGo = CreateUIGameObject("Btn_ResetDefaults", footerRt);
            RectTransform resetRt = resetBtnGo.GetComponent<RectTransform>();
            resetRt.anchorMin = new Vector2(0f, 0.5f);
            resetRt.anchorMax = new Vector2(0f, 0.5f);
            resetRt.pivot = new Vector2(0f, 0.5f);
            resetRt.anchoredPosition = new Vector2(10f, 0f);
            resetRt.sizeDelta = new Vector2(270f, 48f);

            Image resetImg = resetBtnGo.AddComponent<Image>();
            resetImg.color = new Color(0.38f, 0.28f, 0.22f, 1f);
            resetImg.raycastTarget = true;

            Button resetBtn = resetBtnGo.AddComponent<Button>();
            resetBtn.onClick.AddListener(OnResetDefaultsClicked);

            CreateButtonLabel(resetBtnGo.transform, "🔄 RESET DEFAULTS", 18);

            // Back Button
            GameObject backBtnGo = CreateUIGameObject("Btn_SettingsBack", footerRt);
            RectTransform backRt = backBtnGo.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(1f, 0.5f);
            backRt.anchorMax = new Vector2(1f, 0.5f);
            backRt.pivot = new Vector2(1f, 0.5f);
            backRt.anchoredPosition = new Vector2(-10f, 0f);
            backRt.sizeDelta = new Vector2(240f, 48f);

            Image backImg = backBtnGo.AddComponent<Image>();
            backImg.color = new Color(0.24f, 0.32f, 0.46f, 1f);
            backImg.raycastTarget = true;

            Button backBtn = backBtnGo.AddComponent<Button>();
            backBtn.onClick.AddListener(OnBackClicked);

            CreateButtonLabel(backBtnGo.transform, "⬅️ BACK", 20);
        }

        private Button CreateTabButton(Transform parent, string name, string label, Vector2 pos, out Image img, UnityEngine.Events.UnityAction onClick)
        {
            GameObject tabGo = CreateUIGameObject(name, parent);
            RectTransform rt = tabGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(170f, 42f);

            img = tabGo.AddComponent<Image>();
            img.color = colInactiveTab;
            img.raycastTarget = true;

            Button btn = tabGo.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            CreateButtonLabel(tabGo.transform, label, 18);
            return btn;
        }

        #endregion

        #region Section 1: Audio Settings UI

        private void BuildAudioSection(Transform parent)
        {
            panelAudio = CreateSectionPanel(parent, "Section_Audio");

            // Info Header
            CreateSectionHeader(panelAudio.transform, "🎵 BACKGROUND MUSIC & SOUND EFFECTS", "Adjust volume levels or toggle audio categories for peaceful play.");

            // Music Controls Card
            GameObject musicCard = CreateSubTray(panelAudio.transform, "MusicTray", new Vector2(0f, 35f), new Vector2(670f, 110f));
            CreateLabel(musicCard.transform, "Background Music:", new Vector2(-200f, 22f), 20, FontStyles.Bold, Color.white);

            toggleMusicBtn = CreateTogglePill(musicCard.transform, "Toggle_Music", new Vector2(210f, 22f), out toggleMusicTxt, OnToggleMusicClicked);
            sliderMusic = CreateSlider(musicCard.transform, "Slider_Music", new Vector2(-40f, -22f), new Vector2(400f, 24f), OnMusicSliderChanged);
            labelMusicPercent = CreateLabel(musicCard.transform, "70%", new Vector2(210f, -22f), 20, FontStyles.Bold, new Color(0.4f, 0.85f, 1f));

            // SFX Controls Card
            GameObject sfxCard = CreateSubTray(panelAudio.transform, "SfxTray", new Vector2(0f, -95f), new Vector2(670f, 110f));
            CreateLabel(sfxCard.transform, "Sound Effects (SFX):", new Vector2(-200f, 22f), 20, FontStyles.Bold, Color.white);

            toggleSfxBtn = CreateTogglePill(sfxCard.transform, "Toggle_SFX", new Vector2(210f, 22f), out toggleSfxTxt, OnToggleSfxClicked);
            sliderSfx = CreateSlider(sfxCard.transform, "Slider_SFX", new Vector2(-40f, -22f), new Vector2(400f, 24f), OnSfxSliderChanged);
            labelSfxPercent = CreateLabel(sfxCard.transform, "80%", new Vector2(210f, -22f), 20, FontStyles.Bold, new Color(0.4f, 0.85f, 1f));
        }

        #endregion

        #region Section 2: Eye Care Reminder UI

        private void BuildEyeCareSection(Transform parent)
        {
            panelEyeCare = CreateSectionPanel(parent, "Section_EyeCare");

            CreateSectionHeader(panelEyeCare.transform, "👁️ EYE CARE REMINDER (20-20-20 RULE)", "Protects young eyes: every 20 minutes, look 20 feet away for 20 seconds.");

            GameObject eyeCard = CreateSubTray(panelEyeCare.transform, "EyeCareTray", new Vector2(0f, -30f), new Vector2(670f, 255f));

            // Eye Reminder Master Toggle
            CreateLabel(eyeCard.transform, "Eye Rest Reminder:", new Vector2(-180f, 85f), 19, FontStyles.Bold, Color.white);
            toggleEyeCareBtn = CreateTogglePill(eyeCard.transform, "Toggle_EyeCare", new Vector2(200f, 85f), out toggleEyeCareTxt, OnToggleEyeCareClicked);

            // Interval Selector: [15 min] [20 min (Default)] [30 min]
            CreateLabel(eyeCard.transform, "Reminder Interval:", new Vector2(-180f, 32f), 19, FontStyles.Bold, Color.white);
            btnInterval15 = CreateSegmentButton(eyeCard.transform, "Btn_Interval15", "15 Min", new Vector2(40f, 32f), new Vector2(85f, 36f), out imgInterval15, () => OnSelectInterval(15));
            btnInterval20 = CreateSegmentButton(eyeCard.transform, "Btn_Interval20", "20 Min", new Vector2(135f, 32f), new Vector2(85f, 36f), out imgInterval20, () => OnSelectInterval(20));
            btnInterval30 = CreateSegmentButton(eyeCard.transform, "Btn_Interval30", "30 Min", new Vector2(230f, 32f), new Vector2(85f, 36f), out imgInterval30, () => OnSelectInterval(30));

            // Reminder Sound Toggle
            CreateLabel(eyeCard.transform, "Gentle Chime Sound:", new Vector2(-180f, -20f), 19, FontStyles.Bold, Color.white);
            toggleEyeSoundBtn = CreateTogglePill(eyeCard.transform, "Toggle_EyeSound", new Vector2(200f, -20f), out toggleEyeSoundTxt, OnToggleEyeSoundClicked);

            // Auto-Pause Game Toggle
            CreateLabel(eyeCard.transform, "Auto-Pause Duel on Break:", new Vector2(-180f, -70f), 19, FontStyles.Bold, Color.white);
            toggleAutoPauseBtn = CreateTogglePill(eyeCard.transform, "Toggle_AutoPause", new Vector2(200f, -70f), out toggleAutoPauseTxt, OnToggleAutoPauseClicked);

            // Quick Test Button
            GameObject testBtnGo = CreateUIGameObject("Btn_TestEyeBreak", panelEyeCare.transform);
            RectTransform testRt = testBtnGo.GetComponent<RectTransform>();
            testRt.anchoredPosition = new Vector2(0f, 138f);
            testRt.sizeDelta = new Vector2(360f, 40f);

            Image testImg = testBtnGo.AddComponent<Image>();
            testImg.color = new Color(0.18f, 0.45f, 0.35f, 1f);
            testImg.raycastTarget = true;

            Button testBtn = testBtnGo.AddComponent<Button>();
            testBtn.onClick.AddListener(OnTestBreakScreenClicked);

            CreateButtonLabel(testBtnGo.transform, "👁️ PREVIEW 20-SEC REST SCREEN", 16);
        }

        #endregion

        #region Section 3: Display & Visual Comfort UI

        private void BuildDisplaySection(Transform parent)
        {
            panelDisplay = CreateSectionPanel(parent, "Section_Display");

            CreateSectionHeader(panelDisplay.transform, "🖥️ DISPLAY & VISUAL COMFORT", "Calm visual presentation tailored for comfortable, strain-free viewing.");

            GameObject dispCard = CreateSubTray(panelDisplay.transform, "DisplayTray", new Vector2(0f, -20f), new Vector2(670f, 275f));

            // Brightness Slider (50% to 100%)
            CreateLabel(dispCard.transform, "Display Brightness:", new Vector2(-200f, 95f), 19, FontStyles.Bold, Color.white);
            sliderBrightness = CreateSlider(dispCard.transform, "Slider_Brightness", new Vector2(-40f, 58f), new Vector2(400f, 24f), OnBrightnessSliderChanged, 0.5f, 1.0f);
            labelBrightnessPercent = CreateLabel(dispCard.transform, "100%", new Vector2(210f, 58f), 20, FontStyles.Bold, new Color(0.4f, 0.85f, 1f));

            // UI Scale: [Small (85%)] [Medium (100%)] [Large (115%)]
            CreateLabel(dispCard.transform, "UI Interface Scale:", new Vector2(-190f, 10f), 19, FontStyles.Bold, Color.white);
            btnUiScaleSmall = CreateSegmentButton(dispCard.transform, "Btn_UiSmall", "Small (85%)", new Vector2(20f, 10f), new Vector2(110f, 36f), out imgUiScaleSmall, () => OnSelectUiScale(0));
            btnUiScaleMed = CreateSegmentButton(dispCard.transform, "Btn_UiMed", "Medium (100%)", new Vector2(140f, 10f), new Vector2(120f, 36f), out imgUiScaleMed, () => OnSelectUiScale(1));
            btnUiScaleLarge = CreateSegmentButton(dispCard.transform, "Btn_UiLarge", "Large (115%)", new Vector2(270f, 10f), new Vector2(115f, 36f), out imgUiScaleLarge, () => OnSelectUiScale(2));

            // Text Size: [Small] [Medium] [Large]
            CreateLabel(dispCard.transform, "Quiz Text Size:", new Vector2(-190f, -42f), 19, FontStyles.Bold, Color.white);
            btnTextSmall = CreateSegmentButton(dispCard.transform, "Btn_TxtSmall", "Small", new Vector2(30f, -42f), new Vector2(90f, 36f), out imgTextSmall, () => OnSelectTextSize(0));
            btnTextMed = CreateSegmentButton(dispCard.transform, "Btn_TxtMed", "Medium", new Vector2(140f, -42f), new Vector2(100f, 36f), out imgTextMed, () => OnSelectTextSize(1));
            btnTextLarge = CreateSegmentButton(dispCard.transform, "Btn_TxtLarge", "Large", new Vector2(255f, -42f), new Vector2(90f, 36f), out imgTextLarge, () => OnSelectTextSize(2));

            // Reduce Screen Effects Toggle
            CreateLabel(dispCard.transform, "Calm Screen Transitions:", new Vector2(-190f, -95f), 19, FontStyles.Bold, Color.white);
            toggleReduceEffectsBtn = CreateTogglePill(dispCard.transform, "Toggle_ScreenEffects", new Vector2(200f, -95f), out toggleReduceEffectsTxt, OnToggleReduceEffectsClicked);
        }

        #endregion

        #region Section 4: Reduced Flashing Effects UI

        private void BuildFlashingSection(Transform parent)
        {
            panelFlashing = CreateSectionPanel(parent, "Section_Flashing");

            CreateSectionHeader(panelFlashing.transform, "🛡️ REDUCED FLASHING EFFECTS", "Photosensitivity protection: replaces rapid flashes and strobes with soft, calm cues.");

            GameObject flashCard = CreateSubTray(panelFlashing.transform, "FlashingTray", new Vector2(0f, -10f), new Vector2(670f, 260f));

            // Large Hero Banner Card for the setting
            GameObject heroBanner = CreateUIGameObject("HeroFlashingPlate", flashCard.transform);
            RectTransform heroRt = heroBanner.GetComponent<RectTransform>();
            heroRt.anchoredPosition = new Vector2(0f, 50f);
            heroRt.sizeDelta = new Vector2(630f, 90f);

            imgReduceFlashingBanner = heroBanner.AddComponent<Image>();
            imgReduceFlashingBanner.color = new Color(0.12f, 0.28f, 0.22f, 0.95f); // Calm forest tone
            imgReduceFlashingBanner.raycastTarget = false;

            CreateLabel(heroBanner.transform, "🛡️ Reduce Flashing Effects", new Vector2(-120f, 15f), 22, FontStyles.Bold, Color.white);
            CreateLabel(heroBanner.transform, "Softens combat hit flashes, disables camera shake strobes, and calms transitions.", new Vector2(-30f, -18f), 15, FontStyles.Italic, new Color(0.8f, 0.95f, 0.88f));

            toggleReduceFlashingBtn = CreateTogglePill(heroBanner.transform, "Toggle_ReduceFlashing", new Vector2(230f, 0f), out toggleReduceFlashingTxt, OnToggleReduceFlashingClicked);

            // Educational explanation of child-friendly protection
            GameObject descGo = CreateUIGameObject("FlashingExplanation", flashCard.transform);
            RectTransform descRt = descGo.GetComponent<RectTransform>();
            descRt.anchoredPosition = new Vector2(0f, -48f);
            descRt.sizeDelta = new Vector2(620f, 85f);

            TextMeshProUGUI descTmp = descGo.AddComponent<TextMeshProUGUI>();
            descTmp.text = "<b>Why this matters:</b> Rapid screen flashing and high-contrast strobing can cause visual fatigue or discomfort for children. Keeping this <b>ON</b> provides pleasant, clear combat feedback without harsh flashes.";
            descTmp.fontSize = 16;
            descTmp.alignment = TextAlignmentOptions.Center;
            descTmp.color = new Color(0.85f, 0.92f, 0.98f, 0.90f);
            descTmp.raycastTarget = false;
        }

        #endregion

        #region Helper Creators

        private static GameObject CreateUIGameObject(string name, Transform parent = null)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            if (parent != null) go.transform.SetParent(parent, false);
            return go;
        }

        private GameObject CreateSectionPanel(Transform parent, string name)
        {
            GameObject panel = CreateUIGameObject(name, parent);
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;
            return panel;
        }

        private void CreateSectionHeader(Transform parent, string title, string subtitle)
        {
            GameObject headerGo = CreateUIGameObject("SectionHeader", parent);
            RectTransform rt = headerGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, 0f);
            rt.sizeDelta = new Vector2(680f, 50f);

            TextMeshProUGUI tmp = headerGo.AddComponent<TextMeshProUGUI>();
            tmp.text = $"<color=#80D8FF><b>{title}</b></color>\n<size=15><color=#CFD8DC>{subtitle}</color></size>";
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        private GameObject CreateSubTray(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject tray = CreateUIGameObject(name, parent);
            RectTransform rt = tray.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = tray.AddComponent<Image>();
            img.color = new Color(0.05f, 0.08f, 0.12f, 0.92f);
            img.raycastTarget = false;

            return tray;
        }

        private TextMeshProUGUI CreateLabel(Transform parent, string text, Vector2 pos, float size, FontStyles style, Color color)
        {
            GameObject go = CreateUIGameObject("Label", parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(400f, 35f);

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.raycastTarget = false;
            return tmp;
        }

        private void CreateButtonLabel(Transform parent, string text, float size)
        {
            GameObject go = CreateUIGameObject("Label", parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        private Button CreateTogglePill(Transform parent, string name, Vector2 pos, out TextMeshProUGUI labelTxt, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreateUIGameObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(105f, 38f);

            Image img = go.AddComponent<Image>();
            img.color = colToggleOn;
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            GameObject lblGo = CreateUIGameObject("Label", go.transform);
            RectTransform lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.sizeDelta = Vector2.zero;

            labelTxt = lblGo.AddComponent<TextMeshProUGUI>();
            labelTxt.text = "ON";
            labelTxt.fontSize = 19;
            labelTxt.fontStyle = FontStyles.Bold;
            labelTxt.color = Color.white;
            labelTxt.alignment = TextAlignmentOptions.Center;
            labelTxt.raycastTarget = false;

            return btn;
        }

        private Button CreateSegmentButton(Transform parent, string name, string label, Vector2 pos, Vector2 size, out Image img, UnityEngine.Events.UnityAction onClick)
        {
            GameObject go = CreateUIGameObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            img = go.AddComponent<Image>();
            img.color = colSegmentInactive;
            img.raycastTarget = true;

            Button btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            CreateButtonLabel(go.transform, label, 16);
            return btn;
        }

        private Slider CreateSlider(Transform parent, string name, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction<float> onValueChanged, float min = 0f, float max = 1f)
        {
            GameObject sliderGo = CreateUIGameObject(name, parent);
            RectTransform rt = sliderGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Slider slider = sliderGo.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;

            // Background
            GameObject bgGo = CreateUIGameObject("Background", sliderGo.transform);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0.25f);
            bgRt.anchorMax = new Vector2(1f, 0.75f);
            bgRt.sizeDelta = Vector2.zero;
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.12f, 0.16f, 0.24f, 1f);
            bgImg.raycastTarget = false;

            // Fill Area
            GameObject fillArea = CreateUIGameObject("Fill Area", sliderGo.transform);
            RectTransform faRt = fillArea.GetComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.25f);
            faRt.anchorMax = new Vector2(1f, 0.75f);
            faRt.offsetMin = new Vector2(5f, 0f);
            faRt.offsetMax = new Vector2(-5f, 0f);

            GameObject fill = CreateUIGameObject("Fill", fillArea.transform);
            RectTransform fillRt = fill.GetComponent<RectTransform>();
            fillRt.sizeDelta = Vector2.zero;
            Image fillImg = fill.AddComponent<Image>();
            fillImg.color = new Color(0.24f, 0.65f, 0.95f, 1f); // Vibrant light blue fill
            fillImg.raycastTarget = false;

            // Handle Area
            GameObject handleArea = CreateUIGameObject("Handle Slide Area", sliderGo.transform);
            RectTransform haRt = handleArea.GetComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(12f, 0f);
            haRt.offsetMax = new Vector2(-12f, 0f);

            GameObject handle = CreateUIGameObject("Handle", handleArea.transform);
            RectTransform hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(28f, 28f);
            Image hImg = handle.AddComponent<Image>();
            hImg.color = Color.white;
            hImg.raycastTarget = true;

            slider.targetGraphic = hImg;
            slider.fillRect = fillRt;
            slider.handleRect = hRt;
            slider.direction = Slider.Direction.LeftToRight;

            slider.onValueChanged.AddListener(onValueChanged);
            return slider;
        }

        #endregion

        #region Tab Switching & UI Sync

        private void SwitchTab(SettingsTab tab)
        {
            activeTab = tab;

            if (panelAudio != null) panelAudio.SetActive(tab == SettingsTab.Audio);
            if (panelEyeCare != null) panelEyeCare.SetActive(tab == SettingsTab.EyeCare);
            if (panelDisplay != null) panelDisplay.SetActive(tab == SettingsTab.Display);
            if (panelFlashing != null) panelFlashing.SetActive(tab == SettingsTab.Flashing);

            // Highlight active tab
            if (tabAudioImg != null) tabAudioImg.color = (tab == SettingsTab.Audio) ? colActiveTab : colInactiveTab;
            if (tabEyeCareImg != null) tabEyeCareImg.color = (tab == SettingsTab.EyeCare) ? colActiveTab : colInactiveTab;
            if (tabDisplayImg != null) tabDisplayImg.color = (tab == SettingsTab.Display) ? colActiveTab : colInactiveTab;
            if (tabFlashingImg != null) tabFlashingImg.color = (tab == SettingsTab.Flashing) ? colActiveTab : colInactiveTab;

            KidAudioManager.Instance?.PlayButtonClick();
        }

        /// <summary>
        /// Reads all stored preferences from SettingsManager and updates controls and labels.
        /// </summary>
        public void SyncUIFromSettings()
        {
            SettingsManager sm = SettingsManager.Instance ?? FindFirstObjectByType<SettingsManager>();
            if (sm == null) return;

            // Audio
            UpdateToggleUI(toggleMusicBtn, toggleMusicTxt, sm.MusicEnabled);
            if (sliderMusic != null) sliderMusic.SetValueWithoutNotify(sm.MusicVolume);
            if (labelMusicPercent != null) labelMusicPercent.text = $"{Mathf.RoundToInt(sm.MusicVolume * 100f)}%";

            UpdateToggleUI(toggleSfxBtn, toggleSfxTxt, sm.SfxEnabled);
            if (sliderSfx != null) sliderSfx.SetValueWithoutNotify(sm.SfxVolume);
            if (labelSfxPercent != null) labelSfxPercent.text = $"{Mathf.RoundToInt(sm.SfxVolume * 100f)}%";

            // Eye Care
            UpdateToggleUI(toggleEyeCareBtn, toggleEyeCareTxt, sm.EyeCareEnabled);
            UpdateIntervalButtons(sm.EyeCareIntervalMinutes);
            UpdateToggleUI(toggleEyeSoundBtn, toggleEyeSoundTxt, sm.EyeCareSoundEnabled);
            UpdateToggleUI(toggleAutoPauseBtn, toggleAutoPauseTxt, sm.EyeCareAutoPause);

            // Display
            if (sliderBrightness != null) sliderBrightness.SetValueWithoutNotify(sm.BrightnessLevel);
            if (labelBrightnessPercent != null) labelBrightnessPercent.text = $"{Mathf.RoundToInt(sm.BrightnessLevel * 100f)}%";
            UpdateUiScaleButtons(sm.UiScaleIndex);
            UpdateTextSizeButtons(sm.TextSizeIndex);
            UpdateToggleUI(toggleReduceEffectsBtn, toggleReduceEffectsTxt, sm.ReduceScreenEffects);

            // Reduced Flashing
            UpdateToggleUI(toggleReduceFlashingBtn, toggleReduceFlashingTxt, sm.ReduceFlashing);
            if (imgReduceFlashingBanner != null)
            {
                imgReduceFlashingBanner.color = sm.ReduceFlashing ? new Color(0.12f, 0.32f, 0.24f, 0.95f) : new Color(0.24f, 0.16f, 0.16f, 0.95f);
            }
        }

        private void UpdateToggleUI(Button btn, TextMeshProUGUI txt, bool isOn)
        {
            if (btn != null)
            {
                Image img = btn.GetComponent<Image>();
                if (img != null) img.color = isOn ? colToggleOn : colToggleOff;
            }
            if (txt != null)
            {
                txt.text = isOn ? "ON" : "OFF";
            }
        }

        private void UpdateIntervalButtons(int interval)
        {
            if (imgInterval15 != null) imgInterval15.color = (interval == 15) ? colSegmentActive : colSegmentInactive;
            if (imgInterval20 != null) imgInterval20.color = (interval == 20) ? colSegmentActive : colSegmentInactive;
            if (imgInterval30 != null) imgInterval30.color = (interval == 30) ? colSegmentActive : colSegmentInactive;
        }

        private void UpdateUiScaleButtons(int index)
        {
            if (imgUiScaleSmall != null) imgUiScaleSmall.color = (index == 0) ? colSegmentActive : colSegmentInactive;
            if (imgUiScaleMed != null) imgUiScaleMed.color = (index == 1) ? colSegmentActive : colSegmentInactive;
            if (imgUiScaleLarge != null) imgUiScaleLarge.color = (index == 2) ? colSegmentActive : colSegmentInactive;
        }

        private void UpdateTextSizeButtons(int index)
        {
            if (imgTextSmall != null) imgTextSmall.color = (index == 0) ? colSegmentActive : colSegmentInactive;
            if (imgTextMed != null) imgTextMed.color = (index == 1) ? colSegmentActive : colSegmentInactive;
            if (imgTextLarge != null) imgTextLarge.color = (index == 2) ? colSegmentActive : colSegmentInactive;
        }

        #endregion

        #region User Event Handlers

        private void OnToggleMusicClicked()
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.MusicEnabled = !sm.MusicEnabled;
            UpdateToggleUI(toggleMusicBtn, toggleMusicTxt, sm.MusicEnabled);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnMusicSliderChanged(float val)
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.MusicVolume = val;
            if (labelMusicPercent != null) labelMusicPercent.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void OnToggleSfxClicked()
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.SfxEnabled = !sm.SfxEnabled;
            UpdateToggleUI(toggleSfxBtn, toggleSfxTxt, sm.SfxEnabled);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnSfxSliderChanged(float val)
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.SfxVolume = val;
            if (labelSfxPercent != null) labelSfxPercent.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void OnToggleEyeCareClicked()
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.EyeCareEnabled = !sm.EyeCareEnabled;
            UpdateToggleUI(toggleEyeCareBtn, toggleEyeCareTxt, sm.EyeCareEnabled);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnSelectInterval(int minutes)
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.EyeCareIntervalMinutes = minutes;
            UpdateIntervalButtons(minutes);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnToggleEyeSoundClicked()
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.EyeCareSoundEnabled = !sm.EyeCareSoundEnabled;
            UpdateToggleUI(toggleEyeSoundBtn, toggleEyeSoundTxt, sm.EyeCareSoundEnabled);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnToggleAutoPauseClicked()
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.EyeCareAutoPause = !sm.EyeCareAutoPause;
            UpdateToggleUI(toggleAutoPauseBtn, toggleAutoPauseTxt, sm.EyeCareAutoPause);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnTestBreakScreenClicked()
        {
            KidAudioManager.Instance?.PlayButtonClick();
            EyeCareReminderManager rem = EyeCareReminderManager.Instance ?? FindFirstObjectByType<EyeCareReminderManager>();
            if (rem != null)
            {
                rem.TriggerReminder(true);
            }
        }

        private void OnBrightnessSliderChanged(float val)
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.BrightnessLevel = val;
            if (labelBrightnessPercent != null) labelBrightnessPercent.text = $"{Mathf.RoundToInt(val * 100f)}%";
        }

        private void OnSelectUiScale(int index)
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.UiScaleIndex = index;
            UpdateUiScaleButtons(index);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnSelectTextSize(int index)
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.TextSizeIndex = index;
            UpdateTextSizeButtons(index);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnToggleReduceEffectsClicked()
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.ReduceScreenEffects = !sm.ReduceScreenEffects;
            UpdateToggleUI(toggleReduceEffectsBtn, toggleReduceEffectsTxt, sm.ReduceScreenEffects);
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnToggleReduceFlashingClicked()
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm == null) return;
            sm.ReduceFlashing = !sm.ReduceFlashing;
            UpdateToggleUI(toggleReduceFlashingBtn, toggleReduceFlashingTxt, sm.ReduceFlashing);
            if (imgReduceFlashingBanner != null)
            {
                imgReduceFlashingBanner.color = sm.ReduceFlashing ? new Color(0.12f, 0.32f, 0.24f, 0.95f) : new Color(0.24f, 0.16f, 0.16f, 0.95f);
            }
            KidAudioManager.Instance?.PlayButtonClick();
        }

        private void OnResetDefaultsClicked()
        {
            KidAudioManager.Instance?.PlayButtonClick();
            SettingsManager sm = SettingsManager.Instance;
            if (sm != null)
            {
                sm.ResetToDefaults();
                SyncUIFromSettings();
                GameManager.Instance?.Notify("⚙️ Settings reset to default values!");
            }
        }

        private void OnBackClicked()
        {
            KidAudioManager.Instance?.PlayButtonClick();
            GameManager.Instance?.CloseSettings();
        }

        #endregion
    }
}

