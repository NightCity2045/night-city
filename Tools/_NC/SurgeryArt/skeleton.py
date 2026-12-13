#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""The skeleton layer, registered to the same 512x768 canvas as the body."""
from __future__ import annotations

import numpy as np

import body as B
from paint import (poly_height, bezier, blur, capsule, colorize, crease, dilate, edge, ellipsoid, lambert, line_mask, palette,
                   put, quantize)

W, H = B.W, B.H
U = B.U
S = B.s

BONE = palette('#5e4a33', '#85704f', '#a99470', '#c8b48f', '#ddcca8', '#ede0c2', '#f8f0dc')
BONE_LINE = '#2c2116'
CARTILAGE = palette('#5d6f78', '#7f939c', '#a3b6bc', '#c4d3d6', '#dde8e8')
HOLE = '#1a0d0b'


def polyline_height(points, radius0, radius1=None):
    radius1 = radius0 if radius1 is None else radius1
    h = np.zeros((H, W), dtype=np.float32)
    n = len(points) - 1
    for i, (a, b) in enumerate(zip(points, points[1:])):
        r0 = radius0 + (radius1 - radius0) * i / n
        r1 = radius0 + (radius1 - radius0) * (i + 1) / n
        h = np.maximum(h, capsule(W, H, a, r0, b, r1))
    return h


class Layer:
    """Accumulates bones as separate height fields so overlaps keep a contour."""

    def __init__(self):
        self.height = np.zeros((H, W), dtype=np.float32)
        self.id = np.zeros((H, W), dtype=np.int32)
        self.kind = np.zeros((H, W), dtype=np.int32)   # 0 bone, 1 cartilage
        self.count = 0

    def add(self, h, z=0.0, cartilage=False):
        self.count += 1
        lifted = np.where(h > 0, h + z, 0)
        win = lifted > self.height
        self.height = np.where(win, lifted, self.height)
        self.id = np.where(win, self.count, self.id)
        self.kind = np.where(win, 1 if cartilage else 0, self.kind)


def skull(layer: Layer):
    cranium = ellipsoid(W, H, S((64, 9.8)), U(9.6), U(9.6), U(8))
    face = ellipsoid(W, H, S((64, 16.5)), U(7.6), U(6.2), U(6))
    jaw = np.maximum(capsule(W, H, S((58.6, 18.5)), U(2.2), S((61.5, 24.6)), U(2.0)),
                     capsule(W, H, S((69.4, 18.5)), U(2.2), S((66.5, 24.6)), U(2.0)))
    jaw = np.maximum(jaw, capsule(W, H, S((61.5, 24.6)), U(2.0), S((66.5, 24.6)), U(2.0)))
    layer.add(np.maximum(cranium, face))
    layer.add(jaw, z=U(0.4))


def skull_details(img, mask):
    """Orbits, nose, teeth and sutures painted over the shaded skull."""
    holes = np.zeros((H, W), dtype=bool)
    for cx in (60.0, 68.0):
        holes |= ellipsoid(W, H, S((cx, 12.3)), U(2.5), U(2.1), 1.0) > 0
    nose = np.zeros((H, W), dtype=bool)
    ys, xs = np.mgrid[0:H, 0:W]
    nose |= (ys > U(14.2)) & (ys < U(17.6)) & (np.abs(xs - B.CX) < (ys - U(14.0)) * 0.45)
    holes |= nose
    put(img, holes & mask, HOLE)
    rim = dilate(holes, 1) & ~holes & mask
    put(img, rim, BONE[1])
    # Teeth: a row of small blocks with dark gaps on the upper and lower jaw.
    for row, y in ((0, 19.4), (1, 21.2)):
        put(img, line_mask(W, H, [S((60.6, y)), S((67.4, y))], U(1.4)) & mask, BONE[6])
        for k in range(9):
            x = 60.8 + k * 0.82
            put(img, line_mask(W, H, [S((x, y - 0.6)), S((x, y + 0.6))], 1) & mask, BONE[2])
    put(img, line_mask(W, H, [S((60.4, 20.3)), S((67.6, 20.3))], 1) & mask, HOLE)
    # Cheekbones and a coronal suture.
    for pts in (bezier((55.6, 15.0), (57.8, 14.6), (59.6, 15.6), 8), bezier((72.4, 15.0), (70.2, 14.6), (68.4, 15.6), 8),
                bezier((56.0, 4.8), (64.0, 2.4), (72.0, 4.8), 16)):
        put(img, line_mask(W, H, [S(p) for p in pts], 1) & mask, BONE[2])


