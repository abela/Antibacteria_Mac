using System.Collections.Generic;
using System.Reflection;
using AntiBacteria.Gameplay.Enemies;
using AntiBacteria.Gameplay.Player;
using AntiBacteria.Rendering;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AntiBacteria.Redesign
{
    /// <summary>
    /// The lit look of the game ("Moonlight" by default). Starts before the first scene and lives for the whole
    /// session. Gameplay code still draws with the flat palette sprites; this restyles them from the outside:
    ///  - palette sprites get a shaded stand-in (SpriteMirror) or a walking creature (CreatureVisual);
    ///  - 2D lights (ambient + a lamp on the player) and a pool of lamp light on the floor, coloured by the palette;
    ///  - post-processing (bloom, vignette, film grain, colour) and a scanline overlay.
    /// Art: Resources/RedesignArt (AntiBacteria > Redesign > Rebuild Art Asset).
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class RedesignSkin : MonoBehaviour
    {
        public static RedesignSkin Instance { get; private set; }

        private const string PaletteShaderName = "AntiBacteria/Palette Sprite";
        public const string ArtResource = "RedesignArt";

        [SerializeField] private RedesignArt art;

        [Header("Post")]
        [SerializeField] private float bloomThreshold = 1.0f;
        [SerializeField] private float bloomIntensity = 1.4f;
        [SerializeField] private float vignette = 0.42f;
        [SerializeField] private float grain = 0.45f;
        [SerializeField, Range(0f, 1f)] private float scanlineStrength = 1f;
        [SerializeField] private float lampRadius = 9f;

        private static readonly HashSet<int> seen = new HashSet<int>();
        private SpriteRenderer lampPool, menuPool;
        private Light2D globalLight, lampLight;
        private RawImage scanlines;
        private int scanlineHeight;
        private static Texture2D poolTexture;

        public RedesignArt Art => art;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            seen.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (AntiBacteria.Clay.ClayMode.IsClayScene || AntiBacteria.Clay.ClayMode.WholeGame) return;   // clay brings its own look
            var a = Resources.Load<RedesignArt>(ArtResource);
            if (a == null) { Debug.LogWarning("[Look] Resources/" + ArtResource + " missing: the game runs with the flat palette look."); return; }
            Create(a);
        }

        public static RedesignSkin Create(RedesignArt art)
        {
            if (Instance != null) return Instance;
            var go = new GameObject("Look");
            go.SetActive(false);
            var skin = go.AddComponent<RedesignSkin>();
            skin.art = art;
            DontDestroyOnLoad(go);
            go.SetActive(true);
            return skin;
        }

        /// <summary>Renderers the look made itself are never restyled again.</summary>
        public static void MarkOwned(Renderer r) { if (r != null) seen.Add(r.GetInstanceID()); }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            BuildScanlines();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            PaletteManager.Changed += OnPalette;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            PaletteManager.Changed -= OnPalette;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => SetupScene();

        private void Start() => SetupScene();

        private void SetupScene()
        {
            if (art == null) return;
            lampPool = null;
            menuPool = null;
            Try(SetupCamera);
            Try(SetupLights);
            Try(SetupVolume);
            OnPalette(PaletteManager.Current);
        }

        private static void Try(System.Action step)
        {
            try { step(); }
            catch (System.Exception e) { Debug.LogException(e); } // one failing step must not leave the rest unstyled
        }

        private void OnPalette(Palette p)
        {
            if (p == null) return;
            if (globalLight != null) { globalLight.color = p.ambient; globalLight.intensity = p.ambientIntensity; }
            if (lampLight != null) { lampLight.color = p.lamp; lampLight.intensity = p.lampIntensity; }
            if (lampPool != null) lampPool.color = p.lampPool;
        }

        // ------------------------------------------------------------------ per frame

        private void LateUpdate()
        {
            if (art == null) return;
            Scan();
            UpdateLampPool();
            UpdateScanlines();
        }

        private void Scan()
        {
            SpriteRenderer[] all = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (SpriteRenderer r in all)
            {
                if (!seen.Add(r.GetInstanceID())) continue;
                if (!Restyle(r) && IsPalette(r)) waiting.Add(new Waiting { renderer = r, sprite = r.sprite });
            }

            // Palette sprites with no stand-in yet: try again once their sprite changes (pooled shots get theirs after spawning).
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                Waiting w = waiting[i];
                if (w.renderer == null) { waiting.RemoveAt(i); continue; }
                if (w.renderer.sprite == w.sprite) continue;
                if (Restyle(w.renderer)) waiting.RemoveAt(i);
                else { w.sprite = w.renderer.sprite; waiting[i] = w; }
            }
        }

        private struct Waiting { public SpriteRenderer renderer; public Sprite sprite; }
        private readonly List<Waiting> waiting = new List<Waiting>();

        private static bool IsPalette(SpriteRenderer r)
        {
            Material m = r.sharedMaterial;
            return m != null && m.shader != null && m.shader.name == PaletteShaderName;
        }

        private static readonly int ForegroundId = Shader.PropertyToID("_PaletteForeground");
        private static MaterialPropertyBlock tintBlock;

        /// <summary>The arena wall, its cilia and the floor decoration keep the palette shader but take their own colour.</summary>
        private static void TintScenery(SpriteRenderer r, string spriteName)
        {
            Palette p = PaletteManager.Current;
            if (p == null) return;
            Color c;
            string go = r.gameObject.name;
            if (spriteName == "arena_walls" || go == "Cilium") c = p.membrane;
            else if (go == "FloorDetails" || go == "Microbe" || go == "Speck") c = p.floorDetail;
            else return;
            if (tintBlock == null) tintBlock = new MaterialPropertyBlock();
            r.GetPropertyBlock(tintBlock);
            tintBlock.SetVector(ForegroundId, QualitySettings.activeColorSpace == ColorSpace.Linear ? (Vector4)c.linear : (Vector4)c);
            r.SetPropertyBlock(tintBlock);
        }

        /// <summary>Gives a palette sprite its lit stand-in. False if there is none for its current sprite.</summary>
        private bool Restyle(SpriteRenderer r)
        {
            if (!IsPalette(r)) return false;
            string n = r.sprite != null ? r.sprite.name : null;
            TintScenery(r, n);

            PlayerController player = r.GetComponentInParent<PlayerController>();
            if (player != null)
            {
                if (n == "player_nucleus") { r.forceRenderingOff = true; return true; }
                RedesignArt.Creature hero = art.CreatureFor(n);
                if (hero != null && hero.frames.Length > 0)
                {
                    CreatureVisual.Attach(r, player.transform, art, hero, true);
                    return true;
                }
            }

            Enemy enemy = r.GetComponentInParent<Enemy>();
            if (enemy != null && enemy.Body == r)
            {
                RedesignArt.Creature c = art.CreatureFor(n);
                if (c != null && c.frames.Length > 0)
                {
                    CreatureVisual.Attach(r, enemy.transform, art, c, false);
                    // the creature has its own face: hide the sliding pupil
                    foreach (SpriteRenderer other in enemy.GetComponentsInChildren<SpriteRenderer>(true))
                    {
                        if (other == r || other.sprite == null || !other.sprite.name.StartsWith("eye_")) continue;
                        other.forceRenderingOff = true;
                        seen.Add(other.GetInstanceID());
                    }
                    return true;
                }
            }

            if (n == null || art.Shaded(n) == null) return false;
            SpriteMirror.Attach(r, art, IsLit(n));
            return true;
        }

        /// <summary>Creatures and bosses take the lamp light; shots, bullets and pickups stay full-bright to read clearly.</summary>
        private static bool IsLit(string spriteName)
        {
            return !(spriteName.StartsWith("player_shot") || spriteName.StartsWith("enemy_bullet") ||
                     spriteName.StartsWith("vitamin") || spriteName.StartsWith("bonus_") || spriteName.StartsWith("fx_"));
        }

        // ------------------------------------------------------------------ camera, lights, post

        private static void SetupCamera()
        {
            foreach (Camera cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                cam.allowHDR = true;
                UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }
        }

        private void SetupLights()
        {
            globalLight = null;
            foreach (Light2D l in FindObjectsByType<Light2D>(FindObjectsSortMode.None))
                if (l.lightType == Light2D.LightType.Global) { globalLight = l; break; }

            if (globalLight == null)
            {
                globalLight = NewLight("Look Ambient Light", Light2D.LightType.Global, null);
                globalLight.gameObject.SetActive(true);
            }

            var lampGo = new GameObject("Look Lamp");
            lampGo.SetActive(false);
            lampGo.AddComponent<LampFollow>();
            lampLight = NewLight("Light", Light2D.LightType.Point, lampGo.transform);
            lampLight.pointLightOuterRadius = lampRadius;
            lampLight.pointLightInnerRadius = lampRadius * 0.15f;
            lampLight.falloffIntensity = 0.65f;
            lampLight.gameObject.SetActive(true);
            lampGo.SetActive(true);
        }

        private static Light2D NewLight(string name, Light2D.LightType type, Transform parent)
        {
            var go = new GameObject(name);
            go.SetActive(false); // configure before Light2D registers itself
            if (parent != null) go.transform.SetParent(parent, false);
            var l = go.AddComponent<Light2D>();
            // AddComponent at runtime skips Reset(), which is what normally targets every sorting layer
            // (and the lightType setter reads that list, so fill it first)
            FieldInfo f = typeof(Light2D).GetField("m_ApplyToSortingLayers", BindingFlags.NonPublic | BindingFlags.Instance);
            if (f != null)
            {
                SortingLayer[] layers = SortingLayer.layers;
                var ids = new int[layers.Length];
                for (int i = 0; i < layers.Length; i++) ids[i] = layers[i].id;
                f.SetValue(l, ids);
            }
            l.lightType = type;
            return l;
        }

        private void SetupVolume()
        {
            var go = new GameObject("Look Volume");
            var v = go.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 100f;
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();

            Bloom bloom = profile.Add<Bloom>(true);
            bloom.threshold.value = bloomThreshold;
            bloom.intensity.value = bloomIntensity;
            bloom.scatter.value = 0.65f;
            bloom.highQualityFiltering.value = false;

            Vignette vig = profile.Add<Vignette>(true);
            vig.intensity.value = vignette;
            vig.smoothness.value = 0.5f;
            vig.color.value = Color.black;
            vig.rounded.value = false;

            FilmGrain fg = profile.Add<FilmGrain>(true);
            fg.type.value = FilmGrainLookup.Medium3;
            fg.intensity.value = grain;
            fg.response.value = 0.8f;

            ColorAdjustments ca = profile.Add<ColorAdjustments>(true);
            ca.contrast.value = 12f;
            ca.saturation.value = 8f;

            v.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ lamp pool on the floor

        private void UpdateLampPool()
        {
            Transform target = PlayerController.Current != null ? PlayerController.Current.transform
                : Camera.main != null ? Camera.main.transform : null;
            if (target == null) return;

            if (lampPool == null)
            {
                SpriteRenderer floor = null;
                foreach (SpriteRenderer r in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                    if (r.name == "Floor") { floor = r; break; }
                if (floor == null)
                {
                    // menus have no arena: a wide, soft pool of lamp light behind everything, on the camera
                    if (Camera.main == null || menuPool != null) return;
                    menuPool = RedesignUtil.NewRenderer("Look Menu Light", null, art.unlit);
                    menuPool.sprite = PoolSprite();
                    menuPool.color = PaletteManager.Current != null ? PaletteManager.Current.lampPool : new Color(0.1f, 0.22f, 0.5f, 0.55f);
                    menuPool.sortingOrder = -32000;
                    menuPool.transform.localScale = new Vector3(4.2f, 3.2f, 1f);
                    Vector3 cp = Camera.main.transform.position;
                    menuPool.transform.position = new Vector3(cp.x, cp.y, 0f);
                    return;
                }

                BuildFloorGrid(floor);
                lampPool = RedesignUtil.NewRenderer("Look Lamp Pool", null, art.unlit);
                lampPool.sprite = PoolSprite();
                lampPool.color = PaletteManager.Current != null ? PaletteManager.Current.lampPool : new Color(0.1f, 0.22f, 0.5f, 0.55f);
                lampPool.sortingLayerID = floor.sortingLayerID;
                lampPool.sortingOrder = floor.sortingOrder + 2; // over the floor and its details, under everything else
                lampPool.transform.localScale = Vector3.one * (lampRadius * 2.2f / 8f);
                lampPool.transform.position = target.position;
            }

            Vector3 p = Vector3.Lerp(lampPool.transform.position, target.position, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
            lampPool.transform.position = new Vector3(p.x, p.y, 0f);
        }

        private static Texture2D gridTexture;

        /// <summary>A faint counting grid over the arena floor, like the ruled chamber of a microscope slide.</summary>
        private void BuildFloorGrid(SpriteRenderer floor)
        {
            if (AntiBacteria.Gameplay.Arena.Current == null) return;
            Rect b = AntiBacteria.Gameplay.Arena.Current.Bounds;
            if (gridTexture == null)
            {
                const int size = 64;
                gridTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    bool major = x == 0 || y == 0;
                    bool line = x % 16 == 0 || y % 16 == 0;
                    bool dot = (x + y) % 2 == 0;
                    byte a = (byte)(line && dot ? (major ? 255 : 150) : 0);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
                gridTexture.SetPixels32(px);
                gridTexture.Apply();
            }
            Sprite s = Sprite.Create(gridTexture, new Rect(0, 0, 64, 64), new Vector2(0f, 0f), 16f, 0, SpriteMeshType.FullRect);
            SpriteRenderer g = RedesignUtil.NewRenderer("Look Floor Grid", null, art.unlit);
            g.sprite = s;
            g.drawMode = SpriteDrawMode.Tiled;
            g.size = b.size;
            g.transform.position = new Vector3(b.xMin, b.yMin, 0f);
            Color c = PaletteManager.Current != null ? PaletteManager.Current.floorDetail : new Color(0.1f, 0.15f, 0.27f);
            c.a = 0.9f;
            g.color = c;
            g.sortingLayerID = floor.sortingLayerID;
            g.sortingOrder = floor.sortingOrder + 1;
        }

        private static Sprite PoolSprite()
        {
            if (poolTexture == null)
            {
                const int size = 128;
                poolTexture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                var px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
                poolTexture.SetPixels32(px);
                poolTexture.Apply();
            }
            return Sprite.Create(poolTexture, new Rect(0, 0, 128, 128), new Vector2(0.5f, 0.5f), 16f); // 8 units wide
        }

        // ------------------------------------------------------------------ scanlines

        private void BuildScanlines()
        {
            if (art == null || art.scanline == null) return;
            var go = new GameObject("Look Scanlines");
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 31990; // above the HUD and menus, under the pixel cursor (32000)
            var img = new GameObject("Lines").AddComponent<RawImage>();
            img.transform.SetParent(go.transform, false);
            img.texture = art.scanline;
            img.raycastTarget = false;
            RectTransform rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            scanlines = img;
        }

        private void UpdateScanlines()
        {
            if (scanlines == null) return;
            scanlines.color = new Color(1f, 1f, 1f, scanlineStrength);
            if (scanlineHeight == Screen.height) return;
            scanlineHeight = Screen.height;
            int period = 4 * Mathf.Max(1, Mathf.RoundToInt(Screen.height / 468f)); // one dark line every ~2 game pixels
            scanlines.uvRect = new Rect(0f, 0f, 1f, Screen.height / (float)period);
        }
    }

    /// <summary>Keeps the lamp on the player (or the camera in menus).</summary>
    public class LampFollow : MonoBehaviour
    {
        private void LateUpdate()
        {
            Transform t = PlayerController.Current != null ? PlayerController.Current.transform
                : Camera.main != null ? Camera.main.transform : null;
            if (t != null) transform.position = new Vector3(t.position.x, t.position.y, 0f);
        }
    }
}
