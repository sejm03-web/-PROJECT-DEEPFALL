"""DEEPFALL's own person (0.12.3): skeleton, body, head and hands. Run with:

blender --background --factory-startup --python people.py -- [picture.png]
"""
import os
import sys
import time

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from sculpt import *  # noqa: E402,F403
from build import SHOULDER, hers  # noqa: E402

# ------------------------------------------------------------------ Skeleton

SPINE = -0.04
JOINTS = {
    "spine_01": (None, (0, 0.865, SPINE)),
    "spine_02": ("spine_01", (0, 1.02, SPINE)),
    "spine_03": ("spine_02", (0, 1.16, SPINE)),
    "spine_04": ("spine_03", (0, 1.30, SPINE - 0.005)),
    "neck": ("spine_04", (0, 1.445, SPINE - 0.005)),
    "head": ("neck", (0, 1.55, SPINE + 0.02)),
}
FINGERS = {
    # name: (across the hand, knuckle from the wrist, height, three lengths, thickness)
    "index": (0.036, 0.099, 0.004, (0.043, 0.027, 0.023), 0.0098),
    "middle": (0.012, 0.103, 0.006, (0.046, 0.031, 0.024), 0.0101),
    "ring": (-0.012, 0.099, 0.004, (0.043, 0.029, 0.023), 0.0095),
    "pinky": (-0.034, 0.090, 0.000, (0.034, 0.022, 0.020), 0.0083),
}
SPREAD = {"index": 0.05, "middle": 0.0, "ring": -0.05, "pinky": -0.13}
WRIST = np.array((0.782, 1.385, SPINE))
THUMB = [(0.026, -0.008, 0.024), (0.066, -0.026, 0.056), (0.096, -0.036, 0.074), (0.120, -0.043, 0.085)]


def finger(name):
    across, out, up, lengths, _ = FINGERS[name]
    at = [WRIST + (out, up, across)]
    for i, length in enumerate(lengths):
        dip = 0.06 + 0.1 * i
        at.append(at[-1] + np.array((np.cos(dip), -np.sin(dip), SPREAD[name])) * length)
    return at


def side_joints(end, s):
    def m(p):
        return (p[0] * s, p[1], p[2])
    made = {
        "shoulder" + end: ("spine_04", m((0.035, 1.42, SPINE))),
        "upperarm" + end: ("shoulder" + end, m((0.205, 1.385, SPINE - 0.005))),
        "forearm" + end: ("upperarm" + end, m((0.495, 1.385, SPINE - 0.008))),
        "hand" + end: ("forearm" + end, m(WRIST)),
        "upperleg" + end: ("spine_01", m((0.098, 0.835, SPINE))),
        "shin" + end: ("upperleg" + end, m((0.106, 0.455, SPINE + 0.008))),
        "foot" + end: ("shin" + end, m((0.110, 0.095, SPINE - 0.012))),
        "toes" + end: ("foot" + end, m((0.118, 0.022, SPINE + 0.095))),
    }
    for name in FINGERS:
        at = finger(name)
        for i in range(3):
            made[f"{name}_0{i + 1}{end}"] = (f"{name}_0{i}{end}" if i else "hand" + end, m(at[i]))
    for i in range(3):
        made[f"thumb_0{i + 1}{end}"] = (f"thumb_0{i}{end}" if i else "hand" + end, m(WRIST + THUMB[i]))
    return made


JOINTS.update(side_joints("_l", -1))
JOINTS.update(side_joints("_r", 1))


def J(name):
    return np.array(JOINTS[name][1], float)


# ------------------------------------------------------------------ Which bones move each place

