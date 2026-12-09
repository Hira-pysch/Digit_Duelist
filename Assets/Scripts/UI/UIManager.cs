using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;


namespace DigitDuelist
{
    public enum BattleModalType
    {
        PauseMenu,
        LeaveDuel,
        Settings
    }

    /// <summary>
    /// Coordinates UI elements across all panels, binds duel stats, question displays,
    /// answer buttons, health bars, notification popups, mid-battle modal stack, and input module compatibility.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        /// <summary>
        /// True while any mid-battle pause, Leave Duel, or Settings modal is open on the stack.
        /// </summary>
        public static bool IsBattleModalOpen => Instance != null && Instance.battleModalStack.Count > 0;
        [Header("Subsystems")]
        [SerializeField] private GameManager gameManager;
        [SerializeField] private DuelController duelController;

        [Header("Gameplay Panel UI")]
        [SerializeField] private TextMeshProUGUI questionText;
        [SerializeField] private TextMeshProUGUI modeBadgeText;
        [SerializeField] private TextMeshProUGUI levelBadgeText;
        [SerializeField] private TextMeshProUGUI scoreText;
        [SerializeField] private TextMeshProUGUI streakText;

        [Header("Answer Buttons (4 Choices)")]
        [SerializeField] private Button[] choiceButtons = new Button[4];
        [SerializeField] private TextMeshProUGUI[] choiceButtonTexts = new TextMeshProUGUI[4];
        [SerializeField] private Image[] choiceButtonBackgrounds = new Image[4];

        [Header("Health & Timer Bars")]
        [SerializeField] private Slider playerHealthSlider;
        [SerializeField] private TextMeshProUGUI playerHealthText;
        [SerializeField] private Slider enemyHealthSlider;
        [SerializeField] private TextMeshProUGUI enemyHealthText;
        [SerializeField] private TextMeshProUGUI enemyNameText;
        [SerializeField] private Slider turnTimerSlider;

        [Header("Post Level / Rewards Panel")]
        [SerializeField] private TextMeshProUGUI postLevelTitleText;
        [SerializeField] private TextMeshProUGUI postLevelStatsText;

        [Header("Game Over Panel")]
        [SerializeField] private TextMeshProUGUI gameOverScoreText;
        [SerializeField] private TextMeshProUGUI gameOverLevelText;

        [Header("Notification / Toast")]
        [SerializeField] private GameObject notificationContainer;
        [SerializeField] private TextMeshProUGUI notificationText;

        private Color defaultButtonColor = Color.white;
        private Color correctButtonColor = Color.white;
        private Color wrongButtonColor = Color.white;
        private Coroutine questionPopCoroutine;

        private RectTransform playerNameRect;
        private RectTransform playerHealthPlateRect;
        private RectTransform enemyHealthPlateRect;
        private Image brightnessOverlayImage;

        // Cached shadow labels & HUD styling handles for the wooden-and-felt combat skin
        private TextMeshProUGUI questionTextShadow;
        private readonly TextMeshProUGUI[] choiceButtonTextShadows = new TextMeshProUGUI[4];
        private TextMeshProUGUI levelBadgeShadow;
        private TextMeshProUGUI modeBadgeShadow;
        private TextMeshProUGUI scoreTextShadow;
        private TextMeshProUGUI streakTextShadow;
        private TextMeshProUGUI playerHealthShadow;
        private TextMeshProUGUI enemyHealthShadow;
        private TextMeshProUGUI playerNameShadow;
        private TextMeshProUGUI enemyNameShadow;
        private TextMeshProUGUI notificationShadow;
        private RectTransform playerNameTrimRect;
        private RectTransform enemyNameTrimRect;

        // Responsive layout handles across desktop, tablet, and mobile viewports
        private RectTransform gameplayPanelRect;
        private RectTransform topLeftHudPlaqueRect;
        private RectTransform topCenterScorePlaqueRect;
        private RectTransform questionCardRect;
        private RectTransform pauseModalCardRect;
        private RectTransform victoryModalCardRect;
        private RectTransform defeatModalCardRect;
        private Button hudPauseButton;
        private Button hudExitButton;
        private Vector2 lastViewportSize;
        private Rect lastSafeArea;
        private float currentHealthPlateScale = 1f;
        private float currentChoiceLayoutScale = 1f;
        private float currentChoiceYOffset = 0f;

        // Live player stats strip & assist spell charge UI tracking
        private TextMeshProUGUI playerStatsHudText;
        private AssistSpellsController hookedAssistSpells;
        private readonly Dictionary<AssistSpellType, Button> spellButtons = new Dictionary<AssistSpellType, Button>();
        private readonly Dictionary<AssistSpellType, string> spellBaseLabels = new Dictionary<AssistSpellType, string>();

        // Mid-battle modal stack (PauseMenu / LeaveDuel -> Settings -> back to Pause / Resume)
        private readonly Stack<BattleModalType> battleModalStack = new Stack<BattleModalType>();
        private Coroutine pauseModalAnimCoroutine;

        // Practice Break modal & live top-center HUD Score tier accents
        private PracticeBreakModalController practiceBreakController;
        private Image hudScoreTierRimImage;
        private Image hudScoreTierMedalImage;

        private void Awake()
        {
            if (Instance == null) Instance = this;

            if (gameManager == null)
            {
                gameManager = GameManager.Instance;
                if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
            }
            if (duelController == null) duelController = FindAnyObjectByType<DuelController>();

            try { EnsureEventSystemModule(); } catch (Exception ex) { Debug.LogError($"[UIManager] EnsureEventSystemModule failed: {ex}"); }
            try { AutoFindMissingReferences(); } catch (Exception ex) { Debug.LogError($"[UIManager] AutoFindMissingReferences failed: {ex}"); }
            try { EnsureHUDExitButton(); } catch (Exception ex) { Debug.LogError($"[UIManager] EnsureHUDExitButton failed: {ex}"); }
            try { SetupAllButtonListeners(); } catch (Exception ex) { Debug.LogError($"[UIManager] SetupAllButtonListeners failed: {ex}"); }
            try { EnsureBrightnessOverlay(); } catch (Exception ex) { Debug.LogError($"[UIManager] EnsureBrightnessOverlay failed: {ex}"); }
            try { SetupCharacterHealthHUD(); } catch (Exception ex) { Debug.LogError($"[UIManager] SetupCharacterHealthHUD failed: {ex}"); }
            try { StyleAndPolishAllModalPanels(); } catch (Exception ex) { Debug.LogError($"[UIManager] StyleAndPolishAllModalPanels failed: {ex}"); }
            try { HookSettingsManager(); } catch (Exception ex) { Debug.LogError($"[UIManager] HookSettingsManager failed: {ex}"); }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void HookSettingsManager()
        {
            SettingsManager sm = SettingsManager.Instance ?? FindFirstObjectByType<SettingsManager>();
            if (sm != null)
            {
                sm.OnBrightnessChanged -= ApplyBrightness;
                sm.OnBrightnessChanged += ApplyBrightness;
                sm.OnUiScaleChanged -= ApplyUiScale;
                sm.OnUiScaleChanged += ApplyUiScale;
                sm.OnTextSizeChanged -= ApplyTextSize;
                sm.OnTextSizeChanged += ApplyTextSize;

                ApplyBrightness(sm.BrightnessLevel);
                ApplyUiScale(sm.UiScaleIndex);
                ApplyTextSize(sm.TextSizeIndex);
            }
        }

        private void EnsureBrightnessOverlay()
        {
            if (brightnessOverlayImage != null) return;

            Transform canvasTrans = null;
            Canvas c = FindFirstObjectByType<Canvas>();
            if (c != null) canvasTrans = c.transform;
            if (canvasTrans == null)
            {
                GameObject canvasGo = GameObject.Find("DigitDuelist_Canvas");
                if (canvasGo != null) canvasTrans = canvasGo.transform;
            }
            if (canvasTrans == null) return;

            Transform existing = canvasTrans.Find("ScreenBrightnessOverlay");
            GameObject overlayGo;
            if (existing != null)
            {
                overlayGo = existing.gameObject;
            }
            else
            {
                overlayGo = new GameObject("ScreenBrightnessOverlay", typeof(RectTransform));
                overlayGo.transform.SetParent(canvasTrans, false);
                overlayGo.transform.SetAsLastSibling();
            }

            RectTransform rt = overlayGo.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.sizeDelta = Vector2.zero;
                rt.anchoredPosition = Vector2.zero;
            }

            brightnessOverlayImage = overlayGo.GetComponent<Image>() ?? overlayGo.AddComponent<Image>();
            brightnessOverlayImage.color = new Color(0f, 0f, 0f, 0f);
            brightnessOverlayImage.raycastTarget = false; // NEVER blocks clicks!

            if (SettingsManager.Instance != null)
            {
                float alpha = Mathf.Clamp01(1f - SettingsManager.Instance.BrightnessLevel) * 0.95f;
                brightnessOverlayImage.color = new Color(0f, 0f, 0f, alpha);
            }
        }

        public void ApplyBrightness(float brightness)
        {
            if (brightnessOverlayImage == null)
            {
                EnsureBrightnessOverlay();
            }
            if (brightnessOverlayImage != null)
            {
                // At 1.0 (100% brightness): alpha = 0 (no darkening)
                // At 0.5 (50% brightness): alpha = 0.48 (comfortable dimming)
                float alpha = Mathf.Clamp01(1f - brightness) * 0.95f;
                brightnessOverlayImage.color = new Color(0f, 0f, 0f, alpha);
            }
        }

