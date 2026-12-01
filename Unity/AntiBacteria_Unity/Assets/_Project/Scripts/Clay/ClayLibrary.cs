using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AntiBacteria.Clay
{
    /// <summary>
    /// Everything the clay look needs at run time: the baked models (one mesh per animation frame), the clay
    /// materials, the post-processing profile and which URP renderer draws the clay world.
    /// Lives in Resources so the skin can start before the first scene. AntiBacteria > Clay > Rebuild Library.
    /// </summary>
    public class ClayLibrary : ScriptableObject
    {
        public const string ResourceName = "ClayLibrary";

        public Material clay, floor, glow;
        public VolumeProfile post;
        [Tooltip("Index of the 3D renderer in the URP asset's renderer list.")]
        public int rendererIndex = 1;

        [Header("Screens")]
        [Tooltip("The moulded twin of the pixel font, and the pixel font it replaces while the clay look is on.")]
        public TMPro.TMP_FontAsset uiFont;
        public TMPro.TMP_FontAsset uiFontSource;
        [Tooltip("The clay title (Steam/KeyArt3D library logo), shown instead of the pixel title on the main menu.")]
        public Texture2D logo;

        [System.Serializable]
        public class Clip { public string name; public Mesh[] frames; }
        public List<Clip> clips = new List<Clip>();

        private Dictionary<string, Mesh[]> map;
        private static ClayLibrary cached;
        private static bool looked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { cached = null; looked = false; }

        public static ClayLibrary Load()
        {
            if (!looked) { cached = Resources.Load<ClayLibrary>(ResourceName); looked = true; }
            return cached;
        }

        private void OnEnable() { map = null; }

        /// <summary>The frames of an animation ("hero_run", "gnida"), or null when that model is not baked yet.</summary>
        public Mesh[] Get(string clip)
        {
            if (string.IsNullOrEmpty(clip)) return null;
            if (map == null)
            {
                map = new Dictionary<string, Mesh[]>();
                foreach (Clip c in clips) if (c != null && c.frames != null && c.frames.Length > 0) map[c.name] = c.frames;
            }
            return map.TryGetValue(clip, out Mesh[] f) ? f : null;
        }
    }
}
