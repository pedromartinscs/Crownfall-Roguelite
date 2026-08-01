using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public enum TinySwordsFaction
    {
        Black,
        Blue,
        Purple,
        Red,
        Yellow
    }

    public enum TinySwordsUnitKind
    {
        Archer,
        Lancer,
        Monk,
        Pawn,
        Warrior
    }

    public enum TinySwordsAnimationId
    {
        Idle,
        Run,
        Attack1,
        Attack2,
        Guard,
        Shoot,
        DirectionalAttack,
        Heal
    }

    public enum TinySwordsSpriteId
    {
        TerrainGrass,
        DecorationRock,
        ResourceGold,
        ResourceTool,
        BuildingBlueCastle,
        UiBlueButton,
        UiIcon,
        UiBar,
        TerrainMeadow,
        TerrainRiver,
        TerrainKeep,
        Water,
        Shadow,
        DecorationBush,
        DecorationTree,
        ResourceWood,
        BuildingRedBarracks,
        BuildingPurpleBarracks,
        BuildingBlackBarracks,
        ArrowBlue,
        ArrowRed,
        ArrowPurple,
        ArrowBlack,
        UiRedButton,
        UiSmallBlueButton,
        UiSmallRedButton,
        UiPaper,
        UiAvatar
    }

    public enum TinySwordsParticleId
    {
        Fire,
        Dust,
        Explosion,
        WaterSplash
    }

    public enum TinySwordsAmbientId
    {
        Sheep
    }

    [Serializable]
    public sealed class TinySwordsAnimationEntry
    {
        [SerializeField] private TinySwordsAnimationId id;
        [SerializeField] private AnimationClip clip;

        public TinySwordsAnimationId Id => id;
        public AnimationClip Clip => clip;

        public TinySwordsAnimationEntry(TinySwordsAnimationId id, AnimationClip clip)
        {
            this.id = id;
            this.clip = clip;
        }
    }

    [Serializable]
    public sealed class TinySwordsUnitEntry
    {
        [SerializeField] private TinySwordsFaction faction;
        [SerializeField] private TinySwordsUnitKind kind;
        [SerializeField] private GameObject prefab;
        [SerializeField] private TinySwordsAnimationEntry[] animations = Array.Empty<TinySwordsAnimationEntry>();

        public TinySwordsFaction Faction => faction;
        public TinySwordsUnitKind Kind => kind;
        public GameObject Prefab => prefab;
        public IReadOnlyList<TinySwordsAnimationEntry> Animations => animations;

        public TinySwordsUnitEntry(TinySwordsFaction faction, TinySwordsUnitKind kind, GameObject prefab, TinySwordsAnimationEntry[] animations)
        {
            this.faction = faction;
            this.kind = kind;
            this.prefab = prefab;
            this.animations = animations ?? Array.Empty<TinySwordsAnimationEntry>();
        }

        public bool TryGetAnimation(TinySwordsAnimationId id, out AnimationClip clip)
        {
            foreach (TinySwordsAnimationEntry entry in animations)
            {
                if (entry.Id == id && entry.Clip != null)
                {
                    clip = entry.Clip;
                    return true;
                }
            }

            clip = null;
            return false;
        }
    }

    [Serializable]
    public sealed class TinySwordsSpriteEntry
    {
        [SerializeField] private TinySwordsSpriteId id;
        [SerializeField] private Sprite sprite;

        public TinySwordsSpriteId Id => id;
        public Sprite Sprite => sprite;

        public TinySwordsSpriteEntry(TinySwordsSpriteId id, Sprite sprite)
        {
            this.id = id;
            this.sprite = sprite;
        }
    }

    [Serializable]
    public sealed class TinySwordsParticleEntry
    {
        [SerializeField] private TinySwordsParticleId id;
        [SerializeField] private GameObject prefab;
        [SerializeField] private AnimationClip clip;

        public TinySwordsParticleId Id => id;
        public GameObject Prefab => prefab;
        public AnimationClip Clip => clip;

        public TinySwordsParticleEntry(TinySwordsParticleId id, GameObject prefab, AnimationClip clip)
        {
            this.id = id;
            this.prefab = prefab;
            this.clip = clip;
        }
    }

    [Serializable]
    public sealed class TinySwordsAmbientEntry
    {
        [SerializeField] private TinySwordsAmbientId id;
        [SerializeField] private GameObject prefab;

        public TinySwordsAmbientId Id => id;
        public GameObject Prefab => prefab;

        public TinySwordsAmbientEntry(TinySwordsAmbientId id, GameObject prefab)
        {
            this.id = id;
            this.prefab = prefab;
        }
    }

    [CreateAssetMenu(menuName = "Crownfall/Tiny Swords Catalog", fileName = "TinySwordsCatalog")]
    public sealed class TinySwordsCatalog : ScriptableObject
    {
        [SerializeField] private string installerVersion = string.Empty;
        [SerializeField] private TinySwordsUnitEntry[] units = Array.Empty<TinySwordsUnitEntry>();
        [SerializeField] private TinySwordsSpriteEntry[] sprites = Array.Empty<TinySwordsSpriteEntry>();
        [SerializeField] private TinySwordsParticleEntry[] particles = Array.Empty<TinySwordsParticleEntry>();
        [SerializeField] private TinySwordsAmbientEntry[] ambient = Array.Empty<TinySwordsAmbientEntry>();

        public string InstallerVersion => installerVersion;
        public IReadOnlyList<TinySwordsUnitEntry> Units => units;
        public IReadOnlyList<TinySwordsSpriteEntry> Sprites => sprites;
        public IReadOnlyList<TinySwordsParticleEntry> Particles => particles;
        public IReadOnlyList<TinySwordsAmbientEntry> Ambient => ambient;

        public void Configure(string version, TinySwordsUnitEntry[] unitEntries, TinySwordsSpriteEntry[] spriteEntries,
            TinySwordsParticleEntry[] particleEntries, TinySwordsAmbientEntry[] ambientEntries = null)
        {
            installerVersion = version ?? string.Empty;
            units = unitEntries ?? Array.Empty<TinySwordsUnitEntry>();
            sprites = spriteEntries ?? Array.Empty<TinySwordsSpriteEntry>();
            particles = particleEntries ?? Array.Empty<TinySwordsParticleEntry>();
            ambient = ambientEntries ?? Array.Empty<TinySwordsAmbientEntry>();
        }

        public bool TryGetUnit(TinySwordsFaction faction, TinySwordsUnitKind kind, out TinySwordsUnitEntry result)
        {
            foreach (TinySwordsUnitEntry entry in units)
            {
                if (entry.Faction == faction && entry.Kind == kind)
                {
                    result = entry;
                    return true;
                }
            }

            result = null;
            return false;
        }

        public bool TryGetSprite(TinySwordsSpriteId id, out Sprite result)
        {
            foreach (TinySwordsSpriteEntry entry in sprites)
            {
                if (entry.Id == id && entry.Sprite != null)
                {
                    result = entry.Sprite;
                    return true;
                }
            }

            result = null;
            return false;
        }

        public bool TryGetParticle(TinySwordsParticleId id, out TinySwordsParticleEntry result)
        {
            foreach (TinySwordsParticleEntry entry in particles)
            {
                if (entry.Id == id && entry.Prefab != null && entry.Clip != null)
                {
                    result = entry;
                    return true;
                }
            }

            result = null;
            return false;
        }

        public bool TryGetAmbient(TinySwordsAmbientId id, out TinySwordsAmbientEntry result)
        {
            foreach (TinySwordsAmbientEntry entry in ambient)
            {
                if (entry.Id == id && entry.Prefab != null)
                {
                    result = entry;
                    return true;
                }
            }
            result = null;
            return false;
        }
    }
}