def spine(layer: Layer):
    y = 25.8
    while y < 84.0:
        if y < 31:
            w, h = 2.0, 1.3
        elif y < 63:
            w, h = 2.4, 1.9
        else:
            w, h = 3.3, 2.5
        body = ellipsoid(W, H, S((64, y + h / 2)), U(w), U(h * 0.5), U(1.6))
        body = np.maximum(body, ellipsoid(W, H, S((64, y + h / 2)), U(w * 1.45), U(h * 0.22), U(1.0)))
        layer.add(body, z=-U(1.0))
        y += h + 0.3


def ribs(layer: Layer):
    torso = dict((y, w) for y, w in [(33, 15.5), (36, 17.0), (39, 17.6), (42, 17.8), (45, 17.6), (48, 17.2),
                                      (51, 16.6), (54, 15.8), (57, 15.0), (60, 14.4)])
    sternum_bottom = 51.5
    for i, (y, w) in enumerate(sorted(torso.items())):
        tip = (64 - w, y + 5.5 + i * 0.25)
        arc = bezier((62.4, y + 0.4), (64 - w * 0.75, y - 1.3), tip, 18)
        thick = 0.95 if i < 9 else 0.8
        for side in (1, -1):
            pts = [S(p) if side == 1 else B.mirror(S(p)) for p in arc]
            layer.add(polyline_height(pts, U(thick), U(thick * 0.85)), z=-U(0.4))
        if i < 7:
            # Costal cartilage curving back to the sternum.
            end_y = 35.0 + i * 2.4 if i < 6 else sternum_bottom
            cart = bezier(tip, (64 - w * 0.55, tip[1] + 2.2), (62.6, end_y), 12)
            for side in (1, -1):
                pts = [S(p) if side == 1 else B.mirror(S(p)) for p in cart]
                layer.add(polyline_height(pts, U(0.5)), z=-U(0.6), cartilage=True)
        elif i < 9:
            cart = bezier(tip, (64 - w * 0.62, tip[1] + 2.6), (58.0 + (i - 7) * 1.2, 54.5 + (i - 7) * 1.5), 10)
            for side in (1, -1):
                pts = [S(p) if side == 1 else B.mirror(S(p)) for p in cart]
                layer.add(polyline_height(pts, U(0.45)), z=-U(0.6), cartilage=True)
    sternum = np.maximum(capsule(W, H, S((64, 33.6)), U(2.4), S((64, 36.0)), U(2.0)),
                         capsule(W, H, S((64, 36.0)), U(1.5), S((64, sternum_bottom)), U(1.3)))
    sternum = np.maximum(sternum, capsule(W, H, S((64, sternum_bottom)), U(0.8), S((64, 54.0)), U(0.4)))
    layer.add(sternum, z=U(0.6))


def clavicles(layer: Layer):
    arc = bezier((62.2, 32.8), (55.5, 31.0), (47.6, 33.6), 14)
    for side in (1, -1):
        pts = [S(p) if side == 1 else B.mirror(S(p)) for p in arc]
        layer.add(polyline_height(pts, U(0.95), U(1.15)), z=U(0.5))


