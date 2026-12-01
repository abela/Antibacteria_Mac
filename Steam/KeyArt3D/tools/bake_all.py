"""Bake every animation frame of the test-room cast to .claymesh files (Unity reads them with ClayMeshImporter)."""
import os, sys, math, struct, json, numpy as np
from PIL import Image
import bake
OUT = 'out/meshes'

def export(m, path, yoff):
    pos = m['pos'].copy(); nrm = m['nrm'].copy()
    pos[:, 1] += yoff
    pos[:, 0] *= -1; nrm[:, 0] *= -1                      # to Unity's left-handed space, front = +Z
    q = m['quads']; tri = np.concatenate([q[:, [0, 2, 1]], q[:, [0, 3, 2]]]).astype(np.uint32)
    col = np.concatenate([np.sqrt(np.clip(m['col'], 0, 1)), m['ao'][:, None]], 1)
    col = (np.clip(col, 0, 1) * 255 + .5).astype(np.uint8)
    uv = np.clip(m['aux'][:, :2], 0, 1).astype(np.float32)
    with open(path, 'wb') as f:
        f.write(b'CLAY'); f.write(struct.pack('<ii', len(pos), tri.size))
        f.write(pos.astype('<f4').tobytes()); f.write(nrm.astype('<f4').tobytes()); f.write(col.tobytes()); f.write(uv.astype('<f4').tobytes()); f.write(tri.astype('<u4').tobytes())
    return len(pos), tri.size // 3

G = dict(FRZ=-.16, FRY=-.04)                              # game stance: feet level
RELAX = dict(HX=1.02, HY=-.42, HZ=.5, GDX=.18, GDY=-.2, GDZ=.96)
AIM = dict(HX=.78, HY=-.02, HZ=.98, GDX=-.06, GDY=.04, GDZ=1.)
def legs(k, n=4):
    ph = 2 * math.pi * k / n; s, c = math.sin(ph), math.cos(ph)
    return dict(FLZ=.42 * s, FLY=.3 * max(0., c), FRZ=-.16 - .42 * s, FRY=-.04 + .3 * max(0., -c), BOB=.05 * math.cos(2 * ph), SQ=.03 * math.cos(2 * ph),
                AFX=-1., AFY=-.5 + .08 * math.cos(2 * ph), AFZ=.45 - .3 * s), s
HERO = {}
HERO['hero_idle_0'] = dict(G, **RELAX)
HERO['hero_idle_1'] = dict(G, **RELAX, BOB=-.035, SQ=-.035)
HERO['hero_shoot_0'] = dict(G, **AIM, AFX=-.95, AFY=-.45, AFZ=.7)
HERO['hero_shoot_1'] = dict(G, **dict(AIM, HZ=.84, HY=0., GDY=.22), AFX=-.95, AFY=-.45, AFZ=.7, SQ=.03, BOB=.02)
# hit: flung back, arms out; win: both arms up, a little hop
HERO['hero_hit_0'] = dict(G, HX=1.22, HY=.32, HZ=.3, GDX=.62, GDY=.68, GDZ=.4, AFX=-1.22, AFY=.3, AFZ=.3, SQ=-.1, BOB=-.06)
HERO['hero_hit_1'] = dict(G, HX=1.15, HY=.5, HZ=.2, GDX=.5, GDY=.8, GDZ=.3, AFX=-1.15, AFY=.5, AFZ=.2, SQ=.05, BOB=.04)
HERO['hero_win_0'] = dict(G, HX=.98, HY=.9, HZ=.3, GDX=.12, GDY=.98, GDZ=.15, AFX=-.98, AFY=.82, AFZ=.3, SQ=-.03, BOB=-.02)
HERO['hero_win_1'] = dict(G, HX=.95, HY=1.02, HZ=.25, GDX=.05, GDY=1., GDZ=.1, AFX=-.95, AFY=.95, AFZ=.25, SQ=.07, BOB=.1)
for k in range(4):
    lg, s = legs(k)
    HERO['hero_run_%d' % k] = dict(lg, **dict(RELAX, HZ=.5 + .18 * s))
    HERO['hero_rungun_%d' % k] = dict(lg, **AIM)
JOBS = [(n, 'hero', ((-1.55, -1.45, -1.1), (1.6, 2.15 if 'win' in n else 1.5 if 'hit' in n else 1.15, 2.3)), .09, .04, 1.32, dict(kw, KEYWARM=1.)) for n, kw in HERO.items()]
for k in range(4):
    ph = k / 4
    JOBS.append(('corosia_%d' % k, 'corosia', ((-1.5, -1.5, -1.5), (1.5, 1.5, 1.5)), .085, .05, 1.3, {'PH': ph, 'FINE(m)': '((m)>1.1&&((m)<4.5||(m)>7.5))'}))
    JOBS.append(('rednoise_%d' % k, 'rednoise', ((-1.55, -1.05, -1.55), (1.55, 1.3, 1.55)), .09, .04, .93, {'PH': ph, 'FINE(m)': '((m)>1.1)'}))
    JOBS.append(('loctopus_%d' % k, 'loctopus', ((-1.35, -1.15, -1.35), (1.35, 1.1, 1.35)), .075, .045, 1.02, dict(PH=ph)))

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    only = sys.argv[1:]
    stats = {}; shots = []
    for name, char, box, cc, cf, yoff, kw in JOBS:
        if only and not any(name.startswith(o) for o in only): continue
        m = bake.build(char, box, cc, cf, **kw)
        v, t = export(m, '%s/%s.claymesh' % (OUT, name), yoff)
        stats[name] = t; print(name, 'verts', v, 'tris', t, flush=True)
        if name in ('hero_hit_0', 'hero_hit_1', 'hero_win_0', 'hero_win_1', 'hero_idle_0', 'hero_run_1', 'hero_shoot_0', 'hero_shoot_1', 'hero_rungun_3', 'corosia_0', 'rednoise_1', 'loctopus_1'):
            shots.append(bake.preview(m, 300, yaw=.6, pitch=.35, tx=-.1, ty=.1, scale=.36))
    json.dump(stats, open(OUT + '/stats.json', 'w'), indent=1)
    if shots:
        sh = Image.new('RGB', (300 * len(shots), 300), (9, 14, 28))
        for i, im in enumerate(shots): sh.paste(im, (i * 300, 0), im)
        sh.save('/tmp/bake_sheet.png')
    print('ALL DONE', len(stats))
