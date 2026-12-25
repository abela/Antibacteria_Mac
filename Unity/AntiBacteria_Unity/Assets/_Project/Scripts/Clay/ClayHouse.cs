using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AntiBacteria.Clay
{
    /// <summary>
    /// The main menu's set: the hero's clay living room. He sits on the couch with a mug, his blasters around him,
    /// the cushion of the friend they took beside him. Every time a game is started from the menu he puts the mug
    /// down, hops off the couch with a blaster and runs out of the front door; the screen fades and the level loads.
    /// Walls, floor and rug are shaped here in code; the furniture and his poses are baked models
    /// (Steam/KeyArt3D/tools/house.py and bake_all.py). The back wall is at +Z. While he sits he is at ease and moves
    /// smoothly and little (breathing, a blink, now and then the mug: ClayArm and the puppet's own transform); his exit
    /// is stop-motion like the game.
    /// </summary>
    public class ClayHouse : MonoBehaviour
    {
        // ---- layout, in clay units from the middle of the room's floor ----
        private const float WallZ = 5f, WallTop = 15f, FloorFront = -26f, SideX = 28f;
        // the camera stands to the left of the room and looks across it (Giorgi, 1 Dec 2026: a diagonal view, not side on)
        private const float CamYaw = 18f, CamPitch = 12f;
        private const float DoorX = -6.1f, DoorHalf = 1.83f, DoorTop = 5f, DoorScale = 2f;
        private const float HeroScale = 1.5f, WarmLight = 24f;
        private static readonly Vector3 CouchAt = new Vector3(6.4f, 0f, 2.95f);
        private static readonly Vector3 Seat = new Vector3(5.2f, 0.67f, SeatZ);        // the puppet's own origin is at its feet
        // at rest (Giorgi, 2 Dec 2026: "he has no chill"): he leans back into the cushions and does very little
        private const float SeatZ = 2.3f, Lean = 9f;           // degrees he leans back
        private const float SipEvery = 32f, SipAt = 14f;       // seconds: one sip of the mug per loop
        private const float MugRest = -0.35f;                  // where he holds the mug between sips: lower than baked, clear of his smile
        private static readonly Vector3 Stand = new Vector3(5.3f, 0f, -0.35f);
        private static readonly Color HeroTint = new Color(0.8f, 0.78f, 0.76f);

        // ---- the exit, in seconds from the moment a game is started ----
        private const float TUp = 0.22f, TLand = 0.5f, TReady = 0.62f, TRun = 0.9f, TDoor = 1.2f, TFade = 2.0f, TGone = 2.45f;

        private ClayLibrary lib;
        private ClayPuppet hero;
        private Transform door, mug, seatGun;
        private GameObject daylight;
        private Light warm, cool, outside;
        private Mesh[] up0, up1, ready0, ready1, run;
        private ClayArm armOpen, armLid, armShut;                         // the sitting meshes, by his eyelids: at rest, half shut, shut
        private float clock, leave = -1f, yaw = 180f, leanFrom;
        private bool landed, fading, gone, sits;
        private System.Action onGone;
        private readonly List<CanvasGroup> screens = new List<CanvasGroup>();
        private Vector3[] path; private float pathLength;
        // the opening film borrows the room for its last three panels (ClayIntro): 0 = not filming
        private int beat;
        private ClayPuppet buddy;
        private readonly List<ClayPuppet> mob = new List<ClayPuppet>();

        public bool Leaving => leave >= 0f;

        public static ClayHouse Build(Transform parent, ClayLibrary lib)
        {
            var go = new GameObject("House");
            go.transform.SetParent(parent, false);
            var h = go.AddComponent<ClayHouse>();
            h.lib = lib;
            h.Room();
            h.Furniture();
            h.Hero();
            return h;
        }

        // ------------------------------------------------------------------ the room

        private delegate void Shade(float u, float v, out float push, out Color colour, out float occlusion);

        /// <summary>A hand-pressed sheet of clay: a grid from o along du and dv, seen from the side Cross(dv, du) points to.</summary>
        private static void Sheet(ClayShapes.Builder b, Vector3 o, Vector3 du, Vector3 dv, float lenU, float lenV, float step, Shade shade, float sheen = 0.14f, float glow = 0f)
        {
            int nu = Mathf.Max(1, Mathf.CeilToInt(lenU / step)), nv = Mathf.Max(1, Mathf.CeilToInt(lenV / step));
            Vector3 nrm = Vector3.Cross(dv, du).normalized;
            int b0 = b.v.Count;
            for (int j = 0; j <= nv; j++)
                for (int i = 0; i <= nu; i++)
                {
                    float u = lenU * i / nu, v = lenV * j / nv;
                    shade(u, v, out float push, out Color col, out float occ);
                    b.v.Add(o + du * u + dv * v + nrm * push);
                    b.c.Add(ClayShapes.Enc(col, occ));
                    b.uv.Add(new Vector2(glow, sheen));
                }
            for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    int p = b0 + j * (nu + 1) + i, q = p + nu + 1;
                    b.t.Add(p); b.t.Add(q); b.t.Add(p + 1); b.t.Add(p + 1); b.t.Add(q); b.t.Add(q + 1);
                }
        }

        /// <summary>A rolled strip of clay from a to c (skirting, the rail along the wall).</summary>
        private static void Roll(ClayShapes.Builder b, Vector3 a, Vector3 c, float radius, Color colour, float seed)
        {
            Vector3 axis = (c - a).normalized;
            Vector3 n1 = Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right;
            n1 = (n1 - axis * Vector3.Dot(n1, axis)).normalized;
            Vector3 n2 = Vector3.Cross(axis, n1);
            const int K = 8;
            int rings = Mathf.Max(1, Mathf.CeilToInt((c - a).magnitude / 0.7f));
            int b0 = b.v.Count;
            for (int s = 0; s <= rings; s++)
            {
                Vector3 at = Vector3.Lerp(a, c, (float)s / rings);
                for (int k = 0; k <= K; k++)
                {
                    float th = 2f * Mathf.PI * k / K;
                    float r = radius * (1f + 0.22f * (Mathf.PerlinNoise(s * 0.9f + seed, (k % K) * 1.7f + seed) - 0.5f));
                    Vector3 d = n1 * Mathf.Cos(th) + n2 * Mathf.Sin(th);
                    b.v.Add(at + d * r);
                    b.c.Add(ClayShapes.Enc(colour, Mathf.Lerp(0.6f, 1f, d.y * 0.5f + 0.5f)));
                    b.uv.Add(new Vector2(0f, 0.2f));
                }
            }
            for (int s = 0; s < rings; s++)
                for (int k = 0; k < K; k++)
                {
                    int p = b0 + s * (K + 1) + k, q = p + K + 1;
                    b.t.Add(p); b.t.Add(p + 1); b.t.Add(q); b.t.Add(p + 1); b.t.Add(q + 1); b.t.Add(q);
                }
        }

        private GameObject Piece(string name, ClayShapes.Builder b, Material mat, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = b.ToMesh(name, true);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        private void Room()
        {
            var rng = new System.Random(11);
            float R() => (float)rng.NextDouble();

            // ---- floorboards, running away from the camera ----
            var fb = new ClayShapes.Builder();
            const float board = 1.7f;
            for (float x = -SideX; x < SideX; x += board)
            {
                float tone = R(), bx = x;
                var col = Color.Lerp(new Color(0.085f, 0.04f, 0.03f), new Color(0.14f, 0.07f, 0.045f), tone);
                Sheet(fb, new Vector3(x, 0f, FloorFront), Vector3.right, Vector3.forward, board - 0.04f, WallZ - FloorFront, 0.85f,
                    (float u, float v, out float push, out Color c, out float occ) =>
                    {
                        float edge = Mathf.Min(u, board - 0.04f - u) < 0.05f ? 1f : 0f;
                        push = -0.07f * edge + 0.06f * (Mathf.PerlinNoise(bx * 0.7f + u, v * 0.35f + 3f) - 0.5f);
                        c = col * (0.85f + 0.3f * Mathf.PerlinNoise(bx + 20f, v * 0.25f));
                        occ = Mathf.Lerp(1f, 0.5f, edge) * Mathf.Lerp(0.55f, 1f, Mathf.InverseLerp(WallZ - FloorFront, WallZ - FloorFront - 1.4f, v));
                    }, 0.22f);
            }
            Piece("Floor", fb, lib.clay, false);

            // ---- the back wall: panelling below the rail, striped paper above, a hole for the door ----
            var wb = new ClayShapes.Builder();
            const float rail = 2.7f;
            Shade paper(float x0, float y0) => (float u, float v, out float push, out Color c, out float occ) =>
            {
                float x = x0 + u, y = y0 + v;
                push = 0.09f * (Mathf.PerlinNoise(x * 0.45f + 7f, y * 0.45f + 2f) - 0.5f);
                if (y < rail)
                {
                    float groove = Mathf.Abs(Mathf.Repeat(x, 1.5f) - 0.75f) > 0.6f ? 1f : 0f;
                    c = new Color(0.05f, 0.03f, 0.04f) * (0.85f + 0.3f * Mathf.PerlinNoise(x * 0.3f, y * 1.2f));
                    push -= 0.05f * groove;
                    occ = Mathf.Lerp(1f, 0.6f, groove) * Mathf.Lerp(0.5f, 1f, Mathf.InverseLerp(0f, 1.2f, y));
                }
                else
                {
                    float stripe = Mathf.Repeat(x, 2f) < 1f ? 1f : 0f;
                    c = Color.Lerp(new Color(0.03f, 0.062f, 0.125f), new Color(0.042f, 0.085f, 0.16f), stripe) * (0.9f + 0.2f * Mathf.PerlinNoise(x * 0.25f + 9f, y * 0.25f));
                    occ = Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(5.5f, WallTop, y));
                }
            };
            float dl = DoorX - DoorHalf, dr = DoorX + DoorHalf;
            Sheet(wb, new Vector3(-SideX, 0f, WallZ), Vector3.right, Vector3.up, dl + SideX, WallTop, 0.5f, paper(-SideX, 0f));
            Sheet(wb, new Vector3(dr, 0f, WallZ), Vector3.right, Vector3.up, SideX - dr, WallTop, 0.5f, paper(dr, 0f));
            Sheet(wb, new Vector3(dl, DoorTop, WallZ), Vector3.right, Vector3.up, dr - dl, WallTop - DoorTop, 0.5f, paper(dl, DoorTop));
            // the side walls (seen only on very wide screens)
            Shade side = (float u, float v, out float push, out Color c, out float occ) =>
            {
                push = 0.09f * (Mathf.PerlinNoise(u * 0.45f, v * 0.45f) - 0.5f);
                c = v < rail ? new Color(0.045f, 0.027f, 0.036f) : new Color(0.03f, 0.06f, 0.12f);
                occ = Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(5.5f, WallTop, v));
            };
            Sheet(wb, new Vector3(-SideX, 0f, FloorFront), Vector3.forward, Vector3.up, WallZ - FloorFront, WallTop, 0.9f, side);
            Sheet(wb, new Vector3(SideX, 0f, WallZ), Vector3.back, Vector3.up, WallZ - FloorFront, WallTop, 0.9f, side);
            Piece("Walls", wb, lib.clay, false);

            var rb = new ClayShapes.Builder();
            var wood = new Color(0.085f, 0.048f, 0.04f);
            float z = WallZ - 0.12f;
            Roll(rb, new Vector3(-SideX, rail, z), new Vector3(dl - 0.35f, rail, z), 0.17f, wood, 1f);
            Roll(rb, new Vector3(dr + 0.35f, rail, z), new Vector3(SideX, rail, z), 0.17f, wood, 2f);
            Roll(rb, new Vector3(-SideX, 0.2f, z), new Vector3(dl - 0.35f, 0.2f, z), 0.24f, wood, 3f);
            Roll(rb, new Vector3(dr + 0.35f, 0.2f, z), new Vector3(SideX, 0.2f, z), 0.24f, wood, 4f);
            Piece("Rails", rb, lib.clay, true);

            // ---- outside the door: the light of the big lamp over the slide ----
            var ob = new ClayShapes.Builder();
            Sheet(ob, new Vector3(dl - 0.7f, -0.4f, WallZ + 0.5f), Vector3.right, Vector3.up, 2f * DoorHalf + 1.4f, DoorTop + 2f, 1.5f,
                (float u, float v, out float push, out Color c, out float occ) =>
                {
                    push = 0f; occ = 1f;
                    c = Color.Lerp(new Color(0.5f, 0.78f, 1f), new Color(0.2f, 0.42f, 0.9f), Mathf.InverseLerp(1.5f, DoorTop + 2f, v));
                }, 0f, 1f);
            daylight = Piece("Outside", ob, lib.glow != null ? lib.glow : lib.clay, false);
            daylight.SetActive(false);                                             // nothing shows round the edges of the shut door

            // ---- a rug under his feet ----
            var gb = new ClayShapes.Builder();
            Color[] band = { new Color(0.2f, 0.045f, 0.06f), new Color(0.2f, 0.045f, 0.06f), new Color(0.42f, 0.33f, 0.2f), new Color(0.04f, 0.17f, 0.2f), new Color(0.04f, 0.17f, 0.2f),
                new Color(0.42f, 0.33f, 0.2f), new Color(0.2f, 0.045f, 0.06f), new Color(0.13f, 0.03f, 0.045f) };
            const int seg = 44; int rings = band.Length;
            var centre = new Vector3(2.6f, 0.05f, 0.1f);
            for (int j = 0; j <= rings; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = 2f * Mathf.PI * i / seg, r = (float)j / rings;
                    r *= 1f + 0.035f * Mathf.Sin(a * 7f + 1f);
                    var p = centre + new Vector3(Mathf.Cos(a) * 5.6f * r, 0.05f * (Mathf.PerlinNoise(a * 3f, r * 5f) - 0.5f) - (j == rings ? 0.05f : 0f), Mathf.Sin(a) * 2.5f * r);
                    gb.v.Add(p);
                    gb.c.Add(ClayShapes.Enc(band[Mathf.Min(j, rings - 1)], j == rings ? 0.6f : 1f));
                    gb.uv.Add(new Vector2(0f, 0.06f));
                }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int p = j * (seg + 1) + i, q = p + seg + 1;
                    gb.t.Add(p); gb.t.Add(p + 1); gb.t.Add(q); gb.t.Add(p + 1); gb.t.Add(q + 1); gb.t.Add(q);
                }
            Piece("Rug", gb, lib.clay, false);
        }

        // ------------------------------------------------------------------ furniture and props

        private Transform Prop(string clip, Vector3 at, Quaternion rot, float scale, bool shadows = true)
        {
            var go = new GameObject(clip);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = at; go.transform.localRotation = rot; go.transform.localScale = Vector3.one * scale;
            Mesh[] m = lib.Get(clip);
            if (m != null)
            {
                go.AddComponent<MeshFilter>().sharedMesh = m[0];
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = lib.clay;
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            return go.transform;
        }

        private void Furniture()
        {
            Quaternion facing = Quaternion.Euler(0f, 180f, 0f);                   // the models' fronts are +Z; the camera is at -Z
            float wall = WallZ - 0.06f;
            Prop("couch", CouchAt, facing, 1.6f);
            Prop("cushion", CouchAt + new Vector3(2.45f, 1.32f, -0.7f), Quaternion.Euler(4f, 20f, -9f), 1.5f);
            Tint(Prop("lamp", new Vector3(10.95f, 0f, 3.7f), Quaternion.identity, 1.4f), 0.62f);
            Prop("frame", new Vector3(5.2f, 5.3f, wall), facing, 1.2f);
            Transform rack = Prop("rack", new Vector3(8.35f, 6.15f, wall), facing, 1.3f);
            Prop("gunlong", rack.localPosition + new Vector3(-0.9f, 1.82f, -0.34f), Quaternion.Euler(0f, 90f, 0f), HeroScale);
            Prop("gunfat", rack.localPosition + new Vector3(-0.45f, 0.93f, -0.36f), Quaternion.Euler(0f, 90f, 0f), HeroScale);
            Prop("gunfat", new Vector3(9.3f, 0.3f, -1.3f), Quaternion.Euler(0f, 250f, 0f) * Quaternion.Euler(0f, 0f, 90f), HeroScale);   // one more on the floor
            Tint(Prop("window", new Vector3(-10.2f, 3.6f, wall), facing, 1.3f, false), 0.85f);
            Prop("doorframe", new Vector3(DoorX, 0f, wall), facing, DoorScale);
            door = Prop("door", new Vector3(DoorX - DoorHalf, 0f, WallZ - 0.1f), facing, DoorScale);
            // the blaster he takes lies on the seat by his hand; the mug waits out of sight until he puts it down
            seatGun = Prop("gun", CouchAt + new Vector3(0.6f, 1.62f, -0.65f), Quaternion.Euler(0f, 135f, 0f) * Quaternion.Euler(0f, 0f, 90f), HeroScale);
            mug = Prop("mug", CouchAt + new Vector3(-3.25f, 2.72f, -0.55f), Quaternion.Euler(0f, 150f, 0f), HeroScale);
            mug.gameObject.SetActive(false);
        }

        private static void Tint(Transform prop, float brightness)
        {
            var r = prop.GetComponent<MeshRenderer>();
            if (r == null) return;
            var block = new MaterialPropertyBlock();
            block.SetColor("_Tint", new Color(brightness, brightness, brightness, 1f));
            r.SetPropertyBlock(block);
        }

        private void Hero()
        {
            Mesh[] One(string clip, int frame = 0)
            {
                Mesh[] m = lib.Get(clip);
                return m != null && frame < m.Length ? new[] { m[frame] } : null;
            }
            ClayArm Arm(string clip, int frame = 0)
            {
                Mesh[] m = lib.Get(clip);
                return m != null && frame < m.Length ? new ClayArm(m[frame]) : null;
            }
            Mesh[] idle = lib.Get("hero_idle");
            armOpen = Arm("hero_sit") ?? (idle != null ? new ClayArm(idle[0], false) : null);     // no sitting models: he stands, still
            armLid = Arm("hero_lid") ?? armOpen; armShut = Arm("hero_blink") ?? armOpen;
            up0 = One("hero_up") ?? idle; up1 = One("hero_up", 1) ?? idle;
            ready0 = One("hero_ready") ?? idle; ready1 = One("hero_ready", 1) ?? idle;
            run = lib.Get("hero_run") ?? idle;
            if (armOpen == null) return;
            hero = ClayPuppet.Create("Hero", lib.clay, transform);
            hero.Scale = HeroScale;
            hero.SetTint(HeroTint);
            hero.Play(armOpen.Frames, 1f);
            sits = lib.Get("hero_sit") != null;
            hero.transform.localPosition = sits ? Seat : Stand;
            hero.transform.localRotation = Quaternion.Euler(sits ? -Lean : 0f, yaw, 0f);
            path = new[] { Stand, new Vector3(DoorX + 0.35f, 0f, 3.3f), new Vector3(DoorX, 0f, WallZ + 3.4f) };
            for (int i = 1; i < path.Length; i++) pathLength += (path[i] - path[i - 1]).magnitude;
        }

        // ------------------------------------------------------------------ light and camera

        /// <summary>The set's own lights: his lamp (warm), the window (cool) and the lamp over the slide outside the door.</summary>
        public void SetLights(Light key, Light slideLamp)
        {
            if (key != null) { key.intensity = 0.38f; key.color = new Color(0.8f, 0.86f, 1f); }
            if (slideLamp != null)
            {
                slideLamp.intensity = 150f; slideLamp.spotAngle = 110f;
                slideLamp.transform.position = transform.position + new Vector3(-2f, 16f, 0.5f);
            }
            warm = Point("His lamp", new Vector3(9.9f, 5.3f, 2.3f), new Color(1f, 0.6f, 0.3f), WarmLight, 15f);
            cool = Point("Window light", new Vector3(-9.9f, 5.4f, 3.6f), new Color(0.4f, 0.62f, 1f), 9f, 10f);
            outside = Point("Outside", new Vector3(DoorX, 3.4f, WallZ + 3.2f), new Color(0.72f, 0.9f, 1f), 0f, 22f);
            outside.type = LightType.Spot; outside.spotAngle = 78f; outside.innerSpotAngle = 30f;
            outside.transform.localRotation = Quaternion.LookRotation(new Vector3(0.12f, -0.42f, -1f));
        }

        private Light Point(string name, Vector3 at, Color colour, float intensity, float range)
        {
            var l = new GameObject(name).AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = at;
            l.type = LightType.Point; l.color = colour; l.intensity = intensity; l.range = range; l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>The room seen from its left front corner, low, like a film set; narrower screens see the same width, wider ones more wall.</summary>
        public void Frame(Camera cam)
        {
            const float wide = 16f / 9f;
            cam.orthographicSize = cam.aspect >= wide ? 6.6f : 6.6f * wide / cam.aspect;
            Quaternion rot = Quaternion.Euler(CamPitch, CamYaw, 0f);
            float t = Time.unscaledTime;
            Vector3 focus = transform.position + new Vector3(-1.2f + Mathf.Sin(t * 0.13f) * 0.12f, 4.25f + Mathf.Sin(t * 0.09f + 1f) * 0.06f, 2f);
            cam.transform.SetPositionAndRotation(focus - rot * Vector3.forward * 40f, rot);
        }

        // ------------------------------------------------------------------ per frame

        public void Tick(float dt)
        {
            if (hero == null) return;
            dt = Mathf.Min(dt, 0.05f);                                             // a slow frame must not skip part of his exit
            clock += dt;
            if (warm != null) warm.intensity = WarmLight * (1f + 0.035f * Mathf.Sin(clock * 9f) * Mathf.Sin(clock * 2.3f));
            if (beat != 0) StagePose();
            else if (leave < 0f) Idle();
            else Exit(dt);
        }

        // ------------------------------------------------------------------ the opening film

        /// <summary>
        /// The opening film sets the room: 1 = at home with his friend on the cushion, 2 = the door kicked in, shadows in
        /// hats in the doorway and the cushion empty, 3 = he is on his feet with the blaster. 0 gives the room back to the menu.
        /// </summary>
        public void Stage(int b)
        {
            if (hero == null || leave >= 0f || b == beat) return;
            if (buddy == null && mob.Count == 0) Extras();
            beat = b;
            bool open = b >= 2;
            if (buddy != null) buddy.gameObject.SetActive(b == 1);
            foreach (ClayPuppet m in mob) m.gameObject.SetActive(b == 2);
            if (daylight != null) daylight.SetActive(open);
            if (door != null) door.localRotation = Quaternion.Euler(0f, 180f + (open ? 118f : 0f), 0f);
            if (outside != null) outside.intensity = open ? 420f : 0f;
            if (seatGun != null) seatGun.gameObject.SetActive(b != 3);
            if (mug != null) mug.gameObject.SetActive(b == 3);
            hero.Shape = Vector3.one;
        }

        /// <summary>Germ Buddy for the cushion, and three of the mob as shadows for the doorway.</summary>
        private void Extras()
        {
            Mesh[] bm = lib.Get("buddy");
            if (bm != null)
            {
                buddy = ClayPuppet.Create("Germ Buddy", lib.clay, transform);
                buddy.Play(bm);
                buddy.Scale = 1.05f / Mathf.Max(0.01f, bm[0].bounds.size.y);
                buddy.transform.localPosition = CouchAt + new Vector3(2.45f, 1.62f, -0.75f);
                buddy.transform.localRotation = Quaternion.Euler(0f, 196f, 0f);
                buddy.gameObject.SetActive(false);
            }
            string[] gang = { "corosia", "shooter", "hunter" };
            float[] gx = { -1.05f, 0.05f, 1.1f }, tall = { 2.5f, 3.1f, 2.4f };
            var dark = new Color(0.02f, 0.025f, 0.05f);
            for (int i = 0; i < gang.Length; i++)
            {
                Mesh[] gm = lib.Get(gang[i]);
                if (gm == null) continue;
                ClayPuppet g = ClayPuppet.Create("Shadow " + gang[i], lib.clay, transform);
                g.Play(gm);
                g.Scale = tall[i] / Mathf.Max(0.01f, gm[0].bounds.size.y);
                g.SetTint(dark);
                g.transform.localPosition = new Vector3(DoorX + gx[i], 0f, WallZ - 0.45f - 0.25f * (i % 2));
                g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                ClayIntro.Hat(lib, g, gm[0], dark);
                g.gameObject.SetActive(false);
                mob.Add(g);
            }
        }

        private void StagePose()
        {
            if (beat == 1) { Idle(); return; }
            hero.Shape = Vector3.one;
            if (beat == 2)
            {
                if (armOpen != null) { armOpen.Pose(MugRest); hero.Play(armOpen.Frames, 1f); }
                hero.transform.localPosition = sits ? Seat : Stand;
                hero.transform.localRotation = Quaternion.Euler(3f, 214f, 0f);          // sat up, turned to the door
            }
            else
            {
                hero.Play(ready1 ?? ready0 ?? lib.Get("hero_idle"), 1f);
                hero.transform.localPosition = Stand;
                hero.transform.localRotation = Quaternion.Euler(0f, 180f + CamYaw, 0f);
            }
        }

        /// <summary>The film's camera on the room: close on the couch, the whole room, close on him standing (k runs 0 to 1 through the panel).</summary>
        public void StageView(Camera cam, int b, float k)
        {
            Quaternion rot = Quaternion.Euler(CamPitch, CamYaw, 0f);
            Vector3 focus; float size;
            if (b == 1) { focus = new Vector3(6.9f, 2.7f, 2.4f); size = Mathf.Lerp(3.9f, 3.5f, k); }
            else if (b == 2) { focus = new Vector3(Mathf.Lerp(-1.2f, -1.9f, k), 4.25f, 2f); size = 6.6f; }
            else { focus = new Vector3(Stand.x - 0.2f, 2.5f, Stand.z); size = Mathf.Lerp(3.4f, 3.0f, k); }
            cam.orthographic = true; cam.orthographicSize = size; cam.nearClipPlane = 1f; cam.farClipPlane = 120f;
            cam.transform.SetPositionAndRotation(transform.position + focus - rot * Vector3.forward * 40f, rot);
        }

        /// <summary>
        /// Next to nothing, slowly: he leans back, breathes, blinks now and then, and once in half a minute lifts the mug
        /// for a sip. His face stays as it is (only the lids move) and nothing here snaps or bounces.
        /// </summary>
        private void Idle()
        {
            float t = clock % SipEvery;
            float sip = Ease((t - SipAt) / 2f) * (1f - Ease((t - SipAt - 3.6f) / 2.4f));      // up in two seconds, a moment at his mouth, down

            int lids = Lids(clock);
            ClayArm arm = lids == 2 ? armShut : lids == 1 ? armLid : armOpen;
            arm.Pose(Mathf.LerpUnclamped(MugRest, 1f, sip));
            hero.Play(arm.Frames, 1f);

            float breath = Mathf.Sin(clock * (2f * Mathf.PI / 5.2f));
            float tall = 0.012f * breath;
            hero.Shape = new Vector3(1f - 0.5f * tall, 1f + tall, 1f - 0.5f * tall);
            float lean = sits ? Lean : 0f;
            hero.transform.localPosition = sits ? Seat : Stand;
            hero.transform.localRotation = Quaternion.Euler(-lean - 3f * sip + 0.3f * breath, 180f + 1.2f * Mathf.Sin(clock * 0.21f), 0f);
        }

        /// <summary>Slow out, slow in.</summary>
        private static float Ease(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * x * (x * (x * 6f - 15f) + 10f);
        }

        private static float Chance(int n)
        {
            float s = Mathf.Sin(n * 12.9898f + 4.1f) * 43758.5453f;
            return s - Mathf.Floor(s);
        }

        /// <summary>
        /// His eyelids at this moment: 0 at rest, 1 half shut, 2 shut. One quick blink in every stretch of five and a half
        /// seconds, at a different moment in each, and now and then a second one right after, so it never ticks like a clock.
        /// </summary>
        private static int Lids(float time)
        {
            const float stretch = 5.5f;
            int n = Mathf.FloorToInt(time / stretch);
            float b = time - n * stretch - (0.6f + 3.9f * Chance(n));
            if (b > 0.34f && Chance(n + 71) > 0.8f) b -= 0.34f;
            return b < 0f ? 0 : b < 0.045f ? 1 : b < 0.125f ? 2 : b < 0.185f ? 1 : 0;
        }

        /// <summary>A game was started: plays his exit, then calls back to load the level. True if the exit is (already) running.</summary>
        public bool Leave(System.Action then)
        {
            if (hero == null || beat != 0 || lib.Get("hero_up") == null) return false;
            if (leave >= 0f) return true;
            leave = 0f; onGone = then;
            hero.Shape = Vector3.one;
            leanFrom = hero.transform.localEulerAngles.x;
            AntiBacteria.UI.Menu.MenuNavigator.Blocked = true;
            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.GetComponent<ClayFade>() != null) continue;
                CanvasGroup g = c.GetComponent<CanvasGroup>();
                if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
                screens.Add(g);
            }
            mug.gameObject.SetActive(true);
            return true;
        }

        private void Exit(float dt)
        {
            leave += dt;
            float t = leave;
            foreach (CanvasGroup g in screens) if (g != null) g.alpha = Mathf.Clamp01(1f - t / 0.18f);

            if (t >= TUp && seatGun.gameObject.activeSelf) seatGun.gameObject.SetActive(false);      // it is in his hand now
            Vector3 at; float want = 180f;
            if (t < TUp) { hero.Play(up0, 1f); at = Seat; }
            else if (t < TLand)
            {
                float s = Mathf.SmoothStep(0f, 1f, (t - TUp) / (TLand - TUp));
                at = Vector3.Lerp(Seat, Stand, s) + Vector3.up * (3.2f * s * (1f - s));
                hero.Play(up1, 1f);
            }
            else if (t < TRun)
            {
                if (!landed) { landed = true; hero.Pop(-0.3f); }
                hero.Play(t < TReady ? ready0 : ready1, 1f);
                at = Stand; want = 180f + CamYaw;                                  // blaster up, facing the camera
            }
            else
            {
                float u = Mathf.Clamp01((t - TRun) / (TGone - TRun));
                float d = pathLength * (u < 0.15f ? u * u / 0.3f : u - 0.075f) / 0.925f;
                at = path[path.Length - 1]; Vector3 dir = Vector3.forward;
                for (int i = 1; i < path.Length; i++)
                {
                    float len = (path[i] - path[i - 1]).magnitude;
                    if (d <= len) { at = Vector3.Lerp(path[i - 1], path[i], d / len); dir = path[i] - path[i - 1]; break; }
                    d -= len;
                }
                want = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                hero.Play(run, 14f);
            }
            yaw = Mathf.LerpAngle(yaw, want, 1f - Mathf.Exp(-16f * dt));
            hero.transform.localPosition = at;
            // he sits up out of his lean as he reaches for the blaster, instead of snapping upright
            hero.transform.localRotation = Quaternion.Euler(Mathf.LerpAngle(leanFrom, 0f, Ease(t / TUp)), yaw, 0f);

            float open = Mathf.SmoothStep(0f, 1f, (t - TDoor) / 0.38f);
            if (open > 0f && daylight != null && !daylight.activeSelf) daylight.SetActive(true);
            if (door != null) door.localRotation = Quaternion.Euler(0f, 180f + 102f * open, 0f);
            if (outside != null) outside.intensity = 420f * open;

            if (!fading && t >= TFade) { fading = true; ClayFade.To(1f, TGone - TFade); }
            if (!gone && t >= TGone + 0.05f)
            {
                gone = true;
                AntiBacteria.UI.Menu.MenuNavigator.Blocked = false;
                System.Action then = onGone; onGone = null;
                then?.Invoke();
            }
        }

        private void OnDestroy()
        {
            // never leave the menus locked if the set goes away mid-exit
            if (leave >= 0f && !gone) AntiBacteria.UI.Menu.MenuNavigator.Blocked = false;
        }
    }

    /// <summary>
    /// Moves the mug arm of a baked sitting mesh, so his idle can be smooth instead of stop-motion. Every sitting frame
    /// is baked in one arm pose (bake_all.py: SIT and CUP); this finds the arm and the mug in such a mesh by where they
    /// are, and slides them between that pose (0) and the mug at his mouth (1). The body is not touched.
    /// </summary>
    public class ClayArm
    {
        // the pose numbers of bake_all.py, in the baked meshes' own space (x mirrored, feet at 0)
        private static Vector3 P(float x, float y, float z) => new Vector3(-x, y + 1.32f, z);
        private static readonly Vector3 Shoulder = P(-0.8f, -0.1f, 0.2f), ElbowOut = new Vector3(0.3f, 0.08f, -0.07f);
        private static readonly Vector3 F0 = P(-0.8f, -0.42f, 0.98f), M0 = P(-0.59f, -0.32f, 1.21f), M1 = P(-0.06f, -0.1f, 1.22f);
        private static readonly Vector3 E0 = (Shoulder + F0) * 0.5f + ElbowOut, F1 = F0 + (M1 - M0), E1 = (Shoulder + F1) * 0.5f + ElbowOut;
        private const float Tilt = 0.62f;

        /// <summary>The posed mesh as a one-frame clip for ClayPuppet.Play.</summary>
        public readonly Mesh[] Frames;
        private readonly Mesh mesh;
        private readonly Vector3[] rest, restN, pos, nrm;
        private readonly int[] index;
        private readonly byte[] part;            // 0 upper arm, 1 forearm and fist, 2 mug
        private readonly float[] along;
        private float shown = -1f;

        private static float Segment(Vector3 p, Vector3 a, Vector3 b, out float h)
        {
            Vector3 pa = p - a, ba = b - a;
            h = Mathf.Clamp01(Vector3.Dot(pa, ba) / Vector3.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        public ClayArm(Mesh source, bool sitting = true)
        {
            Frames = new[] { source };
            if (!sitting || source == null || !source.isReadable) return;      // then the mesh is shown as it is
            rest = source.vertices; restN = source.normals;
            if (restN == null || restN.Length != rest.Length) return;
            var idx = new List<int>(); var prt = new List<byte>(); var alg = new List<float>();
            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 p = rest[i];
                float body = new Vector3(p.x, (p.y - 1.32f) / 0.94f, p.z / 0.95f).magnitude;       // 1 on the surface of his body
                float d1 = Segment(p, Shoulder, E0, out float h1), d2 = Segment(p, E0, F0, out float h2), df = (p - F0).magnitude;
                Vector3 ml = p - M0;
                float rad = Mathf.Sqrt(ml.x * ml.x + ml.z * ml.z);
                bool mug = body > 1.04f && Mathf.Abs(ml.y) < 0.28f && (rad < 0.29f || (ml.x > 0f && Mathf.Abs(ml.z) < 0.1f && rad < 0.46f));
                bool fore = !mug && body > 1.03f && (d2 < 0.17f || df < 0.24f);
                if (mug) { idx.Add(i); prt.Add(2); alg.Add(0f); }
                else if (fore) { idx.Add(i); prt.Add(1); alg.Add(h2); }
                else if (d1 < 0.23f)
                {
                    float w = h1 * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.23f, 0.15f, d1));
                    if (w > 0.001f) { idx.Add(i); prt.Add(0); alg.Add(w); }
                }
            }
            if (idx.Count == 0) return;
            index = idx.ToArray(); part = prt.ToArray(); along = alg.ToArray();
            pos = (Vector3[])rest.Clone(); nrm = (Vector3[])restN.Clone();
            mesh = Object.Instantiate(source);
            mesh.name = source.name + " (posed)";
            mesh.MarkDynamic();
            Frames = new[] { mesh };
        }

        /// <summary>0 = the mug held in front of him, 1 = at his mouth, tipped. Ease the value before passing it.</summary>
        public void Pose(float e)
        {
            if (mesh == null || Mathf.Abs(e - shown) < 0.0005f) return;
            shown = e;
            float a = Tilt * e * e, c = Mathf.Cos(a), s = Mathf.Sin(a);
            Vector3 dE = (E1 - E0) * e;
            Vector3 dM = (M1 - M0) * e + new Vector3(0f, 0.05f, 0.05f) * Mathf.Sin(Mathf.PI * e);       // a small arc clear of his chin
            Vector3 mugAt = M0 + dM;
            for (int k = 0; k < index.Length; k++)
            {
                int i = index[k];
                Vector3 p = rest[i];
                if (part[k] == 0) pos[i] = p + dE * along[k];
                else if (part[k] == 1) pos[i] = p + Vector3.Lerp(dE, dM, along[k]);
                else
                {
                    Vector3 q = p - M0, n = restN[i];
                    pos[i] = mugAt + new Vector3(q.x, c * q.y + s * q.z, -s * q.y + c * q.z);
                    nrm[i] = new Vector3(n.x, c * n.y + s * n.z, -s * n.y + c * n.z);
                }
            }
            mesh.SetVertices(pos);
            mesh.SetNormals(nrm);
            mesh.RecalculateBounds();
        }
    }

    /// <summary>A black card over everything: fades in before a scene change and back out once the next scene is up.</summary>
    public class ClayFade : MonoBehaviour
    {
        private static ClayFade instance;
        private CanvasGroup group;
        private Canvas canvas;
        private float target, speed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; }

        public static void To(float alpha, float seconds)
        {
            if (instance == null)
            {
                var go = new GameObject("Clay Fade");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<ClayFade>();
                instance.canvas = go.AddComponent<Canvas>();
                instance.canvas.renderMode = RenderMode.ScreenSpaceOverlay; instance.canvas.sortingOrder = 32000;
                instance.group = go.AddComponent<CanvasGroup>();
                instance.group.alpha = 0f; instance.group.blocksRaycasts = false; instance.group.interactable = false;
                var card = new GameObject("Card", typeof(RectTransform)).AddComponent<Image>();
                card.transform.SetParent(go.transform, false);
                var rt = (RectTransform)card.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                card.color = Color.black; card.raycastTarget = false;
                SceneManager.sceneLoaded += instance.OnSceneLoaded;
            }
            instance.target = Mathf.Clamp01(alpha);
            instance.speed = 1f / Mathf.Max(0.01f, seconds);
            instance.canvas.enabled = true;
        }

        private void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (group.alpha > 0f) { target = 0f; speed = 1f / 0.45f; }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (instance == this) instance = null;
        }

        private void Update()
        {
            group.alpha = Mathf.MoveTowards(group.alpha, target, speed * Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            if (group.alpha <= 0f && target <= 0f) canvas.enabled = false;
        }
    }
}
