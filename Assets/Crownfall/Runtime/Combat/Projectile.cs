using UnityEngine;

namespace Crownfall
{
    public sealed class Projectile : MonoBehaviour
    {
        private readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[12];
        private GameBootstrap bootstrap;
        private TinySwordsFaction faction;
        private Vector2 direction;
        private float speed;
        private float damage;
        private float expiresAt;
        private bool playerOwned;

        public static Projectile Create(
            GameBootstrap owner,
            TinySwordsCatalog catalog,
            TinySwordsFaction faction,
            Vector2 position,
            Vector2 direction,
            float speed,
            float damage,
            bool playerOwned)
        {
            TinySwordsSpriteId id = faction switch
            {
                TinySwordsFaction.Blue => TinySwordsSpriteId.ArrowBlue,
                TinySwordsFaction.Purple => TinySwordsSpriteId.ArrowPurple,
                TinySwordsFaction.Black => TinySwordsSpriteId.ArrowBlack,
                _ => TinySwordsSpriteId.ArrowRed
            };
            if (!catalog.TryGetSprite(id, out Sprite sprite))
            {
                return null;
            }
            var gameObject = new GameObject(faction + " Arrow", typeof(SpriteRenderer));
            gameObject.transform.position = position;
            gameObject.transform.right = direction;
            SpriteRenderer renderer = gameObject.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 720;
            gameObject.transform.localScale = Vector3.one * 0.62f;
            Projectile projectile = gameObject.AddComponent<Projectile>();
            projectile.bootstrap = owner;
            projectile.faction = faction;
            projectile.direction = direction.normalized;
            projectile.speed = speed;
            projectile.damage = damage;
            projectile.playerOwned = playerOwned;
            projectile.expiresAt = Time.time + 4f;
            return projectile;
        }

        private void Update()
        {
            if (Time.time >= expiresAt || bootstrap == null || bootstrap.State == GameState.Results)
            {
                Destroy(gameObject);
                return;
            }
            float distance = speed * Time.deltaTime;
            int count = Physics2D.CircleCastNonAlloc(transform.position, 0.12f, direction, hitBuffer, distance);
            for (int index = 0; index < count; index++)
            {
                Collider2D collider = hitBuffer[index].collider;
                if (collider == null)
                {
                    continue;
                }
                if (collider.GetComponentInParent<ArenaObstacle>() != null)
                {
                    Impact();
                    return;
                }
                ICombatTarget target = collider.GetComponentInParent<ICombatTarget>();
                if (target == null || !target.IsAlive || target.Faction == faction)
                {
                    continue;
                }
                if (playerOwned ? target.Faction != TinySwordsFaction.Blue : target.Faction == TinySwordsFaction.Blue)
                {
                    target.ReceiveHit(new CombatHit(damage, 1.8f, transform.position, false, false));
                    Impact();
                    return;
                }
            }
            transform.position += (Vector3)(direction * distance);
        }

        private void Impact()
        {
            CrownfallEffects.SpawnParticle(bootstrap.Catalog, TinySwordsParticleId.Dust, transform.position, Color.white, 0.4f, 0.4f);
            Destroy(gameObject);
        }
    }
}
