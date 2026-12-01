using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AntiBacteria.Clay
{
    /// <summary>
    /// The clay test room: one self-contained arena to judge the 3D clay look and feel in play.
    /// It does not touch the real game's rules, save or balance. Built by AntiBacteria > Clay > Build Test Room.
    /// </summary>
    public class ClayTestGame : MonoBehaviour
    {
        [Header("Set by the scene builder")]
        public Material clay;
        public Material floorMat;
        public Material glowMat;
        public Camera cam;
        public Light lamp;
        public Mesh[] heroIdle, heroRun, heroShoot, heroRunGun, corosia, rednoise, loctopus;

        [Header("Feel")]
        public Vector2 half = new Vector2(30f, 16.4f);   // twice the screen each way: the camera follows the hero
        [Range(0f, 55f)] public float tilt = 30f;
        public float heroSpeed = 9f, fireRate = 7f, bulletSpeed = 26f;
        public int enemyTarget = 32;
        [Tooltip("How far the camera looks ahead toward the aim, and how fast it catches up.")]
        public float cameraLead = 2f, cameraSmooth = 5f;
        public int bulletLights = 6;
        public bool screenShake = true, rumble = true;
        [Tooltip("Puppets lean back so the tilted camera sees faces, not the tops of heads.")]
        [Range(0f, 1.5f)] public float lean = 1f;

        // Editor play-tests drive the room through these.
        public static Vector2? TestMove;
        public static Vector3? TestAim;
        public static bool TestFire;
        public static float TestSpeed = 1f;

        private class Enemy
        {
            public int type; public ClayPuppet puppet; public Vector3 pos, dir, dentTilt; public Color tint;
            public float hp, age, dying = -1f, radius, speed, turn, dent;
        }
        private class Bullet { public GameObject go; public Light light; public Vector3 pos, vel; public float life; }

        private static readonly Color[] EnemyColour = { new Color(0.4f, 0.72f, 0.2f), new Color(0.58f, 0.24f, 0.74f), new Color(0.95f, 0.28f, 0.5f) };
        private static readonly float[] EnemyScale = { 0.8f, 0.66f, 1.05f }, EnemyRadius = { 0.85f, 0.6f, 0.9f }, EnemySpeed = { 2.2f, 4.2f, 3f }, EnemyHp = { 2f, 1f, 3f };
        private const float HeroRadius = 0.85f, BaseView = 10.125f;
        private const int MaxHearts = 3;

        private ClayPuppet hero;
        private ClayFx fx;
        private Vector3 heroPos, camTarget, lastStep, aimDir = Vector3.forward;
        private float fireClock, hurtClock, deadClock, slowClock, clearClock, zoom, lampBase;
        private readonly List<Enemy> enemies = new List<Enemy>();
        private readonly List<Bullet> bullets = new List<Bullet>();
        private readonly Stack<Bullet> pool = new Stack<Bullet>();
        private Mesh bulletMesh;
        private Transform world;
        private MaterialPropertyBlock block;
        private MeshRenderer[] heartR;
        private float[] heartPunch;
        private Vignette vig; private Bloom bloom; private ChromaticAberration ca;
        private bool faceted, stepLeft, clearing;
        private int kills, hearts = MaxHearts, wave = 1, toSpawn;
        private static readonly int TintId = Shader.PropertyToID("_Tint"), FacetedId = Shader.PropertyToID("_Faceted");

        private static int WaveSize(int w) => 26 + 10 * w;

        private void Start()
        {
            world = new GameObject("World").transform;
            block = new MaterialPropertyBlock();
            ClayArena.Build(half, world, clay, floorMat);
            bulletMesh = ClayShapes.Blob("Bullet", 0.24f, Vector3.one, new Color(0.15f, 0.6f, 1f), 1f, 0f);
            hero = ClayPuppet.Create("Hero", clay, world);
            hero.Play(heroIdle, 2f);
            fx = ClayFx.Create(world, clay, glowMat, cam, half);
            foreach (var m in new[] { clay, floorMat, glowMat }) m.SetFloat(FacetedId, 0f);

            var vol = FindFirstObjectByType<Volume>();
            if (vol != null) { var prof = vol.profile; prof.TryGet(out vig); prof.TryGet(out bloom); prof.TryGet(out ca); }
            if (lamp != null) lampBase = lamp.intensity;

            var heartMesh = ClayFx.MakeHeart();
            heartR = new MeshRenderer[MaxHearts]; heartPunch = new float[MaxHearts];
            for (int i = 0; i < MaxHearts; i++)
            {
                var go = new GameObject("Heart");
                go.transform.SetParent(cam.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = heartMesh;
                heartR[i] = go.AddComponent<MeshRenderer>();
                heartR[i].sharedMaterial = glowMat; heartR[i].shadowCastingMode = ShadowCastingMode.Off;
            }

            toSpawn = WaveSize(wave);
            for (int i = 0; i < enemyTarget && toSpawn > 0; i++, toSpawn--) Spawn(true);
            ApplyCamera();
        }

        private void OnDestroy() { Time.timeScale = 1f; }

        private void ApplyCamera()
        {
            var rot = Quaternion.Euler(90f - tilt, 0f, 0f);
            cam.orthographic = true;
            cam.orthographicSize = BaseView - zoom;
            // follow the hero, but stop at the wall so the view never leaves the arena
            float viewW = BaseView * cam.aspect, viewD = BaseView / Mathf.Cos(tilt * Mathf.Deg2Rad);
            float limX = Mathf.Max(0f, half.x + 3.5f - viewW), limZ = Mathf.Max(0f, half.y + 3.5f - viewD);
            var t = new Vector3(Mathf.Clamp(camTarget.x, -limX, limX), 0f, Mathf.Clamp(camTarget.z, -limZ, limZ) - 0.35f);
            cam.transform.SetPositionAndRotation(t - rot * Vector3.forward * 40f, rot);
            if (fx != null && screenShake && fx.Shake > 0.003f)
                cam.transform.position += (cam.transform.right * Random.Range(-1f, 1f) + cam.transform.up * Random.Range(-1f, 1f)) * (fx.Shake * 0.45f);
            cam.nearClipPlane = 1f; cam.farClipPlane = 120f;
            if (lamp != null) lamp.transform.position = new Vector3(t.x, 17f, t.z + 1.85f);   // the lamp's pool of light travels with the view
        }

        private void Rumble(float strength, float seconds)
        {
            if (!rumble || !Rewired.ReInput.isReady || !AntiBacteria.Input.GameInput.UsingGamepad) return;
            var p = Rewired.ReInput.players.GetPlayer(AntiBacteria.Input.InputActions.PlayerName);
            if (p == null) return;
            p.SetVibration(0, strength, seconds); p.SetVibration(1, strength * 0.6f, seconds);
        }

        private int Alive() { int n = 0; foreach (var e in enemies) if (e.dying < 0f) n++; return n; }

        private void Update()
        {
            float real = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            slowClock -= real;                                                   // slow motion and a push-in on the big moments
            Time.timeScale = (slowClock > 0f ? 0.25f : 1f) * TestSpeed;
            zoom = Mathf.MoveTowards(zoom, slowClock > 0f ? 0.9f : 0f, real * 3.5f);
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (fx.Freeze > 0f) { fx.Freeze -= real; ApplyCamera(); return; }   // hit-stop: a held frame on every kill
            var kb = Keyboard.current; var mouse = Mouse.current;
            bool rewired = AntiBacteria.Input.GameInput.IsReady;

            if (kb != null)
            {
                if (kb.leftBracketKey.wasPressedThisFrame) tilt = Mathf.Max(0f, tilt - 5f);
                if (kb.rightBracketKey.wasPressedThisFrame) tilt = Mathf.Min(55f, tilt + 5f);
                if (kb.fKey.wasPressedThisFrame)
                {
                    faceted = !faceted;
                    foreach (var m in new[] { clay, floorMat, glowMat }) m.SetFloat(FacetedId, faceted ? 1f : 0f);
                }
            }

            // ---- hero: move, aim, shoot ----
            bool alive = deadClock <= 0f;
            var leanRot = Quaternion.Euler(Mathf.Max(0f, 55f - tilt) * lean, 0f, 0f);
            if (alive)
            {
                Vector2 move = rewired ? AntiBacteria.Input.GameInput.Move : Vector2.zero;
                if (!rewired && kb != null)
                    move = Vector2.ClampMagnitude(new Vector2((kb.dKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed ? 1f : 0f), (kb.wKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed ? 1f : 0f)), 1f);
                if (TestMove.HasValue) move = TestMove.Value;
                heroPos += new Vector3(move.x, 0f, move.y) * (heroSpeed * dt);
                heroPos.x = Mathf.Clamp(heroPos.x, -half.x + 1.1f, half.x - 1.1f);
                heroPos.z = Mathf.Clamp(heroPos.z, -half.y + 1.1f, half.y - 1.1f);

                Vector3 aimPoint = heroPos + aimDir * 6f;
                if (TestAim.HasValue) aimPoint = TestAim.Value;
                else if (rewired && AntiBacteria.Input.GameInput.UsingGamepad)
                {
                    Vector2 stick = AntiBacteria.Input.GameInput.AimStick;
                    if (stick.magnitude > AntiBacteria.Input.GameInput.AimDeadZone) aimPoint = heroPos + new Vector3(stick.x, 0f, stick.y).normalized * 6f;
                }
                else
                {
                    Vector2 sp = rewired ? AntiBacteria.Input.GameInput.MouseScreenPosition : (mouse != null ? mouse.position.ReadValue() : Vector2.zero);
                    var ray = cam.ScreenPointToRay(sp);
                    if (Mathf.Abs(ray.direction.y) > 1e-4f) { float k = (1.4f - ray.origin.y) / ray.direction.y; aimPoint = ray.origin + ray.direction * k; }
                }
                var to = aimPoint - heroPos; to.y = 0f;
                if (to.sqrMagnitude > 0.05f) aimDir = to.normalized;
                var heroRot = Quaternion.LookRotation(aimDir);

                bool fire = TestFire || (rewired && AntiBacteria.Input.GameInput.FireHeld) || (mouse != null && mouse.leftButton.isPressed) || (kb != null && kb.spaceKey.isPressed);
                fireClock -= dt;
                if (fire && fireClock <= 0f)
                {
                    fireClock = 1f / fireRate;
                    var muzzle = heroPos + heroRot * new Vector3(-0.72f, 1.5f, 1.9f);
                    var d = aimPoint - muzzle; d.y = 0f;
                    Shoot(muzzle, d.sqrMagnitude > 4f ? d.normalized : aimDir);
                }
                bool moving = move.sqrMagnitude > 0.04f;
                if (moving) hero.Play(fire ? heroRunGun : heroRun);
                else if (fire) hero.Play(heroShoot, fireRate * 2f);
                else hero.Play(heroIdle, 2f);
                hero.transform.SetPositionAndRotation(heroPos, leanRot * heroRot);
                if (moving && (heroPos - lastStep).sqrMagnitude > 1.3f)                            // one print per real step, none when pushing a wall
                {
                    var stride = Quaternion.LookRotation(new Vector3(move.x, 0f, move.y));
                    lastStep = heroPos; stepLeft = !stepLeft;
                    fx.Footprint(heroPos + stride * new Vector3(stepLeft ? -0.42f : 0.42f, 0f, -0.1f), stride);
                }
                // blinks while it can't be hurt again
                hero.SetTint(hurtClock > 0f && Mathf.Repeat(hurtClock, 0.16f) > 0.08f ? new Color(1.7f, 1f, 1f) : Color.white);
            }
            else
            {
                deadClock -= dt;
                if (deadClock <= 0f) Respawn();
            }
            hurtClock -= dt;
            camTarget = Vector3.Lerp(camTarget, heroPos + aimDir * cameraLead, 1f - Mathf.Exp(-cameraSmooth * dt));
            ApplyCamera();

            // ---- bullets ----
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                var b = bullets[i];
                b.pos += b.vel * dt; b.life -= dt;
                bool wall = Mathf.Abs(b.pos.x) > half.x - 0.2f || Mathf.Abs(b.pos.z) > half.y - 0.2f;
                bool dead = b.life <= 0f || wall;
                if (wall) fx.WallHit(b.pos);
                for (int e = 0; e < enemies.Count && !dead; e++)
                {
                    var en = enemies[e];
                    if (en.dying >= 0f) continue;
                    float dx = en.pos.x - b.pos.x, dz = en.pos.z - b.pos.z, rr = en.radius + 0.25f;
                    if (dx * dx + dz * dz > rr * rr) continue;
                    dead = true; en.hp -= 1f; en.puppet.Hit(); en.dent += 1f;
                    en.puppet.SetTint(en.tint * (1f - 0.13f * en.dent));                            // each hit leaves it darker and more lopsided
                    var push = new Vector3(b.vel.x, 0f, b.vel.z).normalized;
                    fx.Hit(b.pos, push, EnemyColour[en.type]);
                    en.pos += push * 0.25f;
                    if (en.hp <= 0f)
                    {
                        en.dying = 0f; kills++;
                        if (toSpawn == 0 && Alive() == 0) slowClock = 0.6f;                           // the last one of the room goes in slow motion
                    }
                }
                if (dead) { b.go.SetActive(false); pool.Push(b); bullets.RemoveAt(i); }
                else b.go.transform.position = b.pos;
            }
            for (int i = 0; i < bullets.Count; i++) bullets[i].light.enabled = i >= bullets.Count - bulletLights;

            // ---- enemies ----
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var en = enemies[i];
                en.age += dt;
                if (en.dying >= 0f)
                {
                    en.dying += dt;
                    float sq = Mathf.Floor(en.dying * 24f) / 24f;
                    var squash = en.type == 2
                        ? new Vector3(1f + sq * 2.4f + 0.08f * Mathf.Sin(sq * 70f), Mathf.Max(0.18f, 1f - sq * 3.4f), 1f + sq * 2.4f)   // Loctopus sags and wobbles like a leaking balloon
                        : new Vector3(1f + sq * 7f, Mathf.Max(0.12f, 1f - sq * 10f), 1f + sq * 7f);                                   // the others squash flat in two held frames
                    en.puppet.transform.localScale = Vector3.Scale(en.puppet.transform.localScale, squash);
                    if (en.dying > (en.type == 2 ? 0.24f : 0.1f))
                    {
                        fx.Kill(en.pos, en.radius, EnemyColour[en.type], en.type);
                        Rumble(0.3f, 0.07f);
                        Destroy(en.puppet.gameObject); enemies.RemoveAt(i);
                    }
                    continue;
                }
                var toHero = heroPos - en.pos; toHero.y = 0f; float dist = toHero.magnitude;
                if (en.type == 0 || !alive)
                {
                    en.dir = Quaternion.Euler(0f, en.turn * dt, 0f) * en.dir;                      // drifts round the arena
                    if (Mathf.Abs(en.pos.x) > half.x - 1.6f) en.dir.x = -Mathf.Sign(en.pos.x) * Mathf.Abs(en.dir.x);
                    if (Mathf.Abs(en.pos.z) > half.y - 1.6f) en.dir.z = -Mathf.Sign(en.pos.z) * Mathf.Abs(en.dir.z);
                }
                else if (dist > 0.01f) en.dir = Vector3.RotateTowards(en.dir, toHero / dist, 3f * dt, 0f);
                en.pos += en.dir * (en.speed * dt);
                for (int j = 0; j < enemies.Count; j++)                                            // keep them from stacking
                {
                    if (j == i || enemies[j].dying >= 0f) continue;
                    var away = en.pos - enemies[j].pos; away.y = 0f; float need = en.radius + enemies[j].radius, m = away.magnitude;
                    if (m < need && m > 0.001f) en.pos += away / m * ((need - m) * 0.5f);
                }
                en.pos.x = Mathf.Clamp(en.pos.x, -half.x + 1f, half.x - 1f);
                en.pos.z = Mathf.Clamp(en.pos.z, -half.y + 1f, half.y - 1f);
                if (alive && dist < en.radius + HeroRadius)
                {
                    en.pos -= toHero.normalized * 0.6f;
                    if (hurtClock <= 0f) Hurt();
                }
                float y = en.type == 2 ? 0.25f + 0.15f * Mathf.Sin(en.age * 3f) : 0f;
                var face = en.type == 0 ? Quaternion.Euler(0f, 180f + 45f * Mathf.Sin(en.age * 1.4f + en.turn), 0f) : Quaternion.LookRotation(en.dir);
                en.puppet.transform.SetPositionAndRotation(new Vector3(en.pos.x, y, en.pos.z), leanRot * face * Quaternion.Euler(en.dentTilt * en.dent));
            }

            // ---- rooms: clear one, the floor is wiped, the next comes in ----
            while (!clearing && toSpawn > 0 && enemies.Count < enemyTarget) { Spawn(false); toSpawn--; }
            if (!clearing && toSpawn == 0 && enemies.Count == 0) { clearing = true; clearClock = 0f; }
            if (clearing)
            {
                float before = clearClock; clearClock += real;
                if (before < 0.9f && clearClock >= 0.9f) fx.Wipe();
                if (clearClock > 2.6f) { clearing = false; wave++; toSpawn = WaveSize(wave); }
            }

            fx.Tick(dt, alive ? heroPos : heroPos + Vector3.up * 999f);

            // ---- the screen reacts: kills pulse the light, a hit pulses red ----
            if (bloom != null) bloom.intensity.value = 1.5f + fx.Pulse * 0.8f;
            if (vig != null) { vig.intensity.value = 0.3f + fx.Hurt * 0.2f; vig.color.value = Color.Lerp(Color.black, new Color(0.6f, 0f, 0.04f), fx.Hurt); }
            if (ca != null) ca.intensity.value = fx.Hurt * 0.8f;
            if (lamp != null) lamp.intensity = lampBase * (1f + fx.Pulse * 0.18f);
            float w = (BaseView - zoom) * cam.aspect;
            for (int i = 0; i < MaxHearts; i++)
            {
                heartPunch[i] = Mathf.MoveTowards(heartPunch[i], 0f, real * 4f);
                var t = heartR[i].transform;
                t.localPosition = new Vector3(-w + 1.3f + i * 1.25f, BaseView - zoom - 1.15f, 4f);
                t.localScale = Vector3.one * (0.5f * (1f + 0.6f * heartPunch[i]));
                block.SetColor(TintId, i < hearts ? new Color(1f, 0.13f, 0.22f) : new Color(0.09f, 0.06f, 0.1f));
                heartR[i].SetPropertyBlock(block);
            }
        }

        private void Hurt()
        {
            hurtClock = 1.1f; hearts--;
            heartPunch[Mathf.Clamp(hearts, 0, MaxHearts - 1)] = 1f;
            hero.Hit(1.4f);
            fx.Hurt = 1f; fx.Shake = Mathf.Min(0.8f, fx.Shake + 0.5f);
            Rumble(0.8f, 0.2f);
            if (hearts > 0) return;
            fx.HeroBurst(heroPos); Rumble(1f, 0.4f);                                                // out of hearts: the hero is squashed too
            hero.gameObject.SetActive(false);
            deadClock = 1.4f; slowClock = 0.5f;
        }

        private void Respawn()
        {
            hearts = MaxHearts; hurtClock = 2.2f;
            hero.gameObject.SetActive(true); hero.Appear();
            fx.Puff(heroPos, 1f, 12, new Color(0.97f, 0.91f, 0.8f), 6f);
            foreach (var en in enemies)                                                              // give it room to breathe
            {
                var away = en.pos - heroPos; away.y = 0f;
                if (away.sqrMagnitude < 49f) en.pos += (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.right) * 6f;
            }
        }

        private void Spawn(bool anywhere)
        {
            int type = Random.Range(0, 3);
            var en = new Enemy { type = type, hp = EnemyHp[type], radius = EnemyRadius[type], speed = EnemySpeed[type] * Random.Range(0.85f, 1.15f), turn = Random.Range(-40f, 40f) };
            for (int tries = 0; tries < 20; tries++)
            {
                if (anywhere) en.pos = new Vector3(Random.Range(-half.x + 2f, half.x - 2f), 0f, Random.Range(-half.y + 2f, half.y - 2f));
                else
                {
                    // new ones walk in from just outside the view
                    float ang = Random.Range(0f, Mathf.PI * 2f);
                    en.pos = heroPos + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Random.Range(21f, 27f);
                    en.pos.x = Mathf.Clamp(en.pos.x, -half.x + 1.6f, half.x - 1.6f);
                    en.pos.z = Mathf.Clamp(en.pos.z, -half.y + 1.6f, half.y - 1.6f);
                }
                var d = en.pos - heroPos;
                if (anywhere ? d.sqrMagnitude > 64f : (Mathf.Abs(d.x) > 20f || Mathf.Abs(d.z) > 13.5f)) break;
            }
            float a = Random.Range(0f, Mathf.PI * 2f);
            en.dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            en.dentTilt = new Vector3(Random.Range(-9f, 9f), 0f, Random.Range(-9f, 9f));
            en.tint = Color.Lerp(Color.white, new Color(Random.Range(0.85f, 1.1f), Random.Range(0.85f, 1.1f), Random.Range(0.85f, 1.1f)), 0.8f);   // no two lumps of clay match
            en.puppet = ClayPuppet.Create(type == 0 ? "BlueCorosia" : type == 1 ? "RedNoise" : "Loctopus", clay, world);
            en.puppet.Scale = EnemyScale[type] * Random.Range(0.92f, 1.08f);
            en.puppet.Play(type == 0 ? corosia : type == 1 ? rednoise : loctopus, type == 1 ? 10f : 6f);
            en.puppet.SetTint(en.tint);
            en.puppet.transform.position = en.pos;
            en.puppet.Pop(1.5f);
            if (!anywhere) { en.puppet.Appear(); fx.Puff(en.pos, en.radius, 8, new Color(0.1f, 0.17f, 0.4f), 5f); }
            enemies.Add(en);
        }

        private void Shoot(Vector3 from, Vector3 dir)
        {
            Bullet b;
            if (pool.Count > 0) b = pool.Pop();
            else
            {
                b = new Bullet { go = new GameObject("Shot") };
                b.go.transform.SetParent(world, false);
                b.go.AddComponent<MeshFilter>().sharedMesh = bulletMesh;
                var r = b.go.AddComponent<MeshRenderer>();
                r.sharedMaterial = glowMat; r.shadowCastingMode = ShadowCastingMode.Off;
                b.light = b.go.AddComponent<Light>();
                b.light.type = LightType.Point; b.light.color = new Color(0.4f, 0.8f, 1f); b.light.intensity = 6f; b.light.range = 6.5f; b.light.shadows = LightShadows.None;
            }
            b.pos = from; b.vel = dir * bulletSpeed; b.life = 1.6f;
            b.go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(dir));
            b.go.transform.localScale = new Vector3(0.55f, 0.55f, 1.5f);          // a pellet stretched by its speed
            b.go.SetActive(true);
            fx.Muzzle(from);
            bullets.Add(b);
            hero.Pop(0.35f);
        }

        private void OnGUI()
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 55) };
            style.normal.textColor = new Color(0.85f, 0.9f, 1f, 0.8f);
            GUI.Label(new Rect(16, Screen.height - style.fontSize * 2.2f, Screen.width, style.fontSize * 2f),
                "Clay test room   ·   Move: WASD / left stick   ·   Aim: mouse / right stick   ·   Fire: hold   ·   [ ] camera tilt " + tilt.ToString("0") + "°   ·   F: " + (faceted ? "faceted" : "smooth")
                + "   ·   Room " + wave + "   ·   Squashed: " + kills + "   ·   Orbs: " + (fx != null ? fx.Orbs : 0), style);
            if (clearing && clearClock > 0.25f && clearClock < 2.4f)
            {
                var big = new GUIStyle(GUI.skin.label) { fontSize = Screen.height / 9, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                big.normal.textColor = new Color(1f, 0.74f, 0.3f, 0.95f);
                GUI.Label(new Rect(0, Screen.height * 0.12f, Screen.width, Screen.height * 0.2f), "ROOM CLEARED", big);
            }
        }
    }
}