def pelvis(layer: Layer):
    for side in (1, -1):
        f = (lambda p: S(p)) if side == 1 else (lambda p: B.mirror(S(p)))
        wing = [(61.0, 92.5), (59.0, 96.5), (55.0, 97.5), (51.2, 95.2), (47.4, 90.8), (46.8, 86.8), (49.0, 84.0),
                (53.0, 83.2), (57.2, 84.4), (60.2, 87.2)]
        layer.add(poly_height(W, H, [f(p) for p in wing], U(2.6), 4), z=-U(0.8))
        ring = np.maximum(capsule(W, H, f((55.8, 96.6)), U(1.9), f((60.4, 103.0)), U(1.4)),
                          capsule(W, H, f((60.4, 103.0)), U(1.4), f((63.2, 103.4)), U(1.25)))
        ring = np.maximum(ring, capsule(W, H, f((55.2, 99.6)), U(1.5), f((58.6, 105.8)), U(1.3)))
        ring = np.maximum(ring, capsule(W, H, f((58.6, 105.8)), U(1.3), f((62.6, 104.8)), U(1.1)))
        layer.add(ring)
        # Acetabulum: the socket the femoral head sits in.
        layer.add(ellipsoid(W, H, f((55.2, 101.0)), U(2.2), U(2.2), U(2.4)), z=-U(0.4))
    sacrum = [(60.4, 87.8), (67.6, 87.8), (66.6, 94.0), (64.8, 98.6), (63.2, 98.6), (61.4, 94.0)]
    layer.add(poly_height(W, H, [S(p) for p in sacrum], U(2.2), 3), z=-U(0.2))


def pelvis_details(img, mask):
    for side in (1, -1):
        f = (lambda p: S(p)) if side == 1 else (lambda p: B.mirror(S(p)))
        hole = ellipsoid(W, H, f((59.2, 101.6)), U(1.5), U(1.3), 1.0) > 0
        put(img, hole & mask, HOLE)
        put(img, line_mask(W, H, [f((47.8, 88.0)), f((52.0, 84.6)), f((58.0, 85.2))], 1) & mask, BONE[5])
    for k in range(4):
        put(img, line_mask(W, H, [S((62.6, 89.0 + k * 2.0)), S((65.4, 89.0 + k * 2.0))], 1) & mask, BONE[2])


def long_bone(layer: Layer, a, b, r, head_a=None, head_b=None, z=0.0):
    h = capsule(W, H, a, r, b, r * 0.92)
    if head_a:
        h = np.maximum(h, ellipsoid(W, H, a, head_a, head_a, head_a))
    if head_b:
        h = np.maximum(h, ellipsoid(W, H, b, head_b, head_b * 0.8, head_b))
    layer.add(h, z=z)


def arm(layer: Layer, j: B.Joints, sign: float):
    long_bone(layer, j.shoulder, j.elbow, U(1.2), head_a=U(2.3), head_b=U(1.8))
    offset = U(1.0) * sign
    long_bone(layer, (j.elbow[0] - offset * 0.6, j.elbow[1] + U(1.2)), (j.wrist[0] - offset, j.wrist[1]), U(0.7),
              head_a=U(1.0), z=-U(0.2))
    long_bone(layer, (j.elbow[0] + offset * 0.6, j.elbow[1] + U(1.4)), (j.wrist[0] + offset * 0.6, j.wrist[1]),
              U(0.6), head_b=U(1.0))
    # Carpals.
    for k in range(4):
        c = (j.wrist[0] + (k - 1.5) * U(0.9) * sign * 0.6 - U(0.4), j.wrist[1] + U(1.6) + (k % 2) * U(0.8))
        layer.add(ellipsoid(W, H, c, U(0.7), U(0.6), U(0.7)), z=U(0.1))
    # Metacarpals and fingers, following the body's finger fan.
    direction = (j.knuckle[0] - j.palm[0], j.knuckle[1] - j.palm[1])
    norm = (direction[0] ** 2 + direction[1] ** 2) ** 0.5
    dx, dy = direction[0] / norm, direction[1] / norm
    for spread, length in [(-2.4, 5.6), (-0.8, 6.6), (0.8, 6.3), (2.2, 5.0)]:
        base = (j.knuckle[0] + U(spread) * sign * 0.55, j.knuckle[1] - U(0.4))
        meta0 = (j.wrist[0] + U(spread) * sign * 0.25, j.wrist[1] + U(3.0))
        layer.add(capsule(W, H, meta0, U(0.42), base, U(0.38)))
        tip = (base[0] + dx * U(length - 0.8) + U(spread) * sign * 0.25, base[1] + dy * U(length - 0.8))
        p1 = (base[0] + (tip[0] - base[0]) * 0.45, base[1] + (tip[1] - base[1]) * 0.45)
        p2 = (base[0] + (tip[0] - base[0]) * 0.78, base[1] + (tip[1] - base[1]) * 0.78)
        for a, b in ((base, p1), (p1, p2), (p2, tip)):
            layer.add(capsule(W, H, a, U(0.36), b, U(0.32)), z=U(0.1))
    layer.add(capsule(W, H, (j.wrist[0] + U(1.2) * -sign * -1, j.wrist[1] + U(1.8)), U(0.45), j.thumb0, U(0.4)))
    layer.add(capsule(W, H, j.thumb0, U(0.4), j.thumb1, U(0.32)), z=U(0.1))


