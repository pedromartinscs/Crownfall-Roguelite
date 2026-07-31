using System;
using System.Collections.Generic;
using System.Linq;
using Crownfall.Editor;
using NUnit.Framework;
using UnityEditor;

namespace Crownfall.Tests
{
    public sealed class TinySwordsInstallerTests
    {
        [Test]
        public void MissingAssetDirectoryDetection_IsActionable()
        {
            TinySwordsValidationReport report = TinySwordsSourceValidator.Validate(_ => false, _ => false);

            Assert.That(report.IsValid, Is.False);
            Assert.That(report.Errors.Single(), Does.Contain(TinySwordsPaths.SourceRoot));
            Assert.That(report.Errors.Single(), Does.Contain("Install or Repair"));
        }

        [Test]
        public void RequiredDirectoryValidation_ReportsOnlyMissingChildren()
        {
            var directories = new HashSet<string>(StringComparer.Ordinal)
            {
                TinySwordsPaths.SourceRoot,
                TinySwordsPaths.SourceAssetPath("Buildings"),
                TinySwordsPaths.SourceAssetPath("Terrain"),
                TinySwordsPaths.SourceAssetPath("UI Elements"),
                TinySwordsPaths.SourceAssetPath("Units")
            };
            var files = new HashSet<string>(
                TinySwordsSourceValidator.RequiredShowcaseFiles.Select(TinySwordsPaths.SourceAssetPath),
                StringComparer.Ordinal);

            TinySwordsValidationReport report = TinySwordsSourceValidator.Validate(
                directories.Contains,
                files.Contains);

            Assert.That(report.IsValid, Is.False);
            Assert.That(report.Errors.Count, Is.EqualTo(1));
            Assert.That(report.Errors[0], Does.Contain("Particle FX"));
        }

        [TestCase(1536, 192, 192, 192, 8)]
        [TestCase(3840, 320, 320, 320, 12)]
        [TestCase(576, 384, 64, 64, 54)]
        [TestCase(512, 64, 64, 64, 8)]
        [TestCase(1536, 256, 192, 256, 8)]
        public void AnimationSlicingCalculations_UseAuthoredCanvas(
            int width,
            int height,
            int frameWidth,
            int frameHeight,
            int expectedCount)
        {
            IReadOnlyList<TinySwordsFrameRect> frames = TinySwordsAssetProfiles.CalculateFrames(
                width,
                height,
                frameWidth,
                frameHeight,
                "Test Sheet.png");

            Assert.That(frames.Count, Is.EqualTo(expectedCount));
            Assert.That(frames[0].Name, Is.EqualTo("Test_Sheet_000"));
            Assert.That(frames[0].Y, Is.EqualTo(height - frameHeight));
            Assert.That(frames[frames.Count - 1].Y, Is.EqualTo(0));
        }

        [Test]
        public void AnimationSlicingCalculations_RejectNonDivisibleDimensions()
        {
            Assert.Throws<ArgumentException>(() =>
                TinySwordsAssetProfiles.CalculateFrames(100, 64, 64, 64, "Invalid"));
        }

        [Test]
        public void DeterministicAssetPathMapping_NormalizesWindowsSeparators()
        {
            string path = TinySwordsPaths.SourceAssetPath(@"Units\Blue Units\Warrior\Warrior_Idle.png");

            Assert.That(
                path,
                Is.EqualTo("Assets/ThirdParty/PixelFrog/TinySwords/Units/Blue Units/Warrior/Warrior_Idle.png"));
        }

        [TestCase("../Scenes/Bad.unity")]
        [TestCase("C:/Bad.asset")]
        [TestCase("")]
        public void OutputProtection_RejectsPathsOutsideGeneratedDirectory(string relativePath)
        {
            Assert.Throws<ArgumentException>(() => TinySwordsPaths.GeneratedAssetPath(relativePath));
        }

        [Test]
        public void OutputProtection_AcceptsOnlyGeneratedRoot()
        {
            Assert.That(TinySwordsPaths.IsGeneratedPath("Assets/Crownfall/Generated/Catalog/Test.asset"), Is.True);
            Assert.That(TinySwordsPaths.IsGeneratedPath("Assets/Crownfall/GeneratedElsewhere/Test.asset"), Is.False);
            Assert.That(TinySwordsPaths.IsGeneratedPath("Assets/Scenes/Test.unity"), Is.False);
        }

        [Test]
        [Category("TinySwordsIntegration")]
        public void RepeatedInstallation_IsSafeAndDeterministic()
        {
            TinySwordsInstallResult first = TinySwordsInstaller.Install();
            Assert.That(first.Succeeded, Is.True, first.Report);
            TinySwordsInstallationManifest firstManifest =
                AssetDatabase.LoadAssetAtPath<TinySwordsInstallationManifest>(TinySwordsPaths.ManifestPath);
            string[] firstPaths = firstManifest.GeneratedAssetPaths.ToArray();

            TinySwordsInstallResult second = TinySwordsInstaller.Install();
            Assert.That(second.Succeeded, Is.True, second.Report);
            TinySwordsInstallationManifest secondManifest =
                AssetDatabase.LoadAssetAtPath<TinySwordsInstallationManifest>(TinySwordsPaths.ManifestPath);

            Assert.That(secondManifest.GeneratedAssetPaths, Is.EqualTo(firstPaths));
            Assert.That(secondManifest.InstallerVersion, Is.EqualTo(TinySwordsInstaller.InstallerVersion));
        }

        [Test]
        [Category("TinySwordsIntegration")]
        public void Catalog_IsCompleteForInitialShowcase()
        {
            if (AssetDatabase.LoadAssetAtPath<TinySwordsCatalog>(TinySwordsPaths.CatalogPath) == null)
            {
                TinySwordsInstallResult install = TinySwordsInstaller.Install();
                Assert.That(install.Succeeded, Is.True, install.Report);
            }

            TinySwordsValidationReport report = TinySwordsInstaller.ValidateInstallation();
            Assert.That(report.IsValid, Is.True, report.ToString());
        }
    }
}
