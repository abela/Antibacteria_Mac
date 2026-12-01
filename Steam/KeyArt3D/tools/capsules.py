"""Every Steam capsule, from one cast of 3D sprites. Run: python3 capsules.py [name ...]"""
import sys, shutil, numpy as np
from compose import *
OUT = 'out/final/'
import os; os.makedirs(OUT, exist_ok=True)

def scene(W, H, items, bg=dict(), lights=(), topdark=0., speck_seed=5, vig=.42, fog=.1):
    c = background(W, H, **bg)
    specks(c, 60, speck_seed)
    if topdark:
        g = np.clip(np.linspace(0, 1, H, dtype=np.float32) / .34, 0, 1)
        c *= (1 - topdark * (1 - g))[:, None, None]
    stage = 0
    for it in sorted(items, key=lambda i: -i.get('z', 0)):
        z = it.get('z', 0)
        if stage == 0 and z < .15:
            haze(c, fog); stage = 1                       # air between the far things and the hero's plane
        if stage == 1 and z <= .05:
            for l in lights: light(c, *l)
            stage = 2
        place(c, **it)
    specks(c, 14, speck_seed + 1, big=True)
    return finish(c, vig=vig)

def main_capsule():
    W, H = 2464, 1412
    items = [
        dict(name='boss', cx=.5, cy=.37, hfrac=1.02, z=.2, bright=.95, shadow=0, glow=.3, fog=.2),
        dict(name='tentacle', cx=.1, cy=.3, hfrac=.34, z=.22, rot=8),
        dict(name='sunux', cx=.9, cy=.29, hfrac=.28, z=.22, rot=-6, fog=.08, glow=.7),
        dict(name='red_a', cx=.275, cy=.36, hfrac=.11, z=.4, rot=-12),
        dict(name='red_b', cx=.735, cy=.4, hfrac=.11, z=.4, rot=10),
        dict(name='red_c', cx=.21, cy=.14, hfrac=.08, z=.5, rot=15),
        dict(name='loctopus', cx=.215, cy=.62, hfrac=.38, z=.1, rot=-4),
        dict(name='shooter', cx=.8, cy=.64, hfrac=.42, z=.08, rot=3),
        dict(name='red_a', cx=.33, cy=.86, hfrac=.17, z=.02, rot=6),
        dict(name='red_b', cx=.685, cy=.87, hfrac=.16, z=.02, rot=-8),
        dict(name='hero', cx=.515, cy=.755, hfrac=.46, z=0., shadow=.6),
        dict(name='corosia_l', cx=.075, cy=.84, hfrac=.34, z=-.14, rot=-10),
        dict(name='corosia_r', cx=.94, cy=.87, hfrac=.32, z=-.16, rot=12),
        dict(name='red_c', cx=.975, cy=.1, hfrac=.26, z=-.5, rot=20, shadow=0),
    ]
    c = scene(W, H, items, bg=dict(cx=0., cy=.02, seed=1.), topdark=.4,
              lights=[(.5, .72, .2, (.1, .18, .45), .9), (.9, .29, .16, (.5, .28, .06), .45)])
    put_logo(c, 'out/logo_1.png', .5, .03, .6)
    return save(c, OUT + 'main_capsule_1232x706.png', (1232, 706))

