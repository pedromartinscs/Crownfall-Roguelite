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

        public RunNode(
            int step,
            int choice,
            CrownfallRegion region,
            EncounterType encounter,
            RouteReward reward,
            bool elite,
            int arenaSeed,
            int encounterSeed,
            int rewardSeed,
            float difficulty)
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

        public bool Equals(RunNode other)
        {
            return Step == other.Step && Choice == other.Choice && Region == other.Region &&
                   Encounter == other.Encounter && Reward == other.Reward && Elite == other.Elite &&
                   ArenaSeed == other.ArenaSeed && EncounterSeed == other.EncounterSeed &&
                   RewardSeed == other.RewardSeed && Math.Abs(Difficulty - other.Difficulty) < 0.0001f;
        }

        public override bool Equals(object obj) => obj is RunNode other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Step, Choice, Region, Encounter, Reward, Elite, ArenaSeed, EncounterSeed);
    }

    [Serializable]
    public sealed class RunStep
    {
        public RunNode Primary { get; }
        public RunNode Alternate { get; }
        public bool HasChoice { get; }

        public RunStep(RunNode primary, RunNode alternate, bool hasChoice)
        {
            Primary = primary;
            Alternate = alternate;
            HasChoice = hasChoice;
        }

        public RunNode Select(int choice) => HasChoice && choice == 1 ? Alternate : Primary;
    }

    [Serializable]
    public sealed class RunPlan
    {
        private readonly RunStep[] steps;

        public int Seed { get; }
        public IReadOnlyList<RunStep> Steps => steps;

        private RunPlan(int seed, RunStep[] steps)
        {
            Seed = seed;
            this.steps = steps;
        }

        public static RunPlan Create(int seed)
        {
            var random = new DeterministicRandom(seed);
            var steps = new RunStep[9];
            EncounterType[] required =
            {
                EncounterType.Elimination,
                EncounterType.Siege,
                EncounterType.Survival,
                EncounterType.Elimination,
                EncounterType.Siege,
                EncounterType.Survival,
                EncounterType.Elimination,
                random.Chance(0.5f) ? EncounterType.Siege : EncounterType.Survival,
                EncounterType.Boss
            };

            for (int index = 0; index < steps.Length; index++)
            {
                CrownfallRegion region = index < 3
                    ? CrownfallRegion.OccupiedMeadows
                    : index < 6 ? CrownfallRegion.RiverFortifications : CrownfallRegion.BlackKeep;
                bool boss = index == steps.Length - 1;
                bool elitePrimary = !boss && (index == 2 || index == 5 || index == 7);
                RunNode primary = CreateNode(random, index, 0, region, required[index], elitePrimary, boss);
                EncounterType alternateType = required[index] == EncounterType.Elimination
                    ? (index % 2 == 0 ? EncounterType.Siege : EncounterType.Survival)
                    : EncounterType.Elimination;
                RunNode alternate = boss
                    ? primary
                    : CreateNode(random, index, 1, region, alternateType, !elitePrimary && index > 0, false);
                steps[index] = new RunStep(primary, alternate, !boss && index > 0);
            }

            return new RunPlan(seed, steps);
        }

        private static RunNode CreateNode(
            IDeterministicRandom random,
            int step,
            int choice,
            CrownfallRegion region,
            EncounterType encounter,
            bool elite,
            bool boss)
        {
            RouteReward reward = boss
                ? RouteReward.Blessing
                : (RouteReward)random.Range(0, Enum.GetValues(typeof(RouteReward)).Length);
            return new RunNode(
                step,
                choice,
                region,
                encounter,
                reward,
                elite,
                unchecked((int)random.NextUInt()),
                unchecked((int)random.NextUInt()),
                unchecked((int)random.NextUInt()),
                1f + (step * 0.16f) + (elite ? 0.2f : 0f));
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

            RunNode node = Plan.Steps[CurrentStep].Select(choice);
            if (selectedNodes.Count == CurrentStep)
            {
                selectedNodes.Add(node);
            }
            else
            {
                selectedNodes[CurrentStep] = node;
            }
            return node;
        }

        public void CompleteCurrent()
        {
            if (selectedNodes.Count <= CurrentStep)
            {
                throw new InvalidOperationException("Select the current node before completing it.");
            }
            CurrentStep++;
        }
    }
}
