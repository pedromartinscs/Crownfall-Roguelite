using UnityEngine;

namespace Crownfall
{
    [ExecuteAlways]
    [RequireComponent(typeof(Camera))]
    public sealed class ShowcaseCameraSettings : MonoBehaviour
    {
        public const float PresentationAspect = 16f / 9f;

        private void OnEnable()
        {
            Apply();
        }

        private void OnValidate()
        {
            Apply();
        }

        public void Apply()
        {
            Camera targetCamera = GetComponent<Camera>();
            targetCamera.orthographic = true;
            targetCamera.aspect = PresentationAspect;
        }
    }
}
