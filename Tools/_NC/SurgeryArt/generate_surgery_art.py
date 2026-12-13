#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""Build every texture of the freeform surgery field.

Outputs (under Resources/Textures/_NC/Interface/Surgery/):
  surgical_body_layers.png   4x3 atlas of full-body layers, 512x768 each: skin, skeleton, tissue, limb wound edges /
                             organs, x-ray, cavity / tissue, skeleton and cavity cut to the limb openings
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
    'NCZoneMouth': (57.5, 23.0, 12.0, 8.0),
}

# Organ frame centres in canvas units, per structure prototype key in freeform.yml.
PLACEMENT = {
    'Lungs': ('lungs', 'NCZoneChest', (64.0, 47.0)),
    'Heart': ('heart', 'NCZoneChest', (66.0, 49.0)),
    'Liver': ('liver', 'NCZoneAbdomen', (59.5, 70.5)),
    'Stomach': ('stomach', 'NCZoneAbdomen', (72.5, 71.0)),
    'Kidneys': ('kidneys', 'NCZoneAbdomen', (64.0, 74.5)),
    'Appendix': ('appendix', 'NCZoneAbdomen', (55.0, 83.0)),
    'Brain': ('brain', 'NCZoneHead', (63.0, 10.5)),
    'Tongue': ('tongue', 'NCZoneMouth', (63.5, 27.0)),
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


# Limb sites open as a lens along the limb, cut to the limb's own silhouette, instead of a rectangle.
SHAPED = {
    'NCZoneArmRight': ('shoulder', 'elbow', True), 'NCZoneArmLeft': ('shoulder', 'elbow', False),
    'NCZoneHandRight': ('wrist', 'knuckle', True), 'NCZoneHandLeft': ('wrist', 'knuckle', False),
    'NCZoneLegRight': ('hip', 'knee', True), 'NCZoneLegLeft': ('hip', 'knee', False),
    'NCZoneFootRight': ('ankle', 'toe', True), 'NCZoneFootLeft': ('ankle', 'toe', False),
}
RIM_OUTER = (140, 42, 42, 255)
RIM_INNER = (78, 11, 16, 255)
RIM_LINE = (36, 3, 6, 255)


def zone_apertures() -> dict:
    """Aperture rectangles (art pixels) of the shaped zones, read from freeform.yml so both stay in sync."""
    import yaml
    profile = yaml.safe_load((ROOT / 'Resources/Prototypes/_NC/Medical/Surgery/freeform.yml').read_text())[0]
    out = {}
    for zone in SHAPED:
        d = profile['bodyZones'][zone]
        px, py = map(float, d['position'].split(','))
        sx, sy = map(float, d['size'].split(','))
        ox, oy = map(float, d['openingSize'].split(','))
        ax, ay = map(float, d.get('interactionAnchor', '0.5, 0.5').split(','))
        cx, cy = px + ax * sx, py + ay * sy
        out[zone] = ((cx - ox / 2) * B.SCALE, (cy - oy / 2) * B.SCALE, ox * B.SCALE, oy * B.SCALE)
    return out


def opening_masks(skin: np.ndarray):
    """The lens of every limb site and the wound edge around it, both clipped to the body silhouette."""
    from paint import dilate, erode, edge
    body_mask = skin[..., 3] > 0
    inside = erode(body_mask, 2)
    ys, xs = np.mgrid[0:B.H, 0:B.W].astype(np.float32) + 0.5
    lens = np.zeros((B.H, B.W), dtype=bool)
    for zone, (left, top, w, h) in zone_apertures().items():
        a_name, b_name, right = SHAPED[zone]
        j = B.joints(right)
        a, b = getattr(j, a_name), getattr(j, b_name)
        angle = np.arctan2(b[0] - a[0], b[1] - a[1])          # deviation of the limb from vertical
        cx, cy = left + w / 2, top + h / 2
        dx, dy = xs - cx, ys - cy
        along = dy * np.cos(angle) + dx * np.sin(angle)
        across = dx * np.cos(angle) - dy * np.sin(angle)
        ellipse = (along / (h * 0.5)) ** 2 + (across / (w * 0.42)) ** 2 <= 1.0
        box = (xs >= left) & (xs < left + w) & (ys >= top) & (ys < top + h)
        lens |= ellipse & box & inside
    rim_width = int(round(2.5 * B.SCALE * 0.7))
    outer = dilate(lens, rim_width, True) & body_mask
    rim = np.zeros((B.H, B.W, 4), dtype=np.uint8)
    rim[outer] = RIM_OUTER
    rim[dilate(lens, 2, True) & outer] = RIM_INNER
    rim[edge(outer)] = RIM_LINE
    rim[lens] = 0
    return lens, rim


def masked(layer: np.ndarray, lens: np.ndarray, backing=(20, 2, 4, 255)) -> np.ndarray:
    out = np.zeros_like(layer)
    out[lens] = backing
    img = Image.fromarray(out, 'RGBA')
    src = layer.copy()
    src[~lens] = 0
    img.alpha_composite(Image.fromarray(src, 'RGBA'))
    return np.array(img)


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

    lens, rim = opening_masks(skin)
    atlas = np.zeros((B.H * 3, B.W * 4, 4), dtype=np.uint8)
    for (col, row), img in {(0, 0): skin, (1, 0): bones, (2, 0): tissue, (3, 0): rim,
                            (0, 1): overview, (1, 1): xray, (2, 1): cavity,
                            (0, 2): masked(tissue, lens), (1, 2): masked(bones, lens, (0, 0, 0, 0)),
                            (2, 2): masked(cavity, lens)}.items():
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
