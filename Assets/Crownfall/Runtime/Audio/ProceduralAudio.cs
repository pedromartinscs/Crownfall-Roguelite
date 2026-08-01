using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public enum CrownfallSound
    {
        MenuMove,
        Confirm,
        PlayerAttack,
        Impact,
        Block,
        GuardBreak,
        Dash,
        ArcherShot,
        Heal,
        Upgrade,
        PlayerDamage,
        EnemyDeath,
        BossPhase,
        Victory,
        Defeat
    }

    public sealed class ProceduralAudio : MonoBehaviour
    {
        private readonly Dictionary<CrownfallSound, AudioClip> clips = new Dictionary<CrownfallSound, AudioClip>();
        private AudioSource source;
        private float masterVolume = 0.85f;
        private float sfxVolume = 0.9f;

        public void Initialize(CrownfallSettingsData settings)
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            ApplySettings(settings);
            foreach (CrownfallSound sound in Enum.GetValues(typeof(CrownfallSound)))
            {
                clips[sound] = Generate(sound);
            }
        }

        public void ApplySettings(CrownfallSettingsData settings)
        {
            if (settings == null)
            {
                return;
            }
            masterVolume = Mathf.Clamp01(settings.masterVolume);
            sfxVolume = Mathf.Clamp01(settings.sfxVolume);
        }

        public void Play(CrownfallSound sound, float volume = 1f, float pitch = 1f)
        {
            if (source == null || !clips.TryGetValue(sound, out AudioClip clip))
            {
                return;
            }
            source.pitch = Mathf.Clamp(pitch, 0.65f, 1.5f);
            source.PlayOneShot(clip, Mathf.Clamp01(volume) * masterVolume * sfxVolume);
        }

        private static AudioClip Generate(CrownfallSound sound)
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
            float baseFrequency = sound switch
            {
                CrownfallSound.MenuMove => 520f,
                CrownfallSound.Confirm => 720f,
                CrownfallSound.PlayerAttack => 160f,
                CrownfallSound.Impact => 95f,
                CrownfallSound.Block => 310f,
                CrownfallSound.GuardBreak => 120f,
                CrownfallSound.Dash => 240f,
                CrownfallSound.ArcherShot => 430f,
                CrownfallSound.Heal => 620f,
                CrownfallSound.Upgrade => 820f,
                CrownfallSound.PlayerDamage => 105f,
                CrownfallSound.EnemyDeath => 80f,
                CrownfallSound.BossPhase => 70f,
                CrownfallSound.Victory => 440f,
                CrownfallSound.Defeat => 145f,
                _ => 220f
            };
            for (int index = 0; index < count; index++)
            {
                float time = index / (float)sampleRate;
                float progress = index / (float)count;
                float envelope = Mathf.Pow(1f - progress, sound is CrownfallSound.Victory or CrownfallSound.Defeat ? 1.2f : 2.4f);
                float sweep = baseFrequency * (1f + ((0.5f - progress) * 0.35f));
                float tone = Mathf.Sin(2f * Mathf.PI * sweep * time);
                float harmonic = Mathf.Sin(2f * Mathf.PI * sweep * 2.03f * time) * 0.28f;
                float noise = ((random.Value() * 2f) - 1f) *
                              (sound is CrownfallSound.Impact or CrownfallSound.GuardBreak or CrownfallSound.Dash ? 0.35f : 0.08f);
                if (sound == CrownfallSound.Victory)
                {
                    int note = Mathf.Min(3, Mathf.FloorToInt(progress * 4f));
                    float noteFrequency = 440f * Mathf.Pow(2f, new[] { 0f, 4f, 7f, 12f }[note] / 12f);
                    tone = Mathf.Sin(2f * Mathf.PI * noteFrequency * time);
                }
                else if (sound == CrownfallSound.Defeat)
                {
                    tone = Mathf.Sin(2f * Mathf.PI * (baseFrequency * (1f - (progress * 0.55f))) * time);
                }
                samples[index] = Mathf.Clamp((tone + harmonic + noise) * envelope * 0.26f, -0.75f, 0.75f);
            }
            AudioClip clip = AudioClip.Create("Crownfall_" + sound, count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
