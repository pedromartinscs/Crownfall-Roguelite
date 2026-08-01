using System.Collections;
using UnityEngine;

namespace Crownfall
{
    public sealed class AmbientSheep : MonoBehaviour
    {
        private Animator animator;
        private SpriteRenderer spriteRenderer;
        private int sequence;

        public void Initialize(int animationSequence)
        {
            sequence = animationSequence;
            animator = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            transform.localScale = Vector3.one * 0.62f;
            StartCoroutine(AlternateIdleAndGrazing());
        }

        private IEnumerator AlternateIdleAndGrazing()
        {
            var random = new DeterministicRandom(DeterministicRandom.DeriveSeed(9041, sequence));
            while (animator != null)
            {
                animator.Play("Idle", 0, 0f);
                yield return new WaitForSeconds(random.Range(3.5f, 6.5f));
                animator.Play("Grass", 0, 0f);
                yield return new WaitForSeconds(random.Range(4.5f, 8f));
            }
        }

        private void LateUpdate()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = 480 - Mathf.RoundToInt(transform.position.y * 10f);
            }
        }
    }
}
