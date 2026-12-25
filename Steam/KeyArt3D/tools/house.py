"""The hero's clay house (the main menu): furniture and props as code, baked like the cast.
Run: python3 house.py [name ...]   -> out/meshes/<name>_0.claymesh + a preview sheet (/tmp/house_sheet.png).
Sizes are in model units; ClayHouse.cs scales and places them (the scale is noted on each)."""
import os, sys, math, json, numpy as np
from claynp import *

def lump(p, a=.03, f=4., seed=0.): return a * (noise(p, f, seed) - .5)
def cyl(p): return np.sqrt(p[:, 0] ** 2 + p[:, 2] ** 2)

def couch(ph=0.):
    """A worn three-seat sofa (scale 1.6, floor at the bottom). Front = +Z."""
    M = Model(); F = V(.33, .07, .085); F2 = V(.45, .115, .115); W = V(.09, .05, .045)
    M.add(lambda p: box(p, (0, -.8, -.05), (2.2, .22, .98), .07) + lump(p), F, .17, name='base')
    M.add(lambda p: box(p, (0, .08, -1.0), (2.18, .9, .1), .12) + lump(p), lambda p: cmix(F, F * .7, sstep(.2, -1., p[:, 1])), .17, name='back')
    def seats(p):
        d = np.full(len(p), 1e5, np.float32)
        for i, x in enumerate((-1.16, 0., 1.16)):
            d = np.minimum(d, box(p, (x, -.53, .2), (.44, .05, .6), .13) + lump(p, .045, 3., i * 5.))
        return d
    M.add(seats, lambda p: cmix(F2, F2 * 1.25, sstep(-.5, -.34, p[:, 1])), .13, name='seats')
    def backs(p):
        d = np.full(len(p), 1e5, np.float32)
        for i, x in enumerate((-1.16, 0., 1.16)):
            q = rot(p - V(x, .3, -.7), 0, .13)
            d = np.minimum(d, box(q, (0, 0, 0), (.42, .44, .05), .14) + lump(p, .045, 3., 9. + i * 5.))
        return d
    M.add(backs, F2, .13, name='backs')
    def arms(p):
        a = mirror(p)
        return smin(box(a, (2.02, -.5, 0.), (.2, .42, .95), .07), cap(a, (2.02, .02, -.92), (2.02, .02, .97), .3), .08) + lump(p, .035, 3.5)
    M.add(arms, lambda p: cmix(F, F * 1.3, sstep(.0, .3, p[:, 1])), .12, name='arms')
    def feet(p):
        a = np.abs(p); a[:, 1] = p[:, 1]; return rc(a, (1.95, -.98, .8), (1.95, -1.1, .8), .13, .085)
    M.add(feet, W, .07, name='feet')
    return M

def cushion(ph=0.):
    """Germ Buddy's cushion, with the dent he left in it (scale 1.5)."""
    M = Model(); C = V(.3, .85, .7)
    M.add(lambda p: smax(ell(p, (0, 0, 0), (.52, .2, .5)), -sph(p, (0, .52, 0), .42), .12) + lump(p, .02, 6.),
          lambda p: cmix(C * .8, V(.75, 1., .9), sstep(.3, .5, cyl(p)) * .6), .075, name='cushion')
    M.add(lambda p: torus(p, (0, -.02, 0), .47, .04, 1), V(.95, .95, .8), .045, name='piping')
    return M

def mug(ph=0.):
    """His mug, the same one he holds in the sitting poses (scale = the hero's)."""
    M = Model(); C = V(.78, .17, .12)
    def fn(p):
        r_ = cyl(p); d = np.maximum(r_ - .2, np.abs(p[:, 1]) - .19) - .03
        d = smax(d, -np.maximum(r_ - .155, -(p[:, 1] + .1)), .02)
        h = p - V(-.26, 0, 0); return smin(d, np.sqrt((np.sqrt(h[:, 0] ** 2 + h[:, 1] ** 2) - .11) ** 2 + h[:, 2] ** 2) - .042, .03)
    M.add(fn, C, .04, sheen=.45, name='mug')
    M.add(lambda p: np.maximum(cyl(p) - .165, np.abs(p[:, 1] - .07) - .03), V(.07, .05, .1), .05, sheen=.5, name='tea')
    return M

