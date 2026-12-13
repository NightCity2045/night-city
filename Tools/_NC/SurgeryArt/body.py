#!/usr/bin/env python3
# SPDX-License-Identifier: CC0-1.0
"""Shared body geometry for the surgery field.

The canvas is 512x768 art pixels: four art pixels per unit of the 128x192 surgical canvas in freeform.yml, so every
zone rectangle in the prototype maps to the same pixels here (multiply by SCALE). The patient faces the viewer: the
patient's right side is on the viewer's left.

Geometry below is authored in canvas units (0..128 x 0..192) and scaled on use, which keeps it readable next to the
zone rectangles of the prototype.
"""
from __future__ import annotations

from dataclasses import dataclass

import numpy as np

from paint import capsule, ellipsoid, profile_body, smooth_max

SCALE = 4
W, H = 128 * SCALE, 192 * SCALE
CX = W / 2


def s(p):
    return p[0] * SCALE, p[1] * SCALE


@dataclass
class Joints:
    shoulder: tuple
    elbow: tuple
    forearm: tuple
    wrist: tuple
    palm: tuple
    knuckle: tuple
    thumb0: tuple
    thumb1: tuple
    hip: tuple
    knee: tuple
    calf: tuple
    ankle: tuple
    heel: tuple
    toe: tuple


# Viewer-left limbs (the patient's right), canvas units. The other side mirrors around the centre line.
RIGHT_UNITS = Joints(
    shoulder=(45.5, 41.0), elbow=(37.6, 69.0), forearm=(33.6, 79.0), wrist=(29.0, 89.0),
    palm=(25.6, 96.5), knuckle=(23.2, 103.0), thumb0=(29.6, 94.5), thumb1=(30.6, 101.0),
    hip=(53.5, 108.0), knee=(49.6, 136.0), calf=(48.6, 146.0), ankle=(46.6, 163.0),
    heel=(46.2, 168.0), toe=(40.0, 181.0))


def joints(right: bool) -> Joints:
    j = Joints(**{k: s(v) for k, v in RIGHT_UNITS.__dict__.items()})
    if right:
        return j
    return Joints(**{k: mirror(v) for k, v in j.__dict__.items()})


RIGHT = joints(True)


def mirror(p):
    return 2 * CX - p[0], p[1]


def rows(units):
    return [(y * SCALE, w * SCALE) for y, w in units]


TORSO_ROWS = rows([
    (28, 6.5), (31, 7.5), (33, 11), (35, 15), (37, 20), (40, 22), (44, 21.5), (48, 20), (56, 17), (60, 15.3),
    (66, 12.6), (72, 11.6), (78, 13), (84, 14.3), (90, 16), (96, 17.8), (104, 18.7), (108, 17.5), (111, 10),
    (113, 4)])
HEAD_ROWS = rows([(1.5, 4), (3.5, 7), (7, 8.6), (13, 9.2), (19, 9.2), (23, 8.2), (26.5, 6.6), (29, 5.6),
                  (30.5, 3)])
NECK_ROWS = rows([(24, 5), (28, 5.8), (33, 7)])


@dataclass
class Body:
    height: np.ndarray       # combined height field (with muscle relief)
    base: np.ndarray         # height field without relief (for masks)
    mask: np.ndarray
    parts: dict              # name -> height field
    limbs: dict              # name -> mask


def U(v: float) -> float:
    return v * SCALE


def lerp(a, b, t):
    return a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t


def limb_parts(j: Joints, prefix: str, sign: float) -> dict:
    parts = {}
    upper = np.maximum(capsule(W, H, j.shoulder, U(6.2), j.elbow, U(4.0)),
                       capsule(W, H, lerp(j.shoulder, j.elbow, 0.35), U(5.0), j.elbow, U(3.8)))
    parts[prefix + 'upperarm'] = upper
    parts[prefix + 'forearm'] = np.maximum(capsule(W, H, j.elbow, U(4.0), j.forearm, U(3.9)),
                                           capsule(W, H, j.forearm, U(3.9), j.wrist, U(2.6)))
    hand = capsule(W, H, j.wrist, U(2.8), j.palm, U(3.5), flat=0.55)
    hand = np.maximum(hand, capsule(W, H, j.palm, U(3.5), j.knuckle, U(3.3), flat=0.5))
    # Four fingers fanning slightly, then the thumb.
    for i, (spread, length, radius) in enumerate([(-2.4, 5.6, 0.8), (-0.8, 6.6, 0.85), (0.8, 6.3, 0.85),
                                                  (2.2, 5.0, 0.75)]):
        base = (j.knuckle[0] + U(spread) * sign * 0.55, j.knuckle[1] - U(0.4))
        direction = (j.knuckle[0] - j.palm[0], j.knuckle[1] - j.palm[1])
        norm = (direction[0] ** 2 + direction[1] ** 2) ** 0.5
        tip = (base[0] + direction[0] / norm * U(length) + U(spread) * sign * 0.25,
               base[1] + direction[1] / norm * U(length))
        hand = np.maximum(hand, capsule(W, H, base, U(radius), tip, U(radius * 0.8), flat=0.6))
    hand = np.maximum(hand, capsule(W, H, j.thumb0, U(1.5), j.thumb1, U(1.0), flat=0.65))
    parts[prefix + 'hand'] = hand
    parts[prefix + 'thigh'] = np.maximum(capsule(W, H, j.hip, U(9.0), j.knee, U(4.8)),
                                         capsule(W, H, (j.hip[0] + U(1) * sign, j.hip[1] + U(9)), U(7.8),
                                                 j.knee, U(4.5)))
    parts[prefix + 'shin'] = np.maximum(capsule(W, H, j.knee, U(4.8), j.calf, U(5.0)),
                                        capsule(W, H, j.calf, U(5.0), j.ankle, U(3.0)))
    foot = capsule(W, H, j.ankle, U(3.2), j.heel, U(3.7), flat=0.8)
    foot = np.maximum(foot, capsule(W, H, j.heel, U(3.7), j.toe, U(4.3), flat=0.55))
    # Toes as small bumps along the front edge.
    for k, off in enumerate((-2.6, -1.2, 0.0, 1.2, 2.3)):
        toe = (j.toe[0] + U(off) * 0.9, j.toe[1] + U(2.2) - abs(off) * U(0.35))
        foot = np.maximum(foot, ellipsoid(W, H, toe, U(0.75 if k else 1.0), U(1.1), U(1.2)))
    parts[prefix + 'foot'] = foot
    return parts


