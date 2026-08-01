namespace Crownfall
{
    public enum EnemyArchetype
    {
        Warrior,
        Archer,
        Lancer,
        Monk,
        Usurper
    }

    public enum EnemyDecision
    {
        Idle,
        Pursue,
        Retreat,
        Telegraph,
        Attack,
        Reposition,
        Heal,
        Charge,
        Recover,
        Guard
    }

    public static class EnemyDecisionModel
    {
        public static EnemyDecision Evaluate(
            EnemyArchetype archetype,
            float distanceToPlayer,
            bool hasLineOfSight,
            bool hasWoundedAlly,
            bool canAttack,
            float healthRatio)
        {
            switch (archetype)
            {
                case EnemyArchetype.Warrior:
                    if (healthRatio < 0.35f && distanceToPlayer < 2.2f) return EnemyDecision.Guard;
                    if (distanceToPlayer > 1.45f) return EnemyDecision.Pursue;
                    return canAttack ? EnemyDecision.Telegraph : EnemyDecision.Reposition;
                case EnemyArchetype.Archer:
                    if (distanceToPlayer < 3.25f) return EnemyDecision.Retreat;
                    if (!hasLineOfSight) return EnemyDecision.Reposition;
                    return canAttack ? EnemyDecision.Telegraph : EnemyDecision.Reposition;
                case EnemyArchetype.Lancer:
                    if (!hasLineOfSight) return EnemyDecision.Reposition;
                    if (distanceToPlayer > 2.5f && distanceToPlayer < 7.5f && canAttack) return EnemyDecision.Charge;
                    return distanceToPlayer <= 2.5f ? EnemyDecision.Retreat : EnemyDecision.Pursue;
                case EnemyArchetype.Monk:
                    if (distanceToPlayer < 3.5f) return EnemyDecision.Retreat;
                    if (hasWoundedAlly && canAttack) return EnemyDecision.Heal;
                    return EnemyDecision.Reposition;
                case EnemyArchetype.Usurper:
                    return canAttack ? (distanceToPlayer > 2.2f ? EnemyDecision.Charge : EnemyDecision.Telegraph) : EnemyDecision.Pursue;
                default:
                    return EnemyDecision.Idle;
            }
        }
    }
}
