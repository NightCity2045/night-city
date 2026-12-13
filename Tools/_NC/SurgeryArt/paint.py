#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""Small numpy pixel-art toolkit for the surgery field art.

Shapes are built as height fields (a pixel's distance "towards the viewer"), shaded with a fixed top-left light,
quantized onto hand-picked palettes and outlined. Everything is deterministic: the same script always paints the
same pixels.
"""
from __future__ import annotations

import math

import numpy as np
from PIL import Image

LIGHT = np.array([-0.55, -0.62, 0.56])
LIGHT = LIGHT / np.linalg.norm(LIGHT)


def hexrgb(value: str) -> tuple[int, int, int, int]:
    value = value.lstrip('#')
    alpha = int(value[6:8], 16) if len(value) == 8 else 255
    return int(value[0:2], 16), int(value[2:4], 16), int(value[4:6], 16), alpha


def palette(*values: str) -> np.ndarray:
    return np.array([hexrgb(v) for v in values], dtype=np.uint8)


def grid(w: int, h: int) -> tuple[np.ndarray, np.ndarray]:
    ys, xs = np.mgrid[0:h, 0:w].astype(np.float32)
    return xs + 0.5, ys + 0.5


def capsule(w: int, h: int, p0, r0: float, p1, r1: float, flat: float = 1.0) -> np.ndarray:
    """Height of a swept sphere (round cone) from p0 (radius r0) to p1 (radius r1)."""
    xs, ys = grid(w, h)
    ax, ay = p0
    bx, by = p1
    dx, dy = bx - ax, by - ay
    length2 = max(dx * dx + dy * dy, 1e-6)
    t = np.clip(((xs - ax) * dx + (ys - ay) * dy) / length2, 0.0, 1.0)
    px, py = ax + t * dx, ay + t * dy
    radius = r0 + (r1 - r0) * t
    d2 = (xs - px) ** 2 + (ys - py) ** 2
    inside = np.clip(radius ** 2 - d2, 0.0, None)
    return np.sqrt(inside) * flat


def ellipsoid(w: int, h: int, center, rx: float, ry: float, depth: float | None = None) -> np.ndarray:
    xs, ys = grid(w, h)
    cx, cy = center
    q = 1.0 - ((xs - cx) / rx) ** 2 - ((ys - cy) / ry) ** 2
    return np.sqrt(np.clip(q, 0.0, None)) * (depth if depth is not None else min(rx, ry))


def profile_body(w: int, h: int, cx: float, rows: list[tuple[float, float]], depth_scale: float = 0.55,
                 power: float = 0.75) -> np.ndarray:
    """A vertical body segment whose half width follows (y, half_width) control rows."""
    xs, ys = grid(w, h)
    ys_ctrl = np.array([r[0] for r in rows])
    ws_ctrl = np.array([r[1] for r in rows])
    half = np.interp(ys[:, 0], ys_ctrl, ws_ctrl, left=0.0, right=0.0)[:, None]
    inside = (ys >= ys_ctrl[0]) & (ys <= ys_ctrl[-1])
    u = np.clip(1.0 - ((xs - cx) / np.maximum(half, 1e-3)) ** 2, 0.0, None)
    height = np.power(u, power) * half * depth_scale
    return np.where(inside & (half > 0), height, 0.0)


def smooth_max(a: np.ndarray, b: np.ndarray, k: float = 4.0) -> np.ndarray:
    """Soft union of two height fields (a p-norm): never below either, zero stays zero."""
    p = max(1.5, 12.0 / max(k, 0.5))
    return np.power(np.power(np.maximum(a, 0), p) + np.power(np.maximum(b, 0), p), 1.0 / p)


def blur(a: np.ndarray, radius: int = 1, passes: int = 1) -> np.ndarray:
    out = a.astype(np.float32)
    for _ in range(passes):
        padded = np.pad(out, radius, mode='edge')
        acc = np.zeros_like(out)
        n = 0
        for dy in range(-radius, radius + 1):
            for dx in range(-radius, radius + 1):
                acc += padded[radius + dy:radius + dy + out.shape[0], radius + dx:radius + dx + out.shape[1]]
                n += 1
        out = acc / n
    return out


def normals(height: np.ndarray, strength: float = 1.0) -> np.ndarray:
    gy, gx = np.gradient(height)
    n = np.dstack([-gx * strength, -gy * strength, np.ones_like(height)])
    return n / np.linalg.norm(n, axis=2, keepdims=True)


def lambert(height: np.ndarray, strength: float = 1.0, ambient: float = 0.28) -> np.ndarray:
    n = normals(height, strength)
    diffuse = np.clip((n * LIGHT).sum(axis=2), 0.0, 1.0)
    return np.clip(ambient + (1.0 - ambient) * diffuse, 0.0, 1.0)


def bayer(w: int, h: int) -> np.ndarray:
    m = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]], dtype=np.float32) / 16.0 - 0.47
    return np.tile(m, (h // 4 + 1, w // 4 + 1))[:h, :w]


def quantize(light: np.ndarray, colors: np.ndarray, dither: float = 0.0) -> np.ndarray:
    """Maps 0..1 light to palette indices (dark to bright)."""
    h, w = light.shape
    value = light * (len(colors) - 1) + bayer(w, h) * dither
    return np.clip(np.rint(value), 0, len(colors) - 1).astype(np.int32)


def colorize(index: np.ndarray, colors: np.ndarray, mask: np.ndarray) -> np.ndarray:
    out = np.zeros(index.shape + (4,), dtype=np.uint8)
    out[mask] = colors[index[mask]]
    return out


def shift(mask: np.ndarray, dx: int, dy: int) -> np.ndarray:
    out = np.zeros_like(mask)
    h, w = mask.shape
    xs0, xs1 = max(0, dx), min(w, w + dx)
    ys0, ys1 = max(0, dy), min(h, h + dy)
    out[ys0:ys1, xs0:xs1] = mask[ys0 - dy:ys1 - dy, xs0 - dx:xs1 - dx]
    return out


def edge(mask: np.ndarray, diagonal: bool = False) -> np.ndarray:
    """Pixels of mask that touch a pixel outside it."""
    outside = ~mask
    touch = shift(outside, 1, 0) | shift(outside, -1, 0) | shift(outside, 0, 1) | shift(outside, 0, -1)
    if diagonal:
        touch |= shift(outside, 1, 1) | shift(outside, -1, -1) | shift(outside, 1, -1) | shift(outside, -1, 1)
    return mask & touch


def dilate(mask: np.ndarray, steps: int = 1, diagonal: bool = False) -> np.ndarray:
    out = mask.copy()
    for _ in range(steps):
        grown = out | shift(out, 1, 0) | shift(out, -1, 0) | shift(out, 0, 1) | shift(out, 0, -1)
        if diagonal:
            grown |= shift(out, 1, 1) | shift(out, -1, -1) | shift(out, 1, -1) | shift(out, -1, 1)
        out = grown
    return out


def erode(mask: np.ndarray, steps: int = 1) -> np.ndarray:
    return ~dilate(~mask, steps)


def crease(height: np.ndarray, threshold: float) -> np.ndarray:
    """Internal contour where neighbouring heights jump (one part in front of another)."""
    gy, gx = np.gradient(height)
    return np.hypot(gx, gy) > threshold


def put(img: np.ndarray, mask: np.ndarray, color) -> None:
    rgba = np.array(hexrgb(color) if isinstance(color, str) else color, dtype=np.uint8)
    img[mask] = rgba


def over(dst: np.ndarray, src: np.ndarray) -> np.ndarray:
    a = src[..., 3:4].astype(np.float32) / 255.0
    out = dst.astype(np.float32)
    out[..., :3] = src[..., :3] * a + out[..., :3] * (1 - a)
    out[..., 3:4] = np.maximum(out[..., 3:4], src[..., 3:4])
    return out.astype(np.uint8)


def line_mask(w: int, h: int, points, width: float = 1.0) -> np.ndarray:
    """Polyline as a mask (pixel-art thin when width <= 1)."""
    mask = np.zeros((h, w), dtype=bool)
    xs, ys = grid(w, h)
    for (ax, ay), (bx, by) in zip(points, points[1:]):
        dx, dy = bx - ax, by - ay
        length2 = max(dx * dx + dy * dy, 1e-6)
        t = np.clip(((xs - ax) * dx + (ys - ay) * dy) / length2, 0.0, 1.0)
        d = np.hypot(xs - (ax + t * dx), ys - (ay + t * dy))
        mask |= d <= width * 0.5 + 0.35
    return mask


def bezier(p0, p1, p2, steps: int = 24):
    pts = []
    for i in range(steps + 1):
        t = i / steps
        x = (1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * p1[0] + t * t * p2[0]
        y = (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * p1[1] + t * t * p2[1]
        pts.append((x, y))
    return pts


def noise(w: int, h: int, seed: int, scale: int = 4) -> np.ndarray:
    rng = np.random.default_rng(seed)
    small = rng.random((h // scale + 2, w // scale + 2)).astype(np.float32)
    big = np.kron(small, np.ones((scale, scale), dtype=np.float32))[:h, :w]
    return blur(big, 1, max(1, scale // 2))


def save(arr: np.ndarray, path) -> None:
    Image.fromarray(arr, 'RGBA').save(path)


def to_image(arr: np.ndarray) -> Image.Image:
    return Image.fromarray(arr, 'RGBA')


def mirror_x(arr: np.ndarray, cx: float) -> np.ndarray:
    """Mirror an array horizontally around column centre cx (in pixel units of the full canvas)."""
    w = arr.shape[1]
    out = np.zeros_like(arr)
    for x in range(w):
        src = int(round(2 * cx - x - 1))
        if 0 <= src < w:
            out[:, x] = arr[:, src]
    return out


def outline_rgba(arr: np.ndarray, color: str, diagonal: bool = False) -> np.ndarray:
    mask = arr[..., 3] > 0
    ring = dilate(mask, 1, diagonal) & ~mask
    out = arr.copy()
    put(out, ring, color)
    return out


def clamp_angle(a: float) -> float:
    return math.atan2(math.sin(a), math.cos(a))


def poly_mask(w: int, h: int, points) -> np.ndarray:
    from PIL import ImageDraw
    image = Image.new('L', (w, h), 0)
    ImageDraw.Draw(image).polygon([tuple(p) for p in points], fill=255)
    return np.array(image) > 0


def poly_height(w: int, h: int, points, depth: float, softness: int = 3) -> np.ndarray:
    """A filled polygon puffed into a rounded height field."""
    mask = poly_mask(w, h, points)
    soft = blur(mask.astype(np.float32), softness, 3)
    return np.where(mask, np.sqrt(np.clip(soft, 0, 1)) * depth, 0.0)
