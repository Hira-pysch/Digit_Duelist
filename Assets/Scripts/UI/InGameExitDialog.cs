using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


namespace DigitDuelist
{
    /// <summary>
    /// In-game Exit / Leave Duel modal dialog.
    /// Pauses combat and lets the player choose between:
    /// 1. Save and Quit to Main Menu
    /// 2. Quit to Main Menu without saving
    /// 3. Settings (opens reusable Settings modal while keeping battle paused)
    /// 4. Resume Duel
    /// Auto-constructs its UI dynamically at runtime if not present in the scene.
    /// </summary>
    public class InGameExitDialog : MonoBehaviour
    {
        public static InGameExitDialog Instance { get; private set; }

        [Header("Dialog Elements")]
        [SerializeField] private GameObject dialogRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform cardContainer;

        [Header("Buttons")]
        [SerializeField] private Button saveAndQuitButton;
        [SerializeField] private Button quitWithoutSavingButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button cancelButton;

        public event Action OnSettingsRequested;
        public event Action OnResumeRequested;

        public bool IsOpen => dialogRoot != null && dialogRoot.activeSelf;

        private static readonly Vector2 BaseBoxSize = new Vector2(540f, 516f);
        private Vector2 lastViewportSize;
        private float currentFitScale = 1f;
        private bool isAnimating;
        private bool isClosing;
        private Coroutine transitionCoroutine;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (dialogRoot == null) dialogRoot = gameObject;
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();
                if (canvasGroup == null) canvasGroup = dialogRoot.AddComponent<CanvasGroup>();
            }

