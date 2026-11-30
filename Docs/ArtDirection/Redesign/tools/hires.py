"""Hi-res mockups (Moonlight): world AND UI on one 640x360 grid shown at 3x (1920x1080), like the references.
Sprites stay real pixel art at 1 px = 1 grid px, so everything reads finer and cleaner than the current
416x234 world / 320x180 UI. Uses the exported game art (export/Redesign) and the original blackletter (blk.py)."""
import json, math, random
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import blk

G_W, G_H, SC = 640, 360, 3
ART = 'export/Redesign/'
FONT = ImageFont.truetype('src/Unity/AntiBacteria_Unity/Assets/Fonts/m6x11cyrillic.ttf', 16)
PERKS = json.load(open('perks.json'))


def hx(s, a=255):
    s = s.lstrip('#')
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


M = dict(grid='#0f1930', grid2='#16244a', bg='#05080f', floor='#0a1120', speck='#18233c', ring='#121c33', rim='#2e406a', rimhi='#5a74b0',
         lamp=(40, 80, 170), gold='#f0b84a', goldd='#8a6224', cream='#dfe8f3', dim='#7f8cab', panel='#0f1729',
         edge='#2f4170', edgehi='#4b62a0', rare='#7fb4ff', epic='#e45aa0', leg='#f0b84a', heart='#ff5f7a',
         btn='#2f56a8', btnhi='#5a82d6')
C = {k: (hx(v) if isinstance(v, str) else v) for k, v in M.items()}
RAR = {'C': ('edgehi', 'COMMON'), 'R': ('rare', 'RARE'), 'E': ('epic', 'EPIC'), 'L': ('leg', 'LEGENDARY')}


def sprite(path):
    return Image.open(ART + path + '.png').convert('RGBA')


def maybe(path):
    try:
        return sprite(path)
    except FileNotFoundError:
        return None


