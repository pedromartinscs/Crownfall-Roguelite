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
        public string UpgradeDescription { get; }
        public int MaximumRank { get; }
        public bool IsActive { get; }

        public UpgradeDefinition(UpgradeId id, string name, string description, string upgradeDescription, int maximumRank, bool isActive = true)
        {
            Id = id;
            Name = name;
            Description = description;
            UpgradeDescription = upgradeDescription;
            MaximumRank = maximumRank;
            IsActive = isActive;
        }
    }

    public readonly struct BoonOfferContext
    {
        public int RunSeed { get; }
        public int OfferIndex { get; }
        public PlayerBuild Build { get; }
        public UpgradeId? MostRecentlySelected { get; }
        public IReadOnlyList<UpgradeId> SelectionHistory { get; }

        public BoonOfferContext(
            int runSeed,
            int offerIndex,
            PlayerBuild build,
            UpgradeId? mostRecentlySelected,
            IReadOnlyList<UpgradeId> selectionHistory)
        {
            RunSeed = runSeed;
            OfferIndex = offerIndex;
            Build = build ?? throw new ArgumentNullException(nameof(build));
            MostRecentlySelected = mostRecentlySelected;
            SelectionHistory = selectionHistory ?? Array.Empty<UpgradeId>();
        }
    }

    [Serializable]
    public sealed class BoonProgression
    {
        private readonly List<UpgradeId> selectionHistory = new List<UpgradeId>(4);

        public int PointsSpent => selectionHistory.Count;
        public UpgradeId? MostRecentlySelected => selectionHistory.Count > 0 ? selectionHistory[selectionHistory.Count - 1] : null;
        public IReadOnlyList<UpgradeId> SelectionHistory => selectionHistory;

        public void RecordSelection(UpgradeId id)
        {
            selectionHistory.Add(id);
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
            new UpgradeDefinition(UpgradeId.SharpEdge, "Sharp Edge", "+15% attack damage.", "+15% additional attack damage.", 2),
            new UpgradeDefinition(UpgradeId.Momentum, "Momentum", "+12% attack speed and shorter recovery.", "+12% additional attack speed and shorter recovery.", 2),
            new UpgradeDefinition(UpgradeId.Vitality, "Royal Vitality", "+20 maximum health and heal the increase.", "+20 additional maximum health and heal the increase.", 2),
            new UpgradeDefinition(UpgradeId.BattleMend, "Battle Mend", "Legacy five-wave boon; unavailable.", "Legacy five-wave boon; unavailable.", 3, false),
            new UpgradeDefinition(UpgradeId.IronLungs, "Iron Lungs", "+18 maximum stamina.", "+18 additional maximum stamina.", 2),
            new UpgradeDefinition(UpgradeId.Bulwark, "Bulwark", "Blocks consume 18% less stamina.", "Blocks consume a further 18% less stamina.", 2),
            new UpgradeDefinition(UpgradeId.SteadyGuard, "Steady Guard", "Recover stamina and guard break faster.", "Recover stamina and guard break even faster.", 2),
            new UpgradeDefinition(UpgradeId.FleetDash, "Fleet Dash", "Dash cooldown is 18% shorter.", "Dash cooldown is a further 18% shorter.", 2),
            new UpgradeDefinition(UpgradeId.PhantomDash, "Phantom Dash", "Dashing damages enemies crossed.", "Dashing damages enemies crossed.", 1),
            new UpgradeDefinition(UpgradeId.KeenEye, "Keen Eye", "+10% critical chance.", "+10% additional critical chance.", 2),
            new UpgradeDefinition(UpgradeId.Executioner, "Executioner", "Execute non-boss enemies at low health.", "Execute non-boss enemies at a higher health threshold.", 2),
            new UpgradeDefinition(UpgradeId.SweepingStrikes, "Sweeping Strikes", "Attacks reach farther and hit a wider arc.", "Attacks reach farther and hit an even wider arc.", 2),
            new UpgradeDefinition(UpgradeId.Riposte, "Riposte", "Perfect blocks retaliate in a frontal wave.", "Perfect-block retaliation deals additional damage.", 2),
            new UpgradeDefinition(UpgradeId.CrownBurst, "Crown Burst", "+30% special ability damage.", "+30% additional special ability damage.", 2),
            new UpgradeDefinition(UpgradeId.RoyalEcho, "Royal Echo", "The special ability pulses a second time.", "The special ability pulses a second time.", 1),
            new UpgradeDefinition(UpgradeId.BloodPact, "Blood Pact", "Deal more damage below 40% health.", "Deal even more damage below 40% health.", 2),
            new UpgradeDefinition(UpgradeId.Thorns, "Thorns", "Enemies taking unblocked melee hits receive retaliation.", "Retaliation deals additional damage.", 2),
            new UpgradeDefinition(UpgradeId.Adrenaline, "Adrenaline", "Kills grant a temporary attack-speed surge.", "The attack-speed surge lasts longer.", 2)
        };

        public static IReadOnlyList<UpgradeDefinition> All => Definitions;
        public static IReadOnlyList<UpgradeDefinition> Active => Definitions.Where(value => value.IsActive).ToArray();
        public static UpgradeDefinition Get(UpgradeId id) => Definitions.First(value => value.Id == id);

        public static IReadOnlyList<UpgradeDefinition> Offer(BoonOfferContext context, int count = 3)
        {
            int requested = Math.Max(0, count);
            var offers = new List<UpgradeDefinition>(requested);
            if (context.OfferIndex > 0)
            {
                AddOwnedIncomplete(context.MostRecentlySelected, context.Build, offers, requested);
                for (int index = context.SelectionHistory.Count - 1; index >= 0 && offers.Count < Math.Min(2, requested); index--)
                {
                    AddOwnedIncomplete(context.SelectionHistory[index], context.Build, offers, requested);
                }
                foreach (UpgradeDefinition definition in Definitions)
                {
                    if (offers.Count >= Math.Min(2, requested))
                    {
                        break;
                    }
                    AddOwnedIncomplete(definition.Id, context.Build, offers, requested);
                }
            }

            var unowned = Definitions.Where(definition => definition.IsActive && context.Build.GetRank(definition.Id) == 0).ToList();
            int historyHash = 17;
            foreach (UpgradeId id in context.SelectionHistory)
            {
                historyHash = unchecked((historyHash * 31) + (int)id + 1);
            }
            int offerSeed = DeterministicRandom.DeriveSeed(context.RunSeed, 8000 + context.OfferIndex);
            var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(offerSeed, historyHash));
            random.Shuffle(unowned);
            foreach (UpgradeDefinition definition in unowned)
            {
                if (offers.Count >= requested)
                {
                    break;
                }
                if (offers.All(value => value.Id != definition.Id))
                {
                    offers.Add(definition);
                }
            }

            if (offers.Count < requested && context.OfferIndex > 0)
            {
                foreach (UpgradeDefinition definition in Definitions)
                {
                    AddOwnedIncomplete(definition.Id, context.Build, offers, requested);
                }
            }
            return offers;
        }

        public static IReadOnlyList<UpgradeDefinition> Offer(int runSeed, int offerIndex, PlayerBuild build, int count = 3) =>
            Offer(new BoonOfferContext(runSeed, offerIndex, build, null, Array.Empty<UpgradeId>()), count);

        public static void Apply(PlayerBuild build, UpgradeId id)
        {
            UpgradeDefinition definition = Get(id);
            if (!definition.IsActive)
            {
                throw new InvalidOperationException($"{definition.Name} is not active in the five-wave release.");
            }
            build.AddRank(definition);
        }

        private static void AddOwnedIncomplete(UpgradeId? id, PlayerBuild build, List<UpgradeDefinition> offers, int requested)
        {
            if (!id.HasValue || offers.Count >= requested || offers.Any(value => value.Id == id.Value))
            {
                return;
            }
            UpgradeDefinition definition = Get(id.Value);
            int rank = build.GetRank(id.Value);
            if (definition.IsActive && rank > 0 && rank < definition.MaximumRank)
            {
                offers.Add(definition);
            }
        }
    }
}
