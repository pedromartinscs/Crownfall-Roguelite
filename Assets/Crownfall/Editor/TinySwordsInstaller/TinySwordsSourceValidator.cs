using System;
using System.Collections.Generic;
using System.Linq;

namespace Crownfall.Editor
{
    public sealed class TinySwordsValidationReport
    {
        private readonly List<string> errors = new List<string>();
        private readonly List<string> warnings = new List<string>();

        public IReadOnlyList<string> Errors => errors;
        public IReadOnlyList<string> Warnings => warnings;
        public bool IsValid => errors.Count == 0;

        public void AddError(string message) => errors.Add(message);
        public void AddWarning(string message) => warnings.Add(message);

        public override string ToString()
        {
            var lines = new List<string>
            {
                IsValid ? "Tiny Swords validation succeeded." : $"Tiny Swords validation failed with {errors.Count} error(s)."
            };
            lines.AddRange(errors.Select(value => "ERROR: " + value));
            lines.AddRange(warnings.Select(value => "WARNING: " + value));
            return string.Join("\n", lines);
        }
    }

    public static class TinySwordsSourceValidator
    {
        public static readonly IReadOnlyList<string> RequiredShowcaseFiles = new[]
        {
            "Units/Blue Units/Warrior/Warrior_Idle.png",
            "Units/Blue Units/Warrior/Warrior_Run.png",
            "Units/Blue Units/Warrior/Warrior_Attack1.png",
            "Units/Blue Units/Warrior/Warrior_Attack2.png",
            "Units/Blue Units/Warrior/Warrior_Guard.png",
            "Units/Red Units/Warrior/Warrior_Idle.png",
            "Units/Blue Units/Archer/Archer_Shoot.png",
            "Units/Blue Units/Lancer/Lancer_Right_Attack.png",
            "Units/Red Units/Archer/Archer_Shoot.png",
            "Units/Purple Units/Archer/Archer_Shoot.png",
            "Units/Black Units/Archer/Archer_Shoot.png",
            "Units/Red Units/Lancer/Lancer_Right_Attack.png",
            "Units/Purple Units/Lancer/Lancer_Right_Attack.png",
            "Units/Black Units/Lancer/Lancer_Right_Attack.png",
            "Units/Red Units/Monk/Heal.png",
            "Units/Purple Units/Monk/Heal.png",
            "Units/Black Units/Monk/Heal.png",
            "Terrain/Tileset/Tilemap_color1.png",
            "Terrain/Tileset/Tilemap_color2.png",
            "Terrain/Tileset/Tilemap_color3.png",
            "Terrain/Tileset/Tilemap_color5.png",
            "Terrain/Tileset/Water Background color.png",
            "Terrain/Decorations/Rocks/Rock1.png",
            "Terrain/Decorations/Bushes/Bushe1.png",
            "Terrain/Resources/Wood/Trees/Tree1.png",
            "Terrain/Resources/Gold/Gold Resource/Gold_Resource.png",
            "Terrain/Resources/Tools/Tool_01.png",
            "Buildings/Blue Buildings/Castle.png",
            "Buildings/Red Buildings/Barracks.png",
            "Buildings/Purple Buildings/Barracks.png",
            "Buildings/Black Buildings/Barracks.png",
            "Particle FX/Fire_01.png",
            "Particle FX/Dust_01.png",
            "Particle FX/Explosion_01.png",
            "Particle FX/Water Splash.png",
            "UI Elements/UI Elements/Buttons/BigBlueButton_Regular.png",
            "UI Elements/UI Elements/Icons/Icon_01.png",
            "UI Elements/UI Elements/Bars/BigBar_Base.png"
        };

        public static TinySwordsValidationReport Validate(
            Func<string, bool> directoryExists,
            Func<string, bool> fileExists)
        {
            var report = new TinySwordsValidationReport();
            if (!directoryExists(TinySwordsPaths.SourceRoot))
            {
                report.AddError(
                    $"Tiny Swords is not installed at '{TinySwordsPaths.SourceRoot}'. " +
                    "Extract the pack there, then run Tools > Crownfall > Tiny Swords > Install or Repair.");
                return report;
            }

            foreach (string directory in TinySwordsPaths.RequiredDirectories)
            {
                string path = TinySwordsPaths.SourceAssetPath(directory);
                if (!directoryExists(path))
                {
                    report.AddError(
                        $"Required directory is missing or misplaced: '{path}'. " +
                        $"Extract the pack so it is a direct child of '{TinySwordsPaths.SourceRoot}', then run Install or Repair.");
                }
            }

            foreach (string file in RequiredShowcaseFiles)
            {
                string path = TinySwordsPaths.SourceAssetPath(file);
                if (!fileExists(path))
                {
                    report.AddError($"Required showcase source is missing: '{path}'.");
                }
            }

            return report;
        }
    }
}
