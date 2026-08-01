using System.Collections;
using UnityEngine;

namespace Crownfall
{
    public sealed class SiegeObjective : MonoBehaviour, ICombatTarget
    {
        private EncounterDirector director;
        private CombatantModel combatant;
        private SpriteRenderer spriteRenderer;
        private bool dying;

        public bool IsAlive => combatant != null && combatant.IsAlive;
        public Vector2 Position => transform.position;
        public TinySwordsFaction Faction { get; private set; }
        public float HealthRatio => combatant == null ? 0f : combatant.Health / combatant.MaxHealth;

        public static SiegeObjective Create(EncounterDirector director, TinySwordsCatalog catalog, TinySwordsFaction faction, Vector2 position, float difficulty)
        {
            TinySwordsSpriteId id = faction switch
            {
                TinySwordsFaction.Purple => TinySwordsSpriteId.BuildingPurpleBarracks,
                TinySwordsFaction.Black => TinySwordsSpriteId.BuildingBlackBarracks,
                _ => TinySwordsSpriteId.BuildingRedBarracks
            };
            if (!catalog.TryGetSprite(id, out Sprite sprite))
            {
                return null;
            }
            var gameObject = new GameObject(faction + " Barracks Objective", typeof(SpriteRenderer));
            gameObject.transform.position = position;
            SpriteRenderer renderer = gameObject.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 350 - Mathf.RoundToInt(position.y * 10f);
            gameObject.transform.localScale = Vector3.one * 0.78f;
            BoxCollider2D collider = gameObject.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(1.7f, 1.1f);
            collider.offset = new Vector2(0f, -0.15f);
            SiegeObjective objective = gameObject.AddComponent<SiegeObjective>();
            objective.director = director;
            objective.combatant = new CombatantModel(175f * difficulty, 1f);
            objective.spriteRenderer = renderer;
            objective.Faction = faction;
            return objective;
        }

        public DamageResolution ReceiveHit(CombatHit hit)
        {
            if (dying)
            {
                return default;
            }
            DamageResolution result = combatant.Receive(new DamageRequest(hit.Damage, Vector2.right, 0f, true), Time.time);
            if (result.Outcome == DamageOutcome.Killed)
            {
                StartCoroutine(DestroyObjective());
            }
            else if (result.Outcome == DamageOutcome.Damaged)
            {
                StartCoroutine(Flash());
            }
            return result;
        }

        private IEnumerator Flash()
        {
            spriteRenderer.color = Color.white * 1.25f;
            yield return new WaitForSeconds(0.08f);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white;
            }
        }

        private IEnumerator DestroyObjective()
        {
            dying = true;
            GetComponent<Collider2D>().enabled = false;
            CrownfallEffects.SpawnParticle(director.Bootstrap.Catalog, TinySwordsParticleId.Explosion, Position, new Color(1f, 0.48f, 0.18f), 2f, 1f);
            float elapsed = 0f;
            while (elapsed < 0.55f)
            {
                elapsed += Time.deltaTime;
                transform.localScale *= 1f - (Time.deltaTime * 1.5f);
                spriteRenderer.color = new Color(1f, 1f, 1f, 1f - (elapsed / 0.55f));
                yield return null;
            }
            director.NotifyObjectiveDestroyed(this);
            Destroy(gameObject);
        }
    }
}
