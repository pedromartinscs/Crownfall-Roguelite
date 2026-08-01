using System;
using System.Collections.Generic;

namespace Crownfall
{
    public enum CrownfallRegion
    {
        OccupiedMeadows,
        RiverFortifications,
        BlackKeep
    }

    public enum EncounterType
    {
        Elimination,
        Siege,
        Survival,
        Boss
    }

    public enum RouteReward
    {
        Heal,
        MaxHealth,
        Upgrade,
        Blessing
    }

    [Serializable]
    public readonly struct PlannedEnemy : IEquatable<PlannedEnemy>
    {
        public EnemyArchetype Archetype { get; }
        public TinySwordsFaction Faction { get; }
        public bool Elite { get; }

        public PlannedEnemy(EnemyArchetype archetype, TinySwordsFaction faction, bool elite = false)
        {
            Archetype = archetype;
            Faction = faction;
            Elite = elite;
        }

        public bool Equals(PlannedEnemy other) => Archetype == other.Archetype && Faction == other.Faction && Elite == other.Elite;
        public override bool Equals(object obj) => obj is PlannedEnemy other && Equals(other);
        public override int GetHashCode() => HashCode.Combine((int)Archetype, (int)Faction, Elite);
    }

    [Serializable]
    public sealed class WaveDefinition
    {
        private readonly PlannedEnemy[] enemies;

        public int Number { get; }
        public string Title { get; }
        public IReadOnlyList<PlannedEnemy> Enemies => enemies;
        public bool IsBoss => Number == GauntletPlan.WaveCount;

        public WaveDefinition(int number, string title, params PlannedEnemy[] plannedEnemies)
        {
            Number = number;
            Title = title ?? string.Empty;
            enemies = plannedEnemies ?? Array.Empty<PlannedEnemy>();
        }
    }

    [Serializable]
    public sealed class GauntletPlan
    {
        public const int WaveCount = 5;
        private readonly WaveDefinition[] waves;

        public int Seed { get; }
        public int ArenaSeed { get; }
        public int BoonSeed { get; }
        public IReadOnlyList<WaveDefinition> Waves => waves;

        private GauntletPlan(int seed, int arenaSeed, int boonSeed, WaveDefinition[] waves)
        {
            Seed = seed;
            ArenaSeed = arenaSeed;
            BoonSeed = boonSeed;
            this.waves = waves;
        }

        public static GauntletPlan Create(int seed)
        {
            var random = new DeterministicRandom(seed);
            int arenaSeed = unchecked((int)random.NextUInt());
            int boonSeed = unchecked((int)random.NextUInt());
            TinySwordsFaction waveThreeWarriorFaction = random.Chance(0.5f) ? TinySwordsFaction.Red : TinySwordsFaction.Purple;
            TinySwordsFaction eliteFaction = random.Chance(0.5f) ? TinySwordsFaction.Purple : TinySwordsFaction.Black;
            EnemyArchetype eliteType = random.Chance(0.5f) ? EnemyArchetype.Warrior : EnemyArchetype.Lancer;

            var waves = new[]
            {
                new WaveDefinition(1, "THE OCCUPIERS",
                    new PlannedEnemy(EnemyArchetype.Warrior, TinySwordsFaction.Red),
                    new PlannedEnemy(EnemyArchetype.Warrior, TinySwordsFaction.Red),
                    new PlannedEnemy(EnemyArchetype.Warrior, TinySwordsFaction.Red)),
                new WaveDefinition(2, "ARROWS IN THE FIELD",
                    new PlannedEnemy(EnemyArchetype.Warrior, TinySwordsFaction.Red),
                    new PlannedEnemy(EnemyArchetype.Archer, TinySwordsFaction.Red),
                    new PlannedEnemy(EnemyArchetype.Warrior, TinySwordsFaction.Red),
                    new PlannedEnemy(EnemyArchetype.Archer, TinySwordsFaction.Red)),
                new WaveDefinition(3, "THE CHARGING LINE",
                    new PlannedEnemy(EnemyArchetype.Warrior, waveThreeWarriorFaction),
                    new PlannedEnemy(EnemyArchetype.Archer, TinySwordsFaction.Red),
                    new PlannedEnemy(EnemyArchetype.Lancer, TinySwordsFaction.Purple),
                    new PlannedEnemy(EnemyArchetype.Warrior, TinySwordsFaction.Red),
                    new PlannedEnemy(EnemyArchetype.Lancer, TinySwordsFaction.Red)),
                new WaveDefinition(4, "THE BLACK GUARD",
                    new PlannedEnemy(EnemyArchetype.Warrior, TinySwordsFaction.Black),
                    new PlannedEnemy(EnemyArchetype.Archer, TinySwordsFaction.Purple),
                    new PlannedEnemy(EnemyArchetype.Lancer, TinySwordsFaction.Black),
                    new PlannedEnemy(EnemyArchetype.Monk, TinySwordsFaction.Black),
                    new PlannedEnemy(eliteType, eliteFaction, true),
                    new PlannedEnemy(EnemyArchetype.Warrior, TinySwordsFaction.Purple)),
                new WaveDefinition(5, "THE USURPER",
                    new PlannedEnemy(EnemyArchetype.Usurper, TinySwordsFaction.Black, true))
            };
            return new GauntletPlan(seed, arenaSeed, boonSeed, waves);
        }
    }

