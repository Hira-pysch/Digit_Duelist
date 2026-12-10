using System.Collections.Generic;
using UnityEngine;

namespace DigitDuelist
{
    /// <summary>
    /// Procedural medieval-wooden RPG sprite and crisp 16-bit pixel-art icon builder
    /// for the "MILESTONE REWARD!" overlay. Matches the DIGIT DUELIST Main Menu,
    /// SELECT GAME MODE, and Settings aesthetic with zero external sprite dependencies.
    /// </summary>
    public static class MilestoneRewardThemeBuilder
    {
        // Backdrop & Container Palette
        public static readonly Color ModalBackdropColor = new Color(10f / 255f, 15f / 255f, 20f / 255f, 0.90f);
        public static readonly Color SlateInteriorCenter = Hex("#192837");
        public static readonly Color SlateInteriorEdge = Hex("#0E1822");
        public static readonly Color SlateInnerRim = Hex("#2B3E52");
        public static readonly Color SlateInnerShadow = Hex("#080E14");

        // Header Gold-Amber Gradient Palette (matches DIGIT DUELIST & SELECT GAME MODE)
        public static readonly Color GoldTop = Hex("#FFE869");
        public static readonly Color GoldBottom = Hex("#E08B17");
        public static readonly Color GoldOutline = Hex("#381506");
        public static readonly Color GoldDropShadow = new Color(24f / 255f, 9f / 255f, 3f / 255f, 0.95f);

        // Thematic Card Glow Colors
        public static readonly Color AttackGlowColor = new Color(0.95f, 0.34f, 0.24f, 0.78f);
        public static readonly Color HealthGlowColor = new Color(0.28f, 0.90f, 0.48f, 0.78f);
        public static readonly Color DefenseGlowColor = new Color(0.32f, 0.68f, 0.98f, 0.78f);

        // Cached sprites
        private static Sprite slateModalContainerSprite;
        private static Sprite chooseButtonNormalSprite;
        private static Sprite chooseButtonHoverSprite;
        private static Sprite cardGlowHaloSprite;
        private static Sprite trophyIconSprite;
        private static Sprite crossedSwordsIconSprite;
        private static Sprite heartIconSprite;
        private static Sprite shieldIconSprite;
        private static readonly Dictionary<UpgradeBuffType, Sprite> cardSprites = new Dictionary<UpgradeBuffType, Sprite>();

        public static Sprite SlateModalContainerSprite =>
            slateModalContainerSprite != null ? slateModalContainerSprite : (slateModalContainerSprite = CreateSlateModalContainerSprite());

        public static Sprite ChooseButtonNormalSprite =>
            chooseButtonNormalSprite != null ? chooseButtonNormalSprite : (chooseButtonNormalSprite = CreateRivetedChooseButtonSprite(isHover: false));

        public static Sprite ChooseButtonHoverSprite =>
            chooseButtonHoverSprite != null ? chooseButtonHoverSprite : (chooseButtonHoverSprite = CreateRivetedChooseButtonSprite(isHover: true));

        public static Sprite CardGlowHaloSprite =>
            cardGlowHaloSprite != null ? cardGlowHaloSprite : (cardGlowHaloSprite = CreateCardGlowHaloSprite());

        public static Sprite TrophyIconSprite =>
            trophyIconSprite != null ? trophyIconSprite : (trophyIconSprite = CreatePixelTrophyIcon());

        public static Sprite CrossedSwordsIconSprite =>
            crossedSwordsIconSprite != null ? crossedSwordsIconSprite : (crossedSwordsIconSprite = CreatePixelCrossedSwordsIcon());

        public static Sprite HeartIconSprite =>
            heartIconSprite != null ? heartIconSprite : (heartIconSprite = CreatePixelHeartIcon());

        public static Sprite ShieldIconSprite =>
            shieldIconSprite != null ? shieldIconSprite : (shieldIconSprite = CreatePixelShieldIcon());

        public static Sprite GetBuffIconSprite(UpgradeBuffType type)
        {
            switch (type)
            {
                case UpgradeBuffType.AttackBoost: return CrossedSwordsIconSprite;
                case UpgradeBuffType.HealthBoost: return HeartIconSprite;
                case UpgradeBuffType.DefenseBoost: return ShieldIconSprite;
                default: return TrophyIconSprite;
            }
        }

