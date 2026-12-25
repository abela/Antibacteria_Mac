"""AntiBacteria Steam capsules, "Living Letters in red" (chosen by Giorgi, 25 Dec 2026, ANTB-35).

ANTI in white stands with the hero; the word BACTERIA is alive (hairs, eyes, teeth) and he shoots it to pieces.
Red ground, black germs, white hero: the game's Classic palette turned round. Letters are the game's font (m6x11).
Everything is drawn on a small canvas in palette indices and scaled up by a whole number.

Run: python3 Tools/make_letters.py [out dir]      (needs numpy + Pillow; writes to Steam/LivingLetters by default)
"""
import math
import os
import shutil
import sys

import numpy as np

import steamart as sa

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = next(p for p in (os.path.join(HERE, "../../Unity/AntiBacteria_Unity/Assets"), os.path.join(HERE, "../src/Unity/AntiBacteria_Unity/Assets"),
                       os.path.join(HERE, "src/Unity/AntiBacteria_Unity/Assets")) if os.path.isdir(p))
sa.SPRITES = SRC + "/_Project/Art/Sprites"
sa.FONT = sa.ImageFont.truetype(SRC + "/Fonts/m6x11cyrillic.ttf", 16)
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "../LivingLetters")
RED, BLACK, WHITE = 0, 1, 2
sa.PALETTES["red"] = [(255, 59, 59), (11, 11, 16), (242, 242, 242)]
sa.PALETTES["dimred"] = [(74, 14, 17), (44, 8, 12), (112, 26, 28)]


def grid(c): return np.mgrid[0:c.shape[0], 0:c.shape[1]].astype(float)


def disc(c, x, y, r, v):
    yy, xx = grid(c)
    c[(xx - x) ** 2 + (yy - y) ** 2 <= r * r + 0.3] = v


def eye(c, x, y, r, look):
    """A germ's eye: white ball, black pupil turned toward `look`."""
    d = max(1e-3, math.hypot(look[0] - x, look[1] - y))
    ux, uy = (look[0] - x) / d, (look[1] - y) / d
    disc(c, x, y, r + 1.2, BLACK); disc(c, x, y, r, WHITE)
    if r < 2.6:                                     # 5 x 5 eyes: a 2 x 2 pupil
        px, py = int(x) + (0 if ux >= 0 else -1), int(y) + (0 if uy >= 0 else -1)
        c[py:py + 2, px:px + 2] = BLACK
    else:
        disc(c, x + ux * r * 0.42, y + uy * r * 0.42, r * 0.45, BLACK)


def hero(c, x, y, r, look, ring=True):
    d = max(1e-3, math.hypot(look[0] - x, look[1] - y))
    ux, uy = (look[0] - x) / d, (look[1] - y) / d
    disc(c, x, y, r, WHITE); disc(c, x + ux * r * 0.36, y + uy * r * 0.36, r * 0.35, BLACK)
    if ring:
        n = int(2 * math.pi * r * 1.29 / 3.7)
        for k in range(n):
            a = 2 * math.pi * k / n
            q = max(1, int(round(r / 14)))
            px, py = int(round(x + r * 1.29 * math.cos(a))), int(round(y + r * 1.29 * math.sin(a)))
            c[max(0, py):max(0, py + q), max(0, px):max(0, px + q)] = WHITE


def fire(c, a, b, start, stop, long=5, gap=5, thick=3):
    d = math.hypot(b[0] - a[0], b[1] - a[1]); ux, uy = (b[0] - a[0]) / d, (b[1] - a[1]) / d
    t = start
    while t < d - stop:
        for q in np.arange(0, long, 0.5):
            for w in range(thick):
                o = w - thick // 2
                X, Y = int(round(a[0] + ux * (t + q))), int(round(a[1] + uy * (t + q)))
                if abs(ux) >= abs(uy): sa.put(c, X, Y + o, WHITE)
                else: sa.put(c, X + o, Y, WHITE)
        t += long + gap


def burst(c, x, y, a0, a1, reach, n, seed, big=3):
    rng = np.random.default_rng(seed)
    H, W = c.shape
    for k in range(n):
        a, q = rng.uniform(a0, a1), rng.uniform(3, reach)
        px, py = int(x + q * math.cos(a)), int(y + q * math.sin(a) * 0.85)
        w = int(rng.integers(1, big + 1))
        if 1 < py < H - w - 1 and 1 < px < W - w - 1: c[py:py + w, px:px + w] = WHITE if k % 3 == 0 else BLACK


EYES = ((3, 3.33), (3, 8.0), (10.33, 4), (38.33, 3.67))        # in font pixels: both bowls of B, the A, the R


