using System;
using System.IO;
using System.Linq;
using Crownfall.Editor;
using NUnit.Framework;
using UnityEngine;

namespace Crownfall.Tests
{
    public sealed class CrownfallGameplayTests
    {
        [Test]
        public void GauntletPlan_SameSeedProducesIdenticalFiveWaveComposition()
        {
            GauntletPlan first = GauntletPlan.Create(314159);
            GauntletPlan second = GauntletPlan.Create(314159);
            Assert.That(first.Waves.Count, Is.EqualTo(5));
            for (int index = 0; index < first.Waves.Count; index++)
            {
                Assert.That(first.Waves[index].Number, Is.EqualTo(index + 1));
                Assert.That(first.Waves[index].Enemies, Is.EqualTo(second.Waves[index].Enemies));
            }
        }

        [Test]
        public void GauntletPlan_EscalatesAndAlwaysEndsWithUsurper()
        {
            GauntletPlan plan = GauntletPlan.Create(9);
            Assert.That(plan.Waves[0].Enemies.All(value => value.Archetype == EnemyArchetype.Warrior), Is.True);
            Assert.That(plan.Waves[1].Enemies.Any(value => value.Archetype == EnemyArchetype.Archer), Is.True);
            Assert.That(plan.Waves[2].Enemies.Any(value => value.Archetype == EnemyArchetype.Lancer), Is.True);
            Assert.That(plan.Waves[3].Enemies.Any(value => value.Archetype == EnemyArchetype.Monk), Is.True);
            Assert.That(plan.Waves[3].Enemies.Count(value => value.Elite), Is.EqualTo(1));
            Assert.That(plan.Waves[4].IsBoss, Is.True);
            Assert.That(plan.Waves[4].Enemies.Single().Archetype, Is.EqualTo(EnemyArchetype.Usurper));
        }

        [Test]
        public void RunPlan_UsesOneArenaAndNeverOffersRouteChoice()
        {
            RunPlan plan = RunPlan.Create(91);
            Assert.That(plan.Steps.Count, Is.EqualTo(1));
            Assert.That(plan.Steps[0].HasChoice, Is.False);
            Assert.That(plan.Gauntlet.Waves.Count, Is.EqualTo(GauntletPlan.WaveCount));
        }

        [Test]
        public void Arena_SameSeedProducesSameLayout()
        {
            var generator = new ArenaGenerator();
            ArenaDefinition first = generator.Generate(888, CrownfallRegion.RiverFortifications);
            ArenaDefinition second = generator.Generate(888, CrownfallRegion.RiverFortifications);
            Assert.That(first.DeterministicHash(), Is.EqualTo(second.DeterministicHash()));
        }

        [Test]
        public void Arena_IsConnectedAndAllSpawnsAreValid()
        {
            var generator = new ArenaGenerator();
            for (int seed = 0; seed < 40; seed++)
            {
                ArenaDefinition arena = generator.Generate(seed, (CrownfallRegion)(seed % 3));
                Assert.That(generator.Validate(arena, out string reason), Is.True, reason);
                Assert.That(arena.IsWalkable(arena.PlayerSpawn), Is.True);
                Assert.That(arena.EnemySpawns.All(arena.IsWalkable), Is.True);
                Assert.That(arena.ObjectiveSpawns.All(arena.IsWalkable), Is.True);
                for (int y = 1; y < arena.Height - 1; y++)
                {
                    for (int x = 1; x < arena.Width - 1; x++)
                    {
                        Assert.That(arena.GetCell(x, y), Is.Not.EqualTo(ArenaCellType.Water));
                    }
                }
            }
        }

        [Test]
        public void Arena_RepairReconnectsASealedCandidate()
        {
            const int width = 12;
            const int height = 10;
            var cells = Enumerable.Repeat(ArenaCellType.Blocked, width * height).ToArray();
            var arena = new ArenaDefinition(width, height, cells, new Vector2Int(6, 5),
                new[] { new Vector2Int(2, 2), new Vector2Int(9, 7) },
                new[] { new Vector2Int(9, 5) });
            ArenaGenerator.RepairForConnectivity(arena);
            Assert.That(new ArenaGenerator().Validate(arena, out string reason), Is.True, reason);
        }

        [Test]
        public void Damage_InvulnerabilityRejectsDamageUntilWindowEnds()
        {
            var model = new CombatantModel(100f, 80f);
            model.SetInvulnerableUntil(2f);
            Assert.That(model.Receive(new DamageRequest(20f, Vector2.right), 1f).Outcome, Is.EqualTo(DamageOutcome.Ignored));
            Assert.That(model.Receive(new DamageRequest(20f, Vector2.right), 2.01f).Outcome, Is.EqualTo(DamageOutcome.Damaged));
            Assert.That(model.Health, Is.EqualTo(80f));
        }

