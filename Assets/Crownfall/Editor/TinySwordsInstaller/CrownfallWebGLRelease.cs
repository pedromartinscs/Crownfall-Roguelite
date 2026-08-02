using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

namespace Crownfall.Editor.Build
{
    public static class CrownfallWebGLRelease
    {
        public const string ReleaseDirectory = "Releases";
        public const string PackageFileName = "Crownfall-WebGL-v0.1.1-uncompressed.zip";
        public const string PackagePath = ReleaseDirectory + "/" + PackageFileName;

        private static readonly Regex LocalReferencePattern = new Regex(
            "[\\\"'](?<path>(?:Build|TemplateData|StreamingAssets)/[^\\\"'?#<>]+)",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        private static readonly Regex BuildUrlReferencePattern = new Regex(
            "buildUrl\\s*\\+\\s*[\\\"']/(?<path>[^\\\"'?#<>]+)",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        public static IReadOnlyList<string> ValidateBuildDirectory(string directory)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                errors.Add("WebGL build directory does not exist: " + directory);
                return errors;
            }
            string indexPath = Path.Combine(directory, "index.html");
            if (!File.Exists(indexPath))
            {
                errors.Add("WebGL build is missing root index.html.");
                return errors;
            }
            string html = File.ReadAllText(indexPath);
            foreach (string reference in FindLocalReferences(html))
            {
                string localPath = Path.Combine(directory, reference.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(localPath))
                {
                    errors.Add("WebGL index references a missing file: " + reference);
                }
            }
            return errors;
        }

        public static IReadOnlyList<string> ValidateZipRoot(string zipPath)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(zipPath) || !File.Exists(zipPath))
            {
                errors.Add("WebGL ZIP does not exist: " + zipPath);
                return errors;
            }
            using var stream = File.OpenRead(zipPath);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, false);
            if (archive.GetEntry("index.html") == null)
            {
                errors.Add("WebGL ZIP must contain index.html at its root.");
            }
            return errors;
        }

        public static IReadOnlyList<string> FindLocalReferences(string html)
        {
            if (string.IsNullOrEmpty(html))
            {
                return Array.Empty<string>();
            }
            IEnumerable<string> direct = LocalReferencePattern.Matches(html)
                .Cast<Match>()
                .Select(match => match.Groups["path"].Value);
            IEnumerable<string> buildRelative = BuildUrlReferencePattern.Matches(html)
                .Cast<Match>()
                .Select(match => "Build/" + match.Groups["path"].Value);
            return direct.Concat(buildRelative)
                .Select(path => Uri.UnescapeDataString(path.Replace('\\', '/')))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
    }
}
