using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Crownfall.Editor
{
    public static class CrownfallAudioSetup
    {
        public const string LibraryPath = "Assets/Crownfall/Resources/CrownfallAudioLibrary.asset";
        public const string MenuMusicPath = "Assets/Crownfall/Audio/Imported/Music/music_crownfall_menu.wav";
        public const string GauntletMusicPath = "Assets/Crownfall/Audio/Imported/Music/music_crownfall_gauntlet.wav";
        public const string BossMusicPath = "Assets/Crownfall/Audio/Imported/Music/music_crownfall_boss.wav";

        private static readonly IReadOnlyDictionary<CrownfallSound, string> SoundPaths =
            new Dictionary<CrownfallSound, string>
            {
                [CrownfallSound.PlayerAttack] = "Assets/Crownfall/Audio/Imported/SFX/sfx_sword_swing.wav",
                [CrownfallSound.Impact] = "Assets/Crownfall/Audio/Imported/SFX/sfx_sword_impact.wav",
                [CrownfallSound.Block] = "Assets/Crownfall/Audio/Imported/SFX/sfx_shield_block.wav",
                [CrownfallSound.Dash] = "Assets/Crownfall/Audio/Imported/SFX/sfx_dash.wav",
                [CrownfallSound.ArcherShot] = "Assets/Crownfall/Audio/Imported/SFX/sfx_bow_shot.wav",
                [CrownfallSound.Heal] = "Assets/Crownfall/Audio/Imported/SFX/sfx_heal.wav",
                [CrownfallSound.PlayerDamage] = "Assets/Crownfall/Audio/Imported/SFX/sfx_player_damage.wav",
                [CrownfallSound.EnemyDeath] = "Assets/Crownfall/Audio/Imported/SFX/sfx_enemy_death.wav",
                [CrownfallSound.WaveStart] = "Assets/Crownfall/Audio/Imported/SFX/sfx_wave_start.wav",
                [CrownfallSound.WaveClear] = "Assets/Crownfall/Audio/Imported/SFX/sfx_wave_clear.wav",
                [CrownfallSound.Victory] = "Assets/Crownfall/Audio/Imported/SFX/sfx_victory.wav"
            };

        [MenuItem("Tools/Crownfall/Audio/Configure and Validate", priority = 1600)]
        public static void ConfigureAndValidateMenu()
        {
            try
            {
                ConfigureAndValidateOrThrow();
                EditorUtility.DisplayDialog("Crownfall Audio", "Audio configuration and validation succeeded.", "OK");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("Crownfall Audio", exception.Message, "OK");
            }
        }

        public static void ConfigureAndValidateOrThrow()
        {
            ConfigureMusic(MenuMusicPath);
            ConfigureMusic(GauntletMusicPath);
            ConfigureMusic(BossMusicPath);
            foreach (string path in SoundPaths.Values)
            {
                ConfigureSound(path);
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            CreateOrUpdateLibrary();
            IReadOnlyList<string> errors = Validate();
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Crownfall audio validation failed:\n" + string.Join("\n", errors));
            }
            Debug.Log($"Crownfall audio validation succeeded: 3 music clips and {SoundPaths.Count} imported SFX.");
        }

        public static IReadOnlyList<string> Validate()
        {
            var errors = new List<string>();
            ValidateMusic(MenuMusicPath, errors);
            ValidateMusic(GauntletMusicPath, errors);
            ValidateMusic(BossMusicPath, errors);
            foreach (string path in SoundPaths.Values)
            {
                ValidateSound(path, errors);
            }
            CrownfallAudioLibrary library = AssetDatabase.LoadAssetAtPath<CrownfallAudioLibrary>(LibraryPath);
            if (library == null)
            {
                errors.Add("Missing Crownfall audio library: " + LibraryPath);
            }
            else
            {
                foreach (KeyValuePair<CrownfallSound, string> pair in SoundPaths)
                {
                    if (!library.TryGetSound(pair.Key, out AudioClip clip) || AssetDatabase.GetAssetPath(clip) != pair.Value)
                    {
                        errors.Add($"Audio event {pair.Key} must reference {pair.Value}.");
                    }
                }
                foreach (CrownfallMusic music in Enum.GetValues(typeof(CrownfallMusic)))
                {
                    if (library.GetMusic(music) == null)
                    {
                        errors.Add("Missing music mapping: " + music);
                    }
                }
            }
            return errors;
        }

        public static void ConfigureAndValidateBatch()
        {
            try
            {
                ConfigureAndValidateOrThrow();
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static void ConfigureMusic(string path)
        {
            AudioImporter importer = RequireImporter(path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.loadInBackground = true;
            importer.ambisonic = false;
            importer.SaveAndReimport();
        }

        private static void ConfigureSound(string path)
        {
            AudioImporter importer = RequireImporter(path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.compressionFormat = AudioCompressionFormat.ADPCM;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.loadInBackground = false;
            importer.ambisonic = false;
            importer.SaveAndReimport();
        }

        private static void CreateOrUpdateLibrary()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Crownfall/Resources"))
            {
                AssetDatabase.CreateFolder("Assets/Crownfall", "Resources");
            }
            CrownfallAudioLibrary library = AssetDatabase.LoadAssetAtPath<CrownfallAudioLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<CrownfallAudioLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }
            CrownfallAudioClipEntry[] entries = SoundPaths
                .OrderBy(pair => pair.Key)
                .Select(pair => new CrownfallAudioClipEntry(pair.Key, AssetDatabase.LoadAssetAtPath<AudioClip>(pair.Value)))
                .ToArray();
            library.Configure(
                AssetDatabase.LoadAssetAtPath<AudioClip>(MenuMusicPath),
                AssetDatabase.LoadAssetAtPath<AudioClip>(GauntletMusicPath),
                AssetDatabase.LoadAssetAtPath<AudioClip>(BossMusicPath),
                entries);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        private static AudioImporter RequireImporter(string path)
        {
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                return importer;
            }
            throw new InvalidOperationException("Missing Crownfall audio asset: " + path);
        }

        private static void ValidateMusic(string path, ICollection<string> errors)
        {
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
            {
                errors.Add("Missing Crownfall music asset: " + path);
                return;
            }
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType != AudioClipLoadType.Streaming || settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate ||
                settings.compressionFormat != AudioCompressionFormat.Vorbis || settings.preloadAudioData || importer.forceToMono || !importer.loadInBackground)
            {
                errors.Add("Invalid music importer settings: " + path);
            }
        }

        private static void ValidateSound(string path, ICollection<string> errors)
        {
            if (AssetImporter.GetAtPath(path) is not AudioImporter importer)
            {
                errors.Add("Missing Crownfall SFX asset: " + path);
                return;
            }
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            if (settings.loadType != AudioClipLoadType.DecompressOnLoad || settings.sampleRateSetting != AudioSampleRateSetting.PreserveSampleRate ||
                settings.compressionFormat != AudioCompressionFormat.ADPCM || !settings.preloadAudioData || !importer.forceToMono || importer.loadInBackground)
            {
                errors.Add("Invalid SFX importer settings: " + path);
            }
        }

        public static IDisposable ApplyWebGLMusicSettings()
        {
            return new WebGLMusicSettingsScope(new[] { MenuMusicPath, GauntletMusicPath, BossMusicPath });
        }

        private sealed class WebGLMusicSettingsScope : IDisposable
        {
            private readonly List<(string Path, AudioImporterSampleSettings Settings)> originals =
                new List<(string Path, AudioImporterSampleSettings Settings)>();
            private bool disposed;

            public WebGLMusicSettingsScope(IEnumerable<string> paths)
            {
                foreach (string path in paths)
                {
                    AudioImporter importer = RequireImporter(path);
                    AudioImporterSampleSettings original = importer.defaultSampleSettings;
                    originals.Add((path, original));
                    AudioImporterSampleSettings webSettings = original;
                    webSettings.loadType = AudioClipLoadType.CompressedInMemory;
                    webSettings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                    webSettings.compressionFormat = AudioCompressionFormat.AAC;
                    webSettings.quality = 0.65f;
                    webSettings.preloadAudioData = false;
                    importer.defaultSampleSettings = webSettings;
                    importer.SaveAndReimport();
                }
            }

            public void Dispose()
            {
                if (disposed)
                {
                    return;
                }
                disposed = true;
                foreach ((string path, AudioImporterSampleSettings settings) in originals)
                {
                    AudioImporter importer = RequireImporter(path);
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
            }
        }
    }
}
