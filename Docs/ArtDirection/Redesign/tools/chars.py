"""Creature versions of AntiBacteria's cell and bacteria: shaded bodies, faces, stubby arms and legs.
Each keeps its original enemy's silhouette and colour family so it still reads in play."""
import math
from PIL import Image
from render import hx, FAM

OUT = hx('#0a0507', 255)
EYE = hx('#f7efe6')
PUP = hx('#1a0d10')
MOUTH = hx('#4a1020')
TOOTH = hx('#fff4e8')
BAYER = [[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]

FAM2 = dict(FAM)
FAM2['hero'] = ('#fff8ec', '#f2dcbc', '#c9997a', '#7a4e40', '#e8b04a')


class Char:
    def __init__(self, w, h, fam):
        self.w, self.h = w, h
        self.fam = [hx(c) for c in FAM2[fam]]
        self.img = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        self.glow = Image.new('RGBA', (w, h), (0, 0, 0, 0))
        self.px = self.img.load()
        self.mask = set()

    def set(self, x, y, c, glow=False):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.px[x, y] = c
            if glow:
                self.glow.load()[x, y] = c

    # ------------------------------------------------ bodies (sphere shading, light from top left)
    def body(self, cx, cy, rx, ry, edge=None, tone_shift=0.0):
        self.anchor = (cx, cy)
        lt, base, sh, dk, core = self.fam
        for y in range(self.h):
            for x in range(self.w):
                nx, ny = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
                rr = nx * nx + ny * ny
                lim = 1.0
                if edge:
                    lim = edge(math.atan2(ny, nx))
                if rr > lim:
                    continue
                nz = math.sqrt(max(0.0, 1 - min(rr, 1)))
                i = -0.5 * nx - 0.6 * ny + 0.6 * nz + 0.08 + tone_shift
                d = (BAYER[y % 4][x % 4] + 0.5) / 16 * 0.14 - 0.07
                i += d
                col = lt if i > 0.78 else base if i > 0.42 else sh if i > 0.12 else dk
                self.set(x, y, col)
                self.mask.add((x, y))

    # ------------------------------------------------ face
    def eye(self, x, y, size=3, look=(1, 0), brow=None, lid=False):
        for dy in range(size):
            for dx in range(size):
                corner = size >= 3 and (dx in (0, size - 1)) and (dy in (0, size - 1))
                if not corner or size == 2:
                    self.set(x + dx, y + dy, EYE)
        px_ = x + size // 2 + (1 if look[0] > 0 and size >= 3 else -1 if look[0] < 0 and size >= 3 else 0)
        py_ = y + size // 2 + (1 if look[1] > 0 else 0)
        if size >= 4:
            for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
                self.set(px_ - 1 + dx, py_ - 1 + dy, PUP)
        else:
            self.set(px_, py_, PUP)
        if lid:
            for dx in range(size):
                self.set(x + dx, y, self.fam[2])
        if brow == 'angry_l':
            for i in range(size + 1):
                self.set(x - 1 + i, y - 2 + i // 2, OUT)
        elif brow == 'angry_r':
            for i in range(size + 1):
                self.set(x + size - i, y - 2 + i // 2, OUT)
        elif brow == 'flat':
            for i in range(size):
                self.set(x + i, y - 2, OUT)

    def doteye(self, x, y, h=3):
        for dy in range(h):
            for dx in range(2):
                self.set(x + dx, y + dy, PUP)
        self.set(x + 1, y, EYE)

    def mouth(self, x, y, kind, w=4):
        if kind == 'grin':           # wide toothy grin
            for i in range(w):
                self.set(x + i, y, MOUTH); self.set(x + i, y + 1, MOUTH)
                if i % 2 == 0:
                    self.set(x + i, y, TOOTH)
            self.set(x - 1, y - 1, OUT); self.set(x + w, y - 1, OUT)
        elif kind == 'smile':
            self.set(x, y, OUT); self.set(x + w - 1, y, OUT)
            for i in range(1, w - 1):
                self.set(x + i, y + 1, OUT)
        elif kind == 'o':
            for dx, dy in ((1, 0), (0, 1), (2, 1), (1, 2)):
                self.set(x + dx, y + dy, OUT)
            self.set(x + 1, y + 1, MOUTH)
        elif kind == 'fangs':
            for i in range(w):
                self.set(x + i, y, OUT)
            self.set(x, y + 1, TOOTH); self.set(x + w - 1, y + 1, TOOTH)
        elif kind == 'smirk':
            for i in range(w):
                self.set(x + i, y + (1 if i == w - 1 else 0) - (1 if i == 0 else 0), OUT)
        elif kind == 'cannon':       # the shooter's mouth is a glowing barrel
            for dy in range(w):
                for dx in range(w):
                    self.set(x + dx, y + dy, OUT)
            core = self.fam[4]
            for dy in range(1, w - 1):
                for dx in range(1, w - 1):
                    self.set(x + dx, y + dy, core, glow=True)

    # ------------------------------------------------ limbs
    def line(self, x0, y0, x1, y1, c):
        n = max(abs(x1 - x0), abs(y1 - y0), 1)
        for i in range(n + 1):
            self.set(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), c)

    def leg(self, x, y, length=3, step=0, foot=1):
        c = self.fam[2]
        self.line(x, y, x, y + length - step, c)
        fy = y + length - step
        for i in range(2):
            self.set(x + i * foot, fy, self.fam[3])
        self.set(x + 2 * foot, fy, self.fam[3])

    def arm(self, x0, y0, x1, y1, hand=True):
        self.line(x0, y0, x1, y1, self.fam[2])
        if hand:
            for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
                self.set(x1 + dx - (1 if x1 < x0 else 0), y1 + dy - 1, self.fam[1])

    def spike(self, x, y, dx, dy, n=2):
        for i in range(1, n + 1):
            self.set(x + dx * i, y + dy * i, self.fam[0] if i == n else self.fam[1])

    def finish(self, crop=True):
        """Outline everything, return (rgba, glow) with a 1 px border."""
        w, h = self.w + 2, self.h + 2
        out = Image.new('RGBA', (w, h), (0, 0, 0, 0)); out.alpha_composite(self.img, (1, 1))
        o = out.load(); src = self.img.load()
        for y in range(h):
            for x in range(w):
                if o[x, y][3]:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    sx, sy = x + dx - 1, y + dy - 1
                    if 0 <= sx < self.w and 0 <= sy < self.h and src[sx, sy][3] and src[sx, sy] != OUT:
                        o[x, y] = OUT; break
        g = Image.new('RGBA', (w, h), (0, 0, 0, 0)); g.alpha_composite(self.glow, (1, 1))
        if not crop:
            self.pivot = ((self.anchor[0] + 1) / w, 1 - (self.anchor[1] + 1) / h)
            return out, g
        bb = out.getbbox()
        return out.crop(bb), g.crop(bb)


# ---------------------------------------------------------------- the cast (frame 0 or 1 = walk step)

def hero(f=0, look=(1, 0), crop=True):
    """The player: a plump cream cell with a determined face, holding a charged gold shot."""
    c = Char(26, 26, 'hero')
    bob = 1 if f else 0
    c.leg(9, 19 + bob, 4, step=1 if f else 0); c.leg(14, 19 + bob, 4, step=0 if f else 1)
    c.arm(4, 13 + bob, 1, 16 + bob)
    c.body(12, 12 + bob, 8.5, 8.5, tone_shift=0.12)
    c.arm(20, 13 + bob, 23, 11 + bob, hand=False)
    for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1), (2, 0), (2, 1), (0, -1), (1, -1), (2, -1)):
        c.set(22 + dx, 10 + bob + dy, hx('#ffd56a'), glow=True)
    c.set(23, 10 + bob, hx('#fff6d0'), glow=True)
    c.doteye(10, 8 + bob, 3); c.doteye(15, 8 + bob, 3)
    c.mouth(11, 12 + bob, 'smile', 5)
    # rosy cheek
    c.set(8, 11 + bob, hx('#e8a08a')); c.set(9, 11 + bob, hx('#e8a08a')); c.set(18, 11 + bob, hx('#e8a08a'))
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def spiky(f=0, crop=True):
    """Green coccus covered in spikes, all teeth and attitude."""
    c = Char(24, 26, 'green')
    b = 1 if f else 0
    c.leg(8, 18 + b, 4, step=1 if f else 0); c.leg(14, 18 + b, 4, step=0 if f else 1)
    c.body(12, 12 + b, 7, 7)
    for a in range(0, 360, 40):
        t = math.radians(a + 10)
        c.spike(round(12 + 7 * math.cos(t)), round(12 + b + 7 * math.sin(t)), round(math.cos(t)), round(math.sin(t)), 2)
    c.arm(5, 13 + b, 2, 9 + b); c.arm(19, 13 + b, 22, 9 + b)
    c.eye(8, 9 + b, 3, look=(-1, 0), brow='angry_l'); c.eye(13, 9 + b, 3, look=(-1, 0), brow='angry_r')
    c.mouth(9, 14 + b, 'grin', 6)
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def zigzag(f=0, crop=True):
    """Violet diamond with a zigzag rim; sly and quick."""
    c = Char(24, 26, 'violet')
    b = 1 if f else 0
    c.leg(9, 18 + b, 4, step=1 if f else 0); c.leg(13, 18 + b, 4, step=0 if f else 1)
    c.body(12, 11 + b, 10, 10, edge=lambda a: (0.62 + 0.12 * (math.cos(a * 8) > 0)) / max(abs(math.cos(a)) + abs(math.sin(a)), 0.01) ** 2)
    c.arm(5, 12 + b, 3, 16 + b); c.arm(19, 12 + b, 21, 16 + b)
    c.eye(7, 7 + b, 4, look=(1, 0)); c.eye(13, 7 + b, 4, look=(1, 0))
    c.mouth(10, 13 + b, 'smirk', 4)
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def gnida(f=0, crop=True):
    """Teal nit: a flat oval bug on six skittering legs, with little mandibles."""
    c = Char(26, 22, 'teal')
    b = 1 if f else 0
    for i, x in enumerate((7, 12, 17)):
        st = (i + f) % 2
        c.line(x, 13, x - 3, 17 - st, c.fam[2]); c.line(x + 1, 13, x + 4, 17 - (1 - st), c.fam[2])
    c.body(13, 10, 9, 6)
    c.set(21, 9, c.fam[3]); c.set(22, 8, c.fam[3]); c.set(21, 12, c.fam[3]); c.set(22, 13, c.fam[3])
    c.eye(15, 7, 3, look=(1, 0)); c.eye(18, 8, 2)
    for x in range(6, 14, 3):
        c.set(x, 8, c.fam[0])
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def shooter(f=0, crop=True):
    """Blue gunner: a heavy round body with a glowing barrel for a mouth, braced on thick legs."""
    c = Char(32, 32, 'blue')
    b = 1 if f else 0
    for x, st in ((10, f), (19, 1 - f)):
        c.line(x, 24, x, 28 - st, c.fam[2]); c.line(x + 1, 24, x + 1, 28 - st, c.fam[2])
        for i in range(4):
            c.set(x - 1 + i, 28 - st, c.fam[3])
    c.body(15, 14 + b, 11, 11)
    c.arm(5, 16 + b, 2, 20 + b); c.arm(25, 16 + b, 28, 20 + b)
    c.eye(9, 9 + b, 4, look=(0, 1), brow='angry_l'); c.eye(17, 9 + b, 4, look=(0, 1), brow='angry_r')
    c.mouth(12, 16 + b, 'cannon', 6)
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def big(f=0, crop=True):
    """Rust giant: one big eye, tiny arms, slow waddle."""
    c = Char(32, 32, 'rust')
    b = 1 if f else 0
    c.leg(11, 24, 5, step=1 if f else 0); c.leg(18, 24, 5, step=0 if f else 1)
    c.body(15, 14 + b, 12, 11)
    c.arm(4, 15 + b, 1, 12 + b); c.arm(27, 15 + b, 30, 18 + b)
    c.eye(12, 8 + b, 6, look=(0, 0), brow='flat')
    c.mouth(12, 18 + b, 'fangs', 6)
    for x, y in ((7, 18), (22, 10), (21, 19), (9, 13)):
        c.set(x, y + b, c.fam[3])
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def spiral(f=0, crop=True):
    """Pink swirl: dizzy eyes and a little dance."""
    c = Char(24, 26, 'pink')
    b = 1 if f else 0
    c.leg(9, 18 + b, 4, step=1 if f else 0); c.leg(14, 18 + b, 4, step=0 if f else 1)
    c.body(12, 11 + b, 8, 8)
    for i in range(30):
        t = i * 0.42; r = 1 + i * 0.22
        c.set(round(12 + r * math.cos(t)), round(13 + b + r * math.sin(t) * 0.6), c.fam[2])
    c.arm(4, 11 + b, 1, 7 + b); c.arm(20, 11 + b, 23, 15 + b)
    for ex in (7, 13):
        c.eye(ex, 6 + b, 4)
        c.set(ex + 1, 7 + b, c.fam[2]); c.set(ex + 2, 8 + b, c.fam[2])
    c.mouth(10, 16 + b, 'o')
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def rednoise(f=0, crop=True):
    """Fuzzy speckled troublemaker; its rim flickers like static."""
    c = Char(24, 26, 'violet')
    b = 1 if f else 0
    c.leg(9, 18 + b, 4, step=1 if f else 0); c.leg(14, 18 + b, 4, step=0 if f else 1)
    c.body(12, 11 + b, 8, 8, edge=lambda a: 0.82 + 0.18 * math.sin(a * 11) * math.cos(a * 5))
    core = hx('#ff4f6d')
    for x, y in ((6, 14), (17, 9), (15, 16), (8, 7), (18, 14)):
        c.set(x, y + b, core, glow=True)
    c.arm(5, 12 + b, 2, 15 + b); c.arm(19, 12 + b, 22, 8 + b)
    c.eye(8, 8 + b, 3, look=(1, -1), brow='angry_l'); c.eye(13, 8 + b, 3, look=(1, -1), brow='angry_r')
    c.mouth(10, 13 + b, 'fangs', 5)
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def spawner(f=0, crop=True):
    """Mother colony: a wide dish-shaped body carrying a clutch of glowing young."""
    c = Char(32, 30, 'rust')
    c.fam = [hx(x) for x in ('#f0c08a', '#c98a4a', '#8a5530', '#3a1e10', '#ffe27a')]
    b = 1 if f else 0
    c.leg(10, 21, 6, step=1 if f else 0); c.leg(15, 22, 6, step=0 if f else 1); c.leg(20, 21, 6, step=1 if f else 0)
    c.body(16, 13 + b, 13, 10)
    for x, y in ((9, 15), (13, 17), (18, 16), (22, 14), (16, 12)):
        for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
            c.set(x + dx, y + dy + b, hx('#ffe27a'), glow=True)
    c.arm(3, 13 + b, 1, 9 + b); c.arm(29, 13 + b, 31, 9 + b)
    c.eye(11, 6 + b, 3, look=(0, 0), lid=True); c.eye(18, 6 + b, 3, look=(0, 0), lid=True)
    c.mouth(14, 10 + b, 'smile', 4)
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


