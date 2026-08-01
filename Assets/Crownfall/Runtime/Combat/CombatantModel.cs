using System;
using UnityEngine;

namespace Crownfall
{
    public enum DamageOutcome
    {
        Ignored,
        Blocked,
        GuardBroken,
        Damaged,
        Killed
    }

    public readonly struct DamageRequest
    {
        public float Amount { get; }
        public Vector2 AttackerDirection { get; }
        public float Knockback { get; }
        public bool Unblockable { get; }

        public DamageRequest(float amount, Vector2 attackerDirection, float knockback = 0f, bool unblockable = false)
        {
            Amount = Math.Max(0f, amount);
            AttackerDirection = attackerDirection.sqrMagnitude > 0.001f ? attackerDirection.normalized : Vector2.right;
            Knockback = Math.Max(0f, knockback);
            Unblockable = unblockable;
        }
    }

    public readonly struct DamageResolution
    {
        public DamageOutcome Outcome { get; }
        public float AppliedDamage { get; }
        public float RemainingHealth { get; }
        public float RemainingStamina { get; }

        public DamageResolution(DamageOutcome outcome, float appliedDamage, float health, float stamina)
        {
            Outcome = outcome;
            AppliedDamage = appliedDamage;
            RemainingHealth = health;
            RemainingStamina = stamina;
        }
    }

    [Serializable]
    public sealed class CombatantModel
    {
        private float invulnerableUntil;

        public float MaxHealth { get; private set; }
        public float Health { get; private set; }
        public float MaxStamina { get; private set; }
        public float Stamina { get; private set; }
        public Vector2 Facing { get; set; } = Vector2.right;
        public bool IsGuarding { get; set; }
        public bool IsGuardBroken { get; private set; }
        public float GuardArcDegrees { get; set; } = 130f;
        public float GuardDamageMultiplier { get; set; } = 0.08f;
        public float GuardStaminaMultiplier { get; set; } = 1.25f;
        public bool IsAlive => Health > 0f;

        public CombatantModel(float maxHealth, float maxStamina)
        {
            MaxHealth = Math.Max(1f, maxHealth);
            Health = MaxHealth;
            MaxStamina = Math.Max(1f, maxStamina);
            Stamina = MaxStamina;
        }

        public void SetInvulnerableUntil(float time) => invulnerableUntil = Math.Max(invulnerableUntil, time);
        public bool IsInvulnerable(float time) => time < invulnerableUntil;

        public DamageResolution Receive(DamageRequest request, float time)
        {
            if (!IsAlive || IsInvulnerable(time))
            {
                return new DamageResolution(DamageOutcome.Ignored, 0f, Health, Stamina);
            }

            bool frontal = Vector2.Dot(Facing.normalized, request.AttackerDirection) >=
                           Mathf.Cos(GuardArcDegrees * 0.5f * Mathf.Deg2Rad);
            if (IsGuarding && !IsGuardBroken && !request.Unblockable && frontal)
            {
                float staminaCost = request.Amount * GuardStaminaMultiplier;
                if (Stamina >= staminaCost)
                {
                    Stamina -= staminaCost;
                    float chip = request.Amount * GuardDamageMultiplier;
                    Health = Math.Max(0f, Health - chip);
                    return new DamageResolution(
                        Health <= 0f ? DamageOutcome.Killed : DamageOutcome.Blocked,
                        chip,
                        Health,
                        Stamina);
                }

                Stamina = 0f;
                IsGuardBroken = true;
                IsGuarding = false;
                float breakDamage = request.Amount * 0.5f;
                Health = Math.Max(0f, Health - breakDamage);
                return new DamageResolution(
                    Health <= 0f ? DamageOutcome.Killed : DamageOutcome.GuardBroken,
                    breakDamage,
                    Health,
                    Stamina);
            }

            Health = Math.Max(0f, Health - request.Amount);
            return new DamageResolution(
                Health <= 0f ? DamageOutcome.Killed : DamageOutcome.Damaged,
                request.Amount,
                Health,
                Stamina);
        }

        public void RestoreStamina(float amount)
        {
            Stamina = Math.Min(MaxStamina, Stamina + Math.Max(0f, amount));
            if (IsGuardBroken && Stamina >= MaxStamina * 0.35f)
            {
                IsGuardBroken = false;
            }
        }

        public bool SpendStamina(float amount)
        {
            if (amount <= 0f)
            {
                return true;
            }
            if (Stamina < amount)
            {
                return false;
            }
            Stamina -= amount;
            return true;
        }

        public void Heal(float amount) => Health = Math.Min(MaxHealth, Health + Math.Max(0f, amount));

        public void IncreaseMaxHealth(float amount, bool healDifference)
        {
            float increase = Math.Max(0f, amount);
            MaxHealth += increase;
            if (healDifference)
            {
                Health += increase;
            }
        }

        public void IncreaseMaxStamina(float amount, bool refill)
        {
            MaxStamina += Math.Max(0f, amount);
            if (refill)
            {
                Stamina = MaxStamina;
            }
        }

        public void Kill()
        {
            Health = 0f;
            IsGuarding = false;
        }
    }
}
