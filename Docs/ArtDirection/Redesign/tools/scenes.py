import math, random, sys
from PIL import Image, ImageDraw, ImageFilter
from render import *

HOURGLASS = ["#######", ".#RRR#.", ".#RRR#.", "..#R#..", "...#...", "..#.#..", ".#.R.#.", ".#RRR#.", "#######"]
GERM = ["..#.#.#..", ".#######.", "##.#.#.##", ".#.RRR.#.", "##RRRRR##", ".#.RRR.#.", "##.#.#.##", ".#######.", "..#.#.#.."]
ORB = ["..###.", ".#RR##", "#RR###", "#R####", "##R##.", ".###.."]
HEART = [".##.##.", "#######", "#######", ".#####.", "..###..", "...#..."]
HEART_EMPTY = [".##.##.", "#..#..#", "#.....#", ".#...#.", "..#.#..", "...#..."]
DIAMOND = ["..#..", ".###.", "#####", ".###.", "..#.."]
CURSOR = ["#.......", "##......", "#R#.....", "#RR#....", "#RRR#...", "#RRRR#..", "#RRRRR#.", "#RR####.", "#R#.....", "##......", "#......."]


def shot(sc, x, y, ang, length=7):
    """A gold shot with a hot core and a short ember trail."""
    pw, pg = sc.world.load(), sc.glow.load()
    dx, dy = math.cos(ang), math.sin(ang)
    for i in range(length):
        t = i / length
        px_, py_ = int(round(x - dx * i)), int(round(y - dy * i))
        col = hx('#fff4c8') if i < 2 else hx('#ffb347') if i < 4 else hx('#e2572a', int(255 * (1 - t)))
        if 0 <= px_ < W and 0 <= py_ < H:
            pw[px_, py_] = col; pg[px_, py_] = col
            if i < 3:
                for ox, oy in ((-dy, dx), (dy, -dx)):
                    qx, qy = int(round(px_ + ox)), int(round(py_ + oy))
                    if 0 <= qx < W and 0 <= qy < H:
                        pw[qx, qy] = hx('#ffb347'); pg[qx, qy] = hx('#ffb347', 200)


def ebullet(sc, x, y):
    d, g = ImageDraw.Draw(sc.world), ImageDraw.Draw(sc.glow)
    d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=hx('#ff4f9a')); g.ellipse([x - 2, y - 2, x + 2, y + 2], fill=hx('#ff4f9a'))
    d.rectangle([x, y - 1, x, y], fill=hx('#ffe3f0'))


def burst(sc, x, y, n=16, seed=1):
    rnd = random.Random(seed)
    pw, pg = sc.world.load(), sc.glow.load()
    for _ in range(n):
        a, r = rnd.random() * 6.28, rnd.random() * 9 + 2
        px_, py_ = int(x + math.cos(a) * r), int(y + math.sin(a) * r * 0.8)
        col = rnd.choice([hx('#ffcf5a'), hx('#ff7a3a'), hx('#fff4c8'), hx('#ff4f6d')])
        pw[px_, py_] = col; pg[px_, py_] = col
    ring = recolour(load('fx_pop_1'), 'cell')[0]
    sc.put(ring, x, y, None, shadow=False)


