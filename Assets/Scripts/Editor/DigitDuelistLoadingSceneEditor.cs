#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DigitDuelist.Editor
{
    /// <summary>
    /// Unity Editor utility for configuring the Digit Duelist pixel-art loading screen sprite,
    /// rebuilding LoadingScene cleanly on demand, and adding LoadingScene to Build Settings.
    /// </summary>
    public static class DigitDuelistLoadingSceneEditor
    {
        public const string LoadingArtAssetPath = "Assets/Art/UI/LoadingScreen/DigitDuelist_LoadingScreen.png";
        public const string LoadingSceneAssetPath = "Assets/Scenes/LoadingScene.unity";
        public const string MainGameSceneAssetPath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Tools/Digit Duelist/Setup Loading Screen Scene", false, 4)]
        public static void SetupLoadingScreenScene()
        {
            ConfigureLoadingArtImporter();

            Sprite artSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LoadingArtAssetPath);
            if (artSprite == null)
            {
                EditorUtility.DisplayDialog(
                    "Loading Art Missing",
                    $"Could not load sprite at '{LoadingArtAssetPath}'. Verify the file exists and reimport.",
                    "OK");
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05490196f, 0.09019608f, 0.12941177f, 1f);
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            camGo.AddComponent<AudioListener>();

            // 2. Responsive 1920x1080 Screen Space Overlay Canvas
            GameObject canvasGo = new GameObject("LoadingScreen_Canvas");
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
            LoadingScreenController controller = canvasGo.AddComponent<LoadingScreenController>();

            // 3. Solid dark backdrop behind aspect-fitted art
            GameObject backdropGo = CreateStretchChild("BackdropFill", canvasGo.transform);
            Image backdropImg = backdropGo.AddComponent<Image>();
            backdropImg.color = new Color(0.05490196f, 0.09019608f, 0.12941177f, 1f);
            backdropImg.raycastTarget = false;

            // 4. Full-screen crisp pixel-art key visual with EnvelopeParent AspectRatioFitter
            GameObject artGo = CreateStretchChild("LoadingArt_Image", canvasGo.transform);
            Image artImg = artGo.AddComponent<Image>();
            artImg.sprite = artSprite;
            artImg.color = Color.white;
            artImg.preserveAspect = false;
            artImg.raycastTarget = false;

            AspectRatioFitter fitter = artGo.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = artSprite.rect.height > 0f
                ? artSprite.rect.width / artSprite.rect.height
                : 1024f / 571f;

            // 5. Lower grassy-margin dynamic status label + subtle pixel progress bar
            GameObject bottomGroup = new GameObject("BottomLoadingGroup", typeof(RectTransform));
            bottomGroup.layer = 5;
            bottomGroup.transform.SetParent(canvasGo.transform, false);
            RectTransform bottomRt = bottomGroup.GetComponent<RectTransform>();
            bottomRt.anchorMin = new Vector2(0.5f, 0f);
            bottomRt.anchorMax = new Vector2(0.5f, 0f);
            bottomRt.pivot = new Vector2(0.5f, 0f);
            bottomRt.anchoredPosition = new Vector2(0f, 26f);
            bottomRt.sizeDelta = new Vector2(620f, 84f);

            GameObject statusGo = new GameObject("StatusText", typeof(RectTransform));
            statusGo.layer = 5;
            statusGo.transform.SetParent(bottomGroup.transform, false);
            RectTransform statusRt = statusGo.GetComponent<RectTransform>();
            statusRt.anchorMin = new Vector2(0.5f, 0f);
            statusRt.anchorMax = new Vector2(0.5f, 0f);
            statusRt.pivot = new Vector2(0.5f, 0f);
            statusRt.anchoredPosition = new Vector2(0f, 46f);
            statusRt.sizeDelta = new Vector2(560f, 34f);

            TextMeshProUGUI statusTmp = statusGo.AddComponent<TextMeshProUGUI>();
            statusTmp.text = "LOADING...  0%";
            statusTmp.fontSize = 22f;
            statusTmp.fontStyle = FontStyles.Bold;
            statusTmp.alignment = TextAlignmentOptions.Center;
            statusTmp.color = Color.white;
            statusTmp.extraPadding = true;
            statusTmp.raycastTarget = false;

            GameObject barFrameGo = new GameObject("ProgressBar_Frame", typeof(RectTransform));
            barFrameGo.layer = 5;
            barFrameGo.transform.SetParent(bottomGroup.transform, false);
            RectTransform barFrameRt = barFrameGo.GetComponent<RectTransform>();
            barFrameRt.anchorMin = new Vector2(0.5f, 0f);
            barFrameRt.anchorMax = new Vector2(0.5f, 0f);
            barFrameRt.pivot = new Vector2(0.5f, 0f);
            barFrameRt.anchoredPosition = new Vector2(0f, 10f);
            barFrameRt.sizeDelta = new Vector2(560f, 26f);

            Image barFrameImg = barFrameGo.AddComponent<Image>();
            barFrameImg.color = new Color(0.11f, 0.06f, 0.04f, 0.92f);
            barFrameImg.raycastTarget = false;

            GameObject barFillGo = CreateStretchChild("ProgressBar_Fill", barFrameGo.transform);
            RectTransform barFillRt = barFillGo.GetComponent<RectTransform>();
            barFillRt.offsetMin = new Vector2(4f, 4f);
            barFillRt.offsetMax = new Vector2(-4f, -4f);

            Image barFillImg = barFillGo.AddComponent<Image>();
            barFillImg.color = new Color(0.95f, 0.72f, 0.19f, 1f);
            barFillImg.type = Image.Type.Filled;
            barFillImg.fillMethod = Image.FillMethod.Horizontal;
            barFillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            barFillImg.fillAmount = 0f;
            barFillImg.raycastTarget = false;

            // 6. Smooth black fade overlay
            GameObject fadeGo = CreateStretchChild("FadeOverlay", canvasGo.transform);
            Image fadeImg = fadeGo.AddComponent<Image>();
            fadeImg.color = Color.black;
            fadeImg.raycastTarget = false;
            CanvasGroup fadeGroup = fadeGo.AddComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.interactable = false;
            fadeGroup.blocksRaycasts = false;

            // Wire serialized fields cleanly
            SerializedObject so = new SerializedObject(controller);
            so.FindProperty("defaultTargetSceneName").stringValue = SceneLoader.DefaultTargetSceneName;
            so.FindProperty("minDisplayDuration").floatValue = 1.5f;
            so.FindProperty("backgroundArtImage").objectReferenceValue = artImg;
            so.FindProperty("statusText").objectReferenceValue = statusTmp;
            so.FindProperty("progressBarFrameImage").objectReferenceValue = barFrameImg;
            so.FindProperty("progressBarFillImage").objectReferenceValue = barFillImg;
            so.FindProperty("progressBarContainer").objectReferenceValue = barFrameGo;
            so.FindProperty("fadeOverlayGroup").objectReferenceValue = fadeGroup;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, LoadingSceneAssetPath);
            RegisterLoadingSceneInBuildSettings(setAsStartupScene: true);
            AssetDatabase.Refresh();

            Debug.Log($"[DigitDuelistLoadingSceneEditor] Rebuilt '{LoadingSceneAssetPath}' and verified crisp Sprite import settings.");
        }

        [MenuItem("Tools/Digit Duelist/Configure Loading Screen Sprite Settings", false, 5)]
        public static void ConfigureLoadingArtImporter()
        {
            TextureImporter importer = AssetImporter.GetAtPath(LoadingArtAssetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[DigitDuelistLoadingSceneEditor] TextureImporter not found at '{LoadingArtAssetPath}'.");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.SaveAndReimport();
        }

        private static void RegisterLoadingSceneInBuildSettings(bool setAsStartupScene)
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes
                .Where(s => s != null && !string.IsNullOrEmpty(s.path))
                .ToList();

            scenes.RemoveAll(s => s.path == LoadingSceneAssetPath);

            EditorBuildSettingsScene loadingEntry = new EditorBuildSettingsScene(LoadingSceneAssetPath, true);
            if (setAsStartupScene)
            {
                scenes.Insert(0, loadingEntry);
            }
            else
            {
                scenes.Add(loadingEntry);
            }

            if (!scenes.Any(s => s.path == MainGameSceneAssetPath) && AssetDatabase.LoadAssetAtPath<SceneAsset>(MainGameSceneAssetPath) != null)
            {
                scenes.Add(new EditorBuildSettingsScene(MainGameSceneAssetPath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject CreateStretchChild(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }
    }
}
#endif