class Layer:
    def __init__(self, w, h, fill):
        self.W, self.H = w, h
        self.base = Image.new('RGBA', (w, h), fill)
        self.glow = Image.new('RGBA', (w, h), (0, 0, 0, 0))

    # ------------------------------------------------ primitives
    def px(self, x, y, c, glow=False):
        if 0 <= x < self.W and 0 <= y < self.H:
            self.base.putpixel((x, y), c)
            if glow:
                self.glow.putpixel((x, y), c)

    def rect(self, x0, y0, x1, y1, c, glow=False):
        d = ImageDraw.Draw(self.base); d.rectangle([x0, y0, x1, y1], fill=c)
        if glow:
            ImageDraw.Draw(self.glow).rectangle([x0, y0, x1, y1], fill=c)

    def blend_rect(self, x0, y0, x1, y1, c):
        ov = Image.new('RGBA', (self.W, self.H), (0, 0, 0, 0)); ImageDraw.Draw(ov).rectangle([x0, y0, x1, y1], fill=c)
        self.base.alpha_composite(ov)

    def put(self, img, cx, cy, glow=None, shadow=True, alpha=1.0, feet=False):
        if alpha < 1:
            img = img.copy(); a = np.array(img); a[..., 3] = (a[..., 3] * alpha).astype(np.uint8); img = Image.fromarray(a)
        x = int(round(cx - img.width / 2)); y = int(round(cy - (img.height if feet else img.height / 2)))
        if shadow:
            sh = Image.new('RGBA', (self.W, self.H), (0, 0, 0, 0)); sw = max(4, int(img.width * 0.55))
            by = y + img.height - 2
            ImageDraw.Draw(sh).ellipse([cx - sw / 2, by - 1, cx + sw / 2, by + 2], fill=(0, 0, 0, int(140 * alpha)))
            self.base.alpha_composite(sh)
        self.base.alpha_composite(img, (x, y))
        if glow is not None:
            self.glow.alpha_composite(glow, (x, y))
        return x, y

    def text(self, s, x, y, col, anchor='l', shadow=True, glow=False, scale=1):
        x, y = int(x), int(y)
        im = Image.new('RGBA', (len(s) * 9 + 8, 16), (0, 0, 0, 0))
        d = ImageDraw.Draw(im); d.fontmode = '1'; d.text((1, 0), s, font=FONT, fill=col)
        bb = im.getbbox() or (0, 0, 1, 1)
        im = im.crop((0, 0, bb[2] + 1, 14))
        if scale > 1:
            im = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        if anchor == 'c': x -= im.width // 2
        elif anchor == 'r': x -= im.width
        if shadow:
            sh = Image.new('RGBA', im.size, (0, 0, 0, 0)); sh.paste((2, 4, 10, 220), (0, 0), im)
            self.base.alpha_composite(sh, (x, y + 1))
        self.base.alpha_composite(im, (x, y))
        if glow:
            self.glow.alpha_composite(im, (x, y))
        return im.width

    def blk(self, s, x, y, col, scale=1, anchor='l', glow=True, shade=True):
        im = blk.render(s, (255, 255, 255, 255))
        a = np.array(im).astype(float)
        if shade:  # top-lit gradient like the in-game blackletter
            for r in range(a.shape[0]):
                f = 1.0 - 0.38 * r / (a.shape[0] - 1)
                a[r, :, :3] *= f
        a[..., 0] *= col[0] / 255; a[..., 1] *= col[1] / 255; a[..., 2] *= col[2] / 255
        im = Image.fromarray(a.astype(np.uint8))
        # 1 px dark outline
        o = Image.new('RGBA', (im.width + 2, im.height + 3), (0, 0, 0, 0))
        m = im.split()[3]
        for dx in (0, 1, 2):
            for dy in (0, 1, 2):
                o.paste((3, 5, 12, 255), (dx, dy), m)
        o.paste((3, 5, 12, 150), (1, 2 + 1), m)
        o.alpha_composite(im, (1, 1))
        if scale > 1:
            o = o.resize((o.width * scale, o.height * scale), Image.NEAREST)
        if anchor == 'c': x -= o.width // 2
        elif anchor == 'r': x -= o.width
        self.base.alpha_composite(o, (x, y))
        if glow:
            g = o.copy(); ga = np.array(g); ga[..., 3] = (ga[..., 3] * 0.35).astype(np.uint8)
            self.glow.alpha_composite(Image.fromarray(ga), (x, y))
        return o.width

    def rows(self, rows, x, y, col, red=None, scale=1, glow=False):
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                c = col if ch == '#' else red if ch == 'R' else None
                if c is None: continue
                for sy in range(scale):
                    for sx in range(scale):
                        self.px(x + i * scale + sx, y + j * scale + sy, c, glow=glow)

    def box(self, x0, y0, x1, y1, fill=None, edge=None, alpha=235, cut=True):
        """Panel: fill + 1 px edge with clipped corner pixels."""
        if fill is not None:
            self.blend_rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, fill[:3] + (alpha,))
        if edge is not None:
            d = ImageDraw.Draw(self.base)
            d.line([x0 + 1, y0, x1 - 1, y0], fill=edge); d.line([x0 + 1, y1, x1 - 1, y1], fill=edge)
            d.line([x0, y0 + 1, x0, y1 - 1], fill=edge); d.line([x1, y0 + 1, x1, y1 - 1], fill=edge)

    def divider(self, x, y, w, c):
        ImageDraw.Draw(self.base).line([x, y, x + w - 1, y], fill=c)

    def keycap(self, label, x, y):
        im = Image.new('RGBA', (200, 16)); d = ImageDraw.Draw(im); d.fontmode = '1'; d.text((1, 0), label, font=FONT, fill=(255, 255, 255, 255))
        tw = im.getbbox()[2]
        w = tw + 9
        self.box(x, y - 2, x + w, y + 13, C['panel'], C['edgehi'], alpha=255)
        self.text(label, x + 4, y, C['cream'], shadow=False)
        return w + 1


UI_W, UI_H, UI_SC = 960, 540, 2


