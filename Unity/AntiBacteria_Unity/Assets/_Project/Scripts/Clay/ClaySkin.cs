using System.Collections.Generic;
using AntiBacteria.Gameplay;
using AntiBacteria.Gameplay.Enemies;
using AntiBacteria.Gameplay.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AntiBacteria.Clay
{
    /// <summary>
    /// Where the clay world sits. The game keeps running flat, in x/y, exactly as before; the clay set is a second,
    /// 3D copy of it built far to the side (so neither camera sees the other's world) and 1.5 times larger.
    /// </summary>
    public static class ClaySpace
    {
        public const float S = 1.5f;
        public const float OffsetX = 1000f;
        public static Vector3 ToClay(Vector2 game, float height = 0f) => new Vector3(OffsetX + game.x * S, height, game.y * S);
        public static Vector2 ToGame(Vector3 clay) => new Vector2((clay.x - OffsetX) / S, clay.z / S);
    }

    public enum ClayFacing { Player, Travel, Spin }

    /// <summary>One member of the cast: which baked model stands in for a pixel sprite, and how it behaves.</summary>
    public class ClayRole
    {
        public string clip;
        /// <summary>Width of the model (in its own units) that should cover the sprite's width.</summary>
        public float fit = 2f;
        public float fps = 6f, hover, yaw;
        /// <summary>Height factor (bosses are pressed flatter so they don't hide the field behind them) and extra lean back, in degrees.</summary>
        public float tall = 1f, lean;
        public ClayFacing facing = ClayFacing.Player;
        public Color colour = new Color(0.6f, 0.6f, 0.6f);
        /// <summary>How it comes apart: 0 spikes fly off, 1 beads scatter, 2 arms flop out.</summary>
        public int death = 1;
    }

    /// <summary>
    /// The clay look of the real game. Starts before the first scene and lives for the whole session, like the
    /// pixel RedesignSkin it replaces. Gameplay code is untouched: it still moves flat palette sprites around.
    /// Wherever there is an arena, this builds a clay set beside it, gives every sprite a clay stand-in
    /// (a baked model from the ClayLibrary, or a bead token made from the sprite itself), and shows the set
    /// through a tilted 3D camera instead of the pixel camera.
    /// </summary>
    [DefaultExecutionOrder(1100)]
    public class ClaySkin : MonoBehaviour
    {
        public static ClaySkin Instance { get; private set; }

        [Range(10f, 50f)] public float tilt = 30f;
        [Tooltip("Puppets lean back so the tilted camera sees faces, not the tops of heads.")]
        [Range(0f, 1.5f)] public float lean = 1f;
        public int bulletLights = 6;
        [Tooltip("Half the height of the view, in game units (16 pixels each). 6.75 is the original 384 x 216 view: most of a campaign arena, with a camera that follows.")]
        public float viewHalfHeight = 6.75f;
        [Tooltip("Height of the plane the mouse points at (about chest height), so aiming at a body hits it.")]
        public float aimHeight = 0.8f;

        private enum Kind { Unset, None, Hero, Model, Token, Pellet, Bullet, Orb, WallFx, PopFx }

        private class Track
        {
            public SpriteRenderer src; public Sprite sprite; public Kind kind = Kind.Unset; public ClayRole role;
            public Enemy enemy; public PlayerController player; public Rigidbody2D body;
            public GameObject go; public ClayPuppet puppet; public MeshFilter mf; public MeshRenderer mr;
            public bool wasVisible, flat, bar, hasLast, dim; public float yaw, size; public Vector3 last; public int lastHits = -1;
            public System.Action<Enemy> onHurt;
        }

        // ------------------------------------------------------------------ the cast

        private static readonly Dictionary<string, ClayRole> Cast = new Dictionary<string, ClayRole>
        {
            { "enemy_spiky",    new ClayRole { clip = "corosia",   fit = 2.0f,  fps = 6f,  colour = new Color(0.4f, 0.72f, 0.2f),   death = 0 } },
            { "enemy_rednoise", new ClayRole { clip = "rednoise",  fit = 2.13f, fps = 10f, colour = new Color(0.58f, 0.24f, 0.74f), death = 1, facing = ClayFacing.Travel } },
            { "enemy_loctopus", new ClayRole { clip = "loctopus",  fit = 1.5f,  fps = 6f,  colour = new Color(0.95f, 0.28f, 0.5f),  death = 2, facing = ClayFacing.Travel, hover = 0.25f } },
            { "enemy_big",      new ClayRole { clip = "bigcorosia", fit = 2.3f, fps = 5f,  colour = new Color(0.2f, 0.62f, 0.55f),  death = 0 } },
            { "enemy_shooting", new ClayRole { clip = "shooter",   fit = 2.5f,  fps = 6f,  colour = new Color(0.2f, 0.42f, 0.95f),  death = 1, facing = ClayFacing.Spin } },
            { "enemy_spiral",   new ClayRole { clip = "spiral",    fit = 2.0f,  fps = 8f,  colour = new Color(0.25f, 0.7f, 0.75f),  death = 1, facing = ClayFacing.Travel } },
            { "enemy_sunux",    new ClayRole { clip = "sunux",     fit = 2.9f,  fps = 6f,  colour = new Color(1f, 0.55f, 0.1f),     death = 0, facing = ClayFacing.Spin } },
            { "enemy_tentacle", new ClayRole { clip = "tentacle",  fit = 2.4f,  fps = 8f,  colour = new Color(0.3f, 0.75f, 0.5f),   death = 2, facing = ClayFacing.Spin } },
            { "enemy_adrenalium", new ClayRole { clip = "adrenalium", fit = 2.0f, fps = 10f, colour = new Color(0.95f, 0.8f, 0.2f), death = 0, facing = ClayFacing.Travel } },
            { "enemy_bighunter", new ClayRole { clip = "hunter",   fit = 2.2f,  fps = 5f,  colour = new Color(0.75f, 0.32f, 0.2f),  death = 1, facing = ClayFacing.Travel } },
            { "enemy_chorux",   new ClayRole { clip = "chorux",    fit = 2.0f,  fps = 6f,  colour = new Color(0.45f, 0.4f, 0.85f),  death = 1 } },
            { "enemy_defender", new ClayRole { clip = "defender",  fit = 2.0f,  fps = 6f,  colour = new Color(0.5f, 0.55f, 0.7f),   death = 1 } },
            { "enemy_defender_open", new ClayRole { clip = "defender_open", fit = 2.0f, fps = 6f, colour = new Color(0.5f, 0.55f, 0.7f), death = 1 } },
            { "enemy_gnida",    new ClayRole { clip = "gnida",     fit = 2.4f,  fps = 12f, colour = new Color(0.55f, 0.4f, 0.25f),  death = 2, facing = ClayFacing.Travel } },
            { "enemy_zamri",    new ClayRole { clip = "zamri",     fit = 2.5f,  fps = 12f, colour = new Color(0.45f, 0.7f, 0.9f),   death = 2, facing = ClayFacing.Travel } },
            { "enemy_spawner",  new ClayRole { clip = "spawner",   fit = 2.2f,  fps = 4f,  colour = new Color(0.8f, 0.5f, 0.6f),    death = 1 } },
            { "enemy_zigzag",   new ClayRole { clip = "zigzag",    fit = 2.2f,  fps = 10f, colour = new Color(0.9f, 0.45f, 0.15f),  death = 0, facing = ClayFacing.Travel } },
            { "cat_head",       new ClayRole { clip = "cat_head",  fit = 1.7f,  fps = 6f,  colour = new Color(0.5f, 0.78f, 0.25f),  death = 1, facing = ClayFacing.Travel } },
            { "cat_segment",    new ClayRole { clip = "cat_segment", fit = 1.7f, fps = 6f, colour = new Color(0.5f, 0.78f, 0.25f),  death = 1, facing = ClayFacing.Travel } },
            { "lotus_head",     new ClayRole { clip = "lotus_head", fit = 2.0f, fps = 5f,  colour = new Color(0.95f, 0.55f, 0.75f), death = 1 } },
            { "lotus_petal",    new ClayRole { clip = "lotus_petal", fit = 1.8f, fps = 5f, colour = new Color(0.95f, 0.55f, 0.75f), death = 1, facing = ClayFacing.Travel } },
            { "snake_head",     new ClayRole { clip = "snake_head", fit = 1.8f, fps = 6f,  colour = new Color(0.2f, 0.65f, 0.6f),   death = 1, facing = ClayFacing.Travel } },
            { "snake_head_shooter", new ClayRole { clip = "snake_head_shooter", fit = 1.8f, fps = 6f, colour = new Color(0.75f, 0.3f, 0.3f), death = 1, facing = ClayFacing.Travel } },
            { "snake_segment",  new ClayRole { clip = "snake_segment", fit = 1.8f, fps = 6f, colour = new Color(0.2f, 0.65f, 0.6f), death = 1, facing = ClayFacing.Travel } },
            { "ana_head",       new ClayRole { clip = "ana_head",  fit = 1.9f,  fps = 6f,  colour = new Color(0.55f, 0.25f, 0.6f),  death = 1, facing = ClayFacing.Travel } },
            { "ana_segment",    new ClayRole { clip = "ana_segment", fit = 1.9f, fps = 6f, colour = new Color(0.55f, 0.25f, 0.6f),  death = 1, facing = ClayFacing.Travel } },
            { "boss_bigboss",   new ClayRole { clip = "bigboss",   fit = 2.5f,  fps = 5f,  colour = new Color(0.55f, 0.75f, 0.3f),  tall = 0.8f, lean = 6f, death = 0 } },
            { "boss_bigrednoise", new ClayRole { clip = "bigrednoise", fit = 2.5f, fps = 6f, colour = new Color(0.58f, 0.24f, 0.74f), tall = 0.8f, lean = 6f, death = 1 } },
            { "boss_inferno",   new ClayRole { clip = "inferno",   fit = 2.6f,  fps = 8f,  colour = new Color(0.95f, 0.4f, 0.1f),   tall = 0.8f, lean = 6f, death = 0, facing = ClayFacing.Spin } },
            { "boss_frunctus",  new ClayRole { clip = "frunctus",  fit = 2.3f,  fps = 6f,  colour = new Color(0.35f, 0.3f, 0.45f),  tall = 0.8f, lean = 6f, death = 1 } },
            { "vitamin",        new ClayRole { clip = "vitamin",   fit = 2.0f,  fps = 6f,  colour = new Color(0.9f, 0.2f, 0.15f),   facing = ClayFacing.Spin, hover = 0.25f } },
            { "vitamin_orb",    new ClayRole { clip = "vitamin_orb", fit = 2.0f, fps = 6f, colour = new Color(0.9f, 0.2f, 0.15f),   facing = ClayFacing.Spin, hover = 0.25f } },
            { "rows_buddy",     new ClayRole { clip = "buddy",     fit = 1.6f,  fps = 8f,  colour = new Color(0.4f, 0.85f, 0.75f),  facing = ClayFacing.Travel, hover = 0.5f } },
            { "mode_flag",      new ClayRole { clip = "flag",      fit = 2.0f,  fps = 6f,  colour = new Color(0.9f, 0.2f, 0.15f) } },
            { "mode_peace_flag", new ClayRole { clip = "peace_flag", fit = 2.0f, fps = 6f, colour = new Color(0.9f, 0.9f, 0.85f) } },
        };

        private static readonly Dictionary<string, ClayRole> roleBySprite = new Dictionary<string, ClayRole>();

        /// <summary>"boss_bigboss_2", "snake_segment_r3", "vitamin_orb_1" and "rows_buddy0" all share their base entry.</summary>
        private static ClayRole RoleFor(string sprite)
        {
            if (roleBySprite.TryGetValue(sprite, out ClayRole r)) return r;
            string n = sprite;
            for (int guard = 0; guard < 4; guard++)
            {
                if (Cast.TryGetValue(n, out r)) break;
                int end = n.Length;
                while (end > 0 && char.IsDigit(n[end - 1])) end--;                     // "..._2", "...0"
                if (end > 1 && end < n.Length && n[end - 1] == 'r' && n[end - 2] == '_') end--;   // "..._r3"
                if (end > 0 && n[end - 1] == '_') end--;
                if (end == n.Length || end <= 0) break;
                n = n.Substring(0, end);
            }
            roleBySprite[sprite] = r;
            return r;
        }

        // ------------------------------------------------------------------ state

        private ClayLibrary lib;
        private Camera gameCam, clayCam;
        private int gameMask;
        private Transform world;
        private Light key, lamp;
        private float lampBase;
        private Light[] shotLights;
        private ClayFx fx;
        private Arena arena;
        private Rect bounds;
        private Mesh pelletMesh, bulletMesh, orbMesh;
        private Vignette vig; private Bloom bloom; private ChromaticAberration ca;
        private float vigBase, bloomBase;
        private AmbientMode oldAmbientMode; private Color oldSky, oldEquator, oldGround;

        private readonly List<Track> tracks = new List<Track>();
        private readonly HashSet<int> seen = new HashSet<int>();
        private readonly Dictionary<Enemy, Track> byEnemy = new Dictionary<Enemy, Track>();
        private readonly List<Track> pellets = new List<Track>();

        private Vector3 heroPos, lastStep;
        private bool heroSeen, stepLeft;
        private int lastLives = -1;
        private Quaternion leanRot = Quaternion.identity;
        /// <summary>The hero stands right under the lamp: a slightly darker clay keeps his cream colour from burning out to white.</summary>
        private static readonly Color HeroTint = new Color(0.8f, 0.78f, 0.76f);
        private Vector2 camGame; private bool camInit; private Vector3 kick;
        private float menuClock, hitClock, winClock;
        private Vector2 viewCenter, viewHalf;
        private AntiBacteria.Gameplay.Level.CampaignLevelRunner runner;
        private bool wonSeen;
        private Mesh[] heroHit, heroWin;

        /// <summary>The part of the game's field the clay camera shows (the pixel camera's own view is larger): edge arrows use it.</summary>
        public void GameView(ref Vector2 center, ref float halfW, ref float halfH)
        {
            if (!ViewActive) return;
            center = viewCenter; halfW = viewHalf.x; halfH = viewHalf.y;
        }

        /// <summary>A room or level is cleared: a roll of clay wipes the floor and the hero cheers.</summary>
        private void OnCleared()
        {
            if (fx == null || menuMode) return;
            fx.Wipe();
            winClock = 2.4f;
        }
        private Mesh[] heroIdle, heroRun, heroShoot, heroRunGun;

        public bool ViewActive => world != null && clayCam != null;
        /// <summary>The clay set is the backdrop of a menu scene (no arena, no game running).</summary>
        public bool MenuMode => menuMode;

        private bool menuMode;
        private static readonly Rect MenuRect = new Rect(-17f, -11.5f, 34f, 23f);
        private class Wanderer { public ClayPuppet puppet; public Vector2 pos, dir; public float speed, turn, yaw; public ClayRole role; }
        private readonly List<Wanderer> wanderers = new List<Wanderer>();
        private static readonly string[] MenuCast = { "enemy_spiky", "enemy_spiky", "enemy_rednoise", "enemy_rednoise", "enemy_loctopus", "enemy_gnida", "enemy_zigzag",
            "enemy_spiral", "enemy_big", "enemy_adrenalium", "enemy_bighunter", "enemy_zamri", "enemy_spiky", "enemy_loctopus", "cat_head", "enemy_sunux" };
        private static readonly float[] MenuSize = { 1.06f, 1.06f, 0.94f, 0.94f, 1.06f, 0.94f, 0.94f, 0.94f, 1.7f, 0.94f, 2.06f, 1.06f, 1.06f, 1.06f, 0.56f, 1.94f };
        public Camera Cam => clayCam;

        // ------------------------------------------------------------------ start-up

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; roleBySprite.Clear(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (ClayMode.IsClayScene || !ClayMode.WholeGame) return;      // the clay test room runs itself
            var go = new GameObject("Clay Skin");
            DontDestroyOnLoad(go);
            go.AddComponent<ClaySkin>();
            go.AddComponent<ClayUi>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            lib = ClayLibrary.Load();
        }

        private void OnEnable()
        {
            Enemy.Killed += OnKilled;
            PlayerController.Fired += OnFired;
            AntiBacteria.Gameplay.Roguelike.RoguelikeRoom.RoomCleared += OnCleared;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            Enemy.Killed -= OnKilled;
            PlayerController.Fired -= OnFired;
            AntiBacteria.Gameplay.Roguelike.RoguelikeRoom.RoomCleared -= OnCleared;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene s, LoadSceneMode m) => Teardown();

        // ------------------------------------------------------------------ mouse and labels under the tilted camera

        /// <summary>Where on the game's flat field a screen point is (the pixel camera can no longer answer that).</summary>
        public Vector2 ScreenToGame(Vector2 screen)
        {
            if (clayCam == null) return Vector2.zero;
            Ray ray = clayCam.ScreenPointToRay(screen);
            float t = Mathf.Abs(ray.direction.y) > 1e-5f ? (aimHeight - ray.origin.y) / ray.direction.y : 0f;
            return ClaySpace.ToGame(ray.origin + ray.direction * t);
        }

        /// <summary>Screen position of a point of the game's field, lifted to a height above the clay floor.</summary>
        public Vector2 GameToScreen(Vector2 game, float height = 0f) =>
            clayCam != null ? (Vector2)clayCam.WorldToScreenPoint(ClaySpace.ToClay(game, height)) : Vector2.zero;

        // ------------------------------------------------------------------ the set

        private void BuildWorld(Arena a)
        {
            Teardown();
            gameCam = Camera.main;
            if (gameCam == null || lib == null || lib.clay == null) return;
            menuMode = a == null;
            arena = a; bounds = a != null ? a.Bounds : MenuRect;

            world = new GameObject("Clay World").transform;
            Vector2 half = bounds.size * 0.5f * ClaySpace.S;
            var set = new GameObject("Set").transform;
            set.SetParent(world, false);
            ClayArena.Build(half, set, lib.clay, lib.floor != null ? lib.floor : lib.clay, 7);
            set.position = ClaySpace.ToClay(bounds.center);

            key = NewLight("Key light", LightType.Directional);
            key.color = new Color(1f, 0.93f, 0.84f); key.intensity = 0.85f; key.shadows = LightShadows.Soft; key.shadowStrength = 0.85f;
            key.transform.rotation = Quaternion.LookRotation(new Vector3(0.72f, -0.64f, 0.27f));
            lamp = NewLight("Lamp", LightType.Spot);
            lamp.color = new Color(0.55f, 0.72f, 1f); lamp.intensity = 275f; lamp.range = 45f; lamp.spotAngle = 92f; lamp.innerSpotAngle = 28f;
            lamp.shadows = LightShadows.None;
            lamp.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
            lampBase = lamp.intensity;
            shotLights = new Light[Mathf.Max(0, bulletLights)];
            for (int i = 0; i < shotLights.Length; i++)
            {
                Light l = NewLight("Shot light", LightType.Point);
                l.color = new Color(0.4f, 0.8f, 1f); l.intensity = 6f; l.range = 6.5f; l.shadows = LightShadows.None; l.enabled = false;
                shotLights[i] = l;
            }

            oldAmbientMode = RenderSettings.ambientMode; oldSky = RenderSettings.ambientSkyColor;
            oldEquator = RenderSettings.ambientEquatorColor; oldGround = RenderSettings.ambientGroundColor;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.085f, 0.13f, 0.3f);
            RenderSettings.ambientEquatorColor = new Color(0.045f, 0.07f, 0.17f);
            RenderSettings.ambientGroundColor = new Color(0.025f, 0.035f, 0.085f);

            var cg = new GameObject("Clay Camera");
            cg.transform.SetParent(world, false);
            clayCam = cg.AddComponent<Camera>();
            clayCam.clearFlags = CameraClearFlags.SolidColor; clayCam.backgroundColor = new Color(0.006f, 0.009f, 0.02f);
            clayCam.allowHDR = true; clayCam.orthographic = true; clayCam.nearClipPlane = 1f; clayCam.farClipPlane = 120f;
            clayCam.depth = gameCam.depth + 1f;
            UniversalAdditionalCameraData data = clayCam.GetUniversalAdditionalCameraData();
            data.SetRenderer(lib.rendererIndex); data.renderPostProcessing = true; data.renderShadows = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            gameMask = gameCam.cullingMask;
            gameCam.cullingMask = 0;                                    // the pixel camera keeps running (aim, follow, shake) but draws nothing

            if (lib.post != null)
            {
                var vg = new GameObject("Clay Post");
                vg.transform.SetParent(world, false);
                var v = vg.AddComponent<Volume>();
                v.isGlobal = true; v.priority = 200f;
                VolumeProfile p = Instantiate(lib.post);
                v.sharedProfile = p;
                p.TryGet(out vig); p.TryGet(out bloom); p.TryGet(out ca);
                if (vig != null) vigBase = vig.intensity.value;
                if (bloom != null) bloomBase = bloom.intensity.value;
            }

            fx = ClayFx.Create(world, lib.clay, lib.glow, clayCam, half);
            fx.Center = set.position;

            pelletMesh = ClayShapes.Blob("Pellet", 0.24f, Vector3.one, new Color(0.15f, 0.6f, 1f), 1f, 0f);
            bulletMesh = ClayShapes.Blob("Enemy shot", 0.5f, Vector3.one, new Color(1f, 0.1f, 0.012f), 1f, 0f);
            orbMesh = ClayShapes.Blob("Orb", 0.5f, new Vector3(1f, 0.85f, 1f), new Color(0.95f, 0.5f, 0.04f), 0.05f, 0.75f);
            heroIdle = lib.Get("hero_idle"); heroRun = lib.Get("hero_run"); heroShoot = lib.Get("hero_shoot"); heroRunGun = lib.Get("hero_rungun");
            heroHit = lib.Get("hero_hit"); heroWin = lib.Get("hero_win");
            hitClock = winClock = 0f; wonSeen = false;
            runner = menuMode ? null : FindFirstObjectByType<AntiBacteria.Gameplay.Level.CampaignLevelRunner>();
            lastLives = -1; heroSeen = false;
            camInit = false; kick = Vector3.zero;
            if (menuMode) BuildMenuCast();
            UpdateCamera(0f);
        }

        /// <summary>Behind the menus: the dish with the cast wandering about, and the hero waiting.</summary>
        private void BuildMenuCast()
        {
            var rng = new System.Random(20);
            for (int i = 0; i < MenuCast.Length; i++)
            {
                ClayRole role = RoleFor(MenuCast[i]);
                Mesh[] clip = role != null ? lib.Get(role.clip) : null;
                if (clip == null) continue;
                var w = new Wanderer { role = role, puppet = ClayPuppet.Create(role.clip, lib.clay, world) };
                w.puppet.Scale = MenuSize[i] * ClaySpace.S / role.fit;
                w.puppet.Play(clip, role.fps);
                w.pos = new Vector2(Mathf.Lerp(-13f, 13f, (float)rng.NextDouble()), Mathf.Lerp(-8f, 8f, (float)rng.NextDouble()));
                float a = (float)rng.NextDouble() * Mathf.PI * 2f;
                w.dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                w.speed = Mathf.Lerp(0.5f, 1.5f, (float)rng.NextDouble());
                w.turn = Mathf.Lerp(-25f, 25f, (float)rng.NextDouble());
                w.yaw = Mathf.Atan2(w.dir.x, w.dir.y) * Mathf.Rad2Deg;
                wanderers.Add(w);
            }
            if (heroIdle != null)
            {
                ClayPuppet hero = ClayPuppet.Create("Hero", lib.clay, world);
                hero.Scale = 1.5f; hero.Play(heroIdle, 2f);
                hero.transform.SetPositionAndRotation(ClaySpace.ToClay(new Vector2(7.2f, -3.4f)), Quaternion.Euler(25f, 0f, 0f) * Quaternion.Euler(0f, 205f, 0f));
            }
            if (lamp != null) lamp.intensity = lampBase = 240f;
            var mb = FindFirstObjectByType<AntiBacteria.UI.Menu.MenuBackdrop>();
            if (mb != null) mb.gameObject.SetActive(false);                        // the pixel backdrop: this set replaces it
        }

        private void StepMenu(float dt)
        {
            foreach (Wanderer w in wanderers)
            {
                w.dir = (Vector2)(Quaternion.Euler(0f, 0f, w.turn * dt) * w.dir);
                w.pos += w.dir * (w.speed * dt);
                if (Mathf.Abs(w.pos.x) > 14.5f) { w.dir.x = -Mathf.Sign(w.pos.x) * Mathf.Abs(w.dir.x); w.pos.x = Mathf.Clamp(w.pos.x, -14.5f, 14.5f); }
                if (Mathf.Abs(w.pos.y) > 9.2f) { w.dir.y = -Mathf.Sign(w.pos.y) * Mathf.Abs(w.dir.y); w.pos.y = Mathf.Clamp(w.pos.y, -9.2f, 9.2f); }
                w.yaw = Mathf.LerpAngle(w.yaw, Mathf.Atan2(w.dir.x, w.dir.y) * Mathf.Rad2Deg, 1f - Mathf.Exp(-6f * dt));
                w.puppet.transform.SetPositionAndRotation(ClaySpace.ToClay(w.pos, w.role.hover * w.puppet.Scale), leanRot * Quaternion.Euler(0f, w.yaw, 0f));
            }
        }

        private Light NewLight(string name, LightType type)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(world, false);
            l.type = type;
            return l;
        }

        private void Teardown()
        {
            if (gameCam != null && world != null) gameCam.cullingMask = gameMask;
            foreach (Track t in tracks) if (t.enemy != null && t.onHurt != null) t.enemy.Hurt -= t.onHurt;
            tracks.Clear(); seen.Clear(); byEnemy.Clear(); pellets.Clear(); wanderers.Clear();
            if (world != null)
            {
                RenderSettings.ambientMode = oldAmbientMode; RenderSettings.ambientSkyColor = oldSky;
                RenderSettings.ambientEquatorColor = oldEquator; RenderSettings.ambientGroundColor = oldGround;
                Destroy(world.gameObject);
            }
            world = null; fx = null; clayCam = null; arena = null; gameCam = null; vig = null; bloom = null; ca = null;
        }

        // ------------------------------------------------------------------ per frame

        private void LateUpdate()
        {
            if (lib == null) return;
            Arena a = Arena.Current;
            if (a != null)
            {
                if (world == null || menuMode || a != arena || a.Bounds != bounds) BuildWorld(a);
            }
            else if (world == null)
            {
                // a menu scene: the set becomes the backdrop (looked for a few times a second, not every frame)
                menuClock -= Time.unscaledDeltaTime;
                if (menuClock <= 0f)
                {
                    menuClock = 0.25f;
                    if (FindFirstObjectByType<AntiBacteria.UI.Menu.MenuBackdrop>() != null) BuildWorld(null);
                }
            }
            else if (!menuMode) Teardown();
            if (world == null) return;

            float dt = Time.deltaTime;
            leanRot = Quaternion.Euler(Mathf.Max(0f, 55f - tilt) * lean, 0f, 0f);
            UpdateCamera(dt);
            hitClock -= dt; winClock -= dt;
            if (runner != null && !wonSeen && runner.Current == AntiBacteria.Gameplay.Level.CampaignLevelRunner.Phase.Won && !runner.IsEndless)
            {
                wonSeen = true;
                OnCleared();
            }
            if (menuMode)
            {
                StepMenu(Time.unscaledDeltaTime);
                fx.Tick(dt, Vector3.zero);
                return;
            }
            Scan();
            pellets.Clear();
            for (int i = tracks.Count - 1; i >= 0; i--)
            {
                Track t = tracks[i];
                if (t.src == null) { Drop(t); tracks.RemoveAt(i); continue; }
                Step(t, dt);
            }
            for (int i = 0; i < shotLights.Length; i++)
            {
                bool on = i < pellets.Count && pellets[i].go != null;
                shotLights[i].enabled = on;
                if (on) shotLights[i].transform.position = pellets[i].go.transform.position;
            }

            fx.Tick(dt, heroPos);
            if (bloom != null) bloom.intensity.value = bloomBase * (1f + 0.55f * fx.Pulse);
            if (vig != null)
            {
                vig.intensity.value = vigBase + 0.2f * fx.Hurt;
                vig.color.value = Color.Lerp(Color.black, new Color(0.55f, 0f, 0.04f), Mathf.Clamp01(fx.Hurt));
            }
            if (ca != null) ca.intensity.value = 0.6f * Mathf.Clamp01(fx.Hurt);
            if (lamp != null) lamp.intensity = lampBase * (1f + 0.25f * fx.Pulse);
        }

        /// <summary>
        /// The clay camera follows the player itself and shows the same slice of the field at every window size
        /// (viewHalfHeight); the pixel camera's own size changes with the window and the view setting, so it isn't copied.
        /// </summary>
        private void UpdateCamera(float dt)
        {
            if (clayCam == null) return;
            float halfH = viewHalfHeight;
            float halfW = halfH * clayCam.aspect, halfD = halfH / Mathf.Cos(tilt * Mathf.Deg2Rad);
            PlayerController pc = menuMode ? null : PlayerController.Current;
            Vector2 target = pc != null ? (Vector2)pc.transform.position : camGame;
            if (menuMode) target = new Vector2(Mathf.Sin(Time.unscaledTime * 0.11f) * 1.6f, Mathf.Sin(Time.unscaledTime * 0.07f + 1f) * 0.9f);
            if (!camInit) { camGame = target; camInit = true; }
            camGame = Vector2.Lerp(camGame, target, 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
            Vector2 c = camGame;
            const float margin = 1.6f;                                   // how much of the wall and beyond the view may show
            c.x = bounds.width + 2f * margin <= 2f * halfW ? bounds.center.x : Mathf.Clamp(c.x, bounds.xMin - margin + halfW, bounds.xMax + margin - halfW);
            c.y = bounds.height + 2f * margin <= 2f * halfD ? bounds.center.y : Mathf.Clamp(c.y, bounds.yMin - margin + halfD, bounds.yMax + margin - halfD);

            viewCenter = c; viewHalf = new Vector2(halfW, halfD);
            Quaternion rot = Quaternion.Euler(90f - tilt, 0f, 0f);
            Vector3 focus = ClaySpace.ToClay(c) + new Vector3(0f, 0f, -0.35f);
            clayCam.orthographicSize = halfH * ClaySpace.S;
            kick *= Mathf.Exp(-14f * dt);
            Vector3 pos = focus - rot * Vector3.forward * 40f + kick;
            if (fx != null && Core.GameSettings.ScreenShake && fx.Shake > 0.003f)
                pos += (rot * Vector3.right * Random.Range(-1f, 1f) + rot * Vector3.up * Random.Range(-1f, 1f)) * (fx.Shake * 0.45f);
            clayCam.transform.SetPositionAndRotation(pos, rot);
            if (lamp != null) lamp.transform.position = new Vector3(focus.x, 17f, focus.z + 1.85f);   // the lamp's pool of light travels with the view
        }

        /// <summary>Every volley pushes the camera a little away from the aim; it springs back.</summary>
        private void OnFired()
        {
            PlayerController pc = PlayerController.Current;
            if (pc == null || clayCam == null || !Core.GameSettings.ScreenShake) return;
            Vector2 a = pc.AimDirection;
            kick = Vector3.ClampMagnitude(kick - new Vector3(a.x, 0f, a.y) * 0.09f, 0.3f);
        }

        private void Scan()
        {
            SpriteRenderer[] all = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (SpriteRenderer r in all)
            {
                if (!seen.Add(r.GetInstanceID())) continue;
                if (IsScenery(r)) continue;
                var t = new Track { src = r, enemy = r.GetComponentInParent<Enemy>(), player = r.GetComponentInParent<PlayerController>() };
                tracks.Add(t);
            }
        }

        /// <summary>The pixel floor, wall and background life: the clay set replaces them.</summary>
        private static bool IsScenery(SpriteRenderer r)
        {
            if (r.GetComponentInParent<Arena>() != null) return true;
            for (Transform p = r.transform; p != null; p = p.parent)
                if (p.name == "Ambience" || p.name.StartsWith("Look ")) return true;
            string n = r.gameObject.name;
            return n == "Floor" || n == "FloorDetails" || n == "Microbe" || n == "Speck" || n == "Cilium";
        }

        private void Drop(Track t)
        {
            if (t.go != null) Destroy(t.go);
            if (t.enemy != null) byEnemy.Remove(t.enemy);
        }

        /// <summary>Decide what stands in for this renderer's current sprite, and build it.</summary>
        private void Resolve(Track t)
        {
            SpriteRenderer r = t.src;
            string n = t.sprite != null ? t.sprite.name : null;
            Kind kind; ClayRole role = null;
            if (n == null || n.StartsWith("arena_") || t.sprite.rect.width * t.sprite.rect.height > 12000f) kind = Kind.None;
            else if (t.player != null) kind = n == "player_cell" ? Kind.Hero : Kind.None;
            else if (n.StartsWith("player_shot")) kind = Kind.Pellet;
            else if (n == "enemy_bullet") kind = Kind.Bullet;
            else if (n.StartsWith("fx_")) kind = n.StartsWith("fx_wall") ? Kind.WallFx : n.StartsWith("fx_pop") ? Kind.PopFx : Kind.None;
            else if (n.StartsWith("rows_xp_")) kind = Kind.Orb;
            else if (t.enemy != null && t.enemy.Body != r)
            {
                // an eye or a health bar on an enemy: the baked models have their own faces
                Sprite body = t.enemy.Body != null ? t.enemy.Body.sprite : null;
                ClayRole br = body != null ? RoleFor(body.name) : null;
                bool modelled = br != null && lib.Get(br.clip) != null;
                kind = n.StartsWith("eye_") && modelled ? Kind.None : Kind.Token;
            }
            else
            {
                role = RoleFor(n);
                kind = role != null && lib.Get(role.clip) != null ? Kind.Model : Kind.Token;
                if (kind == Kind.Token) role = null;
            }

            bool rebuild = kind != t.kind || role != t.role;
            t.kind = kind; t.role = role;
            float width = t.sprite != null ? t.sprite.bounds.size.x * Mathf.Abs(r.transform.lossyScale.x) * ClaySpace.S : 1f;
            t.size = width * 0.5f;
            if (rebuild)
            {
                if (t.go != null) Destroy(t.go);
                t.go = null; t.puppet = null; t.mf = null; t.mr = null; t.wasVisible = false; t.hasLast = false;
                switch (kind)
                {
                    case Kind.Hero:
                        t.puppet = ClayPuppet.Create("Hero", lib.clay, world); t.go = t.puppet.gameObject;
                        t.body = t.player.GetComponent<Rigidbody2D>();
                        if (heroIdle != null) t.puppet.Play(heroIdle, 2f);
                        t.puppet.SetTint(HeroTint); t.dim = false;
                        break;
                    case Kind.Model:
                        t.puppet = ClayPuppet.Create(role.clip, lib.clay, world); t.go = t.puppet.gameObject;
                        t.puppet.Play(lib.Get(role.clip), role.fps);
                        t.yaw = Random.Range(0f, 360f);
                        break;
                    case Kind.Token: MakeMesh(t, "Token", lib.clay, null, true); break;
                    case Kind.Pellet: MakeMesh(t, "Pellet", lib.glow, pelletMesh, false); break;
                    case Kind.Bullet: MakeMesh(t, "Enemy shot", lib.glow, bulletMesh, false); break;
                    case Kind.Orb: MakeMesh(t, "Orb", lib.clay, orbMesh, false); break;
                }
                if (t.enemy != null && t.enemy.Body == r && (kind == Kind.Model || kind == Kind.Token) && t.onHurt == null)
                {
                    byEnemy[t.enemy] = t;
                    t.onHurt = e => OnHurt(t);
                    t.enemy.Hurt += t.onHurt;
                }
            }
            if (kind == Kind.Token)
            {
                t.mf.sharedMesh = ClayToken.For(t.sprite);
                t.flat = n.StartsWith("ring") || n.StartsWith("square") || n.StartsWith("mode_dot");
                string gn = r.gameObject.name;
                t.bar = t.enemy != null && (gn == "Back" || gn == "Fill");
            }
            if (kind == Kind.Model) { t.puppet.Scale = width / role.fit; t.puppet.Shape = new Vector3(1f, role.tall, 1f); }
            if (kind == Kind.Hero) t.puppet.Scale = width / 1.7f;
        }

        private void MakeMesh(Track t, string name, Material mat, Mesh mesh, bool shadow)
        {
            t.go = new GameObject(name);
            t.go.transform.SetParent(world, false);
            t.mf = t.go.AddComponent<MeshFilter>(); t.mf.sharedMesh = mesh;
            t.mr = t.go.AddComponent<MeshRenderer>(); t.mr.sharedMaterial = mat != null ? mat : lib.clay;
            t.mr.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }

        private void Step(Track t, float dt)
        {
            SpriteRenderer r = t.src;
            Sprite sp = r.sprite;
            if (t.kind == Kind.Unset || sp != t.sprite) { t.sprite = sp; Resolve(t); }
            if (t.kind == Kind.None) return;

            bool vis = r.enabled && r.gameObject.activeInHierarchy && r.color.a > 0.03f;
            if (t.kind == Kind.Hero)
            {
                // the pixel hero blinks by switching off while it can't be hurt; the clay one stays and goes pale
                bool blink = !r.enabled;
                vis = t.player.IsAlive && r.gameObject.activeInHierarchy;
                if (blink != t.dim) { t.dim = blink; t.puppet.SetTint(blink ? new Color(0.42f, 0.47f, 0.66f) : HeroTint); }
            }
            bool rising = vis && !t.wasVisible;
            t.wasVisible = vis;
            if (t.go != null && t.go.activeSelf != vis) t.go.SetActive(vis);
            if (!vis) { t.hasLast = false; return; }

            Vector3 gp = r.transform.position;
            float rotZ = r.transform.eulerAngles.z;
            Vector3 p = ClaySpace.ToClay(gp);
            switch (t.kind)
            {
                case Kind.Hero: StepHero(t, p); break;

                case Kind.Model:
                {
                    if (rising)
                    {
                        t.puppet.Appear();
                        if (t.enemy != null) fx.Puff(p + Vector3.up * 0.3f, t.size, 8, new Color(0.1f, 0.17f, 0.4f), 5f);
                    }
                    float want = t.yaw;
                    if (t.role.facing == ClayFacing.Spin) { want = -rotZ; t.yaw = want; }
                    else
                    {
                        Vector3 d = Vector3.zero; bool have = false;
                        if (t.role.facing == ClayFacing.Travel && t.hasLast)
                        {
                            d = p - t.last;
                            have = dt > 0f && d.sqrMagnitude > 0.25f * dt * dt;          // moving faster than half a unit a second
                        }
                        if (!have && heroSeen && (t.role.facing == ClayFacing.Player || !t.hasLast)) { d = heroPos - p; have = d.sqrMagnitude > 0.01f; }
                        if (have) want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                        t.yaw = Mathf.LerpAngle(t.yaw, want, 1f - Mathf.Exp(-10f * dt));
                    }
                    t.last = p; t.hasLast = true;
                    float y = t.role.hover * t.puppet.Scale;
                    Quaternion lr = t.role.lean != 0f ? Quaternion.Euler(t.role.lean, 0f, 0f) * leanRot : leanRot;
                    t.go.transform.SetPositionAndRotation(p + Vector3.up * y, lr * Quaternion.Euler(0f, t.yaw + t.role.yaw, 0f));
                    if (t.enemy != null && t.enemy.MaxHits > 1 && t.enemy.HitsLeft != t.lastHits)
                    {
                        t.lastHits = t.enemy.HitsLeft;
                        float lost = 1f - Mathf.Max(0, t.lastHits) / (float)t.enemy.MaxHits;
                        t.puppet.SetTint(Color.Lerp(Color.white, new Color(0.5f, 0.45f, 0.55f), lost * 0.75f));
                    }
                    break;
                }

                case Kind.Token:
                {
                    Vector3 ls = r.transform.lossyScale;
                    float a = r.color.a;
                    float k = ClaySpace.S * (a < 1f ? Mathf.Lerp(0.35f, 1f, a) : 1f);
                    float thick = Mathf.Min(Mathf.Abs(ls.x), Mathf.Abs(ls.y)) * (t.bar ? 0.5f : 1f);
                    t.go.transform.localScale = new Vector3(ls.x * (r.flipX ? -k : k), ls.y * (r.flipY ? -k : k), thick * k);
                    float order = Mathf.Clamp(r.sortingOrder, -40, 40) * 0.004f;
                    if (t.flat)
                        t.go.transform.SetPositionAndRotation(p + Vector3.up * (0.06f + order), Quaternion.Euler(0f, -rotZ, 0f) * Quaternion.Euler(90f, 0f, 0f));
                    else
                    {
                        Quaternion cr = clayCam.transform.rotation;
                        float lift = t.bar ? 1.5f : t.enemy != null ? 0.75f : 0.6f;
                        t.go.transform.SetPositionAndRotation(p + Vector3.up * lift - cr * Vector3.forward * order, cr * Quaternion.Euler(0f, 0f, rotZ));
                    }
                    break;
                }

                case Kind.Pellet:
                {
                    Vector3 at = p + Vector3.up * 1.1f;
                    float ang = rotZ * Mathf.Deg2Rad;
                    var dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    if (t.hasLast && (at - t.last).sqrMagnitude > 1e-4f) dir = (at - t.last).normalized;
                    t.last = at; t.hasLast = true;
                    t.go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir));
                    t.go.transform.localScale = new Vector3(0.55f, 0.55f, 1.5f) * Mathf.Max(0.5f, Mathf.Abs(r.transform.lossyScale.y));
                    if (rising) fx.Muzzle(at);
                    pellets.Add(t);
                    break;
                }

                case Kind.Bullet:
                    t.go.transform.position = p + Vector3.up * 0.9f;
                    t.go.transform.localScale = Vector3.one * (t.size * 2f * 1.15f);
                    break;

                case Kind.Orb:
                    t.go.transform.position = p + Vector3.up * (0.45f + 0.08f * Mathf.Sin(Time.time * 5f + gp.x * 3f));
                    t.go.transform.localScale = Vector3.one * Mathf.Max(0.35f, t.size * 2f);
                    break;

                case Kind.WallFx: if (rising) fx.WallHit(p + Vector3.up * 1f); break;
                case Kind.PopFx: if (rising) fx.Puff(p + Vector3.up * 0.4f, 0.9f, 8, new Color(0.75f, 0.72f, 0.66f), 5f); break;
            }
        }

        private void StepHero(Track t, Vector3 p)
        {
            PlayerController pc = t.player;
            Vector2 aim = pc.AimDirection;
            float yaw = Mathf.Atan2(aim.x, aim.y) * Mathf.Rad2Deg;
            Vector2 v = t.body != null ? t.body.linearVelocity : Vector2.zero;
            bool moving = v.sqrMagnitude > 0.6f, fire = pc.IsShooting;
            if (hitClock > 0f && heroHit != null) t.puppet.Play(heroHit, 8f);
            else if (winClock > 0f && heroWin != null) t.puppet.Play(heroWin, 5f);
            else if (moving) t.puppet.Play(fire && heroRunGun != null ? heroRunGun : heroRun);
            else if (fire && heroShoot != null) t.puppet.Play(heroShoot, 14f);
            else t.puppet.Play(heroIdle, 2f);
            if (winClock > 0f && heroWin != null && !fire && hitClock <= 0f) yaw = 180f;       // turns to face you
            t.go.transform.SetPositionAndRotation(p, leanRot * Quaternion.Euler(0f, yaw, 0f));
            if (!heroSeen) lastStep = p;
            heroPos = p; heroSeen = true;

            if (moving && (p - lastStep).sqrMagnitude > 1.3f)
            {
                lastStep = p; stepLeft = !stepLeft;
                Quaternion stride = Quaternion.LookRotation(new Vector3(v.x, 0f, v.y));
                fx.Footprint(p + stride * new Vector3(stepLeft ? -0.42f : 0.42f, 0f, -0.1f), stride);
            }

            int lives = pc.Lives;
            if (lastLives >= 0 && lives < lastLives)
            {
                t.puppet.Hit(1.5f);
                hitClock = 0.4f;
                fx.Hurt = 1f; fx.Shake += 0.5f;
                if (lives <= 0) fx.HeroBurst(p);
            }
            lastLives = lives;
        }

        // ------------------------------------------------------------------ hits and deaths

        private void OnHurt(Track t)
        {
            if (fx == null || t.src == null) return;
            if (t.puppet != null) t.puppet.Hit();
            Vector3 p = ClaySpace.ToClay(t.src.transform.position);
            Vector3 dir = p - heroPos; dir.y = 0f;
            dir = dir.sqrMagnitude > 0.01f ? dir.normalized : Vector3.forward;
            fx.Hit(p + Vector3.up * 0.8f - dir * (t.size * 0.8f), dir, t.role != null ? t.role.colour : ClayToken.Fg);
        }

        private void OnKilled(Enemy e)
        {
            if (fx == null || e == null) return;
            byEnemy.TryGetValue(e, out Track t);
            Vector3 p = ClaySpace.ToClay(e.transform.position);
            ClayRole role = t != null ? t.role : null;
            fx.Kill(p, t != null ? Mathf.Clamp(t.size, 0.4f, 3.5f) : 0.8f, role != null ? role.colour : ClayToken.Fg, role != null ? role.death : 1);
        }
    }
}
