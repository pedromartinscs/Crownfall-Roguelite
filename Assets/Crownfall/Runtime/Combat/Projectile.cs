using UnityEngine;
using System.Collections.Generic;

namespace Crownfall
{
    public sealed class Projectile : MonoBehaviour
    {
        private static readonly Stack<Projectile> Pool = new Stack<Projectile>();
        private readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[12];
        private GameBootstrap bootstrap;
        private TinySwordsFaction faction;
        private Vector2 direction;
        private float speed;
        private float damage;
        private float expiresAt;
        private bool playerOwned;
        private bool activeProjectile;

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
            Projectile projectile = null;
            while (Pool.Count > 0 && projectile == null) projectile = Pool.Pop();
            if (projectile == null)
            {
                var pooledObject = new GameObject("Pooled Arrow", typeof(SpriteRenderer));
                projectile = pooledObject.AddComponent<Projectile>();
            }
            GameObject gameObject = projectile.gameObject;
            gameObject.SetActive(true);
            gameObject.name = faction + " Arrow";
            gameObject.transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.right, direction));
            SpriteRenderer renderer = gameObject.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 720;
            gameObject.transform.localScale = Vector3.one * 0.62f;
            projectile.bootstrap = owner;
            projectile.faction = faction;
            projectile.direction = direction.normalized;
            projectile.speed = speed;
            projectile.damage = damage;
            projectile.playerOwned = playerOwned;
            projectile.expiresAt = Time.time + 4f;
            projectile.activeProjectile = true;
            return projectile;
        }

        private void Update()
        {
            if (Time.time >= expiresAt || bootstrap == null || bootstrap.State == GameState.Results)
            {
                Recycle();
                return;
            }
            float distance = speed * Time.deltaTime;
            int count = Physics2D.CircleCast(transform.position, 0.12f, direction, ContactFilter2D.noFilter, hitBuffer, distance);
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
            Recycle();
        }

        private void Recycle()
        {
            if (!activeProjectile)
            {
                return;
            }
            activeProjectile = false;
            gameObject.SetActive(false);
            Pool.Push(this);
        }
    }
}
