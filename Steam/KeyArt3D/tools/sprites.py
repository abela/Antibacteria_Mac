"""Render every character sprite (beauty + glow pass) once, cropped to its alpha box."""
import os, sys, json, numpy as np, r3d
from PIL import Image
OUT = 'out/sprites'
# name: (model, size px, camera/light settings)
S = {
 'hero':      ('hero', 1300, dict(TAX=.3, DIST=10.5, KEYWARM=1., KEYINT=1.3)),
 'hero_up':   ('hero', 1300, dict(TAX=.15, TAY=.15, DIST=10.5, KEYWARM=1., KEYINT=1.3, GDX=.3, GDY=.92, GDZ=.38)),
 'boss':      ('boss', 2400, dict(DIST=8.6, PITCH=.14, RIM2=1.5, KEYINT=.75)),
 'red_a':     ('rednoise', 520, dict(DIST=10.5, YAW=.5, PITCH=.1)),
 'red_b':     ('rednoise', 520, dict(DIST=10.5, YAW=-.5, PITCH=.05)),
 'red_c':     ('rednoise', 520, dict(DIST=10.5, YAW=.1, PITCH=.25)),
 'corosia_l': ('corosia', 700, dict(DIST=10., YAW=.45)),
 'corosia_r': ('corosia', 700, dict(DIST=10., YAW=-.4, PITCH=.1)),
 'loctopus':  ('loctopus', 800, dict(DIST=10., TAY=-.1, YAW=.45)),
 'sunux':     ('sunux', 700, dict(DIST=11., YAW=-.3)),
 'shooter':   ('shooter', 900, dict(DIST=9.6, TAY=-.1, YAW=-.5)),
 'tentacle':  ('tentacle', 800, dict(DIST=12., YAW=.3)),
 'pillar':    ('pillar', 1200, dict(DIST=14.5, TAX=-.7, TAY=.2, YAW=-.35)),
}
GLOW = {'hero', 'hero_up', 'boss', 'sunux', 'shooter', 'tentacle'}

def run(names):
    os.makedirs(OUT, exist_ok=True)
    for n in names:
        model, size, kw = S[n]
        im = r3d.render(model, None, size=size, ss=2, **kw)
        a = np.array(im)[..., 3]
        ys, xs = np.where(a > 8)
        box = (max(xs.min() - 6, 0), max(ys.min() - 6, 0), min(xs.max() + 7, size), min(ys.max() + 7, size))
        im.crop(box).save('%s/%s.png' % (OUT, n))
        if n in GLOW:
            g = r3d.render(model, None, size=size, ss=2, PASS=1, **kw)
            g.crop(box).save('%s/%s_glow.png' % (OUT, n))
        print(n, box, flush=True)

if __name__ == '__main__':
    run(sys.argv[1:] or list(S))
