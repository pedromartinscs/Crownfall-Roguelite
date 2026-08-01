using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crownfall
{
    public enum GameState
    {
        Boot,
        SetupError,
        Title,
        Gameplay,
        Paused,
        UpgradeSelection,
        RouteChoice,
        Results
    }

    public readonly struct RunResult
    {
        public int Seed { get; }
        public float DurationSeconds { get; }
        public int EnemiesDefeated { get; }
        public int EncountersCleared { get; }
        public int Score { get; }
        public string Message { get; }

        public RunResult(int seed, float durationSeconds, int enemiesDefeated, int encountersCleared, int score, string message)
        {
            Seed = seed;
            DurationSeconds = durationSeconds;
            EnemiesDefeated = enemiesDefeated;
            EncountersCleared = encountersCleared;
            Score = score;
            Message = message ?? string.Empty;
        }
    }

    public sealed class GameBootstrap : MonoBehaviour
    {
        private const string CatalogResourceName = "TinySwordsCatalog";
        private CrownfallSaveService saveService;
        private RunSession session;
        private ArenaRuntime arena;
        private EncounterDirector encounter;
        private RunNode currentNode;
        private float runStartedAt;
        private int runEnemiesDefeated;
        private int runScore;
        private int combatRoll;
        private int upgradeOfferIndex;
        private int pendingLevelUps;
        private bool upgradeAfterEncounter;
        private bool tutorialAcknowledgedThisRun;
        private bool ending;

        public static GameBootstrap Instance { get; private set; }
        public GameState State { get; private set; } = GameState.Boot;
        public TinySwordsCatalog Catalog { get; private set; }
        public CrownfallSaveData SaveData { get; private set; }
        public ProceduralAudio Audio { get; private set; }
        public CrownfallUI UI { get; private set; }
        public CrownfallCamera Camera { get; private set; }
        public PlayerController Player { get; private set; }
        public PlayerBuild PlayerBuild { get; private set; }
        public int CurrentSeed => session?.Plan.Seed ?? SaveData?.lastSeed ?? 0;
        public EncounterDirector CurrentEncounter => encounter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrapExists()
        {
            if (FindAnyObjectByType<GameBootstrap>() == null)
            {
                new GameObject("Crownfall Bootstrap").AddComponent<GameBootstrap>();
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 120;
            saveService = new CrownfallSaveService();
            SaveData = saveService.Load();
            ApplyDisplaySettings();
            Catalog = Resources.Load<TinySwordsCatalog>(CatalogResourceName);
            Audio = new GameObject("Procedural Audio").AddComponent<ProceduralAudio>();
            Audio.transform.SetParent(transform, false);
            Audio.Initialize(SaveData.settings);
            UI = new GameObject("Interface").AddComponent<CrownfallUI>();
            UI.transform.SetParent(transform, false);
            UI.Initialize(this, Catalog, SaveData);
        }

        private void Start()
        {
            if (Catalog == null)
            {
                State = GameState.SetupError;
                UI.ShowSetupError();
                return;
            }
            if (TryGetCommandLineSeed(out int seed))
            {
                Debug.Log("Crownfall standalone QA seed: " + seed);
                StartNewRun(seed);
            }
            else
            {
                ReturnToTitle();
            }
        }

        private void Update()
        {
            if (PausePressed())
            {
                if (State == GameState.Gameplay)
                {
                    Pause();
                }
                else if (State == GameState.Paused)
                {
                    Resume();
                }
            }
            if (State == GameState.Gameplay && encounter != null)
            {
                UI.UpdateHud(Player, encounter.ObjectiveText, encounter.WaveText);
            }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            HandleDeveloperControls();
#endif
        }

        public void StartNewRun(int? requestedSeed)
        {
            if (Catalog == null)
            {
                State = GameState.SetupError;
                UI.ShowSetupError();
                return;
            }
            Time.timeScale = 1f;
            CleanupRunWorld(true);
            int seed = requestedSeed ?? CreateDailySeed();
            session = new RunSession(RunPlan.Create(seed));
            PlayerBuild = new PlayerBuild();
            runStartedAt = Time.unscaledTime;
            runEnemiesDefeated = 0;
            runScore = 0;
            combatRoll = 0;
            upgradeOfferIndex = 0;
            pendingLevelUps = 0;
            upgradeAfterEncounter = false;
            tutorialAcknowledgedThisRun = SaveData.tutorialAcknowledged;
            ending = false;
            SaveData.runsAttempted++;
            SaveData.lastSeed = seed;
            SaveNow();
            BeginSelectedNode(0);
        }

        public void BeginSelectedNode(int choice)
        {
            if (session == null || session.IsComplete)
            {
                return;
            }
            Time.timeScale = 1f;
            CleanupEncounterWorld();
            currentNode = session.SelectCurrent(choice);
            arena = ArenaRuntime.Create(Catalog, currentNode);
            if (Player == null)
            {
                Player = PlayerController.Create(this, Catalog, PlayerBuild, arena.PlayerSpawn);
            }
            else
            {
                Player.transform.position = arena.PlayerSpawn;
                Player.ApplyBuild();
            }
            if (Player == null)
            {
                EndRun(false, "The Blue Warrior visual could not be created. Run Install or Repair.");
                return;
            }
            ConfigureCamera();
            encounter = EncounterDirector.Create(this, Catalog, arena, currentNode);
            State = GameState.Gameplay;
            UI.ShowHud(CurrentSeed, !SaveData.tutorialAcknowledged && !tutorialAcknowledgedThisRun);
            UI.Toast(RegionTitle(currentNode.Region), 1.8f);
        }

        public void CompleteEncounter()
        {
            if (ending || session == null || encounter == null || !encounter.IsComplete)
            {
                return;
            }
            session.CompleteCurrent();
            Player?.Heal(PlayerBuild.EncounterHealing);
            runScore += 250 + Mathf.RoundToInt(currentNode.Difficulty * 100f) + (currentNode.Elite ? 200 : 0);
            if (session.IsComplete)
            {
                EndRun(true, "The Usurper is broken. The kingdom has a dawn again.");
                return;
            }
            Time.timeScale = 0f;
            ApplyRouteReward(currentNode.Reward);
        }

        public void RequestLevelUp()
        {
            pendingLevelUps++;
            if (State == GameState.Gameplay)
            {
                ShowNextUpgrade(false);
            }
        }

        public void SelectUpgrade(UpgradeId id)
        {
            if (PlayerBuild == null || State != GameState.UpgradeSelection)
            {
                return;
            }
            UpgradeCatalog.Apply(PlayerBuild, id);
            Player?.ApplyBuild();
            Audio.Play(CrownfallSound.Upgrade);
            UI.Toast(UpgradeCatalog.Get(id).Name.ToUpperInvariant(), 1.4f);
            if (pendingLevelUps > 0)
            {
                pendingLevelUps--;
            }
            if (pendingLevelUps > 0)
            {
                ShowNextUpgrade(upgradeAfterEncounter);
                return;
            }
            if (upgradeAfterEncounter)
            {
                upgradeAfterEncounter = false;
                ShowRouteChoice();
            }
            else
            {
                ResumeGameplay();
            }
        }

        public void Pause()
        {
            if (State != GameState.Gameplay)
            {
                return;
            }
            State = GameState.Paused;
            Time.timeScale = 0f;
            UI.ShowPause();
        }

        public void Resume()
        {
            if (State != GameState.Paused)
            {
                return;
            }
            ResumeGameplay();
        }

        public void EndRun(bool victory, string message)
        {
            if (ending || session == null)
            {
                return;
            }
            ending = true;
            State = GameState.Results;
            Time.timeScale = 0f;
            float duration = Mathf.Max(0f, Time.unscaledTime - runStartedAt);
            int cleared = session.CurrentStep;
            if (victory)
            {
                SaveData.runsCompleted++;
                if (SaveData.fastestVictorySeconds <= 0f || duration < SaveData.fastestVictorySeconds)
                {
                    SaveData.fastestVictorySeconds = duration;
                }
                Audio.Play(CrownfallSound.Victory);
            }
            else
            {
                Audio.Play(CrownfallSound.Defeat);
            }
            SaveData.enemiesDefeated += runEnemiesDefeated;
            SaveData.bestScore = Mathf.Max(SaveData.bestScore, runScore);
            SaveNow();
            UI.ShowResults(victory, new RunResult(CurrentSeed, duration, runEnemiesDefeated, cleared, runScore, message));
        }

        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            CleanupRunWorld(true);
            session = null;
            PlayerBuild = null;
            ending = false;
            State = Catalog == null ? GameState.SetupError : GameState.Title;
            if (Catalog == null)
            {
                UI.ShowSetupError();
            }
            else
            {
                UI.ShowTitle();
            }
        }

        public void ApplySettings()
        {
            Audio?.ApplySettings(SaveData.settings);
            ApplyDisplaySettings();
        }

        public void SaveNow()
        {
            saveService?.Save(SaveData);
        }

        public void Quit()
        {
            SaveNow();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void AcknowledgeTutorial()
        {
            if (tutorialAcknowledgedThisRun)
            {
                return;
            }
            tutorialAcknowledgedThisRun = true;
            SaveData.tutorialAcknowledged = true;
            SaveNow();
            UI.DismissHint();
        }

        public void RegisterEnemyDefeat(int score)
        {
            runEnemiesDefeated++;
            runScore += Mathf.Max(0, score);
        }

        public int NextCombatRoll() => combatRoll++;

        public void DebugCompleteEncounter() => encounter?.ForceComplete();
        public void DebugGrantExperience(float amount) => Player?.AddExperience(amount);
        public void DebugInvulnerability(float seconds) => Player?.SetInvulnerable(seconds);

        public void DebugSpawnEnemy(EnemyArchetype archetype)
        {
            if (encounter == null || arena == null)
            {
                return;
            }
            TinySwordsFaction faction = currentNode.Region == CrownfallRegion.BlackKeep ? TinySwordsFaction.Black : TinySwordsFaction.Red;
            StartCoroutine(DebugSpawnRoutine(archetype, faction));
        }

        private IEnumerator DebugSpawnRoutine(EnemyArchetype archetype, TinySwordsFaction faction)
        {
            Vector2 position = arena.FindNearbyWalkable((Vector2)Player.transform.position + Vector2.right * 4f);
            EnemyController enemy = EnemyController.Create(this, encounter, Catalog, archetype, faction, false, position, currentNode.Difficulty);
            if (enemy != null)
            {
                encounter.RegisterDevelopmentEnemy(enemy);
                UI.Toast("SPAWNED " + archetype.ToString().ToUpperInvariant(), 1f);
            }
            yield break;
        }

        private void ApplyRouteReward(RouteReward reward)
        {
            switch (reward)
            {
                case RouteReward.Heal:
                    Player?.Heal(35f);
                    UI.Toast("RESTORED 35 HEALTH", 1.5f);
                    ShowRouteChoice();
                    break;
                case RouteReward.MaxHealth:
                    Player?.IncreaseMaxHealth(12f);
                    UI.Toast("MAXIMUM HEALTH INCREASED", 1.5f);
                    ShowRouteChoice();
                    break;
                case RouteReward.Blessing:
                    Player?.Heal(18f);
                    Player?.SetInvulnerable(0.5f);
                    UI.Toast("LOYALIST BLESSING", 1.5f);
                    ShowRouteChoice();
                    break;
                case RouteReward.Upgrade:
                    pendingLevelUps++;
                    ShowNextUpgrade(true);
                    break;
            }
        }

        private void ShowNextUpgrade(bool afterEncounter)
        {
            if (PlayerBuild == null)
            {
                return;
            }
            upgradeAfterEncounter |= afterEncounter;
            State = GameState.UpgradeSelection;
            Time.timeScale = 0f;
            UI.ShowUpgrade(UpgradeCatalog.Offer(CurrentSeed, upgradeOfferIndex++, PlayerBuild));
        }

        private void ShowRouteChoice()
        {
            State = GameState.RouteChoice;
            Time.timeScale = 0f;
            UI.ShowRouteChoice(session.Plan.Steps[session.CurrentStep]);
        }

        private void ResumeGameplay()
        {
            State = GameState.Gameplay;
            Time.timeScale = 1f;
            UI.ShowHud(CurrentSeed, false);
        }

        private void ConfigureCamera()
        {
            if (Camera == null)
            {
                UnityEngine.Camera existing = UnityEngine.Camera.main;
                GameObject cameraObject = existing != null ? existing.gameObject : new GameObject("Crownfall Camera", typeof(UnityEngine.Camera), typeof(AudioListener));
                cameraObject.tag = "MainCamera";
                Camera = cameraObject.GetComponent<CrownfallCamera>() ?? cameraObject.AddComponent<CrownfallCamera>();
            }
            Bounds bounds = arena.WorldBounds;
            float halfWidth = 5.3f * (16f / 9f);
            Vector2 minimum = new Vector2(bounds.min.x + halfWidth, bounds.min.y + 5.3f);
            Vector2 maximum = new Vector2(bounds.max.x - halfWidth, bounds.max.y - 5.3f);
            if (minimum.x > maximum.x) minimum.x = maximum.x = bounds.center.x;
            if (minimum.y > maximum.y) minimum.y = maximum.y = bounds.center.y;
            Camera.Initialize(Player.transform, minimum, maximum, SaveData.settings.screenShake);
            Camera.transform.position = new Vector3(Player.Position.x, Player.Position.y, -10f);
        }

        private void CleanupEncounterWorld()
        {
            encounter?.DisposeEncounter();
            encounter = null;
            if (arena != null)
            {
                Destroy(arena.gameObject);
                arena = null;
            }
            Projectile[] projectiles = FindObjectsByType<Projectile>();
            foreach (Projectile projectile in projectiles)
            {
                Destroy(projectile.gameObject);
            }
        }

        private void CleanupRunWorld(bool includePlayer)
        {
            CleanupEncounterWorld();
            if (includePlayer && Player != null)
            {
                Destroy(Player.gameObject);
                Player = null;
            }
        }

        private void ApplyDisplaySettings()
        {
            Screen.fullScreen = SaveData.settings.fullscreen;
        }

        private void HandleDeveloperControls()
        {
            if (Keyboard.current == null || State != GameState.Gameplay)
            {
                return;
            }
            if (Keyboard.current.f1Key.wasPressedThisFrame) DebugGrantExperience(200f);
            if (Keyboard.current.f2Key.wasPressedThisFrame) DebugCompleteEncounter();
            if (Keyboard.current.f3Key.wasPressedThisFrame)
            {
                DebugInvulnerability(30f);
                UI.Toast("INVULNERABLE FOR 30 SECONDS");
            }
            if (Keyboard.current.digit1Key.wasPressedThisFrame) DebugSpawnEnemy(EnemyArchetype.Warrior);
            if (Keyboard.current.digit2Key.wasPressedThisFrame) DebugSpawnEnemy(EnemyArchetype.Archer);
            if (Keyboard.current.digit3Key.wasPressedThisFrame) DebugSpawnEnemy(EnemyArchetype.Lancer);
            if (Keyboard.current.digit4Key.wasPressedThisFrame) DebugSpawnEnemy(EnemyArchetype.Monk);
        }

        private static int CreateDailySeed()
        {
            DateTime now = DateTime.UtcNow;
            int time = now.Hour * 3600 + now.Minute * 60 + now.Second;
            return unchecked((now.Year * 10000000) + (now.DayOfYear * 10000) + time);
        }

        private static bool TryGetCommandLineSeed(out int seed)
        {
            string[] arguments = Environment.GetCommandLineArgs();
            for (int index = 0; index < arguments.Length - 1; index++)
            {
                if (string.Equals(arguments[index], "-crownfall-seed", StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(arguments[index + 1], out seed))
                {
                    return true;
                }
            }
            seed = 0;
            return false;
        }

        private static bool PausePressed()
        {
            return (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
                   (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        }

        private static string RegionTitle(CrownfallRegion region)
        {
            return region switch
            {
                CrownfallRegion.OccupiedMeadows => "I — OCCUPIED MEADOWS",
                CrownfallRegion.RiverFortifications => "II — RIVER FORTIFICATIONS",
                _ => "III — THE BLACK KEEP"
            };
        }

        private void OnApplicationQuit()
        {
            SaveNow();
        }
    }
}
