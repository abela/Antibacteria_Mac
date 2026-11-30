"""AntiBacteria redesign mockups: warm dark lab, lamp-lit petri dish, shaded pixel creatures, glow, grain.
Everything is drawn from the game's own sprites and an original pixel blackletter (blk.py)."""
import json, math, random, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import blk

SRC = 'src/Unity/AntiBacteria_Unity/Assets/_Project/Art/Sprites/'
FONT = ImageFont.truetype('src/Unity/AntiBacteria_Unity/Assets/Fonts/m6x11cyrillic.ttf', 16)
W, H, S = 480, 270, 4          # world grid, screen = 1920x1080
UW, UH = 960, 540              # UI grid (2 screen px per UI px)
PERKS = json.load(open('perks.json'))


def hx(s, a=255):
    s = s.lstrip('#')
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


# ---------------------------------------------------------------- moods (the old palettes become these)
MOODS = {
    'Lamplight': dict(bg='#0e080a', bg2='#160d10', speck='#3a2427', lamp='#6a2a1f', rim='#3b1e21', rimhi='#7a4038',
                      gold='#e8b04a', goldd='#7d4e1c', rust='#c8583a', rose='#b9787a', roseb='#5e2f33',
                      panel='#1b1013', cream='#f1e4d6', btn='#a9493f'),
    'Agar': dict(bg='#07100c', bg2='#0c1813', speck='#1f3a2c', lamp='#1f5a3a', rim='#183a2a', rimhi='#3f7a55',
                 gold='#cfe36a', goldd='#5a6a1c', rust='#e08a4a', rose='#7fae92', roseb='#2c5240',
                 panel='#0e1a14', cream='#e6f2dc', btn='#3f7a55'),
    'Ultraviolet': dict(bg='#0b0714', bg2='#120b1f', speck='#2e2244', lamp='#4a2a7a', rim='#2a1d45', rimhi='#6a52a8',
                        gold='#f0a8ff', goldd='#6a2f7a', rust='#ff7a9a', rose='#a48ad0', roseb='#3d2c66',
                        panel='#140e22', cream='#ece4ff', btn='#6a4fb0'),
}

# Creature colour families: light, base, shade, dark (outline/inner), core (glowing accent)
FAM = {
    'green':  ('#b8e07a', '#6fa84a', '#3e6b2e', '#16260f', '#ffcf5a'),
    'violet': ('#d9a6ea', '#9a5ab8', '#5a2e74', '#1d0f27', '#ff5f9e'),
    'teal':   ('#9fe2d6', '#4c9e96', '#2a5f5c', '#0d2322', '#ffd47a'),
    'blue':   ('#a9c4f2', '#5d7fc6', '#34487e', '#111830', '#ff5fa8'),
    'rust':   ('#f0b27a', '#b96a3d', '#7a3a22', '#2a120b', '#ffe27a'),
    'pink':   ('#f2a6c2', '#c25a86', '#7a2e52', '#2a0f1c', '#fff0a0'),
    'cell':   ('#fff7ea', '#f0dcc0', '#c79e7c', '#2a1418', '#e8b04a'),
    'nucleus': ('#8a4a6e', '#5a2a4a', '#3a1830', '#14080f', '#ffcf5a'),
}


def load(name):
    return Image.open(SRC + name + '.png').convert('RGBA')


def classify(px):
    r, g, b, a = px
    if a < 10:
        return 0
    if r > 180 and g < 140:
        return 2            # accent (red)
    if r > 150 and g > 150 and b > 150:
        return 1            # foreground (white)
    return 3                # inner dark