def bones():
    """Each bone as a line with a thickness, for sharing out the skin."""
    lines = {
        "spine_01": (J("spine_01") - (0, 0.05, 0), J("spine_02"), 0.12), "spine_02": (J("spine_02"), J("spine_03"), 0.12), "spine_03": (J("spine_03"), J("spine_04"), 0.13),
        "spine_04": (J("spine_04"), J("neck") - (0, 0.03, 0), 0.13), "neck": (J("neck"), J("head"), 0.058), "head": (J("head") + (0, 0.03, 0.01), J("head") + (0, 0.15, 0.01), 0.085),
    }
    for e, s in (("_l", -1), ("_r", 1)):
        lines["shoulder" + e] = (J("shoulder" + e) + (s * 0.07, -0.02, 0), J("upperarm" + e) - (s * 0.02, 0, 0), 0.06)
        lines["upperarm" + e] = (J("upperarm" + e) + (s * 0.02, 0, 0), J("forearm" + e), 0.05)
        lines["forearm" + e] = (J("forearm" + e), J("hand" + e) - (s * 0.006, 0, 0), 0.04)
        lines["hand" + e] = (J("hand" + e) + (s * 0.006, 0, 0), J("middle_01" + e) - (s * 0.012, 0, 0), 0.036)
        lines["upperleg" + e] = (J("upperleg" + e) - (0, 0.03, 0), J("shin" + e), 0.075)
        lines["shin" + e] = (J("shin" + e), J("foot" + e), 0.05)
        lines["foot" + e] = (J("foot" + e), J("toes" + e) - (0, -0.01, 0.01), 0.04)
        lines["toes" + e] = (J("toes" + e), J("toes" + e) + (0, 0, 0.06), 0.03)
        for name in FINGERS:
            at = [p * (s, 1, 1) for p in finger(name)]
            for i in range(3):
                lines[f"{name}_0{i + 1}{e}"] = (at[i], at[i + 1], FINGERS[name][4])
        at = [(WRIST + t) * (s, 1, 1) for t in THUMB]
        for i in range(3):
            lines[f"thumb_0{i + 1}{e}"] = (at[i], at[i + 1], (0.017, 0.0125, 0.0115)[i])
    return lines


BONES = bones()


def weigh(points, only=None, soft=1.0):
    points = np.asarray(points, float)
    names = [n for n in BONES if only is None or only(n)]
    near = []
    for name in names:
        a, b, r = BONES[name]
        ab = b - a
        t = np.clip((points - a) @ ab / (ab @ ab), 0, 1)
        small = "_0" in name and not name.startswith("spine") or name.startswith("hand")
        near.append((np.linalg.norm(points - a - t[:, None] * ab, axis=1) - r * (0.55 if small else 0.8)) / (0.0042 if small else 0.015 * soft))
    near = np.array(near).T
    near -= near.min(1, keepdims=True)
    share = np.exp(-near)
    share[share < 0.03] = 0
    share /= share.sum(1, keepdims=True)
    return [{names[i]: row[i] for i in np.nonzero(row)[0]} for row in share]


# ------------------------------------------------------------------ Body

TORSO = [
    (0.800, 0.105, 0.075, 0.085), (0.850, 0.156, 0.098, 0.112), (0.900, 0.160, 0.102, 0.108), (0.985, 0.141, 0.098, 0.084), (1.060, 0.134, 0.096, 0.080),
    (1.150, 0.146, 0.104, 0.090), (1.250, 0.168, 0.113, 0.102), (1.330, 0.186, 0.110, 0.112), (1.400, 0.160, 0.086, 0.094), (1.445, 0.084, 0.064, 0.070),
]


