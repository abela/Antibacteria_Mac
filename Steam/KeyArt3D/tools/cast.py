"""The clay cast of AntiBacteria, as code. Each function returns a Model for one animation phase (ph in 0..1).
Run: python3 cast.py [name ...]   -> out/meshes/<name>_<frame>.claymesh + a preview sheet."""
import os, sys, math, json, numpy as np
from claynp import *

def wave(ph, k=1.): return math.sin(2 * PI * ph * k)

def feet(M, col, w=0., y=-.8, x=.3, z=.14, r=(.2, .11, .26), cell=.075):
    M.add(lambda p: np.minimum(ell(p, (x, y + .09 * max(w, 0), z + .08 * w), r), ell(p, (-x, y + .09 * max(-w, 0), z - .08 * w), r)), col, cell, name='feet')

def arms(M, col, w=0., sh=(.66, -.05, .2), hand=(.98, .3, .34), r=.1, cell=.065):
    hd = (hand[0], hand[1] + .18 * w, hand[2])
    def fn(p):
        a = mirror(p); return smin(cap(a, sh, hd, r), sph(a, (hd[0] + .04, hd[1] + .05, hd[2] + .02), r * 1.5), .06)
    M.add(fn, col, cell, name='arms')

def body(M, r, col, belly=None, c=(0, 0, 0), cell=.15, lumps=0., spots=None, sheen=.2, extra=None, name='body'):
    def fn(p):
        d = ell(p, c, r)
        if lumps: d = d + lumps * (noise(p, 5.) - .5)
        if extra is not None: d = extra(p, d)
        return d
    def cf(p):
        k = np.tile(np.asarray(col, np.float32), (len(p), 1))
        if belly is not None: k = cmix(k, belly, sstep(.05, -.75, p[:, 1] - c[1]) * .55)
        if spots is not None: k = cmix(k, spots[0], sstep(spots[1], spots[1] + .12, noise(p, spots[2], 3.)) * .6)
        return k
    M.add(fn, cf, cell, sheen=sheen, name=name)

# ================================================================= small enemies

def bigcorosia(ph):
    """BigBlueCorosia: a heavy teal cyclops with stubby spikes. Slow and hard to put down."""
    w = wave(ph); M = Model(squash(w, .05)); B = V(.12, .46, .6); B2 = V(.5, .85, .8)
    body(M, (.95, .88, .92), B, belly=B2, lumps=.05, spots=(V(.07, .3, .45), .55, 6.), cell=.17)
    def spikes(p):
        q = sector(p, 8, 1, .2); d = rc(q, (0, .05, .7), (0, .22, 1.18 + .05 * w), .2, .07)
        return np.minimum(d, rc(p, (0, .7, 0), (0, 1.12 + .05 * w, -.05), .2, .07))
    M.add(spikes, lambda p: cmix(B, B2, sstep(.8, 1.2, length(p))), .1, name='spikes')
    M.eye((0, .16, .78), .34, look=(0, .0, 1), pupil=.6, sym=False, iris=V(.9, .1, .08), lid=((0, 1, .2), .5), lidcol=B, cell=.1)
    M.add(lambda p: sph(p, (0, .16, 1.11), .09), DARK, .04, sheen=.6, name='slit')
    M.mouth((0, -.42, .8), .22, .05, curve=-1.0)
    feet(M, V(.07, .3, .45), w, y=-.86, x=.42, r=(.24, .12, .3))
    return M

def shooter(ph):
    """ShootingCorosia: a blue turret with four muzzles that fires as it turns. Its one eye looks up at you."""
    w = wave(ph); M = Model(); B = V(.16, .36, .92); B2 = V(.98, .5, .66)
    body(M, (.84, .7 + .03 * w, .84), B, belly=V(.4, .62, 1.), spots=(V(.08, .2, .65), .6, 6.), cell=.16)
    def guns(p):
        q = sector(p, 4, 1); k = 1. + .07 * w
        return smin(rc(q, (0, -.05, .6), (0, -.05, 1.12 * k), .26, .2), torus(rot(q, 0, PI / 2), (0, -1.14 * k, -.05), .2, .075, 1), .05)
    M.add(guns, lambda p: cmix(B, B2, sstep(.95, 1.1, np.sqrt(p[:, 0] ** 2 + p[:, 2] ** 2))), .085, name='guns')
    M.add(lambda p: sph(sector(p, 4, 1), (0, -.05, 1.1 * (1. + .07 * w)), .16), V(.05, .03, .1), .07, sheen=.05, name='bore')
    M.eye((0, .62, .22), .3, look=(0, .75, .65), pupil=.5, sym=False, lid=((0, .4, -1.), .1), lidcol=B, cell=.09)
    feet(M, V(.08, .2, .65), 0., y=-.72, x=.36)
    return M

def spiral(ph):
    """SpiralCorosia: a snail with a soft-serve shell that corkscrews across the dish."""
    w = wave(ph); M = Model(); S1 = V(.2, .72, .78); S2 = V(.95, .9, .6); B = V(.95, .62, .3)
    def shell(p):
        d = ell(p, (0, -.1, -.15), (.78, .55, .78))
        d = smin(d, ell(p, (.05, .38 + .02 * w, -.2), (.56, .36, .56)), .06)
        d = smin(d, ell(p, (-.03, .74 + .04 * w, -.24), (.36, .26, .36)), .05)
        return smin(d, sph(p, (.04, 1.0 + .06 * w, -.26), .17), .05)
    M.add(shell, lambda p: cmix(S1, S2, sstep(-.25, .25, np.sin(p[:, 1] * 8.5 + np.arctan2(p[:, 0], p[:, 2] + .2) * 1.0))), .13, sheen=.35, name='shell')
    def head(p):
        d = ell(p, (0, -.42, .62), (.42, .32, .46))
        a = mirror(p); return smin(d, smin(cap(a, (.16, -.25, .8), (.24, .12 + .05 * w, .98), .055), sph(a, (.25, .2 + .05 * w, 1.0), .11), .04), .08)
    M.add(head, B, .085, name='head')
    M.add(lambda p: sph(mirror(p), (.265, .22 + .05 * wave(ph), 1.07), .06), DARK, .035, sheen=.6, name='pupil')
    M.mouth((0, -.5, 1.05), .1, .035, curve=1.5)
    M.add(lambda p: ell(p, (0, -.7, .1), (.6, .12, .85)), V(.85, .5, .25), .1, name='foot')
    return M

