using System.Collections.Generic;
using System.Text;
using AntiBacteria.Rendering;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AntiBacteria.UI.Menu
{
    /// <summary>
    /// The game's own pixel blackletter for titles (13 px tall: 3 px ascenders, 7 px x-height, 3 px descenders;
    /// capitals 10 px). Renders a string into a sprite: white letters shading darker toward the bottom (the
    /// Image colour tints them), a 1 px black outline and a soft drop shadow, so titles read on any backdrop.
    /// Latin letters, digits and a little punctuation only: CanRender() says when to fall back to the pixel font.
    /// </summary>
    public static class Blackletter
    {
        public const int GlyphHeight = 13;
        private const int Pad = 1, ShadowPad = 1;

        private readonly struct Glyph
        {
            public readonly int top;
            public readonly string[] rows;
            public readonly int width;

            public Glyph(int top, string[] rows)
            {
                this.top = top;
                this.rows = rows;
                int w = 0;
                foreach (string r in rows) w = Mathf.Max(w, r.Length);
                width = w;
            }
        }

        private static readonly Dictionary<char, Glyph> Glyphs = new Dictionary<char, Glyph>
        {
            { 'a', new Glyph(3, new[] { ".###.", "...##", ".####", "##.##", "##.##", "##.##", ".##.#" }) },
            { 'b', new Glyph(0, new[] { "##...", "##...", "##...", "####.", "##.##", "##.##", "##.##", "##.##", "##.##", "####." }) },
            { 'c', new Glyph(3, new[] { ".####", "##..#", "##...", "##...", "##...", "##..#", ".###." }) },
            { 'd', new Glyph(0, new[] { "...##", "..###", "..##.", ".####", "##.##", "##.##", "##.##", "##.##", "##.##", ".####" }) },
            { 'e', new Glyph(3, new[] { ".###.", "##.##", "##.##", "#####", "##...", "##..#", ".###." }) },
            { 'f', new Glyph(0, new[] { "..###", ".##..", ".##..", "####.", ".##..", ".##..", ".##..", ".##..", ".##..", ".##..", "##..." }) },
            { 'g', new Glyph(3, new[] { ".####", "##.##", "##.##", "##.##", "##.##", ".####", "...##", "...##", "#.##.", ".##.." }) },
            { 'h', new Glyph(0, new[] { "##...", "##...", "##...", "####.", "##.##", "##.##", "##.##", "##.##", "##.##", "##.##", "...#." }) },
            { 'i', new Glyph(0, new[] { ".#.", "...", "...", "##.", "##.", "##.", "##.", "##.", "##.", ".##" }) },
            { 'j', new Glyph(0, new[] { ".#.", "...", "...", "##.", "##.", "##.", "##.", "##.", "##.", "##.", "##.", "#.." }) },
            { 'k', new Glyph(0, new[] { "##...", "##...", "##...", "##.##", "##.#.", "###..", "##.#.", "##.##", "##.##", "##..#" }) },
            { 'l', new Glyph(0, new[] { "##.", "##.", "##.", "##.", "##.", "##.", "##.", "##.", "##.", ".##" }) },
            { 'm', new Glyph(3, new[] { "##.#.#.", "#######", "##.##.#", "##.##.#", "##.##.#", "##.##.#", "##.##.#" }) },
            { 'n', new Glyph(3, new[] { "##.#.", "#####", "##.##", "##.##", "##.##", "##.##", "##.##" }) },
            { 'o', new Glyph(3, new[] { ".###.", "##.##", "##.##", "##.##", "##.##", "##.##", ".###." }) },
            { 'p', new Glyph(3, new[] { "##.#.", "#####", "##.##", "##.##", "##.##", "#####", "##.#.", "##...", "##...", "#...." }) },
            { 'q', new Glyph(3, new[] { ".#.##", "#####", "##.##", "##.##", "##.##", "#####", ".#.##", "...##", "...##", "....#" }) },
            { 'r', new Glyph(3, new[] { "##.##", "#####", "##...", "##...", "##...", "##...", "##..." }) },
            { 's', new Glyph(3, new[] { ".####", "##...", "##...", ".###.", "...##", "...##", "####." }) },
            { 't', new Glyph(0, new[] { "....", ".#..", "##..", "####", "##..", "##..", "##..", "##..", "##.#", ".##." }) },
            { 'u', new Glyph(3, new[] { "##.##", "##.##", "##.##", "##.##", "##.##", "#####", ".#.##" }) },
            { 'v', new Glyph(3, new[] { "##.##", "##.##", "##.##", "##.##", ".###.", ".##..", "..#.." }) },
            { 'w', new Glyph(3, new[] { "##.##.#", "##.##.#", "##.##.#", "##.##.#", "##.##.#", "#######", ".#..#.." }) },
            { 'x', new Glyph(3, new[] { "##.##", "##.##", ".###.", "..#..", ".###.", "##.##", "##.##" }) },
            { 'y', new Glyph(3, new[] { "##.##", "##.##", "##.##", "##.##", "##.##", ".####", "...##", "...##", "#.##.", ".##.." }) },
            { 'z', new Glyph(3, new[] { "#####", "...##", "..##.", ".##..", "##...", "##...", "#####" }) },
            { '0', new Glyph(0, new[] { ".####.", "##..##", "##..##", "##..##", "##..##", "##..##", "##..##", "##..##", "##..##", ".####." }) },
            { '1', new Glyph(0, new[] { "..##", ".###", "####", "..##", "..##", "..##", "..##", "..##", "..##", ".####" }) },
            { '2', new Glyph(0, new[] { ".####.", "##..##", "....##", "....##", "...##.", "..##..", ".##...", "##....", "##...#", "######" }) },
            { '3', new Glyph(0, new[] { ".####.", "##..##", "....##", "....##", "..###.", "....##", "....##", "....##", "##..##", ".####." }) },
            { '4', new Glyph(0, new[] { "...##.", "..###.", ".####.", "##.##.", "##.##.", "######", "...##.", "...##.", "...##.", "..####" }) },
            { '5', new Glyph(0, new[] { "######", "##....", "##....", "#####.", "....##", "....##", "....##", "....##", "##..##", ".####." }) },
            { '6', new Glyph(0, new[] { "..###.", ".##...", "##....", "#####.", "##..##", "##..##", "##..##", "##..##", "##..##", ".####." }) },
            { '7', new Glyph(0, new[] { "######", "#...##", "....##", "...##.", "...##.", "..##..", "..##..", "..##..", ".##...", ".##..." }) },
            { '8', new Glyph(0, new[] { ".####.", "##..##", "##..##", "##..##", ".####.", "##..##", "##..##", "##..##", "##..##", ".####." }) },
            { '9', new Glyph(0, new[] { ".####.", "##..##", "##..##", "##..##", "##..##", ".#####", "....##", "....##", "...##.", ".###.." }) },
            { 'A', new Glyph(0, new[] { "..##...", ".####..", ".#.##..", "##..##.", "##..##.", "######.", "##..##.", "##..##.", "##..##.", "##..###" }) },
            { 'B', new Glyph(0, new[] { "#####..", ".##.##.", ".##.##.", ".##.##.", ".####..", ".##.##.", ".##..##", ".##..##", ".##.##.", "#####.." }) },
            { 'C', new Glyph(0, new[] { "..####.", ".##..##", "##....#", "##.....", "##.....", "##.....", "##.....", "##....#", ".##..##", "..####." }) },
            { 'D', new Glyph(0, new[] { "#####..", ".##.##.", ".##..##", ".##..##", ".##..##", ".##..##", ".##..##", ".##..##", ".##.##.", "#####.." }) },
            { 'E', new Glyph(0, new[] { "######", ".##..#", ".##...", ".##.#.", ".####.", ".##.#.", ".##...", ".##...", ".##..#", "######" }) },
            { 'F', new Glyph(0, new[] { "######", ".##..#", ".##...", ".##.#.", ".####.", ".##.#.", ".##...", ".##...", ".##...", "####.." }) },
            { 'G', new Glyph(0, new[] { "..####.", ".##..##", "##....#", "##.....", "##.....", "##..###", "##...##", "##...##", ".##..##", "..####." }) },
            { 'H', new Glyph(0, new[] { "##..##.", "##..##.", "##..##.", "##..##.", "######.", "##..##.", "##..##.", "##..##.", "##..##.", "##..###" }) },
            { 'I', new Glyph(0, new[] { "####", ".##.", ".##.", ".##.", ".##.", ".##.", ".##.", ".##.", ".##.", "####" }) },
            { 'J', new Glyph(0, new[] { "..####", "....##", "....##", "....##", "....##", "....##", "##..##", "##..##", ".##.##", "..###." }) },
            { 'K', new Glyph(0, new[] { "##..##", "##..##", "##.##.", "####..", "###...", "####..", "##.##.", "##..##", "##..##", "##...#" }) },
            { 'L', new Glyph(0, new[] { "####...", ".##....", ".##....", ".##....", ".##....", ".##....", ".##....", ".##...#", ".##..##", "#######" }) },
            { 'M', new Glyph(0, new[] { "##...##", "###.###", "#######", "##.#.##", "##.#.##", "##...##", "##...##", "##...##", "##...##", "##...##" }) },
            { 'N', new Glyph(0, new[] { "##..##", "###.##", "######", "##.###", "##..##", "##..##", "##..##", "##..##", "##..##", "##..##" }) },
            { 'O', new Glyph(0, new[] { "..###..", ".##.##.", "##...##", "##...##", "##...##", "##...##", "##...##", "##...##", ".##.##.", "..###.." }) },
            { 'P', new Glyph(0, new[] { "######.", ".##..##", ".##..##", ".##..##", ".#####.", ".##....", ".##....", ".##....", ".##....", "####..." }) },
            { 'Q', new Glyph(0, new[] { "..###..", ".##.##.", "##...##", "##...##", "##...##", "##...##", "##.#.##", "##..##.", ".##.##.", "..##.##" }) },
            { 'R', new Glyph(0, new[] { "######.", ".##..##", ".##..##", ".##..##", ".#####.", ".##.##.", ".##..##", ".##..##", ".##..##", "####..#" }) },
            { 'S', new Glyph(0, new[] { ".#####", "##...#", "##....", "##....", ".####.", "....##", "....##", "#...##", "##..##", ".####." }) },
            { 'T', new Glyph(0, new[] { "######", "#.##.#", "..##..", "..##..", "..##..", "..##..", "..##..", "..##..", "..##..", ".####." }) },
            { 'U', new Glyph(0, new[] { "##..##", "##..##", "##..##", "##..##", "##..##", "##..##", "##..##", "##..##", "##..##", ".####." }) },
            { 'V', new Glyph(0, new[] { "##...##", "##...##", "##...##", "##...##", ".##.##.", ".##.##.", ".##.##.", "..###..", "..###..", "...#..." }) },
            { 'W', new Glyph(0, new[] { "##...##", "##...##", "##...##", "##.#.##", "##.#.##", "##.#.##", "#######", "###.###", "##...##", "#.....#" }) },
            { 'X', new Glyph(0, new[] { "##..##", "##..##", ".####.", ".####.", "..##..", "..##..", ".####.", ".####.", "##..##", "##..##" }) },
            { 'Y', new Glyph(0, new[] { "##..##", "##..##", "##..##", ".####.", "..##..", "..##..", "..##..", "..##..", "..##..", ".####." }) },
            { 'Z', new Glyph(0, new[] { "######", "#...##", "....##", "...##.", "..##..", ".##...", "##....", "##....", "##...#", "######" }) },
            { '!', new Glyph(2, new[] { "##", "##", "##", "##", "##", "##", "..", "##" }) },
            { '?', new Glyph(2, new[] { ".###.", "##.##", "...##", "..##.", ".##..", ".##..", ".....", ".##.." }) },
            { '.', new Glyph(8, new[] { "##", "##" }) },
            { ',', new Glyph(8, new[] { "##", "##", ".#", "#." }) },
            { ':', new Glyph(4, new[] { "##", "##", "..", "..", "##", "##" }) },
            { '-', new Glyph(6, new[] { "####" }) },
            { '\'', new Glyph(0, new[] { "##", "##", ".#" }) },
            { '/', new Glyph(1, new[] { "....##", "...##.", "...##.", "..##..", "..##..", ".##...", ".##...", "##...." }) },
        };

        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static bool CanRender(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            foreach (char c in text) if (c != ' ' && !Glyphs.ContainsKey(c)) return false;
            return true;
        }

        /// <summary>"ROOM CLEAR!" -> "Room Clear!": blackletter capitals only open a word.</summary>
        public static string TitleCase(string s)
        {
            var sb = new StringBuilder(s.Length);
            bool start = true;
            foreach (char c in s)
            {
                if (char.IsLetter(c)) { sb.Append(start ? char.ToUpperInvariant(c) : char.ToLowerInvariant(c)); start = false; }
                else { sb.Append(c); start = c == ' ' || c == '-' || c == '/'; }
            }
            return sb.ToString();
        }

        /// <summary>The rendered size in UI pixels (before scale).</summary>
        public static Vector2Int Measure(string text)
        {
            int w = 0;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                w += c == ' ' ? 3 : Glyphs.TryGetValue(c, out Glyph g) ? g.width : 0;
                if (i < text.Length - 1) w += 1;
            }
            return new Vector2Int(w + Pad * 2, GlyphHeight + Pad * 2 + ShadowPad);
        }

        public static Sprite Render(string text, int scale = 1)
        {
            scale = Mathf.Max(1, scale);
            string key = scale + "|" + text;
            if (cache.TryGetValue(key, out Sprite cached) && cached != null) return cached;

            Vector2Int size = Measure(text);
            int w = size.x, h = size.y;
            var ink = new bool[w, h];
            var shade = new float[w, h];
            int x = Pad;
            foreach (char c in text)
            {
                if (c == ' ') { x += 4; continue; }
                if (!Glyphs.TryGetValue(c, out Glyph g)) continue;
                for (int r = 0; r < g.rows.Length; r++)
                {
                    string row = g.rows[r];
                    int y = Pad + g.top + r;
                    for (int k = 0; k < row.Length; k++)
                    {
                        if (row[k] != '#') continue;
                        ink[x + k, y] = true;
                        shade[x + k, y] = Mathf.Lerp(1f, 0.6f, (g.top + r) / (float)(GlyphHeight - 1));
                    }
                }
                x += g.width + 1;
            }

            // y runs top-down above; textures run bottom-up.
            var px = new Color32[w * scale * h * scale];
            for (int yy = 0; yy < h; yy++)
            for (int xx = 0; xx < w; xx++)
            {
                Color32 c;
                if (ink[xx, yy])
                {
                    byte v = (byte)(shade[xx, yy] * 255f);
                    c = new Color32(v, v, v, 255);
                }
                else if (Near(ink, xx, yy, w, h)) c = new Color32(0, 0, 0, 255);
                else if (yy > 0 && Near(ink, xx, yy - 1, w, h)) c = new Color32(0, 0, 0, 120); // drop shadow: the outline 1 px lower
                else c = new Color32(0, 0, 0, 0);
                for (int sy = 0; sy < scale; sy++)
                for (int sx = 0; sx < scale; sx++)
                {
                    int tx = xx * scale + sx, ty = (h - 1 - yy) * scale + sy;
                    px[ty * w * scale + tx] = c;
                }
            }

            var tex = new Texture2D(w * scale, h * scale, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                name = "blackletter_" + text,
            };
            tex.SetPixels32(px);
            tex.Apply();
            Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 1f);
            s.name = tex.name;
            cache[key] = s;
            return s;
        }

        private static bool Near(bool[,] ink, int x, int y, int w, int h)
        {
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx >= 0 && ny >= 0 && nx < w && ny < h && ink[nx, ny]) return true;
            }
            return false;
        }

        /// <summary>A blackletter title image placed like UIFactory.Text (x is left / centre / right by alignment, y is the top).</summary>
        public static Image Create(Transform parent, string name, float x, float y, string text, int scale,
            HorizontalAlignmentOptions align, PaletteRole role)
        {
            float px = align == HorizontalAlignmentOptions.Left ? 0f : align == HorizontalAlignmentOptions.Right ? 1f : 0.5f;
            Vector2Int size = Measure(text);
            RectTransform rt = UIFactory.Rect(parent, name, x, y, size.x * scale, size.y * scale, new Vector2(px, 1f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Render(text, scale);
            img.raycastTarget = false;
            UIFactory.Tint(img.gameObject, role, false);
            return img;
        }
    }
}
