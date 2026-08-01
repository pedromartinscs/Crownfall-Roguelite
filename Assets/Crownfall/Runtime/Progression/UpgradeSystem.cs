using System;
using System.Collections.Generic;
using System.Linq;

namespace Crownfall
{
    public enum UpgradeId
    {
        SharpEdge,
        Momentum,
        Vitality,
        BattleMend,
        IronLungs,
        Bulwark,
        SteadyGuard,
        FleetDash,
        PhantomDash,
        KeenEye,
        Executioner,
        SweepingStrikes,
        Riposte,
        CrownBurst,
        RoyalEcho,
        BloodPact,
        Thorns,
        Adrenaline
    }

    public sealed class UpgradeDefinition
    {
        public UpgradeId Id { get; }
        public string Name { get; }
        public string Description { get; }
        public int MaximumRank { get; }

        public UpgradeDefinition(UpgradeId id, string name, string description, int maximumRank)
        {
            Id = id;
            Name = name;
            Description = description;
            MaximumRank = maximumRank;
        }
    }

    [Serializable]
    public sealed class PlayerBuild
    {
        private readonly int[] ranks = new int[Enum.GetValues(typeof(UpgradeId)).Length];

        public float DamageMultiplier { get; private set; } = 1f;
        public float AttackSpeedMultiplier { get; private set; } = 1f;
        public float MaxHealthBonus { get; private set; }
        public float EncounterHealing { get; private set; }
        public float MaxStaminaBonus { get; private set; }
        public float GuardCostMultiplier { get; private set; } = 1f;
        public float GuardRecoveryMultiplier { get; private set; } = 1f;
        public float DashCooldownMultiplier { get; private set; } = 1f;
        public bool PhantomDash { get; private set; }
        public float CriticalChance { get; private set; } = 0.05f;
        public float ExecuteThreshold { get; private set; }
        public float AttackReachMultiplier { get; private set; } = 1f;
        public float RiposteDamage { get; private set; }
        public float SpecialDamageMultiplier { get; private set; } = 1f;
        public bool SpecialEcho { get; private set; }
        public float LowHealthDamageBonus { get; private set; }
        public float RetaliationDamage { get; private set; }
        public float KillHasteDuration { get; private set; }

        public int GetRank(UpgradeId id) => ranks[(int)id];

        internal void AddRank(UpgradeDefinition definition)
        {
            int index = (int)definition.Id;
            if (ranks[index] >= definition.MaximumRank)
            {
                throw new InvalidOperationException($"{definition.Name} is already at maximum rank.");
            }
            ranks[index]++;
            switch (definition.Id)
            {
                case UpgradeId.SharpEdge: DamageMultiplier += 0.15f; break;
                case UpgradeId.Momentum: AttackSpeedMultiplier += 0.12f; break;
                case UpgradeId.Vitality: MaxHealthBonus += 20f; break;
                case UpgradeId.BattleMend: EncounterHealing += 10f; break;
                case UpgradeId.IronLungs: MaxStaminaBonus += 18f; break;
                case UpgradeId.Bulwark: GuardCostMultiplier *= 0.82f; break;
                case UpgradeId.SteadyGuard: GuardRecoveryMultiplier += 0.25f; break;
                case UpgradeId.FleetDash: DashCooldownMultiplier *= 0.82f; break;
                case UpgradeId.PhantomDash: PhantomDash = true; break;
                case UpgradeId.KeenEye: CriticalChance += 0.1f; break;
                case UpgradeId.Executioner: ExecuteThreshold += 0.08f; break;
                case UpgradeId.SweepingStrikes: AttackReachMultiplier += 0.18f; break;
                case UpgradeId.Riposte: RiposteDamage += 16f; break;
                case UpgradeId.CrownBurst: SpecialDamageMultiplier += 0.3f; break;
                case UpgradeId.RoyalEcho: SpecialEcho = true; break;
                case UpgradeId.BloodPact: LowHealthDamageBonus += 0.25f; break;
                case UpgradeId.Thorns: RetaliationDamage += 6f; break;
                case UpgradeId.Adrenaline: KillHasteDuration += 2.5f; break;
            }
        }

