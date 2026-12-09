using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;


namespace DigitDuelist
{
    /// <summary>
    /// Coordinates UI elements across all panels, binds duel stats, question displays,
    /// answer buttons, health bars, notification popups, and manages input module compatibility.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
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

        private void Awake()
        {
            if (gameManager == null) gameManager = GameManager.Instance ?? FindFirstObjectByType<GameManager>();
            if (duelController == null) duelController = FindFirstObjectByType<DuelController>();

            try { EnsureEventSystemModule(); } catch (Exception ex) { Debug.LogError($"[UIManager] EnsureEventSystemModule failed: {ex}"); }
            try { AutoFindMissingReferences(); } catch (Exception ex) { Debug.LogError($"[UIManager] AutoFindMissingReferences failed: {ex}"); }
            try { SetupAllButtonListeners(); } catch (Exception ex) { Debug.LogError($"[UIManager] SetupAllButtonListeners failed: {ex}"); }
            try { EnsureBrightnessOverlay(); } catch (Exception ex) { Debug.LogError($"[UIManager] EnsureBrightnessOverlay failed: {ex}"); }
            try { EnsureHUDExitButton(); } catch (Exception ex) { Debug.LogError($"[UIManager] EnsureHUDExitButton failed: {ex}"); }
            try { SetupCharacterHealthHUD(); } catch (Exception ex) { Debug.LogError($"[UIManager] SetupCharacterHealthHUD failed: {ex}"); }
            try { StyleAndPolishAllModalPanels(); } catch (Exception ex) { Debug.LogError($"[UIManager] StyleAndPolishAllModalPanels failed: {ex}"); }
            try { HookSettingsManager(); } catch (Exception ex) { Debug.LogError($"[UIManager] HookSettingsManager failed: {ex}"); }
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
            Canvas canvas = GetComponentInParent<Canvas>() ?? FindFirstObjectByType<Canvas>();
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
            AlignHealthBarsWithCharacters();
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
            AlignHealthBarsWithCharacters();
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
        /// Configures high-contrast RPG nameplate backdrops and positions Player and Enemy health bars
        /// directly above their respective fighters on the battlefield.
        /// </summary>
        private void SetupCharacterHealthHUD()
        {
            Transform hudParent = playerHealthSlider != null ? playerHealthSlider.transform.parent : null;
            if (hudParent == null && enemyHealthSlider != null) hudParent = enemyHealthSlider.transform.parent;
            if (hudParent == null) return;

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
                playerNameTmp.fontStyle = FontStyles.Bold;
                playerNameTmp.alignment = TextAlignmentOptions.Center;
                playerNameTmp.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(playerNameTmp, Color.white, 0f);
                playerNameShadow = EnsureAttachedShadowLabel(playerNameTmp, "Name_Shadow", new Vector2(0f, -2f));
            }

            if (enemyNameText != null)
            {
                enemyNameText.fontSize = 19f;
                enemyNameText.fontStyle = FontStyles.Bold;
                enemyNameText.alignment = TextAlignmentOptions.Center;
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

            playerHealthPlateRect = GetOrCreateHealthPlate(hudParent, "PlayerHUDPlate", new Vector2(-620f, 95f), playerHealthSlider != null ? playerHealthSlider.transform : null, out playerNameTrimRect);
            enemyHealthPlateRect = GetOrCreateHealthPlate(hudParent, "EnemyHUDPlate", new Vector2(620f, 95f), enemyHealthSlider != null ? enemyHealthSlider.transform : null, out enemyNameTrimRect);
            EnsurePlayerStatsStrip();

            // Guarantee HP numbers render directly above the HP fill bars
            if (playerHealthSlider != null && playerHealthText != null &&
                playerHealthText.transform.GetSiblingIndex() <= playerHealthSlider.transform.GetSiblingIndex())
            {
                playerHealthText.transform.SetSiblingIndex(playerHealthSlider.transform.GetSiblingIndex() + 1);
            }
            if (enemyHealthSlider != null && enemyHealthText != null &&
                enemyHealthText.transform.GetSiblingIndex() <= enemyHealthSlider.transform.GetSiblingIndex())
            {
                enemyHealthText.transform.SetSiblingIndex(enemyHealthSlider.transform.GetSiblingIndex() + 1);
            }

            SetHealthGroupPosition(true, new Vector2(-620f, 95f));
            SetHealthGroupPosition(false, new Vector2(620f, 95f));
        }

        private RectTransform GetOrCreateHealthPlate(Transform parent, string plateName, Vector2 anchoredPos, Transform sliderTransform, out RectTransform trimRect)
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
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(342f, 92f);

            Image img = plateGo.GetComponent<Image>() ?? plateGo.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.HeaderPlaqueSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = false;

            EnsureDropShadowChild(rt, "PlateShadow", new Vector2(0f, -4f), new Vector2(12f, 12f), 0.45f);

            // Recessed espresso strip for the character title
            trimRect = GetOrCreateSubElement(rt, "NameTrimStrip", new Vector2(0f, -21f), new Vector2(312f, 30f));
            Image trimImg = trimRect.GetComponent<Image>() ?? trimRect.gameObject.AddComponent<Image>();
            trimImg.sprite = SettingsUIThemeBuilder.RecessedInteriorSprite;
            trimImg.type = Image.Type.Sliced;
            trimImg.color = Color.white;
            trimImg.raycastTarget = false;

            EnsureCornerRivets(rt, 11f, 11f, 8.5f);

            if (sliderTransform != null)
            {
                int minIndex = sliderTransform.GetSiblingIndex();
                if (plateGo.transform.GetSiblingIndex() > minIndex)
                {
                    plateGo.transform.SetSiblingIndex(Mathf.Max(0, minIndex));
                }
            }

            return rt;
        }