def sunux(ph):
    """Sunux: a smug little sun. Sits and sprays bullets from its rays while it turns."""
    w = wave(ph); M = Model(); B = V(1., .5, .08); B2 = V(1., .8, .3)
    body(M, (.74, .66, .74), B, belly=B2, cell=.15, sheen=.3)
    def rays(p):
        q = sector(p, 8, 1); d = rc(q, (0, -.02, .6), (0, .0, 1.38 + .1 * w), .2, .04)
        u = sector(p, 8, 1, PI / 8); return np.minimum(d, rc(u, (0, -.06, .6), (0, -.06, 1.08 - .08 * w), .13, .035))
    M.add(rays, lambda p: cmix(V(1., .42, .06), V(1., .88, .35), sstep(.8, 1.4, np.sqrt(p[:, 0] ** 2 + p[:, 2] ** 2))), .075, glow=.18, name='rays')
    M.eye((0, .46, .3), .34, look=(0, .7, .7), pupil=.6, sym=False, iris=V(.85, .1, .05), lid=((0, .3, -1.), .25), lidcol=B, cell=.1)
    M.add(lambda p: sph(p, V(0, .46, .3) + norm((0, .7, .7)) * .335, .1), DARK, .045, sheen=.6, name='slit')
    M.mouth((0, -.1, .72), .2, .04, curve=.9)
    return M

def tentacle(ph):
    """Tentacle: one big eye on a ring of hooked legs. Slow, turning, cannot be killed."""
    w = wave(ph); M = Model(); B = V(.26, .66, .26); B2 = V(.1, .32, .16)
    body(M, (.6, .5, .6), B, spots=(V(.6, .85, .3), .55, 7.), cell=.14)
    def legs(p):
        q = sector(p, 9, 1); k = 1. + .08 * w
        return smin(rc(q, (0, -.1, .4), (.05, -.34, .92 * k), .13, .08), rc(q, (.05, -.34, .92 * k), (-.06, .12 + .1 * w, 1.5 * k), .08, .02), .05)
    M.add(legs, lambda p: cmix(B, B2, sstep(.5, 1.4, np.sqrt(p[:, 0] ** 2 + p[:, 2] ** 2))), .075, name='legs')
    M.eye((0, .26, .12), .46, look=(0, .8, .6), pupil=.6, sym=False, iris=V(1., .8, .12), lid=((0, .2, -1.), .3), lidcol=B, cell=.115)
    M.add(lambda p: ell(p, V(0, .26, .12) + norm((0, .8, .6)) * .45, (.06, .16, .16)), DARK, .045, sheen=.6, name='slit')
    return M

def adrenalium(ph):
    """Adrenalium: a twitchy yellow crystal that dashes straight at you."""
    w = wave(ph); M = Model(squash(w, .05)); B = V(.98, .78, .12); B2 = V(1., .95, .55)
    def gem(p):
        q = np.abs(p * V(1., .9, 1.)); return (q[:, 0] + q[:, 1] + q[:, 2] - .8) * .577 - .12
    Z = lambda x, y: 1.0 - abs(x) - .9 * abs(y)                    # the front facet
    M.add(gem, lambda p: cmix(B, B2, sstep(.2, .9, p[:, 1]) * .6), .15, sheen=.5, name='body')
    M.add(lambda p: sph(p, (0, .5, Z(0, .5) - .02), .14), V(.95, .1, .06), .06, glow=.4, sheen=.6, name='core')
    M.eye((.24, .1, Z(.24, .1) - .06), .16, look=(.25, .2, 1), pupil=.5, lid=((-.7, 1, .2), .1), lidcol=B, cell=.06)
    M.mouth((0, -.22, Z(0, -.22) - .03), .13, .04, curve=-1.2)
    feet(M, V(.8, .5, .05), w, y=-.98, x=.26, r=(.17, .1, .22))
    def bolts(p):
        a = mirror(p); return rc(a, (.7, .15, 0), (1.2 + .08 * w, .45, -.1), .11, .03)
    M.add(bolts, B2, .07, name='horns')
    return M

def hunter(ph):
    """BigHunterus: all mouth. A big rust-orange lump that homes in with its jaws open."""
    w = wave(ph); M = Model(squash(w, .04)); B = V(.72, .28, .14); B2 = V(.95, .6, .35)
    gape = .42 + .06 * w
    body(M, (.98, .86, .95), B, belly=B2, lumps=.06, cell=.17, extra=lambda p, d: smax(d, -sph(p, (0, .0, .78), gape), .05))
    M.add(lambda p: np.maximum(sph(p, (0, 0, .7), gape + .1), sph(p, (0, 0, 0), .9)), V(.12, .02, .05), .1, sheen=.05, name='maw')
    def teeth(p):
        q = rot(p - V(0, 0, .82), 0, 0); u = sector(q, 9, 2); return rc(u, (gape + .02, 0, .02), (gape - .2, 0, .1), .075, .02)
    M.add(teeth, TOOTH, .05, sheen=.4, name='teeth')
    M.add(lambda p: ell(p, (0, -.22, .62 + .05 * w), (.2, .08, .26)), TONGUE, .07, name='tongue')
    M.eye((.4, .62, .52), .16, look=(0, .25, 1), pupil=.5, lid=((-.5, 1, .2), .15), lidcol=B, cell=.065)
    feet(M, V(.45, .15, .08), w, y=-.84, x=.46, r=(.24, .12, .3))
    return M