def header_capsule():
    W, H = 1840, 860
    items = [
        dict(name='boss', cx=.5, cy=.53, hfrac=1.5, z=.2, bright=.95, shadow=0, glow=.3, fog=.2),
        dict(name='tentacle', cx=.07, cy=.24, hfrac=.4, z=.25, rot=8),
        dict(name='sunux', cx=.93, cy=.24, hfrac=.36, z=.22, rot=-6, fog=.08, glow=.7),
        dict(name='red_c', cx=.25, cy=.2, hfrac=.14, z=.4, rot=15),
        dict(name='red_b', cx=.76, cy=.22, hfrac=.13, z=.4, rot=10),
        dict(name='loctopus', cx=.2, cy=.62, hfrac=.56, z=.1, rot=-4),
        dict(name='shooter', cx=.8, cy=.64, hfrac=.6, z=.08, rot=3),
        dict(name='red_a', cx=.345, cy=.84, hfrac=.24, z=.02, rot=6),
        dict(name='red_b', cx=.665, cy=.85, hfrac=.23, z=.02, rot=-8),
        dict(name='hero', cx=.512, cy=.76, hfrac=.58, z=0., shadow=.6),
        dict(name='corosia_l', cx=.045, cy=.86, hfrac=.5, z=-.12, rot=-10),
        dict(name='corosia_r', cx=.96, cy=.88, hfrac=.48, z=-.14, rot=12),
    ]
    c = scene(W, H, items, bg=dict(cx=0., cy=.0, seed=2.), topdark=.45,
              lights=[(.5, .75, .28, (.1, .18, .45), .9), (.93, .24, .2, (.5, .28, .06), .45)])
    put_logo(c, 'out/logo_1.png', .5, .03, .58)
    im = save(c, OUT + 'header_capsule_920x430.png', (920, 430))
    shutil.copy(OUT + 'header_capsule_920x430.png', OUT + 'library_header_920x430.png')
    return im

def small_capsule():
    W, H = 1848, 696          # 4x, so the tiny image is clean
    items = [
        dict(name='boss', cx=.26, cy=.3, hfrac=2.6, z=.3, bright=.8, shadow=0, glow=.25, fog=.3),
        dict(name='hero', cx=.25, cy=.7, hfrac=1.2, z=0., shadow=.5),
    ]
    c = scene(W, H, items, bg=dict(cx=-.6, cy=.0, seed=3.), lights=[(.2, .6, .5, (.08, .14, .36), .8)], vig=.3, speck_seed=9)
    c[:, int(W * .34):] *= np.linspace(1, .55, W - int(W * .34), dtype=np.float32)[None, :, None] ** .6   # quieter behind the title
    put_logo(c, 'out/logo_2.png', .7, .09, .56)
    return save(c, OUT + 'small_capsule_462x174.png', (462, 174))

def poster(W, H, out, size, k):
    """k = how narrow the poster is (1 = vertical capsule, <1 = library capsule): pulls the cast inward."""
    def x(v): return .5 + (v - .5) * k
    items = [
        dict(name='boss', cx=.5, cy=.5, hfrac=.8 * (.84 + .16 * k) , z=.2, bright=.95, shadow=0, glow=.3, fog=.2),
        dict(name='tentacle', cx=x(.1) if k > .95 else .1, cy=.36 if k > .95 else .33, hfrac=.2 if k > .95 else .15, z=.16, rot=8),
        dict(name='sunux', cx=x(.9) if k > .95 else .9, cy=.355 if k > .95 else .325, hfrac=.17 if k > .95 else .13, z=.16, rot=-6, fog=.08, glow=.7),
        dict(name='red_c', cx=x(.3), cy=.335, hfrac=.06, z=.45, rot=15),
        dict(name='red_b', cx=x(.72), cy=.33, hfrac=.06, z=.45, rot=10),
        dict(name='loctopus', cx=x(.15), cy=.63, hfrac=.25, z=.1, rot=-4),
        dict(name='shooter', cx=x(.88) if k > .95 else .9, cy=.61 if k > .95 else .575, hfrac=.26 if k > .95 else .22, z=.08, rot=3),
        dict(name='red_a', cx=x(.22), cy=.8, hfrac=.11, z=.02, rot=6),
        dict(name='red_b', cx=x(.74), cy=.85, hfrac=.105, z=.02, rot=-8),
        dict(name='hero_up', cx=.47, cy=.795 if k > .95 else .805, hfrac=.38 if k > .95 else .34, z=0., shadow=.6),
        dict(name='corosia_l', cx=x(.07), cy=.86, hfrac=.22, z=-.14, rot=-10),
        dict(name='corosia_r', cx=x(.94), cy=.87, hfrac=.21, z=-.16, rot=12),
    ]
    c = scene(W, H, items, bg=dict(cx=0., cy=.02, seed=4.), topdark=.5,
              lights=[(.5, .76, .16, (.1, .18, .45), .9), (x(.9), .36, .1, (.5, .28, .06), .45)])
    put_logo(c, 'out/logo_2.png', .5, .03, .66 if k > .9 else .76)
    return save(c, out, size)

