#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""Full-body layers of the surgery field: skin, skeleton, tissue, cavity, radiograph."""
from __future__ import annotations

import numpy as np

import body as B
from paint import (blur, palette as _p, bezier, colorize, crease, dilate, edge, ellipsoid, capsule, lambert, line_mask, noise,
                   over, palette, put, quantize, shift, erode, hexrgb)

W, H = B.W, B.H

SKIN = palette('#4a2a25', '#6e4034', '#93594a', '#b47662', '#cf957c', '#e3b298', '#f0cdb6')
SKIN_LINE = '#2a1513'
CLOTH = palette('#141c26', '#1e2a38', '#2a3a4c', '#3a4f63', '#4d6578')
CLOTH_LINE = '#0b1016'


def shade(height: np.ndarray, strength: float = 1.0, ambient: float = 0.22) -> np.ndarray:
    smooth = blur(height, 1, 2)
    light = lambert(smooth, strength, ambient)
    occlusion = np.clip((blur(height, 3, 3) - height) / 7.0, 0.0, 0.5)
    return np.clip(light - occlusion, 0.0, 1.0)


def detail_lines() -> list:
    """Anatomical contour strokes in canvas units, viewer-left side; mirrored for the other."""
    j = B.RIGHT_UNITS
    q = lambda pts: [B.s(p) for p in pts]
    strokes = [
        bezier((50.5, 47.5), (56.5, 52.0), (63.2, 50.5), 18),     # lower edge of the pectoral
        bezier((48.5, 41.0), (49.0, 45.5), (50.5, 48.0), 8),      # armpit fold
        bezier((53.0, 70.0), (55.0, 78.0), (57.0, 86.0), 14),     # oblique edge
        bezier((56.0, 88.0), (59.0, 95.0), (62.0, 100.0), 14),    # inguinal line
        bezier((49.5, 38.5), (48.0, 46.0), (46.5, 50.0), 12),     # deltoid insertion
        bezier((43.0, 44.0), (43.2, 50.0), (42.2, 57.0), 10),     # biceps groove
        bezier((50.8, 111.0), (52.5, 120.0), (54.5, 129.5), 14),  # vastus lateralis
        bezier((57.0, 108.0), (56.5, 118.0), (57.5, 128.0), 14),  # sartorius / medial line
        bezier((50.0, 133.0), (53.0, 137.5), (56.0, 133.0), 10),  # under the knee
        bezier((55.0, 139.0), (55.5, 148.0), (54.0, 158.0), 12),  # shin
        bezier((49.0, 140.0), (48.5, 147.0), (50.0, 153.0), 10),  # calf
        bezier((54.0, 59.0), (56.5, 60.0), (58.5, 60.5), 6),      # serratus
        bezier((53.6, 55.0), (56.0, 56.2), (58.0, 56.6), 6),
        bezier((36.0, 66.0), (34.5, 74.0), (32.5, 82.0), 10),     # forearm groove
    ]
    return [q(st) for st in strokes]


CENTRE = [
    [(64, 37), (64, 50)], [(64, 53.5), (64, 87)],
    [(58.5, 57.0), (63.5, 57.3)], [(64.5, 57.3), (69.5, 57.0)],
    [(58.2, 64.0), (63.5, 64.3)], [(64.5, 64.3), (69.8, 64.0)],
    [(58.6, 71.2), (63.5, 71.4)], [(64.5, 71.4), (69.4, 71.2)],
    [(57.5, 33.8), (61.8, 35.2)], [(66.2, 35.2), (70.5, 33.8)],
    [(58.4, 12.2), (61.8, 12.6)], [(66.2, 12.6), (69.6, 12.2)],   # closed eyes
    [(62.0, 20.4), (66.0, 20.4)],                                   # mouth
]


HOLO = palette('#06264a', '#0a3a6e', '#0f5196', '#176bbd', '#2387dc', '#3aa3ef', '#62c1fa')
HOLO_EDGE = '#9fe6ff'
HOLO_LINE = '#063056'