def chorux(ph):
    """Chorux: an armoured six-sided shell around a glowing core. Break the core and the rest goes dark."""
    w = wave(ph); M = Model(); B = V(.36, .32, .8); B2 = V(.7, .68, 1.)
    def shell(p):
        q = sector(p, 6, 1, PI / 6); d = np.maximum(q[:, 2] - .78, np.abs(p[:, 1] - .0) - .42) - .14
        return smax(d, -sph(p, (0, .42, .38), .3), .05)
    M.add(shell, lambda p: cmix(B, B2, sstep(.3, .6, p[:, 1]) * .5), .15, sheen=.4, name='shell')
    M.add(lambda p: sph(p, (0, .38, .34), .24 + .02 * w), V(.95, .12, .08), .08, glow=.45, sheen=.6, name='core')
    M.add(lambda p: torus(rot(p - V(0, .42, .38), 0, -.75), (0, 0, 0), .3, .06, 1), B2, .06, name='rim')
    M.eye((.3, .12, .82), .13, look=(0, .1, 1), pupil=.55, lid=((-.4, 1, .2), .2), lidcol=B, cell=.055)
    feet(M, V(.2, .18, .5), w, y=-.6, x=.4, r=(.2, .1, .26))
    return M

def defender(ph, opened=False):
    """ChoruxDefender: a small guard behind a big shield. It only opens up for a moment."""
    w = wave(ph); M = Model(); B = V(.42, .48, .66); SH = V(.62, .68, .82)
    body(M, (.55, .58, .5), B, c=(0, -.1, -.25), cell=.13)
    def shield(p):
        q = p - V(0, .0, .42); d = box(q, (0, 0, 0), (.62, .7, .06), .12)
        return smax(d, -box(q, (0, .12, .12), (.06, .34, .2), .04), .03) if not opened else smax(d, -box(q, (0, .12, .12), (.2, .34, .2), .05), .03)
    M.add(shield, lambda p: cmix(SH, V(.9, .93, 1.), sstep(.2, .7, p[:, 1]) * .5), .12, sheen=.45, name='shield')
    if opened:
        M.add(lambda p: sph(p, (0, .12, .44), .2), V(.95, .12, .08), .07, glow=.5, sheen=.6, name='core')
        M.add(lambda p: sph(p, (0, .12, .62), .08), DARK, .04, sheen=.6, name='slit')
    else:
        M.add(lambda p: box(p, (0, .12, .5), (.035, .3, .05), .02), V(.9, .1, .06), .045, glow=.35, name='slit')
    M.add(lambda p: sph(mirror(p), (.66, .5 + .03 * w, .46), .1), V(.85, .7, .25), .05, sheen=.5, name='rivets')
    feet(M, V(.25, .28, .42), w, y=-.72, x=.3, z=-.2, r=(.18, .1, .24))
    return M

def gnida(ph, icy=False):
    """Gnida: a scuttling louse. ZamriGnida is its frost-bitten cousin that freezes in place."""
    w = wave(ph); M = Model()
    B = V(.5, .78, .95) if icy else V(.5, .33, .16); B2 = V(.9, .97, 1.) if icy else V(.85, .68, .4); L = V(.25, .5, .75) if icy else V(.22, .13, .06)
    body(M, (.62, .4, .82), B, belly=B2, c=(0, -.05, 0), cell=.14, spots=(L, .6, 7.))
    n = 4 if icy else 3
    def legs(p):
        a = mirror(p); d = np.full(len(p), 1e5, np.float32)
        for i in range(n):
            z = (.5 - i * (1. / (n - 1))) * 1.0; s = w if i % 2 == 0 else -w
            knee = (.82, .12 + .1 * max(s, 0), z + .12 * s); foot = (1.12, -.42 + .14 * max(s, 0), z + .22 * s)
            d = np.minimum(d, smin(cap(a, (.4, -.1, z), knee, .07), rc(a, knee, foot, .06, .03), .03))
        return d
    M.add(legs, L, .065, name='legs')
    def ant(p):
        a = mirror(p); return smin(cap(a, (.16, .2, .7), (.34, .5 + .06 * w, 1.05), .035), sph(a, (.35, .53 + .06 * w, 1.08), .07), .03)
    M.add(ant, L, .05, name='antennae')
    M.eye((.2, .16, .68), .15, look=(0, .25, 1), pupil=.5, lid=((-.5, 1, .1), .2), lidcol=B, cell=.06)
    if icy:
        def ice(p):
            q = p - V(0, .3, -.15); d = rc(q, (0, 0, 0), (0, .5, -.1), .14, .03)
            d = np.minimum(d, rc(q, (.25, -.02, .2), (.42, .34, .3), .11, .025)); return np.minimum(d, rc(q, (-.24, -.02, -.25), (-.42, .3, -.42), .11, .025))
        M.add(ice, V(.85, .97, 1.), .065, sheen=.6, glow=.08, name='ice')
    else:
        M.mouth((0, -.12, .8), .1, .03, curve=-1.5)
    return M

