using UnityEngine;

namespace Crownfall
{
    public static class CrownfallPlatform
    {
        public const int DesktopTargetFrameRate = 120;
        public const int WebGLTargetFrameRate = 60;

        public static int TargetFrameRate(RuntimePlatform platform) =>
            platform == RuntimePlatform.WebGLPlayer ? WebGLTargetFrameRate : DesktopTargetFrameRate;

        public static bool ShowsQuitButton(RuntimePlatform platform) => platform != RuntimePlatform.WebGLPlayer;
    }
}