        private void SetHealthGroupPosition(bool isPlayerGroup, Vector2 centerPos)
        {
            float s = currentHealthPlateScale;
            Vector3 vecScale = new Vector3(s, s, 1f);

            if (isPlayerGroup)
            {
                if (playerHealthPlateRect != null)
                {
                    playerHealthPlateRect.anchoredPosition = centerPos;
                    playerHealthPlateRect.localScale = vecScale;
                }
                if (playerHealthSlider != null)
                {
                    RectTransform sRt = playerHealthSlider.GetComponent<RectTransform>();
                    if (sRt != null)
                    {
                        sRt.anchoredPosition = new Vector2(centerPos.x, centerPos.y + 15f * s);
                        sRt.sizeDelta = new Vector2(304f, 30f);
                        sRt.localScale = vecScale;
                    }
                }
                if (playerHealthText != null)
                {
                    playerHealthText.rectTransform.anchoredPosition = new Vector2(centerPos.x, centerPos.y + 15f * s);
                    playerHealthText.rectTransform.sizeDelta = new Vector2(292f, 30f);
                    playerHealthText.rectTransform.localScale = vecScale;
                }
                if (playerNameRect != null)
                {
                    playerNameRect.anchoredPosition = new Vector2(centerPos.x, centerPos.y - 21f * s);
                    playerNameRect.sizeDelta = new Vector2(298f, 28f);
                    playerNameRect.localScale = vecScale;
                }
            }
            else
            {
                if (enemyHealthPlateRect != null)
                {
                    enemyHealthPlateRect.anchoredPosition = centerPos;
                    enemyHealthPlateRect.localScale = vecScale;
                }
                if (enemyHealthSlider != null)
                {
                    RectTransform sRt = enemyHealthSlider.GetComponent<RectTransform>();
                    if (sRt != null)
                    {
                        sRt.anchoredPosition = new Vector2(centerPos.x, centerPos.y + 15f * s);
                        sRt.sizeDelta = new Vector2(304f, 30f);
                        sRt.localScale = vecScale;
                    }
                }
                if (enemyHealthText != null)
                {
                    enemyHealthText.rectTransform.anchoredPosition = new Vector2(centerPos.x, centerPos.y + 15f * s);
                    enemyHealthText.rectTransform.sizeDelta = new Vector2(292f, 30f);
                    enemyHealthText.rectTransform.localScale = vecScale;
                }
                if (enemyNameText != null)
                {
                    enemyNameText.rectTransform.anchoredPosition = new Vector2(centerPos.x, centerPos.y - 21f * s);
                    enemyNameText.rectTransform.sizeDelta = new Vector2(298f, 28f);
                    enemyNameText.rectTransform.localScale = vecScale;
                }
            }
        }

