using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Crownfall.Editor.Build
{
    public static class CrownfallBuild
    {
        public const string OutputDirectory = "Builds/Windows/Crownfall";
        public const string ExecutablePath = OutputDirectory + "/Crownfall.exe";

        [MenuItem("Tools/Crownfall/Build/Windows", priority = 2000)]
        public static void BuildWindowsMenu()
        {
            BuildReport report = BuildWindows();
            EditorUtility.DisplayDialog(
                "Crownfall Windows Build",
                report.summary.result == BuildResult.Succeeded
                    ? $"Build succeeded.\n{ExecutablePath}\n{report.summary.totalSize / (1024f * 1024f):F1} MiB"
                    : "Build failed. Inspect the Console and build log.",
                "OK");
        }

        public static BuildReport BuildWindows()
        {
            CrownfallAudioSetup.ConfigureAndValidateOrThrow();
            TinySwordsValidationReport sources = TinySwordsInstaller.ValidateSources();
            if (!sources.IsValid)
            {
                throw new InvalidOperationException("Tiny Swords source validation failed:\n" + sources);
            }
            TinySwordsInstaller.Install();
            TinySwordsValidationReport installation = TinySwordsInstaller.ValidateInstallation();
            if (!installation.IsValid)
            {
                throw new InvalidOperationException("Tiny Swords installation validation failed:\n" + installation);
            }
            CrownfallProjectSetup.EnsureBootstrapScene();
            Directory.CreateDirectory(OutputDirectory);
            string previousProduct = PlayerSettings.productName;
            string previousCompany = PlayerSettings.companyName;
            int previousWidth = PlayerSettings.defaultScreenWidth;
            int previousHeight = PlayerSettings.defaultScreenHeight;
            FullScreenMode previousMode = PlayerSettings.fullScreenMode;
            try
            {
                PlayerSettings.productName = "Crownfall";
                PlayerSettings.companyName = "Crownfall Portfolio";
                PlayerSettings.defaultScreenWidth = 1920;
                PlayerSettings.defaultScreenHeight = 1080;
                PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { CrownfallProjectSetup.BootstrapScenePath },
                    locationPathName = ExecutablePath,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException("Crownfall Windows build failed: " + report.summary.result);
                }
                Debug.Log($"Crownfall Windows build succeeded: {ExecutablePath} ({report.summary.totalSize} bytes). " +
                          "Release-critical tests are intentionally run in separate Unity test invocations by scripts/build-windows.ps1 before this build step.");
                return report;
            }
            finally
            {
                PlayerSettings.productName = previousProduct;
                PlayerSettings.companyName = previousCompany;
                PlayerSettings.defaultScreenWidth = previousWidth;
                PlayerSettings.defaultScreenHeight = previousHeight;
                PlayerSettings.fullScreenMode = previousMode;
            }
        }
    }

    public static class CrownfallBuildBatch
    {
        public static void BuildWindows()
        {
            try
            {
                CrownfallBuild.BuildWindows();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }
    }
}