    [Serializable]
    public readonly struct RunNode : IEquatable<RunNode>
    {
        public int Step { get; }
        public int Choice { get; }
        public CrownfallRegion Region { get; }
        public EncounterType Encounter { get; }
        public RouteReward Reward { get; }
        public bool Elite { get; }
        public int ArenaSeed { get; }
        public int EncounterSeed { get; }
        public int RewardSeed { get; }
        public float Difficulty { get; }

        public RunNode(int step, int choice, CrownfallRegion region, EncounterType encounter, RouteReward reward, bool elite,
            int arenaSeed, int encounterSeed, int rewardSeed, float difficulty)
        {
            Step = step;
            Choice = choice;
            Region = region;
            Encounter = encounter;
            Reward = reward;
            Elite = elite;
            ArenaSeed = arenaSeed;
            EncounterSeed = encounterSeed;
            RewardSeed = rewardSeed;
            Difficulty = difficulty;
        }

        public bool Equals(RunNode other) => Step == other.Step && Choice == other.Choice && Region == other.Region &&
            Encounter == other.Encounter && ArenaSeed == other.ArenaSeed && EncounterSeed == other.EncounterSeed;
        public override bool Equals(object obj) => obj is RunNode other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Step, Choice, (int)Region, (int)Encounter, ArenaSeed, EncounterSeed);
    }

    [Serializable]
    public sealed class RunStep
    {
        public RunNode Primary { get; }
        public RunNode Alternate => Primary;
        public bool HasChoice => false;

        public RunStep(RunNode primary)
        {
            Primary = primary;
        }

        public RunNode Select(int choice) => Primary;
    }

    [Serializable]
    public sealed class RunPlan
    {
        private readonly RunStep[] steps;

        public int Seed { get; }
        public GauntletPlan Gauntlet { get; }
        public IReadOnlyList<RunStep> Steps => steps;

        private RunPlan(int seed, GauntletPlan gauntlet, RunStep[] steps)
        {
            Seed = seed;
            Gauntlet = gauntlet;
            this.steps = steps;
        }

        public static RunPlan Create(int seed)
        {
            GauntletPlan gauntlet = GauntletPlan.Create(seed);
            var node = new RunNode(0, 0, CrownfallRegion.OccupiedMeadows, EncounterType.Boss, RouteReward.Upgrade,
                false, gauntlet.ArenaSeed, DeterministicRandom.DeriveSeed(seed, 501), gauntlet.BoonSeed, 1f);
            return new RunPlan(seed, gauntlet, new[] { new RunStep(node) });
        }
    }

    public sealed class RunSession
    {
        private readonly List<RunNode> selectedNodes = new List<RunNode>();

        public RunPlan Plan { get; }
        public int CurrentStep { get; private set; }
        public IReadOnlyList<RunNode> SelectedNodes => selectedNodes;
        public bool IsComplete => CurrentStep >= Plan.Steps.Count;

        public RunSession(RunPlan plan)
        {
            Plan = plan ?? throw new ArgumentNullException(nameof(plan));
        }

        public RunNode SelectCurrent(int choice)
        {
            if (IsComplete)
            {
                throw new InvalidOperationException("Run is already complete.");
            }
            RunNode node = Plan.Steps[CurrentStep].Primary;
            if (selectedNodes.Count == 0)
            {
                selectedNodes.Add(node);
            }
            return node;
        }

        public void CompleteCurrent()
        {
            if (selectedNodes.Count == 0)
            {
                throw new InvalidOperationException("Select the gauntlet before completing it.");
            }
            CurrentStep = Plan.Steps.Count;
        }
    }
}