        private void AlignHealthBarsWithCharacters()
        {
            if (playerHealthSlider == null && enemyHealthSlider == null) return;
            RectTransform panelRect = (playerHealthSlider != null ? playerHealthSlider.transform.parent : enemyHealthSlider.transform.parent) as RectTransform;
            if (panelRect == null) return;

            Camera cam = Camera.main;
            if (cam == null) return;

            Canvas parentCanvas = panelRect.GetComponentInParent<Canvas>();
            Camera uiCam = (parentCanvas != null && parentCanvas.renderMode != RenderMode.ScreenSpaceOverlay) ? parentCanvas.worldCamera : null;

            Vector3 playerHeadWorld = new Vector3(-CharacterDuelVisuals.DuelOffsetX, StageBackgroundManager.BattleGroundY + 2.55f, 0f);
            Vector3 enemyHeadWorld = new Vector3(CharacterDuelVisuals.DuelOffsetX, StageBackgroundManager.BattleGroundY + 2.55f, 0f);

            if (duelController != null)
            {
                if (duelController.PlayerVisuals != null)
                {
                    playerHeadWorld = duelController.PlayerVisuals.DefaultWorldPosition + new Vector3(0f, 2.55f, 0f);
                }
                if (duelController.EnemyVisuals != null)
                {
                    enemyHeadWorld = duelController.EnemyVisuals.DefaultWorldPosition + new Vector3(0f, 2.55f, 0f);
                }
            }

            float panelWidth = panelRect.rect.width > 100f ? panelRect.rect.width : 1920f;
            float panelHeight = panelRect.rect.height > 100f ? panelRect.rect.height : 1080f;
            float halfPanelWidth = panelWidth * 0.5f;

            SettingsUIThemeBuilder.GetCanvasSafePadding(panelRect, out float safeLeft, out float safeRight, out float safeTop, out _);

            float usableHalfW = Mathf.Max(140f, halfPanelWidth - Mathf.Max(safeLeft, safeRight) - 14f);
            currentHealthPlateScale = usableHalfW < 540f ? Mathf.Clamp((usableHalfW - 8f) / 362f, 0.54f, 0.96f) : 1.0f;

            float scaledHalfPlate = 171f * currentHealthPlateScale;
            float minSepFromCenter = usableHalfW < 580f ? (scaledHalfPlate + 10f) : 420f;
            float maxBoundX = Mathf.Max(minSepFromCenter, Mathf.Min(740f, usableHalfW - scaledHalfPlate));
            float minY = panelHeight < 860f ? 60f : 72f;
            float maxY = Mathf.Max(minY + 40f, panelHeight * 0.5f - safeTop - 160f);
            if (usableHalfW < 480f)
            {
                // Portrait phones: keep plates comfortably below stacked top HUD bar and above characters
                minY = Mathf.Min(135f, maxY - 10f);
            }

            Vector2 playerScreen = RectTransformUtility.WorldToScreenPoint(cam, playerHeadWorld);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRect, playerScreen, uiCam, out Vector2 playerCanvasPos))
            {
                playerCanvasPos.x = Mathf.Clamp(playerCanvasPos.x, -maxBoundX, -minSepFromCenter);
                playerCanvasPos.y = Mathf.Clamp(playerCanvasPos.y + 42f, minY, Mathf.Min(230f, maxY));
                SetHealthGroupPosition(true, playerCanvasPos);
            }

            Vector2 enemyScreen = RectTransformUtility.WorldToScreenPoint(cam, enemyHeadWorld);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRect, enemyScreen, uiCam, out Vector2 enemyCanvasPos))
            {
                enemyCanvasPos.x = Mathf.Clamp(enemyCanvasPos.x, minSepFromCenter, maxBoundX);
                enemyCanvasPos.y = Mathf.Clamp(enemyCanvasPos.y + 42f, minY, Mathf.Min(230f, maxY));
                SetHealthGroupPosition(false, enemyCanvasPos);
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
                    btn.onClick.AddListener(() =>
                    {
                        InGameExitDialog dialog = InGameExitDialog.EnsureInstance();
                        dialog.ShowDialog();
                    });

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

            // Gameplay HUD & Pause Menu
            BindButton("Btn_HUD_Pause", () => gm?.PauseGame(), ButtonActionType.PauseGame);
            BindButton("Btn_Resume", () => gm?.ResumeGame(), ButtonActionType.ResumeGame);
            BindButton("Btn_Save", () => gm?.OnPauseMenuSavePressed(), ButtonActionType.SaveGame);
            BindButton("Btn_PauseSettings", () => gm?.OnSettingsButtonPressed(), ButtonActionType.OpenSettings);
            BindButton("Btn_QuitToMenu", () => gm?.OnPauseMenuQuitToMainMenuPressed(), ButtonActionType.QuitToMainMenuFromPause);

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

            // In-Game Exit with Save/Quit options
            BindButton("Btn_HUD_Exit", () =>
            {
                InGameExitDialog dialog = InGameExitDialog.EnsureInstance();
                dialog.ShowDialog();
            }, optional: true);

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

            RectTransform stripRt = GetOrCreateSubElement(playerHealthPlateRect, "PlayerStatsStrip", new Vector2(0f, -58f), new Vector2(328f, 24f));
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
            if (scoreText != null) SyncTextWithShadow(scoreText, scoreTextShadow, $"Score: {data.score:N0}");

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

        private void HandleStateChanged(GameState state)
        {
            SetupAllButtonListeners();

            PlayerData data = gameManager != null ? gameManager.CurrentPlayerData : null;

            if (state == GameState.Gameplay)
            {
                StyleGameplayHUD();
                HookAssistSpellsController();
                UpdatePlayerStatsUI(data);
            }
            else if (state == GameState.Paused)
            {
                StylePausePanel();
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
                if (gameOverScoreText != null && data != null)
                {
                    gameOverScoreText.text = $"FINAL SCORE\n<size=28><b>{data.score:N0}</b></size>";
                }

                if (gameOverLevelText != null && data != null)
                {
                    int consolationXp = duelController != null ? duelController.LastConsolationXpAwarded : 0;
                    string xpLine = consolationXp > 0
                        ? $"\n<size=15>+{consolationXp} XP  ({data.xp}/{data.xpToNextLevel})</size>"
                        : $"\n<size=15>XP: {data.xp}/{data.xpToNextLevel}</size>";
                    gameOverLevelText.text = $"PROGRESS\n<size=24><b>Level {data.currentLevel}</b></size>{xpLine}";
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

            defeatModalCardRect = BuildUniformWoodenModalShell(
                panelGo,
                "DefeatModalCard",
                new Vector2(580f, 540f),
                "PRACTICE BREAK",
                "TitleText",
                out RectTransform titlePlaqueRt);

            Transform subTrans = FindChildRecursive(panelGo.transform, "SubtitleText");
            if (subTrans != null)
            {
                subTrans.SetParent(defeatModalCardRect, false);
                RectTransform rt = subTrans.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, 168f);
                rt.sizeDelta = new Vector2(510f, 44f);

                TextMeshProUGUI tmp = subTrans.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = "Great effort! Review your math steps and try again.";
                    tmp.fontSize = 19f;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.raycastTarget = false;
                    SettingsUIThemeBuilder.ApplyReadableFontStyle(tmp, Color.white, 0f);
                }
            }

            // Recessed stats tray (#23140B wood slot)
            RectTransform statsTray = GetOrCreateSubElement(defeatModalCardRect, "BattleReportTray", new Vector2(0f, 76f), new Vector2(500f, 114f));
            Image trayImg = statsTray.GetComponent<Image>() ?? statsTray.gameObject.AddComponent<Image>();
            trayImg.sprite = SettingsUIThemeBuilder.WoodenBarTroughSprite;
            trayImg.type = Image.Type.Sliced;
            trayImg.color = Color.white;
            trayImg.raycastTarget = false;

            if (gameOverScoreText != null)
            {
                gameOverScoreText.transform.SetParent(statsTray, false);
                gameOverScoreText.rectTransform.anchoredPosition = new Vector2(-120f, 0f);
                gameOverScoreText.rectTransform.sizeDelta = new Vector2(220f, 88f);
                gameOverScoreText.fontSize = 20f;
                gameOverScoreText.fontStyle = FontStyles.Bold;
                gameOverScoreText.alignment = TextAlignmentOptions.Center;
                gameOverScoreText.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(gameOverScoreText, Color.white, 0f);
            }

            if (gameOverLevelText != null)
            {
                gameOverLevelText.transform.SetParent(statsTray, false);
                gameOverLevelText.rectTransform.anchoredPosition = new Vector2(120f, 0f);
                gameOverLevelText.rectTransform.sizeDelta = new Vector2(220f, 88f);
                gameOverLevelText.fontSize = 20f;
                gameOverLevelText.fontStyle = FontStyles.Bold;
                gameOverLevelText.alignment = TextAlignmentOptions.Center;
                gameOverLevelText.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(gameOverLevelText, Color.white, 0f);
            }

            // Wooden tip strip
            RectTransform tipBox = GetOrCreateSubElement(defeatModalCardRect, "EncouragementTipBox", new Vector2(0f, -12f), new Vector2(500f, 40f));
            Image tipImg = tipBox.GetComponent<Image>() ?? tipBox.gameObject.AddComponent<Image>();
            tipImg.sprite = SettingsUIThemeBuilder.PlankCardSprite;
            tipImg.type = Image.Type.Sliced;
            tipImg.color = Color.white;
            tipImg.raycastTarget = false;

            Transform tipTextTrans = tipBox.Find("TipText");
            TextMeshProUGUI tipTmp = tipTextTrans != null ? tipTextTrans.GetComponent<TextMeshProUGUI>() : null;
            if (tipTmp == null)
            {
                GameObject tipGo = new GameObject("TipText", typeof(RectTransform));
                tipGo.transform.SetParent(tipBox, false);
                RectTransform tRt = tipGo.GetComponent<RectTransform>();
                tRt.anchorMin = Vector2.zero;
                tRt.anchorMax = Vector2.one;
                tRt.offsetMin = new Vector2(12f, 0f);
                tRt.offsetMax = new Vector2(-12f, 0f);
                tipTmp = tipGo.AddComponent<TextMeshProUGUI>();
            }
            tipTmp.text = "Tip: Accuracy beats speed — take your time!";
            tipTmp.fontSize = 17f;
            tipTmp.fontStyle = FontStyles.Bold;
            tipTmp.alignment = TextAlignmentOptions.Center;
            tipTmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(tipTmp, Color.white, 0f);

            Button retryBtn = FindButtonRecursively("Btn_Retry");
            if (retryBtn != null)
            {
                retryBtn.transform.SetParent(defeatModalCardRect, false);
                RectTransform rRt = retryBtn.GetComponent<RectTransform>();
                rRt.anchoredPosition = new Vector2(0f, -86f);
                rRt.sizeDelta = new Vector2(390f, 62f);
                StyleActionPlankButton(retryBtn, SettingsUIThemeBuilder.WoodResumePlankSprite, SettingsUIThemeBuilder.SettingIconType.Refresh, "TRY AGAIN", Color.white, 24f, 1.02f, 0.95f);
            }

            Button menuBtn = FindButtonRecursively("Btn_GameOverMenu");
            if (menuBtn != null)
            {
                menuBtn.transform.SetParent(defeatModalCardRect, false);
                RectTransform mRt = menuBtn.GetComponent<RectTransform>();
                mRt.anchoredPosition = new Vector2(0f, -162f);
                mRt.sizeDelta = new Vector2(360f, 58f);
                StyleActionPlankButton(menuBtn, SettingsUIThemeBuilder.RivetedWoodPlankSprite, SettingsUIThemeBuilder.SettingIconType.BackArrow, "MAIN MENU", Color.white, 22f, 1.02f, 0.95f);
            }

            if (titlePlaqueRt != null) titlePlaqueRt.SetAsLastSibling();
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
            Transform gameplayPanel = playerHealthSlider != null ? playerHealthSlider.transform.parent : null;
            if (gameplayPanel == null)
            {
                GameObject gpGo = FindScenePanel("Gameplay_Panel");
                if (gpGo != null) gameplayPanel = gpGo.transform;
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

            // 2. Top-Center Score Plaque (+ Streak Ribbon underneath)
            topCenterScorePlaqueRect = GetOrCreateTopHudPlaque(
                gameplayPanel,
                "TopCenterScorePlaque",
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -18f),
                new Vector2(292f, 56f));

            StyleTopBadgeLabel(
                scoreText,
                topCenterScorePlaqueRect,
                Vector2.zero,
                new Vector2(252f, 40f),
                Color.white,
                26f,
                ref scoreTextShadow);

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
            FitModalCard(pauseModalCardRect, new Vector2(510f, 520f), 26f);
            FitModalCard(victoryModalCardRect, new Vector2(580f, 540f), 26f);
            FitModalCard(defeatModalCardRect, new Vector2(580f, 540f), 26f);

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
