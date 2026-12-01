using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AntiBacteria.Clay
{
    /// <summary>
    /// Clay "juice": crumbs that fly and stick where they land, lumpy splats that grow, impact stars, puffs, footprints, orbs,
    /// hit-stop and shake. Everything is a real piece of clay; nothing is a see-through particle. Shapes change on twos, like stop motion.
    /// </summary>
    public class ClayFx : MonoBehaviour
    {
        private enum Mode { Crumb, Puff, Decal, Splat, Star, Orb, Wipe, Rest }
        private class Piece
        {
            public GameObject go; public MeshFilter mf; public MeshRenderer mr; public Mode mode;
            public Vector3 pos, vel, spin, shape; public float age, life, size, bounce, roll; public int bounces; public bool stick;
        }

        public float Shake, Freeze, Pulse, Hurt;
        /// <summary>Middle of the arena floor (the test room sits at the origin; the real game's set does not).</summary>
        public Vector3 Center;
        public int Orbs;

        private Material clay, glow; private Camera cam; private Vector2 half;
        private Mesh bit, star, orb, spike; private Mesh[] splats;
        private readonly List<Piece> live = new List<Piece>();
        private readonly Stack<Piece> free = new Stack<Piece>();
        private readonly List<Piece> kept = new List<Piece>();
        private MaterialPropertyBlock block; private Light burst, muzzle; private int splatCount;
        private static readonly int TintId = Shader.PropertyToID("_Tint");
        private const float Step = 1f / 24f;
        private const int KeepMax = 280;

        public static ClayFx Create(Transform parent, Material clay, Material glow, Camera cam, Vector2 half)
        {
            var go = new GameObject("Clay FX"); go.transform.SetParent(parent, false);
            var fx = go.AddComponent<ClayFx>();
            fx.clay = clay; fx.glow = glow; fx.cam = cam; fx.half = half; fx.block = new MaterialPropertyBlock();
            var b = new ClayShapes.Builder(); b.Blob(Vector3.zero, 1f, Vector3.one, Color.white, 0f, 0.3f, 0.6f, 8, 5); fx.bit = b.ToMesh("Crumb", false);
            b = new ClayShapes.Builder(); b.Blob(Vector3.zero, 1f, Vector3.one, Color.white, 1f, 0f, 1f, 10, 6); fx.orb = b.ToMesh("Orb", false);
            var rng = new System.Random(11); fx.splats = new Mesh[6];
            for (int i = 0; i < fx.splats.Length; i++) fx.splats[i] = MakeSplat(rng);
            fx.star = MakeStar(); fx.spike = MakeSpike();
            fx.burst = MakeLight(go.transform, "Burst light"); fx.muzzle = MakeLight(go.transform, "Muzzle light");
            return fx;
        }

        private static Light MakeLight(Transform parent, string name)
        {
            var l = new GameObject(name).AddComponent<Light>(); l.transform.SetParent(parent, false);
            l.type = LightType.Point; l.range = 8f; l.intensity = 0f; l.shadows = LightShadows.None;
            return l;
        }

        private static float Drip(float a, float at) { float d = Mathf.DeltaAngle(a * Mathf.Rad2Deg, at * Mathf.Rad2Deg) * Mathf.Deg2Rad; return Mathf.Exp(-d * d / 0.02f); }

        /// <summary>A squashed lump: lobed outline with a few long drips, a low dome and a rim that meets the floor.</summary>
        private static Mesh MakeSplat(System.Random rng)
        {
            float R() => (float)rng.NextDouble() * 6.2832f;
            const int n = 36; var b = new ClayShapes.Builder();
            float p1 = R(), p2 = R(), p3 = R(), d1 = R(), d2 = R(), d3 = R();
            float[] ks = { 0.5f, 0.86f, 1f }, hs = { 0.085f, 0.075f, 0f };
            b.v.Add(new Vector3(0f, 0.09f, 0f)); b.c.Add(ClayShapes.Enc(Color.white, 1f)); b.uv.Add(new Vector2(0f, 0.4f));
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < n; i++)
                {
                    float a = 2f * Mathf.PI * i / n;
                    float r = 1f + 0.16f * Mathf.Sin(3f * a + p1) + 0.1f * Mathf.Sin(5f * a + p2) + 0.06f * Mathf.Sin(9f * a + p3)
                              + 0.5f * Drip(a, d1) + 0.38f * Drip(a, d2) + 0.3f * Drip(a, d3);
                    b.v.Add(new Vector3(Mathf.Cos(a) * r * ks[k], hs[k], Mathf.Sin(a) * r * ks[k]));
                    b.c.Add(ClayShapes.Enc(Color.white, k == 2 ? 0.6f : 1f)); b.uv.Add(new Vector2(0f, 0.4f));
                }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; b.t.Add(0); b.t.Add(1 + j); b.t.Add(1 + i); }
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n, p = 1 + k * n + i, q = 1 + k * n + j;
                    b.t.Add(p); b.t.Add(q); b.t.Add(p + n); b.t.Add(q); b.t.Add(q + n); b.t.Add(p + n);
                }
            return b.ToMesh("Splat", true);
        }

        /// <summary>A flat cut-out star for one-frame flashes; it always faces the camera.</summary>
        private static Mesh MakeStar()
        {
            const int pts = 7; int n = pts * 2;
            var v = new List<Vector3> { Vector3.zero }; var t = new List<int>();
            for (int i = 0; i < n; i++) { float a = Mathf.PI * i / pts, r = i % 2 == 0 ? 1f : 0.42f; v.Add(new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f)); }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; t.Add(0); t.Add(1 + i); t.Add(1 + j); t.Add(0); t.Add(1 + j); t.Add(1 + i); }
            var c = new Color32[v.Count]; var uv = new Vector2[v.Count]; var nr = new Vector3[v.Count];
            for (int i = 0; i < v.Count; i++) { c[i] = ClayShapes.Enc(Color.white, 1f); uv[i] = new Vector2(1f, 0f); nr[i] = Vector3.back; }
            var m = new Mesh { name = "Star" };
            m.SetVertices(v); m.colors32 = c; m.uv = uv; m.normals = nr; m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }

        private Piece Emit(Mode mode, Mesh mesh, Material mat, Vector3 pos, float size, Color col, float life)
        {
            Piece p;
            if (free.Count > 0) p = free.Pop();
            else
            {
                p = new Piece { go = new GameObject("Bit") };
                p.go.transform.SetParent(transform, false);
                p.mf = p.go.AddComponent<MeshFilter>(); p.mr = p.go.AddComponent<MeshRenderer>(); p.mr.shadowCastingMode = ShadowCastingMode.Off;
            }
            p.mode = mode; p.mf.sharedMesh = mesh; p.mr.sharedMaterial = mat; p.pos = pos; p.size = size; p.age = 0f; p.life = life;
            p.vel = Vector3.zero; p.bounces = 0; p.shape = Vector3.one; p.bounce = 0.38f; p.stick = false; p.mr.shadowCastingMode = ShadowCastingMode.Off;
            p.spin = Random.onUnitSphere * Random.Range(200f, 700f); p.roll = Random.Range(0f, 360f);
            block.SetColor(TintId, col); p.mr.SetPropertyBlock(block);
            p.go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, p.roll, 0f));
            p.go.transform.localScale = mode == Mode.Splat || mode == Mode.Decal ? Vector3.zero : Vector3.one * size;
            p.go.SetActive(true); live.Add(p);
            return p;
        }

        private static Vector3 Ring(out float a) { a = Random.Range(0f, Mathf.PI * 2f); return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); }

        /// <summary>A shot lands on an enemy: a flash star and crumbs of its clay spraying back toward the shooter.</summary>
        public void Hit(Vector3 at, Vector3 dir, Color col)
        {
            Emit(Mode.Star, star, glow, at + Vector3.up * 0.2f, 0.55f, new Color(0.6f, 0.9f, 1f), 0.07f);
            int n = Random.Range(4, 7);
            for (int i = 0; i < n; i++)
            {
                var p = Emit(Mode.Crumb, bit, clay, at, Random.Range(0.06f, 0.13f), col * Random.Range(0.7f, 1.05f), 4f);
                p.vel = Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * -dir * Random.Range(2f, 6f) + Vector3.up * Random.Range(3f, 7f);
            }
        }

        public void WallHit(Vector3 at)
        {
            Emit(Mode.Star, star, glow, at, 0.4f, new Color(0.5f, 0.85f, 1f), 0.06f);
            for (int i = 0; i < 3; i++)
            {
                var p = Emit(Mode.Crumb, bit, clay, at, Random.Range(0.05f, 0.1f), new Color(0.07f, 0.14f, 0.45f), 3f);
                p.vel = new Vector3(Random.Range(-3f, 3f), Random.Range(2f, 5f), Random.Range(-3f, 3f));
            }
        }

        public void Muzzle(Vector3 at)
        {
            Emit(Mode.Star, star, glow, at, 0.5f, new Color(0.7f, 0.95f, 1f), 0.05f);
            muzzle.transform.position = at; muzzle.color = new Color(0.45f, 0.8f, 1f); muzzle.intensity = 7f;
        }

        /// <summary>An enemy bursts: a lumpy splat grows where it stood, chunks fly and stick where they land, orbs pop out.</summary>
        public void Kill(Vector3 at, float radius, Color col, int type)
        {
            Emit(Mode.Splat, splats[Random.Range(0, splats.Length)], clay, new Vector3(at.x, 0.02f + 0.001f * (splatCount++ % 50), at.z),
                 radius * Random.Range(1.15f, 1.5f) * (type == 2 ? 1.25f : 1f), col * Random.Range(0.55f, 0.8f), 0.2f);
            int n = Random.Range(9, 14);
            for (int i = 0; i < n; i++)
            {
                var p = Emit(Mode.Crumb, bit, clay, at + Vector3.up * Random.Range(0.3f, 1.2f), Random.Range(0.1f, 0.28f) * radius, col * Random.Range(0.65f, 1.05f), 5f);
                p.vel = Ring(out _) * Random.Range(3f, 9.5f) + Vector3.up * Random.Range(4f, 10f);
            }
            if (type == 1)                                     // RedNoise: its gold beads scatter like a broken necklace
                for (int i = 0; i < 9; i++)
                {
                    var p = Emit(Mode.Crumb, bit, clay, at + Vector3.up * 0.8f, 0.075f, new Color(1f, 0.6f, 0.13f), 6f);
                    p.vel = Ring(out _) * Random.Range(4f, 11f) + Vector3.up * Random.Range(3f, 8f); p.bounce = 0.62f; p.bounces = -2;
                }
            if (type == 0)                                     // BlueCorosia: its spikes fly off and stick in the floor
                for (int i = 0; i < 9; i++)
                {
                    var p = Emit(Mode.Crumb, spike, clay, at + Vector3.up * 0.9f, radius * 0.9f, Color.white, 6f);
                    p.vel = Ring(out _) * Random.Range(4f, 10f) + Vector3.up * Random.Range(5f, 10f); p.stick = true; p.bounces = 1;
                }
            if (type == 2)                                     // Loctopus: its arms flop out flat round the puddle
                for (int i = 0; i < 6; i++)
                {
                    var p = Emit(Mode.Crumb, bit, clay, at + Vector3.up * 0.3f, radius * 0.24f, col * Random.Range(0.85f, 1.1f), 5f);
                    p.vel = Ring(out float a) * Random.Range(3f, 5.5f) + Vector3.up * Random.Range(2f, 4f);
                    p.shape = new Vector3(0.55f, 1f, 2.6f); p.roll = 90f - a * Mathf.Rad2Deg; p.spin = Vector3.zero; p.bounces = 1;
                    p.go.transform.rotation = Quaternion.Euler(0f, p.roll, 0f);
                    p.go.transform.localScale = new Vector3(p.size * 0.55f, p.size * 0.55f, p.size * 2.6f);
                }
            Pulse = 1f;
            Puff(at, radius * 1.2f, 10, Color.Lerp(col, Color.white, 0.5f) * 0.9f, 7f);
            Emit(Mode.Star, star, glow, at + Vector3.up * 0.8f, radius * 1.5f, Color.Lerp(col, Color.white, 0.5f), 0.08f);
            int orbs = Random.Range(1, 3);
            for (int i = 0; i < orbs; i++)
            {
                var o = Emit(Mode.Orb, orb, glow, at + Vector3.up * 0.6f, 0.2f, new Color(1f, 0.62f, 0.12f), 14f);
                o.vel = Ring(out _) * Random.Range(2f, 5f) + Vector3.up * Random.Range(5f, 8f); o.bounce = 0.5f;
            }
            burst.transform.position = at + Vector3.up * 1.2f; burst.color = Color.Lerp(col, Color.white, 0.3f); burst.intensity = 12f;
            Shake = Mathf.Min(0.6f, Shake + 0.22f); Freeze = Mathf.Max(Freeze, 0.045f);
        }

        /// <summary>The room is cleared: a big roll of clay sweeps the whole floor clean.</summary>
        public void Wipe()
        {
            var p = Emit(Mode.Wipe, bit, clay, Center + new Vector3(-half.x - 2f, 0.35f, 0f), 1f, new Color(0.8f, 0.74f, 0.62f), 9f);
            p.go.transform.rotation = Quaternion.identity; p.go.transform.localScale = new Vector3(0.9f, 0.7f, half.y + 1.5f);
            p.vel = new Vector3((2f * half.x + 4f) / 1.2f, 0f, 0f); p.mr.shadowCastingMode = ShadowCastingMode.On;
        }

        /// <summary>The hero is squashed: cream chunks everywhere, a long held frame.</summary>
        public void HeroBurst(Vector3 at)
        {
            var cream = new Color(0.97f, 0.91f, 0.8f);
            for (int i = 0; i < 18; i++)
            {
                var p = Emit(Mode.Crumb, bit, clay, at + Vector3.up * Random.Range(0.4f, 1.6f), Random.Range(0.1f, 0.3f), cream * Random.Range(0.8f, 1f), 6f);
                p.vel = Ring(out _) * Random.Range(3f, 11f) + Vector3.up * Random.Range(5f, 12f);
            }
            Emit(Mode.Splat, splats[Random.Range(0, splats.Length)], clay, new Vector3(at.x, 0.02f + 0.001f * (splatCount++ % 50), at.z), 1.3f, cream * 0.8f, 0.2f);
            Emit(Mode.Star, star, glow, at + Vector3.up, 2.2f, Color.white, 0.1f);
            Puff(at, 1.2f, 14, cream, 9f);
            burst.transform.position = at + Vector3.up * 1.2f; burst.color = Color.white; burst.intensity = 20f;
            Shake = 0.9f; Freeze = Mathf.Max(Freeze, 0.12f);
        }

        private static void Flip(Mesh m)
        {
            var tr = m.triangles; for (int i = 0; i < tr.Length; i += 3) { int tmp = tr[i + 1]; tr[i + 1] = tr[i + 2]; tr[i + 2] = tmp; }
            m.triangles = tr; m.RecalculateNormals();
        }

        /// <summary>One of BlueCorosia's spikes: a cone with its knob.</summary>
        private static Mesh MakeSpike()
        {
            var b = new ClayShapes.Builder(); const int sides = 6, lev = 3; var body = new Color(0.4f, 0.72f, 0.2f);
            for (int l = 0; l <= lev; l++)
            {
                float f = (float)l / lev, rad = Mathf.Lerp(0.14f, 0.055f, f);
                for (int i = 0; i <= sides; i++)
                {
                    float a = 2f * Mathf.PI * i / sides;
                    b.v.Add(new Vector3(Mathf.Cos(a) * rad, f * 0.5f, Mathf.Sin(a) * rad)); b.n.Add(new Vector3(Mathf.Cos(a), 0.2f, Mathf.Sin(a)).normalized);
                    b.c.Add(ClayShapes.Enc(body, 1f)); b.uv.Add(new Vector2(0f, 0.3f));
                }
            }
            for (int l = 0; l < lev; l++)
                for (int i = 0; i < sides; i++) { int p = l * (sides + 1) + i, q = p + sides + 1; b.t.Add(p); b.t.Add(q); b.t.Add(p + 1); b.t.Add(p + 1); b.t.Add(q); b.t.Add(q + 1); }
            b.Blob(new Vector3(0f, 0.56f, 0f), 0.1f, Vector3.one, new Color(0.9f, 0.92f, 0.4f), 0f, 0.3f, 0.8f, 8, 5);
            b.Blob(Vector3.zero, 0.14f, new Vector3(1f, 0.6f, 1f), body, 0f, 0.3f, 0.8f, 8, 5);
            return b.ToMesh("Spike", false);
        }

        /// <summary>A puffy clay heart for the HUD. Its dome faces the camera (-Z).</summary>
        public static Mesh MakeHeart()
        {
            const int n = 40; var b = new ClayShapes.Builder();
            float[] ks = { 0.45f, 0.8f, 1f }, hs = { -0.3f, -0.2f, 0f };
            b.v.Add(new Vector3(0f, 0.08f, -0.34f)); b.c.Add(ClayShapes.Enc(Color.white, 1f)); b.uv.Add(new Vector2(0.35f, 0.5f));
            for (int k = 0; k < 3; k++)
                for (int i = 0; i < n; i++)
                {
                    float t = 2f * Mathf.PI * i / n, s = Mathf.Sin(t);
                    float x = 16f * s * s * s, y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                    b.v.Add(new Vector3(x / 17f * ks[k], (y + 2.5f) / 17f * ks[k] + 0.08f * (1f - ks[k]), hs[k]));
                    b.c.Add(ClayShapes.Enc(Color.white, k == 2 ? 0.55f : 1f)); b.uv.Add(new Vector2(0.35f, 0.5f));
                }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; b.t.Add(0); b.t.Add(1 + j); b.t.Add(1 + i); }
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n, p = 1 + k * n + i, q = 1 + k * n + j;
                    b.t.Add(p); b.t.Add(q); b.t.Add(p + n); b.t.Add(q); b.t.Add(q + n); b.t.Add(p + n);
                }
            var m = b.ToMesh("Heart", true);
            if (m.normals[0].z > 0f) Flip(m);
            return m;
        }

        /// <summary>A ring of little lumps that slide out along the floor and shrink away.</summary>
        public void Puff(Vector3 at, float radius, int count, Color col, float speed)
        {
            float a0 = Random.Range(0f, 6.28f);
            for (int i = 0; i < count; i++)
            {
                float a = a0 + 2f * Mathf.PI * i / count; var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var p = Emit(Mode.Puff, bit, clay, at + dir * (radius * 0.6f) + Vector3.up * 0.12f, Random.Range(0.12f, 0.2f), col, Random.Range(0.25f, 0.38f));
                p.vel = dir * (speed * Random.Range(0.7f, 1.1f)); p.shape = new Vector3(1f, 0.6f, 1f);
            }
        }

        /// <summary>A footprint pressed into the floor that slowly closes up.</summary>
        public void Footprint(Vector3 at, Quaternion facing)
        {
            var p = Emit(Mode.Decal, bit, clay, new Vector3(at.x, 0.015f, at.z), 1f, new Color(0.017f, 0.03f, 0.08f), 2.6f);
            p.shape = new Vector3(0.2f, 0.02f, 0.27f); p.go.transform.rotation = facing;
        }

        public void Tick(float dt, Vector3 heroPos)
        {
            Shake *= Mathf.Exp(-9f * dt); Pulse *= Mathf.Exp(-7f * dt); Hurt *= Mathf.Exp(-3.5f * dt);
            burst.intensity *= Mathf.Exp(-16f * dt); muzzle.intensity *= Mathf.Exp(-30f * dt);
            var camRot = cam.transform.rotation;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i]; p.age += dt;
                float stepped = Mathf.Floor(p.age / Step) * Step;
                var tr = p.go.transform; bool done = false;
                switch (p.mode)
                {
                    case Mode.Crumb:
                    case Mode.Orb:
                        if (p.mode == Mode.Orb && p.age > 0.45f)
                        {
                            var to = heroPos + Vector3.up * 1.1f - p.pos; float d = to.magnitude;
                            if (d < 1.1f) { Orbs++; Puff(p.pos, 0.3f, 5, new Color(1f, 0.7f, 0.2f), 4f); done = true; break; }
                            if (d < 7.5f)
                            {   // close enough: it flies to the hero, faster the nearer it gets
                                p.vel = Vector3.Lerp(p.vel, to / d * Mathf.Lerp(26f, 8f, d / 7.5f), 1f - Mathf.Exp(-10f * dt));
                                p.pos += p.vel * dt; tr.position = p.pos; break;
                            }
                        }
                        p.vel.y -= 30f * dt; p.pos += p.vel * dt;
                        if (Mathf.Abs(p.pos.x - Center.x) > half.x - 0.3f) { p.pos.x = Center.x + Mathf.Sign(p.pos.x - Center.x) * (half.x - 0.3f); p.vel.x *= -0.4f; }
                        if (Mathf.Abs(p.pos.z - Center.z) > half.y - 0.3f) { p.pos.z = Center.z + Mathf.Sign(p.pos.z - Center.z) * (half.y - 0.3f); p.vel.z *= -0.4f; }
                        float floorY = p.size * (p.mode == Mode.Orb ? 1f : 0.4f);
                        if (p.pos.y < floorY && p.vel.y < 0f)
                        {
                            p.pos.y = floorY; p.bounces++;
                            if (p.mode == Mode.Crumb && (p.bounces > 1 || p.vel.y > -2.5f))
                            {   // it sticks where it lands, flattened: the floor keeps the mess
                                p.mode = Mode.Rest;
                                if (p.stick)   // a spike lands point-up or on its side and stays there
                                    tr.SetPositionAndRotation(new Vector3(p.pos.x, 0f, p.pos.z), Quaternion.Euler(Random.Range(-75f, 75f), p.roll, Random.Range(-75f, 75f)));
                                else
                                {
                                    tr.SetPositionAndRotation(new Vector3(p.pos.x, 0.02f, p.pos.z), Quaternion.Euler(0f, p.roll, 0f));
                                    tr.localScale = new Vector3(p.size * 1.35f * p.shape.x, p.size * 0.35f, p.size * 1.35f * p.shape.z);
                                }
                                live.RemoveAt(i); Keep(p); continue;
                            }
                            p.vel = new Vector3(p.vel.x * 0.6f, -p.vel.y * p.bounce, p.vel.z * 0.6f);
                            if (p.mode == Mode.Orb && Mathf.Abs(p.vel.y) < 1.5f) p.vel = Vector3.zero;
                        }
                        tr.position = p.pos;
                        if (p.mode == Mode.Crumb) tr.Rotate(p.spin * dt, Space.World);
                        else if (p.age > p.life) done = true;
                        break;
                    case Mode.Puff:
                        p.vel *= Mathf.Exp(-7f * dt); p.pos += p.vel * dt; tr.position = p.pos;
                        tr.localScale = p.shape * (p.size * Mathf.Max(0f, 1f - stepped / p.life));
                        done = p.age >= p.life;
                        break;
                    case Mode.Decal:
                        tr.localScale = p.shape * Mathf.Clamp01((p.life - p.age) / 0.6f);
                        done = p.age >= p.life;
                        break;
                    case Mode.Splat:
                    {
                        float k = Mathf.Clamp01(stepped / p.life), e = 1f + 2.70158f * Mathf.Pow(k - 1f, 3f) + 1.70158f * Mathf.Pow(k - 1f, 2f);   // overshoots, then settles
                        tr.localScale = new Vector3(p.size * e, p.size * Mathf.Lerp(2.4f, 1f, k), p.size * e);
                        if (p.age >= p.life + Step) { p.mode = Mode.Rest; live.RemoveAt(i); Keep(p); continue; }
                        break;
                    }
                    case Mode.Wipe:
                        p.pos += p.vel * dt; tr.position = p.pos;
                        for (int ki = kept.Count - 1; ki >= 0; ki--)
                            if (kept[ki].go.transform.position.x < p.pos.x) { kept[ki].go.SetActive(false); free.Push(kept[ki]); kept.RemoveAt(ki); }
                        done = p.pos.x - Center.x > half.x + 2f;
                        break;
                    case Mode.Star:
                        tr.rotation = camRot * Quaternion.Euler(0f, 0f, p.roll + (stepped > 0f ? 25f : 0f));
                        tr.localScale = Vector3.one * (p.size * (1f + 0.5f * p.age / p.life));
                        done = p.age >= p.life;
                        break;
                }
                if (done) { live.RemoveAt(i); p.go.SetActive(false); free.Push(p); }
            }
        }

        private void Keep(Piece p)
        {
            kept.Add(p);
            while (kept.Count > KeepMax) { var old = kept[0]; kept.RemoveAt(0); old.go.SetActive(false); free.Push(old); }
        }
    }
}
