#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""Surgical hardware and blood for the surgery field, drawn at its native density (four art pixels per canvas unit).

Every state is one 160x160 frame centred on its anchor. The organs themselves come from legacy.py.
"""
from __future__ import annotations


import numpy as np

from paint import (blur, capsule, colorize, dilate, edge, ellipsoid, lambert, palette, poly_height, put, quantize)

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


def tendon() -> np.ndarray:
    """A tendon: three pale fibre bundles running along the limb, frayed into red muscle at both ends."""
    h = np.zeros((F, F), dtype=np.float32)
    for dx in (-2.2, 0.0, 2.2):
        h = np.maximum(h, capsule(F, F, (80 + dx * 0.8, 56), 1.8, (80 + dx * 0.5, 104), 1.6))
    img, mask = paint(h, palette('#5c5650', '#8a837a', '#b4aea4', '#d6d1c7', '#f0ede5'), '#2a2722', 1.1, 0.35, 0.2)
    ys, xs = np.mgrid[0:F, 0:F]
    put(img, mask & ((ys + xs) % 7 == 0), '#8a837a')
    for y in (56, 104):
        m = ellipsoid(F, F, (80, y), 4.6, 3.0, 3.0)
        m_img, _ = paint(m, palette('#4a0b0d', '#6e1416', '#922124', '#b23435', '#cc4f4c'), '#1e0405', 1.1, 0.3, 0.2)
        img = overlay(m_img, img) if y == 104 else overlay(img, m_img)
    return img


def states() -> dict[str, tuple[list[np.ndarray], list[float] | None]]:
    """Surgical hardware and blood: state name -> (frames, delays or None)."""
    blade = retractor()
    return {
        'clamp': ([clamp()], None),
        'retractor': ([blade], None),
        'retractor-down': ([np.ascontiguousarray(np.flipud(blade))], None),
        'retractor-left': ([np.ascontiguousarray(np.rot90(blade, 1))], None),
        'retractor-right': ([np.ascontiguousarray(np.rot90(blade, -1))], None),
        'drip': (drip_frames(), [0.25, 0.2, 0.2, 0.2, 0.25, 0.6]),
        'tendon': ([tendon()], None),
        'tendon-outline': (outline([tendon()]), None),
    }
