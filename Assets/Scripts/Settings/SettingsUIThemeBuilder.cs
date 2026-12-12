using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DigitDuelist
{
    /// <summary>
    /// Procedural 9-slice sprite, icon, and tactile interaction builder for the
    /// medieval wooden-and-felt board-game Settings Menu skin.
    /// Generates crisp, resolution-independent Texture2D sprites at runtime with
    /// rounded corners, beveled borders, subtle wood grain, and organic felt stipple.
    /// </summary>
    public static class SettingsUIThemeBuilder
    {
        #region Exact Board-Game Color Palette

        // Backdrop Dimmer: #0B1A1E at 75% alpha
        public static readonly Color BackdropDimmer = new Color(11f / 255f, 26f / 255f, 30f / 255f, 0.75f);

        // Outer Modal Frame
        public static readonly Color WoodFrameFill = Hex("#8C4A27");
        public static readonly Color WoodFrameOuterStroke = Hex("#4A2311");
        public static readonly Color WoodFrameInnerHighlight = Hex("#B86B3D");
        public static readonly Color WoodFrameShade = Hex("#693317");

        // Recessed Interior
        public static readonly Color RecessedInteriorFill = Hex("#261409");
        public static readonly Color RecessedInteriorShadow = Hex("#150A04");
        public static readonly Color RecessedInteriorRim = Hex("#3E2110");

        // Top Header Plaque
        public static readonly Color HeaderPlaqueFill = Hex("#6E351A");
        public static readonly Color HeaderPlaqueInnerRim = Hex("#A65B33");
        public static readonly Color HeaderTitleCreamGold = Color.white;
        public static readonly Color TextDropShadow = Color.clear;

        // Corner Rivet
        public static readonly Color RivetMetallicTan = Hex("#C9A679");
        public static readonly Color RivetHighlight = Hex("#EAD3B0");
        public static readonly Color RivetShadow = Hex("#7F5F3C");

        // Wooden Plank Cards
        public static readonly Color PlankFill = Hex("#9C542E");
        public static readonly Color PlankBorder = Hex("#522611");
        public static readonly Color PlankTopBevel = Hex("#B86D41");
        public static readonly Color PlankBottomShade = Hex("#773B1C");

        // Icon & Label Colors
        public static readonly Color IconGoldenTan = Hex("#D9A76A");
        public static readonly Color IconHighlight = Hex("#EECA96");
        public static readonly Color LabelCream = Color.white;
        public static readonly Color LabelMutedTan = Color.white;

        // Pill Toggle Switch
        public static readonly Color ToggleTrackOff = Hex("#23140B");
        public static readonly Color ToggleTrackOn = Hex("#4D5928");
        public static readonly Color ToggleTrackInnerShadow = Hex("#120904");
        public static readonly Color ToggleKnobFace = Hex("#F5E0A3");
        public static readonly Color ToggleKnobRim = Hex("#B88B4A");
        public static readonly Color ToggleKnobHighlight = Hex("#FFF4D1");

        // Felt Footer & Raised Wooden Buttons
        public static readonly Color FeltFooterFill = Hex("#4D5928");
        public static readonly Color FeltFooterInnerBorder = Hex("#333C18");
        public static readonly Color FeltFooterDeepShadow = Hex("#242B10");
        public static readonly Color CloseButtonHighlight = Hex("#C27849");
        public static readonly Color ButtonHoverTint = new Color(1.14f, 1.05f, 0.96f, 1f);
        public static readonly Color ButtonWoodHover = Hex("#B86B3D");

        // Main Menu & Select Game Mode Wood/Fantasy Extensions
        public static readonly Color TitleGoldYellow = Color.white;
        public static readonly Color FantasyBlueTitle = Color.white;
        public static readonly Color AgedWoodFill = Hex("#6B371C");
        public static readonly Color AgedWoodBorder = Hex("#3B1A0B");
        public static readonly Color AgedWoodTopBevel = Hex("#945430");
        public static readonly Color MdasOrangeFill = Hex("#D35400");
        public static readonly Color MdasOrangeDeep = Hex("#9B3D00");
        public static readonly Color MdasGoldTrim = Hex("#F5E0A3");
        public static readonly Color StoneWoodFill = Hex("#4E433B");
        public static readonly Color StoneWoodBorder = Hex("#29211C");
        public static readonly Color StoneWoodHighlight = Hex("#7A6B60");

        // Slider & Stepper Accents
        public static readonly Color SliderFillGold = Hex("#D9A76A");
        public static readonly Color SliderFillSheen = Hex("#F5E0A3");
        public static readonly Color StepperActiveFill = Hex("#4D5928");
        public static readonly Color StepperActiveHighlight = Hex("#788A3F");
        public static readonly Color StepperInactiveFill = Hex("#331B0E");

        // In-Game Combat HUD & Pause Modal Accents
        public static readonly Color PauseBackdropDimmer = new Color(0.043137256f, 0.101960786f, 0.11764706f, 0.78f);
        public static readonly Color HpGreenFill = Hex("#3E8E41");
        public static readonly Color HpGreenHighlight = Hex("#6FCF73");
        public static readonly Color HpGreenBorder = Hex("#1F4E21");
        public static readonly Color HpRedFill = Hex("#B03030");
        public static readonly Color HpRedHighlight = Hex("#E05A5A");
        public static readonly Color HpRedBorder = Hex("#5E1717");
        public static readonly Color TimerAmberFill = Hex("#F4C430");
        public static readonly Color TimerAmberHighlight = Hex("#FFE27A");
        public static readonly Color TimerAmberBorder = Hex("#7D560A");
        public static readonly Color AnswerCorrectFill = Hex("#4D7A2E");
        public static readonly Color AnswerCorrectHighlight = Hex("#7CB852");
        public static readonly Color AnswerCorrectBorder = Hex("#264214");
        public static readonly Color AnswerWrongFill = Hex("#8C2D2D");
        public static readonly Color AnswerWrongHighlight = Hex("#C95959");
        public static readonly Color AnswerWrongBorder = Hex("#471313");
        public static readonly Color CrimsonMahoganyFill = Hex("#7A2823");
        public static readonly Color CrimsonMahoganyBorder = Hex("#3D100D");
        public static readonly Color CrimsonMahoganyHighlight = Hex("#B34740");
        public static readonly Color EquationCreamWhite = Color.white;
        public static readonly Color NameTrimFill = Hex("#1E0F06");
        public static readonly Color HighContrastIvory = Color.white;
        public static readonly Color CrispOutlineBrown = Hex("#240D04");

        #endregion

        public enum SettingIconType
        {
            MusicNote,
            Speaker,
            Eye,
            Clock,
            Bell,
            Pause,
            Shield,
            Sparkle,
            Sun,
            Resize,
            Book,
            Refresh,
            Sword,
            Scroll,
            Gear,
            ExitDoor,
            BackArrow,
            Menu
        }

        // Cached procedural sprites
        private static Sprite outerFrameSprite;
        private static Sprite recessedInteriorSprite;
        private static Sprite headerPlaqueSprite;
        private static Sprite plankCardSprite;
        private static Sprite rivetedWoodPlankSprite;
        private static Sprite agedWoodPlankSprite;
        private static Sprite mdasOrangePlankSprite;
        private static Sprite stoneWoodBlockSprite;
        private static Sprite pillWoodButtonSprite;
        private static Sprite feltFooterSprite;
        private static Sprite toggleTrackOffSprite;
        private static Sprite toggleTrackOnSprite;
        private static Sprite knobCircleSprite;
        private static Sprite rivetSprite;
        private static Sprite softShadowSprite;
        private static Sprite sliderTrackSprite;
        private static Sprite sliderFillSprite;
        private static Sprite stepperTroughSprite;
        private static Sprite stepperActiveSprite;
        private static Sprite stepperInactiveSprite;
        private static Sprite scrollThumbSprite;
        private static Sprite woodenBarTroughSprite;
        private static Sprite hpGreenFillSprite;
        private static Sprite hpRedFillSprite;
        private static Sprite timerGoldFillSprite;
        private static Sprite woodAnswerTileSprite;
        private static Sprite woodAnswerCorrectSprite;
        private static Sprite woodAnswerWrongSprite;
        private static Sprite woodResumePlankSprite;
        private static Sprite woodFeltSavePlankSprite;
        private static Sprite woodCrimsonPlankSprite;
        private static readonly Dictionary<SettingIconType, Sprite> iconCache = new Dictionary<SettingIconType, Sprite>();

        public static Sprite OuterFrameSprite => outerFrameSprite != null ? outerFrameSprite : (outerFrameSprite = CreateWoodBoardFrameSprite());
        public static Sprite RecessedInteriorSprite => recessedInteriorSprite != null ? recessedInteriorSprite : (recessedInteriorSprite = CreateRecessedInteriorSprite());
        public static Sprite HeaderPlaqueSprite => headerPlaqueSprite != null ? headerPlaqueSprite : (headerPlaqueSprite = CreateHeaderPlaqueSprite());
        public static Sprite PlankCardSprite => plankCardSprite != null ? plankCardSprite : (plankCardSprite = CreatePlankCardSprite());
        public static Sprite RivetedWoodPlankSprite => rivetedWoodPlankSprite != null ? rivetedWoodPlankSprite : (rivetedWoodPlankSprite = CreateCornerRivetedPlankSprite("Proc_RivetedWoodPlank", PlankFill, WoodFrameOuterStroke, CloseButtonHighlight, ToggleKnobRim, true, 121));
        public static Sprite AgedWoodPlankSprite => agedWoodPlankSprite != null ? agedWoodPlankSprite : (agedWoodPlankSprite = CreateCornerRivetedPlankSprite("Proc_AgedWoodPlank", AgedWoodFill, AgedWoodBorder, AgedWoodTopBevel, RivetShadow, false, 222));
        public static Sprite MdasOrangePlankSprite => mdasOrangePlankSprite != null ? mdasOrangePlankSprite : (mdasOrangePlankSprite = CreateCornerRivetedPlankSprite("Proc_MdasOrangePlank", MdasOrangeFill, WoodFrameOuterStroke, MdasGoldTrim, IconGoldenTan, true, 333, MdasOrangeDeep));
        public static Sprite StoneWoodBlockSprite => stoneWoodBlockSprite != null ? stoneWoodBlockSprite : (stoneWoodBlockSprite = CreateCornerRivetedPlankSprite("Proc_StoneWoodBlock", StoneWoodFill, StoneWoodBorder, StoneWoodHighlight, StoneWoodBorder, false, 444));
        public static Sprite PillWoodButtonSprite => pillWoodButtonSprite != null ? pillWoodButtonSprite : (pillWoodButtonSprite = CreatePillWoodButtonSprite());
        public static Sprite FeltFooterSprite => feltFooterSprite != null ? feltFooterSprite : (feltFooterSprite = CreateFeltFooterSprite());
        public static Sprite ToggleTrackOffSprite => toggleTrackOffSprite != null ? toggleTrackOffSprite : (toggleTrackOffSprite = CreateToggleTrackSprite(ToggleTrackOff, false));
        public static Sprite ToggleTrackOnSprite => toggleTrackOnSprite != null ? toggleTrackOnSprite : (toggleTrackOnSprite = CreateToggleTrackSprite(ToggleTrackOn, true));
        public static Sprite KnobCircleSprite => knobCircleSprite != null ? knobCircleSprite : (knobCircleSprite = CreateKnobCircleSprite());
        public static Sprite RivetSprite => rivetSprite != null ? rivetSprite : (rivetSprite = CreateRivetSprite());
        public static Sprite SoftShadowSprite => softShadowSprite != null ? softShadowSprite : (softShadowSprite = CreateSoftShadowSprite());
        public static Sprite SliderTrackSprite => sliderTrackSprite != null ? sliderTrackSprite : (sliderTrackSprite = CreateSliderTrackSprite());
        public static Sprite SliderFillSprite => sliderFillSprite != null ? sliderFillSprite : (sliderFillSprite = CreateSliderFillSprite());
        public static Sprite StepperTroughSprite => stepperTroughSprite != null ? stepperTroughSprite : (stepperTroughSprite = CreateStepperTroughSprite());
        public static Sprite StepperActiveSprite => stepperActiveSprite != null ? stepperActiveSprite : (stepperActiveSprite = CreateStepperTabSprite(true));
        public static Sprite StepperInactiveSprite => stepperInactiveSprite != null ? stepperInactiveSprite : (stepperInactiveSprite = CreateStepperTabSprite(false));
        public static Sprite ScrollThumbSprite => scrollThumbSprite != null ? scrollThumbSprite : (scrollThumbSprite = CreateScrollThumbSprite());
        public static Sprite WoodenBarTroughSprite => woodenBarTroughSprite != null ? woodenBarTroughSprite : (woodenBarTroughSprite = CreateWoodenBarTroughSprite());
        public static Sprite HpGreenFillSprite => hpGreenFillSprite != null ? hpGreenFillSprite : (hpGreenFillSprite = CreateBeveledBarFillSprite("Proc_HpGreenFill", HpGreenFill, HpGreenHighlight, HpGreenBorder));
        public static Sprite HpRedFillSprite => hpRedFillSprite != null ? hpRedFillSprite : (hpRedFillSprite = CreateBeveledBarFillSprite("Proc_HpRedFill", HpRedFill, HpRedHighlight, HpRedBorder));
        public static Sprite TimerGoldFillSprite => timerGoldFillSprite != null ? timerGoldFillSprite : (timerGoldFillSprite = CreateBeveledBarFillSprite("Proc_TimerGoldFill", TimerAmberFill, TimerAmberHighlight, TimerAmberBorder));
        public static Sprite WoodAnswerTileSprite => woodAnswerTileSprite != null ? woodAnswerTileSprite : (woodAnswerTileSprite = CreateNotchedAnswerTileSprite("Proc_WoodAnswerTile", PlankFill, WoodFrameOuterStroke, CloseButtonHighlight, ToggleKnobRim, 511));
        public static Sprite WoodAnswerCorrectSprite => woodAnswerCorrectSprite != null ? woodAnswerCorrectSprite : (woodAnswerCorrectSprite = CreateNotchedAnswerTileSprite("Proc_WoodAnswerCorrect", AnswerCorrectFill, AnswerCorrectBorder, AnswerCorrectHighlight, ToggleKnobFace, 612));
        public static Sprite WoodAnswerWrongSprite => woodAnswerWrongSprite != null ? woodAnswerWrongSprite : (woodAnswerWrongSprite = CreateNotchedAnswerTileSprite("Proc_WoodAnswerWrong", AnswerWrongFill, AnswerWrongBorder, AnswerWrongHighlight, ToggleKnobRim, 713));
        public static Sprite WoodResumePlankSprite => woodResumePlankSprite != null ? woodResumePlankSprite : (woodResumePlankSprite = CreateCornerRivetedPlankSprite("Proc_WoodResumePlank", MdasOrangeFill, WoodFrameOuterStroke, MdasGoldTrim, ToggleKnobFace, true, 814, PlankFill));
        public static Sprite WoodFeltSavePlankSprite => woodFeltSavePlankSprite != null ? woodFeltSavePlankSprite : (woodFeltSavePlankSprite = CreateFeltInsetPlankSprite());
        public static Sprite WoodCrimsonPlankSprite => woodCrimsonPlankSprite != null ? woodCrimsonPlankSprite : (woodCrimsonPlankSprite = CreateCornerRivetedPlankSprite("Proc_WoodCrimsonPlank", CrimsonMahoganyFill, CrimsonMahoganyBorder, CrimsonMahoganyHighlight, IconGoldenTan, true, 915));

        public static Sprite GetIconSprite(SettingIconType iconType)
        {
            if (iconCache.TryGetValue(iconType, out Sprite cached) && cached != null)
            {
                return cached;
            }

            Sprite created = CreateEmbossedIconSprite(iconType);
            iconCache[iconType] = created;
            return created;
        }

        #region Helper Math & Color

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c)) return c;
            return Color.magenta;
        }

        private static float RoundedRectSDF(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x) - halfSize.x + radius, Mathf.Abs(p.y) - halfSize.y + radius);
            return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude - radius;
        }

        private static float SegmentSDF(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float denom = Vector2.Dot(ba, ba);
            float h = denom > 1e-6f ? Mathf.Clamp01(Vector2.Dot(pa, ba) / denom) : 0f;
            return (pa - ba * h).magnitude;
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

        private static float WoodGrainFactor(int x, int y, int seed, bool horizontal = true)
        {
            float primary = horizontal ? y : x;
            float secondary = horizontal ? x : y;
            float wave = Mathf.Sin(primary * 0.42f + Mathf.Sin(secondary * 0.08f + seed) * 1.8f);
            float fine = Mathf.Sin(primary * 1.15f + seed * 2.1f) * 0.4f;
            float grain = (wave * 0.6f + fine) * 0.032f;
            float speck = (Hash2D(x, y, seed) - 0.5f) * 0.02f;
            return 1f + grain + speck;
        }

        private static float FeltNoiseFactor(int x, int y, int seed)
        {
            float n1 = Hash2D(x, y, seed) - 0.5f;
            float n2 = Hash2D(x / 2, y / 2, seed + 19) - 0.5f;
            float weave = Mathf.Sin((x + y) * 0.7f) * 0.012f;
            return 1f + n1 * 0.08f + n2 * 0.045f + weave;
        }

        private static Color MultiplyRGB(Color c, float factor)
        {
            return new Color(
                Mathf.Clamp01(c.r * factor),
                Mathf.Clamp01(c.g * factor),
                Mathf.Clamp01(c.b * factor),
                c.a
            );
        }

        private static Sprite FinalizeSprite(Texture2D tex, Vector4 border)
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
                border
            );
        }

        #endregion

        #region Procedural 9-Slice Textures

        /// <summary>
        /// Outer vertical wooden board frame: #8C4A27 warm medium wood, #4A2311 outer bevel stroke,
        /// #B86B3D inner highlight, subtle wood grain.
        /// </summary>
        private static Sprite CreateWoodBoardFrameSprite()
        {
            const int size = 96;
            const float radius = 20f;
            const float outerStroke = 3.5f;
            const float innerRimDepth = 16f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "Proc_WoodBoardFrame";
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            Vector2 half = new Vector2(size * 0.5f - 1f, size * 0.5f - 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);

                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (d > -outerStroke)
                    {
                        // Outer dark wood bevel stroke (#4A2311)
                        col = WoodFrameOuterStroke;
                    }
                    else if (d > -(outerStroke + 3.2f))
                    {
                        // Outer top/left highlight bevel vs bottom/right shade
                        float bevelBias = Mathf.Clamp01((p.y / half.y) * 0.55f - (p.x / half.x) * 0.25f + 0.55f);
                        col = Color.Lerp(WoodFrameShade, WoodFrameInnerHighlight, bevelBias);
                    }
                    else if (d < -(innerRimDepth - 2.2f) && d > -(innerRimDepth + 1.5f))
                    {
                        // Inner frame highlight ring (#B86B3D)
                        col = WoodFrameInnerHighlight;
                    }
                    else
                    {
                        // Warm medium wood fill (#8C4A27) with subtle vertical gradient + grain
                        float verticalGrad = Mathf.Lerp(0.93f, 1.05f, y / (float)(size - 1));
                        col = MultiplyRGB(WoodFrameFill, WoodGrainFactor(x, y, 101, true) * verticalGrad);
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(26f, 26f, 26f, 26f));
        }

        /// <summary>
        /// Deep espresso-brown recessed interior (#261409) with inset shadow border.
        /// </summary>
        private static Sprite CreateRecessedInteriorSprite()
        {
            const int size = 64;
            const float radius = 12f;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "Proc_RecessedInterior";
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            Vector2 half = new Vector2(size * 0.5f - 1f, size * 0.5f - 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);

                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col = MultiplyRGB(RecessedInteriorFill, WoodGrainFactor(x, y, 202, true));

                    // Subtle recessed dark border along top and sides
                    if (d > -3.5f)
                    {
                        float rim = Mathf.Clamp01((d + 3.5f) / 3.5f);
                        bool isBottomEdge = p.y < -half.y + 6f;
                        col = Color.Lerp(col, isBottomEdge ? RecessedInteriorRim : RecessedInteriorShadow, rim * 0.85f);
                    }
                    else if (y > size - 10)
                    {
                        // Soft top inner drop shadow
                        float t = Mathf.Clamp01((y - (size - 10)) / 10f);
                        col = Color.Lerp(col, RecessedInteriorShadow, t * 0.45f);
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(16f, 16f, 16f, 16f));
        }

        /// <summary>
        /// Centered wooden top header plaque (#6E351A fill, #A65B33 raised inner rim, #4A2311 stroke).
        /// </summary>
        private static Sprite CreateHeaderPlaqueSprite()
        {
            const int w = 96;
            const int h = 64;
            const float radius = 14f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Proc_HeaderPlaque";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);

                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (d > -3.0f)
                    {
                        col = WoodFrameOuterStroke;
                    }
                    else if (d > -6.0f)
                    {
                        // Raised inner rim (#A65B33) brighter on top, darker on bottom
                        float topFactor = Mathf.Clamp01((p.y / half.y) * 0.6f + 0.65f);
                        col = Color.Lerp(WoodFrameOuterStroke, HeaderPlaqueInnerRim, topFactor);
                    }
                    else
                    {
                        float grad = Mathf.Lerp(0.92f, 1.07f, y / (float)(h - 1));
                        col = MultiplyRGB(HeaderPlaqueFill, WoodGrainFactor(x, y, 303, true) * grad);
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(22f, 18f, 22f, 18f));
        }

        /// <summary>
        /// Horizontally stacked rounded wooden plank card (#9C542E fill, #522611 border, #B86D41 top inner bevel).
        /// </summary>
        private static Sprite CreatePlankCardSprite()
        {
            const int w = 96;
            const int h = 64;
            const float radius = 12f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Proc_PlankCard";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);

                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (d > -2.6f)
                    {
                        col = PlankBorder;
                    }
                    else if (d > -5.2f && p.y > 0f)
                    {
                        // Top inner bevel highlight (#B86D41)
                        float bevelT = Mathf.Clamp01(p.y / (half.y * 0.65f));
                        col = Color.Lerp(PlankFill, PlankTopBevel, bevelT);
                    }
                    else if (d > -5.2f && p.y < 0f)
                    {
                        // Bottom subtle bevel shade
                        float shadeT = Mathf.Clamp01(-p.y / (half.y * 0.65f));
                        col = Color.Lerp(PlankFill, PlankBottomShade, shadeT * 0.75f);
                    }
                    else
                    {
                        float grad = Mathf.Lerp(0.95f, 1.04f, y / (float)(h - 1));
                        col = MultiplyRGB(PlankFill, WoodGrainFactor(x, y, 404, true) * grad);
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(18f, 16f, 18f, 16f));
        }

        /// <summary>
        /// Parameterized beveled wooden/stone plank generator with weathered wood grain,
        /// optional gold-highlighted trim, and optional metallic brass corner rivets.
        /// Sliced borders preserve all four corners and rivets at any button width/height.
        /// </summary>
        private static Sprite CreateCornerRivetedPlankSprite(
            string textureName,
            Color fillColor,
            Color outerBorderColor,
            Color topBevelColor,
            Color goldTrimColor,
            bool drawCornerRivets,
            int grainSeed,
            Color? bottomTintColor = null)
        {
            const int w = 128;
            const int h = 72;
            const float radius = 12f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = textureName;
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);
            Color baseBottom = bottomTintColor ?? MultiplyRGB(fillColor, 0.78f);

            Vector2[] rivetCenters = drawCornerRivets
                ? new[]
                {
                    new Vector2(13f, 13f),
                    new Vector2(w - 14f, 13f),
                    new Vector2(13f, h - 14f),
                    new Vector2(w - 14f, h - 14f)
                }
                : null;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (d > -3.0f)
                    {
                        col = outerBorderColor;
                    }
                    else if (d > -5.2f)
                    {
                        // Outer inner-trim: bright gold/top bevel on top & sides, deeper shade along bottom
                        float topMask = Mathf.Clamp01((p.y / half.y) * 0.65f + 0.55f);
                        col = Color.Lerp(goldTrimColor, topBevelColor, topMask);
                    }
                    else if (d > -7.2f && p.y < 0f)
                    {
                        float shade = Mathf.Clamp01(-p.y / (half.y * 0.6f));
                        col = Color.Lerp(fillColor, baseBottom, shade * 0.75f);
                    }
                    else
                    {
                        float verticalGrad = Mathf.Lerp(0.88f, 1.06f, y / (float)(h - 1));
                        Color gradFill = Color.Lerp(baseBottom, fillColor, Mathf.Clamp01(y / (float)(h - 1) * 1.15f));
                        col = MultiplyRGB(gradFill, WoodGrainFactor(x, y, grainSeed, true) * verticalGrad);
                    }

                    // Draw metallic brass/bronze corner rivets (#C9A679)
                    if (rivetCenters != null)
                    {
                        Vector2 px = new Vector2(x, y);
                        for (int r = 0; r < rivetCenters.Length; r++)
                        {
                            Vector2 rp = px - rivetCenters[r];
                            float dist = rp.magnitude;
                            const float rivetRadius = 4.3f;
                            if (dist < rivetRadius + 0.8f)
                            {
                                float rAlpha = Mathf.Clamp01(rivetRadius - dist + 0.5f);
                                Color rCol;
                                if (dist > rivetRadius - 1.3f)
                                {
                                    rCol = outerBorderColor;
                                }
                                else
                                {
                                    float light = Mathf.Clamp01((-rp.x * 0.5f + rp.y * 0.7f) / rivetRadius + 0.55f);
                                    rCol = Color.Lerp(RivetShadow, RivetMetallicTan, light);
                                    float spec = Mathf.Clamp01(1f - (rp - new Vector2(-1f, 1.2f)).magnitude / 2.2f);
                                    rCol = Color.Lerp(rCol, RivetHighlight, spec * 0.7f);
                                }
                                col = Color.Lerp(col, rCol, rAlpha);
                            }
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(22f, 22f, 22f, 22f));
        }

        /// <summary>
        /// Recessed dark espresso HP/timer bar trough (#23140B) wrapped in a subtle carved wood rim (#4A2311 / #6E351A).
        /// </summary>
        private static Sprite CreateWoodenBarTroughSprite()
        {
            const int w = 96;
            const int h = 32;
            const float radius = 8f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Proc_WoodenBarTrough";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (d > -2.2f)
                    {
                        col = WoodFrameOuterStroke;
                    }
                    else if (d > -4.2f)
                    {
                        col = Color.Lerp(WoodFrameFill, ToggleKnobRim, p.y < 0f ? 0.30f : 0.08f);
                    }
                    else
                    {
                        float innerShade = p.y > half.y - 7.5f ? 0.72f : 1.0f;
                        col = MultiplyRGB(ToggleTrackOff, WoodGrainFactor(x, y, 701, true) * innerShade);
                        if (d > -6.0f && p.y > 0f)
                        {
                            col = Color.Lerp(col, ToggleTrackInnerShadow, 0.55f);
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(12f, 10f, 12f, 10f));
        }

        /// <summary>
        /// Beveled glossy fill bar for Player HP (emerald green), Enemy HP (crimson ruby), and Turn Timer (bright amber).
        /// </summary>
        private static Sprite CreateBeveledBarFillSprite(string spriteName, Color baseCol, Color topHighlight, Color borderCol)
        {
            const int w = 64;
            const int h = 24;
            const float radius = 6f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = spriteName;
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                float normY = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (d > -1.8f)
                    {
                        col = borderCol;
                    }
                    else
                    {
                        if (normY > 0.56f)
                        {
                            float hiT = Mathf.Clamp01((normY - 0.56f) / 0.36f);
                            col = Color.Lerp(baseCol, topHighlight, hiT * 0.85f);
                        }
                        else
                        {
                            float lowT = Mathf.Clamp01((0.56f - normY) / 0.56f);
                            col = Color.Lerp(baseCol, borderCol, lowT * 0.32f);
                        }

                        if (normY > 0.72f && normY < 0.86f)
                        {
                            col = Color.Lerp(col, Color.white, 0.14f);
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(8f, 6f, 8f, 6f));
        }

        /// <summary>
        /// Notched wooden answer tile sprite with beveled frame, subtle wood-grain, and brass-corner accent notches.
        /// </summary>
        private static Sprite CreateNotchedAnswerTileSprite(
            string spriteName,
            Color fillCol,
            Color borderCol,
            Color topHighlightCol,
            Color cornerTrimCol,
            int seed)
        {
            const int w = 128;
            const int h = 64;
            const float radius = 12f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = spriteName;
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (d > -3.0f)
                    {
                        col = borderCol;
                    }
                    else if (d > -6.0f && p.y > 0f)
                    {
                        col = Color.Lerp(fillCol, topHighlightCol, 0.82f);
                    }
                    else if (d > -6.0f && p.y < 0f)
                    {
                        col = Color.Lerp(fillCol, borderCol, 0.42f);
                    }
                    else
                    {
                        float grad = Mathf.Lerp(0.90f, 1.07f, y / (float)(h - 1));
                        col = MultiplyRGB(fillCol, grad * WoodGrainFactor(x, y, seed, true));

                        // Subtle inner carved groove
                        float innerD = RoundedRectSDF(p, half - new Vector2(8f, 8f), Mathf.Max(4f, radius - 5f));
                        if (Mathf.Abs(innerD) < 1.15f)
                        {
                            col = Color.Lerp(col, borderCol, 0.30f);
                        }
                    }

                    // Four small brass corner accent notches inside the beveled frame
                    if (d <= -3.0f)
                    {
                        float rx = Mathf.Abs(p.x) - (half.x - 11f);
                        float ry = Mathf.Abs(p.y) - (half.y - 11f);
                        float notchDist = new Vector2(rx, ry).magnitude;
                        if (notchDist < 3.4f)
                        {
                            float nAlpha = Mathf.Clamp01(3.4f - notchDist);
                            Color notchCol = ry > 0f ? RivetHighlight : cornerTrimCol;
                            col = Color.Lerp(col, notchCol, nAlpha * 0.90f);
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(18f, 18f, 18f, 18f));
        }

        /// <summary>
        /// Tactile wooden plank framing a recessed mossy-olive felt center strip (#4D5928) for Save Game actions.
        /// </summary>
        private static Sprite CreateFeltInsetPlankSprite()
        {
            const int w = 160;
            const int h = 64;
            const float radius = 14f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Proc_WoodFeltSavePlank";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    float innerD = RoundedRectSDF(p, half - new Vector2(8f, 7f), 8f);
                    if (d > -3.0f)
                    {
                        col = WoodFrameOuterStroke;
                    }
                    else if (innerD > 0f)
                    {
                        float woodShade = p.y > 0f ? 1.12f : 0.88f;
                        col = MultiplyRGB(PlankFill, woodShade * WoodGrainFactor(x, y, 888, true));
                        if (d > -5.5f && p.y > 0f)
                        {
                            col = Color.Lerp(col, CloseButtonHighlight, 0.65f);
                        }
                    }
                    else if (innerD > -2.0f)
                    {
                        col = FeltFooterInnerBorder;
                    }
                    else
                    {
                        col = MultiplyRGB(FeltFooterFill, FeltNoiseFactor(x, y, 889));
                        if (innerD > -4.5f && p.y > 0f)
                        {
                            col = Color.Lerp(col, FeltFooterDeepShadow, 0.35f);
                        }
                    }

                    // Four corner brass rivets on the wooden border
                    if (d <= -3.0f)
                    {
                        float rx = Mathf.Abs(p.x) - (half.x - 12f);
                        float ry = Mathf.Abs(p.y) - (half.y - 11f);
                        float rDist = new Vector2(rx, ry).magnitude;
                        if (rDist < 3.6f)
                        {
                            float rAlpha = Mathf.Clamp01(3.6f - rDist);
                            Color rCol = ry > 0.6f ? RivetHighlight : RivetMetallicTan;
                            col = Color.Lerp(col, rCol, rAlpha);
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(20f, 18f, 20f, 18f));
        }

        /// <summary>
        /// Wide pill-shaped raised wooden button (#9C542E fill, #4A2311 border, #C27849 top highlight).
        /// </summary>
        private static Sprite CreatePillWoodButtonSprite()
        {
            const int w = 128;
            const int h = 64;
            const float radius = 30f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Proc_PillWoodButton";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);

                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (d > -3.0f)
                    {
                        col = WoodFrameOuterStroke;
                    }
                    else if (d > -6.5f && p.y > 0f)
                    {
                        float t = Mathf.Clamp01(p.y / (half.y * 0.55f));
                        col = Color.Lerp(PlankFill, CloseButtonHighlight, t);
                    }
                    else if (d > -6.5f && p.y < 0f)
                    {
                        float t = Mathf.Clamp01(-p.y / (half.y * 0.55f));
                        col = Color.Lerp(PlankFill, PlankBottomShade, t * 0.85f);
                    }
                    else
                    {
                        float grad = Mathf.Lerp(0.93f, 1.07f, y / (float)(h - 1));
                        col = MultiplyRGB(PlankFill, WoodGrainFactor(x, y, 505, true) * grad);
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(32f, 14f, 32f, 14f));
        }

        /// <summary>
        /// Recessed mossy-olive felt footer strip (#4D5928 fill, #333C18 inner border, subtle felt stipple).
        /// </summary>
        private static Sprite CreateFeltFooterSprite()
        {
            const int w = 96;
            const int h = 64;
            const float radius = 10f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Proc_FeltFooter";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);

                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col = MultiplyRGB(FeltFooterFill, FeltNoiseFactor(x, y, 606));

                    if (d > -3.2f)
                    {
                        // Inner border (#333C18)
                        col = FeltFooterInnerBorder;
                    }
                    else if (d > -7.0f)
                    {
                        // Soft inset recessed shadow along top/left edges
                        float t = Mathf.Clamp01((d + 7.0f) / 3.8f);
                        float topBias = p.y > 0f ? 0.6f : 0.25f;
                        col = Color.Lerp(col, FeltFooterDeepShadow, t * topBias);
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(16f, 16f, 16f, 16f));
        }

        /// <summary>
        /// Recessed pill toggle track: dark slot (#23140B) for OFF or soft mossy-olive tinted slot for ON.
        /// </summary>
        private static Sprite CreateToggleTrackSprite(Color baseFill, bool isOn)
        {
            const int w = 96;
            const int h = 48;
            const float radius = 22f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = isOn ? "Proc_ToggleTrackOn" : "Proc_ToggleTrackOff";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);

                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (d > -2.5f)
                    {
                        // Subtle wooden bevel edge around recessed slot
                        col = p.y < 0f ? PlankTopBevel : PlankBorder;
                    }
                    else if (d > -5.5f)
                    {
                        // Deep recessed inner rim (#23140B / shadow)
                        col = ToggleTrackInnerShadow;
                    }
                    else
                    {
                        float grad = Mathf.Lerp(1.06f, 0.85f, y / (float)(h - 1)); // Darker at top = recessed!
                        col = MultiplyRGB(baseFill, grad);
                        if (isOn)
                        {
                            col = MultiplyRGB(col, FeltNoiseFactor(x, y, 707));
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(24f, 10f, 24f, 10f));
        }

        /// <summary>
        /// Circular warm cream-gold knob (#F5E0A3 with #B88B4A rim and subtle top highlight & drop shadow).
        /// </summary>
        private static Sprite CreateKnobCircleSprite()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "Proc_ToggleKnob";
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f + 1.2f);
            Vector2 shadowCenter = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f - 2.0f);
            const float radius = 25.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 pos = new Vector2(x, y);
                    float dist = (pos - center).magnitude;
                    float shadowDist = (pos - shadowCenter).magnitude;

                    float knobAlpha = Mathf.Clamp01(radius - dist + 0.5f);
                    float shadowAlpha = Mathf.Clamp01((radius + 1.5f - shadowDist) / 4.5f) * 0.50f;

                    if (knobAlpha <= 0.001f && shadowAlpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color knobCol;
                    if (dist > radius - 3.6f)
                    {
                        // Outer warm bronze-gold rim (#B88B4A)
                        float rimLight = Mathf.Clamp01(((y - center.y) / radius) * 0.4f + 0.55f);
                        knobCol = Color.Lerp(WoodFrameOuterStroke, ToggleKnobRim, rimLight);
                    }
                    else
                    {
                        // Warm cream-gold circular button face (#F5E0A3) with top-left specular sheen
                        Vector2 norm = (pos - center) / radius;
                        float grad = Mathf.Lerp(0.90f, 1.06f, norm.y * 0.5f + 0.5f);
                        knobCol = MultiplyRGB(ToggleKnobFace, grad);

                        // Subtle crescent top highlight
                        float sheen = Mathf.Clamp01(1f - (pos - (center + new Vector2(-4f, 8f))).magnitude / 13f);
                        knobCol = Color.Lerp(knobCol, ToggleKnobHighlight, sheen * 0.55f);
                    }

                    // Composite knob over soft drop shadow
                    Color shadowCol = new Color(ToggleTrackInnerShadow.r, ToggleTrackInnerShadow.g, ToggleTrackInnerShadow.b, shadowAlpha);
                    Color finalCol = Color.Lerp(shadowCol, knobCol, knobAlpha);
                    finalCol.a = Mathf.Max(knobAlpha, shadowAlpha);
                    tex.SetPixel(x, y, finalCol);
                }
            }

            return FinalizeSprite(tex, Vector4.zero);
        }

        /// <summary>
        /// Small metallic/wooden corner rivet (#C9A679) for top-left inner corner of recessed panel.
        /// </summary>
        private static Sprite CreateRivetSprite()
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "Proc_CornerRivet";
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            const float radius = 12.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float dist = p.magnitude;
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);

                    if (alpha <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    Color col;
                    if (dist > radius - 2.4f)
                    {
                        col = WoodFrameOuterStroke;
                    }
                    else
                    {
                        // Metallic/wooden spherical shading
                        float light = Mathf.Clamp01((-p.x * 0.5f + p.y * 0.7f) / radius + 0.5f);
                        col = Color.Lerp(RivetShadow, RivetMetallicTan, light);
                        float spec = Mathf.Clamp01(1f - (p - new Vector2(-3f, 3.5f)).magnitude / 5.5f);
                        col = Color.Lerp(col, RivetHighlight, spec * 0.75f);

                        // Subtle recessed center dimple/slot
                        float slot = SegmentSDF(p, new Vector2(-4.5f, -3f), new Vector2(4.5f, 3f));
                        if (slot < 1.3f)
                        {
                            col = Color.Lerp(col, WoodFrameOuterStroke, Mathf.Clamp01(1.3f - slot) * 0.55f);
                        }
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, Vector4.zero);
        }

        /// <summary>
        /// Soft rounded-box drop shadow sprite for header plaque and raised buttons.
        /// </summary>
        private static Sprite CreateSoftShadowSprite()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "Proc_SoftShadow";
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            Vector2 half = new Vector2(size * 0.5f - 10f, size * 0.5f - 10f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, 12f);
                    float a = Mathf.Clamp01(1f - (d + 2f) / 11f);
                    a = a * a * 0.55f;
                    tex.SetPixel(x, y, new Color(0.05f, 0.02f, 0.01f, a));
                }
            }

            return FinalizeSprite(tex, new Vector4(22f, 22f, 22f, 22f));
        }

        private static Sprite CreateSliderTrackSprite()
        {
            const int w = 64;
            const int h = 24;
            const float radius = 10f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Proc_SliderTrack";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }

                    Color col = d > -2f
                        ? (p.y < 0f ? PlankTopBevel : PlankBorder)
                        : (p.y > 2f ? ToggleTrackInnerShadow : ToggleTrackOff);
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(12f, 6f, 12f, 6f));
        }

        private static Sprite CreateSliderFillSprite()
        {
            const int w = 64;
            const int h = 24;
            const float radius = 9f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Proc_SliderFill";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }

                    float t = Mathf.Clamp01(y / (float)(h - 1));
                    Color col = Color.Lerp(ToggleKnobRim, SliderFillSheen, t * 0.78f);
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(10f, 5f, 10f, 5f));
        }

        private static Sprite CreateStepperTroughSprite()
        {
            const int w = 64;
            const int h = 40;
            const float radius = 10f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Proc_StepperTrough";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }

                    Color col = d > -2.2f ? PlankBorder : ToggleTrackOff;
                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(12f, 12f, 12f, 12f));
        }

        private static Sprite CreateStepperTabSprite(bool active)
        {
            const int w = 64;
            const int h = 36;
            const float radius = 8f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = active ? "Proc_StepperActive" : "Proc_StepperInactive";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }

                    Color col;
                    if (active)
                    {
                        if (d > -2.0f) col = FeltFooterInnerBorder;
                        else if (d > -4.2f && p.y > 0f) col = StepperActiveHighlight;
                        else col = MultiplyRGB(StepperActiveFill, FeltNoiseFactor(x, y, 808));
                    }
                    else
                    {
                        col = d > -1.5f ? RecessedInteriorShadow : StepperInactiveFill;
                    }

                    col.a = alpha;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(10f, 10f, 10f, 10f));
        }

        private static Sprite CreateScrollThumbSprite()
        {
            const int w = 16;
            const int h = 48;
            const float radius = 7f;

            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = "Proc_ScrollThumb";
            Vector2 center = new Vector2((w - 1) * 0.5f, (h - 1) * 0.5f);
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float d = RoundedRectSDF(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f) { tex.SetPixel(x, y, Color.clear); continue; }

                    Color col = d > -1.5f ? WoodFrameOuterStroke : WoodFrameInnerHighlight;
                    col.a = alpha * 0.85f;
                    tex.SetPixel(x, y, col);
                }
            }

            return FinalizeSprite(tex, new Vector4(6f, 10f, 6f, 10f));
        }

        #endregion

        #region Procedural Embossed Golden-Tan SDF Icons (#D9A76A with #4A2311 shadow)

        private static Sprite CreateEmbossedIconSprite(SettingIconType iconType)
        {
            const int size = 48;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = $"Proc_Icon_{iconType}";

            float[,] mask = new float[size, size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Normalize coordinates to [-1, 1] with y pointing UP
                    Vector2 uv = new Vector2(
                        (x / (float)(size - 1)) * 2f - 1f,
                        (y / (float)(size - 1)) * 2f - 1f
                    );
                    float sdf = EvaluateIconSDF(iconType, uv);
                    mask[x, y] = Mathf.Clamp01(0.5f - sdf * (size * 0.42f));
                }
            }

            // Render engraved/embossed golden-tan (#D9A76A) with crisp #4A2311 drop shadow
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float fg = mask[x, y];
                    int sx = Mathf.Clamp(x - 2, 0, size - 1);
                    int sy = Mathf.Clamp(y + 2, 0, size - 1);
                    float sh = mask[sx, sy];

                    if (fg <= 0.001f && sh <= 0.001f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Subtle top highlight bevel on icon
                    float topFade = Mathf.Clamp01(y / (float)(size - 1));
                    Color fgCol = Color.Lerp(IconGoldenTan, IconHighlight, topFade * 0.35f);
                    Color shCol = new Color(WoodFrameOuterStroke.r, WoodFrameOuterStroke.g, WoodFrameOuterStroke.b, sh * 0.90f);

                    Color finalCol = Color.Lerp(shCol, fgCol, fg);
                    finalCol.a = Mathf.Max(fg, shCol.a);
                    tex.SetPixel(x, y, finalCol);
                }
            }

            return FinalizeSprite(tex, Vector4.zero);
        }

        private static float EvaluateIconSDF(SettingIconType iconType, Vector2 p)
        {
            switch (iconType)
            {
                case SettingIconType.MusicNote:
                    {
                        // Eighth-note pair: two note heads + stems + slanted top beam
                        float head1 = (new Vector2((p.x + 0.38f) * 0.85f, p.y + 0.44f)).magnitude - 0.21f;
                        float head2 = (new Vector2((p.x - 0.30f) * 0.85f, p.y + 0.32f)).magnitude - 0.21f;
                        float stem1 = SegmentSDF(p, new Vector2(-0.20f, -0.40f), new Vector2(-0.20f, 0.56f)) - 0.085f;
                        float stem2 = SegmentSDF(p, new Vector2(0.48f, -0.28f), new Vector2(0.48f, 0.68f)) - 0.085f;
                        float beam = SegmentSDF(p, new Vector2(-0.20f, 0.54f), new Vector2(0.48f, 0.68f)) - 0.11f;
                        return Mathf.Min(Mathf.Min(head1, head2), Mathf.Min(Mathf.Min(stem1, stem2), beam));
                    }

                case SettingIconType.Speaker:
                    {
                        // Speaker box + flared cone + two sound wave arcs
                        float box = RoundedRectSDF(p - new Vector2(-0.48f, 0f), new Vector2(0.20f, 0.24f), 0.06f);
                        float cone = 1f;
                        if (p.x >= -0.34f && p.x <= 0.12f)
                        {
                            float t = (p.x + 0.34f) / 0.46f;
                            float halfH = Mathf.Lerp(0.22f, 0.56f, t);
                            cone = Mathf.Max(Mathf.Abs(p.y) - halfH, Mathf.Max(-0.34f - p.x, p.x - 0.12f));
                        }
                        else
                        {
                            cone = SegmentSDF(p, new Vector2(-0.30f, 0f), new Vector2(0.08f, 0f)) - 0.22f;
                        }
                        float arc1 = Mathf.Abs((p - new Vector2(0.10f, 0f)).magnitude - 0.34f) - 0.075f;
                        if (p.x < 0.18f || Mathf.Abs(p.y) > 0.38f) arc1 = 1f;
                        float arc2 = Mathf.Abs((p - new Vector2(0.10f, 0f)).magnitude - 0.60f) - 0.075f;
                        if (p.x < 0.24f || Mathf.Abs(p.y) > 0.56f) arc2 = 1f;
                        return Mathf.Min(Mathf.Min(box, cone), Mathf.Min(arc1, arc2));
                    }

                case SettingIconType.Eye:
                    {
                        // Almond outline + iris circle + pupil cutout
                        float topArc = (p - new Vector2(0f, -0.58f)).magnitude - 0.96f;
                        float botArc = (p - new Vector2(0f, 0.58f)).magnitude - 0.96f;
                        float almond = Mathf.Max(topArc, botArc);
                        float outline = Mathf.Abs(almond) - 0.09f;
                        float iris = p.magnitude - 0.28f;
                        float pupil = -(p.magnitude - 0.11f);
                        float ring = Mathf.Max(iris, pupil);
                        return Mathf.Min(outline, ring);
                    }

                case SettingIconType.Clock:
                    {
                        float ring = Mathf.Abs(p.magnitude - 0.64f) - 0.09f;
                        float hand1 = SegmentSDF(p, Vector2.zero, new Vector2(0f, 0.38f)) - 0.075f;
                        float hand2 = SegmentSDF(p, Vector2.zero, new Vector2(0.28f, -0.14f)) - 0.075f;
                        float centerDot = p.magnitude - 0.11f;
                        return Mathf.Min(Mathf.Min(ring, centerDot), Mathf.Min(hand1, hand2));
                    }

                case SettingIconType.Bell:
                    {
                        // Classic bell silhouette + clapper + top ring
                        float dome = (p - new Vector2(0f, 0.14f)).magnitude - 0.42f;
                        float body = RoundedRectSDF(p - new Vector2(0f, -0.10f), new Vector2(0.42f, 0.28f), 0.08f);
                        float rim = RoundedRectSDF(p - new Vector2(0f, -0.34f), new Vector2(0.58f, 0.11f), 0.09f);
                        float clapper = (p - new Vector2(0f, -0.56f)).magnitude - 0.15f;
                        float topLoop = (p - new Vector2(0f, 0.60f)).magnitude - 0.12f;
                        return Mathf.Min(Mathf.Min(dome, body), Mathf.Min(rim, Mathf.Min(clapper, topLoop)));
                    }

                case SettingIconType.Pause:
                    {
                        float barL = RoundedRectSDF(p - new Vector2(-0.28f, 0f), new Vector2(0.16f, 0.54f), 0.08f);
                        float barR = RoundedRectSDF(p - new Vector2(0.28f, 0f), new Vector2(0.16f, 0.54f), 0.08f);
                        return Mathf.Min(barL, barR);
                    }

                case SettingIconType.Shield:
                    {
                        // Medieval heater shield with engraved cross/chevron
                        float upper = RoundedRectSDF(p - new Vector2(0f, 0.22f), new Vector2(0.56f, 0.42f), 0.12f);
                        float lower = 1f;
                        if (p.y <= 0.20f)
                        {
                            float t = Mathf.Clamp01((0.20f - p.y) / 0.92f);
                            float halfW = Mathf.Lerp(0.56f, 0.02f, t * t);
                            lower = Mathf.Max(Mathf.Abs(p.x) - halfW, -0.72f - p.y);
                        }
                        float shield = Mathf.Min(upper, lower);
                        // Slight inner hollow for crisp crest styling
                        float inner = shield + 0.14f;
                        float crestBarV = SegmentSDF(p, new Vector2(0f, -0.36f), new Vector2(0f, 0.36f)) - 0.08f;
                        float crestBarH = SegmentSDF(p, new Vector2(-0.26f, 0.10f), new Vector2(0.26f, 0.10f)) - 0.08f;
                        float border = Mathf.Max(shield, -inner);
                        return Mathf.Min(border, Mathf.Min(crestBarV, crestBarH));
                    }

                case SettingIconType.Sparkle:
                    {
                        // Four-point star sparkle + tiny accent star
                        float sx = Mathf.Abs(p.x);
                        float sy = Mathf.Abs(p.y);
                        float starMain = Mathf.Pow(sx, 0.65f) + Mathf.Pow(sy, 0.65f) - 0.72f;
                        Vector2 q = p - new Vector2(0.50f, 0.48f);
                        float starMini = (Mathf.Pow(Mathf.Abs(q.x), 0.7f) + Mathf.Pow(Mathf.Abs(q.y), 0.7f) - 0.32f);
                        return Mathf.Min(starMain * 0.75f, starMini * 0.75f);
                    }

                case SettingIconType.Sun:
                    {
                        float core = p.magnitude - 0.32f;
                        float rays = 1f;
                        for (int i = 0; i < 8; i++)
                        {
                            float ang = i * Mathf.PI * 0.25f;
                            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                            float ray = SegmentSDF(p, dir * 0.48f, dir * 0.70f) - 0.075f;
                            rays = Mathf.Min(rays, ray);
                        }
                        return Mathf.Min(core, rays);
                    }

                case SettingIconType.Resize:
                    {
                        // Frame with diagonal expand arrows
                        float frame = Mathf.Abs(RoundedRectSDF(p, new Vector2(0.58f, 0.50f), 0.12f)) - 0.075f;
                        float diag = SegmentSDF(p, new Vector2(-0.26f, -0.22f), new Vector2(0.26f, 0.22f)) - 0.075f;
                        float tip1 = SegmentSDF(p, new Vector2(0.26f, 0.22f), new Vector2(0.06f, 0.22f)) - 0.065f;
                        float tip2 = SegmentSDF(p, new Vector2(0.26f, 0.22f), new Vector2(0.26f, 0.02f)) - 0.065f;
                        return Mathf.Min(Mathf.Min(frame, diag), Mathf.Min(tip1, tip2));
                    }

                case SettingIconType.Book:
                    {
                        // Open book with spine and page lines
                        float pageL = RoundedRectSDF(p - new Vector2(-0.34f, 0f), new Vector2(0.30f, 0.50f), 0.08f);
                        float pageR = RoundedRectSDF(p - new Vector2(0.34f, 0f), new Vector2(0.30f, 0.50f), 0.08f);
                        float book = Mathf.Min(pageL, pageR);
                        float hollowL = RoundedRectSDF(p - new Vector2(-0.34f, 0.02f), new Vector2(0.18f, 0.36f), 0.04f);
                        float hollowR = RoundedRectSDF(p - new Vector2(0.34f, 0.02f), new Vector2(0.18f, 0.36f), 0.04f);
                        float carved = Mathf.Max(book, -Mathf.Min(hollowL, hollowR));
                        float lineL1 = SegmentSDF(p, new Vector2(-0.46f, 0.18f), new Vector2(-0.22f, 0.18f)) - 0.045f;
                        float lineL2 = SegmentSDF(p, new Vector2(-0.46f, -0.02f), new Vector2(-0.22f, -0.02f)) - 0.045f;
                        float lineR1 = SegmentSDF(p, new Vector2(0.22f, 0.18f), new Vector2(0.46f, 0.18f)) - 0.045f;
                        float lineR2 = SegmentSDF(p, new Vector2(0.22f, -0.02f), new Vector2(0.46f, -0.02f)) - 0.045f;
                        return Mathf.Min(carved, Mathf.Min(Mathf.Min(lineL1, lineL2), Mathf.Min(lineR1, lineR2)));
                    }

                case SettingIconType.Refresh:
                    {
                        // Circular arrow
                        float angle = Mathf.Atan2(p.y, p.x); // -pi to pi
                        float arc = Mathf.Abs(p.magnitude - 0.50f) - 0.10f;
                        // Leave a gap in top-right quadrant for arrow head
                        if (angle > 0.15f && angle < 1.15f) arc = 1f;
                        float arrow1 = SegmentSDF(p, new Vector2(0.48f, 0.18f), new Vector2(0.24f, 0.32f)) - 0.08f;
                        float arrow2 = SegmentSDF(p, new Vector2(0.48f, 0.18f), new Vector2(0.62f, 0.42f)) - 0.08f;
                        return Mathf.Min(arc, Mathf.Min(arrow1, arrow2));
                    }

                case SettingIconType.Sword:
                    {
                        float blade = SegmentSDF(p, new Vector2(-0.18f, -0.18f), new Vector2(0.64f, 0.64f)) - 0.105f;
                        float guard = SegmentSDF(p, new Vector2(-0.44f, 0.08f), new Vector2(0.08f, -0.44f)) - 0.085f;
                        float grip = SegmentSDF(p, new Vector2(-0.18f, -0.18f), new Vector2(-0.56f, -0.56f)) - 0.075f;
                        float pommel = (p - new Vector2(-0.62f, -0.62f)).magnitude - 0.12f;
                        return Mathf.Min(Mathf.Min(blade, guard), Mathf.Min(grip, pommel));
                    }

                case SettingIconType.Scroll:
                    {
                        float body = RoundedRectSDF(p, new Vector2(0.46f, 0.50f), 0.08f);
                        float hollow = RoundedRectSDF(p, new Vector2(0.32f, 0.34f), 0.04f);
                        float frame = Mathf.Max(body, -hollow);
                        float topRoll = RoundedRectSDF(p - new Vector2(0f, 0.54f), new Vector2(0.58f, 0.12f), 0.10f);
                        float botRoll = RoundedRectSDF(p - new Vector2(0f, -0.54f), new Vector2(0.58f, 0.12f), 0.10f);
                        float line1 = SegmentSDF(p, new Vector2(-0.22f, 0.14f), new Vector2(0.22f, 0.14f)) - 0.055f;
                        float line2 = SegmentSDF(p, new Vector2(-0.22f, -0.06f), new Vector2(0.18f, -0.06f)) - 0.055f;
                        float line3 = SegmentSDF(p, new Vector2(-0.22f, -0.24f), new Vector2(0.10f, -0.24f)) - 0.055f;
                        return Mathf.Min(Mathf.Min(frame, Mathf.Min(topRoll, botRoll)), Mathf.Min(line1, Mathf.Min(line2, line3)));
                    }

                case SettingIconType.Gear:
                    {
                        float ringOuter = p.magnitude - 0.46f;
                        float ringInner = -(p.magnitude - 0.21f);
                        float ring = Mathf.Max(ringOuter, ringInner);
                        float teeth = 1f;
                        for (int i = 0; i < 8; i++)
                        {
                            float ang = i * Mathf.PI * 0.25f;
                            Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                            float tooth = SegmentSDF(p, dir * 0.40f, dir * 0.64f) - 0.115f;
                            teeth = Mathf.Min(teeth, tooth);
                        }
                        return Mathf.Min(ring, teeth);
                    }

                case SettingIconType.ExitDoor:
                    {
                        float frameOuter = RoundedRectSDF(p - new Vector2(-0.18f, 0f), new Vector2(0.42f, 0.60f), 0.12f);
                        float frameInner = RoundedRectSDF(p - new Vector2(-0.12f, 0f), new Vector2(0.28f, 0.44f), 0.06f);
                        float doorFrame = Mathf.Max(frameOuter, -frameInner);
                        float rightCut = RoundedRectSDF(p - new Vector2(0.22f, 0f), new Vector2(0.22f, 0.34f), 0.02f);
                        doorFrame = Mathf.Max(doorFrame, -rightCut);
                        float shaft = SegmentSDF(p, new Vector2(-0.08f, 0f), new Vector2(0.64f, 0f)) - 0.085f;
                        float head1 = SegmentSDF(p, new Vector2(0.64f, 0f), new Vector2(0.38f, 0.24f)) - 0.08f;
                        float head2 = SegmentSDF(p, new Vector2(0.64f, 0f), new Vector2(0.38f, -0.24f)) - 0.08f;
                        return Mathf.Min(doorFrame, Mathf.Min(shaft, Mathf.Min(head1, head2)));
                    }

                case SettingIconType.BackArrow:
                    {
                        float shaft = SegmentSDF(p, new Vector2(-0.48f, 0f), new Vector2(0.62f, 0f)) - 0.11f;
                        float head1 = SegmentSDF(p, new Vector2(-0.56f, 0f), new Vector2(-0.10f, 0.42f)) - 0.11f;
                        float head2 = SegmentSDF(p, new Vector2(-0.56f, 0f), new Vector2(-0.10f, -0.42f)) - 0.11f;
                        return Mathf.Min(shaft, Mathf.Min(head1, head2));
                    }

                case SettingIconType.Menu:
                    {
                        float topBar = RoundedRectSDF(p - new Vector2(0f, 0.36f), new Vector2(0.56f, 0.11f), 0.06f);
                        float midBar = RoundedRectSDF(p, new Vector2(0.56f, 0.11f), 0.06f);
                        float botBar = RoundedRectSDF(p - new Vector2(0f, -0.36f), new Vector2(0.56f, 0.11f), 0.06f);
                        return Mathf.Min(topBar, Mathf.Min(midBar, botBar));
                    }

                default:
                    return p.magnitude - 0.5f;
            }
        }

        #endregion

        #region Typography & Responsive Viewport Helpers

        /// <summary>
        /// Applies clean, plain white typography without outlines or drop shadows.
        /// </summary>
        public static void ApplyReadableFontStyle(
            TextMeshProUGUI tmp,
            Color faceColor,
            float outlineWidth = 0f,
            Color? outlineColor = null)
        {
            if (tmp == null) return;
            tmp.color = Color.white;
            tmp.extraPadding = true;

            if (tmp.fontSharedMaterial != null && tmp.fontSharedMaterial.name.EndsWith("(WoodOutline)"))
            {
                tmp.outlineWidth = 0f;
            }
        }

        /// <summary>
        /// Converts hardware safe-area insets (notches, rounded corners, home bars) into local canvas units.
        /// </summary>
        public static void GetCanvasSafePadding(
            RectTransform viewportRt,
            out float left,
            out float right,
            out float top,
            out float bottom)
        {
            left = 0f;
            right = 0f;
            top = 0f;
            bottom = 0f;

            if (viewportRt == null || Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = Screen.safeArea;
            Vector2 rectSize = viewportRt.rect.size;
            if (rectSize.x <= 1f || rectSize.y <= 1f) return;

            float scaleX = rectSize.x / Screen.width;
            float scaleY = rectSize.y / Screen.height;

            left = Mathf.Max(0f, safe.xMin * scaleX);
            right = Mathf.Max(0f, (Screen.width - safe.xMax) * scaleX);
            bottom = Mathf.Max(0f, safe.yMin * scaleY);
            top = Mathf.Max(0f, (Screen.height - safe.yMax) * scaleY);
        }

        /// <summary>
        /// Proportionally scales a centered modal container inside the usable safe-area bounds of any device.
        /// </summary>
        public static float FitModalToViewport(
            RectTransform modalRt,
            RectTransform viewportRt,
            Vector2 baseSize,
            float topOverflow = 0f,
            float bottomOverflow = 0f,
            float minScale = 0.36f)
        {
            if (modalRt == null || viewportRt == null) return 1f;

            Vector2 viewSize = viewportRt.rect.size;
            if (viewSize.x <= 1f || viewSize.y <= 1f) return 1f;

            GetCanvasSafePadding(viewportRt, out float safeLeft, out float safeRight, out float safeTop, out float safeBottom);

            float usableW = Mathf.Max(180f, viewSize.x - safeLeft - safeRight - 36f);
            float usableH = Mathf.Max(180f, viewSize.y - safeTop - safeBottom - 36f);

            float requiredW = Mathf.Max(1f, baseSize.x);
            float requiredH = Mathf.Max(1f, baseSize.y + topOverflow + bottomOverflow);

            float fitScale = Mathf.Clamp(Mathf.Min(usableW / requiredW, usableH / requiredH), minScale, 1.0f);
            modalRt.localScale = new Vector3(fitScale, fitScale, 1f);

            // Center within safe area vertical bias if notch/home bar is asymmetric
            float safeCenterOffsetX = (safeLeft - safeRight) * 0.5f;
            float safeCenterOffsetY = (safeBottom - safeTop) * 0.5f + (bottomOverflow - topOverflow) * 0.45f * fitScale;
            modalRt.anchoredPosition = new Vector2(safeCenterOffsetX, safeCenterOffsetY);

            return fitScale;
        }

        #endregion
    }

    /// <summary>
    /// Adds subtle tactile hover/press scale animation (scales to 0.97 on press) using unscaledDeltaTime
    /// so feedback works smoothly even while gameplay is paused (Time.timeScale == 0).
    /// </summary>
    public class TactileButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private float hoverScale = 1.02f;
        [SerializeField] private float pressScale = 0.95f;
        [SerializeField] private float lerpSpeed = 16f;

        private bool isHovered;
        private bool isPressed;
        private Vector3 baseScale = Vector3.one;
        private bool initialized;
        private Button cachedButton;

        public void Configure(float hover, float press)
        {
            hoverScale = hover;
            pressScale = press;
        }

        public void SetBaseScale(Vector3 scale)
        {
            baseScale = scale;
            initialized = true;
            if (!isHovered && !isPressed)
            {
                transform.localScale = baseScale;
            }
        }

        private void Awake()
        {
            baseScale = transform.localScale;
            cachedButton = GetComponent<Button>();
            initialized = true;
        }

        private void OnDisable()
        {
            isHovered = false;
            isPressed = false;
            if (initialized)
            {
                transform.localScale = baseScale;
            }
        }

        private void Update()
        {
            if (!initialized) return;
            // Yield scale control while button is non-interactive (e.g., feedback bounce/shake coroutines)
            if (cachedButton != null && !cachedButton.interactable)
            {
                isHovered = false;
                isPressed = false;
                return;
            }
            bool calm = SettingsManager.Instance != null && SettingsManager.Instance.ReduceScreenEffects;
            float effectiveHover = calm ? 1f : hoverScale;
            float effectivePress = calm ? Mathf.Lerp(1f, pressScale, 0.4f) : pressScale;
            float targetMult = isPressed ? effectivePress : (isHovered ? effectiveHover : 1f);
            Vector3 target = baseScale * targetMult;
            if ((transform.localScale - target).sqrMagnitude > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, target, Mathf.Clamp01(Time.unscaledDeltaTime * lerpSpeed));
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
        public void OnPointerExit(PointerEventData eventData) { isHovered = false; isPressed = false; }
        public void OnPointerDown(PointerEventData eventData) => isPressed = true;
        public void OnPointerUp(PointerEventData eventData) => isPressed = false;
    }

    /// <summary>
    /// Medieval board-game pill toggle switch with recessed dark slot (#23140B),
    /// soft ON state tinting, and a circular warm cream-gold knob (#F5E0A3)
    /// that smoothly slides left (OFF) and right (ON) using unscaledDeltaTime.
    /// </summary>
    public class WoodenPillToggle : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private Image trackImage;
        private RectTransform knobRect;
        private TextMeshProUGUI stateLabel;
        private bool isOn = true;
        private float currentLerp = 1f;
        private float knobTravelX = 21f;

        private bool isHovered;
        private bool isPressed;

        public void Initialize(Image trackImg, RectTransform knobRt, TextMeshProUGUI microLabel, float travelX = 21f)
        {
            trackImage = trackImg;
            knobRect = knobRt;
            stateLabel = microLabel;
            knobTravelX = travelX;
            ApplyVisualsImmediate();
        }

        public void SetState(bool on, bool immediate = false)
        {
            isOn = on;
            if (immediate)
            {
                currentLerp = isOn ? 1f : 0f;
                ApplyVisualsImmediate();
            }
            else
            {
                UpdateTrackSpriteAndLabel();
            }
        }

        private void OnDisable()
        {
            isHovered = false;
            isPressed = false;
            transform.localScale = Vector3.one;
            currentLerp = isOn ? 1f : 0f;
            ApplyVisualsImmediate();
        }

        private void Update()
        {
            float target = isOn ? 1f : 0f;
            if (!Mathf.Approximately(currentLerp, target))
            {
                currentLerp = Mathf.MoveTowards(currentLerp, target, Time.unscaledDeltaTime * 7.5f);
                // Smooth ease-out curve for crisp mechanical feel
                float eased = currentLerp * currentLerp * (3f - 2f * currentLerp);
                if (knobRect != null)
                {
                    knobRect.anchoredPosition = new Vector2(Mathf.Lerp(-knobTravelX, knobTravelX, eased), 0f);
                }
            }

            float scaleMult = isPressed ? 0.96f : (isHovered ? 1.03f : 1f);
            Vector3 targetScale = Vector3.one * scaleMult;
            if ((transform.localScale - targetScale).sqrMagnitude > 0.00001f)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Mathf.Clamp01(Time.unscaledDeltaTime * 16f));
            }
        }

        private void ApplyVisualsImmediate()
        {
            if (knobRect != null)
            {
                knobRect.anchoredPosition = new Vector2(isOn ? knobTravelX : -knobTravelX, 0f);
            }
            UpdateTrackSpriteAndLabel();
        }

        private void UpdateTrackSpriteAndLabel()
        {
            if (trackImage != null)
            {
                trackImage.sprite = isOn ? SettingsUIThemeBuilder.ToggleTrackOnSprite : SettingsUIThemeBuilder.ToggleTrackOffSprite;
                trackImage.color = Color.white;
            }

            if (stateLabel != null)
            {
                stateLabel.text = isOn ? "ON" : "OFF";
                stateLabel.alignment = isOn ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
                stateLabel.color = Color.white;
            }
        }

        public void OnPointerEnter(PointerEventData eventData) => isHovered = true;
        public void OnPointerExit(PointerEventData eventData) { isHovered = false; isPressed = false; }
        public void OnPointerDown(PointerEventData eventData) => isPressed = true;
        public void OnPointerUp(PointerEventData eventData) => isPressed = false;
    }
}