def recolour(img, fam, aura_gold=None):
    """Shaded, outlined version of a 3-tone sprite + its emissive (glow) mask. Returns (rgba, glow) 2px larger."""
    lt, base, sh, dk, core = [hx(c) for c in FAM[fam]]
    w, h = img.size
    src = img.load()
    cls = [[classify(src[x, y]) for y in range(h)] for x in range(w)]
    # largest foreground component = body; small detached fg bits = aura dots
    body = set()
    if aura_gold:
        seen = set(); comps = []
        for x in range(w):
            for y in range(h):
                if cls[x][y] in (1, 2, 3) and (x, y) not in seen:
                    st = [(x, y)]; comp = []; seen.add((x, y))
                    while st:
                        cx, cy = st.pop(); comp.append((cx, cy))
                        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                            nx, ny = cx + dx, cy + dy
                            if 0 <= nx < w and 0 <= ny < h and (nx, ny) not in seen and cls[nx][ny] in (1, 2, 3):
                                seen.add((nx, ny)); st.append((nx, ny))
                    comps.append(comp)
        body = set(max(comps, key=len))
    out = Image.new('RGBA', (w + 2, h + 2), (0, 0, 0, 0))
    glow = Image.new('RGBA', (w + 2, h + 2), (0, 0, 0, 0))
    o, g = out.load(), glow.load()

    def solid(x, y):
        return 0 <= x < w and 0 <= y < h and cls[x][y] != 0 and (not aura_gold or (x, y) in body)

    for x in range(w):
        for y in range(h):
            c = cls[x][y]
            if c == 0:
                continue
            if aura_gold and (x, y) not in body:
                o[x + 1, y + 1] = hx(aura_gold, 200); g[x + 1, y + 1] = hx(aura_gold, 120)
                continue
            # light from the top left: t = 0 at the top-left corner, 1 at the bottom right
            t = (x / max(1, w - 1) + y / max(1, h - 1)) / 2
            dith = (x + y) % 2 == 0
            if c == 1:
                # white details (membranes, spikes, rims) become the bright tone, shaded on the far side
                br = not solid(x + 1, y) or not solid(x, y + 1)
                o[x + 1, y + 1] = sh if (br and t > 0.55) else (lt if t < 0.6 or dith else base)
            elif c == 2:
                o[x + 1, y + 1] = core; g[x + 1, y + 1] = core
            else:
                # the dark fill becomes the body colour, banded and dithered from light to shade
                if t < 0.28:
                    col = lt if dith else base
                elif t < 0.52:
                    col = base
                elif t < 0.66:
                    col = base if dith else sh
                else:
                    col = sh if (t < 0.8 or dith) else dk
                o[x + 1, y + 1] = col
    # outline
    for x in range(w + 2):
        for y in range(h + 2):
            if o[x, y][3] == 0:
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    nx, ny = x + dx - 1, y + dy - 1
                    if solid(nx, ny):
                        o[x, y] = hx('#0a0507', 235); break
    return out, glow