        [Test]
        public void Guard_OnlyBlocksInsideFrontalArcAndConsumesStamina()
        {
            var model = new CombatantModel(100f, 100f) { Facing = Vector2.right, IsGuarding = true };
            DamageResolution front = model.Receive(new DamageRequest(20f, Vector2.right), 0f);
            Assert.That(front.Outcome, Is.EqualTo(DamageOutcome.Blocked));
            Assert.That(front.RemainingStamina, Is.LessThan(100f));
            DamageResolution rear = model.Receive(new DamageRequest(20f, Vector2.left), 0.1f);
            Assert.That(rear.Outcome, Is.EqualTo(DamageOutcome.Damaged));
        }

        [Test]
        public void Guard_BreaksWhenStaminaIsInsufficient()
        {
            var model = new CombatantModel(100f, 10f) { Facing = Vector2.right, IsGuarding = true };
            DamageResolution result = model.Receive(new DamageRequest(30f, Vector2.right), 0f);
            Assert.That(result.Outcome, Is.EqualTo(DamageOutcome.GuardBroken));
            Assert.That(model.IsGuardBroken, Is.True);
        }

        [Test]
        public void Dash_InvulnerabilityHasExplicitFiniteWindow()
        {
            Assert.That(PlayerCombatTuning.IsDashInvulnerable(5f, 5.1f), Is.True);
            Assert.That(PlayerCombatTuning.IsDashInvulnerable(5f, 5f + PlayerCombatTuning.DashInvulnerabilitySeconds), Is.False);
        }

        [Test]
        public void UpgradeOffers_AreUniqueValidAndDeterministic()
        {
            var build = new PlayerBuild();
            UpgradeDefinition[] first = UpgradeCatalog.Offer(71, 2, build).ToArray();
            UpgradeDefinition[] second = UpgradeCatalog.Offer(71, 2, build).ToArray();
            Assert.That(first.Select(value => value.Id), Is.EqualTo(second.Select(value => value.Id)));
            Assert.That(first.Select(value => value.Id).Distinct().Count(), Is.EqualTo(3));
        }

        [Test]
        public void UpgradeMaximumRank_IsEnforcedAndRemovedFromOffers()
        {
            var build = new PlayerBuild();
            UpgradeDefinition definition = UpgradeCatalog.Get(UpgradeId.PhantomDash);
            UpgradeCatalog.Apply(build, definition.Id);
            Assert.Throws<InvalidOperationException>(() => UpgradeCatalog.Apply(build, definition.Id));
            for (int offer = 0; offer < 20; offer++)
            {
                Assert.That(UpgradeCatalog.Offer(22, offer, build).Any(value => value.Id == definition.Id), Is.False);
            }
        }

