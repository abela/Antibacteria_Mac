"""Compose the Steam capsules from the 3D sprites: depth, fog, focus blur, shadows, glow, bloom, title."""
import os, sys, numpy as np, cv2
from PIL import Image
import r3d
SP = 'out/sprites'
FOG = np.array([.05, .09, .22], np.float32)
_cache = {}

def spr(name):
    if name not in _cache:
        a = np.asarray(Image.open('%s/%s.png' % (SP, name)).convert('RGBA'), np.float32) / 255
        g = None
        if os.path.exists('%s/%s_glow.png' % (SP, name)):
            g = np.asarray(Image.open('%s/%s_glow.png' % (SP, name)).convert('RGB'), np.float32) / 255
        _cache[name] = (a, g)
    return _cache[name]

def background(w, h, cx=0., cy=.05, seed=1., pool=1.):
    src = ('#version 300 es\nprecision highp float;\nuniform vec2 R;\nout vec4 O;\n#define CX (%.4f)\n#define CY (%.4f)\n#define SEED (%.4f)\n#define POOL (%.4f)\n'
           % (cx, cy, seed, pool)) + open('bg.glsl').read()
    return np.asarray(r3d.render(None, None, size=(w, h), ss=1, raw=src).convert('RGB'), np.float32) / 255

def blur(a, s):
    return a if s < .3 else cv2.GaussianBlur(a, (0, 0), s)

def add_patch(canvas, patch, x, y, mode='over', alpha=None):
    """Put patch (h,w,3) with alpha (h,w) on canvas at top-left x,y, clipped."""
    H, W = canvas.shape[:2]; h, w = patch.shape[:2]
    x0, y0, x1, y1 = max(x, 0), max(y, 0), min(x + w, W), min(y + h, H)
    if x1 <= x0 or y1 <= y0: return
    p = patch[y0 - y:y1 - y, x0 - x:x1 - x]
    reg = canvas[y0:y1, x0:x1]
    if mode == 'add':
        reg += p
    elif mode == 'mul':
        reg *= p
    else:
        a = alpha[y0 - y:y1 - y, x0 - x:x1 - x, None]
        reg *= (1 - a); reg += p            # p is premultiplied
    canvas[y0:y1, x0:x1] = reg

def place(canvas, name, cx, cy, hfrac, z=0., rot=0., bright=1., sat=1., shadow=.45, glow=1., fog=None):
    """cx,cy = centre (0..1 of canvas), hfrac = sprite height / canvas height, z = depth (0 = in focus, + = far, - = near)."""
    H, W = canvas.shape[:2]
    a, g = spr(name)
    sc = hfrac * H / a.shape[0]
    nw, nh = max(2, int(a.shape[1] * sc + .5)), max(2, int(a.shape[0] * sc + .5))
    interp = cv2.INTER_AREA if sc < 1 else cv2.INTER_CUBIC
    pm = a.copy(); pm[..., :3] *= pm[..., 3:4]
    im = cv2.resize(pm, (nw, nh), interpolation=interp)
    gl = cv2.resize(g, (nw, nh), interpolation=interp) if g is not None else None
    pad = int(H * (.2 if (gl is not None and glow > 0) else .07)) + 4      # room for the glow to fade out fully
    im = cv2.copyMakeBorder(im, pad, pad, pad, pad, cv2.BORDER_CONSTANT, value=0)
    if gl is not None: gl = cv2.copyMakeBorder(gl, pad, pad, pad, pad, cv2.BORDER_CONSTANT, value=0)
    if rot:
        M = cv2.getRotationMatrix2D((im.shape[1] / 2, im.shape[0] / 2), rot, 1.)
        im = cv2.warpAffine(im, M, (im.shape[1], im.shape[0]), flags=cv2.INTER_LINEAR)
        if gl is not None: gl = cv2.warpAffine(gl, M, (gl.shape[1], gl.shape[0]), flags=cv2.INTER_LINEAR)
    s = abs(z) * H * .011                                   # out of focus the further from the hero's plane
    im = blur(im, s)
    rgb, al = im[..., :3].copy(), np.clip(im[..., 3], 0, 1)
    if sat != 1.:
        l = rgb.mean(axis=2, keepdims=True); rgb = np.clip(l + (rgb - l) * sat, 0, None)
    rgb *= bright
    f = (min(max(z, 0.), 1.) * .62) if fog is None else fog   # far things sink into the blue
    rgb = rgb * (1 - f) + FOG * al[..., None] * f
    if z < 0: rgb *= (1 + z * .35)                           # near, out-of-focus things read a little darker
    x, y = int(cx * W - im.shape[1] / 2), int(cy * H - im.shape[0] / 2)
    if shadow > 0:
        sh = blur(al, H * .022)
        off = int(H * .018)
        add_patch(canvas, (1 - sh * shadow)[..., None].repeat(3, 2), x + off, y + off, 'mul')
    add_patch(canvas, rgb, x, y, 'over', al)
    if gl is not None and glow > 0:
        gl = blur(gl, max(s, .1))
        halo = blur(gl, H * .02) * .55 + blur(gl, H * .06) * .5
        add_patch(canvas, (gl * .25 + halo) * glow * (1 - f * .5), x, y, 'add')

