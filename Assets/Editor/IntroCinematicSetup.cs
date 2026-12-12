#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DigitDuelist.Editor
{
    /// <summary>
    /// One-click Unity Editor builder for Digit Duelist's Wargroove-style 2.5D opening cinematic.
    /// Menu: Tools > Digit Duelist > Setup Intro Cinematic Scene
    ///
    /// Non-destructively duplicates Assets/Scenes/SampleScene.unity into
    /// Assets/Scenes/IntroCinematicScene.unity, strips combat/AI/gameplay managers,
    /// constructs multi-layer 2.5D parallax framing with Synty POLYGON - Sampler Pack
    /// props & knights, builds the matching Digit Duelist UI Canvas, wires all
    /// IntroCinematicDirector references, and sets Build Settings order:
    ///   [0] IntroCinematicScene -> [1] LoadingScene -> [2] SampleScene.
    /// </summary>
    public static class IntroCinematicSetup
    {
        // Scene paths
        private const string SourceMapScenePath = "Assets/Scenes/SampleScene.unity";
        private const string IntroScenePath = "Assets/Scenes/IntroCinematicScene.unity";
        private const string LoadingScenePath = "Assets/Scenes/LoadingScene.unity";

        // Environment & Backdrop assets
        private const string PlainsBackdropMatPath = "Assets/Resources/Background/Materials/Plains_1.mat";
        private const string FloorCobblePrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Environments/SM_Env_Path_Cobble_01.prefab";
        private const string FloorGrassPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Environments/SM_Env_Tile_Grass_01.prefab";
        private const string CastleDoorPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Buildings/SM_Bld_Castle_Door_01.prefab";
        private const string CastleWallPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Buildings/SM_Bld_Castle_Wall_01.prefab";
        private const string CastleTowerPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Buildings/SM_Bld_Castle_Tower_01.prefab";
        private const string StatuePrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Props/SM_Prop_Statue_01.prefab";
        private const string Banner1PrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Props/SM_Prop_Banner_01.prefab";
        private const string Banner2PrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Props/SM_Prop_Banner_02.prefab";
        private const string Banner3PrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Props/SM_Prop_Banner_03.prefab";
        private const string BrazierPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Props/SM_Prop_Brazier_01.prefab";
        private const string Tree1PrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Environments/SM_Env_Tree_01.prefab";
        private const string Tree2PrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Environments/SM_Env_Tree_02.prefab";
        private const string Tree3PrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Environments/SM_Env_Tree_03.prefab";
        private const string RockPile1PrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Environments/SM_Env_RockPile_01.prefab";
        private const string GrassTuftPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Environments/SM_Env_Grass_01.prefab";
        private const string FlowerPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Environments/SM_Env_Flower_01.prefab";
        private const string FencePrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Props/SM_Prop_Fence_01.prefab";

        // POLYGON - Sampler Pack Knights & Weapons
        private const string HeroKnightPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Characters/Character_Knight_01_Blue.prefab";
        private const string RivalFlamePrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Characters/Character_Knight_02_Orange.prefab";
        private const string RivalGoldPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Characters/Character_Knight_03_Yellow.prefab";
        private const string BossChallengerPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Characters/Character_Soldier_01_Black.prefab";

        private const string BroadswordPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Weapons/SM_Wep_Broadsword_01.prefab";
        private const string Shield1PrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Weapons/SM_Wep_Shield_01.prefab";
        private const string ZweihanderPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Weapons/SM_Wep_Zweihander_01.prefab";
        private const string RapierPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Weapons/SM_Wep_Rapier_01.prefab";
        private const string Shield2PrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Weapons/SM_Wep_Shield_02.prefab";
        private const string HalberdPrefabPath = "Assets/SyntyStudios/PolygonKnights/Prefabs/Weapons/SM_Wep_Halberd_01.prefab";

        // UI & Fonts
        private const string DigitDuelistLogoPath = "Assets/Resources/UI/DigitDuelist_Logo.png";
        private const string OswaldFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Oswald Bold SDF.asset";
        private const string RobotoFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";
        private const string LiberationFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Audio Clips
        private const string IntroBgmPath = "Assets/Resources/Audio/Main Menu Music.ogg";
        private const string HeroDrawSfxPath = "Assets/Resources/Audio/Sword Clanking 3.ogg";
        private const string Rival1SfxPath = "Assets/Resources/Audio/Sword Clanking 2.ogg";
        private const string Rival2SfxPath = "Assets/Resources/Audio/Sword Clanking 5.ogg";
        private const string Rival3SfxPath = "Assets/Resources/Audio/Sword Clanking 7.ogg";
        private const string ClashSwordSfxPath = "Assets/Resources/Audio/Sword Clanking 0_1.ogg";
        private const string ClashImpactSfxPath = "Assets/Resources/Audio/Hit.ogg";
        private const string TitleChimeSfxPath = "Assets/Resources/Audio/Victory.ogg";
        private const string TitleMetallicSfxPath = "Assets/Resources/Audio/Sword Clanking 9.ogg";
        private const string SkipClickSfxPath = "Assets/Resources/Audio/Correct-Answer.ogg";

        private const float GroundY = StageBackgroundManager.BattleGroundY; // -2.28f

        private struct IntroUIRefs
        {
            public CanvasGroup subtitleCanvasGroup;
            public Image subtitlePlaqueImage;
            public TextMeshProUGUI subtitleText;
            public CanvasGroup whiteFlashGroup;
            public CanvasGroup titleBackdropGroup;
            public CanvasGroup titleSlamGroup;
            public RectTransform titleSlamRect;
            public Image titleLogoImage;
            public TextMeshProUGUI titleFallbackText;
            public CanvasGroup titleTaglineGroup;
            public CanvasGroup blackFadeGroup;
            public Button skipButton;
            public Image skipButtonImage;
            public CanvasGroup skipButtonGroup;
            public RectTransform topLetterboxBar;
            public RectTransform bottomLetterboxBar;
        }

        [MenuItem("Tools/Digit Duelist/Setup Intro Cinematic Scene", false, 0)]
        public static void SetupIntroCinematicScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceMapScenePath) == null)
            {
                EditorUtility.DisplayDialog(
                    "Source Map Scene Missing",
                    $"Could not find '{SourceMapScenePath}'. Verify the project's map scene exists before running setup.",
                    "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            // If IntroCinematicScene is currently open, step onto an empty scene before overwriting it cleanly.
            Scene activeScene = SceneManager.GetActiveScene();
            if (string.Equals(activeScene.path, IntroScenePath, StringComparison.OrdinalIgnoreCase))
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            // 1. Non-destructively duplicate SampleScene -> IntroCinematicScene
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(IntroScenePath) != null)
            {
                AssetDatabase.DeleteAsset(IntroScenePath);
            }

            bool copied = AssetDatabase.CopyAsset(SourceMapScenePath, IntroScenePath);
            AssetDatabase.Refresh();
            if (!copied)
            {
                EditorUtility.DisplayDialog(
                    "Scene Duplication Failed",
                    $"Failed to duplicate '{SourceMapScenePath}' to '{IntroScenePath}'.",
                    "OK");
                return;
            }

            Scene introScene = EditorSceneManager.OpenScene(IntroScenePath, OpenSceneMode.Single);

            // 2. Strip gameplay, combat, AI, menu, and BGM managers from the duplicated scene
            StripGameplayObjectsAndComponents(introScene);

            // 3. Configure Main Camera (match SampleScene's Perspective FOV=48 & front-facing 2.5D alignment)
            Camera mainCam = ConfigureMainCamera();

            // 4. Ensure Unity 6 InputSystemUIInputModule EventSystem exists for Skip Button clicks
            EnsureEventSystem();

            // 5. Build Multi-Layer 2.5D Parallax Environment (reusing detached [Stage_Backdrop] + PolygonKnights props)
            Build25DParallaxEnvironment(mainCam);

            // 6. Spawn POLYGON - Sampler Pack Knight Actors on the 2.5D Ground Plane
            Transform actorsRoot = new GameObject("[Cinematic_Actors]").transform;

            CinematicKnightActor heroKnight = SpawnKnightActor(
                "Hero_PlayerKnight",
                HeroKnightPrefabPath,
                new Vector3(-4.8f, GroundY, 0f),
                faceRight: true,
                BroadswordPrefabPath,
                Shield1PrefabPath,
                new Color(0.24f, 0.88f, 1f, 0.94f),
                actorsRoot);

            CinematicKnightActor rivalFlame = SpawnKnightActor(
                "Rival_FlameKnight",
                RivalFlamePrefabPath,
                new Vector3(10.5f, GroundY, 0.6f),
                faceRight: false,
                ZweihanderPrefabPath,
                null,
                new Color(1f, 0.52f, 0.16f, 0.94f),
                actorsRoot);

            CinematicKnightActor rivalGold = SpawnKnightActor(
                "Rival_GoldenDuelist",
                RivalGoldPrefabPath,
                new Vector3(-11.0f, GroundY, 0.6f),
                faceRight: true,
                RapierPrefabPath,
                Shield2PrefabPath,
                new Color(1f, 0.86f, 0.25f, 0.94f),
                actorsRoot);

            CinematicKnightActor bossChallenger = SpawnKnightActor(
                "Boss_ObsidianChallenger",
                BossChallengerPrefabPath,
                new Vector3(4.8f, GroundY, 0f),
                faceRight: false,
                HalberdPrefabPath,
                null,
                new Color(1f, 0.34f, 0.18f, 0.94f),
                actorsRoot);

            // 7. Create Front-Facing 2.5D Camera Waypoint Markers for Easy Scene-View Fine-Tuning
            Transform waypointsRoot = new GameObject("[Camera_Waypoints]").transform;
            Transform wp1PanStart = CreateWaypointMarker("WP_1_PanStart", new Vector3(9.5f, 0.20f, -8.2f), waypointsRoot);
            Transform wp1PanEnd = CreateWaypointMarker("WP_1_PanEnd", new Vector3(-4.8f, 0.05f, -8.0f), waypointsRoot);
            Transform wp2HeroStart = CreateWaypointMarker("WP_2_HeroRevealStart", new Vector3(-4.8f, 0.05f, -8.0f), waypointsRoot);
            Transform wp2HeroClose = CreateWaypointMarker("WP_2_HeroRevealClose", new Vector3(-4.8f, -0.78f, -5.2f), waypointsRoot);

            Transform wp3aStart = CreateWaypointMarker("WP_3A_RivalFlame_Start", new Vector3(10.5f, -0.52f, -5.0f), waypointsRoot);
            Transform wp3aEnd = CreateWaypointMarker("WP_3A_RivalFlame_End", new Vector3(10.5f, -0.68f, -4.2f), waypointsRoot);
            Transform wp3bStart = CreateWaypointMarker("WP_3B_RivalGold_Start", new Vector3(-11.0f, -0.52f, -5.0f), waypointsRoot);
            Transform wp3bEnd = CreateWaypointMarker("WP_3B_RivalGold_End", new Vector3(-11.0f, -0.68f, -4.2f), waypointsRoot);
            Transform wp3cStart = CreateWaypointMarker("WP_3C_BossChallenger_Start", new Vector3(4.8f, -0.52f, -5.5f), waypointsRoot);
            Transform wp3cEnd = CreateWaypointMarker("WP_3C_BossChallenger_End", new Vector3(4.8f, -0.72f, -4.7f), waypointsRoot);

            Transform wp4ClashWide = CreateWaypointMarker("WP_4_ClashWide", new Vector3(0f, -0.25f, -8.4f), waypointsRoot);
            Transform wp4ClashImpact = CreateWaypointMarker("WP_4_ClashImpact", new Vector3(0f, -0.82f, -5.3f), waypointsRoot);

            // Place camera initially at WP_1_PanStart so Scene & Game preview match Beat 1 immediately
            if (mainCam != null)
            {
                mainCam.transform.position = wp1PanStart.position;
                mainCam.transform.rotation = Quaternion.identity;
                mainCam.orthographic = false;
                mainCam.fieldOfView = 48f;
            }

            // 8. Build Intro UI Canvas matching Digit Duelist's visual theme, fonts, and logo
            IntroUIRefs uiRefs = BuildIntroUICanvas();

            // 9. Create & Auto-Wire [IntroCinematicDirector] + Dedicated 2D AudioSources
            GameObject directorGo = new GameObject("[IntroCinematicDirector]");
            AudioSource bgmSource = CreateAudioSourceChild(directorGo.transform, "Intro_BGM_Source", loop: true);
            AudioSource sfxSource = CreateAudioSourceChild(directorGo.transform, "Intro_SFX_Source", loop: false);
            IntroCinematicDirector director = directorGo.AddComponent<IntroCinematicDirector>();

            WireDirectorSerializedFields(
                director,
                mainCam,
                heroKnight,
                rivalFlame,
                rivalGold,
                bossChallenger,
                wp1PanStart, wp1PanEnd,
                wp2HeroStart, wp2HeroClose,
                wp3aStart, wp3aEnd,
                wp3bStart, wp3bEnd,
                wp3cStart, wp3cEnd,
                wp4ClashWide, wp4ClashImpact,
                uiRefs,
                bgmSource,
                sfxSource);

            // Wire persistent UnityEvent listener on Skip Button -> director.SkipIntro()
            if (uiRefs.skipButton != null)
            {
                UnityEventTools.AddPersistentListener(uiRefs.skipButton.onClick, new UnityAction(director.SkipIntro));
                EditorUtility.SetDirty(uiRefs.skipButton);
            }

            EditorUtility.SetDirty(director);

            // 10. Save IntroCinematicScene & Update Build Settings (Index 0: IntroCinematicScene, Index 1: LoadingScene)
            EditorSceneManager.MarkSceneDirty(introScene);
            EditorSceneManager.SaveScene(introScene, IntroScenePath);
            UpdateBuildSettingsOrder();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                "<color=green>[IntroCinematicSetup]</color> Built 'Assets/Scenes/IntroCinematicScene.unity' and updated Build Settings " +
                "(0: IntroCinematicScene -> 1: LoadingScene -> 2: SampleScene). Press Play to preview!");

            EditorUtility.DisplayDialog(
                "Intro Cinematic Scene Ready!",
                "Created 'Assets/Scenes/IntroCinematicScene.unity' non-destructively from SampleScene.\n\n" +
                "• Multi-layer 2.5D parallax map & POLYGON - Sampler Pack knights placed\n" +
                "• 6-beat Wargroove-style storyboard wired in [IntroCinematicDirector]\n" +
                "• Digit Duelist UI Canvas (Title Slam, Subtitles, Flash, Fade, Skip Button) built\n" +
                "• Build Settings updated: [0] IntroCinematicScene → [1] LoadingScene → [2] SampleScene\n\n" +
                "Press Play to watch the opening cinematic or tweak waypoints/timings in the Inspector!",
                "Awesome!");
        }

        #region Scene Cleanup & Camera

        private static void StripGameplayObjectsAndComponents(Scene scene)
        {
            string[] rootObjectsToDestroy =
            {
                "[GameManagers]",
                "DigitDuelist_Canvas",
                "GameplayBGM",
                "Player_Knight",
                "Enemy_Challenger",
                "[Arena_Environment]"
            };

            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;

                if (rootObjectsToDestroy.Any(n => string.Equals(root.name, n, StringComparison.OrdinalIgnoreCase)))
                {
                    UnityEngine.Object.DestroyImmediate(root);
                }
            }

            // Safety sweep: remove any leftover gameplay, combat, AI, menu, or background-manager scripts
            Type[] gameplayTypesToStrip =
            {
                typeof(GameManager),
                typeof(DuelController),
                typeof(MathGenerator),
                typeof(UIManager),
                typeof(CombatFXController),
                typeof(CharacterDuelVisuals),
                typeof(StageBackgroundManager),
                typeof(BossChoiceFlipper),
                typeof(AssistSpellsController),
                typeof(GameModeManager),
                typeof(KidAudioManager),
                typeof(KidFeedbackManager),
                typeof(SkinCustomizationManager),
                typeof(LevelUpgradeManager),
                typeof(EyeCareReminderManager),
                typeof(SettingsManager),
                typeof(GameplayBGMController),
                typeof(MainMenuUI),
                typeof(DigitDuelistButtonAction),
                typeof(LoadingScreenController)
            };

            roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                for (int t = 0; t < gameplayTypesToStrip.Length; t++)
                {
                    Component[] comps = roots[i].GetComponentsInChildren(gameplayTypesToStrip[t], true);
                    for (int c = 0; c < comps.Length; c++)
                    {
                        if (comps[c] != null)
                        {
                            UnityEngine.Object.DestroyImmediate(comps[c]);
                        }
                    }
                }
            }
        }

        private static Camera ConfigureMainCamera()
        {
            Camera cam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            if (cam.GetComponent<AudioListener>() == null)
            {
                cam.gameObject.AddComponent<AudioListener>();
            }

            // Match SampleScene's exact Perspective projection & FOV
            cam.orthographic = false;
            cam.fieldOfView = 48f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 150f;
            cam.transform.position = new Vector3(0f, 0f, -8f);
            cam.transform.rotation = Quaternion.identity;

            return cam;
        }

        private static void EnsureEventSystem()
        {
            EventSystem eventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject esGo = new GameObject("EventSystem");
                eventSystem = esGo.AddComponent<EventSystem>();
            }

            GameObject go = eventSystem.gameObject;
            Type inputSystemModuleType =
                Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem")
                ?? Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem.ForUI")
                ?? Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, UnityEngine.UI");

            if (inputSystemModuleType != null)
            {
                StandaloneInputModule standalone = go.GetComponent<StandaloneInputModule>();
                if (standalone != null) UnityEngine.Object.DestroyImmediate(standalone);
                if (go.GetComponent(inputSystemModuleType) == null) go.AddComponent(inputSystemModuleType);
            }
            else if (go.GetComponent<BaseInputModule>() == null)
            {
                go.AddComponent<StandaloneInputModule>();
            }
        }

        #endregion

        #region 2.5D Multi-Layer Parallax Map

        private static void Build25DParallaxEnvironment(Camera mainCam)
        {
            GameObject mapRoot = new GameObject("[Cinematic_25D_Map]");

            // --- Layer 0: Far Pixel-Art Sky & Forest Vista Backdrop (Z = +18) ---
            // Detach SampleScene's [Stage_Backdrop] from Main Camera into world space so horizontal pans create genuine parallax!
            GameObject backdropGo = null;
            if (mainCam != null)
            {
                Transform camBackdrop = mainCam.transform.Find("[Stage_Backdrop]");
                if (camBackdrop != null) backdropGo = camBackdrop.gameObject;
            }
            if (backdropGo == null)
            {
                backdropGo = GameObject.Find("[Stage_Backdrop]");
            }

            if (backdropGo != null)
            {
                Transform staleFadeQuad = backdropGo.transform.Find("FadeQuad");
                if (staleFadeQuad != null) UnityEngine.Object.DestroyImmediate(staleFadeQuad.gameObject);
                backdropGo.transform.SetParent(mapRoot.transform, false);
                backdropGo.name = "Layer0_SkyBackdrop";
            }
            else
            {
                backdropGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                backdropGo.name = "Layer0_SkyBackdrop";
                backdropGo.transform.SetParent(mapRoot.transform, false);
                Collider col = backdropGo.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
            }

            backdropGo.transform.position = new Vector3(0f, 1.4f, 18f);
            backdropGo.transform.rotation = Quaternion.identity;
            backdropGo.transform.localScale = new Vector3(84f, 30f, 1f);

            MeshRenderer backdropMr = backdropGo.GetComponent<MeshRenderer>();
            Material plainsMat = AssetDatabase.LoadAssetAtPath<Material>(PlainsBackdropMatPath);
            if (backdropMr != null && plainsMat != null)
            {
                backdropMr.sharedMaterial = plainsMat;
                backdropMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                backdropMr.receiveShadows = false;
            }

            // --- Layer 1: Mid-Background Castle Courtyard, Towers, Statue, Banners, Trees & Braziers (Z = +1.8 to +9.0) ---
            Transform midBackLayer = new GameObject("Layer1_MidBackground_CastleAndForest").transform;
            midBackLayer.SetParent(mapRoot.transform, false);

            // Central Castle Gate & Flanking Walls
            InstantiateProp(CastleDoorPrefabPath, new Vector3(0f, GroundY, 5.4f), Quaternion.identity, new Vector3(1.25f, 1.25f, 1.25f), midBackLayer, "CastleGate_Center");
            InstantiateProp(CastleWallPrefabPath, new Vector3(-6.0f, GroundY, 5.2f), Quaternion.identity, Vector3.one, midBackLayer, "CastleWall_Left1");
            InstantiateProp(CastleWallPrefabPath, new Vector3(6.0f, GroundY, 5.2f), Quaternion.identity, Vector3.one, midBackLayer, "CastleWall_Right1");
            InstantiateProp(CastleWallPrefabPath, new Vector3(-12.5f, GroundY, 5.6f), Quaternion.identity, Vector3.one, midBackLayer, "CastleWall_Left2");
            InstantiateProp(CastleWallPrefabPath, new Vector3(12.5f, GroundY, 5.6f), Quaternion.identity, Vector3.one, midBackLayer, "CastleWall_Right2");

            // Flanking Watchtowers for strong silhouette depth
            InstantiateProp(CastleTowerPrefabPath, new Vector3(-9.5f, GroundY, 6.8f), Quaternion.identity, new Vector3(1.1f, 1.1f, 1.1f), midBackLayer, "CastleTower_Left");
            InstantiateProp(CastleTowerPrefabPath, new Vector3(9.5f, GroundY, 6.8f), Quaternion.identity, new Vector3(1.1f, 1.1f, 1.1f), midBackLayer, "CastleTower_Right");

            // Central Hero Statue & Heraldic Banners
            InstantiateProp(StatuePrefabPath, new Vector3(0f, GroundY, 3.6f), Quaternion.Euler(0f, 180f, 0f), new Vector3(1.3f, 1.3f, 1.3f), midBackLayer, "HeroStatue_Center");
            InstantiateProp(Banner1PrefabPath, new Vector3(-3.2f, GroundY + 1.85f, 4.9f), Quaternion.identity, Vector3.one, midBackLayer, "Banner_LeftCenter");
            InstantiateProp(Banner2PrefabPath, new Vector3(3.2f, GroundY + 1.85f, 4.9f), Quaternion.identity, Vector3.one, midBackLayer, "Banner_RightCenter");
            InstantiateProp(Banner3PrefabPath, new Vector3(-11.2f, GroundY + 1.85f, 5.2f), Quaternion.identity, Vector3.one, midBackLayer, "Banner_FarLeft");
            InstantiateProp(Banner1PrefabPath, new Vector3(11.2f, GroundY + 1.85f, 5.2f), Quaternion.identity, Vector3.one, midBackLayer, "Banner_FarRight");

            // Distant Stylized Pine & Forest Trees behind walls for parallax framing
            InstantiateProp(Tree1PrefabPath, new Vector3(-15.5f, GroundY, 7.8f), Quaternion.Euler(0f, 20f, 0f), new Vector3(1.3f, 1.3f, 1.3f), midBackLayer, "Tree_FarLeft1");
            InstantiateProp(Tree2PrefabPath, new Vector3(-13.2f, GroundY, 8.6f), Quaternion.Euler(0f, -35f, 0f), new Vector3(1.45f, 1.45f, 1.45f), midBackLayer, "Tree_FarLeft2");
            InstantiateProp(Tree3PrefabPath, new Vector3(-6.8f, GroundY, 8.4f), Quaternion.Euler(0f, 40f, 0f), new Vector3(1.35f, 1.35f, 1.35f), midBackLayer, "Tree_MidLeft");
            InstantiateProp(Tree2PrefabPath, new Vector3(6.8f, GroundY, 8.4f), Quaternion.Euler(0f, -25f, 0f), new Vector3(1.35f, 1.35f, 1.35f), midBackLayer, "Tree_MidRight");
            InstantiateProp(Tree1PrefabPath, new Vector3(13.5f, GroundY, 8.2f), Quaternion.Euler(0f, 55f, 0f), new Vector3(1.45f, 1.45f, 1.45f), midBackLayer, "Tree_FarRight1");
            InstantiateProp(Tree3PrefabPath, new Vector3(16.0f, GroundY, 7.6f), Quaternion.Euler(0f, -15f, 0f), new Vector3(1.3f, 1.3f, 1.3f), midBackLayer, "Tree_FarRight2");

            // Flickering Medieval Fire Braziers (reuses existing BrazierFlickerLight)
            CreateLitBrazier(new Vector3(-6.2f, GroundY, 1.9f), midBackLayer, "Brazier_ArenaLeft");
            CreateLitBrazier(new Vector3(6.2f, GroundY, 1.9f), midBackLayer, "Brazier_ArenaRight");
            CreateLitBrazier(new Vector3(-13.0f, GroundY, 2.2f), midBackLayer, "Brazier_WestOutpost");
            CreateLitBrazier(new Vector3(13.0f, GroundY, 2.2f), midBackLayer, "Brazier_EastOutpost");

            // --- Layer 2: Ground Combat Plane (Y = -2.35f so top cobble surface aligns flush with GroundY = -2.28f) ---
            Transform groundLayer = new GameObject("Layer2_GroundCombatPlane").transform;
            groundLayer.SetParent(mapRoot.transform, false);

            // SM_Env_Path_Cobble_01 is ~3x3 offset (-1.5, 0, -1.5) from pivot -> scaled (2, 1, 2) spans 6x6 units
            float cobbleY = GroundY - 0.07f;
            for (int x = -18; x <= 24; x += 6)
            {
                InstantiateProp(FloorCobblePrefabPath, new Vector3(x, cobbleY, 3.0f), Quaternion.identity, new Vector3(2f, 1f, 2f), groundLayer, $"CobbleMain_{x}");
                InstantiateProp(FloorGrassPrefabPath, new Vector3(x, cobbleY - 0.02f, 8.8f), Quaternion.identity, new Vector3(2f, 1f, 2f), groundLayer, $"GrassBack_{x}");
            }

            // --- Layer 3: Foreground Parallax Framing (Z = -2.7, placed low & off-center so knights are never blocked) ---
            Transform fgLayer = new GameObject("Layer3_ForegroundParallax").transform;
            fgLayer.SetParent(mapRoot.transform, false);

            float fgY = GroundY - 0.16f;
            InstantiateProp(RockPile1PrefabPath, new Vector3(-14.2f, fgY, -2.7f), Quaternion.Euler(0f, 18f, 0f), new Vector3(0.85f, 0.72f, 0.85f), fgLayer, "FG_Rock_FarLeft");
            InstantiateProp(GrassTuftPrefabPath, new Vector3(-8.2f, fgY, -2.6f), Quaternion.identity, new Vector3(1.1f, 1.0f, 1.1f), fgLayer, "FG_Grass_Left");
            InstantiateProp(FlowerPrefabPath, new Vector3(-7.4f, fgY, -2.55f), Quaternion.identity, Vector3.one, fgLayer, "FG_Flower_Left");
            InstantiateProp(FencePrefabPath, new Vector3(-15.5f, fgY, -2.5f), Quaternion.identity, new Vector3(0.95f, 0.85f, 0.95f), fgLayer, "FG_Fence_Left");

            InstantiateProp(GrassTuftPrefabPath, new Vector3(7.6f, fgY, -2.6f), Quaternion.Euler(0f, 35f, 0f), new Vector3(1.1f, 1.0f, 1.1f), fgLayer, "FG_Grass_Right");
            InstantiateProp(FlowerPrefabPath, new Vector3(8.3f, fgY, -2.55f), Quaternion.identity, Vector3.one, fgLayer, "FG_Flower_Right");
            InstantiateProp(RockPile1PrefabPath, new Vector3(13.8f, fgY, -2.7f), Quaternion.Euler(0f, -28f, 0f), new Vector3(0.85f, 0.72f, 0.85f), fgLayer, "FG_Rock_FarRight");
            InstantiateProp(FencePrefabPath, new Vector3(15.2f, fgY, -2.5f), Quaternion.identity, new Vector3(0.95f, 0.85f, 0.95f), fgLayer, "FG_Fence_Right");
        }

        private static void CreateLitBrazier(Vector3 position, Transform parent, string name)
        {
            GameObject brazier = InstantiateProp(BrazierPrefabPath, position, Quaternion.identity, Vector3.one, parent, name);
            if (brazier == null) return;

            GameObject lightGo = new GameObject("FlameLight");
            lightGo.transform.SetParent(brazier.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 1.25f, 0f);

            Light ptLight = lightGo.AddComponent<Light>();
            ptLight.type = LightType.Point;
            ptLight.range = 8.5f;
            ptLight.intensity = 2.4f;
            ptLight.color = new Color(1f, 0.62f, 0.26f, 1f);

            brazier.AddComponent<BrazierFlickerLight>();
        }

        private static GameObject InstantiateProp(string prefabPath, Vector3 pos, Quaternion rot, Vector3 scale, Transform parent, string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[IntroCinematicSetup] Optional prop not found at '{prefabPath}'. Skipping '{name}'.");
                return null;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.position = pos;
            instance.transform.rotation = rot;
            instance.transform.localScale = scale;
            return instance;
        }

        #endregion

        #region Sampler Pack Knight Actors

        private static CinematicKnightActor SpawnKnightActor(
            string actorName,
            string characterPrefabPath,
            Vector3 worldPos,
            bool faceRight,
            string rightWeaponPath,
            string leftShieldPath,
            Color trailColor,
            Transform parent)
        {
            GameObject charPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(characterPrefabPath);
            GameObject instance;

            if (charPrefab != null)
            {
                instance = (GameObject)PrefabUtility.InstantiatePrefab(charPrefab);
                instance.name = actorName;
            }
            else
            {
                Debug.LogWarning($"[IntroCinematicSetup] Knight prefab missing at '{characterPrefabPath}'. Creating fallback capsule.");
                instance = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                instance.name = actorName;
            }

            instance.transform.SetParent(parent, false);
            instance.transform.position = worldPos;
            instance.transform.rotation = Quaternion.Euler(
                0f,
                faceRight ? CharacterDuelVisuals.PlayerFacingYaw : CharacterDuelVisuals.EnemyFacingYaw,
                0f);
            instance.transform.localScale = Vector3.one * CharacterDuelVisuals.DuelScale;

            // Strip any gameplay/combat visuals if present
            CharacterDuelVisuals combatVis = instance.GetComponent<CharacterDuelVisuals>();
            if (combatVis != null) UnityEngine.Object.DestroyImmediate(combatVis);

            // Locate Hand_R & Hand_L bones for Synty weapon attachments (100x scale compensates Synty 0.01 Root bone)
            Transform rightHand = FindBone(instance.transform, "Hand_R", "hand_r", "RightHand");
            Transform leftHand = FindBone(instance.transform, "Hand_L", "hand_l", "LeftHand");

            Transform rightWepInstance = AttachWeaponToBone(rightWeaponPath, rightHand, new Vector3(3.2f, 0f, 0f), Quaternion.identity);
            Transform leftShieldInstance = AttachWeaponToBone(leftShieldPath, leftHand, new Vector3(-3.2f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f));

            CinematicKnightActor actor = instance.AddComponent<CinematicKnightActor>();
            SerializedObject actorSo = new SerializedObject(actor);
            actorSo.FindProperty("faceRightByDefault").boolValue = faceRight;
            actorSo.FindProperty("groundY").floatValue = GroundY;
            actorSo.FindProperty("weaponTrailColor").colorValue = trailColor;
            if (rightWepInstance != null) actorSo.FindProperty("weaponRightHand").objectReferenceValue = rightWepInstance;
            if (leftShieldInstance != null) actorSo.FindProperty("shieldLeftHand").objectReferenceValue = leftShieldInstance;
            Animator anim = instance.GetComponentInChildren<Animator>();
            if (anim != null) actorSo.FindProperty("animator").objectReferenceValue = anim;
            actorSo.ApplyModifiedPropertiesWithoutUndo();

            return actor;
        }

        private static Transform AttachWeaponToBone(string weaponPrefabPath, Transform handBone, Vector3 localPos, Quaternion localRot)
        {
            if (string.IsNullOrEmpty(weaponPrefabPath) || handBone == null) return null;

            GameObject wepPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(weaponPrefabPath);
            if (wepPrefab == null) return null;

            GameObject wepGo = (GameObject)PrefabUtility.InstantiatePrefab(wepPrefab);
            wepGo.transform.SetParent(handBone, false);
            wepGo.transform.localPosition = localPos;
            wepGo.transform.localRotation = localRot;
            wepGo.transform.localScale = Vector3.one * 100f;
            return wepGo.transform;
        }

        private static Transform FindBone(Transform root, params string[] names)
        {
            Transform[] children = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < children.Length; i++)
            {
                for (int n = 0; n < names.Length; n++)
                {
                    if (children[i].name.IndexOf(names[n], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return children[i];
                    }
                }
            }
            return null;
        }

        #endregion

        #region Camera Waypoints & UI Canvas

        private static Transform CreateWaypointMarker(string name, Vector3 position, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.identity; // Strictly front-facing 2.5D alignment
            return go.transform;
        }

        private static IntroUIRefs BuildIntroUICanvas()
        {
            IntroUIRefs refs = new IntroUIRefs();

            TMP_FontAsset titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(OswaldFontPath)
                ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationFontPath);
            TMP_FontAsset bodyFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RobotoFontPath)
                ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(LiberationFontPath);
            Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DigitDuelistLogoPath);

            // Root 1920x1080 Responsive ScreenSpaceOverlay Canvas (matches LoadingScene & SampleScene)
            GameObject canvasGo = new GameObject("IntroCinematic_Canvas");
            canvasGo.layer = 5;
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            // 1. Subtle Wargroove Cinematic Letterbox Bars (deep #0B1A1E matching SettingsUIThemeBuilder)
            Color letterboxCol = new Color(11f / 255f, 26f / 255f, 30f / 255f, 0.96f);
            refs.topLetterboxBar = CreateLetterboxBar("TopLetterboxBar", canvasGo.transform, isTop: true, letterboxCol);
            refs.bottomLetterboxBar = CreateLetterboxBar("BottomLetterboxBar", canvasGo.transform, isTop: false, letterboxCol);

            // 2. Centered Medieval Subtitle Plaque (Lower-Third, matching Digit Duelist wooden UI palette)
            GameObject subGroupGo = CreateUIObject("Subtitle_Group", canvasGo.transform);
            RectTransform subGroupRt = subGroupGo.GetComponent<RectTransform>();
            subGroupRt.anchorMin = new Vector2(0.5f, 0f);
            subGroupRt.anchorMax = new Vector2(0.5f, 0f);
            subGroupRt.pivot = new Vector2(0.5f, 0f);
            subGroupRt.anchoredPosition = new Vector2(0f, 82f);
            subGroupRt.sizeDelta = new Vector2(1180f, 84f);

            refs.subtitleCanvasGroup = subGroupGo.AddComponent<CanvasGroup>();
            refs.subtitleCanvasGroup.alpha = 0f;
            refs.subtitleCanvasGroup.blocksRaycasts = false;
            refs.subtitleCanvasGroup.interactable = false;

            GameObject subPlaqueGo = CreateStretchUIObject("Subtitle_Plaque", subGroupGo.transform);
            refs.subtitlePlaqueImage = subPlaqueGo.AddComponent<Image>();
            refs.subtitlePlaqueImage.color = new Color(38f / 255f, 20f / 255f, 9f / 255f, 0.88f); // #261409 espresso wood
            refs.subtitlePlaqueImage.raycastTarget = false;

            // Warm gold-bronze horizontal accent trim strips along top & bottom of subtitle plaque
            CreateTrimLine("TopGoldTrim", subPlaqueGo.transform, isTop: true, SettingsUIThemeBuilder.IconGoldenTan);
            CreateTrimLine("BottomGoldTrim", subPlaqueGo.transform, isTop: false, SettingsUIThemeBuilder.WoodFrameInnerHighlight);

            GameObject subTextGo = CreateStretchUIObject("Subtitle_Text", subGroupGo.transform);
            RectTransform subTextRt = subTextGo.GetComponent<RectTransform>();
            subTextRt.offsetMin = new Vector2(36f, 8f);
            subTextRt.offsetMax = new Vector2(-36f, -8f);

            refs.subtitleText = subTextGo.AddComponent<TextMeshProUGUI>();
            if (bodyFont != null) refs.subtitleText.font = bodyFont;
            refs.subtitleText.text = "In the Kingdom of Numeria, a sharp mind is the deadliest blade.";
            refs.subtitleText.fontSize = 30f;
            refs.subtitleText.fontStyle = FontStyles.Bold;
            refs.subtitleText.alignment = TextAlignmentOptions.Center;
            refs.subtitleText.color = Color.white;
            refs.subtitleText.extraPadding = true;
            refs.subtitleText.raycastTarget = false;

            // 3. Dark Vignette / Title Backdrop (Beat 5 — deep #0B1A1E matching MainMenuUI & SettingsUIThemeBuilder)
            GameObject titleBgGo = CreateStretchUIObject("TitleBackdrop_Panel", canvasGo.transform);
            Image titleBgImg = titleBgGo.AddComponent<Image>();
            titleBgImg.color = new Color(11f / 255f, 26f / 255f, 30f / 255f, 1f);
            titleBgImg.raycastTarget = false;
            refs.titleBackdropGroup = titleBgGo.AddComponent<CanvasGroup>();
            refs.titleBackdropGroup.alpha = 0f;
            refs.titleBackdropGroup.blocksRaycasts = false;
            refs.titleBackdropGroup.interactable = false;

            // 4. Centered Title Slam Container ("DIGIT DUELIST" pixel-art logo + gold TMP fallback + tagline)
            GameObject titleSlamGo = CreateUIObject("TitleSlam_Group", canvasGo.transform);
            refs.titleSlamRect = titleSlamGo.GetComponent<RectTransform>();
            refs.titleSlamRect.anchorMin = new Vector2(0.5f, 0.5f);
            refs.titleSlamRect.anchorMax = new Vector2(0.5f, 0.5f);
            refs.titleSlamRect.pivot = new Vector2(0.5f, 0.5f);
            refs.titleSlamRect.anchoredPosition = new Vector2(0f, 24f);
            refs.titleSlamRect.sizeDelta = new Vector2(920f, 230f);

            refs.titleSlamGroup = titleSlamGo.AddComponent<CanvasGroup>();
            refs.titleSlamGroup.alpha = 0f;
            refs.titleSlamGroup.blocksRaycasts = false;
            refs.titleSlamGroup.interactable = false;

            // Exact pixel-art "DIGIT DUELIST" logo matching LoadingScene & MainMenuUI
            GameObject logoGo = CreateUIObject("TitleLogo_Image", titleSlamGo.transform);
            RectTransform logoRt = logoGo.GetComponent<RectTransform>();
            logoRt.anchorMin = new Vector2(0.5f, 0.5f);
            logoRt.anchorMax = new Vector2(0.5f, 0.5f);
            logoRt.pivot = new Vector2(0.5f, 0.5f);
            logoRt.anchoredPosition = new Vector2(0f, 22f);
            logoRt.sizeDelta = new Vector2(860f, 152f);

            refs.titleLogoImage = logoGo.AddComponent<Image>();
            refs.titleLogoImage.sprite = logoSprite;
            refs.titleLogoImage.preserveAspect = true;
            refs.titleLogoImage.color = Color.white;
            refs.titleLogoImage.raycastTarget = false;

            // Stylized Gold Fallback Header (auto-hidden when DigitDuelist_Logo sprite is present)
            GameObject fallbackGo = CreateUIObject("TitleFallback_Text", titleSlamGo.transform);
            RectTransform fallbackRt = fallbackGo.GetComponent<RectTransform>();
            fallbackRt.anchorMin = new Vector2(0.5f, 0.5f);
            fallbackRt.anchorMax = new Vector2(0.5f, 0.5f);
            fallbackRt.pivot = new Vector2(0.5f, 0.5f);
            fallbackRt.anchoredPosition = new Vector2(0f, 22f);
            fallbackRt.sizeDelta = new Vector2(900f, 140f);

            refs.titleFallbackText = fallbackGo.AddComponent<TextMeshProUGUI>();
            if (titleFont != null) refs.titleFallbackText.font = titleFont;
            refs.titleFallbackText.text = "DIGIT DUELIST";
            refs.titleFallbackText.fontSize = 96f;
            refs.titleFallbackText.fontStyle = FontStyles.Bold;
            refs.titleFallbackText.characterSpacing = 3f;
            refs.titleFallbackText.alignment = TextAlignmentOptions.Center;
            refs.titleFallbackText.enableVertexGradient = true;
            refs.titleFallbackText.colorGradient = new VertexGradient(
                SettingsUIThemeBuilder.Hex("#FFE45E"),
                SettingsUIThemeBuilder.Hex("#FFE45E"),
                SettingsUIThemeBuilder.Hex("#E5921A"),
                SettingsUIThemeBuilder.Hex("#E5921A"));
            refs.titleFallbackText.extraPadding = true;
            refs.titleFallbackText.raycastTarget = false;
            fallbackGo.SetActive(logoSprite == null);

            // Centered Tagline under Title Logo (matching MainMenuUI)
            GameObject taglineGo = CreateUIObject("TitleTagline_Group", titleSlamGo.transform);
            RectTransform taglineRt = taglineGo.GetComponent<RectTransform>();
            taglineRt.anchorMin = new Vector2(0.5f, 0f);
            taglineRt.anchorMax = new Vector2(0.5f, 0f);
            taglineRt.pivot = new Vector2(0.5f, 0.5f);
            taglineRt.anchoredPosition = new Vector2(0f, 18f);
            taglineRt.sizeDelta = new Vector2(820f, 44f);

            refs.titleTaglineGroup = taglineGo.AddComponent<CanvasGroup>();
            refs.titleTaglineGroup.alpha = 0f;
            refs.titleTaglineGroup.blocksRaycasts = false;
            refs.titleTaglineGroup.interactable = false;

            TextMeshProUGUI taglineTmp = taglineGo.AddComponent<TextMeshProUGUI>();
            if (bodyFont != null) taglineTmp.font = bodyFont;
            taglineTmp.text = "ARITHMETIC COMBAT & MATHEMATICAL MASTERY";
            taglineTmp.fontSize = 24f;
            taglineTmp.fontStyle = FontStyles.Bold;
            taglineTmp.characterSpacing = 2.2f;
            taglineTmp.alignment = TextAlignmentOptions.Center;
            taglineTmp.color = SettingsUIThemeBuilder.ToggleKnobFace; // #F5E0A3 warm cream-gold
            taglineTmp.extraPadding = true;
            taglineTmp.raycastTarget = false;

            // 5. White Impact Flash Panel (Beat 4 -> Beat 5)
            GameObject flashGo = CreateStretchUIObject("WhiteFlash_Panel", canvasGo.transform);
            Image flashImg = flashGo.AddComponent<Image>();
            flashImg.color = Color.white;
            flashImg.raycastTarget = false;
            refs.whiteFlashGroup = flashGo.AddComponent<CanvasGroup>();
            refs.whiteFlashGroup.alpha = 0f;
            refs.whiteFlashGroup.blocksRaycasts = false;
            refs.whiteFlashGroup.interactable = false;

            // 6. Skip Button (Top-Right, matching Digit Duelist wooden plank styling + Space/Esc hint)
            GameObject skipWrapGo = CreateUIObject("SkipButton_Group", canvasGo.transform);
            RectTransform skipWrapRt = skipWrapGo.GetComponent<RectTransform>();
            skipWrapRt.anchorMin = new Vector2(1f, 1f);
            skipWrapRt.anchorMax = new Vector2(1f, 1f);
            skipWrapRt.pivot = new Vector2(1f, 1f);
            skipWrapRt.anchoredPosition = new Vector2(-36f, -26f);
            skipWrapRt.sizeDelta = new Vector2(216f, 82f);

            refs.skipButtonGroup = skipWrapGo.AddComponent<CanvasGroup>();
            refs.skipButtonGroup.alpha = 1f;

            GameObject skipBtnGo = CreateUIObject("Btn_SkipIntro", skipWrapGo.transform);
            RectTransform skipBtnRt = skipBtnGo.GetComponent<RectTransform>();
            skipBtnRt.anchorMin = new Vector2(0.5f, 1f);
            skipBtnRt.anchorMax = new Vector2(0.5f, 1f);
            skipBtnRt.pivot = new Vector2(0.5f, 1f);
            skipBtnRt.anchoredPosition = Vector2.zero;
            skipBtnRt.sizeDelta = new Vector2(216f, 56f);

            refs.skipButtonImage = skipBtnGo.AddComponent<Image>();
            refs.skipButtonImage.color = SettingsUIThemeBuilder.PlankFill; // Upgraded to RivetedWoodPlankSprite at runtime
            refs.skipButtonImage.raycastTarget = true;

            refs.skipButton = skipBtnGo.AddComponent<Button>();
            refs.skipButton.targetGraphic = refs.skipButtonImage;
            skipBtnGo.AddComponent<TactileButtonFeedback>();

            GameObject skipLabelGo = CreateStretchUIObject("Label", skipBtnGo.transform);
            TextMeshProUGUI skipLabelTmp = skipLabelGo.AddComponent<TextMeshProUGUI>();
            if (bodyFont != null) skipLabelTmp.font = bodyFont;
            skipLabelTmp.text = "SKIP  >>";
            skipLabelTmp.fontSize = 23f;
            skipLabelTmp.fontStyle = FontStyles.Bold;
            skipLabelTmp.alignment = TextAlignmentOptions.Center;
            skipLabelTmp.color = Color.white;
            skipLabelTmp.extraPadding = true;
            skipLabelTmp.raycastTarget = false;

            GameObject skipHintGo = CreateUIObject("KeybindHint_Text", skipWrapGo.transform);
            RectTransform skipHintRt = skipHintGo.GetComponent<RectTransform>();
            skipHintRt.anchorMin = new Vector2(0.5f, 0f);
            skipHintRt.anchorMax = new Vector2(0.5f, 0f);
            skipHintRt.pivot = new Vector2(0.5f, 0f);
            skipHintRt.anchoredPosition = Vector2.zero;
            skipHintRt.sizeDelta = new Vector2(216f, 22f);

            TextMeshProUGUI skipHintTmp = skipHintGo.AddComponent<TextMeshProUGUI>();
            if (bodyFont != null) skipHintTmp.font = bodyFont;
            skipHintTmp.text = "[SPACE / ESC]";
            skipHintTmp.fontSize = 14f;
            skipHintTmp.fontStyle = FontStyles.Bold;
            skipHintTmp.alignment = TextAlignmentOptions.Center;
            skipHintTmp.color = new Color(1f, 1f, 1f, 0.78f);
            skipHintTmp.raycastTarget = false;

            // 7. Full-Screen Black Fade Panel (Topmost layer for Opening Fade-In & Beat 6 Fade-Out)
            GameObject blackFadeGo = CreateStretchUIObject("BlackFade_Panel", canvasGo.transform);
            Image blackImg = blackFadeGo.AddComponent<Image>();
            blackImg.color = Color.black;
            blackImg.raycastTarget = false;
            refs.blackFadeGroup = blackFadeGo.AddComponent<CanvasGroup>();
            refs.blackFadeGroup.alpha = 1f;
            refs.blackFadeGroup.blocksRaycasts = false;
            refs.blackFadeGroup.interactable = false;

            return refs;
        }

        private static RectTransform CreateLetterboxBar(string name, Transform parent, bool isTop, Color color)
        {
            GameObject barGo = CreateUIObject(name, parent);
            RectTransform rt = barGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, isTop ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, isTop ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, isTop ? 1f : 0f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 56f);

            Image img = barGo.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static void CreateTrimLine(string name, Transform parent, bool isTop, Color color)
        {
            GameObject lineGo = CreateUIObject(name, parent);
            RectTransform rt = lineGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, isTop ? 1f : 0f);
            rt.anchorMax = new Vector2(1f, isTop ? 1f : 0f);
            rt.pivot = new Vector2(0.5f, isTop ? 1f : 0f);
            rt.anchoredPosition = new Vector2(0f, isTop ? -3f : 3f);
            rt.sizeDelta = new Vector2(-24f, 3f);

            Image img = lineGo.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreateStretchUIObject(string name, Transform parent)
        {
            GameObject go = CreateUIObject(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        #endregion

        #region Director Wiring & Build Settings

        private static AudioSource CreateAudioSourceChild(Transform parent, string name, bool loop)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            AudioSource src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            return src;
        }

        private static void WireDirectorSerializedFields(
            IntroCinematicDirector director,
            Camera mainCam,
            CinematicKnightActor heroKnight,
            CinematicKnightActor rivalFlame,
            CinematicKnightActor rivalGold,
            CinematicKnightActor bossChallenger,
            Transform wp1PanStart, Transform wp1PanEnd,
            Transform wp2HeroStart, Transform wp2HeroClose,
            Transform wp3aStart, Transform wp3aEnd,
            Transform wp3bStart, Transform wp3bEnd,
            Transform wp3cStart, Transform wp3cEnd,
            Transform wp4ClashWide, Transform wp4ClashImpact,
            IntroUIRefs ui,
            AudioSource bgmSource,
            AudioSource sfxSource)
        {
            SerializedObject so = new SerializedObject(director);

            // Scene Flow & Camera
            so.FindProperty("nextSceneName").stringValue = SceneLoader.LoadingSceneName;
            so.FindProperty("fallbackSceneName").stringValue = SceneLoader.DefaultTargetSceneName;
            so.FindProperty("targetCamera").objectReferenceValue = mainCam;
            so.FindProperty("lockFrontFacingRotation").boolValue = true;

            // Core Actors
            so.FindProperty("heroKnight").objectReferenceValue = heroKnight;
            so.FindProperty("bossRivalKnight").objectReferenceValue = bossChallenger;

            // Beat 1 Waypoints
            SetWaypointProperty(so.FindProperty("panStartWaypoint"), wp1PanStart, 48f, 5.4f);
            SetWaypointProperty(so.FindProperty("panEndWaypoint"), wp1PanEnd, 45f, 5.0f);

            // Beat 2 Waypoints
            SetWaypointProperty(so.FindProperty("heroRevealStartWaypoint"), wp2HeroStart, 45f, 5.0f);
            SetWaypointProperty(so.FindProperty("heroRevealCloseWaypoint"), wp2HeroClose, 34f, 3.2f);

            // Beat 3 Rival Montage (3 cuts totaling ~8.0s)
            SerializedProperty cutsProp = so.FindProperty("rivalCuts");
            cutsProp.arraySize = 3;

            ConfigureRivalCutElement(
                cutsProp.GetArrayElementAtIndex(0),
                "Cut 1: Flame Knight (East Flank)",
                rivalFlame,
                wp3aStart, 36f, 3.6f,
                wp3aEnd, 31f, 3.0f,
                duration: 2.65f,
                action: IntroCinematicDirector.RivalCutAction.Taunt,
                actionDelay: 0.20f,
                sfxPath: Rival1SfxPath,
                microShake: 0.12f);

            ConfigureRivalCutElement(
                cutsProp.GetArrayElementAtIndex(1),
                "Cut 2: Golden Duelist (West Outpost)",
                rivalGold,
                wp3bStart, 36f, 3.6f,
                wp3bEnd, 31f, 3.0f,
                duration: 2.65f,
                action: IntroCinematicDirector.RivalCutAction.Attack,
                actionDelay: 0.25f,
                sfxPath: Rival2SfxPath,
                microShake: 0.14f);

            ConfigureRivalCutElement(
                cutsProp.GetArrayElementAtIndex(2),
                "Cut 3: Obsidian Challenger (Castle Gate)",
                bossChallenger,
                wp3cStart, 36f, 3.6f,
                wp3cEnd, 31f, 3.0f,
                duration: 2.70f,
                action: IntroCinematicDirector.RivalCutAction.Taunt,
                actionDelay: 0.20f,
                sfxPath: Rival3SfxPath,
                microShake: 0.16f);

            // Beat 4 Clash Waypoints
            SetWaypointProperty(so.FindProperty("clashWideWaypoint"), wp4ClashWide, 46f, 5.0f);
            SetWaypointProperty(so.FindProperty("clashImpactWaypoint"), wp4ClashImpact, 34f, 3.3f);

            // UI References
            so.FindProperty("subtitleCanvasGroup").objectReferenceValue = ui.subtitleCanvasGroup;
            so.FindProperty("subtitlePlaqueImage").objectReferenceValue = ui.subtitlePlaqueImage;
            so.FindProperty("subtitleText").objectReferenceValue = ui.subtitleText;
            so.FindProperty("whiteFlashGroup").objectReferenceValue = ui.whiteFlashGroup;
            so.FindProperty("titleBackdropGroup").objectReferenceValue = ui.titleBackdropGroup;
            so.FindProperty("titleSlamGroup").objectReferenceValue = ui.titleSlamGroup;
            so.FindProperty("titleSlamRect").objectReferenceValue = ui.titleSlamRect;
            so.FindProperty("titleLogoImage").objectReferenceValue = ui.titleLogoImage;
            so.FindProperty("titleFallbackText").objectReferenceValue = ui.titleFallbackText;
            so.FindProperty("titleTaglineGroup").objectReferenceValue = ui.titleTaglineGroup;
            so.FindProperty("blackFadeGroup").objectReferenceValue = ui.blackFadeGroup;
            so.FindProperty("skipButton").objectReferenceValue = ui.skipButton;
            so.FindProperty("skipButtonImage").objectReferenceValue = ui.skipButtonImage;
            so.FindProperty("skipButtonGroup").objectReferenceValue = ui.skipButtonGroup;
            so.FindProperty("topLetterboxBar").objectReferenceValue = ui.topLetterboxBar;
            so.FindProperty("bottomLetterboxBar").objectReferenceValue = ui.bottomLetterboxBar;

            // Audio Sources & Real Project Audio Clips
            so.FindProperty("bgmSource").objectReferenceValue = bgmSource;
            so.FindProperty("sfxSource").objectReferenceValue = sfxSource;
            so.FindProperty("introBgmClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(IntroBgmPath);
            so.FindProperty("heroDrawSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(HeroDrawSfxPath);
            so.FindProperty("clashSwordSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClashSwordSfxPath);
            so.FindProperty("clashImpactSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClashImpactSfxPath);
            so.FindProperty("titleChimeSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(TitleChimeSfxPath);
            so.FindProperty("titleMetallicAccentSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(TitleMetallicSfxPath);
            so.FindProperty("skipClickSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SkipClickSfxPath);

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetWaypointProperty(SerializedProperty wpProp, Transform marker, float fov, float orthoSize)
        {
            if (wpProp == null || marker == null) return;
            wpProp.FindPropertyRelative("marker").objectReferenceValue = marker;
            wpProp.FindPropertyRelative("fallbackPosition").vector3Value = marker.position;
            wpProp.FindPropertyRelative("fieldOfView").floatValue = fov;
            wpProp.FindPropertyRelative("orthographicSize").floatValue = orthoSize;
        }

        private static void ConfigureRivalCutElement(
            SerializedProperty elem,
            string label,
            CinematicKnightActor actor,
            Transform startMarker, float startFov, float startOrtho,
            Transform endMarker, float endFov, float endOrtho,
            float duration,
            IntroCinematicDirector.RivalCutAction action,
            float actionDelay,
            string sfxPath,
            float microShake)
        {
            elem.FindPropertyRelative("beatLabel").stringValue = label;
            elem.FindPropertyRelative("actor").objectReferenceValue = actor;
            SetWaypointProperty(elem.FindPropertyRelative("startShot"), startMarker, startFov, startOrtho);
            SetWaypointProperty(elem.FindPropertyRelative("endShot"), endMarker, endFov, endOrtho);
            elem.FindPropertyRelative("duration").floatValue = duration;
            elem.FindPropertyRelative("action").enumValueIndex = (int)action;
            elem.FindPropertyRelative("actionDelay").floatValue = actionDelay;
            elem.FindPropertyRelative("accentSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(sfxPath);
            elem.FindPropertyRelative("microShakeIntensity").floatValue = microShake;
        }

        private static void UpdateBuildSettingsOrder()
        {
            List<EditorBuildSettingsScene> existing = EditorBuildSettings.scenes
                .Where(s => s != null && !string.IsNullOrEmpty(s.path))
                .ToList();

            // Preserve any additional user scenes while enforcing:
            // [0] IntroCinematicScene -> [1] LoadingScene -> [2] SampleScene
            existing.RemoveAll(s =>
                string.Equals(s.path, IntroScenePath, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.path, LoadingScenePath, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(s.path, SourceMapScenePath, StringComparison.OrdinalIgnoreCase));

            List<EditorBuildSettingsScene> ordered = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(IntroScenePath, true)
            };

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LoadingScenePath) != null)
            {
                ordered.Add(new EditorBuildSettingsScene(LoadingScenePath, true));
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceMapScenePath) != null)
            {
                ordered.Add(new EditorBuildSettingsScene(SourceMapScenePath, true));
            }

            ordered.AddRange(existing);
            EditorBuildSettings.scenes = ordered.ToArray();
        }

        #endregion
    }
}
#endif
