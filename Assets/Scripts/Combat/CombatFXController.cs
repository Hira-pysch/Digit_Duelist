using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Random = UnityEngine.Random;

namespace DigitDuelist
{
    /// <summary>
    /// Spawns dynamic floating combat text, manages camera impact shake,
    /// and triggers combat hit particle / flash effects.
    /// </summary>
    public class CombatFXController : MonoBehaviour
    {
        public static CombatFXController Instance { get; private set; }

        [Header("Camera Shake & Action Cam")]
        [SerializeField] private Camera targetCamera;
        private Vector3 originalCamPos;
        private float originalFOV = 48f;
        private Coroutine shakeCoroutine;
        private Coroutine zoomCoroutine;

        [Header("Damage Hit Indicator")]
        [SerializeField] private float damagePopupDuration = 1.05f;
        [SerializeField] private float critPopupDuration = 1.25f;
        [SerializeField] private float damageRisePixels = 68f;

        private RectTransform popupLayerRect;
        private Canvas popupParentCanvas;
        private readonly List<GameObject> activePopups = new List<GameObject>();

        private struct ActiveLaneEntry
        {
            public float yPos;
            public float expireTime;
        }

        // Lane indices: 0 = Left (Player), 1 = Center, 2 = Right (Enemy)
        private readonly List<ActiveLaneEntry>[] laneEntries = new List<ActiveLaneEntry>[]
        {
            new List<ActiveLaneEntry>(),
            new List<ActiveLaneEntry>(),
            new List<ActiveLaneEntry>()
        };

