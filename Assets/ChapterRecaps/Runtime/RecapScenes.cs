using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EggRescue.Recaps
{
    public enum RecapChapter { Coop = 1, Crow, Feathers, RedRoof, Home }

    /// <summary>
    /// Optional additive entry point. Call from a persistent game coroutine.
    /// The caller owns its gameplay input lock and any chapter/save decisions.
    /// </summary>
    public static class RecapScenes
    {
        public const string Folder = "Assets/ChapterRecaps/Scenes/";
        public static bool IsPlaying { get; private set; }

        public static string PathFor(RecapChapter chapter)
        {
            switch (chapter)
            {
                case RecapChapter.Coop:     return Folder + "Recap01_Coop.unity";
                case RecapChapter.Crow:     return Folder + "Recap02_Crow.unity";
                case RecapChapter.Feathers: return Folder + "Recap03_Feathers.unity";
                case RecapChapter.RedRoof:  return Folder + "Recap04_RedRoof.unity";
                case RecapChapter.Home:     return Folder + "Recap05_Home.unity";
                default: throw new ArgumentOutOfRangeException(nameof(chapter));
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => IsPlaying = false;

        public static IEnumerator Play(RecapChapter chapter)
        {
            var path = PathFor(chapter);
            if (IsPlaying || UnityEngine.Object.FindObjectOfType<ChapterRecap>() != null ||
                SceneManager.GetSceneByPath(path).isLoaded)
                throw new InvalidOperationException("A recap is already open.");

            IsPlaying = true;
            try
            {
                var options = new LoadSceneParameters(LoadSceneMode.Additive);
#if UNITY_EDITOR
                // Play from an isolated project before the release build list is updated.
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, options);
#else
                if (!Application.CanStreamedLevelBeLoaded(path))
                    throw new InvalidOperationException("Add this scene to the build first: " + path);
                yield return SceneManager.LoadSceneAsync(path, options);
#endif
                var scene = SceneManager.GetSceneByPath(path);
                if (!scene.isLoaded) throw new InvalidOperationException("Could not load " + path);
                ChapterRecap player = null;
                foreach (var root in scene.GetRootGameObjects())
                    if (root.TryGetComponent(out player)) break;

                if (player == null)
                {
                    yield return SceneManager.UnloadSceneAsync(scene);
                    throw new InvalidOperationException("Missing ChapterRecap in " + path);
                }

                while (player && player.isActiveAndEnabled && !player.IsFinished)
                    yield return null;

                if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            }
            finally
            {
                IsPlaying = false;
            }
        }
    }
}
