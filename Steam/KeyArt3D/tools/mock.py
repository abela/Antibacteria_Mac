"""Gameplay mockup in clay: a rendered clay room + the 3D character sprites, as the game would show them."""
import os, sys, math, numpy as np, cv2
from PIL import Image
import r3d
from compose import add_patch, blur, finish
SP = 'out/game'
W, H, VW = 1920, 1080, 36.0
PPU = W / VW

def room(elev_deg, cz=0.):
    src = ('#version 300 es\nprecision highp float;\nuniform vec2 R;\nout vec4 O;\n#define ELEV (%.5f)\n#define VW (%.2f)\n#define CZ (%.3f)\n'
           % (math.radians(elev_deg), VW, cz)) + open('room.glsl').read()
    return np.asarray(r3d.render(None, None, size=(W, H), ss=2, raw=src).convert('RGB'), np.float32) / 255


G = {  # in-game sprites: seen from a little above (PITCH < 0), like the tilted camera sees them
 'hero':   ('hero', dict(TAX=.3, DIST=10.5, KEYWARM=1., KEYINT=1.3, YAW=.55, PITCH=-.4)),
 'cor_l':  ('corosia', dict(DIST=10., YAW=.5, PITCH=-.4)),
 'cor_r':  ('corosia', dict(DIST=10., YAW=-.5, PITCH=-.4)),
 'red_l':  ('rednoise', dict(DIST=10.5, YAW=.5, PITCH=-.4)),
 'red_r':  ('rednoise', dict(DIST=10.5, YAW=-.5, PITCH=-.4)),
 'loc_l':  ('loctopus', dict(DIST=10., TAY=-.1, YAW=.45, PITCH=-.4)),
 'loc_r':  ('loctopus', dict(DIST=10., TAY=-.1, YAW=-.45, PITCH=-.4)),
 'shooter':('shooter', dict(DIST=9.6, TAY=-.1, YAW=-.5, PITCH=-.4)),
 'sunux':  ('sunux', dict(DIST=11., YAW=-.3, PITCH=-.35)),
 'tent':   ('tentacle', dict(DIST=12., YAW=.2, PITCH=-.5)),
 'heart':  ('heart', dict(DIST=9., KEYINT=1.3)),
}
def sprites(names=None):
    os.makedirs(SP, exist_ok=True)
    for n in (names or G):
        model, kw = G[n]
        im = r3d.render(model, None, size=380, ss=2, **kw)
        a = np.array(im)[..., 3]; ys, xs = np.where(a > 8)
        im.crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1)).save('%s/%s.png' % (SP, n)); print(n, flush=True)

_c = {}
def spr(n):
    if n not in _c: _c[n] = np.asarray(Image.open('%s/%s.png' % (SP, n)).convert('RGBA'), np.float32) / 255
    return _c[n]

def disc(canvas, x, y, rx, ry, col, k, soft, mode):
    """Soft ellipse: mode 'mul' darkens (shadow), 'add' lights."""
    pad = int(max(rx, ry) + soft * 3 + 2); lay = np.zeros((2 * pad, 2 * pad), np.float32)
    cv2.ellipse(lay, (pad, pad), (max(1, int(rx)), max(1, int(ry))), 0, 0, 360, 1., -1, cv2.LINE_AA)
    lay = blur(lay, soft)
    if mode == 'mul': add_patch(canvas, (1 - lay * k)[..., None].repeat(3, 2), int(x) - pad, int(y) - pad, 'mul')
    else: add_patch(canvas, lay[..., None] * np.array(col, np.float32) * k, int(x) - pad, int(y) - pad, 'add')

