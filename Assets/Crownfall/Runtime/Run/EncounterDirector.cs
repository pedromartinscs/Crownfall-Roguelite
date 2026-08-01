using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public sealed class EncounterDirector : MonoBehaviour
    {
        private readonly List<EnemyController> enemies = new List<EnemyController>();
        private readonly HashSet<EnemyController> attackSlots = new HashSet<EnemyController>();
        private TinySwordsCatalog catalog;
        private ArenaRuntime arena;
        private GauntletPlan plan;
        private EncounterTracker tracker;
        private bool completing;
        private bool disposed;
        private int bossReinforcementGroups;
        private int enemySequence;
        private float encounterIntroDelay = 0.45f;
        private float spawnInterval = 0.16f;
        private float spawnRevealDelay = 0.28f;
        private float waveClearedDelay = 1.15f;
        private float nextWaveTitleDelay = 0.55f;
        private float bossIntroDelay = 0.9f;
        private static bool fastTimingsForTests;

        public GameBootstrap Bootstrap { get; private set; }
        public RunNode Node { get; private set; }
        public float Difficulty => 1f + (Mathf.Max(0, CurrentWave - 1) * 0.08f);
        public bool IsComplete => tracker != null && tracker.IsComplete;
        public string ObjectiveText { get; private set; } = "DEFEAT THE OCCUPYING FORCES";
        public string WaveText { get; private set; } = "WAVE 1 / 5";
        public EnemyController Boss { get; private set; }
        public IReadOnlyList<EnemyController> Enemies => enemies;
        public int CurrentWave => tracker?.CurrentWave ?? 0;
        public int PendingSpawns => tracker?.PendingSpawns ?? 0;
        public int LivingHostiles => tracker?.LivingEnemies ?? 0;
        public bool IsSpawnSequenceActive => tracker != null && tracker.WaveSpawnSequenceActive;
        public bool IsInterWaveActive => tracker != null && tracker.InterWaveActive;
        public bool CompletionCommitted => tracker != null && tracker.CompletionCommitted;

        public static EncounterDirector Create(
            GameBootstrap bootstrap,
            TinySwordsCatalog catalog,
            ArenaRuntime arena,
            RunNode node,
            GauntletPlan gauntletPlan)
        {
            var gameObject = new GameObject("Five-Wave Gauntlet");
            EncounterDirector director = gameObject.AddComponent<EncounterDirector>();
            director.Initialize(bootstrap, catalog, arena, node, gauntletPlan);
            return director;
        }

        public static void SetFastTimingsForTests(bool enabled) => fastTimingsForTests = enabled;

        public void UseFastTimingsForTests()
        {
            encounterIntroDelay = 0.01f;
            spawnInterval = 0.01f;
            spawnRevealDelay = 0.01f;
            waveClearedDelay = 0.01f;
            nextWaveTitleDelay = 0.01f;
            bossIntroDelay = 0.01f;
        }

        public bool TryClaimAttackSlot(EnemyController enemy, bool claim)
        {
            attackSlots.RemoveWhere(value => value == null || !value.IsAlive);
            if (attackSlots.Contains(enemy))
            {
                return true;
            }
            int limit = CurrentWave == GauntletPlan.WaveCount ? 2 : CurrentWave >= 4 ? 3 : 2;
            if (attackSlots.Count >= limit)
            {
                return false;
            }
            if (claim)
            {
                attackSlots.Add(enemy);
            }
            return true;
        }

        public void ReleaseAttackSlot(EnemyController enemy) => attackSlots.Remove(enemy);

        public void RegisterDevelopmentEnemy(EnemyController enemy)
        {
            if (enemy == null || disposed)
            {
                return;
            }
            enemies.Add(enemy);
            tracker.EnemySpawnedOutsideWave();
        }

        public void NotifyObjectiveDestroyed(SiegeObjective objective)
        {
            // Siege objectives are retained only for legacy developer tooling; the public gauntlet never creates them.
            Bootstrap?.RegisterEnemyDefeat(120);
        }

        public Vector2 NavigationDirection(Vector2 from, Vector2 destination) =>
            arena != null ? arena.NavigationDirection(from, destination) : (destination - from).normalized;

        public int NextEnemySequence() => enemySequence++;

        public void NotifyEnemyRemoved(EnemyController enemy)
        {
            if (disposed || enemy == null)
            {
                return;
            }
            bool wasBoss = enemy.IsBoss;
            enemies.Remove(enemy);
            attackSlots.Remove(enemy);
            tracker.EnemyRemoved(wasBoss);
            if (wasBoss)
            {
                Boss = null;
                CommitBossVictoryIfReady();
            }
        }

        public void SpawnBossReinforcements()
        {
            if (disposed || completing || bossReinforcementGroups >= 2 || enemies.Count >= 7)
            {
                return;
            }
            bossReinforcementGroups++;
            int count = bossReinforcementGroups == 1 ? 2 : 3;
            tracker.ReserveAdditionalSpawns(count);
            for (int index = 0; index < count; index++)
            {
                EnemyArchetype type = index == count - 1 ? EnemyArchetype.Monk : EnemyArchetype.Warrior;
                StartCoroutine(SpawnReservedEnemy(
                    new PlannedEnemy(type, TinySwordsFaction.Black),
                    arena.EnemySpawn(index + bossReinforcementGroups * 2),
                    0.45f + (index * 0.18f)));
            }
            Bootstrap.UI.Toast("BLACK GUARD REINFORCEMENTS", 1.8f);
        }

        public void ContinueAfterBoon()
        {
            if (disposed || tracker == null || !tracker.InterWaveActive)
            {
                return;
            }
            StartCoroutine(BeginFollowingWave());
        }

        public void ForceComplete()
        {
            if (tracker == null || disposed)
            {
                return;
            }
            StopAllCoroutines();
            tracker.ForceComplete();
            CleanupHostilesAndProjectiles();
        }

        public void DisposeEncounter()
        {
            disposed = true;
            StopAllCoroutines();
            CleanupHostilesAndProjectiles();
            attackSlots.Clear();
            Destroy(gameObject);
        }

        private void Initialize(
            GameBootstrap bootstrap,
            TinySwordsCatalog tinySwordsCatalog,
            ArenaRuntime arenaRuntime,
            RunNode node,
            GauntletPlan gauntletPlan)
        {
            Bootstrap = bootstrap;
            catalog = tinySwordsCatalog;
            arena = arenaRuntime;
            Node = node;
            plan = gauntletPlan;
            tracker = new EncounterTracker();
            if (fastTimingsForTests)
            {
                UseFastTimingsForTests();
            }
            StartCoroutine(StartEncounter());
        }

        private void Update()
        {
            if (disposed || Bootstrap == null || Bootstrap.State != GameState.Gameplay)
            {
                return;
            }
            PruneUnexpectedlyDestroyedEnemies();
            UpdateStatusText();
            if (Boss != null)
            {
                Bootstrap.UI.UpdateBoss(Boss.HealthRatio, Boss.BossPhase, Boss.Health, Boss.MaxHealth);
            }
            if (tracker.IsComplete && !completing)
            {
                StartCoroutine(CompleteEncounter());
            }
            else if (tracker.CanClearWave && CurrentWave < GauntletPlan.WaveCount && tracker.TryBeginInterWave())
            {
                StartCoroutine(PresentInterWave());
            }
        }

        private IEnumerator StartEncounter()
        {
            yield return new WaitForSeconds(encounterIntroDelay);
            Bootstrap.Audio.PlayMusic(CrownfallMusic.Gauntlet);
            yield return SpawnWave(plan.Waves[0]);
        }

        private IEnumerator SpawnWave(WaveDefinition wave)
        {
            if (disposed)
            {
                yield break;
            }
            tracker.BeginWave(wave.Number, wave.Enemies.Count, wave.IsBoss);
            WaveText = $"WAVE {wave.Number} / {GauntletPlan.WaveCount}";
            ObjectiveText = wave.IsBoss ? "DEFEAT THE USURPER" : "DEFEAT ALL HOSTILES";

            if (wave.IsBoss)
            {
                Bootstrap.Audio.PlayMusic(CrownfallMusic.Boss);
                Bootstrap.UI.ShowBoss("THE USURPER");
                Bootstrap.UI.Toast("THE USURPER — OATHBREAKER", 2.4f);
                yield return new WaitForSeconds(bossIntroDelay);
            }
            else
            {
                Bootstrap.UI.Toast($"WAVE {wave.Number} — {wave.Title}", 1.6f);
            }
            Bootstrap.Audio.Play(CrownfallSound.WaveStart);

            for (int index = 0; index < wave.Enemies.Count; index++)
            {
                yield return SpawnReservedEnemy(wave.Enemies[index], arena.EnemySpawn(index + (wave.Number * 2)),
                    index == 0 ? 0f : spawnInterval);
            }
            tracker.FinishWaveSpawnSequence();
            if (wave.IsBoss && Boss == null)
            {
                tracker.EnemyRemoved(true);
                CommitBossVictoryIfReady();
            }
        }

        private IEnumerator SpawnReservedEnemy(PlannedEnemy planned, Vector2 spawn, float delay)
        {
            if (delay > 0f)
            {
                yield return new WaitForSeconds(delay);
            }
            if (disposed || tracker.CompletionCommitted)
            {
                tracker.ResolveSpawn(false);
                yield break;
            }
            CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Dust, spawn,
                planned.Elite ? new Color(1f, 0.68f, 0.16f) : Color.white, planned.Elite ? 1.15f : 0.72f, 0.7f);
            if (spawnRevealDelay > 0f)
            {
                yield return new WaitForSeconds(spawnRevealDelay);
            }
            if (disposed || tracker.CompletionCommitted)
            {
                tracker.ResolveSpawn(false);
                yield break;
            }
            EnemyController enemy = EnemyController.Create(Bootstrap, this, catalog, planned.Archetype, planned.Faction,
                planned.Elite, spawn, Difficulty);
            bool spawned = enemy != null;
            if (spawned)
            {
                enemies.Add(enemy);
                if (enemy.IsBoss)
                {
                    Boss = enemy;
                }
            }
            else
            {
                Debug.LogError($"Crownfall handled a failed {planned.Archetype} creation in wave {CurrentWave}.");
            }
            tracker.ResolveSpawn(spawned);
            if (CurrentWave == GauntletPlan.WaveCount && !tracker.FinalBossActive)
            {
                CommitBossVictoryIfReady();
            }
        }

        private IEnumerator PresentInterWave()
        {
            Bootstrap.Audio.Play(CrownfallSound.WaveClear);
            Bootstrap.UI.Toast("WAVE CLEARED", waveClearedDelay);
            if (Bootstrap.Player != null && Bootstrap.Player.RestoreFullHealth())
            {
                Bootstrap.Audio.Play(CrownfallSound.Heal);
                Bootstrap.UI.UpdateHud(Bootstrap.Player, ObjectiveText, WaveText);
            }
            yield return new WaitForSeconds(waveClearedDelay);
            if (!disposed)
            {
                Bootstrap.BeginInterWaveBoon(CurrentWave);
            }
        }

        private IEnumerator BeginFollowingWave()
        {
            int nextWave = CurrentWave + 1;
            Bootstrap.ResumeAfterBoon();
            Bootstrap.UI.Toast($"WAVE {nextWave} — {plan.Waves[nextWave - 1].Title}", 1.2f);
            yield return new WaitForSeconds(nextWaveTitleDelay);
            tracker.FinishInterWave();
            yield return SpawnWave(plan.Waves[nextWave - 1]);
        }

        private void CommitBossVictoryIfReady()
        {
            if (!tracker.TryCommitBossVictory())
            {
                return;
            }
            completing = true;
            CleanupHostilesAndProjectiles();
            Bootstrap.UI.HideBoss();
            StartCoroutine(CompleteEncounter());
        }

        private IEnumerator CompleteEncounter()
        {
            completing = true;
            Bootstrap.UI.HideBoss();
            yield return new WaitForSeconds(0.65f);
            if (Bootstrap != null)
            {
                Bootstrap.CompleteEncounter();
            }
        }

        private void UpdateStatusText()
        {
            int hostiles = tracker.LivingEnemies + tracker.PendingSpawns;
            WaveText = $"WAVE {Mathf.Max(1, CurrentWave)} / {GauntletPlan.WaveCount}    HOSTILES {hostiles}";
        }

        private void PruneUnexpectedlyDestroyedEnemies()
        {
            for (int index = enemies.Count - 1; index >= 0; index--)
            {
                if (enemies[index] != null)
                {
                    continue;
                }
                enemies.RemoveAt(index);
                bool lostBoss = CurrentWave == GauntletPlan.WaveCount && tracker.FinalBossActive && Boss == null;
                tracker.EnemyRemoved(lostBoss);
                if (lostBoss)
                {
                    CommitBossVictoryIfReady();
                }
            }
        }

        private void CleanupHostilesAndProjectiles()
        {
            for (int index = enemies.Count - 1; index >= 0; index--)
            {
                if (enemies[index] != null)
                {
                    Destroy(enemies[index].gameObject);
                }
            }
            enemies.Clear();
            foreach (Projectile projectile in FindObjectsByType<Projectile>())
            {
                if (projectile != null)
                {
                    Destroy(projectile.gameObject);
                }
            }
        }
    }
}
