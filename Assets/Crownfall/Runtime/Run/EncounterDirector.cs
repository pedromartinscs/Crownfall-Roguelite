using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public sealed class EncounterDirector : MonoBehaviour
    {
        private readonly List<EnemyController> enemies = new List<EnemyController>();
        private readonly List<SiegeObjective> objectives = new List<SiegeObjective>();
        private readonly HashSet<EnemyController> attackSlots = new HashSet<EnemyController>();
        private TinySwordsCatalog catalog;
        private ArenaRuntime arena;
        private EncounterTracker tracker;
        private DeterministicRandom random;
        private int waveIndex;
        private int totalWaves;
        private float nextSurvivalWave;
        private bool completing;
        private bool disposed;
        private int bossReinforcementGroups;
        private int enemySequence;

        public GameBootstrap Bootstrap { get; private set; }
        public RunNode Node { get; private set; }
        public float Difficulty => Node.Difficulty;
        public bool IsComplete => tracker != null && tracker.IsComplete;
        public string ObjectiveText { get; private set; } = string.Empty;
        public string WaveText { get; private set; } = string.Empty;
        public EnemyController Boss { get; private set; }
        public IReadOnlyList<EnemyController> Enemies => enemies;

        public static EncounterDirector Create(GameBootstrap bootstrap, TinySwordsCatalog catalog, ArenaRuntime arena, RunNode node)
        {
            var gameObject = new GameObject("Encounter - " + node.Encounter);
            EncounterDirector director = gameObject.AddComponent<EncounterDirector>();
            director.Initialize(bootstrap, catalog, arena, node);
            return director;
        }

        public bool TryClaimAttackSlot(EnemyController enemy, bool claim)
        {
            attackSlots.RemoveWhere(value => value == null || !value.IsAlive);
            if (attackSlots.Contains(enemy))
            {
                return true;
            }
            int limit = Node.Encounter == EncounterType.Boss ? 2 : Node.Elite ? 3 : 2;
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

        public void ReleaseAttackSlot(EnemyController enemy)
        {
            attackSlots.Remove(enemy);
        }

        public void RegisterDevelopmentEnemy(EnemyController enemy)
        {
            if (enemy == null || disposed)
            {
                return;
            }
            enemies.Add(enemy);
            tracker.EnemySpawned();
        }

        public Vector2 NavigationDirection(Vector2 from, Vector2 destination)
        {
            return arena != null ? arena.NavigationDirection(from, destination) : (destination - from).normalized;
        }

        public int NextEnemySequence() => enemySequence++;

        public void NotifyEnemyRemoved(EnemyController enemy)
        {
            if (disposed)
            {
                return;
            }
            enemies.Remove(enemy);
            attackSlots.Remove(enemy);
            tracker.EnemyRemoved();
            if (Node.Encounter is EncounterType.Elimination or EncounterType.Boss && tracker.LivingEnemies == 0 && tracker.WavesRemaining > 0)
            {
                StartCoroutine(BeginNextWave(1.15f));
            }
        }

        public void NotifyObjectiveDestroyed(SiegeObjective objective)
        {
            if (disposed)
            {
                return;
            }
            objectives.Remove(objective);
            tracker.ObjectiveDestroyed();
            Bootstrap.RegisterEnemyDefeat(120);
        }

        public void SpawnBossReinforcements()
        {
            if (disposed || bossReinforcementGroups >= 2 || enemies.Count >= 7)
            {
                return;
            }
            bossReinforcementGroups++;
            int count = bossReinforcementGroups == 1 ? 2 : 3;
            for (int index = 0; index < count; index++)
            {
                EnemyArchetype type = index == count - 1 ? EnemyArchetype.Monk : EnemyArchetype.Warrior;
                StartCoroutine(SpawnEnemy(type, TinySwordsFaction.Black, false, arena.EnemySpawn(index + bossReinforcementGroups * 2), 0.45f + (index * 0.18f)));
            }
            Bootstrap.UI.Toast("BLACK GUARD REINFORCEMENTS", 1.8f);
        }

        public void ForceComplete()
        {
            if (tracker == null || disposed)
            {
                return;
            }
            StopAllCoroutines();
            tracker.ForceComplete();
            for (int index = enemies.Count - 1; index >= 0; index--)
            {
                if (enemies[index] != null)
                {
                    Destroy(enemies[index].gameObject);
                }
            }
            enemies.Clear();
            for (int index = objectives.Count - 1; index >= 0; index--)
            {
                if (objectives[index] != null)
                {
                    Destroy(objectives[index].gameObject);
                }
            }
            objectives.Clear();
        }

        public void DisposeEncounter()
        {
            disposed = true;
            StopAllCoroutines();
            for (int index = enemies.Count - 1; index >= 0; index--)
            {
                if (enemies[index] != null)
                {
                    Destroy(enemies[index].gameObject);
                }
            }
            for (int index = objectives.Count - 1; index >= 0; index--)
            {
                if (objectives[index] != null)
                {
                    Destroy(objectives[index].gameObject);
                }
            }
            enemies.Clear();
            objectives.Clear();
            attackSlots.Clear();
            Destroy(gameObject);
        }

        private void Initialize(GameBootstrap bootstrap, TinySwordsCatalog tinySwordsCatalog, ArenaRuntime arenaRuntime, RunNode node)
        {
            Bootstrap = bootstrap;
            catalog = tinySwordsCatalog;
            arena = arenaRuntime;
            Node = node;
            random = new DeterministicRandom(node.EncounterSeed);
            totalWaves = node.Encounter switch
            {
                EncounterType.Elimination => node.Elite ? 3 : 2,
                EncounterType.Siege => 2,
                EncounterType.Survival => 5,
                _ => 1
            };
            int objectivesRequired = node.Encounter == EncounterType.Siege ? (node.Step >= 4 ? 2 : 1) : 0;
            float survival = node.Encounter == EncounterType.Survival ? 62f + (node.Step * 2f) : 0f;
            tracker = new EncounterTracker(node.Encounter, totalWaves, objectivesRequired, survival);
            ConfigureObjectiveText();
            StartCoroutine(StartEncounter());
        }

        private void Update()
        {
            if (disposed || Bootstrap == null || Bootstrap.State != GameState.Gameplay)
            {
                return;
            }
            tracker.Tick(Time.deltaTime);
            if (Node.Encounter == EncounterType.Survival && Time.time >= nextSurvivalWave && tracker.SurvivalRemaining > 0f)
            {
                nextSurvivalWave = Time.time + Mathf.Max(8f, 13f - (Node.Step * 0.35f));
                if (waveIndex < totalWaves)
                {
                    StartCoroutine(BeginNextWave(0f));
                }
            }
            PruneUnexpectedlyDestroyedEntities();
            UpdateStatusText();
            if (Boss != null)
            {
                Bootstrap.UI.UpdateBoss(Boss.HealthRatio);
            }
            if (tracker.IsComplete && !completing)
            {
                StartCoroutine(CompleteEncounter());
            }
        }

        private IEnumerator StartEncounter()
        {
            yield return new WaitForSeconds(0.45f);
            Bootstrap.UI.Toast(Node.Elite ? "ELITE ENCOUNTER" : Node.Encounter.ToString().ToUpperInvariant(), 1.5f);
            if (Node.Encounter == EncounterType.Siege)
            {
                int objectiveCount = Node.Step >= 4 ? 2 : 1;
                TinySwordsFaction faction = PrimaryFaction();
                for (int index = 0; index < objectiveCount; index++)
                {
                    SiegeObjective objective = SiegeObjective.Create(this, catalog, faction, arena.ObjectiveSpawn(index), Difficulty);
                    if (objective != null)
                    {
                        objectives.Add(objective);
                        CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Fire, objective.Position + Vector2.up * 0.4f, new Color(1f, 0.42f, 0.12f), 0.8f, 1f);
                    }
                }
                yield return BeginNextWave(0.45f);
            }
            else if (Node.Encounter == EncounterType.Boss)
            {
                Bootstrap.UI.ShowBoss("THE USURPER");
                Bootstrap.UI.Toast("THE USURPER — OATHBREAKER OF THE BLACK KEEP", 2.8f);
                yield return new WaitForSeconds(1.2f);
                tracker.WaveStarted();
                yield return SpawnEnemy(EnemyArchetype.Usurper, TinySwordsFaction.Black, true, arena.ObjectiveSpawn(0), 0f);
            }
            else
            {
                nextSurvivalWave = Time.time + 12f;
                yield return BeginNextWave(0.25f);
            }
        }

        private IEnumerator BeginNextWave(float delay)
        {
            if (disposed || tracker.WavesRemaining <= 0)
            {
                yield break;
            }
            yield return new WaitForSeconds(delay);
            if (disposed)
            {
                yield break;
            }
            tracker.WaveStarted();
            waveIndex++;
            int count = Mathf.Clamp(2 + Node.Step / 2 + waveIndex + (Node.Elite ? 1 : 0), 3, 8);
            for (int index = 0; index < count; index++)
            {
                EnemyArchetype archetype = SelectArchetype(index, waveIndex);
                TinySwordsFaction faction = SelectFaction(index);
                bool elite = Node.Elite && index == 0;
                Vector2 spawn = arena.EnemySpawn(index + (waveIndex * 2));
                StartCoroutine(SpawnEnemy(archetype, faction, elite, spawn, index * 0.16f));
            }
            WaveText = $"WAVE {waveIndex} / {totalWaves}";
        }

        private IEnumerator SpawnEnemy(EnemyArchetype archetype, TinySwordsFaction faction, bool elite, Vector2 spawn, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (disposed)
            {
                yield break;
            }
            CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Dust, spawn, elite ? new Color(1f, 0.68f, 0.16f) : Color.white, elite ? 1.15f : 0.72f, 0.7f);
            yield return new WaitForSeconds(0.28f);
            if (disposed)
            {
                yield break;
            }
            EnemyController enemy = EnemyController.Create(Bootstrap, this, catalog, archetype, faction, elite, spawn, Difficulty);
            if (enemy != null)
            {
                enemies.Add(enemy);
                tracker.EnemySpawned();
                if (enemy.IsBoss)
                {
                    Boss = enemy;
                }
            }
        }

        private EnemyArchetype SelectArchetype(int index, int wave)
        {
            if (wave == 1 && index == 0)
            {
                return EnemyArchetype.Warrior;
            }
            int available = Node.Step < 2 ? 2 : Node.Step < 4 ? 3 : 4;
            int value = random.Range(0, available);
            return value switch
            {
                1 => EnemyArchetype.Archer,
                2 => EnemyArchetype.Lancer,
                3 => EnemyArchetype.Monk,
                _ => EnemyArchetype.Warrior
            };
        }

        private TinySwordsFaction SelectFaction(int index)
        {
            return Node.Region switch
            {
                CrownfallRegion.OccupiedMeadows => TinySwordsFaction.Red,
                CrownfallRegion.RiverFortifications => (index + waveIndex) % 2 == 0 ? TinySwordsFaction.Red : TinySwordsFaction.Purple,
                _ => index % 3 == 0 ? TinySwordsFaction.Purple : TinySwordsFaction.Black
            };
        }

        private TinySwordsFaction PrimaryFaction()
        {
            return Node.Region switch
            {
                CrownfallRegion.OccupiedMeadows => TinySwordsFaction.Red,
                CrownfallRegion.RiverFortifications => TinySwordsFaction.Purple,
                _ => TinySwordsFaction.Black
            };
        }

        private void ConfigureObjectiveText()
        {
            ObjectiveText = Node.Encounter switch
            {
                EncounterType.Elimination => "DEFEAT ALL OCCUPYING FORCES",
                EncounterType.Siege => "DESTROY THE ENEMY BARRACKS",
                EncounterType.Survival => "HOLD THE GROUND UNTIL RELIEF ARRIVES",
                _ => "DEFEAT THE USURPER"
            };
        }

        private void UpdateStatusText()
        {
            WaveText = Node.Encounter switch
            {
                EncounterType.Survival => $"TIME {Mathf.CeilToInt(tracker.SurvivalRemaining)}    HOSTILES {tracker.LivingEnemies}",
                EncounterType.Siege => $"BARRACKS {tracker.ObjectivesRemaining}    DEFENDERS {tracker.LivingEnemies}",
                EncounterType.Boss => Boss == null ? "THE BLACK GUARD APPROACHES" : $"PHASE {Boss.BossPhase}",
                _ => $"WAVE {Mathf.Max(1, waveIndex)} / {totalWaves}    HOSTILES {tracker.LivingEnemies}"
            };
        }

        private void PruneUnexpectedlyDestroyedEntities()
        {
            for (int index = enemies.Count - 1; index >= 0; index--)
            {
                if (enemies[index] == null)
                {
                    enemies.RemoveAt(index);
                    tracker.EnemyRemoved();
                }
            }
            for (int index = objectives.Count - 1; index >= 0; index--)
            {
                if (objectives[index] == null)
                {
                    objectives.RemoveAt(index);
                    tracker.ObjectiveDestroyed();
                }
            }
        }

        private IEnumerator CompleteEncounter()
        {
            completing = true;
            if (Node.Encounter == EncounterType.Survival)
            {
                disposed = true;
                for (int index = enemies.Count - 1; index >= 0; index--)
                {
                    if (enemies[index] != null)
                    {
                        Destroy(enemies[index].gameObject);
                    }
                }
                enemies.Clear();
            }
            Bootstrap.UI.HideBoss();
            Bootstrap.UI.Toast("ENCOUNTER CLEARED", 1.5f);
            yield return new WaitForSeconds(1.5f);
            if (Bootstrap != null)
            {
                Bootstrap.CompleteEncounter();
            }
        }
    }
}