def light(canvas, cx, cy, rad, col, k=1.):
    H, W = canvas.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    d2 = ((xx - cx * W) ** 2 + (yy - cy * H) ** 2) / (rad * H) ** 2
    canvas += np.exp(-d2)[..., None] * np.array(col, np.float32) * k

def specks(canvas, n, seed, big=False):
    H, W = canvas.shape[:2]; rng = np.random.default_rng(seed)
    lay = np.zeros((H, W), np.float32)
    for _ in range(n):
        x, y = int(rng.uniform(0, W)), int(rng.uniform(0, H))
        r = rng.uniform(.004, .012) * H if big else rng.uniform(.0012, .003) * H
        cv2.circle(lay, (x, y), max(1, int(r)), float(rng.uniform(.25, .9)), -1, cv2.LINE_AA)
    lay = blur(lay, H * (.006 if big else .0012))
    canvas += lay[..., None] * np.array([.5, .7, 1.], np.float32) * (.22 if big else .7)

def haze(canvas, k):
    canvas *= (1 - k); canvas += FOG * 1.3 * k

def finish(canvas, vig=.5, grain=.012, seed=3):
    H, W = canvas.shape[:2]
    br = np.clip(canvas - .72, 0, None)
    canvas = canvas + blur(br, H * .012) * .7 + blur(br, H * .05) * .6            # bloom
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
    r2 = ((xx / W - .5) ** 2 * 1.1 + (yy / H - .5) ** 2 * 1.5)
    canvas = canvas * (1 - vig * np.clip(r2 * 2.2, 0, 1) ** 1.3)[..., None]
    c = np.clip(canvas, 0, 1)
    c = c * c * (3 - 2 * c) * .55 + c * .45                                         # gentle S-curve
    l = c.mean(axis=2, keepdims=True); c = np.clip(l + (c - l) * 1.12, 0, 1)        # a touch more colour
    c += np.random.default_rng(seed).normal(0, grain, c.shape[:2])[..., None].astype(np.float32)
    return np.clip(c, 0, 1)

def put_logo(canvas, path, cx, top, wfrac):
    H, W = canvas.shape[:2]
    lg = np.asarray(Image.open(path).convert('RGBA'), np.float32) / 255
    nw = int(wfrac * W); nh = int(lg.shape[0] * nw / lg.shape[1])
    pm = lg.copy(); pm[..., :3] *= pm[..., 3:4]
    im = cv2.resize(pm, (nw, nh), interpolation=cv2.INTER_AREA)
    pad = int(H * .08); im = cv2.copyMakeBorder(im, pad, pad, pad, pad, cv2.BORDER_CONSTANT, value=0)
    al = np.clip(im[..., 3], 0, 1)
    x, y = int(cx * W - im.shape[1] / 2), int(top * H) - pad
    sh = np.clip(blur(al, H * .012) * .75 + blur(al, H * .04) * .6, 0, 1)
    add_patch(canvas, (1 - sh * .8)[..., None].repeat(3, 2), x + int(H * .004), y + int(H * .012), 'mul')
    add_patch(canvas, blur(al, H * .05)[..., None] * np.array([.5, .3, .05], np.float32) * .35, x, y, 'add')   # warm halo
    add_patch(canvas, im[..., :3], x, y, 'over', al)
    return nh / H

def save(canvas, path, size):
    im = Image.fromarray((np.clip(canvas, 0, 1) * 255 + .5).astype(np.uint8), 'RGB')
    if im.size != size: im = im.resize(size, Image.LANCZOS)
    im.save(path); return im