def vertical_capsule(): return poster(1496, 1792, OUT + 'vertical_capsule_748x896.png', (748, 896), 1.)
def library_capsule(): return poster(1200, 1800, OUT + 'library_capsule_600x900.png', (600, 900), .9)

def hero_capsule():
    W, H = 3840, 1240
    items = [
        dict(name='boss', cx=.745, cy=.44, hfrac=1.18, z=.2, bright=.95, shadow=0, glow=.3, fog=.2),
        dict(name='tentacle', cx=.045, cy=.3, hfrac=.36, z=.3, rot=8),
        dict(name='red_c', cx=.2, cy=.2, hfrac=.11, z=.45, rot=15),
        dict(name='red_a', cx=.3, cy=.62, hfrac=.1, z=.45, rot=-10),
        dict(name='loctopus', cx=.14, cy=.56, hfrac=.44, z=.1, rot=-4),
        dict(name='pillar', cx=.2, cy=.9, hfrac=.26, z=-.06, rot=-3),
        dict(name='corosia_l', cx=.03, cy=.85, hfrac=.36, z=-.16, rot=-10),
        dict(name='red_a', cx=.56, cy=.84, hfrac=.19, z=.02, rot=6),
        dict(name='hero', cx=.665, cy=.71, hfrac=.56, z=0., shadow=.6),
        dict(name='red_b', cx=.765, cy=.86, hfrac=.18, z=.02, rot=-8),
        dict(name='shooter', cx=.885, cy=.62, hfrac=.46, z=.08, rot=3),
        dict(name='sunux', cx=.955, cy=.24, hfrac=.3, z=.22, rot=-6, fog=.08, glow=.7),
        dict(name='corosia_r', cx=.975, cy=.88, hfrac=.34, z=-.16, rot=12),
        dict(name='red_b', cx=.6, cy=.3, hfrac=.1, z=.45, rot=10),
    ]
    c = scene(W, H, items, bg=dict(cx=.75, cy=.0, seed=5.), fog=.08,
              lights=[(.665, .7, .24, (.1, .18, .45), .9), (.955, .24, .16, (.5, .28, .06), .45)])
    return save(c, OUT + 'library_hero_3840x1240.png', (3840, 1240))

def background_capsule():
    W, H = 1438, 810
    items = [dict(name='red_c', cx=.12, cy=.3, hfrac=.2, z=.8, rot=15, shadow=0), dict(name='corosia_r', cx=.9, cy=.7, hfrac=.3, z=.9, rot=10, shadow=0),
             dict(name='tentacle', cx=.8, cy=.2, hfrac=.22, z=1., rot=-10, shadow=0), dict(name='loctopus', cx=.2, cy=.78, hfrac=.26, z=1., rot=6, shadow=0)]
    c = scene(W, H, items, bg=dict(cx=0., cy=.0, seed=6., pool=.7), vig=.6)
    return save(c * .8, OUT + 'page_background_1438x810.png', (1438, 810))

def logo_capsule():
    lg = Image.open('out/logo_1.png')
    w = 1280; h = int(lg.height * w / lg.width)
    lg = lg.resize((w, h), Image.LANCZOS)
    a = np.asarray(lg, np.float32) / 255
    sh = np.clip(blur(a[..., 3], 5) * .8, 0, 1)                     # soft shadow so it reads on any art
    out = np.zeros((h + 24, w, 4), np.float32)
    out[10:10 + h, :, 3] = sh * .7
    al = a[..., 3]
    reg = out[4:4 + h]
    reg[..., :3] = a[..., :3] * al[..., None]; reg[..., 3] = al + reg[..., 3] * (1 - al)
    rgb = np.where(out[..., 3:4] > 0, out[..., :3] / np.maximum(out[..., 3:4], 1e-4), 0)
    Image.fromarray((np.dstack([np.clip(rgb, 0, 1), np.clip(out[..., 3], 0, 1)]) * 255 + .5).astype(np.uint8), 'RGBA').save(OUT + 'library_logo_1280.png')

ALL = ['main', 'header', 'small', 'vertical', 'library', 'hero', 'background', 'logo']
if __name__ == '__main__':
    for n in (sys.argv[1:] or ALL):
        globals()[n + '_capsule']()
        print('done', n, flush=True)
