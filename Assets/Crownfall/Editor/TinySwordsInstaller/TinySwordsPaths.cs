using System;
using System.Collections.Generic;

namespace Crownfall.Editor
{
    public static class TinySwordsPaths
    {
        public const string SourceRoot = "Assets/ThirdParty/PixelFrog/TinySwords";
        public const string GeneratedRoot = "Assets/Crownfall/Generated";
        public const string CatalogPath = GeneratedRoot + "/Resources/TinySwordsCatalog.asset";
        public const string ShowcaseScenePath = GeneratedRoot + "/Scenes/TinySwordsShowcase.unity";
        public const string ManifestPath = GeneratedRoot + "/InstallationManifest.asset";
        public const string InstructionsPath = "Assets/Crownfall/Documentation/Tiny Swords Installation.md";

        public static readonly IReadOnlyList<string> RequiredDirectories = new[]
        {
            "Buildings",
            "Particle FX",
            "Terrain",
            "UI Elements",
            "Units"
        };

        public static string Normalize(string path)
        {
            return (path ?? string.Empty).Replace('\\', '/').Trim().TrimEnd('/');
        }

        public static string SourceAssetPath(string relativePath)
        {
            return CombineUnder(SourceRoot, relativePath);
        }

        public static string GeneratedAssetPath(string relativePath)
        {
            return CombineUnder(GeneratedRoot, relativePath);
        }

        public static string CombineUnder(string root, string relativePath)
        {
            string normalizedRoot = Normalize(root);
            string normalizedRelative = Normalize(relativePath).TrimStart('/');
            if (string.IsNullOrWhiteSpace(normalizedRelative) || normalizedRelative == "." ||
                normalizedRelative.StartsWith("../", StringComparison.Ordinal) ||
                normalizedRelative.Contains("/../", StringComparison.Ordinal) ||
                normalizedRelative.EndsWith("/..", StringComparison.Ordinal) ||
                normalizedRelative.Contains(":", StringComparison.Ordinal))
            {
                throw new ArgumentException("Path must be a non-empty project-relative child path.", nameof(relativePath));
            }

            return normalizedRoot + "/" + normalizedRelative;
        }

        public static bool IsGeneratedPath(string assetPath)
        {
            string normalized = Normalize(assetPath);
            return string.Equals(normalized, GeneratedRoot, StringComparison.Ordinal) ||
                   normalized.StartsWith(GeneratedRoot + "/", StringComparison.Ordinal);
        }
    }
}