        [Test]
        public void SaveData_RoundTripsWithoutAssetReferences()
        {
            string directory = Path.Combine(Path.GetTempPath(), "crownfall-tests-" + Guid.NewGuid().ToString("N"));
            try
            {
                var service = new CrownfallSaveService(directory);
                CrownfallSaveData data = CrownfallSaveData.CreateDefault();
                data.lastSeed = 9090;
                data.runsCompleted = 3;
                data.settings.screenShake = 0.25f;
                service.Save(data);
                CrownfallSaveData loaded = service.Load();
                Assert.That(loaded.lastSeed, Is.EqualTo(9090));
                Assert.That(loaded.runsCompleted, Is.EqualTo(3));
                Assert.That(loaded.settings.screenShake, Is.EqualTo(0.25f).Within(0.001f));
            }
            finally
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, true);
            }
        }

        [Test]
        public void SaveData_MalformedFileRecoversToDefaults()
        {
            string directory = Path.Combine(Path.GetTempPath(), "crownfall-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var service = new CrownfallSaveService(directory);
                File.WriteAllText(service.SavePath, "{ definitely not json");
                CrownfallSaveData loaded = service.Load();
                Assert.That(loaded.version, Is.EqualTo(CrownfallSaveData.CurrentVersion));
                Assert.That(loaded.settings, Is.Not.Null);
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void SaveData_VersionTwoMigratesMusicVolumeWithoutDiscardingProgress()
        {
            string directory = Path.Combine(Path.GetTempPath(), "crownfall-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                var service = new CrownfallSaveService(directory);
                File.WriteAllText(service.SavePath, "{\"version\":2,\"runsCompleted\":4,\"settings\":{\"masterVolume\":0.4,\"sfxVolume\":0.6,\"screenShake\":0.2}}");
                CrownfallSaveData loaded = service.Load();
                Assert.That(loaded.version, Is.EqualTo(CrownfallSaveData.CurrentVersion));
                Assert.That(loaded.runsCompleted, Is.EqualTo(4));
                Assert.That(loaded.settings.musicVolume, Is.EqualTo(0.75f).Within(0.001f));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void EnemyDecisions_DistinguishAllFourArchetypes()
        {
            Assert.That(EnemyDecisionModel.Evaluate(EnemyArchetype.Warrior, 5f, true, false, true, 1f), Is.EqualTo(EnemyDecision.Pursue));
            Assert.That(EnemyDecisionModel.Evaluate(EnemyArchetype.Archer, 2f, true, false, true, 1f), Is.EqualTo(EnemyDecision.Retreat));
            Assert.That(EnemyDecisionModel.Evaluate(EnemyArchetype.Lancer, 5f, true, false, true, 1f), Is.EqualTo(EnemyDecision.Charge));
            Assert.That(EnemyDecisionModel.Evaluate(EnemyArchetype.Monk, 5f, true, true, true, 1f), Is.EqualTo(EnemyDecision.Heal));
        }

        [Test]
        public void EncounterTracker_PendingSpawnsPreventPrematureClear()
        {
            var tracker = new EncounterTracker();
            tracker.BeginWave(3, 2, false);
            Assert.That(tracker.CanClearWave, Is.False);
            tracker.ResolveSpawn(true);
            tracker.FinishWaveSpawnSequence();
            Assert.That(tracker.PendingSpawns, Is.EqualTo(1));
            Assert.That(tracker.CanClearWave, Is.False);
            tracker.ResolveSpawn(false);
            tracker.EnemyRemoved();
            Assert.That(tracker.CanClearWave, Is.True);
        }

        [Test]
        public void EncounterTracker_OnlyOneInterWaveTransitionCanBeClaimed()
        {
            var tracker = new EncounterTracker();
            tracker.BeginWave(1, 1, false);
            tracker.ResolveSpawn(true);
            tracker.FinishWaveSpawnSequence();
            tracker.EnemyRemoved();
            Assert.That(tracker.TryBeginInterWave(), Is.True);
            Assert.That(tracker.TryBeginInterWave(), Is.False);
        }

        [Test]
        public void EncounterTracker_FailedCreationAndUnexpectedDestructionDoNotSoftLock()
        {
            var failed = new EncounterTracker();
            failed.BeginWave(2, 1, false);
            failed.ResolveSpawn(false);
            failed.FinishWaveSpawnSequence();
            Assert.That(failed.CanClearWave, Is.True);

            var destroyed = new EncounterTracker();
            destroyed.BeginWave(3, 1, false);
            destroyed.ResolveSpawn(true);
            destroyed.FinishWaveSpawnSequence();
            destroyed.EnemyRemoved();
            Assert.That(destroyed.CanClearWave, Is.True);
        }

        [Test]
        public void EncounterTracker_BossDeathCommitsVictoryOnce()
        {
            var tracker = new EncounterTracker();
            tracker.BeginWave(5, 1, true);
            tracker.ResolveSpawn(true);
            tracker.FinishWaveSpawnSequence();
            tracker.EnemyRemoved(true);
            Assert.That(tracker.TryCommitBossVictory(), Is.True);
            Assert.That(tracker.TryCommitBossVictory(), Is.False);
            Assert.That(tracker.IsComplete, Is.True);
        }

        [Test]
        public void UnitVisual_LoopRequestDoesNotRestartSameStateEveryFrame()
        {
            var gameObject = new GameObject("Visual Test", typeof(SpriteRenderer), typeof(Animator), typeof(UnitVisualController));
            try
            {
                UnitVisualController visual = gameObject.GetComponent<UnitVisualController>();
                visual.Initialize(null, Color.white, false);
                Assert.That(visual.PlayLoop(TinySwordsAnimationId.Idle), Is.True);
                Assert.That(visual.PlayLoop(TinySwordsAnimationId.Idle), Is.False);
                Assert.That(visual.AnimatorPlayRequests, Is.EqualTo(1));
                visual.Replay(TinySwordsAnimationId.Attack1);
                Assert.That(visual.PlayLoop(TinySwordsAnimationId.Idle), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void AudioLibrary_ContainsEveryRequiredImportedMapping()
        {
            Assert.That(CrownfallAudioSetup.Validate(), Is.Empty);
            CrownfallAudioLibrary library = UnityEditor.AssetDatabase.LoadAssetAtPath<CrownfallAudioLibrary>(CrownfallAudioSetup.LibraryPath);
            Assert.That(library, Is.Not.Null);
            foreach (CrownfallSound sound in new[]
                     {
                         CrownfallSound.PlayerAttack, CrownfallSound.Impact, CrownfallSound.Block, CrownfallSound.Dash,
                         CrownfallSound.ArcherShot, CrownfallSound.Heal, CrownfallSound.PlayerDamage, CrownfallSound.EnemyDeath,
                         CrownfallSound.WaveStart, CrownfallSound.WaveClear, CrownfallSound.Victory
                     })
            {
                Assert.That(library.TryGetSound(sound, out AudioClip clip), Is.True, sound.ToString());
                Assert.That(clip, Is.Not.Null);
            }
        }

        [Test]
        public void RuntimeCatalogContract_IsIndependentFromEditorAssembly()
        {
            Assert.That(typeof(TinySwordsCatalog).Assembly.GetName().Name, Is.EqualTo("Crownfall.Runtime"));
            Assert.That(typeof(GameBootstrap).Assembly.GetReferencedAssemblies().Any(value => value.Name == "Crownfall.Editor"), Is.False);
        }
    }
}
