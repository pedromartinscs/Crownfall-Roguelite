using System;

namespace Crownfall
{
    public sealed class EncounterTracker
    {
        public EncounterType Type { get; }
        public int WavesRemaining { get; private set; }
        public int LivingEnemies { get; private set; }
        public int ObjectivesRemaining { get; private set; }
        public float SurvivalRemaining { get; private set; }
        public bool IsComplete { get; private set; }

        public EncounterTracker(EncounterType type, int waves, int objectives, float survivalSeconds)
        {
            Type = type;
            WavesRemaining = Math.Max(0, waves);
            ObjectivesRemaining = Math.Max(0, objectives);
            SurvivalRemaining = Math.Max(0f, survivalSeconds);
        }

        public void WaveStarted()
        {
            if (WavesRemaining > 0)
            {
                WavesRemaining--;
            }
        }

        public void EnemySpawned() => LivingEnemies++;

        public void EnemyRemoved()
        {
            LivingEnemies = Math.Max(0, LivingEnemies - 1);
            EvaluateCompletion();
        }

        public void ObjectiveDestroyed()
        {
            ObjectivesRemaining = Math.Max(0, ObjectivesRemaining - 1);
            EvaluateCompletion();
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (Type == EncounterType.Survival && !IsComplete)
            {
                SurvivalRemaining = Math.Max(0f, SurvivalRemaining - Math.Max(0f, unscaledDeltaTime));
            }
            EvaluateCompletion();
        }

        public void ForceComplete()
        {
            WavesRemaining = 0;
            LivingEnemies = 0;
            ObjectivesRemaining = 0;
            SurvivalRemaining = 0f;
            IsComplete = true;
        }

        private void EvaluateCompletion()
        {
            switch (Type)
            {
                case EncounterType.Elimination:
                    IsComplete = WavesRemaining == 0 && LivingEnemies == 0;
                    break;
                case EncounterType.Siege:
                    IsComplete = ObjectivesRemaining == 0;
                    break;
                case EncounterType.Survival:
                    IsComplete = SurvivalRemaining <= 0f;
                    break;
                case EncounterType.Boss:
                    IsComplete = LivingEnemies == 0 && WavesRemaining == 0;
                    break;
            }
        }
    }
}