def spawner(ph):
    """Spawner: a nest. A soft pink mound that pushes out eggs until you pop it."""
    w = wave(ph); M = Model(); B = V(.82, .42, .55); B2 = V(1., .75, .78)
    body(M, (1.0, .52 + .03 * w, 1.0), B, belly=B2, c=(0, -.2, 0), lumps=.05, cell=.17)
    M.add(lambda p: torus(p, (0, .18 + .03 * w, 0), .6, .15, 1), V(.68, .28, .44), .1, name='rim')
    def eggs(p):
        d = np.full(len(p), 1e5, np.float32)
        for i, (x, z, r) in enumerate(((.0, .0, .24), (.3, .2, .17), (-.28, .16, .18), (.1, -.3, .19), (-.2, -.24, .15))):
            d = np.minimum(d, sph(p, (x, .3 + .05 * math.sin(2 * PI * ph + i * 1.3), z), r))
        return d
    M.add(eggs, V(.95, .12, .1), .075, glow=.3, sheen=.6, name='eggs')
    M.eye((.34, -.1, .9), .13, look=(0, .1, 1), pupil=.5, lid=((0, 1, .2), .45), lidcol=B, cell=.055)
    M.mouth((0, -.36, .98), .12, .03, curve=1.3)
    return M

def zigzag(ph):
    """ZigZagus: an orange cog with a manic stare that never moves in a straight line."""
    w = wave(ph); M = Model(squash(w, .05)); B = V(.92, .42, .1); B2 = V(1., .75, .3)
    body(M, (.7, .66, .7), B, belly=B2, cell=.15)
    def cogs(p):
        q = sector(p, 8, 1, ph * PI / 4); return box(q, (0, -.02, .78), (.13, .2, .16), .07)
    M.add(cogs, V(.7, .26, .05), .085, name='cogs')
    M.eye((.26, .2, .56), .2, look=(.1, 0, 1), pupil=.38, cell=.075)
    M.mouth((0, -.22, .64), .2, .05, curve=.9)
    M.teeth([(-.1, -.2, .7, 1.), (.1, -.2, .7, 1.)], r=.045, long=.08)
    feet(M, V(.6, .22, .04), w, y=-.72, x=.28)
    return M

# ================================================================= chains

def cat(ph, head=True):
    """CaterPillar: a long green chain of segments. Each one is its own little walker."""
    w = wave(ph); M = Model(); B = V(.56, .82, .22); B2 = V(.26, .52, .16)
    if head:
        body(M, (.74, .7, .72), B, belly=V(.85, .95, .45), cell=.15)
        M.eye((.26, .2, .56), .2, look=(.15, -.1, 1), pupil=.46, lid=((-.25, 1, .2), .5), lidcol=B, cell=.075)
        M.mouth((0, -.2, .68), .17, .045, curve=1.4)
        def ant(p):
            a = mirror(p); return smin(cap(a, (.2, .55, .1), (.36, 1.0 + .05 * w, .24), .05), sph(a, (.37, 1.05 + .05 * w, .25), .12), .03)
        M.add(ant, lambda p: cmix(B2, GOLD, sstep(.95, 1.02, p[:, 1])), .06, name='antennae')
    else:
        M.add(lambda p: ell(p, (0, 0, 0), (.72, .68, .62)), lambda p: cmix(B, B2, sstep(.2, .1, np.abs(p[:, 2])) * sstep(-.2, .3, p[:, 1])), .15, name='body')
        M.add(lambda p: sph(mirror(p), (.3, .58, 0), .13), B2, .06, name='bumps')
    feet(M, B2, w, y=-.74, x=.34, z=0., r=(.17, .1, .22))
    return M

def lotus(ph, petal=False):
    """LotusBacterius: a flower. Shoot it and the petals come off and go their own way."""
    w = wave(ph); M = Model(); B = V(.95, .5, .72); B2 = V(1., .85, .9); C = V(1., .8, .2)
    if petal:
        def leaf(p):
            return smin(ell(p, (0, 0, 0), (.5, .3, .72)), rc(p, (0, .02, -.4), (0, .12 + .06 * w, -1.0), .26, .05), .12)
        M.add(leaf, lambda p: cmix(B, B2, sstep(.0, -.9, p[:, 2])), .13, name='body')
        M.eye((.17, .16, .5), .12, look=(0, .3, 1), pupil=.5, cell=.05)
        M.mouth((0, -.02, .7), .08, .028, curve=1.6)
        return M
    body(M, (.56, .5, .56), C, belly=V(1., .92, .5), cell=.13)
    def petals(p):
        q = sector(p, 5, 1, PI / 5); return ell(q, (0, -.12 + .06 * w, .86), (.36, .14, .46))
    M.add(petals, lambda p: cmix(B, B2, sstep(.7, 1.25, np.sqrt(p[:, 0] ** 2 + p[:, 2] ** 2))), .1, name='petals')
    M.eye((.2, .24, .4), .15, look=(0, .55, .85), pupil=.5, cell=.06)
    M.mouth((0, .02, .57), .12, .035, curve=1.4)
    return M

