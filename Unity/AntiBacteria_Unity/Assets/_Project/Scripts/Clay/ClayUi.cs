using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace AntiBacteria.Clay
{
    /// <summary>
    /// The clay look of the screens. Layout and menu code stay as they are; this swaps what they are drawn with:
    ///  - the pixel font becomes its soft, moulded twin (the same letter shapes with rounded corners, a bevel and a
    ///    shadow, built from the same font files by AntiBacteria > Clay > Rebuild Library);
    ///  - the HUD's pixel hearts become clay hearts hanging in front of the clay camera.
    /// </summary>
    public class ClayUi : MonoBehaviour
    {
        private ClayLibrary lib;
        private float clock;
        private readonly List<AntiBacteria.UI.Menu.UISkin> patched = new List<AntiBacteria.UI.Menu.UISkin>();

        private class Heart { public Image img; public Transform t; public MeshRenderer mr; public bool full; public float punch; }
        private readonly List<Heart> hearts = new List<Heart>();
        private Mesh heartMesh;
        private Camera heartCam;
        private MaterialPropertyBlock block;
        private static readonly int TintId = Shader.PropertyToID("_Tint");

        private void Awake()
        {
            lib = ClayLibrary.Load();
            block = new MaterialPropertyBlock();
            AntiBacteria.Rendering.PaletteManager.Changed += OnPalette;
            Refresh();
        }

        private void OnPalette(AntiBacteria.Rendering.Palette p) => ClayBeads.PaletteChanged();

        private void OnDestroy()
        {
            // the skin asset was changed in memory only for this session: put the pixel font back
            foreach (AntiBacteria.UI.Menu.UISkin s in patched) if (s != null && lib != null && lib.uiFontSource != null) s.font = lib.uiFontSource;
            patched.Clear();
            AntiBacteria.Rendering.PaletteManager.Changed -= OnPalette;
        }

        private void Update()
        {
            clock -= Time.unscaledDeltaTime;
            if (clock > 0f) return;
            clock = 0.2f;
            Refresh();
        }

        private void Refresh()
        {
            Images();
            if (lib == null || lib.uiFont == null || lib.uiFontSource == null) return;
            foreach (AntiBacteria.UI.Menu.UISkin s in Resources.FindObjectsOfTypeAll<AntiBacteria.UI.Menu.UISkin>())
                if (s.font == lib.uiFontSource) { s.font = lib.uiFont; patched.Add(s); }          // text made from now on
            foreach (TextMeshProUGUI t in FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.font == lib.uiFontSource) t.font = lib.uiFont;                              // text already in the scene
            Logo();
        }

        private Sprite logoSprite;

        /// <summary>The main menu's pixel title makes way for the clay title.</summary>
        private void Logo()
        {
            if (lib.logo == null) return;
            GameObject a = GameObject.Find("LogoAnti"), b = GameObject.Find("LogoBacteria");
            if (a == null || b == null) return;
            var ia = a.GetComponent<Image>(); var ib = b.GetComponent<Image>();
            if (ia == null || ib == null) return;
            ia.canvasRenderer.SetAlpha(0f); ib.canvasRenderer.SetAlpha(0f);
            Transform parent = a.transform.parent;
            if (parent.Find("ClayLogo") != null) return;
            if (logoSprite == null) logoSprite = Sprite.Create(lib.logo, new Rect(0f, 0f, lib.logo.width, lib.logo.height), new Vector2(0.5f, 0.5f), 100f);
            ia.rectTransform.GetWorldCorners(corners);
            Vector3 lo = corners[0], hi = corners[2];
            ib.rectTransform.GetWorldCorners(corners);
            lo = Vector3.Min(lo, corners[0]); hi = Vector3.Max(hi, corners[2]);
            var go = new GameObject("ClayLogo", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.SetSiblingIndex(a.transform.GetSiblingIndex());
            var img = go.AddComponent<Image>();
            img.sprite = logoSprite; img.raycastTarget = false; img.preserveAspect = true;
            float scale = parent.lossyScale.x > 0f ? parent.lossyScale.x : 1f;
            float w = (hi.x - lo.x) / scale * 1.45f;
            rt.sizeDelta = new Vector2(w, w * lib.logo.height / lib.logo.width);
            rt.position = (lo + hi) * 0.5f;
        }

        // ------------------------------------------------------------------ panels and icons

        private readonly HashSet<int> seenImages = new HashSet<int>();
        private Sprite slab;

        /// <summary>
        /// Flat pixel panels (boxes, pills, bars: an Image filled with one pixel) become rounded clay slabs, and
        /// pixel icons (palette sprites, the cursor) become clay bead icons. Layout, sizes and tints stay.
        /// </summary>
        private void Images()
        {
            foreach (Image img in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                int id = img.GetInstanceID();
                if (seenImages.Contains(id)) continue;
                Sprite s = img.sprite;
                if (s != null && s.name.StartsWith("hud_heart")) { seenImages.Add(id); continue; }       // drawn as 3D clay hearts
                if (img.gameObject.name == "ClayLogo") { seenImages.Add(id); continue; }
                bool fill = s == null || (s.rect.width <= 1.01f && s.rect.height <= 1.01f);
                if (fill)
                {
                    Rect r = img.rectTransform.rect;
                    if (r.width <= 0f || r.height <= 0f) continue;                                       // not laid out yet: look again later
                    seenImages.Add(id);
                    if (img.type != Image.Type.Simple || (r.width >= 300f && r.height >= 160f)) continue;  // meters keep their fill; screen-wide fades stay square
                    if (slab == null) slab = MakeSlab();
                    img.sprite = slab;
                    img.type = Image.Type.Sliced;
                    continue;
                }
                bool palette = img.material != null && img.material.shader != null && img.material.shader.name.StartsWith("AntiBacteria/Palette");
                bool cursor = img.GetComponentInParent<AntiBacteria.UI.Menu.PixelCursor>() != null;
                bool pixelArt = s.texture != null && s.texture.filterMode == FilterMode.Point;        // white shapes tinted by the palette: arrows, dots, titles
                seenImages.Add(id);
                if (palette || cursor || pixelArt) ClayUiIcon.Attach(img, palette);
            }
        }

        /// <summary>A white rounded slab with a soft pressed edge, nine-sliced; the Image's own colour tints it.</summary>
        private static Sprite MakeSlab()
        {
            const int n = 48; const float rad = 15f;
            var px = new Color32[n * n];
            Vector2 light = new Vector2(-0.6f, 0.8f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f);
                    var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - new Vector2(n * 0.5f - rad, n * 0.5f - rad);
                    float outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - rad;
                    float d = -outside;                                                                  // distance inside the edge
                    float a = Mathf.Clamp01(d + 0.5f);
                    float rim = 1f - Mathf.SmoothStep(0f, 8f, d);
                    var inner = new Vector2(Mathf.Clamp(p.x, -(n * 0.5f - rad), n * 0.5f - rad), Mathf.Clamp(p.y, -(n * 0.5f - rad), n * 0.5f - rad));
                    Vector2 nrm = (p - inner).sqrMagnitude > 0.001f ? (p - inner).normalized : Vector2.zero;
                    float lum = 0.9f + rim * (0.16f * Mathf.Max(0f, Vector2.Dot(nrm, light)) - 0.2f * Mathf.Max(0f, -Vector2.Dot(nrm, light)) - 0.04f);
                    byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(lum * 255f), 0, 255);
                    px[y * n + x] = new Color32(v, v, v, (byte)Mathf.RoundToInt(a * 255f));
                }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Clay slab" };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 640f, 0, SpriteMeshType.FullRect, new Vector4(20f, 20f, 20f, 20f));
            sp.name = "clay_slab";
            return sp;
        }

        // ------------------------------------------------------------------ hearts

        private void LateUpdate()
        {
            ClaySkin skin = ClaySkin.Instance;
            Camera cam = skin != null && skin.ViewActive && !skin.MenuMode ? skin.Cam : null;
            if (cam != heartCam)
            {
                foreach (Heart h in hearts) { if (h.t != null) Destroy(h.t.gameObject); if (h.img != null) h.img.canvasRenderer.SetAlpha(1f); }
                hearts.Clear();
                heartCam = cam;
                if (cam != null) FindHearts();
            }
            if (cam == null || lib == null || lib.glow == null) return;
            if (clock >= 0.19f) FindHearts();                                                    // new hearts appear with perks
            if (backing == null || backing.Length == 0 || backing[0] == null)                    // every room loads a new HUD
            {
                GameObject b = GameObject.Find("HeartsBacking");
                backing = b != null ? b.GetComponentsInChildren<Graphic>(true) : null;
            }
            if (backing != null) foreach (Graphic g in backing) if (g != null) g.canvasRenderer.SetAlpha(0f);   // the dark pill would cover the clay hearts

            float halfH = cam.orthographicSize, dt = Time.unscaledDeltaTime;
            for (int i = hearts.Count - 1; i >= 0; i--)
            {
                Heart h = hearts[i];
                if (h.img == null) { if (h.t != null) Destroy(h.t.gameObject); hearts.RemoveAt(i); continue; }
                h.img.canvasRenderer.SetAlpha(0f);                                               // the pixel heart stays for the layout, unseen
                bool show = h.img.enabled && h.img.gameObject.activeInHierarchy && h.img.sprite != null;
                if (h.t.gameObject.activeSelf != show) h.t.gameObject.SetActive(show);
                if (!show) continue;
                bool full = !h.img.sprite.name.Contains("empty");
                if (full != h.full) { h.full = full; h.punch = 1f; }
                h.punch = Mathf.MoveTowards(h.punch, 0f, dt * 4f);

                RectTransform rt = h.img.rectTransform;
                Vector3[] c = corners; rt.GetWorldCorners(c);                                    // overlay canvas: world = screen pixels
                Vector2 mid = (c[0] + c[2]) * 0.5f;
                float px = Mathf.Abs(c[2].y - c[0].y);
                float size = px / Screen.height * 2f * halfH;
                h.t.localPosition = new Vector3((mid.x / Screen.width - 0.5f) * 2f * halfH * cam.aspect, (mid.y / Screen.height - 0.5f) * 2f * halfH, 4f);
                float s = size * 0.78f * (full ? 1f : 0.82f) * (1f + 0.6f * h.punch);
                h.t.localScale = new Vector3(s, s * (full ? 1f : 0.9f), s);
                h.t.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 2.2f + i) * (full ? 14f : 0f), 0f);
                block.SetColor(TintId, full ? new Color(0.95f, 0.1f, 0.14f) : new Color(0.07f, 0.06f, 0.11f));
                h.mr.SetPropertyBlock(block);
            }
        }

        private static readonly Vector3[] corners = new Vector3[4];
        private Graphic[] backing;

        private void FindHearts()
        {
            if (heartCam == null) return;
            if (heartMesh == null) heartMesh = ClayFx.MakeHeart();
            foreach (Image img in FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (img.sprite == null || !img.sprite.name.StartsWith("hud_heart")) continue;
                bool known = false;
                foreach (Heart h in hearts) if (h.img == img) { known = true; break; }
                if (known) continue;
                var go = new GameObject("Clay heart");
                go.transform.SetParent(heartCam.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = heartMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = lib.glow; mr.shadowCastingMode = ShadowCastingMode.Off;
                hearts.Add(new Heart { img = img, t = go.transform, mr = mr, full = !img.sprite.name.Contains("empty") });
            }
        }
    }

    /// <summary>
    /// A pixel icon on a UI Image shown as clay beads. Follows sprite swaps made by the menu and HUD code
    /// (animations, digits, state icons); the original sprite stays the source of truth.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class ClayUiIcon : MonoBehaviour
    {
        private Image img;
        private Material original;
        private bool palette;
        private Sprite source, shown;
        private int version = -1;

        public static void Attach(Image img, bool palette)
        {
            if (img == null || img.GetComponent<ClayUiIcon>() != null) return;
            var c = img.gameObject.AddComponent<ClayUiIcon>();
            c.img = img; c.palette = palette; c.original = img.material;
            c.Sync();
        }

        private void LateUpdate() => Sync();

        private void Sync()
        {
            if (img == null) return;
            Sprite s = img.sprite;
            if (s == shown && shown != null && version == ClayBeads.Version) return;
            if (s != shown) source = s;                                              // the game put a new sprite in
            if (source == null) { shown = null; return; }
            float w = source.rect.width, h = source.rect.height;
            if (w > 320f || h > 64f || (w <= 1.01f && h <= 1.01f)) { shown = null; return; }         // big pictures and plain fills stay as they are
            shown = ClayBeads.For(source, palette);
            version = ClayBeads.Version;
            img.sprite = shown;
            if (palette) img.material = null;                                        // the beads already carry the palette's colours
        }
    }
}