_YS, _XS = np.mgrid[0:H, 0:W].astype(np.float32)


def bump(center, rx, ry, amount):
    """A soft, round muscle belly (gaussian falloff, no hard rim)."""
    cx, cy = s(center)
    q = ((_XS + 0.5 - cx) / U(rx)) ** 2 + ((_YS + 0.5 - cy) / U(ry)) ** 2
    return U(amount) * np.exp(-q * 2.0)


def relief(sign_parts: dict) -> np.ndarray:
    """Muscle bellies and bony landmarks: small height bumps that give the shading its anatomy."""
    r = np.zeros((H, W), dtype=np.float32)
    left = lambda c: (128 - c[0], c[1])
    for mirror_side in (False, True):
        f = left if mirror_side else (lambda c: c)
        bumps = [
            ((56.5, 42.5), 7.2, 5.2, 1.3),    # pectoralis
            ((47.5, 38.5), 4.4, 5.5, 1.1),    # deltoid
            ((44.5, 50.0), 2.8, 6.5, 0.9),    # biceps
            ((47.5, 51.0), 1.6, 5.0, 0.5),    # triceps edge
            ((38.5, 67.0), 2.9, 5.5, 0.8),    # forearm flexors
            ((50.5, 52.5), 2.2, 6.0, 0.6),    # serratus/lat
            ((60.3, 55.5), 3.0, 2.4, 0.55),   # rectus abdominis segments
            ((60.3, 62.0), 3.0, 2.5, 0.55),
            ((60.4, 68.6), 2.9, 2.6, 0.5),
            ((60.6, 77.0), 2.8, 4.4, 0.45),
            ((52.5, 66.0), 3.0, 8.0, 0.55),   # external oblique
            ((55.0, 118.0), 4.2, 9.5, 1.0),   # vastus / rectus femoris
            ((58.5, 125.0), 2.6, 5.0, 0.7),   # vastus medialis
            ((51.0, 116.0), 2.4, 9.0, 0.5),   # vastus lateralis
            ((53.0, 134.5), 2.4, 2.0, 0.7),   # patella
            ((51.0, 145.0), 3.2, 6.0, 0.7),   # gastrocnemius
            ((54.6, 147.0), 1.3, 7.5, 0.4),   # tibialis
            ((58.5, 34.5), 4.0, 1.0, 0.5),    # clavicle
            ((61.0, 27.0), 1.6, 4.0, 0.5),    # sternocleidomastoid
        ]
        for c, rx, ry, a in bumps:
            r = np.maximum(r, bump(f(c), rx, ry, a)) if False else r + bump(f(c), rx, ry, a)
    # Face: brow ridge, nose, lips, cheekbones, chin; orbits as shallow hollows.
    face = [((64, 9.3), 6.5, 1.2, 0.8), ((64, 13.6), 1.0, 3.2, 1.0), ((64, 19.6), 2.4, 0.8, 0.5),
            ((64, 21.2), 2.0, 0.7, 0.35), ((59.2, 15.0), 2.2, 1.6, 0.45), ((68.8, 15.0), 2.2, 1.6, 0.45),
            ((64, 24.2), 2.4, 1.4, 0.5)]
    for c, rx, ry, a in face:
        r += bump(c, rx, ry, a)
    for c in ((60.2, 11.6), (67.8, 11.6)):
        r -= bump(c, 2.1, 1.3, 0.6)
    return r


def build() -> Body:
    head = profile_body(W, H, CX, HEAD_ROWS, depth_scale=0.85, power=0.6)
    neck = profile_body(W, H, CX, NECK_ROWS, depth_scale=0.8, power=0.7)
    torso = profile_body(W, H, CX, TORSO_ROWS, depth_scale=0.48, power=0.7)
    core = smooth_max(smooth_max(head, neck, 5.0), torso, 6.0)
    parts = {'head': head, 'neck': neck, 'torso': torso}
    parts.update(limb_parts(joints(True), 'r_', 1.0))
    parts.update(limb_parts(joints(False), 'l_', -1.0))
    base = core.copy()
    limbs = {}
    for name, part in parts.items():
        if name in ('head', 'neck', 'torso'):
            continue
        if name.endswith('upperarm') or name.endswith('thigh'):
            base = smooth_max(base, part, 3.0)
        else:
            base = np.maximum(base, part)
        limbs[name] = part > 0.0
    mask = base > 0.5
    height = np.where(mask, base + relief(parts), 0.0)
    return Body(height=height, base=base, mask=mask, parts=parts, limbs=limbs)