        private static TMP_FontAsset cachedDamageFont;
        private static TMP_FontAsset cachedLabelFont;
        private static bool fontsAttemptedLoad;
        private static Sprite roundedPillFillSprite;
        private static Sprite roundedPillBorderSprite;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) Destroy(this);

            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (targetCamera != null)
            {
                originalCamPos = targetCamera.transform.localPosition;
                originalFOV = targetCamera.fieldOfView;
            }
        }

        private void Start()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (targetCamera != null)
            {
                originalCamPos = targetCamera.transform.localPosition;
                originalFOV = targetCamera.fieldOfView;
            }
        }

        /// <summary>
        /// Clears any currently floating combat popups (e.g., when starting a fresh duel).
        /// </summary>
        public void ClearFloatingPopups()
        {
            for (int i = activePopups.Count - 1; i >= 0; i--)
            {
                if (activePopups[i] != null)
                {
                    Destroy(activePopups[i]);
                }
            }
            activePopups.Clear();

            for (int i = 0; i < laneEntries.Length; i++)
            {
                laneEntries[i].Clear();
            }
        }

        /// <summary>
        /// Spawns a high-contrast, screen-space RPG damage hit indicator when the player hits
        /// the enemy or takes a hit. Renders above HUD plates with crisp pill framing, clear
        /// color coding, optional CRIT kicker, and integrated defense-block readout.
        /// </summary>
        public void SpawnDamageIndicator(
            Vector3 targetWorldPos,
            int damageAmount,
            bool isPlayerTarget,
            bool isCritical = false,
            int blockedByDefense = 0)
        {
            int clampedDamage = Mathf.Max(0, damageAmount);
            int clampedBlocked = Mathf.Max(0, blockedByDefense);

            // Spawn at upper-torso / shoulder height, nudged slightly inward toward the clash
            // so the badge sits cleanly in view right below the character's HP bar.
            float inwardOffsetX = isPlayerTarget ? 0.35f : -0.35f;
            Vector3 anchorWorld = targetWorldPos + new Vector3(inwardOffsetX, 1.65f, 0f);

            string kickerText = isCritical ? "CRITICAL!" : null;
            string mainText = $"-{clampedDamage}";
            string subText = clampedBlocked > 0 ? $"BLOCKED {clampedBlocked}" : null;

            Color bgColor;
            Color borderColor;
            Color mainColor;
            Color kickerColor = new Color(1f, 0.88f, 0.32f, 1f);
            Color subColor = new Color(0.55f, 0.88f, 1f, 1f);

            if (isPlayerTarget)
            {
                // Player taking damage: deep crimson-charcoal badge + bright coral-red number
                bgColor = new Color(0.14f, 0.05f, 0.06f, 0.88f);
                borderColor = new Color(1f, 0.32f, 0.32f, 0.96f);
                mainColor = new Color(1f, 0.44f, 0.44f, 1f);
            }
            else if (isCritical)
            {
                // Critical strike on enemy: rich espresso badge + bright gold border & gold number
                bgColor = new Color(0.14f, 0.09f, 0.03f, 0.90f);
                borderColor = new Color(1f, 0.82f, 0.22f, 1f);
                mainColor = new Color(1f, 0.92f, 0.38f, 1f);
            }
            else
            {
                // Standard strike on enemy: dark charcoal-espresso badge + warm amber rim + crisp white number
                bgColor = new Color(0.09f, 0.07f, 0.11f, 0.86f);
                borderColor = new Color(1f, 0.62f, 0.24f, 0.95f);
                mainColor = Color.white;
            }

            float nudgeDirX = isPlayerTarget ? -22f : 22f;
            float duration = isCritical ? critPopupDuration : damagePopupDuration;

            StartCoroutine(ScreenSpacePopupRoutine(
                anchorWorld,
                mainText,
                mainColor,
                isCritical ? 52f : 44f,
                bgColor,
                borderColor,
                kickerText,
                kickerColor,
                subText,
                subColor,
                isCritical,
                isDamageBadge: true,
                horizontalDriftPx: nudgeDirX,
                risePx: isCritical ? damageRisePixels * 1.15f : damageRisePixels,
                duration: duration));
        }

        /// <summary>
        /// Spawns floating combat/XP/status text projected into screen space above gameplay HUD
        /// so it never clips behind health bars or renders missing-glyph emoji boxes.
        /// </summary>
        public void SpawnFloatingText(Vector3 worldPos, string text, Color color, float size = 4.5f, bool isCritical = false)
        {
            string cleanText = MilestoneRewardThemeBuilder.StripMissingGlyphEmojis(text);
            if (string.IsNullOrEmpty(cleanText)) return;

            // Convert legacy 3D font-size scale (~3.8 - 6.0) into crisp UI point sizes (~22 - 34pt)
            float uiFontSize = Mathf.Clamp(size * 5.6f, 20f, 36f);
            if (isCritical) uiFontSize *= 1.12f;

            Color bgColor = new Color(0.08f, 0.07f, 0.11f, 0.80f);
            Color borderColor = new Color(color.r, color.g, color.b, 0.85f);
            float duration = isCritical ? 1.2f : 0.95f;

            StartCoroutine(ScreenSpacePopupRoutine(
                worldPos + Vector3.up * 1.85f,
                cleanText,
                color,
                uiFontSize,
                bgColor,
                borderColor,
                kickerText: null,
                kickerColor: Color.white,
                subText: null,
                subColor: Color.white,
                isCritical: isCritical,
                isDamageBadge: false,
                horizontalDriftPx: Random.Range(-14f, 14f),
                risePx: isCritical ? 76f : 58f,
                duration: duration));
        }

        private IEnumerator ScreenSpacePopupRoutine(
            Vector3 anchorWorldPos,
            string mainText,
            Color mainColor,
            float mainFontSize,
            Color bgColor,
            Color borderColor,
            string kickerText,
            Color kickerColor,
            string subText,
            Color subColor,
            bool isCritical,
            bool isDamageBadge,
            float horizontalDriftPx,
            float risePx,
            float duration)
        {
            RectTransform layer = EnsurePopupLayer();
            if (layer == null) yield break;

            EnsureVisualAssetsLoaded();

            Camera cam = targetCamera != null ? targetCamera : Camera.main;
            if (cam == null) yield break;

            Camera uiCam = (popupParentCanvas != null && popupParentCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                ? popupParentCanvas.worldCamera
                : null;

            Vector2 screenPos = RectTransformUtility.WorldToScreenPoint(cam, anchorWorldPos);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screenPos, uiCam, out Vector2 startCanvasPos))
            {
                yield break;
            }

            // Responsive scaling across desktop, tablet, and portrait mobile viewports
            float layerW = layer.rect.width > 100f ? layer.rect.width : 1920f;
            float layerH = layer.rect.height > 100f ? layer.rect.height : 1080f;
            float responsiveScale = Mathf.Clamp(layerW / 1920f, 0.68f, 1.08f);

            // Prevent overlapping popups in the same horizontal lane (Player / Center / Enemy)
            int laneIndex = startCanvasPos.x < -120f ? 0 : (startCanvasPos.x > 120f ? 2 : 1);
            float minVerticalGap = (isDamageBadge ? 74f : 54f) * responsiveScale;
            startCanvasPos.y = ResolveNonOverlappingLaneY(laneIndex, startCanvasPos.y, minVerticalGap, isDamageBadge);

            // Clamp inside safe visible viewport bounds
            float halfW = layerW * 0.5f;
            float halfH = layerH * 0.5f;
            float marginX = Mathf.Min(150f * responsiveScale, halfW * 0.35f);
            float marginY = Mathf.Min(90f * responsiveScale, halfH * 0.25f);
            startCanvasPos.x = Mathf.Clamp(startCanvasPos.x, -halfW + marginX, halfW - marginX);
            startCanvasPos.y = Mathf.Clamp(startCanvasPos.y, -halfH + marginY, halfH - marginY);

            // Build clean screen-space pill popup
            GameObject popupGo = new GameObject(isDamageBadge ? "DamageHitIndicator" : "CombatFloatingPopup", typeof(RectTransform));
            popupGo.transform.SetParent(layer, false);
            popupGo.transform.SetAsLastSibling();
            activePopups.Add(popupGo);

            RectTransform rootRt = popupGo.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.anchoredPosition = startCanvasPos;

            CanvasGroup cg = popupGo.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // Soft drop shadow behind pill
            GameObject shadowGo = new GameObject("PillShadow", typeof(RectTransform));
            shadowGo.transform.SetParent(popupGo.transform, false);
            RectTransform shadowRt = shadowGo.GetComponent<RectTransform>();
            shadowRt.anchorMin = Vector2.zero;
            shadowRt.anchorMax = Vector2.one;
            shadowRt.offsetMin = new Vector2(-4f, -8f);
            shadowRt.offsetMax = new Vector2(4f, 2f);
            Image shadowImg = shadowGo.AddComponent<Image>();
            shadowImg.sprite = roundedPillFillSprite;
            shadowImg.type = Image.Type.Sliced;
            shadowImg.color = new Color(0f, 0f, 0f, 0.42f);
            shadowImg.raycastTarget = false;

            // Dark translucent rounded pill fill
            GameObject bgGo = new GameObject("PillBackground", typeof(RectTransform));
            bgGo.transform.SetParent(popupGo.transform, false);
            RectTransform bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.sprite = roundedPillFillSprite;
            bgImg.type = Image.Type.Sliced;
            bgImg.color = bgColor;
            bgImg.raycastTarget = false;

            // Crisp colored rim border
            GameObject borderGo = new GameObject("PillBorder", typeof(RectTransform));
            borderGo.transform.SetParent(popupGo.transform, false);
            RectTransform borderRt = borderGo.GetComponent<RectTransform>();
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = Vector2.zero;
            borderRt.offsetMax = Vector2.zero;
            Image borderImg = borderGo.AddComponent<Image>();
            borderImg.sprite = roundedPillBorderSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;

            // Measure content lines so the pill fits tightly and cleanly
            bool hasKicker = !string.IsNullOrEmpty(kickerText);
            bool hasSub = !string.IsNullOrEmpty(subText);

            TMP_FontAsset mainFont = isDamageBadge
                ? (cachedDamageFont != null ? cachedDamageFont : cachedLabelFont)
                : (cachedLabelFont != null ? cachedLabelFont : cachedDamageFont);
            TMP_FontAsset accentFont = cachedLabelFont != null ? cachedLabelFont : cachedDamageFont;

            float kickerHeight = hasKicker ? 20f : 0f;
            float subHeight = hasSub ? 20f : 0f;
            float mainHeight = isDamageBadge ? (isCritical ? 54f : 46f) : Mathf.Max(30f, mainFontSize * 1.25f);

            // Create main text (with crisp dark drop shadow behind it)
            TextMeshProUGUI mainTmp = CreatePopupText(
                popupGo.transform,
                "MainText",
                mainText,
                mainFont,
                mainFontSize,
                mainColor,
                isDamageBadge ? 1.0f : 0.4f,
                out TextMeshProUGUI mainShadowTmp);

            Vector2 preferredMain = mainTmp.GetPreferredValues(mainText);
            float maxAllowedWidth = Mathf.Min(540f, layerW * 0.55f);
            if (preferredMain.x > maxAllowedWidth)
            {
                mainTmp.textWrappingMode = TextWrappingModes.Normal;
                if (mainShadowTmp != null) mainShadowTmp.textWrappingMode = TextWrappingModes.Normal;
                preferredMain = mainTmp.GetPreferredValues(mainText, maxAllowedWidth, 0f);
                mainHeight = Mathf.Max(mainHeight, preferredMain.y + 4f);
            }

            float contentWidth = preferredMain.x;

            TextMeshProUGUI kickerTmp = null;
            TextMeshProUGUI kickerShadowTmp = null;
            if (hasKicker)
            {
                kickerTmp = CreatePopupText(popupGo.transform, "KickerText", kickerText, accentFont, 15.5f, kickerColor, 1.8f, out kickerShadowTmp);
                contentWidth = Mathf.Max(contentWidth, kickerTmp.GetPreferredValues(kickerText).x);
            }

            TextMeshProUGUI subTmp = null;
            TextMeshProUGUI subShadowTmp = null;
            if (hasSub)
            {
                subTmp = CreatePopupText(popupGo.transform, "SubText", subText, accentFont, 14.5f, subColor, 1.0f, out subShadowTmp);
                contentWidth = Mathf.Max(contentWidth, subTmp.GetPreferredValues(subText).x);
            }

            float padX = isDamageBadge ? 24f : 18f;
            float padY = isDamageBadge ? 10f : 8f;
            float gap = 2f;
            float totalContentHeight = mainHeight
                + (hasKicker ? kickerHeight + gap : 0f)
                + (hasSub ? subHeight + gap : 0f);

            float pillWidth = Mathf.Max(isDamageBadge ? 104f : 86f, contentWidth + padX * 2f);
            float pillHeight = totalContentHeight + padY * 2f;
            rootRt.sizeDelta = new Vector2(pillWidth, pillHeight);

            // Stack lines vertically inside pill from top to bottom
            float cursorTop = totalContentHeight * 0.5f;
            if (hasKicker && kickerTmp != null)
            {
                float yCenter = cursorTop - kickerHeight * 0.5f;
                PositionPopupTextPair(kickerTmp, kickerShadowTmp, new Vector2(0f, yCenter), new Vector2(pillWidth - 16f, kickerHeight), new Vector2(0f, -1.5f));
                cursorTop -= (kickerHeight + gap);
            }

            {
                float yCenter = cursorTop - mainHeight * 0.5f;
                PositionPopupTextPair(mainTmp, mainShadowTmp, new Vector2(0f, yCenter), new Vector2(pillWidth - 16f, mainHeight), new Vector2(0f, isDamageBadge ? -2.5f : -2f));
                cursorTop -= (mainHeight + gap);
            }

            if (hasSub && subTmp != null)
            {
                float yCenter = cursorTop - subHeight * 0.5f;
                PositionPopupTextPair(subTmp, subShadowTmp, new Vector2(0f, yCenter), new Vector2(pillWidth - 16f, subHeight), new Vector2(0f, -1.5f));
            }

            // Register in lane tracker so subsequent popups stagger cleanly
            laneEntries[laneIndex].Add(new ActiveLaneEntry
            {
                yPos = startCanvasPos.y,
                expireTime = Time.time + duration * 0.72f
            });

            // Animate: crisp impact pop -> readable full-opacity float -> smooth fade out
            bool calmMotion = SettingsManager.Instance != null && SettingsManager.Instance.ReduceScreenEffects;
            float peakScale = calmMotion ? 1.05f : (isCritical ? 1.26f : (isDamageBadge ? 1.16f : 1.10f));
            Vector2 endCanvasPos = startCanvasPos + new Vector2(horizontalDriftPx * responsiveScale, risePx * responsiveScale);

            float elapsed = 0f;
            while (elapsed < duration && popupGo != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Smooth upward float with fast initial launch
                float moveEase = 1f - Mathf.Pow(1f - t, 2.4f);
                rootRt.anchoredPosition = Vector2.LerpUnclamped(startCanvasPos, endCanvasPos, moveEase);

                // Punch scale on impact, settle cleanly to 1.0 so the number stays rock-steady while reading
                float scaleFactor;
                if (t < 0.13f)
                {
                    float pt = t / 0.13f;
                    scaleFactor = Mathf.Lerp(0.55f, peakScale, Mathf.Sin(pt * Mathf.PI * 0.5f));
                }
                else if (t < 0.28f)
                {
                    float st = (t - 0.13f) / 0.15f;
                    scaleFactor = Mathf.Lerp(peakScale, 1f, Mathf.SmoothStep(0f, 1f, st));
                }
                else
                {
                    scaleFactor = 1f;
                }
                rootRt.localScale = Vector3.one * (responsiveScale * scaleFactor);

                // Hold full 100% opacity for the first 68% so kids have plenty of time to read
                if (t > 0.68f)
                {
                    float fadeT = (t - 0.68f) / 0.32f;
                    cg.alpha = 1f - (fadeT * fadeT);
                }
                else
                {
                    cg.alpha = 1f;
                }

                yield return null;
            }

            if (popupGo != null)
            {
                activePopups.Remove(popupGo);
                Destroy(popupGo);
            }
        }

        private float ResolveNonOverlappingLaneY(int laneIndex, float desiredY, float minGap, bool prioritizeExactSpot)
        {
            List<ActiveLaneEntry> entries = laneEntries[laneIndex];
            float now = Time.time;

            // Prune expired lane entries
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (entries[i].expireTime <= now)
                {
                    entries.RemoveAt(i);
                }
            }

            if (entries.Count == 0) return desiredY;

            // Check for collision against active entries in this lane and step upward cleanly
            float candidateY = desiredY;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                bool collides = false;
                for (int i = 0; i < entries.Count; i++)
                {
                    if (Mathf.Abs(candidateY - entries[i].yPos) < minGap)
                    {
                        collides = true;
                        break;
                    }
                }

                if (!collides) break;

                // Damage badges nudge slightly downward if something is already above; secondary popups stack upward
                candidateY += prioritizeExactSpot ? -minGap : minGap;
            }

            return candidateY;
        }

        private RectTransform EnsurePopupLayer()
        {
            if (popupLayerRect != null && popupLayerRect.gameObject != null)
            {
                popupParentCanvas = popupLayerRect.GetComponentInParent<Canvas>();
                popupLayerRect.SetAsLastSibling();
                return popupLayerRect;
            }

            Transform targetParent = null;

            // Prefer Parenting inside Gameplay_Panel so popups automatically sit ABOVE health bars/HUD
            // and automatically hide behind Pause, Victory, Defeat, Upgrade modals, and Brightness overlay.
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            foreach (Canvas c in canvases)
            {
                if (c == null) continue;
                Transform gp = FindChildRecursive(c.transform, "Gameplay_Panel");
                if (gp != null)
                {
                    targetParent = gp;
                    popupParentCanvas = c;
                    break;
                }
            }

            if (targetParent == null)
            {
                Canvas fallbackCanvas = FindAnyObjectByType<Canvas>();
                if (fallbackCanvas == null) return null;
                targetParent = fallbackCanvas.transform;
                popupParentCanvas = fallbackCanvas;
            }

            Transform existing = targetParent.Find("CombatPopupLayer");
            GameObject layerGo;
            if (existing != null)
            {
                layerGo = existing.gameObject;
            }
            else
            {
                layerGo = new GameObject("CombatPopupLayer", typeof(RectTransform), typeof(CanvasGroup));
                layerGo.transform.SetParent(targetParent, false);
            }

            RectTransform rt = layerGo.GetComponent<RectTransform>();
            if (rt == null) rt = layerGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;

            CanvasGroup cg = layerGo.GetComponent<CanvasGroup>();
            if (cg == null) cg = layerGo.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            rt.SetAsLastSibling();
            popupLayerRect = rt;
            return popupLayerRect;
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

        private static TextMeshProUGUI CreatePopupText(
            Transform parent,
            string name,
            string text,
            TMP_FontAsset font,
            float fontSize,
            Color color,
            float charSpacing,
            out TextMeshProUGUI shadowOut)
        {
            GameObject shadowGo = new GameObject($"{name}_Shadow", typeof(RectTransform));
            shadowGo.transform.SetParent(parent, false);
            TextMeshProUGUI shadowTmp = shadowGo.AddComponent<TextMeshProUGUI>();
            if (font != null) shadowTmp.font = font;
            shadowTmp.text = text;
            shadowTmp.fontSize = fontSize;
            shadowTmp.fontStyle = FontStyles.Bold;
            shadowTmp.characterSpacing = charSpacing;
            shadowTmp.alignment = TextAlignmentOptions.Center;
            shadowTmp.textWrappingMode = TextWrappingModes.NoWrap;
            shadowTmp.extraPadding = true;
            shadowTmp.color = new Color(0f, 0f, 0f, 0.85f);
            shadowTmp.raycastTarget = false;
            shadowOut = shadowTmp;

            GameObject mainGo = new GameObject(name, typeof(RectTransform));
            mainGo.transform.SetParent(parent, false);
            TextMeshProUGUI mainTmp = mainGo.AddComponent<TextMeshProUGUI>();
            if (font != null) mainTmp.font = font;
            mainTmp.text = text;
            mainTmp.fontSize = fontSize;
            mainTmp.fontStyle = FontStyles.Bold;
            mainTmp.characterSpacing = charSpacing;
            mainTmp.alignment = TextAlignmentOptions.Center;
            mainTmp.textWrappingMode = TextWrappingModes.NoWrap;
            mainTmp.extraPadding = true;
            mainTmp.color = color;
            mainTmp.raycastTarget = false;

            return mainTmp;
        }

        private static void PositionPopupTextPair(
            TextMeshProUGUI mainTmp,
            TextMeshProUGUI shadowTmp,
            Vector2 centerPos,
            Vector2 size,
            Vector2 shadowOffset)
        {
            if (shadowTmp != null)
            {
                RectTransform sRt = shadowTmp.rectTransform;
                sRt.anchorMin = new Vector2(0.5f, 0.5f);
                sRt.anchorMax = new Vector2(0.5f, 0.5f);
                sRt.pivot = new Vector2(0.5f, 0.5f);
                sRt.anchoredPosition = centerPos + shadowOffset;
                sRt.sizeDelta = size;
            }

            if (mainTmp != null)
            {
                RectTransform mRt = mainTmp.rectTransform;
                mRt.anchorMin = new Vector2(0.5f, 0.5f);
                mRt.anchorMax = new Vector2(0.5f, 0.5f);
                mRt.pivot = new Vector2(0.5f, 0.5f);
                mRt.anchoredPosition = centerPos;
                mRt.sizeDelta = size;
            }
        }

        private static void EnsureVisualAssetsLoaded()
        {
            if (!fontsAttemptedLoad)
            {
                fontsAttemptedLoad = true;
                cachedDamageFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF");
                cachedLabelFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF");
                if (cachedLabelFont == null)
                {
                    cachedLabelFont = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
                }
            }

            if (roundedPillFillSprite == null)
            {
                roundedPillFillSprite = CreateRoundedPillSprite(borderOnly: false);
            }

            if (roundedPillBorderSprite == null)
            {
                roundedPillBorderSprite = CreateRoundedPillSprite(borderOnly: true);
            }
        }

        private static Sprite CreateRoundedPillSprite(bool borderOnly)
        {
            const int size = 64;
            const float radius = 18f;
            const float strokeWidth = 2.6f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = borderOnly ? "Proc_CombatPillBorder" : "Proc_CombatPillFill",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            Vector2 halfBox = new Vector2(half - radius - 1f, half - radius - 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(Mathf.Abs(x - half), Mathf.Abs(y - half)) - halfBox;
                    float dist = new Vector2(Mathf.Max(p.x, 0f), Mathf.Max(p.y, 0f)).magnitude + Mathf.Min(Mathf.Max(p.x, p.y), 0f) - radius;

                    float alpha;
                    if (borderOnly)
                    {
                        float outerMask = Mathf.Clamp01(0.75f - dist);
                        float innerMask = Mathf.Clamp01(0.75f - (dist + strokeWidth));
                        alpha = Mathf.Clamp01(outerMask - innerMask);
                    }
                    else
                    {
                        alpha = Mathf.Clamp01(0.75f - dist);
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(20f, 20f, 20f, 20f));
        }

        /// <summary>
        /// Triggers a punchy screen shake on the main camera.
        /// </summary>
        public void ShakeCamera(float intensity = 0.25f, float duration = 0.2f)
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            SettingsManager sm = SettingsManager.Instance;
            if (sm != null)
            {
                if (sm.ReduceFlashing) intensity *= 0.35f; // Softer calm bump
                if (sm.ReduceScreenEffects) intensity *= 0.5f;
                if (intensity <= 0.01f) return;
            }

            if (shakeCoroutine != null)
            {
                StopCoroutine(shakeCoroutine);
                targetCamera.transform.localPosition = originalCamPos;
            }
            else
            {
                originalCamPos = targetCamera.transform.localPosition;
            }

            shakeCoroutine = StartCoroutine(ShakeCameraRoutine(intensity, duration));
        }

        private IEnumerator ShakeCameraRoutine(float intensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float currentIntensity = Mathf.Lerp(intensity, 0f, elapsed / duration);
                Vector3 offset = Random.insideUnitSphere * currentIntensity;
                offset.z = 0f; // Keep camera plane steady in 2.5D view
                targetCamera.transform.localPosition = originalCamPos + offset;
                yield return null;
            }

            targetCamera.transform.localPosition = originalCamPos;
            shakeCoroutine = null;
        }

        /// <summary>
        /// Zooms the camera in momentarily and punches FOV during critical strikes or finishers.
        /// </summary>
        public void TriggerActionCamZoom(float duration = 0.32f, float targetFOV = 38f)
        {
            if (targetCamera == null) targetCamera = Camera.main;
            if (targetCamera == null) return;

            // When Reduce Screen Effects is enabled, avoid disorienting FOV punches
            SettingsManager sm = SettingsManager.Instance;
            if (sm != null && sm.ReduceScreenEffects) return;

            if (zoomCoroutine != null)
            {
                StopCoroutine(zoomCoroutine);
                targetCamera.fieldOfView = originalFOV;
            }

            zoomCoroutine = StartCoroutine(ActionCamZoomRoutine(duration, targetFOV));
        }

        private IEnumerator ActionCamZoomRoutine(float duration, float targetFOV)
        {
            float startFOV = originalFOV > 0 ? originalFOV : targetCamera.fieldOfView;
            float halfTime = duration * 0.45f;
            float elapsed = 0f;

            while (elapsed < halfTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / halfTime;
                targetCamera.fieldOfView = Mathf.Lerp(startFOV, targetFOV, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            elapsed = 0f;
            float returnTime = duration * 0.55f;
            while (elapsed < returnTime)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = elapsed / returnTime;
                targetCamera.fieldOfView = Mathf.Lerp(targetFOV, startFOV, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            targetCamera.fieldOfView = startFOV;
            zoomCoroutine = null;
        }

        /// <summary>
        /// Emits a dynamic radial spark particle burst on weapon or magic impact.
        /// </summary>
        public void SpawnHitSparks(Vector3 worldPos, Color color, int count = 16)
        {
            SettingsManager sm = SettingsManager.Instance;
            if (sm != null && sm.ReduceFlashing)
            {
                count = Mathf.Min(count, 8); // Gentle reduced sparks
            }
            StartCoroutine(HitSparksRoutine(worldPos, color, count));
        }

        private IEnumerator HitSparksRoutine(Vector3 worldPos, Color color, int count)
        {
            GameObject sparksRoot = new GameObject("HitSparksBurst");
            sparksRoot.transform.position = worldPos;

            // Generate small glowing spark fragments flying radially outward
            List<Transform> sparkBits = new List<Transform>();
            List<Vector3> velocities = new List<Vector3>();

            Material sparkMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default") ?? Shader.Find("Mobile/Particles/Additive"));
            if (sparkMat.HasProperty("_BaseColor")) sparkMat.SetColor("_BaseColor", color);
            else if (sparkMat.HasProperty("_Color")) sparkMat.color = color;

            for (int i = 0; i < count; i++)
            {
                GameObject bit = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bit.transform.SetParent(sparksRoot.transform, false);
                bit.transform.localScale = Vector3.one * Random.Range(0.08f, 0.16f);

                // Strip collider
                Collider col = bit.GetComponent<Collider>();
                if (col != null) Destroy(col);

                Renderer r = bit.GetComponent<Renderer>();
                if (r != null) r.material = sparkMat;

                sparkBits.Add(bit.transform);

                // Radial 3D velocity outward with bias towards camera/vertical
                Vector3 randDir = Random.insideUnitSphere.normalized;
                randDir.y = Mathf.Abs(randDir.y) * 1.2f + 0.3f;
                float speed = Random.Range(3.5f, 7.5f);
                velocities.Add(randDir * speed);
            }

            float duration = 0.35f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                float gravity = -9.8f * Time.deltaTime;

                for (int i = 0; i < sparkBits.Count; i++)
                {
                    if (sparkBits[i] == null) continue;
                    Vector3 vel = velocities[i];
                    vel.y += gravity;
                    velocities[i] = vel;

                    sparkBits[i].position += vel * Time.deltaTime;
                    sparkBits[i].localScale = Vector3.one * Mathf.Lerp(0.12f, 0.01f, t);
                    sparkBits[i].Rotate(Random.Range(200f, 600f) * Time.deltaTime, Random.Range(200f, 600f) * Time.deltaTime, 0f);
                }

                yield return null;
            }

            Destroy(sparksRoot);
        }

        /// <summary>
        /// Spawns a glowing math magic projectile that arcs from caster to target before exploding.
        /// </summary>
        public void SpawnSpellProjectile(Vector3 startPos, Vector3 targetPos, Color glowColor, System.Action onImpactCallback)
        {
            StartCoroutine(SpellProjectileRoutine(startPos, targetPos, glowColor, onImpactCallback));
        }

        private IEnumerator SpellProjectileRoutine(Vector3 startPos, Vector3 targetPos, Color glowColor, System.Action onImpactCallback)
        {
            GameObject proj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            proj.name = "MathSpellProjectile";
            proj.transform.position = startPos;
            proj.transform.localScale = Vector3.one * 0.32f;

            Collider col = proj.GetComponent<Collider>();
            if (col != null) Destroy(col);

            // Glowing material
            Material projMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Mobile/Particles/Additive") ?? Shader.Find("Sprites/Default"));
            if (projMat.HasProperty("_BaseColor")) projMat.SetColor("_BaseColor", glowColor);
            else if (projMat.HasProperty("_Color")) projMat.color = glowColor;

            Renderer r = proj.GetComponent<Renderer>();
            if (r != null) r.material = projMat;

            // Trail
            TrailRenderer trail = proj.AddComponent<TrailRenderer>();
            trail.material = projMat;
            trail.startWidth = 0.22f;
            trail.endWidth = 0.02f;
            trail.time = 0.22f;
            trail.startColor = glowColor;
            trail.endColor = new Color(glowColor.r, glowColor.g, glowColor.b, 0f);

            float flightDuration = 0.28f;
            float elapsed = 0f;
            float arcHeight = 1.1f;

            while (elapsed < flightDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / flightDuration;

                Vector3 current = Vector3.Lerp(startPos, targetPos, t);
                current.y += Mathf.Sin(t * Mathf.PI) * arcHeight;
                proj.transform.position = current;

                yield return null;
            }

            // On Impact:
            SpawnHitSparks(targetPos, glowColor, 18);
            ShakeCamera(0.2f, 0.18f);
            onImpactCallback?.Invoke();

            Destroy(proj);
        }
    }
}
