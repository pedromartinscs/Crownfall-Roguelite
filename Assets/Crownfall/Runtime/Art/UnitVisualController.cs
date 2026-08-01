using System.Collections;
using UnityEngine;

namespace Crownfall
{
    public sealed class UnitVisualController : MonoBehaviour
    {
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private SpriteRenderer shadowRenderer;
        private Color baseColor = Color.white;
        private TinySwordsAnimationId? currentAnimation;
        private bool currentIsLoop;

        public SpriteRenderer Renderer => spriteRenderer;
        public TinySwordsAnimationId? CurrentAnimation => currentAnimation;
        public int AnimatorPlayRequests { get; private set; }

        public void Initialize(Sprite shadowSprite, Color tint, bool elite)
        {
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            baseColor = tint;
            spriteRenderer.color = tint;
            spriteRenderer.sortingOrder = 20;
            transform.localScale = elite ? Vector3.one * 1.08f : Vector3.one;
            if (shadowSprite != null)
            {
                var shadow = new GameObject("Shadow");
                shadow.transform.SetParent(transform, false);
                shadow.transform.localPosition = new Vector3(0f, -0.72f, 0.05f);
                shadow.transform.localScale = new Vector3(1.15f, 0.55f, 1f);
                shadowRenderer = shadow.AddComponent<SpriteRenderer>();
                shadowRenderer.sprite = shadowSprite;
                shadowRenderer.color = new Color(0f, 0f, 0f, 0.34f);
                shadowRenderer.sortingOrder = 19;
            }
        }

        public bool PlayLoop(TinySwordsAnimationId animationId)
        {
            if (currentIsLoop && currentAnimation == animationId)
            {
                return false;
            }
            PlayState(animationId, 0f, true);
            return true;
        }

        public void PlayOneShot(TinySwordsAnimationId animationId)
        {
            PlayState(animationId, 0f, false);
        }

        public void Replay(TinySwordsAnimationId animationId, float normalizedTime = 0f)
        {
            PlayState(animationId, normalizedTime, false);
        }

        private void PlayState(TinySwordsAnimationId animationId, float normalizedTime, bool loop)
        {
            if (animator == null)
            {
                return;
            }
            string state = animationId switch
            {
                TinySwordsAnimationId.DirectionalAttack => "DirectionalAttack",
                _ => animationId.ToString()
            };
            animator.Play(state, 0, normalizedTime);
            currentAnimation = animationId;
            currentIsLoop = loop;
            AnimatorPlayRequests++;
        }

        public void SetFacing(Vector2 direction)
        {
            if (spriteRenderer != null && Mathf.Abs(direction.x) > 0.05f)
            {
                spriteRenderer.flipX = direction.x < 0f;
            }
        }

        public void SetElite(bool elite)
        {
            baseColor = elite ? new Color(1f, 0.78f, 0.2f) : baseColor;
            if (spriteRenderer != null)
            {
                spriteRenderer.color = baseColor;
            }
        }

        public void Flash(Color color, float duration = 0.09f)
        {
            if (gameObject.activeInHierarchy)
            {
                StartCoroutine(FlashRoutine(color, duration));
            }
        }

        public IEnumerator DeathRoutine(bool dramatic)
        {
            if (animator != null)
            {
                animator.enabled = false;
            }
            currentAnimation = null;
            currentIsLoop = false;
            float duration = dramatic ? 1.25f : 0.65f;
            Vector3 startScale = transform.localScale;
            Vector3 startPosition = transform.position;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.localScale = Vector3.Lerp(startScale, startScale * (dramatic ? 1.35f : 0.35f), t);
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, dramatic ? 22f : 70f, t));
                transform.position = startPosition + new Vector3(0f, Mathf.Sin(t * Mathf.PI) * 0.3f, 0f);
                if (spriteRenderer != null)
                {
                    Color color = baseColor;
                    color.a = 1f - (t * t);
                    spriteRenderer.color = color;
                }
                if (shadowRenderer != null)
                {
                    Color shadow = shadowRenderer.color;
                    shadow.a = 0.34f * (1f - t);
                    shadowRenderer.color = shadow;
                }
                yield return null;
            }
        }

        private IEnumerator FlashRoutine(Color color, float duration)
        {
            spriteRenderer.color = color;
            yield return new WaitForSecondsRealtime(duration);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = baseColor;
            }
        }

        private void LateUpdate()
        {
            if (spriteRenderer == null)
            {
                return;
            }
            int order = 500 - Mathf.RoundToInt(transform.position.y * 10f);
            spriteRenderer.sortingOrder = order;
            if (shadowRenderer != null)
            {
                shadowRenderer.sortingOrder = order - 1;
            }
        }
    }
}
