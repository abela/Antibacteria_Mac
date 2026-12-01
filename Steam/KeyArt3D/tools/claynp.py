"""Low-poly clay models from code, without a browser: shapes are signed-distance functions in numpy, every part is
meshed on its own grid at a cell size that fits it (big body coarse, face fine), then coloured, shaded (baked occlusion)
and written as .claymesh. Model space: +Y up, +Z front (the face), feet end up at y = 0."""
import math, struct, numpy as np
from bake import surface_nets

PI = math.pi
V = lambda *a: np.array(a, np.float32)

# ---------------------------------------------------------------- distance functions (p is (N,3))
def length(v): return np.sqrt((v * v).sum(-1))
def norm(v): v = np.asarray(v, np.float32); return v / (np.linalg.norm(v) + 1e-9)
def smin(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0., 1.); return b + (a - b) * h - k * h * (1. - h)
def smax(a, b, k): return -smin(-a, -b, k)
def sph(p, c, r): return length(p - V(*c)) - r
def ell(p, c, r):
    q = p - V(*c); r = V(*r); k0 = length(q / r); k1 = length(q / (r * r)); return k0 * (k0 - 1.) / np.maximum(k1, 1e-4)
def cap(p, a, b, r):
    a = V(*a); b = V(*b); pa = p - a; ba = b - a; h = np.clip((pa @ ba) / (ba @ ba), 0., 1.); return length(pa - h[:, None] * ba) - r
def rc(p, a, b, r1, r2):
    """Round cone from a (radius r1) to b (radius r2)."""
    a = V(*a); b = V(*b); ba = b - a; l2 = float(ba @ ba); rr = r1 - r2; a2 = l2 - rr * rr; il2 = 1. / l2
    pa = p - a; y = pa @ ba; z = y - l2; xv = pa * l2 - y[:, None] * ba; x2 = (xv * xv).sum(-1); y2 = y * y * l2; z2 = z * z * l2
    k = np.sign(rr) * rr * rr * x2
    d = (np.sqrt(np.maximum(x2 * a2 * il2, 0.)) + y * rr) * il2 - r1
    d = np.where(np.sign(y) * a2 * y2 < k, np.sqrt(x2 + y2) * il2 - r1, d)
    d = np.where(np.sign(z) * a2 * z2 > k, np.sqrt(x2 + z2) * il2 - r2, d)
    return d
def torus(p, c, R, r, axis=1):
    q = p - V(*c); o = [i for i in range(3) if i != axis]
    return np.sqrt((np.sqrt(q[:, o[0]] ** 2 + q[:, o[1]] ** 2) - R) ** 2 + q[:, axis] ** 2) - r
def box(p, c, b, r=0.):
    q = np.abs(p - V(*c)) - V(*b); return length(np.maximum(q, 0.)) + np.minimum(q.max(-1), 0.) - r
def rot(p, ax, ang):
    """Rotate points about an axis (0 x, 1 y, 2 z)."""
    c, s = math.cos(ang), math.sin(ang); i, j = [(1, 2), (2, 0), (0, 1)][ax]; q = p.copy()
    q[:, i] = c * p[:, i] - s * p[:, j]; q[:, j] = s * p[:, i] + c * p[:, j]; return q
def mirror(p): q = p.copy(); q[:, 0] = np.abs(q[:, 0]); return q
def sector(p, n, axis=1, phase=0.):
    """Fold space into one of n equal wedges around an axis: model one spike or leg, get n of them."""
    o = [i for i in range(3) if i != axis]
    if axis == 1: o = [2, 0]                                    # keep handedness: angle from +Z toward +X
    an = np.arctan2(p[:, o[1]], p[:, o[0]]) - phase; l = np.sqrt(p[:, o[0]] ** 2 + p[:, o[1]] ** 2)
    seg = 2 * PI / n; a1 = np.mod(an + seg * .5, seg) - seg * .5
    q = p.copy(); q[:, o[0]] = l * np.cos(a1); q[:, o[1]] = l * np.sin(a1); return q
def noise(p, f=6., seed=0.):
    """Cheap smooth lumpiness (sum of sines), enough for clay unevenness."""
    q = p * f + seed
    return (np.sin(q[:, 0] * 1.7 + 1.3 * np.sin(q[:, 1] * 1.1)) * np.sin(q[:, 1] * 1.9 + q[:, 2]) * np.sin(q[:, 2] * 1.3 + q[:, 0] * .7)) * .5 + .5