def snake(ph, part='head', C1=V(.14, .6, .56), C2=V(.75, .95, .7), boss=False):
    """Serpentus (and Anakonda, the boss-sized one): a head and a string of banded segments."""
    w = wave(ph); M = Model()
    if part == 'segment':
        M.add(lambda p: ell(p, (0, 0, 0), (.76, .6, .7)), lambda p: cmix(C1, C2, sstep(.12, .0, np.abs(np.abs(p[:, 2]) - .28)) * .8), .16, sheen=.35, name='body')
        if boss:
            M.add(lambda p: rc(p, (0, .45, 0), (0, .95 + .05 * w, -.12), .2, .04), V(.95, .8, .3), .08, sheen=.5, name='spine')
        return M
    shooter_head = part == 'shooter'
    body(M, (.78, .62, .86), C1, belly=C2, cell=.15, sheen=.35, extra=(lambda p, d: smax(d, -sph(p, (0, -.1, .86), .3), .05)) if shooter_head else None)
    M.eye((.34, .32, .5), .19 if not boss else .22, look=(.1, .15, 1), pupil=.5, iris=V(.95, .75, .1) if boss else None, lid=((-.6, 1, .15), .25), lidcol=C1, cell=.07)
    if boss: M.add(lambda p: ell(mirror(p), V(.34, .32, .5) + norm((.1, .15, 1)) * .215, (.03, .1, .06)), DARK, .035, name='slit')
    if shooter_head:
        M.add(lambda p: np.maximum(sph(p, (0, -.1, .8), .34), sph(p, (0, 0, 0), .8)), V(.9, .14, .1), .08, glow=.35, name='maw')
        M.add(lambda p: torus(rot(p - V(0, -.1, .8), 0, PI / 2), (0, 0, 0), .31, .08, 1), V(.8, .25, .2), .07, name='lips')
    else:
        M.mouth((0, -.18, .8), .26, .04, curve=.7)
        M.add(lambda p: rc(p, (0, -.24, .82), (.0, -.3 + .05 * w, 1.2), .05, .03), V(.95, .25, .3), .045, name='tongue')
    if boss:
        M.teeth([(-.17, -.2, .82, 1.), (.17, -.2, .82, 1.)], r=.06, long=.2)
        def crown(p):
            a = mirror(p); return np.minimum(rc(a, (.3, .5, .1), (.5, 1.05, -.1), .13, .03), rc(p, (0, .55, .1), (0, 1.15 + .04 * w, .0), .14, .03))
        M.add(crown, V(.98, .78, .25), .075, sheen=.5, name='crown')
    else:
        M.add(lambda p: sph(mirror(p), (.12, .2, .84), .05), V(.05, .2, .2), .035, name='nostrils')
    return M

# ================================================================= bosses

def bigboss(ph):
    """BigBoss: the first family's enforcer. A pale giant covered in eyes and thorns."""
    w = wave(ph); M = Model(squash(w, .03)); B = V(.74, .8, .5); B2 = V(.95, .97, .78); T = V(.35, .5, .2)
    body(M, (1.05, 1.0, 1.02), B, belly=B2, lumps=.05, spots=(V(.5, .62, .3), .58, 5.), cell=.17)
    def thorns(p):
        q = sector(p, 12, 1); d = rc(q, (0, .1, .85), (0, .2, 1.36 + .05 * w), .15, .04)
        u = sector(p - V(0, .62, 0), 7, 1, .3); d = np.minimum(d, rc(u, (0, .1, .5), (0, .45, .95), .13, .035))
        return np.minimum(d, rc(p, (0, .9, 0), (0, 1.42, 0), .15, .04))
    M.add(thorns, lambda p: cmix(B, T, sstep(.95, 1.4, length(p))), .09, name='thorns')
    R = V(.92, .1, .08)
    for (x, y, z, r) in ((0., .28, .98, .3), (-.52, .52, .72, .17), (.55, .46, .7, .19), (-.3, .78, .58, .13), (.26, .82, .55, .12)):
        M.eye((x, y, z), r, look=(x * .4, .1, 1), pupil=.58, sym=False, iris=R, cell=max(r / 2.6, .05), shine=r > .15)
        M.add(lambda p, c=V(x, y, z), n=norm((x * .4, .1, 1)), r=r: sph(p, c + n * r * 1.0, r * .22), DARK, max(r * .11, .03), sheen=.6, name='slit')
    M.mouth((0, -.38, .9), .46, .09, curve=.55, col=V(.2, .03, .06), cell=.06)
    M.teeth([(x, -.3 - .55 * x * x * .9, .98 - .3 * x * x, 1.) for x in (-.33, -.17, 0., .17, .33)], r=.065, long=.12)
    feet(M, T, w, y=-.96, x=.5, r=(.28, .13, .34), cell=.09)
    return M

def bigrednoise(ph):
    """BigRedNoise: the giant maroon blob that births the swarm. Smug, toothy, with glowing eyes."""
    w = wave(ph); M = Model(squash(w, .03)); B = V(.5, .07, .34); B2 = V(.95, .25, .3)
    def blob(p):
        d = ell(p, (0, 0, 0), (1., .95, .97)) + .04 * (noise(p, 6.) - .5)
        for c, r in (((-.8, .52, .3), .21), ((.84, .44, .25), .18), ((-.48, .84, .28), .17), ((.36, .92, .2), .23), ((-.05, 1., .25), .14), ((-1., -.1, .25), .17),
                     ((.98, -.2, .3), .2), ((-.74, -.62, .35), .16), ((.68, -.7, .3), .15), ((.7, .75, -.1), .2), ((-.9, .2, -.3), .22)):
            d = smin(d, sph(p, c, r), .12)
        return d
    M.add(blob, lambda p: cmix(B, B2, sstep(.6, .72, noise(p, 9., 2.)) * .42) * (.75 + .35 * sstep(-.9, .8, p[:, 1]))[:, None], .16, name='body')
    E = V(1., .82, .25)
    M.eye((.37, .24, .76), .25, look=(0, -.4, 1), pupil=.5, white=E, iris=V(.12, .03, .06), lid=((-.6, 1, .2), .12), lidcol=B, cell=.085, shine=False)
    M.parts[-3]['glow'] = .45
    M.mouth((0, -.22, .86), .46, .13, curve=.85, col=V(.16, .01, .06), cell=.07)
    ts = [(x, -.14 - .85 * x * x * .6, .93 - .4 * x * x, 1.) for x in (-.36, -.24, -.12, 0., .12, .24, .36)] + [(x, -.36 - .85 * x * x * .6, .9 - .4 * x * x, -1.) for x in (-.3, -.18, -.06, .06, .18, .3)]
    M.teeth(ts, r=.058, long=.13)
    def beads(p):
        t = rot(rot(p, 2, .3), 0, .45); t = rot(t, 1, ph * PI / 5); q = sector(t, 10, 1); return sph(q, (0, 0, 1.42), .1)
    M.add(beads, GOLD, .06, sheen=.6, name='beads')
    return M

