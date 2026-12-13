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
    /// frames the clean pixel-art Plains_1 2.5D backdrop with the 4 Synty POLYGON - Sampler Pack
    /// knights layered in 2.5D Z-depth, builds the matching Digit Duelist UI Canvas, wires all
    /// IntroCinematicDirector references, and sets Build Settings order:
    ///   [0] IntroCinematicScene -> [1] LoadingScene -> [2] SampleScene.
    /// </summary>
    public static class IntroCinematicSetup
    {
        // Scene paths
        private const string SourceMapScenePath = "Assets/Scenes/SampleScene.unity";
        private const string IntroScenePath = "Assets/Scenes/IntroCinematicScene.unity";
        private const string LoadingScenePath = "Assets/Scenes/LoadingScene.unity";

        // Clean 2.5D Pixel-Art Backdrop asset (matches SampleScene Plains_1)
        private const string PlainsBackdropMatPath = "Assets/Resources/Background/Materials/Plains_1.mat";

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
        private const string IntroTitleKeyArtPath = "Assets/Resources/UI/IntroTitle_KeyArt.jpg";
        private const string OswaldFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Oswald Bold SDF.asset";
        private const string RobotoFontPath = "Assets/TextMesh Pro/Examples & Extras/Resources/Fonts & Materials/Roboto-Bold SDF.asset";
        private const string LiberationFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Audio Clips
        private const string IntroBgmPath = "Assets/Resources/Audio/Main Menu Music.ogg";
        private const string HeroDrawSfxPath = "Assets/Resources/Audio/Sword Clanking 3.ogg";
        private const string ClashSwordSfxPath = "Assets/Resources/Audio/Sword Clanking 0_1.ogg";
        private const string ClashImpactSfxPath = "Assets/Resources/Audio/Hit.ogg";
        private const string SkipClickSfxPath = "Assets/Resources/Audio/Correct-Answer.ogg";
        private static readonly string[] SwordClashClipPaths =
        {
            "Assets/Resources/Audio/Sword Clanking 0_1.ogg",
            "Assets/Resources/Audio/Sword Clanking 2.ogg",
            "Assets/Resources/Audio/Sword Clanking 3.ogg",
            "Assets/Resources/Audio/Sword Clanking 5.ogg",
            "Assets/Resources/Audio/Sword Clanking 6.ogg",
            "Assets/Resources/Audio/Sword Clanking 7.ogg",
            "Assets/Resources/Audio/Sword Clanking 8.ogg",
            "Assets/Resources/Audio/Sword Clanking 9.ogg"
        };

        private const float GroundY = StageBackgroundManager.BattleGroundY; // -2.28f (foreground Z = 0)
        private const float InnerGroundY = -2.76f;                          // Perspective ground plane at Z = +1.9

        private struct IntroUIRefs
        {
            public CanvasGroup subtitleCanvasGroup;
            public Image subtitlePlaqueImage;
            public TextMeshProUGUI subtitleText;
            public CanvasGroup whiteFlashGroup;
            public CanvasGroup titleBackdropGroup;
            public Image titleKeyArtImage;
            public RectTransform titleKeyArtRect;
            public Image titleVignetteOverlayImage;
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

            // 5. Build Clean 2.5D Pixel-Art Sky & Pine Forest Backdrop (Plains_1, zero 3D clutter)
            Build25DParallaxEnvironment(mainCam);

            // 6. Spawn the 4 POLYGON - Sampler Pack Knights layered in 2.5D Z-Depth (Outer Z = 0, Inner Z = +1.9)
            Transform actorsRoot = new GameObject("[Cinematic_Actors]").transform;

            CinematicKnightActor heroKnight = SpawnKnightActor(
                "Hero_PlayerKnight",
                HeroKnightPrefabPath,
                new Vector3(-3.9f, GroundY, 0f),
                faceRight: true,
                BroadswordPrefabPath,
                Shield1PrefabPath,
                new Color(0.24f, 0.88f, 1f, 0.94f),
                actorsRoot);

            CinematicKnightActor rivalFlame = SpawnKnightActor(
                "Rival_FlameKnight",
                RivalFlamePrefabPath,
                new Vector3(-5.6f, InnerGroundY, 1.9f),
                faceRight: true,
                ZweihanderPrefabPath,
                null,
                new Color(1f, 0.52f, 0.16f, 0.94f),
                actorsRoot);

            CinematicKnightActor rivalGold = SpawnKnightActor(
                "Rival_GoldenDuelist",
                RivalGoldPrefabPath,
                new Vector3(5.6f, InnerGroundY, 1.9f),
                faceRight: false,
                RapierPrefabPath,
                null,
                new Color(1f, 0.86f, 0.25f, 0.94f),
                actorsRoot);

            CinematicKnightActor bossChallenger = SpawnKnightActor(
                "Boss_ObsidianChallenger",
                BossChallengerPrefabPath,
                new Vector3(3.9f, GroundY, 0f),
                faceRight: false,
                HalberdPrefabPath,
                Shield2PrefabPath,
                new Color(1f, 0.34f, 0.18f, 0.94f),
                actorsRoot);

            // 7. Create Front-Facing 2.5D Camera Waypoint Markers for Scenes 1-3 & Multi-Exchange Sword Clash
            Transform waypointsRoot = new GameObject("[Camera_Waypoints]").transform;
            Transform wpScene1Start = CreateWaypointMarker("WP_Scene1_EnvStart", new Vector3(-2.4f, 4.6f, -7.6f), waypointsRoot);
            Transform wpScene1End = CreateWaypointMarker("WP_Scene1_EnvEnd", new Vector3(2.2f, 4.1f, -7.8f), waypointsRoot);

            Transform wpScene2RivalStart = CreateWaypointMarker("WP_Scene2_RivalStart", new Vector3(3.55f, -0.58f, -5.8f), waypointsRoot);
            Transform wpScene2RivalClose = CreateWaypointMarker("WP_Scene2_RivalClose", new Vector3(3.60f, -0.76f, -5.1f), waypointsRoot);
            Transform wpScene2PlayerStart = CreateWaypointMarker("WP_Scene2_PlayerStart", new Vector3(-3.55f, -0.58f, -5.8f), waypointsRoot);
            Transform wpScene2PlayerClose = CreateWaypointMarker("WP_Scene2_PlayerClose", new Vector3(-3.60f, -0.76f, -5.1f), waypointsRoot);

            Transform wpScene3WideStart = CreateWaypointMarker("WP_Scene3_WideStart", new Vector3(0f, 0.42f, -8.7f), waypointsRoot);
            Transform wpScene3WideEnd = CreateWaypointMarker("WP_Scene3_WideEnd", new Vector3(0f, -0.02f, -8.3f), waypointsRoot);

            Transform wpDuelWide = CreateWaypointMarker("WP_Duel_Wide", new Vector3(0f, -0.05f, -7.8f), waypointsRoot);
            Transform wpDuelExchange = CreateWaypointMarker("WP_Duel_Exchange", new Vector3(0f, -0.52f, -6.1f), waypointsRoot);
            Transform wpDuelImpact = CreateWaypointMarker("WP_Duel_Impact", new Vector3(0f, -0.68f, -5.5f), waypointsRoot);

            // Frame Main Camera at centered wide battlefield view in Edit Mode
            if (mainCam != null)
            {
                mainCam.transform.position = new Vector3(0f, 0f, -8.0f);
                mainCam.transform.rotation = Quaternion.identity;
                mainCam.orthographic = false;
                mainCam.fieldOfView = 48f;
            }

            // 8. Build Intro UI Canvas matching Digit Duelist's visual theme, fonts, key art, and logo
            ConfigureIntroKeyArtImporter();
            IntroUIRefs uiRefs = BuildIntroUICanvas();

            // 9. Create & Auto-Wire [IntroCinematicDirector] + Dedicated 2D AudioSources
            GameObject directorGo = new GameObject("[IntroCinematicDirector]");
            AudioSource bgmSource = CreateAudioSourceChild(directorGo.transform, "Intro_BGM_Source", loop: true);
            AudioSource sfxSource = CreateAudioSourceChild(directorGo.transform, "Intro_SFX_Source", loop: false);
            AudioSource dialogueVoiceSource = CreateAudioSourceChild(directorGo.transform, "Intro_Voice_Source", loop: false);
            AudioSource swordClashSource = CreateAudioSourceChild(directorGo.transform, "Intro_SwordClash_Source", loop: false);
            IntroCinematicDirector director = directorGo.AddComponent<IntroCinematicDirector>();

            WireDirectorSerializedFields(
                director,
                mainCam,
                heroKnight,
                rivalFlame,
                rivalGold,
                bossChallenger,
                wpScene1Start, wpScene1End,
                wpScene2RivalStart, wpScene2RivalClose,
                wpScene2PlayerStart, wpScene2PlayerClose,
                wpScene3WideStart, wpScene3WideEnd,
                wpDuelWide, wpDuelExchange, wpDuelImpact,
                uiRefs,
                bgmSource,
                sfxSource,
                dialogueVoiceSource,
                swordClashSource);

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
                "• Clean 2.5D Plains_1 pixel-art backdrop & 4 POLYGON - Sampler Pack knights layered in Z-depth\n" +
                "• 6-beat Wargroove-style storyboard wired in [IntroCinematicDirector]\n" +
                "• Matching Digit Duelist UI Canvas (Bottom-Center Subtitle, Bottom-Right SKIP, Title Slam)\n" +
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

        #region Clean 2.5D Pixel-Art Backdrop

        private static void Build25DParallaxEnvironment(Camera mainCam)
        {
            GameObject mapRoot = new GameObject("[Cinematic_25D_Map]");

            // --- Layer 0: Clean Pixel-Art Plains_1 Sky, Clouds, Pine Silhouettes & Bottom Grass Strip (Z = +18) ---
            // Detached from Main Camera into world space so horizontal pans create genuine 2.5D parallax
            // against the foreground (Z = 0) and mid-ground (Z = +1.9) knights with zero 3D prop clutter.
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

            // Native 16:9 proportion (50 x 28.125) at Z = +18, Y = +1.73 aligns the Plains_1 green grass surface
            // (v ~ 0.175) directly at projected Y = -7.41 so all knights' boots stand firmly on the grass across pans and zooms.
            backdropGo.transform.position = new Vector3(0f, 1.73f, 18f);
            backdropGo.transform.rotation = Quaternion.identity;
            backdropGo.transform.localScale = new Vector3(50f, 28.125f, 1f);

            MeshRenderer backdropMr = backdropGo.GetComponent<MeshRenderer>();
            Material plainsMat = AssetDatabase.LoadAssetAtPath<Material>(PlainsBackdropMatPath);
            if (backdropMr != null && plainsMat != null)
            {
                backdropMr.sharedMaterial = plainsMat;
                backdropMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                backdropMr.receiveShadows = false;
            }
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
            actorSo.FindProperty("groundY").floatValue = worldPos.y;
            actorSo.FindProperty("weaponTrailColor").colorValue = trailColor;
            actorSo.FindProperty("showGroundContactShadow").boolValue = true;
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

            // 1. Optional Letterbox Bars (disabled by default so the full-bleed Plains_1 vista fills the screen)
            Color letterboxCol = new Color(11f / 255f, 26f / 255f, 30f / 255f, 0.96f);
            refs.topLetterboxBar = CreateLetterboxBar("TopLetterboxBar", canvasGo.transform, isTop: true, letterboxCol);
            refs.bottomLetterboxBar = CreateLetterboxBar("BottomLetterboxBar", canvasGo.transform, isTop: false, letterboxCol);
            refs.topLetterboxBar.gameObject.SetActive(false);
            refs.bottomLetterboxBar.gameObject.SetActive(false);

            // 2. Centered Dark-Espresso Subtitle Plaque (Bottom-Center, sitting cleanly above the bottom grass strip)
            GameObject subGroupGo = CreateUIObject("Subtitle_Group", canvasGo.transform);
            RectTransform subGroupRt = subGroupGo.GetComponent<RectTransform>();
            subGroupRt.anchorMin = new Vector2(0.5f, 0f);
            subGroupRt.anchorMax = new Vector2(0.5f, 0f);
            subGroupRt.pivot = new Vector2(0.5f, 0f);
            subGroupRt.anchoredPosition = new Vector2(0f, 26f);
            subGroupRt.sizeDelta = new Vector2(1240f, 118f);

            refs.subtitleCanvasGroup = subGroupGo.AddComponent<CanvasGroup>();
            refs.subtitleCanvasGroup.alpha = 1f; // Visible in Edit-Mode preview; reset to 0 in Awake() before Play fade-in
            refs.subtitleCanvasGroup.blocksRaycasts = false;
            refs.subtitleCanvasGroup.interactable = false;

            GameObject subPlaqueGo = CreateStretchUIObject("Subtitle_Plaque", subGroupGo.transform);
            refs.subtitlePlaqueImage = subPlaqueGo.AddComponent<Image>();
            refs.subtitlePlaqueImage.color = new Color(38f / 255f, 20f / 255f, 9f / 255f, 0.94f); // Upgraded to RecessedInteriorSprite at runtime
            refs.subtitlePlaqueImage.raycastTarget = false;

            GameObject subTextGo = CreateStretchUIObject("Subtitle_Text", subGroupGo.transform);
            RectTransform subTextRt = subTextGo.GetComponent<RectTransform>();
            subTextRt.offsetMin = new Vector2(36f, 10f);
            subTextRt.offsetMax = new Vector2(-36f, -10f);

            refs.subtitleText = subTextGo.AddComponent<TextMeshProUGUI>();
            if (bodyFont != null) refs.subtitleText.font = bodyFont;
            refs.subtitleText.text =
                "Long ago, in the Kingdom of Numeria, knights were known not only for their strength but also for their wisdom and intelligence.";
            refs.subtitleText.textWrappingMode = TextWrappingModes.Normal;
            refs.subtitleText.enableAutoSizing = true;
            refs.subtitleText.fontSizeMin = 20f;
            refs.subtitleText.fontSizeMax = 28f;
            refs.subtitleText.fontSize = 27f;
            refs.subtitleText.fontStyle = FontStyles.Bold;
            refs.subtitleText.alignment = TextAlignmentOptions.Center;
            refs.subtitleText.color = Color.white;
            refs.subtitleText.extraPadding = true;
            refs.subtitleText.raycastTarget = false;

            // 3. Illustrated Key-Art Backdrop + Subtle Edge Vignette (Beat 5 — shown right after the white flash)
            Sprite keyArtSprite = AssetDatabase.LoadAssetAtPath<Sprite>(IntroTitleKeyArtPath);
            GameObject titleBgGo = CreateStretchUIObject("TitleBackdrop_Panel", canvasGo.transform);
            refs.titleBackdropGroup = titleBgGo.AddComponent<CanvasGroup>();
            refs.titleBackdropGroup.alpha = 0f;
            refs.titleBackdropGroup.blocksRaycasts = false;
            refs.titleBackdropGroup.interactable = false;

            GameObject keyArtGo = CreateStretchUIObject("TitleKeyArt_Image", titleBgGo.transform);
            refs.titleKeyArtRect = keyArtGo.GetComponent<RectTransform>();
            refs.titleKeyArtImage = keyArtGo.AddComponent<Image>();
            refs.titleKeyArtImage.sprite = keyArtSprite;
            refs.titleKeyArtImage.color = Color.white;
            refs.titleKeyArtImage.preserveAspect = false;
            refs.titleKeyArtImage.raycastTarget = false;

            AspectRatioFitter keyArtFitter = keyArtGo.AddComponent<AspectRatioFitter>();
            keyArtFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            keyArtFitter.aspectRatio = (keyArtSprite != null && keyArtSprite.rect.height > 0f)
                ? keyArtSprite.rect.width / keyArtSprite.rect.height
                : 16f / 9f;

            GameObject vigGo = CreateStretchUIObject("TitleVignette_Overlay", titleBgGo.transform);
            refs.titleVignetteOverlayImage = vigGo.AddComponent<Image>();
            refs.titleVignetteOverlayImage.color = new Color(1f, 1f, 1f, 0.65f);
            refs.titleVignetteOverlayImage.raycastTarget = false;

            // 4. Centered Title Slam Container ("DIGIT DUELIST" pixel-art logo + gold TMP fallback + tagline)
            GameObject titleSlamGo = CreateUIObject("TitleSlam_Group", canvasGo.transform);
            refs.titleSlamRect = titleSlamGo.GetComponent<RectTransform>();
            refs.titleSlamRect.anchorMin = new Vector2(0.5f, 0.5f);
            refs.titleSlamRect.anchorMax = new Vector2(0.5f, 0.5f);
            refs.titleSlamRect.pivot = new Vector2(0.5f, 0.5f);
            refs.titleSlamRect.anchoredPosition = new Vector2(0f, 52f);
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
            Shadow tagShadow = taglineGo.AddComponent<Shadow>();
            tagShadow.effectColor = new Color(10f / 255f, 5f / 255f, 2f / 255f, 0.92f);
            tagShadow.effectDistance = new Vector2(2f, -2f);

            // 5. White Impact Flash Panel (Beat 4 -> Beat 5)
            GameObject flashGo = CreateStretchUIObject("WhiteFlash_Panel", canvasGo.transform);
            Image flashImg = flashGo.AddComponent<Image>();
            flashImg.color = Color.white;
            flashImg.raycastTarget = false;
            refs.whiteFlashGroup = flashGo.AddComponent<CanvasGroup>();
            refs.whiteFlashGroup.alpha = 0f;
            refs.whiteFlashGroup.blocksRaycasts = false;
            refs.whiteFlashGroup.interactable = false;

            // 6. Skip Button (Bottom-Right Corner, compact riveted wood plank labeled "SKIP")
            GameObject skipWrapGo = CreateUIObject("SkipButton_Group", canvasGo.transform);
            RectTransform skipWrapRt = skipWrapGo.GetComponent<RectTransform>();
            skipWrapRt.anchorMin = new Vector2(1f, 0f);
            skipWrapRt.anchorMax = new Vector2(1f, 0f);
            skipWrapRt.pivot = new Vector2(1f, 0f);
            skipWrapRt.anchoredPosition = new Vector2(-32f, 24f);
            skipWrapRt.sizeDelta = new Vector2(210f, 54f);

            refs.skipButtonGroup = skipWrapGo.AddComponent<CanvasGroup>();
            refs.skipButtonGroup.alpha = 1f;

            GameObject skipBtnGo = CreateStretchUIObject("Btn_SkipIntro", skipWrapGo.transform);

            refs.skipButtonImage = skipBtnGo.AddComponent<Image>();
            refs.skipButtonImage.color = SettingsUIThemeBuilder.PlankFill; // Upgraded to RivetedWoodPlankSprite at runtime
            refs.skipButtonImage.raycastTarget = true;

            refs.skipButton = skipBtnGo.AddComponent<Button>();
            refs.skipButton.targetGraphic = refs.skipButtonImage;
            skipBtnGo.AddComponent<TactileButtonFeedback>();

            GameObject skipLabelGo = CreateStretchUIObject("Label", skipBtnGo.transform);
            TextMeshProUGUI skipLabelTmp = skipLabelGo.AddComponent<TextMeshProUGUI>();
            if (bodyFont != null) skipLabelTmp.font = bodyFont;
            skipLabelTmp.text = "SKIP";
            skipLabelTmp.fontSize = 22f;
            skipLabelTmp.fontStyle = FontStyles.Bold;
            skipLabelTmp.alignment = TextAlignmentOptions.Center;
            skipLabelTmp.color = Color.white;
            skipLabelTmp.extraPadding = true;
            skipLabelTmp.raycastTarget = false;

            // 7. Full-Screen Black Fade Panel (Topmost layer; saved at alpha 0 for Edit-Mode preview, set to 1 in Awake())
            GameObject blackFadeGo = CreateStretchUIObject("BlackFade_Panel", canvasGo.transform);
            Image blackImg = blackFadeGo.AddComponent<Image>();
            blackImg.color = Color.black;
            blackImg.raycastTarget = false;
            refs.blackFadeGroup = blackFadeGo.AddComponent<CanvasGroup>();
            refs.blackFadeGroup.alpha = 0f;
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
            rt.sizeDelta = new Vector2(0f, 0f);

            Image img = barGo.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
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

        private static void ConfigureIntroKeyArtImporter()
        {
            TextureImporter importer = AssetImporter.GetAtPath(IntroTitleKeyArtPath) as TextureImporter;
            if (importer == null) return;

            bool needsReimport =
                importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                importer.filterMode != FilterMode.Bilinear ||
                importer.mipmapEnabled;

            if (needsReimport)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
        }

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
            Transform wpScene1Start, Transform wpScene1End,
            Transform wpScene2RivalStart, Transform wpScene2RivalClose,
            Transform wpScene2PlayerStart, Transform wpScene2PlayerClose,
            Transform wpScene3WideStart, Transform wpScene3WideEnd,
            Transform wpDuelWide, Transform wpDuelExchange, Transform wpDuelImpact,
            IntroUIRefs ui,
            AudioSource bgmSource,
            AudioSource sfxSource,
            AudioSource dialogueVoiceSource,
            AudioSource swordClashSource)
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

            // Background flanking ranks (stored in rivalCuts array for idle & shadow grounding without montage camera steals)
            SerializedProperty cutsProp = so.FindProperty("rivalCuts");
            cutsProp.arraySize = 2;
            cutsProp.GetArrayElementAtIndex(0).FindPropertyRelative("beatLabel").stringValue = "Left Flank Guard";
            cutsProp.GetArrayElementAtIndex(0).FindPropertyRelative("actor").objectReferenceValue = rivalFlame;
            cutsProp.GetArrayElementAtIndex(1).FindPropertyRelative("beatLabel").stringValue = "Right Flank Guard";
            cutsProp.GetArrayElementAtIndex(1).FindPropertyRelative("actor").objectReferenceValue = rivalGold;

            // Scene 1: Kingdom of Numeria (Environmental Narrator View)
            so.FindProperty("openingFadeInDuration").floatValue = 0.85f;
            so.FindProperty("scene1Duration").floatValue = 7.4f;
            SetWaypointProperty(so.FindProperty("scene1EnvStartWaypoint"), wpScene1Start, 44f, 4.6f);
            SetWaypointProperty(so.FindProperty("scene1EnvEndWaypoint"), wpScene1End, 45f, 4.8f);
            so.FindProperty("scene1NarratorDialogue").stringValue =
                "Long ago, in the Kingdom of Numeria, knights were known not only for their strength but also for their wisdom and intelligence.";

            // Scene 2: The Rival's Challenge (Speaker-Focused Camera Direction)
            so.FindProperty("sceneTransitionPanDuration").floatValue = 0.90f;
            so.FindProperty("scene2RivalDuration").floatValue = 5.4f;
            so.FindProperty("scene2PlayerDuration").floatValue = 5.2f;
            SetWaypointProperty(so.FindProperty("rivalFocusStartWaypoint"), wpScene2RivalStart, 42f, 3.5f);
            SetWaypointProperty(so.FindProperty("rivalFocusCloseWaypoint"), wpScene2RivalClose, 39f, 3.2f);
            so.FindProperty("scene2RivalDialogue").stringValue =
                "You dare challenge me? Then prove that your mind is as sharp as your sword!";
            SetWaypointProperty(so.FindProperty("playerFocusStartWaypoint"), wpScene2PlayerStart, 42f, 3.5f);
            SetWaypointProperty(so.FindProperty("playerFocusCloseWaypoint"), wpScene2PlayerClose, 39f, 3.2f);
            so.FindProperty("scene2PlayerDialogue").stringValue =
                "I accept your challenge! I shall prove my worth on this battlefield!";

            // Scene 3: The Duel Begins (Wide Battlefield Narrator Shot -> Weapon Prep -> Multi-Exchange Sword Clashes)
            so.FindProperty("scene3NarratorDuration").floatValue = 10.6f;
            SetWaypointProperty(so.FindProperty("battlefieldWideStartWaypoint"), wpScene3WideStart, 48f, 5.2f);
            SetWaypointProperty(so.FindProperty("battlefieldWideEndWaypoint"), wpScene3WideEnd, 48f, 5.0f);
            so.FindProperty("scene3NarratorDialogue").stringValue =
                "The battlefield awaits! Solve each mathematical challenge and choose the correct answer to strike your opponent. With every level, stronger knights await and greater challenges lie ahead. Let the battle begin!";

            so.FindProperty("duelPrepDuration").floatValue = 1.05f;
            so.FindProperty("clashRunDuration").floatValue = 1.15f;
            so.FindProperty("clashWindupDuration").floatValue = 0.26f;
            so.FindProperty("clashStrikeDuration").floatValue = 0.18f;
            so.FindProperty("clashHeroStartX").floatValue = -3.9f;
            so.FindProperty("clashBossStartX").floatValue = 3.9f;
            so.FindProperty("clashHeroStrikeX").floatValue = -0.82f;
            so.FindProperty("clashBossStrikeX").floatValue = 0.82f;
            so.FindProperty("whiteFlashPeakAlpha").floatValue = 1.0f;
            SetWaypointProperty(so.FindProperty("clashWideWaypoint"), wpDuelWide, 47f, 4.8f);
            SetWaypointProperty(so.FindProperty("clashExchangeWaypoint"), wpDuelExchange, 43f, 3.8f);
            SetWaypointProperty(so.FindProperty("clashImpactWaypoint"), wpDuelImpact, 42f, 3.5f);

            // Beat 5 Title Slam (white flash -> duel key-art illustration -> DIGIT DUELIST title, Main Menu music only)
            so.FindProperty("beat5Duration").floatValue = 7.4f;
            so.FindProperty("titleKeyArtRevealDelay").floatValue = 0.48f;
            so.FindProperty("titleKeyArtStartScale").floatValue = 1.045f;
            so.FindProperty("titleBackdropMaxAlpha").floatValue = 0.65f;
            so.FindProperty("hideActorsOnTitle").boolValue = true;
            so.FindProperty("resetCameraToMapViewOnTitle").boolValue = true;
            so.FindProperty("playTitleVictoryMusic").boolValue = false;
            so.FindProperty("stopBgmBeforeTitle").boolValue = false;

            // Full-bleed Plains_1 vista (no letterbox bars)
            so.FindProperty("showCinematicLetterbox").boolValue = false;

            // UI References
            so.FindProperty("subtitleCanvasGroup").objectReferenceValue = ui.subtitleCanvasGroup;
            so.FindProperty("subtitlePlaqueImage").objectReferenceValue = ui.subtitlePlaqueImage;
            so.FindProperty("subtitleText").objectReferenceValue = ui.subtitleText;
            so.FindProperty("whiteFlashGroup").objectReferenceValue = ui.whiteFlashGroup;
            so.FindProperty("titleBackdropGroup").objectReferenceValue = ui.titleBackdropGroup;
            so.FindProperty("titleKeyArtImage").objectReferenceValue = ui.titleKeyArtImage;
            so.FindProperty("titleKeyArtRect").objectReferenceValue = ui.titleKeyArtRect;
            so.FindProperty("titleVignetteOverlayImage").objectReferenceValue = ui.titleVignetteOverlayImage;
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

            // Audio Sources & Real Project Audio Clips (incl. 8 non-repeating Sword Clanking collection)
            so.FindProperty("bgmSource").objectReferenceValue = bgmSource;
            so.FindProperty("sfxSource").objectReferenceValue = sfxSource;
            so.FindProperty("dialogueVoiceSource").objectReferenceValue = dialogueVoiceSource;
            so.FindProperty("swordClashSource").objectReferenceValue = swordClashSource;
            so.FindProperty("introBgmClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(IntroBgmPath);
            so.FindProperty("heroDrawSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(HeroDrawSfxPath);
            so.FindProperty("clashSwordSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClashSwordSfxPath);
            so.FindProperty("clashImpactSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(ClashImpactSfxPath);
            so.FindProperty("titleChimeSfx").objectReferenceValue = null;
            so.FindProperty("titleMetallicAccentSfx").objectReferenceValue = null;
            so.FindProperty("skipClickSfx").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(SkipClickSfxPath);

            SerializedProperty clashArrProp = so.FindProperty("swordClashClips");
            clashArrProp.arraySize = SwordClashClipPaths.Length;
            for (int i = 0; i < SwordClashClipPaths.Length; i++)
            {
                clashArrProp.GetArrayElementAtIndex(i).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<AudioClip>(SwordClashClipPaths[i]);
            }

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
