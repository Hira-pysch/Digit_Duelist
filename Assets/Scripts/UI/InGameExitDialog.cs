using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


namespace DigitDuelist
{
    /// <summary>
    /// In-game Exit Confirmation Dialog.
    /// Allows the player to pause combat and choose between:
    /// 1. Save and Quit to Main Menu
    /// 2. Quit to Main Menu without saving
    /// 3. Resume combat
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
        [SerializeField] private Button cancelButton;

        private static readonly Vector2 BaseBoxSize = new Vector2(540f, 468f);
        private Vector2 lastViewportSize;
        private float currentFitScale = 1f;
        private bool isAnimating;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (dialogRoot == null) dialogRoot = gameObject;
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>() ?? dialogRoot.AddComponent<CanvasGroup>();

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
            currentFitScale = SettingsUIThemeBuilder.FitModalToViewport(cardContainer, rootRt, BaseBoxSize, 26f, 12f, 0.36f);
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

            InGameExitDialog existing = FindFirstObjectByType<InGameExitDialog>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            Canvas canvas = FindFirstObjectByType<Canvas>();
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

            // Modal Box (Unified Wooden Board Frame)
            GameObject boxGo = new GameObject("ModalBox", typeof(RectTransform));
            boxGo.transform.SetParent(panelGo.transform, false);
            RectTransform boxRt = boxGo.GetComponent<RectTransform>();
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

            // Recessed mossy-olive felt footer strip
            GameObject feltGo = new GameObject("FeltBottomAccent", typeof(RectTransform));
            feltGo.transform.SetParent(boxGo.transform, false);
            RectTransform feltRt = feltGo.GetComponent<RectTransform>();
            feltRt.anchoredPosition = new Vector2(0f, -196f);
            feltRt.sizeDelta = new Vector2(496f, 34f);
            Image feltImg = feltGo.AddComponent<Image>();
            feltImg.sprite = SettingsUIThemeBuilder.FeltFooterSprite;
            feltImg.type = Image.Type.Sliced;
            feltImg.color = Color.white;
            feltImg.raycastTarget = false;

            // Bolted Wooden Header Plaque ("LEAVE DUEL?")
            GameObject plaqueGo = new GameObject("HeaderPlaque", typeof(RectTransform));
            plaqueGo.transform.SetParent(boxGo.transform, false);
            RectTransform plaqueRt = plaqueGo.GetComponent<RectTransform>();
            plaqueRt.anchoredPosition = new Vector2(0f, 224f);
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
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(titleTmp, Color.white, 0f);
            AddDropShadow(titleGo, new Vector2(0f, -2.5f));

            // Subtitle
            GameObject subGo = new GameObject("SubtitleText", typeof(RectTransform));
            subGo.transform.SetParent(boxGo.transform, false);
            RectTransform subRt = subGo.GetComponent<RectTransform>();
            subRt.anchoredPosition = new Vector2(0f, 138f);
            subRt.sizeDelta = new Vector2(468f, 66f);
            TextMeshProUGUI subTmp = subGo.AddComponent<TextMeshProUGUI>();
            subTmp.text = "Would you like to save your progress before returning to the main menu?";
            subTmp.fontSize = 21f;
            subTmp.fontStyle = FontStyles.Bold;
            subTmp.alignment = TextAlignmentOptions.Center;
            subTmp.textWrappingMode = TextWrappingModes.Normal;
            subTmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(subTmp, Color.white, 0f);
            AddDropShadow(subGo, new Vector2(0f, -2f));

            // Button 1: Save & Quit
            GameObject btnSaveGo = CreateDialogButton(
                boxGo.transform,
                "Btn_Exit_SaveQuit",
                "SAVE & QUIT TO MENU",
                new Vector2(0f, 44f),
                new Vector2(420f, 62f),
                SettingsUIThemeBuilder.WoodFeltSavePlankSprite,
                SettingsUIThemeBuilder.SettingIconType.Scroll,
                Color.white);
            Button btnSave = btnSaveGo.GetComponent<Button>();

            // Button 2: Quit Without Saving
            GameObject btnQuitGo = CreateDialogButton(
                boxGo.transform,
                "Btn_Exit_QuitNoSave",
                "QUIT WITHOUT SAVING",
                new Vector2(0f, -34f),
                new Vector2(420f, 62f),
                SettingsUIThemeBuilder.WoodCrimsonPlankSprite,
                SettingsUIThemeBuilder.SettingIconType.ExitDoor,
                Color.white);
            Button btnQuit = btnQuitGo.GetComponent<Button>();

