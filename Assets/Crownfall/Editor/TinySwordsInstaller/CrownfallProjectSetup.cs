using System.IO;
using Crownfall;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Crownfall.Editor
{
    public static class CrownfallProjectSetup
    {
        public const string BootstrapScenePath = "Assets/Crownfall/Runtime/Bootstrap/CrownfallBootstrap.unity";

        [MenuItem("Tools/Crownfall/Build/Prepare Bootstrap Scene", priority = 1900)]
        public static void EnsureBootstrapScene()
        {
            if (File.Exists(BootstrapScenePath))
            {
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootstrapScenePath, true) };
                Debug.Log("Crownfall bootstrap scene is ready at " + BootstrapScenePath);
                return;
            }
            string directory = Path.GetDirectoryName(BootstrapScenePath)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(directory) && !AssetDatabase.IsValidFolder(directory))
            {
                Directory.CreateDirectory(directory);
                AssetDatabase.Refresh();
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootstrap = new GameObject("Crownfall Bootstrap");
            bootstrap.AddComponent<GameBootstrap>();
            EditorSceneManager.SaveScene(scene, BootstrapScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootstrapScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("Crownfall bootstrap scene prepared at " + BootstrapScenePath);
        }

        public static void PrepareBootstrapSceneBatch()
        {
            try
            {
                EnsureBootstrapScene();
                EditorApplication.Exit(0);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }
    }
}
