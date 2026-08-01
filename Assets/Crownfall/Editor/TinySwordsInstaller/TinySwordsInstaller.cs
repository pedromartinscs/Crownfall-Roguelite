using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Crownfall;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Crownfall.Editor
{
    public sealed class TinySwordsInstallResult
    {
        public bool Succeeded { get; }
        public string Report { get; }

        public TinySwordsInstallResult(bool succeeded, string report)
        {
            Succeeded = succeeded;
            Report = report;
        }
    }

    public static class TinySwordsInstaller
    {
        public const string InstallerVersion = "2.1.0";
        private const float PixelsPerUnit = 64f;
        private const float AnimationFrameRate = 12f;

        private readonly struct AnimationSpec
        {
            public TinySwordsAnimationId Id { get; }
            public string StateName { get; }
            public string RelativePath { get; }
            public bool Loop { get; }

            public AnimationSpec(TinySwordsAnimationId id, string stateName, string relativePath, bool loop)
            {
                Id = id;
                StateName = stateName;
                RelativePath = relativePath;
                Loop = loop;
            }
        }

        private readonly struct UnitSpec
        {
            public TinySwordsFaction Faction { get; }
            public TinySwordsUnitKind Kind { get; }
            public AnimationSpec[] Animations { get; }

            public UnitSpec(TinySwordsFaction faction, TinySwordsUnitKind kind, params AnimationSpec[] animations)
            {
                Faction = faction;
                Kind = kind;
                Animations = animations;
            }
        }

        [MenuItem("Tools/Crownfall/Tiny Swords/Install or Repair")]
        public static void InstallOrRepairMenu()
        {
            TinySwordsInstallResult result = Install();
            EditorUtility.DisplayDialog(
                result.Succeeded ? "Tiny Swords installed" : "Tiny Swords installation failed",
                result.Report,
                "OK");
        }

        [MenuItem("Tools/Crownfall/Tiny Swords/Validate Installation")]
        public static void ValidateInstallationMenu()
        {
            TinySwordsValidationReport report = ValidateInstallation();
            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog(
                report.IsValid ? "Tiny Swords validation" : "Tiny Swords validation failed",
                report.ToString(),
                "OK");
        }

        [MenuItem("Tools/Crownfall/Tiny Swords/Remove Generated Assets")]
        public static void RemoveGeneratedAssetsMenu()
        {
            bool removed = RemoveGeneratedAssets();
            EditorUtility.DisplayDialog(
                "Tiny Swords generated assets",
                removed ? "Removed Assets/Crownfall/Generated/." : "No generated assets were present.",
                "OK");
        }

        [MenuItem("Tools/Crownfall/Tiny Swords/Open Installation Instructions")]
        public static void OpenInstallationInstructions()
        {
            Object instructions = AssetDatabase.LoadMainAssetAtPath(TinySwordsPaths.InstructionsPath);
            if (instructions == null)
            {
                EditorUtility.DisplayDialog(
                    "Tiny Swords instructions",
                    $"Installation instructions were not found at '{TinySwordsPaths.InstructionsPath}'.",
                    "OK");
                return;
            }

            Selection.activeObject = instructions;
            EditorGUIUtility.PingObject(instructions);
            AssetDatabase.OpenAsset(instructions);
        }

        public static TinySwordsInstallResult Install()
        {
            try
            {
                TinySwordsValidationReport sourceReport = ValidateSources();
                if (!sourceReport.IsValid)
                {
                    Debug.LogError(sourceReport.ToString());
                    return new TinySwordsInstallResult(false, sourceReport.ToString());
                }

                int configuredCount = ConfigureSourceTextures();
                RemoveGeneratedAssets();
                EnsureGeneratedFolders();

                var generatedPaths = new List<string>();
                TinySwordsUnitEntry[] units = GenerateUnits(generatedPaths);
                TinySwordsParticleEntry[] particles = GenerateParticles(generatedPaths);
                TinySwordsAmbientEntry[] ambient = GenerateAmbient(generatedPaths);
                TinySwordsSpriteEntry[] sprites = GenerateSpriteEntries();
                TinySwordsCatalog catalog = GenerateCatalog(units, sprites, particles, ambient, generatedPaths);
                GenerateShowcase(catalog, generatedPaths);
                GenerateManifest(configuredCount, generatedPaths);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                TinySwordsValidationReport installationReport = ValidateInstallation();
                string report =
                    $"Configured {configuredCount} source PNGs. Generated {generatedPaths.Count} assets.\n" +
                    $"Catalog: {TinySwordsPaths.CatalogPath}\nShowcase: {TinySwordsPaths.ShowcaseScenePath}\n" +
                    installationReport;
                if (installationReport.IsValid)
                {
                    Debug.Log(report);
                }
                else
                {
                    Debug.LogError(report);
                }

                return new TinySwordsInstallResult(installationReport.IsValid, report);
            }
            catch (Exception exception)
            {
                string report = "Tiny Swords installation failed: " + exception;
                Debug.LogError(report);
                return new TinySwordsInstallResult(false, report);
            }
        }

        public static TinySwordsValidationReport ValidateSources()
        {
            return TinySwordsSourceValidator.Validate(Directory.Exists, File.Exists);
        }

        public static TinySwordsValidationReport ValidateInstallation()
        {
            TinySwordsValidationReport report = ValidateSources();
            if (!report.IsValid)
            {
                return report;
            }

            TinySwordsInstallationManifest manifest =
                AssetDatabase.LoadAssetAtPath<TinySwordsInstallationManifest>(TinySwordsPaths.ManifestPath);
            TinySwordsCatalog catalog = AssetDatabase.LoadAssetAtPath<TinySwordsCatalog>(TinySwordsPaths.CatalogPath);
            SceneAsset showcase = AssetDatabase.LoadAssetAtPath<SceneAsset>(TinySwordsPaths.ShowcaseScenePath);
            if (manifest == null)
            {
                report.AddError($"Generated manifest is missing: '{TinySwordsPaths.ManifestPath}'. Run Install or Repair.");
            }
            if (catalog == null)
            {
                report.AddError($"Generated catalog is missing: '{TinySwordsPaths.CatalogPath}'. Run Install or Repair.");
            }
            if (showcase == null)
            {
                report.AddError($"Generated showcase is missing: '{TinySwordsPaths.ShowcaseScenePath}'. Run Install or Repair.");
            }
            else
            {
                ValidateShowcase(report);
            }

            if (manifest != null)
            {
                if (manifest.InstallerVersion != InstallerVersion)
                {
                    report.AddError(
                        $"Generated output version '{manifest.InstallerVersion}' is stale; expected '{InstallerVersion}'.");
                }

                if (manifest.ConfiguredSourceCount < 410)
                {
                    report.AddError($"Only {manifest.ConfiguredSourceCount} PNGs were configured; expected at least 410.");
                }

                foreach (string path in manifest.GeneratedAssetPaths)
                {
                    if (!TinySwordsPaths.IsGeneratedPath(path))
                    {
                        report.AddError($"Manifest contains an unsafe output path: '{path}'.");
                    }
                    else if (AssetDatabase.LoadMainAssetAtPath(path) == null)
                    {
                        report.AddError($"Generated output is incomplete; missing '{path}'.");
                    }
                }
            }

            ValidateCatalog(catalog, report);
            return report;
        }

        public static bool RemoveGeneratedAssets()
        {
            if (!AssetDatabase.IsValidFolder(TinySwordsPaths.GeneratedRoot))
            {
                return false;
            }

            if (!TinySwordsPaths.IsGeneratedPath(TinySwordsPaths.GeneratedRoot))
            {
                throw new InvalidOperationException("Refusing to remove a path outside the generated directory.");
            }

            bool removed = AssetDatabase.DeleteAsset(TinySwordsPaths.GeneratedRoot);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return removed;
        }

        private static int ConfigureSourceTextures()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TinySwordsPaths.SourceRoot });
            string[] paths = guids.Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();

            foreach (string assetPath in paths)
            {
                ConfigureTexture(assetPath);
            }

            return paths.Length;
        }

        private static void ConfigureTexture(string assetPath)
        {
            if (!assetPath.StartsWith(TinySwordsPaths.SourceRoot + "/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"Refusing to configure a texture outside the source root: '{assetPath}'.");
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"TextureImporter is unavailable for '{assetPath}'.");
            }

            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            string relativePath = assetPath.Substring(TinySwordsPaths.SourceRoot.Length + 1);
            TinySwordsAssetProfile profile = TinySwordsAssetProfiles.Classify(relativePath, width, height);

            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
            importer.maxTextureSize = 8192;
            importer.npotScale = TextureImporterNPOTScale.None;

            if (profile.IsSheet)
            {
                IReadOnlyList<TinySwordsFrameRect> frames = TinySwordsAssetProfiles.CalculateFrames(
                    width,
                    height,
                    profile.FrameWidth,
                    profile.FrameHeight,
                    Path.GetFileNameWithoutExtension(assetPath));
                importer.spriteImportMode = SpriteImportMode.Multiple;
                SpriteRect[] spriteRects = frames.Select(frame => new SpriteRect
                {
                    name = frame.Name,
                    rect = new Rect(frame.X, frame.Y, frame.Width, frame.Height),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = DeterministicSpriteId(assetPath, frame.Name)
                }).ToArray();

                var factories = new SpriteDataProviderFactories();
                factories.Init();
                ISpriteEditorDataProvider dataProvider = factories.GetSpriteEditorDataProviderFromObject(importer);
                if (dataProvider == null)
                {
                    throw new InvalidOperationException($"Sprite data provider is unavailable for '{assetPath}'.");
                }
                dataProvider.InitSpriteEditorDataProvider();
                dataProvider.SetSpriteRects(spriteRects);
                ISpriteNameFileIdDataProvider names = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
                names?.SetNameFileIdPairs(spriteRects.Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID)));
                dataProvider.Apply();
            }
            else
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePivot = new Vector2(0.5f, 0.5f);
            }

            importer.SaveAndReimport();
        }

        private static GUID DeterministicSpriteId(string assetPath, string spriteName)
        {
            using MD5 md5 = MD5.Create();
            byte[] bytes = md5.ComputeHash(Encoding.UTF8.GetBytes(assetPath + "|" + spriteName));
            string hex = BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
            return new GUID(hex);
        }

        private static TinySwordsUnitEntry[] GenerateUnits(List<string> generatedPaths)
        {
            var specs = new List<UnitSpec>
            {
                new UnitSpec(
                    TinySwordsFaction.Blue,
                    TinySwordsUnitKind.Warrior,
                    new AnimationSpec(TinySwordsAnimationId.Idle, "Idle", "Units/Blue Units/Warrior/Warrior_Idle.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Run, "Run", "Units/Blue Units/Warrior/Warrior_Run.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Attack1, "Attack1", "Units/Blue Units/Warrior/Warrior_Attack1.png", false),
                    new AnimationSpec(TinySwordsAnimationId.Attack2, "Attack2", "Units/Blue Units/Warrior/Warrior_Attack2.png", false),
                    new AnimationSpec(TinySwordsAnimationId.Guard, "Guard", "Units/Blue Units/Warrior/Warrior_Guard.png", true)),
                new UnitSpec(
                    TinySwordsFaction.Blue,
                    TinySwordsUnitKind.Archer,
                    new AnimationSpec(TinySwordsAnimationId.Idle, "Idle", "Units/Blue Units/Archer/Archer_Idle.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Run, "Run", "Units/Blue Units/Archer/Archer_Run.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Shoot, "Shoot", "Units/Blue Units/Archer/Archer_Shoot.png", false)),
                new UnitSpec(
                    TinySwordsFaction.Blue,
                    TinySwordsUnitKind.Lancer,
                    new AnimationSpec(TinySwordsAnimationId.Idle, "Idle", "Units/Blue Units/Lancer/Lancer_Idle.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Run, "Run", "Units/Blue Units/Lancer/Lancer_Run.png", true),
                    new AnimationSpec(TinySwordsAnimationId.DirectionalAttack, "DirectionalAttack", "Units/Blue Units/Lancer/Lancer_Right_Attack.png", false))
            };

            foreach (TinySwordsFaction faction in new[]
                     {
                         TinySwordsFaction.Red,
                         TinySwordsFaction.Purple,
                         TinySwordsFaction.Black
                     })
            {
                string factionFolder = faction + " Units";
                specs.Add(new UnitSpec(
                    faction,
                    TinySwordsUnitKind.Warrior,
                    new AnimationSpec(TinySwordsAnimationId.Idle, "Idle", $"Units/{factionFolder}/Warrior/Warrior_Idle.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Run, "Run", $"Units/{factionFolder}/Warrior/Warrior_Run.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Attack1, "Attack1", $"Units/{factionFolder}/Warrior/Warrior_Attack1.png", false),
                    new AnimationSpec(TinySwordsAnimationId.Guard, "Guard", $"Units/{factionFolder}/Warrior/Warrior_Guard.png", true)));
                specs.Add(new UnitSpec(
                    faction,
                    TinySwordsUnitKind.Archer,
                    new AnimationSpec(TinySwordsAnimationId.Idle, "Idle", $"Units/{factionFolder}/Archer/Archer_Idle.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Run, "Run", $"Units/{factionFolder}/Archer/Archer_Run.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Shoot, "Shoot", $"Units/{factionFolder}/Archer/Archer_Shoot.png", false)));
                specs.Add(new UnitSpec(
                    faction,
                    TinySwordsUnitKind.Lancer,
                    new AnimationSpec(TinySwordsAnimationId.Idle, "Idle", $"Units/{factionFolder}/Lancer/Lancer_Idle.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Run, "Run", $"Units/{factionFolder}/Lancer/Lancer_Run.png", true),
                    new AnimationSpec(TinySwordsAnimationId.DirectionalAttack, "DirectionalAttack", $"Units/{factionFolder}/Lancer/Lancer_Right_Attack.png", false)));
                specs.Add(new UnitSpec(
                    faction,
                    TinySwordsUnitKind.Monk,
                    new AnimationSpec(TinySwordsAnimationId.Idle, "Idle", $"Units/{factionFolder}/Monk/Idle.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Run, "Run", $"Units/{factionFolder}/Monk/Run.png", true),
                    new AnimationSpec(TinySwordsAnimationId.Heal, "Heal", $"Units/{factionFolder}/Monk/Heal.png", false)));
            }

            var entries = new List<TinySwordsUnitEntry>();
            foreach (UnitSpec spec in specs)
            {
                string prefix = spec.Faction + "_" + spec.Kind;
                var clips = new List<TinySwordsAnimationEntry>();
                var states = new List<KeyValuePair<string, AnimationClip>>();
                Sprite initialSprite = null;
                foreach (AnimationSpec animation in spec.Animations)
                {
                    string sourcePath = TinySwordsPaths.SourceAssetPath(animation.RelativePath);
                    Sprite[] sourceSprites = LoadSprites(sourcePath);
                    initialSprite ??= sourceSprites.FirstOrDefault();
                    string clipPath = TinySwordsPaths.GeneratedAssetPath(
                        $"Animations/{prefix}_{animation.StateName}.anim");
                    AnimationClip clip = CreateAnimationClip(clipPath, sourceSprites, animation.Loop);
                    generatedPaths.Add(clipPath);
                    clips.Add(new TinySwordsAnimationEntry(animation.Id, clip));
                    states.Add(new KeyValuePair<string, AnimationClip>(animation.StateName, clip));
                }

                string controllerPath = TinySwordsPaths.GeneratedAssetPath($"Animators/{prefix}.controller");
                AnimatorController controller = CreateController(controllerPath, states);
                generatedPaths.Add(controllerPath);

                string prefabPath = TinySwordsPaths.GeneratedAssetPath($"Prefabs/{prefix}.prefab");
                GameObject prefab = CreateVisualPrefab(prefabPath, prefix, initialSprite, controller);
                generatedPaths.Add(prefabPath);
                entries.Add(new TinySwordsUnitEntry(spec.Faction, spec.Kind, prefab, clips.ToArray()));
            }

            return entries.ToArray();
        }

        private static TinySwordsParticleEntry[] GenerateParticles(List<string> generatedPaths)
        {
            return new[]
            {
                GenerateParticle(TinySwordsParticleId.Fire, "Fire", "Particle FX/Fire_01.png", generatedPaths),
                GenerateParticle(TinySwordsParticleId.Dust, "Dust", "Particle FX/Dust_01.png", generatedPaths),
                GenerateParticle(TinySwordsParticleId.Explosion, "Explosion", "Particle FX/Explosion_01.png", generatedPaths),
                GenerateParticle(TinySwordsParticleId.WaterSplash, "WaterSplash", "Particle FX/Water Splash.png", generatedPaths)
            };
        }

        private static TinySwordsAmbientEntry[] GenerateAmbient(List<string> generatedPaths)
        {
            Sprite[] idleSprites = LoadSprites(TinySwordsPaths.SourceAssetPath("Terrain/Resources/Meat/Sheep/Sheep_Idle.png"));
            Sprite[] grassSprites = LoadSprites(TinySwordsPaths.SourceAssetPath("Terrain/Resources/Meat/Sheep/Sheep_Grass.png"));
            string idlePath = TinySwordsPaths.GeneratedAssetPath("Animations/Ambient_Sheep_Idle.anim");
            string grassPath = TinySwordsPaths.GeneratedAssetPath("Animations/Ambient_Sheep_Grass.anim");
            AnimationClip idle = CreateAnimationClip(idlePath, idleSprites, true);
            AnimationClip grass = CreateAnimationClip(grassPath, grassSprites, true);
            generatedPaths.Add(idlePath);
            generatedPaths.Add(grassPath);
            string controllerPath = TinySwordsPaths.GeneratedAssetPath("Animators/Ambient_Sheep.controller");
            AnimatorController controller = CreateController(controllerPath, new[]
            {
                new KeyValuePair<string, AnimationClip>("Idle", idle),
                new KeyValuePair<string, AnimationClip>("Grass", grass)
            });
            generatedPaths.Add(controllerPath);
            string prefabPath = TinySwordsPaths.GeneratedAssetPath("Prefabs/Ambient_Sheep.prefab");
            GameObject prefab = CreateVisualPrefab(prefabPath, "Ambient_Sheep", idleSprites[0], controller);
            generatedPaths.Add(prefabPath);
            return new[] { new TinySwordsAmbientEntry(TinySwordsAmbientId.Sheep, prefab) };
        }

        private static TinySwordsParticleEntry GenerateParticle(
            TinySwordsParticleId id,
            string name,
            string sourceRelativePath,
            List<string> generatedPaths)
        {
            Sprite[] sprites = LoadSprites(TinySwordsPaths.SourceAssetPath(sourceRelativePath));
            string clipPath = TinySwordsPaths.GeneratedAssetPath($"Animations/Particle_{name}.anim");
            AnimationClip clip = CreateAnimationClip(clipPath, sprites, true);
            generatedPaths.Add(clipPath);
            string controllerPath = TinySwordsPaths.GeneratedAssetPath($"Animators/Particle_{name}.controller");
            AnimatorController controller = CreateController(
                controllerPath,
                new[] { new KeyValuePair<string, AnimationClip>(name, clip) });
            generatedPaths.Add(controllerPath);
            string prefabPath = TinySwordsPaths.GeneratedAssetPath($"Prefabs/Particle_{name}.prefab");
            GameObject prefab = CreateVisualPrefab(prefabPath, $"Particle_{name}", sprites[0], controller);
            generatedPaths.Add(prefabPath);
            return new TinySwordsParticleEntry(id, prefab, clip);
        }

        private static TinySwordsSpriteEntry[] GenerateSpriteEntries()
        {
            return new[]
            {
                SpriteEntry(TinySwordsSpriteId.TerrainGrass, "Terrain/Tileset/Tilemap_color1.png", 10),
                SpriteEntry(TinySwordsSpriteId.DecorationRock, "Terrain/Decorations/Rocks/Rock1.png"),
                SpriteEntry(TinySwordsSpriteId.ResourceGold, "Terrain/Resources/Gold/Gold Resource/Gold_Resource.png"),
                SpriteEntry(TinySwordsSpriteId.ResourceTool, "Terrain/Resources/Tools/Tool_01.png"),
                SpriteEntry(TinySwordsSpriteId.BuildingBlueCastle, "Buildings/Blue Buildings/Castle.png"),
                SpriteEntry(TinySwordsSpriteId.UiBlueButton, "UI Elements/UI Elements/Buttons/BigBlueButton_Regular.png"),
                SpriteEntry(TinySwordsSpriteId.UiIcon, "UI Elements/UI Elements/Icons/Icon_01.png"),
                SpriteEntry(TinySwordsSpriteId.UiBar, "UI Elements/UI Elements/Bars/BigBar_Base.png"),
                SpriteEntry(TinySwordsSpriteId.TerrainMeadow, "Terrain/Tileset/Tilemap_color2.png", 10),
                SpriteEntry(TinySwordsSpriteId.TerrainRiver, "Terrain/Tileset/Tilemap_color3.png", 10),
                SpriteEntry(TinySwordsSpriteId.TerrainKeep, "Terrain/Tileset/Tilemap_color5.png", 10),
                SpriteEntry(TinySwordsSpriteId.Water, "Terrain/Tileset/Water Background color.png"),
                SpriteEntry(TinySwordsSpriteId.Shadow, "Terrain/Tileset/Shadow.png", 4),
                SpriteEntry(TinySwordsSpriteId.DecorationBush, "Terrain/Decorations/Bushes/Bushe1.png"),
                SpriteEntry(TinySwordsSpriteId.DecorationTree, "Terrain/Resources/Wood/Trees/Tree1.png"),
                SpriteEntry(TinySwordsSpriteId.ResourceWood, "Terrain/Resources/Wood/Wood Resource/Wood Resource.png"),
                SpriteEntry(TinySwordsSpriteId.BuildingRedBarracks, "Buildings/Red Buildings/Barracks.png"),
                SpriteEntry(TinySwordsSpriteId.BuildingPurpleBarracks, "Buildings/Purple Buildings/Barracks.png"),
                SpriteEntry(TinySwordsSpriteId.BuildingBlackBarracks, "Buildings/Black Buildings/Barracks.png"),
                SpriteEntry(TinySwordsSpriteId.ArrowBlue, "Units/Blue Units/Archer/Arrow.png"),
                SpriteEntry(TinySwordsSpriteId.ArrowRed, "Units/Red Units/Archer/Arrow.png"),
                SpriteEntry(TinySwordsSpriteId.ArrowPurple, "Units/Purple Units/Archer/Arrow.png"),
                SpriteEntry(TinySwordsSpriteId.ArrowBlack, "Units/Black Units/Archer/Arrow.png"),
                SpriteEntry(TinySwordsSpriteId.UiRedButton, "UI Elements/UI Elements/Buttons/BigRedButton_Regular.png"),
                SpriteEntry(TinySwordsSpriteId.UiSmallBlueButton, "UI Elements/UI Elements/Buttons/SmallBlueRoundButton_Regular.png"),
                SpriteEntry(TinySwordsSpriteId.UiSmallRedButton, "UI Elements/UI Elements/Buttons/SmallRedRoundButton_Regular.png"),
                SpriteEntry(TinySwordsSpriteId.UiPaper, "UI Elements/UI Elements/Papers/RegularPaper.png"),
                SpriteEntry(TinySwordsSpriteId.UiAvatar, "UI Elements/UI Elements/Human Avatars/Avatars_01.png")
            };
        }

        private static TinySwordsSpriteEntry SpriteEntry(TinySwordsSpriteId id, string relativePath, int spriteIndex = 0)
        {
            Sprite sprite = LoadSprites(TinySwordsPaths.SourceAssetPath(relativePath)).ElementAtOrDefault(spriteIndex);
            if (sprite == null)
            {
                throw new InvalidOperationException($"No sprite was imported for '{relativePath}'.");
            }
            return new TinySwordsSpriteEntry(id, sprite);
        }

        private static TinySwordsCatalog GenerateCatalog(
            TinySwordsUnitEntry[] units,
            TinySwordsSpriteEntry[] sprites,
            TinySwordsParticleEntry[] particles,
            TinySwordsAmbientEntry[] ambient,
            List<string> generatedPaths)
        {
            var catalog = ScriptableObject.CreateInstance<TinySwordsCatalog>();
            catalog.Configure(InstallerVersion, units, sprites, particles, ambient);
            AssertGeneratedPath(TinySwordsPaths.CatalogPath);
            AssetDatabase.CreateAsset(catalog, TinySwordsPaths.CatalogPath);
            generatedPaths.Add(TinySwordsPaths.CatalogPath);
            return catalog;
        }

        private static void GenerateManifest(int configuredCount, List<string> generatedPaths)
        {
            var manifest = ScriptableObject.CreateInstance<TinySwordsInstallationManifest>();
            string[] paths = generatedPaths.OrderBy(path => path, StringComparer.Ordinal).ToArray();
            manifest.Configure(InstallerVersion, paths, configuredCount);
            AssertGeneratedPath(TinySwordsPaths.ManifestPath);
            AssetDatabase.CreateAsset(manifest, TinySwordsPaths.ManifestPath);
        }

        private static AnimationClip CreateAnimationClip(string path, Sprite[] sprites, bool loop)
        {
            AssertGeneratedPath(path);
            if (sprites.Length == 0)
            {
                throw new InvalidOperationException($"Cannot create animation '{path}' without sprites.");
            }

            var clip = new AnimationClip { frameRate = AnimationFrameRate };
            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = string.Empty,
                propertyName = "m_Sprite"
            };
            ObjectReferenceKeyframe[] frames = sprites.Select((sprite, index) => new ObjectReferenceKeyframe
            {
                time = index / AnimationFrameRate,
                value = sprite
            }).ToArray();
            AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        private static AnimatorController CreateController(
            string path,
            IEnumerable<KeyValuePair<string, AnimationClip>> states)
        {
            AssertGeneratedPath(path);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            bool first = true;
            foreach (KeyValuePair<string, AnimationClip> pair in states)
            {
                AnimatorState state = stateMachine.AddState(pair.Key);
                state.motion = pair.Value;
                if (first)
                {
                    stateMachine.defaultState = state;
                    first = false;
                }
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static GameObject CreateVisualPrefab(
            string path,
            string name,
            Sprite sprite,
            RuntimeAnimatorController controller)
        {
            AssertGeneratedPath(path);
            var root = new GameObject(name);
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            root.AddComponent<Animator>().runtimeAnimatorController = controller;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Sprite[] LoadSprites(string assetPath)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.name, StringComparer.Ordinal)
                .ToArray();
            if (sprites.Length == 0)
            {
                throw new InvalidOperationException($"No sprites found at '{assetPath}'.");
            }
            return sprites;
        }

        private static void EnsureGeneratedFolders()
        {
            EnsureFolder(TinySwordsPaths.GeneratedRoot);
            foreach (string child in new[] { "Animations", "Animators", "Resources", "Prefabs", "Scenes" })
            {
                EnsureFolder(TinySwordsPaths.GeneratedAssetPath(child));
            }
        }

        private static void EnsureFolder(string path)
        {
            AssertGeneratedPath(path);
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = path.Substring(0, path.LastIndexOf('/'));
            string leaf = path.Substring(path.LastIndexOf('/') + 1);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                if (parent == "Assets/Crownfall")
                {
                    throw new InvalidOperationException("Versioned folder 'Assets/Crownfall' is missing.");
                }
                EnsureFolder(parent);
            }
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static void AssertGeneratedPath(string path)
        {
            if (!TinySwordsPaths.IsGeneratedPath(path))
            {
                throw new InvalidOperationException($"Refusing to write outside '{TinySwordsPaths.GeneratedRoot}': '{path}'.");
            }
        }

        private static void ValidateCatalog(TinySwordsCatalog catalog, TinySwordsValidationReport report)
        {
            if (catalog == null)
            {
                return;
            }

            if (!catalog.TryGetUnit(TinySwordsFaction.Blue, TinySwordsUnitKind.Warrior, out TinySwordsUnitEntry warrior))
            {
                report.AddError("Catalog lacks the Blue Warrior showcase definition.");
            }
            else
            {
                foreach (TinySwordsAnimationId id in new[]
                         {
                             TinySwordsAnimationId.Idle,
                             TinySwordsAnimationId.Run,
                             TinySwordsAnimationId.Attack1,
                             TinySwordsAnimationId.Attack2,
                             TinySwordsAnimationId.Guard
                         })
                {
                    if (!warrior.TryGetAnimation(id, out _))
                    {
                        report.AddError($"Blue Warrior catalog entry lacks {id}.");
                    }
                }
            }

            foreach ((TinySwordsFaction faction, TinySwordsUnitKind kind) in
                     from faction in new[]
                     {
                         TinySwordsFaction.Red,
                         TinySwordsFaction.Purple,
                         TinySwordsFaction.Black
                     }
                     from kind in new[]
                     {
                         TinySwordsUnitKind.Warrior,
                         TinySwordsUnitKind.Archer,
                         TinySwordsUnitKind.Lancer,
                         TinySwordsUnitKind.Monk
                     }
                     select (faction, kind))
            {
                if (!catalog.TryGetUnit(faction, kind, out _))
                {
                    report.AddError($"Catalog lacks {faction} {kind}.");
                }
            }

            foreach (TinySwordsSpriteId id in Enum.GetValues(typeof(TinySwordsSpriteId)))
            {
                if (!catalog.TryGetSprite(id, out _))
                {
                    report.AddError($"Catalog lacks sprite {id}.");
                }
            }

            foreach (TinySwordsParticleId id in Enum.GetValues(typeof(TinySwordsParticleId)))
            {
                if (!catalog.TryGetParticle(id, out _))
                {
                    report.AddError($"Catalog lacks particle {id}.");
                }
            }
        }

        private static void ValidateShowcase(TinySwordsValidationReport report)
        {
            Scene scene = SceneManager.GetSceneByPath(TinySwordsPaths.ShowcaseScenePath);
            bool openedForValidation = !scene.IsValid() || !scene.isLoaded;
            if (openedForValidation)
            {
                scene = EditorSceneManager.OpenScene(TinySwordsPaths.ShowcaseScenePath, OpenSceneMode.Additive);
            }

            try
            {
                GameObject[] objects = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                    .Select(transform => transform.gameObject)
                    .ToArray();
                string[] requiredNames =
                {
                    "Blue Warrior Idle",
                    "Blue Warrior Run",
                    "Blue Warrior Attack1",
                    "Blue Warrior Attack2",
                    "Blue Warrior Guard",
                    "Red Warrior",
                    "Blue Archer",
                    "Blue Lancer",
                    "Blue Castle",
                    "Rock",
                    "Gold Resource",
                    "Tool Resource",
                    "Fire Particle",
                    "Tiny Swords UI",
                    "Showcase Camera"
                };
                foreach (string requiredName in requiredNames)
                {
                    if (!objects.Any(gameObject => gameObject.name == requiredName))
                    {
                        report.AddError($"Showcase is incomplete; missing object '{requiredName}'.");
                    }
                }

                int terrainCount = objects.Count(
                    gameObject => gameObject.name.StartsWith("Terrain_", StringComparison.Ordinal));
                if (terrainCount < 100)
                {
                    report.AddError($"Showcase terrain area is incomplete; found only {terrainCount} tiles.");
                }

                ShowcaseCameraSettings cameraSettings = objects
                    .Select(gameObject => gameObject.GetComponent<ShowcaseCameraSettings>())
                    .FirstOrDefault(value => value != null);
                Camera camera = cameraSettings == null ? null : cameraSettings.GetComponent<Camera>();
                cameraSettings?.Apply();
                if (camera == null || !camera.orthographic ||
                    Math.Abs(camera.aspect - ShowcaseCameraSettings.PresentationAspect) > 0.01f)
                {
                    report.AddError("Showcase camera is not an orthographic 16:9 camera.");
                }

                int uiCount = objects.Count(gameObject => gameObject.GetComponent<Image>() != null);
                if (uiCount < 3)
                {
                    report.AddError($"Showcase UI is incomplete; found only {uiCount} image elements.");
                }
            }
            finally
            {
                if (openedForValidation && scene.IsValid() && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static void GenerateShowcase(TinySwordsCatalog catalog, List<string> generatedPaths)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "TinySwordsShowcase";

            Sprite terrain = GetSprite(catalog, TinySwordsSpriteId.TerrainGrass);
            for (int y = -4; y <= 3; y++)
            {
                for (int x = -9; x <= 8; x++)
                {
                    CreateSpriteObject($"Terrain_{x}_{y}", terrain, new Vector3(x, y, 2f), -20);
                }
            }

            CreateSpriteObject("Blue Castle", GetSprite(catalog, TinySwordsSpriteId.BuildingBlueCastle), new Vector3(6f, 1.2f, 0f), -2);
            CreateSpriteObject("Rock", GetSprite(catalog, TinySwordsSpriteId.DecorationRock), new Vector3(-7f, -2.5f, 0f), 0);
            CreateSpriteObject("Gold Resource", GetSprite(catalog, TinySwordsSpriteId.ResourceGold), new Vector3(6f, -2.5f, 0f), 0);
            CreateSpriteObject("Tool Resource", GetSprite(catalog, TinySwordsSpriteId.ResourceTool), new Vector3(7.4f, -2.5f, 0f), 0);

            TinySwordsUnitEntry warrior = GetUnit(catalog, TinySwordsFaction.Blue, TinySwordsUnitKind.Warrior);
            string[] warriorStates = { "Idle", "Run", "Attack1", "Attack2", "Guard" };
            for (int index = 0; index < warriorStates.Length; index++)
            {
                GameObject unit = InstantiateShowcasePrefab(
                    warrior.Prefab,
                    "Blue Warrior " + warriorStates[index],
                    new Vector3(-5f + (index * 2.1f), 0f, 0f));
                ShowcaseAnimationSelector selector = unit.AddComponent<ShowcaseAnimationSelector>();
                selector.Configure(
                    unit.GetComponent<Animator>(),
                    index == 0 ? warriorStates : new[] { warriorStates[index] },
                    0);
                CreateLabel(warriorStates[index], unit.transform.position + new Vector3(0f, -1.25f, 0f));
            }

            CreateUnit(catalog, TinySwordsFaction.Red, TinySwordsUnitKind.Warrior, "Red Warrior", new Vector3(-4f, 2.4f, 0f), "Idle");
            CreateUnit(catalog, TinySwordsFaction.Blue, TinySwordsUnitKind.Archer, "Blue Archer", new Vector3(-0.5f, 2.4f, 0f), "Shoot");
            CreateUnit(catalog, TinySwordsFaction.Blue, TinySwordsUnitKind.Lancer, "Blue Lancer", new Vector3(3.5f, 2.4f, 0f), "DirectionalAttack");

            TinySwordsParticleEntry particle = catalog.Particles[0];
            GameObject fire = InstantiateShowcasePrefab(particle.Prefab, "Fire Particle", new Vector3(-7f, 2.5f, 0f));
            fire.transform.localScale = Vector3.one * 1.5f;

            CreateCamera();
            CreateShowcaseUi(catalog);
            CreateLabel("Press 1–5 to change the first Blue Warrior", new Vector3(0f, -3.55f, 0f), 48, Color.white);

            AssertGeneratedPath(TinySwordsPaths.ShowcaseScenePath);
            EditorSceneManager.SaveScene(scene, TinySwordsPaths.ShowcaseScenePath);
            generatedPaths.Add(TinySwordsPaths.ShowcaseScenePath);
        }

        private static void CreateUnit(
            TinySwordsCatalog catalog,
            TinySwordsFaction faction,
            TinySwordsUnitKind kind,
            string name,
            Vector3 position,
            string state)
        {
            TinySwordsUnitEntry entry = GetUnit(catalog, faction, kind);
            GameObject unit = InstantiateShowcasePrefab(entry.Prefab, name, position);
            ShowcaseAnimationSelector selector = unit.AddComponent<ShowcaseAnimationSelector>();
            selector.Configure(unit.GetComponent<Animator>(), new[] { state }, 0);
            CreateLabel(name, position + new Vector3(0f, -1.25f, 0f));
        }

        private static GameObject InstantiateShowcasePrefab(GameObject prefab, string name, Vector3 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.position = position;
            SpriteRenderer renderer = instance.GetComponent<SpriteRenderer>();
            renderer.sortingOrder = 5;
            return instance;
        }

        private static GameObject CreateSpriteObject(string name, Sprite sprite, Vector3 position, int order)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.position = position;
            SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return gameObject;
        }

        private static void CreateCamera()
        {
            var cameraObject = new GameObject("Showcase Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.0625f;
            camera.aspect = 16f / 9f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.12f, 0.16f);
            cameraObject.AddComponent<ShowcaseCameraSettings>().Apply();
        }

        private static void CreateShowcaseUi(TinySwordsCatalog catalog)
        {
            var canvasObject = new GameObject("Tiny Swords UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            CreateUiImage(canvasObject.transform, "Blue Button", GetSprite(catalog, TinySwordsSpriteId.UiBlueButton), new Vector2(-180f, -90f), new Vector2(160f, 160f));
            CreateUiImage(canvasObject.transform, "Icon", GetSprite(catalog, TinySwordsSpriteId.UiIcon), new Vector2(-180f, -90f), new Vector2(64f, 64f));
            CreateUiImage(canvasObject.transform, "Bar", GetSprite(catalog, TinySwordsSpriteId.UiBar), new Vector2(-230f, -220f), new Vector2(320f, 64f));
        }

        private static void CreateUiImage(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = gameObject.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
        }

        private static void CreateLabel(string text, Vector3 position, int fontSize = 32, Color? color = null)
        {
            var gameObject = new GameObject("Label " + text);
            gameObject.transform.position = position;
            TextMesh label = gameObject.AddComponent<TextMesh>();
            label.text = text;
            label.fontSize = fontSize;
            label.characterSize = 0.05f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = color ?? Color.black;
            gameObject.GetComponent<MeshRenderer>().sortingOrder = 20;
        }

        private static TinySwordsUnitEntry GetUnit(TinySwordsCatalog catalog, TinySwordsFaction faction, TinySwordsUnitKind kind)
        {
            if (!catalog.TryGetUnit(faction, kind, out TinySwordsUnitEntry entry))
            {
                throw new InvalidOperationException($"Catalog lacks {faction} {kind}.");
            }
            return entry;
        }

        private static Sprite GetSprite(TinySwordsCatalog catalog, TinySwordsSpriteId id)
        {
            if (!catalog.TryGetSprite(id, out Sprite sprite))
            {
                throw new InvalidOperationException($"Catalog lacks sprite {id}.");
            }
            return sprite;
        }
    }
}