def gun(kind=0):
    """A toy blaster lying on its side of the story: 0 = the hero's own (same shape as in his hand), 1 = a long one, 2 = a fat one.
    The barrel runs along +Z, the grip hangs down (scale = the hero's)."""
    M = Model()
    BODY = [GOLD, V(.1, .46, .5), V(.5, .2, .62)][kind]; RING = V(.2, .27, .5); EM = [V(.45, .8, 1.), V(1., .5, .2), V(.6, 1., .5)][kind]
    L = [0., .55, -.12][kind]; R = [1., .85, 1.35][kind]
    def ax(p): return p[:, 2], np.sqrt(p[:, 0] ** 2 + p[:, 1] ** 2)
    def seg(a, r_, x0, x1, rad): return np.sqrt((a - np.clip(a, x0, x1)) ** 2 + r_ ** 2) - rad
    def body(p):
        a, r_ = ax(p)
        d = seg(a, r_, -.12, .26, .17 * (1.15 if kind == 2 else 1.))
        d = smin(d, seg(a, r_, .2, .66 + L, .085 * R), .05)
        t = np.clip((a - (.62 + L)) / .14, 0, 1)
        d = smin(d, np.sqrt((a - np.clip(a, .62 + L, .76 + L)) ** 2 + r_ ** 2) - (.085 + .075 * t) * R, .03)
        d = smax(d, -(np.sqrt((a - (.87 + L)) ** 2 + r_ ** 2) - .125 * R), .02)
        d = smin(d, sph(p, (-.02, .15, -.14), .085), .08)
        return smin(d, cap(p, (0, -.08, .06), (0, -.3, .06), .08), .04)
    M.add(body, BODY, .055, sheen=.65, name='gun')
    def rings(p):
        a, r_ = ax(p); return np.minimum(np.sqrt((a - .4) ** 2 + (r_ - .1 * R) ** 2) - .04, np.sqrt((a - (.52 + L * .6)) ** 2 + (r_ - .1 * R) ** 2) - .035)
    M.add(rings, RING, .04, sheen=.5, name='rings')
    M.add(lambda p: sph(p, (0, 0, .87 + L), .112 * R), EM, .05, glow=.6, name='tip')
    return M

def rack(ph=0.):
    """A board with pegs for the blasters he keeps on the wall (scale 1.6). The wall is at -Z."""
    M = Model(); W = V(.15, .085, .055); W2 = V(.26, .15, .09)
    M.add(lambda p: box(p, (0, 0, -.1), (1.2, .78, .07), .05) + lump(p, .025, 5.), lambda p: cmix(W, W * .65, sstep(.3, .9, noise(p * V(.4, 6., 1.), 3.))), .12, name='board')
    def pegs(p):
        a = mirror(p); d = np.full(len(p), 1e5, np.float32)
        for y in (.3, -.38):
            d = np.minimum(d, smin(cap(a, (.5, y, -.05), (.5, y + .03, .3), .05), sph(a, (.5, y + .06, .32), .075), .03))
        return d
    M.add(pegs, W2, .045, name='pegs')
    return M

def lamp(ph=0.):
    """A floor lamp with a warm shade (scale 1.4)."""
    M = Model(); MET = V(.12, .1, .13)
    M.add(lambda p: ell(p, (0, -2.32, 0), (.52, .13, .52)), MET, .08, sheen=.5, name='base')
    M.add(lambda p: cap(p, (0, -2.3, 0), (0, 1.3, 0), .055), MET, .045, sheen=.5, name='pole')
    # the shade's rims are rounded wider than a cell, or the mesher leaves them ragged
    M.add(lambda p: smax(rc(p, (0, 1.0, 0), (0, 2.2, 0), .8, .41), np.abs(p[:, 1] - 1.6) - .4, .09) - .07,
          lambda p: cmix(V(1., .62, .26), V(1., .86, .56), sstep(1.1, 2.0, p[:, 1])), .07, glow=.42, sheen=.1, name='shade')
    M.add(lambda p: sph(p, (0, 2.1, 0), .1), MET, .05, sheen=.5, name='cap')
    return M

