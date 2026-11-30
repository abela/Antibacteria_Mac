using AntiBacteria.Rendering;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AntiBacteria.UI.Menu
{
    /// <summary>
    /// Creates menu elements in game pixels: x, y are measured from the TOP-LEFT of the 320x180 screen,
    /// sizes are in pixels. Colours always come from the palette (PaletteGraphic).
    /// </summary>
    public static class UIFactory
    {
        public const float ScreenW = 320f;
        public const float ScreenH = 180f;

        /// <summary>One world pixel in layout units (menus run at 2 world pixels per unit): hairlines, outlines.</summary>
        public const float Hair = 0.5f;

        public static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h, Vector2 pivot)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = pivot;
            // Floor(v + 0.5) rather than Mathf.Round: Round sends .5 to the nearest EVEN number, which spaces rows unevenly.
            rt.anchoredPosition = new Vector2(Snap(x), -Snap(y));
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>To the half unit (one world pixel). Floor(v + 0.5) rather than Round: Round sends .5 to even.</summary>
        public static float Snap(float v) => Mathf.Floor(v * 2f + 0.5f) / 2f;

        public static RectTransform Stretch(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Text whose x is its left edge, centre or right edge depending on alignment; y is the top of the line.</summary>
        public static TextMeshProUGUI Text(UISkin skin, Transform parent, string name, float x, float y,
            HorizontalAlignmentOptions align, int scale = 1, PaletteRole role = PaletteRole.Foreground, bool dim = false)
        {
            float px = align == HorizontalAlignmentOptions.Left ? 0f : align == HorizontalAlignmentOptions.Right ? 1f : 0.5f;
            RectTransform rt = Rect(parent, name, x, y, 300f, skin.rowHeight * scale, new Vector2(px, 1f));
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = skin.font;
            t.fontSize = skin.fontSize * scale;
            t.horizontalAlignment = align;
            t.verticalAlignment = VerticalAlignmentOptions.Middle; // the half-size font sits in the middle of its row
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.richText = false;
            t.raycastTarget = false;
            t.extraPadding = false;
            Tint(t.gameObject, role, dim);
            return t;
        }

        public static Image Image(Transform parent, string name, Sprite sprite, float x, float y, float w, float h,
            PaletteRole role = PaletteRole.Foreground, bool dim = false, Vector2? pivot = null)
        {
            RectTransform rt = Rect(parent, name, x, y, w, h, pivot ?? new Vector2(0f, 1f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            Tint(img.gameObject, role, dim);
            return img;
        }

        /// <summary>A palette-indexed sprite (enemy, heart...) at world pixel size (half a layout unit per pixel), centred on x, y.</summary>
        public static Image Sprite(UISkin skin, Transform parent, string name, Sprite sprite, float x, float y)
        {
            RectTransform rt = Rect(parent, name, x, y, sprite.rect.width * Hair, sprite.rect.height * Hair, new Vector2(0.5f, 0.5f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.material = skin.paletteMaterial;
            img.raycastTarget = false;
            AntiBacteria.Redesign.UISpriteLook.Attach(img); // the lit creature / shaded version when there is one
            return img;
        }

        public static PaletteGraphic Tint(GameObject go, PaletteRole role, bool dim)
        {
            var pg = go.GetComponent<PaletteGraphic>() ?? go.AddComponent<PaletteGraphic>();
            pg.Set(role, dim);
            return pg;
        }

        /// <summary>1 px rectangle outline, inclusive pixel coordinates.</summary>
        public static void Frame(UISkin skin, Transform parent, float x0, float y0, float x1, float y1, PaletteRole role, bool dim)
        {
            float w = x1 - x0 + 1f, h = y1 - y0 + 1f;
            Image(parent, "FrameTop", skin.pixel, x0, y0, w, Hair, role, dim);
            Image(parent, "FrameBottom", skin.pixel, x0, y1 + 1f - Hair, w, Hair, role, dim);
            Image(parent, "FrameLeft", skin.pixel, x0, y0, Hair, h, role, dim);
            Image(parent, "FrameRight", skin.pixel, x1 + 1f - Hair, y0, Hair, h, role, dim);
        }

        /// <summary>A panel (inclusive pixel coordinates): panel fill with a 1 px edge and clipped corners.</summary>
        public static RectTransform Panel(UISkin skin, Transform parent, float x0, float y0, float x1, float y1)
        {
            RectTransform p = Pill(skin, parent, "Panel", x0, y0, x1 - x0 + 1f, y1 - y0 + 1f);
            // screen panels (pause, level up, game over) let the dimmed arena show through, like the references
            Transform f = p.Find("Fill");
            if (f != null && f.GetComponent<PaletteGraphic>() is PaletteGraphic g) g.Alpha = 0.82f;
            return p;
        }

        /// <summary>
        /// A box with a 1 px edge whose corner pixels are left out (reads as rounded at pixel scale). Its pieces
        /// stretch with the box, so it can be resized later through the returned RectTransform (x, y = top-left).
        /// </summary>
        public static RectTransform Pill(UISkin skin, Transform parent, string name, float x, float y, float w, float h,
            PaletteRole fill = PaletteRole.Panel, PaletteRole edge = PaletteRole.PanelEdge, bool edgeDim = false)
            => Pill(skin.pixel, parent, name, x, y, w, h, fill, edge, edgeDim);

        public static RectTransform Pill(Sprite pixel, Transform parent, string name, float x, float y, float w, float h,
            PaletteRole fill = PaletteRole.Panel, PaletteRole edge = PaletteRole.PanelEdge, bool edgeDim = false)
        {
            RectTransform rt = Rect(parent, name, x, y, w, h, new Vector2(0f, 1f));
            float e = Hair;
            Piece(pixel, rt, "Fill", new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(e, e), new Vector2(-e, -e), fill, false);
            Piece(pixel, rt, "EdgeTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(e, -e), new Vector2(-e, 0f), edge, edgeDim);
            Piece(pixel, rt, "EdgeBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(e, 0f), new Vector2(-e, e), edge, edgeDim);
            Piece(pixel, rt, "EdgeLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, e), new Vector2(e, -e), edge, edgeDim);
            Piece(pixel, rt, "EdgeRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-e, e), new Vector2(0f, -e), edge, edgeDim);
            return rt;
        }

        /// <summary>Recolour a Pill's edge (selection, rarity).</summary>
        public static void SetPillEdge(RectTransform pill, PaletteRole role, bool dim)
        {
            foreach (Transform t in pill)
                if (t.name.StartsWith("Edge") && t.GetComponent<PaletteGraphic>() is PaletteGraphic g) g.Set(role, dim);
        }

        /// <summary>Recolour a Pill's fill.</summary>
        public static void SetPillFill(RectTransform pill, PaletteRole role, bool dim)
        {
            Transform f = pill.Find("Fill");
            if (f != null && f.GetComponent<PaletteGraphic>() is PaletteGraphic g) g.Set(role, dim);
        }

        private static void Piece(Sprite pixel, RectTransform parent, string name, Vector2 aMin, Vector2 aMax,
            Vector2 offMin, Vector2 offMax, PaletteRole role, bool dim)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
            var img = go.AddComponent<Image>();
            img.sprite = pixel;
            img.raycastTarget = false;
            Tint(go, role, dim);
        }

        /// <summary>A pill sized to sit behind an existing element (pad = pixels around it), drawn under it.</summary>
        public static RectTransform PillBehind(Sprite pixel, RectTransform target, float padX, float padY, string name = "Backing")
        {
            Transform parent = target.parent;
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]), max = parent.InverseTransformPoint(corners[2]);
            var rp = (RectTransform)parent;
            // into "from the parent's top-left" pixels, as Rect() expects
            Vector2 tl = new Vector2(min.x - rp.rect.xMin, rp.rect.yMax - max.y);
            RectTransform pill = Pill(pixel, parent, name, Mathf.Round(tl.x - padX), Mathf.Round(tl.y - padY),
                Mathf.Round(max.x - min.x + 2f * padX), Mathf.Round(max.y - min.y + 2f * padY));
            pill.SetSiblingIndex(target.GetSiblingIndex());
            return pill;
        }

        public static float Width(TextMeshProUGUI t, string s) => Mathf.Ceil(t.GetPreferredValues(s).x);
    }
}
