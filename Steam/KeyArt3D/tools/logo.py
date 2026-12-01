"""The AntiBacteria title as a chunky gold 3D logo, built from the game's own pixel blackletter."""
import sys, numpy as np, cv2
from scipy import ndimage as ndi
from PIL import Image
import os
for _p in ('/home/claude/redesign', os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Docs', 'ArtDirection', 'Redesign', 'tools')):
    sys.path.insert(0, _p)          # blk.py = the game's pixel blackletter
import blk

def mask_of(lines, S, gap=2):
    rows = []
    for t in lines:
        a = np.array(blk.render(t))[..., 3] > 0
        ys, xs = np.where(a)
        rows.append(a[ys.min():ys.max() + 1, xs.min():xs.max() + 1])
    W = max(r.shape[1] for r in rows)
    out = np.zeros((sum(r.shape[0] for r in rows) + gap * (len(rows) - 1), W), bool)
    y = 0
    for r in rows:
        x = (W - r.shape[1]) // 2
        out[y:y + r.shape[0], x:x + r.shape[1]] = r
        y += r.shape[0] + gap
    m = np.kron(out, np.ones((S, S))).astype(np.float32)
    pad = int(S * 2.2)
    m = np.pad(m, pad)
    m = cv2.GaussianBlur(m, (0, 0), S * 0.2)          # soften the pixel corners a little: cast metal, not paper
    return m > 0.5

def make(lines, S=28, out=None):
    m = mask_of(lines, S)
    H, W = m.shape
    d = ndi.distance_transform_edt(m)
    B = S * 0.5
    h = np.sin(np.clip(d / B, 0, 1) * np.pi / 2) * B * 0.9             # rounded bevel, flat top
    h = cv2.GaussianBlur(h.astype(np.float32), (0, 0), S * 0.06)
    gy, gx = np.gradient(h)
    n = np.dstack([-gx, -gy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    def lit(L): L = np.array(L, np.float32); L /= np.linalg.norm(L); return np.clip(n @ L, 0, 1)
    # gold gradient, restarted on each line of text
    rowsum = m.any(axis=1); yy = np.zeros(H, np.float32); y0 = None
    for y in range(H + 1):
        on = y < H and rowsum[y]
        if on and y0 is None: y0 = y
        if not on and y0 is not None:
            yy[y0:y] = np.linspace(0, 1, y - y0); y0 = None
    yy = yy[:, None, None]
    top, bot = np.array([1.0, .84, .36], np.float32), np.array([.95, .46, .07], np.float32)
    alb = top * (1 - yy) + bot * yy
    key = lit([-.5, -.75, .55])[..., None]
    rim = lit([.6, .55, .35])[..., None]
    hv = np.array([-.5, -.75, .55 + 1.0], np.float32); hv /= np.linalg.norm(hv)
    spec = np.clip(n @ hv, 0, 1)[..., None] ** 40
    face = alb * (.3 + 1.0 * key) + np.array([.35, .5, 1.], np.float32) * rim * .5 + np.array([1., .95, .8], np.float32) * spec * .9
    flat = (d > B * .98)[..., None]
    gloss = np.clip(1 - np.abs(yy - .34) * 3.2, 0, 1) * .16                # a soft band of shine across the flat tops
    face = face + flat * gloss * np.array([1., .95, .75], np.float32)
    # extrusion down-right: the side of the letters
    ex, ey, steps = S * .18, S * .46, 18
    side = np.zeros_like(m)
    for k in range(1, steps + 1):
        side |= np.roll(np.roll(m, int(round(ey * k / steps)), 0), int(round(ex * k / steps)), 1)
    side &= ~m
    sd = ndi.distance_transform_edt(~m)                                    # how far down the side we are
    scol = np.array([.5, .2, .04], np.float32) * (1 - np.clip(sd / (S * .5), 0, 1)[..., None] * .55) + np.array([.1, .16, .4], np.float32) * .25
    solid = m | side
    outline = ndi.binary_dilation(solid, iterations=max(2, int(S * .2)))
    a_out = cv2.GaussianBlur(outline.astype(np.float32), (0, 0), 1.2)
    rgb = np.zeros((H, W, 3), np.float32) + np.array([.035, .05, .13], np.float32)
    rgb = np.where(side[..., None], scol, rgb)
    aa = cv2.GaussianBlur(m.astype(np.float32), (0, 0), .9)[..., None]
    rgb = rgb * (1 - aa) + np.clip(face, 0, 1) * aa
    im = np.dstack([np.clip(rgb, 0, 1), a_out])
    im = Image.fromarray((im * 255 + .5).astype(np.uint8), 'RGBA')
    if out: im.save(out)
    return im

if __name__ == '__main__':
    os.makedirs('out', exist_ok=True)
    make(['AntiBacteria'], 28, 'out/logo_1.png')
    make(['Anti', 'Bacteria'], 32, 'out/logo_2.png')
    a = Image.open('out/logo_1.png'); b = Image.open('out/logo_2.png')
    s = Image.new('RGB', (max(a.width, b.width), a.height + b.height), (9, 14, 28))
    s.paste(a, (0, 0), a); s.paste(b, (0, a.height), b); s.save('/tmp/logo.png'); print(a.size, b.size)
