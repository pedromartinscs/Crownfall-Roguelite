using System;
using System.IO;
using UnityEngine;

namespace Crownfall
{
    public interface ICrownfallSaveBackend
    {
        string Location { get; }
        bool TryRead(out string json);
        void Write(string json);
        void Reset();
    }

    public sealed class CrownfallFileSaveBackend : ICrownfallSaveBackend
    {
        private readonly string directory;

        public string Location => Path.Combine(directory, CrownfallSaveService.FileName);

        public CrownfallFileSaveBackend(string directoryPath)
        {
            directory = directoryPath;
        }

        public bool TryRead(out string json)
        {
            if (!File.Exists(Location))
            {
                json = null;
                return false;
            }
            json = File.ReadAllText(Location);
            return true;
        }

        public void Write(string json)
        {
            Directory.CreateDirectory(directory);
            string temporary = Location + ".tmp";
            File.WriteAllText(temporary, json);
            if (File.Exists(Location))
            {
                File.Delete(Location);
            }
            File.Move(temporary, Location);
        }

        public void Reset()
        {
            if (File.Exists(Location))
            {
                File.Delete(Location);
            }
        }
    }

    public sealed class CrownfallPlayerPrefsSaveBackend : ICrownfallSaveBackend
    {
        public const string SaveKey = "com.crownfall-portfolio.crownfall.save.v3";

        public string Location => "PlayerPrefs:" + SaveKey;

        public bool TryRead(out string json)
        {
            if (!PlayerPrefs.HasKey(SaveKey))
            {
                json = null;
                return false;
            }
            json = PlayerPrefs.GetString(SaveKey);
            return true;
        }

        public void Write(string json)
        {
            PlayerPrefs.SetString(SaveKey, json);
            PlayerPrefs.Save();
        }

        public void Reset()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
    }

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
        private readonly ICrownfallSaveBackend backend;

        public string SavePath => backend.Location;

        public CrownfallSaveService(string directoryPath = null)
        {
            if (!string.IsNullOrWhiteSpace(directoryPath))
            {
                backend = new CrownfallFileSaveBackend(directoryPath);
                return;
            }
#if UNITY_WEBGL && !UNITY_EDITOR
            backend = new CrownfallPlayerPrefsSaveBackend();
#else
            backend = new CrownfallFileSaveBackend(Application.persistentDataPath);
#endif
        }

        public CrownfallSaveService(ICrownfallSaveBackend saveBackend)
        {
            backend = saveBackend ?? throw new ArgumentNullException(nameof(saveBackend));
        }

        public CrownfallSaveData Load()
        {
            try
            {
                if (!backend.TryRead(out string json))
                {
                    return CrownfallSaveData.CreateDefault();
                }
                return Deserialize(json);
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
            data.version = CrownfallSaveData.CurrentVersion;
            backend.Write(JsonUtility.ToJson(data, true));
        }

        public void Reset() => backend.Reset();

        public static CrownfallSaveData Deserialize(string json)
        {
            CrownfallSaveData data = JsonUtility.FromJson<CrownfallSaveData>(json);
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
    }
}
