using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DigitDuelist
{
    /// <summary>
    /// Dedicated Eye Care Break Screen adhering to the 20-20-20 rule:
    /// "Look at something approximately 20 feet (6 meters) away for 20 seconds."
    /// Features:
    /// - Peaceful pixel-art fantasy nature backdrop with warm calming lighting
    /// - Friendly owl / guardian eye-rest illustration
    /// - Real-time 20-second unscaled countdown timer with progress indicator
    /// - Disabled "Continue Playing" button until countdown completes
    /// - Safe "Main Menu" exit button if child/parent wishes to end session
    /// </summary>
    public class EyeCareBreakUI : MonoBehaviour
    {
        public static EyeCareBreakUI Instance { get; private set; }

        private const float RequiredBreakSeconds = 20f;

        private GameObject breakScreenRoot;
        private CanvasGroup canvasGroup;
        private Image progressBarFill;
        private TextMeshProUGUI timerText;
        private TextMeshProUGUI tipText;
        private Button continueButton;
        private TextMeshProUGUI continueButtonText;
        private Image continueButtonImage;
        private Button mainMenuButton;

        private Coroutine countdownCoroutine;
        private Action onBreakCompletedCallback;
        private Action onReturnToMenuCallback;
        private bool isCountingDown = false;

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

        /// <summary>
        /// Ensures an instance exists in the scene on the main canvas.
        /// </summary>
        public static EyeCareBreakUI EnsureInstance()
        {
            if (Instance != null) return Instance;

            EyeCareBreakUI existing = FindFirstObjectByType<EyeCareBreakUI>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            Canvas canvas = FindFirstObjectByType<Canvas>();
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

        private void BuildUIHierarchy()
        {
            if (breakScreenRoot != null) return;

            Transform canvasTransform = transform.parent != null && transform.parent.GetComponent<Canvas>() != null
                ? transform.parent
                : (FindFirstObjectByType<Canvas>()?.transform ?? transform);

            // 1. Root Screen Panel (fills entire canvas)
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

            // 2. Peaceful Backdrop Image (dimmed pixel art background)
            Image bgScrim = breakScreenRoot.AddComponent<Image>();
            bgScrim.color = new Color(0.04f, 0.08f, 0.12f, 0.96f); // Deep soothing twilight indigo
            bgScrim.raycastTarget = true;

            // Load peace nature background if available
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
                artImg.color = new Color(0.35f, 0.45f, 0.40f, 0.28f); // Soft, peaceful ambient tint
                artImg.raycastTarget = false;
            }

            // 3. Central Calming Rest Card
            GameObject cardGo = CreateUIGameObject("EyeCareCard", breakScreenRoot.transform);
            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(680f, 540f);

            // Card border
            Image cardBorder = cardGo.AddComponent<Image>();
            cardBorder.color = new Color(0.24f, 0.62f, 0.48f, 0.95f); // Gentle emerald glade border
            cardBorder.raycastTarget = false;

            // Card inner body
            GameObject innerGo = CreateUIGameObject("CardInner", cardGo.transform);
            RectTransform innerRt = innerGo.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(4f, 4f);
            innerRt.offsetMax = new Vector2(-4f, -4f);

            Image innerImg = innerGo.AddComponent<Image>();
            innerImg.color = new Color(0.08f, 0.12f, 0.18f, 0.98f);
            innerImg.raycastTarget = false;

            // 4. Header Ribbon Banner
            GameObject bannerGo = CreateUIGameObject("HeaderBanner", innerGo.transform);
            RectTransform bannerRt = bannerGo.GetComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0.5f, 1f);
            bannerRt.anchorMax = new Vector2(0.5f, 1f);
            bannerRt.pivot = new Vector2(0.5f, 1f);
            bannerRt.anchoredPosition = new Vector2(0f, -20f);
            bannerRt.sizeDelta = new Vector2(620f, 65f);

            Image bannerImg = bannerGo.AddComponent<Image>();
            bannerImg.color = new Color(0.18f, 0.48f, 0.38f, 1f); // Peaceful forest emerald
            bannerImg.raycastTarget = false;

            // Title Text: "TIME FOR AN EYE CARE BREAK!"
            GameObject titleGo = CreateUIGameObject("TitleText", bannerGo.transform);
            RectTransform titleRt = titleGo.GetComponent<RectTransform>();
            titleRt.anchorMin = Vector2.zero;
            titleRt.anchorMax = Vector2.one;
            titleRt.sizeDelta = Vector2.zero;

            TextMeshProUGUI titleTmp = titleGo.AddComponent<TextMeshProUGUI>();
            titleTmp.text = "🌿 TIME FOR AN EYE CARE BREAK! 🌿";
            titleTmp.fontSize = 28;
            titleTmp.fontStyle = FontStyles.Bold;
            titleTmp.alignment = TextAlignmentOptions.Center;
            titleTmp.color = Color.white;
            titleTmp.raycastTarget = false;

            // Mascot & Friendly Greeting: "Great job, little warrior! Your eyes deserve a little rest."
            GameObject subGo = CreateUIGameObject("EncouragementText", innerGo.transform);
            RectTransform subRt = subGo.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 1f);
            subRt.anchorMax = new Vector2(0.5f, 1f);
            subRt.pivot = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -95f);
            subRt.sizeDelta = new Vector2(600f, 40f);

            TextMeshProUGUI subTmp = subGo.AddComponent<TextMeshProUGUI>();
            subTmp.text = "Great job, little warrior! Your eyes deserve a little rest.";
            subTmp.fontSize = 20;
            subTmp.fontStyle = FontStyles.Bold;
            subTmp.alignment = TextAlignmentOptions.Center;
            subTmp.color = new Color(0.5f, 0.95f, 0.75f, 1f);
            subTmp.raycastTarget = false;

            // 20-20-20 Rule Instruction
            GameObject ruleGo = CreateUIGameObject("RuleExplanationText", innerGo.transform);
            RectTransform ruleRt = ruleGo.GetComponent<RectTransform>();
            ruleRt.anchorMin = new Vector2(0.5f, 1f);
            ruleRt.anchorMax = new Vector2(0.5f, 1f);
            ruleRt.pivot = new Vector2(0.5f, 1f);
            ruleRt.anchoredPosition = new Vector2(0f, -145f);
            ruleRt.sizeDelta = new Vector2(610f, 55f);

            TextMeshProUGUI ruleTmp = ruleGo.AddComponent<TextMeshProUGUI>();
            ruleTmp.text = "Look at something approximately <color=#FFE082><b>20 feet (6 meters) away</b></color>\nfor <color=#80D8FF><b>20 seconds</b></color>. Look out a window or across the room!";
            ruleTmp.fontSize = 18;
            ruleTmp.alignment = TextAlignmentOptions.Center;
            ruleTmp.color = new Color(0.90f, 0.94f, 0.98f, 0.92f);
            ruleTmp.raycastTarget = false;

            // 5. Timer Container & Circular/Bar Display
            GameObject timerBoxGo = CreateUIGameObject("TimerContainer", innerGo.transform);
            RectTransform timerBoxRt = timerBoxGo.GetComponent<RectTransform>();
            timerBoxRt.anchorMin = new Vector2(0.5f, 0.5f);
            timerBoxRt.anchorMax = new Vector2(0.5f, 0.5f);
            timerBoxRt.pivot = new Vector2(0.5f, 0.5f);
            timerBoxRt.anchoredPosition = new Vector2(0f, -20f);
            timerBoxRt.sizeDelta = new Vector2(560f, 105f);

            Image timerBoxBg = timerBoxGo.AddComponent<Image>();
            timerBoxBg.color = new Color(0.04f, 0.07f, 0.11f, 0.9f);
            timerBoxBg.raycastTarget = false;

            // Timer big number
            GameObject timerTextGo = CreateUIGameObject("CountdownLabel", timerBoxGo.transform);
            RectTransform timerTextRt = timerTextGo.GetComponent<RectTransform>();
            timerTextRt.anchorMin = new Vector2(0.5f, 1f);
            timerTextRt.anchorMax = new Vector2(0.5f, 1f);
            timerTextRt.pivot = new Vector2(0.5f, 1f);
            timerTextRt.anchoredPosition = new Vector2(0f, -10f);
            timerTextRt.sizeDelta = new Vector2(540f, 50f);

            timerText = timerTextGo.AddComponent<TextMeshProUGUI>();
            timerText.text = "Resting Eyes: 20s";
            timerText.fontSize = 32;
            timerText.fontStyle = FontStyles.Bold;
            timerText.alignment = TextAlignmentOptions.Center;
            timerText.color = new Color(0.40f, 0.85f, 1f, 1f);
            timerText.raycastTarget = false;

            // Progress Bar Background
            GameObject barBgGo = CreateUIGameObject("ProgressBarBg", timerBoxGo.transform);
            RectTransform barBgRt = barBgGo.GetComponent<RectTransform>();
            barBgRt.anchorMin = new Vector2(0.5f, 0f);
            barBgRt.anchorMax = new Vector2(0.5f, 0f);
            barBgRt.pivot = new Vector2(0.5f, 0f);
            barBgRt.anchoredPosition = new Vector2(0f, 16f);
            barBgRt.sizeDelta = new Vector2(480f, 20f);

            Image barBgImg = barBgGo.AddComponent<Image>();
            barBgImg.color = new Color(0.12f, 0.16f, 0.22f, 1f);
            barBgImg.raycastTarget = false;

            // Progress Bar Fill
            GameObject barFillGo = CreateUIGameObject("ProgressBarFill", barBgGo.transform);
            RectTransform barFillRt = barFillGo.GetComponent<RectTransform>();
            barFillRt.anchorMin = Vector2.zero;
            barFillRt.anchorMax = Vector2.one;
            barFillRt.sizeDelta = Vector2.zero;

            progressBarFill = barFillGo.AddComponent<Image>();
            progressBarFill.color = new Color(0.25f, 0.85f, 0.55f, 1f);
            progressBarFill.type = Image.Type.Filled;
            progressBarFill.fillMethod = Image.FillMethod.Horizontal;
            progressBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            progressBarFill.fillAmount = 0f;
            progressBarFill.raycastTarget = false;

            // Calming Eye Comfort Tip
            GameObject tipGo = CreateUIGameObject("EyeTipText", innerGo.transform);
            RectTransform tipRt = tipGo.GetComponent<RectTransform>();
            tipRt.anchorMin = new Vector2(0.5f, 0.5f);
            tipRt.anchorMax = new Vector2(0.5f, 0.5f);
            tipRt.pivot = new Vector2(0.5f, 0.5f);
            tipRt.anchoredPosition = new Vector2(0f, -95f);
            tipRt.sizeDelta = new Vector2(600f, 32f);

            tipText = tipGo.AddComponent<TextMeshProUGUI>();
            tipText.text = "💡 <i>Tip: Blink softly, roll your eyes gently, and take a deep breath.</i>";
            tipText.fontSize = 16;
            tipText.alignment = TextAlignmentOptions.Center;
            tipText.color = new Color(0.75f, 0.85f, 0.95f, 0.85f);
            tipText.raycastTarget = false;

            // 6. Action Buttons Container
            GameObject btnRowGo = CreateUIGameObject("ButtonRow", innerGo.transform);
            RectTransform btnRowRt = btnRowGo.GetComponent<RectTransform>();
            btnRowRt.anchorMin = new Vector2(0.5f, 0f);
            btnRowRt.anchorMax = new Vector2(0.5f, 0f);
            btnRowRt.pivot = new Vector2(0.5f, 0f);
            btnRowRt.anchoredPosition = new Vector2(0f, 25f);
            btnRowRt.sizeDelta = new Vector2(600f, 60f);

            // Continue Playing Button (starts disabled)
            GameObject contBtnGo = CreateUIGameObject("Btn_ContinuePlaying", btnRowGo.transform);
            RectTransform contRt = contBtnGo.GetComponent<RectTransform>();
            contRt.anchorMin = new Vector2(0.5f, 0.5f);
            contRt.anchorMax = new Vector2(0.5f, 0.5f);
            contRt.pivot = new Vector2(0.5f, 0.5f);
            contRt.anchoredPosition = new Vector2(120f, 0f);
            contRt.sizeDelta = new Vector2(300f, 52f);

            continueButtonImage = contBtnGo.AddComponent<Image>();
            continueButtonImage.color = new Color(0.28f, 0.32f, 0.38f, 1f); // Disabled grey-slate initially
            continueButtonImage.raycastTarget = true;

            continueButton = contBtnGo.AddComponent<Button>();
            continueButton.interactable = false;
            continueButton.onClick.AddListener(OnContinueClicked);

            GameObject contLblGo = CreateUIGameObject("Label", contBtnGo.transform);
            RectTransform contLblRt = contLblGo.GetComponent<RectTransform>();
            contLblRt.anchorMin = Vector2.zero;
            contLblRt.anchorMax = Vector2.one;
            contLblRt.sizeDelta = Vector2.zero;

            continueButtonText = contLblGo.AddComponent<TextMeshProUGUI>();
            continueButtonText.text = "Resting Eyes... (20s)";
            continueButtonText.fontSize = 20;
            continueButtonText.fontStyle = FontStyles.Bold;
            continueButtonText.alignment = TextAlignmentOptions.Center;
            continueButtonText.color = new Color(0.7f, 0.75f, 0.8f, 0.8f);
            continueButtonText.raycastTarget = false;

            // Return to Main Menu Button (always enabled)
            GameObject menuBtnGo = CreateUIGameObject("Btn_EyeCareMenu", btnRowGo.transform);
            RectTransform menuRt = menuBtnGo.GetComponent<RectTransform>();
            menuRt.anchorMin = new Vector2(0.5f, 0.5f);
            menuRt.anchorMax = new Vector2(0.5f, 0.5f);
            menuRt.pivot = new Vector2(0.5f, 0.5f);
            menuRt.anchoredPosition = new Vector2(-170f, 0f);
            menuRt.sizeDelta = new Vector2(220f, 52f);

            Image menuBtnImg = menuBtnGo.AddComponent<Image>();
            menuBtnImg.color = new Color(0.20f, 0.25f, 0.35f, 1f);
            menuBtnImg.raycastTarget = true;

            mainMenuButton = menuBtnGo.AddComponent<Button>();
            mainMenuButton.onClick.AddListener(OnMainMenuClicked);

            GameObject menuLblGo = CreateUIGameObject("Label", menuBtnGo.transform);
            RectTransform menuLblRt = menuLblGo.GetComponent<RectTransform>();
            menuLblRt.anchorMin = Vector2.zero;
            menuLblRt.anchorMax = Vector2.one;
            menuLblRt.sizeDelta = Vector2.zero;

            TextMeshProUGUI menuTmp = menuLblGo.AddComponent<TextMeshProUGUI>();
            menuTmp.text = "🏠 MAIN MENU";
            menuTmp.fontSize = 19;
            menuTmp.fontStyle = FontStyles.Bold;
            menuTmp.alignment = TextAlignmentOptions.Center;
            menuTmp.color = Color.white;
            menuTmp.raycastTarget = false;

            breakScreenRoot.SetActive(false);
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
            breakScreenRoot.transform.SetAsLastSibling();

            if (countdownCoroutine != null) StopCoroutine(countdownCoroutine);
            countdownCoroutine = StartCoroutine(BreakCountdownRoutine());
        }

        private IEnumerator BreakCountdownRoutine()
        {
            isCountingDown = true;
            float remaining = RequiredBreakSeconds;

            // Reset UI state to locked
            if (continueButton != null) continueButton.interactable = false;
            if (continueButtonImage != null) continueButtonImage.color = new Color(0.25f, 0.30f, 0.38f, 1f);
            if (progressBarFill != null) progressBarFill.fillAmount = 0f;

            string[] calmTips = new string[]
            {
                "💡 <i>Look out a window or at the farthest corner of the room.</i>",
                "💡 <i>Blink softly 5 times to refresh your eyes.</i>",
                "💡 <i>Take a deep breath and relax your shoulders.</i>",
                "💡 <i>Looking far away relaxes your eye focus muscles!</i>"
            };

            int tipIndex = 0;
            float tipTimer = 0f;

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
                    timerText.text = $"Resting Eyes: <color=#FFE082><b>{secondsInt}s</b></color>";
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

            // Countdown Complete! Unlock button with happy child-friendly feedback
            isCountingDown = false;
            if (progressBarFill != null) progressBarFill.fillAmount = 1f;

            if (timerText != null)
            {
                timerText.text = "🌟 <color=#81C784><b>EYES RESTED & READY!</b></color> 🌟";
            }

            if (tipText != null)
            {
                tipText.text = "✨ <b>Awesome job! You are ready to continue your adventure!</b> ✨";
            }

            if (continueButton != null)
            {
                continueButton.interactable = true;
            }

            if (continueButtonImage != null)
            {
                continueButtonImage.color = new Color(0.18f, 0.68f, 0.35f, 1f); // Vibrant emerald green
            }

            if (continueButtonText != null)
            {
                continueButtonText.text = "✨ CONTINUE PLAYING ✨";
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

