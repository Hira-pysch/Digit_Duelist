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

        private Color defaultButtonColor = new Color(0.18f, 0.25f, 0.38f, 1f);
        private Color correctButtonColor = new Color(0.15f, 0.65f, 0.25f, 1f);
        private Color wrongButtonColor = new Color(0.75f, 0.2f, 0.2f, 1f);
        private Coroutine questionPopCoroutine;

        private RectTransform playerNameRect;
        private RectTransform playerHealthPlateRect;
        private RectTransform enemyHealthPlateRect;
        private Image brightnessOverlayImage;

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
                questionText.fontSize = 44f * multiplier;
            }

            if (choiceButtonTexts != null)
            {
                foreach (var txt in choiceButtonTexts)
                {
                    if (txt != null) txt.fontSize = 28f * multiplier;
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
            }

            if (gameManager != null)
            {
                gameManager.OnStateChanged += HandleStateChanged;
                gameManager.OnNotificationMessage += ShowNotification;
            }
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
            }

            if (gameManager != null)
            {
                gameManager.OnStateChanged -= HandleStateChanged;
                gameManager.OnNotificationMessage -= ShowNotification;
            }
        }

        private void Start()
        {
            if (notificationContainer != null) notificationContainer.SetActive(false);
            AlignHealthBarsWithCharacters();
            SetupAllButtonListeners();
        }

        private void LateUpdate()
        {
            AlignHealthBarsWithCharacters();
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

            // Locate the Player (Knight) name label in Gameplay_Panel
            if (playerNameRect == null)
            {
                TextMeshProUGUI[] labels = hudParent.GetComponentsInChildren<TextMeshProUGUI>(true);
                foreach (TextMeshProUGUI lbl in labels)
                {
                    if (lbl != null && lbl != playerHealthText && lbl != enemyHealthText && lbl != enemyNameText &&
                        lbl.text != null && lbl.text.IndexOf("Player", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        playerNameRect = lbl.GetComponent<RectTransform>();
                        lbl.color = new Color(0.75f, 0.92f, 1f, 1f);
                        lbl.fontStyle = FontStyles.Bold;
                        break;
                    }
                }
            }

            if (enemyNameText != null)
            {
                enemyNameText.color = new Color(1f, 0.80f, 0.80f, 1f);
                enemyNameText.fontStyle = FontStyles.Bold;
            }

            if (playerHealthText != null)
            {
                playerHealthText.color = Color.white;
                playerHealthText.fontStyle = FontStyles.Bold;
            }

            if (enemyHealthText != null)
            {
                enemyHealthText.color = Color.white;
                enemyHealthText.fontStyle = FontStyles.Bold;
            }

            playerHealthPlateRect = GetOrCreateHealthPlate(hudParent, "PlayerHUDPlate", new Vector2(-620f, 95f), playerHealthSlider != null ? playerHealthSlider.transform : null);
            enemyHealthPlateRect = GetOrCreateHealthPlate(hudParent, "EnemyHUDPlate", new Vector2(620f, 95f), enemyHealthSlider != null ? enemyHealthSlider.transform : null);

            SetHealthGroupPosition(true, new Vector2(-620f, 95f));
            SetHealthGroupPosition(false, new Vector2(620f, 95f));
        }

        private RectTransform GetOrCreateHealthPlate(Transform parent, string plateName, Vector2 anchoredPos, Transform sliderTransform)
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
            rt.sizeDelta = new Vector2(336f, 102f);

            Image img = plateGo.GetComponent<Image>();
            if (img == null) img = plateGo.AddComponent<Image>();
            img.color = new Color(0.06f, 0.09f, 0.15f, 0.84f);
            img.raycastTarget = false;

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
            if (isPlayerGroup)
            {
                if (playerHealthPlateRect != null) playerHealthPlateRect.anchoredPosition = centerPos;
                if (playerHealthText != null) playerHealthText.rectTransform.anchoredPosition = new Vector2(centerPos.x, centerPos.y + 31f);
                if (playerHealthSlider != null)
                {
                    RectTransform sRt = playerHealthSlider.GetComponent<RectTransform>();
                    if (sRt != null)
                    {
                        sRt.anchoredPosition = new Vector2(centerPos.x, centerPos.y - 1f);
                        sRt.sizeDelta = new Vector2(300f, 26f);
                    }
                }
                if (playerNameRect != null) playerNameRect.anchoredPosition = new Vector2(centerPos.x, centerPos.y - 33f);
            }
            else
            {
                if (enemyHealthPlateRect != null) enemyHealthPlateRect.anchoredPosition = centerPos;
                if (enemyHealthText != null) enemyHealthText.rectTransform.anchoredPosition = new Vector2(centerPos.x, centerPos.y + 31f);
                if (enemyHealthSlider != null)
                {
                    RectTransform sRt = enemyHealthSlider.GetComponent<RectTransform>();
                    if (sRt != null)
                    {
                        sRt.anchoredPosition = new Vector2(centerPos.x, centerPos.y - 1f);
                        sRt.sizeDelta = new Vector2(300f, 26f);
                    }
                }
                if (enemyNameText != null) enemyNameText.rectTransform.anchoredPosition = new Vector2(centerPos.x, centerPos.y - 33f);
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

            Vector2 playerScreen = RectTransformUtility.WorldToScreenPoint(cam, playerHeadWorld);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRect, playerScreen, uiCam, out Vector2 playerCanvasPos))
            {
                playerCanvasPos.x = Mathf.Clamp(playerCanvasPos.x, -740f, -450f);
                playerCanvasPos.y = Mathf.Clamp(playerCanvasPos.y + 42f, 55f, 210f);
                SetHealthGroupPosition(true, playerCanvasPos);
            }

            Vector2 enemyScreen = RectTransformUtility.WorldToScreenPoint(cam, enemyHeadWorld);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(panelRect, enemyScreen, uiCam, out Vector2 enemyCanvasPos))
            {
                enemyCanvasPos.x = Mathf.Clamp(enemyCanvasPos.x, 450f, 740f);
                enemyCanvasPos.y = Mathf.Clamp(enemyCanvasPos.y + 42f, 55f, 210f);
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
            // Find choice buttons if unassigned
            for (int i = 0; i < 4; i++)
            {
                if (choiceButtons[i] == null)
                {
                    GameObject btnGo = GameObject.Find($"Btn_Choice_{i}");
                    if (btnGo != null)
                    {
                        choiceButtons[i] = btnGo.GetComponent<Button>();
                        choiceButtonTexts[i] = btnGo.GetComponentInChildren<TextMeshProUGUI>();
                        choiceButtonBackgrounds[i] = btnGo.GetComponent<Image>();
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
            GameObject exitBtnGo = GameObject.Find("Btn_HUD_Exit");
            if (exitBtnGo == null)
            {
                GameObject pauseBtnGo = GameObject.Find("Btn_HUD_Pause");
                Transform parent = pauseBtnGo != null ? pauseBtnGo.transform.parent : null;
                if (parent == null)
                {
                    GameObject gameplayPanel = GameObject.Find("Gameplay_Panel");
                    if (gameplayPanel != null) parent = gameplayPanel.transform;
                }

                if (parent != null)
                {
                    exitBtnGo = new GameObject("Btn_HUD_Exit", typeof(RectTransform));
                    exitBtnGo.transform.SetParent(parent, false);

                    RectTransform rt = exitBtnGo.GetComponent<RectTransform>();
                    rt.anchoredPosition = new Vector2(620, 480);
                    rt.sizeDelta = new Vector2(160, 50);

                    Image img = exitBtnGo.AddComponent<Image>();
                    img.color = new Color(0.72f, 0.22f, 0.22f);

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
                    lblRt.sizeDelta = Vector2.zero;

                    TextMeshProUGUI tmp = lbl.AddComponent<TextMeshProUGUI>();
                    tmp.text = "🚪 EXIT";
                    tmp.fontSize = 22;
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

            // Settings
            BindButton("Btn_SettingsBack", () => gm?.CloseSettings(), ButtonActionType.CloseSettings);

            // Level Complete & Game Over
            BindButton("Btn_NextLevel", () => gm?.OnProceedNextLevelPressed(), ButtonActionType.ProceedNextLevel);
            BindButton("Btn_PostMenu", () => gm?.OnPostLevelReturnToMenuPressed(), ButtonActionType.PostLevelToMainMenu);
            BindButton("Btn_Retry", () => gm?.OnRetryLevelPressed(), ButtonActionType.RetryLevel);
            BindButton("Btn_GameOverMenu", () => gm?.OnGameOverReturnToMenuPressed(), ButtonActionType.GameOverToMainMenu);

            // Kid-Friendly Spells & Mode Toggles
            BindButton("Btn_ZenToggle", () => GameModeManager.Instance?.ToggleZenMode(), ButtonActionType.ToggleZenMode);
            BindButton("Btn_Spell_Freeze", () => AssistSpellsController.Instance?.CastFreezeTime(), ButtonActionType.CastFreeze);
            BindButton("Btn_Spell_5050", () => AssistSpellsController.Instance?.CastCrystalBall(), ButtonActionType.CastCrystalBall);
            BindButton("Btn_Spell_Shield", () => AssistSpellsController.Instance?.CastBubbleShield(), ButtonActionType.CastBubbleShield);

            BindButton("Btn_Preset_Novice", () => GameModeManager.Instance?.SetDifficultyPreset(AgeDifficultyPreset.Novice), ButtonActionType.SetPresetNovice);
            BindButton("Btn_Preset_Adventurer", () => GameModeManager.Instance?.SetDifficultyPreset(AgeDifficultyPreset.Adventurer), ButtonActionType.SetPresetAdventurer);
            BindButton("Btn_Preset_Master", () => GameModeManager.Instance?.SetDifficultyPreset(AgeDifficultyPreset.Master), ButtonActionType.SetPresetMaster);

            // In-Game Exit with Save/Quit options
            BindButton("Btn_HUD_Exit", () =>
            {
                InGameExitDialog dialog = InGameExitDialog.EnsureInstance();
                dialog.ShowDialog();
            });
        }

        private void BindButton(string buttonName, UnityEngine.Events.UnityAction action, ButtonActionType? actionType = null)
        {
            Button btn = FindButtonRecursively(buttonName);
            if (btn != null)
            {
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

                // Synchronize DigitDuelistButtonAction as a secondary self-healing hook
                if (actionType.HasValue)
                {
                    DigitDuelistButtonAction dba = btn.GetComponent<DigitDuelistButtonAction>() ?? btn.gameObject.AddComponent<DigitDuelistButtonAction>();
                    dba.ActionType = actionType.Value;
                }

                Debug.Log($"[UIManager] Successfully bound click listener to '{buttonName}'.");
            }
            else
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
                questionText.text = question.questionText;
                TriggerQuestionPop();
            }

            // Reset button states and update choice texts
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                if (choiceButtons[i] != null)
                {
                    choiceButtons[i].interactable = true;
                    choiceButtons[i].transform.localScale = Vector3.one;
                }

                if (choiceButtonBackgrounds != null && i < choiceButtonBackgrounds.Length && choiceButtonBackgrounds[i] != null)
                {
                    choiceButtonBackgrounds[i].color = defaultButtonColor;
                }

                if (choiceButtonTexts != null && i < choiceButtonTexts.Length && choiceButtonTexts[i] != null)
                {
                    if (question.choices != null && i < question.choices.Length)
                    {
                        choiceButtonTexts[i].text = question.choices[i].ToString();
                        choiceButtonTexts[i].raycastTarget = false;
                    }
                }
            }

            PlayerData data = gameManager != null ? gameManager.CurrentPlayerData : null;
            if (data != null)
            {
                if (levelBadgeText != null) levelBadgeText.text = $"Level {data.currentLevel}";
                if (modeBadgeText != null) modeBadgeText.text = $"Mode: {data.chosenMode}";
                if (scoreText != null) scoreText.text = $"Score: {data.score:N0}";
            }

            if (enemyNameText != null && duelController != null)
            {
                enemyNameText.text = duelController.CurrentEnemyName;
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
            Vector3 baseScale = Vector3.one;
            float duration = 0.26f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                float s = 1f + Mathf.Sin(progress * Mathf.PI) * 0.18f;
                t.localScale = baseScale * s;
                yield return null;
            }

            t.localScale = baseScale;
            questionPopCoroutine = null;
        }

        private void HandleAnswerFeedback(bool isCorrect, int correctAnswer)
        {
            // Highlight buttons with spring bounce and shake animations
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
                            choiceButtonBackgrounds[i].color = correctButtonColor;
                        }
                        if (rt != null) StartCoroutine(ButtonBounceRoutine(rt));
                    }
                    else if (!isCorrect && choiceButtonBackgrounds != null && i < choiceButtonBackgrounds.Length && choiceButtonBackgrounds[i] != null)
                    {
                        choiceButtonBackgrounds[i].color = wrongButtonColor;
                        if (rt != null) StartCoroutine(ButtonShakeRoutine(rt));
                    }
                }
            }
        }

        private IEnumerator ButtonBounceRoutine(RectTransform rt)
        {
            if (rt == null) yield break;
            Vector3 baseScale = Vector3.one;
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
                playerHealthText.text = $"{current} / {max}";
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
                enemyHealthText.text = $"{current} / {max}";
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
                streakText.text = streak > 1 ? $"🔥 Streak: x{streak}" : "";
            }
        }

        private void HandleStateChanged(GameState state)
        {
            SetupAllButtonListeners();

            PlayerData data = gameManager != null ? gameManager.CurrentPlayerData : null;

            if (state == GameState.LevelComplete)
            {
                if (postLevelTitleText != null)
                {
                    postLevelTitleText.text = $"🌟 LEVEL {((data != null) ? data.currentLevel - 1 : 1)} COMPLETE! 🌟";
                }

                if (postLevelStatsText != null && data != null)
                {
                    postLevelStatsText.text = $"🏆 Score: <color=#FFD54F><b>{data.score:N0}</b></color>   |   ⚔️ Attack: <color=#4FC3F7><b>{data.attackPower}</b></color>\n💖 Health: <color=#81C784><b>{data.maxHealth}</b></color>   |   ⭐ XP to Next: <color=#BA68C8><b>{data.xp}/{data.xpToNextLevel}</b></color>";
                }
            }
            else if (state == GameState.GameOver)
            {
                if (gameOverScoreText != null && data != null)
                {
                    gameOverScoreText.text = $"🏆 FINAL SCORE\n<size=28><color=#FFD54F><b>{data.score:N0}</b></color></size>";
                }

                if (gameOverLevelText != null && data != null)
                {
                    gameOverLevelText.text = $"🛡️ PROGRESS\n<size=28><color=#4FC3F7><b>Level {data.currentLevel}</b></color></size>";
                }
            }
        }

        /// <summary>
        /// Transforms raw full-screen modal panels (GameOver_Panel, PostLevel_Panel, Settings_Panel,
        /// PauseMenu_Panel, Notification_Panel) into elegant, attractive RPG modal dialog cards with
        /// dark atmospheric scrims, glowing crest banners, stat report plates, and polished buttons.
        /// </summary>
        public void StyleAndPolishAllModalPanels()
        {
            StyleGameOverPanel();
            StylePostLevelPanel();
            StylePausePanel();
            StyleSettingsPanel();
            StyleNotificationToast();
        }

        private void StyleGameOverPanel()
        {
            GameObject panelGo = GameObject.Find("GameOver_Panel");
            if (panelGo == null && gameManager != null)
            {
                Transform t = transform.root.Find("DigitDuelist_Canvas/GameOver_Panel");
                if (t != null) panelGo = t.gameObject;
            }
            if (panelGo == null) return;

            // 1. Atmosphere Scrim (dimmed dark vignette behind the card so duel arena remains atmospheric)
            Image bg = panelGo.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = new Color(0.04f, 0.05f, 0.09f, 0.82f);
                bg.raycastTarget = true;
            }

            // 2. Center Modal Dialog Card Frame
            RectTransform cardRt = GetOrCreateModalCard(panelGo.transform, "DefeatModalCard", new Vector2(620f, 520f),
                new Color(0.78f, 0.26f, 0.26f, 0.92f), // Ruby border
                new Color(0.10f, 0.13f, 0.20f, 0.98f)); // Dark slate body

            // 3. Header Banner / Ribbon
            RectTransform bannerRt = GetOrCreateSubElement(cardRt, "HeaderRibbon", new Vector2(0f, 205f), new Vector2(540f, 70f));
            Image bannerImg = bannerRt.GetComponent<Image>() ?? bannerRt.gameObject.AddComponent<Image>();
            bannerImg.color = new Color(0.72f, 0.18f, 0.22f, 1f);
            bannerImg.raycastTarget = false;

            // 4. Reparent or format TitleText ("PRACTICE BREAK")
            Transform titleTrans = panelGo.transform.Find("TitleText") ?? cardRt.Find("TitleText");
            if (titleTrans != null)
            {
                titleTrans.SetParent(cardRt, false);
                RectTransform rt = titleTrans.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, 205f);
                rt.sizeDelta = new Vector2(520f, 60f);

                TextMeshProUGUI tmp = titleTrans.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = "⚔️ PRACTICE BREAK ⚔️";
                    tmp.fontSize = 32;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = Color.white;
                    tmp.raycastTarget = false;
                }
            }

            // 5. Subtitle / Encouragement
            Transform subTrans = panelGo.transform.Find("SubtitleText") ?? cardRt.Find("SubtitleText");
            if (subTrans != null)
            {
                subTrans.SetParent(cardRt, false);
                RectTransform rt = subTrans.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, 142f);
                rt.sizeDelta = new Vector2(520f, 40f);

                TextMeshProUGUI tmp = subTrans.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = "Great effort! Review your strategy and try again.";
                    tmp.fontSize = 17;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = new Color(0.85f, 0.90f, 0.98f, 0.88f);
                    tmp.raycastTarget = false;
                }
            }

            // 6. Stats Container (Battle Report Tray)
            RectTransform statsTray = GetOrCreateSubElement(cardRt, "BattleReportTray", new Vector2(0f, 48f), new Vector2(520f, 112f));
            Image trayImg = statsTray.GetComponent<Image>() ?? statsTray.gameObject.AddComponent<Image>();
            trayImg.color = new Color(0.06f, 0.08f, 0.13f, 0.92f);
            trayImg.raycastTarget = false;

            if (gameOverScoreText != null)
            {
                gameOverScoreText.transform.SetParent(statsTray, false);
                gameOverScoreText.rectTransform.anchoredPosition = new Vector2(-130f, 0f);
                gameOverScoreText.rectTransform.sizeDelta = new Vector2(230f, 85f);
                gameOverScoreText.fontSize = 20;
                gameOverScoreText.alignment = TextAlignmentOptions.Center;
                gameOverScoreText.raycastTarget = false;
            }

            if (gameOverLevelText != null)
            {
                gameOverLevelText.transform.SetParent(statsTray, false);
                gameOverLevelText.rectTransform.anchoredPosition = new Vector2(130f, 0f);
                gameOverLevelText.rectTransform.sizeDelta = new Vector2(230f, 85f);
                gameOverLevelText.fontSize = 20;
                gameOverLevelText.alignment = TextAlignmentOptions.Center;
                gameOverLevelText.raycastTarget = false;
            }

            // 7. Educational Encouragement Tip Pill
            RectTransform tipBox = GetOrCreateSubElement(cardRt, "EncouragementTipBox", new Vector2(0f, -32f), new Vector2(500f, 36f));
            Image tipImg = tipBox.GetComponent<Image>() ?? tipBox.gameObject.AddComponent<Image>();
            tipImg.color = new Color(0.12f, 0.16f, 0.25f, 0.80f);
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
                tRt.sizeDelta = Vector2.zero;
                tipTmp = tipGo.AddComponent<TextMeshProUGUI>();
            }
            tipTmp.text = "💡 Tip: Accuracy beats speed—take your time to calculate!";
            tipTmp.fontSize = 15;
            tipTmp.alignment = TextAlignmentOptions.Center;
            tipTmp.color = new Color(1f, 0.86f, 0.48f, 0.95f);
            tipTmp.raycastTarget = false;

            // 8. Buttons
            Transform retryTrans = panelGo.transform.Find("Btn_Retry") ?? cardRt.Find("Btn_Retry");
            if (retryTrans != null)
            {
                retryTrans.SetParent(cardRt, false);
                RectTransform rRt = retryTrans.GetComponent<RectTransform>();
                rRt.anchoredPosition = new Vector2(0f, -108f);
                rRt.sizeDelta = new Vector2(380f, 56f);

                Image rImg = retryTrans.GetComponent<Image>();
                Button rBtn = retryTrans.GetComponent<Button>();
                if (rImg != null && rBtn != null)
                {
                    rImg.color = new Color(0.92f, 0.55f, 0.12f, 1f); // Warm energetic amber-gold
                    ColorBlock cb = rBtn.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
                    cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                    rBtn.colors = cb;
                }

                TextMeshProUGUI rLbl = retryTrans.GetComponentInChildren<TextMeshProUGUI>();
                if (rLbl != null)
                {
                    rLbl.text = "🔄 TRY AGAIN";
                    rLbl.fontSize = 24;
                    rLbl.fontStyle = FontStyles.Bold;
                    rLbl.color = Color.white;
                    rLbl.raycastTarget = false;
                }
            }

            Transform menuTrans = panelGo.transform.Find("Btn_GameOverMenu") ?? cardRt.Find("Btn_GameOverMenu");
            if (menuTrans != null)
            {
                menuTrans.SetParent(cardRt, false);
                RectTransform mRt = menuTrans.GetComponent<RectTransform>();
                mRt.anchoredPosition = new Vector2(0f, -180f);
                mRt.sizeDelta = new Vector2(320f, 48f);

                Image mImg = menuTrans.GetComponent<Image>();
                Button mBtn = menuTrans.GetComponent<Button>();
                if (mImg != null && mBtn != null)
                {
                    mImg.color = new Color(0.24f, 0.30f, 0.42f, 1f); // Sleek slate navy
                    ColorBlock cb = mBtn.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
                    cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                    mBtn.colors = cb;
                }

                TextMeshProUGUI mLbl = menuTrans.GetComponentInChildren<TextMeshProUGUI>();
                if (mLbl != null)
                {
                    mLbl.text = "🏠 MAIN MENU";
                    mLbl.fontSize = 20;
                    mLbl.fontStyle = FontStyles.Bold;
                    mLbl.color = Color.white;
                    mLbl.raycastTarget = false;
                }
            }
        }

        private void StylePostLevelPanel()
        {
            GameObject panelGo = GameObject.Find("PostLevel_Panel");
            if (panelGo == null && gameManager != null)
            {
                Transform t = transform.root.Find("DigitDuelist_Canvas/PostLevel_Panel");
                if (t != null) panelGo = t.gameObject;
            }
            if (panelGo == null) return;

            Image bg = panelGo.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = new Color(0.04f, 0.05f, 0.09f, 0.82f);
                bg.raycastTarget = true;
            }

            RectTransform cardRt = GetOrCreateModalCard(panelGo.transform, "VictoryModalCard", new Vector2(620f, 520f),
                new Color(0.25f, 0.75f, 0.42f, 0.92f), // Emerald border
                new Color(0.09f, 0.13f, 0.18f, 0.98f)); // Slate body

            RectTransform bannerRt = GetOrCreateSubElement(cardRt, "HeaderRibbon", new Vector2(0f, 205f), new Vector2(540f, 70f));
            Image bannerImg = bannerRt.GetComponent<Image>() ?? bannerRt.gameObject.AddComponent<Image>();
            bannerImg.color = new Color(0.14f, 0.58f, 0.28f, 1f); // Vibrant emerald
            bannerImg.raycastTarget = false;

            if (postLevelTitleText != null)
            {
                postLevelTitleText.transform.SetParent(cardRt, false);
                postLevelTitleText.rectTransform.anchoredPosition = new Vector2(0f, 205f);
                postLevelTitleText.rectTransform.sizeDelta = new Vector2(520f, 60f);
                postLevelTitleText.text = "🌟 VICTORY ACHIEVED! 🌟";
                postLevelTitleText.fontSize = 32;
                postLevelTitleText.fontStyle = FontStyles.Bold;
                postLevelTitleText.alignment = TextAlignmentOptions.Center;
                postLevelTitleText.color = Color.white;
                postLevelTitleText.raycastTarget = false;
            }

            Transform subTrans = panelGo.transform.Find("SubtitleText") ?? cardRt.Find("SubtitleText");
            if (subTrans != null)
            {
                subTrans.SetParent(cardRt, false);
                RectTransform rt = subTrans.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, 142f);
                rt.sizeDelta = new Vector2(520f, 40f);
                TextMeshProUGUI tmp = subTrans.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = "Brilliant mathematical calculation, Brave Knight!";
                    tmp.fontSize = 17;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = new Color(0.85f, 0.95f, 0.90f, 0.88f);
                    tmp.raycastTarget = false;
                }
            }

            RectTransform statsTray = GetOrCreateSubElement(cardRt, "RewardsTray", new Vector2(0f, 48f), new Vector2(520f, 112f));
            Image trayImg = statsTray.GetComponent<Image>() ?? statsTray.gameObject.AddComponent<Image>();
            trayImg.color = new Color(0.06f, 0.08f, 0.13f, 0.92f);
            trayImg.raycastTarget = false;

            if (postLevelStatsText != null)
            {
                postLevelStatsText.transform.SetParent(statsTray, false);
                postLevelStatsText.rectTransform.anchoredPosition = Vector2.zero;
                postLevelStatsText.rectTransform.sizeDelta = new Vector2(500f, 95f);
                postLevelStatsText.fontSize = 17;
                postLevelStatsText.alignment = TextAlignmentOptions.Center;
                postLevelStatsText.color = Color.white;
                postLevelStatsText.raycastTarget = false;
            }

            Transform nextTrans = panelGo.transform.Find("Btn_NextLevel") ?? cardRt.Find("Btn_NextLevel");
            if (nextTrans != null)
            {
                nextTrans.SetParent(cardRt, false);
                RectTransform nRt = nextTrans.GetComponent<RectTransform>();
                nRt.anchoredPosition = new Vector2(0f, -108f);
                nRt.sizeDelta = new Vector2(380f, 56f);

                Image nImg = nextTrans.GetComponent<Image>();
                Button nBtn = nextTrans.GetComponent<Button>();
                if (nImg != null && nBtn != null)
                {
                    nImg.color = new Color(0.16f, 0.68f, 0.32f, 1f); // Vibrant emerald green
                    ColorBlock cb = nBtn.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
                    cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                    nBtn.colors = cb;
                }

                TextMeshProUGUI nLbl = nextTrans.GetComponentInChildren<TextMeshProUGUI>();
                if (nLbl != null)
                {
                    nLbl.text = "PROCEED TO NEXT LEVEL ➔";
                    nLbl.fontSize = 22;
                    nLbl.fontStyle = FontStyles.Bold;
                    nLbl.color = Color.white;
                    nLbl.raycastTarget = false;
                }
            }

            Transform postMenuTrans = panelGo.transform.Find("Btn_PostMenu") ?? cardRt.Find("Btn_PostMenu");
            if (postMenuTrans != null)
            {
                postMenuTrans.SetParent(cardRt, false);
                RectTransform mRt = postMenuTrans.GetComponent<RectTransform>();
                mRt.anchoredPosition = new Vector2(0f, -180f);
                mRt.sizeDelta = new Vector2(320f, 48f);

                Image mImg = postMenuTrans.GetComponent<Image>();
                Button mBtn = postMenuTrans.GetComponent<Button>();
                if (mImg != null && mBtn != null)
                {
                    mImg.color = new Color(0.24f, 0.30f, 0.42f, 1f);
                    ColorBlock cb = mBtn.colors;
                    cb.normalColor = Color.white;
                    cb.highlightedColor = new Color(1.2f, 1.2f, 1.2f, 1f);
                    cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                    mBtn.colors = cb;
                }

                TextMeshProUGUI mLbl = postMenuTrans.GetComponentInChildren<TextMeshProUGUI>();
                if (mLbl != null)
                {
                    mLbl.text = "🏠 MAIN MENU";
                    mLbl.fontSize = 20;
                    mLbl.fontStyle = FontStyles.Bold;
                    mLbl.color = Color.white;
                    mLbl.raycastTarget = false;
                }
            }
        }

        private void StylePausePanel()
        {
            GameObject panelGo = GameObject.Find("PauseMenu_Panel");
            if (panelGo == null && gameManager != null)
            {
                Transform t = transform.root.Find("DigitDuelist_Canvas/PauseMenu_Panel");
                if (t != null) panelGo = t.gameObject;
            }
            if (panelGo == null) return;

            Image bg = panelGo.GetComponent<Image>();
            if (bg != null)
            {
                bg.color = new Color(0.04f, 0.05f, 0.09f, 0.82f);
                bg.raycastTarget = true;
            }

            RectTransform cardRt = GetOrCreateModalCard(panelGo.transform, "PauseModalCard", new Vector2(560f, 460f),
                new Color(0.35f, 0.45f, 0.65f, 0.90f),
                new Color(0.09f, 0.12f, 0.18f, 0.98f));

            RectTransform bannerRt = GetOrCreateSubElement(cardRt, "HeaderRibbon", new Vector2(0f, 175f), new Vector2(480f, 65f));
            Image bannerImg = bannerRt.GetComponent<Image>() ?? bannerRt.gameObject.AddComponent<Image>();
            bannerImg.color = new Color(0.20f, 0.28f, 0.42f, 1f);
            bannerImg.raycastTarget = false;

            Transform titleTrans = panelGo.transform.Find("TitleText") ?? cardRt.Find("TitleText");
            if (titleTrans != null)
            {
                titleTrans.SetParent(cardRt, false);
                RectTransform rt = titleTrans.GetComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(0f, 175f);
                rt.sizeDelta = new Vector2(460f, 55f);

                TextMeshProUGUI tmp = titleTrans.GetComponent<TextMeshProUGUI>();
                if (tmp != null)
                {
                    tmp.text = "⏸ GAME PAUSED";
                    tmp.fontSize = 30;
                    tmp.fontStyle = FontStyles.Bold;
                    tmp.alignment = TextAlignmentOptions.Center;
                    tmp.color = Color.white;
                    tmp.raycastTarget = false;
                }
            }
        }

        private void StyleSettingsPanel()
        {
            GameObject panelGo = null;
            if (gameManager != null && gameManager.SettingsPanel != null)
            {
                panelGo = gameManager.SettingsPanel;
            }
            if (panelGo == null)
            {
                panelGo = GameObject.Find("Settings_Panel");
            }
            if (panelGo == null)
            {
                Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                foreach (var c in canvases)
                {
                    Transform t = c.transform.Find("Settings_Panel");
                    if (t != null) { panelGo = t.gameObject; break; }
                }
            }
            if (panelGo == null) return;

            SettingsMenuUI.EnsureInstance(panelGo);
        }

        private void StyleNotificationToast()
        {
            if (notificationContainer == null)
            {
                GameObject nGo = GameObject.Find("Notification_Panel");
                if (nGo != null) notificationContainer = nGo;
            }

            if (notificationContainer != null)
            {
                RectTransform rt = notificationContainer.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(0.5f, 1f);
                    rt.anchorMax = new Vector2(0.5f, 1f);
                    rt.pivot = new Vector2(0.5f, 1f);
                    rt.anchoredPosition = new Vector2(0f, -28f);
                    rt.sizeDelta = new Vector2(380f, 48f);
                }

                Image img = notificationContainer.GetComponent<Image>();
                if (img != null)
                {
                    img.color = new Color(0.08f, 0.14f, 0.24f, 0.94f);
                    img.raycastTarget = false;
                }

                if (notificationText != null)
                {
                    notificationText.fontSize = 19;
                    notificationText.fontStyle = FontStyles.Bold;
                    notificationText.alignment = TextAlignmentOptions.Center;
                    notificationText.color = new Color(0.4f, 0.85f, 1f);
                    notificationText.raycastTarget = false;
                }

                notificationContainer.SetActive(false);
            }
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
                notificationText.text = message;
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