        public static Color GetBuffGlowColor(UpgradeBuffType type)
        {
            switch (type)
            {
                case UpgradeBuffType.AttackBoost: return AttackGlowColor;
                case UpgradeBuffType.HealthBoost: return HealthGlowColor;
                case UpgradeBuffType.DefenseBoost: return DefenseGlowColor;
                default: return GoldTop;
            }
        }

        public static Sprite GetThemedWoodCardSprite(UpgradeBuffType type)
        {
            if (cardSprites.TryGetValue(type, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite created;
            switch (type)
            {
                case UpgradeBuffType.AttackBoost:
                    // Dark crimson-mahogany wood plaque with burnished copper-crimson trim & brass rivets
                    created = CreateWoodenRewardCardSprite(
                        "Proc_MilestoneCard_Attack",
                        woodBase: Hex("#5B211E"),
                        woodDeep: Hex("#3D1412"),
                        woodBevel: Hex("#8F3C34"),
                        outerStroke: Hex("#250A09"),
                        bracketFill: Hex("#964234"),
                        bracketHighlight: Hex("#CC715A"),
                        rivetColor: Hex("#E4BE7B"),
                        seed: 101);
                    break;

                case UpgradeBuffType.HealthBoost:
                    // Dark emerald-walnut wood plaque with warm burnished gold trim & brass rivets
                    created = CreateWoodenRewardCardSprite(
                        "Proc_MilestoneCard_Health",
                        woodBase: Hex("#215031"),
                        woodDeep: Hex("#14331E"),
                        woodBevel: Hex("#468756"),
                        outerStroke: Hex("#0B2012"),
                        bracketFill: Hex("#A67028"),
                        bracketHighlight: Hex("#E4B65B"),
                        rivetColor: Hex("#F5DD96"),
                        seed: 202);
                    break;

                default:
                    // Dark royal-slate walnut wood plaque with burnished steel trim & silver-gold rivets
                    created = CreateWoodenRewardCardSprite(
                        "Proc_MilestoneCard_Defense",
                        woodBase: Hex("#1F3F5E"),
                        woodDeep: Hex("#12263B"),
                        woodBevel: Hex("#43739E"),
                        outerStroke: Hex("#091522"),
                        bracketFill: Hex("#5B7791"),
                        bracketHighlight: Hex("#9BB8D1"),
                        rivetColor: Hex("#DCE7F2"),
                        seed: 303);
                    break;
            }

            cardSprites[type] = created;
            return created;
        }

        /// <summary>
        /// Strips unsupported Unicode emoji glyphs (which render as missing-glyph square boxes in SDF fonts)
        /// while keeping standard punctuation, arrows (→), digits, and letters intact.
        /// </summary>
        public static string StripMissingGlyphEmojis(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;

            System.Text.StringBuilder sb = new System.Text.StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];

                // Skip UTF-16 surrogate pairs (emojis like 🏆, 💖, 🛡️, 🌟)
                if (char.IsSurrogate(c))
                {
                    if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                    {
                        i++;
                    }
                    continue;
                }

                // Skip BMP symbol emojis (⚔ U+2694, variation selector U+FE0F, misc symbols)
                if ((c >= '\u2600' && c <= '\u27BF') || c == '\uFE0F' || c == '\u200D')
                {
                    continue;
                }

                sb.Append(c);
            }

            return sb.ToString().Trim();
        }

        #region Procedural 9-Slice Wooden & Slate Frames