def cmix(a, b, t):
    """Blend two colours ((3,) or (N,3)) by a per-point amount t (N,)."""
    a = np.asarray(a, np.float32); b = np.asarray(b, np.float32); t = np.clip(np.asarray(t, np.float32), 0., 1.)[:, None]; return a + (b - a) * t
def squash(w, amt=.06, lift=0.):
    """Warp for a breathing/bouncing body: w>0 taller and thinner, w<0 squat; lift raises it off the floor."""
    def f(p):
        q = p.copy(); q[:, 1] = (q[:, 1] - lift) / (1. + amt * w); q[:, 0] /= (1. - amt * .5 * w); q[:, 2] /= (1. - amt * .5 * w); return q
    return f
def sstep(e0, e1, x): t = np.clip((x - e0) / (e1 - e0), 0., 1.); return t * t * (3. - 2. * t)

WHITE = V(.96, .96, 1.); DARK = V(.05, .04, .08); TOOTH = V(.98, .95, .86); GOLD = V(1., .6, .13); TONGUE = V(.95, .42, .5)

# ---------------------------------------------------------------- a model = a list of parts
class Model:
    def __init__(self, warp=None):
        self.parts = []; self.warp = warp
    def add(self, fn, col, cell, sheen=.17, glow=0., name=''):
        """fn(p) -> distance; col = (r,g,b) or fn(p) -> (N,3) linear colour; cell = mesh cell size for this part."""
        w = self.warp
        if w is not None:
            f0 = fn; fn = lambda p, f0=f0: f0(w(p))
            if callable(col): c0 = col; col = lambda p, c0=c0: c0(w(p))
        self.parts.append(dict(fn=fn, col=col, cell=cell, sheen=sheen, glow=glow, name=name)); return self
    def full(self, p, skip=-1):
        d = np.full(len(p), 1e5, np.float32)
        for i, pt in enumerate(self.parts):
            if i != skip: d = np.minimum(d, pt['fn'](p))
        return d

    # --- face kit (mirrored in x when sym) ---
    def eye(self, c, r, look=(0, -.05, 1), pupil=.5, sym=True, lid=None, lidcol=None, white=WHITE, cell=None, shine=True, iris=None):
        m = mirror if sym else (lambda p: p)
        look = norm(look); c = V(*c); cell = cell or r / 2.2
        self.add(lambda p: sph(m(p), c, r), white, cell, sheen=.45, name='eye')
        pc = c + look * r * (1. - pupil * .42); pr = r * pupil
        self.add(lambda p: sph(m(p), pc, pr), iris if iris is not None else DARK, max(pr / 2.2, .03), sheen=.6, name='pupil')
        if shine:
            sc = c + norm(look + V(-.3, .32, 0.)) * r * (1.02); sr = r * .15
            self.add(lambda p: sph(m(p), sc, sr), V(1, 1, 1), max(sr / 1.3, .025), glow=.5, name='shine')
        if lid is not None:
            n, h = lid; n = norm(n)
            self.add(lambda p: np.maximum(sph(m(p), c, r * 1.1), h * r - (m(p) - c) @ n), lidcol, cell, name='lid')
    def mouth(self, c, w, h=.05, curve=1.2, depth=.035, col=V(.2, .04, .09), cell=None):
        """A dark smile (curve>0) or frown (curve<0) pressed into the surface around c (on the +Z side)."""
        c = V(*c)
        def fn(p):
            q = p - c; q = q.copy(); q[:, 1] -= curve * q[:, 0] * q[:, 0]
            return cap(q, (-w, 0, 0), (w, 0, 0), h)
        self.add(fn, col, cell or max(h * .8, .03), sheen=.05, name='mouth')
    def teeth(self, pts, r=.05, long=.09, col=TOOTH):
        def fn(p):
            d = np.full(len(p), 1e5, np.float32)
            for (x, y, z, s) in pts: d = np.minimum(d, rc(p, (x, y, z), (x, y - s * long, z + .01), r, r * .35))
            return d
        self.add(fn, col, max(r * .7, .028), sheen=.4, name='teeth')

# ---------------------------------------------------------------- meshing
def bounds(fn, lo=-2.6, hi=2.6, step=.11, pad=.02):
    g = np.arange(lo, hi + step, step, dtype=np.float32)
    X, Y, Z = np.meshgrid(g, g, g, indexing='ij'); p = np.stack([X.ravel(), Y.ravel(), Z.ravel()], 1)
    d = fn(p); m = d < step * .9
    if not m.any(): m = d < d.min() + step
    q = p[m]; return q.min(0) - step - pad, q.max(0) + step + pad

