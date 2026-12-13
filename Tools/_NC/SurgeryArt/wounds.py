#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""Wound marks for the surgery field: a 4x3 atlas of 64x64 cells.

Cell layout (column, row), matching woundSprites/incisionSprite/sutureSprite/scarSprite in freeform.yml:
(0,0) bullet hole, (1,0) graze, (2,0) blast, (3,0) stab; (0,1) abrasion, (1,1) cut/incision, (2,1) stump,
(3,1) sutured cut; (0,2) small burn, (1,2) burn, (2,2) bruise, (3,2) scar.
"""
from __future__ import annotations

import math

import numpy as np

from paint import bezier, blur, capsule, colorize, dilate, edge, ellipsoid, lambert, line_mask, noise, palette, put, quantize

Z = 64
FLESH = palette('#2a0204', '#4e060a', '#7c0d12', '#a81b1e', '#cc3430', '#e25a4d', '#f08a78')
RIM = palette('#5a1a1c', '#8a3434', '#b45652', '#d47c72')
BURN = palette('#120806', '#2c1408', '#55260c', '#8a3a10', '#c4621c', '#f0a040')
BRUISE = palette('#2a0f2e', '#45183e', '#622448', '#7e3450')
THREAD = '#1c2a52'


def cell() -> np.ndarray:
    return np.zeros((Z, Z, 4), dtype=np.uint8)


def splatter(img, center, count, spread, seed, color=None):
    rng = np.random.default_rng(seed)
    for _ in range(count):
        a = rng.random() * math.tau
        r = spread * (0.5 + rng.random() * 0.8)
        x, y = center[0] + math.cos(a) * r, center[1] + math.sin(a) * r
        size = 1 if rng.random() < 0.7 else 2
        put(img, line_mask(Z, Z, [(x, y), (x + 0.1, y)], size), color or FLESH[2])


def gash(path, width, seed=0) -> np.ndarray:
    """An open wound along a path: dark core, raw flesh, swollen pink rim."""
    img = cell()
    core = line_mask(Z, Z, path, max(1, width * 0.35))
    flesh = line_mask(Z, Z, path, width)
    rim = dilate(flesh, 2)
    put(img, rim, RIM[1])
    put(img, edge(rim), RIM[0])
    h = np.zeros((Z, Z), dtype=np.float32)
    for a, b in zip(path, path[1:]):
        h = np.maximum(h, capsule(Z, Z, a, width / 2 + 0.5, b, width / 2 + 0.5))
    light = lambert(-h, 1.3, 0.3)
    idx = quantize(light, FLESH, 0.3)
    f = colorize(idx, FLESH, flesh)
    img[flesh] = f[flesh]
    put(img, core, FLESH[0])
    splatter(img, path[len(path) // 2], 8, width * 1.8, seed)
    return img


def bullet() -> np.ndarray:
    img = cell()
    h = ellipsoid(Z, Z, (32, 32), 9, 9, 6)
    put(img, h > 0, RIM[1])
    put(img, ellipsoid(Z, Z, (32, 32), 6.5, 6.5, 1) > 0, FLESH[3])
    put(img, ellipsoid(Z, Z, (32, 32), 4, 4, 1) > 0, FLESH[1])
    put(img, ellipsoid(Z, Z, (32, 32), 2.4, 2.4, 1) > 0, '#0a0001')
    put(img, edge(h > 0), RIM[0])
    splatter(img, (32, 32), 14, 14, 3)
    return img


def blast() -> np.ndarray:
    img = cell()
    rng = np.random.default_rng(5)
    for _ in range(7):
        c = (32 + rng.normal(0, 9), 32 + rng.normal(0, 9))
        r = 3 + rng.random() * 4
        put(img, ellipsoid(Z, Z, c, r + 2, r + 2, 1) > 0, RIM[1])
        put(img, ellipsoid(Z, Z, c, r, r, 1) > 0, FLESH[2])
        put(img, ellipsoid(Z, Z, c, r * 0.5, r * 0.5, 1) > 0, FLESH[0])
    burnt = (noise(Z, Z, 6, 4) > 0.55) & (ellipsoid(Z, Z, (32, 32), 26, 26, 1) > 0) & (img[..., 3] == 0)
    put(img, burnt, BURN[1])
    splatter(img, (32, 32), 22, 20, 7)
    return img


def stab() -> np.ndarray:
    img = gash([(32, 20), (32, 44)], 5, 9)
    put(img, line_mask(Z, Z, [(32, 44), (32, 54)], 1), FLESH[2])
    return img


def burn(radius, seed) -> np.ndarray:
    img = cell()
    n = noise(Z, Z, seed, 3)
    d = ellipsoid(Z, Z, (32, 32), radius, radius * 0.85, 1.0)
    zone = ((d + (n - 0.5) * 0.6) > 0.15) & (d > 0)
    light = np.clip(d * 0.8 + n * 0.4, 0, 1)
    idx = quantize(1 - light, BURN, 0.4)
    b = colorize(idx, BURN, zone)
    img[zone] = b[zone]
    blister = zone & (n > 0.72) & (d > 0.3)
    put(img, blister & ~edge(blister), '#d8a070')
    put(img, edge(zone), BURN[0])
    return img


def bruise() -> np.ndarray:
    """A subdued haematoma: translucent purple, darker in the middle, no speckle."""
    img = cell()
    d = ellipsoid(Z, Z, (32, 32), 18, 14, 1.0)
    d = blur(d + (noise(Z, Z, 8, 6) - 0.5) * 0.3, 2, 2)
    zone = d > 0.12
    idx = np.clip((d * 4).astype(np.int32), 0, len(BRUISE) - 1)
    b = colorize(idx, BRUISE, zone)
    b[..., 3] = np.clip(60 + d * 170, 0, 210).astype(np.uint8)
    img[zone] = b[zone]
    return img


def abrasion() -> np.ndarray:
    img = cell()
    for k in range(9):
        y = 22 + k * 2.4
        put(img, line_mask(Z, Z, [(18 + k, y), (44 + k * 0.6, y + 3)], 1), FLESH[3] if k % 2 else RIM[1])
    return img


def stump() -> np.ndarray:
    img = cell()
    put(img, ellipsoid(Z, Z, (32, 32), 20, 11, 1) > 0, RIM[1])
    put(img, ellipsoid(Z, Z, (32, 32), 17, 9, 1) > 0, FLESH[3])
    put(img, ellipsoid(Z, Z, (32, 32), 6, 4, 1) > 0, '#e8dcc0')
    put(img, ellipsoid(Z, Z, (32, 32), 3, 2, 1) > 0, '#b8202a')
    put(img, edge(ellipsoid(Z, Z, (32, 32), 20, 11, 1) > 0), RIM[0])
    splatter(img, (32, 40), 16, 14, 11)
    return img


def sutured() -> np.ndarray:
    img = cell()
    path = [(32, 8), (32, 56)]
    put(img, line_mask(Z, Z, path, 5), RIM[2])
    put(img, line_mask(Z, Z, path, 1), FLESH[1])
    for y in range(12, 56, 6):
        put(img, line_mask(Z, Z, [(27, y - 2), (37, y + 2)], 1), THREAD)
    return img


def scar() -> np.ndarray:
    img = cell()
    path = bezier((30, 8), (35, 32), (30, 56), 12)
    put(img, line_mask(Z, Z, path, 4), '#c88a84')
    put(img, line_mask(Z, Z, path, 1), '#e8b4aa')
    return img


def atlas() -> np.ndarray:
    cells = {
        (0, 0): bullet(), (1, 0): gash(bezier((18, 40), (32, 34), (46, 26), 10), 3, 13), (2, 0): blast(),
        (3, 0): stab(), (0, 1): abrasion(), (1, 1): gash(bezier((31, 6), (34, 32), (31, 58), 16), 5, 17),
        (2, 1): stump(), (3, 1): sutured(), (0, 2): burn(12, 19), (1, 2): burn(22, 21), (2, 2): bruise(),
        (3, 2): scar(),
    }
    out = np.zeros((3 * Z, 4 * Z, 4), dtype=np.uint8)
    for (c, r), img in cells.items():
        out[r * Z:(r + 1) * Z, c * Z:(c + 1) * Z] = img
    return out
