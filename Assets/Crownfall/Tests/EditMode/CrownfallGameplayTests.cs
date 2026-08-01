using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Crownfall.Tests
{
    public sealed class CrownfallGameplayTests
    {
        [Test]
        public void RunPlan_SameSeedProducesIdenticalRoutes()
        {
            RunPlan first = RunPlan.Create(314159);
            RunPlan second = RunPlan.Create(314159);
            Assert.That(first.Steps.Count, Is.EqualTo(9));
            for (int index = 0; index < first.Steps.Count; index++)
            {
                Assert.That(first.Steps[index].Primary, Is.EqualTo(second.Steps[index].Primary));
                Assert.That(first.Steps[index].Alternate, Is.EqualTo(second.Steps[index].Alternate));
            }
        }

        [Test]
        public void RunPlan_ContainsThreeRegionsEliteAndBoss()
        {
            RunPlan plan = RunPlan.Create(9);
            Assert.That(plan.Steps.Select(value => value.Primary.Region).Distinct().Count(), Is.EqualTo(3));
            Assert.That(plan.Steps.Any(value => value.Primary.Elite), Is.True);
            Assert.That(plan.Steps[^1].Primary.Encounter, Is.EqualTo(EncounterType.Boss));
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
        public void EnemyDecisions_DistinguishAllFourArchetypes()
        {
            Assert.That(EnemyDecisionModel.Evaluate(EnemyArchetype.Warrior, 5f, true, false, true, 1f), Is.EqualTo(EnemyDecision.Pursue));
            Assert.That(EnemyDecisionModel.Evaluate(EnemyArchetype.Archer, 2f, true, false, true, 1f), Is.EqualTo(EnemyDecision.Retreat));
            Assert.That(EnemyDecisionModel.Evaluate(EnemyArchetype.Lancer, 5f, true, false, true, 1f), Is.EqualTo(EnemyDecision.Charge));
            Assert.That(EnemyDecisionModel.Evaluate(EnemyArchetype.Monk, 5f, true, true, true, 1f), Is.EqualTo(EnemyDecision.Heal));
        }

        [Test]
        public void EncounterTracker_CompletionRulesCannotSoftLock()
        {
            var elimination = new EncounterTracker(EncounterType.Elimination, 1, 0, 0f);
            elimination.WaveStarted();
            elimination.EnemySpawned();
            elimination.EnemyRemoved();
            Assert.That(elimination.IsComplete, Is.True);

            var siege = new EncounterTracker(EncounterType.Siege, 2, 1, 0f);
            siege.EnemySpawned();
            siege.ObjectiveDestroyed();
            Assert.That(siege.IsComplete, Is.True);

            var survival = new EncounterTracker(EncounterType.Survival, 3, 0, 1f);
            survival.EnemySpawned();
            survival.Tick(1f);
            Assert.That(survival.IsComplete, Is.True);
        }

        [Test]
        public void RuntimeCatalogContract_IsIndependentFromEditorAssembly()
        {
            Assert.That(typeof(TinySwordsCatalog).Assembly.GetName().Name, Is.EqualTo("Crownfall.Runtime"));
            Assert.That(typeof(GameBootstrap).Assembly.GetReferencedAssemblies().Any(value => value.Name == "Crownfall.Editor"), Is.False);
        }
    }
}