CAST = [
    ('The Cell', 'you', hero), ('Spiky', 'bites on contact', spiky), ('Zigzag', 'darts in zigzags', zigzag),
    ('Gnida', 'skitters in swarms', gnida), ('Shooter', 'fires bullet fans', shooter), ('Big', 'tough and slow', big),
    ('Spiral', 'spins as it moves', spiral), ('Rednoise', 'flickers with static', rednoise), ('Spawner', 'releases more bacteria', spawner),
]


# ---------------------------------------------------------------- second wave (the rest of the enemies)

def _legs(c, xs, y, length, f):
    for i, x in enumerate(xs):
        c.leg(x, y, length, step=1 if (i + f) % 2 else 0)


def loctopus(f=0, crop=True):
    """Pink mini octopus: a round head on four curly tentacles."""
    c = Char(24, 24, 'pink')
    b = 1 if f else 0
    for i, x in enumerate((6, 10, 14, 18)):
        sway = (1 if (i + f) % 2 else -1)
        c.line(x, 14, x + sway, 18, c.fam[2]); c.set(x + sway * 2, 19, c.fam[2]); c.set(x + sway * 2 + sway, 18, c.fam[3])
    c.body(12, 10 + b, 8, 7.5)
    c.eye(7, 7 + b, 4, look=(1, 0)); c.eye(13, 7 + b, 4, look=(1, 0))
    c.mouth(11, 13 + b, 'o')
    c.set(5, 11 + b, hx('#ffc2d6')); c.set(19, 11 + b, hx('#ffc2d6'))
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def bighunter(f=0, crop=True):
    """Big blue hunter inside a wobbling bubble shell; grumpy, with grabby arms."""
    c = Char(40, 40, 'blue')
    b = 1 if f else 0
    # the bubble shell: a dithered ring
    for y in range(40):
        for x in range(40):
            d = math.hypot(x + 0.5 - 20, y + 0.5 - 19 - b * 0.5)
            if 15.5 < d < 18.5 and (x + y) % 2 == 0:
                c.set(x, y, c.fam[0] if d > 17.5 else c.fam[2])
    c.leg(15, 27, 5, step=1 if f else 0); c.leg(23, 27, 5, step=0 if f else 1)
    c.body(20, 19 + b, 10, 9.5)
    c.arm(10, 21 + b, 6, 25 + b); c.arm(30, 21 + b, 34, 17 + b)
    c.eye(13, 14 + b, 5, look=(0, 1), brow='angry_l'); c.eye(22, 14 + b, 5, look=(0, 1), brow='angry_r')
    c.mouth(16, 23 + b, 'fangs', 8)
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def sunux(f=0, crop=True):
    """Little sun: a warm round body throwing four long rays, a blazing core for a belly."""
    c = Char(38, 38, 'rust')
    c.fam = [hx(x) for x in ('#ffd9a0', '#f0a050', '#b8642a', '#3a1a0a', '#fff3a0')]
    b = 1 if f else 0
    ray = hx('#ffd27a')
    for dx, dy in ((1, 0), (-1, 0), (0, -1)):
        for i in range(11, 18):
            c.set(19 + dx * i, 18 + b + dy * i, ray, glow=i > 15)
    c.leg(15, 26, 5, step=1 if f else 0); c.leg(22, 26, 5, step=0 if f else 1)
    c.body(19, 18 + b, 9.5, 9.5)
    for y in range(-4, 5):
        for x in range(-4, 5):
            if x * x + y * y <= 14:
                c.set(19 + x, 21 + b + y, c.fam[4], glow=True)
    c.eye(14, 12 + b, 3, look=(0, 0), lid=True); c.eye(21, 12 + b, 3, look=(0, 0), lid=True)
    c.mouth(17, 16 + b, 'smile', 5)
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def adrenalium(f=0, crop=True):
    """Jittery rust diamond with a glowing heart, always on edge."""
    c = Char(22, 24, 'rust')
    b = 1 if f else 0
    c.leg(8, 16, 4, step=1 if f else 0); c.leg(13, 16, 4, step=0 if f else 1)
    c.body(11, 9 + b, 9, 9, edge=lambda a: 0.55 / max(abs(math.cos(a)) + abs(math.sin(a)), 0.01) ** 2)
    for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
        c.set(10 + dx, 11 + b + dy, c.fam[4], glow=True)
    c.arm(4, 9 + b, 1, 6 + b); c.arm(18, 9 + b, 21, 6 + b)
    c.eye(7, 5 + b, 3, look=(1, 0), brow='angry_l'); c.eye(12, 5 + b, 3, look=(1, 0), brow='angry_r')
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def chorux(f=0, crop=True):
    """Violet hex-shell with a glowing pink core showing through; wary eyes peek over the top."""
    c = Char(22, 24, 'violet')
    b = 1 if f else 0
    c.leg(8, 16, 4, step=1 if f else 0); c.leg(13, 16, 4, step=0 if f else 1)
    c.body(11, 10 + b, 8.5, 8.5, edge=lambda a: 0.80 + 0.2 * abs(math.cos(3 * a)))
    for y in range(-2, 3):
        for x in range(-2, 3):
            if abs(x) + abs(y) <= 3:
                c.set(11 + x, 12 + b + y, c.fam[4], glow=True)
    c.arm(4, 11 + b, 1, 14 + b); c.arm(18, 11 + b, 21, 14 + b)
    c.eye(7, 5 + b, 3, look=(0, 0), brow='flat'); c.eye(12, 5 + b, 3, look=(0, 0), brow='flat')
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def defender(f=0, crop=True, open_=False):
    """Small teal shield-bug; shut tight (eyes closed) or opened up (eyes and glowing core)."""
    c = Char(18, 20, 'teal')
    b = 1 if f else 0
    c.leg(6, 13, 3, step=1 if f else 0); c.leg(10, 13, 3, step=0 if f else 1)
    c.body(9, 8 + b, 7, 7, edge=lambda a: 0.75 + 0.25 * max(0.0, -math.sin(a)))
    if open_:
        c.eye(5, 4 + b, 3, look=(1, 0)); c.eye(10, 4 + b, 3, look=(1, 0))
        for dy in range(3):
            c.set(9, 9 + b + dy, c.fam[4], glow=True)
    else:
        for x in (5, 6, 7, 10, 11, 12):
            c.set(x, 6 + b, PUP)
        c.line(9, 3 + b, 9, 13 + b, c.fam[3])
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def defender_open(f=0, crop=True):
    return defender(f, crop, open_=True)