class Frame:
    """World on a 640x360 grid (3x), UI on a 960x540 grid (2x): both at 1920x1080."""
    def __init__(self):
        self.w = Layer(G_W, G_H, C['bg'])
        self.u = Layer(UI_W, UI_H, (0, 0, 0, 0))
        self.h = Layer(G_W, G_H, (0, 0, 0, 0))   # icons, hearts, big numbers: same pixel size as the world

    def render(self, path, lamp=None, lamp_r=150, vignette=0.55, dim_world=0):
        img = self.w.base.copy()
        if lamp:
            ov = np.zeros((G_H, G_W, 3))
            yy, xx = np.mgrid[0:G_H, 0:G_W]
            d = np.sqrt((xx - lamp[0]) ** 2 + ((yy - lamp[1]) * 1.1) ** 2) / lamp_r
            f = np.clip(1 - d, 0, 1) ** 1.6 * 0.55
            ov += f[..., None] * np.array(C['lamp'])
            a = np.array(img).astype(float); a[..., :3] = np.clip(a[..., :3] + ov, 0, 255)
            img = Image.fromarray(a.astype(np.uint8))
        world = img.resize((1920, 1080), Image.NEAREST)
        wg = self.w.glow.resize((1920, 1080), Image.NEAREST)
        if dim_world:
            world.alpha_composite(Image.new('RGBA', world.size, (3, 6, 13, dim_world)))
            wga = np.array(wg); wga[..., 3] = (wga[..., 3] * (1 - dim_world / 255)).astype(np.uint8); wg = Image.fromarray(wga)
        world.alpha_composite(self.u.base.resize((1920, 1080), Image.NEAREST))
        world.alpha_composite(self.h.base.resize((1920, 1080), Image.NEAREST))
        glow = Image.new('RGBA', (1920, 1080), (0, 0, 0, 0)); glow.alpha_composite(wg)
        glow.alpha_composite(self.u.glow.resize((1920, 1080), Image.NEAREST))
        glow.alpha_composite(self.h.glow.resize((1920, 1080), Image.NEAREST))
        a = np.array(world.convert('RGB')).astype(float)
        ga = np.array(glow).astype(float); ga = ga[..., :3] * (ga[..., 3:] / 255)
        gi = Image.fromarray(ga.astype(np.uint8))
        b1 = np.array(gi.filter(ImageFilter.GaussianBlur(6))).astype(float)
        b2 = np.array(gi.filter(ImageFilter.GaussianBlur(22))).astype(float)
        a = a + b1 * 0.8 + b2 * 0.6
        H_, W_ = a.shape[:2]
        yy, xx = np.mgrid[0:H_, 0:W_]
        d = np.sqrt(((xx - W_ / 2) / (W_ / 2)) ** 2 + ((yy - H_ / 2) / (H_ / 2)) ** 2)
        a *= (1 - vignette * np.clip(d - 0.45, 0, 1) ** 1.3)[..., None]
        a[2::3] *= 0.9                                    # scanlines: every third screen row
        rng = np.random.default_rng(3)
        a += rng.normal(0, 5.5, a.shape[:2])[..., None]   # film grain
        Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(path)


# ---------------------------------------------------------------- world pieces (draw on a Layer: f.w)
ARENA = (104, 28, 535, 331)   # the real arena: 432 x 304 px, whole dish on screen


