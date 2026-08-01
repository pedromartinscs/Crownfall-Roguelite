using System;
using System.IO;
using UnityEngine;

namespace Crownfall
{
    [Serializable]
    public sealed class CrownfallSettingsData
    {
        public float masterVolume = 0.85f;
        public float musicVolume = 0.75f;
        public float sfxVolume = 0.9f;
        public float screenShake = 0.8f;
        public bool fullscreen = true;
    }

    [Serializable]
    public sealed class CrownfallSaveData
    {
        public const int CurrentVersion = 3;

        public int version = CurrentVersion;
        public CrownfallSettingsData settings = new CrownfallSettingsData();
        public int runsAttempted;
        public int runsCompleted;
        public int enemiesDefeated;
        public float fastestVictorySeconds;
        public int bestScore;
        public int lastSeed;
        public bool tutorialAcknowledged;

        public static CrownfallSaveData CreateDefault() => new CrownfallSaveData();
    }

    public sealed class CrownfallSaveService
    {
        public const string FileName = "crownfall-save-v2.json";
        private readonly string directory;

        public string SavePath => Path.Combine(directory, FileName);

        public CrownfallSaveService(string directoryPath = null)
        {
            directory = string.IsNullOrWhiteSpace(directoryPath) ? Application.persistentDataPath : directoryPath;
        }

        public CrownfallSaveData Load()
        {
            try
            {
                if (!File.Exists(SavePath))
                {
                    return CrownfallSaveData.CreateDefault();
                }
                CrownfallSaveData data = JsonUtility.FromJson<CrownfallSaveData>(File.ReadAllText(SavePath));
                if (data == null || data.version <= 0 || data.version > CrownfallSaveData.CurrentVersion)
                {
                    return CrownfallSaveData.CreateDefault();
                }
                data.settings ??= new CrownfallSettingsData();
                if (data.version <= 2)
                {
                    data.settings.musicVolume = 0.75f;
                }
                data.settings.masterVolume = Mathf.Clamp01(data.settings.masterVolume);
                data.settings.musicVolume = Mathf.Clamp01(data.settings.musicVolume);
                data.settings.sfxVolume = Mathf.Clamp01(data.settings.sfxVolume);
                data.settings.screenShake = Mathf.Clamp01(data.settings.screenShake);
                data.version = CrownfallSaveData.CurrentVersion;
                return data;
            }
            catch (Exception)
            {
                return CrownfallSaveData.CreateDefault();
            }
        }

        public void Save(CrownfallSaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }
            Directory.CreateDirectory(directory);
            data.version = CrownfallSaveData.CurrentVersion;
            string temporary = SavePath + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
            }
            File.Move(temporary, SavePath);
        }

        public void Reset()
        {
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
            }
        }
    }
}
