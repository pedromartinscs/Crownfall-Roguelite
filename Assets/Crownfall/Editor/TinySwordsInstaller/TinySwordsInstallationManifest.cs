using System;
using UnityEngine;

namespace Crownfall.Editor
{
    public sealed class TinySwordsInstallationManifest : ScriptableObject
    {
        [SerializeField] private string installerVersion = string.Empty;
        [SerializeField] private string[] generatedAssetPaths = Array.Empty<string>();
        [SerializeField] private int configuredSourceCount;

        public string InstallerVersion => installerVersion;
        public string[] GeneratedAssetPaths => generatedAssetPaths;
        public int ConfiguredSourceCount => configuredSourceCount;

        public void Configure(string version, string[] paths, int sourceCount)
        {
            installerVersion = version ?? string.Empty;
            generatedAssetPaths = paths ?? Array.Empty<string>();
            configuredSourceCount = sourceCount;
        }
    }
}