def floor(w, seed=2):
    x0, y0, x1, y1 = ARENA
    rnd = random.Random(seed)
    for _ in range(260):
        w.px(rnd.randrange(G_W), rnd.randrange(G_H), C['speck'][:3] + (110,))
    w.box(x0, y0, x1, y1, C['floor'], None, alpha=255)
    for _ in range(420):
        w.px(rnd.randrange(x0 + 2, x1 - 1), rnd.randrange(y0 + 2, y1 - 1), C['speck'] if rnd.random() < 0.8 else C['ring'])
    d = ImageDraw.Draw(w.base)
    for _ in range(9):
        cx, cy, r = rnd.randrange(x0 + 20, x1 - 20), rnd.randrange(y0 + 20, y1 - 20), rnd.randint(6, 16)
        d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=C['ring'])
    # counting-chamber grid (like a microscope slide), barely there
    for gx in range(x0 + 16, x1, 16):
        for gy in range(y0 + 1, y1):
            if gy % 2 == 0:
                w.px(gx, gy, C['grid'] if (gx - x0) % 64 else C['grid2'])
    for gy in range(y0 + 16, y1, 16):
        for gx in range(x0 + 1, x1):
            if gx % 2 == 0:
                w.px(gx, gy, C['grid'] if (gy - y0) % 64 else C['grid2'])
    # floating motes
    for _ in range(40):
        w.px(rnd.randrange(x0 + 4, x1 - 4), rnd.randrange(y0 + 4, y1 - 4), hx('#9fb8ff', rnd.randint(60, 140)), glow=rnd.random() < 0.3)
    # membrane: thin rim, dotted inner line, short cilia outside (the game's wall, cleaned up)
    for x in range(x0 + 2, x1 - 1, 4):
        ln = 2 + (x // 4) % 2
        for k in range(1, ln + 1):
            w.px(x + (k == ln) * ((x // 8) % 2 * 2 - 1), y0 - k, C['rim'][:3] + (200 - k * 40,))
            w.px(x - (k == ln) * ((x // 8) % 2 * 2 - 1), y1 + k, C['rim'][:3] + (200 - k * 40,))
    for y in range(y0 + 2, y1 - 1, 4):
        ln = 2 + (y // 4) % 2
        for k in range(1, ln + 1):
            w.px(x0 - k, y + (k == ln) * ((y // 8) % 2 * 2 - 1), C['rim'][:3] + (200 - k * 40,))
            w.px(x1 + k, y - (k == ln) * ((y // 8) % 2 * 2 - 1), C['rim'][:3] + (200 - k * 40,))
    w.box(x0, y0, x1, y1, None, C['rim'])
    for x in range(x0 + 3, x1 - 2, 3):
        w.px(x, y0 + 2, C['rimhi'][:3] + (150,)); w.px(x, y1 - 2, C['rimhi'][:3] + (150,))
    for y in range(y0 + 3, y1 - 2, 3):
        w.px(x0 + 2, y, C['rimhi'][:3] + (150,)); w.px(x1 - 2, y, C['rimhi'][:3] + (150,))


def creature(w, key, x, y, frame=0, flip=False, alpha=1.0, shadow=True):
    img = sprite(f'Creatures/{key}_{frame}'); gl = maybe(f'Creatures/{key}_{frame}_glow')
    if flip:
        img = img.transpose(Image.FLIP_LEFT_RIGHT); gl = gl.transpose(Image.FLIP_LEFT_RIGHT) if gl else None
    return w.put(img, x, y, gl, shadow=shadow, alpha=alpha)


def shot(w, x, y, ang):
    dx, dy = math.cos(ang), math.sin(ang)
    for i in range(6):
        c = hx('#fff4c8') if i < 2 else hx('#ffc35a') if i < 4 else hx('#e2702a', 160)
        w.px(int(round(x - dx * i)), int(round(y - dy * i)), c, glow=True)
        if i < 2:
            w.px(int(round(x - dx * i - dy)), int(round(y - dy * i + dx)), hx('#ffc35a'), glow=True)


def ebullet(w, x, y):
    d, g = ImageDraw.Draw(w.base), ImageDraw.Draw(w.glow)
    d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=hx('#ff4f9a')); g.ellipse([x - 2, y - 2, x + 2, y + 2], fill=hx('#ff4f9a'))
    w.px(x, y - 1, hx('#ffe3f0'))


def hpbar(w, x, y, frac, wd=12):
    w.rect(x - wd // 2, y, x + wd // 2, y, hx('#1a1020'))
    w.rect(x - wd // 2, y, x - wd // 2 + max(0, int(wd * frac)), y, hx('#e2475e'))


def orb(w, x, y):
    w.put(sprite('Sprites/vitamin_orb_0'), x, y, maybe('Sprites/vitamin_orb_0_glow'), shadow=False)


def reticle(w, x, y, r=16):
    for a in range(0, 360, 2):
        if 290 < a < 320: continue
        t = math.radians(a)
        w.px(int(round(x + r * math.cos(t))), int(round(y + r * math.sin(t))), hx('#eef3ff', 230))
    w.px(x, y, hx('#ffffff'))


HEART = [".##.##.", "#######", "#######", ".#####.", "..###..", "...#..."]
HEART_E = [".##.##.", "#..#..#", "#.....#", ".#...#.", "..#.#..", "...#..."]
DISH = ["..#####..", ".#.....#.", "#..R....#", "#....R..#", "#.R.....#", "#.....R.#", "#...R...#", ".#.....#.", "..#####.."]
CAPSULE = ["..####.", ".#RR###", "#RRR###", "#RR###.", ".###..."]
DIAMOND = ["..#..", ".###.", "#####", ".###.", "..#.."]
CURSOR = ["#.......", "##......", "#R#.....", "#RR#....", "#RRR#...", "#RRRR#..", "#RRRRR#.", "#RR####.", "#R#.....", "##......", "#......."]


def perk_icon(l, name, x, y, scale=2, col=None):
    l.rows(PERKS[name]['icon'], int(x), int(y), col or C['cream'], red=C['gold'], scale=scale)


# ---------------------------------------------------------------- scenes
def gameplay(hud=True):
    f = Frame(); w = f.w
    floor(w)
    P = (330, 196)
    crowd = [('spiky', 210, 120, 0, False), ('spiky', 452, 248, 1, True), ('gnida', 170, 270, 1, False),
             ('gnida', 196, 290, 0, False), ('gnida', 228, 280, 1, False), ('zigzag', 470, 118, 0, True),
             ('shooter', 404, 86, 1, True), ('loctopus', 262, 236, 0, False), ('tentacle', 494, 196, 1, True),
             ('spiral', 150, 170, 0, False), ('big', 270, 92, 0, False), ('adrenalium', 384, 286, 1, True),
             ('sunux', 168, 70, 0, False), ('chorux', 506, 290, 0, True)]
    for k, x, y, fr, fl in crowd:
        creature(w, k, x, y, fr, flip=fl)
    for (x, y, fr) in ((210, 104, 0.4), (404, 66, 0.7), (270, 72, 0.55), (262, 223, 0.3)):
        hpbar(w, x, y, fr)
    creature(w, 'hero', P[0], P[1], 0)
    for i in range(6):
        t = i / 6
        shot(w, int(P[0] + (452 - P[0]) * t * 0.9) + 8, int(P[1] - 2 + (248 - P[1]) * t * 0.9), math.atan2(248 - P[1], 452 - P[0]))
    for i in range(4):
        shot(w, int(P[0] - (P[0] - 262) * (0.2 + i * 0.18)), int(P[1] + (236 - P[1]) * (0.2 + i * 0.18)), math.atan2(236 - P[1], 262 - P[0]))
    for x, y in ((404, 104), (396, 118), (388, 134), (412, 112), (420, 126)):
        ebullet(w, x, y)
    for x, y in ((300, 230), (312, 238), (240, 150), (430, 210), (220, 200)):
        orb(w, x, y)
    reticle(w, 452, 248)
    # damage numbers live on the UI grid (finer), positioned over the world (x1.5)
    for s_, x, y, c in (('12', 444, 228, C['cream']), ('12', 458, 222, C['cream']), ('24', 266, 214, C['gold'])):
        f.u.text(s_, int(x * 1.5), int(y * 1.5), c, 'c')
    if hud:
        hud_game(f)
    return f, P


def hud_game(f):
    u, h = f.u, f.h
    # top-left: room (icon box + number), hearts under it
    u.box(22, 22, 58, 58, C['panel'], C['edge'])
    h.rows(DISH, 22, 22, C['gold'], red=C['gold'])
    u.box(62, 22, 140, 58, C['panel'], C['edge'], alpha=140)
    h.blk('7', 67, 13, C['gold'], scale=2, anchor='c')
    u.text('ROOM 7 OF 50', 22, 66, C['dim'])
    u.box(22, 86, 88, 106, C['panel'], C['edge'])
    for i in range(3):
        h.rows(HEART if i < 2 else HEART_E, 18 + i * 10, 61, C['heart'])
    # top-right: vitamins (number + capsule box)
    u.box(820, 22, 898, 58, C['panel'], C['edge'], alpha=140)
    h.blk('163', 573, 13, C['gold'], scale=2, anchor='c')
    u.box(902, 22, 938, 58, C['panel'], C['edge'])
    h.rows(CAPSULE, 610, 24, C['cream'], red=C['heart'])
    # level / next perk pill
    u.box(800, 72, 938, 92, C['panel'], C['edge'])
    u.text('LV 4', 810, 75, C['gold'])
    u.text('NEXT PERK', 846, 75, C['dim'])
    u.rect(810, 96, 938, 97, hx('#16203a')); u.rect(810, 96, 900, 97, C['gold'], glow=True)
    # perks column
    u.box(878, 112, 938, 130, C['panel'], None, alpha=200)
    u.text('PERKS', 908, 114, C['dim'], 'c', shadow=False)
    for i, (n, r) in enumerate((('RapidFire', 'C'), ('FrostShots', 'R'), ('ChainZap', 'E'))):
        y = 138 + i * 42
        u.box(902, y, 938, y + 36, C['panel'], C[RAR[r][0]])
        perk_icon(h, n, 609, (y + 9) // 1.5, scale=1)
    # slow-motion meter, top centre
    u.rect(420, 24, 540, 25, hx('#16203a')); u.rect(420, 24, 500, 25, hx('#8fb4ff'), glow=True)
    u.text('MUTATION 2', 22, 510, C['dim'])


def wrap(s, n):
    out, line = [], ''
    for w in s.split():
        if len(line) + len(w) + (1 if line else 0) > n:
            out.append(line); line = w
        else:
            line = (line + ' ' + w) if line else w
    if line: out.append(line)
    return out


def card(f, x0, y0, name, title, rarity, desc, rank, maxr, sel=False, new=False):
    u = f.u
    w, h = 250, 300
    key, word = RAR[rarity]
    col = C[key]
    u.box(x0, y0, x0 + w, y0 + h, C['panel'], col if sel else col[:3] + (150,), alpha=245)
    if sel:
        u.box(x0 + 2, y0 + 2, x0 + w - 2, y0 + h - 2, None, col[:3] + (80,))
    f.h.text(title, (x0 + 18) // 1.5, (y0 + 14) // 1.5, col if rarity != 'C' else C['cream'], glow=sel)
    u.text(word + ' PERK', x0 + 18, y0 + 52, col)
    u.text('NEW' if new else f'RANK {rank}/{maxr}', x0 + w - 18, y0 + 52, col, 'r')
    u.divider(x0 + 18, y0 + 74, 26, col)
    u.box(x0 + 18, y0 + 86, x0 + w - 18, y0 + 160, hx('#070c18'), C['edge'], alpha=255)
    perk_icon(f.h, name, (x0 + w // 2) // 1.5 - 13, (y0 + 123) // 1.5 - 13, scale=3)
    u.divider(x0 + 18, y0 + 174, 26, col)
    yy = y0 + 186
    for i, line in enumerate(wrap(desc.upper(), 30)):
        if i == 0:
            u.rows(DIAMOND, x0 + 18, yy + 3, col)
        u.text(line, x0 + 30, yy, C['cream'] if sel else C['cream'][:3] + (215,))
        yy += 16
    u.text(f'MAX RANK {maxr}', x0 + 18, y0 + h - 26, C['dim'])


def level_up():
    f, P = gameplay(hud=True)
    u = f.u
    # the HUD stays, the arena dims behind the cards
    u.blk('Level Up!', 480, 24, C['gold'], scale=3, anchor='c')
    u.divider(462, 82, 36, C['gold'])
    u.text('LEVEL 5  -  CHOOSE A PERK', 480, 92, C['cream'], 'c')
    x = 480 - (250 * 3 + 20 * 2) // 2
    card(f, x, 128, 'RapidFire', 'Rapid Fire', 'C', 'Shoot 12% faster', 2, 3)
    card(f, x + 270, 128, 'ChainZap', 'Chain Zap', 'E', 'Kills zap 1 nearby enemy', 0, 2, sel=True, new=True)
    card(f, x + 540, 128, 'FrostShots', 'Frost Shots', 'R', '15% chance to slow enemies you hit', 0, 2, new=True)
    kx = 372
    kx += u.keycap('ENTER', kx, 466) + 6; kx += u.text('PICK', kx, 466, C['dim']) + 34
    kx += u.keycap('R', kx, 466) + 6; u.text('REROLL (2)', kx, 466, C['dim'])
    u.rows(CURSOR, 600, 400, C['cream'], red=hx('#0a0f1c'), scale=2)
    return f, P


def main_menu():
    f = Frame(); w, u = f.w, f.u
    rnd = random.Random(7)
    for _ in range(320):
        w.px(rnd.randrange(G_W), rnd.randrange(G_H), C['speck'][:3] + (rnd.randint(70, 160),))
    for k, x, y, fl in (('spiky', 92, 70, False), ('gnida', 548, 92, True), ('loctopus', 120, 268, False),
                         ('sunux', 540, 270, True), ('zigzag', 70, 170, False), ('tentacle', 586, 182, True),
                         ('shooter', 470, 320, True), ('spiral', 176, 318, False)):
        creature(w, k, x, y, 0, flip=fl, alpha=0.55, shadow=False)
    wa = blk.render('Anti').width
    total = (wa + 1 + blk.render('Bacteria').width + 2) * 3
    lx = 480 - total // 2
    u.blk('Anti', lx, 100, C['gold'], scale=3)
    u.blk('Bacteria', lx + (wa + 1) * 3, 100, C['cream'], scale=3)
    u.divider(456, 158, 48, C['gold'])
    items = ['Start Game', 'Upgrade Character', 'Leaderboards', 'Options', 'About', 'Quit']
    y = 206
    for i, s_ in enumerate(items):
        if i == 0:
            u.box(380, y - 7, 580, y + 19, C['btn'], C['btnhi'], alpha=255)
            u.divider(382, y - 6, 197, C['btnhi'][:3] + (150,))
            u.text(s_.upper(), 480, y, C['cream'], 'c', glow=True)
        else:
            u.text(s_.upper(), 480, y, C['cream'][:3] + (190,), 'c')
        y += 34
    u.text('v1.0', 14, 516, C['dim'])
    kx = 420; kx += u.keycap('ENTER', kx, 508) + 6; u.text('SELECT', kx, 508, C['dim'])
    # daily run card, right
    u.box(716, 206, 930, 300, C['panel'], C['edge'])
    u.box(770, 197, 858, 215, hx('#152240'), None, alpha=255)
    u.text('DAILY RUN', 814, 199, C['dim'], 'c', shadow=False)
    u.text('30 NOV', 734, 226, C['cream'])
    u.text('SAME RUN FOR EVERYONE', 734, 248, C['gold'])
    u.text('BEST ROOM 12', 734, 270, C['dim'])
    return f, (320, 180)


if __name__ == '__main__':
    import os
    os.makedirs('hires', exist_ok=True)
    f, P = gameplay(); f.render('hires/gameplay.png', lamp=P, lamp_r=170)
    f, P = level_up(); f.render('hires/levelup.png', lamp=P, lamp_r=170, vignette=0.6, dim_world=170)
    f, P = main_menu(); f.render('hires/menu.png', lamp=(320, 160), lamp_r=260)
    print('ok')