        public void ApplyUiScale(int scaleIndex)
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) return;

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            switch (scaleIndex)
            {
                case 0: // Small (85% scale)
                    scaler.referenceResolution = new Vector2(2258f, 1270f);
                    break;
                case 1: // Medium (100% default scale)
                    scaler.referenceResolution = new Vector2(1920f, 1080f);
                    break;
                case 2: // Large (115% scale)
                    scaler.referenceResolution = new Vector2(1670f, 939f);
                    break;
            }

            // Force immediate canvas layout update so live battle HUD & modals resize while paused
            Canvas.ForceUpdateCanvases();
            ApplyResponsiveLayoutsIfNeeded(force: true);
        }

        public void ApplyTextSize(int textSizeIndex)
        {
            float multiplier = 1f;
            switch (textSizeIndex)
            {
                case 0: multiplier = 0.88f; break;
                case 1: multiplier = 1.00f; break;
                case 2: multiplier = 1.18f; break;
            }

            if (questionText != null)
            {
                questionText.fontSize = 48f * multiplier;
                if (questionTextShadow != null) questionTextShadow.fontSize = questionText.fontSize;
            }

            if (choiceButtonTexts != null)
            {
                for (int i = 0; i < choiceButtonTexts.Length; i++)
                {
                    var txt = choiceButtonTexts[i];
                    if (txt != null) txt.fontSize = 34f * multiplier;
                    if (i < choiceButtonTextShadows.Length && choiceButtonTextShadows[i] != null)
                    {
                        choiceButtonTextShadows[i].fontSize = 34f * multiplier;
                    }
                }
            }
        }

        private void OnEnable()
        {
            if (duelController != null)
            {
                duelController.OnNewQuestionGenerated += UpdateQuestionUI;
                duelController.OnAnswerEvaluated += HandleAnswerFeedback;
                duelController.OnPlayerHealthChanged += UpdatePlayerHealthUI;
                duelController.OnEnemyHealthChanged += UpdateEnemyHealthUI;
                duelController.OnTimerTick += UpdateTimerUI;
                duelController.OnStreakChanged += UpdateStreakUI;
                duelController.OnPlayerStatsChanged += UpdatePlayerStatsUI;
            }

            if (gameManager != null)
            {
                gameManager.OnStateChanged += HandleStateChanged;
                gameManager.OnNotificationMessage += ShowNotification;
            }

            HookAssistSpellsController();
        }

        private void OnDisable()
        {
            if (duelController != null)
            {
                duelController.OnNewQuestionGenerated -= UpdateQuestionUI;
                duelController.OnAnswerEvaluated -= HandleAnswerFeedback;
                duelController.OnPlayerHealthChanged -= UpdatePlayerHealthUI;
                duelController.OnEnemyHealthChanged -= UpdateEnemyHealthUI;
                duelController.OnTimerTick -= UpdateTimerUI;
                duelController.OnStreakChanged -= UpdateStreakUI;
                duelController.OnPlayerStatsChanged -= UpdatePlayerStatsUI;
            }

            if (gameManager != null)
            {
                gameManager.OnStateChanged -= HandleStateChanged;
                gameManager.OnNotificationMessage -= ShowNotification;
            }

            UnhookAssistSpellsController();
        }

        private void Start()
        {
            if (notificationContainer != null) notificationContainer.SetActive(false);
            ApplyResponsiveLayoutsIfNeeded(force: true);
            PositionElevatedHealthCards();
            SetupAllButtonListeners();
            HookAssistSpellsController();
            if (gameManager != null && gameManager.CurrentPlayerData != null)
            {
                UpdatePlayerStatsUI(gameManager.CurrentPlayerData);
            }
        }

        private void LateUpdate()
        {
            ApplyResponsiveLayoutsIfNeeded(force: false);
        }

        private GameObject FindScenePanel(string panelName)
        {
            GameObject activeGo = GameObject.Find(panelName);
            if (activeGo != null) return activeGo;

            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Canvas c in canvases)
            {
                if (c == null) continue;
                Transform found = FindChildRecursive(c.transform, panelName);
                if (found != null) return found.gameObject;
            }

            RectTransform[] allRects = FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (RectTransform rt in allRects)
            {
                if (rt != null && rt.gameObject.name.Equals(panelName, StringComparison.OrdinalIgnoreCase))
                {
                    return rt.gameObject;
                }
            }

            return null;
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name.Equals(targetName, StringComparison.OrdinalIgnoreCase)) return child;
                Transform nested = FindChildRecursive(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        /// <summary>
        /// Configures elevated, symmetrically anchored Player (Top-Left) and Enemy (Top-Right)
        /// RPG status cards in the upper canopy zone, parenting all card elements cleanly under
        /// their respective plates with Top-Center (0.5, 1) pivots for safe UI scaling.
        /// </summary>
        private void SetupCharacterHealthHUD()
        {
            GameObject gpGo = FindScenePanel("Gameplay_Panel");
            Transform hudParent = gpGo != null ? gpGo.transform : null;
            if (hudParent == null && playerHealthSlider != null) hudParent = playerHealthSlider.transform.parent;
            if (hudParent == null && enemyHealthSlider != null) hudParent = enemyHealthSlider.transform.parent;
            if (hudParent == null) return;

            gameplayPanelRect = hudParent as RectTransform;

            TextMeshProUGUI playerNameTmp = null;
            if (playerNameRect == null)
            {
                TextMeshProUGUI[] labels = hudParent.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (TextMeshProUGUI lbl in labels)
                {
                    if (lbl != null && lbl != playerHealthText && lbl != enemyHealthText && lbl != enemyNameText &&
                        lbl.text != null && lbl.text.IndexOf("Player", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        playerNameTmp = lbl;
                        playerNameRect = lbl.GetComponent<RectTransform>();
                        break;
                    }
                }
            }
            else
            {
                playerNameTmp = playerNameRect.GetComponent<TextMeshProUGUI>();
            }

            if (playerNameTmp != null)
            {
                playerNameTmp.fontSize = 19f;
                playerNameTmp.enableAutoSizing = true;
                playerNameTmp.fontSizeMin = 13f;
                playerNameTmp.fontSizeMax = 19f;
                playerNameTmp.fontStyle = FontStyles.Bold;
                playerNameTmp.alignment = TextAlignmentOptions.Center;
                playerNameTmp.textWrappingMode = TextWrappingModes.NoWrap;
                playerNameTmp.overflowMode = TextOverflowModes.Ellipsis;
                playerNameTmp.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(playerNameTmp, Color.white, 0f);
                playerNameShadow = EnsureAttachedShadowLabel(playerNameTmp, "Name_Shadow", new Vector2(0f, -2f));
            }

            if (enemyNameText != null)
            {
                enemyNameText.fontSize = 19f;
                enemyNameText.enableAutoSizing = true;
                enemyNameText.fontSizeMin = 13f;
                enemyNameText.fontSizeMax = 19f;
                enemyNameText.fontStyle = FontStyles.Bold;
                enemyNameText.alignment = TextAlignmentOptions.Center;
                enemyNameText.textWrappingMode = TextWrappingModes.NoWrap;
                enemyNameText.overflowMode = TextOverflowModes.Ellipsis;
                enemyNameText.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(enemyNameText, Color.white, 0f);
                enemyNameShadow = EnsureAttachedShadowLabel(enemyNameText, "Name_Shadow", new Vector2(0f, -2f));
            }

            if (playerHealthText != null)
            {
                playerHealthText.fontSize = 21f;
                playerHealthText.fontStyle = FontStyles.Bold;
                playerHealthText.alignment = TextAlignmentOptions.Center;
                playerHealthText.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(playerHealthText, Color.white, 0f);
                playerHealthShadow = EnsureAttachedShadowLabel(playerHealthText, "HP_Shadow", new Vector2(1.5f, -2f));
            }

            if (enemyHealthText != null)
            {
                enemyHealthText.fontSize = 21f;
                enemyHealthText.fontStyle = FontStyles.Bold;
                enemyHealthText.alignment = TextAlignmentOptions.Center;
                enemyHealthText.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(enemyHealthText, Color.white, 0f);
                enemyHealthShadow = EnsureAttachedShadowLabel(enemyHealthText, "HP_Shadow", new Vector2(1.5f, -2f));
            }

            StyleBarSlider(playerHealthSlider, SettingsUIThemeBuilder.HpGreenFillSprite, false);
            StyleBarSlider(enemyHealthSlider, SettingsUIThemeBuilder.HpRedFillSprite, false);

            // Top-Left anchored Player card & Top-Right anchored Enemy card with Top-Center (0.5, 1) pivots
            playerHealthPlateRect = GetOrCreateHealthPlate(
                hudParent,
                "PlayerHUDPlate",
                anchor: new Vector2(0f, 1f),
                anchoredPos: new Vector2(219f, -265f),
                out playerNameTrimRect);

            enemyHealthPlateRect = GetOrCreateHealthPlate(
                hudParent,
                "EnemyHUDPlate",
                anchor: new Vector2(1f, 1f),
                anchoredPos: new Vector2(-219f, -265f),
                out enemyNameTrimRect);

            // Parent HP bars, HP labels, and Name labels directly inside their respective cards
            AttachCardElements(playerHealthPlateRect, playerHealthSlider, playerHealthText, playerNameRect);
            AttachCardElements(enemyHealthPlateRect, enemyHealthSlider, enemyHealthText, enemyNameText != null ? enemyNameText.rectTransform : null);

            EnsurePlayerStatsStrip();
            PositionElevatedHealthCards();
        }

        private RectTransform GetOrCreateHealthPlate(Transform parent, string plateName, Vector2 anchor, Vector2 anchoredPos, out RectTransform trimRect)
        {
            Transform existing = parent.Find(plateName);
            GameObject plateGo;
            if (existing != null)
            {
                plateGo = existing.gameObject;
            }
            else
            {
                plateGo = new GameObject(plateName, typeof(RectTransform));
                plateGo.transform.SetParent(parent, false);
            }

            RectTransform rt = plateGo.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 1f); // Top-Center pivot for clean UI Scale (S/M/L) scaling
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(342f, 92f);

            Image img = plateGo.GetComponent<Image>();
            if (img == null) img = plateGo.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.HeaderPlaqueSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = false;

            EnsureDropShadowChild(rt, "PlateShadow", new Vector2(0f, -4f), new Vector2(12f, 12f), 0.45f);

            // Recessed espresso strip for the character title (anchored top-center inside the 342x92 plate)
            trimRect = GetOrCreateSubElement(rt, "NameTrimStrip", new Vector2(0f, -67f), new Vector2(312f, 30f));
            trimRect.anchorMin = new Vector2(0.5f, 1f);
            trimRect.anchorMax = new Vector2(0.5f, 1f);
            trimRect.pivot = new Vector2(0.5f, 0.5f);
            trimRect.anchoredPosition = new Vector2(0f, -67f);
            trimRect.sizeDelta = new Vector2(312f, 30f);

            Image trimImg = trimRect.GetComponent<Image>();
            if (trimImg == null) trimImg = trimRect.gameObject.AddComponent<Image>();
            trimImg.sprite = SettingsUIThemeBuilder.RecessedInteriorSprite;
            trimImg.type = Image.Type.Sliced;
            trimImg.color = Color.white;
            trimImg.raycastTarget = false;

            EnsureCornerRivets(rt, 11f, 11f, 8.5f);

            return rt;
        }

        private static void AttachCardElements(RectTransform plateRt, Slider hpSlider, TextMeshProUGUI hpText, RectTransform nameRt)
        {
            if (plateRt == null) return;

            if (hpSlider != null)
            {
                if (hpSlider.transform.parent != plateRt)
                {
                    hpSlider.transform.SetParent(plateRt, false);
                }
                RectTransform sRt = hpSlider.GetComponent<RectTransform>();
                if (sRt != null)
                {
                    sRt.anchorMin = new Vector2(0.5f, 1f);
                    sRt.anchorMax = new Vector2(0.5f, 1f);
                    sRt.pivot = new Vector2(0.5f, 0.5f);
                    sRt.anchoredPosition = new Vector2(0f, -31f);
                    sRt.sizeDelta = new Vector2(304f, 30f);
                    sRt.localScale = Vector3.one;
                }
                hpSlider.transform.SetAsLastSibling();
            }

            if (hpText != null)
            {
                if (hpText.transform.parent != plateRt)
                {
                    hpText.transform.SetParent(plateRt, false);
                }
                RectTransform tRt = hpText.rectTransform;
                tRt.anchorMin = new Vector2(0.5f, 1f);
                tRt.anchorMax = new Vector2(0.5f, 1f);
                tRt.pivot = new Vector2(0.5f, 0.5f);
                tRt.anchoredPosition = new Vector2(0f, -31f);
                tRt.sizeDelta = new Vector2(292f, 30f);
                tRt.localScale = Vector3.one;
                hpText.transform.SetAsLastSibling();
            }

            if (nameRt != null)
            {
                if (nameRt.parent != plateRt)
                {
                    nameRt.SetParent(plateRt, false);
                }
                nameRt.anchorMin = new Vector2(0.5f, 1f);
                nameRt.anchorMax = new Vector2(0.5f, 1f);
                nameRt.pivot = new Vector2(0.5f, 0.5f);
                nameRt.anchoredPosition = new Vector2(0f, -67f);
                nameRt.sizeDelta = new Vector2(298f, 28f);
                nameRt.localScale = Vector3.one;
                nameRt.SetAsLastSibling();
            }
        }

        /// <summary>
        /// Symmetrically places the elevated Player (Top-Left) and Enemy (Top-Right) status cards
        /// in the upper canopy zone (~265px below top at 1920x1080), scaling from their Top-Center
        /// pivots so UI Scale (S/M/L) never clips or collides with the Top HUD or center quiz UI.
        /// </summary>
        private void PositionElevatedHealthCards()
        {
            if (playerHealthPlateRect == null && enemyHealthPlateRect == null) return;

            RectTransform panelRect = gameplayPanelRect;
            if (panelRect == null)
            {
                GameObject gpGo = FindScenePanel("Gameplay_Panel");
                if (gpGo != null) panelRect = gpGo.GetComponent<RectTransform>();
            }
            if (panelRect == null) return;

            float panelWidth = panelRect.rect.width > 100f ? panelRect.rect.width : 1920f;
            float panelHeight = panelRect.rect.height > 100f ? panelRect.rect.height : 1080f;

            SettingsUIThemeBuilder.GetCanvasSafePadding(panelRect, out float safeLeft, out float safeRight, out float safeTop, out _);

            float usableW = Mathf.Max(300f, panelWidth - safeLeft - safeRight);

            // Keep cards generously sized on desktop/tablet and cleanly fitted on narrow/portrait viewports
            if (usableW < 920f)
            {
                currentHealthPlateScale = Mathf.Clamp((usableW * 0.5f - 20f) / 342f, 0.50f, 0.88f);
            }
            else if (usableW < 1450f)
            {
                currentHealthPlateScale = Mathf.Clamp(usableW / 1450f, 0.78f, 0.96f);
            }
            else
            {
                currentHealthPlateScale = 1.0f;
            }

            Vector3 cardScale = new Vector3(currentHealthPlateScale, currentHealthPlateScale, 1f);
            float halfPlateWidth = 171f * currentHealthPlateScale;
            float edgeMargin = Mathf.Clamp(usableW * 0.025f, 16f, 48f);
            float horizontalOffset = edgeMargin + halfPlateWidth;

            // Symmetrical upper-canopy Y offset: ~265px from top at 1920x1080 (cleanly below Top HUD & above fighters)
            float topOffset = Mathf.Clamp(panelHeight * 0.245f, 136f, 275f);
            if (usableW < 920f)
            {
                // Portrait/narrow phones have a 2-row top HUD; ensure cards stay cleanly underneath it
                float topScale = Mathf.Clamp(usableW / 720f, 0.56f, 0.96f);
                topOffset = Mathf.Max(topOffset, 184f * topScale);
            }

            if (playerHealthPlateRect != null)
            {
                playerHealthPlateRect.anchorMin = new Vector2(0f, 1f);
                playerHealthPlateRect.anchorMax = new Vector2(0f, 1f);
                playerHealthPlateRect.pivot = new Vector2(0.5f, 1f);
                playerHealthPlateRect.localScale = cardScale;
                playerHealthPlateRect.anchoredPosition = new Vector2(safeLeft + horizontalOffset, -(safeTop + topOffset));
            }

            if (enemyHealthPlateRect != null)
            {
                enemyHealthPlateRect.anchorMin = new Vector2(1f, 1f);
                enemyHealthPlateRect.anchorMax = new Vector2(1f, 1f);
                enemyHealthPlateRect.pivot = new Vector2(0.5f, 1f);
                enemyHealthPlateRect.localScale = cardScale;
                enemyHealthPlateRect.anchoredPosition = new Vector2(-(safeRight + horizontalOffset), -(safeTop + topOffset));
            }
        }

        /// <summary>
        /// Ensures EventSystem has the appropriate Input Module (supporting Unity's New Input System and legacy).
        /// In Unity 6 with com.unity.inputsystem, InputSystemUIInputModule must have AssignDefaultActions() called
        /// so mouse clicks, pointer coordinates, and keyboard navigation are bound to UI.
        /// </summary>
        public static void EnsureEventSystemModule()
        {
            EventSystem eventSystem = FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                eventSystem = esGo.AddComponent<EventSystem>();
            }

            eventSystem.enabled = true;
            GameObject go = eventSystem.gameObject;

            // Remove legacy StandaloneInputModule if conflicting
            StandaloneInputModule standalone = go.GetComponent<StandaloneInputModule>();
            if (standalone != null)
            {
                if (Application.isPlaying)
                    Destroy(standalone);
                else
                    DestroyImmediate(standalone);
            }

            // Ensure GraphicRaycaster on all canvases (including inactive)
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var c in canvases)
            {
                if (c == null) continue;
                GraphicRaycaster gr = c.GetComponent<GraphicRaycaster>();
                if (gr == null)
                {
                    gr = c.gameObject.AddComponent<GraphicRaycaster>();
                }
                gr.blockingObjects = GraphicRaycaster.BlockingObjects.None;
                gr.ignoreReversedGraphics = true;
            }

