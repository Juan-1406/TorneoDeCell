"""Prepare the supplied Diddy drawings; no generated or repainted artwork.

Usage: python Tools/preparar_diddy_fase1.py <directory containing PNG/WebP sheets>
Requires Pillow, NumPy and SciPy. Existing PNG originals take precedence over WebP.
"""
import hashlib
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

SHEETS = [
    ('Idle', 'Animaci', 3, 2, 6, 6, True),
    ('Flotador', '89d29328', 4, 2, 8, 12, True),
    ('Balde', '35101d29', 4, 2, 8, 12, True),
    ('InvocarOla', 'e5d8c21c', 4, 2, 8, 10, True),
    ('Fotografia', '51fc3894', 4, 2, 8, 10, True),
    ('Risa', 'e91709ba', 3, 2, 6, 8, True),
    ('Danio', 'caccc8fd', 2, 2, 4, 12, True),
    ('Enfado', '97269b9f', 4, 2, 8, 10, True),
    ('FlotadorFX', '1ffd6354', 4, 2, 8, 12, False),
    ('AguaFX', '0273cd36', 3, 2, 6, 12, False),
    ('SalpicaduraFX', '472ea02e', 3, 2, 6, 12, False),
    ('SalpicaduraSuaveFX', 'fce3e701', 3, 2, 6, 12, False),
    ('OlaFX', 'd3a472dd', 4, 2, 8, 12, False),
    ('FlashFX', '55d52d81', 2, 2, 4, 12, False),
    ('ReticulaFX', 'Ret', 3, 2, 6, 10, False),
]


def prepare(source, target):
    target.mkdir(parents=True, exist_ok=True)
    manifest = []
    for name, prefix, cols, rows, count, fps, actor in SHEETS:
        candidates = sorted(source.glob(prefix + '*'))
        path = next((p for p in candidates if p.suffix.lower() == '.png'), None)
        path = path or next(p for p in candidates if p.suffix.lower() == '.webp')
        original = Image.open(path).convert('RGBA')
        frames, anchors, heights = [], [], []
        for i in range(count):
            x, y = i % cols, i // cols
            rect = (round(x * original.width / cols), round(y * original.height / rows),
                    round((x+1) * original.width / cols), round((y+1) * original.height / rows))
            pixels = np.array(original.crop(rect))
            # Transparent export noise is not part of the drawing. Keep soft visible edges.
            pixels[pixels[:, :, 3] < 12] = 0
            labels, _ = ndimage.label(pixels[:, :, 3] > 0)
            sizes = np.bincount(labels.ravel())
            if actor:
                keep = sizes >= 6
                keep[0] = False
                # These frames contain a detached projectile/flash, supplied separately as FX.
                pixels[~keep[labels]] = 0
                if (name == 'Flotador' and i in (5,6)) or (name == 'Fotografia' and i == 5):
                    # Semi-transparent motion trails can connect a released prop to the hand.
                    # Classify those edge pixels by their nearest opaque component.
                    core, _ = ndimage.label(pixels[:, :, 3] > 128)
                    core_sizes = np.bincount(core.ravel())
                    main = 1 + core_sizes[1:].argmax()
                    nearest = ndimage.distance_transform_edt(core == 0, return_distances=False, return_indices=True)
                    pixels[core[tuple(nearest)] != main] = 0
                    if name == 'Flotador':
                        rgb = pixels[:, :, :3].astype(float)
                        pink_trail = (rgb[:, :, 0] > rgb[:, :, 1]*1.2) & (rgb[:, :, 2] > rgb[:, :, 1]*1.2)
                        pixels[pink_trail] = 0
            im = Image.fromarray(pixels)
            bbox = im.getbbox()
            if bbox is None:
                raise ValueError(f'Empty frame: {name}/{i}')
            left, top, right, bottom = bbox
            heights.append(bottom-top)
            if actor:
                # Anchor on the shoes, not the hands/props; preserve crouching and arm poses.
                shoe = pixels[max(top, bottom-18):bottom, :, 3] > 100
                xx = np.where(shoe)[1]
                anchor_x = (int(xx.min()) + int(xx.max()) + 1)/2 if len(xx) else (left+right)/2
            else:
                anchor_x = (left+right)/2
            anchors.append((anchor_x-left, bottom-top))
            frames.append(im.crop(bbox))
        # One scale per sheet: no frame-by-frame height normalization that cancels crouches.
        factor = 400/max(heights[0], heights[-1]) if actor else 1.0
        if not actor:
            factor = min(1.0, 480/max(max(f.width, f.height) for f in frames))
        sheet = Image.new('RGBA', (640*cols, 512*rows))
        for i, (frame, (ax, ay)) in enumerate(zip(frames, anchors)):
            size = (round(frame.width*factor), round(frame.height*factor))
            frame = frame.resize(size, Image.Resampling.LANCZOS) if size != frame.size else frame
            px = 320-round(ax*factor)
            py = 496-round(ay*factor) if actor or name == 'OlaFX' else 256-round(frame.height/2)
            if px < 0 or py < 0 or px+frame.width > 640 or py+frame.height > 512:
                raise ValueError(f'Clipping: {name}/{i}')
            sheet.paste(frame, ((i%cols)*640+px, (i//cols)*512+py))
        sheet.save(target/(name+'.png'))
        cuts = []
        for i in range(count):
            cell = sheet.crop(((i%cols)*640,(i//cols)*512,(i%cols+1)*640,(i//cols+1)*512))
            l,t,r,b = cell.getbbox()
            cuts.append(dict(x=(i%cols)*640+l, y=(rows-1-i//cols)*512+512-b,
                             width=r-l, height=b-t, pivotX=.5,
                             pivotY=(b-496)/(b-t) if name == 'OlaFX' else .5))
        manifest.append(dict(name=name, source=path.name, sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                             columns=cols, rows=rows, count=count, fps=fps, actor=actor,
                             cellWidth=640, cellHeight=512, pivotX=.5,
                             pivotY=16/512 if actor or name == 'OlaFX' else .5, cuts=cuts))
    (target/'Recursos.json').write_text(json.dumps(dict(sheets=manifest), ensure_ascii=False, indent=2), encoding='utf-8')


if __name__ == '__main__':
    prepare(Path(sys.argv[1]), Path(__file__).resolve().parents[1]/'Assets/_Project/Jefes/Diddy/Sprites/Fase1')
