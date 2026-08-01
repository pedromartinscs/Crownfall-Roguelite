using UnityEngine;

namespace Crownfall
{
    public readonly struct CombatHit
    {
        public float Damage { get; }
        public float Knockback { get; }
        public Vector2 SourcePosition { get; }
        public bool Unblockable { get; }
        public bool Melee { get; }

        public CombatHit(float damage, float knockback, Vector2 sourcePosition, bool unblockable = false, bool melee = true)
        {
            Damage = damage;
            Knockback = knockback;
            SourcePosition = sourcePosition;
            Unblockable = unblockable;
            Melee = melee;
        }
    }

    public interface ICombatTarget
    {
        bool IsAlive { get; }
        Vector2 Position { get; }
        TinySwordsFaction Faction { get; }
        DamageResolution ReceiveHit(CombatHit hit);
    }
}
