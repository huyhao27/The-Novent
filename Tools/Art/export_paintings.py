"""Takes the layered paintings of the places out of the unpacked design demo and writes them as PNG files
plus one paintings.json per place, ready for Novent > Art > Rebuild Painted Places.

usage: python export_paintings.py <unpacked demo> <output folder>
The demo folder must hold chu/anh/bang-anh.json, chu/du-lieu/greybox-map.json and the pictures in hinh/anh/canh
and hinh/anh/cua.
Pieces for screens wider than 16:9 go to "widePieces", apart from "pieces": a reader that does not know them must not
draw them. Take them in order; one is shown when width / height > widerThan, inserted into pieces at insertAt.
Pictures already in the output folder that are no longer used are listed, not deleted.
"""
import glob
import json
import os
import sys
from concurrent.futures import ThreadPoolExecutor

import numpy as np
from PIL import Image, ImageFilter

# The camera shows 55 px per u on a 1080p screen; the rest is headroom for larger screens.
TARGET_PX_PER_U = 72
SCREEN_PX_PER_U = 55
DEEP = ('L2', 'L3', 'L4')
LAYERS = {'ngoai': 'Outside', 'san': 'Floor', 'L1': 'Standing', 'sang': 'Glow', 'L0': 'Front', 'L2': 'L2', 'L3': 'L3', 'L4': 'L4'}


def place_name(room):
    return room.replace('-da-sua', '-repaired').replace('-hong', '-broken').replace('CINDER-NGOAI', 'CINDER-OUTSIDE')


def unnumbered(key):
    """room|layer|number|label without the number, which shifts whenever the painter adds or removes a piece."""
    room, layer, _, label = key.split('|', 3)
    return room, layer, label


def is_wall(room, label):
    """Walls and what hangs in the air throw no shadow."""
    if room.startswith(('HUB', 'KH')):
        return label.startswith(('Vách', 'Trụ', 'Ống vòng', 'Holo'))
    return label.startswith('PH-')


def bake(image, profile, px_per_u):
    """Blur, colour and brightness of a background layer, so nothing has to be filtered while playing."""
    sigma = (profile.get('Blur') or 0) * px_per_u / SCREEN_PX_PER_U
    pad = int(np.ceil(sigma * 3))
    canvas = Image.new('RGBA', (image.width + pad * 2, image.height + pad * 2))
    canvas.paste(image, (pad, pad))
    data = np.asarray(canvas, np.float32) / 255
    alpha = data[..., 3:]
    if sigma > 0:
        mixed = Image.fromarray((np.concatenate([data[..., :3] * alpha, alpha], 2) * 255 + 0.5).astype(np.uint8))
        data = np.asarray(mixed.filter(ImageFilter.GaussianBlur(sigma)), np.float32) / 255
        alpha = data[..., 3:]
        data = np.concatenate([data[..., :3] / np.maximum(alpha, 1e-4), alpha], 2)
    rgb = data[..., :3]
    grey = rgb @ np.array([0.213, 0.715, 0.072], np.float32)
    rgb = grey[..., None] + (rgb - grey[..., None]) * (profile.get('Saturation') or 100) / 100
    rgb = np.clip(rgb * (profile.get('BrightnessCap') or 100) / 100, 0, 1)
    return Image.fromarray((np.concatenate([rgb, alpha], 2) * 255 + 0.5).astype(np.uint8)), pad