def leg(layer: Layer, j: B.Joints, sign: float):
    head = (j.hip[0] + U(2.0) * sign, j.hip[1] - U(0.6))
    long_bone(layer, head, (j.hip[0] - U(0.6) * sign, j.hip[1] + U(3.0)), U(1.0), head_a=U(1.9))
    long_bone(layer, (j.hip[0] - U(1.4) * sign, j.hip[1] + U(2.4)), j.knee, U(1.3), head_b=U(2.3))
    layer.add(ellipsoid(W, H, (j.knee[0], j.knee[1] + U(0.6)), U(1.5), U(1.7), U(1.8)), z=U(1.0))   # patella
    long_bone(layer, (j.knee[0] + U(0.3) * sign, j.knee[1] + U(1.8)), (j.ankle[0] + U(0.6) * sign, j.ankle[1]),
              U(1.15), head_a=U(2.0), head_b=U(1.2))
    long_bone(layer, (j.knee[0] - U(2.0) * sign, j.knee[1] + U(2.4)), (j.ankle[0] - U(1.8) * sign, j.ankle[1] + U(0.4)),
              U(0.55), head_b=U(0.9), z=-U(0.3))
    # Tarsals, metatarsals and toes.
    layer.add(ellipsoid(W, H, (j.heel[0], j.heel[1] + U(0.6)), U(2.4), U(1.8), U(1.6)))
    for k, off in enumerate((-2.6, -1.2, 0.0, 1.2, 2.3)):
        base = (j.heel[0] + U(off) * 0.55, j.heel[1] + U(2.0))
        toe = (j.toe[0] + U(off) * 0.9, j.toe[1] + U(2.2) - abs(off) * U(0.35))
        layer.add(capsule(W, H, base, U(0.5 if k else 0.62), toe, U(0.38 if k else 0.5)), z=U(0.1))


def skeleton() -> np.ndarray:
    layer = Layer()
    spine(layer)
    pelvis(layer)
    ribs(layer)
    clavicles(layer)
    skull(layer)
    arm(layer, B.joints(True), 1.0)
    arm(layer, B.joints(False), -1.0)
    leg(layer, B.joints(True), 1.0)
    leg(layer, B.joints(False), -1.0)

    mask = layer.height > 0.4
    light = lambert(blur(layer.height, 1, 1), 1.1, 0.25)
    bone_idx = quantize(light, BONE, dither=0.3)
    img = colorize(bone_idx, BONE, mask & (layer.kind == 0))
    cart_idx = quantize(light, CARTILAGE, dither=0.3)
    cart = colorize(cart_idx, CARTILAGE, mask & (layer.kind == 1))
    img[layer.kind == 1] = cart[layer.kind == 1]

    # Contours: the silhouette and every boundary between two different bones.
    contour = edge(mask)
    ids = layer.id
    boundary = np.zeros_like(mask)
    for dx, dy in ((1, 0), (0, 1)):
        shifted = np.roll(np.roll(ids, dy, axis=0), dx, axis=1)
        sh = np.roll(np.roll(layer.height, dy, axis=0), dx, axis=1)
        boundary |= (ids != shifted) & (shifted > 0) & (ids > 0) & (layer.height < sh - U(0.25))
    put(img, (contour | boundary) & mask, BONE_LINE)
    skull_details(img, mask)
    pelvis_details(img, mask)
    return img