def skin() -> tuple[np.ndarray, B.Body]:
    """The patient's surface as the blue scanner hologram. Only opened sites show real tissue."""
    body = B.build()
    light = shade(body.height, 1.15)
    index = quantize(light, HOLO, dither=0.35)
    ys, xs = np.mgrid[0:H, 0:W]
    # Scanlines: every fourth row a touch brighter, plus a faint body-locked grid.
    lift = ((ys % 4) == 0) | (((xs - int(B.CX)) % 32 == 0) & (ys % 2 == 0))
    index = np.where(lift & body.mask, np.clip(index + 1, 0, len(HOLO) - 1), index)

    contour = edge(body.mask)
    seams = np.zeros_like(contour)
    for name, part in body.parts.items():
        if name in ('head', 'neck', 'torso'):
            continue
        seams |= edge(part > 0.5) & body.mask & (part >= body.base - 0.6)
    seams &= ~contour

    # Strokes and seams one or two shades darker than the hologram under them.
    marks = seams.copy()
    strokes = detail_lines()
    mirrored = [[B.mirror(p) for p in st] for st in strokes]
    for stroke in strokes + mirrored:
        marks |= line_mask(W, H, stroke, 1)
    centre = np.zeros_like(contour)
    for stroke in CENTRE:
        centre |= line_mask(W, H, [B.s(p) for p in stroke], 1)
    centre |= line_mask(W, H, [B.s((64, 80.2)), B.s((64, 81.4))], 2)   # navel
    index = np.where(marks & body.mask, np.clip(index - 2, 0, len(HOLO) - 1), index)
    index = np.where(centre & body.mask, np.clip(index - 2, 0, len(HOLO) - 1), index)

    img = colorize(index, HOLO, body.mask)
    img[..., 3] = np.where(body.mask, 228, 0).astype(np.uint8)
    # Bright scanner rim with a softer inner glow.
    put(img, contour, HOLO_EDGE)
    inner = edge(erode(body.mask, 1)) & ~contour
    glow = img[inner].astype(np.int32)
    glow[:, :3] = np.minimum(255, glow[:, :3] + np.array([30, 60, 70]))
    glow[:, 3] = 240
    img[inner] = glow.astype(np.uint8)
    return img, body


MUSCLE = palette('#2a0606', '#4a0b0d', '#6e1416', '#922124', '#b23435', '#cc4f4c', '#e27a6f', '#f2a594')
FAT = palette('#7a5420', '#a77a32', '#cfa44a', '#e8c46a', '#f6dd94')
FASCIA = '#f0d8c8'
MUSCLE_LINE = '#1e0405'


def _fiber_angle(body: B.Body) -> np.ndarray:
    """Direction of muscle fibres per pixel, in radians."""
    angle = np.full((H, W), np.pi / 2, dtype=np.float32)
    ys, xs = np.mgrid[0:H, 0:W].astype(np.float32)
    u = lambda v: v * B.SCALE
    # Torso: pectorals fan towards the armpit, the abdomen runs vertically, obliques slant inwards.
    left = xs < B.CX
    pec = (ys > u(33)) & (ys < u(52))
    angle = np.where(pec & left, np.arctan2(u(39) - ys, u(47) - xs) + np.pi, angle)
    angle = np.where(pec & ~left, np.arctan2(u(39) - ys, u(81) - xs) + np.pi, angle)
    oblique = (ys >= u(52)) & (ys < u(90)) & (np.abs(xs - B.CX) > u(7))
    angle = np.where(oblique & left, np.pi * 0.62, angle)
    angle = np.where(oblique & ~left, np.pi * 0.38, angle)
    for name, part in body.parts.items():
        if name in ('head', 'neck', 'torso'):
            continue
        j = B.joints(name.startswith('r_'))
        axis = {
            'upperarm': (j.shoulder, j.elbow), 'forearm': (j.elbow, j.wrist), 'hand': (j.wrist, j.knuckle),
            'thigh': (j.hip, j.knee), 'shin': (j.knee, j.ankle), 'foot': (j.heel, j.toe),
        }[name[2:]]
        a = np.arctan2(axis[1][1] - axis[0][1], axis[1][0] - axis[0][0])
        own = (part > 0.5) & (part >= body.base - 0.6)
        angle = np.where(own, a, angle)
    return angle