def torso(c, over=0.0, muscle=True):
    """
    The trunk, broad at the shoulders and narrow at the waist. over makes it larger all round, for what is worn on top;
    without muscle it has the same masses but none of the lines between them.
    """
    c.add(Trunk([(y, w + over, f + over, b + over) for y, w, f, b in TORSO], SPINE), 0.01)
    for s in (-1, 1):
        def mass(at, r, blend):
            c.add(Ball((s * at[0], at[1], SPINE + at[2]), tuple(v + over for v in r)), blend)
        c.add(Limb((s * 0.05, 1.428, SPINE - 0.012), (s * 0.19, 1.404, SPINE - 0.006), 0.046 + over, 0.050 + over), 0.05)
        mass((0.142, 1.325, -0.034), (0.052, 0.080, 0.062), 0.040)
        c.add(Limb((s * 0.148, 1.310, SPINE - 0.034), (s * 0.098, 1.100, SPINE - 0.020), 0.056 + over, 0.040 + over), 0.040)         # the broad of the back
        mass((0.088, 1.345, -0.074), (0.074, 0.066, 0.036), 0.035)         # shoulder blade
        mass((0.105, 0.985, 0.012), (0.046, 0.062, 0.074), 0.035)          # over the hip
        mass((0.076, 0.845, -0.066), (0.080, 0.080, 0.062), 0.045)         # seat
        mass((0.080, 1.302, 0.074), (0.088, 0.056, 0.040), 0.016)          # breast
        mass((0.140, 1.345, 0.040), (0.062, 0.046, 0.050), 0.030)          # where it runs out to the arm
        mass((0.212, 1.392, -0.004), (0.070, 0.064, 0.066), 0.022)         # shoulder cap
    if not muscle:
        return
    for s in (-1, 1):
        c.add(Limb((s * 0.018, 1.432, SPINE + 0.062), (s * 0.165, 1.436, SPINE + 0.022), 0.0085, 0.0085), 0.012)
        c.add(Ball((s * 0.036, 1.11, SPINE + 0.070), (0.036, 0.150, 0.036)), 0.020)
        for i in range(3):
            c.add(Limb((s * (0.132 - i * 0.006), 1.236 - i * 0.038, SPINE + 0.050), (s * (0.094 - i * 0.004), 1.204 - i * 0.038, SPINE + 0.080), 0.013, 0.010), 0.014)
        c.add(Limb((s * 0.034, 1.00, SPINE - 0.052), (s * 0.046, 1.26, SPINE - 0.074), 0.036, 0.034), 0.035)
        for y, dip in ((1.208, 0.016), (1.146, 0.006), (1.086, 0.0)):
            c.cut(Limb((0, y, SPINE + 0.111), (s * 0.052, y + dip, SPINE + 0.106), 0.0045, 0.0020), 0.014)
        c.cut(Limb((s * 0.084, 1.215, SPINE + 0.104), (s * 0.056, 0.98, SPINE + 0.106), 0.0045, 0.0060), 0.022)
    c.cut(Limb((0, 1.250, SPINE + 0.114), (0, 1.02, SPINE + 0.110), 0.0050, 0.0040), 0.014)
    c.cut(Limb((0, 1.365, SPINE + 0.110), (0, 1.262, SPINE + 0.126), 0.007, 0.008), 0.010)
    c.cut(Limb((0, 0.93, SPINE - 0.104), (0, 1.36, SPINE - 0.128), 0.007, 0.010), 0.018)


class Below:
    """Everything under a height (or, with sign -1, over it)."""

    def __init__(self, axis, at, sign=1):
        self.axis, self.at, self.sign = axis, at, sign

    def __call__(self, *p):
        return (np.abs(p[self.axis]) - self.at if self.axis == 0 else p[self.axis] - self.at) * self.sign


def keep_only(clay, *planes):
    _, p = clay.points()
    for plane in planes:
        clay.d = np.maximum(clay.d, plane(*p).astype(np.float32))
    return clay


NECK, CUFF, SHOE = 1.500, 0.770, 0.130


def body_clay(cell=0.004, muscle=True):
    c = Clay((-0.86, 0.09, -0.22), (0.86, 1.56, 0.17), cell)
    limbs(c, muscle)
    neck(c, muscle)
    return keep_only(c, Below(1, NECK + 0.012), Below(0, CUFF + 0.006), Below(1, SHOE - 0.008, -1))


def hands_clay(s, cell=0.0022):
    c = Clay((0.74, 1.30, -0.13), (1.01, 1.43, 0.09), cell) if s > 0 else Clay((-1.01, 1.30, -0.13), (-0.74, 1.43, 0.09), cell)
    wrist(c, s)
    hand(c, s)
    return keep_only(c, Below(0, CUFF, -1))


def feet_clay(cell=0.003):
    c = Clay((-0.19, -0.01, -0.14), (0.19, 0.17, 0.15), cell)
    for s in (-1, 1):
        lower_leg(c, s)
    return keep_only(c, Below(1, 0.004, -1), Below(1, SHOE))


def arm(c, s, over=0.0):
    """Shoulder to wrist: the cap of the shoulder, the two muscles of the upper arm, and a forearm full below the elbow."""
    m = np.array((s, 1, 1))
    up, el, wr = J("upperarm_r") * m, J("forearm_r") * m, J("hand_r") * m

    def mass(a, b, along, off, r, blend):
        c.add(Ball(a + (b - a) * along + off, tuple(v + over for v in r)), blend)
    c.add(Limb(up, el, 0.054 + over, 0.040 + over), 0.03)
    mass(up, el, 0.18, (0, 0.012, 0), (0.092, 0.059, 0.060), 0.030)
    mass(up, el, 0.60, (0, 0.005, 0.024), (0.082, 0.043, 0.039), 0.022)
    mass(up, el, 0.50, (0, -0.002, -0.026), (0.096, 0.045, 0.040), 0.016)
    c.add(Limb(el, wr, 0.037 + over, 0.024 + over, (0, 1, 0), 0.86), 0.02)
    mass(el, wr, 0.20, (0, 0.010, 0.016), (0.096, 0.039, 0.038), 0.022)
    mass(el, wr, 0.26, (0, -0.004, -0.018), (0.102, 0.038, 0.035), 0.014)
    wrist(c, s, over)