def germ_word(c, x, y, k, look, bite=None, seed=5, teeth=True):
    """BACTERIA as living germs at font scale k. bite = (dx, dy, r) in font pixels: a piece shot away."""
    rng = np.random.default_rng(seed)
    M = sa.text_mask("BACTERIA", k); H, W = c.shape; yy, xx = grid(c)
    m = np.zeros((H, W), bool); m[y:y + M.shape[0], x:x + M.shape[1]] = M
    if bite:
        bx, by, br = x + bite[0] * k, y + bite[1] * k, bite[2] * k
        m &= ~(np.hypot(xx - bx, yy - by) < br + 0.4 * k * np.sin(np.arctan2(yy - by, xx - bx) * 7))
    c[m] = BLACK
    step = 3 if k <= 3 else 4
    for i in range(8):
        lx = x + i * 7 * k
        for q in range((6 * k) // step):
            px = lx + 1 + q * step + int(rng.integers(0, 2))
            for y0, d in ((y, -1), (y + M.shape[0] - 1, 1)):
                if not (0 <= px < W and m[y0, px]): continue
                n = int(rng.integers(2, k + 2)); lean = 1 if q >= k else -1
                for s in range(1, n + 1): sa.put(c, px + lean * (s // 3), y0 + d * s, BLACK)
    if teeth and k >= 3:
        for tx, n in ((49, 3), (91, 2)):
            for q in range(n):
                X = x + round(tx * k / 3) + q * 4
                for w in range(3): sa.put(c, X + w, y + 2 * k, BLACK)
                sa.put(c, X + 1, y + 2 * k + 1, BLACK); sa.put(c, X + 1, y + 2 * k + 2, BLACK)
    for ex, ey in EYES:                             # the hole behind each eye goes black, so only the eye shows
        todo, H0, W0 = [(int(y + ey * k), int(x + ex * k))], y + M.shape[0], x + M.shape[1]
        while todo:
            i, j = todo.pop()
            if y <= i < H0 and x <= j < W0 and c[i, j] != BLACK:
                c[i, j] = BLACK; todo += [(i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)]
        r = {2: 2.2, 3: 3.3}.get(k, 1.1 * k)
        eye(c, x + ex * k if k > 2 else x + int(ex * k), y + ey * k if k > 2 else y + int(ey * k), r, look)
    return M.shape


def anti(c, x, y, k):
    M = sa.text_mask("ANTI", k)
    c[y:y + M.shape[0], x:x + M.shape[1]][M] = WHITE
    return M.shape


def germ(c, x, y, r, look, seed=0, eyes=1):
    """A round germ of the same family as the letters: black, hairy, white eyes on the hero."""
    rng = np.random.default_rng(seed)
    yy, xx = grid(c); a = np.arctan2(yy - y, xx - x)
    if r > 9: disc(c, x, y, r * 1.04 + 1.6, RED)     # a thin gap keeps overlapping germs apart
    c[np.hypot(xx - x, yy - y) <= r * (1 + 0.035 * np.sin(a * 5 + seed)) + 0.3] = BLACK
    n = max(8, int(2 * math.pi * r / 3.6))
    for k in range(n):
        t = 2 * math.pi * k / n + rng.uniform(-0.06, 0.06); L = rng.uniform(0.12, 0.30) * r + 1.5
        for s in np.arange(0, L, 0.5): sa.put(c, x + (r + s) * math.cos(t + s * 0.02), y + (r + s) * math.sin(t + s * 0.02), BLACK)
    spots = {1: [(0, 0, .42)], 2: [(-.36, -.1, .27), (.36, .1, .3)], 3: [(-.42, .12, .23), (.1, -.38, .27), (.38, .3, .2)]}[eyes]
    for ex, ey, er in spots: eye(c, x + ex * r, y + ey * r, max(1.6, er * r), look)


# ------------------------------------------------------------------ store

def store_header(name="store_capsule_header.png"):
    W, H, s = 920, 430, 5
    c = sa.canvas(*sa.size_for(W, H, s))                            # 184 x 86
    h, bx, by = (113, 21), 9, 44
    germ_word(c, bx, by, 3, h, bite=(54.3, -0.3, 2.2))
    anti(c, 9, 5, 3)
    t = (bx + 160, by)
    fire(c, h, t, 17, 4); hero(c, *h, 12, t); burst(c, t[0] + 3, t[1], -2.3, 0.2, 19, 26, 3)
    return sa.export(c, W, H, s, f"{OUT}/store/{name}", palette="red")


def store_small():
    W, H, s = 462, 174, 3
    c = sa.canvas(*sa.size_for(W, H, s))                            # 154 x 58
    h = (132, 22)
    germ_word(c, 6, 30, 2, h, seed=2)
    anti(c, 6, 4, 2)
    t = (6 + 105, 37)
    fire(c, h, t, 17, 1, long=4, gap=3, thick=2); hero(c, *h, 12.6, t)
    return sa.export(c, W, H, s, f"{OUT}/store/store_capsule_small.png", palette="red")


def store_main():
    W, H, s = 1232, 706, 7
    c = sa.canvas(*sa.size_for(W, H, s))                            # 176 x 101
    h, bx, by = (120, 27), 6, 54
    germ_word(c, bx, by, 3, h, bite=(54.3, -0.3, 2.2))
    anti(c, 6, 9, 3)
    t = (bx + 159, by)
    fire(c, h, t, 21, 4); hero(c, *h, 15.5, t); burst(c, t[0] + 2, t[1], -2.4, 0.0, 22, 28, 3)
    return sa.export(c, W, H, s, f"{OUT}/store/store_capsule_main.png", palette="red")


def tall(W, H, s, ka, kb, path, top, gap, hy, hr, seed):
    """Vertical and library capsules: ANTI as wide as BACTERIA above it, the hero below firing up, germs closing in."""
    c = sa.canvas(*sa.size_for(W, H, s))
    w, hh = c.shape[1], c.shape[0]
    A, B = sa.text_mask("ANTI", ka), sa.text_mask("BACTERIA", kb)
    ax, bx = (w - A.shape[1]) // 2, (w - B.shape[1]) // 2
    by = top + A.shape[0] + gap
    h = (w // 2, hy)
    u = kb / 3
    for x, y, r, e, sd in ((0.09, 0.765, .070, 1, 3), (0.92, 0.735, .064, 1, 4), (0.40, 0.995, .085, 1, 5), (0.63, 1.0, .07, 1, 6), (0.15, 0.95, .155, 2, 1), (0.87, 0.945, .165, 3, 2)):
        germ(c, x * w, y * hh, r * w, h, sd, e)
    germ_word(c, bx, by, kb, h, bite=(25.5, 11.6, 2.3), seed=seed)
    c[top:top + A.shape[0], ax:ax + A.shape[1]][A] = WHITE
    t = (bx + 25.5 * kb, by + 11 * kb)
    fire(c, h, t, hr * 1.45, 3, long=6 * u, gap=5 * u, thick=max(2, int(round(4 * u))))
    hero(c, *h, hr, t); burst(c, t[0], t[1] + 2, 0.25, 2.9, 22 * u, 22, seed, big=max(2, int(4 * u)))
    return sa.export(c, W, H, s, path, palette="red")


def store_vertical(): return tall(748, 896, 4, 6, 3, f"{OUT}/store/store_capsule_vertical.png", 9, 9, 174, 23, 5)
def library_capsule(): return tall(600, 900, 5, 4, 2, f"{OUT}/library/library_capsule.png", 8, 7, 128, 17, 6)


def page_background():
    """Steam lays the page over this: dark red, germs only at the sides, no text."""
    W, H, s = 1438, 810, 5
    c = sa.canvas(*sa.size_for(W, H, s))                            # 288 x 162
    m = (144, 60)
    for i, (x, y, r, e) in enumerate(((12, 34, 24, 2), (30, 92, 14, 1), (6, 140, 30, 3), (44, 150, 9, 1), (276, 22, 18, 1), (262, 78, 26, 3), (284, 130, 20, 2), (246, 148, 11, 1), (52, 14, 7, 1), (236, 26, 6, 1))):
        germ(c, x, y, r, m, i, e)
    return sa.export(c, W, H, s, f"{OUT}/store/store_page_background.png", palette="dimred")


# ------------------------------------------------------------------ library

def library_header():
    os.makedirs(f"{OUT}/library", exist_ok=True)
    shutil.copy(f"{OUT}/store/store_capsule_header.png", f"{OUT}/library/library_header.png")


def library_hero():
    """No text or logo allowed here. Steam lays the logo over the lower left, so that side stays plain red."""
    W, H, s = 3840, 1240, 10
    c = sa.canvas(*sa.size_for(W, H, s))                            # 384 x 124
    h, t = (196, 58), (300, 58)
    for i, (x, y, r, e) in enumerate(((338, 62, 40, 3), (376, 14, 24, 2), (380, 112, 26, 2), (296, 112, 17, 1), (290, 10, 15, 1), (328, 6, 9, 1), (262, 98, 8, 1), (256, 22, 9, 1), (332, 118, 10, 1), (236, 116, 6, 1), (226, 8, 5, 1))):
        germ(c, x, y, r, h, i + 1, e)
    yy, xx = grid(c)
    c[np.hypot(xx - t[0], yy - t[1]) < 9 + 1.6 * np.sin(np.arctan2(yy - t[1], xx - t[0]) * 7)] = RED
    fire(c, h, t, 34, 4, long=8, gap=6, thick=4); hero(c, *h, 23, t)
    burst(c, t[0], t[1], 1.7, 4.6, 26, 30, 4, big=4)
    return sa.export(c, W, H, s, f"{OUT}/library/library_hero.png", palette="red")


def library_logo():
    """Transparent: the two words alone. It lies on the red hero image."""
    W, H, s = 1280, 720, 7
    c = sa.canvas(*sa.size_for(W, H, s), fill=-1)                   # 183 x 103
    look = (120, 24)
    germ_word(c, 9, 56, 3, look)
    anti(c, 9, 12, 3)
    return sa.export(c, W, H, s, f"{OUT}/library/library_logo.png", palette="red", transparent=True)


if __name__ == "__main__":
    for f in (store_header, store_small, store_main, store_vertical, page_background, library_capsule, library_header, library_hero, library_logo): f()
