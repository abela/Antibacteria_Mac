using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AntiBacteria.Clay
{
    /// <summary>Hand-shaped clay pieces made in code: blobs, the arena floor, the rolled wall with its cilia.</summary>
    public static class ClayShapes
    {
        private static byte B(float v) => (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255);

        /// <summary>The clay shader's vertex colour: rgb = sqrt(linear colour), a = baked occlusion.</summary>
        public static Color32 Enc(Color linear, float occlusion = 1f) =>
            new Color32(B(Mathf.Sqrt(linear.r)), B(Mathf.Sqrt(linear.g)), B(Mathf.Sqrt(linear.b)), B(occlusion));

        public class Builder
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Color32> c = new List<Color32>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();

            public void Blob(Vector3 at, float radius, Vector3 squash, Color linear, float glow, float sheen, float lowOcclusion = 0.6f, int lon = 14, int lat = 8)
            {
                int b0 = v.Count;
                for (int j = 0; j <= lat; j++)
                {
                    float a = Mathf.PI * j / lat;
                    for (int i = 0; i <= lon; i++)
                    {
                        float b = 2f * Mathf.PI * i / lon;
                        var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                        v.Add(at + Vector3.Scale(d, squash) * radius);
                        n.Add(new Vector3(d.x / squash.x, d.y / squash.y, d.z / squash.z).normalized);
                        c.Add(Enc(linear, Mathf.Lerp(lowOcclusion, 1f, d.y * 0.5f + 0.5f)));
                        uv.Add(new Vector2(glow, sheen));
                    }
                }
                for (int j = 0; j < lat; j++)
                    for (int i = 0; i < lon; i++)
                    {
                        int p = b0 + j * (lon + 1) + i, q = p + lon + 1;
                        t.Add(p); t.Add(p + 1); t.Add(q); t.Add(p + 1); t.Add(q + 1); t.Add(q);
                    }
            }

            public Mesh ToMesh(string name, bool recalcNormals)
            {
                var m = new Mesh { name = name, indexFormat = v.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(v); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0);
                if (recalcNormals) m.RecalculateNormals(); else m.SetNormals(n);
                m.RecalculateBounds();
                return m;
            }
        }

        public static Mesh Blob(string name, float radius, Vector3 squash, Color linear, float glow, float sheen)
        {
            var b = new Builder();
            b.Blob(Vector3.zero, radius, squash, linear, glow, sheen);
            return b.ToMesh(name, false);
        }
    }

    /// <summary>The arena as a clay set: a slab floor with the slide grid, a hand-rolled wall with cilia, pebbles, and dim cells outside.</summary>
    public static class ClayArena
    {
        private const float CornerRadius = 2.6f;

        private static float RoundRect(Vector2 p, Vector2 half, float r)
        {
            var q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + new Vector2(r, r);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        private static GameObject Piece(string name, Mesh mesh, Material mat, Transform parent, bool castShadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        public static void Build(Vector2 half, Transform parent, Material clay, Material floorMat, int seed = 7)
        {
            var rng = new System.Random(seed);
            float R() => (float)rng.NextDouble();

            // ---- floor slab (the grid lines are drawn by the floor material) ----
            var fb = new ClayShapes.Builder();
            float fx = half.x + 1.4f, fz = half.y + 1.4f, step = 0.75f;
            int nx = Mathf.CeilToInt(2f * fx / step), nz = Mathf.CeilToInt(2f * fz / step);
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = -fx + 2f * fx * i / nx, z = -fz + 2f * fz * j / nz;
                    float h = 0.16f * (Mathf.PerlinNoise(x * 0.3f + 11f, z * 0.3f + 5f) - 0.5f) + 0.05f * (Mathf.PerlinNoise(x * 1.4f, z * 1.4f + 9f) - 0.5f);
                    fb.v.Add(new Vector3(x, h, z));
                    float edge = Mathf.InverseLerp(0f, -1.6f, RoundRect(new Vector2(x, z), half, CornerRadius));   // darker where the wall sits on it
                    fb.c.Add(ClayShapes.Enc(new Color(0.03f, 0.052f, 0.135f), Mathf.Lerp(0.45f, 1f, edge)));
                    fb.uv.Add(new Vector2(0f, 0.12f));
                }
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int p = j * (nx + 1) + i, q = p + nx + 1;
                    fb.t.Add(p); fb.t.Add(q); fb.t.Add(p + 1); fb.t.Add(p + 1); fb.t.Add(q); fb.t.Add(q + 1);
                }
            Piece("Floor", fb.ToMesh("ClayFloor", true), floorMat, parent, false);

            // ---- the ground outside, lumpy and dark ----
            var gb = new ClayShapes.Builder();
            float gx = half.x + 16f, gz = half.y + 14f; const int gn = 40;
            for (int j = 0; j <= gn; j++)
                for (int i = 0; i <= gn; i++)
                {
                    float x = -gx + 2f * gx * i / gn, z = -gz + 2f * gz * j / gn;
                    float rr = RoundRect(new Vector2(x, z), half, CornerRadius);
                    float h = -0.12f + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.5f, 7f, rr)) * (1.1f * Mathf.PerlinNoise(x * 0.16f + 3f, z * 0.16f + 7f) - 0.2f);
                    gb.v.Add(new Vector3(x, h, z));
                    gb.c.Add(ClayShapes.Enc(new Color(0.02f, 0.03f, 0.07f) * Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(2f, 12f, rr)), 1f));
                    gb.uv.Add(new Vector2(0f, 0.1f));
                }
            for (int j = 0; j < gn; j++)
                for (int i = 0; i < gn; i++)
                {
                    int p = j * (gn + 1) + i, q = p + gn + 1;
                    gb.t.Add(p); gb.t.Add(q); gb.t.Add(p + 1); gb.t.Add(p + 1); gb.t.Add(q); gb.t.Add(q + 1);
                }
            Piece("Ground", gb.ToMesh("ClayGround", true), clay, parent, false);

            // ---- the membrane wall: a roll of clay swept round the arena, with cilia on top ----
            var wb = new ClayShapes.Builder();
            float hx = half.x + 1f, hz = half.y + 1f, cr = CornerRadius + 1f;
            float per = 4f * (hx + hz);
            int rings = Mathf.RoundToInt(per / 0.55f); const int K = 10;
            var centre = new Vector3[rings]; var outward = new Vector3[rings];
            for (int s = 0; s < rings; s++)
            {
                float d = per * s / rings; Vector2 p;
                if (d < 2f * hx) p = new Vector2(-hx + d, -hz);
                else if (d < 2f * hx + 2f * hz) p = new Vector2(hx, -hz + (d - 2f * hx));
                else if (d < 4f * hx + 2f * hz) p = new Vector2(hx - (d - 2f * hx - 2f * hz), hz);
                else p = new Vector2(-hx, hz - (d - 4f * hx - 2f * hz));
                var q = new Vector2(Mathf.Clamp(p.x, -(hx - cr), hx - cr), Mathf.Clamp(p.y, -(hz - cr), hz - cr));
                var o = (p - q).normalized;
                p = q + o * cr;
                centre[s] = new Vector3(p.x, 0f, p.y); outward[s] = new Vector3(o.x, 0f, o.y);
                float lump = 1f + 0.24f * (Mathf.PerlinNoise(p.x * 0.3f + 40f, p.y * 0.3f + 40f) - 0.5f);
                for (int k = 0; k < K; k++)
                {
                    float a = Mathf.PI * k / (K - 1), ca = Mathf.Cos(a), sa = Mathf.Max(0f, Mathf.Sin(a));
                    float bump = 1f + 0.16f * (Mathf.PerlinNoise(p.x * 0.7f + k * 0.37f + 60f, p.y * 0.7f + k * 0.9f + 60f) - 0.5f);
                    float u = -Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), 0.8f) * 0.95f * lump * bump;
                    float v = Mathf.Pow(sa, 0.6f) * 1.3f * lump * bump - 0.08f;
                    wb.v.Add(centre[s] + outward[s] * u + Vector3.up * v);
                    var col = Color.Lerp(new Color(0.028f, 0.065f, 0.26f), new Color(0.055f, 0.12f, 0.38f), Mathf.PerlinNoise(p.x * 0.45f + 20f, p.y * 0.45f + k * 0.6f));
                    col = Color.Lerp(col, new Color(0.13f, 0.25f, 0.62f), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, sa)) * 0.5f);
                    wb.c.Add(ClayShapes.Enc(col, Mathf.Lerp(0.5f, 1f, sa)));
                    wb.uv.Add(new Vector2(0f, 0.16f));
                }
            }
            for (int s = 0; s < rings; s++)
                for (int k = 0; k < K - 1; k++)
                {
                    int p = s * K + k, q = ((s + 1) % rings) * K + k;
                    wb.t.Add(p); wb.t.Add(q); wb.t.Add(p + 1); wb.t.Add(p + 1); wb.t.Add(q); wb.t.Add(q + 1);
                }
            var wall = wb.ToMesh("ClayWall", true);
            // make sure the roll faces outward (up, at its crest)
            if (wall.normals[K / 2].y < 0f)
            {
                var tr = wall.triangles; for (int i = 0; i < tr.Length; i += 3) { int tmp = tr[i + 1]; tr[i + 1] = tr[i + 2]; tr[i + 2] = tmp; }
                wall.triangles = tr; wall.RecalculateNormals();
            }
            Piece("Wall", wall, clay, parent, true);

            var cb = new ClayShapes.Builder();
            for (int s = 0; s < rings; s += 5)
            {
                float hgt = 1.0f + 0.7f * R();
                var lean = outward[s] * (0.25f + 0.25f * R()) + new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 0.3f;
                var basePos = centre[s] + Vector3.up * 1.05f;
                const int sides = 7, lev = 4; int b0 = cb.v.Count;
                for (int l = 0; l <= lev; l++)
                {
                    float f = (float)l / lev, rad = Mathf.Lerp(0.42f, 0.13f, f);
                    var c0 = basePos + Vector3.up * (hgt * f) + lean * (f * f);
                    for (int i = 0; i <= sides; i++)
                    {
                        float b = 2f * Mathf.PI * i / sides;
                        cb.v.Add(c0 + new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b)) * rad);
                        cb.c.Add(ClayShapes.Enc(Color.Lerp(new Color(0.055f, 0.12f, 0.38f), new Color(0.2f, 0.36f, 0.8f), f), Mathf.Lerp(0.6f, 1f, f)));
                        cb.uv.Add(new Vector2(0f, 0.2f));
                    }
                }
                int tip = cb.v.Count;
                cb.v.Add(basePos + Vector3.up * (hgt + 0.12f) + lean); cb.c.Add(ClayShapes.Enc(new Color(0.24f, 0.42f, 0.88f), 1f)); cb.uv.Add(new Vector2(0f, 0.2f));
                for (int l = 0; l < lev; l++)
                    for (int i = 0; i < sides; i++)
                    {
                        int p = b0 + l * (sides + 1) + i, q = p + sides + 1;
                        cb.t.Add(p); cb.t.Add(q); cb.t.Add(p + 1); cb.t.Add(p + 1); cb.t.Add(q); cb.t.Add(q + 1);
                    }
                for (int i = 0; i < sides; i++) { int p = b0 + lev * (sides + 1) + i; cb.t.Add(p); cb.t.Add(tip); cb.t.Add(p + 1); }
            }
            Piece("Cilia", cb.ToMesh("ClayCilia", true), clay, parent, true);

            // ---- pebbles pressed into the floor, and big dim cells outside the wall ----
            var pb = new ClayShapes.Builder();
            // kept close to the floor colour: bright pebbles read as pickups
            Color[] pebble = { new Color(0.07f, 0.1f, 0.26f), new Color(0.05f, 0.13f, 0.24f), new Color(0.11f, 0.09f, 0.24f), new Color(0.04f, 0.08f, 0.18f) };
            int pebbles = Mathf.RoundToInt(half.x * half.y * 0.2f);
            for (int i = 0; i < pebbles; i++)
            {
                var at = new Vector2((R() * 2f - 1f) * (half.x - 1.5f), (R() * 2f - 1f) * (half.y - 1.5f));
                float rad = 0.14f + 0.26f * R() * R();
                pb.Blob(new Vector3(at.x, rad * 0.25f, at.y), rad, new Vector3(1f, 0.4f, 1f), pebble[rng.Next(pebble.Length)], 0f, 0.3f, 0.55f, 10, 6);
            }
            Piece("Pebbles", pb.ToMesh("ClayPebbles", false), clay, parent, true);

            var ob = new ClayShapes.Builder();
            Color[] cell = { new Color(0.045f, 0.03f, 0.12f), new Color(0.02f, 0.06f, 0.1f), new Color(0.07f, 0.03f, 0.09f) };
            int cells = Mathf.RoundToInt((half.x + half.y) * 1.1f);
            for (int i = 0; i < cells; i++)
            {
                float ang = 2f * Mathf.PI * (i + R() * 0.6f) / cells, rad = 1.1f + 1.5f * R();
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float push = 2.5f + rad + 4f * R();                                   // keep them clear of the wall, corners included
                var at = dir / Mathf.Max(Mathf.Abs(dir.x) / (half.x + push), Mathf.Abs(dir.y) / (half.y + push));
                ob.Blob(new Vector3(at.x, rad * 0.35f, at.y), rad, new Vector3(1f, 0.8f, 1f), cell[rng.Next(cell.Length)], 0f, 0.05f, 0.5f, 16, 10);
            }
            Piece("Cells outside", ob.ToMesh("ClayCells", false), clay, parent, true);
        }
    }
}