def tentacle(f=0, crop=True):
    """Green many-armed grabber: one big eye in a small body, eight wriggling arms."""
    c = Char(26, 26, 'green')
    b = 1 if f else 0
    for k in range(8):
        t = math.radians(k * 45 + 20 + (12 if (k + f) % 2 else -12))
        x0, y0 = 13 + 5 * math.cos(t), 12 + 5 * math.sin(t)
        x1, y1 = 13 + 11 * math.cos(t + 0.35), 12 + 11 * math.sin(t + 0.35)
        c.line(round(x0), round(y0), round(x1), round(y1), c.fam[2])
        c.set(round(x1), round(y1), c.fam[0])
    c.body(13, 12 + b * 0, 6.5, 6.5)
    c.eye(10, 9, 5, look=(1, 0))
    c.set(12, 15, c.fam[3]); c.set(13, 16, c.fam[3]); c.set(14, 15, c.fam[3])
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


def zamri(f=0, crop=True):
    """Frozen nit: an icy gnida, frost on its back, eyes shut, legs tucked."""
    c = Char(26, 22, 'teal')
    c.fam = [hx(x) for x in ('#e6fbff', '#9fd8ea', '#5a9ab4', '#1a3a4a', '#ffffff')]
    for i, x in enumerate((7, 12, 17)):
        st = (i + f) % 2
        c.line(x, 13, x - 2, 16 - st, c.fam[2]); c.line(x + 1, 13, x + 3, 16 - (1 - st), c.fam[2])
    c.body(13, 10, 9, 6)
    for x, y in ((8, 6), (11, 5), (14, 6), (10, 8), (6, 9)):
        c.set(x, y, c.fam[4], glow=True)
    c.set(21, 9, c.fam[3]); c.set(22, 8, c.fam[3])
    for x in (15, 16, 17, 19, 20):
        c.set(x, 8, PUP)
    return c.finish(crop) if crop else (c.finish(False) + (c.pivot,))


CAST2 = [('Loctopus', loctopus), ('Big Hunter', bighunter), ('Sunux', sunux), ('Adrenalium', adrenalium),
         ('Chorux', chorux), ('Defender', defender), ('Defender (open)', defender_open), ('Tentacle', tentacle),
         ('Zamri', zamri)]
