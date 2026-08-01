using System;
using System.Collections;
using System.Linq;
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
        public IEnumerator NaturalFiveWaveRun_ReachesVictoryWithoutForceComplete()
        {
            int completedBefore = GameBootstrap.Instance.SaveData.runsCompleted;
            GameBootstrap.Instance.StartNewRun(24680);
            GameBootstrap.Instance.Player.SetInvulnerable(90f);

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
                    UpgradeDefinition boon = UpgradeCatalog.All.First(value =>
                        GameBootstrap.Instance.PlayerBuild.GetRank(value.Id) < value.MaximumRank);
                    GameBootstrap.Instance.SelectUpgrade(boon.Id);
                    yield return WaitUntil(() => GameBootstrap.Instance.CurrentEncounter.CurrentWave == wave + 1, 5f,
                        $"Wave {wave + 1} did not start after selecting a boon.");
                }
            }

            yield return WaitUntil(() => GameBootstrap.Instance.State == GameState.Results, 6f, "Boss death did not reach results.");
            Assert.That(GameBootstrap.Instance.UI.ActiveScreenName, Is.EqualTo("Victory"));
            Assert.That(GameBootstrap.Instance.SaveData.runsCompleted, Is.EqualTo(completedBefore + 1));
            Assert.That(GameBootstrap.Instance.CurrentEncounter.CompletionCommitted, Is.True);
            Assert.That(GameBootstrap.Instance.CurrentEncounter.Enemies, Is.Empty);
            Assert.That(UnityEngine.Object.FindObjectsByType<Text>().Any(value => value.text == "VIEW SOURCE ON GITHUB"), Is.True);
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