def mock(elev, out, scene):
    se, ce = math.sin(math.radians(elev)), math.cos(math.radians(elev))
    def gp(x, z, y=0.): return W / 2 + x * PPU, H / 2 + z * se * PPU - y * ce * PPU
    c = room(elev)
    for kind, x, z, col in scene['lights']:                       # light spilling on the clay floor
        px, py = gp(x, z); disc(c, px, py, 2.4 * PPU, 2.4 * PPU * se, col, .5, PPU * .9, 'add')
    things = [('s',) + t for t in scene['sprites']] + [('b',) + t for t in scene['bullets']] + [('o',) + t for t in scene['orbs']]
    for t in sorted(things, key=lambda t: t[3] if t[0] == 's' else t[2]):
        if t[0] == 's':
            _, name, x, z, hu = t
            a = spr(name); sc = hu * PPU / a.shape[0]
            nw, nh = int(a.shape[1] * sc + .5), int(a.shape[0] * sc + .5)
            pm = a.copy(); pm[..., :3] *= pm[..., 3:4]; im = cv2.resize(pm, (nw, nh), interpolation=cv2.INTER_AREA)
            px, py = gp(x, z)
            rx = nw * .34
            disc(c, px + rx * .3, py + rx * .12, rx, rx * se * .8, None, .5, PPU * .12, 'mul')      # cast shadow
            disc(c, px, py - nh * .02, rx * .7, rx * se * .5, None, .45, PPU * .06, 'mul')          # contact shadow
            add_patch(c, im[..., :3], int(px - nw / 2), int(py - nh * .97), 'over', np.clip(im[..., 3], 0, 1))
        elif t[0] == 'b':
            _, x, z, col, r = t
            gx, gy = gp(x, z); px, py = gp(x, z, 1.0); rp = r * PPU
            disc(c, gx + rp * .5, gy, rp * 1.1, rp * se, None, .35, PPU * .05, 'mul')
            disc(c, gx, gy, rp * 4, rp * 4 * se, col, .35, PPU * .25, 'add')                        # glow on the floor
            disc(c, px, py, rp * 2.6, rp * 2.6, col, .5, rp * 1.2, 'add')
            disc(c, px, py, rp, rp, np.array(col) * .6 + .4, 1.2, 1.2, 'add')
            disc(c, px - rp * .3, py - rp * .3, rp * .35, rp * .35, (1, 1, 1), .8, 1., 'add')
        else:
            _, x, z = t
            px, py = gp(x, z, .3); rp = .2 * PPU
            disc(c, px + rp * .5, py + rp * .9, rp, rp * se, None, .4, PPU * .04, 'mul')
            disc(c, px, py, rp * 3, rp * 3, (1., .7, .2), .3, rp, 'add')
            disc(c, px, py, rp, rp, (1., .72, .2), 1., 1.2, 'add')
            disc(c, px - rp * .3, py - rp * .3, rp * .35, rp * .35, (1, 1, .8), .8, 1., 'add')
    c = finish(c, vig=.35, grain=.008)
    # a light HUD so it reads as the game
    h = spr('heart'); hs = 46 / h.shape[0]
    pm = h.copy(); pm[..., :3] *= pm[..., 3:4]; hi = cv2.resize(pm, (int(h.shape[1] * hs), 46), interpolation=cv2.INTER_AREA)
    for i in range(3): add_patch(c, hi[..., :3], 44 + i * 58, 36, 'over', hi[..., 3])
    import logo
    for txt, cx, S in (('Room 3', W // 2, 7),):
        lg = np.asarray(logo.make([txt], S), np.float32) / 255
        add_patch(c, lg[..., :3] * lg[..., 3:4], cx - lg.shape[1] // 2, 22, 'over', lg[..., 3])
    Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype(np.uint8)).save(out); print('saved', out)

CY, OR = (.45, .85, 1.), (1., .5, .15)
SCENE = dict(
 sprites=[('hero', -3., 1.6, 2.5), ('cor_r', 5., -3., 2.1), ('cor_r', 8.3, 2.6, 2.1), ('cor_l', -8., -2.5, 2.1), ('cor_r', 10.2, -5.6, 2.1),
          ('red_r', 6.4, .2, 1.5), ('red_l', -10., -5., 1.5), ('red_l', -6.8, 5.4, 1.5), ('red_r', 3.2, 5.6, 1.5),
          ('loc_r', 11.2, 5.2, 2.3), ('loc_l', -12., 2.2, 2.3), ('shooter', 12.4, -1.2, 2.6), ('sunux', 13.3, -6.2, 2.5), ('tent', -12.6, -5.6, 2.9)],
 bullets=[(-.6, 1.5, CY, .2), (1.4, 1.2, CY, .2), (3.4, .9, CY, .2),
          (10.3, -1.1, OR, .17), (8.8, -.7, OR, .17), (7.2, -1.6, OR, .17), (9.4, -2.4, OR, .17),
          (11.6, -5.2, OR, .14), (12.2, -4.2, OR, .14), (13.6, -3.9, OR, .14), (11.2, -6.6, OR, .14)],
 orbs=[(1.6, -5.2), (.8, -5.8), (2.3, -6.), (-5., 3.8), (-4.3, 4.4)],
 lights=[('sun', 13.3, -6.2, (.5, .3, .08)), ('muzzle', -1.6, 1.5, (.15, .3, .45))],
)
if __name__ == '__main__':
    if sys.argv[1] == 'sprites': sprites(sys.argv[2:] or None)
    else:
        e = float(sys.argv[1]); mock(e, sys.argv[2], SCENE)