def leg(c, s, over=0.0):
    """Hip to foot: thigh full in front and outside, knee, and a calf that is highest a third of the way down."""
    m = np.array((s, 1, 1))
    hip, knee = J("upperleg_r") * m, J("shin_r") * m

    def mass(along, off, r, blend):
        c.add(Ball(hip + (knee - hip) * along + (s * off[0], off[1], off[2]), tuple(v + over for v in r)), blend)
    c.add(Limb(hip, knee, 0.090 + over, 0.050 + over), 0.045)
    mass(0.36, (0.002, 0, 0.034), (0.052, 0.150, 0.050), 0.022)
    mass(0.42, (0.034, 0, 0.008), (0.050, 0.155, 0.058), 0.022)
    mass(0.78, (-0.024, 0, 0.022), (0.032, 0.058, 0.032), 0.014)
    mass(0.76, (0.026, 0, 0.020), (0.028, 0.062, 0.030), 0.014)
    mass(0.50, (0.002, 0, -0.034), (0.056, 0.135, 0.046), 0.025)
    c.add(Ball(knee + (0, 0.004, 0.036), (0.030 + over, 0.036 + over, 0.024 + over)), 0.010)
    lower_leg(c, s, over)


def limbs(c, muscle=True):
    torso(c, 0, muscle)
    for s in (-1, 1):
        arm(c, s)
        leg(c, s)


def wrist(c, s, over=0.0):
    m = np.array((s, 1, 1))
    el, wr = J("forearm_r") * m, J("hand_r") * m
    c.add(Limb(el, wr, 0.037 + over, 0.024 + over, (0, 1, 0), 0.86), 0.02)
    c.add(Limb(wr - (s * 0.03, 0, 0), wr + (s * 0.012, 0, 0), 0.026 + over, 0.027 + over, (0, 1, 0), 0.72), 0.02)


def lower_leg(c, s, over=0.0, toes=True):
    m = np.array((s, 1, 1))
    knee, ankle, toe = J("shin_r") * m, J("foot_r") * m, J("toes_r") * m
    c.add(Limb(knee, ankle, 0.045 + over, 0.031 + over), 0.03)
    for x, along, r in ((-0.016, 0.31, 0.112), (0.018, 0.27, 0.100)):
        c.add(Ball(knee + (ankle - knee) * along + (s * x, 0, -0.026), (0.036 + over, r, 0.044 + over)), 0.016)
    c.add(Limb(knee + (s * 0.012, -0.04, 0.026), ankle + (s * 0.004, 0.09, 0.016), 0.022 + over, 0.014 + over), 0.018)
    for x, y in ((-0.026, 0.004), (0.026, -0.006)):
        c.add(Ball(ankle + (s * x, y, 0), 0.0135 + over), 0.010)
    c.add(Limb(ankle + (0, 0.07, -0.026), ankle + (0, -0.02, -0.036), 0.012 + over, 0.016 + over), 0.016)
    c.add(Limb(ankle + (0, -0.03, -0.022), ankle + (0, -0.062, -0.030), 0.033 + over, 0.035 + over), 0.025)
    c.add(Limb(ankle + (0, -0.066, -0.03), toe + (0, 0.004, 0), 0.026 + over, 0.026 + over), 0.03)
    c.add(Limb(ankle + (0, -0.02, 0.02), toe + (0, 0.012, 0), 0.037 + over, 0.030 + over, (0, 1, 0), 0.8), 0.03)
    c.add(Limb(toe + (-s * 0.020, 0.002, -0.012), toe + (s * 0.022, -0.002, -0.022), 0.024 + over, 0.021 + over, (0, 1, 0), 0.85), 0.018)
    if not toes:
        return
    for x, start, end, r in ((-0.029, 0.006, 0.050, 0.0145), (-0.007, 0.008, 0.050, 0.0100), (0.010, 0.004, 0.042, 0.0095), (0.026, -0.004, 0.032, 0.0090), (0.041, -0.014, 0.018, 0.0088)):
        c.add(Limb(toe + (s * x, -0.004, start), toe + (s * x * 1.04, -0.010, end), r, r * 0.92), 0.004)


