using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public sealed class CrownfallAudioService : MonoBehaviour
    {
        private const int SfxPoolSize = 10;
        private readonly Dictionary<CrownfallSound, AudioClip> fallbacks = new Dictionary<CrownfallSound, AudioClip>();
        private readonly List<AudioSource> sfxSources = new List<AudioSource>();
        private CrownfallAudioLibrary library;
        private AudioSource musicA;
        private AudioSource musicB;
        private AudioSource activeMusic;
        private Coroutine musicFade;
        private CrownfallMusic? currentMusic;
        private float masterVolume = 0.85f;
        private float musicVolume = 0.75f;
        private float sfxVolume = 0.9f;

        public CrownfallAudioLibrary Library => library;
        public CrownfallMusic? CurrentMusic => currentMusic;
        public int PlayingMusicSourceCount => (musicA != null && musicA.isPlaying ? 1 : 0) +
                                              (musicB != null && musicB.isPlaying ? 1 : 0);

        public void Initialize(CrownfallSettingsData settings)
        {
            library = Resources.Load<CrownfallAudioLibrary>("CrownfallAudioLibrary");
            musicA = CreateSource("Music A");
            musicB = CreateSource("Music B");
            musicA.loop = true;
            musicB.loop = true;
            for (int index = 0; index < SfxPoolSize; index++)
            {
                sfxSources.Add(CreateSource($"SFX {index + 1}"));
            }
            ApplySettings(settings);
            foreach (CrownfallSound sound in Enum.GetValues(typeof(CrownfallSound)))
            {
                fallbacks[sound] = GenerateFallback(sound);
            }
            if (library == null)
            {
                Debug.LogWarning("CrownfallAudioLibrary is missing. Procedural audio fallbacks remain active.");
            }
        }

        public void ApplySettings(CrownfallSettingsData settings)
        {
            if (settings == null)
            {
                return;
            }
            masterVolume = Mathf.Clamp01(settings.masterVolume);
            musicVolume = Mathf.Clamp01(settings.musicVolume);
            sfxVolume = Mathf.Clamp01(settings.sfxVolume);
            if (activeMusic != null && musicFade == null)
            {
                activeMusic.volume = masterVolume * musicVolume;
            }
        }

        public bool UsesImportedClip(CrownfallSound sound) => library != null && library.TryGetSound(sound, out _);

        public void Play(CrownfallSound sound, float volume = 1f, float pitch = 1f)
        {
            AudioClip clip = null;
            if (library != null)
            {
                library.TryGetSound(sound, out clip);
            }
            if (clip == null)
            {
                fallbacks.TryGetValue(sound, out clip);
            }
            if (clip == null)
            {
                return;
            }
            AudioSource source = FindSfxSource();
            source.pitch = Mathf.Clamp(pitch, 0.65f, 1.5f);
            source.volume = Mathf.Clamp01(volume) * masterVolume * sfxVolume;
            source.clip = clip;
            source.Play();
        }

        public void PlayMusic(CrownfallMusic music)
        {
            AudioClip clip = library?.GetMusic(music);
            if (clip == null)
            {
                Debug.LogWarning($"Crownfall music clip is unavailable: {music}.");
                return;
            }
            if (currentMusic == music && activeMusic != null && activeMusic.isPlaying)
            {
                return;
            }
            if (musicFade != null)
            {
                StopCoroutine(musicFade);
            }
            AudioSource incoming = activeMusic == musicA ? musicB : musicA;
            incoming.clip = clip;
            incoming.loop = true;
            incoming.volume = 0f;
            incoming.Play();
            musicFade = StartCoroutine(Crossfade(activeMusic, incoming, 0.65f));
            activeMusic = incoming;
            currentMusic = music;
        }

        public void HandleApplicationFocus(bool hasFocus)
        {
            if (hasFocus && currentMusic.HasValue && activeMusic != null && !activeMusic.isPlaying)
            {
                activeMusic.Play();
            }
        }

        public void BeginVictory()
        {
            FadeOutMusic(0.55f);
            Play(CrownfallSound.Victory, 1f);
        }

        public void BeginDefeat()
        {
            FadeOutMusic(0.45f);
            Play(CrownfallSound.Defeat, 0.9f);
        }

        private void FadeOutMusic(float duration)
        {
            if (musicFade != null)
            {
                StopCoroutine(musicFade);
            }
            musicFade = StartCoroutine(Crossfade(activeMusic, null, duration));
            activeMusic = null;
            currentMusic = null;
        }

        private IEnumerator Crossfade(AudioSource outgoing, AudioSource incoming, float duration)
        {
            float startOutgoing = outgoing != null ? outgoing.volume : 0f;
            float target = masterVolume * musicVolume;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (outgoing != null) outgoing.volume = Mathf.Lerp(startOutgoing, 0f, t);
                if (incoming != null) incoming.volume = Mathf.Lerp(0f, target, t);
                yield return null;
            }
            if (outgoing != null)
            {
                outgoing.Stop();
                outgoing.clip = null;
            }
            if (incoming != null) incoming.volume = target;
            musicFade = null;
        }

        private AudioSource FindSfxSource()
        {
            foreach (AudioSource candidate in sfxSources)
            {
                if (!candidate.isPlaying)
                {
                    return candidate;
                }
            }
            return sfxSources[0];
        }

        private AudioSource CreateSource(string sourceName)
        {
            var sourceObject = new GameObject(sourceName);
            sourceObject.transform.SetParent(transform, false);
            AudioSource source = sourceObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }

        private static AudioClip GenerateFallback(CrownfallSound sound)
        {
            const int sampleRate = 22050;
            float duration = sound switch
            {
                CrownfallSound.Victory => 0.8f,
                CrownfallSound.Defeat => 0.7f,
                CrownfallSound.BossPhase => 0.55f,
                _ => 0.18f
            };
            int count = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[count];
            var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(7717, (int)sound));
            float baseFrequency = 180f + ((int)sound * 31f);
            for (int index = 0; index < count; index++)
            {
                float time = index / (float)sampleRate;
                float progress = index / (float)count;
                float envelope = Mathf.Pow(1f - progress, sound is CrownfallSound.Victory or CrownfallSound.Defeat ? 1.2f : 2.4f);
                float tone = Mathf.Sin(2f * Mathf.PI * baseFrequency * (1f - progress * 0.22f) * time);
                float noise = ((random.Value() * 2f) - 1f) * 0.08f;
                samples[index] = Mathf.Clamp((tone + noise) * envelope * 0.24f, -0.75f, 0.75f);
            }
            AudioClip clip = AudioClip.Create("Crownfall_Fallback_" + sound, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