def tissue(body: B.Body) -> np.ndarray:
    """Retracted skin: a thin yellow fat layer over striated muscle, with pale fascia seams."""
    light = shade(body.height, 1.3, 0.18)
    angle = _fiber_angle(body)
    ys, xs = np.mgrid[0:H, 0:W].astype(np.float32)
    # Fibres: stripes across the fibre direction, broken up by noise so they do not look ruled.
    across = xs * -np.sin(angle) + ys * np.cos(angle)
    wobble = noise(W, H, 11, 6) * 6.0
    stripes = np.sin((across + wobble) * (2 * np.pi / 4.0))
    fibre_light = np.clip(light + stripes * 0.09 + (noise(W, H, 12, 3) - 0.5) * 0.08, 0, 1)
    index = quantize(fibre_light, MUSCLE, dither=0.15)
    img = colorize(index, MUSCLE, body.mask)

    # Fat just under the skin: a band along the silhouette and between muscle groups.
    depth_from_edge = np.zeros((H, W), dtype=np.int32)
    m = body.mask.copy()
    for k in range(1, 7):
        m = erode(m, 1)
        depth_from_edge += m
    fat = body.mask & (depth_from_edge < 3 + (noise(W, H, 13, 5) * 3).astype(np.int32))
    fat_idx = quantize(np.clip(light * 0.9 + 0.1, 0, 1), FAT, dither=0.5)
    fat_img = colorize(fat_idx, FAT, fat)
    img[fat] = fat_img[fat]

    # Fascia and tendon seams along the anatomical strokes, plus the white linea alba.
    seams = np.zeros_like(body.mask)
    strokes = detail_lines()
    for stroke in strokes + [[B.mirror(p) for p in st] for st in strokes]:
        seams |= line_mask(W, H, stroke, 1)
    for stroke in CENTRE[:8]:
        seams |= line_mask(W, H, [B.s(p) for p in stroke], 1.5)
    seams &= body.mask & ~fat
    put(img, seams, '#d9a69a')
    put(img, dilate(seams, 1) & ~seams & body.mask & ~fat, MUSCLE[1])

    # Blood: small vessels and seeping droplets.
    rng = np.random.default_rng(14)
    for _ in range(260):
        x, y = rng.integers(0, W), rng.integers(0, H)
        if not body.mask[y, x] or fat[y, x]:
            continue
        length = rng.integers(3, 11)
        a = rng.random() * np.pi
        pts = [(x, y), (x + np.cos(a) * length, y + np.sin(a) * length)]
        put(img, line_mask(W, H, pts, 1) & body.mask & ~fat, '#5a0408' if rng.random() < 0.6 else '#3a1a5a')
    wet = (noise(W, H, 15, 2) > 0.66) & (light > 0.62) & body.mask & ~fat
    put(img, wet & ((xs * 3 + ys * 5) % 11 == 0), '#ffc6b8')
    put(img, edge(body.mask), MUSCLE_LINE)
    return img


CAVITY = palette('#120203', '#220405', '#360709', '#4e0c0e', '#681416', '#842023', '#a2302f', '#c24a45')
BLOOD = palette('#3a0003', '#5c0207', '#83070e', '#ad1219', '#d02a2b', '#ee5a4e')
GUT = palette('#5a1e22', '#7f3034', '#a4474a', '#c46562', '#dc8a82', '#efb3a6')


