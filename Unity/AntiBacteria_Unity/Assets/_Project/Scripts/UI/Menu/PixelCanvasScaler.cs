using UnityEngine;
using UnityEngine.UI;

namespace AntiBacteria.UI.Menu
{
    /// <summary>
    /// Scales a canvas by the same WHOLE number as the world camera (PixelScreen: 5x at 1920x1080), so UI and world
    /// pixels are the same size and text stays sharp. Menus are laid out in a 320x180 child centred on screen;
    /// things that belong to the screen edges (HUD, boss bar) anchor to the canvas itself.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(CanvasScaler))]
    public class PixelCanvasScaler : MonoBehaviour
    {
        public const int Width = 320;
        public const int Height = 180;

        private CanvasScaler scaler;
        private int lastW, lastH, lastVersion = -1;

        public static int ScaleFor(int screenW, int screenH) => AntiBacteria.Core.PixelScreen.ScaleFor(screenW, screenH);

        /// <summary>
        /// World pixels per layout unit. Menus are laid out on the 320x180 grid at 2 world pixels per unit, so they
        /// fill the 640x360 view while their text (half-size pixel font) and hairlines stay at 1 world pixel.
        /// The HUD uses the same 2 so its icons and numbers match the menus' text; the cursor stays at world size (1).
        /// </summary>
        public int UnitPixels => GetComponent<PixelCursor>() != null ? 1 : 2;

        private void OnEnable()
        {
            scaler = GetComponent<CanvasScaler>();
            lastW = lastH = 0;
            Apply();
        }

        private void Update() => Apply();

        private void Apply()
        {
            if (scaler == null) return;
            if (Screen.width == lastW && Screen.height == lastH && lastVersion == AntiBacteria.Core.PixelScreen.Version) return;
            lastW = Screen.width;
            lastH = Screen.height;
            lastVersion = AntiBacteria.Core.PixelScreen.Version;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.referencePixelsPerUnit = 16f;
            scaler.scaleFactor = ScaleFor(lastW, lastH) * UnitPixels;
        }
    }
}