def inferno(ph):
    """Inferno: a furnace with one eye. Its flames lick round and it spits fire in rings."""
    w = wave(ph); M = Model(); B = V(.95, .3, .05); B2 = V(1., .78, .2)
    body(M, (.86, .8, .86), B, belly=B2, lumps=.05, cell=.16, sheen=.3)
    def flames(p):
        q = sector(p, 10, 1, ph * PI / 5); d = smin(rc(q, (0, -.05, .7), (.16, .1 + .08 * w, 1.1), .2, .12), rc(q, (.16, .1 + .08 * w, 1.1), (-.1, .32 + .1 * w, 1.42), .12, .025), .06)
        u = sector(p - V(0, .55, 0), 6, 1, -ph * PI / 3); return np.minimum(d, rc(u, (0, 0, .42), (.12, .5 + .08 * w, .72), .18, .03))
    M.add(flames, lambda p: cmix(V(.95, .2, .04), V(1., .9, .3), sstep(.85, 1.4, length(p))), .085, glow=.3, name='flames')
    M.eye((0, .34, .66), .36, look=(0, .25, 1), pupil=.66, sym=False, iris=V(1., .55, .05), white=V(1., .92, .7), lid=((0, 1, .3), .3), lidcol=B, cell=.1)
    M.add(lambda p: ell(p, V(0, .34, .66) + norm((0, .25, 1)) * .37, (.05, .17, .1)), DARK, .045, sheen=.6, name='slit')
    M.mouth((0, -.3, .78), .3, .07, curve=.8, col=V(.25, .03, .02), cell=.06)
    M.teeth([(-.15, -.27, .84, 1.), (.15, -.27, .84, 1.), (0., -.32, .86, 1.)], r=.055, long=.1)
    return M

def frunctus(ph):
    """Don Frunctus: head of The Culture. A dark beetle in a hat who is never where you last saw him."""
    w = wave(ph); M = Model(squash(w, .03)); B = V(.1, .08, .2); B2 = V(.4, .34, .6); S = V(.85, .83, .95)
    body(M, (.86, .8, .84), B, belly=B2, cell=.16, sheen=.5)
    def spots(p):
        d = np.full(len(p), 1e5, np.float32)
        for (x, y, z, r) in ((.5, .25, -.5, .13), (-.55, .1, -.45, .12), (.15, .45, -.7, .1), (-.2, -.2, -.8, .13), (.62, -.25, -.2, .11), (-.66, -.3, -.1, .1), (.0, -.5, -.66, .11)):
            d = np.minimum(d, ell(p, V(x, y, z) * 1.02, (r, r, r * .9)))
        return d
    M.add(spots, S, .06, sheen=.3, name='spots')
    def hat(p):
        q = p - V(0, .74 + .02 * w, .05)
        return smin(ell(q, (0, 0, 0), (.74, .07, .74)), smax(ell(q, (0, .2, 0), (.42, .34, .42)), -sph(q, (0, .62, 0), .16), .08), .06)
    M.add(hat, V(.16, .15, .19), .1, sheen=.25, name='hat')
    M.add(lambda p: torus(p, (0, .86 + .02 * w, .05), .41, .06, 1), V(.8, .1, .1), .06, sheen=.3, name='band')
    Y = V(1., .85, .2)
    M.eye((.28, .3, .68), .16, look=(0, 0, 1), pupil=.42, white=Y, lid=((-.55, 1, .25), .05), lidcol=B, cell=.06, shine=False)
    M.parts[-3]['glow'] = .4
    def stache(p):
        a = mirror(p); return rc(a, (.03, -.02, .84), (.42, -.14 + .04 * w, .7), .1, .03)
    M.add(stache, V(.75, .73, .82), .055, name='moustache')
    def ant(p):
        a = mirror(p); return smin(cap(a, (.5, .5, .2), (.86, .95 + .05 * w, .3), .04), sph(a, (.88, 1.0 + .05 * w, .31), .09), .03)
    M.add(ant, B2, .055, name='antennae')
    arms(M, B2, w, sh=(.72, -.1, .2), hand=(1.02, -.3, .42), r=.085)
    feet(M, V(.05, .04, .1), w, y=-.82, x=.34)
    return M

# ================================================================= pickups and friends

def vitamin(ph, orb=False):
    """A vitamin: a red-and-white clay capsule (the orb version is the fatter one that flies to you)."""
    M = Model(); r = .34 if orb else .28; l = .42 if orb else .55
    M.add(lambda p: cap(rot(p, 2, .5 if orb else 0.), (-l, 0, 0), (l, 0, 0), r),
          lambda p: cmix(V(.92, .12, .1), V(.96, .95, .9), sstep(-.04, .04, rot(p, 2, .5 if orb else 0.)[:, 0])), .1, sheen=.6, glow=.06, name='body')
    return M

