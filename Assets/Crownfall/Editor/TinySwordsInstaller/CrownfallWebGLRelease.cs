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
        public const string PackageFileName = "Crownfall-WebGL-v0.1.2-itchfix.zip";
        public const string PackagePath = ReleaseDirectory + "/" + PackageFileName;

        private const int MaximumFileCount = 999;
        private const long MaximumExtractedBytes = 500L * 1024L * 1024L - 1L;
        private const long MaximumEntryBytes = 200L * 1024L * 1024L;
        private const int MaximumPathLength = 240;
        private static readonly string[] RequiredArchivePaths =
        {
            "index.html",
            "Build/Crownfall.loader.js",
            "Build/Crownfall.framework.js",
            "Build/Crownfall.data",
            "Build/Crownfall.wasm"
        };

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

            bool pathsAreSafe = true;
            try
            {
                using (var stream = File.OpenRead(zipPath))
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, false))
                {
                    string[] entries = archive.Entries.Select(entry => entry.FullName).ToArray();
                    var logicalPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    long extractedBytes = 0L;
                    int fileCount = 0;
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string name = entry.FullName;
                        string normalized = name.Replace('\\', '/');
                        if (name.IndexOf('\\') >= 0)
                        {
                            errors.Add("Archive entry must use forward slashes: " + name);
                            pathsAreSafe = false;
                        }
                        if (name.StartsWith("/", StringComparison.Ordinal) || Regex.IsMatch(name, "^[A-Za-z]:"))
                        {
                            errors.Add("Archive entry must be relative: " + name);
                            pathsAreSafe = false;
                        }
                        if (normalized.Split('/').Any(part => part == ".."))
                        {
                            errors.Add("Archive entry contains ../ traversal: " + name);
                            pathsAreSafe = false;
                        }
                        if (!logicalPaths.Add(normalized))
                        {
                            errors.Add("Archive contains a duplicate logical path after slash normalization: " + normalized);
                            pathsAreSafe = false;
                        }
                        if (normalized.Length > MaximumPathLength)
                        {
                            errors.Add($"Archive entry path exceeds {MaximumPathLength} characters: {name}");
                        }
                        if (!normalized.EndsWith("/", StringComparison.Ordinal))
                        {
                            fileCount++;
                            extractedBytes += entry.Length;
                            if (entry.Length > MaximumEntryBytes)
                            {
                                errors.Add("Archive entry exceeds itch.io's 200 MiB extracted-file limit: " + name);
                            }
                        }
                    }

                    if (fileCount > MaximumFileCount)
                    {
                        errors.Add($"Archive has {fileCount} files; itch.io's package limit is fewer than 1000.");
                    }
                    if (extractedBytes > MaximumExtractedBytes)
                    {
                        errors.Add($"Archive extracts to {extractedBytes} bytes; itch.io's package limit is below 500 MiB.");
                    }

                    if (!entries.Contains("index.html", StringComparer.Ordinal))
                    {
                        errors.Add("WebGL ZIP must contain index.html at its root.");
                    }
                    foreach (string requiredPath in RequiredArchivePaths)
                    {
                        if (!entries.Contains(requiredPath, StringComparer.Ordinal))
                        {
                            errors.Add(DescribeMissingPath(requiredPath, entries));
                        }
                    }
                    if (entries.Any(entry => entry.StartsWith("Crownfall/", StringComparison.Ordinal) ||
                                             entry.StartsWith("Crownfall\\", StringComparison.Ordinal)))
                    {
                        errors.Add("WebGL ZIP contains an unnecessary Crownfall/ wrapping directory.");
                    }

                    ZipArchiveEntry index = archive.Entries.FirstOrDefault(
                        entry => string.Equals(entry.FullName, "index.html", StringComparison.Ordinal));
                    if (index != null)
                    {
                        using var reader = new StreamReader(index.Open());
                        string html = reader.ReadToEnd();
                        foreach (string reference in FindLocalReferences(html))
                        {
                            if (!entries.Contains(reference, StringComparer.Ordinal))
                            {
                                errors.Add(DescribeMissingPath(reference, entries));
                            }
                        }
                    }
                }
            }
            catch (InvalidDataException exception)
            {
                errors.Add("WebGL ZIP central directory is invalid: " + exception.Message);
                pathsAreSafe = false;
            }
            catch (IOException exception)
            {
                errors.Add("WebGL ZIP could not be read: " + exception.Message);
                pathsAreSafe = false;
            }

            if (pathsAreSafe)
            {
                string extractionDirectory = Path.Combine(
                    Path.GetTempPath(),
                    "crownfall-webgl-zip-" + Guid.NewGuid().ToString("N"));
                try
                {
                    Directory.CreateDirectory(extractionDirectory);
                    ZipFile.ExtractToDirectory(zipPath, extractionDirectory);
                }
                catch (Exception exception) when (exception is IOException ||
                                                  exception is InvalidDataException ||
                                                  exception is UnauthorizedAccessException)
                {
                    errors.Add("WebGL ZIP could not be extracted cleanly: " + exception.Message);
                }
                finally
                {
                    if (Directory.Exists(extractionDirectory))
                    {
                        Directory.Delete(extractionDirectory, true);
                    }
                }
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
                .Select(Uri.UnescapeDataString)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }

        private static string DescribeMissingPath(string expectedPath, IEnumerable<string> entries)
        {
            string expectedName = expectedPath.Substring(expectedPath.LastIndexOf('/') + 1);
            string[] similar = entries
                .Where(actual =>
                {
                    string normalized = actual.Replace('\\', '/');
                    string actualName = normalized.Substring(normalized.LastIndexOf('/') + 1);
                    return string.Equals(normalized, expectedPath, StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(actualName, expectedName, StringComparison.OrdinalIgnoreCase);
                })
                .ToArray();
            var causes = new List<string>();
            if (similar.Any(actual => actual.IndexOf('\\') >= 0))
            {
                causes.Add("separators");
            }
            if (similar.Any(actual => string.Equals(actual.Replace('\\', '/'), expectedPath, StringComparison.OrdinalIgnoreCase) &&
                                      !string.Equals(actual.Replace('\\', '/'), expectedPath, StringComparison.Ordinal)))
            {
                causes.Add("capitalization");
            }
            if (similar.Any(actual => !string.Equals(actual.Replace('\\', '/'), expectedPath, StringComparison.OrdinalIgnoreCase)))
            {
                causes.Add("location");
            }
            if (causes.Count == 0)
            {
                causes.Add("missing");
            }
            string actualEntries = similar.Length == 0 ? "<none>" : string.Join(", ", similar.Select(value => "'" + value + "'"));
            return $"Expected archive path '{expectedPath}'. Actual similar entries: {actualEntries}. Mismatch: {string.Join(", ", causes)}.";
        }
    }
}
