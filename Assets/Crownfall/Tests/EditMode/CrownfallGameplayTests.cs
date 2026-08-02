using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Crownfall.Editor;
using Crownfall.Editor.Build;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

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
        public void ArenaContainment_AlwaysReturnsPointInsideSafeBoundsAndRespectsRadius()
        {
            ArenaRuntime arena = CreateArenaRuntime(410);
            try
            {
                Vector2 small = arena.ConstrainActorPosition(new Vector2(100f, -100f), 0.2f);
                Vector2 large = arena.ConstrainActorPosition(new Vector2(100f, -100f), 0.8f);
                Assert.That(arena.IsActorSafelyInside(small, 0.2f), Is.True);
                Assert.That(arena.IsActorSafelyInside(large, 0.8f), Is.True);
                Assert.That(large.x, Is.LessThan(small.x));
                Assert.That(large.y, Is.GreaterThan(small.y));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(arena.gameObject);
            }
        }

        [Test]
        public void ArenaContainment_OutsideRecoveryReturnsNearestSafeWalkablePosition()
        {
            ArenaRuntime arena = CreateArenaRuntime(411);
            try
            {
                Vector2 recovered = arena.RecoverActorPosition(new Vector2(500f, 500f), 0.48f);
                Assert.That(arena.IsActorSafelyInside(recovered, 0.48f), Is.True);
                Assert.That(arena.IsWalkablePosition(recovered), Is.True);
                Assert.That(recovered, Is.Not.EqualTo(arena.PlayerSpawn));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(arena.gameObject);
            }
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
        public void UpgradeOffers_FirstScreenContainsThreeUniqueUnownedActiveBoons()
        {
            var build = new PlayerBuild();
            UpgradeDefinition[] offers = UpgradeCatalog.Offer(new BoonOfferContext(71, 0, build, null, Array.Empty<UpgradeId>())).ToArray();
            Assert.That(offers, Has.Length.EqualTo(3));
            Assert.That(offers.Select(value => value.Id).Distinct().Count(), Is.EqualTo(3));
            Assert.That(offers.All(value => value.IsActive && build.GetRank(value.Id) == 0), Is.True);
        }

        [Test]
        public void UpgradeOffers_NeverContainBattleMendOrDuplicates()
        {
            var build = new PlayerBuild();
            var progression = new BoonProgression();
            for (int offerIndex = 0; offerIndex < 20; offerIndex++)
            {
                IReadOnlyList<UpgradeDefinition> offers = UpgradeCatalog.Offer(new BoonOfferContext(
                    22, offerIndex, build, progression.MostRecentlySelected, progression.SelectionHistory));
                Assert.That(offers.Any(value => value.Id == UpgradeId.BattleMend), Is.False);
                Assert.That(offers.Select(value => value.Id).Distinct().Count(), Is.EqualTo(offers.Count));
            }
        }

        [Test]
        public void UpgradeCatalog_UsesRankTwoStandardCapsAndRankOneTransformativeCaps()
        {
            UpgradeDefinition[] standard = UpgradeCatalog.Active
                .Where(value => value.Id != UpgradeId.PhantomDash && value.Id != UpgradeId.RoyalEcho)
                .ToArray();
            Assert.That(standard, Is.Not.Empty);
            Assert.That(standard.All(value => value.MaximumRank == 2), Is.True);
            Assert.That(UpgradeCatalog.Get(UpgradeId.PhantomDash).MaximumRank, Is.EqualTo(1));
            Assert.That(UpgradeCatalog.Get(UpgradeId.RoyalEcho).MaximumRank, Is.EqualTo(1));
            Assert.That(UpgradeCatalog.Get(UpgradeId.BattleMend).IsActive, Is.False);
        }

        [Test]
        public void UpgradeOffers_GuaranteeMostRecentIncompleteBoon()
        {
            var build = new PlayerBuild();
            var progression = new BoonProgression();
            UpgradeCatalog.Apply(build, UpgradeId.SharpEdge);
            progression.RecordSelection(UpgradeId.SharpEdge);
            IReadOnlyList<UpgradeDefinition> offers = UpgradeCatalog.Offer(new BoonOfferContext(
                71, 1, build, progression.MostRecentlySelected, progression.SelectionHistory));
            Assert.That(offers[0].Id, Is.EqualTo(UpgradeId.SharpEdge));
        }

        [Test]
        public void UpgradeOffers_RemoveMaximizedBoonsAndPreferAnotherOwnedIncompleteBoon()
        {
            var build = new PlayerBuild();
            var progression = new BoonProgression();
            UpgradeCatalog.Apply(build, UpgradeId.SharpEdge);
            progression.RecordSelection(UpgradeId.SharpEdge);
            UpgradeCatalog.Apply(build, UpgradeId.Momentum);
            progression.RecordSelection(UpgradeId.Momentum);
            IReadOnlyList<UpgradeDefinition> progressionOffer = UpgradeCatalog.Offer(new BoonOfferContext(
                71, 2, build, progression.MostRecentlySelected, progression.SelectionHistory));
            Assert.That(progressionOffer.Take(2).Select(value => value.Id),
                Is.EqualTo(new[] { UpgradeId.Momentum, UpgradeId.SharpEdge }));

            UpgradeCatalog.Apply(build, UpgradeId.Momentum);
            progression.RecordSelection(UpgradeId.Momentum);
            IReadOnlyList<UpgradeDefinition> afterMaximum = UpgradeCatalog.Offer(new BoonOfferContext(
                71, 3, build, progression.MostRecentlySelected, progression.SelectionHistory));
            Assert.That(afterMaximum.Any(value => value.Id == UpgradeId.Momentum), Is.False);
            Assert.That(afterMaximum[0].Id, Is.EqualTo(UpgradeId.SharpEdge));
            Assert.Throws<InvalidOperationException>(() => UpgradeCatalog.Apply(build, UpgradeId.Momentum));
        }

        [Test]
        public void UpgradeOffers_SameSeedAndSelectionHistoryAreReproducible()
        {
            var firstBuild = new PlayerBuild();
            var secondBuild = new PlayerBuild();
            var firstProgression = new BoonProgression();
            var secondProgression = new BoonProgression();
            foreach (UpgradeId id in new[] { UpgradeId.SharpEdge, UpgradeId.Momentum })
            {
                UpgradeCatalog.Apply(firstBuild, id);
                UpgradeCatalog.Apply(secondBuild, id);
                firstProgression.RecordSelection(id);
                secondProgression.RecordSelection(id);
            }
            UpgradeId[] first = UpgradeCatalog.Offer(new BoonOfferContext(
                919, 2, firstBuild, firstProgression.MostRecentlySelected, firstProgression.SelectionHistory)).Select(value => value.Id).ToArray();
            UpgradeId[] second = UpgradeCatalog.Offer(new BoonOfferContext(
                919, 2, secondBuild, secondProgression.MostRecentlySelected, secondProgression.SelectionHistory)).Select(value => value.Id).ToArray();
            Assert.That(first, Is.EqualTo(second));
        }

        [Test]
        public void FourBoonSelections_SpendExactlyFourPointsAndSupportCoherentBuilds()
        {
            var variedBuild = new PlayerBuild();
            var variedProgression = new BoonProgression();
            for (int offerIndex = 0; offerIndex < 4; offerIndex++)
            {
                IReadOnlyList<UpgradeDefinition> offers = UpgradeCatalog.Offer(new BoonOfferContext(
                    1357, offerIndex, variedBuild, variedProgression.MostRecentlySelected, variedProgression.SelectionHistory));
                UpgradeDefinition choice = offers.First(value => variedBuild.GetRank(value.Id) == 0);
                UpgradeCatalog.Apply(variedBuild, choice.Id);
                variedProgression.RecordSelection(choice.Id);
            }
            Assert.That(variedProgression.PointsSpent, Is.EqualTo(4));
            Assert.That(variedBuild.GetOwned().Values.Sum(), Is.EqualTo(4));
            Assert.That(variedBuild.GetOwned().Count, Is.EqualTo(4));

            var focusedBuild = new PlayerBuild();
            var focusedProgression = new BoonProgression();
            UpgradeId? current = null;
            for (int offerIndex = 0; offerIndex < 4; offerIndex++)
            {
                IReadOnlyList<UpgradeDefinition> offers = UpgradeCatalog.Offer(new BoonOfferContext(
                    2468, offerIndex, focusedBuild, focusedProgression.MostRecentlySelected, focusedProgression.SelectionHistory));
                UpgradeDefinition choice = current.HasValue && offers.Any(value => value.Id == current.Value)
                    ? offers.First(value => value.Id == current.Value)
                    : offers.First(value => value.MaximumRank == 2 && focusedBuild.GetRank(value.Id) == 0);
                UpgradeCatalog.Apply(focusedBuild, choice.Id);
                focusedProgression.RecordSelection(choice.Id);
                current = focusedBuild.GetRank(choice.Id) < choice.MaximumRank ? choice.Id : null;
            }
            Assert.That(focusedProgression.PointsSpent, Is.EqualTo(4));
            Assert.That(focusedBuild.GetOwned().Values.OrderByDescending(value => value), Is.EqualTo(new[] { 2, 2 }));
        }

        [Test]
        public void UpgradeOffers_NeverPresentRankAboveDefinitionMaximum()
        {
            var build = new PlayerBuild();
            var progression = new BoonProgression();
            for (int offerIndex = 0; offerIndex < 4; offerIndex++)
            {
                IReadOnlyList<UpgradeDefinition> offers = UpgradeCatalog.Offer(new BoonOfferContext(
                    9876, offerIndex, build, progression.MostRecentlySelected, progression.SelectionHistory));
                Assert.That(offers.All(value => build.GetRank(value.Id) + 1 <= value.MaximumRank), Is.True);
                UpgradeDefinition choice = offers[offerIndex % offers.Count];
                UpgradeCatalog.Apply(build, choice.Id);
                progression.RecordSelection(choice.Id);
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
        public void WebGLSaveBackend_RoundTripsTheSharedSchema()
        {
            var backend = new MemorySaveBackend();
            var service = new CrownfallSaveService(backend);
            CrownfallSaveData data = CrownfallSaveData.CreateDefault();
            data.lastSeed = 4444;
            data.runsCompleted = 7;
            service.Save(data);

            Assert.That(backend.Json, Does.Contain($"\"version\": {CrownfallSaveData.CurrentVersion}"));
            CrownfallSaveData loaded = service.Load();
            Assert.That(loaded.lastSeed, Is.EqualTo(4444));
            Assert.That(loaded.runsCompleted, Is.EqualTo(7));
        }

        [Test]
        public void WebGLSaveBackend_MalformedDataRecoversAndVersionTwoMigrates()
        {
            var backend = new MemorySaveBackend { Json = "{ malformed" };
            var service = new CrownfallSaveService(backend);
            Assert.That(service.Load().version, Is.EqualTo(CrownfallSaveData.CurrentVersion));

            backend.Json = "{\"version\":2,\"runsCompleted\":5,\"settings\":{\"masterVolume\":0.4,\"sfxVolume\":0.6}}";
            CrownfallSaveData migrated = service.Load();
            Assert.That(migrated.version, Is.EqualTo(CrownfallSaveData.CurrentVersion));
            Assert.That(migrated.runsCompleted, Is.EqualTo(5));
            Assert.That(migrated.settings.musicVolume, Is.EqualTo(0.75f).Within(0.001f));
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

        [Test]
        public void BossHealthFormatting_ProducesClampedCurrentAndMaximumValues()
        {
            Assert.That(CrownfallUI.FormatBossHealth(602.2f, 620f), Is.EqualTo("603 / 620"));
            Assert.That(CrownfallUI.FormatBossHealth(-4f, 0f), Is.EqualTo("0 / 1"));
            Assert.That(CrownfallUI.FormatBossHealth(900f, 818.4f), Is.EqualTo("819 / 819"));
        }

        [Test]
        public void PlatformPolicy_WebGLHidesQuitAndTargetsSixtyFps()
        {
            Assert.That(CrownfallPlatform.ShowsQuitButton(RuntimePlatform.WebGLPlayer), Is.False);
            Assert.That(CrownfallPlatform.ShowsQuitButton(RuntimePlatform.WindowsPlayer), Is.True);
            Assert.That(CrownfallPlatform.ShowsQuitButton(RuntimePlatform.WindowsEditor), Is.True);
            Assert.That(CrownfallPlatform.TargetFrameRate(RuntimePlatform.WebGLPlayer), Is.EqualTo(60));
            Assert.That(CrownfallPlatform.TargetFrameRate(RuntimePlatform.WindowsPlayer), Is.EqualTo(120));
        }

        [Test]
        public void WebGLBuildPaths_AreStableAndIndexIsAtBuildRoot()
        {
            Assert.That(CrownfallBuild.WebGLOutputDirectory, Is.EqualTo("Builds/WebGL/Crownfall"));
            Assert.That(CrownfallBuild.WebGLIndexPath, Is.EqualTo("Builds/WebGL/Crownfall/index.html"));
            Assert.That(CrownfallWebGLRelease.PackagePath,
                Is.EqualTo("Releases/Crownfall-WebGL-v0.1.2-itchfix.zip"));
        }

        [Test]
        public void WebGLPlayerSettings_ApplyAndRestoreWithoutChangingWindowsGraphics()
        {
            GraphicsDeviceType[] windowsBefore = PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64);
            string productBefore = PlayerSettings.productName;
            bool threadsBefore = PlayerSettings.WebGL.threadsSupport;
            using (CrownfallBuild.ApplyWebGLPlayerSettings())
            {
                Assert.That(PlayerSettings.productName, Is.EqualTo("Crownfall"));
                Assert.That(PlayerSettings.defaultWebScreenWidth, Is.EqualTo(960));
                Assert.That(PlayerSettings.defaultWebScreenHeight, Is.EqualTo(540));
                Assert.That(PlayerSettings.WebGL.threadsSupport, Is.False);
                Assert.That(PlayerSettings.WebGL.compressionFormat, Is.EqualTo(WebGLCompressionFormat.Disabled));
                Assert.That(PlayerSettings.WebGL.decompressionFallback, Is.False);
                Assert.That(PlayerSettings.WebGL.dataCaching, Is.True);
                Assert.That(PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64), Is.EqualTo(windowsBefore));
            }
            Assert.That(PlayerSettings.productName, Is.EqualTo(productBefore));
            Assert.That(PlayerSettings.WebGL.threadsSupport, Is.EqualTo(threadsBefore));
            Assert.That(PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64), Is.EqualTo(windowsBefore));
        }

        [Test]
        public void WebGLValidation_RejectsMissingReferencedBuildFile()
        {
            string directory = Path.Combine(Path.GetTempPath(), "crownfall-webgl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllText(Path.Combine(directory, "index.html"),
                    "<script>var buildUrl = \"Build\"; var loaderUrl = buildUrl + \"/missing.loader.js\";</script>");
                Assert.That(CrownfallWebGLRelease.ValidateBuildDirectory(directory),
                    Has.Some.Contains("missing file"));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        [Test]
        public void WebGLValidation_RejectsZipWithoutRootIndex()
        {
            string zipPath = Path.Combine(Path.GetTempPath(), "crownfall-webgl-" + Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                using (FileStream stream = File.Create(zipPath))
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    archive.CreateEntry("Crownfall/index.html");
                    archive.CreateEntry("Crownfall/Build/Crownfall.loader.js");
                }
                Assert.That(CrownfallWebGLRelease.ValidateZipRoot(zipPath),
                    Has.Some.Contains("at its root"));
            }
            finally
            {
                if (File.Exists(zipPath)) File.Delete(zipPath);
            }
        }

        [Test]
        public void WebGLValidation_AcceptsExactPortableBuildPaths()
        {
            WithWebGLZip(
                new[]
                {
                    "Build/Crownfall.loader.js",
                    "Build/Crownfall.framework.js",
                    "Build/Crownfall.data",
                    "Build/Crownfall.wasm"
                },
                null,
                errors => Assert.That(errors, Is.Empty));
        }

        [Test]
        public void WebGLValidation_RejectsBackslashBuildPath()
        {
            WithWebGLZip(
                new[]
                {
                    "Build\\Crownfall.loader.js",
                    "Build/Crownfall.framework.js",
                    "Build/Crownfall.data",
                    "Build/Crownfall.wasm"
                },
                null,
                errors => Assert.That(errors, Has.Some.Contains("separators")));
        }

        [Test]
        public void WebGLValidation_RejectsFlattenedBuildPath()
        {
            WithWebGLZip(
                new[]
                {
                    "Crownfall.loader.js",
                    "Build/Crownfall.framework.js",
                    "Build/Crownfall.data",
                    "Build/Crownfall.wasm"
                },
                null,
                errors => Assert.That(errors, Has.Some.Contains("location")));
        }

        [Test]
        public void WebGLValidation_RejectsCaseMismatch()
        {
            WithWebGLZip(
                new[]
                {
                    "build/Crownfall.loader.js",
                    "Build/Crownfall.framework.js",
                    "Build/Crownfall.data",
                    "Build/Crownfall.wasm"
                },
                null,
                errors => Assert.That(errors, Has.Some.Contains("capitalization")));
        }

        [TestCase("Build/Crownfall.framework.js")]
        [TestCase("Build/Crownfall.data")]
        [TestCase("Build/Crownfall.wasm")]
        public void WebGLValidation_RejectsMissingRequiredBuildArtifact(string missingPath)
        {
            string[] entries =
            {
                "Build/Crownfall.loader.js",
                "Build/Crownfall.framework.js",
                "Build/Crownfall.data",
                "Build/Crownfall.wasm"
            };
            WithWebGLZip(
                entries.Where(entry => entry != missingPath).ToArray(),
                null,
                errors => Assert.That(errors, Has.Some.Contains("Expected archive path '" + missingPath + "'")));
        }

        [Test]
        public void WebGLValidation_AcceptsReferencedPosixNestedPath()
        {
            WithWebGLZip(
                new[]
                {
                    "Build/Crownfall.loader.js",
                    "Build/Crownfall.framework.js",
                    "Build/Crownfall.data",
                    "Build/Crownfall.wasm",
                    "TemplateData/nested/site.css"
                },
                "<link href=\"TemplateData/nested/site.css\" rel=\"stylesheet\">",
                errors => Assert.That(errors, Is.Empty));
        }

        private static void WithWebGLZip(
            IEnumerable<string> assetEntries,
            string additionalHtml,
            Action<IReadOnlyList<string>> assertion)
        {
            string zipPath = Path.Combine(Path.GetTempPath(), "crownfall-webgl-" + Guid.NewGuid().ToString("N") + ".zip");
            try
            {
                using (FileStream stream = File.Create(zipPath))
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    ZipArchiveEntry index = archive.CreateEntry("index.html");
                    using (var writer = new StreamWriter(index.Open()))
                    {
                        writer.Write("<script>const buildUrl = \"Build\";" +
                                     "const loaderUrl = buildUrl + \"/Crownfall.loader.js\";" +
                                     "const config = { dataUrl: buildUrl + \"/Crownfall.data\", " +
                                     "frameworkUrl: buildUrl + \"/Crownfall.framework.js\", " +
                                     "codeUrl: buildUrl + \"/Crownfall.wasm\" };</script>" + additionalHtml);
                    }
                    foreach (string entry in assetEntries)
                    {
                        archive.CreateEntry(entry);
                    }
                }
                assertion(CrownfallWebGLRelease.ValidateZipRoot(zipPath));
            }
            finally
            {
                if (File.Exists(zipPath))
                {
                    File.Delete(zipPath);
                }
            }
        }

        private static ArenaRuntime CreateArenaRuntime(int seed)
        {
            RunNode node = RunPlan.Create(seed).Steps[0].Primary;
            return ArenaRuntime.Create(null, node);
        }

        private sealed class MemorySaveBackend : ICrownfallSaveBackend
        {
            public string Json { get; set; }
            public string Location => "memory:test";

            public bool TryRead(out string json)
            {
                json = Json;
                return Json != null;
            }

            public void Write(string json) => Json = json;
            public void Reset() => Json = null;
        }
    }
}
