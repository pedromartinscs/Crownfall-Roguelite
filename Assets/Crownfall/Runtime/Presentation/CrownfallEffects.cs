using System.Collections;
using UnityEngine;

namespace Crownfall
{
    public static class CrownfallEffects
    {
        public static GameObject SpawnParticle(TinySwordsCatalog catalog, TinySwordsParticleId id, Vector2 position, Color tint, float scale = 1f, float lifetime = 0.8f)
        {
            if (catalog == null || !catalog.TryGetParticle(id, out TinySwordsParticleEntry entry) || entry.Prefab == null)
            {
                return null;
            }
            GameObject effect = Object.Instantiate(entry.Prefab, position, Quaternion.identity);
            effect.name = id + " Effect";
            effect.transform.localScale = Vector3.one * scale;
            SpriteRenderer renderer = effect.GetComponent<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.color = tint;
                renderer.sortingOrder = 800;
            }
            Object.Destroy(effect, lifetime);
            return effect;
        }

        public static GameObject CreateTelegraph(Vector2 position, Vector2 direction, float length, float width, float duration, Color color)
        {
            var telegraph = new GameObject("Attack Telegraph", typeof(LineRenderer));
            LineRenderer line = telegraph.GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.SetPosition(0, position);
            line.SetPosition(1, position + (direction.normalized * length));
            line.startWidth = width;
            line.endWidth = width * 0.7f;
            line.startColor = new Color(color.r, color.g, color.b, 0.14f);
            line.endColor = new Color(color.r, color.g, color.b, 0.62f);
            line.sortingOrder = 750;
            line.material = new Material(Shader.Find("Sprites/Default"));
            Object.Destroy(telegraph, duration);
            return telegraph;
        }

        public static IEnumerator HitStop(float duration, float scale = 0.08f)
        {
            float previous = Time.timeScale;
            Time.timeScale = Mathf.Min(previous, scale);
            yield return new WaitForSecondsRealtime(duration);
            if (Time.timeScale <= scale + 0.01f)
            {
                Time.timeScale = previous;
            }
        }
    }
}
