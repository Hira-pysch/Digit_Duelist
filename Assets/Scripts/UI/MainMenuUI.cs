using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DigitDuelist
{
    /// <summary>
    /// Applies the unified medieval wooden-and-felt board-game UI overhaul to both
    /// MainMenu_Panel ("DIGIT DUELIST") and GameMode_Panel ("SELECT GAME MODE").
    /// Purely visual: preserves every existing button GameObject, click listener,
    /// DigitDuelistButtonAction binding, and GameManager / DuelController transition.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        public enum MenuPanelKind
        {
            AutoDetect,
            MainMenu,
            GameModeSelection
        }

        [SerializeField] private MenuPanelKind panelKind = MenuPanelKind.AutoDetect;

        private RectTransform contentContainer;
        private Vector2 baseContentSize = new Vector2(540f, 640f);
        private Vector2 lastViewportSize;
        private bool built;

        private void Awake()
        {
            BuildStyledMenu();
        }

        private void OnEnable()
        {
            if (!built)
            {
                BuildStyledMenu();
            }
            FitContainerToViewport();
        }

        private void Update()
        {
            RectTransform rootRt = GetComponent<RectTransform>();
            if (rootRt != null)
            {
                Vector2 currentSize = rootRt.rect.size;
                if ((currentSize - lastViewportSize).sqrMagnitude > 1f)
                {
                    FitContainerToViewport();
                }
            }
        }

        private MenuPanelKind ResolvePanelKind()
        {
            if (panelKind != MenuPanelKind.AutoDetect) return panelKind;
            if (gameObject.name.Contains("GameMode") || FindChildRecursive(transform, "Btn_Mode_Add") != null)
            {
                return MenuPanelKind.GameModeSelection;
            }
            return MenuPanelKind.MainMenu;
        }

        private void BuildStyledMenu()
        {
            if (built) return;
            built = true;

            // Ensure shared dimmed backdrop (#0B1A1E at 75% opacity) matching Settings modal
            Image scrim = GetComponent<Image>() ?? gameObject.AddComponent<Image>();
            scrim.sprite = null;
            scrim.color = SettingsUIThemeBuilder.BackdropDimmer;
            scrim.raycastTarget = true;

            MenuPanelKind kind = ResolvePanelKind();
            if (kind == MenuPanelKind.MainMenu)
            {
                BuildMainMenuOverhaul();
                EnsureGameModePanelStyled();
            }
            else
            {
                BuildGameModeOverhaul();
            }

            FitContainerToViewport();
        }

        private void EnsureGameModePanelStyled()
        {
            Transform parentCanvas = transform.parent;
            if (parentCanvas == null) return;
            Transform modePanel = parentCanvas.Find("GameMode_Panel");
            if (modePanel != null && modePanel.GetComponent<MainMenuUI>() == null)
            {
                MainMenuUI modeUi = modePanel.gameObject.AddComponent<MainMenuUI>();
                modeUi.panelKind = MenuPanelKind.GameModeSelection;
            }
        }

        #region A. Main Menu Overhaul

        private void BuildMainMenuOverhaul()
        {
            baseContentSize = new Vector2(580f, 620f);

            Transform origTitle = transform.Find("TitleText");
            Transform origSubtitle = transform.Find("SubtitleText");
            Transform btnStart = FindChildRecursive(transform, "Btn_Start");
            Transform btnLoad = FindChildRecursive(transform, "Btn_Load");
            Transform btnSettings = FindChildRecursive(transform, "Btn_Settings");
            Transform btnQuit = FindChildRecursive(transform, "Btn_Quit");

            string titleStr = "DIGIT DUELIST";
            if (origTitle != null)
            {
                TextMeshProUGUI t = origTitle.GetComponent<TextMeshProUGUI>();
                if (t != null && !string.IsNullOrWhiteSpace(t.text)) titleStr = t.text;
                origTitle.gameObject.SetActive(false);
            }

            string subtitleStr = "Arithmetic Combat & Mathematical Mastery";
            if (origSubtitle != null)
            {
                TextMeshProUGUI s = origSubtitle.GetComponent<TextMeshProUGUI>();
                if (s != null && !string.IsNullOrWhiteSpace(s.text)) subtitleStr = s.text;
                origSubtitle.gameObject.SetActive(false);
            }

            Transform oldContainer = transform.Find("MainMenuWoodContainer");
            if (oldContainer != null) Destroy(oldContainer.gameObject);

            GameObject containerGo = CreateUIGameObject("MainMenuWoodContainer", transform);
            contentContainer = containerGo.GetComponent<RectTransform>();
            contentContainer.anchorMin = new Vector2(0.5f, 0.5f);
            contentContainer.anchorMax = new Vector2(0.5f, 0.5f);
            contentContainer.pivot = new Vector2(0.5f, 0.5f);
            contentContainer.anchoredPosition = Vector2.zero;
            contentContainer.sizeDelta = baseContentSize;

            // Exact pixel-art "DIGIT DUELIST" title logo matching the Loading Screen
            GameObject titleWrap = CreateUIGameObject("TitleWrapper", containerGo.transform);
            RectTransform titleRt = titleWrap.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -6f);
            titleRt.sizeDelta = new Vector2(640f, 102f);

            Sprite logoSprite = Resources.Load<Sprite>("UI/DigitDuelist_Logo");
            if (logoSprite != null)
            {
                GameObject logoGo = CreateUIGameObject("MainTitleLogo", titleWrap.transform);
                StretchFull(logoGo.GetComponent<RectTransform>());
                Image logoImg = logoGo.AddComponent<Image>();
                logoImg.sprite = logoSprite;
                logoImg.preserveAspect = true;
                logoImg.color = Color.white;
                logoImg.raycastTarget = false;
            }
            else
            {
                Color titleGoldTop = SettingsUIThemeBuilder.Hex("#FFE45E");
                Color titleAmberBottom = SettingsUIThemeBuilder.Hex("#E5921A");
                Color titleOutlineBrown = SettingsUIThemeBuilder.Hex("#4A1C0A");
                TMP_FontAsset titleFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF");

                CreateOutlinedShadowedHeader(
                    titleWrap.transform,
                    "MainTitleLabel",
                    titleStr.ToUpperInvariant(),
                    74f,
                    titleGoldTop,
                    titleOutlineBrown,
                    0.28f,
                    new Vector2(0f, -5f),
                    letterSpacing: 2.5f,
                    bottomGradientColor: titleAmberBottom,
                    fontAssetOverride: titleFont
                );
            }

            // Clean white Subtitle underneath
            GameObject subWrap = CreateUIGameObject("SubtitleWrapper", containerGo.transform);
            RectTransform subRt = subWrap.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 1f);
            subRt.anchorMax = new Vector2(0.5f, 1f);
            subRt.pivot = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -104f);
            subRt.sizeDelta = new Vector2(680f, 38f);

            CreateShadowedLabel(
                subWrap.transform,
                "SubtitleLabel",
                subtitleStr,
                22f,
                FontStyles.Bold,
                Color.white,
                TextAlignmentOptions.Center,
                Vector2.zero,
                letterSpacing: 0f
            );

            // Vertical stack of chunky bevel-cut riveted wooden horizontal planks
            GameObject stackGo = CreateUIGameObject("MainMenuPlankStack", containerGo.transform);
            RectTransform stackRt = stackGo.GetComponent<RectTransform>();
            stackRt.anchorMin = new Vector2(0.5f, 1f);
            stackRt.anchorMax = new Vector2(0.5f, 1f);
            stackRt.pivot = new Vector2(0.5f, 1f);
            stackRt.anchoredPosition = new Vector2(0f, -172f);
            stackRt.sizeDelta = new Vector2(396f, 410f);

            VerticalLayoutGroup vlg = stackGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 18f;
            vlg.padding = new RectOffset(0, 0, 8, 8);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            StyleWoodenPlankButton(btnStart, stackGo.transform, SettingsUIThemeBuilder.RivetedWoodPlankSprite, "START GAME", 72f, 25f, SettingsUIThemeBuilder.LabelCream, SettingsUIThemeBuilder.SettingIconType.Sword, hasShadow: true);
            StyleWoodenPlankButton(btnLoad, stackGo.transform, SettingsUIThemeBuilder.RivetedWoodPlankSprite, "LOAD GAME", 72f, 25f, SettingsUIThemeBuilder.LabelCream, SettingsUIThemeBuilder.SettingIconType.Scroll, hasShadow: true);
            StyleWoodenPlankButton(btnSettings, stackGo.transform, SettingsUIThemeBuilder.RivetedWoodPlankSprite, "SETTINGS", 72f, 25f, SettingsUIThemeBuilder.LabelCream, SettingsUIThemeBuilder.SettingIconType.Gear, hasShadow: true);
            StyleWoodenPlankButton(btnQuit, stackGo.transform, SettingsUIThemeBuilder.RivetedWoodPlankSprite, "QUIT", 72f, 25f, SettingsUIThemeBuilder.LabelCream, SettingsUIThemeBuilder.SettingIconType.ExitDoor, hasShadow: true);
        }

        #endregion

        #region B. Select Game Mode Overhaul

        private void BuildGameModeOverhaul()
        {
            baseContentSize = new Vector2(620f, 690f);

            Transform origTitle = transform.Find("TitleText");
            Transform origSubtitle = transform.Find("SubtitleText");
            Transform btnAdd = FindChildRecursive(transform, "Btn_Mode_Add");
            Transform btnSub = FindChildRecursive(transform, "Btn_Mode_Sub");
            Transform btnMult = FindChildRecursive(transform, "Btn_Mode_Mult");
            Transform btnDiv = FindChildRecursive(transform, "Btn_Mode_Div");
            Transform btnMdas = FindChildRecursive(transform, "Btn_Mode_MDAS");
            Transform btnBack = FindChildRecursive(transform, "Btn_Mode_Back");

            string titleStr = "SELECT GAME MODE";
            if (origTitle != null)
            {
                TextMeshProUGUI t = origTitle.GetComponent<TextMeshProUGUI>();
                if (t != null && !string.IsNullOrWhiteSpace(t.text)) titleStr = t.text;
                origTitle.gameObject.SetActive(false);
            }

            string subtitleStr = "Choose your mathematical discipline for this run";
            if (origSubtitle != null)
            {
                TextMeshProUGUI s = origSubtitle.GetComponent<TextMeshProUGUI>();
                if (s != null && !string.IsNullOrWhiteSpace(s.text)) subtitleStr = s.text;
                origSubtitle.gameObject.SetActive(false);
            }

            Transform oldContainer = transform.Find("GameModeWoodContainer");
            if (oldContainer != null) Destroy(oldContainer.gameObject);

            GameObject containerGo = CreateUIGameObject("GameModeWoodContainer", transform);
            contentContainer = containerGo.GetComponent<RectTransform>();
            contentContainer.anchorMin = new Vector2(0.5f, 0.5f);
            contentContainer.anchorMax = new Vector2(0.5f, 0.5f);
            contentContainer.pivot = new Vector2(0.5f, 0.5f);
            contentContainer.anchoredPosition = Vector2.zero;
            contentContainer.sizeDelta = baseContentSize;

            // Exact pixel-art "SELECT GAME MODE" title logo matching the Loading Screen & Main Menu logo
            GameObject titleWrap = CreateUIGameObject("ModeTitleWrapper", containerGo.transform);
            RectTransform titleRt = titleWrap.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -6f);
            titleRt.sizeDelta = new Vector2(540f, 84f);

            Sprite modeLogoSprite = Resources.Load<Sprite>("UI/SelectGameMode_Logo");
            if (modeLogoSprite != null)
            {
                GameObject logoGo = CreateUIGameObject("ModeTitleLogo", titleWrap.transform);
                StretchFull(logoGo.GetComponent<RectTransform>());
                Image logoImg = logoGo.AddComponent<Image>();
                logoImg.sprite = modeLogoSprite;
                logoImg.preserveAspect = true;
                logoImg.color = Color.white;
                logoImg.raycastTarget = false;
            }
            else
            {
                CreateOutlinedShadowedHeader(
                    titleWrap.transform,
                    "ModeTitleLabel",
                    titleStr.ToUpperInvariant(),
                    56f,
                    SettingsUIThemeBuilder.Hex("#FFE45E"),
                    SettingsUIThemeBuilder.Hex("#4A1C0A"),
                    0.28f,
                    new Vector2(0f, -5f),
                    letterSpacing: 2.0f,
                    bottomGradientColor: SettingsUIThemeBuilder.Hex("#E5921A"),
                    fontAssetOverride: Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF")
                );
            }

            // Clean white helper text underneath
            GameObject subWrap = CreateUIGameObject("ModeSubtitleWrapper", containerGo.transform);
            RectTransform subRt = subWrap.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 1f);
            subRt.anchorMax = new Vector2(0.5f, 1f);
            subRt.pivot = new Vector2(0.5f, 1f);
            subRt.anchoredPosition = new Vector2(0f, -88f);
            subRt.sizeDelta = new Vector2(700f, 36f);

            CreateShadowedLabel(
                subWrap.transform,
                "ModeSubtitleLabel",
                subtitleStr,
                20f,
                FontStyles.Bold,
                Color.white,
                TextAlignmentOptions.Center,
                Vector2.zero,
                letterSpacing: 0f
            );

            // Vertical stack of operation planks + special MDAS plank + stone-wood Back button
            GameObject stackGo = CreateUIGameObject("GameModePlankStack", containerGo.transform);
            RectTransform stackRt = stackGo.GetComponent<RectTransform>();
            stackRt.anchorMin = new Vector2(0.5f, 1f);
            stackRt.anchorMax = new Vector2(0.5f, 1f);
            stackRt.pivot = new Vector2(0.5f, 1f);
            stackRt.anchoredPosition = new Vector2(0f, -142f);
            stackRt.sizeDelta = new Vector2(460f, 520f);

            VerticalLayoutGroup vlg = stackGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 13f;
            vlg.padding = new RectOffset(0, 0, 4, 4);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = false;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            // Darker natural-aged wood planks for base arithmetic operations
            StyleWoodenPlankButton(btnAdd, stackGo.transform, SettingsUIThemeBuilder.AgedWoodPlankSprite, "ADDITION (+)", 58f, 22f, SettingsUIThemeBuilder.LabelCream, null, hasShadow: true, widthOverride: 396f);
            StyleWoodenPlankButton(btnSub, stackGo.transform, SettingsUIThemeBuilder.AgedWoodPlankSprite, "SUBTRACTION (-)", 58f, 22f, SettingsUIThemeBuilder.LabelCream, null, hasShadow: true, widthOverride: 396f);
            StyleWoodenPlankButton(btnMult, stackGo.transform, SettingsUIThemeBuilder.AgedWoodPlankSprite, "MULTIPLICATION (×)", 58f, 22f, SettingsUIThemeBuilder.LabelCream, null, hasShadow: true, widthOverride: 396f);
            StyleWoodenPlankButton(btnDiv, stackGo.transform, SettingsUIThemeBuilder.AgedWoodPlankSprite, "DIVISION (÷)", 58f, 22f, SettingsUIThemeBuilder.LabelCream, null, hasShadow: true, widthOverride: 396f);

            // Special active MDAS button: vibrant orange-brown wood, golden-bronze border, corner rivets, decorative brackets
            StyleMdasHighlightButton(btnMdas, stackGo.transform);

            // Slight spacer before worn dark gray-brown stone/wood Back button
            GameObject spacer = CreateUIGameObject("BackSpacer", stackGo.transform);
            LayoutElement spLe = spacer.AddComponent<LayoutElement>();
            spLe.preferredHeight = 8f;
            spLe.minHeight = 8f;

            // Worn dark gray-brown wooden/stone return block with custom left arrow icon
            StyleWoodenPlankButton(
                btnBack,
                stackGo.transform,
                SettingsUIThemeBuilder.StoneWoodBlockSprite,
                "BACK TO MENU",
                52f,
                19f,
                SettingsUIThemeBuilder.LabelCream,
                SettingsUIThemeBuilder.SettingIconType.BackArrow,
                hasShadow: true,
                widthOverride: 292f
            );
        }

        private void StyleMdasHighlightButton(Transform btnTransform, Transform parentStack)
        {
            if (btnTransform == null) return;

            StyleWoodenPlankButton(
                btnTransform,
                parentStack,
                SettingsUIThemeBuilder.MdasOrangePlankSprite,
                "[  MDAS (MIXED RANDOM)  ]",
                66f,
                23f,
                Color.white,
                null,
                hasShadow: true,
                widthOverride: 446f
            );

            // Add ornamental golden-bronze bracket accents on left & right inside the plank
            CreateBracketFlourish(btnTransform, "LeftOrnament", new Vector2(34f, 0f), "«");
            CreateBracketFlourish(btnTransform, "RightOrnament", new Vector2(-34f, 0f), "»");
        }

        private static void CreateBracketFlourish(Transform parent, string name, Vector2 edgeOffset, string glyph)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : CreateUIGameObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            bool isLeft = edgeOffset.x >= 0f;
            rt.anchorMin = new Vector2(isLeft ? 0f : 1f, 0.5f);
            rt.anchorMax = new Vector2(isLeft ? 0f : 1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = edgeOffset;
            rt.sizeDelta = new Vector2(28f, 40f);

            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>() ?? go.AddComponent<TextMeshProUGUI>();
            tmp.text = glyph;
            tmp.fontSize = 24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        #endregion

        #region Shared Wooden Button Styling

        private static void StyleWoodenPlankButton(
            Transform btnTransform,
            Transform parentStack,
            Sprite plankSprite,
            string uppercaseLabel,
            float height,
            float fontSize,
            Color textColor,
            SettingsUIThemeBuilder.SettingIconType? iconType,
            bool hasShadow,
            float? widthOverride = null)
        {
            if (btnTransform == null) return;

            btnTransform.SetParent(parentStack, false);

            RectTransform rt = btnTransform.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.sizeDelta = new Vector2(widthOverride ?? 396f, height);
            }

            LayoutElement le = btnTransform.GetComponent<LayoutElement>() ?? btnTransform.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            if (widthOverride.HasValue)
            {
                le.preferredWidth = widthOverride.Value;
                le.minWidth = widthOverride.Value;
            }

            if (hasShadow)
            {
                EnsureDropShadowChild(btnTransform);
            }

            Image img = btnTransform.GetComponent<Image>() ?? btnTransform.gameObject.AddComponent<Image>();
            img.sprite = plankSprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            img.raycastTarget = true;

            Button btn = btnTransform.GetComponent<Button>();
            if (btn != null)
            {
                ConfigureWoodenButtonTint(btn, img);
            }

            if (btnTransform.GetComponent<TactileButtonFeedback>() == null)
            {
                btnTransform.gameObject.AddComponent<TactileButtonFeedback>();
            }

            float leftPad = 24f;
            float rightPad = 24f;

            if (iconType.HasValue)
            {
                Transform existingIcon = btnTransform.Find("MenuIcon");
                GameObject iconGo = existingIcon != null ? existingIcon.gameObject : CreateUIGameObject("MenuIcon", btnTransform);
                RectTransform iconRt = iconGo.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = new Vector2(36f, 0f);
                iconRt.sizeDelta = new Vector2(28f, 28f);

                Image iconImg = iconGo.GetComponent<Image>() ?? iconGo.AddComponent<Image>();
                iconImg.sprite = SettingsUIThemeBuilder.GetIconSprite(iconType.Value);
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;

                leftPad = 58f;
                rightPad = 42f;
            }

            StyleEmbossedButtonLabel(btnTransform, uppercaseLabel, fontSize, textColor, leftPad, rightPad);
        }

        private static void EnsureDropShadowChild(Transform btnTransform)
        {
            Transform existing = btnTransform.Find("PlankShadow");
            if (existing != null) return;

            GameObject shGo = CreateUIGameObject("PlankShadow", btnTransform);
            shGo.transform.SetAsFirstSibling();
            RectTransform rt = shGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-10f, -12f);
            rt.offsetMax = new Vector2(10f, 2f);

            Image img = shGo.AddComponent<Image>();
            img.sprite = SettingsUIThemeBuilder.SoftShadowSprite;
            img.type = Image.Type.Sliced;
            img.color = new Color(1f, 1f, 1f, 0.82f);
            img.raycastTarget = false;
        }

        private static void StyleEmbossedButtonLabel(
            Transform btnTransform,
            string text,
            float fontSize,
            Color textColor,
            float leftPad,
            float rightPad)
        {
            Transform labelTrans = btnTransform.Find("Label");
            TextMeshProUGUI mainTmp = labelTrans != null
                ? labelTrans.GetComponent<TextMeshProUGUI>()
                : btnTransform.GetComponentInChildren<TextMeshProUGUI>(true);

            if (mainTmp == null)
            {
                GameObject lblGo = CreateUIGameObject("Label", btnTransform);
                mainTmp = lblGo.AddComponent<TextMeshProUGUI>();
            }

            RectTransform mainRt = mainTmp.GetComponent<RectTransform>();
            mainRt.anchorMin = Vector2.zero;
            mainRt.anchorMax = Vector2.one;
            mainRt.offsetMin = new Vector2(leftPad, 0f);
            mainRt.offsetMax = new Vector2(-rightPad, 0f);
            mainRt.anchoredPosition = Vector2.zero;

            mainTmp.text = text;
            mainTmp.fontSize = fontSize;
            mainTmp.fontStyle = FontStyles.Bold;
            mainTmp.alignment = TextAlignmentOptions.Center;
            mainTmp.characterSpacing = 0f;
            mainTmp.textWrappingMode = TextWrappingModes.NoWrap;
            mainTmp.overflowMode = TextOverflowModes.Ellipsis;
            mainTmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(mainTmp, Color.white, 0f);

            Transform existingShadow = btnTransform.Find("Label_Shadow");
            if (existingShadow != null)
            {
                Destroy(existingShadow.gameObject);
            }
        }

        private static void CreateOutlinedShadowedHeader(
            Transform parent,
            string name,
            string text,
            float fontSize,
            Color faceColor,
            Color outlineColor,
            float outlineThickness,
            Vector2 shadowOffset,
            float letterSpacing,
            Color? bottomGradientColor = null,
            TMP_FontAsset fontAssetOverride = null)
        {
            Transform existingShadow = parent.Find($"{name}_Shadow");
            if (existingShadow != null) Destroy(existingShadow.gameObject);

            if (shadowOffset.sqrMagnitude > 0.01f && outlineThickness > 0.001f)
            {
                GameObject shadowGo = CreateUIGameObject($"{name}_Shadow", parent);
                RectTransform shRt = shadowGo.GetComponent<RectTransform>();
                StretchFull(shRt);
                shRt.anchoredPosition = shadowOffset;

                TextMeshProUGUI shTmp = shadowGo.AddComponent<TextMeshProUGUI>();
                if (fontAssetOverride != null) shTmp.font = fontAssetOverride;
                shTmp.text = text;
                shTmp.fontSize = fontSize;
                shTmp.fontStyle = FontStyles.Bold;
                shTmp.color = new Color(36f / 255f, 11f / 255f, 4f / 255f, 0.92f);
                shTmp.alignment = TextAlignmentOptions.Center;
                shTmp.characterSpacing = letterSpacing;
                shTmp.textWrappingMode = TextWrappingModes.NoWrap;
                shTmp.extraPadding = true;
                shTmp.raycastTarget = false;
            }

            GameObject mainGo = CreateUIGameObject(name, parent);
            RectTransform mainRt = mainGo.GetComponent<RectTransform>();
            StretchFull(mainRt);

            TextMeshProUGUI mainTmp = mainGo.AddComponent<TextMeshProUGUI>();
            if (fontAssetOverride != null) mainTmp.font = fontAssetOverride;
            mainTmp.text = text;
            mainTmp.fontSize = fontSize;
            mainTmp.fontStyle = FontStyles.Bold;
            mainTmp.alignment = TextAlignmentOptions.Center;
            mainTmp.characterSpacing = letterSpacing;
            mainTmp.textWrappingMode = TextWrappingModes.NoWrap;
            mainTmp.extraPadding = true;
            mainTmp.raycastTarget = false;

            if (outlineThickness > 0.001f && mainTmp.fontSharedMaterial != null)
            {
                mainTmp.color = Color.white;
                if (bottomGradientColor.HasValue)
                {
                    mainTmp.enableVertexGradient = true;
                    mainTmp.colorGradient = new VertexGradient(
                        faceColor,
                        faceColor,
                        bottomGradientColor.Value,
                        bottomGradientColor.Value
                    );
                }
                else
                {
                    mainTmp.color = faceColor;
                }

                mainTmp.fontMaterial = new Material(mainTmp.fontSharedMaterial);
                mainTmp.outlineColor = outlineColor;
                mainTmp.outlineWidth = outlineThickness;
            }
            else
            {
                SettingsUIThemeBuilder.ApplyReadableFontStyle(mainTmp, Color.white, 0f);
            }
        }

        private static void CreateShadowedLabel(
            Transform parent,
            string name,
            string text,
            float fontSize,
            FontStyles style,
            Color color,
            TextAlignmentOptions alignment,
            Vector2 shadowOffset,
            float letterSpacing = 0f)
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
            mainTmp.characterSpacing = letterSpacing;
            mainTmp.textWrappingMode = TextWrappingModes.NoWrap;
            mainTmp.overflowMode = TextOverflowModes.Ellipsis;
            mainTmp.raycastTarget = false;
            SettingsUIThemeBuilder.ApplyReadableFontStyle(mainTmp, Color.white, 0f);
        }

        private static void ConfigureWoodenButtonTint(Button btn, Image targetImg)
        {
            btn.targetGraphic = targetImg;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = SettingsUIThemeBuilder.ButtonHoverTint;
            cb.pressedColor = new Color(0.88f, 0.80f, 0.74f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.65f, 0.60f, 0.55f, 0.75f);
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
        }

        private void FitContainerToViewport()
        {
            if (contentContainer == null) return;
            RectTransform rootRt = GetComponent<RectTransform>();
            if (rootRt == null) return;

            Vector2 viewSize = rootRt.rect.size;
            if (viewSize.x <= 1f || viewSize.y <= 1f) return;

            lastViewportSize = viewSize;

            // Factor in wide title banner (~740px) so headers never clip on portrait mobile screens
            Vector2 fitBounds = new Vector2(Mathf.Max(baseContentSize.x, 740f), baseContentSize.y);
            SettingsUIThemeBuilder.FitModalToViewport(contentContainer, rootRt, fitBounds, 16f, 16f, 0.36f);
        }

        private static Transform FindChildRecursive(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName) return child;
                Transform nested = FindChildRecursive(child, targetName);
                if (nested != null) return nested;
            }
            return null;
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

        #endregion
    }
}