def buddy(ph):
    """Germ Buddy: the small friend they took. Mint green, mostly eyes."""
    w = wave(ph); M = Model(squash(w, .07)); B = V(.3, .85, .7); B2 = V(.8, 1., .92)
    body(M, (.62, .6, .6), B, belly=B2, cell=.13)
    M.eye((.23, .12, .44), .2, look=(0, .1, 1), pupil=.6, cell=.07)
    M.mouth((0, -.2, .56), .09, .03, curve=2.)
    M.add(lambda p: rc(p, (0, .5, 0), (.12, .92 + .05 * w, -.05), .1, .04), B, .06, name='tuft')
    arms(M, B, w, sh=(.5, -.1, .1), hand=(.8, .1, .2), r=.07)
    return M

def flag(ph, peace=False):
    """A flag on a pole, pressed from clay."""
    w = wave(ph); M = Model(); C = V(.93, .93, .88) if peace else V(.9, .14, .1)
    M.add(lambda p: cap(p, (-.6, -1., 0), (-.6, 1., 0), .07), V(.8, .75, .65), .07, name='pole')
    M.add(lambda p: ell(p, (-.6, -1., 0), (.34, .12, .34)), V(.5, .46, .4), .09, name='base')
    def cloth(p):
        q = p.copy(); q[:, 2] -= .12 * np.sin(q[:, 0] * 4. + 2 * PI * ph) * sstep(-.6, .6, q[:, 0])
        return box(q, (.12, .56, 0), (.66, .36, .02), .05)
    M.add(cloth, C, .09, sheen=.25, name='cloth')
    return M

# ================================================================= the three from the first test room, rebuilt low-poly

def corosia(ph):
    """BlueCorosia: the common fodder. A green spiky ball with a goofy underbite."""
    w = wave(ph); M = Model(squash(w, .07)); B = V(.4, .72, .2); B2 = V(.9, .92, .4)
    body(M, (.72, .72, .72), B, spots=(V(.22, .5, .16), .55, 7.), cell=.15)
    def spikes(p):
        d = np.full(len(p), 1e5, np.float32)
        for i in range(6):
            a = i * PI / 3 + PI / 6; n = V(.78 * math.cos(a), .78 * math.sin(a), .62); g = 1. + .09 * math.sin(2 * PI * ph + i * 2.1)
            d = np.minimum(d, smin(rc(p, n * .6, n * 1.08 * g, .13, .055), sph(p, n * 1.13 * g, .1), .03))
        for i in range(6):
            a = i * PI / 3; n = V(math.cos(a), math.sin(a), -.05); g = 1. + .09 * math.sin(2 * PI * ph + i * 1.3 + 2.)
            d = np.minimum(d, smin(rc(p, n * .6, n * 1.14 * g, .14, .055), sph(p, n * 1.19 * g, .105), .03))
        for i in range(3):
            a = i * 2 * PI / 3 + .5; n = V(.7 * math.cos(a), .7 * math.sin(a), -.7)
            d = np.minimum(d, smin(rc(p, n * .6, n * 1.1, .13, .055), sph(p, n * 1.15, .1), .03))
        return d
    M.add(spikes, lambda p: cmix(B, B2, sstep(.8, 1.12, length(p))), .095, name='spikes')
    M.eye((-.22, .16, .56), .2, look=(.1, -.1, 1), pupil=.45, sym=False, lid=((.2, 1, .3), .55), lidcol=B, cell=.075)
    M.eye((.24, .22, .56), .145, look=(-.25, -.1, 1), pupil=.5, sym=False, lid=((-.5, 1, .3), .35), lidcol=B, cell=.06)
    M.mouth((0, -.2, .68), .2, .07, curve=.9, col=V(.16, .08, .05), cell=.05)
    M.add(lambda p: np.minimum(ell(p, (-.09, -.2, .76), (.045, .07, .04)), ell(p, (.1, -.2, .76), (.045, .07, .04))), TOOTH, .035, sheen=.4, name='teeth')
    return M

def rednoise(ph):
    """RedNoise: a small angry purple gumdrop with a ring of gold beads."""
    w = wave(ph); M = Model(squash(w, .06, .1 * max(w, 0.))); B = V(.58, .24, .74); B2 = V(.8, .3, .6)
    body(M, (.8, .76, .78), B, belly=B2, c=(0, -.06, 0), cell=.15, extra=lambda p, d: smin(d, sph(p, (0, .5, 0), .42), .3))
    arms(M, B, w, sh=(.66, -.05, .2), hand=(.98, .3, .34), r=.1)
    feet(M, B2 * .8, w, y=-.82, x=.3, z=.16, r=(.2, .1, .25))
    M.eye((.27, .14, .6), .22, look=(-.12, -.05, 1), pupil=.5, lid=((-.7, 1, .25), .02), lidcol=B, cell=.08)
    M.mouth((0, -.29, .73), .15, .05, curve=-1.3)
    M.add(lambda p: rc(p, (.08, -.31, .76), (.085, -.2, .79), .04, .012), TOOTH, .03, sheen=.4, name='teeth')
    def beads(p):
        t = rot(rot(p, 2, .3), 0, .45); t = rot(t, 1, ph * PI / 7); q = sector(t, 14, 1); return sph(q, (0, 0, 1.3), .09)
    M2 = Model(); M2.add(beads, GOLD, .055, sheen=.6, name='beads'); M.parts += M2.parts          # the ring does not squash with the body
    return M