def frame(ph=0.):
    """The photo over the couch: him and Germ Buddy, in relief (scale 1.6). The wall is at -Z."""
    M = Model(); W = V(.55, .36, .1)
    M.add(lambda p: smax(box(p, (0, 0, 0), (.82, .66, .05), .06), -box(p, (0, 0, .12), (.64, .48, .2), .02), .03) + lump(p, .02, 6.), W, .075, sheen=.5, name='frame')
    M.add(lambda p: box(p, (0, 0, -.1), (.66, .5, .08), .02), lambda p: cmix(V(.05, .1, .24), V(.12, .26, .5), sstep(-.5, .5, p[:, 1])), .11, name='photo')
    M.add(lambda p: ell(p, (-.17, -.12, .0), (.31, .29, .09)), V(.97, .91, .8), .06, sheen=.3, name='him')
    M.add(lambda p: ell(p, (.31, -.25, .0), (.17, .16, .08)), V(.3, .85, .7), .05, sheen=.3, name='buddy')
    M.add(lambda p: np.minimum(np.minimum(sph(p, (-.26, -.06, .08), .045), sph(p, (-.08, -.06, .08), .045)),
                               np.minimum(sph(p, (.26, -.22, .075), .035), sph(p, (.36, -.22, .075), .035))), DARK, .03, sheen=.6, name='eyes')
    M.add(lambda p: cap(p, (-.21, -.22, .08), (-.12, -.22, .08), .02), V(.3, .05, .1), .025, name='mouth')
    return M

def window(ph=0.):
    """A window onto the slide, lit from outside by the big lamp (scale 1.7). The wall is at -Z."""
    M = Model(); W = V(.15, .085, .055)
    def fr(p):
        d = smax(box(p, (0, 0, 0), (1.0, 1.25, .08), .07), -box(p, (0, 0, 0), (.82, 1.07, .5), .02), .03)
        d = np.minimum(d, box(p, (0, 0, 0), (.04, 1.1, .045), .03)); d = np.minimum(d, box(p, (0, .12, 0), (.85, .04, .045), .03))
        return np.minimum(d, box(p, (0, -1.36, .12), (1.14, .05, .16), .05)) + lump(p, .02, 5.)
    M.add(fr, W, .085, name='frame')
    M.add(lambda p: box(p, (0, 0, -.14), (.86, 1.1, .08), .02), lambda p: cmix(V(.08, .17, .5), V(.3, .55, 1.), sstep(-1.1, 1.2, p[:, 1] + .3 * p[:, 0])), .15, glow=.4, sheen=.5, name='pane')
    return M

def door(ph=0.):
    """The front door (scale 2.3). The hinge is at x = 0 and the door runs to +X; the room side is +Z."""
    M = Model(); C = V(.07, .19, .2); C2 = V(.045, .12, .13)
    def slab(p):
        d = box(p, (.915, 0, 0), (.86, 1.2, .09), .05)
        for (y, h) in ((.6, .4), (-.52, .48)):
            d = smax(d, -box(p, (.915, y, .24), (.54, h, .1), .05), .07)      # soft-edged panels pressed into the room side
        return d + lump(p, .015, 4.)
    M.add(slab, lambda p: cmix(C, C2, sstep(.12, .05, p[:, 2])), .08, sheen=.3, name='door')
    M.add(lambda p: smin(sph(p, (1.58, -.08, .22), .1), cap(p, (1.58, -.08, .1), (1.58, -.08, .2), .045), .03), GOLD, .045, sheen=.65, name='knob')
    return M