def convert(job):
    """Returns where the picture's top left corner moved to, its size and its scale."""
    source, px_per_u, profile, path = job
    image = Image.open(source).convert('RGBA')
    scale = min(1, TARGET_PX_PER_U / px_per_u)
    offset = [0.0, 0.0]
    if scale < 1:
        size = max(1, round(image.width * scale)), max(1, round(image.height * scale))
        image = image.convert('RGBa').resize(size, Image.LANCZOS).convert('RGBA')
    if profile:
        image, pad = bake(image, profile, px_per_u * scale)
        offset = [-pad, -pad]
    box = image.getchannel('A').point(lambda v: 255 if v > 2 else 0).getbbox()
    if box is None:
        return None
    # Block compression needs sides that are multiples of four; a clear edge keeps the border from smearing.
    width, height = (-(-(box[2] - box[0] + 2) // 4) * 4, -(-(box[3] - box[1] + 2) // 4) * 4)
    out = Image.new('RGBA', (width, height))
    out.paste(image.crop(box), (1, 1))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    out.save(path, compress_level=6)
    return [offset[0] + box[0] - 1, offset[1] + box[1] - 1], [width, height], scale


def main(demo, out):
    table = json.load(open(f'{demo}/chu/anh/bang-anh.json', encoding='utf-8'))
    maps = json.load(open(f'{demo}/chu/du-lieu/greybox-map.json', encoding='utf-8'))
    profiles = {row['LayerID']: row for row in maps['LayerVisualProfile']}

    rooms = [(key, entry) for key, entry in table['images'].items() if entry.get('type') == 'room']
    # Parts of the round airlock gate move on their own and belong to no layer; the game animates them itself.
    loose = [key for key, entry in rooms if 'lop' not in entry]
    if loose:
        print('left out, no layer:', ', '.join(loose))
    rooms = [(key, entry) for key, entry in rooms if 'lop' in entry]
    missing = sorted({entry['file'] for _, entry in rooms if not os.path.exists(f"{demo}/hinh/anh/{entry['file']}")})
    if missing:
        sys.exit(f'{len(missing)} pictures of the table are missing in {demo}/hinh/anh: ' + ', '.join(missing[:10]))
    jobs = {}
    for _, entry in rooms:
        layer = entry['lop']
        stem = os.path.splitext(os.path.basename(entry['file']))[0]
        folder = 'Shared' if '/mon/' in entry['file'] else place_name(entry['room'])
        name = f"{folder}/{stem}{'-' + layer.lower() if layer in DEEP else ''}.png"
        entry['out'] = name
        jobs[name] = (f"{demo}/hinh/anh/{entry['file']}", entry['pxPerU'], profiles[layer] if layer in DEEP else None, f'{out}/{name}')
    # Threads, not processes: decoded pictures are large and Pillow works outside the interpreter lock.
    with ThreadPoolExecutor(3) as pool:
        done = dict(zip(jobs, pool.map(convert, jobs.values())))

    places = {}
    wide = {}
    keys = {}
    for key, entry in rooms:
        if done[entry['out']] is None:
            continue
        offset, size, scale = done[entry['out']]
        px = entry['pxPerU'] * scale
        place = places.setdefault(place_name(entry['room']), {'center': entry.get('tam') or [0, 0], 'outlines': [], 'replaces': [], 'pieces': []})
        place['center'] = entry.get('tam') or place['center']
        place['replaces'] += entry.get('thay') or []
        frame = entry.get('nhip') or [0, 1, 0]
        label = key.split('|')[-1]
        piece = {
            'name': label, 'file': entry['out'], 'layer': LAYERS[entry['lop']], 'at': entry['at'],
            # u from the spot "at" to the top left corner: right, down.
            'corner': [round(offset[i] / px - entry['anchor'][i] / entry['pxPerU'], 4) for i in (0, 1)],
            'size': [round(side / px, 4) for side in size],
            'item': entry.get('mon', 0), 'foot': entry.get('foot') or [], 'height': entry.get('h', 0), 'isWall': is_wall(entry['room'], label),
            'show': {'own': 'Own', 'shared': 'Shared'}.get(entry.get('show'), 'Always'), 'sharedWith': entry.get('shared', ''),
            'door': entry.get('door', ''), 'frame': frame[0], 'frames': frame[1], 'frameSeconds': frame[2], 'blinkSeconds': entry.get('chop', 0)}
        if 'rongHon' in entry:
            wide.setdefault(place_name(entry['room']), []).append((entry, piece))
        else:
            place['pieces'].append(piece)
            keys[id(piece)] = key
    for i, area in enumerate(table['vung']):
        if f'VG{i + 1}' in places:
            places[f'VG{i + 1}']['outlines'] = [{'corners': [c for p in ring for c in p]} for ring in area['vong']]
    for name, place in places.items():
        # The table lists the top layer first; the game draws from the bottom up.
        place['pieces'].reverse()
        order = [keys[id(piece)] for piece in place['pieces']]
        for entry, piece in wide.get(name, []):
            # As in the demo: right above the piece it names, else floor pieces at the bottom and the rest on top.
            if 'sau' in entry:
                spots = [i for i, key in enumerate(order) if key and unnumbered(key) == unnumbered(entry['sau'])]
                if len(spots) != 1:
                    sys.exit(f"{name}: {piece['name']} goes above {entry['sau']}, found {len(spots)} times")
                spot = spots[0] + 1
            else:
                spot = 0 if entry['lop'] == 'san' else len(order)
            order.insert(spot, None)
            place.setdefault('widePieces', []).append({**piece, 'widerThan': entry['rongHon'], 'insertAt': spot})
        for piece in place['pieces'] + place.get('widePieces', []):
            piece['foot'] = [c for p in piece['foot'] for c in p]
        os.makedirs(f'{out}/{name}', exist_ok=True)
        with open(f'{out}/{name}/paintings.json', 'w', encoding='utf-8', newline='\n') as f:
            json.dump(place, f, ensure_ascii=False, indent=1)
    files = [f'{out}/{name}' for name, value in done.items() if value]
    unused = {os.path.relpath(f, out).replace(os.sep, '/') for f in glob.glob(f'{out}/*/*.png')} - {n for n, v in done.items() if v}
    for name in sorted(unused):
        print('unused', name)
    print(len(files), 'pictures,', round(sum(os.path.getsize(f) for f in files) / 1e6), 'MB,',
          round(sum(value[1][0] * value[1][1] for value in done.values() if value) / 1e6), 'Mpx, largest side',
          max(max(value[1]) for value in done.values() if value))


if __name__ == '__main__':
    main(sys.argv[1], sys.argv[2])
