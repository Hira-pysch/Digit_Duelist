using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DigitDuelist
{
    public enum ScoreTier
    {
        Bronze = 0,
        Silver = 1,
        Gold = 2
    }

    /// <summary>
    /// Configurable visual profile for a single score tier (Bronze, Silver, or Gold).
    /// Supports custom Inspector badge sprites while providing procedural pixel-RPG fallbacks.
    /// </summary>
    [Serializable]
    public struct ScoreTierVisualProfile
    {
        public ScoreTier tier;
        public Color gradientTopColor;
        public Color gradientBottomColor;
        public Color borderRimColor;
        public Color outerStrokeColor;
        public Color glowColor;
        public Color scoreTextTopColor;
        public Color scoreTextBottomColor;
        public Color labelTintColor;
        public Sprite customBadgeSprite;

        [Range(0f, 1f)] public float glowMinAlpha;
        [Range(0f, 1f)] public float glowMaxAlpha;
        public float glowPulseSpeed;
        [Range(0f, 1f)] public float shimmerOpacity;
    }

    /// <summary>
    /// Optional ScriptableObject allowing designers to customize Bronze / Silver / Gold
    /// score thresholds, colors, glow intensities, and badge sprites in the Unity Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "ScoreTierConfig", menuName = "Digit Duelist/UI/Score Tier Config")]
    public class ScoreTierConfig : ScriptableObject
    {
        [Header("Score Thresholds")]
        [Tooltip("Minimum score required for Silver Tier (scores below this are Bronze).")]
        [SerializeField] private int silverThreshold = 1000;

        [Tooltip("Minimum score required for Gold Tier.")]
        [SerializeField] private int goldThreshold = 5000;

        [Header("Tier Visual Profiles")]
        [SerializeField] private ScoreTierVisualProfile bronzeProfile = ScoreTierStyler.DefaultBronzeProfile;
        [SerializeField] private ScoreTierVisualProfile silverProfile = ScoreTierStyler.DefaultSilverProfile;
        [SerializeField] private ScoreTierVisualProfile goldProfile = ScoreTierStyler.DefaultGoldProfile;

        public int SilverThreshold => Mathf.Max(1, silverThreshold);
        public int GoldThreshold => Mathf.Max(SilverThreshold + 1, goldThreshold);
        public ScoreTierVisualProfile BronzeProfile => bronzeProfile;
        public ScoreTierVisualProfile SilverProfile => silverProfile;
        public ScoreTierVisualProfile GoldProfile => goldProfile;

        public ScoreTier EvaluateTier(int score)
        {
            if (score >= GoldThreshold) return ScoreTier.Gold;
            if (score >= SilverThreshold) return ScoreTier.Silver;
            return ScoreTier.Bronze;
        }

        public ScoreTierVisualProfile GetProfile(ScoreTier tier)
        {
            switch (tier)
            {
                case ScoreTier.Gold: return goldProfile;
                case ScoreTier.Silver: return silverProfile;
                default: return bronzeProfile;
            }
        }
    }

    /// <summary>
    /// Shared Bronze / Silver / Gold score-tier styling utility for both the PRACTICE BREAK
    /// highlight banner and the top-center gameplay Score HUD pill.
    /// Generates crisp 9-slice metallic gradient banners, soft radial glows, diagonal shimmer
    /// sweeps, and pixel-RPG medal/trophy sprites with zero missing-glyph Unicode emojis.
    /// </summary>
    public static class ScoreTierStyler
    {
        public const int DefaultSilverThreshold = 1000;
        public const int DefaultGoldThreshold = 5000;

        public static readonly ScoreTierVisualProfile DefaultBronzeProfile = new ScoreTierVisualProfile
        {
            tier = ScoreTier.Bronze,
            gradientTopColor = Hex("#A66A38"),
            gradientBottomColor = Hex("#6E4320"),
            borderRimColor = Hex("#E0A973"),
            outerStrokeColor = Hex("#351B09"),
            glowColor = new Color(224f / 255f, 169f / 255f, 115f / 255f, 1f),
            scoreTextTopColor = Hex("#FFF6E8"),
            scoreTextBottomColor = Hex("#F4CFA4"),
            labelTintColor = Hex("#FFEAD0"),
            customBadgeSprite = null,
            glowMinAlpha = 0.22f,
            glowMaxAlpha = 0.38f,
            glowPulseSpeed = 1.8f,
            shimmerOpacity = 0.14f
        };

        public static readonly ScoreTierVisualProfile DefaultSilverProfile = new ScoreTierVisualProfile
        {
            tier = ScoreTier.Silver,
            gradientTopColor = Hex("#B8C2CC"),
            gradientBottomColor = Hex("#6E7B8B"),
            borderRimColor = Hex("#E6EDF3"),
            outerStrokeColor = Hex("#222A36"),
            glowColor = new Color(196f / 255f, 214f / 255f, 232f / 255f, 1f),
            scoreTextTopColor = Color.white,
            scoreTextBottomColor = Hex("#DAE5F2"),
            labelTintColor = Hex("#F4F8FC"),
            customBadgeSprite = null,
            glowMinAlpha = 0.30f,
            glowMaxAlpha = 0.52f,
            glowPulseSpeed = 2.3f,
            shimmerOpacity = 0.26f
        };

        public static readonly ScoreTierVisualProfile DefaultGoldProfile = new ScoreTierVisualProfile
        {
            tier = ScoreTier.Gold,
            gradientTopColor = Hex("#E6B800"),
            gradientBottomColor = Hex("#997300"),
            borderRimColor = Hex("#FFF0A6"),
            outerStrokeColor = Hex("#3F2803"),
            glowColor = new Color(1f, 218f / 255f, 48f / 255f, 1f),
            scoreTextTopColor = Hex("#FFFEEB"),
            scoreTextBottomColor = Hex("#FFE473"),
            labelTintColor = Hex("#FFF9D8"),
            customBadgeSprite = null,
            glowMinAlpha = 0.44f,
            glowMaxAlpha = 0.76f,
            glowPulseSpeed = 3.0f,
            shimmerOpacity = 0.42f
        };

        private static readonly Dictionary<ScoreTier, Sprite> cachedBannerSprites = new Dictionary<ScoreTier, Sprite>();
        private static readonly Dictionary<ScoreTier, Sprite> cachedBadgeSprites = new Dictionary<ScoreTier, Sprite>();
        private static Sprite cachedGlowSprite;
        private static Sprite cachedShimmerSprite;
        private static Sprite cachedHudAccentRimSprite;

        public static ScoreTier EvaluateTier(int score, ScoreTierConfig config = null, int silverThreshold = DefaultSilverThreshold, int goldThreshold = DefaultGoldThreshold)
        {
            if (config != null) return config.EvaluateTier(score);

            int safeSilver = Mathf.Max(1, silverThreshold);
            int safeGold = Mathf.Max(safeSilver + 1, goldThreshold);
            if (score >= safeGold) return ScoreTier.Gold;
            if (score >= safeSilver) return ScoreTier.Silver;
            return ScoreTier.Bronze;
        }

        public static ScoreTierVisualProfile GetProfile(ScoreTier tier, ScoreTierConfig config = null)
        {
            if (config != null) return config.GetProfile(tier);

            switch (tier)
            {
                case ScoreTier.Gold: return DefaultGoldProfile;
                case ScoreTier.Silver: return DefaultSilverProfile;
                default: return DefaultBronzeProfile;
            }
        }

        public static ScoreTierVisualProfile GetProfileForScore(int score, ScoreTierConfig config = null, int silverThreshold = DefaultSilverThreshold, int goldThreshold = DefaultGoldThreshold)
        {
            ScoreTier tier = EvaluateTier(score, config, silverThreshold, goldThreshold);
            return GetProfile(tier, config);
        }

        public static Sprite GetBannerSprite(ScoreTierVisualProfile profile)
        {
            if (cachedBannerSprites.TryGetValue(profile.tier, out Sprite existing) && existing != null)
            {
                return existing;
            }

            Sprite created = CreateTierBannerSprite(profile);
            cachedBannerSprites[profile.tier] = created;
            return created;
        }

        public static Sprite GetBadgeSprite(ScoreTierVisualProfile profile)
        {
            if (profile.customBadgeSprite != null) return profile.customBadgeSprite;

            if (cachedBadgeSprites.TryGetValue(profile.tier, out Sprite existing) && existing != null)
            {
                return existing;
            }

            Sprite created = CreateProceduralBadgeSprite(profile.tier);
            cachedBadgeSprites[profile.tier] = created;
            return created;
        }

        public static Sprite GlowHaloSprite
        {
            get
            {
                if (cachedGlowSprite == null)
                {
                    cachedGlowSprite = CreateRadialGlowSprite();
                }
                return cachedGlowSprite;
            }
        }

        public static Sprite ShimmerSweepSprite
        {
            get
            {
                if (cachedShimmerSprite == null)
                {
                    cachedShimmerSprite = CreateDiagonalShimmerSprite();
                }
                return cachedShimmerSprite;
            }
        }

        public static Sprite HudAccentRimSprite
        {
            get
            {
                if (cachedHudAccentRimSprite == null)
                {
                    cachedHudAccentRimSprite = CreateRoundedRimBorderSprite();
                }
                return cachedHudAccentRimSprite;
            }
        }

        /// <summary>
        /// Applies a ScoreTierVisualProfile to the PRACTICE BREAK FINAL SCORE highlight card
        /// (gradient fill, rim border, glow halo, medal icon, and score numeral tint — no tier text pill).
        /// </summary>
        public static void ApplyToHighlightBanner(
            ScoreTierVisualProfile profile,
            Image bannerBg,
            Image glowImage,
            Image medalIconImage,
            TextMeshProUGUI headerLabelText,
            TextMeshProUGUI scoreValueText,
            bool calmMode)
        {
            if (bannerBg != null)
            {
                bannerBg.sprite = GetBannerSprite(profile);
                bannerBg.type = Image.Type.Sliced;
                bannerBg.color = Color.white;
            }

            if (medalIconImage != null)
            {
                medalIconImage.sprite = GetBadgeSprite(profile);
                medalIconImage.preserveAspect = true;
                medalIconImage.color = Color.white;
            }

            if (headerLabelText != null)
            {
                headerLabelText.color = profile.labelTintColor;
            }

            if (scoreValueText != null)
            {
                scoreValueText.color = Color.white;
                scoreValueText.enableVertexGradient = true;
                scoreValueText.colorGradient = new VertexGradient(
                    profile.scoreTextTopColor,
                    profile.scoreTextTopColor,
                    profile.scoreTextBottomColor,
                    profile.scoreTextBottomColor);
            }

            if (glowImage != null)
            {
                glowImage.sprite = GlowHaloSprite;
                glowImage.type = Image.Type.Sliced;
                float alpha = calmMode ? profile.glowMinAlpha : Mathf.Lerp(profile.glowMinAlpha, profile.glowMaxAlpha, 0.55f);
                glowImage.color = new Color(profile.glowColor.r, profile.glowColor.g, profile.glowColor.b, alpha);
            }
        }

        /// <summary>
        /// Mirrors the player's live Bronze / Silver / Gold score tier onto the top-center
        /// gameplay Score HUD plaque with a subtle metallic accent rim and medal icon.
        /// </summary>
        public static void ApplyToHudScorePlaque(
            int score,
            Image rimOverlayImage,
            Image hudMedalImage,
            TextMeshProUGUI scoreLabel,
            ScoreTierConfig config = null)
        {
            ScoreTierVisualProfile profile = GetProfileForScore(score, config);

            if (rimOverlayImage != null)
            {
                rimOverlayImage.sprite = HudAccentRimSprite;
                rimOverlayImage.type = Image.Type.Sliced;
                float rimAlpha = profile.tier == ScoreTier.Gold ? 0.92f : (profile.tier == ScoreTier.Silver ? 0.78f : 0.62f);
                rimOverlayImage.color = new Color(profile.borderRimColor.r, profile.borderRimColor.g, profile.borderRimColor.b, rimAlpha);
            }

            if (hudMedalImage != null)
            {
                hudMedalImage.sprite = GetBadgeSprite(profile);
                hudMedalImage.preserveAspect = true;
                hudMedalImage.color = Color.white;
            }

            if (scoreLabel != null)
            {
                scoreLabel.color = profile.labelTintColor;
            }
        }

        #region Procedural Metallic Banner, Glow, Shimmer & Medal Sprites

        private static Sprite CreateTierBannerSprite(ScoreTierVisualProfile profile)
        {
            const int size = 128;
            const float radius = 18f;
            const float outerStroke = 3.5f;
            const float rimStroke = 2.8f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"Proc_ScoreBanner_{profile.tier}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            Vector2 halfBox = new Vector2(half - radius - 1.5f, half - radius - 1.5f);

            // Preserve exact Bronze / Silver / Gold metallic gradients with subtle inner depth for contrast
            Color fillTop = profile.gradientTopColor;
            Color fillBottom = profile.gradientBottomColor;

            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1); // 0 = bottom, 1 = top
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(Mathf.Abs(x - half), Mathf.Abs(y - half)) - halfBox;
                    float dist = new Vector2(Mathf.Max(p.x, 0f), Mathf.Max(p.y, 0f)).magnitude + Mathf.Min(Mathf.Max(p.x, p.y), 0f) - radius;

                    float alpha = Mathf.Clamp01(0.75f - dist);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    // Metallic vertical gradient + subtle upper highlight sheen
                    Color fill = Color.Lerp(fillBottom, fillTop, ny);
                    float topGloss = Mathf.SmoothStep(0.62f, 0.96f, ny) * 0.14f;
                    fill = Color.Lerp(fill, profile.borderRimColor, topGloss);

                    // Subtle lower edge bevel for depth
                    float bottomShade = Mathf.SmoothStep(0.24f, 0f, ny) * 0.16f;
                    fill = Color.Lerp(fill, profile.outerStrokeColor, bottomShade);

                    Color col = fill;

                    // Inner metallic highlight rim
                    if (dist > -(outerStroke + rimStroke) && dist <= -outerStroke)
                    {
                        float rimFactor = Mathf.Lerp(0.72f, 1f, ny);
                        col = Color.Lerp(profile.gradientTopColor, profile.borderRimColor, rimFactor);
                    }
                    // Crisp dark outer stroke
                    else if (dist > -outerStroke)
                    {
                        col = profile.outerStrokeColor;
                    }

                    col.a = alpha;
                    pixels[y * size + x] = col;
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
                new Vector4(28f, 28f, 28f, 28f));
        }

        private static Sprite CreateRoundedRimBorderSprite()
        {
            const int size = 64;
            const float radius = 12f;
            const float thickness = 2.6f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Proc_HudScoreRim",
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
                    float outerMask = Mathf.Clamp01(0.75f - dist);
                    float innerMask = Mathf.Clamp01(0.75f - (dist + thickness));
                    float a = Mathf.Clamp01(outerMask - innerMask);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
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
                new Vector4(18f, 18f, 18f, 18f));
        }

        private static Sprite CreateRadialGlowSprite()
        {
            const int size = 96;
            const float radius = 22f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Proc_ScoreTierGlow",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            float half = (size - 1) * 0.5f;
            Vector2 halfBox = new Vector2(half - radius - 16f, half - radius - 16f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(Mathf.Abs(x - half), Mathf.Abs(y - half)) - halfBox;
                    float dist = new Vector2(Mathf.Max(p.x, 0f), Mathf.Max(p.y, 0f)).magnitude + Mathf.Min(Mathf.Max(p.x, p.y), 0f) - radius;
                    float falloff = Mathf.Clamp01(1f - (Mathf.Max(0f, dist) / 17f));
                    float alpha = falloff * falloff * 0.85f;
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
                new Vector4(32f, 32f, 32f, 32f));
        }

        private static Sprite CreateDiagonalShimmerSprite()
        {
            const int w = 64;
            const int h = 64;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Proc_ScoreShimmer",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / (h - 1);
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / (w - 1);
                    // Diagonal specular band centered along nx - ny*0.45 = 0.3
                    float bandDist = Mathf.Abs((nx - (ny - 0.5f) * 0.45f) - 0.5f);
                    float alpha = Mathf.Clamp01(1f - bandDist / 0.24f);
                    alpha = alpha * alpha;
                    pixels[y * w + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        /// <summary>
        /// Draws crisp procedural medal / shield-emblem / starburst-trophy icons for Bronze, Silver, and Gold.
        /// Eliminates any dependence on Unicode emojis in TMP fonts.
        /// </summary>
        private static Sprite CreateProceduralBadgeSprite(ScoreTier tier)
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"Proc_ScoreBadge_{tier}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

            Color mainLight, mainMid, mainDark, outline, ribbonA, ribbonB;

            if (tier == ScoreTier.Gold)
            {
                mainLight = Hex("#FFF6A8");
                mainMid = Hex("#FFD700");
                mainDark = Hex("#B8860B");
                outline = Hex("#3B2104");
                ribbonA = Hex("#FFFCE0");
                ribbonB = Hex("#FFE066");
            }
            else if (tier == ScoreTier.Silver)
            {
                mainLight = Hex("#F5FAFF");
                mainMid = Hex("#C0C8D4");
                mainDark = Hex("#6C7A8E");
                outline = Hex("#1F2733");
                ribbonA = Hex("#3A6FA6");
                ribbonB = Hex("#244970");
            }
            else
            {
                mainLight = Hex("#F0B47B");
                mainMid = Hex("#CD7F32");
                mainDark = Hex("#7E461C");
                outline = Hex("#331807");
                ribbonA = Hex("#8C2D2D");
                ribbonB = Hex("#5E1B1B");
            }

            float cx = (size - 1) * 0.5f;
            float cy = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - cx;
                    float dy = y - cy;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);

                    if (tier == ScoreTier.Gold)
                    {
                        // Radiant 8-point starburst behind golden trophy chalice
                        float starWave = 0.5f + 0.5f * Mathf.Cos(angle * 8f);
                        float starRadius = Mathf.Lerp(18f, 29f, starWave);
                        if (r < starRadius)
                        {
                            float glowA = Mathf.Clamp01((starRadius - r) / 5f) * 0.55f;
                            pixels[y * size + x] = new Color(ribbonB.r, ribbonB.g, ribbonB.b, glowA);
                        }

                        // Golden Trophy Cup + Pedestal
                        bool inCup = (y >= 26 && y <= 52) && Mathf.Abs(dx) <= Mathf.Lerp(8f, 16f, (y - 26f) / 26f);
                        bool inStem = (y >= 16 && y < 27) && Mathf.Abs(dx) <= 4.5f;
                        bool inBase = (y >= 10 && y < 17) && Mathf.Abs(dx) <= Mathf.Lerp(13f, 8f, (y - 10f) / 7f);
                        bool inHandles = (y >= 34 && y <= 48) && Mathf.Abs(dx) >= 14f && Mathf.Abs(dx) <= 21f
                            && Mathf.Abs(Mathf.Sqrt((Mathf.Abs(dx) - 15f) * (Mathf.Abs(dx) - 15f) + (y - 41f) * (y - 41f)) - 4.5f) <= 2.2f;

                        if (inCup || inStem || inBase || inHandles)
                        {
                            float shade = Mathf.Clamp01((dx + 16f) / 32f);
                            Color c = shade < 0.38f ? mainLight : (shade < 0.72f ? mainMid : mainDark);
                            // Edge outline detection
                            bool isEdge = (inCup && (y <= 28 || y >= 50 || Mathf.Abs(dx) >= Mathf.Lerp(8f, 16f, (y - 26f) / 26f) - 2.2f))
                                || (inBase && (y <= 11 || y >= 15 || Mathf.Abs(dx) >= Mathf.Lerp(13f, 8f, (y - 10f) / 7f) - 2f));
                            pixels[y * size + x] = isEdge ? outline : c;
                        }
                    }
                    else
                    {
                        // Ribbon tails at bottom for Bronze & Silver medals
                        if (y >= 6 && y <= 26)
                        {
                            float leftRibbon = Mathf.Abs(dx + 8f + (26f - y) * 0.22f);
                            float rightRibbon = Mathf.Abs(dx - 8f - (26f - y) * 0.22f);
                            if (leftRibbon <= 5.5f || rightRibbon <= 5.5f)
                            {
                                bool ribEdge = (leftRibbon >= 3.8f && leftRibbon <= 5.5f) || (rightRibbon >= 3.8f && rightRibbon <= 5.5f) || y <= 8;
                                pixels[y * size + x] = ribEdge ? outline : (y % 2 == 0 ? ribbonA : ribbonB);
                            }
                        }

                        // Circular Medallion centered slightly higher (cy + 5)
                        float mdy = y - (cy + 5f);
                        float mr = Mathf.Sqrt(dx * dx + mdy * mdy);
                        float outerR = tier == ScoreTier.Silver ? 20.5f : 19.5f;

                        if (mr <= outerR)
                        {
                            if (mr >= outerR - 2.4f)
                            {
                                pixels[y * size + x] = outline;
                            }
                            else if (mr >= outerR - 5.2f)
                            {
                                // Bright metallic outer rim
                                pixels[y * size + x] = mdy > 0f ? mainLight : mainDark;
                            }
                            else
                            {
                                // Inner recessed disc with star emblem
                                float starAngle = Mathf.Atan2(mdy, dx) + Mathf.PI * 0.5f;
                                float starCos = Mathf.Cos(starAngle * 5f);
                                float starR = Mathf.Lerp(5.5f, 11.2f, 0.5f + 0.5f * starCos);

                                if (mr <= starR)
                                {
                                    pixels[y * size + x] = mdy > -2f ? mainLight : mainMid;
                                }
                                else
                                {
                                    pixels[y * size + x] = Color.Lerp(mainMid, mainDark, Mathf.Clamp01((outerR - mdy) / (outerR * 2f)));
                                }
                            }
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }

        #endregion
    }
}