def doorframe(ph=0.):
    """Posts and lintel round the door opening (scale 2.3, centred on the opening). The room side is +Z."""
    M = Model(); W = V(.15, .085, .055)
    def fn(p):
        a = mirror(p); return np.minimum(box(a, (1.03, -.02, 0), (.07, 1.3, .12), .05), box(p, (0, 1.34, 0), (1.15, .07, .12), .05)) + lump(p, .02, 5.)
    M.add(fn, W, .085, name='frame')
    return M

# ---- the opening film (ClayIntro.cs): the slide under the lamp, the town on it, the germ street ----

def slab(ph=0.):
    """A plain tile, one unit square and a fifth thick: floors, the table and the glass slide (stretched and tinted in ClayIntro)."""
    M = Model()
    M.add(lambda p: box(p, (0, 0, 0), (.44, .04, .44), .06) + lump(p, .004, 5.), V(.92, .92, .92), .05, sheen=.45, name='slab')
    return M

def hut(ph=0.):
    """A tiny clay house for the town on the slide (about 0.9 wide, 1.2 tall, front toward -z): walls, a pitched roof, a door, a lit window."""
    M = Model()
    M.add(lambda p: box(p, (0, .35, 0), (.36, .31, .3), .05) + lump(p, .012, 5.), V(.93, .86, .72), .06, name='walls')
    def roof(p):
        q = p - V(0, .72, 0)
        d = np.maximum(np.abs(q[:, 0]) * .72 + q[:, 1] * .69 - .33, -q[:, 1] - .02)          # a prism along z
        return np.maximum(d, np.abs(q[:, 2]) - .4) - .05
    M.add(roof, V(.72, .25, .2), .06, name='roof')
    M.add(lambda p: box(p, (-.15, .2, -.36), (.07, .15, .02), .02), V(.3, .18, .12), .04, name='door')
    M.add(lambda p: box(p, (.16, .42, -.36), (.07, .07, .02), .02), V(1., .85, .45), .04, glow=.7, name='window')
    M.add(lambda p: box(p, (.18, 1.0, .1), (.05, .14, .05), .03), V(.5, .3, .25), .045, name='chimney')
    return M

def shop(ph=0.):
    """A shopfront for the germ street (about 2.4 wide, 2 tall, front toward -z): cornice, striped awning, lit window, door, a blank sign."""
    M = Model()
    M.add(lambda p: box(p, (0, .95, .1), (1.05, .88, .5), .07) + lump(p, .015, 3.), V(.62, .66, .8), .09, name='walls')
    M.add(lambda p: box(p, (0, 1.92, .1), (1.12, .05, .56), .06), V(.35, .36, .5), .07, name='cornice')
    def awn(p):
        q = p - V(0, 1.25, -.74); c, s_ = math.cos(.5), math.sin(.5)
        y = q[:, 1] * c - q[:, 2] * s_; z = q[:, 1] * s_ + q[:, 2] * c                          # tipped down toward the street
        return box(np.stack([q[:, 0], y, z], 1), (0, 0, 0), (.98, .03, .26), .05)
    M.add(awn, lambda p: cmix(V(.85, .2, .2), V(.95, .92, .85), np.floor(p[:, 0] * 2.6 + 10.) % 2.), .06, name='awning')
    M.add(lambda p: box(p, (.35, .66, -.5), (.5, .32, .03), .03), V(1., .86, .5), .06, glow=.55, name='window')
    M.add(lambda p: box(p, (-.62, .5, -.5), (.2, .42, .03), .03), V(.25, .2, .3), .06, name='door')
    M.add(lambda p: box(p, (0, 1.6, -.5), (.7, .13, .03), .03), V(.95, .9, .75), .06, name='sign')
    return M