def hpbar(sc, x, y, frac, w=10):
    d = ImageDraw.Draw(sc.world)
    d.rectangle([x - w // 2, y, x + w // 2, y], fill=hx('#2a1215'))
    d.rectangle([x - w // 2, y, x - w // 2 + int(w * frac), y], fill=hx('#d8475a'))


def reticle(sc, x, y, r=9):
    pw = sc.world.load()
    for a in range(0, 360, 4):
        if 300 < a < 340:
            continue
        t = math.radians(a)
        pw[int(round(x + r * math.cos(t))), int(round(y + r * math.sin(t)))] = hx('#f1e4d6')
    pw[x, y] = hx('#f1e4d6')


def gameplay(mood='Lamplight', hud=True):
    sc = Scene(mood)
    sc.environment()
    P = (190, 150)
    # trail of XP capsules drifting to the player
    for i, (x, y) in enumerate([(236, 120), (226, 128), (243, 111), (214, 134), (231, 104)]):
        o, g = recolour(load('vitamin_orb_%d' % (i % 2)), 'cell')
        sc.put(o, x, y, g, shadow=False)
    enemies = [('enemy_spiky', 'green', 300, 92), ('enemy_spiky', 'green', 330, 178), ('enemy_spiky', 'green', 118, 72),
               ('enemy_spiky', 'green', 256, 218), ('enemy_zigzag', 'violet', 362, 128), ('enemy_zigzag', 'violet', 138, 214),
               ('enemy_zigzag', 'violet', 92, 142), ('enemy_gnida', 'teal', 286, 140), ('enemy_gnida', 'teal', 402, 196),
               ('enemy_gnida', 'teal', 214, 58), ('enemy_shooting', 'blue', 352, 44), ('enemy_big', 'rust', 58, 92),
               ('enemy_spiral', 'pink', 344, 238), ('enemy_spiral', 'pink', 438, 132), ('enemy_rednoise', 'violet', 60, 228)]
    for n, f, x, y in sorted(enemies, key=lambda e: e[3]):
        sc.creature(n, f, x, y)
    for x, y, fr in ((300, 80, 0.6), (352, 25, 0.85), (58, 75, 0.4), (286, 130, 0.2)):
        hpbar(sc, x, y, fr)
    # player cell (body shaded, its dotted ring as a gold aura)
    sc.creature('player_cell', 'cell', *P, aura_gold='#e8b04a')
    nuc, _ = recolour(load('player_nucleus'), 'nucleus')
    sc.put(nuc, P[0] + 2, P[1] - 1, None, shadow=False)
    ang = math.atan2(140 - P[1], 286 - P[0])
    for d_ in (16, 34, 52, 70):
        shot(sc, P[0] + math.cos(ang) * d_, P[1] + math.sin(ang) * d_ - 1, ang)
        shot(sc, P[0] + math.cos(ang) * (d_ + 9), P[1] + math.sin(ang) * (d_ + 9) + 3, ang)
    burst(sc, 283, 139)
    # enemy fan of bullets
    a0 = math.atan2(P[1] - 44, P[0] - 352)
    for k in range(-3, 4):
        a = a0 + k * 0.16
        for dist in (26, 52):
            ebullet(sc, int(352 + math.cos(a) * (dist + abs(k) * 3)), int(44 + math.sin(a) * (dist + abs(k) * 3)))
    reticle(sc, 300, 136)
    if hud:
        hud_gameplay(sc, P)
    return sc


def hud_gameplay(sc, P):
    m = sc.m
    # timer, top left
    sc.panel(22, 20, 158, 82, alpha=170)
    sc.pill(32, 30, 66, 72, m['roseb'])
    sc.icon(HOURGLASS, 35, 33, 4, m['gold'], hx('#f6d98a'))
    sc.blk('47', 80, 30, m['gold'], scale=4)
    # kills, top right
    sc.panel(802, 20, 938, 82, alpha=170)
    sc.pill(892, 30, 928, 72, m['rust'])
    sc.icon(GERM, 896, 33, 4, hx('#2a120b'), hx('#2a120b'))
    sc.blk('21', 880, 30, m['rust'], scale=4, anchor='r')
    # next perk
    sc.pill(752, 104, 938, 130, m['roseb'], alpha=200)
    w = sc.text('NEXT PERK:', 762, 110, m['cream'])
    sc.text('14', 768 + w, 110, m['gold'], glow=True)
    sc.icon(ORB, 912, 111, 2, m['cream'], hx('#e23a4a'))
    # active bonuses
    sc.pill(866, 146, 938, 168, m['roseb'], alpha=160)
    sc.text('BONUS', 902, 151, m['rose'], anchor='c')
    for i, (ic, on) in enumerate((('Bonus/bonus_windmill', True), ('Bonus/bonus_speed', False))):
        x0, y0 = 884, 178 + i * 56
        sc.panel(x0, y0, x0 + 46, y0 + 46, border=m['gold'] if on else m['roseb'], alpha=200, cut=3)
        img, gl = recolour(load(ic), 'rust')
        img = img.resize((img.width * 3, img.height * 3), Image.NEAREST)
        if not on:
            img.putalpha(img.getchannel('A').point(lambda a: a * 0.35))
        sc.ui.alpha_composite(img, (x0 + 23 - img.width // 2, y0 + 21 - img.height // 2))
        if on:
            ImageDraw.Draw(sc.ui).rectangle([x0 + 6, y0 + 38, x0 + 30, y0 + 40], fill=m['gold'])
            ImageDraw.Draw(sc.uiglow).rectangle([x0 + 6, y0 + 38, x0 + 30, y0 + 40], fill=m['gold'])
    # lives under the player
    cx, cy = P[0] * 2, P[1] * 2 + 30
    sc.pill(cx - 34, cy, cx + 34, cy + 20, hx('#4a1b20'), alpha=230)
    for i in range(3):
        sc.icon(HEART if i < 2 else HEART_EMPTY, cx - 26 + i * 18, cy + 4, 2, hx('#e2445a') if i < 2 else hx('#7a3a42'), hx('#e2445a'))
    # damage numbers
    for s, x, y, col in (('8', 572, 248, m['cream']), ('8', 590, 236, m['cream']), ('16', 602, 150, m['gold']), ('8', 716, 70, m['cream'])):
        sc.text(s, x, y, col, glow=(col == m['gold']))
    sc.text('ROOM 7/50', 24, 512, m['rose'])
    sc.text('MUTATION 2', 120, 512, m['gold'])


if __name__ == '__main__':
    sc = gameplay()
    sc.finish(lamp_center=(0.40, 0.55)).save('out_gameplay.png')


RAR = {'C': ('Common', '#c9938e', '#5e2f33'), 'R': ('Rare', '#8fa4ff', '#33407a'), 'E': ('Epic', '#e45aa0', '#6a2450'), 'L': ('Legendary', '#f0b84a', '#7a5218')}


def wrap(s, n):
    out, line = [], ''
    for w in s.split():
        if len(line) + len(w) + (1 if line else 0) > n:
            out.append(line); line = w
        else:
            line = (line + ' ' + w).strip()
    return out + [line]


def card(sc, x0, y0, perk, name, desc, rank, sel=False):
    m = sc.m
    info = PERKS[perk]
    rname, rcol, rdark = RAR[info['rar']]
    rc, rd = hx(rcol), hx(rdark)
    w, h = 268, 286
    if sel:
        y0 -= 8
        g = ImageDraw.Draw(sc.uiglow)
        g.rectangle([x0 + 4, y0, x0 + w - 4, y0 + 2], fill=rc); g.rectangle([x0 + 4, y0 + h - 2, x0 + w - 4, y0 + h], fill=rc)
        g.rectangle([x0, y0 + 4, x0 + 2, y0 + h - 4], fill=rc); g.rectangle([x0 + w - 2, y0 + 4, x0 + w, y0 + h - 4], fill=rc)
    sc.panel(x0, y0, x0 + w, y0 + h, fill=hx('#1e1215'), border=rc if sel else rd, cut=6, width=2, alpha=245)
    sc.blk(name, x0 + 20, y0 + 20, rc, scale=2, glow=sel)
    sc.text((rname + ' perk').upper(), x0 + 20, y0 + 54, rc)
    sc.text(rank, x0 + w - 20, y0 + 54, rc, anchor='r')
    d = ImageDraw.Draw(sc.ui)
    d.rectangle([x0 + 20, y0 + 76, x0 + 56, y0 + 77], fill=rc)
    # icon plate
    sc.panel(x0 + 20, y0 + 92, x0 + w - 20, y0 + 176, fill=hx('#140b0e'), border=rd, cut=4, width=1, alpha=255)
    rows = info['icon']; s = 6
    sc.icon(rows, x0 + w // 2 - len(rows[0]) * s // 2, y0 + 134 - len(rows) * s // 2, s, m['cream'], rc)
    d.rectangle([x0 + 20, y0 + 192, x0 + 56, y0 + 193], fill=rc)
    y = y0 + 210
    for i, line in enumerate(wrap(desc.upper(), 26)):
        if i == 0:
            sc.icon(DIAMOND, x0 + 22, y + 3, 2, rc, rc)
        sc.text(line, x0 + 40, y, m['cream'])
        y += 20
    sc.text('MAX RANK %d' % info['max'], x0 + 20, y0 + h - 30, m['rose'])
    if sel:
        sc.icon(CURSOR, x0 + w - 40, y0 + h - 34, 4, hx('#0a0507'), m['cream'])


def perk_choice(mood='Lamplight'):
    sc = gameplay(mood, hud=False)
    m = sc.m
    ov = Image.new('RGBA', (W, H), (8, 3, 5, 175))
    sc.world.alpha_composite(ov)
    sc.glow = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    sc.blk('Choose a Perk', UW // 2, 34, m['gold'], scale=3, anchor='c')
    ImageDraw.Draw(sc.ui).rectangle([UW // 2 - 22, 88, UW // 2 + 22, 89], fill=m['gold'])
    sc.text('LEVEL 4', UW // 2, 98, m['rose'], anchor='c')
    xs = [58, 346, 634]
    card(sc, xs[0], 130, 'RapidFire', 'Rapid Fire', 'Shoot 12% faster', 'RANK 2/3')
    card(sc, xs[1], 130, 'ChainZap', 'Chain Zap', 'Kills zap 1 nearby enemy', 'NEW', sel=True)
    card(sc, xs[2], 130, 'FrostShots', 'Frost Shots', '15% chance to slow enemies you hit', 'NEW')
    # controls
    y = 476
    for key, label, x in (('ENTER', 'PICK', 370), ('R', 'REROLL (2)', 520)):
        kw = len(key) * 7 + 12
        sc.panel(x, y, x + kw, y + 22, fill=hx('#2a1619'), border=m['rose'], cut=3, width=1, alpha=255)
        sc.text(key, x + kw // 2, y + 5, m['cream'], anchor='c')
        sc.text(label, x + kw + 8, y + 5, m['rose'])
    return sc


def room_clear(mood='Lamplight'):
    sc = Scene(mood)
    sc.environment(seed=9, dish=False)
    m = sc.m
    # hero: the player cell, doubled, on a lamp-lit spot
    big = recolour(load('player_cell'), 'cell', aura_gold='#e8b04a')
    img = big[0].resize((big[0].width * 2, big[0].height * 2), Image.NEAREST)
    gl = big[1].resize((big[1].width * 2, big[1].height * 2), Image.NEAREST)
    sc.put(img, W // 2, 118, gl)
    nuc = recolour(load('player_nucleus'), 'nucleus')[0]
    nuc = nuc.resize((nuc.width * 2, nuc.height * 2), Image.NEAREST)
    sc.put(nuc, W // 2 + 4, 116, None, shadow=False)
    # title
    sc.blk('Room Cleared', UW // 2, 40, m['gold'], scale=3, anchor='c')
    ImageDraw.Draw(sc.ui).rectangle([UW // 2 - 22, 94, UW // 2 + 22, 95], fill=m['gold'])
    sc.text('ROOM 7 OF 50', UW // 2, 108, m['cream'], anchor='c')
    sc.text('+1,240 SCORE', UW // 2, 126, m['rose'], anchor='c')
    # left: perks owned
    sc.panel(60, 132, 300, 410, alpha=150)
    sc.pill(130, 122, 230, 144, m['roseb'], alpha=255)
    sc.text('PERKS', 180, 127, m['rose'], anchor='c')
    owned = ['RapidFire', 'Piercing', 'FrostShots', 'GermBuddy', 'Shield', 'ChainZap', 'CriticalHit', None, None]
    for i, p in enumerate(owned):
        x0, y0 = 86 + (i % 3) * 66, 162 + (i // 3) * 66
        if p:
            rc, rd = hx(RAR[PERKS[p]['rar']][1]), hx(RAR[PERKS[p]['rar']][2])
            sc.panel(x0, y0, x0 + 56, y0 + 56, fill=hx('#1e1215'), border=rd if p != 'ChainZap' else rc, cut=3, width=2, alpha=255)
            rows = PERKS[p]['icon']
            sc.icon(rows, x0 + 28 - len(rows[0]) * 2, y0 + 28 - len(rows) * 2, 4, m['cream'], rc)
        else:
            sc.panel(x0, y0, x0 + 56, y0 + 56, fill=hx('#150c0f'), border=hx('#3a2024'), cut=3, width=1, alpha=200)
    sc.panel(86, 366, 274, 396, fill=hx('#150c0f'), border=m['roseb'], cut=3, width=2, alpha=255)
    sc.text('STRAIN: PHAGE', 180, 374, m['rose'], anchor='c')
    # right: room stats
    sc.panel(660, 132, 900, 410, alpha=150)
    sc.pill(730, 122, 830, 144, m['roseb'], alpha=255)
    sc.text('THIS ROOM', 780, 127, m['rose'], anchor='c')
    rows = (('KILLS', '37'), ('ORBS', '112'), ('TIME', '0:58'), ('HITS TAKEN', '1'))
    for i, (k, v) in enumerate(rows):
        y = 176 + i * 52
        sc.text(k, 690, y, m['rose'])
        sc.text(v, 872, y, m['gold'], anchor='r', glow=True)
        ImageDraw.Draw(sc.ui).line([690, y + 26, 872, y + 26], fill=hx('#3a2024'))
    # centre: next step
    sc.text('THE GATE IS OPEN', UW // 2, 310, m['rose'], anchor='c')
    sc.panel(360, 340, 600, 384, fill=m['btn'], border=hx('#d27a6a'), cut=5, width=2, alpha=255)
    sc.text('NEXT ROOM', UW // 2, 348, m['cream'], anchor='c', scale=2)
    # bottom summary
    sc.panel(60, 424, 900, 512, alpha=150)
    sc.pill(420, 414, 540, 436, m['roseb'], alpha=255)
    sc.text('RUN SUMMARY', 480, 419, m['rose'], anchor='c')
    sc.text('NORMAL  -  MUTATION 2', 86, 452, m['cream'])
    sc.text('NEW BEST ROOM', 86, 474, m['gold'], glow=True)
    for i, ic in enumerate(['Bonus/bonus_windmill', 'Bonus/bonus_speed', 'Bonus/bonus_life', None]):
        x0, y0 = 540 + i * 50, 446
        sc.panel(x0, y0, x0 + 42, y0 + 42, fill=hx('#150c0f'), border=m['roseb'] if ic else hx('#3a2024'), cut=3, width=1, alpha=220)
        if ic:
            im, _ = recolour(load(ic), 'rust')
            im = im.resize((im.width * 3, im.height * 3), Image.NEAREST)
            sc.ui.alpha_composite(im, (x0 + 21 - im.width // 2, y0 + 21 - im.height // 2))
    sc.text('KILLS', 872, 444, m['cream'], anchor='r')
    sc.text('163 KILLS', 846, 468, m['gold'], anchor='r', glow=True)
    sc.icon(GERM, 852, 466, 2, m['gold'], m['gold'])
    sc.icon(CURSOR, 584, 372, 4, hx('#0a0507'), m['cream'])
    return sc


def moods():
    """The same moment in three moods (the old palettes become moods: background, lamp, UI accents)."""
    tiles = []
    for name in ('Lamplight', 'Agar', 'Ultraviolet'):
        sc = gameplay(name, hud=False)
        sc.blk(name, 204, 112, sc.m['gold'], scale=2)
        img = sc.finish(lamp_center=(0.40, 0.55)).crop((380, 200, 1340, 740))
        tiles.append(img)
    out = Image.new('RGB', (960 * 3 + 40, 540), (10, 6, 8))
    for i, t_ in enumerate(tiles):
        out.paste(t_, (i * 980, 0))
    return out
