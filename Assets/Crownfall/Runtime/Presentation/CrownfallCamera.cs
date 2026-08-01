using UnityEngine;

namespace Crownfall
{
    [RequireComponent(typeof(Camera))]
    public sealed class CrownfallCamera : MonoBehaviour
    {
        private Transform target;
        private Vector2 minimum;
        private Vector2 maximum;
        private float shakeRemaining;
        private float shakeMagnitude;
        private float shakeSetting = 0.8f;

        public void Initialize(Transform followTarget, Vector2 boundsMinimum, Vector2 boundsMaximum, float setting)
        {
            target = followTarget;
            minimum = boundsMinimum;
            maximum = boundsMaximum;
            shakeSetting = Mathf.Clamp01(setting);
            Camera camera = GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.3f;
            camera.backgroundColor = new Color(0.035f, 0.055f, 0.075f);
            camera.clearFlags = CameraClearFlags.SolidColor;
        }

        public void SetTarget(Transform followTarget) => target = followTarget;

        public void Shake(float magnitude, float duration)
        {
            shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
            shakeRemaining = Mathf.Max(shakeRemaining, duration);
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }
            Vector3 desired = target.position;
            desired.x = Mathf.Clamp(desired.x, minimum.x, maximum.x);
            desired.y = Mathf.Clamp(desired.y, minimum.y, maximum.y);
            desired.z = -10f;
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime));
            if (shakeRemaining > 0f && shakeSetting > 0f)
            {
                shakeRemaining -= Time.unscaledDeltaTime;
                Vector2 offset = Random.insideUnitCircle * shakeMagnitude * shakeSetting;
                transform.position += new Vector3(offset.x, offset.y, 0f);
                shakeMagnitude *= Mathf.Exp(-8f * Time.unscaledDeltaTime);
            }
        }
    }
}
