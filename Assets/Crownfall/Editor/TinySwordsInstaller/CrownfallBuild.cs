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
        public const string WebGLOutputDirectory = "Builds/WebGL/Crownfall";
        public const string WebGLIndexPath = WebGLOutputDirectory + "/index.html";
        public const string WebGLTemplate = "PROJECT:Crownfall";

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
            PrepareBuildAssets();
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

        [MenuItem("Tools/Crownfall/Build/WebGL", priority = 2001)]
        public static void BuildWebGLMenu()
        {
            BuildReport report = BuildWebGL();
            EditorUtility.DisplayDialog(
                "Crownfall WebGL Build",
                report.summary.result == BuildResult.Succeeded
                    ? $"Build succeeded.\n{WebGLIndexPath}\n{report.summary.totalSize / (1024f * 1024f):F1} MiB"
                    : "Build failed. Inspect the Console and build log.",
                "OK");
        }

        public static BuildReport BuildWebGL()
        {
            PrepareBuildAssets();
            if (Directory.Exists(WebGLOutputDirectory))
            {
                Directory.Delete(WebGLOutputDirectory, true);
            }
            Directory.CreateDirectory(WebGLOutputDirectory);
            using (ApplyWebGLPlayerSettings())
            using (CrownfallAudioSetup.ApplyWebGLMusicSettings())
            {
                var options = new BuildPlayerOptions
                {
                    scenes = new[] { CrownfallProjectSetup.BootstrapScenePath },
                    locationPathName = WebGLOutputDirectory,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException("Crownfall WebGL build failed: " + report.summary.result);
                }
                if (!File.Exists(WebGLIndexPath))
                {
                    throw new InvalidOperationException("Crownfall WebGL build did not create " + WebGLIndexPath + ".");
                }
                Debug.Log($"Crownfall WebGL build succeeded: {WebGLIndexPath} ({report.summary.totalSize} bytes). " +
                          "Threads=false, Compression=Disabled, DecompressionFallback=false, DataCaching=true.");
                return report;
            }
        }

        public static IDisposable ApplyWebGLPlayerSettings()
        {
            var scope = new WebGLPlayerSettingsScope();
            PlayerSettings.productName = "Crownfall";
            PlayerSettings.companyName = "Crownfall Portfolio";
            PlayerSettings.defaultWebScreenWidth = 960;
            PlayerSettings.defaultWebScreenHeight = 540;
            PlayerSettings.WebGL.template = WebGLTemplate;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithStacktrace;
            return scope;
        }

        private static void PrepareBuildAssets()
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
        }

        private sealed class WebGLPlayerSettingsScope : IDisposable
        {
            private readonly string productName = PlayerSettings.productName;
            private readonly string companyName = PlayerSettings.companyName;
            private readonly int width = PlayerSettings.defaultWebScreenWidth;
            private readonly int height = PlayerSettings.defaultWebScreenHeight;
            private readonly string template = PlayerSettings.WebGL.template;
            private readonly bool threadsSupport = PlayerSettings.WebGL.threadsSupport;
            private readonly WebGLCompressionFormat compression = PlayerSettings.WebGL.compressionFormat;
            private readonly bool decompressionFallback = PlayerSettings.WebGL.decompressionFallback;
            private readonly bool dataCaching = PlayerSettings.WebGL.dataCaching;
            private readonly WebGLExceptionSupport exceptionSupport = PlayerSettings.WebGL.exceptionSupport;
            private bool disposed;

            public void Dispose()
            {
                if (disposed)
                {
                    return;
                }
                disposed = true;
                PlayerSettings.productName = productName;
                PlayerSettings.companyName = companyName;
                PlayerSettings.defaultWebScreenWidth = width;
                PlayerSettings.defaultWebScreenHeight = height;
                PlayerSettings.WebGL.template = template;
                PlayerSettings.WebGL.threadsSupport = threadsSupport;
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = decompressionFallback;
                PlayerSettings.WebGL.dataCaching = dataCaching;
                PlayerSettings.WebGL.exceptionSupport = exceptionSupport;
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

        public static void BuildWebGL()
        {
            try
            {
                CrownfallBuild.BuildWebGL();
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
