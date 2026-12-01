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

        // ------------------------------------------------------------------ the menu over the house

        private const string StyleKey = "AB_ClayMenuStyle";
        private static int menuStyle = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { menuStyle = -1; }

        /// <summary>
        /// How menu rows are drawn over the house (the main menu scene), where plain letters get lost in the picture:
        /// 3 outlined letters on a soft dark band (the default: Giorgi's pick, 1 Dec 2026); 1 a clay plate behind every row,
        /// gold under the selected one; 2 one board behind the list; 0 as in the pixel game (a pill on the selected row only).
        /// In every style the screens after the first dim the room behind them.
        /// AntiBacteria > Clay > Menu Style switches it, also while playing.
        /// </summary>
        public static int MenuStyle
        {
            get { if (menuStyle < 0) menuStyle = PlayerPrefs.GetInt(StyleKey, 3); return menuStyle; }
            set { menuStyle = Mathf.Clamp(value, 0, 3); PlayerPrefs.SetInt(StyleKey, menuStyle); PlayerPrefs.Save(); }
        }

        private class Row
        {
            public AntiBacteria.UI.Menu.MenuButton button; public Image plate; public TextMeshProUGUI label; public Graphic[] highlight;
            public float pop; public bool outlined;
        }
        private readonly Dictionary<int, Row> menuRows = new Dictionary<int, Row>();
        private readonly List<AntiBacteria.UI.Menu.MenuButton> rowsNow = new List<AntiBacteria.UI.Menu.MenuButton>();
        private Image scrim, board, boardRim, band;
        private Transform menuRoot;
        private int styleShown = -1;
        private Sprite bandSprite;

        private static readonly Color PlateOff = new Color(0.1f, 0.125f, 0.3f, 0.93f), PlateDim = new Color(0.1f, 0.125f, 0.3f, 0.5f), PlateOn = new Color(1f, 0.74f, 0.27f, 1f);
        private static readonly Color InkOff = new Color(0.95f, 0.92f, 0.84f, 1f), InkDim = new Color(0.6f, 0.6f, 0.66f, 0.7f), InkOn = new Color(0.13f, 0.07f, 0.1f, 1f);

        private Image MenuImage(Transform parent, string name, Sprite sprite, Color colour, float rounder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.SetAsFirstSibling();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            var img = go.AddComponent<Image>();
            img.sprite = sprite; img.color = colour; img.raycastTarget = false;
            if (rounder > 0f) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = rounder; }
            seenImages.Add(img.GetInstanceID());
            return img;
        }

        private void ClearMenuLook()
        {
            foreach (Row r in menuRows.Values)
            {
                if (r.plate != null) Destroy(r.plate.gameObject);
                if (r.highlight != null) foreach (Graphic g in r.highlight) if (g != null) g.canvasRenderer.SetAlpha(1f);
                if (r.outlined && r.label != null) r.label.outlineWidth = 0f;
            }
            menuRows.Clear();
            if (board != null) Destroy(board.gameObject);
            if (boardRim != null) Destroy(boardRim.gameObject);
            if (band != null) Destroy(band.gameObject);
            board = boardRim = band = null;
            foreach (AntiBacteria.UI.Menu.MenuScreen ms in FindObjectsByType<AntiBacteria.UI.Menu.MenuScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None)) ms.RefreshAll();
        }

        private void MenuLook()
        {
            ClaySkin skin = ClaySkin.Instance;
            if (skin == null || !skin.MenuMode) return;
            var screen = FindFirstObjectByType<AntiBacteria.UI.Menu.MenuScreen>();          // only the screen on show is active
            Canvas canvas = screen != null ? screen.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return;
            Transform root = canvas.rootCanvas.transform;
            if (root != menuRoot) { menuRows.Clear(); board = boardRim = band = scrim = null; menuRoot = root; styleShown = -1; }
            int style = MenuStyle;
            if (style != styleShown) { ClearMenuLook(); styleShown = style; }
            if (slab == null) slab = MakeSlab();
            bool first = screen.gameObject.name == "Main";
            float dt = Time.unscaledDeltaTime;

            // every screen after the first dims the room, so its text reads
            if (scrim == null)
            {
                scrim = MenuImage(root, "Clay scrim", null, new Color(0.01f, 0.014f, 0.045f, 0f), 0f);
                scrim.rectTransform.anchorMin = Vector2.zero; scrim.rectTransform.anchorMax = Vector2.one;
                scrim.rectTransform.offsetMin = scrim.rectTransform.offsetMax = Vector2.zero;
            }
            Color sc = scrim.color; sc.a = Mathf.MoveTowards(sc.a, first ? 0f : 0.64f, dt * 3f); scrim.color = sc;

            rowsNow.Clear(); float widest = 0f;
            foreach (AntiBacteria.UI.Menu.MenuItem item in screen.Items)
                if (item is AntiBacteria.UI.Menu.MenuButton b && b.gameObject.activeInHierarchy && b.Hit != null) { rowsNow.Add(b); widest = Mathf.Max(widest, b.Hit.sizeDelta.x); }

            foreach (AntiBacteria.UI.Menu.MenuButton b in rowsNow)
            {
                if (!menuRows.TryGetValue(b.GetInstanceID(), out Row r))
                {
                    Transform h = b.transform.Find("Highlight"), l = b.transform.Find("Label");
                    r = new Row { button = b, label = l != null ? l.GetComponent<TextMeshProUGUI>() : null, highlight = h != null ? h.GetComponentsInChildren<Graphic>(true) : new Graphic[0] };
                    menuRows[b.GetInstanceID()] = r;
                }
                bool on = b.Selected && b.Interactable;
                r.pop = Mathf.MoveTowards(r.pop, on ? 1f : 0f, dt * 9f);
                if (style == 1)
                {
                    if (r.plate == null)
                    {
                        r.plate = MenuImage(b.transform, "Clay plate", slab, PlateOff, 0.16f);
                        r.plate.rectTransform.anchorMin = r.plate.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                        r.plate.rectTransform.anchoredPosition = new Vector2(0f, -7.5f);
                    }
                    r.plate.rectTransform.sizeDelta = new Vector2(Mathf.Max(84f, widest + 6f), 13.5f);
                    r.plate.rectTransform.localScale = Vector3.one * (1f + 0.06f * r.pop);
                    r.plate.color = Color.Lerp(b.Interactable ? PlateOff : PlateDim, PlateOn, r.pop);
                    if (r.label != null) r.label.color = Color.Lerp(b.Interactable ? InkOff : InkDim, InkOn, r.pop);
                    foreach (Graphic g in r.highlight) if (g != null) g.canvasRenderer.SetAlpha(0f);      // the plate itself turns gold
                }
                else if (style == 3 && r.label != null && !r.outlined)
                {
                    r.outlined = true;
                    r.label.outlineColor = new Color32(6, 8, 24, 255);
                    r.label.outlineWidth = 0.3f;
                }
            }

            bool wantBoard = style == 2 && first && rowsNow.Count > 1;
            if (wantBoard)
            {
                Vector3 lo = new Vector3(float.MaxValue, float.MaxValue), hi = new Vector3(float.MinValue, float.MinValue);
                foreach (AntiBacteria.UI.Menu.MenuButton b in rowsNow)
                {
                    b.Hit.GetWorldCorners(corners);
                    for (int k = 0; k < 4; k++) { Vector3 p = screen.transform.InverseTransformPoint(corners[k]); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                }
                if (board == null)
                {
                    board = MenuImage(screen.transform, "Clay board", slab, new Color(0.04f, 0.055f, 0.14f, 0.95f), 0.14f);
                    boardRim = MenuImage(screen.transform, "Clay board rim", slab, new Color(0.3f, 0.4f, 0.75f, 0.95f), 0.14f);
                }
                Vector2 mid = (lo + hi) * 0.5f, size = new Vector2(Mathf.Max(100f, widest + 26f), hi.y - lo.y + 14f);
                board.rectTransform.anchoredPosition = boardRim.rectTransform.anchoredPosition = mid;
                board.rectTransform.sizeDelta = size; boardRim.rectTransform.sizeDelta = size + new Vector2(2.5f, 2.5f);
            }
            if (board != null && board.gameObject.activeSelf != wantBoard) { board.gameObject.SetActive(wantBoard); boardRim.gameObject.SetActive(wantBoard); }

            bool wantBand = style == 3;
            if (wantBand && band == null)
            {
                if (bandSprite == null)
                {
                    const int n = 64; var px = new Color32[n];
                    for (int x = 0; x < n; x++) { float e = 1f - Mathf.Abs(x + 0.5f - n * 0.5f) / (n * 0.5f); px[x] = new Color32(255, 255, 255, (byte)(255f * Mathf.SmoothStep(0f, 1f, e * 1.6f))); }
                    var tex = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Clay menu band" };
                    tex.SetPixels32(px); tex.Apply(false, true);
                    bandSprite = Sprite.Create(tex, new Rect(0f, 0f, n, 1f), new Vector2(0.5f, 0.5f), 16f);
                }
                band = MenuImage(root, "Clay band", bandSprite, new Color(0.01f, 0.014f, 0.045f, 0f), 0f);
                band.rectTransform.anchorMin = new Vector2(0.5f, 0f); band.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                band.rectTransform.sizeDelta = new Vector2(190f, 0f);
                scrim.transform.SetAsFirstSibling();
            }
            if (band != null) { Color bc = band.color; bc.a = Mathf.MoveTowards(bc.a, wantBand && first ? 0.72f : 0f, dt * 3f); band.color = bc; }
        }

        // ------------------------------------------------------------------ hearts

        private void LateUpdate()
        {
            MenuLook();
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
