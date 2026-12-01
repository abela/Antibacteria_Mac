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
            Refresh();
        }

        private void OnDestroy()
        {
            // the skin asset was changed in memory only for this session: put the pixel font back
            foreach (AntiBacteria.UI.Menu.UISkin s in patched) if (s != null && lib != null && lib.uiFontSource != null) s.font = lib.uiFontSource;
            patched.Clear();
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
}
