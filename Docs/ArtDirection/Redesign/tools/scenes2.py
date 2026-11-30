import math
from PIL import Image, ImageDraw, ImageOps
from render import *
import scenes
import chars


def place(sc, img, gl, x, y, flip=False):
    if flip:
        img, gl = ImageOps.mirror(img), ImageOps.mirror(gl)
    sc.put(img, x, y, gl)


def gameplay_creatures(mood='Lamplight'):
    sc = Scene(mood)
    sc.environment()
    P = (190, 150)
    for i, (x, y) in enumerate([(236, 120), (226, 128), (243, 111), (214, 134), (231, 104)]):
        o, g = recolour(load('vitamin_orb_%d' % (i % 2)), 'cell')
        sc.put(o, x, y, g, shadow=False)
    cast = [(chars.spiky, 300, 92), (chars.spiky, 330, 178), (chars.spiky, 118, 72), (chars.spiky, 256, 220),
            (chars.zigzag, 362, 128), (chars.zigzag, 138, 214), (chars.zigzag, 92, 142),
            (chars.gnida, 286, 140), (chars.gnida, 410, 206), (chars.gnida, 214, 58),
            (chars.shooter, 352, 44), (chars.big, 58, 92), (chars.spiral, 344, 238), (chars.spiral, 404, 156),
            (chars.rednoise, 60, 228)]
    for k, (fn, x, y) in enumerate(sorted(cast, key=lambda c: c[2])):
        img, gl = fn(k % 2)
        place(sc, img, gl, x, y, flip=x > P[0] and fn is not chars.gnida or (fn is chars.gnida and x > P[0]))
    for x, y, fr in ((300, 77, 0.6), (352, 24, 0.85), (58, 72, 0.4), (286, 129, 0.2)):
        scenes.hpbar(sc, x, y, fr)
    img, gl = chars.hero(0)
    place(sc, img, gl, *P)
    ang = math.atan2(140 - P[1], 286 - P[0])
    for d_ in (20, 38, 56, 74):
        scenes.shot(sc, P[0] + 8 + math.cos(ang) * d_, P[1] - 3 + math.sin(ang) * d_, ang)
        scenes.shot(sc, P[0] + 8 + math.cos(ang) * (d_ + 9), P[1] + math.sin(ang) * (d_ + 9), ang)
    scenes.burst(sc, 283, 139)
    a0 = math.atan2(P[1] - 50, P[0] - 352)
    for k in range(-3, 4):
        a = a0 + k * 0.16
        for dist in (28, 54):
            scenes.ebullet(sc, int(352 + math.cos(a) * (dist + abs(k) * 3)), int(50 + math.sin(a) * (dist + abs(k) * 3)))
    scenes.reticle(sc, 300, 136)
    scenes.hud_gameplay(sc, P)
    return sc


def cast_sheet(mood='Lamplight'):
    sc = Scene(mood)
    sc.environment(seed=21, dish=False)
    m = sc.m
    sc.blk('The Cast', UW // 2, 26, m['gold'], scale=3, anchor='c')
    ImageDraw.Draw(sc.ui).rectangle([UW // 2 - 22, 80, UW // 2 + 22, 81], fill=m['gold'])
    sc.text('EVERY BACTERIUM KEEPS ITS SHAPE AND COLOUR, NOW WITH A FACE, ARMS AND LEGS', UW // 2, 92, m['rose'], anchor='c')
    rows = [chars.CAST[:5], chars.CAST[5:]]
    for r, row in enumerate(rows):
        n = len(row)
        for i, (name, role, fn) in enumerate(row):
            cx = int(W / 2 + (i - (n - 1) / 2) * 86)
            cy = 104 + r * 100
            # lit spot
            img, gl = fn(0)
            img = img.resize((img.width * 2, img.height * 2), Image.NEAREST)
            fy = cy + img.height // 2 - 2
            spot = Image.new('RGBA', (W, H), (0, 0, 0, 0))
            ImageDraw.Draw(spot).ellipse([cx - 28, fy - 4, cx + 28, fy + 5], fill=sc.m['lamp'][:3] + (110,))
            sc.world.alpha_composite(spot)
            gl = gl.resize((gl.width * 2, gl.height * 2), Image.NEAREST)
            sc.put(img, cx, cy, gl)
            # walk frames, small, under it
            f0, g0 = fn(0); f1, g1 = fn(1)
            sc.blk(name, cx * 2, (cy + 34) * 2, m['gold'] if i == 0 and r == 0 else m['cream'], scale=2, anchor='c', glow=(i == 0 and r == 0))
            if role == 'you':
                sc.text('PLAYER', cx * 2, (cy + 34) * 2 + 32, m['gold'], anchor='c')
    return sc


if __name__ == '__main__':
    gameplay_creatures().finish(lamp_center=(0.40, 0.55)).save('out_gameplay_creatures.png')
    cast_sheet().finish(lamp_center=(0.5, 0.62), lamp=1.15).save('out_cast.png')
    for n in ('gameplay_creatures', 'cast'):
        Image.open('out_%s.png' % n).resize((1280, 720)).save('prev_%s.png' % n)