            // Button 3: Resume / Cancel
            GameObject btnCancelGo = CreateDialogButton(
                boxGo.transform,
                "Btn_Exit_Cancel",
                "RESUME DUEL",
                new Vector2(0f, -114f),
                new Vector2(360f, 62f),
                SettingsUIThemeBuilder.WoodResumePlankSprite,
                null,
                Color.white);
            Button btnCancel = btnCancelGo.GetComponent<Button>();

            InGameExitDialog dialog = panelGo.AddComponent<InGameExitDialog>();
            dialog.dialogRoot = panelGo;
            dialog.canvasGroup = cg;
            dialog.cardContainer = boxRt;
            dialog.saveAndQuitButton = btnSave;
            dialog.quitWithoutSavingButton = btnQuit;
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
            Vector2 pos,
            Vector2 size,
            Sprite plankSprite,
            SettingsUIThemeBuilder.SettingIconType? iconType,
            Color textColor)
        {
            GameObject btnGo = new GameObject(name, typeof(RectTransform));
            btnGo.transform.SetParent(parent, false);

            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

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
                GameObject iconGo = new GameObject("Icon", typeof(RectTransform));
                iconGo.transform.SetParent(btnGo.transform, false);
                RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = new Vector2(30f, 0f);
                iconRt.sizeDelta = new Vector2(26f, 26f);
                Image iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite = SettingsUIThemeBuilder.GetIconSprite(iconType.Value);
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
                iconImg.raycastTarget = false;
            }

            GameObject lblGo = new GameObject("Label", typeof(RectTransform));
            lblGo.transform.SetParent(btnGo.transform, false);
            RectTransform lblRt = lblGo.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = iconType.HasValue ? new Vector2(48f, 0f) : new Vector2(14f, 0f);
            lblRt.offsetMax = new Vector2(-14f, 0f);

            TextMeshProUGUI tmp = lblGo.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = 22f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(tmp, Color.white, 0f);
            AddDropShadow(lblGo, new Vector2(0f, -2.5f));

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
            if (dialogRoot == null) dialogRoot = gameObject;
            dialogRoot.SetActive(true);
            FitDialogToViewport();
            Time.timeScale = 0f; // Freeze game simulation

            StopAllCoroutines();
            StartCoroutine(AnimateOpenRoutine());
        }

        public void HideDialog()
        {
            StopAllCoroutines();
            StartCoroutine(AnimateCloseRoutine(() =>
            {
                if (dialogRoot != null) dialogRoot.SetActive(false);
                Time.timeScale = 1f; // Unfreeze game
            }));
        }

        private void OnSaveAndQuitClicked()
        {
            Time.timeScale = 1f;
            if (dialogRoot != null) dialogRoot.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SaveCurrentGame();
                GameManager.Instance.ChangeState(GameState.MainMenu);
            }
        }

        private void OnQuitWithoutSavingClicked()
        {
            Time.timeScale = 1f;
            if (dialogRoot != null) dialogRoot.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.Notify("Exited without saving.");
                GameManager.Instance.ChangeState(GameState.MainMenu);
            }
        }

        private void OnCancelClicked()
        {
            HideDialog();
        }

        private IEnumerator AnimateOpenRoutine()
        {
            isAnimating = true;
            float elapsed = 0f;
            float duration = 0.22f;

            Vector3 startScale = Vector3.one * (0.78f * currentFitScale);
            Vector3 endScale = Vector3.one * currentFitScale;

            if (cardContainer != null) cardContainer.localScale = startScale;
            if (canvasGroup != null) canvasGroup.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOut = Mathf.Sin(t * Mathf.PI * 0.5f);

                if (canvasGroup != null) canvasGroup.alpha = Mathf.Clamp01(t * 1.5f);
                if (cardContainer != null) cardContainer.localScale = Vector3.Lerp(startScale, endScale, easeOut);

                yield return null;
            }

            if (canvasGroup != null) canvasGroup.alpha = 1f;
            if (cardContainer != null) cardContainer.localScale = endScale;
            isAnimating = false;
        }

        private IEnumerator AnimateCloseRoutine(Action onComplete)
        {
            isAnimating = true;
            float elapsed = 0f;
            float duration = 0.16f;

            Vector3 startScale = Vector3.one * currentFitScale;
            Vector3 endScale = Vector3.one * (0.85f * currentFitScale);

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (canvasGroup != null) canvasGroup.alpha = 1f - t;
                if (cardContainer != null) cardContainer.localScale = Vector3.Lerp(startScale, endScale, t);

                yield return null;
            }

            isAnimating = false;
            onComplete?.Invoke();
        }
    }
}
