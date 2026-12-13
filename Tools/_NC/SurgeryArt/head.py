#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""The head of the surgery field: a detailed skull from the original organ atlas and a craniotomy.

The skull replaces the coarse skull of the original skeleton layer. Opening the head removes only the cranial vault
(the dome above the brow), as a real craniotomy does: the face, orbits and jaw stay, and the brain lies in the opening.
"""
from __future__ import annotations

import numpy as np
from PIL import Image

import body as B
import legacy
from paint import dilate, edge

SKULL_HEIGHT = 84          # art pixels: 21 canvas units, inside the head opening
SKULL_CENTRE = (63.5, 13.75)


def _orbits(skull: np.ndarray) -> list[tuple[float, float]]:
    """Centres of the two dark orbits in the skull sprite (sprite pixels)."""
    h, w = skull.shape[:2]
    alpha = skull[..., 3] > 0
    dark = alpha & (skull[..., :3].astype(int).sum(2) < 160)
    band = np.zeros_like(dark)
    band[int(h * 0.36):int(h * 0.56)] = True
    centres = []
    for side in (slice(0, w // 2), slice(w // 2, w)):
        m = dark & band
        m[:, :side.start or 0] = False
        if side.stop is not None:
            m[:, side.stop:] = False
        ys, xs = np.nonzero(m)
        centres.append((xs.mean(), ys.mean()))
    return centres


def build(bones: np.ndarray):
    """Returns (skeleton layer with the new skull, opened-head casing layer, layout in canvas units)."""
    skull = legacy.pixelate(legacy.source_cell(0, 1), height=SKULL_HEIGHT)
    sh, sw = skull.shape[:2]
    x0 = int(round(SKULL_CENTRE[0] * B.SCALE - sw / 2))
    y0 = int(round(SKULL_CENTRE[1] * B.SCALE - sh / 2))

    def at(layer: np.ndarray, sprite: np.ndarray) -> np.ndarray:
        img = Image.fromarray(layer, 'RGBA')
        img.alpha_composite(Image.fromarray(sprite, 'RGBA'), (x0, y0))
        return np.array(img)

    skeleton = bones.copy()
    skeleton[:int(30 * B.SCALE)] = 0          # drop the coarse original skull
    skeleton = at(skeleton, skull)

    # Craniotomy: the vault above the brow comes off; a bright cut edge rings the opening.
    ys, xs = np.mgrid[0:sh, 0:sw].astype(np.float32) + 0.5
    orbits = _orbits(skull)
    brow = min(y for _, y in orbits) - sh * 0.07
    hole_cy, hole_rx, hole_ry = brow * 0.52, sw * 0.38, brow * 0.44
    hole = ((xs - sw / 2) / hole_rx) ** 2 + ((ys - hole_cy) / hole_ry) ** 2 <= 1.0
    vault = skull.copy()
    vault[hole] = 0
    cut = dilate(hole, 2, True) & ~hole & (skull[..., 3] > 0)
    vault[cut] = (226, 206, 170, 255)
    vault[edge(dilate(hole, 2, True)) & cut] = (120, 30, 30, 255)
    casing = at(np.zeros_like(bones), vault)

    unit = lambda px, py: ((x0 + px) / B.SCALE, (y0 + py) / B.SCALE)
    layout = {
        'brain': unit(sw / 2, hole_cy),
        'brain_size': (hole_rx * 2 / B.SCALE, hole_ry * 2 / B.SCALE),
        'eyes': [unit(x, y) for x, y in orbits],
        'skull_half_width': sw / 2 / B.SCALE,
    }
    return skeleton, casing, layout