def hat(ph=0.):
    """A mobster's hat for the germs (about 1 across the brim): a crown with a pinch, a brim, a band."""
    M = Model(); C = V(.13, .12, .16)
    def crown(p):
        d = smax(rc(p, (0, .02, 0), (0, .38, 0), .31, .26), np.abs(p[:, 1] - .2) - .2, .05) - .03
        return smax(d, -cap(p, (0, .54, -.3), (0, .54, .3), .16), .06)                          # the pinch along the top
    M.add(crown, C, .045, sheen=.3, name='crown')
    M.add(lambda p: ell(p, (0, .04, 0), (.52, .06, .5)), C * 1.25, .04, sheen=.3, name='brim')
    M.add(lambda p: np.maximum(np.abs(cyl(p) - .325) - .025, np.abs(p[:, 1] - .12) - .05) - .01, V(.75, .2, .22), .04, name='band')
    return M

def desklamp(ph=0.):
    """The lamp over the slide: a hooded head with a lit bulb, on an arm that leaves the picture (about 2.6 across, opening down)."""
    M = Model(); MET = V(.16, .17, .22)
    def outer(p): return smax(rc(p, (0, 0, 0), (0, 1.1, 0), 1.25, .5), np.abs(p[:, 1] - .55) - .58, .1) - .06
    def inner(p): return rc(p, (0, -.3, 0), (0, .92, 0), 1.16, .36)
    M.add(lambda p: smax(outer(p), -inner(p), .08), MET, .1, sheen=.5, name='hood')
    # the lit inside is one solid plug of light (a thin lining meshes ragged), with the bulb bulging out of it
    M.add(lambda p: smax(inner(p) + .05, np.abs(p[:, 1] - .42) - .36, .06), V(1., .93, .72), .09, glow=.6, name='light')
    M.add(lambda p: sph(p, (0, .16, 0), .3), V(1., .97, .85), .07, glow=1., name='bulb')
    M.add(lambda p: smin(cap(p, (0, 1.1, 0), (1.7, 3.2, .3), .12), sph(p, (0, 1.15, 0), .2), .08), MET, .08, sheen=.5, name='arm')
    return M

JOBS = {
    'couch': couch, 'cushion': cushion, 'mug': mug, 'gun': lambda ph: gun(0), 'gunlong': lambda ph: gun(1), 'gunfat': lambda ph: gun(2),
    'rack': rack, 'lamp': lamp, 'frame': frame, 'window': window, 'door': door, 'doorframe': doorframe,
    'slab': slab, 'hut': hut, 'shop': shop, 'hat': hat, 'desklamp': desklamp,
}
# the door keeps its own height; everything else stands on the floor (lowest point at 0)
if __name__ == '__main__':
    import bake
    from PIL import Image, ImageDraw
    OUT = 'out/meshes'; os.makedirs(OUT, exist_ok=True)
    only = [a for a in sys.argv[1:] if not a.startswith('-')]; shots = []; info = {}
    for name, fn in JOBS.items():
        if only and name not in only: continue
        m = build(fn(0.), verbose=True)
        lo, hi = m['pos'].min(0), m['pos'].max(0)
        yoff = 0. if name in ('mug', 'gun', 'gunlong', 'gunfat') else None        # held things keep their own origin
        v, t = export(m, '%s/%s_0.claymesh' % (OUT, name), yoff)
        info[name] = dict(tris=t, lo=[round(float(x), 3) for x in lo], hi=[round(float(x), 3) for x in hi])
        print(name, 'tris', t, 'lo', info[name]['lo'], 'hi', info[name]['hi'], flush=True)
        if '-q' not in sys.argv: shots.append((name, t, bake.preview(m, 300, yaw=.5, pitch=.4, tx=0., ty=0., scale=.36)))
    json.dump(info, open(OUT + '/house.json', 'w'), indent=1)
    if shots:
        cols = 6; rows = (len(shots) + cols - 1) // cols
        sh = Image.new('RGB', (300 * cols, 320 * rows), (9, 14, 28)); d = ImageDraw.Draw(sh)
        for i, (n, t, im) in enumerate(shots):
            sh.paste(im, ((i % cols) * 300, (i // cols) * 320), im); d.text(((i % cols) * 300 + 6, (i // cols) * 320 + 302), '%s  %d tris' % (n, t), fill=(230, 230, 200))
        sh.save('/tmp/house_sheet.png'); print('sheet saved', sh.size)
