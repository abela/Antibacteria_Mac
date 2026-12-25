"""Living Letters in Japanese, Korean, Simplified and Traditional Chinese (ANTB-35).

Same scenes as make_letters.py; the two words are the localized title drawn from pixel fonts:
the ANTI part stands in white, the germ part is alive in black with hairs and eyes.
Fonts (SIL OFL, only the title glyphs): Fusion Pixel 12px for JA/SC/TC, Galmuri11 Bold for KO, in Tools/fonts.

Run: python3 Tools/make_letters_loc.py [out dir]  -> <out>/<lang>/<asset>_<lang>.png  (default Steam/LivingLetters/Localized)
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
_arg = sys.argv[1] if len(sys.argv) > 1 else None
sys.argv = sys.argv[:1]
import make_letters as ml
from make_letters import RED, BLACK, WHITE, sa

ROOT = _arg or os.path.join(HERE, "../LivingLetters/Localized")
FONTS = next(p for p in (os.path.join(HERE, "fonts"), os.path.join(HERE, "../fonts")) if os.path.isdir(p))
FUSION, GALMURI = FONTS + "/fusion12_%s_title.ttf", FONTS + "/galmuri11bold_kr_title.ttf"

# top = first row as (text, colour) runs; low = second row, all germ. eyes = (x, y, radius) in font pixels from the word's corner.
L = {
    "japanese": dict(font=FUSION % "jp", top=[("アンチ", WHITE)], low="バクテリア", bold=2,
                     eyes=[(5.4, 6.6, 1.15), (16.6, 4.0, .95), (41.2, 4.2, 1.25), (50.6, 4.6, 1.05)], teye=[]),
    "koreana": dict(font=GALMURI, top=[("안티", WHITE)], low="박테리아", bold=0,
                    eyes=[(3, 3, 1.05), (39, 4.6, 1.3), (15.4, 3, .85)], teye=[]),
    "schinese": dict(font=FUSION % "sc", top=[("抗", WHITE), ("菌", BLACK)], low="大作战", bold=1,
                     eyes=[(5.6, 8.9, 1.15), (21.4, 7.6, 1.0), (27.6, 8.6, .95)], teye=[]),
    "tchinese": dict(font=FUSION % "tc", top=[("抗", WHITE), ("菌", BLACK)], low="大作戰", bold=1,
                     eyes=[(5.6, 8.9, 1.15), (21.4, 7.6, 1.0)], teye=[]),
}
CUR = None


def raw(text):
    F = ImageFont.truetype(CUR["font"], 12)
    im = Image.new("1", (int(F.getlength(text)) + 8, 24), 0); d = ImageDraw.Draw(im); d.fontmode = "1"
    d.text((4, 5), text, font=F, fill=1)
    return np.array(im, bool)


def glyphs(runs, k):
    """[(mask, colour)] in one shared frame, scaled by k; bold adds one canvas pixel to the right and below."""
    whole = raw("".join(t for t, _ in runs)); ys, xs = np.nonzero(whole)
    F = ImageFont.truetype(CUR["font"], 12); out, x = [], 4
    for t, v in runs:
        w = int(round(F.getlength(t))); m = np.zeros_like(whole); m[:, x:x + w] = whole[:, x:x + w]; x += w
        m = np.kron(m[ys.min():ys.max() + 1, xs.min():xs.max() + 1], np.ones((k, k), bool))
        for _ in range(CUR["bold"] if k >= 3 else CUR["bold"] - 1):
            m = np.pad(m, ((0, 1), (0, 1))); m = m | np.roll(m, 1, 0) | np.roll(m, 1, 1)
        tr = CUR.get("track", 0)
        if tr and len(runs) == 1 and len(t) == 5:                 # closer letters: move the glyph cells together by `tr` canvas pixels each
            cell = 12 * k; n = np.zeros_like(m)
            for i in range(5):
                part = m[:, i * cell - (k if i else 0):(i + 1) * cell - k]
                n[:, i * cell - (k if i else 0) - i * tr:][:, :part.shape[1]] |= part
            m = n[:, :np.nonzero(n.any(0))[0].max() + 1]
        out.append((m, v))
    return out


def alive(c, M, x, y, k, look, eyes=(), bite=None, seed=5):
    """Any glyph mask as living germs: black, hairs on its outer edges, eyes on the hero."""
    rng = np.random.default_rng(seed); H, W = c.shape; yy, xx = ml.grid(c)
    m = np.zeros((H, W), bool); m[y:y + M.shape[0], x:x + M.shape[1]] = M
    if bite:
        bx, by, br = x + bite[0] * k, y + bite[1] * k, bite[2] * k
        m &= ~(np.hypot(xx - bx, yy - by) < br + 0.4 * k * np.sin(np.arctan2(yy - by, xx - bx) * 7))
    c[m] = BLACK
    step, long = (3 if k <= 3 else 4), min(k, 4)
    for px in range(x + 1, x + M.shape[1] - 1, step):
        px += int(rng.integers(0, 2)); col = np.nonzero(m[:, px])[0] if px < W else []
        if len(col) == 0: continue
        for y0, d, edge in ((col[0], -1, y + 2.2 * k), (col[-1], 1, y + M.shape[0] - 2.2 * k)):
            if (d < 0 and y0 > edge) or (d > 0 and y0 < edge): continue
            n = int(rng.integers(2, long + 2)); lean = 1 if rng.random() > .5 else -1
            for s in range(1, n + 1): sa.put(c, px + lean * (s // 3), y0 + d * s, BLACK)
    for ex, ey, er in eyes: ml.eye(c, x + ex * k - int(ex // 12) * CUR.get("track", 0), y + ey * k, max(2.2, er * k), look)


def words(c, x0, y0, kt, x1, y1, kl, look, bite=None, seed=5):
    tops = glyphs(CUR["top"], kt)
    for m, v in tops:
        if v == BLACK: alive(c, m, x0, y0, kt, look, seed=seed + 1)
        else: c[y0:y0 + m.shape[0], x0:x0 + m.shape[1]][m] = v
    low = glyphs([(CUR["low"], BLACK)], kl)[0][0]
    alive(c, low, x1, y1, kl, look, CUR["eyes"], bite, seed)
    return tops[0][0].shape, low.shape


def size(kt, kl): return glyphs(CUR["top"], kt)[0][0].shape, glyphs([(CUR["low"], BLACK)], kl)[0][0].shape


def wide(W, H, s, path, kt, kl, r, latin=False, thick=3, left=None):
    CUR["track"] = 0
    """Header, small and main capsules: two rows, the hero beside the first one shooting the end of the germ word."""
    c = sa.canvas(*sa.size_for(W, H, s)); w, h = c.shape[1], c.shape[0]
    (th, tw), (lh, lw) = size(kt, kl)
    foot = 17 if latin else 0
    gap = max(3, (h - th - lh - foot) // 3); y0 = (h - th - lh - foot - gap) // 2; y1 = y0 + th + gap
    x0 = x1 = left if left is not None else max(4, (w - lw) // 3)
    t = (min(w - 6, x1 + lw - 1), y1 + 1)
    me = (int(min(x0 + tw + (t[0] - x0 - tw) * .42 + 2, w - r * 1.4)), int(max(r * 1.4, y0 + th * .5)))
    me = (int(max(me[0], x0 + tw + r * 1.3 + 4)), me[1])
    words(c, x0, y0, kt, x1, y1, kl, me, bite=((lw - 1) / kl, 0, 1.7), seed=5)
    ml.fire(c, me, t, r * 1.42, 3, long=max(3, thick + 2), gap=max(3, thick + 1), thick=thick)
    ml.hero(c, *me, r, t)
    ml.burst(c, t[0] + 1, t[1], -2.2, .35, 6 * kl, 22, 3, big=3)
    if latin:
        M = sa.text_mask("ANTIBACTERIA", 1); yy = y1 + lh + 6
        c[yy:yy + M.shape[0], x1 + 1:x1 + 1 + M.shape[1]][M] = WHITE
    return sa.export(c, W, H, s, path, palette="red")


def tall(W, H, s, path, kt, kl, top, gap, hy, hr, seed, track=0):
    CUR["track"] = track
    c = sa.canvas(*sa.size_for(W, H, s)); w, hh = c.shape[1], c.shape[0]
    (th, tw), (lh, lw) = size(kt, kl); x0, x1 = (w - tw) // 2, (w - lw) // 2; y1 = top + th + gap
    h = (w // 2, hy); u = kl / 3 if kl < 4 else 1
    for x, y, r, e, sd in ((0.09, 0.765, .070, 1, 3), (0.92, 0.735, .064, 1, 4), (0.40, 0.995, .085, 1, 5), (0.63, 1.0, .07, 1, 6), (0.15, 0.95, .155, 2, 1), (0.87, 0.945, .165, 3, 2)):
        ml.germ(c, x * w, y * hh, r * w, h, sd, e)
    words(c, x0, top, kt, x1, y1, kl, h, seed=seed)
    M = sa.text_mask("ANTIBACTERIA", 1); yy = y1 + lh + (7 if s < 5 else 6)
    t = (w * .5 + 1, yy + M.shape[0] + 3)
    lx = (w - M.shape[1]) // 2
    c[yy:yy + M.shape[0], lx:lx + M.shape[1]][M] = WHITE
    ml.fire(c, h, t, hr * 1.45, 2, long=6 * u, gap=5 * u, thick=max(2, int(round(4 * u))))
    ml.hero(c, *h, hr, t)
    return sa.export(c, W, H, s, path, palette="red")


def logo(path):
    W, H, s = 1280, 720, 7; CUR["track"] = 0
    c = sa.canvas(*sa.size_for(W, H, s), fill=-1); w, h = c.shape[1], c.shape[0]
    kl = 4 if glyphs([(CUR["low"], BLACK)], 4)[0][0].shape[1] < w - 14 else 3
    (th, tw), (lh, lw) = size(3, kl); x = (w - max(lw, tw)) // 2; y = (h - th - lh - 7) // 2
    words(c, x, y, 3, x, y + th + 7, kl, (x + tw + 20, y + 10))
    return sa.export(c, W, H, s, path, palette="red", transparent=True)


def main():
    global CUR
    for lang, conf in L.items():
        CUR = conf; d = f"{ROOT}/{lang}"; os.makedirs(d, exist_ok=True)
        zh = lang.endswith("chinese"); p = lambda n: f"{d}/{n}_{lang}.png"
        ko = lang == "koreana"
        for n in ("store_capsule_header", "library_header"):
            if ko: wide(920, 430, 4, p(n), 4, 4, 15, thick=4)
            else: wide(920, 430, 5, p(n), 3, 4 if zh else 3, 12 if not zh else 13)
        wide(462, 174, 2, p("store_capsule_small"), 3, 3 if lang == "japanese" else 4, 14 if lang == "japanese" else 13)
        wide(1232, 706, 6, p("store_capsule_main"), 3, 3 if lang == "japanese" else 4, 14, latin=True)
        if zh:
            tall(748, 896, 4, p("store_capsule_vertical"), 5, 5, 9, 9, 184, 18, 5)
            tall(600, 900, 5, p("library_capsule"), 4, 3, 8, 7, 138, 14, 6)
        elif ko:
            tall(748, 896, 4, p("store_capsule_vertical"), 5, 3, 9, 9, 180, 21, 5)
            tall(600, 900, 4, p("library_capsule"), 5, 3, 10, 9, 172, 20, 6)
        else:
            tall(748, 896, 4, p("store_capsule_vertical"), 4, 3, 9, 9, 178, 21, 5)
            tall(600, 900, 5, p("library_capsule"), 3, 2, 8, 7, 134, 16, 6, track=1)
        logo(p("library_logo"))


if __name__ == "__main__": main()