def grad(fn, p, e=.012):
    g = np.stack([fn(p + V(e, 0, 0)) - fn(p - V(e, 0, 0)), fn(p + V(0, e, 0)) - fn(p - V(0, e, 0)), fn(p + V(0, 0, e)) - fn(p - V(0, 0, e))], 1)
    return g / (np.linalg.norm(g, axis=1, keepdims=True) + 1e-9)

DETAIL = 1.22        # every part's cell size is multiplied by this: higher = fewer triangles

def build(M, cull=.03, verbose=False):
    P, N, C, A, X, Q = [], [], [], [], [], []; off = 0; counts = {}
    for i, pt in enumerate(M.parts):
        fn = pt['fn']; cell = pt['cell'] * DETAIL
        lo, hi = bounds(fn)
        lo -= cell * 1.5; hi += cell * 1.5
        n = np.maximum(2, np.ceil((hi - lo) / cell).astype(int) + 1)
        gx, gy, gz = [lo[k] + np.arange(n[k], dtype=np.float32) * cell for k in range(3)]
        Z, Y, Xg = np.meshgrid(gz, gy, gx, indexing='ij')
        p = np.stack([Xg.ravel(), Y.ravel(), Z.ravel()], 1)
        vol = dict(d=fn(p).reshape(n[2], n[1], n[0]).astype(np.float32), cell=cell, origin=lo.astype(np.float32))
        pos, q = surface_nets(vol)
        if len(q) == 0: continue
        for _ in range(2):                                         # pull vertices onto the true surface: smoother low-poly silhouettes
            pos = pos - grad(fn, pos) * fn(pos)[:, None]
        nr = grad(fn, pos)
        ctr = pos[q].mean(1)
        fnm = np.cross(pos[q[:, 1]] - pos[q[:, 0]], pos[q[:, 2]] - pos[q[:, 0]])
        bad = (fnm * grad(fn, ctr)).sum(1) < 0; q[bad] = q[bad][:, ::-1]
        keep = M.full(ctr, skip=i) > -cull                         # drop faces buried inside other parts
        q = q[keep]
        if len(q) == 0: continue
        used = np.unique(q); remap = -np.ones(len(pos), np.int64); remap[used] = np.arange(len(used))
        pos = pos[used]; nr = nr[used]; q = remap[q]
        col = pt['col'](pos) if callable(pt['col']) else np.tile(np.asarray(pt['col'], np.float32), (len(pos), 1))
        ao = np.zeros(len(pos), np.float32)
        for h, w in ((.06, 1.), (.12, .8), (.2, .6), (.28, .45)):
            ao += w * np.clip(h - M.full(pos + nr * h), 0, None) / h
        ao = np.clip(1 - .42 * ao, .25, 1)
        aux = np.zeros((len(pos), 3), np.float32); aux[:, 0] = pt['glow']; aux[:, 1] = pt['sheen']
        P.append(pos); N.append(nr); C.append(np.clip(col, 0, 1).astype(np.float32)); A.append(ao); X.append(aux); Q.append(q + off); off += len(pos)
        counts[pt['name'] or str(i)] = counts.get(pt['name'] or str(i), 0) + len(q) * 2
    m = dict(pos=np.concatenate(P), nrm=np.concatenate(N), col=np.concatenate(C), ao=np.concatenate(A), aux=np.concatenate(X), quads=np.concatenate(Q))
    if verbose: print('  parts:', counts, 'total', len(m['quads']) * 2)
    return m

def export(m, path, yoff=None):
    pos = m['pos'].copy(); nrm = m['nrm'].copy()
    pos[:, 1] += (-pos[:, 1].min() if yoff is None else yoff)
    pos[:, 0] *= -1; nrm[:, 0] *= -1                               # to Unity's left-handed space, front = +Z
    q = m['quads']; tri = np.concatenate([q[:, [0, 2, 1]], q[:, [0, 3, 2]]]).astype(np.uint32)
    col = np.concatenate([np.sqrt(np.clip(m['col'], 0, 1)), m['ao'][:, None]], 1)
    col = (np.clip(col, 0, 1) * 255 + .5).astype(np.uint8)
    uv = np.clip(m['aux'][:, :2], 0, 1).astype(np.float32)
    with open(path, 'wb') as f:
        f.write(b'CLAY'); f.write(struct.pack('<ii', len(pos), tri.size))
        f.write(pos.astype('<f4').tobytes()); f.write(nrm.astype('<f4').tobytes()); f.write(col.tobytes()); f.write(uv.astype('<f4').tobytes()); f.write(tri.astype('<u4').tobytes())
    return len(pos), tri.size // 3