        public IReadOnlyDictionary<UpgradeId, int> GetOwned()
        {
            var result = new Dictionary<UpgradeId, int>();
            foreach (UpgradeId id in Enum.GetValues(typeof(UpgradeId)))
            {
                int rank = GetRank(id);
                if (rank > 0)
                {
                    result[id] = rank;
                }
            }
            return result;
        }
    }

    public static class UpgradeCatalog
    {
        private static readonly UpgradeDefinition[] Definitions =
        {
            new UpgradeDefinition(UpgradeId.SharpEdge, "Sharp Edge", "+15% attack damage.", 4),
            new UpgradeDefinition(UpgradeId.Momentum, "Momentum", "+12% attack speed and shorter recovery.", 3),
            new UpgradeDefinition(UpgradeId.Vitality, "Royal Vitality", "+20 maximum health and heal the increase.", 3),
            new UpgradeDefinition(UpgradeId.BattleMend, "Battle Mend", "Heal after every cleared encounter.", 3),
            new UpgradeDefinition(UpgradeId.IronLungs, "Iron Lungs", "+18 maximum stamina.", 3),
            new UpgradeDefinition(UpgradeId.Bulwark, "Bulwark", "Blocks consume 18% less stamina.", 3),
            new UpgradeDefinition(UpgradeId.SteadyGuard, "Steady Guard", "Recover stamina and guard break faster.", 3),
            new UpgradeDefinition(UpgradeId.FleetDash, "Fleet Dash", "Dash cooldown is 18% shorter.", 3),
            new UpgradeDefinition(UpgradeId.PhantomDash, "Phantom Dash", "Dashing damages enemies crossed.", 1),
            new UpgradeDefinition(UpgradeId.KeenEye, "Keen Eye", "+10% critical chance.", 3),
            new UpgradeDefinition(UpgradeId.Executioner, "Executioner", "Execute non-boss enemies at low health.", 2),
            new UpgradeDefinition(UpgradeId.SweepingStrikes, "Sweeping Strikes", "Attacks reach farther and hit a wider arc.", 3),
            new UpgradeDefinition(UpgradeId.Riposte, "Riposte", "Perfect blocks retaliate in a frontal wave.", 2),
            new UpgradeDefinition(UpgradeId.CrownBurst, "Crown Burst", "+30% special ability damage.", 3),
            new UpgradeDefinition(UpgradeId.RoyalEcho, "Royal Echo", "The special ability pulses a second time.", 1),
            new UpgradeDefinition(UpgradeId.BloodPact, "Blood Pact", "Deal more damage below 40% health.", 2),
            new UpgradeDefinition(UpgradeId.Thorns, "Thorns", "Enemies taking unblocked melee hits receive retaliation.", 3),
            new UpgradeDefinition(UpgradeId.Adrenaline, "Adrenaline", "Kills grant a temporary attack-speed surge.", 2)
        };

        public static IReadOnlyList<UpgradeDefinition> All => Definitions;
        public static UpgradeDefinition Get(UpgradeId id) => Definitions.First(value => value.Id == id);

        public static IReadOnlyList<UpgradeDefinition> Offer(int runSeed, int offerIndex, PlayerBuild build, int count = 3)
        {
            var candidates = Definitions.Where(definition => build.GetRank(definition.Id) < definition.MaximumRank).ToList();
            var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(runSeed, 8000 + offerIndex));
            random.Shuffle(candidates);
            return candidates.Take(Math.Min(count, candidates.Count)).ToArray();
        }

        public static void Apply(PlayerBuild build, UpgradeId id)
        {
            build.AddRank(Get(id));
        }
    }
}
