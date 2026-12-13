#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""Build every texture of the freeform surgery field.

Outputs (under Resources/Textures/_NC/Interface/Surgery/):
  surgical_body_layers.png   3x2 atlas of full-body layers, 512x768 each (skin, skeleton, tissue / organs, x-ray, cavity)
  The organs, blue body, skeleton, organ map and x-ray come from the original art in Art/ (see legacy.py).
  surgical_body_silhouette.png  512x768 click mask
  surgical_wound_atlas.png   4x3 atlas of 64x64 wound marks
  anatomy.rsi                organ, tool and blood sprites (160x160 frames, animated where alive)

Run from anywhere: python3 Tools/_NC/SurgeryArt/generate_surgery_art.py
It also prints the structure layout (positions and sizes) to paste into Resources/Prototypes/_NC/Medical/Surgery/freeform.yml.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))

import body as B  # noqa: E402
import layers  # noqa: E402
import legacy  # noqa: E402
import organs  # noqa: E402

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Resources' / 'Textures' / '_NC' / 'Interface' / 'Surgery'
COPYRIGHT = 'Night City 2045 surgery art; organs, body, skeleton and x-ray from the original surgery atlases, resampled by Tools/_NC/SurgeryArt'

# Operative apertures in canvas units: (left, top, width, height). They match openingSize/interactionAnchor in
# freeform.yml; the chest and abdomen share an edge so both open sites read as one torso window.
APERTURES = {
    'NCZoneChest': (46.0, 31.0, 36.0, 32.0),
    'NCZoneAbdomen': (49.0, 63.0, 30.0, 24.0),
    'NCZoneHead': (52.0, 1.5, 24.0, 24.0),
    'NCZoneMouth': (56.5, 20.5, 14.0, 12.0),
}

# Organ frame centres in canvas units, per structure prototype key in freeform.yml.
PLACEMENT = {
    'Lungs': ('lungs', 'NCZoneChest', (64.0, 47.0)),
    'Heart': ('heart', 'NCZoneChest', (66.0, 49.0)),
    'Liver': ('liver', 'NCZoneAbdomen', (59.5, 70.5)),
    'Stomach': ('stomach', 'NCZoneAbdomen', (72.5, 71.0)),
    'Kidneys': ('kidneys', 'NCZoneAbdomen', (64.0, 76.0)),
    'Appendix': ('appendix', 'NCZoneAbdomen', (55.0, 83.0)),
    'Brain': ('brain', 'NCZoneHead', (63.0, 10.5)),
    'Tongue': ('tongue', 'NCZoneMouth', (63.5, 26.5)),
}


def bbox_half(frame: np.ndarray) -> tuple[float, float]:
    """Half extents (canvas units) of the opaque pixels measured from the frame centre."""
    ys, xs = np.nonzero(frame[..., 3] > 0)
    c = organs.C
    hx = max(abs(xs.min() - c), abs(xs.max() + 1 - c)) / B.SCALE
    hy = max(abs(ys.min() - c), abs(ys.max() + 1 - c)) / B.SCALE
    return hx, hy


def layout(states) -> list[str]:
    lines = []
    for key, (state, zone, centre) in PLACEMENT.items():
        left, top, w, h = APERTURES[zone]
        hx, hy = bbox_half(states[state][0][0])
        pos = ((centre[0] - left) / w, (centre[1] - top) / h)
        size = (2 * hx / w, 2 * hy / h)
        lines.append(f'{key}: position "{pos[0]:.3f}, {pos[1]:.3f}", size "{size[0]:.3f}, {size[1]:.3f}"')
    return lines


def organs_overview(cavity: np.ndarray, states) -> np.ndarray:
    out = cavity.copy()
    order = ['kidneys', 'appendix', 'liver', 'stomach', 'heart', 'lungs', 'brain', 'tongue']
    by_state = {v[0]: v for v in PLACEMENT.values()}
    for state in order:
        _, _, centre = by_state[state]
        frame = states[state][0][0]
        x0 = int(round(centre[0] * B.SCALE - organs.C))
        y0 = int(round(centre[1] * B.SCALE - organs.C))
        img = Image.fromarray(out, 'RGBA')
        img.alpha_composite(Image.fromarray(frame, 'RGBA'), (x0, y0))
        out = np.array(img)
    return out


def write_rsi(states) -> None:
    rsi = OUT / 'anatomy.rsi'
    rsi.mkdir(parents=True, exist_ok=True)
    for old in rsi.glob('*.png'):
        old.unlink()
    meta_states = []
    for name, (frames, delays) in states.items():
        sheet = Image.new('RGBA', (organs.F * len(frames), organs.F))
        for i, fr in enumerate(frames):
            sheet.paste(Image.fromarray(fr, 'RGBA'), (i * organs.F, 0))
        sheet.save(rsi / f'{name}.png')
        entry = {'name': name}
        if delays:
            entry['delays'] = [delays]
        meta_states.append(entry)
    meta = {
        'version': 1,
        'license': 'CC-BY-SA-3.0',
        'copyright': COPYRIGHT,
        'size': {'x': organs.F, 'y': organs.F},
        'states': meta_states,
    }
    (rsi / 'meta.json').write_text(json.dumps(meta, indent=4) + '\n')


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    # The blue body, skeleton, organ map and x-ray are the original art; tissue and cavity are painted here on the
    # body geometry fitted to that silhouette.
    body = B.build()
    skin = legacy.body_cell(0, 0)
    bones = legacy.body_cell(1, 0)
    overview = legacy.body_cell(0, 1)
    xray = legacy.body_cell(1, 1)
    tissue = layers.tissue(body)
    cavity = layers.cavity(body)
    states = {k: v for k, v in organs.states().items()
              if k in ('clamp', 'drip') or k.startswith('retractor') or k.startswith('tendon')}
    states.update(legacy.states())

    atlas = np.zeros((B.H * 2, B.W * 3, 4), dtype=np.uint8)
    for (col, row), img in {(0, 0): skin, (1, 0): bones, (2, 0): tissue,
                            (0, 1): overview, (1, 1): xray, (2, 1): cavity}.items():
        atlas[row * B.H:(row + 1) * B.H, col * B.W:(col + 1) * B.W] = img
    Image.fromarray(atlas, 'RGBA').save(OUT / 'surgical_body_layers.png')

    silhouette = np.zeros((B.H, B.W, 4), dtype=np.uint8)
    silhouette[skin[..., 3] > 0] = (255, 255, 255, 255)
    Image.fromarray(silhouette, 'RGBA').save(OUT / 'surgical_body_silhouette.png')
    Image.fromarray(legacy.wound_atlas(), 'RGBA').save(OUT / 'surgical_wound_atlas.png')
    write_rsi(states)
    print('\n'.join(layout(states)))


if __name__ == '__main__':
    main()