            WireButtons();
            FitDialogToViewport();
            dialogRoot.SetActive(false);
        }

        private void Update()
        {
            if (dialogRoot == null || !dialogRoot.activeInHierarchy || isAnimating) return;
            RectTransform rootRt = dialogRoot.GetComponent<RectTransform>();
            if (rootRt != null && (rootRt.rect.size - lastViewportSize).sqrMagnitude > 1f)
            {
                FitDialogToViewport();
            }
        }

        private void FitDialogToViewport()
        {
            if (dialogRoot == null || cardContainer == null) return;
            RectTransform rootRt = dialogRoot.GetComponent<RectTransform>();
            if (rootRt == null || rootRt.rect.width <= 1f) return;

            lastViewportSize = rootRt.rect.size;
            currentFitScale = SettingsUIThemeBuilder.FitModalToViewport(cardContainer, rootRt, BaseBoxSize, 24f, 12f, 0.36f);

            // Keep LeaveDuelModal strictly centered at (0, 0) within the safe viewport
            SettingsUIThemeBuilder.GetCanvasSafePadding(rootRt, out float safeLeft, out float safeRight, out float safeTop, out float safeBottom);
            cardContainer.anchoredPosition = new Vector2((safeLeft - safeRight) * 0.5f, (safeBottom - safeTop) * 0.5f);
        }

        private void WireButtons()
        {
            if (saveAndQuitButton != null)
            {
                saveAndQuitButton.onClick.RemoveAllListeners();
                saveAndQuitButton.onClick.AddListener(OnSaveAndQuitClicked);
            }

            if (quitWithoutSavingButton != null)
            {
                quitWithoutSavingButton.onClick.RemoveAllListeners();
                quitWithoutSavingButton.onClick.AddListener(OnQuitWithoutSavingClicked);
            }

            if (settingsButton != null)
            {
                settingsButton.onClick.RemoveAllListeners();
                settingsButton.onClick.AddListener(OnSettingsClicked);
            }

            if (cancelButton != null)
            {
                cancelButton.onClick.RemoveAllListeners();
                cancelButton.onClick.AddListener(OnCancelClicked);
            }
        }

        /// <summary>
        /// Guarantees that an InGameExitDialog instance exists in the scene, generating one dynamically if needed.
        /// </summary>
        public static InGameExitDialog EnsureInstance()
        {
            if (Instance != null) return Instance;

            InGameExitDialog existing = FindAnyObjectByType<InGameExitDialog>();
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
                CanvasScaler cs = canvasGo.AddComponent<CanvasScaler>();
                cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                cs.referenceResolution = new Vector2(1920f, 1080f);
                cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                cs.matchWidthOrHeight = 0.5f;
                canvasGo.AddComponent<GraphicRaycaster>();
            }

            GameObject panelGo = new GameObject("InGameExit_Dialog", typeof(RectTransform));
            panelGo.transform.SetParent(canvas.transform, false);

            RectTransform rootRt = panelGo.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.sizeDelta = Vector2.zero;

            Image bg = panelGo.AddComponent<Image>();
            bg.color = SettingsUIThemeBuilder.PauseBackdropDimmer;
            bg.raycastTarget = true;

            CanvasGroup cg = panelGo.AddComponent<CanvasGroup>();

            // Root LeaveDuelModal Box (Unified Wooden Board Frame, centered at 0,0)
            GameObject boxGo = new GameObject("LeaveDuelModal", typeof(RectTransform));
            boxGo.transform.SetParent(panelGo.transform, false);
            RectTransform boxRt = boxGo.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 0.5f);
            boxRt.anchorMax = new Vector2(0.5f, 0.5f);
            boxRt.pivot = new Vector2(0.5f, 0.5f);
            boxRt.anchoredPosition = Vector2.zero;
            boxRt.sizeDelta = BaseBoxSize;

            GameObject shadowGo = new GameObject("ModalShadow", typeof(RectTransform));
            shadowGo.transform.SetParent(boxGo.transform, false);
            RectTransform shRt = shadowGo.GetComponent<RectTransform>();
            shRt.anchorMin = Vector2.zero;
            shRt.anchorMax = Vector2.one;
            shRt.offsetMin = new Vector2(-16f, -22f);
            shRt.offsetMax = new Vector2(16f, 10f);
            Image shImg = shadowGo.AddComponent<Image>();
            shImg.sprite = SettingsUIThemeBuilder.SoftShadowSprite;
            shImg.type = Image.Type.Sliced;
            shImg.color = new Color(1f, 1f, 1f, 0.72f);
            shImg.raycastTarget = false;

            Image boxBg = boxGo.AddComponent<Image>();
            boxBg.sprite = SettingsUIThemeBuilder.OuterFrameSprite;
            boxBg.type = Image.Type.Sliced;
            boxBg.color = Color.white;
            boxBg.raycastTarget = true;

            // Recessed espresso interior (#261409)
            GameObject innerGo = new GameObject("RecessedInterior", typeof(RectTransform));
            innerGo.transform.SetParent(boxGo.transform, false);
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
            CreateCornerRivet(boxGo.transform, "Rivet_TL", new Vector2(0f, 1f), new Vector2(22f, -22f));
            CreateCornerRivet(boxGo.transform, "Rivet_TR", new Vector2(1f, 1f), new Vector2(-22f, -22f));
            CreateCornerRivet(boxGo.transform, "Rivet_BL", new Vector2(0f, 0f), new Vector2(22f, 22f));
            CreateCornerRivet(boxGo.transform, "Rivet_BR", new Vector2(1f, 0f), new Vector2(-22f, 22f));

            // Recessed mossy-olive felt footer strip (bottom trim bar, spans y: -237 to -203)
            GameObject feltGo = new GameObject("FeltBottomAccent", typeof(RectTransform));
            feltGo.transform.SetParent(boxGo.transform, false);
            RectTransform feltRt = feltGo.GetComponent<RectTransform>();
            feltRt.anchorMin = new Vector2(0.5f, 0.5f);
            feltRt.anchorMax = new Vector2(0.5f, 0.5f);
            feltRt.pivot = new Vector2(0.5f, 0.5f);
            feltRt.anchoredPosition = new Vector2(0f, -220f);
            feltRt.sizeDelta = new Vector2(496f, 34f);
            Image feltImg = feltGo.AddComponent<Image>();
            feltImg.sprite = SettingsUIThemeBuilder.FeltFooterSprite;
            feltImg.type = Image.Type.Sliced;
            feltImg.color = Color.white;
            feltImg.raycastTarget = false;

            // Bolted Wooden Header Plaque ("LEAVE DUEL?", strictly centered at Pos X = 0)
            GameObject plaqueGo = new GameObject("HeaderPlaque", typeof(RectTransform));
            plaqueGo.transform.SetParent(boxGo.transform, false);
            RectTransform plaqueRt = plaqueGo.GetComponent<RectTransform>();
            plaqueRt.anchorMin = new Vector2(0.5f, 0.5f);
            plaqueRt.anchorMax = new Vector2(0.5f, 0.5f);
            plaqueRt.pivot = new Vector2(0.5f, 0.5f);
            plaqueRt.anchoredPosition = new Vector2(0f, 250f);
            plaqueRt.sizeDelta = new Vector2(340f, 64f);
            Image plaqueImg = plaqueGo.AddComponent<Image>();
            plaqueImg.sprite = SettingsUIThemeBuilder.HeaderPlaqueSprite;
            plaqueImg.type = Image.Type.Sliced;
            plaqueImg.color = Color.white;
            plaqueImg.raycastTarget = false;

            GameObject titleGo = new GameObject("TitleText", typeof(RectTransform));
            titleGo.transform.SetParent(plaqueGo.transform, false);
            RectTransform titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = Vector2.zero;
            titleRt.anchorMax = Vector2.one;
            titleRt.offsetMin = new Vector2(16f, 4f);
            titleRt.offsetMax = new Vector2(-16f, -4f);
            TextMeshProUGUI titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "LEAVE DUEL?";
            titleTmp.fontSize = 30f;
            titleTmp.alignment = TextAlignmentOptions.Center; // Center + Middle
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(titleTmp, Color.white, 0f);
            AddDropShadow(titleGo, new Vector2(0f, -2.5f));

            // Prompt Text (Center + Middle aligned, spans y: +146 to +200)
            GameObject subGo = new GameObject("SubtitleText", typeof(RectTransform));
            subGo.transform.SetParent(boxGo.transform, false);
            RectTransform subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0.5f);
            subRt.anchorMax = new Vector2(0.5f, 0.5f);
            subRt.pivot = new Vector2(0.5f, 0.5f);
            subRt.anchoredPosition = new Vector2(0f, 173f);
            subRt.sizeDelta = new Vector2(460f, 54f);
            TextMeshProUGUI subTmp = subGo.AddComponent<TextMeshProUGUI>();
            subTmp.text = "Would you like to save your progress before returning to the main menu?";
            subTmp.fontSize = 20.5f;
            subTmp.fontStyle = FontStyles.Bold;
            subTmp.alignment = TextAlignmentOptions.Center; // Center + Middle
            subTmp.textWrappingMode = TextWrappingModes.Normal;
            subTmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(subTmp, Color.white, 0f);
            AddDropShadow(subGo, new Vector2(0f, -2f));

            // Uniform ButtonContainer centered vertically between prompt text (+146) and bottom green trim (-203)
            GameObject buttonContainerGo = new GameObject("ButtonContainer", typeof(RectTransform));
            buttonContainerGo.transform.SetParent(boxGo.transform, false);
            RectTransform btnContainerRt = buttonContainerGo.GetComponent<RectTransform>();
            btnContainerRt.anchorMin = new Vector2(0.5f, 0.5f);
            btnContainerRt.anchorMax = new Vector2(0.5f, 0.5f);
            btnContainerRt.pivot = new Vector2(0.5f, 0.5f);
            btnContainerRt.anchoredPosition = new Vector2(0f, -28.5f);
            btnContainerRt.sizeDelta = new Vector2(420f, 310f);

            VerticalLayoutGroup vlg = buttonContainerGo.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.spacing = 14f;
            vlg.padding = new RectOffset(0, 0, 0, 0);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            const float uniformButtonHeight = 62f;

            // Button 1: Save & Quit
            GameObject btnSaveGo = CreateDialogButton(
                buttonContainerGo.transform,
                "Btn_Exit_SaveQuit",
                "SAVE & QUIT TO MENU",
                uniformButtonHeight,
                SettingsUIThemeBuilder.WoodFeltSavePlankSprite,
                SettingsUIThemeBuilder.SettingIconType.Scroll,
                Color.white);
            Button btnSave = btnSaveGo.GetComponent<Button>();

            // Button 2: Quit Without Saving
            GameObject btnQuitGo = CreateDialogButton(
                buttonContainerGo.transform,
                "Btn_Exit_QuitNoSave",
                "QUIT WITHOUT SAVING",
                uniformButtonHeight,
                SettingsUIThemeBuilder.WoodCrimsonPlankSprite,
                SettingsUIThemeBuilder.SettingIconType.ExitDoor,
                Color.white);
            Button btnQuit = btnQuitGo.GetComponent<Button>();

            // Button 3: Settings (wood/gold riveted plank with gear icon, directly above RESUME DUEL)
            GameObject btnSettingsGo = CreateDialogButton(
                buttonContainerGo.transform,
                "Btn_Exit_Settings",
                "SETTINGS",
                uniformButtonHeight,
                SettingsUIThemeBuilder.RivetedWoodPlankSprite,
                SettingsUIThemeBuilder.SettingIconType.Gear,
                Color.white);
            Button btnSettings = btnSettingsGo.GetComponent<Button>();

            // Button 4: Resume Duel (matches exact width & height of the other 3 buttons)
            GameObject btnCancelGo = CreateDialogButton(
                buttonContainerGo.transform,
                "Btn_Exit_Cancel",
                "RESUME DUEL",
                uniformButtonHeight,
                SettingsUIThemeBuilder.WoodResumePlankSprite,
                null,
                Color.white);
            Button btnCancel = btnCancelGo.GetComponent<Button>();

            // Keep header plaque above interior elements
            plaqueGo.transform.SetAsLastSibling();

            // Force immediate layout pass so VerticalLayoutGroup & HorizontalLayoutGroups resolve cleanly
            LayoutRebuilder.ForceRebuildLayoutImmediate(boxRt);

            InGameExitDialog dialog = panelGo.AddComponent<InGameExitDialog>();
            dialog.dialogRoot = panelGo;
            dialog.canvasGroup = cg;
            dialog.cardContainer = boxRt;
            dialog.saveAndQuitButton = btnSave;
            dialog.quitWithoutSavingButton = btnQuit;
            dialog.settingsButton = btnSettings;
            dialog.cancelButton = btnCancel;

            dialog.WireButtons();
            dialog.FitDialogToViewport();
            Instance = dialog;
            panelGo.SetActive(false);
            return dialog;
        }

        private static void CreateCornerRivet(Transform parent, string name, Vector2 anchor, Vector2 pos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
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

        private static GameObject CreateDialogButton(
            Transform parent,
            string name,
            string label,
            float preferredHeight,
            Sprite plankSprite,
            SettingsUIThemeBuilder.SettingIconType? iconType,
            Color textColor)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform));
            btnGo.transform.SetParent(parent, false);

            LayoutElement le = btnGo.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.minHeight = preferredHeight;

            Image img = btnGo.AddComponent<Image>();
            img.sprite = plankSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            Button btn = btnGo.AddComponent<Button>();
            btn.transition = Selectable.Transition.None;
            TactileButtonFeedback fb = btnGo.AddComponent<TactileButtonFeedback>();
            fb.Configure(1.02f, 0.95f);

            if (iconType.HasValue)
            {
                // Centered HorizontalLayoutGroup wrapping Icon + TMP Text so the pair sits cleanly centered
                GameObject contentGo = new GameObject("ContentGroup", typeof(RectTransform));
                contentGo.transform.SetParent(btnGo.transform, false);
                RectTransform contentRt = contentGo.GetComponent<RectTransform>();
                contentRt.anchorMin = new Vector2(0.5f, 0.5f);
                contentRt.anchorMax = new Vector2(0.5f, 0.5f);
                contentRt.pivot = new Vector2(0.5f, 0.5f);
                contentRt.anchoredPosition = Vector2.zero;
                contentRt.sizeDelta = new Vector2(0f, preferredHeight);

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

                GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(contentGo.transform, false);
                LayoutElement iconLe = iconGo.AddComponent<LayoutElement>();
                iconLe.preferredWidth = 24f;
                iconLe.preferredHeight = 24f;
                iconLe.minWidth = 24f;
                iconLe.minHeight = 24f;
                iconLe.flexibleWidth = 0f;
                iconLe.flexibleHeight = 0f;

                Image iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = SettingsUIThemeBuilder.GetIconSprite(iconType.Value);
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
                iconImg.raycastTarget = false;

                GameObject lblGo = new GameObject("Label", typeof(RectTransform));
                lblGo.transform.SetParent(contentGo.transform, false);

                TextMeshProUGUI tmp = lblGo.AddComponent<TextMeshProUGUI>();
                tmp.text = label;
                tmp.fontSize = 22f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center; // Center + Middle
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(tmp, Color.white, 0f);
                AddDropShadow(lblGo, new Vector2(0f, -2.5f));
            }
            else
            {
                // Strictly Middle Center label for icon-free RESUME DUEL button
                GameObject lblGo = new GameObject("Label", typeof(RectTransform));
                lblGo.transform.SetParent(btnGo.transform, false);
                RectTransform lblRt = lblGo.GetComponent<RectTransform>();
                lblRt.anchorMin = Vector2.zero;
                lblRt.anchorMax = Vector2.one;
                lblRt.offsetMin = new Vector2(16f, 0f);
                lblRt.offsetMax = new Vector2(-16f, 0f);

                TextMeshProUGUI tmp = lblGo.AddComponent<TextMeshProUGUI>();
                tmp.text = label;
                tmp.fontSize = 22f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center; // Center + Middle
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.raycastTarget = false;
                SettingsUIThemeBuilder.ApplyReadableFontStyle(tmp, Color.white, 0f);
                AddDropShadow(lblGo, new Vector2(0f, -2.5f));
            }

            return btnGo;
        }

        private static void AddDropShadow(GameObject mainLabelGo, Vector2 offset)
        {
            if (mainLabelGo == null || mainLabelGo.transform.parent == null) return;
            Transform existing = mainLabelGo.transform.parent.Find($"{mainLabelGo.name}_Shadow");
            if (existing != null) Destroy(existing.gameObject);
        }

        public void ShowDialog()
        {
            ShowDialog(freezeTime: true);
        }

        public void ShowDialog(bool freezeTime)
        {
            if (dialogRoot == null) dialogRoot = gameObject;
            isClosing = false;
            dialogRoot.SetActive(true);
            UIManager.EnsureModalLayerOrder(dialogRoot.transform);
            if (cardContainer != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(cardContainer);
            }
            FitDialogToViewport();
            if (freezeTime)
            {
                Time.timeScale = 0f; // Freeze game simulation
            }

            if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
            transitionCoroutine = StartCoroutine(AnimateOpenRoutine());
        }

        public void HideDialog()
        {
            HideDialog(resumeTime: true, onClosed: null);
        }

        public void HideDialog(bool resumeTime, Action onClosed = null)
        {
            if (isClosing) return;
            if (dialogRoot == null || !dialogRoot.activeSelf)
            {
                if (resumeTime) Time.timeScale = 1f;
                onClosed?.Invoke();
                return;
            }

            isClosing = true;
            if (transitionCoroutine != null) StopCoroutine(transitionCoroutine);
            transitionCoroutine = StartCoroutine(AnimateCloseRoutine(() =>
            {
                isClosing = false;
                if (dialogRoot != null) dialogRoot.SetActive(false);
                if (resumeTime)
                {
                    Time.timeScale = 1f; // Unfreeze game
                }
                onClosed?.Invoke();
            }));
        }

        public void HideImmediate(bool resumeTime = false)
        {
            if (transitionCoroutine != null)
            {
                StopCoroutine(transitionCoroutine);
                transitionCoroutine = null;
            }
            isAnimating = false;
            isClosing = false;
            if (dialogRoot != null) dialogRoot.SetActive(false);
            if (resumeTime) Time.timeScale = 1f;
        }

        private void OnSaveAndQuitClicked()
        {
            KidAudioManager.Instance?.PlayButtonClick();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ClearBattleModalStack();
            }
            HideImmediate(resumeTime: true);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SaveCurrentGame();
                GameManager.Instance.ChangeState(GameState.MainMenu);
            }
        }

        private void OnQuitWithoutSavingClicked()
        {
            KidAudioManager.Instance?.PlayButtonClick();
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ClearBattleModalStack();
            }
            HideImmediate(resumeTime: true);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.Notify("Exited without saving.");
                GameManager.Instance.ChangeState(GameState.MainMenu);
            }
        }

        private void OnSettingsClicked()
        {
            KidAudioManager.Instance?.PlayButtonClick();
            if (OnSettingsRequested != null)
            {
                OnSettingsRequested.Invoke();
            }
            else if (UIManager.Instance != null)
            {
                UIManager.Instance.OpenBattleSettings();
            }
        }

        private void OnCancelClicked()
        {
            KidAudioManager.Instance?.PlayButtonClick();
            if (OnResumeRequested != null)
            {
                OnResumeRequested.Invoke();
            }
            else if (UIManager.Instance != null)
            {
                UIManager.Instance.ResumeBattleFromModalStack();
            }
            else
            {
                HideDialog(resumeTime: true);
            }
        }

        private static bool UseCalmTransitions()
        {
            return SettingsManager.Instance != null && SettingsManager.Instance.ReduceScreenEffects;
        }

        private IEnumerator AnimateOpenRoutine()
        {
            isAnimating = true;
            bool calm = UseCalmTransitions();
            float elapsed = 0f;
            float duration = calm ? 0.16f : 0.22f;

            Vector3 endScale = Vector3.one * currentFitScale;
            Vector3 startScale = calm ? endScale : Vector3.one * (0.86f * currentFitScale);

            if (cardContainer != null) cardContainer.localScale = startScale;
            if (canvasGroup != null) canvasGroup.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (canvasGroup != null) canvasGroup.alpha = calm ? t : Mathf.Clamp01(t * 1.45f);
                if (!calm && cardContainer != null)
                {
                    float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);
                    cardContainer.localScale = Vector3.Lerp(startScale, endScale, easeOut);
                }

                yield return null;
            }

            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (cardContainer != null) cardContainer.localScale = endScale;
            isAnimating = false;
            transitionCoroutine = null;
        }

        private IEnumerator AnimateCloseRoutine(Action onComplete)
        {
            isAnimating = true;
            bool calm = UseCalmTransitions();
            float elapsed = 0f;
            float duration = calm ? 0.14f : 0.16f;

            Vector3 startScale = Vector3.one * currentFitScale;
            Vector3 endScale = calm ? startScale : Vector3.one * (0.90f * currentFitScale);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (canvasGroup != null) canvasGroup.alpha = 1f - t;
                if (!calm && cardContainer != null)
                {
                    cardContainer.localScale = Vector3.Lerp(startScale, endScale, t);
                }

                yield return null;
            }

            if (canvasGroup != null) canvasGroup.alpha = 0f;
            isAnimating = false;
            transitionCoroutine = null;
            onComplete?.Invoke();
        }
    }
}
