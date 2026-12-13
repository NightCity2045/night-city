#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""Build every texture of the freeform surgery field.

Outputs (under Resources/Textures/_NC/Interface/Surgery/):
  surgical_body_layers.png   3x2 atlas of full-body layers, 512x768 each (skin, skeleton, tissue / organs, x-ray, cavity)
  surgical_openings.png      one row of 192 px tiles per operative site: wound edge, tissue, skeleton, cavity, spread casing
  surgical_zones.png         one 256 px tile per zone: the skin it owns, for the selection highlight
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
import head  # noqa: E402

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'Resources' / 'Textures' / '_NC' / 'Interface' / 'Surgery'
COPYRIGHT = 'Night City 2045 surgery art; organs, body, skeleton and x-ray from the original surgery atlases, resampled by Tools/_NC/SurgeryArt'

# Operative apertures in canvas units: (left, top, width, height). They match openingSize/interactionAnchor in
# freeform.yml; the chest and abdomen share an edge so both open sites read as one torso window.
APERTURES = {
    'NCZoneChest': (46.0, 31.0, 36.0, 32.0),
    'NCZoneAbdomen': (49.0, 63.0, 30.0, 24.0),
    'NCZoneHead': (52.0, 1.5, 24.0, 24.0),
    'NCZoneMouth': (57.5, 18.0, 12.0, 6.0),
}