def _blood_pool(img, region, level_y, seed):
    """A glossy pool of blood filling the bottom of an opened cavity."""
    ys, xs = np.mgrid[0:H, 0:W]
    wave = (np.sin(xs / 7.0 + seed) * 2.2 + np.sin(xs / 3.1 + seed * 2) * 1.0) \
        - 7.0 * np.exp(-((xs - B.CX) / 34.0) ** 2) + 5.0 * (np.abs(xs - B.CX) / 70.0) ** 2
    pool = region & (ys > level_y + wave)
    depth = np.clip((ys - level_y) / 30.0, 0, 1)
    idx = np.clip((4 - depth * 3).astype(np.int32), 0, len(BLOOD) - 1)
    blood = colorize(idx, BLOOD, pool)
    img[pool] = blood[pool]
    surface = pool & ~shift_down(pool)
    put(img, surface, BLOOD[5])
    glint = pool & (ys > level_y + wave + 2) & (ys < level_y + wave + 4) & ((xs // 3) % 5 == 0)
    put(img, glint, '#ff9a86')


def shift_down(mask):
    out = np.zeros_like(mask)
    out[1:] = mask[:-1]
    return out


def cavity(body: B.Body) -> np.ndarray:
    """Opened body cavities: a dark, wet interior with posterior ribs, the diaphragm, coiled bowel and blood."""
    u = lambda v: v * B.SCALE
    ys, xs = np.mgrid[0:H, 0:W].astype(np.float32)
    # Concave: the centre of each opening is deepest and darkest; the walls catch light.
    hollow = -blur(body.base, 6, 3)
    light = lambert(hollow, 1.6, 0.1)
    depth = np.clip(blur(body.base, 4, 2) / (body.base.max() + 1e-3), 0, 1)
    light = np.clip(light * 0.75 + (1 - depth) * 0.35 + (noise(W, H, 21, 4) - 0.5) * 0.18, 0, 1)
    index = quantize(light, CAVITY, dither=0.45)
    img = colorize(index, CAVITY, body.mask)

    chest = body.mask & (ys > u(31)) & (ys < u(61))
    abdomen = body.mask & (ys >= u(59)) & (ys < u(100)) & (np.abs(xs - B.CX) < u(17))

    # Posterior ribs and the spine at the back of the chest.
    back = np.zeros_like(body.mask)
    for i in range(9):
        y = 34.5 + i * 3.0
        for side in (1, -1):
            arc = bezier((64 + side * 2.6, y), (64 + side * 9.0, y - 0.6), (64 + side * 15.5, y + 2.4), 14)
            back |= line_mask(W, H, [B.s(p) for p in arc], u(1.5) + (i % 2))
    back &= chest
    spine = chest & (np.abs(xs - B.CX) < u(2.2))
    tone = np.clip(index + 1, 0, len(CAVITY) - 1)
    img[back] = CAVITY[tone[back]]
    img[spine] = CAVITY[np.clip(index + 2, 0, len(CAVITY) - 1)[spine]]
    put(img, edge(back) & chest & (ys % 2 == 0), CAVITY[0])

    # The diaphragm: a muscular dome dividing chest from belly.
    dome = np.zeros_like(body.mask)
    for side in (1, -1):
        arc = bezier((64, 58.6), (64 + side * 8.0, 54.0), (64 + side * 16.5, 60.5), 20)
        dome |= line_mask(W, H, [B.s(p) for p in arc], u(1.6))
    dome &= body.mask
    img[dome] = MUSCLE[np.clip(index + 2, 0, len(MUSCLE) - 1)[dome]]
    put(img, edge(dome) & body.mask, MUSCLE_LINE)

    # Coiled small bowel filling the lower belly, framed by the colon.
    gut_h = np.zeros((H, W), dtype=np.float32)
    gut_id = np.zeros((H, W), dtype=np.int32)
    seg = 0

    def add_tube(points, radius, z):
        nonlocal gut_h, gut_id, seg
        seg += 1
        hh = np.zeros((H, W), dtype=np.float32)
        for a, b in zip(points, points[1:]):
            hh = np.maximum(hh, capsule(W, H, a, radius, b, radius))
        hh = np.where(hh > 0, hh + z, 0)
        win = hh > gut_h
        gut_h = np.where(win, hh, gut_h)
        gut_id = np.where(win, seg, gut_id)

    rng = np.random.default_rng(22)
    colon = [(52.5, 93.0), (51.6, 80.0), (53.0, 69.5), (64.0, 67.6), (75.0, 69.5), (76.4, 80.0), (75.5, 93.0)]
    add_tube([B.s(p) for p in colon], u(2.7), 0.0)
    # Small bowel: overlapping S-shaped loops, each a tube of its own so the loops stay readable.
    for k in range(22):
        cx = 57.0 + rng.random() * 14.0
        cy = 72.5 + rng.random() * 19.0
        rot = rng.random() * np.pi * 2
        flip = 1 if rng.random() < 0.5 else -1
        pts = []
        for t in np.linspace(0, 1, 16):
            ang = t * np.pi * 1.5 * flip
            lx, ly = np.cos(ang) * 2.4 - 1.0 + t * 3.0, np.sin(ang) * 1.7
            pts.append(B.s((cx + lx * np.cos(rot) - ly * np.sin(rot), cy + lx * np.sin(rot) + ly * np.cos(rot))))
        add_tube(pts, u(1.3), rng.random() * u(1.0))
    gut_mask = (gut_h > 0.5) & abdomen
    g_light = lambert(gut_h, 1.2, 0.2)
    gi = quantize(g_light, GUT, dither=0.25)
    g_img = colorize(gi, GUT, gut_mask)
    img[gut_mask] = g_img[gut_mask]
    seams = np.zeros_like(gut_mask)
    for dx, dy in ((1, 0), (0, 1), (1, 1)):
        other = np.roll(np.roll(gut_id, dy, axis=0), dx, axis=1)
        oh = np.roll(np.roll(gut_h, dy, axis=0), dx, axis=1)
        seams |= (other != gut_id) & (other > 0) & (gut_h < oh)
    put(img, (seams & gut_mask) | (edge(gut_mask) & abdomen), GUT[0])
    shine = gut_mask & (g_light > 0.9) & ((xs * 2 + ys) % 5 == 0)
    put(img, shine, '#ffe0d6')

    # Blood pooling at the lowest part of each cavity.
    _blood_pool(img, abdomen & ~gut_mask, u(94.0), 2.0)

    # Limbs and head: deep muscle with the bone glimpsed at the centre.
    head = body.mask & (ys < u(27))
    dura = head & (ellipsoid(W, H, B.s((64, 10)), u(8.6), u(8.6), 1.0) > 0)
    d_light = np.clip(lambert(-blur(body.base, 5, 2), 1.2, 0.3), 0, 1)
    d_idx = quantize(d_light, palette('#3a2228', '#583540', '#7a4e5a', '#9c6e78', '#bc939a', '#d8b8bc'), 0.35)
    d_img = colorize(d_idx, palette('#3a2228', '#583540', '#7a4e5a', '#9c6e78', '#bc939a', '#d8b8bc'), dura)
    img[dura] = d_img[dura]
    put(img, edge(body.mask), '#0a0102')
    return img


def radiograph(body: B.Body, bones: np.ndarray) -> np.ndarray:
    """Greyscale scanner projection: soft tissue faint, lungs dark, bones bright. Tinted blue by the client."""
    u = lambda v: v * B.SCALE
    ys, xs = np.mgrid[0:H, 0:W].astype(np.float32)
    value = np.where(body.mask, 0.28 + blur(body.base, 3, 2) / (body.base.max() + 1e-3) * 0.12, 0.0)
    for side in (1, -1):
        lung = ellipsoid(W, H, B.s((64 + side * 8.6, 44.5)), u(7.2), u(10.5), 1.0) > 0
        value = np.where(lung & body.mask, 0.12, value)
    heart = ellipsoid(W, H, B.s((66.0, 49.0)), u(5.2), u(5.6), 1.0) > 0
    value = np.where(heart, 0.42, value)
    lum = bones[..., :3].mean(axis=2) / 255.0
    value = np.where(bones[..., 3] > 0, 0.55 + lum * 0.45, value)
    v = (np.clip(value, 0, 1) * 255).astype(np.uint8)
    out = np.zeros((H, W, 4), dtype=np.uint8)
    out[..., 0] = out[..., 1] = out[..., 2] = v
    out[..., 3] = np.where(body.mask | (bones[..., 3] > 0), 255, 0)
    return out