        /// <summary>
        /// Dark slate/navy RPG modal container bordered with warm brown wooden trim,
        /// dark outer outline, and corner brass bracket plates with rivets.
        /// </summary>
        private static Sprite CreateSlateModalContainerSprite()
        {
            const int size = 128;
            const float radius = 14f;
            const float outerOutline = 3.5f;
            const float woodThickness = 15f;
            const float cornerBracketLen = 28f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "Proc_MilestoneSlateContainer";

            Color woodFill = Hex("#8C4B26");
            Color woodLight = Hex("#BE7543");
            Color woodDark = Hex("#5A2B12");
            Color outlineCol = Hex("#2B1106");
            Color brassFill = Hex("#B37632");
            Color brassHi = Hex("#E8B968");
            Color brassDark = Hex("#633B13");

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            Vector2 half = new Vector2(size * 0.5f - 1f, size * 0.5f - 1f);
            Vector2 innerHalf = half - new Vector2(woodThickness, woodThickness);

            // Corner rivet positions on the wooden frame
            Vector2[] rivets = new Vector2[]
            {
                new Vector2(12f, 12f), new Vector2(size - 13f, 12f),
                new Vector2(12f, size - 13f), new Vector2(size - 13f, size - 13f),
                new Vector2(22f, 10f), new Vector2(size - 23f, 10f),
                new Vector2(22f, size - 11f), new Vector2(size - 23f, size - 11f)
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float outerSdf = RoundedRectSDF(p, half, radius);

                    if (outerSdf > 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.5f - outerSdf);
                    float innerSdf = RoundedRectSDF(p, innerHalf, 7f);

                    Color col;
                    if (outerSdf > -outerOutline)
                    {
                        col = outlineCol;
                    }
                    else if (innerSdf <= 0f)
                    {
                        // Dark slate/navy recessed interior with subtle vignette & beveled inner shadow
                        float radial = Mathf.Clamp01(p.magnitude / (size * 0.52f));
                        col = Color.Lerp(SlateInteriorCenter, SlateInteriorEdge, radial);

                        float grain = (Hash2D(x, y, 71) - 0.5f) * 0.025f;
                        col = MultiplyRGB(col, 1f + grain);

                        // Inner shadow along top/left, subtle slate rim near wood edge
                        if (innerSdf > -3.0f)
                        {
                            col = Color.Lerp(col, SlateInnerShadow, 0.72f);
                        }
                        else if (innerSdf > -5.5f)
                        {
                            float topRim = y < size * 0.5f ? 0.35f : 0.12f;
                            col = Color.Lerp(col, SlateInnerRim, topRim);
                        }
                    }
                    else
                    {
                        // Warm wooden frame trim with bevel & subtle wood grain
                        bool horizontalEdge = Mathf.Abs(p.y) > Mathf.Abs(p.x);
                        float grain = WoodGrainFactor(x, y, 42, horizontal: horizontalEdge);
                        col = MultiplyRGB(woodFill, grain);

                        // Bevel highlights on outer top/left & dark shade on bottom/right
                        float edgeDistFromOuter = -(outerSdf + outerOutline);
                        if (edgeDistFromOuter < 3.2f)
                        {
                            col = Color.Lerp(col, y > size * 0.5f ? woodLight : woodDark, 0.65f);
                        }
                        else if (innerSdf < 2.8f)
                        {
                            col = Color.Lerp(col, outlineCol, 0.70f);
                        }

                        // Ornate brass corner bracket plates
                        float dxEdge = Mathf.Min(x, size - 1 - x);
                        float dyEdge = Mathf.Min(y, size - 1 - y);
                        bool inCornerBracket = (dxEdge < cornerBracketLen && dyEdge < woodThickness + 2f) ||
                                               (dyEdge < cornerBracketLen && dxEdge < woodThickness + 2f);
                        if (inCornerBracket && dxEdge < cornerBracketLen && dyEdge < cornerBracketLen)
                        {
                            bool bracketEdge = Mathf.Abs(dxEdge - (cornerBracketLen - 1.5f)) < 1.3f ||
                                               Mathf.Abs(dyEdge - (cornerBracketLen - 1.5f)) < 1.3f;
                            if (bracketEdge)
                            {
                                col = outlineCol;
                            }
                            else
                            {
                                float sheen = (y > size * 0.5f ? 0.45f : 0.15f);
                                col = Color.Lerp(brassFill, brassHi, sheen);
                                if (edgeDistFromOuter > woodThickness - 6f)
                                {
                                    col = Color.Lerp(col, brassDark, 0.45f);
                                }
                            }
                        }

                        // Brass corner rivets
                        for (int r = 0; r < rivets.Length; r++)
                        {
                            float rd = Vector2.Distance(new Vector2(x, y), rivets[r]);
                            if (rd < 3.4f)
                            {
                                if (rd > 2.3f) col = outlineCol;
                                else if (y > rivets[r].y + 0.5f) col = Hex("#FFF0BE");
                                else col = brassHi;
                            }
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeBilinearSprite(tex, new Vector4(36f, 36f, 36f, 36f));
        }

        /// <summary>
        /// Textured vertical wooden plaque card with plank seams, beveled wooden border,
        /// thematic wood-stain hue, metallic corner brackets, and corner rivets.
        /// </summary>
        private static Sprite CreateWoodenRewardCardSprite(
            string spriteName,
            Color woodBase,
            Color woodDeep,
            Color woodBevel,
            Color outerStroke,
            Color bracketFill,
            Color bracketHighlight,
            Color rivetColor,
            int seed)
        {
            const int size = 128;
            const float radius = 10f;
            const float outline = 3f;
            const float frameWidth = 10f;
            const float cornerLen = 24f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = spriteName;

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            Vector2 half = new Vector2(size * 0.5f - 1f, size * 0.5f - 1f);
            Vector2 innerHalf = half - new Vector2(frameWidth, frameWidth);

            Vector2[] rivets = new Vector2[]
            {
                new Vector2(10.5f, 10.5f),
                new Vector2(size - 11.5f, 10.5f),
                new Vector2(10.5f, size - 11.5f),
                new Vector2(size - 11.5f, size - 11.5f)
            };

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float outerSdf = RoundedRectSDF(p, half, radius);
                    if (outerSdf > 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.5f - outerSdf);
                    float innerSdf = RoundedRectSDF(p, innerHalf, 4f);
                    Color col;

                    if (outerSdf > -outline)
                    {
                        col = outerStroke;
                    }
                    else if (innerSdf <= 0f)
                    {
                        // Textured dark vertical wooden planks inside card
                        float vGrad = Mathf.Lerp(0.84f, 1.08f, y / (float)size);
                        float grain = WoodGrainFactor(x, y, seed, horizontal: false);
                        col = MultiplyRGB(woodBase, grain * vGrad);

                        // Subtle vertical plank seams at 1/3 and 2/3 across the board
                        float seam1 = Mathf.Abs(x - size * 0.34f);
                        float seam2 = Mathf.Abs(x - size * 0.66f);
                        if (seam1 < 1.1f || seam2 < 1.1f)
                        {
                            col = Color.Lerp(col, woodDeep, 0.58f);
                        }
                        else if (seam1 < 2.2f || seam2 < 2.2f)
                        {
                            col = Color.Lerp(col, woodBevel, 0.16f);
                        }

                        // Soft recessed shadow around inner frame edge
                        if (innerSdf > -3.5f)
                        {
                            col = Color.Lerp(col, outerStroke, 0.55f);
                        }
                        else if (innerSdf > -6.5f)
                        {
                            col = Color.Lerp(col, woodDeep, 0.28f);
                        }
                    }
                    else
                    {
                        // Beveled wooden border trim
                        bool horiz = Mathf.Abs(p.y) > Mathf.Abs(p.x);
                        float grain = WoodGrainFactor(x, y, seed + 17, horizontal: horiz);
                        col = MultiplyRGB(Color.Lerp(woodBase, woodBevel, 0.38f), grain);

                        float distFromOuter = -(outerSdf + outline);
                        if (distFromOuter < 2.5f)
                        {
                            col = Color.Lerp(col, y > size * 0.5f ? woodBevel : woodDeep, 0.72f);
                        }
                        else if (innerSdf < 2.0f)
                        {
                            col = Color.Lerp(col, outerStroke, 0.75f);
                        }

                        // Corner bracket plates
                        float dxEdge = Mathf.Min(x, size - 1 - x);
                        float dyEdge = Mathf.Min(y, size - 1 - y);
                        if (dxEdge < cornerLen && dyEdge < cornerLen)
                        {
                            bool onBracketEdge = Mathf.Abs(dxEdge - (cornerLen - 1.5f)) < 1.2f ||
                                                 Mathf.Abs(dyEdge - (cornerLen - 1.5f)) < 1.2f;
                            if (onBracketEdge)
                            {
                                col = outerStroke;
                            }
                            else
                            {
                                float topSheen = y > size * 0.5f ? 0.50f : 0.18f;
                                col = Color.Lerp(bracketFill, bracketHighlight, topSheen);
                            }
                        }

                        // Corner rivets
                        for (int r = 0; r < rivets.Length; r++)
                        {
                            float rd = Vector2.Distance(new Vector2(x, y), rivets[r]);
                            if (rd < 3.2f)
                            {
                                if (rd > 2.2f) col = outerStroke;
                                else if (y > rivets[r].y + 0.5f) col = Color.Lerp(rivetColor, Color.white, 0.45f);
                                else col = rivetColor;
                            }
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeBilinearSprite(tex, new Vector4(30f, 30f, 30f, 30f));
        }

        /// <summary>
        /// Riveted beveled wooden "CHOOSE" button matching START GAME (normal)
        /// and active MDAS warm amber-orange glow (hover/focus).
        /// </summary>
        private static Sprite CreateRivetedChooseButtonSprite(bool isHover)
        {
            const int w = 128;
            const int h = 56;
            const float radius = 8f;
            const float outline = 2.6f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = isHover ? "Proc_MilestoneChoose_Hover" : "Proc_MilestoneChoose_Normal";

            Color fillTop = isHover ? Hex("#F39A27") : Hex("#A45B2F");
            Color fillMid = isHover ? Hex("#D96F12") : Hex("#844320");
            Color fillBot = isHover ? Hex("#9B4308") : Hex("#5D2C13");
            Color topBevel = isHover ? Hex("#FFE38A") : Hex("#D08854");
            Color borderCol = isHover ? Hex("#4A1E06") : Hex("#361708");
            Color rivetCol = isHover ? Hex("#FFE596") : Hex("#CFA977");

            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            Vector2[] rivets = new Vector2[]
            {
                new Vector2(11f, 11f),
                new Vector2(w - 12f, 11f),
                new Vector2(11f, h - 12f),
                new Vector2(w - 12f, h - 12f)
            };

            for (int y = 0; y < h; y++)
            {
                float ny = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float sdf = RoundedRectSDF(p, half, radius);
                    if (sdf > 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    float alpha = Mathf.Clamp01(0.5f - sdf);
                    Color col;

                    if (sdf > -outline)
                    {
                        col = borderCol;
                    }
                    else
                    {
                        Color baseGrad = ny > 0.5f
                            ? Color.Lerp(fillMid, fillTop, (ny - 0.5f) * 2f)
                            : Color.Lerp(fillBot, fillMid, ny * 2f);

                        float grain = WoodGrainFactor(x, y, isHover ? 777 : 555, horizontal: true);
                        col = MultiplyRGB(baseGrad, grain);

                        // Inner bevel highlight along top & inner inset trim
                        float innerDist = -(sdf + outline);
                        if (innerDist < 3.0f)
                        {
                            col = Color.Lerp(col, ny > 0.45f ? topBevel : borderCol, ny > 0.45f ? 0.72f : 0.45f);
                        }
                        else if (innerDist > 5.0f && innerDist < 6.8f)
                        {
                            col = Color.Lerp(col, borderCol, 0.30f);
                        }

                        // Corner rivets
                        for (int r = 0; r < rivets.Length; r++)
                        {
                            float rd = Vector2.Distance(new Vector2(x, y), rivets[r]);
                            if (rd < 2.9f)
                            {
                                if (rd > 2.0f) col = borderCol;
                                else if (y > rivets[r].y + 0.4f) col = Color.white;
                                else col = rivetCol;
                            }
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeBilinearSprite(tex, new Vector4(22f, 18f, 22f, 18f));
        }

        /// <summary>
        /// Soft outer glow frame sprite tinted per card theme when hovered/focused.
        /// </summary>
        private static Sprite CreateCardGlowHaloSprite()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "Proc_MilestoneCardGlow";

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            Vector2 innerHalf = new Vector2(size * 0.5f - 10f, size * 0.5f - 10f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float sdf = RoundedRectSDF(p, innerHalf, 8f);
                    float glow = sdf <= 0f ? 0.35f : Mathf.Clamp01(1f - sdf / 10f);
                    glow = glow * glow;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, glow));
                }
            }

            return FinalizeBilinearSprite(tex, new Vector4(20f, 20f, 20f, 20f));
        }

        #endregion

        #region Crisp 16-Bit Pixel-Art Icons (FilterMode.Point)

        private static Sprite CreatePixelTrophyIcon()
        {
            // 20x20 pixel-art gold trophy with handles, gleam, and pedestal
            string[] rows = new string[]
            {
                "....................",
                "....OOOOOOOOOOOO....",
                "...OYLLLLGGGGGGYO...",
                ".OOOYLLGGGGGGGGYOOO.",
                "OGGOYLLGGGGGGAAYOGGO",
                "OG.OYLGGGGGGGAAYO.GO",
                "OG.OYLGGGGGGAAAYO.GO",
                "OAGOYGGGGGGAAAAYOGAO",
                ".OO.OYGGGGAAAAYO.OO.",
                "....O.YGGAAAAY.O....",
                ".....O.OGGGGO.O.....",
                "......OOAAAAOO......",
                "........OGAO........",
                "........OGAO........",
                ".......OYGGAO.......",
                "......OYYGGAAO......",
                "....OOYYYYGAAAOO....",
                "...OOBBBBBBBBBBOO...",
                "...OOOOOOOOOOOOOO...",
                "...................."
            };

            Dictionary<char, Color> palette = new Dictionary<char, Color>
            {
                { '.', Color.clear },
                { 'O', Hex("#2A1105") }, // Deep outline
                { 'L', Hex("#FFF7B2") }, // Bright gold specular
                { 'Y', Hex("#FFE055") }, // Light gold
                { 'G', Hex("#F0A824") }, // Rich gold
                { 'A', Hex("#B86710") }, // Deep amber shade
                { 'B', Hex("#5E2D12") }  // Dark bronze pedestal base
            };

            return BuildPixelIconSprite("Proc_PixelIcon_Trophy", rows, palette);
        }

        private static Sprite CreatePixelCrossedSwordsIcon()
        {
            // 20x20 pixel-art crossed steel & gold swords
            string[] rows = new string[]
            {
                "....................",
                "..OO............OO..",
                ".OLWO..........OWLO.",
                ".OWSWO........OWSWO.",
                "..OWSWO......OWSWO..",
                "...OWSWO....OWSWO...",
                "....OWSWO..OWSWO....",
                ".....OWSWOOWSWO.....",
                "......OWSWSSWO......",
                ".......OSSSSO.......",
                "......OWSWSSWO......",
                ".....OWSWOOWSWO.....",
                "...OOWSWO..OWSWOO...",
                "..OGGGGO....OGGGGO..",
                "...OOGGO....OGGOO...",
                "...OBBO......OBBO...",
                "..OBBO........OBBO..",
                ".OYYO..........OYYO.",
                "..OO............OO..",
                "...................."
            };

            Dictionary<char, Color> palette = new Dictionary<char, Color>
            {
                { '.', Color.clear },
                { 'O', Hex("#1F110B") }, // Crisp pixel outline
                { 'L', Hex("#FFFFFF") }, // Blade tip glint
                { 'W', Hex("#E1ECF5") }, // Bright steel edge
                { 'S', Hex("#8FA7BC") }, // Shaded steel fuller
                { 'G', Hex("#F0AE2C") }, // Gold crossguard
                { 'B', Hex("#7D3E1C") }, // Leather grip
                { 'Y', Hex("#FFE26A") }  // Gold pommel
            };

            return BuildPixelIconSprite("Proc_PixelIcon_CrossedSwords", rows, palette);
        }

        private static Sprite CreatePixelHeartIcon()
        {
            // 20x20 glossy pixel-art ruby heart
            string[] rows = new string[]
            {
                "....................",
                "....................",
                "...OOOO......OOOO...",
                "..ORRRRO....ORRRRO..",
                ".ORLLRRRO..ORRRRRRO.",
                ".ORLWRRRROORRRRRRRO.",
                ".ORLRRRRRRRRRRRRDRO.",
                ".ORRRRRRRRRRRRRRDRO.",
                ".ORRRRRRRRRRRRRDDRO.",
                "..ORRRRRRRRRRRDDRO..",
                "...ORRRRRRRRRDDRO...",
                "....ORRRRRRRDDRO....",
                ".....ORRRRRDDRO.....",
                "......ORRRDDRO......",
                ".......ORRDRO.......",
                "........ORDO........",
                ".........OO.........",
                "....................",
                "....................",
                "...................."
            };

            Dictionary<char, Color> palette = new Dictionary<char, Color>
            {
                { '.', Color.clear },
                { 'O', Hex("#2C090C") }, // Dark crimson outline
                { 'W', Hex("#FFD7D7") }, // Glossy pixel catchlight
                { 'L', Hex("#FF7373") }, // Soft highlight
                { 'R', Hex("#E83232") }, // Vibrant ruby red
                { 'D', Hex("#A31721") }  // Deep shadow red
            };

            return BuildPixelIconSprite("Proc_PixelIcon_Heart", rows, palette);
        }

        private static Sprite CreatePixelShieldIcon()
        {
            // 20x20 steel-rimmed golden heater shield
            string[] rows = new string[]
            {
                "....................",
                "........OOOO........",
                ".....OOOWWWWO.......",
                "...OOWWSSSSSSWOO....",
                "...OWSOGGGGGOSWO....",
                "...OWSOLGGGGASWO....",
                "...OWSOLGGGGASWO....",
                "...OWSOYGGGGASWO....",
                "...OWSOYGGGAASWO....",
                "...OWSOYGGAAASWO....",
                "....OWSOGGAAASWO....",
                "....OWSOGAAAASWO....",
                ".....OWSOAAASWO.....",
                "......OWSOASWO......",
                ".......OWSSWO.......",
                "........OWWO........",
                ".........OO.........",
                "....................",
                "....................",
                "...................."
            };

            Dictionary<char, Color> palette = new Dictionary<char, Color>
            {
                { '.', Color.clear },
                { 'O', Hex("#161D26") }, // Dark steel outline
                { 'W', Hex("#DCE8F2") }, // Bright steel bevel
                { 'S', Hex("#7D95AB") }, // Shaded steel rim
                { 'L', Hex("#FFF7B2") }, // Gold specular
                { 'Y', Hex("#FFE055") }, // Bright gold face
                { 'G', Hex("#E8A020") }, // Rich gold crest
                { 'A', Hex("#AD6210") }  // Deep amber shadow
            };

            return BuildPixelIconSprite("Proc_PixelIcon_Shield", rows, palette);
        }

        private static Sprite BuildPixelIconSprite(string spriteName, string[] rows, Dictionary<char, Color> palette)
        {
            int h = rows.Length;
            int w = rows[0].Length;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = spriteName;
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            for (int y = 0; y < h; y++)
            {
                // Flip vertically so row 0 is the top of the sprite
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char key = x < row.Length ? row[x] : '.';
                    tex.SetPixel(x, y, palette.TryGetValue(key, out Color c) ? c : Color.clear);
                }
            }

            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        #endregion

        #region Math & Texture Helpers

        private static Color Hex(string hex) => SettingsUIThemeBuilder.Hex(hex);

        private static float RoundedRectSDF(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x) - halfSize.x + radius, Mathf.Abs(p.y) - halfSize.y + radius);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - radius;
        }

        private static float Hash2D(int x, int y, int seed)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                n ^= (n >> 16);
                return (n & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        private static float WoodGrainFactor(int x, int y, int seed, bool horizontal)
        {
            float primary = horizontal ? y : x;
            float secondary = horizontal ? x : y;
            float wave = Mathf.Sin(primary * 0.44f + Mathf.Sin(secondary * 0.08f + seed) * 1.9f);
            float fine = Mathf.Sin(primary * 1.2f + seed * 2.3f) * 0.42f;
            float grain = (wave * 0.62f + fine) * 0.042f;
            float speck = (Hash2D(x, y, seed) - 0.5f) * 0.025f;
            return 1f + grain + speck;
        }

        private static Color MultiplyRGB(Color c, float factor)
        {
            return new Color(
                Mathf.Clamp01(c.r * factor),
                Mathf.Clamp01(c.g * factor),
                Mathf.Clamp01(c.b * factor),
                c.a);
        }

        private static Sprite FinalizeBilinearSprite(Texture2D tex, Vector4 border)
        {
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.Apply(false, false);
            return Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                border);
        }

        #endregion
    }
}
