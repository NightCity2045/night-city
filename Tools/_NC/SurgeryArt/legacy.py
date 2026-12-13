#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""Brings the original surgery art to the field's native pixel density.

Art/body_source.png holds the original 2x2 body layers (blue body, skeleton, organ map, x-ray) at 512x768 per cell,
already registered to the 128x192 canvas at four art pixels per unit. Art/anatomy_source.png holds the original 5x5
organ illustrations. Each organ is cut from its cell, resampled once to the size it really has in the body, reduced
to a small palette and given a crisp outline, so the shapes and details of the originals survive without any
stretching in game. Animated organs are resampled again for every frame from the full-size source.
"""
from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image

from organs import F, C, outline
from paint import edge

ART = Path(__file__).resolve().parent / 'Art'
BODY_CELL = (512, 768)


def body_cell(col: int, row: int) -> np.ndarray:
    im = Image.open(ART / 'body_source.png').convert('RGBA')
    w, h = BODY_CELL
    return np.array(im.crop((col * w, row * h, (col + 1) * w, (row + 1) * h)))


_ATLAS = None


def _atlas() -> Image.Image:
    global _ATLAS
    if _ATLAS is None:
        _ATLAS = Image.open(ART / 'anatomy_source.png').convert('RGBA')
    return _ATLAS


def source_cell(col: int, row: int, half: str | None = None) -> Image.Image:
    """The organ illustration in a 5x5 atlas cell, cropped to its opaque pixels (optionally one half of a pair)."""
    atlas = _atlas()
    cw, ch = atlas.width / 5, atlas.height / 5
    box = (round(col * cw), round(row * ch), round((col + 1) * cw), round((row + 1) * ch))
    cell = atlas.crop(box)
    if half == 'left':
        cell = cell.crop((0, 0, cell.width // 2, cell.height))
    elif half == 'right':
        cell = cell.crop((cell.width // 2, 0, cell.width, cell.height))
    arr = np.array(cell)
    # Drop stray specks far from the organ (the source has a few) before measuring its bounds.
    mask = keep_large(arr[..., 3] > 40, 300)
    arr[~mask] = 0
    ys, xs = np.nonzero(mask)
    return Image.fromarray(arr, 'RGBA').crop((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))


def pixelate(src: Image.Image, width: int | None = None, height: int | None = None, colors: int = 28) -> np.ndarray:
    """Resample an illustration to pixel art: premultiplied downscale, hard alpha, small palette, dark outline."""
    if width is None:
        width = max(1, round(src.width * height / src.height))
    if height is None:
        height = max(1, round(src.height * width / src.width))
    small = src.convert('RGBa').resize((width, height), Image.LANCZOS).convert('RGBA')
    arr = np.array(small)
    mask = keep_large(arr[..., 3] >= 120)
    rgb = Image.fromarray(np.where(mask[..., None], arr[..., :3], 0).astype(np.uint8), 'RGB')
    pal = rgb.quantize(colors=colors, method=Image.MEDIANCUT, dither=Image.NONE).convert('RGB')
    out = np.zeros((height, width, 4), dtype=np.uint8)
    out[..., :3] = np.array(pal)
    out[..., 3] = np.where(mask, 255, 0)
    # Crisp contour: the edge pixels take the darkest tone of the organ, darkened further.
    ring = edge(mask)
    if mask.any():
        lum = out[..., :3].astype(np.int32).sum(axis=2)
        dark = out[mask][np.argmin(lum[mask])][:3].astype(np.int32)
        out[ring, :3] = (dark * 0.55).astype(np.uint8)
    return out


def keep_large(mask: np.ndarray, minimum: int = 8) -> np.ndarray:
    """Drops specks: connected groups of fewer than `minimum` opaque pixels."""
    seen = np.zeros_like(mask)
    out = np.zeros_like(mask)
    h, w = mask.shape
    for y0, x0 in zip(*np.nonzero(mask)):
        if seen[y0, x0]:
            continue
        stack = [(y0, x0)]
        seen[y0, x0] = True
        group = []
        while stack:
            y, x = stack.pop()
            group.append((y, x))
            for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                ny, nx = y + dy, x + dx
                if 0 <= ny < h and 0 <= nx < w and mask[ny, nx] and not seen[ny, nx]:
                    seen[ny, nx] = True
                    stack.append((ny, nx))
        if len(group) >= minimum:
            for y, x in group:
                out[y, x] = True
    return out


def place(sprite: np.ndarray, offset=(0, 0)) -> np.ndarray:
    """Centre a sprite in a 160x160 frame (shifted by offset)."""
    frame = np.zeros((F, F, 4), dtype=np.uint8)
    h, w = sprite.shape[:2]
    x0 = int(round(C - w / 2 + offset[0]))
    y0 = int(round(C - h / 2 + offset[1]))
    frame[y0:y0 + h, x0:x0 + w] = sprite
    return frame


def pair(col: int, row: int, height: int) -> np.ndarray:
    """A left/right pair for split drawing: each half against the outer edge of its half of the frame."""
    frame = np.zeros((F, F, 4), dtype=np.uint8)
    for side in ('left', 'right'):
        sprite = pixelate(source_cell(col, row, side), height=height)
        h, w = sprite.shape[:2]
        y0 = int(round(C - h / 2))
        x0 = 1 if side == 'left' else F - 1 - w
        frame[y0:y0 + h, x0:x0 + w] = sprite
    return frame


# (atlas cell, target width in art pixels) of every organ. Four art pixels make one canvas unit.
ORGANS = {
    'tongue': ((1, 4), 16),
    'liver': ((3, 2), 86),
    'stomach': ((4, 2), 46),
    'kidneys': ((0, 3), 96),
    'appendix': ((3, 4), 22),
    'nerve': ((2, 3), 34),
    'cyberware': ((3, 3), 30),
    'organ': ((4, 4), 44),
}


def states() -> dict:
    result = {}
    for name, (cell, width) in ORGANS.items():
        src = source_cell(*cell)
        if name == 'kidneys':
            # The source hangs long ureters under the kidneys; in the open belly they read as sticks.
            src = src.crop((0, 0, src.width, round(src.height * 0.6)))
        result[name] = ([place(pixelate(src, width=width))], None)
    # The heart beats: each frame is resampled from the source at its own size.
    heart_src = source_cell(2, 2)
    result['heart'] = ([place(pixelate(heart_src, width=round(54 * k))) for k in (1.0, 0.93, 0.97, 1.0)],
                       [0.12, 0.1, 0.14, 0.5])
    # The lungs breathe: a little taller and wider at full inspiration.
    lung_src = source_cell(1, 2)
    result['lungs'] = ([place(pixelate(lung_src, width=round(118 * kx), height=round(124 * ky)))
                        for kx, ky in ((1.0, 1.0), (1.01, 1.02), (1.02, 1.04), (1.01, 1.02))],
                       [0.7, 0.6, 0.7, 0.6])
    # Head organs are sized to the craniotomy and the skull's orbits (see head.py).
    result['brain'] = ([place(pixelate(source_cell(0, 2), height=28))], None)
    result['eyes'] = ([pair(0, 4, 12)], None)
    result['ears'] = ([pair(2, 4, 16)], None)
    for name in list(result):
        frames, delays = result[name]
        result[name + '-outline'] = (outline(frames), delays)
    return result


def wound_atlas(cell: int = 32) -> np.ndarray:
    """The original 4x3 wound atlas, each mark resampled to a crisp 32x32 cell (same cell layout)."""
    src = Image.open(ART / 'wounds_source.png').convert('RGBA')
    cw, ch = src.width / 4, src.height / 3
    out = np.zeros((3 * cell, 4 * cell, 4), dtype=np.uint8)
    for r in range(3):
        for c in range(4):
            piece = src.crop((round(c * cw), round(r * ch), round((c + 1) * cw), round((r + 1) * ch)))
            small = pixelate(piece, width=cell, height=cell, colors=16)
            out[r * cell:(r + 1) * cell, c * cell:(c + 1) * cell] = small
    return out
