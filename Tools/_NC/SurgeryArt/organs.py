#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""Organ sprites for the surgery field, drawn at the field's native density (four art pixels per canvas unit).

Every state is one 160x160 frame with the organ centred, so the client places it by the structure's centre without
stretching it. Animated states (the beating heart, the breathing lungs, dripping blood) carry several frames.
"""
from __future__ import annotations

import math

import numpy as np

from paint import (bezier, blur, capsule, colorize, crease, dilate, edge, ellipsoid, erode, lambert, line_mask,
                   noise, palette, poly_height, poly_mask, put, quantize, shift)

F = 160
C = F / 2

LUNG = palette('#4a1820', '#6e2a33', '#94404a', '#b55b62', '#cf7c7e', '#e3a09c', '#f2c4bc')
LUNG_LINE = '#2a0b10'
CART = palette('#6a6f74', '#8f969a', '#b4bbbd', '#d3d9d8', '#ecefec')
HEART = palette('#2c0306', '#4e070c', '#760f15', '#9c1b20', '#bf2f2e', '#da4d45', '#ee7a68')
HEART_LINE = '#180103'
VEIN = palette('#101a3c', '#1b2b5e', '#2a4284', '#3f5ea8', '#6383c8')
ARTERY = palette('#4a0508', '#7a0c12', '#a8181c', '#cf3330', '#ec6250')
FATP = palette('#7a5420', '#a77a32', '#cfa44a', '#e8c46a', '#f6dd94')
LIVER = palette('#1e0607', '#34090c', '#4f1013', '#6c191b', '#882726', '#a33b36', '#bf5a50')
GALL = palette('#1b3416', '#2c5223', '#467634', '#6a9a4a', '#98c070')
STOMACH = palette('#5a2a28', '#7c3d39', '#9e5550', '#bd726a', '#d69488', '#ebb8aa')
KIDNEY = palette('#24070a', '#3e0d10', '#5c1618', '#7c2324', '#9a3633', '#b65049')
BRAIN = palette('#4a2c34', '#6b414b', '#8d5a64', '#ab7880', '#c6989c', '#dcbab8', '#eed8d2')
EYE = palette('#5f6266', '#8c9092', '#b8bbb9', '#dcdedb', '#f4f5f1')
TONGUE = palette('#4f1a22', '#742a33', '#9a3f47', '#bb5a60', '#d57d7e', '#eaa6a2')
EAR = palette('#5c3b34', '#82554b', '#a87366', '#c69283', '#dfb4a3', '#f0d2c2')
TENDON = palette('#5c5650', '#8a837a', '#b4aea4', '#d6d1c7', '#f0ede5')
NERVE = palette('#6a5418', '#937628', '#bc9c3c', '#dcc25c', '#f2e08c')
METAL = palette('#1a1e24', '#2c333c', '#454f5a', '#66727e', '#8f9ba5', '#c2cbd1')
GLOW = '#3df0ff'
BLOOD = palette('#3a0003', '#5c0207', '#83070e', '#ad1219', '#d02a2b', '#ee5a4e')


def frame() -> np.ndarray:
    return np.zeros((F, F, 4), dtype=np.uint8)


def paint(height: np.ndarray, pal: np.ndarray, line: str, strength: float = 1.2, ambient: float = 0.25,
          dither: float = 0.3, texture: np.ndarray | None = None) -> tuple[np.ndarray, np.ndarray]:
    mask = height > 0.4
    light = lambert(blur(height, 1, 1), strength, ambient)
    if texture is not None:
        light = np.clip(light + texture, 0, 1)
    idx = quantize(light, pal, dither)
    img = colorize(idx, pal, mask)
    # Wet specular glint: the very brightest spots, solid rather than dithered.
    glint = mask & (light > 0.95) & ~edge(dilate(~mask, 1))
    img[glint] = (np.minimum(255, pal[-1].astype(np.int32) + 28)).astype(np.uint8)
    put(img, edge(mask), line)
    return img, mask


def overlay(dst: np.ndarray, src: np.ndarray) -> np.ndarray:
    m = src[..., 3] > 0
    out = dst.copy()
    out[m] = src[m]
    return out


def shine(img, mask, light_mask, step=3):
    ys, xs = np.mgrid[0:F, 0:F]
    put(img, mask & light_mask & ((xs + ys * 2) % step == 0), '#fff0ea')


def scale_points(points, sx, sy, cx=C, cy=C):
    return [(cx + (x - cx) * sx, cy + (y - cy) * sy) for x, y in points]


# ---------------------------------------------------------------------------------------------- lungs

RIGHT_LUNG = [(74, 34), (66, 30), (56, 32), (46, 42), (38, 60), (32, 82), (28, 104), (26, 122), (32, 134),
              (46, 138), (60, 136), (70, 128), (74, 112), (75, 92), (74, 70), (76, 50)]
LEFT_LUNG = [(86, 34), (94, 30), (104, 32), (114, 42), (122, 60), (128, 82), (132, 104), (134, 122), (128, 134),
             (114, 138), (102, 136), (96, 126), (92, 112), (98, 104), (100, 94), (92, 86), (88, 70), (84, 50)]


def lungs_frame(breath: float) -> np.ndarray:
    sx, sy = 1.0 + breath * 0.025, 1.0 + breath * 0.04
    img = frame()
    tex = (noise(F, F, 31, 2) - 0.5) * 0.22 + (noise(F, F, 32, 5) - 0.5) * 0.12
    for poly, seed in ((RIGHT_LUNG, 1), (LEFT_LUNG, 2)):
        h = poly_height(F, F, scale_points(poly, sx, sy, cy=86), 16.0, 6)
        part, mask = paint(h, LUNG, LUNG_LINE, 1.25, 0.22, 0.4, tex)
        img = overlay(img, part)
    # Lobe fissures: oblique on both, plus the horizontal fissure on the patient's right.
    fissures = [bezier((70, 64), (54, 88), (34, 112), 16), bezier((40, 80), (54, 82), (72, 84), 12),
                bezier((90, 62), (106, 88), (128, 116), 16)]
    for f in fissures:
        m = line_mask(F, F, scale_points(f, sx, sy, cy=86), 1) & (img[..., 3] > 0)
        put(img, m, LUNG[1])
    # Trachea and main bronchi with cartilage rings.
    tube = np.maximum(capsule(F, F, (80, 16), 6.0, (80, 34), 6.0),
                      np.maximum(capsule(F, F, (80, 34), 5.2, (64, 50), 4.2), capsule(F, F, (80, 34), 5.2, (96, 50), 4.2)))
    t_img, t_mask = paint(tube, CART, '#2c2e30', 1.0, 0.3, 0.2)
    ys, xs = np.mgrid[0:F, 0:F]
    rings = t_mask & (ys < 34) & (ys > 18) & ((ys % 5) == 0)
    put(t_img, rings, CART[1])
    img = overlay(img, t_img)
    # Pulmonary vessels: a short red/blue trunk at each hilum, then fine darker branches through the lobes.
    inside = (img[..., 3] > 0) & ~t_mask
    branches = [
        ((62, 58), (52, 66), (44, 78)), ((62, 60), (56, 80), (50, 102)), ((63, 62), (62, 90), (58, 122)),
        ((61, 57), (52, 50), (46, 46)), ((54, 72), (46, 82), (38, 96)), ((58, 90), (52, 104), (40, 118)),
    ]
    for sign in (1, -1):
        for p0, p1, p2 in branches:
            f = (lambda p: p) if sign == 1 else (lambda p: (2 * C - p[0], p[1]))
            pts = scale_points(bezier(f(p0), f(p1), f(p2), 10), sx, sy, cy=86)
            put(img, line_mask(F, F, pts, 1) & inside, LUNG[2])
        for k, color in enumerate((ARTERY[2], VEIN[2], ARTERY[3])):
            pts = scale_points([(80 - sign * 10, 52 + k * 3), (80 - sign * 22, 56 + k * 5)], sx, sy, cy=86)
            put(img, line_mask(F, F, pts, 2) & inside, color)
    return img


# ---------------------------------------------------------------------------------------------- heart

def heart_frame(squeeze: float) -> np.ndarray:
    img = frame()
    k = (1.0 - squeeze * 0.07) * 0.8
    cx, cy = 84, 92
    body_pts = [(62, 72), (74, 64), (92, 64), (106, 72), (112, 88), (108, 104), (98, 118), (88, 128), (82, 132),
                (74, 124), (64, 110), (58, 94)]
    pts = scale_points(body_pts, k, k, cx, cy)
    h = poly_height(F, F, pts, 18.0, 6)
    # Left ventricle bulge towards the apex.
    h = np.maximum(h, np.where(h > 0, ellipsoid(F, F, (cx + 8 * k, cy + 14 * k), 18 * k, 22 * k, 20) , 0))
    tex = (noise(F, F, 41, 3) - 0.5) * 0.12
    part, mask = paint(h, HEART, HEART_LINE, 1.3, 0.2, 0.35, tex)
    img = overlay(img, part)
    # Vessels on top: aorta arch, pulmonary trunk, superior vena cava (scaled with the heart).
    T = lambda p: (cx + (p[0] - cx) * k, cy + (p[1] - cy) * k)
    R = lambda r: r * k
    arch = [T(p) for p in bezier((86, 70), (84, 38), (104, 40), 10)]
    aorta = np.zeros((F, F), dtype=np.float32)
    for a, b in zip(arch, arch[1:]):
        aorta = np.maximum(aorta, capsule(F, F, a, R(6.5), b, R(6.5)))
    aorta = np.maximum(aorta, capsule(F, F, T((104, 40)), R(6.0), T((110, 58)), R(5.0)))
    for top in ((90, 30), (98, 28), (104, 32)):
        aorta = np.maximum(aorta, capsule(F, F, T((96, 40)), R(2.4), T(top), R(2.2)))
    a_img, a_mask = paint(aorta, ARTERY, HEART_LINE, 1.2, 0.3, 0.2)
    pulm = np.maximum(capsule(F, F, T((74, 72)), R(6.0), T((70, 50)), R(5.5)),
                      capsule(F, F, T((70, 50)), R(4.5), T((58, 44)), R(3.8)))
    p_img, _ = paint(pulm, palette('#3a1030', '#5c1a48', '#80285e', '#a33a74', '#c45a8c'), HEART_LINE, 1.2, 0.3, 0.2)
    cava = capsule(F, F, T((64, 74)), R(5.0), T((62, 36)), R(5.0))
    v_img, _ = paint(cava, VEIN, '#070c1e', 1.2, 0.3, 0.2)
    img = overlay(overlay(overlay(v_img, img), p_img), a_img)
    # Coronary arteries and veins with fat along the grooves.
    grooves = [scale_points(bezier((92, 70), (78, 98), (84, 128), 16), k, k, cx, cy),
               scale_points(bezier((62, 80), (74, 74), (92, 72), 12), k, k, cx, cy)]
    for g in grooves:
        put(img, line_mask(F, F, g, 2) & mask, '#c79a5a')
        put(img, line_mask(F, F, g, 1) & mask, ARTERY[4])
    for side, centre in ((-1, (62, 78)), (1, (106, 74))):
        aur = ellipsoid(F, F, T(centre), R(8.0), R(6.0), R(6.0))
        au_img, _ = paint(aur, HEART, HEART_LINE, 1.2, 0.25, 0.2)
        img = overlay(au_img, img) if side < 0 else overlay(img, au_img)
    branch = scale_points(bezier((96, 92), (100, 104), (96, 118), 10), k, k, cx, cy)
    put(img, line_mask(F, F, branch, 1) & mask, VEIN[3])
    return img


# ---------------------------------------------------------------------------------------------- abdomen

def liver() -> np.ndarray:
    pts = [(46, 64), (60, 56), (82, 54), (104, 56), (118, 60), (124, 66), (118, 72), (104, 76), (92, 82),
           (80, 92), (66, 98), (52, 98), (42, 90), (38, 78)]
    h = poly_height(F, F, pts, 18.0, 8)
    h = h + np.where(h > 0, ellipsoid(F, F, (66, 70), 26, 18, 6), 0)
    tex = (noise(F, F, 51, 4) - 0.5) * 0.12
    img, mask = paint(h, LIVER, '#100203', 1.25, 0.2, 0.35, tex)
    # Falciform ligament between the lobes.
    put(img, line_mask(F, F, bezier((94, 56), (90, 66), (86, 80), 10), 1) & mask, LIVER[5])
    # Gallbladder peeking under the right lobe.
    g = ellipsoid(F, F, (70, 96), 7.0, 5.5, 6.0)
    g_img, g_mask = paint(g, GALL, '#0b1608', 1.2, 0.3, 0.2)
    img = overlay(img, g_img)
    return img


def stomach() -> np.ndarray:
    # A J-shaped bag: oesophagus top left, fundus, body curving down to the pylorus on the left.
    path = bezier((74, 56), (100, 54), (100, 82), 10) + bezier((100, 82), (98, 108), (70, 104), 10)[1:]
    h = np.zeros((F, F), dtype=np.float32)
    radii = np.linspace(11.0, 7.0, len(path))
    for (a, b, r0, r1) in zip(path, path[1:], radii, radii[1:]):
        h = np.maximum(h, capsule(F, F, a, r0, b, r1))
    h = np.maximum(h, capsule(F, F, (70, 104), 6.0, (60, 100), 5.0))
    h = np.maximum(h, capsule(F, F, (76, 40), 3.0, (78, 54), 4.0))
    tex = (noise(F, F, 52, 3) - 0.5) * 0.14
    img, mask = paint(h, STOMACH, '#2a0f0e', 1.2, 0.25, 0.3, tex)
    # Rugae and the vessels along the greater curvature.
    for k in range(5):
        put(img, line_mask(F, F, bezier((84 + k, 64 + k * 8), (92, 70 + k * 8), (96 - k, 64 + k * 9), 8), 1) & mask,
            STOMACH[2])
    put(img, line_mask(F, F, bezier((104, 70), (104, 96), (80, 110), 14), 1) & mask, ARTERY[3])
    return img


def kidneys() -> np.ndarray:
    img = frame()
    for sign in (1, -1):
        cx = 80 + sign * 40
        bean = np.maximum(ellipsoid(F, F, (cx, 80), 11.0, 17.0, 10.0), 0)
        hilum = ellipsoid(F, F, (cx - sign * 10.5, 80), 4.5, 6.0, 10.0)
        bean = np.where(hilum > 0, np.maximum(bean - hilum * 1.6, 0), bean)
        b_img, b_mask = paint(bean, KIDNEY, '#120304', 1.25, 0.22, 0.3)
        adrenal = ellipsoid(F, F, (cx + sign * 1, 64), 6.0, 3.5, 4.0)
        a_img, _ = paint(adrenal, FATP, '#3a2808', 1.1, 0.3, 0.2)
        img = overlay(overlay(img, b_img), a_img)
        # Renal artery and vein towards the midline, ureter down.
        put(img, line_mask(F, F, [(cx - sign * 9, 77), (cx - sign * 16, 76)], 2), ARTERY[3])
        put(img, line_mask(F, F, [(cx - sign * 9, 83), (cx - sign * 16, 84)], 2.5), VEIN[3])
        put(img, line_mask(F, F, bezier((cx - sign * 8, 88), (cx - sign * 10, 102), (cx - sign * 18, 116), 10), 1),
            CART[3])
    return img


def appendix() -> np.ndarray:
    path = bezier((86, 70), (70, 76), (76, 96), 10)
    h = np.zeros((F, F), dtype=np.float32)
    for a, b in zip(path, path[1:]):
        h = np.maximum(h, capsule(F, F, a, 3.4, b, 3.0))
    h = np.maximum(h, ellipsoid(F, F, (90, 66), 8.0, 7.0, 8.0))   # caecum stub
    img, mask = paint(h, STOMACH, '#2a0f0e', 1.2, 0.25, 0.25)
    return img


# ---------------------------------------------------------------------------------------------- head

def brain() -> np.ndarray:
    img = frame()
    hemis = np.maximum(ellipsoid(F, F, (69, 76), 20.0, 17.0, 12.0), ellipsoid(F, F, (91, 76), 20.0, 17.0, 12.0))
    cerebellum = ellipsoid(F, F, (80, 94), 15.0, 6.5, 6.0)
    tex = np.zeros((F, F), dtype=np.float32)
    # Gyri: contour bands of smooth noise give the folded surface.
    n = noise(F, F, 61, 5)
    bands = (np.sin(n * 90.0) > 0.55)
    h = np.maximum(hemis, cerebellum * 0.9)
    h = np.where(bands & (hemis > 0), h - 1.6, h)
    part, mask = paint(h, BRAIN, '#22121a', 1.3, 0.25, 0.25)
    sulci = bands & edge(~bands | ~(hemis > 0)) & (hemis > 1)
    put(part, sulci & mask, BRAIN[1])
    put(part, line_mask(F, F, [(80, 59), (80, 90)], 1.5) & mask, BRAIN[0])        # longitudinal fissure
    put(part, line_mask(F, F, bezier((52, 82), (66, 88), (80, 90), 12), 1) & mask, BRAIN[1])
    put(part, line_mask(F, F, bezier((108, 82), (94, 88), (80, 90), 12), 1) & mask, BRAIN[1])
    c_lines = np.zeros((F, F), dtype=bool)
    for k in range(4):
        c_lines |= line_mask(F, F, bezier((68, 92 + k * 1.8), (80, 94 + k * 2.0), (92, 92 + k * 1.8), 12), 1)
    put(part, c_lines & (cerebellum > 0.5) & ~(hemis > 0), BRAIN[2])
    img = overlay(img, part)
    # Blood vessels across the surface.
    for pts in (bezier((62, 62), (70, 72), (64, 86), 10), bezier((98, 62), (90, 72), (96, 86), 10)):
        put(img, line_mask(F, F, pts, 1) & mask, ARTERY[3])
    return img


def eyes() -> np.ndarray:
    """Two eyes for split drawing: each sits against the outer edge of its half of the frame."""
    img = frame()
    for cx, sign in ((10, 1), (F - 10, -1)):
        ball = ellipsoid(F, F, (cx, 80), 8.6, 8.6, 8.6)
        b_img, b_mask = paint(ball, EYE, '#2a2c2e', 1.2, 0.35, 0.2)
        iris = ellipsoid(F, F, (cx + sign * 0.5, 80), 4.2, 4.2, 1.0) > 0
        put(b_img, iris & b_mask, '#3f7f5a')
        put(b_img, edge(iris) & b_mask, '#1f4a30')
        put(b_img, (ellipsoid(F, F, (cx + sign * 0.5, 80), 1.9, 1.9, 1.0) > 0) & b_mask, '#06090a')
        put(b_img, (ellipsoid(F, F, (cx - 1.5, 77.5), 1.0, 1.0, 1.0) > 0) & b_mask, '#ffffff')
        for k in range(3):
            put(b_img, line_mask(F, F, [(cx + sign * 8, 76 + k * 4), (cx + sign * 4.5, 78 + k * 2)], 1) & b_mask,
                ARTERY[3])
        img = overlay(img, b_img)
    return img


def ears() -> np.ndarray:
    img = frame()
    for cx, sign in ((7, 1), (F - 7, -1)):
        ear = ellipsoid(F, F, (cx, 80), 6.0, 11.0, 5.0)
        e_img, e_mask = paint(ear, EAR, '#2a1813', 1.2, 0.3, 0.2)
        put(e_img, line_mask(F, F, bezier((cx - sign * 2, 72), (cx + sign * 3, 78), (cx - sign * 1, 88), 8), 1)
            & e_mask, EAR[1])
        put(e_img, (ellipsoid(F, F, (cx + sign * 1.5, 81), 1.6, 2.2, 1.0) > 0) & e_mask, EAR[0])
        img = overlay(img, e_img)
    return img


def tongue() -> np.ndarray:
    h = np.maximum(ellipsoid(F, F, (80, 84), 15.0, 13.0, 8.0), capsule(F, F, (80, 72), 13.0, (80, 90), 11.0, 0.6))
    tex = (noise(F, F, 71, 1) - 0.5) * 0.18
    img, mask = paint(h, TONGUE, '#26080c', 1.2, 0.3, 0.35, tex)
    put(img, line_mask(F, F, [(80, 74), (80, 94)], 1) & mask, TONGUE[1])
    return img


# ---------------------------------------------------------------------------------------------- limbs and misc

def tendon() -> np.ndarray:
    h = np.zeros((F, F), dtype=np.float32)
    for dx in (-2.2, 0.0, 2.2):
        h = np.maximum(h, capsule(F, F, (80 + dx, 34), 2.4, (80 + dx * 0.6, 126), 2.0))
    img, mask = paint(h, TENDON, '#2a2722', 1.1, 0.35, 0.2)
    ys, xs = np.mgrid[0:F, 0:F]
    put(img, mask & ((ys + xs) % 7 == 0), TENDON[1])
    # Bloody muscle attachments at both ends.
    for y in (34, 126):
        m = ellipsoid(F, F, (80, y), 6.5, 4.0, 4.0)
        m_img, _ = paint(m, palette('#4a0b0d', '#6e1416', '#922124', '#b23435', '#cc4f4c'), '#1e0405', 1.1, 0.3, 0.2)
        img = overlay(m_img, img) if y == 126 else overlay(img, m_img)
    return img


def nerve() -> np.ndarray:
    h = capsule(F, F, (80, 22), 3.6, (80, 138), 3.0)
    for y in range(32, 136, 16):
        for sign in (1, -1):
            h = np.maximum(h, capsule(F, F, (80, y), 1.2, (80 + sign * 12, y + 6), 0.9))
    img, mask = paint(h, NERVE, '#3a2c08', 1.2, 0.3, 0.2)
    put(img, line_mask(F, F, [(80, 22), (80, 138)], 1) & mask, ARTERY[3])
    return img


def cyberware() -> np.ndarray:
    """A compact implant module: a steel housing with a status light and a lead."""
    box = poly_height(F, F, [(72, 75), (87, 75), (89, 77), (89, 84), (87, 86), (72, 86), (70, 84), (70, 77)], 4.0, 1)
    img, mask = paint(box, METAL, '#07090c', 1.2, 0.3, 0.1)
    ys, xs = np.mgrid[0:F, 0:F]
    put(img, mask & (ys == 81) & (xs > 72) & (xs < 87), METAL[1])
    put(img, line_mask(F, F, [(74, 78), (82, 78)], 1) & mask, GLOW)
    put(img, (ellipsoid(F, F, (86, 84), 1.0, 1.0, 1.0) > 0), GLOW)
    put(img, line_mask(F, F, [(70, 80), (71, 80)], 1), '#d0332c')
    return img


def generic_organ() -> np.ndarray:
    h = ellipsoid(F, F, (80, 80), 14.0, 11.0, 9.0)
    img, mask = paint(h, STOMACH, '#2a0f0e', 1.2, 0.25, 0.3)
    return img


def clamp() -> np.ndarray:
    """A haemostat locked on tissue: two ring handles and a short jaw."""
    h = np.zeros((F, F), dtype=np.float32)
    for sign in (1, -1):
        h = np.maximum(h, capsule(F, F, (80, 80), 1.6, (80 + sign * 10, 98), 1.4))
        ring = ellipsoid(F, F, (80 + sign * 12, 103), 5.0, 5.0, 3.0)
        hole = ellipsoid(F, F, (80 + sign * 12, 103), 2.6, 2.6, 3.0) > 0
        h = np.maximum(h, np.where(hole, 0, ring))
    h = np.maximum(h, capsule(F, F, (80, 80), 2.2, (80, 66), 1.6))
    img, _ = paint(h, METAL, '#07090c', 1.3, 0.35, 0.1)
    return img


def retractor() -> np.ndarray:
    """One small retractor blade hooking the wound edge (bottom of the sprite) with its handle pointing away."""
    h = poly_height(F, F, [(70, 74), (90, 74), (92, 78), (90, 81), (70, 81), (68, 78)], 3.0, 1)
    h = np.maximum(h, capsule(F, F, (80, 74), 1.6, (80, 62), 1.6))
    h = np.maximum(h, ellipsoid(F, F, (80, 60), 3.2, 2.6, 2.4))
    img, mask = paint(h, METAL, '#07090c', 1.3, 0.35, 0.1)
    ys, xs = np.mgrid[0:F, 0:F]
    put(img, mask & (ys >= 80) & (ys <= 81), BLOOD[3])
    return img


def drip_frames() -> list[np.ndarray]:
    frames = []
    for t in range(6):
        img = frame()
        length = 4 + t * 3
        h = capsule(F, F, (80, 72), 2.4, (80, 72 + length), 1.6)
        if t >= 3:
            h = np.maximum(h, ellipsoid(F, F, (80, 72 + length + 3), 3.0, 3.6, 3.0))
        part, _ = paint(h, BLOOD, '#1a0002', 1.2, 0.3, 0.1)
        img = overlay(img, part)
        frames.append(img)
    return frames


def outline(frames: list[np.ndarray], width: int = 2) -> list[np.ndarray]:
    out = []
    for img in frames:
        mask = img[..., 3] > 0
        ring = dilate(mask, width, True) & ~mask
        o = np.zeros_like(img)
        put(o, ring, '#ffffff')
        out.append(o)
    return out


def states() -> dict[str, tuple[list[np.ndarray], list[float] | None]]:
    """state name -> (frames, delays or None)."""
    breath = [0.0, 0.5, 1.0, 0.5]
    squeeze = [0.0, 1.0, 0.45, 0.0]
    result = {
        'lungs': ([lungs_frame(b) for b in breath], [0.7, 0.6, 0.7, 0.6]),
        'heart': ([heart_frame(s) for s in squeeze], [0.12, 0.1, 0.14, 0.5]),
        'liver': ([liver()], None),
        'stomach': ([stomach()], None),
        'kidneys': ([kidneys()], None),
        'appendix': ([appendix()], None),
        'brain': ([brain()], None),
        'eyes': ([eyes()], None),
        'ears': ([ears()], None),
        'tongue': ([tongue()], None),
        'tendon': ([tendon()], None),
        'nerve': ([nerve()], None),
        'cyberware': ([cyberware()], None),
        'organ': ([generic_organ()], None),
        'clamp': ([clamp()], None),
        'retractor': ([retractor()], None),
        'drip': (drip_frames(), [0.25, 0.2, 0.2, 0.2, 0.25, 0.6]),
    }
    blade = retractor()
    result['retractor-down'] = ([np.ascontiguousarray(np.flipud(blade))], None)
    result['retractor-left'] = ([np.ascontiguousarray(np.rot90(blade, 1))], None)
    result['retractor-right'] = ([np.ascontiguousarray(np.rot90(blade, -1))], None)
    for name in list(result):
        if name in ('clamp', 'drip') or name.startswith('retractor'):
            continue
        frames, delays = result[name]
        result[name + '-outline'] = (outline(frames), delays)
    return result