# ---------------------------------------------------------------- drawing helpers
class Scene:
    def __init__(self, mood):
        self.m = {k: (hx(v) if isinstance(v, str) and v.startswith('#') else v) for k, v in MOODS[mood].items()}
        self.world = Image.new('RGBA', (W, H), self.m['bg'])
        self.glow = Image.new('RGBA', (W, H), (0, 0, 0, 0))
        self.ui = Image.new('RGBA', (UW, UH), (0, 0, 0, 0))
        self.uiglow = Image.new('RGBA', (UW, UH), (0, 0, 0, 0))

    def put(self, img, cx, cy, glow=None, shadow=True):
        x, y = int(cx - img.width / 2), int(cy - img.height / 2)
        if shadow:
            d = ImageDraw.Draw(self.world)
            sw = max(4, int(img.width * 0.7)); sy = y + img.height - 1
            sh = Image.new('RGBA', (W, H), (0, 0, 0, 0))
            ImageDraw.Draw(sh).ellipse([cx - sw / 2, sy - 1, cx + sw / 2, sy + 2], fill=(0, 0, 0, 120))
            self.world.alpha_composite(sh)
        self.world.alpha_composite(img, (x, y))
        if glow is not None:
            self.glow.alpha_composite(glow, (x, y))

    def creature(self, name, fam, cx, cy, **kw):
        img, gl = recolour(load(name), fam, **kw)
        self.put(img, cx, cy, gl)
        return img

    # UI text
    def text(self, s, x, y, col, anchor='l', scale=1, shadow=True, glow=False):
        im = Image.new('RGBA', (len(s) * 9 + 8, 16), (0, 0, 0, 0))
        d = ImageDraw.Draw(im); d.fontmode = '1'
        d.text((1, 0), s, font=FONT, fill=col)
        bb = im.getbbox() or (0, 0, 1, 1)
        im = im.crop((0, 0, bb[2] + 1, 14))
        if scale > 1:
            im = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        if anchor == 'c':
            x -= im.width // 2
        elif anchor == 'r':
            x -= im.width
        if shadow:
            sh = Image.new('RGBA', im.size, (0, 0, 0, 0)); sh.paste((10, 5, 7, 230), (0, 0), im)
            self.ui.alpha_composite(sh, (x, y + scale))
        self.ui.alpha_composite(im, (x, y))
        if glow:
            self.uiglow.alpha_composite(im, (x, y))
        return im.width

    def blk(self, s, x, y, col, scale=2, anchor='l', glow=True, shadow=True, layer='ui'):
        im = blk.render(s, col)
        im = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        if anchor == 'c':
            x -= im.width // 2
        elif anchor == 'r':
            x -= im.width
        if shadow:
            sh = Image.new('RGBA', im.size, (0, 0, 0, 0)); sh.paste((12, 4, 6, 255), (0, 0), im)
            self.ui.alpha_composite(sh, (x, y + scale))
        self.ui.alpha_composite(im, (x, y))
        if glow:
            self.uiglow.alpha_composite(im, (x, y))
        return im.width

    def panel(self, x0, y0, x1, y1, fill=None, border=None, cut=4, width=2, alpha=225):
        fill = fill or self.m['panel']; border = border or self.m['roseb']
        d = ImageDraw.Draw(self.ui)
        pts = [(x0 + cut, y0), (x1 - cut, y0), (x1, y0 + cut), (x1, y1 - cut), (x1 - cut, y1), (x0 + cut, y1), (x0, y1 - cut), (x0, y0 + cut)]
        d.polygon(pts, fill=fill[:3] + (alpha,))
        for i in range(width):
            p = [(x0 + cut, y0 + i), (x1 - cut, y0 + i), (x1 - i, y0 + cut), (x1 - i, y1 - cut), (x1 - cut, y1 - i), (x0 + cut, y1 - i), (x0 + i, y1 - cut), (x0 + i, y0 + cut), (x0 + cut, y0 + i)]
            d.line(p, fill=border, width=1)

    def pill(self, x0, y0, x1, y1, fill, alpha=235):
        d = ImageDraw.Draw(self.ui)
        d.rounded_rectangle([x0, y0, x1, y1], radius=4, fill=fill[:3] + (alpha,))

    def icon(self, rows, x, y, scale, col, accent, layer=None):
        layer = layer or self.ui
        d = ImageDraw.Draw(layer)
        for r, row in enumerate(rows):
            for c, ch in enumerate(row):
                if ch in '#R':
                    colr = accent if ch == 'R' else col
                    d.rectangle([x + c * scale, y + r * scale, x + c * scale + scale - 1, y + r * scale + scale - 1], fill=colr)
                    if ch == 'R':
                        ImageDraw.Draw(self.uiglow).rectangle([x + c * scale, y + r * scale, x + c * scale + scale - 1, y + r * scale + scale - 1], fill=colr)

    # ------------------------------------------------------------ environment
    def environment(self, seed=3, dish=True):
        rnd = random.Random(seed)
        px = self.world.load()
        for x in range(W):
            for y in range(H):
                if rnd.random() < 0.18:
                    px[x, y] = self.m['bg2']
        d = ImageDraw.Draw(self.world)
        # faint out-of-focus cells in the medium
        bl = Image.new('RGBA', (W, H), (0, 0, 0, 0)); bd = ImageDraw.Draw(bl)
        for _ in range(14):
            x, y, r = rnd.randint(0, W), rnd.randint(0, H), rnd.randint(4, 14)
            bd.ellipse([x - r, y - r, x + r, y + r], outline=self.m['speck'][:3] + (120,), width=1)
        bl = bl.filter(ImageFilter.GaussianBlur(0.6))
        self.world.alpha_composite(bl)
        for _ in range(170):
            x, y = rnd.randrange(W), rnd.randrange(H)
            px[x, y] = self.m['speck'] if rnd.random() < 0.8 else tuple(min(255, v + 40) for v in self.m['speck'][:3]) + (255,)
        if dish:
            cx, cy, r = W // 2, H // 2 + 6, 205
            for i in range(3):
                d.ellipse([cx - r - i, cy - r * 0.72 - i, cx + r + i, cy + r * 0.72 + i], outline=self.m['rim'])
            # glass reflection on the upper-left rim
            for a in range(200, 250):
                t = math.radians(a)
                x, y = cx + (r - 3) * math.cos(t), cy + (r * 0.72 - 3) * math.sin(t)
                px[int(x), int(y)] = self.m['rimhi']
                self.glow.load()[int(x), int(y)] = self.m['rimhi'][:3] + (90,)

    # ------------------------------------------------------------ final image
    def finish(self, lamp_center=(0.42, 0.55), lamp=1.0, dim=1.0, blur_world=0):
        world = self.world
        if blur_world:
            world = world.filter(ImageFilter.GaussianBlur(blur_world))
        big = np.asarray(world.resize((W * S, H * S), Image.NEAREST).convert('RGB')).astype(np.float32) / 255
        yy, xx = np.mgrid[0:H * S, 0:W * S].astype(np.float32)
        cx, cy = lamp_center[0] * W * S, lamp_center[1] * H * S
        dist = np.sqrt(((xx - cx) / (W * S)) ** 2 + ((yy - cy) / (H * S)) ** 2 * 1.4)
        light = np.clip(1.25 - dist * 1.35, 0.35, 1.25) * lamp
        lampc = np.array(self.m['lamp'][:3], np.float32) / 255
        warm = np.clip(0.55 - dist * 1.2, 0, 1)[..., None] * lampc[None, None, :] * 0.9 * lamp
        img = big * light[..., None] + warm
        # bloom from emissive
        gl = self.glow.resize((W * S, H * S), Image.NEAREST)
        for rad, k in ((6, 0.9), (18, 0.7), (44, 0.45)):
            b = np.asarray(gl.filter(ImageFilter.GaussianBlur(rad)).convert('RGBA')).astype(np.float32) / 255
            img += b[..., :3] * b[..., 3:4] * k
        img *= dim
        # UI
        ui = self.ui.resize((UW * 2, UH * 2), Image.NEAREST)
        uig = self.uiglow.resize((UW * 2, UH * 2), Image.NEAREST)
        u = np.asarray(ui).astype(np.float32) / 255
        img = img * (1 - u[..., 3:4]) + u[..., :3] * u[..., 3:4]
        for rad, k in ((5, 0.35), (16, 0.25)):
            b = np.asarray(uig.filter(ImageFilter.GaussianBlur(rad))).astype(np.float32) / 255
            img += b[..., :3] * b[..., 3:4] * k
        # vignette
        vd = np.sqrt(((xx - W * S / 2) / (W * S / 2)) ** 2 + ((yy - H * S / 2) / (H * S / 2)) ** 2)
        img *= np.clip(1.08 - 0.42 * vd ** 2.2, 0.25, 1)[..., None]
        # scanlines + grain
        img *= np.where((yy.astype(int) % 4) == 3, 0.9, 1.0)[..., None]
        rng = np.random.default_rng(7)
        img += (rng.standard_normal((H * S, W * S, 1)).astype(np.float32) * 0.018)
        return Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8))
