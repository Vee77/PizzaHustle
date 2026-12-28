"""Brings approved food pictures from the shared folder into the game. Never touches the originals."""
import os
from PIL import Image, ImageFilter

SRC = r'C:\VicBuiltThis-Collab\PizzaHustle\ApprovedAssets'
DST = os.path.join(os.path.dirname(__file__), '..', 'Unity', 'Assets', 'PizzaHustle', 'Resources', 'Textures', 'Food')
SURFACES = ['cheese', 'crust', 'burnt', 'dough', 'sauce']
# where each piece's shape sits in its texture (left, top, right, bottom, as shares of the square)
PIECES = {'pepperoni': (0, 0, 1, 1), 'sausage': (.05, .05, .95, .95), 'mushroom': (.03, .14, .97, .86)}

os.makedirs(DST, exist_ok=True)
for name in SURFACES:
    path = os.path.join(SRC, name + '.png')
    if os.path.exists(path):
        Image.open(path).convert('RGB').resize((1024, 1024), Image.LANCZOS).save(os.path.join(DST, name + '.png'))
        print('surface', name)
for name, (l, t, r, b) in PIECES.items():
    path = os.path.join(SRC, name + '.png')
    if not os.path.exists(path):
        continue
    im = Image.open(path).convert('RGBA')
    box = im.getchannel('A').point(lambda a: 255 if a > 40 else 0).getbbox()
    if not box or box == (0, 0) + im.size:
        print('SKIPPED', name, '- it needs a transparent background')
        continue
    n = 256
    cut = im.crop(box).resize((int((r - l) * n), int((b - t) * n)), Image.LANCZOS)
    out = Image.new('RGBA', (n, n))
    out.paste(cut, (int(l * n), int(t * n)))
    # bleed colour outward so the model's edge never samples black
    fill = out
    for _ in range(12):
        fill = Image.alpha_composite(fill.filter(ImageFilter.MaxFilter(5)), fill)
    fill.convert('RGB').save(os.path.join(DST, name + '.png'))
    print('piece', name)

# straight skins for the curved pepper and onion shapes, and the kitchen's own surfaces
for name in ['greenpepper_strip', 'onion_strip']:
    path = os.path.join(SRC, name + '.png')
    if os.path.exists(path):
        Image.open(path).convert('RGB').resize((256, 1024), Image.LANCZOS).save(os.path.join(DST, name + '.png'))
        print('strip', name)
WALLS = os.path.join(DST, '..', 'Surfaces')
os.makedirs(WALLS, exist_ok=True)
for name in ['brick', 'tile_red', 'boxlid']:
    path = os.path.join(SRC, name + '.png')
    if os.path.exists(path):
        Image.open(path).convert('RGB').resize((1024, 1024), Image.LANCZOS).save(os.path.join(WALLS, name + '.png'))
        print('surface', name)

# opaque maps for the other toppings, copied as delivered
for name in ['ham', 'pineapple', 'bacon', 'olive', 'chicken', 'basil']:
    path = os.path.join(SRC, 'ToppingMaps', name + '.png')
    if os.path.exists(path):
        Image.open(path).convert('RGB').save(os.path.join(DST, name + '.png'))
        print('map', name)