def neck(c, muscle=True):
    c.add(Limb((0, 1.42, SPINE - 0.012), (0, 1.60, SPINE + 0.014), 0.060, 0.052), 0.03)
    for s in (-1, 1):
        if not muscle:
            # A woman's is smooth, and slopes less to the shoulder.
            c.add(Limb((s * 0.022, 1.45, SPINE + 0.040), (s * 0.050, 1.61, SPINE + 0.002), 0.012, 0.012), 0.03)
            c.add(Limb((s * 0.020, 1.52, SPINE - 0.022), (s * 0.15, 1.425, SPINE - 0.018), 0.026, 0.024), 0.03)
            continue
        c.add(Limb((s * 0.022, 1.45, SPINE + 0.048), (s * 0.058, 1.61, SPINE + 0.002), 0.012, 0.014), 0.014)
        c.add(Limb((s * 0.022, 1.545, SPINE - 0.026), (s * 0.15, 1.432, SPINE - 0.020), 0.030, 0.026), 0.03)


def hand(c, s):
    m = np.array((s, 1, 1))
    w = WRIST
    # Palm: four long bones, with pads at the thumb and little finger.
    for name in FINGERS:
        across, out, up, _, r = FINGERS[name]
        c.add(Limb((w + (0.012, 0, across * 0.55)) * m, (w + (out - 0.004, up - 0.001, across)) * m, 0.0165, r * 1.28), 0.016)
    c.add(Ball((w + (0.045, -0.013, 0.027)) * m, (0.034, 0.015, 0.018)), 0.014)
    c.add(Ball((w + (0.048, -0.011, -0.026)) * m, (0.038, 0.014, 0.015)), 0.014)
    for name in FINGERS:
        at = [p * m for p in finger(name)]
        r = FINGERS[name][4]
        for i, (ra, rb) in enumerate(((1.08, 0.98), (0.97, 0.90), (0.88, 0.74))):
            c.add(Limb(at[i], at[i + 1] - (at[i + 1] - at[i]) * (0.25 if i == 2 else 0), r * ra, r * rb), 0.006)
        for i in (0, 1, 2):
            c.add(Ball(at[i] + (0, r * 0.28, 0), r * (0.94 if i else 1.06)), 0.007)
    at = [(w + t) * m for t in THUMB]
    c.add(Limb(at[0], at[1], 0.0185, 0.0142), 0.014)
    c.add(Limb(at[1], at[2], 0.0132, 0.0122), 0.007)
    c.add(Limb(at[2], at[2] + (at[3] - at[2]) * 0.75, 0.0124, 0.0098), 0.006)


# Everything is modelled at easy heights, then drawn out to a grown man's proportions: hips halfway up, long shins.
_FROM = np.arange(-0.2, 2.2, 0.005)
_TO = np.interp(_FROM, (-0.2, 0.095, 0.455, 0.835, 1.06, 1.30, 2.2), (-0.2, 0.095, 0.500, 0.908, 1.115, 1.30, 2.2))
_BELL = np.exp(-np.linspace(-2, 2, 21) ** 2)
_TO = np.where((_FROM > 0.03) & (_FROM < 1.36), np.convolve(np.pad(_TO - _FROM, 10, "edge"), _BELL / _BELL.sum(), "valid") + _FROM, _TO)


def grown(points):
    points = np.array(points, float)
    points[..., 1] = np.interp(points[..., 1], _FROM, _TO)
    return points


def body_piece(muscle=True):
    return Piece("Body").add(*facets(*skin(body_clay(0.004, muscle)), 1300, [
        (lambda p: np.abs(p[:, 0]) > 0.26, 1100),
        (lambda p: p[:, 1] > 1.0, 2000),
    ]), "Skin", weigh=weigh)


def body_pieces():
    hands, feet = Piece("Hands"), Piece("Feet")
    for s, end in ((-1, "_l"), (1, "_r")):
        hands.add(*facets(*skin(hands_clay(s)), 1250), "Skin", weigh=lambda p, e=end: weigh(p, lambda n: n.endswith(e) and ("_0" in n or n.startswith(("hand", "forearm")))))
    feet.add(*facets(*skin(feet_clay()), 1000), "Skin", weigh=lambda p: weigh(p, lambda n: n.startswith(("shin", "foot", "toes"))))
    return [body_piece(), hands, feet]


