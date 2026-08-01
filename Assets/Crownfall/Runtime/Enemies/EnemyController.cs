using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Crownfall
{
    public sealed class EnemyController : MonoBehaviour, ICombatTarget
    {
        private static readonly List<EnemyController> ActiveEnemies = new List<EnemyController>();
        private GameBootstrap bootstrap;
        private EncounterDirector director;
        private TinySwordsCatalog catalog;
        private CombatantModel combatant;
        private Rigidbody2D body;
        private UnitVisualController visual;
        private PlayerController player;
        private Vector2 desiredMovement;
        private float actorRadius;
        private float moveSpeed;
        private float nextDecisionAt;
        private float attackReadyAt;
        private float guardingUntil;
        private float staggerUntil;
        private int healsRemaining;
        private bool acting;
        private bool dying;
        private bool phaseTwo;
        private int bossPattern;
        private int spawnSequence;

        public EnemyArchetype Archetype { get; private set; }
        public TinySwordsFaction Faction { get; private set; }
        public bool Elite { get; private set; }
        public bool IsAlive => combatant != null && combatant.IsAlive;
        public Vector2 Position => transform.position;
        public float Health => combatant?.Health ?? 0f;
        public float MaxHealth => combatant?.MaxHealth ?? 1f;
        public float HealthRatio => combatant == null ? 0f : combatant.Health / combatant.MaxHealth;
        public bool IsBoss => Archetype == EnemyArchetype.Usurper;
        public int BossPhase => phaseTwo ? 2 : 1;

        public static EnemyController Create(
            GameBootstrap owner,
            EncounterDirector encounter,
            TinySwordsCatalog catalog,
            EnemyArchetype archetype,
            TinySwordsFaction faction,
            bool elite,
            Vector2 position,
            float difficulty)
        {
            TinySwordsUnitKind kind = archetype switch
            {
                EnemyArchetype.Archer => TinySwordsUnitKind.Archer,
                EnemyArchetype.Lancer => TinySwordsUnitKind.Lancer,
                EnemyArchetype.Monk => TinySwordsUnitKind.Monk,
                EnemyArchetype.Usurper => TinySwordsUnitKind.Lancer,
                _ => TinySwordsUnitKind.Warrior
            };
            if (!catalog.TryGetUnit(faction, kind, out TinySwordsUnitEntry entry) || entry.Prefab == null)
            {
                return null;
            }
            GameObject instance = Instantiate(entry.Prefab, position, Quaternion.identity);
            instance.name = (elite ? "Elite " : string.Empty) + faction + " " + archetype;
            EnemyController enemy = instance.AddComponent<EnemyController>();
            enemy.Initialize(owner, encounter, catalog, archetype, faction, elite, difficulty);
            return enemy;
        }

        public static EnemyController FindWoundedAlly(EnemyController healer, float radius)
        {
            EnemyController best = null;
            float lowest = 0.82f;
            for (int index = 0; index < ActiveEnemies.Count; index++)
            {
                EnemyController candidate = ActiveEnemies[index];
                if (candidate == null || candidate == healer || !candidate.IsAlive || candidate.Faction != healer.Faction || candidate.HealthRatio >= lowest)
                {
                    continue;
                }
                if (Vector2.Distance(healer.Position, candidate.Position) <= radius)
                {
                    best = candidate;
                    lowest = candidate.HealthRatio;
                }
            }
            return best;
        }

        public void Heal(float amount)
        {
            if (!IsAlive)
            {
                return;
            }
            combatant.Heal(amount);
            visual.Flash(new Color(0.55f, 1f, 0.65f), 0.18f);
        }

        public DamageResolution ReceiveHit(CombatHit hit)
        {
            if (combatant == null || dying)
            {
                return default;
            }
            combatant.IsGuarding = Time.time < guardingUntil;
            combatant.Facing = player != null ? ((Vector2)player.transform.position - (Vector2)transform.position).normalized : Vector2.right;
            Vector2 attacker = hit.SourcePosition - (Vector2)transform.position;
            DamageResolution resolution = combatant.Receive(new DamageRequest(hit.Damage, attacker, hit.Knockback, hit.Unblockable), Time.time);
            if (resolution.Outcome == DamageOutcome.Blocked)
            {
                bootstrap.Audio.Play(CrownfallSound.Block, 0.55f, 0.82f);
                visual.Flash(Color.yellow);
            }
            else if (resolution.Outcome is DamageOutcome.Damaged or DamageOutcome.GuardBroken)
            {
                visual.Flash(Color.white);
                StartCoroutine(Knockback(hit.SourcePosition, hit.Knockback));
                if (!IsBoss && bootstrap.PlayerBuild.ExecuteThreshold > 0f && HealthRatio <= bootstrap.PlayerBuild.ExecuteThreshold)
                {
                    combatant.Kill();
                    resolution = new DamageResolution(DamageOutcome.Killed, resolution.AppliedDamage, 0f, combatant.Stamina);
                }
            }

            if (resolution.Outcome == DamageOutcome.Killed)
            {
                StartCoroutine(Death());
            }
            else if (IsBoss && !phaseTwo && HealthRatio <= 0.5f)
            {
                StartCoroutine(BeginSecondPhase());
            }
            return resolution;
        }

        private void Initialize(
            GameBootstrap owner,
            EncounterDirector encounter,
            TinySwordsCatalog tinySwordsCatalog,
            EnemyArchetype archetype,
            TinySwordsFaction faction,
            bool elite,
            float difficulty)
        {
            bootstrap = owner;
            director = encounter;
            catalog = tinySwordsCatalog;
            Archetype = archetype;
            Faction = faction;
            Elite = elite;
            player = owner.Player;
            spawnSequence = director.NextEnemySequence();
            float baseHealth = archetype switch
            {
                EnemyArchetype.Warrior => 70f,
                EnemyArchetype.Archer => 48f,
                EnemyArchetype.Lancer => 82f,
                EnemyArchetype.Monk => 55f,
                _ => 620f
            };
            float healthMultiplier = difficulty * (elite ? 1.45f : 1f);
            combatant = new CombatantModel(baseHealth * healthMultiplier, 70f);
            moveSpeed = (archetype switch
            {
                EnemyArchetype.Warrior => 2.85f,
                EnemyArchetype.Archer => 2.55f,
                EnemyArchetype.Lancer => 3.15f,
                EnemyArchetype.Monk => 2.75f,
                _ => 2.65f
            }) * Mathf.Lerp(1f, 1.18f, Mathf.Clamp01(difficulty - 1f));
            healsRemaining = elite ? 5 : 3;
            body = gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            CircleCollider2D collider = gameObject.AddComponent<CircleCollider2D>();
            collider.radius = IsBoss ? 0.48f : 0.32f;
            collider.offset = new Vector2(0f, -0.25f);
            actorRadius = collider.radius * (IsBoss ? 1.22f : 1f);
            visual = gameObject.AddComponent<UnitVisualController>();
            catalog.TryGetSprite(TinySwordsSpriteId.Shadow, out Sprite shadow);
            Color tint = IsBoss ? new Color(0.62f, 0.66f, 0.78f) : elite ? new Color(1f, 0.76f, 0.2f) : Color.white;
            visual.Initialize(shadow, tint, elite || IsBoss);
            if (IsBoss)
            {
                transform.localScale = Vector3.one * 1.22f;
            }
            attackReadyAt = Time.time + RandomizedDelay(0.45f, 1.15f);
            ActiveEnemies.Add(this);
        }

        private void Update()
        {
            if (!IsAlive || player == null || !player.IsAlive || bootstrap.State != GameState.Gameplay)
            {
                desiredMovement = Vector2.zero;
                return;
            }
            visual.SetFacing((Vector2)player.transform.position - (Vector2)transform.position);
            if (acting || Time.time < staggerUntil)
            {
                desiredMovement = Vector2.zero;
                return;
            }
            if (Time.time < nextDecisionAt)
            {
                return;
            }
            nextDecisionAt = Time.time + 0.12f;
            EvaluateDecision();
        }

        private void FixedUpdate()
        {
            RecoverIfOutsideArena();
            if (body == null || acting || !IsAlive || Time.time < staggerUntil)
            {
                return;
            }
            Vector2 separation = CalculateSeparation();
            Vector2 direction = (desiredMovement + separation * 0.8f).normalized;
            if (direction.sqrMagnitude > 0.05f)
            {
                MoveConstrained(body.position + (direction * moveSpeed * Time.fixedDeltaTime));
                visual.PlayLoop(TinySwordsAnimationId.Run);
            }
            else
            {
                visual.PlayLoop(TinySwordsAnimationId.Idle);
            }
        }

        private void EvaluateDecision()
        {
            Vector2 toPlayer = player.Position - Position;
            float distance = toPlayer.magnitude;
            bool canAttack = Time.time >= attackReadyAt && director.TryClaimAttackSlot(this, false);
            bool lineOfSight = HasLineOfSight(player.Position);
            EnemyController wounded = Archetype == EnemyArchetype.Monk ? FindWoundedAlly(this, 7f) : null;
            EnemyDecision decision = EnemyDecisionModel.Evaluate(Archetype, distance, lineOfSight, wounded != null && healsRemaining > 0, canAttack, HealthRatio);

            switch (decision)
            {
                case EnemyDecision.Pursue:
                    desiredMovement = director.NavigationDirection(Position, player.Position);
                    break;
                case EnemyDecision.Retreat:
                    desiredMovement = BoundaryAwareRetreat((-toPlayer + PerpendicularOffset()).normalized);
                    break;
                case EnemyDecision.Reposition:
                    Vector2 repositionTarget = Position + (PerpendicularOffset() * 2.2f) + (toPlayer.normalized * (distance > 5f ? 1.2f : -0.8f));
                    desiredMovement = director.NavigationDirection(Position, repositionTarget);
                    break;
                case EnemyDecision.Guard:
                    guardingUntil = Time.time + 0.75f;
                    attackReadyAt = guardingUntil + 0.25f;
                    visual.PlayOneShot(TinySwordsAnimationId.Guard);
                    desiredMovement = Vector2.zero;
                    break;
                case EnemyDecision.Telegraph:
                    if (canAttack && director.TryClaimAttackSlot(this, true))
                    {
                        if (Archetype == EnemyArchetype.Archer) StartCoroutine(ArcherAttack());
                        else if (Archetype == EnemyArchetype.Usurper) StartCoroutine(BossPattern());
                        else StartCoroutine(MeleeAttack());
                    }
                    break;
                case EnemyDecision.Charge:
                    if (canAttack && director.TryClaimAttackSlot(this, true))
                    {
                        if (Archetype == EnemyArchetype.Usurper) StartCoroutine(BossPattern());
                        else StartCoroutine(LancerCharge());
                    }
                    break;
                case EnemyDecision.Heal:
                    if (canAttack && wounded != null && director.TryClaimAttackSlot(this, true))
                    {
                        StartCoroutine(HealAlly(wounded));
                    }
                    break;
            }
        }

        private IEnumerator MeleeAttack()
        {
            acting = true;
            desiredMovement = Vector2.zero;
            Vector2 direction = (player.Position - Position).normalized;
            CrownfallEffects.CreateTelegraph(Position, direction, 1.55f, 0.5f, 0.52f, Color.red);
            visual.Replay(TinySwordsAnimationId.Attack1);
            yield return new WaitForSeconds(0.48f);
            if (player != null && player.IsAlive && Vector2.Distance(Position, player.Position) <= 1.7f)
            {
                player.ReceiveHit(new CombatHit(12f * director.Difficulty, 3.1f, Position));
            }
            attackReadyAt = Time.time + (Elite ? 1.05f : 1.35f);
            yield return new WaitForSeconds(0.28f);
            acting = false;
            director.ReleaseAttackSlot(this);
        }

        private IEnumerator ArcherAttack()
        {
            acting = true;
            Vector2 direction = (player.Position - Position).normalized;
            CrownfallEffects.CreateTelegraph(Position, direction, 8f, 0.16f, 0.78f, new Color(1f, 0.28f, 0.18f));
            visual.Replay(TinySwordsAnimationId.Shoot);
            yield return new WaitForSeconds(0.68f);
            if (player != null && HasLineOfSight(player.Position))
            {
                Projectile.Create(bootstrap, catalog, Faction, Position + (direction * 0.5f), direction, 9f, 10f * director.Difficulty, false);
                if (Elite)
                {
                    yield return new WaitForSeconds(0.18f);
                    Vector2 updated = (player.Position - Position).normalized;
                    Projectile.Create(bootstrap, catalog, Faction, Position + (updated * 0.5f), updated, 9.5f, 10f * director.Difficulty, false);
                }
                bootstrap.Audio.Play(CrownfallSound.ArcherShot, 0.65f, 0.9f);
            }
            attackReadyAt = Time.time + (Elite ? 1.55f : 2f);
            yield return new WaitForSeconds(0.32f);
            acting = false;
            director.ReleaseAttackSlot(this);
        }

        private IEnumerator LancerCharge()
        {
            acting = true;
            Vector2 direction = (player.Position - Position).normalized;
            CrownfallEffects.CreateTelegraph(Position, direction, 6.5f, 0.48f, 0.85f, new Color(1f, 0.22f, 0.12f));
            visual.Replay(TinySwordsAnimationId.DirectionalAttack);
            yield return new WaitForSeconds(0.76f);
            float elapsed = 0f;
            bool hit = false;
            while (elapsed < 0.62f && IsAlive)
            {
                elapsed += Time.fixedDeltaTime;
                Vector2 before = body.position;
                MoveConstrained(body.position + (direction * (Elite ? 10.5f : 9f) * Time.fixedDeltaTime));
                if (!hit && Vector2.Distance(Position, player.Position) < 0.82f)
                {
                    player.ReceiveHit(new CombatHit(22f * director.Difficulty, 5.5f, Position));
                    hit = true;
                }
                yield return new WaitForFixedUpdate();
                if (Vector2.Distance(before, body.position) < 0.005f)
                {
                    break;
                }
            }
            if (Elite)
            {
                CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Dust, Position, new Color(1f, 0.62f, 0.2f), 1f);
            }
            staggerUntil = Time.time + (hit ? 0.45f : 1f);
            attackReadyAt = staggerUntil + 1.35f;
            acting = false;
            director.ReleaseAttackSlot(this);
        }

        private IEnumerator HealAlly(EnemyController ally)
        {
            acting = true;
            healsRemaining--;
            visual.Replay(TinySwordsAnimationId.Heal);
            CrownfallEffects.CreateTelegraph(Position, (ally.Position - Position).normalized, Vector2.Distance(Position, ally.Position), 0.22f, 1.15f, Color.green);
            yield return new WaitForSeconds(0.9f);
            if (ally != null && ally.IsAlive && Vector2.Distance(Position, ally.Position) <= 7.5f)
            {
                ally.Heal((Elite ? 32f : 22f) * director.Difficulty);
                CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.WaterSplash, ally.Position, new Color(0.35f, 1f, 0.55f), Elite ? 1.2f : 0.85f);
                bootstrap.Audio.Play(CrownfallSound.Heal, 0.55f);
            }
            attackReadyAt = Time.time + (Elite ? 2.8f : 3.5f);
            acting = false;
            director.ReleaseAttackSlot(this);
        }

        private IEnumerator BossPattern()
        {
            acting = true;
            bossPattern = (bossPattern + 1) % (phaseTwo ? 3 : 2);
            if (bossPattern == 0)
            {
                yield return BossCharge();
            }
            else if (bossPattern == 1)
            {
                yield return BossShockwave();
            }
            else
            {
                director.SpawnBossReinforcements();
                CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Fire, Position, new Color(0.85f, 0.24f, 0.28f), 1.8f, 1f);
                yield return new WaitForSeconds(0.85f);
            }
            attackReadyAt = Time.time + (phaseTwo ? 0.85f : 1.25f);
            acting = false;
            director.ReleaseAttackSlot(this);
        }

        private IEnumerator BossCharge()
        {
            Vector2 direction = (player.Position - Position).normalized;
            CrownfallEffects.CreateTelegraph(Position, direction, 9f, 0.72f, phaseTwo ? 0.58f : 0.85f, Color.red);
            visual.Replay(TinySwordsAnimationId.DirectionalAttack);
            yield return new WaitForSeconds(phaseTwo ? 0.5f : 0.76f);
            float elapsed = 0f;
            bool hit = false;
            while (elapsed < 0.74f)
            {
                elapsed += Time.fixedDeltaTime;
                Vector2 before = body.position;
                MoveConstrained(body.position + (direction * (phaseTwo ? 12.5f : 10.5f) * Time.fixedDeltaTime));
                if (!hit && Vector2.Distance(Position, player.Position) < 1.05f)
                {
                    player.ReceiveHit(new CombatHit(phaseTwo ? 35f : 29f, 7f, Position));
                    hit = true;
                }
                yield return new WaitForFixedUpdate();
                if (Vector2.Distance(before, body.position) < 0.005f)
                {
                    break;
                }
            }
            staggerUntil = Time.time + (hit ? 0.42f : 1.15f);
        }

        private IEnumerator BossShockwave()
        {
            visual.Replay(TinySwordsAnimationId.Attack1);
            CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Fire, Position, new Color(1f, 0.22f, 0.12f), 1.25f, 1f);
            CrownfallEffects.CreateTelegraph(Position, Vector2.right, phaseTwo ? 4.8f : 3.8f, phaseTwo ? 6.4f : 5.2f, 0.95f, new Color(1f, 0.18f, 0.1f));
            yield return new WaitForSeconds(0.88f);
            float radius = phaseTwo ? 4.8f : 3.8f;
            if (Vector2.Distance(Position, player.Position) <= radius)
            {
                player.ReceiveHit(new CombatHit(phaseTwo ? 25f : 20f, 6f, Position, true));
            }
            CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Explosion, Position, new Color(1f, 0.35f, 0.12f), phaseTwo ? 2.5f : 2f, 0.8f);
            bootstrap.Camera?.Shake(0.25f, 0.22f * bootstrap.SaveData.settings.screenShake);
            yield return new WaitForSeconds(0.6f);
        }

        private IEnumerator BeginSecondPhase()
        {
            phaseTwo = true;
            acting = true;
            combatant.SetInvulnerableUntil(Time.time + 1.25f);
            bootstrap.Audio.Play(CrownfallSound.BossPhase);
            bootstrap.UI.Toast("THE USURPER BREAKS HIS OATH — PHASE II", 2.4f);
            CrownfallEffects.SpawnParticle(catalog, TinySwordsParticleId.Explosion, Position, new Color(0.8f, 0.1f, 0.18f), 2.8f, 1.2f);
            bootstrap.Camera?.Shake(0.5f, 0.3f * bootstrap.SaveData.settings.screenShake);
            yield return new WaitForSeconds(1.2f);
            acting = false;
        }

        private IEnumerator Knockback(Vector2 source, float force)
        {
            if (IsBoss || force <= 0f)
            {
                yield break;
            }
            staggerUntil = Time.time + 0.12f;
            Vector2 direction = (Position - source).normalized;
            float elapsed = 0f;
            while (elapsed < 0.1f)
            {
                elapsed += Time.fixedDeltaTime;
                MoveConstrained(body.position + (direction * force * 0.55f * Time.fixedDeltaTime));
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

        private Vector2 BoundaryAwareRetreat(Vector2 preferredDirection)
        {
            ArenaRuntime arena = bootstrap?.CurrentArena;
            if (arena == null || preferredDirection.sqrMagnitude < 0.01f)
            {
                return preferredDirection;
            }
            const float probeDistance = 1.25f;
            Vector2 preferred = preferredDirection.normalized;
            Vector2 preferredDestination = arena.ConstrainActorPosition(Position + (preferred * probeDistance), actorRadius);
            if (Vector2.Dot(preferredDestination - Position, preferred) >= probeDistance * 0.45f)
            {
                return preferred;
            }

            Vector2 tangent = PerpendicularOffset().normalized;
            Vector2 alternate = -tangent;
            Vector2 tangentDestination = arena.ConstrainActorPosition(Position + (tangent * probeDistance), actorRadius);
            Vector2 alternateDestination = arena.ConstrainActorPosition(Position + (alternate * probeDistance), actorRadius);
            float tangentTravel = (tangentDestination - Position).sqrMagnitude;
            float alternateTravel = (alternateDestination - Position).sqrMagnitude;
            Vector2 chosen = tangentTravel >= alternateTravel ? tangentDestination - Position : alternateDestination - Position;
            return chosen.sqrMagnitude > 0.01f ? chosen.normalized : director.NavigationDirection(Position, player.Position);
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
            desiredMovement = Vector2.zero;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.LogWarning($"Crownfall recovered living {Archetype} from {previous} to {recovered}.", this);
#endif
        }

        private IEnumerator Death()
        {
            if (dying)
            {
                yield break;
            }
            dying = true;
            desiredMovement = Vector2.zero;
            director.ReleaseAttackSlot(this);
            GetComponent<Collider2D>().enabled = false;
            bootstrap.Audio.Play(CrownfallSound.EnemyDeath, IsBoss ? 1f : 0.55f, IsBoss ? 0.7f : RandomizedDelay(0.88f, 1.12f));
            CrownfallEffects.SpawnParticle(catalog, IsBoss ? TinySwordsParticleId.Explosion : TinySwordsParticleId.Dust, Position, IsBoss ? new Color(0.9f, 0.15f, 0.2f) : Color.white, IsBoss ? 2.6f : 0.7f, IsBoss ? 1.3f : 0.65f);
            bootstrap.RegisterEnemyDefeat(IsBoss ? 500 : Elite ? 75 : 35);
            player.AddExperience(IsBoss ? 180f : Elite ? 55f : Archetype == EnemyArchetype.Monk ? 32f : 24f);
            player.OnEnemyKilled();
            yield return visual.DeathRoutine(IsBoss);
            director.NotifyEnemyRemoved(this);
            Destroy(gameObject);
        }

        private bool HasLineOfSight(Vector2 target)
        {
            RaycastHit2D[] hits = Physics2D.LinecastAll(Position, target);
            for (int index = 0; index < hits.Length; index++)
            {
                if (hits[index].collider != null && hits[index].collider.GetComponentInParent<ArenaObstacle>() != null)
                {
                    return false;
                }
            }
            return true;
        }

        private Vector2 CalculateSeparation()
        {
            Vector2 result = Vector2.zero;
            int count = 0;
            for (int index = 0; index < ActiveEnemies.Count; index++)
            {
                EnemyController other = ActiveEnemies[index];
                if (other == null || other == this || !other.IsAlive)
                {
                    continue;
                }
                Vector2 away = Position - other.Position;
                float distance = away.magnitude;
                if (distance > 0.02f && distance < 1.15f)
                {
                    result += away.normalized * (1.15f - distance);
                    count++;
                }
            }
            return count > 0 ? result / count : Vector2.zero;
        }

        private Vector2 PerpendicularOffset()
        {
            Vector2 toPlayer = (player.Position - Position).normalized;
            float sign = (spawnSequence & 1) == 0 ? 1f : -1f;
            return new Vector2(-toPlayer.y, toPlayer.x) * sign;
        }

        private float RandomizedDelay(float minimum, float maximum)
        {
            var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(director.Node.EncounterSeed, spawnSequence));
            return random.Range(minimum, maximum);
        }

        private void OnDestroy()
        {
            ActiveEnemies.Remove(this);
        }
    }
}
