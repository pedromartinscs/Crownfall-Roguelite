using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crownfall
{
    public sealed class PlayerController : MonoBehaviour, ICombatTarget
    {
        private readonly Collider2D[] hitBuffer = new Collider2D[32];
        private GameBootstrap bootstrap;
        private TinySwordsCatalog catalog;
        private PlayerBuild build;
        private CombatantModel combatant;
        private Rigidbody2D body;
        private UnitVisualController visual;
        private Vector2 movement;
        private Vector2 aim = Vector2.right;
        private float actorRadius;
        private bool attacking;
        private bool attackBuffered;
        private bool dashing;
        private float dashReadyAt;
        private float guardStartedAt;
        private float specialReadyAt;
        private float experience;
        private int level = 1;
        private float appliedHealthBonus;
        private float appliedStaminaBonus;
        private float hasteUntil;

        public bool IsAlive => combatant != null && combatant.IsAlive;
        public Vector2 Position => transform.position;
        public TinySwordsFaction Faction => TinySwordsFaction.Blue;
        public float Health => combatant?.Health ?? 0f;
        public float MaxHealth => combatant?.MaxHealth ?? 1f;
        public float Stamina => combatant?.Stamina ?? 0f;
        public float HealthRatio => Health / Mathf.Max(1f, MaxHealth);
        public float StaminaRatio => Stamina / Mathf.Max(1f, combatant?.MaxStamina ?? 1f);
        public float ExperienceRatio => experience / ExperienceForNextLevel;
        public Vector2 Facing => aim;
        public int Level => level;

        private float ExperienceForNextLevel => 60f + ((level - 1) * 28f);

        public static PlayerController Create(GameBootstrap owner, TinySwordsCatalog catalog, PlayerBuild build, Vector2 position)
        {
            if (!catalog.TryGetUnit(TinySwordsFaction.Blue, TinySwordsUnitKind.Warrior, out TinySwordsUnitEntry entry) || entry.Prefab == null)
            {
                return null;
            }
            GameObject instance = Instantiate(entry.Prefab, position, Quaternion.identity);
            instance.name = "Blue Warrior - Player";
            PlayerController player = instance.AddComponent<PlayerController>();
            player.Initialize(owner, catalog, build);
            return player;
        }

        public void Initialize(GameBootstrap owner, TinySwordsCatalog tinySwordsCatalog, PlayerBuild playerBuild)
        {
            bootstrap = owner;
            catalog = tinySwordsCatalog;
            build = playerBuild;
            combatant = new CombatantModel(120f, 100f);
            body = gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            CircleCollider2D collider = gameObject.AddComponent<CircleCollider2D>();
            collider.radius = 0.34f;
            collider.offset = new Vector2(0f, -0.27f);
            actorRadius = collider.radius;
            visual = gameObject.AddComponent<UnitVisualController>();
            catalog.TryGetSprite(TinySwordsSpriteId.Shadow, out Sprite shadow);
            visual.Initialize(shadow, Color.white, false);
            ApplyBuild();
        }

        public void ApplyBuild()
        {
            if (build == null || combatant == null)
            {
                return;
            }
            float healthDifference = build.MaxHealthBonus - appliedHealthBonus;
            if (healthDifference > 0f)
            {
                combatant.IncreaseMaxHealth(healthDifference, true);
                appliedHealthBonus = build.MaxHealthBonus;
            }
            float staminaDifference = build.MaxStaminaBonus - appliedStaminaBonus;
            if (staminaDifference > 0f)
            {
                combatant.IncreaseMaxStamina(staminaDifference, true);
                appliedStaminaBonus = build.MaxStaminaBonus;
            }
            combatant.GuardStaminaMultiplier = 1.25f * build.GuardCostMultiplier;
        }

        public void Heal(float amount)
        {
            combatant?.Heal(amount);
            CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.WaterSplash, transform.position, new Color(0.45f, 1f, 0.6f), 0.8f);
        }

        public bool RestoreFullHealth()
        {
            if (combatant == null || !combatant.IsAlive)
            {
                return false;
            }
            combatant.Heal(combatant.MaxHealth);
            CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.WaterSplash, transform.position, new Color(0.45f, 1f, 0.6f), 0.8f);
            return true;
        }

        public void IncreaseMaxHealth(float amount)
        {
            combatant?.IncreaseMaxHealth(amount, true);
        }

        public void AddExperience(float amount)
        {
            experience += Mathf.Max(0f, amount);
            while (experience >= ExperienceForNextLevel)
            {
                experience -= ExperienceForNextLevel;
                level++;
                bootstrap.RequestLevelUp();
            }
        }

        public void OnEnemyKilled()
        {
            hasteUntil = Mathf.Max(hasteUntil, Time.time + build.KillHasteDuration);
        }

        public DamageResolution ReceiveHit(CombatHit hit)
        {
            if (combatant == null)
            {
                return default;
            }
            Vector2 attackerDirection = hit.SourcePosition - (Vector2)transform.position;
            DamageResolution resolution = combatant.Receive(new DamageRequest(hit.Damage, attackerDirection, hit.Knockback, hit.Unblockable), Time.time);
            switch (resolution.Outcome)
            {
                case DamageOutcome.Blocked:
                    bootstrap.Audio.Play(CrownfallSound.Block);
                    visual.Flash(new Color(0.55f, 0.85f, 1f));
                    if (Time.time - guardStartedAt <= 0.2f && build.RiposteDamage > 0f)
                    {
                        PerformArcDamage(build.RiposteDamage, 1.65f, 140f, 2.5f);
                    }
                    break;
                case DamageOutcome.GuardBroken:
                    bootstrap.Audio.Play(CrownfallSound.GuardBreak);
                    visual.Flash(Color.yellow, 0.16f);
                    StartCoroutine(Knockback(hit.SourcePosition, hit.Knockback * 0.55f));
                    break;
                case DamageOutcome.Damaged:
                    bootstrap.Audio.Play(CrownfallSound.PlayerDamage);
                    visual.Flash(Color.white, 0.12f);
                    StartCoroutine(Knockback(hit.SourcePosition, hit.Knockback));
                    bootstrap.Camera?.Shake(0.11f, 0.12f * bootstrap.SaveData.settings.screenShake);
                    if (build.RetaliationDamage > 0f && hit.Melee)
                    {
                        PerformArcDamage(build.RetaliationDamage, 1.2f, 360f, 1f);
                    }
                    break;
                case DamageOutcome.Killed:
                    bootstrap.Audio.Play(CrownfallSound.PlayerDamage);
                    StartCoroutine(Death());
                    break;
            }
            return resolution;
        }

        public void SetInvulnerable(float seconds)
        {
            combatant?.SetInvulnerableUntil(Time.time + Mathf.Max(0f, seconds));
        }

        private void Update()
        {
            if (bootstrap == null || bootstrap.State != GameState.Gameplay || !IsAlive)
            {
                movement = Vector2.zero;
                return;
            }

            ReadMovement();
            ReadAim();
            bool guard = ReadGuard();
            if (guard && !attacking && !dashing && !combatant.IsGuardBroken)
            {
                if (!combatant.IsGuarding)
                {
                    guardStartedAt = Time.time;
                    visual.PlayOneShot(TinySwordsAnimationId.Guard);
                }
                combatant.IsGuarding = combatant.SpendStamina(5f * Time.deltaTime);
            }
            else
            {
                combatant.IsGuarding = false;
            }

            if (!combatant.IsGuarding)
            {
                combatant.RestoreStamina((attacking ? 13f : 24f) * build.GuardRecoveryMultiplier * Time.deltaTime);
            }

            if (AttackPressed())
            {
                if (attacking)
                {
                    attackBuffered = true;
                }
                else if (!dashing && !combatant.IsGuarding)
                {
                    StartCoroutine(AttackCombo());
                }
            }
            if (DashPressed() && !attacking && !dashing && Time.time >= dashReadyAt)
            {
                StartCoroutine(Dash());
            }
            if (SpecialPressed() && !attacking && !dashing && Time.time >= specialReadyAt && combatant.SpendStamina(28f))
            {
                StartCoroutine(Special());
            }
            if (movement.sqrMagnitude > 0.05f && !attacking && !dashing && !combatant.IsGuarding)
            {
                visual.PlayLoop(TinySwordsAnimationId.Run);
            }
            else if (!attacking && !dashing && !combatant.IsGuarding)
            {
                visual.PlayLoop(TinySwordsAnimationId.Idle);
            }
            visual.SetFacing(aim);
            combatant.Facing = aim;
            if (movement.sqrMagnitude > 0.1f || AttackPressed(false))
            {
                bootstrap.AcknowledgeTutorial();
            }
        }

        private void FixedUpdate()
        {
            RecoverIfOutsideArena();
            if (body == null || dashing || attacking || combatant == null || combatant.IsGuardBroken)
            {
                return;
            }
            float speed = combatant.IsGuarding ? 2.15f : 4.65f;
            MoveConstrained(body.position + (movement * speed * Time.fixedDeltaTime));
        }

        private IEnumerator AttackCombo()
        {
            attacking = true;
            attackBuffered = false;
            yield return Swing(1);
            if (attackBuffered)
            {
                attackBuffered = false;
                yield return Swing(2);
            }
            attacking = false;
        }

        private IEnumerator Swing(int combo)
        {
            float haste = Time.time < hasteUntil ? 1.25f : 1f;
            float speed = build.AttackSpeedMultiplier * haste;
            float anticipation = 0.11f / speed;
            float recovery = (combo == 1 ? 0.29f : 0.36f) / speed;
            visual.Replay(combo == 1 ? TinySwordsAnimationId.Attack1 : TinySwordsAnimationId.Attack2);
            yield return new WaitForSeconds(anticipation);
            bootstrap.Audio.Play(CrownfallSound.PlayerAttack, 0.9f, combo == 1 ? 1.06f : 0.92f);
            float baseDamage = combo == 1 ? 22f : 31f;
            float damage = baseDamage * build.DamageMultiplier;
            if (HealthRatio < 0.4f)
            {
                damage *= 1f + build.LowHealthDamageBonus;
            }
            var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(bootstrap.CurrentSeed, bootstrap.NextCombatRoll()));
            if (random.Chance(build.CriticalChance))
            {
                damage *= 1.8f;
            }
            PerformArcDamage(damage, (combo == 1 ? 1.25f : 1.48f) * build.AttackReachMultiplier, combo == 1 ? 115f : 155f, combo == 1 ? 2.6f : 3.8f);
            float elapsed = 0f;
            while (elapsed < recovery)
            {
                elapsed += Time.deltaTime;
                if (AttackPressed())
                {
                    attackBuffered = true;
                }
                yield return null;
            }
        }

        private void PerformArcDamage(float damage, float radius, float arc, float knockback)
        {
            int count = Physics2D.OverlapCircle(transform.position, radius, ContactFilter2D.noFilter, hitBuffer);
            bool impacted = false;
            for (int index = 0; index < count; index++)
            {
                Collider2D candidate = hitBuffer[index];
                if (candidate == null || candidate.transform == transform)
                {
                    continue;
                }
                ICombatTarget target = candidate.GetComponentInParent<ICombatTarget>();
                if (target == null || !target.IsAlive || target.Faction == TinySwordsFaction.Blue)
                {
                    continue;
                }
                Vector2 direction = target.Position - (Vector2)transform.position;
                if (arc < 359f && Vector2.Angle(aim, direction) > arc * 0.5f)
                {
                    continue;
                }
                DamageResolution resolution = target.ReceiveHit(new CombatHit(damage, knockback, transform.position));
                if (resolution.Outcome != DamageOutcome.Ignored)
                {
                    impacted = true;
                }
            }
            if (impacted)
            {
                CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Explosion, (Vector2)transform.position + (aim * 0.8f), Color.white, 0.52f, 0.5f);
                bootstrap.Audio.Play(CrownfallSound.Impact, 0.72f);
                StartCoroutine(CrownfallEffects.HitStop(0.045f));
                bootstrap.Camera?.Shake(0.08f, 0.075f * bootstrap.SaveData.settings.screenShake);
            }
        }

        private IEnumerator Dash()
        {
            if (!combatant.SpendStamina(PlayerCombatTuning.DashStaminaCost))
            {
                yield break;
            }
            dashing = true;
            combatant.IsGuarding = false;
            dashReadyAt = Time.time + (0.9f * build.DashCooldownMultiplier);
            combatant.SetInvulnerableUntil(Time.time + PlayerCombatTuning.DashInvulnerabilitySeconds);
            visual.Replay(TinySwordsAnimationId.Run);
            bootstrap.Audio.Play(CrownfallSound.Dash);
            CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Dust, transform.position, new Color(0.62f, 0.82f, 1f), 0.75f);
            Vector2 direction = movement.sqrMagnitude > 0.05f ? movement : aim;
            float duration = PlayerCombatTuning.DashDuration;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.fixedDeltaTime;
                MoveConstrained(body.position + (direction.normalized * 9.5f * Time.fixedDeltaTime));
                if (build.PhantomDash)
                {
                    PerformArcDamage(8f * build.DamageMultiplier, 0.62f, 360f, 0.8f);
                }
                yield return new WaitForFixedUpdate();
            }
            dashing = false;
        }

        private IEnumerator Special()
        {
            attacking = true;
            specialReadyAt = Time.time + 6f;
            visual.Replay(TinySwordsAnimationId.Guard);
            CrownfallEffects.CreateTelegraph(transform.position, aim, 2.4f, 1.4f, 0.42f, new Color(0.2f, 0.65f, 1f));
            yield return new WaitForSeconds(0.35f);
            PulseSpecial(42f * build.SpecialDamageMultiplier);
            if (build.SpecialEcho)
            {
                yield return new WaitForSeconds(0.32f);
                PulseSpecial(26f * build.SpecialDamageMultiplier);
            }
            attacking = false;
        }

        private void PulseSpecial(float damage)
        {
            CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Explosion, transform.position, new Color(0.25f, 0.72f, 1f), 1.65f, 0.7f);
            PerformArcDamage(damage, 2.35f * build.AttackReachMultiplier, 360f, 5.5f);
            bootstrap.Camera?.Shake(0.18f, 0.16f * bootstrap.SaveData.settings.screenShake);
        }

        private IEnumerator Knockback(Vector2 source, float force)
        {
            if (force <= 0f || body == null)
            {
                yield break;
            }
            Vector2 direction = ((Vector2)transform.position - source).normalized;
            float elapsed = 0f;
            while (elapsed < 0.12f)
            {
                elapsed += Time.fixedDeltaTime;
                MoveConstrained(body.position + (direction * force * 0.7f * Time.fixedDeltaTime));
                yield return new WaitForFixedUpdate();
            }
        }

        private void MoveConstrained(Vector2 candidatePosition)
        {
            ArenaRuntime arena = bootstrap?.CurrentArena;
            body.MovePosition(arena != null
                ? arena.ConstrainActorPosition(candidatePosition, actorRadius)
                : candidatePosition);
        }

        private void RecoverIfOutsideArena()
        {
            ArenaRuntime arena = bootstrap?.CurrentArena;
            if (body == null || !IsAlive || arena == null || arena.IsActorSafelyInside(body.position, actorRadius))
            {
                return;
            }
            Vector2 previous = body.position;
            Vector2 recovered = arena.RecoverActorPosition(previous, actorRadius);
            body.position = recovered;
            body.linearVelocity = Vector2.zero;
            movement = Vector2.zero;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.LogWarning($"Crownfall recovered living player from {previous} to {recovered}.", this);
#endif
        }

        private IEnumerator Death()
        {
            movement = Vector2.zero;
            yield return visual.DeathRoutine(true);
            bootstrap.EndRun(false, "The last loyal blade fell before the keep.");
        }

        private void ReadMovement()
        {
            Vector2 keyboard = Vector2.zero;
            if (Keyboard.current != null)
            {
                keyboard.x = (Keyboard.current.dKey.isPressed ? 1f : 0f) - (Keyboard.current.aKey.isPressed ? 1f : 0f);
                keyboard.y = (Keyboard.current.wKey.isPressed ? 1f : 0f) - (Keyboard.current.sKey.isPressed ? 1f : 0f);
            }
            Vector2 stick = Gamepad.current != null ? Gamepad.current.leftStick.ReadValue() : Vector2.zero;
            movement = (stick.sqrMagnitude > keyboard.sqrMagnitude ? stick : keyboard).normalized;
        }

        private void ReadAim()
        {
            Vector2 stick = Gamepad.current != null ? Gamepad.current.rightStick.ReadValue() : Vector2.zero;
            if (stick.sqrMagnitude > 0.18f)
            {
                aim = stick.normalized;
                return;
            }
            if (Mouse.current != null && Camera.main != null)
            {
                Vector3 world = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
                Vector2 direction = (Vector2)world - (Vector2)transform.position;
                if (direction.sqrMagnitude > 0.03f)
                {
                    aim = direction.normalized;
                }
            }
            else if (movement.sqrMagnitude > 0.05f)
            {
                aim = movement;
            }
        }

        private static bool AttackPressed(bool downOnly = true)
        {
            bool mouse = Mouse.current != null && (downOnly ? Mouse.current.leftButton.wasPressedThisFrame : Mouse.current.leftButton.isPressed);
            bool pad = Gamepad.current != null && (downOnly ? Gamepad.current.buttonWest.wasPressedThisFrame : Gamepad.current.buttonWest.isPressed);
            return mouse || pad;
        }

        private static bool ReadGuard()
        {
            return (Mouse.current != null && Mouse.current.rightButton.isPressed) ||
                   (Gamepad.current != null && Gamepad.current.leftTrigger.ReadValue() > 0.35f);
        }

        private static bool DashPressed()
        {
            return (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
                   (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);
        }

        private static bool SpecialPressed()
        {
            return (Keyboard.current != null && Keyboard.current.qKey.wasPressedThisFrame) ||
                   (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);
        }
    }
}