def her_pieces(pieces):
    """Everything a man can wear or be, cut for a woman: her body is smoother, and bound with linen."""
    body = body_piece(False)
    points = np.array(body.points)
    body.faces = [(f, "Linen" if 1.215 < points[list(f), 1].mean() < 1.335 and np.abs(points[list(f), 0]).max() < 0.20 else s) for f, s in body.faces]
    made = [hers(body)]
    for piece in pieces:
        if piece.name != "Body" and not piece.name.startswith(("Face", "Hair", "Beard")):
            made.append(hers(piece, 0.030 if piece.name.startswith("Chest") else 0.047))
    # Her shirt is drawn in at the waist with a cord.
    shirt = next(p for p in made if p.name == "Shirt F")
    points, waist = np.array(shirt.points), 1.082
    drawn_in = 1 - 0.07 * np.exp(-((points[:, 1] - waist) / 0.040) ** 2)
    points[:, 0] *= drawn_in
    points[:, 2] = SPINE + (points[:, 2] - SPINE) * drawn_in
    shirt.points = points.tolist()
    near = points[np.abs(points[:, 1] - waist) < 0.045]
    way = np.arctan2(near[:, 0], near[:, 2] - SPINE)
    far = np.hypot(near[:, 0], near[:, 2] - SPINE)
    ring = []
    for a in np.arange(26) * 2 * np.pi / 26:
        off = np.abs((way - a + np.pi) % (2 * np.pi) - np.pi)
        reach = np.sort(far[np.argsort(off)[:7]])[-3:].mean() + 0.001
        ring.append((np.sin(a) * reach, waist + 0.006 * np.sin(a * 2 + 1), SPINE + np.cos(a) * reach))
    knot = np.array(ring[2])
    trunk = lambda p: weigh(p, lambda n: n.startswith("spine"), 1.4)  # noqa: E731
    shirt.add(*rod(np.array(ring), 0.0065, 5, True), "Cord", weigh=trunk)
    for x, long in ((0.004, 0.11), (0.022, 0.085)):
        shirt.add(*rod(np.array([knot + (0, 0, 0.004), knot + (x, -0.02, 0.012), knot + (x * 1.3, -long, 0.014)]), 0.0048, 5, False), "Cord", weigh=trunk)
    return made


def ball(at, r, rings=6, sides=10):
    points = [(0, 0, -1)] + [(np.cos(a) * np.sin(b), np.sin(a) * np.sin(b), -np.cos(b)) for b in np.linspace(0, np.pi, rings + 1)[1:-1] for a in np.arange(sides) * 2 * np.pi / sides] + [(0, 0, 1)]
    points = np.array(points) * r + at
    faces = []
    for i in range(sides):
        n = (i + 1) % sides
        faces.append((0, 1 + i, 1 + n))
        for k in range(rings - 2):
            a, b = 1 + k * sides, 1 + (k + 1) * sides
            faces.append((a + i, b + i, b + n, a + n))
        last = 1 + (rings - 2) * sides
        faces.append((last + i, len(points) - 1, last + n))
    return points, faces


if __name__ == "__main__":
    began = time.time()
    pieces = body_pieces()
    for piece in pieces:
        print("PEOPLE", piece.name, len(piece.points), "points", len(piece.faces), "faces", round(time.time() - began, 1))
    from faces import everyone
    from gear import clothes, plate_set
    from armour import everything
    pieces += everyone() + clothes() + plate_set() + everything()
    pieces += her_pieces(pieces)
    for piece in pieces[3:]:
        print("PEOPLE", piece.name, len(piece.faces), "faces", round(time.time() - began, 1))
    for piece in pieces:
        piece.points = list(grown(piece.points))
    for piece in pieces:
        piece.shift = SHOULDER if piece.name.endswith(" F") else 0
    write(pieces, {n: (p, grown(at)) for n, (p, at) in JOINTS.items()}, os.path.join(HERE, "People.txt"))
    asked = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if asked:
        named = {p.name: p for p in pieces}
        views = [((0, 0.92, 0), side, 4, 1.95) for side in (0, 45, 90, 180)]
        for sheet_, names in (("bare", ("Body F", "Face 5", "Hair 5", "Hands F", "Feet F", "Breeches F")),
                              ("rags", ("Body F", "Face 5", "Hair 5", "Hands F", "Feet F", "Shirt F", "Sleeves F", "Breeches F", "Wraps F")),
                              ("suit", ("Body F", "Face 5", "Hair 5", "Chest 4 F", "Hands 1 F", "Legs 4 F", "Boots 1 F", "Belt 1 F"))):
            picture([named[n] for n in names], views, f"{asked[0]}_{sheet_}.png")
    print("PEOPLE done", round(time.time() - began, 1))