#if ENABLE_INPUT_SYSTEM
            UnityEngine.InputSystem.UI.InputSystemUIInputModule inputModule = go.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            if (inputModule == null)
            {
                inputModule = go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
            inputModule.AssignDefaultActions();
            Debug.Log("[UIManager] Successfully configured InputSystemUIInputModule with default mouse/touch actions.");
#else
            Type inputSystemModuleType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem")
                ?? Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem.ForUI")
                ?? Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, UnityEngine.UI");

            if (inputSystemModuleType != null)
            {
                Component module = go.GetComponent(inputSystemModuleType) ?? go.AddComponent(inputSystemModuleType);
                System.Reflection.MethodInfo assignMethod = inputSystemModuleType.GetMethod("AssignDefaultActions", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                assignMethod?.Invoke(module, null);
                Debug.Log("[UIManager] Assigned default actions to InputSystemUIInputModule via reflection.");
            }
            else
            {
                if (go.GetComponent<StandaloneInputModule>() == null && go.GetComponent<BaseInputModule>() == null)
                {
                    go.AddComponent<StandaloneInputModule>();
                }
            }
#endif
        }

        private void AutoFindMissingReferences()
        {
            // Find choice buttons if unassigned (works even when Gameplay_Panel starts inactive)
            for (int i = 0; i < 4; i++)
            {
                if (choiceButtons[i] == null)
                {
                    Button foundBtn = FindButtonRecursively($"Btn_Choice_{i}");
                    if (foundBtn != null)
                    {
                        choiceButtons[i] = foundBtn;
                        choiceButtonTexts[i] = foundBtn.GetComponentInChildren<TextMeshProUGUI>(true);
                        choiceButtonBackgrounds[i] = foundBtn.GetComponent<Image>();
                    }
                }

                if (choiceButtonTexts[i] != null)
                {
                    choiceButtonTexts[i].raycastTarget = false; // Prevent label from intercepting button clicks
                }
            }
        }

        private void EnsureHUDExitButton()
        {
            Button existingExitBtn = FindButtonRecursively("Btn_HUD_Exit");
            GameObject exitBtnGo = existingExitBtn != null ? existingExitBtn.gameObject : null;
            if (exitBtnGo == null)
            {
                Button pauseBtn = FindButtonRecursively("Btn_HUD_Pause");
                Transform parent = pauseBtn != null ? pauseBtn.transform.parent : null;
                if (parent == null)
                {
                    GameObject gameplayPanel = FindScenePanel("Gameplay_Panel");
                    if (gameplayPanel != null) parent = gameplayPanel.transform;
                }

                if (parent != null)
                {
                    exitBtnGo = new GameObject("Btn_HUD_Exit", typeof(RectTransform));
                    exitBtnGo.transform.SetParent(parent, false);

                    RectTransform rt = exitBtnGo.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-194f, -18f);
                    rt.sizeDelta = new Vector2(142f, 54f);

                    Image img = exitBtnGo.AddComponent<Image>();
                    img.sprite = SettingsUIThemeBuilder.WoodCrimsonPlankSprite;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                    img.raycastTarget = true;

                    Button btn = exitBtnGo.AddComponent<Button>();
                    btn.onClick.AddListener(OpenLeaveDuelModal);

                    GameObject lbl = new GameObject("Label", typeof(RectTransform));
                    lbl.transform.SetParent(exitBtnGo.transform, false);
                    RectTransform lblRt = lbl.GetComponent<RectTransform>();
                    lblRt.anchorMin = Vector2.zero;
                    lblRt.anchorMax = Vector2.one;
                    lblRt.offsetMin = new Vector2(36f, 0f);
                    lblRt.offsetMax = new Vector2(-10f, 0f);

                    TextMeshProUGUI tmp = lbl.AddComponent<TextMeshProUGUI>();
                    tmp.text = "EXIT";
                    tmp.fontSize = 20f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = Color.white;
                    tmp.raycastTarget = false;
                }
            }
        }

        /// <summary>
        /// Recursively searches all Canvases and GameObjects in the scene (including inactive ones)
        /// to find a Button component matching buttonName.
        /// </summary>
        private Button FindButtonRecursively(string buttonName)
        {
            if (string.IsNullOrEmpty(buttonName)) return null;

            // 1. Search in Canvas hierarchies (including inactive objects)
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var canvas in canvases)
            {
                if (canvas == null) continue;
                Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    if (b != null && b.gameObject.name.Equals(buttonName, StringComparison.OrdinalIgnoreCase))
                    {
                        return b;
                    }
                }
            }

            // 2. Direct search across all Button components in the scene (including inactive)
            Button[] allButtons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var b in allButtons)
            {
                if (b != null && b.gameObject.name.Equals(buttonName, StringComparison.OrdinalIgnoreCase))
                {
                    return b;
                }
            }

            return null;
        }

        /// <summary>
        /// Binds all buttons in the scene directly to GameManager / DuelController methods at runtime,
        /// ensuring both active and inactive canvas panels have fully operational click listeners.
        /// </summary>
        private void SetupAllButtonListeners()
        {
            GameManager gm = gameManager ?? GameManager.Instance ?? FindFirstObjectByType<GameManager>();

            // Choice buttons
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int buttonIndex = i;
                if (choiceButtons[i] != null)
                {
                    choiceButtons[i].onClick.RemoveAllListeners();
                    choiceButtons[i].onClick.AddListener(() => OnChoiceSelected(buttonIndex));
                    choiceButtons[i].interactable = true;

                    Image img = choiceButtons[i].GetComponent<Image>();
                    if (img != null) img.raycastTarget = true;

                    if (choiceButtonTexts != null && i < choiceButtonTexts.Length && choiceButtonTexts[i] != null)
                    {
                        choiceButtonTexts[i].raycastTarget = false;
                    }
                }
            }

            // Main Menu
            BindButton("Btn_Start", () => gm?.OnStartButtonPressed(), ButtonActionType.StartGame);
            BindButton("Btn_Load", () => gm?.OnLoadButtonPressed(), ButtonActionType.LoadGame);
            BindButton("Btn_Settings", () => gm?.OnSettingsButtonPressed(), ButtonActionType.OpenSettings);
            BindButton("Btn_Quit", () => gm?.OnQuitButtonPressed(), ButtonActionType.QuitApp);

            // Game Mode Selection Buttons (ADD, SUB, MULT, DIV, MDAS, BACK)
            BindButton("Btn_Mode_Add", () => { Debug.Log("[UI] Mode: Addition selected"); gm?.SelectAdditionMode(); }, ButtonActionType.SelectAddition);
            BindButton("Btn_Mode_Sub", () => { Debug.Log("[UI] Mode: Subtraction selected"); gm?.SelectSubtractionMode(); }, ButtonActionType.SelectSubtraction);
            BindButton("Btn_Mode_Mult", () => { Debug.Log("[UI] Mode: Multiplication selected"); gm?.SelectMultiplicationMode(); }, ButtonActionType.SelectMultiplication);
            BindButton("Btn_Mode_Div", () => { Debug.Log("[UI] Mode: Division selected"); gm?.SelectDivisionMode(); }, ButtonActionType.SelectDivision);
            BindButton("Btn_Mode_MDAS", () => { Debug.Log("[UI] Mode: MDAS selected"); gm?.SelectMDASMode(); }, ButtonActionType.SelectMDAS);
            BindButton("Btn_Mode_Back", () => { Debug.Log("[UI] Mode Selection: Back to Main Menu"); gm?.OnBackToMainMenuFromModeSelect(); }, ButtonActionType.BackToMainMenuFromMode);

            // Gameplay HUD & Pause Menu (PAUSE, EXIT, and Esc route into the unified LEAVE DUEL? modal stack)
            BindButton("Btn_HUD_Pause", OpenLeaveDuelModal, ButtonActionType.PauseGame);
            BindButton("Btn_Resume", ResumeBattleFromModalStack, ButtonActionType.ResumeGame);
            BindButton("Btn_Save", () => gm?.OnPauseMenuSavePressed(), ButtonActionType.SaveGame);
            BindButton("Btn_PauseSettings", OpenBattleSettings, ButtonActionType.OpenSettings);
            BindButton("Btn_QuitToMenu", () =>
            {
                ClearBattleModalStack();
                gm?.OnPauseMenuQuitToMainMenuPressed();
            }, ButtonActionType.QuitToMainMenuFromPause);

            // Settings (SettingsMenuUI dynamically builds its own Close button when opened)
            BindButton("Btn_SettingsBack", () => gm?.CloseSettings(), ButtonActionType.CloseSettings, optional: true);

            // Level Complete & Game Over
            BindButton("Btn_NextLevel", () => gm?.OnProceedNextLevelPressed(), ButtonActionType.ProceedNextLevel);
            BindButton("Btn_PostMenu", () => gm?.OnPostLevelReturnToMenuPressed(), ButtonActionType.PostLevelToMainMenu);
            BindButton("Btn_Retry", () => gm?.OnRetryLevelPressed(), ButtonActionType.RetryLevel);
            BindButton("Btn_GameOverMenu", () => gm?.OnGameOverReturnToMenuPressed(), ButtonActionType.GameOverToMainMenu);

            // Optional Kid-Friendly Spells & Mode Toggles (present when Kids Edition HUD is added)
            BindButton("Btn_ZenToggle", () => GameModeManager.Instance?.ToggleZenMode(), ButtonActionType.ToggleZenMode, optional: true);
            BindButton("Btn_Spell_Freeze", () => AssistSpellsController.Instance?.CastFreezeTime(), ButtonActionType.CastFreeze, optional: true);
            BindButton("Btn_Spell_5050", () => AssistSpellsController.Instance?.CastCrystalBall(), ButtonActionType.CastCrystalBall, optional: true);
            BindButton("Btn_Spell_Shield", () => AssistSpellsController.Instance?.CastBubbleShield(), ButtonActionType.CastBubbleShield, optional: true);

            BindButton("Btn_Preset_Novice", () => GameModeManager.Instance?.SetDifficultyPreset(AgeDifficultyPreset.Novice), ButtonActionType.SetPresetNovice, optional: true);
            BindButton("Btn_Preset_Adventurer", () => GameModeManager.Instance?.SetDifficultyPreset(AgeDifficultyPreset.Adventurer), ButtonActionType.SetPresetAdventurer, optional: true);
            BindButton("Btn_Preset_Master", () => GameModeManager.Instance?.SetDifficultyPreset(AgeDifficultyPreset.Master), ButtonActionType.SetPresetMaster, optional: true);

            // In-Game Exit with Save/Quit/Settings/Resume options
            BindButton("Btn_HUD_Exit", OpenLeaveDuelModal, optional: true);

            // Re-sync spell button charge counts & interactable states after BindButton runs
            RefreshAllSpellChargeUI();
        }

        private void BindButton(string buttonName, UnityEngine.Events.UnityAction action, ButtonActionType? actionType = null, bool optional = false)
        {
            Button btn = FindButtonRecursively(buttonName);
            if (btn != null)
            {
                // Synchronize DigitDuelistButtonAction BEFORE clearing listeners so AddComponent.Awake
                // cannot leave a duplicate ExecuteAction listener attached alongside the direct binding.
                if (actionType.HasValue)
                {
                    DigitDuelistButtonAction dba = btn.GetComponent<DigitDuelistButtonAction>();
                    if (dba == null) dba = btn.gameObject.AddComponent<DigitDuelistButtonAction>();
                    dba.ActionType = actionType.Value;
                }

                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(action);
                btn.interactable = true;

                // Ensure button's own graphic receives raycasts
                Image img = btn.GetComponent<Image>();
                if (img != null)
                {
                    img.raycastTarget = true;
                }

                // Ensure child labels NEVER block raycasts
                TextMeshProUGUI[] tmps = btn.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (var t in tmps)
                {
                    if (t != null) t.raycastTarget = false;
                }

                Text[] legacyTexts = btn.GetComponentsInChildren<Text>(true);
                foreach (var t in legacyTexts)
                {
                    if (t != null) t.raycastTarget = false;
                }

                Debug.Log($"[UIManager] Successfully bound click listener to '{buttonName}'.");
            }
            else if (!optional)
            {
                Debug.LogWarning($"[UIManager] Could not find button '{buttonName}' in any Canvas hierarchy (active or inactive).");
            }
        }

        private void OnChoiceSelected(int index)
        {
            if (duelController == null || duelController.CurrentQuestion.choices == null) return;
            if (index < 0 || index >= duelController.CurrentQuestion.choices.Length) return;

            int chosenValue = duelController.CurrentQuestion.choices[index];
            PlayerData data = gameManager != null ? gameManager.CurrentPlayerData : null;
            duelController.SubmitAnswer(chosenValue, data);
        }

        private void UpdateQuestionUI(MathQuestion question)
        {
            if (questionText != null)
            {
                SyncTextWithShadow(questionText, questionTextShadow, question.questionText);
                TriggerQuestionPop();
            }

            // Reset button states and update choice texts with notched wood tiles
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                if (choiceButtons[i] != null)
                {
                    choiceButtons[i].interactable = true;
                    choiceButtons[i].transform.localScale = Vector3.one;
                }

                if (choiceButtonBackgrounds != null && i < choiceButtonBackgrounds.Length && choiceButtonBackgrounds[i] != null)
                {
                    choiceButtonBackgrounds[i].sprite = SettingsUIThemeBuilder.WoodAnswerTileSprite;
                    choiceButtonBackgrounds[i].type = Image.Type.Sliced;
                    choiceButtonBackgrounds[i].color = defaultButtonColor;
                }

                if (choiceButtonTexts != null && i < choiceButtonTexts.Length && choiceButtonTexts[i] != null)
                {
                    if (question.choices != null && i < question.choices.Length)
                    {
                        string valText = question.choices[i].ToString();
                        TextMeshProUGUI shadow = i < choiceButtonTextShadows.Length ? choiceButtonTextShadows[i] : null;
                        SyncTextWithShadow(choiceButtonTexts[i], shadow, valText);
                        choiceButtonTexts[i].raycastTarget = false;
                    }
                }
            }

            PlayerData data = gameManager != null ? gameManager.CurrentPlayerData : null;
            if (data != null)
            {
                UpdatePlayerStatsUI(data);
            }

            if (enemyNameText != null && duelController != null)
            {
                SyncTextWithShadow(enemyNameText, enemyNameShadow, duelController.CurrentEnemyName);
            }
        }

        private void TriggerQuestionPop()
        {
            if (questionText == null) return;
            if (questionPopCoroutine != null) StopCoroutine(questionPopCoroutine);
            questionPopCoroutine = StartCoroutine(QuestionPopRoutine());
        }

        private IEnumerator QuestionPopRoutine()
        {
            Transform t = questionText.transform;
            Transform st = questionTextShadow != null ? questionTextShadow.transform : null;
            Vector3 baseScale = Vector3.one;
            float duration = 0.26f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                float s = 1f + Mathf.Sin(progress * Mathf.PI) * 0.18f;
                Vector3 scaled = baseScale * s;
                t.localScale = scaled;
                if (st != null) st.localScale = scaled;
                yield return null;
            }

            t.localScale = baseScale;
            if (st != null) st.localScale = baseScale;
            questionPopCoroutine = null;
        }

        private void HandleAnswerFeedback(bool isCorrect, int correctAnswer)
        {
            // Highlight buttons with emerald/crimson wood tiles plus spring bounce and shake animations
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                if (choiceButtons[i] != null)
                {
                    choiceButtons[i].interactable = false;
                }

                if (duelController != null && duelController.CurrentQuestion.choices != null && i < duelController.CurrentQuestion.choices.Length)
                {
                    int val = duelController.CurrentQuestion.choices[i];
                    RectTransform rt = choiceButtons[i] != null ? choiceButtons[i].GetComponent<RectTransform>() : null;

                    if (val == correctAnswer)
                    {
                        if (choiceButtonBackgrounds != null && i < choiceButtonBackgrounds.Length && choiceButtonBackgrounds[i] != null)
                        {
                            choiceButtonBackgrounds[i].sprite = SettingsUIThemeBuilder.WoodAnswerCorrectSprite;
                            choiceButtonBackgrounds[i].type = Image.Type.Sliced;
                            choiceButtonBackgrounds[i].color = correctButtonColor;
                        }
                        if (rt != null) StartCoroutine(ButtonBounceRoutine(rt));
                    }
                    else if (!isCorrect && choiceButtonBackgrounds != null && i < choiceButtonBackgrounds.Length && choiceButtonBackgrounds[i] != null)
                    {
                        choiceButtonBackgrounds[i].sprite = SettingsUIThemeBuilder.WoodAnswerWrongSprite;
                        choiceButtonBackgrounds[i].type = Image.Type.Sliced;
                        choiceButtonBackgrounds[i].color = wrongButtonColor;
                        if (rt != null) StartCoroutine(ButtonShakeRoutine(rt));
                    }
                }
            }
        }

        private IEnumerator ButtonBounceRoutine(RectTransform rt)
        {
            if (rt == null) yield break;
            Vector3 baseScale = Vector3.one * currentChoiceLayoutScale;
            float duration = 0.28f;
            float elapsed = 0f;

            while (elapsed < duration && rt != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.22f;
                rt.localScale = baseScale * s;
                yield return null;
            }

            if (rt != null) rt.localScale = baseScale;
        }

        private IEnumerator ButtonShakeRoutine(RectTransform rt)
        {
            if (rt == null) yield break;

            // When Reduce Screen Effects is active, avoid violent button shakes for children
            if (SettingsManager.Instance != null && SettingsManager.Instance.ReduceScreenEffects)
            {
                yield break;
            }

            Vector2 basePos = rt.anchoredPosition;
            float duration = 0.32f;
            float elapsed = 0f;

            while (elapsed < duration && rt != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float offset = Mathf.Sin(elapsed * 42f) * (1f - t) * 14f;
                rt.anchoredPosition = new Vector2(basePos.x + offset, basePos.y);
                yield return null;
            }

            if (rt != null) rt.anchoredPosition = basePos;
        }

        private void UpdatePlayerHealthUI(int current, int max)
        {
            if (playerHealthSlider != null)
            {
                playerHealthSlider.maxValue = max;
                playerHealthSlider.value = current;
            }

            if (playerHealthText != null)
            {
                SyncTextWithShadow(playerHealthText, playerHealthShadow, $"{current} / {max}");
            }
        }

        private void UpdateEnemyHealthUI(int current, int max)
        {
            if (enemyHealthSlider != null)
            {
                enemyHealthSlider.maxValue = max;
                enemyHealthSlider.value = current;
            }

            if (enemyHealthText != null)
            {
                SyncTextWithShadow(enemyHealthText, enemyHealthShadow, $"{current} / {max}");
            }
        }

        private void UpdateTimerUI(float remaining, float max)
        {
            if (turnTimerSlider != null)
            {
                turnTimerSlider.maxValue = max;
                turnTimerSlider.value = remaining;
            }
        }

        private void UpdateStreakUI(int streak)
        {
            if (streakText != null)
            {
                string val = streak > 1 ? $"Streak: x{streak}" : "";
                SyncTextWithShadow(streakText, streakTextShadow, val);
            }
        }

        private void EnsurePlayerStatsStrip()
        {
            if (playerHealthPlateRect == null) return;

            RectTransform stripRt = GetOrCreateSubElement(playerHealthPlateRect, "PlayerStatsStrip", new Vector2(0f, -106f), new Vector2(328f, 24f));
            stripRt.anchorMin = new Vector2(0.5f, 1f);
            stripRt.anchorMax = new Vector2(0.5f, 1f);
            stripRt.pivot = new Vector2(0.5f, 0.5f);
            stripRt.anchoredPosition = new Vector2(0f, -106f);
            stripRt.sizeDelta = new Vector2(328f, 24f);
            stripRt.localScale = Vector3.one;

            Image stripImg = stripRt.GetComponent<Image>();
            if (stripImg == null) stripImg = stripRt.gameObject.AddComponent<Image>();
            stripImg.sprite = SettingsUIThemeBuilder.RecessedInteriorSprite;
            stripImg.type = Image.Type.Sliced;
            stripImg.color = Color.white;
            stripImg.raycastTarget = false;

            Transform txtTrans = stripRt.Find("PlayerStatsText");
            if (txtTrans != null)
            {
                playerStatsHudText = txtTrans.GetComponent<TextMeshProUGUI>();
            }
            if (playerStatsHudText == null)
            {
                GameObject txtGo = new GameObject("PlayerStatsText", typeof(RectTransform));
                txtGo.transform.SetParent(stripRt, false);
                RectTransform tRt = txtGo.GetComponent<RectTransform>();
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = new Vector2(8f, 0f);
                tRt.offsetMax = new Vector2(-8f, 0f);
                playerStatsHudText = txtGo.AddComponent<TextMeshProUGUI>();
            }

            playerStatsHudText.fontSize = 14f;
            playerStatsHudText.enableAutoSizing = true;
            playerStatsHudText.fontSizeMin = 10f;
            playerStatsHudText.fontSizeMax = 14f;
            playerStatsHudText.fontStyle = FontStyles.Bold;
            playerStatsHudText.alignment = TextAlignmentOptions.Center;
            playerStatsHudText.textWrappingMode = TextWrappingModes.NoWrap;
            playerStatsHudText.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(playerStatsHudText, Color.white, 0f);
        }

        private void UpdatePlayerStatsUI(PlayerData data)
        {
            if (data == null) return;

            if (levelBadgeText != null) SyncTextWithShadow(levelBadgeText, levelBadgeShadow, $"Level {data.currentLevel}");
            if (modeBadgeText != null) SyncTextWithShadow(modeBadgeText, modeBadgeShadow, $"Mode: {data.chosenMode}");
            if (scoreText != null)
            {
                SyncTextWithShadow(scoreText, scoreTextShadow, $"Score: {data.score:N0}");
                ScoreTierConfig tierCfg = practiceBreakController != null ? practiceBreakController.TierConfig : null;
                ScoreTierStyler.ApplyToHudScorePlaque(data.score, hudScoreTierRimImage, hudScoreTierMedalImage, scoreText, tierCfg);
            }

            if (playerStatsHudText == null && playerHealthPlateRect != null)
            {
                EnsurePlayerStatsStrip();
            }

            if (playerStatsHudText != null)
            {
                playerStatsHudText.text = $"ATK {data.attackPower}  |  DEF {data.defense}  |  XP {data.xp}/{data.xpToNextLevel}";
            }
        }

        private void HookAssistSpellsController()
        {
            AssistSpellsController spells = AssistSpellsController.Instance;
            if (spells == null) spells = FindAnyObjectByType<AssistSpellsController>();
            if (spells == null) return;

            if (hookedAssistSpells != null && hookedAssistSpells != spells)
            {
                hookedAssistSpells.OnSpellChargesChanged -= UpdateSpellChargeUI;
            }

            hookedAssistSpells = spells;
            hookedAssistSpells.OnSpellChargesChanged -= UpdateSpellChargeUI;
            hookedAssistSpells.OnSpellChargesChanged += UpdateSpellChargeUI;

            RefreshAllSpellChargeUI();
        }

        private void UnhookAssistSpellsController()
        {
            if (hookedAssistSpells != null)
            {
                hookedAssistSpells.OnSpellChargesChanged -= UpdateSpellChargeUI;
                hookedAssistSpells = null;
            }
        }

        private void CacheSpellButton(AssistSpellType spellType, string buttonName)
        {
            if (spellButtons.TryGetValue(spellType, out Button existing) && existing != null) return;

            Button btn = FindButtonRecursively(buttonName);
            if (btn == null) return;

            spellButtons[spellType] = btn;
            TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null && !spellBaseLabels.ContainsKey(spellType))
            {
                string raw = label.text ?? string.Empty;
                int suffixIdx = raw.LastIndexOf(" (x", StringComparison.Ordinal);
                if (suffixIdx > 0 && raw.EndsWith(")", StringComparison.Ordinal))
                {
                    raw = raw.Substring(0, suffixIdx);
                }
                spellBaseLabels[spellType] = raw;
            }
        }

        private void RefreshAllSpellChargeUI()
        {
            AssistSpellsController spells = hookedAssistSpells;
            if (spells == null) spells = AssistSpellsController.Instance;
            if (spells == null) spells = FindAnyObjectByType<AssistSpellsController>();
            if (spells == null) return;

            UpdateSpellChargeUI(AssistSpellType.FreezeTime, spells.FreezeCharges);
            UpdateSpellChargeUI(AssistSpellType.CrystalBall, spells.CrystalBallCharges);
            UpdateSpellChargeUI(AssistSpellType.BubbleShield, spells.ShieldCharges);
        }

        private void UpdateSpellChargeUI(AssistSpellType spellType, int charges)
        {
            switch (spellType)
            {
                case AssistSpellType.FreezeTime:
                    CacheSpellButton(spellType, "Btn_Spell_Freeze");
                    break;
                case AssistSpellType.CrystalBall:
                    CacheSpellButton(spellType, "Btn_Spell_5050");
                    break;
                case AssistSpellType.BubbleShield:
                    CacheSpellButton(spellType, "Btn_Spell_Shield");
                    break;
            }

            if (!spellButtons.TryGetValue(spellType, out Button btn) || btn == null) return;

            btn.interactable = charges > 0;

            TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null && spellBaseLabels.TryGetValue(spellType, out string baseLabel))
            {
                label.text = $"{baseLabel} (x{charges})";
            }
        }

        #region Mid-Battle Modal Stack & Esc Routing

        /// <summary>
        /// Ensures any active modal renders above Gameplay_Panel / battle HUD while staying
        /// directly beneath ScreenBrightnessOverlay so live Brightness adjustments affect the whole view.
        /// </summary>
        public static void EnsureModalLayerOrder(Transform modalTransform)
        {
            if (modalTransform == null || modalTransform.parent == null) return;

            Transform canvasParent = modalTransform.parent;
            modalTransform.SetAsLastSibling();

            Transform brightnessOverlay = canvasParent.Find("ScreenBrightnessOverlay");
            if (brightnessOverlay != null && brightnessOverlay != modalTransform)
            {
                brightnessOverlay.SetAsLastSibling();
            }
        }

        private SettingsMenuUI ResolveSettingsMenuUI()
        {
            GameObject panelGo = gameManager != null && gameManager.SettingsPanel != null
                ? gameManager.SettingsPanel
                : FindScenePanel("Settings_Panel");
            return SettingsMenuUI.EnsureInstance(panelGo);
        }

        /// <summary>
        /// Opens the mid-battle LEAVE DUEL? modal (EXIT button or Esc during duel) and pauses combat.
        /// </summary>
        public void OpenLeaveDuelModal()
        {
            if (gameManager != null && gameManager.CurrentState != GameState.Gameplay && gameManager.CurrentState != GameState.Paused)
            {
                return;
            }

            if (battleModalStack.Count > 0 && battleModalStack.Peek() == BattleModalType.LeaveDuel)
            {
                return;
            }

            // Close PauseMenu_Panel if transitioning directly from it
            GameObject pauseGo = FindScenePanel("PauseMenu_Panel");
            if (pauseGo != null) pauseGo.SetActive(false);

            battleModalStack.Clear();
            battleModalStack.Push(BattleModalType.LeaveDuel);
            Time.timeScale = 0f;

            InGameExitDialog dialog = InGameExitDialog.EnsureInstance();
            dialog.OnSettingsRequested -= OpenBattleSettings;
            dialog.OnSettingsRequested += OpenBattleSettings;
            dialog.OnResumeRequested -= ResumeBattleFromModalStack;
            dialog.OnResumeRequested += ResumeBattleFromModalStack;
            dialog.ShowDialog(freezeTime: true);
        }

        /// <summary>
        /// Opens the mid-battle PAUSE modal (PAUSE button) over the dimmed battle scene and pauses combat.
        /// </summary>
        public void OpenPauseModal()
        {
            if (gameManager != null && gameManager.CurrentState != GameState.Gameplay && gameManager.CurrentState != GameState.Paused)
            {
                return;
            }

            if (InGameExitDialog.Instance != null && InGameExitDialog.Instance.IsOpen)
            {
                InGameExitDialog.Instance.HideImmediate(resumeTime: false);
            }

            battleModalStack.Clear();
            battleModalStack.Push(BattleModalType.PauseMenu);
            Time.timeScale = 0f;

            if (gameManager != null && gameManager.CurrentState != GameState.Paused)
            {
                gameManager.ChangeState(GameState.Paused);
            }
            else
            {
                ShowPausePanelAnimated();
            }
        }

        /// <summary>
        /// Pushes the reusable Settings modal onto the battle modal stack while hiding the
        /// underlying Pause / Leave Duel modal and keeping combat strictly paused.
        /// </summary>
        public void OpenBattleSettings()
        {
            if (battleModalStack.Count > 0 && battleModalStack.Peek() == BattleModalType.Settings)
            {
                return;
            }

            // Ensure an underlying pause modal is on the stack so closing Settings returns to it
            if (battleModalStack.Count == 0)
            {
                if (gameManager != null && gameManager.CurrentState == GameState.Paused)
                {
                    battleModalStack.Push(BattleModalType.PauseMenu);
                }
                else
                {
                    battleModalStack.Push(BattleModalType.LeaveDuel);
                }
            }

            BattleModalType underlying = battleModalStack.Peek();
            Time.timeScale = 0f;

            if (underlying == BattleModalType.LeaveDuel && InGameExitDialog.Instance != null)
            {
                InGameExitDialog.Instance.HideImmediate(resumeTime: false);
            }
            else if (underlying == BattleModalType.PauseMenu)
            {
                GameObject pauseGo = FindScenePanel("PauseMenu_Panel");
                if (pauseGo != null) pauseGo.SetActive(false);
            }

            battleModalStack.Push(BattleModalType.Settings);

            SettingsMenuUI settingsUi = ResolveSettingsMenuUI();
            if (settingsUi != null)
            {
                settingsUi.OpenSettings(isInBattle: true, onClose: OnBattleSettingsClosed);
            }
        }

        /// <summary>
        /// Opens the reusable Settings modal from Main Menu (non-battle context).
        /// </summary>
        public void OpenMainMenuSettings()
        {
            SettingsMenuUI settingsUi = ResolveSettingsMenuUI();
            if (settingsUi != null)
            {
                settingsUi.OpenSettings(isInBattle: false, onClose: () =>
                {
                    if (gameManager != null && gameManager.CurrentState == GameState.Settings)
                    {
                        gameManager.CloseSettings();
                    }
                });
            }
        }

        private void OnBattleSettingsClosed()
        {
            if (battleModalStack.Count > 0 && battleModalStack.Peek() == BattleModalType.Settings)
            {
                battleModalStack.Pop();
            }

            // Keep battle paused while returning to the underlying Pause / Leave Duel modal
            Time.timeScale = 0f;

            if (battleModalStack.Count > 0)
            {
                BattleModalType returnTarget = battleModalStack.Peek();
                if (returnTarget == BattleModalType.LeaveDuel)
                {
                    InGameExitDialog dialog = InGameExitDialog.EnsureInstance();
                    dialog.ShowDialog(freezeTime: true);
                }
                else if (returnTarget == BattleModalType.PauseMenu)
                {
                    ShowPausePanelAnimated();
                }
            }
            else
            {
                ResumeBattleFromModalStack();
            }
        }

        /// <summary>
        /// Closes the active mid-battle pause modal and resumes the duel cleanly.
        /// </summary>
        public void ResumeBattleFromModalStack()
        {
            if (SettingsMenuUI.Instance != null && SettingsMenuUI.Instance.IsOpen && SettingsMenuUI.Instance.IsInBattleContext)
            {
                SettingsMenuUI.Instance.CloseImmediate();
            }

            bool wasLeaveDuel = battleModalStack.Count > 0 && battleModalStack.Peek() == BattleModalType.LeaveDuel;
            battleModalStack.Clear();

            bool eyeCareActive = EyeCareReminderManager.Instance != null && EyeCareReminderManager.Instance.IsReminderActive;

            if (wasLeaveDuel && InGameExitDialog.Instance != null && InGameExitDialog.Instance.IsOpen)
            {
                InGameExitDialog.Instance.HideDialog(resumeTime: !eyeCareActive, onClosed: () =>
                {
                    if (gameManager != null && gameManager.CurrentState == GameState.Paused)
                    {
                        gameManager.ChangeState(GameState.Gameplay);
                    }
                    if (!eyeCareActive) Time.timeScale = 1f;
                });
                return;
            }

            if (InGameExitDialog.Instance != null)
            {
                InGameExitDialog.Instance.HideImmediate(resumeTime: false);
            }

            GameObject pauseGo = FindScenePanel("PauseMenu_Panel");
            if (pauseGo != null) pauseGo.SetActive(false);

            if (gameManager != null && gameManager.CurrentState != GameState.Gameplay)
            {
                gameManager.ChangeState(GameState.Gameplay);
            }

            if (!eyeCareActive)
            {
                Time.timeScale = 1f;
            }
        }

        /// <summary>
        /// Clears the mid-battle modal stack immediately (used on quit to menu, victory, or defeat).
        /// </summary>
        public void ClearBattleModalStack()
        {
            battleModalStack.Clear();

            if (pauseModalAnimCoroutine != null)
            {
                StopCoroutine(pauseModalAnimCoroutine);
                pauseModalAnimCoroutine = null;
            }

            if (InGameExitDialog.Instance != null)
            {
                InGameExitDialog.Instance.HideImmediate(resumeTime: false);
            }

            if (SettingsMenuUI.Instance != null && SettingsMenuUI.Instance.IsInBattleContext)
            {
                SettingsMenuUI.Instance.CloseImmediate();
            }
        }

        /// <summary>
        /// Centralized Escape key router respecting the modal stack:
        /// Settings -> Pause/Leave Duel (stays paused) -> Gameplay (resumes duel).
        /// </summary>
        public void HandleEscapeInput()
        {
            // Do not bypass an active 20-second Eye Care Break screen with Esc
            if (EyeCareReminderManager.Instance != null && EyeCareReminderManager.Instance.IsReminderActive)
            {
                return;
            }

            if (battleModalStack.Count > 0)
            {
                BattleModalType top = battleModalStack.Peek();
                if (top == BattleModalType.Settings)
                {
                    SettingsMenuUI settingsUi = ResolveSettingsMenuUI();
                    if (settingsUi != null)
                    {
                        KidAudioManager.Instance?.PlayButtonClick();
                        settingsUi.CloseSettings();
                    }
                    else
                    {
                        OnBattleSettingsClosed();
                    }
                }
                else
                {
                    KidAudioManager.Instance?.PlayButtonClick();
                    ResumeBattleFromModalStack();
                }
                return;
            }

            if (gameManager == null) return;

            switch (gameManager.CurrentState)
            {
                case GameState.Gameplay:
                    OpenLeaveDuelModal();
                    break;

                case GameState.Paused:
                    ResumeBattleFromModalStack();
                    break;

                case GameState.Settings:
                    SettingsMenuUI settingsUi = ResolveSettingsMenuUI();
                    if (settingsUi != null && settingsUi.IsOpen)
                    {
                        KidAudioManager.Instance?.PlayButtonClick();
                        settingsUi.CloseSettings();
                    }
                    else
                    {
                        gameManager.CloseSettings();
                    }
                    break;

                case GameState.ModeSelection:
                    gameManager.OnBackToMainMenuFromModeSelect();
                    break;
            }
        }

        private void ShowPausePanelAnimated()
        {
            GameObject pauseGo = FindScenePanel("PauseMenu_Panel");
            if (pauseGo == null) return;

            pauseGo.SetActive(true);
            StylePausePanel();
            EnsureModalLayerOrder(pauseGo.transform);
            ApplyResponsiveLayoutsIfNeeded(force: true);

            CanvasGroup cg = pauseGo.GetComponent<CanvasGroup>();
            if (cg == null) cg = pauseGo.AddComponent<CanvasGroup>();

            if (pauseModalAnimCoroutine != null) StopCoroutine(pauseModalAnimCoroutine);
            pauseModalAnimCoroutine = StartCoroutine(AnimatePausePanelOpenRoutine(cg, pauseModalCardRect));
        }

        private IEnumerator AnimatePausePanelOpenRoutine(CanvasGroup cg, RectTransform cardRt)
        {
            bool calm = SettingsManager.Instance != null && SettingsManager.Instance.ReduceScreenEffects;
            float elapsed = 0f;
            float duration = calm ? 0.16f : 0.20f;

            Vector3 endScale = cardRt != null ? cardRt.localScale : Vector3.one;
            Vector3 startScale = calm ? endScale : endScale * 0.88f;

            if (cardRt != null) cardRt.localScale = startScale;
            if (cg != null) cg.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (cg != null) cg.alpha = calm ? t : Mathf.Clamp01(t * 1.45f);
                if (!calm && cardRt != null)
                {
                    float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);
                    cardRt.localScale = Vector3.Lerp(startScale, endScale, easeOut);
                }
                yield return null;
            }

            if (cg != null) cg.alpha = 1f;
            if (cardRt != null) cardRt.localScale = endScale;
            pauseModalAnimCoroutine = null;
        }

        #endregion

        private void HandleStateChanged(GameState state)
        {
            SetupAllButtonListeners();

            PlayerData data = gameManager != null ? gameManager.CurrentPlayerData : null;

            if (state == GameState.MainMenu || state == GameState.ModeSelection || state == GameState.LevelComplete || state == GameState.GameOver)
            {
                ClearBattleModalStack();
            }

            if (state == GameState.Gameplay)
            {
                StyleGameplayHUD();
                HookAssistSpellsController();
                UpdatePlayerStatsUI(data);
            }
            else if (state == GameState.Paused)
            {
                if (battleModalStack.Count == 0)
                {
                    battleModalStack.Push(BattleModalType.PauseMenu);
                }
                ShowPausePanelAnimated();
            }
            else if (state == GameState.Settings)
            {
                StyleSettingsPanel();
                bool isInBattle = gameManager != null && gameManager.IsInBattleContext;
                SettingsMenuUI settingsUi = ResolveSettingsMenuUI();
                if (settingsUi != null)
                {
                    settingsUi.OpenSettings(isInBattle: isInBattle, onClose: () =>
                    {
                        if (gameManager != null && gameManager.CurrentState == GameState.Settings)
                        {
                            gameManager.CloseSettings();
                        }
                    });
                }
            }
            else if (state == GameState.LevelComplete)
            {
                StylePostLevelPanel();
                if (postLevelTitleText != null)
                {
                    postLevelTitleText.text = $"LEVEL {((data != null) ? data.currentLevel - 1 : 1)} COMPLETE!";
                }

                if (postLevelStatsText != null && data != null)
                {
                    postLevelStatsText.text = $"Score: <b>{data.score:N0}</b>   |   XP: <b>{data.xp}/{data.xpToNextLevel}</b>\nAttack: <b>{data.attackPower}</b>   |   Defense: <b>{data.defense}</b>   |   Health: <b>{data.maxHealth}</b>";
                }
            }
            else if (state == GameState.GameOver)
            {
                StyleGameOverPanel();
                if (practiceBreakController != null && data != null)
                {
                    int consolationXp = duelController != null ? duelController.LastConsolationXpAwarded : 0;
                    practiceBreakController.PresentSummary(
                        data.score,
                        data.currentLevel,
                        data.xp,
                        data.xpToNextLevel,
                        consolationXp);
                }
            }

            ApplyResponsiveLayoutsIfNeeded(force: true);
        }

        /// <summary>
        /// Transforms raw full-screen modal panels (GameOver_Panel, PostLevel_Panel, Settings_Panel,
        /// PauseMenu_Panel, Notification_Panel) into elegant, attractive RPG modal dialog cards with
        /// dark atmospheric scrims, glowing crest banners, stat report plates, and polished buttons.
        /// </summary>
        public void StyleAndPolishAllModalPanels()
        {
            StyleGameplayHUD();
            StyleGameOverPanel();
            StylePostLevelPanel();
            StylePausePanel();
            StyleSettingsPanel();
            StyleNotificationToast();
        }

        private void StyleGameOverPanel()
        {
            GameObject panelGo = FindScenePanel("GameOver_Panel");
            if (panelGo == null) return;

            practiceBreakController = PracticeBreakModalController.EnsureInstance(panelGo);
            if (practiceBreakController != null)
            {
                defeatModalCardRect = practiceBreakController.ModalCardRect;
            }
        }

        private void StylePostLevelPanel()
        {
            GameObject panelGo = FindScenePanel("PostLevel_Panel");
            if (panelGo == null) return;

            victoryModalCardRect = BuildUniformWoodenModalShell(
                panelGo,
                "VictoryModalCard",
                new Vector2(580f, 540f),
                "VICTORY ACHIEVED!",
                postLevelTitleText != null ? postLevelTitleText.gameObject.name : "TitleText",
                out RectTransform titlePlaqueRt,
                postLevelTitleText);

            Transform subTrans = FindChildRecursive(panelGo.transform, "SubtitleText");
            if (subTrans != null)
            {
                subTrans.SetParent(victoryModalCardRect, false);
                RectTransform rt = subTrans.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, 166f);
                rt.sizeDelta = new Vector2(510f, 44f);
                TextMeshProUGUI tmp = subTrans.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = "Brilliant calculation, Brave Knight!";
                    tmp.fontSize = 19f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.raycastTarget = false;
                    SettingsUIThemeBuilder.ApplyReadableFontStyle(tmp, Color.white, 0f);
                }
            }

            RectTransform statsTray = GetOrCreateSubElement(victoryModalCardRect, "RewardsTray", new Vector2(0f, 66f), new Vector2(500f, 128f));
            Image trayImg = statsTray.GetComponent<Image>() ?? statsTray.gameObject.AddComponent<Image>();
            trayImg.sprite = SettingsUIThemeBuilder.WoodenBarTroughSprite;
            trayImg.type = Image.Type.Sliced;
            trayImg.color = Color.white;
            trayImg.raycastTarget = false;

            if (postLevelStatsText != null)
            {
                postLevelStatsText.transform.SetParent(statsTray, false);
                postLevelStatsText.rectTransform.anchoredPosition = Vector2.zero;
                postLevelStatsText.rectTransform.sizeDelta = new Vector2(472f, 108f);
                postLevelStatsText.fontSize = 19f;
                postLevelStatsText.fontStyle = FontStyles.Bold;
                postLevelStatsText.alignment = TextAlignmentOptions.Center;
                postLevelStatsText.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(postLevelStatsText, Color.white, 0f);
            }

            Button nextBtn = FindButtonRecursively("Btn_NextLevel");
            if (nextBtn != null)
            {
                nextBtn.transform.SetParent(victoryModalCardRect, false);
                RectTransform nRt = nextBtn.GetComponent<RectTransform>();
                nRt.anchoredPosition = new Vector2(0f, -78f);
                nRt.sizeDelta = new Vector2(400f, 62f);
                StyleActionPlankButton(nextBtn, SettingsUIThemeBuilder.WoodFeltSavePlankSprite, SettingsUIThemeBuilder.SettingIconType.Sword, "NEXT LEVEL", Color.white, 24f, 1.02f, 0.95f);
            }

            Button postMenuBtn = FindButtonRecursively("Btn_PostMenu");
            if (postMenuBtn != null)
            {
                postMenuBtn.transform.SetParent(victoryModalCardRect, false);
                RectTransform mRt = postMenuBtn.GetComponent<RectTransform>();
                mRt.anchoredPosition = new Vector2(0f, -156f);
                mRt.sizeDelta = new Vector2(360f, 58f);
                StyleActionPlankButton(postMenuBtn, SettingsUIThemeBuilder.RivetedWoodPlankSprite, SettingsUIThemeBuilder.SettingIconType.BackArrow, "MAIN MENU", Color.white, 22f, 1.02f, 0.95f);
            }

            if (titlePlaqueRt != null) titlePlaqueRt.SetAsLastSibling();
        }

        private RectTransform BuildUniformWoodenModalShell(
            GameObject panelGo,
            string cardName,
            Vector2 cardSize,
            string headerText,
            string existingTitleName,
            out RectTransform headerPlaqueRt,
            TextMeshProUGUI overrideTitleTmp = null)
        {
            Image bg = panelGo.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = null;
                bg.color = SettingsUIThemeBuilder.PauseBackdropDimmer;
                bg.raycastTarget = true;
            }

            RectTransform cardRt = GetOrCreateSubElement(panelGo.transform, cardName, Vector2.zero, cardSize);
            cardRt.SetAsFirstSibling();

            Image cardImg = cardRt.GetComponent<Image>() ?? cardRt.gameObject.AddComponent<Image>();
            cardImg.sprite = SettingsUIThemeBuilder.OuterFrameSprite;
            cardImg.type = Image.Type.Sliced;
            cardImg.color = Color.white;
            cardImg.raycastTarget = true;

            EnsureDropShadowChild(cardRt, "ModalShadow", new Vector2(0f, -10f), new Vector2(28f, 28f), 0.65f);

            RectTransform innerRt = GetOrCreateSubElement(cardRt, "InnerBody", Vector2.zero, Vector2.zero);
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(18f, 18f);
            innerRt.offsetMax = new Vector2(-18f, -18f);
            Image innerImg = innerRt.GetComponent<Image>() ?? innerRt.gameObject.AddComponent<Image>();
            innerImg.sprite = SettingsUIThemeBuilder.RecessedInteriorSprite;
            innerImg.type = Image.Type.Sliced;
            innerImg.color = Color.white;
            innerImg.raycastTarget = false;

            EnsureCornerRivets(cardRt, 22f, 22f, 13f);

            float halfH = cardSize.y * 0.5f;
            RectTransform feltStrip = GetOrCreateSubElement(cardRt, "FeltBottomAccent", new Vector2(0f, -halfH + 40f), new Vector2(cardSize.x - 42f, 34f));
            Image feltImg = feltStrip.GetComponent<Image>() ?? feltStrip.gameObject.AddComponent<Image>();
            feltImg.sprite = SettingsUIThemeBuilder.FeltFooterSprite;
            feltImg.type = Image.Type.Sliced;
            feltImg.color = Color.white;
            feltImg.raycastTarget = false;

            headerPlaqueRt = GetOrCreateSubElement(cardRt, "HeaderPlaque", new Vector2(0f, halfH - 10f), new Vector2(360f, 66f));
            Image headerImg = headerPlaqueRt.GetComponent<Image>() ?? headerPlaqueRt.gameObject.AddComponent<Image>();
            headerImg.sprite = SettingsUIThemeBuilder.HeaderPlaqueSprite;
            headerImg.type = Image.Type.Sliced;
            headerImg.color = Color.white;
            headerImg.raycastTarget = false;
            EnsureDropShadowChild(headerPlaqueRt, "HeaderShadow", new Vector2(0f, -4f), new Vector2(14f, 14f), 0.5f);
            EnsureCornerRivets(headerPlaqueRt, 14f, 14f, 9.5f);

            Transform titleTrans = overrideTitleTmp != null
                ? overrideTitleTmp.transform
                : FindChildRecursive(panelGo.transform, existingTitleName);

            if (titleTrans != null)
            {
                titleTrans.SetParent(headerPlaqueRt, false);
                RectTransform tRt = titleTrans.GetComponent<RectTransform>();
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = new Vector2(18f, 4f);
                tRt.offsetMax = new Vector2(-18f, -4f);

                TextMeshProUGUI tmp = titleTrans.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = headerText;
                    tmp.fontSize = 29f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.raycastTarget = false;
                    SettingsUIThemeBuilder.ApplyReadableFontStyle(tmp, Color.white, 0f);
                    EnsureAttachedShadowLabel(tmp, "Title_Shadow", new Vector2(0f, -2.5f));
                    tmp.transform.SetAsLastSibling();
                }
            }

            return cardRt;
        }

        private void StyleGameplayHUD()
        {
            GameObject gpGo = FindScenePanel("Gameplay_Panel");
            Transform gameplayPanel = gpGo != null ? gpGo.transform : null;
            if (gameplayPanel == null && playerHealthSlider != null)
            {
                gameplayPanel = playerHealthSlider.transform.parent;
            }
            if (gameplayPanel == null) return;
            gameplayPanelRect = gameplayPanel as RectTransform;

            // 1. Top-Left Banner Plaque (Level + Mode)
            topLeftHudPlaqueRect = GetOrCreateTopHudPlaque(
                gameplayPanel,
                "TopLeftHudPlaque",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(24f, -18f),
                new Vector2(262f, 84f));

            StyleTopBadgeLabel(
                levelBadgeText,
                topLeftHudPlaqueRect,
                new Vector2(0f, 15f),
                new Vector2(224f, 32f),
                Color.white,
                25f,
                ref levelBadgeShadow);

            StyleTopBadgeLabel(
                modeBadgeText,
                topLeftHudPlaqueRect,
                new Vector2(0f, -17f),
                new Vector2(224f, 26f),
                Color.white,
                18.5f,
                ref modeBadgeShadow);

            // 2. Top-Center Score Plaque (+ Live Bronze/Silver/Gold Tier Accent + Streak Ribbon underneath)
            topCenterScorePlaqueRect = GetOrCreateTopHudPlaque(
                gameplayPanel,
                "TopCenterScorePlaque",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -18f),
                new Vector2(312f, 56f));

            // Subtle metallic tier rim around the Score HUD pill
            RectTransform rimRt = GetOrCreateSubElement(topCenterScorePlaqueRect, "ScoreTierRim", Vector2.zero, Vector2.zero);
            rimRt.anchorMin = Vector2.zero;
            rimRt.anchorMax = Vector2.one;
            rimRt.offsetMin = new Vector2(2f, 2f);
            rimRt.offsetMax = new Vector2(-2f, -2f);
            hudScoreTierRimImage = rimRt.GetComponent<Image>();
            if (hudScoreTierRimImage == null) hudScoreTierRimImage = rimRt.gameObject.AddComponent<Image>();
            hudScoreTierRimImage.raycastTarget = false;

            // Live Bronze / Silver / Gold medal emblem inside Score HUD pill
            RectTransform medalRt = GetOrCreateSubElement(topCenterScorePlaqueRect, "ScoreTierMedal", new Vector2(28f, 0f), new Vector2(24f, 24f));
            medalRt.anchorMin = new Vector2(0f, 0.5f);
            medalRt.anchorMax = new Vector2(0f, 0.5f);
            medalRt.pivot = new Vector2(0.5f, 0.5f);
            medalRt.anchoredPosition = new Vector2(28f, 0f);
            medalRt.sizeDelta = new Vector2(24f, 24f);
            hudScoreTierMedalImage = medalRt.GetComponent<Image>();
            if (hudScoreTierMedalImage == null) hudScoreTierMedalImage = medalRt.gameObject.AddComponent<Image>();
            hudScoreTierMedalImage.preserveAspect = true;
            hudScoreTierMedalImage.raycastTarget = false;

            StyleTopBadgeLabel(
                scoreText,
                topCenterScorePlaqueRect,
                new Vector2(12f, 0f),
                new Vector2(240f, 40f),
                Color.white,
                25f,
                ref scoreTextShadow);

            int currentHudScore = (gameManager != null && gameManager.CurrentPlayerData != null) ? gameManager.CurrentPlayerData.score : 0;
            ScoreTierConfig hudTierCfg = practiceBreakController != null ? practiceBreakController.TierConfig : null;
            ScoreTierStyler.ApplyToHudScorePlaque(currentHudScore, hudScoreTierRimImage, hudScoreTierMedalImage, scoreText, hudTierCfg);

            if (streakText != null)
            {
                RectTransform stRt = streakText.rectTransform;
                stRt.anchorMin = new Vector2(0.5f, 1f);
                stRt.anchorMax = new Vector2(0.5f, 1f);
                stRt.pivot = new Vector2(0.5f, 1f);
                stRt.anchoredPosition = new Vector2(0f, -82f);
                stRt.sizeDelta = new Vector2(280f, 32f);
                streakText.fontSize = 21f;
                streakText.fontStyle = FontStyles.Bold;
                streakText.alignment = TextAlignmentOptions.Center;
                streakText.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(streakText, Color.white, 0f);
                streakTextShadow = EnsureAttachedShadowLabel(streakText, "Streak_Shadow", new Vector2(0f, -2.2f));
                UpdateStreakUI(duelController != null ? duelController.CurrentStreak : 0);
            }

            // 3. Top-Right PAUSE & EXIT wooden planks
            hudPauseButton = FindButtonRecursively("Btn_HUD_Pause");
            if (hudPauseButton != null)
            {
                RectTransform pRt = hudPauseButton.GetComponent<RectTransform>();
                pRt.anchorMin = new Vector2(1f, 1f);
                pRt.anchorMax = new Vector2(1f, 1f);
                pRt.pivot = new Vector2(1f, 1f);
                pRt.anchoredPosition = new Vector2(-24f, -18f);
                pRt.sizeDelta = new Vector2(158f, 54f);
                StyleActionPlankButton(
                    hudPauseButton,
                    SettingsUIThemeBuilder.RivetedWoodPlankSprite,
                    SettingsUIThemeBuilder.SettingIconType.Pause,
                    "PAUSE",
                    SettingsUIThemeBuilder.HighContrastIvory,
                    21f,
                    1.03f,
                    0.95f);
            }

            hudExitButton = FindButtonRecursively("Btn_HUD_Exit");
            if (hudExitButton != null)
            {
                RectTransform eRt = hudExitButton.GetComponent<RectTransform>();
                eRt.anchorMin = new Vector2(1f, 1f);
                eRt.anchorMax = new Vector2(1f, 1f);
                eRt.pivot = new Vector2(1f, 1f);
                eRt.anchoredPosition = new Vector2(-194f, -18f);
                eRt.sizeDelta = new Vector2(142f, 54f);
                StyleActionPlankButton(
                    hudExitButton,
                    SettingsUIThemeBuilder.WoodCrimsonPlankSprite,
                    SettingsUIThemeBuilder.SettingIconType.ExitDoor,
                    "EXIT",
                    SettingsUIThemeBuilder.HighContrastIvory,
                    21f,
                    1.03f,
                    0.95f);
            }

            // 4. Turn Timer Bar inside wooden trough with brass end-caps
            if (turnTimerSlider != null)
            {
                RectTransform timerRt = turnTimerSlider.GetComponent<RectTransform>();
                timerRt.anchorMin = new Vector2(0.5f, 0.5f);
                timerRt.anchorMax = new Vector2(0.5f, 0.5f);
                timerRt.pivot = new Vector2(0.5f, 0.5f);
                timerRt.anchoredPosition = new Vector2(0f, 142f);
                timerRt.sizeDelta = new Vector2(580f, 24f);
                StyleBarSlider(turnTimerSlider, SettingsUIThemeBuilder.TimerGoldFillSprite, true);
            }

            // 5. Equation Board (QuestionCard) — Heavy wood frame + recessed espresso interior + corner rivets
            Transform qCardTrans = gameplayPanel.Find("QuestionCard") ?? (questionText != null ? questionText.transform.parent : null);
            if (qCardTrans != null)
            {
                questionCardRect = qCardTrans.GetComponent<RectTransform>();
                questionCardRect.anchorMin = new Vector2(0.5f, 0.5f);
                questionCardRect.anchorMax = new Vector2(0.5f, 0.5f);
                questionCardRect.pivot = new Vector2(0.5f, 0.5f);
                questionCardRect.anchoredPosition = new Vector2(0f, 18f);
                questionCardRect.sizeDelta = new Vector2(692f, 146f);

                Image qCardImg = qCardTrans.GetComponent<Image>() ?? qCardTrans.gameObject.AddComponent<Image>();
                qCardImg.sprite = SettingsUIThemeBuilder.OuterFrameSprite;
                qCardImg.type = Image.Type.Sliced;
                qCardImg.color = Color.white;
                qCardImg.raycastTarget = false;

                EnsureDropShadowChild(questionCardRect, "BoardShadow", new Vector2(0f, -6f), new Vector2(18f, 18f), 0.50f);

                RectTransform interiorRt = GetOrCreateSubElement(questionCardRect, "QuestionBoard_Interior", Vector2.zero, Vector2.zero);
                interiorRt.anchorMin = Vector2.zero;
                interiorRt.anchorMax = Vector2.one;
                interiorRt.offsetMin = new Vector2(14f, 14f);
                interiorRt.offsetMax = new Vector2(-14f, -14f);
                Image interiorImg = interiorRt.GetComponent<Image>() ?? interiorRt.gameObject.AddComponent<Image>();
                interiorImg.sprite = SettingsUIThemeBuilder.RecessedInteriorSprite;
                interiorImg.type = Image.Type.Sliced;
                interiorImg.color = Color.white;
                interiorImg.raycastTarget = false;

                EnsureCornerRivets(questionCardRect, 14f, 14f, 10f);

                if (questionText != null)
                {
                    if (questionText.transform.parent != questionCardRect)
                    {
                        questionText.transform.SetParent(questionCardRect, false);
                    }

                    RectTransform qtRt = questionText.rectTransform;
                    qtRt.anchorMin = Vector2.zero;
                    qtRt.anchorMax = Vector2.one;
                    qtRt.offsetMin = new Vector2(28f, 18f);
                    qtRt.offsetMax = new Vector2(-28f, -18f);

                    questionText.fontSize = 48f;
                    questionText.fontStyle = FontStyles.Bold;
                    questionText.alignment = TextAlignmentOptions.Center;
                    questionText.raycastTarget = false;
                    SettingsUIThemeBuilder.ApplyReadableFontStyle(questionText, Color.white, 0f);

                    questionTextShadow = EnsureSiblingShadowLabel(questionText, "QuestionText_Shadow", new Vector2(0f, -3f));
                    if (questionTextShadow != null) questionTextShadow.transform.SetAsLastSibling();
                    questionText.transform.SetAsLastSibling();
                }
            }

            // 6. 2x2 Answer Choice Tiles — keep as direct children of Gameplay_Panel for BossChoiceFlipper!
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                Button btn = choiceButtons[i];
                if (btn == null) continue;

                RectTransform bRt = btn.GetComponent<RectTransform>();
                bRt.sizeDelta = new Vector2(296f, 68f);

                Image bgImg = (choiceButtonBackgrounds != null && i < choiceButtonBackgrounds.Length && choiceButtonBackgrounds[i] != null)
                    ? choiceButtonBackgrounds[i]
                    : btn.GetComponent<Image>();

                if (bgImg != null)
                {
                    bgImg.sprite = SettingsUIThemeBuilder.WoodAnswerTileSprite;
                    bgImg.type = Image.Type.Sliced;
                    bgImg.color = defaultButtonColor;
                    bgImg.raycastTarget = true;
                }

                btn.transition = Selectable.Transition.None;
                TactileButtonFeedback feedback = btn.GetComponent<TactileButtonFeedback>() ?? btn.gameObject.AddComponent<TactileButtonFeedback>();
                feedback.Configure(1.03f, 0.95f);

                EnsureDropShadowChild(bRt, "TileShadow", new Vector2(0f, -4f), new Vector2(10f, 10f), 0.42f);

                if (choiceButtonTexts != null && i < choiceButtonTexts.Length && choiceButtonTexts[i] != null)
                {
                    TextMeshProUGUI numTmp = choiceButtonTexts[i];
                    numTmp.fontSize = 34f;
                    numTmp.fontStyle = FontStyles.Bold;
                    numTmp.alignment = TextAlignmentOptions.Center;
                    numTmp.raycastTarget = false;
                    SettingsUIThemeBuilder.ApplyReadableFontStyle(numTmp, Color.white, 0f);

                    TextMeshProUGUI numShadow = EnsureAttachedShadowLabel(numTmp, "Choice_Shadow", new Vector2(0f, -2.5f));
                    choiceButtonTextShadows[i] = numShadow;
                    numTmp.transform.SetAsLastSibling();
                }
            }

            // Preserve user's chosen Quiz Text Size setting across HUD re-styles
            if (SettingsManager.Instance != null)
            {
                ApplyTextSize(SettingsManager.Instance.TextSizeIndex);
            }

            ApplyResponsiveLayoutsIfNeeded(force: true);
        }

        private RectTransform GetOrCreateTopHudPlaque(
            Transform parent,
            string plaqueName,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 size)
        {
            RectTransform rt = GetOrCreateSubElement(parent, plaqueName, anchoredPos, size);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(anchorMin.x, anchorMax.y);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Image img = rt.GetComponent<Image>() ?? rt.gameObject.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.HeaderPlaqueSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = false;

            EnsureDropShadowChild(rt, "PlaqueShadow", new Vector2(0f, -4f), new Vector2(12f, 12f), 0.45f);
            EnsureCornerRivets(rt, 10f, 10f, 8.5f);
            return rt;
        }

        private void StyleTopBadgeLabel(
            TextMeshProUGUI label,
            RectTransform targetPlaque,
            Vector2 localPos,
            Vector2 size,
            Color textColor,
            float fontSize,
            ref TextMeshProUGUI shadowOut)
        {
            if (label == null || targetPlaque == null) return;

            if (label.transform.parent != targetPlaque)
            {
                label.transform.SetParent(targetPlaque, false);
            }

            RectTransform rt = label.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = localPos;
            rt.sizeDelta = size;

            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(label, Color.white, 0f);

            shadowOut = EnsureAttachedShadowLabel(label, "Badge_Shadow", new Vector2(0f, -2.2f));
            label.transform.SetAsLastSibling();
        }

        private void StyleBarSlider(Slider slider, Sprite fillSprite, bool addBrassEndCaps)
        {
            if (slider == null) return;

            Transform bgTrans = slider.transform.Find("Background");
            if (bgTrans != null)
            {
                Image bgImg = bgTrans.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.sprite = SettingsUIThemeBuilder.WoodenBarTroughSprite;
                    bgImg.type = Image.Type.Sliced;
                    bgImg.color = Color.white;
                    bgImg.raycastTarget = false;
                }
            }

            Transform fillArea = slider.transform.Find("Fill Area");
            if (fillArea != null)
            {
                RectTransform faRt = fillArea.GetComponent<RectTransform>();
                if (faRt != null)
                {
                    faRt.anchorMin = Vector2.zero;
                    faRt.anchorMax = Vector2.one;
                    faRt.offsetMin = new Vector2(4f, 4f);
                    faRt.offsetMax = new Vector2(-4f, -4f);
                }
            }

            if (slider.fillRect != null)
            {
                RectTransform fillRt = slider.fillRect;
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;
                Image fillImg = fillRt.GetComponent<Image>();
                if (fillImg != null)
                {
                    fillImg.sprite = fillSprite;
                    fillImg.type = Image.Type.Sliced;
                    fillImg.color = Color.white;
                    fillImg.raycastTarget = false;
                }
            }

            if (addBrassEndCaps)
            {
                RectTransform sRt = slider.GetComponent<RectTransform>();
                EnsureBrassEndCap(sRt, "CapLeft", new Vector2(0f, 0.5f), new Vector2(-3f, 0f));
                EnsureBrassEndCap(sRt, "CapRight", new Vector2(1f, 0.5f), new Vector2(3f, 0f));
            }
        }

        private void EnsureBrassEndCap(RectTransform parent, string capName, Vector2 anchor, Vector2 offset)
        {
            RectTransform rt = GetOrCreateSubElement(parent, capName, offset, new Vector2(14f, 14f));
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = offset;
            rt.sizeDelta = new Vector2(14f, 14f);

            Image img = rt.GetComponent<Image>() ?? rt.gameObject.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.RivetSprite;
            img.color = Color.white;
            img.raycastTarget = false;
            rt.SetAsLastSibling();
        }

        private void StyleActionPlankButton(
            Button btn,
            Sprite plankSprite,
            SettingsUIThemeBuilder.SettingIconType? iconType,
            string labelText,
            Color textColor,
            float fontSize,
            float hoverScale,
            float pressScale)
        {
            if (btn == null) return;

            Image bg = btn.GetComponent<Image>() ?? btn.gameObject.AddComponent<Image>();
            bg.sprite = plankSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;
            bg.raycastTarget = true;

            btn.transition = Selectable.Transition.None;
            TactileButtonFeedback feedback = btn.GetComponent<TactileButtonFeedback>() ?? btn.gameObject.AddComponent<TactileButtonFeedback>();
            feedback.Configure(hoverScale, pressScale);

            EnsureDropShadowChild(btn.GetComponent<RectTransform>(), "PlankShadow", new Vector2(0f, -4f), new Vector2(12f, 12f), 0.45f);

            if (iconType.HasValue)
            {
                RectTransform iconRt = GetOrCreateSubElement(btn.transform, "Icon", new Vector2(26f, 0f), new Vector2(24f, 24f));
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = new Vector2(26f, 0f);
                iconRt.sizeDelta = new Vector2(24f, 24f);

                Image iconImg = iconRt.GetComponent<Image>() ?? iconRt.gameObject.AddComponent<Image>();
                iconImg.sprite = SettingsUIThemeBuilder.GetIconSprite(iconType.Value);
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
                iconImg.raycastTarget = false;
            }
            else
            {
                Transform oldIcon = btn.transform.Find("Icon");
                if (oldIcon != null) oldIcon.gameObject.SetActive(false);
            }

            TextMeshProUGUI tmp = btn.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                RectTransform lblRt = tmp.rectTransform;
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.offsetMin = iconType.HasValue ? new Vector2(40f, 0f) : new Vector2(12f, 0f);
                lblRt.offsetMax = new Vector2(-12f, 0f);

                tmp.text = labelText;
                tmp.fontSize = fontSize;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(tmp, Color.white, 0f);

                EnsureAttachedShadowLabel(tmp, "Label_Shadow", new Vector2(0f, -2.5f));
                tmp.transform.SetAsLastSibling();
            }
        }

        private TextMeshProUGUI EnsureAttachedShadowLabel(TextMeshProUGUI mainTmp, string shadowName, Vector2 offset)
        {
            if (mainTmp == null) return null;

            Transform existing = mainTmp.transform.Find(shadowName);
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }
            return null;
        }

        private TextMeshProUGUI EnsureSiblingShadowLabel(TextMeshProUGUI mainTmp, string shadowName, Vector2 offset)
        {
            if (mainTmp == null || mainTmp.transform.parent == null) return null;

            Transform existing = mainTmp.transform.parent.Find(shadowName);
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }
            return null;
        }

        private void EnsureDropShadowChild(RectTransform parent, string childName, Vector2 offset, Vector2 extraSize, float alpha)
        {
            if (parent == null) return;
            RectTransform rt = GetOrCreateSubElement(parent, childName, offset, Vector2.zero);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(-extraSize.x * 0.5f + offset.x, -extraSize.y * 0.5f + offset.y);
            rt.offsetMax = new Vector2(extraSize.x * 0.5f + offset.x, extraSize.y * 0.5f + offset.y);

            Image img = rt.GetComponent<Image>() ?? rt.gameObject.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.SoftShadowSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(1f, 1f, 1f, alpha);
            img.raycastTarget = false;
            rt.SetAsFirstSibling();
        }

        private void EnsureCornerRivets(RectTransform parent, float insetX, float insetY, float diameter)
        {
            if (parent == null) return;
            CreateOrPlaceRivet(parent, "Rivet_TL", new Vector2(0f, 1f), new Vector2(insetX, -insetY), diameter);
            CreateOrPlaceRivet(parent, "Rivet_TR", new Vector2(1f, 1f), new Vector2(-insetX, -insetY), diameter);
            CreateOrPlaceRivet(parent, "Rivet_BL", new Vector2(0f, 0f), new Vector2(insetX, insetY), diameter);
            CreateOrPlaceRivet(parent, "Rivet_BR", new Vector2(1f, 0f), new Vector2(-insetX, insetY), diameter);
        }

        private void CreateOrPlaceRivet(RectTransform parent, string name, Vector2 anchor, Vector2 anchoredPos, float diameter)
        {
            RectTransform rt = GetOrCreateSubElement(parent, name, anchoredPos, new Vector2(diameter, diameter));
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(diameter, diameter);

            Image img = rt.GetComponent<Image>() ?? rt.gameObject.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.RivetSprite;
            img.color = Color.white;
            img.raycastTarget = false;
            rt.SetAsLastSibling();
        }

        private static void SyncTextWithShadow(TextMeshProUGUI mainTmp, TextMeshProUGUI shadowTmp, string textValue)
        {
            if (mainTmp != null) mainTmp.text = textValue;
            if (shadowTmp != null) shadowTmp.text = textValue;
        }

        private void StylePausePanel()
        {
            GameObject panelGo = FindScenePanel("PauseMenu_Panel");
            if (panelGo == null) return;

            pauseModalCardRect = BuildUniformWoodenModalShell(
                panelGo,
                "PauseModalCard",
                new Vector2(510f, 520f),
                "GAME PAUSED",
                "TitleText",
                out RectTransform headerRt);

            // Stacked Pause Action Buttons inside PauseActionStack
            RectTransform stackRt = GetOrCreateSubElement(pauseModalCardRect, "PauseActionStack", new Vector2(0f, -8f), new Vector2(400f, 340f));
            VerticalLayoutGroup vlg = stackRt.GetComponent<VerticalLayoutGroup>() ?? stackRt.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 16f;
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            Button resumeBtn = FindButtonRecursively("Btn_Resume");
            Button saveBtn = FindButtonRecursively("Btn_Save");
            Button settingsBtn = FindButtonRecursively("Btn_PauseSettings");
            Button quitBtn = FindButtonRecursively("Btn_QuitToMenu");

            ConfigurePauseStackButton(
                resumeBtn,
                stackRt,
                SettingsUIThemeBuilder.WoodResumePlankSprite,
                null,
                "RESUME",
                Color.white);

            ConfigurePauseStackButton(
                saveBtn,
                stackRt,
                SettingsUIThemeBuilder.WoodFeltSavePlankSprite,
                SettingsUIThemeBuilder.SettingIconType.Scroll,
                "SAVE GAME",
                SettingsUIThemeBuilder.HighContrastIvory);

            ConfigurePauseStackButton(
                settingsBtn,
                stackRt,
                SettingsUIThemeBuilder.RivetedWoodPlankSprite,
                SettingsUIThemeBuilder.SettingIconType.Gear,
                "SETTINGS",
                SettingsUIThemeBuilder.HighContrastIvory);

            ConfigurePauseStackButton(
                quitBtn,
                stackRt,
                SettingsUIThemeBuilder.WoodCrimsonPlankSprite,
                SettingsUIThemeBuilder.SettingIconType.ExitDoor,
                "QUIT TO MENU",
                SettingsUIThemeBuilder.HighContrastIvory);

            if (headerRt != null) headerRt.SetAsLastSibling();
        }

        private void ConfigurePauseStackButton(
            Button btn,
            Transform stackParent,
            Sprite sprite,
            SettingsUIThemeBuilder.SettingIconType? iconType,
            string labelText,
            Color textColor)
        {
            if (btn == null) return;

            if (btn.transform.parent != stackParent)
            {
                btn.transform.SetParent(stackParent, false);
            }

            RectTransform rt = btn.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(376f, 66f);

            StyleActionPlankButton(btn, sprite, iconType, labelText, textColor, 25f, 1.02f, 0.95f);
            btn.transform.SetAsLastSibling();
        }

        private void StyleSettingsPanel()
        {
            GameObject panelGo = gameManager != null && gameManager.SettingsPanel != null
                ? gameManager.SettingsPanel
                : FindScenePanel("Settings_Panel");
            if (panelGo == null) return;

            SettingsMenuUI.EnsureInstance(panelGo);
        }

        private void StyleNotificationToast()
        {
            if (notificationContainer == null)
            {
                notificationContainer = FindScenePanel("Notification_Panel");
            }

            if (notificationContainer != null)
            {
                RectTransform rt = notificationContainer.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 1f);
                    rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(0f, -122f);
                    rt.sizeDelta = new Vector2(440f, 54f);
                }

                Image img = notificationContainer.GetComponent<Image>();
                if (img != null)
                {
                    img.sprite = SettingsUIThemeBuilder.HeaderPlaqueSprite;
                    img.type = Image.Type.Sliced;
                    img.color = Color.white;
                    img.raycastTarget = false;
                }

                if (rt != null)
                {
                    EnsureDropShadowChild(rt, "ToastShadow", new Vector2(0f, -4f), new Vector2(12f, 12f), 0.45f);
                    EnsureCornerRivets(rt, 10f, 10f, 8f);
                }

                if (notificationText != null)
                {
                    notificationText.fontSize = 20f;
                    notificationText.fontStyle = FontStyles.Bold;
                    notificationText.alignment = TextAlignmentOptions.Center;
                    notificationText.raycastTarget = false;
                    SettingsUIThemeBuilder.ApplyReadableFontStyle(notificationText, Color.white, 0f);
                    notificationShadow = EnsureAttachedShadowLabel(notificationText, "Toast_Shadow", new Vector2(0f, -2.2f));
                    notificationText.transform.SetAsLastSibling();
                }

                notificationContainer.SetActive(false);
            }
        }

        private void ApplyResponsiveLayoutsIfNeeded(bool force)
        {
            RectTransform viewportRt = gameplayPanelRect;
            if (viewportRt == null)
            {
                Canvas c = FindFirstObjectByType<Canvas>();
                if (c != null) viewportRt = c.GetComponent<RectTransform>();
            }
            if (viewportRt == null) return;

            Vector2 viewSize = viewportRt.rect.size;
            Rect safeArea = Screen.safeArea;
            if (!force && (viewSize - lastViewportSize).sqrMagnitude < 1f && safeArea == lastSafeArea)
            {
                return;
            }
            if (viewSize.x <= 1f || viewSize.y <= 1f) return;

            lastViewportSize = viewSize;
            lastSafeArea = safeArea;

            // 1. Scale Pause / Victory / Defeat modal cards proportionally inside safe bounds
            if (pauseModalAnimCoroutine == null) FitModalCard(pauseModalCardRect, new Vector2(510f, 520f), 26f);
            FitModalCard(victoryModalCardRect, new Vector2(580f, 540f), 26f);
            if (practiceBreakController != null) practiceBreakController.FitModalToViewport();
            else FitModalCard(defeatModalCardRect, PracticeBreakModalController.BaseCardSize, 26f);

            // 2. Responsive Top HUD & Center Quiz Block on Gameplay_Panel
            if (gameplayPanelRect != null)
            {
                SettingsUIThemeBuilder.GetCanvasSafePadding(gameplayPanelRect, out float safeLeft, out float safeRight, out float safeTop, out float safeBottom);

                float usableTopW = Mathf.Max(260f, viewSize.x - safeLeft - safeRight);
                bool stackScoreSecondRow = usableTopW < 920f;
                float topScale = stackScoreSecondRow
                    ? Mathf.Clamp(usableTopW / 720f, 0.56f, 0.96f)
                    : Mathf.Clamp(usableTopW / 1100f, 0.78f, 1.0f);
                Vector3 topVecScale = new Vector3(topScale, topScale, 1f);

                if (topLeftHudPlaqueRect != null)
                {
                    topLeftHudPlaqueRect.localScale = topVecScale;
                    topLeftHudPlaqueRect.anchoredPosition = new Vector2(18f + safeLeft, -14f - safeTop);
                }

                if (hudPauseButton != null)
                {
                    RectTransform pRt = hudPauseButton.GetComponent<RectTransform>();
                    pRt.anchoredPosition = new Vector2(-18f - safeRight, -14f - safeTop);
                    TactileButtonFeedback fb = hudPauseButton.GetComponent<TactileButtonFeedback>();
                    if (fb != null) fb.SetBaseScale(topVecScale);
                    else pRt.localScale = topVecScale;
                }

                if (hudExitButton != null)
                {
                    RectTransform eRt = hudExitButton.GetComponent<RectTransform>();
                    eRt.anchoredPosition = new Vector2(-18f - safeRight - 170f * topScale, -14f - safeTop);
                    TactileButtonFeedback fb = hudExitButton.GetComponent<TactileButtonFeedback>();
                    if (fb != null) fb.SetBaseScale(topVecScale);
                    else eRt.localScale = topVecScale;
                }

                float scoreY = stackScoreSecondRow ? (-14f - safeTop - 92f * topScale) : (-14f - safeTop);
                if (topCenterScorePlaqueRect != null)
                {
                    topCenterScorePlaqueRect.localScale = topVecScale;
                    topCenterScorePlaqueRect.anchoredPosition = new Vector2((safeLeft - safeRight) * 0.5f, scoreY);
                }

                if (streakText != null)
                {
                    streakText.rectTransform.localScale = topVecScale;
                    streakText.rectTransform.anchoredPosition = new Vector2((safeLeft - safeRight) * 0.5f, scoreY - 62f * topScale);
                }

                if (notificationContainer != null)
                {
                    RectTransform toastRt = notificationContainer.GetComponent<RectTransform>();
                    if (toastRt != null)
                    {
                        float toastScale = Mathf.Clamp(usableTopW / 520f, 0.65f, 1.0f);
                        toastRt.localScale = new Vector3(toastScale, toastScale, 1f);
                        toastRt.anchoredPosition = new Vector2((safeLeft - safeRight) * 0.5f, scoreY - 102f * topScale);
                    }
                }

                // Scale & position Center Quiz Block (TimerBar + QuestionCard + 4 Answer Tiles)
                float usableW = Mathf.Max(240f, viewSize.x - safeLeft - safeRight - 28f);
                float usableH = Mathf.Max(280f, viewSize.y - safeTop - safeBottom);
                currentChoiceLayoutScale = Mathf.Clamp(Mathf.Min(usableW / 720f, usableH / 860f), 0.52f, 1.0f);
                currentChoiceYOffset = (viewSize.y > viewSize.x) ? -34f : 0f;

                Vector3 centerScale = new Vector3(currentChoiceLayoutScale, currentChoiceLayoutScale, 1f);

                if (questionCardRect != null)
                {
                    questionCardRect.localScale = centerScale;
                    questionCardRect.anchoredPosition = new Vector2(0f, 18f * currentChoiceLayoutScale + currentChoiceYOffset);
                }

                if (turnTimerSlider != null)
                {
                    RectTransform timerRt = turnTimerSlider.GetComponent<RectTransform>();
                    timerRt.localScale = centerScale;
                    timerRt.anchoredPosition = new Vector2(0f, 142f * currentChoiceLayoutScale + currentChoiceYOffset);
                }

                for (int i = 0; i < choiceButtons.Length; i++)
                {
                    if (choiceButtons[i] == null) continue;
                    TactileButtonFeedback fb = choiceButtons[i].GetComponent<TactileButtonFeedback>();
                    if (fb != null) fb.SetBaseScale(centerScale);
                    else choiceButtons[i].transform.localScale = centerScale;
                }

                BossChoiceFlipper flipper = BossChoiceFlipper.Instance ?? FindFirstObjectByType<BossChoiceFlipper>();
                if (flipper != null)
                {
                    flipper.SetResponsiveLayout(currentChoiceLayoutScale, currentChoiceYOffset);
                }

                PositionElevatedHealthCards();
            }
        }

        private static void FitModalCard(RectTransform cardRt, Vector2 baseSize, float topOverflow)
        {
            if (cardRt == null || cardRt.parent == null) return;
            RectTransform parentPanelRt = cardRt.parent as RectTransform;
            if (parentPanelRt == null) return;
            SettingsUIThemeBuilder.FitModalToViewport(cardRt, parentPanelRt, baseSize, topOverflow, 14f, 0.36f);
        }

        private RectTransform GetOrCreateModalCard(Transform panelParent, string cardName, Vector2 size, Color borderColor, Color bodyColor)
        {
            Transform existing = panelParent.Find(cardName);
            GameObject cardGo;
            if (existing != null)
            {
                cardGo = existing.gameObject;
            }
            else
            {
                cardGo = new GameObject(cardName, typeof(RectTransform));
                cardGo.transform.SetParent(panelParent, false);
                cardGo.transform.SetAsFirstSibling();
            }

            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.anchoredPosition = Vector2.zero;
            cardRt.sizeDelta = size;

            // Outer border image
            Image borderImg = cardGo.GetComponent<Image>() ?? cardGo.AddComponent<Image>();
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;

            // Inner body plate (inset by 3px)
            Transform innerTrans = cardGo.transform.Find("InnerBody");
            GameObject innerGo;
            if (innerTrans != null)
            {
                innerGo = innerTrans.gameObject;
            }
            else
            {
                innerGo = new GameObject("InnerBody", typeof(RectTransform));
                innerGo.transform.SetParent(cardGo.transform, false);
                innerGo.transform.SetAsFirstSibling();
            }

            RectTransform innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(3f, 3f);
            innerRt.offsetMax = new Vector2(-3f, -3f);

            Image innerImg = innerGo.GetComponent<Image>() ?? innerGo.AddComponent<Image>();
            innerImg.color = bodyColor;
            innerImg.raycastTarget = false;

            return cardRt;
        }

        private RectTransform GetOrCreateSubElement(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : new GameObject(name, typeof(RectTransform));
            if (existing == null) go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            return rt;
        }

        public void ShowNotification(string message)
        {
            if (notificationContainer != null && notificationText != null)
            {
                SyncTextWithShadow(notificationText, notificationShadow, message);
                StopCoroutine(nameof(HideNotificationRoutine));
                StartCoroutine(HideNotificationRoutine());
            }
        }

        private IEnumerator HideNotificationRoutine()
        {
            notificationContainer.SetActive(true);
            yield return new WaitForSecondsRealtime(2.5f);
            notificationContainer.SetActive(false);
        }
    }
}
