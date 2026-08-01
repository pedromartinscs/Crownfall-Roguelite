using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Crownfall.Tests
{
    public sealed class CrownfallPlayModeSmokeTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            EncounterDirector.SetFastTimingsForTests(true);
            yield return SceneManager.LoadSceneAsync("CrownfallBootstrap", LoadSceneMode.Single);
            yield return null;
            yield return null;
            Assert.That(GameBootstrap.Instance, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            EncounterDirector.SetFastTimingsForTests(false);
            Time.timeScale = 1f;
            if (GameBootstrap.Instance != null)
            {
                UnityEngine.Object.Destroy(GameBootstrap.Instance.gameObject);
            }
            if (EventSystem.current != null)
            {
                UnityEngine.Object.Destroy(EventSystem.current.gameObject);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bootstrap_ReachesTitleWithImportedAudioLibrary()
        {
            yield return null;
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.Title));
            Assert.That(GameBootstrap.Instance.UI.ActiveScreenName, Is.EqualTo("Title"));
            Assert.That(GameBootstrap.Instance.Audio.Library, Is.Not.Null);
            Assert.That(GameBootstrap.Instance.Audio.CurrentMusic, Is.EqualTo(CrownfallMusic.Menu));
            Assert.That(GameBootstrap.Instance.Audio.UsesImportedClip(CrownfallSound.PlayerAttack), Is.True);
            Assert.That(GameBootstrap.Instance.Audio.UsesImportedClip(CrownfallSound.MenuMove), Is.False);
            Assert.DoesNotThrow(() => GameBootstrap.Instance.Audio.Play(CrownfallSound.MenuMove));
        }

        [UnityTest]
        public IEnumerator AudioFocusResumeHooks_DoNotDuplicateSelectedMusic()
        {
            yield return new WaitForSecondsRealtime(0.8f);
            CrownfallAudioService audio = GameBootstrap.Instance.Audio;
            audio.PlayMusic(CrownfallMusic.Menu);
            audio.HandleApplicationFocus(false);
            audio.HandleApplicationFocus(true);
            audio.HandleApplicationFocus(true);
            yield return null;

            Assert.That(audio.CurrentMusic, Is.EqualTo(CrownfallMusic.Menu));
            Assert.That(audio.PlayingMusicSourceCount, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator StartingSeededRun_CreatesOneArenaAndNonEmptyWave()
        {
            GameBootstrap.Instance.StartNewRun(12039);
            GameBootstrap.Instance.Player.SetInvulnerable(30f);
            yield return WaitUntil(() => ReadyToDefeatWave(1), 4f, "Wave 1 did not spawn.");
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.Gameplay));
            Assert.That(GameBootstrap.Instance.CurrentEncounter.Enemies.Count, Is.EqualTo(3));
            Assert.That(GameBootstrap.Instance.CurrentEncounter.Enemies.All(value => value.Archetype == EnemyArchetype.Warrior), Is.True);
            Assert.That(GameBootstrap.Instance.CurrentEncounter.WaveText, Does.Contain("WAVE 1 / 5"));
        }

        [UnityTest]
        public IEnumerator PauseAndResume_PreservesGameplay()
        {
            GameBootstrap.Instance.StartNewRun(777);
            yield return null;
            GameBootstrap.Instance.Pause();
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.Paused));
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            GameBootstrap.Instance.Resume();
            yield return null;
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.Gameplay));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator Defeat_ProducesStableResultsStateAndCanReturnToTitle()
        {
            GameBootstrap.Instance.StartNewRun(991);
            yield return null;
            GameBootstrap.Instance.EndRun(false, "Smoke test defeat");
            yield return null;
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.Results));
            Assert.That(GameBootstrap.Instance.UI.ActiveScreenName, Is.EqualTo("Defeat"));
            GameBootstrap.Instance.ReturnToTitle();
            yield return null;
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.Title));
        }

        [UnityTest]
        public IEnumerator ArcherMonkAndLancerRetreat_StayInsideAndSlideAlongBoundary()
        {
            GameBootstrap.Instance.StartNewRun(51001);
            GameBootstrap.Instance.Player.SetInvulnerable(20f);
            yield return WaitUntil(() => ReadyToDefeatWave(1), 4f, "Wave 1 did not spawn.");
            foreach (EnemyArchetype archetype in new[] { EnemyArchetype.Archer, EnemyArchetype.Monk, EnemyArchetype.Lancer })
            {
                int beforeCount = GameBootstrap.Instance.CurrentEncounter.Enemies.Count;
                GameBootstrap.Instance.DebugSpawnEnemy(archetype);
                yield return WaitUntil(() => GameBootstrap.Instance.CurrentEncounter.Enemies.Count > beforeCount, 2f,
                    archetype + " was not created.");
                EnemyController enemy = GameBootstrap.Instance.CurrentEncounter.Enemies.Last();
                ArenaRuntime arena = GameBootstrap.Instance.CurrentArena;
                float laneY = archetype == EnemyArchetype.Archer ? -2f : archetype == EnemyArchetype.Monk ? 0f : 2f;
                Vector2 edge = arena.ConstrainActorPosition(new Vector2(arena.WorldBounds.max.x + 5f, laneY), 0.32f);
                enemy.GetComponent<Rigidbody2D>().position = edge;
                GameBootstrap.Instance.Player.GetComponent<Rigidbody2D>().position = edge + (Vector2.left * 0.9f);
                SetPrivateField(enemy, "attackReadyAt", float.MaxValue);
                SetPrivateField(enemy, "nextDecisionAt", 0f);
                float initialY = edge.y;
                yield return new WaitForSeconds(0.8f);
                Assert.That(arena.IsActorSafelyInside(enemy.Position, 0.32f), Is.True, archetype + " escaped while retreating.");
                Assert.That(Mathf.Abs(enemy.Position.y - initialY), Is.GreaterThan(0.05f),
                    archetype + " did not reposition tangentially at the boundary.");
            }
        }

        [UnityTest]
        public IEnumerator EnemyKnockbackLancerChargeAndBossCharge_CannotEscapeArena()
        {
            GameBootstrap.Instance.StartNewRun(51002);
            GameBootstrap.Instance.Player.SetInvulnerable(20f);
            yield return WaitUntil(() => ReadyToDefeatWave(1), 4f, "Wave 1 did not spawn.");
            ArenaRuntime arena = GameBootstrap.Instance.CurrentArena;

            EnemyController knockbackTarget = GameBootstrap.Instance.CurrentEncounter.Enemies[0];
            Vector2 edge = arena.ConstrainActorPosition(new Vector2(arena.WorldBounds.max.x + 5f, -2f), 0.32f);
            knockbackTarget.GetComponent<Rigidbody2D>().position = edge;
            knockbackTarget.ReceiveHit(new CombatHit(1f, 80f, edge + Vector2.left, true));
            yield return new WaitForSeconds(0.3f);
            Assert.That(arena.IsActorSafelyInside(knockbackTarget.Position, 0.32f), Is.True);

            int beforeLancer = GameBootstrap.Instance.CurrentEncounter.Enemies.Count;
            GameBootstrap.Instance.DebugSpawnEnemy(EnemyArchetype.Lancer);
            yield return WaitUntil(() => GameBootstrap.Instance.CurrentEncounter.Enemies.Count > beforeLancer, 2f,
                "Lancer was not created.");
            EnemyController lancer = GameBootstrap.Instance.CurrentEncounter.Enemies.Last();
            Vector2 lancerStart = edge + (Vector2.left * 1.2f);
            lancer.GetComponent<Rigidbody2D>().position = lancerStart;
            GameBootstrap.Instance.Player.GetComponent<Rigidbody2D>().position = edge;
            lancer.StartCoroutine(InvokePrivateRoutine(lancer, "LancerCharge"));
            yield return new WaitForSeconds(1.55f);
            Assert.That(arena.IsActorSafelyInside(lancer.Position, 0.32f), Is.True);

            int beforeBoss = GameBootstrap.Instance.CurrentEncounter.Enemies.Count;
            GameBootstrap.Instance.DebugSpawnEnemy(EnemyArchetype.Usurper);
            yield return WaitUntil(() => GameBootstrap.Instance.CurrentEncounter.Enemies.Count > beforeBoss, 2f,
                "Usurper was not created.");
            EnemyController boss = GameBootstrap.Instance.CurrentEncounter.Enemies.Last();
            float bossRadius = 0.48f * 1.22f;
            Vector2 bossEdge = arena.ConstrainActorPosition(new Vector2(arena.WorldBounds.max.x + 5f, 2f), bossRadius);
            boss.GetComponent<Rigidbody2D>().position = bossEdge + (Vector2.left * 1.4f);
            GameBootstrap.Instance.Player.GetComponent<Rigidbody2D>().position = bossEdge;
            boss.StartCoroutine(InvokePrivateRoutine(boss, "BossCharge"));
            yield return new WaitForSeconds(1.65f);
            Assert.That(arena.IsActorSafelyInside(boss.Position, bossRadius), Is.True);
        }

        [UnityTest]
        public IEnumerator PlayerMovementDashKnockbackAndRecovery_CannotLeaveArena()
        {
            GameBootstrap.Instance.StartNewRun(51003);
            GameBootstrap.Instance.Player.SetInvulnerable(20f);
            yield return WaitUntil(() => ReadyToDefeatWave(1), 4f, "Wave 1 did not spawn.");
            PlayerController player = GameBootstrap.Instance.Player;
            ArenaRuntime arena = GameBootstrap.Instance.CurrentArena;
            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            Vector2 edge = arena.ConstrainActorPosition(new Vector2(arena.WorldBounds.max.x + 5f, 0f), 0.34f);

            body.position = edge;
            InvokePrivate(player, "MoveConstrained", edge + (Vector2.right * 20f));
            yield return new WaitForFixedUpdate();
            Assert.That(arena.IsActorSafelyInside(player.Position, 0.34f), Is.True, "Normal player movement escaped.");

            body.position = edge;
            SetPrivateField(player, "movement", Vector2.zero);
            SetPrivateField(player, "aim", Vector2.right);
            player.StartCoroutine(InvokePrivateRoutine(player, "Dash"));
            yield return new WaitForSeconds(0.35f);
            Assert.That(arena.IsActorSafelyInside(player.Position, 0.34f), Is.True, "Player dash escaped.");

            body.position = edge;
            player.StartCoroutine(InvokePrivateRoutine(player, "Knockback", edge + Vector2.left, 80f));
            yield return new WaitForSeconds(0.3f);
            Assert.That(arena.IsActorSafelyInside(player.Position, 0.34f), Is.True, "Player knockback escaped.");

            body.position = new Vector2(500f, 500f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(arena.IsActorSafelyInside(player.Position, 0.34f), Is.True, "Outside player was not recovered.");
            Assert.That(arena.IsWalkablePosition(player.Position), Is.True, "Player recovery was not walkable.");
        }

        [UnityTest]
        public IEnumerator InterWaveFlow_FullyHealsWavesOneThroughFourBeforeBoonButNotWaveFive()
        {
            GameBootstrap.Instance.StartNewRun(51004);
            for (int wave = 1; wave <= GauntletPlan.WaveCount; wave++)
            {
                yield return WaitUntil(() => ReadyToDefeatWave(wave), 5f, $"Wave {wave} did not spawn.");
                PlayerController player = GameBootstrap.Instance.Player;
                DamageResolution damage = player.ReceiveHit(new CombatHit(9f, 0f, player.Position + Vector2.left, true));
                Assert.That(damage.Outcome, Is.EqualTo(DamageOutcome.Damaged));
                Assert.That(player.Health, Is.LessThan(player.MaxHealth));
                foreach (EnemyController target in GameBootstrap.Instance.CurrentEncounter.Enemies.Where(value => value != null).ToArray())
                {
                    target.ReceiveHit(new CombatHit(100000f, 0f, player.Position, true));
                }

                if (wave < GauntletPlan.WaveCount)
                {
                    yield return WaitUntil(() => GameBootstrap.Instance.State == GameState.UpgradeSelection, 5f,
                        $"Wave {wave} did not present its boon.");
                    Assert.That(player.Health, Is.EqualTo(player.MaxHealth).Within(0.001f));
                    Assert.That(GameBootstrap.Instance.UI.ActiveScreenName, Is.EqualTo("Upgrade"));
                    GameBootstrap.Instance.SelectUpgrade(GameBootstrap.Instance.CurrentUpgradeOffers[0].Id);
                    yield return WaitUntil(() => GameBootstrap.Instance.CurrentEncounter.CurrentWave == wave + 1, 5f,
                        $"Wave {wave + 1} did not start.");
                }
            }
            yield return WaitUntil(() => GameBootstrap.Instance.State == GameState.Results, 6f, "Boss death did not reach results.");
            Assert.That(GameBootstrap.Instance.Player.Health, Is.LessThan(GameBootstrap.Instance.Player.MaxHealth),
                "Wave 5 incorrectly performed an inter-wave heal.");
        }

        [UnityTest]
        public IEnumerator PlayerMelee_ProductionOverlapDecreasesUsurperHealth()
        {
            yield return StartWaveOneAndSpawnUsurper(61001);
            EnemyController boss = GameBootstrap.Instance.CurrentEncounter.Enemies.Last(value => value.IsBoss);
            PlayerController player = GameBootstrap.Instance.Player;
            PreparePlayerAttackOverlap(player, boss);
            float healthBefore = boss.Health;
            float ratioBefore = boss.HealthRatio;

            player.StartCoroutine(InvokePrivateRoutine(player, "AttackCombo"));
            yield return new WaitForSeconds(0.75f);

            Assert.That(boss.Health, Is.LessThan(healthBefore), "The production melee overlap did not reach EnemyController.ReceiveHit.");
            Assert.That(boss.HealthRatio, Is.LessThan(ratioBefore));
        }

        [UnityTest]
        public IEnumerator CrownBurst_ProductionOverlapDecreasesUsurperHealth()
        {
            yield return StartWaveOneAndSpawnUsurper(61002);
            EnemyController boss = GameBootstrap.Instance.CurrentEncounter.Enemies.Last(value => value.IsBoss);
            PlayerController player = GameBootstrap.Instance.Player;
            PreparePlayerAttackOverlap(player, boss);
            float healthBefore = boss.Health;

            player.StartCoroutine(InvokePrivateRoutine(player, "Special"));
            yield return new WaitForSeconds(0.75f);

            Assert.That(boss.Health, Is.LessThan(healthBefore), "The production Crown Burst overlap did not damage the Usurper.");
        }

        [UnityTest]
        public IEnumerator BossHealthRatioAndHudFill_DecreaseTogether()
        {
            EnemyController boss = null;
            yield return AdvanceNaturallyToBoss(61003, value => boss = value);
            PlayerController player = GameBootstrap.Instance.Player;
            PreparePlayerAttackOverlap(player, boss);
            float ratioBefore = boss.HealthRatio;

            player.StartCoroutine(InvokePrivateRoutine(player, "AttackCombo"));
            yield return new WaitForSeconds(0.75f);
            yield return null;

            Assert.That(boss.HealthRatio, Is.LessThan(ratioBefore));
            Assert.That(GameBootstrap.Instance.UI.BossFillAmount, Is.EqualTo(boss.HealthRatio).Within(0.001f));
            Assert.That(GameBootstrap.Instance.UI.BossHealthLabel,
                Is.EqualTo(CrownfallUI.FormatBossHealth(boss.Health, boss.MaxHealth)));
        }

        [UnityTest]
        public IEnumerator UsurperPhaseTwo_InvulnerabilityExpiresAndBossRemainsDamageable()
        {
            yield return StartWaveOneAndSpawnUsurper(61004);
            EnemyController boss = GameBootstrap.Instance.CurrentEncounter.Enemies.Last(value => value.IsBoss);
            PlayerController player = GameBootstrap.Instance.Player;
            DamageResolution transitionHit = boss.ReceiveHit(
                new CombatHit(boss.MaxHealth * 0.51f, 0f, player.Position, true));
            Assert.That(transitionHit.Outcome, Is.EqualTo(DamageOutcome.Damaged));
            Assert.That(boss.BossPhase, Is.EqualTo(2));

            DamageResolution protectedHit = boss.ReceiveHit(new CombatHit(10f, 0f, player.Position, true));
            Assert.That(protectedHit.Outcome, Is.EqualTo(DamageOutcome.Ignored));
            yield return new WaitForSeconds(1.35f);

            PreparePlayerAttackOverlap(player, boss);
            float healthBefore = boss.Health;
            player.StartCoroutine(InvokePrivateRoutine(player, "Special"));
            yield return new WaitForSeconds(0.75f);
            Assert.That(boss.Health, Is.LessThan(healthBefore), "The Usurper stayed invulnerable after phase two began.");
        }

        [UnityTest]
        public IEnumerator UsurperDeath_WithPendingReinforcements_ReachesVictoryAndCleansHostiles()
        {
            EnemyController boss = null;
            yield return AdvanceNaturallyToBoss(61005, value => boss = value);
            int completedBefore = GameBootstrap.Instance.SaveData.runsCompleted;
            GameBootstrap.Instance.CurrentEncounter.SpawnBossReinforcements();
            boss.ReceiveHit(new CombatHit(100000f, 0f, GameBootstrap.Instance.Player.Position, true));

            yield return WaitUntil(() => GameBootstrap.Instance.State == GameState.Results, 6f,
                "Boss death with pending reinforcements did not reach results.");
            Assert.That(GameBootstrap.Instance.UI.ActiveScreenName, Is.EqualTo("Victory"));
            Assert.That(GameBootstrap.Instance.SaveData.runsCompleted, Is.EqualTo(completedBefore + 1));
            Assert.That(GameBootstrap.Instance.CurrentEncounter.CompletionCommitted, Is.True);
            Assert.That(GameBootstrap.Instance.CurrentEncounter.Enemies, Is.Empty);
            Assert.That(UnityEngine.Object.FindObjectsByType<Projectile>(), Is.Empty);
        }

        [UnityTest]
        public IEnumerator NaturalFiveWaveRun_ReachesVictoryWithoutForceComplete()
        {
            int completedBefore = GameBootstrap.Instance.SaveData.runsCompleted;
            GameBootstrap.Instance.StartNewRun(24680);
            GameBootstrap.Instance.Player.SetInvulnerable(90f);

            UpgradeId firstSelected = default;
            for (int wave = 1; wave <= GauntletPlan.WaveCount; wave++)
            {
                yield return WaitUntil(() => ReadyToDefeatWave(wave), 5f, $"Wave {wave} did not finish its real spawn sequence.");
                EncounterDirector encounter = GameBootstrap.Instance.CurrentEncounter;
                Assert.That(encounter.Enemies.Count, Is.GreaterThan(0), $"Wave {wave} was empty.");
                EnemyController[] targets = encounter.Enemies.Where(value => value != null).ToArray();
                foreach (EnemyController target in targets)
                {
                    target.ReceiveHit(new CombatHit(100000f, 0f, GameBootstrap.Instance.Player.Position, true));
                }

                if (wave < GauntletPlan.WaveCount)
                {
                    yield return WaitUntil(() => GameBootstrap.Instance.State == GameState.UpgradeSelection, 5f,
                        $"Wave {wave} did not reach its boon selection.");
                    Assert.That(GameBootstrap.Instance.State, Is.Not.EqualTo(GameState.RouteChoice));
                    Assert.That(GameBootstrap.Instance.CurrentUpgradeOffers.Count, Is.EqualTo(3));
                    UpgradeDefinition boon;
                    if (wave == 1)
                    {
                        boon = GameBootstrap.Instance.CurrentUpgradeOffers.First(value => value.MaximumRank == 2);
                        firstSelected = boon.Id;
                        Assert.That(GameBootstrap.Instance.CurrentUpgradeOffers.All(value =>
                            GameBootstrap.Instance.PlayerBuild.GetRank(value.Id) == 0), Is.True);
                    }
                    else if (wave == 2)
                    {
                        Assert.That(GameBootstrap.Instance.CurrentUpgradeOffers.Any(value => value.Id == firstSelected), Is.True);
                        boon = GameBootstrap.Instance.CurrentUpgradeOffers.First(value => value.Id == firstSelected);
                    }
                    else
                    {
                        boon = GameBootstrap.Instance.CurrentUpgradeOffers[0];
                    }
                    GameBootstrap.Instance.SelectUpgrade(boon.Id);
                    int pointsAfterSelection = GameBootstrap.Instance.BoonProgression.PointsSpent;
                    GameBootstrap.Instance.SelectUpgrade(boon.Id);
                    Assert.That(GameBootstrap.Instance.BoonProgression.PointsSpent, Is.EqualTo(pointsAfterSelection),
                        "A stale boon screen accepted the same card twice.");
                    yield return WaitUntil(() => GameBootstrap.Instance.CurrentEncounter.CurrentWave == wave + 1, 5f,
                        $"Wave {wave + 1} did not start after selecting a boon.");
                }
            }

            yield return WaitUntil(() => GameBootstrap.Instance.State == GameState.Results, 6f, "Boss death did not reach results.");
            Assert.That(GameBootstrap.Instance.UI.ActiveScreenName, Is.EqualTo("Victory"));
            Assert.That(GameBootstrap.Instance.SaveData.runsCompleted, Is.EqualTo(completedBefore + 1));
            Assert.That(GameBootstrap.Instance.CurrentEncounter.CompletionCommitted, Is.True);
            Assert.That(GameBootstrap.Instance.CurrentEncounter.Enemies, Is.Empty);
            Assert.That(GameBootstrap.Instance.BoonProgression.PointsSpent, Is.EqualTo(4));
            Assert.That(GameBootstrap.Instance.PlayerBuild.GetRank(firstSelected), Is.EqualTo(2));
            Assert.That(UnityEngine.Object.FindObjectsByType<Text>().Any(value => value.text == "VIEW SOURCE ON GITHUB"), Is.True);
        }

        private static IEnumerator InvokePrivateRoutine(object target, string methodName, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, methodName);
            return (IEnumerator)method.Invoke(target, arguments);
        }

        private static IEnumerator StartWaveOneAndSpawnUsurper(int seed)
        {
            GameBootstrap.Instance.StartNewRun(seed);
            GameBootstrap.Instance.Player.SetInvulnerable(30f);
            yield return WaitUntil(() => ReadyToDefeatWave(1), 4f, "Wave 1 did not spawn.");
            int countBefore = GameBootstrap.Instance.CurrentEncounter.Enemies.Count;
            GameBootstrap.Instance.DebugSpawnEnemy(EnemyArchetype.Usurper);
            yield return WaitUntil(() => GameBootstrap.Instance.CurrentEncounter.Enemies.Count > countBefore, 2f,
                "Usurper was not created.");
        }

        private static IEnumerator AdvanceNaturallyToBoss(int seed, Action<EnemyController> captureBoss)
        {
            GameBootstrap.Instance.StartNewRun(seed);
            GameBootstrap.Instance.Player.SetInvulnerable(90f);
            for (int wave = 1; wave < GauntletPlan.WaveCount; wave++)
            {
                yield return WaitUntil(() => ReadyToDefeatWave(wave), 5f, $"Wave {wave} did not spawn.");
                foreach (EnemyController target in GameBootstrap.Instance.CurrentEncounter.Enemies.Where(value => value != null).ToArray())
                {
                    target.ReceiveHit(new CombatHit(100000f, 0f, GameBootstrap.Instance.Player.Position, true));
                }
                yield return WaitUntil(() => GameBootstrap.Instance.State == GameState.UpgradeSelection, 5f,
                    $"Wave {wave} did not present its boon.");
                GameBootstrap.Instance.SelectUpgrade(GameBootstrap.Instance.CurrentUpgradeOffers[0].Id);
            }
            yield return WaitUntil(() => ReadyToDefeatWave(GauntletPlan.WaveCount) &&
                                          GameBootstrap.Instance.CurrentEncounter.Boss != null,
                5f, "The production Usurper wave did not spawn.");
            captureBoss(GameBootstrap.Instance.CurrentEncounter.Boss);
        }

        private static void PreparePlayerAttackOverlap(PlayerController player, EnemyController boss)
        {
            boss.StopAllCoroutines();
            SetPrivateField(boss, "acting", true);
            Vector2 playerPosition = GameBootstrap.Instance.CurrentArena.PlayerSpawn;
            player.GetComponent<Rigidbody2D>().position = playerPosition;
            boss.GetComponent<Rigidbody2D>().position = playerPosition + Vector2.right;
            SetPrivateField(player, "aim", Vector2.right);
            Physics2D.SyncTransforms();
        }

        private static void InvokePrivate(object target, string methodName, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, arguments);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static bool ReadyToDefeatWave(int wave)
        {
            EncounterDirector encounter = GameBootstrap.Instance?.CurrentEncounter;
            return GameBootstrap.Instance != null && GameBootstrap.Instance.State == GameState.Gameplay &&
                   encounter != null && encounter.CurrentWave == wave && !encounter.IsSpawnSequenceActive &&
                   encounter.PendingSpawns == 0 && encounter.Enemies.Any(value => value != null);
        }

        private static IEnumerator WaitUntil(Func<bool> condition, float timeout, string failure)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.That(condition(), Is.True, failure);
        }
    }
}
