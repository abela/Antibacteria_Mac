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
        internal static Color32[] Read(Sprite s, out int w, out int h)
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

    /// <summary>
    /// The same idea for the screens: a pixel icon redrawn as shaded clay beads, eight times finer, so HUD icons,
    /// digits, button prompts and the cursor match the clay world. Palette icons take the palette's colours.
    /// </summary>
    public static class ClayBeads
    {
        private static readonly Dictionary<long, Sprite> cache = new Dictionary<long, Sprite>();
        public static int Version { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { cache.Clear(); Version = 0; }

        /// <summary>Palette icons are drawn in the palette's colours: a new palette means new icons.</summary>
        public static void PaletteChanged() { cache.Clear(); Version++; }

        public static Sprite For(Sprite s, bool palette)
        {
            long key = ((long)s.GetInstanceID() << 1) | (palette ? 1L : 0L);
            if (cache.TryGetValue(key, out Sprite b) && b != null) return b;
            b = Build(s, palette);
            cache[key] = b;
            return b;
        }

        private static Sprite Build(Sprite s, bool palette)
        {
            Color32[] px = ClayToken.Read(s, out int w, out int h);
            int K = w > 160 || h > 40 ? 5 : 8;                                // texels per source pixel: fewer for wide titles
            Color fg = new Color(0.93f, 0.9f, 0.82f), ac = new Color(0.95f, 0.62f, 0.15f), bg = new Color(0.05f, 0.07f, 0.16f);
            AntiBacteria.Rendering.Palette pal = AntiBacteria.Rendering.PaletteManager.Current;
            if (pal != null)
            {
                fg = pal.Get(AntiBacteria.Rendering.PaletteRole.Foreground);
                ac = pal.Get(AntiBacteria.Rendering.PaletteRole.Accent);
                bg = pal.Get(AntiBacteria.Rendering.PaletteRole.Background);
            }
            int W = w * K, H = h * K;
            var o = new Color32[W * H];
            var zb = new float[W * H];
            float r = 0.6f * K;
            Vector3 L = new Vector3(-0.45f, 0.62f, 0.64f).normalized;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color32 c = px[y * w + x];
                    if (c.a <= 127) continue;
                    Color col;
                    if (palette)
                    {
                        bool red = c.r > 140 && c.g < 110 && c.b < 110;
                        bool dark = !red && c.r + c.g + c.b < 200;
                        col = red ? ac : dark ? bg : fg;
                    }
                    else col = new Color(c.r / 255f, c.g / 255f, c.b / 255f);
                    float cx = (x + 0.5f) * K, cy = (y + 0.5f) * K;
                    int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - r)), x1 = Mathf.Min(W - 1, Mathf.CeilToInt(cx + r));
                    int y0 = Mathf.Max(0, Mathf.FloorToInt(cy - r)), y1 = Mathf.Min(H - 1, Mathf.CeilToInt(cy + r));
                    for (int ty = y0; ty <= y1; ty++)
                        for (int tx = x0; tx <= x1; tx++)
                        {
                            float dx = (tx + 0.5f - cx) / r, dy = (ty + 0.5f - cy) / r, d2 = dx * dx + dy * dy;
                            if (d2 >= 1f) continue;
                            float nz = Mathf.Sqrt(1f - d2);
                            int i = ty * W + tx;
                            if (nz <= zb[i]) continue;                      // a higher bead is already here
                            zb[i] = nz;
                            float lum = 0.55f + 0.6f * Mathf.Max(0f, dx * L.x + dy * L.y + nz * L.z);
                            float spec = Mathf.Pow(Mathf.Max(0f, dx * -0.3f + dy * 0.42f + nz * 0.86f), 24f) * 0.3f;
                            float a = Mathf.Clamp01((1f - Mathf.Sqrt(d2)) * r);
                            o[i] = new Color(Mathf.Clamp01(col.r * lum + spec), Mathf.Clamp01(col.g * lum + spec), Mathf.Clamp01(col.b * lum + spec), a);
                        }
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = s.name + " beads" };
            tex.SetPixels32(o);
            tex.Apply(false, true);
            Sprite b = Sprite.Create(tex, new Rect(0f, 0f, W, H), new Vector2(s.pivot.x / w, s.pivot.y / h), s.pixelsPerUnit * K, 0, SpriteMeshType.FullRect);
            b.name = s.name;
            return b;
        }
    }
}
