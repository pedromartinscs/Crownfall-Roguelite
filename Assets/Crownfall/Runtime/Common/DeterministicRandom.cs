using System;
using System.Collections.Generic;

namespace Crownfall
{
    public interface IDeterministicRandom
    {
        uint NextUInt();
        int Range(int minimumInclusive, int maximumExclusive);
        float Range(float minimumInclusive, float maximumInclusive);
        float Value();
        bool Chance(float probability);
    }

    public sealed class DeterministicRandom : IDeterministicRandom
    {
        private ulong state;

        public DeterministicRandom(int seed)
        {
            state = Mix(unchecked((ulong)(uint)seed) + 0x9E3779B97F4A7C15UL);
            if (state == 0)
            {
                state = 0xA3C59AC3UL;
            }
        }

        public uint NextUInt()
        {
            state ^= state >> 12;
            state ^= state << 25;
            state ^= state >> 27;
            return (uint)((state * 2685821657736338717UL) >> 32);
        }

        public int Range(int minimumInclusive, int maximumExclusive)
        {
            if (maximumExclusive <= minimumInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumExclusive));
            }

            uint span = (uint)(maximumExclusive - minimumInclusive);
            return minimumInclusive + (int)(NextUInt() % span);
        }

        public float Range(float minimumInclusive, float maximumInclusive)
        {
            if (maximumInclusive < minimumInclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumInclusive));
            }
            return minimumInclusive + ((maximumInclusive - minimumInclusive) * Value());
        }

        public float Value()
        {
            return (NextUInt() & 0x00FFFFFFu) / 16777216f;
        }

        public bool Chance(float probability)
        {
            return Value() < Math.Clamp(probability, 0f, 1f);
        }

        public void Shuffle<T>(IList<T> values)
        {
            for (int index = values.Count - 1; index > 0; index--)
            {
                int swapIndex = Range(0, index + 1);
                (values[index], values[swapIndex]) = (values[swapIndex], values[index]);
            }
        }

        public static int DeriveSeed(int seed, int salt)
        {
            ulong mixed = Mix(unchecked((ulong)(uint)seed) ^ (unchecked((ulong)(uint)salt) * 0x9E3779B97F4A7C15UL));
            return unchecked((int)(mixed ^ (mixed >> 32)));
        }

        private static ulong Mix(ulong value)
        {
            value ^= value >> 30;
            value *= 0xBF58476D1CE4E5B9UL;
            value ^= value >> 27;
            value *= 0x94D049BB133111EBUL;
            return value ^ (value >> 31);
        }
    }
}
