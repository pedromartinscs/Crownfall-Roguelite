using System;

namespace Crownfall
{
    public sealed class EncounterTracker
    {
        public int CurrentWave { get; private set; }
        public int PendingSpawns { get; private set; }
        public int LivingEnemies { get; private set; }
        public bool WaveSpawnSequenceActive { get; private set; }
        public bool InterWaveActive { get; private set; }
        public bool FinalBossActive { get; private set; }
        public bool CompletionCommitted { get; private set; }
        public bool IsComplete => CompletionCommitted;

        public void BeginWave(int waveNumber, int plannedSpawns, bool finalBoss)
        {
            if (CompletionCommitted || WaveSpawnSequenceActive || InterWaveActive)
            {
                throw new InvalidOperationException("A wave cannot begin in the current encounter state.");
            }
            CurrentWave = waveNumber;
            PendingSpawns = Math.Max(0, plannedSpawns);
            WaveSpawnSequenceActive = true;
            FinalBossActive = finalBoss;
        }

        public void ResolveSpawn(bool spawned)
        {
            if (PendingSpawns <= 0)
            {
                return;
            }
            PendingSpawns--;
            if (spawned)
            {
                LivingEnemies++;
            }
        }

        public void ReserveAdditionalSpawns(int count)
        {
            if (!CompletionCommitted)
            {
                PendingSpawns += Math.Max(0, count);
            }
        }

        public void FinishWaveSpawnSequence()
        {
            WaveSpawnSequenceActive = false;
        }

        public void EnemySpawnedOutsideWave()
        {
            if (!CompletionCommitted)
            {
                LivingEnemies++;
            }
        }

        public void EnemyRemoved(bool wasBoss = false)
        {
            LivingEnemies = Math.Max(0, LivingEnemies - 1);
            if (wasBoss)
            {
                FinalBossActive = false;
            }
        }

        public bool CanClearWave => CurrentWave > 0 && !CompletionCommitted && !WaveSpawnSequenceActive && PendingSpawns == 0 &&
                                    LivingEnemies == 0 && !InterWaveActive;

        public bool TryBeginInterWave()
        {
            if (!CanClearWave || CurrentWave >= GauntletPlan.WaveCount)
            {
                return false;
            }
            InterWaveActive = true;
            return true;
        }

        public void FinishInterWave()
        {
            InterWaveActive = false;
        }

        public bool TryCommitBossVictory()
        {
            if (CompletionCommitted || CurrentWave != GauntletPlan.WaveCount || FinalBossActive ||
                WaveSpawnSequenceActive || PendingSpawns > 0)
            {
                return false;
            }
            CompletionCommitted = true;
            return true;
        }

        public void ForceComplete()
        {
            PendingSpawns = 0;
            LivingEnemies = 0;
            WaveSpawnSequenceActive = false;
            InterWaveActive = false;
            FinalBossActive = false;
            CompletionCommitted = true;
        }
    }
}
