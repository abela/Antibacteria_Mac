"""Living Letters: broadcast side panels, event images and icons (ANTB-35).

Run: python3 Tools/make_letters_extra.py [out dir]   (default Steam/LivingLetters)
"""
import math
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(HERE, "../LivingLetters")
sys.argv = sys.argv[:1]
import make_letters as ml
from make_letters import RED, BLACK, WHITE, sa


def half_word(c, text, x, y, k, look, eyes, seed):
    """A piece of BACTERIA as living germs."""
    rng = np.random.default_rng(seed); M = sa.text_mask(text, k); H, W = c.shape
    c[y:y + M.shape[0], x:x + M.shape[1]][M] = BLACK
    for px in range(x + 1, x + M.shape[1] - 1, 3):
        for y0, d in ((0, -1), (M.shape[0] - 1, 1)):
            if not M[y0, px - x]: continue
            for s in range(1, int(rng.integers(2, k + 2)) + 1): sa.put(c, px + (s // 3), y + y0 + d * s, BLACK)
    for ex, ey in eyes:
        todo = [(int(y + ey * k), int(x + ex * k))]
        while todo:
            i, j = todo.pop()
            if y <= i < y + M.shape[0] and x <= j < x + M.shape[1] and c[i, j] != BLACK:
                c[i, j] = BLACK; todo += [(i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)]
        ml.eye(c, x + ex * k, y + ey * k, 3.3, look)


def broadcast():
    W, H, s = 199, 433, 2                                                   # 100 x 217
    c = sa.canvas(*sa.size_for(W, H, s)); h = (50, 150)
    M = sa.text_mask("ANTI", 3); x = (100 - M.shape[1]) // 2
    c[10:10 + M.shape[0], x:x + M.shape[1]][M] = WHITE
    w = sa.text_mask("BACT", 3).shape[1]; x = (100 - w) // 2
    half_word(c, "BACT", x, 51, 3, h, [(3, 3.33), (3, 8.0), (10.33, 4)], 2)
    half_word(c, "ERIA", x, 92, 3, h, [(10.33, 3.67)], 3)
    ml.fire(c, h, (50, 128), 20, 0, long=4, gap=3, thick=3); ml.hero(c, *h, 14, (50, 100))
    for gx, gy, r, e, sd in ((14, 205, 17, 2, 1), (88, 202, 19, 3, 2), (50, 214, 9, 1, 5)): ml.germ(c, gx, gy, r, h, sd, e)
    sa.export(c, W, H, s, f"{OUT}/broadcast/store_broadcast_left.png", palette="red")
    c = sa.canvas(*sa.size_for(W, H, s)); m = (-60, 108)                     # the right side: a pile of germs, all watching the stream
    for i, (gx, gy, r, e) in enumerate(((78, 30, 22, 2), (30, 16, 9, 1), (36, 66, 14, 1), (84, 84, 11, 1), (62, 124, 27, 3), (18, 104, 8, 1), (20, 168, 13, 2), (86, 172, 14, 1), (48, 204, 20, 2), (92, 210, 10, 1), (8, 206, 9, 1))): ml.germ(c, gx, gy, r, m, i + 1, e)
    sa.export(c, W, H, s, f"{OUT}/broadcast/store_broadcast_right.png", palette="red")


def events():
    W, H, s = 800, 450, 4                                                   # 200 x 113
    c = sa.canvas(*sa.size_for(W, H, s)); h, bx, by = (128, 32), 14, 62
    ml.germ_word(c, bx, by, 3, h, bite=(54.3, -0.3, 2.2)); ml.anti(c, bx, 16, 3)
    t = (bx + 159, by); ml.fire(c, h, t, 23, 4); ml.hero(c, *h, 17, t); ml.burst(c, t[0] + 2, t[1], -2.4, .1, 24, 28, 3)
    sa.export(c, W, H, s, f"{OUT}/events/event_cover.png", palette="red")
    W, H, s = 1920, 622, 5                                                  # 384 x 125
    c = sa.canvas(*sa.size_for(W, H, s)); h, t = (222, 60), (314, 60)
    for i, (x, y, r, e) in enumerate(((346, 64, 38, 3), (378, 16, 22, 2), (380, 114, 24, 2), (306, 112, 16, 1), (302, 12, 14, 1), (334, 7, 8, 1), (272, 104, 8, 1), (268, 18, 8, 1), (338, 119, 9, 1))): ml.germ(c, x, y, r, h, i + 1, e)
    yy, xx = ml.grid(c); c[np.hypot(xx - t[0], yy - t[1]) < 9 + 1.6 * np.sin(np.arctan2(yy - t[1], xx - t[0]) * 7)] = RED
    ml.fire(c, h, t, 32, 4, long=8, gap=6, thick=4); ml.hero(c, *h, 21, t); ml.burst(c, t[0], t[1], 1.7, 4.6, 24, 28, 4, big=4)
    ml.anti(c, 20, 23, 3); ml.germ_word(c, 20, 67, 3, h)
    sa.export(c, W, H, s, f"{OUT}/events/event_header.png", palette="red")


def icon(size, n):
    """The hero on red, drawn on an n x n grid. Small icons drop the ring and the germs."""
    c = sa.canvas(n, n); m = n / 2 - (0.5 if n % 2 == 0 else 0); r = n * (.40 if n <= 32 else .30)
    if n > 32:
        for i, (x, y, q, e) in enumerate(((.04, .97, .24, 1), (.97, .95, .26, 1), (.96, .05, .15, 1))): ml.germ(c, x * n, y * n, q * n, (m, m), i + 2, e)
        for k in range(26):
            a = 2 * math.pi * k / 26; sa.put(c, m + r * 1.3 * math.cos(a), m + r * 1.3 * math.sin(a), WHITE)
    ml.disc(c, m, m, r, WHITE); ml.disc(c, m + r * .30, m - r * .30, r * .40, BLACK)
    return sa.export(c, size, size, math.ceil(size / n), None, palette="red")


def icons():
    d = f"{OUT}/icons"; os.makedirs(d, exist_ok=True)
    icon(184, 46).save(f"{d}/community_icon_184.jpg", quality=95, subsampling=0)
    icon(256, 64).save(f"{d}/shortcut_icon_256.png"); icon(32, 32).save(f"{d}/client_icon_32.png")
    small = [icon(16, 16), icon(32, 32), icon(48, 48), icon(64, 64), icon(128, 64), icon(256, 64)]
    small[1].save(f"{d}/client_icon.ico", sizes=[(16, 16), (32, 32)], append_images=[small[0]])
    small[5].save(f"{d}/shortcut_icon.ico", sizes=[(x.width, x.width) for x in small], append_images=small[:5])


if __name__ == "__main__": broadcast(); events(); icons()