def loctopus(ph):
    """Loctopus: a pink jelly chaser. Cute and a bit cross."""
    w = wave(ph); M = Model(); B = V(.95, .28, .5); B2 = V(1., .72, .78)
    def head(p): return ell(p, (0, .25 + .05 * w, 0), (.84 + .03 * w, .74 - .04 * w, .8 + .03 * w))
    M.add(head, lambda p: cmix(cmix(B, B2, sstep(-.1, -.85, p[:, 1]) * .7), V(1., .25, .4), sstep(.17, .03, length(mirror(p) - V(.5, .05, .62))) * .6), .16, sheen=.35, name='body')
    def legs(p):
        d = np.full(len(p), 1e5, np.float32)
        for i in range(6):
            a = i * PI / 3 + PI / 6; c = (math.cos(a), math.sin(a)); k = math.sin(2 * PI * ph + i * 1.05)
            r0 = (c[0] * .48, -.2, c[1] * .48); r1 = (c[0] * (.78 + .06 * k), -.78 + .1 * math.sin(i * 2.1) - .05 * k, c[1] * (.78 + .06 * k))
            r2 = (c[0] * (1.1 + .14 * k), -.66 + .16 * math.sin(i * 1.7 + 1.) + .2 * k, c[1] * (1.1 + .14 * k))
            d = np.minimum(d, smin(rc(p, r0, r1, .2, .125), rc(p, r1, r2, .125, .06), .08))
        return d
    M.add(legs, lambda p: cmix(B, B2, sstep(-.1, -.85, p[:, 1]) * .7), .095, sheen=.35, name='legs')
    yb = .05 * w
    M.add(lambda p: sph(mirror(p), (.29, .22 + yb, .66), .15), V(.1, .03, .1), .06, sheen=.7, name='eyes')
    M.add(lambda p: sph(mirror(p), V(.29, .22 + yb, .66) + norm((-.3, .32, 1.)) * .15, .04), V(1, 1, 1), .03, glow=.5, name='shine')
    M.add(lambda p: cap(mirror(p), (.15, .44 + yb, .8), (.42, .53 + yb, .7), .04), V(.1, .03, .1), .04, name='brows')
    M.mouth((0, .02 + yb, .8), .09, .03, curve=-1.6, col=V(.1, .03, .1))
    return M

# ================================================================= the job list

FR = [0., .25, .5, .75]
JOBS = {
    'corosia': (corosia, FR), 'rednoise': (rednoise, FR), 'loctopus': (loctopus, FR),
    'bigcorosia': (bigcorosia, FR), 'shooter': (shooter, FR), 'spiral': (spiral, FR), 'sunux': (sunux, FR), 'tentacle': (tentacle, FR),
    'adrenalium': (adrenalium, FR), 'hunter': (hunter, FR), 'chorux': (chorux, FR), 'defender': (defender, FR),
    'defender_open': (lambda ph: defender(ph, True), FR), 'gnida': (gnida, FR), 'zamri': (lambda ph: gnida(ph, True), FR),
    'spawner': (spawner, FR), 'zigzag': (zigzag, FR), 'cat_head': (cat, FR), 'cat_segment': (lambda ph: cat(ph, False), FR),
    'lotus_head': (lotus, FR), 'lotus_petal': (lambda ph: lotus(ph, True), FR),
    'snake_head': (snake, FR), 'snake_head_shooter': (lambda ph: snake(ph, 'shooter', V(.6, .2, .22), V(.95, .7, .5)), FR), 'snake_segment': (lambda ph: snake(ph, 'segment'), [0.]),
    'ana_head': (lambda ph: snake(ph, 'head', V(.46, .2, .56), V(.85, .7, .95), True), FR), 'ana_segment': (lambda ph: snake(ph, 'segment', V(.46, .2, .56), V(.85, .7, .95), True), [0., .5]),
    'bigboss': (bigboss, FR), 'bigrednoise': (bigrednoise, FR), 'inferno': (inferno, FR), 'frunctus': (frunctus, FR),
    'vitamin': (vitamin, [0.]), 'vitamin_orb': (lambda ph: vitamin(ph, True), [0.]), 'buddy': (buddy, FR),
    'flag': (flag, FR), 'peace_flag': (lambda ph: flag(ph, True), FR),
}

if __name__ == '__main__':
    import bake
    from PIL import Image
    OUT = 'out/meshes'; os.makedirs(OUT, exist_ok=True)
    only = [a for a in sys.argv[1:] if not a.startswith('-')]; nosheet = '-q' in sys.argv
    stats = json.load(open(OUT + '/stats.json')) if os.path.exists(OUT + '/stats.json') else {}
    shots = []
    for name, (fn, frames) in JOBS.items():
        if only and name not in only: continue
        yoff = None
        for k, ph in enumerate(frames):
            m = build(fn(ph), verbose=(k == 0))
            if yoff is None: yoff = -float(m['pos'][:, 1].min())
            v, t = export(m, '%s/%s_%d.claymesh' % (OUT, name, k), yoff)
            stats['%s_%d' % (name, k)] = t
            if k == 0:
                print(name, 'tris', t, flush=True)
                if not nosheet: shots.append((name, t, bake.preview(m, 260, yaw=.45, pitch=.45, tx=0., ty=0., scale=.55)))
    json.dump(stats, open(OUT + '/stats.json', 'w'), indent=1)
    if shots:
        from PIL import ImageDraw
        cols = 8; rows = (len(shots) + cols - 1) // cols
        sh = Image.new('RGB', (260 * cols, 280 * rows), (9, 14, 28)); d = ImageDraw.Draw(sh)
        for i, (n, t, im) in enumerate(shots):
            sh.paste(im, ((i % cols) * 260, (i // cols) * 280), im); d.text(((i % cols) * 260 + 6, (i // cols) * 280 + 262), '%s  %d tris' % (n, t), fill=(230, 230, 200))
        sh.save('/tmp/cast_sheet.png'); print('sheet saved', sh.size)
