using System.Collections.Generic;
using UnityEngine;

namespace AntiBacteria.Clay
{
    /// <summary>
    /// Turns any pixel sprite into clay without a hand-made model: every pixel becomes a pressed bead of clay
    /// (white pixels cream, red pixels red, black pixels dark). Used for icons, flags, rings, bars and any
    /// character that has no baked model yet, so nothing in the game is ever invisible in the clay view.
    /// </summary>
    public static class ClayToken
    {
        public static readonly Color Fg = new Color(0.80f, 0.77f, 0.68f);
        public static readonly Color Accent = new Color(0.86f, 0.10f, 0.08f);
        public static readonly Color Dark = new Color(0.030f, 0.032f, 0.06f);

        private static readonly Dictionary<int, Mesh> cache = new Dictionary<int, Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { cache.Clear(); }

        public static Mesh For(Sprite s)
        {
            if (s == null) return null;
            int id = s.GetInstanceID();
            if (cache.TryGetValue(id, out Mesh m) && m != null) return m;
            m = Build(s);
            cache[id] = m;
            return m;
        }

        private static Mesh Build(Sprite s)
        {
            Color32[] px = Read(s, out int w, out int h);
            float u = 1f / s.pixelsPerUnit;
            Vector2 pivot = s.pivot;
            int count = 0;
            foreach (Color32 c in px) if (c.a > 127) count++;
            int lon = count > 700 ? 4 : count > 150 ? 5 : 7, lat = count > 700 ? 2 : count > 150 ? 3 : 4;
            var b = new ClayShapes.Builder();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color32 c = px[y * w + x];
                    if (c.a <= 127) continue;
                    bool red = c.r > 140 && c.g < 110 && c.b < 110;
                    bool dark = !red && c.r + c.g + c.b < 200;
                    Color col = red ? Accent : dark ? Dark : Fg;
                    var at = new Vector3((x + 0.5f - pivot.x) * u, (y + 0.5f - pivot.y) * u, 0f);
                    // the built sphere's poles are on Y: stand it on Z so the round side faces the viewer
                    b.Blob(at, u * 0.7f, new Vector3(1f, 1f, dark ? 0.55f : 0.85f), col, red ? 0.12f : 0f, dark ? 0.45f : 0.2f, 0.8f, lon, lat);
                }
            if (count == 0) b.Blob(Vector3.zero, u * 0.01f, Vector3.one, Fg, 0f, 0f, 1f, 4, 2);
            return b.ToMesh("Token " + s.name, false);
        }

        /// <summary>The sprite's pixels, also when its texture is not readable (drawn to a temporary target and read back).</summary>
        private static Color32[] Read(Sprite s, out int w, out int h)
        {
            Rect r = s.textureRect;
            w = Mathf.Max(1, Mathf.RoundToInt(r.width)); h = Mathf.Max(1, Mathf.RoundToInt(r.height));
            Texture2D tex = s.texture;
            int x0 = Mathf.RoundToInt(r.x), y0 = Mathf.RoundToInt(r.y);
            if (tex.isReadable)
            {
                Color32[] all = tex.GetPixels32();
                var outPx = new Color32[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        outPx[y * w + x] = all[(y0 + y) * tex.width + x0 + x];
                return outPx;
            }
            RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            FilterMode fm = tex.filterMode;
            Graphics.Blit(tex, rt);
            RenderTexture prev = RenderTexture.active;
            RenderTexture.active = rt;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(x0, y0, w, h), 0, 0);
            copy.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            tex.filterMode = fm;
            Color32[] res = copy.GetPixels32();
            Object.Destroy(copy);
            return res;
        }
    }
}
