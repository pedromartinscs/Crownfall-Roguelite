using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public enum CrownfallMusic
    {
        Menu,
        Gauntlet,
        Boss
    }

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
        WaveStart,
        WaveClear,
        BossPhase,
        Victory,
        Defeat
    }

    [Serializable]
    public sealed class CrownfallAudioClipEntry
    {
        [SerializeField] private CrownfallSound sound;
        [SerializeField] private AudioClip clip;

        public CrownfallSound Sound => sound;
        public AudioClip Clip => clip;

        public CrownfallAudioClipEntry(CrownfallSound sound, AudioClip clip)
        {
            this.sound = sound;
            this.clip = clip;
        }
    }

    [CreateAssetMenu(menuName = "Crownfall/Audio Library", fileName = "CrownfallAudioLibrary")]
    public sealed class CrownfallAudioLibrary : ScriptableObject
    {
        [SerializeField] private AudioClip menuMusic;
        [SerializeField] private AudioClip gauntletMusic;
        [SerializeField] private AudioClip bossMusic;
        [SerializeField] private CrownfallAudioClipEntry[] soundEffects = Array.Empty<CrownfallAudioClipEntry>();

        public IReadOnlyList<CrownfallAudioClipEntry> SoundEffects => soundEffects;

        public void Configure(AudioClip menu, AudioClip gauntlet, AudioClip boss, CrownfallAudioClipEntry[] effects)
        {
            menuMusic = menu;
            gauntletMusic = gauntlet;
            bossMusic = boss;
            soundEffects = effects ?? Array.Empty<CrownfallAudioClipEntry>();
        }

        public AudioClip GetMusic(CrownfallMusic music)
        {
            return music switch
            {
                CrownfallMusic.Menu => menuMusic,
                CrownfallMusic.Gauntlet => gauntletMusic,
                CrownfallMusic.Boss => bossMusic,
                _ => null
            };
        }

        public bool TryGetSound(CrownfallSound sound, out AudioClip result)
        {
            foreach (CrownfallAudioClipEntry entry in soundEffects)
            {
                if (entry != null && entry.Sound == sound && entry.Clip != null)
                {
                    result = entry.Clip;
                    return true;
                }
            }
            result = null;
            return false;
        }
    }
}
