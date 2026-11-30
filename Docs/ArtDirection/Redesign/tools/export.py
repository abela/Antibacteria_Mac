"""Export the redesign art for Unity: creature walk frames (+ glow masks, pivots), shaded versions of every other
sprite (same names), and a few effect textures. Output: export/Redesign/..."""
import glob, json, os, random
from PIL import Image, ImageDraw
import chars
from render import recolour, load, hx, SRC

OUT = 'export/Redesign'
for d in ('Creatures', 'Sprites', 'Fx'):
    os.makedirs(f'{OUT}/{d}', exist_ok=True)
meta = {'pivots': {}, 'creatures': {}}

# ---------------------------------------------------------------- creatures, keyed by the sprite they replace
CREATURES = {'player_cell': chars.hero, 'enemy_spiky': chars.spiky, 'enemy_zigzag': chars.zigzag, 'enemy_gnida': chars.gnida,
             'enemy_shooting': chars.shooter, 'enemy_big': chars.big, 'enemy_spiral': chars.spiral,
             'enemy_rednoise': chars.rednoise, 'enemy_spawner': chars.spawner,
             'enemy_loctopus': chars.loctopus, 'enemy_bighunter': chars.bighunter, 'enemy_sunux': chars.sunux,
             'enemy_adrenalium': chars.adrenalium, 'enemy_chorux': chars.chorux, 'enemy_defender': chars.defender,
             'enemy_defender_open': chars.defender_open, 'enemy_tentacle': chars.tentacle, 'enemy_zamri': chars.zamri}
for src, fn in CREATURES.items():
    name = fn.__name__
    pivot = None
    for f in (0, 1):
        img, glow, pv = fn(f, crop=False)
        pivot = pivot or pv          # frame 0 sets the pivot, so frame 1 bobs
        img.save(f'{OUT}/Creatures/{name}_{f}.png')
        meta['pivots'][f'Creatures/{name}_{f}'] = pivot
        if glow.getbbox():
            glow.save(f'{OUT}/Creatures/{name}_{f}_glow.png')
            meta['pivots'][f'Creatures/{name}_{f}_glow'] = pivot
    meta['creatures'][src] = name

# ---------------------------------------------------------------- everything else, shaded and outlined
FAMILY = {
    'enemy_adrenalium': 'rust', 'enemy_bighunter': 'blue', 'enemy_chorux': 'violet', 'enemy_defender': 'teal',
    'enemy_defender_open': 'teal', 'enemy_loctopus': 'pink', 'enemy_sunux': 'rust', 'enemy_tentacle': 'green',
    'enemy_zamri': 'teal', 'cat_head': 'green', 'cat_segment': 'green', 'snake_head': 'violet', 'snake_head_shooter': 'violet',
    'snake_segment_r2': 'violet', 'snake_segment_r3': 'violet', 'snake_segment_r4': 'violet', 'lotus_head': 'pink',
    'lotus_petal': 'pink', 'vitamin': 'cell', 'vitamin_orb_0': 'cell', 'vitamin_orb_1': 'cell',
    'fx_pop_0': 'cell', 'fx_pop_1': 'cell', 'fx_pop_2': 'cell',
    'boss_bigboss': 'blue', 'boss_bigrednoise': 'violet', 'boss_frunctus': 'green', 'boss_inferno': 'rust', 'ana_': 'teal',
    'bonus_': 'rust',
}
skip = {'pixel_white', 'arena_floor', 'player_nucleus', 'eye_big', 'eye_small', 'eye_boss', 'eye_frunctus', 'hud_heart', 'hud_heart_empty'}
files = glob.glob(SRC + '*.png') + glob.glob(SRC + 'Bosses/*.png') + glob.glob(SRC + 'Bonus/*.png') + glob.glob(SRC + 'Fx/*.png')
for path in files:
    name = os.path.splitext(os.path.basename(path))[0]
    if name in skip or name in CREATURES:
        continue
    fam = next((v for k, v in FAMILY.items() if name.startswith(k)), None)
    rel = os.path.relpath(path, SRC)[:-4]
    if fam:
        img, glow = recolour(Image.open(path).convert('RGBA'), fam)
        # recolour adds a 1 px border all round: the pivot stays centred
    else:
        continue
    img.save(f'{OUT}/Sprites/{name}.png')
    if glow.getbbox():
        glow.save(f'{OUT}/Sprites/{name}_glow.png')

# ---------------------------------------------------------------- shots, bullets, effects (hand-made)
def shot():
    im = Image.new('RGBA', (10, 5)); g = Image.new('RGBA', (10, 5)); p, q = im.load(), g.load()
    cols = ['#e2572a', '#e2572a', '#ff8a3a', '#ffb347', '#ffb347', '#ffd56a', '#ffe9a0', '#fff4c8', '#fff4c8', '#ffe9a0']
    for x, c in enumerate(cols):
        h = 1 if x < 3 else 3
        for y in range(2 - h // 2, 2 + h // 2 + 1):
            p[x, y] = hx(c); q[x, y] = hx(c)
    return im, g

def bullet():
    im = Image.new('RGBA', (7, 7)); g = Image.new('RGBA', (7, 7)); d, e = ImageDraw.Draw(im), ImageDraw.Draw(g)
    d.ellipse([0, 0, 6, 6], fill=hx('#0a0507')); d.ellipse([1, 1, 5, 5], fill=hx('#ff4f9a')); d.point([(2, 2), (3, 2), (2, 3)], fill=hx('#ffe3f0'))
    e.ellipse([1, 1, 5, 5], fill=hx('#ff4f9a'))
    return im, g

for name, fn in (('player_shot', shot), ('enemy_bullet', bullet)):
    a, b = fn(); a.save(f'{OUT}/Sprites/{name}.png'); b.save(f'{OUT}/Sprites/{name}_glow.png')

# soft shadow, scanlines, specks for the dish floor
sh = Image.new('RGBA', (16, 6)); ImageDraw.Draw(sh).ellipse([0, 0, 15, 5], fill=(0, 0, 0, 120)); ImageDraw.Draw(sh).ellipse([3, 1, 12, 4], fill=(0, 0, 0, 160))
sh.save(f'{OUT}/Fx/shadow.png')
sc = Image.new('RGBA', (1, 4)); sc.putpixel((0, 3), (0, 0, 0, 34)); sc.save(f'{OUT}/Fx/scanline.png')
rnd = random.Random(4); sp = Image.new('RGBA', (128, 128)); p = sp.load()
for _ in range(60):
    p[rnd.randrange(128), rnd.randrange(128)] = hx('#3a2427') if rnd.random() < 0.8 else hx('#5a3a3c')
for _ in range(4):
    x, y, r = rnd.randrange(128), rnd.randrange(128), rnd.randint(4, 10)
    ImageDraw.Draw(sp).ellipse([x - r, y - r, x + r, y + r], outline=hx('#2a191c', 140))
sp.save(f'{OUT}/Fx/specks.png')
meta['glowIntensity'] = 2.6
json.dump(meta, open(f'{OUT}/redesign_meta.json', 'w'), indent=1)
print(len(glob.glob(OUT + '/**/*.png', recursive=True)), 'pngs')
