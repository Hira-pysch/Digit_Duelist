using UnityEngine;
using UnityEngine.SceneManagement;

namespace DigitDuelist
{
    /// <summary>
    /// Lightweight static scene-transition router for Digit Duelist.
    /// Call <see cref="LoadScene"/> from any button, menu, or controller to route through
    /// the dedicated <see cref="LoadingSceneName"/> scene and asynchronously load the target scene.
    /// </summary>
    public static class SceneLoader
    {
        /// <summary>Name of the dedicated loading screen scene added to Build Settings.</summary>
        public const string LoadingSceneName = "LoadingScene";

        /// <summary>Default main game scene loaded when Launching from LoadingScene directly.</summary>
        public const string DefaultTargetSceneName = "SampleScene";

        private static string pendingTargetSceneName;
        private static float? pendingMinDisplayDuration;

        /// <summary>True while a transition through the LoadingScene is in flight.</summary>
        public static bool IsLoading { get; private set; }

        /// <summary>The currently queued target scene name, if any.</summary>
        public static string PendingTargetSceneName => pendingTargetSceneName;

        /// <summary>
        /// Routes to the dedicated Loading Screen scene, which then asynchronously loads
        /// <paramref name="targetSceneName"/> using <see cref="LoadSceneMode.Single"/>.
        /// </summary>
        /// <param name="targetSceneName">Exact scene name as listed in Unity Build Settings.</param>
        /// <param name="minDisplayDurationOverride">
        /// Optional override (in seconds) for how long the loading screen remains visible.
        /// </param>
        public static void LoadScene(string targetSceneName, float? minDisplayDurationOverride = null)
        {
            if (string.IsNullOrWhiteSpace(targetSceneName))
            {
                Debug.LogWarning("[SceneLoader] Target scene name was empty. Falling back to default scene.");
                targetSceneName = DefaultTargetSceneName;
            }

            // Always restore normal time scale before switching scenes (e.g., if quitting from Pause).
            Time.timeScale = 1f;

            pendingTargetSceneName = targetSceneName;
            pendingMinDisplayDuration = minDisplayDurationOverride;
            IsLoading = true;

            if (Application.CanStreamedLevelBeLoaded(LoadingSceneName))
            {
                SceneManager.LoadScene(LoadingSceneName, LoadSceneMode.Single);
            }
            else
            {
                Debug.LogWarning(
                    $"[SceneLoader] Scene '{LoadingSceneName}' is not registered in Build Settings. " +
                    $"Add 'Assets/Scenes/{LoadingSceneName}.unity' to File > Build Profiles / Build Settings. " +
                    $"Loading '{targetSceneName}' directly as fallback.");

                pendingTargetSceneName = null;
                pendingMinDisplayDuration = null;
                IsLoading = false;

                if (Application.CanStreamedLevelBeLoaded(targetSceneName))
                {
                    SceneManager.LoadScene(targetSceneName, LoadSceneMode.Single);
                }
                else
                {
                    Debug.LogError($"[SceneLoader] Target scene '{targetSceneName}' is also missing from Build Settings.");
                }
            }
        }

        /// <summary>
        /// Convenience method to load the primary Digit Duelist game scene (<c>SampleScene</c>)
        /// through the loading screen.
        /// </summary>
        public static void LoadGameScene(float? minDisplayDurationOverride = null)
        {
            LoadScene(DefaultTargetSceneName, minDisplayDurationOverride);
        }

        /// <summary>
        /// Consumes and returns the queued target scene name for <see cref="LoadingScreenController"/>.
        /// Falls back to <paramref name="fallbackSceneName"/> if launched directly in the Editor.
        /// </summary>
        public static string ConsumeTargetScene(string fallbackSceneName = DefaultTargetSceneName)
        {
            string resolved = !string.IsNullOrWhiteSpace(pendingTargetSceneName)
                ? pendingTargetSceneName
                : (!string.IsNullOrWhiteSpace(fallbackSceneName) ? fallbackSceneName : DefaultTargetSceneName);

            pendingTargetSceneName = null;
            return resolved;
        }

        /// <summary>
        /// Consumes any optional minimum display duration override passed to <see cref="LoadScene"/>.
        /// </summary>
        public static float ConsumeMinDisplayDuration(float fallbackDuration)
        {
            float resolved = pendingMinDisplayDuration.HasValue
                ? Mathf.Max(0.1f, pendingMinDisplayDuration.Value)
                : Mathf.Max(0.1f, fallbackDuration);

            pendingMinDisplayDuration = null;
            return resolved;
        }

        /// <summary>
        /// Marks the active scene load transition as finished.
        /// </summary>
        public static void NotifyLoadCompleted()
        {
            IsLoading = false;
        }
    }
}
