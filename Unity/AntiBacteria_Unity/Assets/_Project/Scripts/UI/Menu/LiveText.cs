using System;
using AntiBacteria.Rendering;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AntiBacteria.UI.Menu
{
    /// <summary>
    /// A non-selectable label whose text comes from a function (localised titles, level names).
    /// Titles drawn at 2x drop to 1x when a translation would not fit maxWidth.
    /// </summary>
    public class LiveText : MonoBehaviour, IRefreshable
    {
        private TextMeshProUGUI text;
        private Func<string> source;
        private int baseSize;
        private float maxWidth;
        private int scale = 1;
        private Image blackletter; // titles: drawn in the pixel blackletter when the text allows it

        /// <summary>Labels with these names are screen titles and get the blackletter.</summary>
        private static bool IsTitle(string name) => name == "Title" || name == "RoomClear" || name == "WorldName";

        public TextMeshProUGUI Text => text;

        public static LiveText Create(UISkin skin, Transform parent, string name, float x, float y, Func<string> source,
            HorizontalAlignmentOptions align = HorizontalAlignmentOptions.Center, int scale = 1,
            PaletteRole role = PaletteRole.Foreground, bool dim = false, float maxWidth = 0f)
        {
            TextMeshProUGUI t = UIFactory.Text(skin, parent, name, x, y, align, scale, role, dim);
            var lt = t.gameObject.AddComponent<LiveText>();
            lt.text = t;
            lt.source = source;
            lt.baseSize = skin.fontSize * scale;
            lt.maxWidth = maxWidth;
            lt.scale = scale;
            if (IsTitle(name))
            {
                RectTransform trt = t.rectTransform;
                var go = new GameObject(name + "Blackletter", typeof(RectTransform));
                go.layer = t.gameObject.layer;
                var rt = (RectTransform)go.transform;
                rt.SetParent(trt, false); // a child, so it hides and moves with the label
                rt.anchorMin = rt.anchorMax = rt.pivot = trt.pivot;
                rt.anchoredPosition = new Vector2(0f, 1f); // the outline sits 1 px above the letters
                lt.blackletter = go.AddComponent<Image>();
                lt.blackletter.raycastTarget = false;
            }
            lt.Refresh();
            return lt;
        }

        public void Refresh()
        {
            if (text == null) return;
            string s = source != null ? source() : "";
            text.fontSize = baseSize;
            text.text = s;
            // Shrink by whole steps of 16 px so the font stays pixel-exact.
            float step = baseSize / Mathf.Max(1, scale);
            while (maxWidth > 0f && text.fontSize > step && UIFactory.Width(text, s) > maxWidth) text.fontSize -= step;

            if (blackletter == null) return;
            string b = Blackletter.TitleCase(s);
            int sc = 1; // titles share one display size (1 glyph pixel = 2 world pixels)
            bool use = Blackletter.CanRender(b) && (maxWidth <= 0f || Blackletter.Measure(b).x * sc <= maxWidth);
            blackletter.enabled = use;
            text.enabled = !use;
            if (!use) return;
            blackletter.sprite = Blackletter.Render(b, sc);
            Vector2Int size = Blackletter.Measure(b);
            blackletter.rectTransform.sizeDelta = new Vector2(size.x * sc, size.y * sc);
            blackletter.color = text.color;
        }

        private void LateUpdate()
        {
            // follow the label's palette colour (selection, palette changes) and visibility
            if (blackletter == null) return;
            blackletter.color = text.color;
        }
    }
}
