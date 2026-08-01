using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Crownfall.Tests
{
    public sealed class CrownfallPlayModeSmokeTests
    {
        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("CrownfallBootstrap", LoadSceneMode.Single);
            yield return null;
            yield return null;
            Assert.That(GameBootstrap.Instance, Is.Not.Null);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            if (GameBootstrap.Instance != null)
            {
                Object.Destroy(GameBootstrap.Instance.gameObject);
            }
            if (EventSystem.current != null)
            {
                Object.Destroy(EventSystem.current.gameObject);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Bootstrap_ReachesTitleScreen()
        {
            yield return null;
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.Title));
            Assert.That(GameBootstrap.Instance.UI.ActiveScreenName, Is.EqualTo("Title"));
        }

        [UnityTest]
        public IEnumerator StartingRun_CreatesPlayerAndValidArena()
        {
            GameBootstrap.Instance.StartNewRun(12039);
            yield return null;
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.Gameplay));
            Assert.That(GameBootstrap.Instance.Player, Is.Not.Null);
            Assert.That(GameBootstrap.Instance.CurrentEncounter, Is.Not.Null);
            Assert.That(GameBootstrap.Instance.Player.IsAlive, Is.True);
        }

        [UnityTest]
        public IEnumerator BasicEncounter_CanStartAndCompleteReliably()
        {
            GameBootstrap.Instance.StartNewRun(4001);
            yield return new WaitForSeconds(0.2f);
            Assert.That(GameBootstrap.Instance.CurrentEncounter.Node.Encounter, Is.EqualTo(EncounterType.Elimination));
            GameBootstrap.Instance.DebugCompleteEncounter();
            yield return new WaitForSecondsRealtime(1.8f);
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.RouteChoice).Or.EqualTo(GameState.UpgradeSelection));
        }

        [UnityTest]
        public IEnumerator UpgradeSelection_PausesAndResumesGameplay()
        {
            GameBootstrap.Instance.StartNewRun(777);
            yield return null;
            GameBootstrap.Instance.RequestLevelUp();
            yield return null;
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.UpgradeSelection));
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            GameBootstrap.Instance.SelectUpgrade(UpgradeId.SharpEdge);
            yield return null;
            Assert.That(GameBootstrap.Instance.State, Is.EqualTo(GameState.Gameplay));
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(GameBootstrap.Instance.PlayerBuild.GetRank(UpgradeId.SharpEdge), Is.EqualTo(1));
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
    }
}
