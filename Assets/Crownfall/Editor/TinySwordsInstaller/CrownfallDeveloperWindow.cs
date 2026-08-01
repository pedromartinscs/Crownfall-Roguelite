using Crownfall;
using UnityEditor;
using UnityEngine;

namespace Crownfall.Editor
{
    public sealed class CrownfallDeveloperWindow : EditorWindow
    {
        private int seed = 424242;

        [MenuItem("Tools/Crownfall/Developer Tools", priority = 1500)]
        private static void Open()
        {
            GetWindow<CrownfallDeveloperWindow>("Crownfall Tools");
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Crownfall Development", EditorStyles.boldLabel);
            seed = EditorGUILayout.IntField("Run seed", seed);
            if (GUILayout.Button("Start Play Mode With Seed"))
            {
                EditorApplication.EnterPlaymode();
                EditorApplication.delayCall += StartSeedWhenReady;
            }

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(!EditorApplication.isPlaying || GameBootstrap.Instance == null))
            {
                if (GUILayout.Button("Complete Current Encounter")) GameBootstrap.Instance.DebugCompleteEncounter();
                if (GUILayout.Button("Grant 200 Experience")) GameBootstrap.Instance.DebugGrantExperience(200f);
                if (GUILayout.Button("Invulnerable For 30 Seconds")) GameBootstrap.Instance.DebugInvulnerability(30f);
                if (GUILayout.Button("Spawn Warrior")) GameBootstrap.Instance.DebugSpawnEnemy(EnemyArchetype.Warrior);
                if (GUILayout.Button("Spawn Archer")) GameBootstrap.Instance.DebugSpawnEnemy(EnemyArchetype.Archer);
                if (GUILayout.Button("Spawn Lancer")) GameBootstrap.Instance.DebugSpawnEnemy(EnemyArchetype.Lancer);
                if (GUILayout.Button("Spawn Monk")) GameBootstrap.Instance.DebugSpawnEnemy(EnemyArchetype.Monk);
                if (GUILayout.Button("Combat Stress Test (24 Enemies)"))
                {
                    for (int index = 0; index < 24; index++)
                    {
                        GameBootstrap.Instance.DebugSpawnEnemy((EnemyArchetype)(index % 4));
                    }
                }
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Log Generation Diagnostics"))
            {
                LogDiagnostics(seed);
            }
            if (GUILayout.Button("Reset Save Data..."))
            {
                if (EditorUtility.DisplayDialog("Reset Crownfall Save", "Delete all Crownfall settings and run statistics?", "Reset", "Cancel"))
                {
                    new CrownfallSaveService().Reset();
                    Debug.Log("Crownfall save data reset. Restart Play Mode to reload defaults.");
                }
            }
        }

        private void StartSeedWhenReady()
        {
            if (!EditorApplication.isPlaying || GameBootstrap.Instance == null)
            {
                EditorApplication.delayCall += StartSeedWhenReady;
                return;
            }
            GameBootstrap.Instance.StartNewRun(seed);
        }

        private static void LogDiagnostics(int diagnosticSeed)
        {
            RunPlan plan = RunPlan.Create(diagnosticSeed);
            var generator = new ArenaGenerator();
            for (int index = 0; index < plan.Steps.Count; index++)
            {
                RunNode node = plan.Steps[index].Primary;
                ArenaDefinition arena = generator.Generate(node.ArenaSeed, node.Region);
                Debug.Log($"Step {index + 1}: {node.Region} / {node.Encounter} / elite={node.Elite} / " +
                          $"arenaHash={arena.DeterministicHash()} / generationAttempt={arena.GenerationAttempt}");
            }
        }
    }
}