# Organ frame centres in canvas units, per structure prototype key in freeform.yml.
PLACEMENT = {
    'Lungs': ('lungs', 'NCZoneChest', (64.0, 47.0)),
    'Heart': ('heart', 'NCZoneChest', (66.0, 49.0)),
    'Liver': ('liver', 'NCZoneAbdomen', (59.5, 70.5)),
    'Stomach': ('stomach', 'NCZoneAbdomen', (72.5, 71.0)),
    'Kidneys': ('kidneys', 'NCZoneAbdomen', (64.0, 74.5)),
    'Appendix': ('appendix', 'NCZoneAbdomen', (55.0, 83.0)),
    'Tongue': ('tongue', 'NCZoneMouth', (63.5, 21.0)),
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


def head_lines(states, lay) -> list[str]:
    """Brain in the craniotomy, eyes in the orbits and ears at the temples, relative to the head opening."""
    left, top, w, h = APERTURES['NCZoneHead']
    lines = []
    bx, by = lay['brain']
    hx, hy = bbox_half(states['brain'][0][0])
    lines.append(f'Brain: position "{(bx - left) / w:.3f}, {(by - top) / h:.3f}", size "{2 * hx / w:.3f}, {2 * hy / h:.3f}"')
    # Split pairs: each sprite sits against the outer edge of its half frame, centred 1 px + half its width in.
    for key, centres, height in (('Eyes', lay['eyes'], 12), ('Ears', None, 16)):
        frame = states[key.lower()][0][0]
        alpha = frame[..., 3] > 0
        ys, xs = np.nonzero(alpha[:, :organs.F // 2])
        sprite_w = xs.max() - xs.min() + 1
        inset = (xs.min() + sprite_w / 2) / B.SCALE
        if centres is None:
            cx = (lay['eyes'][0][0] + lay['eyes'][1][0]) / 2
            spread = lay['skull_half_width'] + 1.2
            cy = lay['eyes'][0][1] + 2.2
        else:
            cx = (centres[0][0] + centres[1][0]) / 2
            spread = (centres[1][0] - centres[0][0]) / 2
            cy = (centres[0][1] + centres[1][1]) / 2
        box = 2 * (spread + inset)
        lines.append(f'{key}: position "{(cx - left) / w:.3f}, {(cy - top) / h:.3f}", '
                     f'size "{box / w + 0.26:.3f}, {max(0.12, height / B.SCALE / h):.3f}"')
    return lines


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


# Every operative site opens in its own shape instead of a rectangle: a lens along each limb, an oval on the head,
# the eyes, the mouth and the groin, and one rounded torso shape that the chest and abdomen sites share, so the two
# open halves join into one window. Each site gets a row of tiles in surgical_openings.png, registered to its site
# rectangle (the aperture grown by the wound edge): wound edge, tissue, skeleton, cavity and spread bone casing.
LIMB_AXES = {
    'NCZoneArmRight': ('shoulder', 'elbow', True), 'NCZoneArmLeft': ('shoulder', 'elbow', False),
    'NCZoneHandRight': ('wrist', 'knuckle', True), 'NCZoneHandLeft': ('wrist', 'knuckle', False),
    'NCZoneLegRight': ('hip', 'knee', True), 'NCZoneLegLeft': ('hip', 'knee', False),
    'NCZoneFootRight': ('ankle', 'toe', True), 'NCZoneFootLeft': ('ankle', 'toe', False),
}
OPENING_ORDER = ['NCZoneHead', 'NCZoneEyes', 'NCZoneMouth', 'NCZoneChest', 'NCZoneAbdomen', 'NCZoneGroin',
                 'NCZoneArmRight', 'NCZoneArmLeft', 'NCZoneHandRight', 'NCZoneHandLeft', 'NCZoneLegRight',
                 'NCZoneLegLeft', 'NCZoneFootRight', 'NCZoneFootLeft']
CASINGS = {'NCZoneHead', 'NCZoneChest', 'NCZoneGroin'}
TILE = 192
RIM_UNITS = 2.5
CASING_GAP = 0.13
CASING_TINT = np.array([156, 132, 120]) / 255.0
RIM_OUTER = (140, 42, 42, 255)
RIM_INNER = (78, 11, 16, 255)
RIM_LINE = (36, 3, 6, 255)
BACKING = (20, 2, 4, 255)


def zone_rects() -> dict:
    """Aperture rectangles (art pixels: left, top, width, height) from freeform.yml, so both stay in sync."""
    import yaml
    profile = yaml.safe_load((ROOT / 'Resources/Prototypes/_NC/Medical/Surgery/freeform.yml').read_text())[0]
    out = {}
    for zone in OPENING_ORDER:
        d = profile['bodyZones'][zone]
        px, py = map(float, d['position'].split(','))
        sx, sy = map(float, d['size'].split(','))
        ox, oy = map(float, d['openingSize'].split(','))
        ax, ay = map(float, d.get('interactionAnchor', '0.5, 0.5').split(','))
        cx, cy = px + ax * sx, py + ay * sy
        out[zone] = ((cx - ox / 2) * B.SCALE, (cy - oy / 2) * B.SCALE, ox * B.SCALE, oy * B.SCALE)
    return out


def zone_masks(skin: np.ndarray, rects: dict) -> dict:
    from paint import dilate, erode
    body_mask = skin[..., 3] > 0
    # Close the gap between the legs and armpits so an opening never shows a sliver of background.
    closed = erode(dilate(body_mask, 8, True), 8)
    inside = erode(closed, 2)
    ys, xs = np.mgrid[0:B.H, 0:B.W].astype(np.float32) + 0.5

    def box(rect):
        left, top, w, h = rect
        return (xs >= left) & (xs < left + w) & (ys >= top) & (ys < top + h)

    def oval(rect, kx=0.5, ky=0.5, power=2.0):
        left, top, w, h = rect
        cx, cy = left + w / 2, top + h / 2
        return (np.abs((xs - cx) / (w * kx)) ** power + np.abs((ys - cy) / (h * ky)) ** power) <= 1.0

    masks = {}
    # One rounded torso shape over both halves; each half takes its own part of it.
    chest, abdomen = rects['NCZoneChest'], rects['NCZoneAbdomen']
    top = chest[1]
    bottom = abdomen[1] + abdomen[3]
    torso_rect = (min(chest[0], abdomen[0]), top, max(chest[2], abdomen[2]), bottom - top)
    torso = oval(torso_rect, 0.47, 0.5, 2.6) & erode(closed, 6)
    masks['NCZoneChest'] = torso & box(chest)
    masks['NCZoneAbdomen'] = torso & box(abdomen)
    masks['NCZoneHead'] = oval(rects['NCZoneHead'], 0.4, 0.44, 2.2) & erode(closed, 6) & box(rects['NCZoneHead'])
    masks['NCZoneEyes'] = oval(rects['NCZoneEyes'], 0.5, 0.5, 2.0) & box(rects['NCZoneEyes'])
    masks['NCZoneMouth'] = oval(rects['NCZoneMouth'], 0.5, 0.5, 2.0) & box(rects['NCZoneMouth'])
    masks['NCZoneGroin'] = oval(rects['NCZoneGroin'], 0.47, 0.47, 2.4) & erode(closed, 6) & box(rects['NCZoneGroin'])
    for zone, (a_name, b_name, right) in LIMB_AXES.items():
        left, top_, w, h = rects[zone]
        j = B.joints(right)
        a, b = getattr(j, a_name), getattr(j, b_name)
        angle = np.arctan2(b[0] - a[0], b[1] - a[1])
        cx, cy = left + w / 2, top_ + h / 2
        dx, dy = xs - cx, ys - cy
        along = dy * np.cos(angle) + dx * np.sin(angle)
        across = dx * np.cos(angle) - dy * np.sin(angle)
        ellipse = (along / (h * 0.5)) ** 2 + (across / (w * 0.42)) ** 2 <= 1.0
        masks[zone] = ellipse & box(rects[zone]) & inside
    return masks


def tile(layer: np.ndarray, site, mask=None, backing=None) -> np.ndarray:
    """Cut a site rectangle out of a full-canvas layer into a TILE x TILE tile (top-left anchored)."""
    left, top, w, h = (int(round(v)) for v in site)
    out = np.zeros((TILE, TILE, 4), dtype=np.uint8)
    for y in range(h):
        sy = top + y
        if not 0 <= sy < B.H:
            continue
        x0, x1 = max(0, left), min(B.W, left + w)
        if x1 <= x0:
            continue
        row = layer[sy, x0:x1].copy()
        if mask is not None:
            m = mask[sy, x0:x1]
            if backing is not None:
                under = np.zeros_like(row)
                under[m] = backing
                a = row[..., 3:4].astype(np.float32) / 255.0
                mixed = (row[..., :3] * a + under[..., :3] * (1 - a)).astype(np.uint8)
                row = np.where(m[:, None], np.concatenate([mixed, np.where(m, 255, 0)[:, None].astype(np.uint8)], 1), 0)
            else:
                row[~m] = 0
        out[y, x0 - left:x1 - left] = row
    return out


def openings_atlas(skin, tissue, bones, cavity, head_casing) -> np.ndarray:
    from paint import dilate, edge
    from paint import erode as _erode
    rects = zone_rects()
    masks = zone_masks(skin, rects)
    body_mask = skin[..., 3] > 0
    closed = _erode(dilate(body_mask, 8, True), 8)
    rim_px = RIM_UNITS * B.SCALE
    atlas = np.zeros((TILE * len(OPENING_ORDER), TILE * 5, 4), dtype=np.uint8)
    for row, zone in enumerate(OPENING_ORDER):
        left, top, w, h = rects[zone]
        site = (left - rim_px, top - rim_px, w + 2 * rim_px, h + 2 * rim_px)
        lens = masks[zone]
        outer = dilate(lens, int(round(rim_px * 0.7)), True)
        if zone not in ('NCZoneEyes', 'NCZoneMouth'):
            outer &= closed
        rim = np.zeros((B.H, B.W, 4), dtype=np.uint8)
        rim[outer] = RIM_OUTER
        rim[dilate(lens, 2, True) & outer] = RIM_INNER
        rim[edge(outer)] = RIM_LINE
        rim[lens] = 0
        tiles = [tile(rim, site), tile(tissue, site, lens, BACKING), tile(bones, site, lens),
                 tile(cavity, site, lens, BACKING)]
        casing = np.zeros((B.H, B.W, 4), dtype=np.uint8)
        if zone == 'NCZoneHead':
            # A craniotomy, not split halves: only the vault comes off (head.py).
            casing = head_casing.copy()
            casing[~lens] = 0
        elif zone in CASINGS:
            gap = int(round(w * CASING_GAP))
            mid = int(round(left + w / 2))
            l0, r1 = int(round(left)), int(round(left + w))
            # Left half slides left, right half slides right; both stay inside the opening.
            casing[:, l0:mid - gap] = bones[:, l0 + gap:mid]
            casing[:, mid + gap:r1] = bones[:, mid:r1 - gap]
            casing[~lens] = 0
            casing[..., :3] = (casing[..., :3] * CASING_TINT).astype(np.uint8)
        tiles.append(tile(casing, site))
        for col, t in enumerate(tiles):
            atlas[row * TILE:(row + 1) * TILE, col * TILE:(col + 1) * TILE] = t
    return atlas


ZONE_TILE = 256
# Click priority of the target zones (Resources/Prototypes/_NC/Combat/Targeting/human.yml): higher wins, then the
# smaller rectangle, exactly as the field resolves a click on the skin.
ZONE_PRIORITY = {'NCZoneEyes': 20, 'NCZoneMouth': 20, 'NCZoneGroin': 10}


def zones_atlas(skin: np.ndarray) -> np.ndarray:
    """One tile per zone over its body rectangle: the skin it really owns, a faint fill with a bright edge."""
    import yaml
    from paint import edge
    profile = yaml.safe_load((ROOT / 'Resources/Prototypes/_NC/Medical/Surgery/freeform.yml').read_text())[0]
    body_mask = skin[..., 3] > 0
    rects = {}
    for zone in OPENING_ORDER:
        d = profile['bodyZones'][zone]
        px, py = map(float, d['position'].split(','))
        sx, sy = map(float, d['size'].split(','))
        rects[zone] = (px * B.SCALE, py * B.SCALE, sx * B.SCALE, sy * B.SCALE)
    order = sorted(OPENING_ORDER, key=lambda z: (-ZONE_PRIORITY.get(z, 0), rects[z][2] * rects[z][3]))
    owner = np.full((B.H, B.W), -1, dtype=np.int32)
    ys, xs = np.mgrid[0:B.H, 0:B.W]
    for zone in reversed(order):
        left, top, w, h = rects[zone]
        inside = (xs >= left) & (xs < left + w) & (ys >= top) & (ys < top + h) & body_mask
        owner[inside] = OPENING_ORDER.index(zone)
    atlas = np.zeros((ZONE_TILE * len(OPENING_ORDER), ZONE_TILE, 4), dtype=np.uint8)
    for row, zone in enumerate(OPENING_ORDER):
        region = owner == row
        layer = np.zeros((B.H, B.W, 4), dtype=np.uint8)
        layer[region] = (255, 255, 255, 70)
        rim = edge(region, True)
        layer[rim | edge(region & ~rim)] = (255, 255, 255, 255)
        left, top, w, h = (int(round(v)) for v in rects[zone])
        piece = layer[max(0, top):top + h, max(0, left):left + w]
        atlas[row * ZONE_TILE:row * ZONE_TILE + piece.shape[0], :piece.shape[1]] = piece
    return atlas


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    # The blue body, skeleton, organ map and x-ray are the original art; tissue and cavity are painted here on the
    # body geometry fitted to that silhouette.
    body = B.build()
    skin = legacy.body_cell(0, 0)
    bones, head_casing, head_layout = head.build(legacy.body_cell(1, 0))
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
    Image.fromarray(openings_atlas(skin, tissue, bones, cavity, head_casing), 'RGBA').save(OUT / 'surgical_openings.png')
    Image.fromarray(zones_atlas(skin), 'RGBA').save(OUT / 'surgical_zones.png')

    silhouette = np.zeros((B.H, B.W, 4), dtype=np.uint8)
    silhouette[skin[..., 3] > 0] = (255, 255, 255, 255)
    Image.fromarray(silhouette, 'RGBA').save(OUT / 'surgical_body_silhouette.png')
    Image.fromarray(legacy.wound_atlas(), 'RGBA').save(OUT / 'surgical_wound_atlas.png')
    write_rsi(states)
    print('\n'.join(layout(states) + head_lines(states, head_layout)))


if __name__ == '__main__':
    main()
