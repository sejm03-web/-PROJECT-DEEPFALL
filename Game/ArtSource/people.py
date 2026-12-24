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


def proportioned(points, her=False):
    """The last touch on people, and on all they wear (0.14.7): a head an eighth of their height and no less, shoulders to suit it, and a waist less pinched."""
    p = np.array(points, float).reshape(-1, 3)
    ease = lambda a, b, v: np.clip((v - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((v - a) / (b - a), 0, 1))  # noqa: E731
    side, x, y = np.where(p[:, 0] < 0, -1.0, 1.0), np.abs(p[:, 0]), p[:, 1].copy()
    # Across the trunk; what is further out than its side is only carried along, and the arms stay where they are.
    wide = np.interp(y, (0.88, 1.00, 1.115, 1.20, 1.29, 1.42, 1.47), (1, 1.04, 1.08, 1.04, 1.0, 1.0, 1) if her else (1, 1.0, 0.99, 0.99, 0.98, 0.97, 1))
    p[:, 0] = side * (x + (wide - 1) * np.minimum(x, 0.17) * (1 - ease(0.19, 0.30, x)))
    if not her:
        # Slimmer caps to the shoulders, and upper arms.
        slim = 1 - 0.10 * ease(0.13, 0.22, x) * (1 - ease(0.42, 0.60, x))
        p[:, 1] = y + np.clip(y - 1.385, -0.10, 0.10) * (slim - 1)
        p[:, 2] = SPINE + (p[:, 2] - SPINE) * (1 - (1 - slim) * 0.8)
    head = (ease(1.480, 1.585, y) * (1 - ease(0.15, 0.21, x)))[:, None] * 0.16
    middle = np.array((0, 1.530, SPINE + 0.015))
    # Set lower on a shorter neck: from the chin to the shoulders is a little over a twentieth of their height.
    p = p + (p - middle) * head - np.array((0, 0.024, 0)) * head / 0.16
    return p.reshape(np.shape(points))


class Snug:
    """Draws what is worn in towards the body beneath it (0.14.7): whatever stands off further than cloth or plate must comes nearer, and never goes inside."""

    ARM, KEEP, TURNS = np.array((1.385, SPINE - 0.005)), 0.50, 24

    def __init__(self, body):
        p = np.array(body.points, float)
        x = np.abs(p[:, 0])
        self.y, self.x = np.arange(0.12, 1.46, 0.02), np.arange(0.12, 0.72, 0.02)
        trunk, up = x < 0.215, p[:, 1] > 1.24
        self.trunk = self.table(self.y, p[trunk, 1], x[trunk], p[trunk, 2] - SPINE)
        self.leg = self.table(self.y, p[:, 1], x - self.leg_x(p[:, 1]), p[:, 2] - self.leg_z(p[:, 1]))
        self.arm = self.table(self.x, x[up], p[up, 1] - self.ARM[0], p[up, 2] - self.ARM[1])

    leg_x = staticmethod(lambda y: np.interp(y, (0.10, 0.50, 0.907), (0.110, 0.106, 0.098)))
    leg_z = staticmethod(lambda y: np.interp(y, (0.10, 0.50, 0.907), (-0.052, -0.032, -0.040)))

    def table(self, steps, along, a, b):
        """How far out the body reaches, at each step along it and each way round."""
        r, turn = np.hypot(a, b), np.arctan2(b, a) / (2 * np.pi) * self.TURNS
        out = np.zeros((len(steps), self.TURNS))
        for i, s in enumerate(steps):
            near_ = np.abs(along - s) < 0.022
            for k in range(self.TURNS):
                hit = near_ & (np.abs((turn - k + self.TURNS / 2) % self.TURNS - self.TURNS / 2) < 1.0)
                out[i, k] = r[hit].max() if hit.any() else 0
            seen = np.nonzero(out[i])[0]
            if len(seen):
                out[i] = np.interp(np.arange(self.TURNS), seen, out[i][seen], period=self.TURNS)
        return out

    def nearer(self, table, steps, along, a, b, clear):
        """How much of its way out from the middle each point gives up."""
        r, turn = np.hypot(a, b), np.arctan2(b, a) / (2 * np.pi) * self.TURNS % self.TURNS
        i = np.clip((along - steps[0]) / (steps[1] - steps[0]), 0, len(steps) - 1.001)
        i0, k0 = i.astype(int), turn.astype(int) % self.TURNS
        u, v, k1 = i - i0, turn - np.floor(turn), (k0 + 1) % self.TURNS
        body = (table[i0, k0] * (1 - v) + table[i0, k1] * v) * (1 - u) + (table[i0 + 1, k0] * (1 - v) + table[i0 + 1, k1] * v) * u
        least = body + clear
        return np.where(r > least, (least + (r - least) * self.KEEP) / np.maximum(r, 1e-6), 1.0) - 1

    @staticmethod
    def over(piece, body):
        """Measures what is worn against the skin itself, and moves it out wherever any of it is under or too near: all its layers together, so that they keep their order."""
        from mathutils import Vector
        from mathutils.bvhtree import BVHTree
        kind = piece.name.split()[0]
        if kind not in ("Chest", "Shirt", "Sleeves", "Belt", "Wraps", "Legs", "Boots", "Breeches"):
            return
        tree = BVHTree.FromPolygons([Vector(q) for q in body.points], [f for f, _ in body.faces])
        p = np.array(piece.points, float)
        ease = lambda a, b, v: np.clip((v - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((v - a) / (b - a), 0, 1))  # noqa: E731

        def off(q):
            """How far each place stands off the skin, and which way is out."""
            far, out = np.full(len(q), 1.0), np.zeros_like(q)
            for i, at in enumerate(q):
                hit, way, _, d = tree.find_nearest(Vector(at), 0.16)
                if hit is not None:
                    far[i], out[i] = (d if (Vector(at) - hit).dot(way) > 0 else -d), way
            return far, out
        waist = lambda y: ease(0.84, 0.92, y) * ease(1.14, 1.08, y)  # noqa: E731
        if kind in ("Breeches", "Legs"):
            # Close at the waist, to go under what is worn above.
            far, out = off(p)
            p -= out * (np.where((far > 0.003) & (far < 0.05), (far - 0.003) * 0.75, 0) * waist(p[:, 1]))[:, None]
        rings = [f for f, _ in piece.faces]
        spans = np.array(sorted({tuple(sorted((f[i], f[(i + 1) % len(f)]))) for f in rings for i in range(len(f))}))
        # One smooth way out for everything near a place, the same on both sides, so that plates keep their shape.
        flip = np.array((-1.0, 1.0, 1.0))
        skin = np.array(body.points, float)
        ways = np.zeros_like(skin)
        for f, _ in body.faces:
            if len(f) > 2:
                ways[list(f)] += np.cross(skin[f[1]] - skin[f[0]], skin[f[2]] - skin[f[0]])
        ways /= np.linalg.norm(ways, axis=1, keepdims=True) + 1e-12
        skin, ways = np.concatenate([skin, skin * flip]), np.concatenate([ways, ways * flip])

        def way_out(at):
            out = np.zeros_like(at)
            for i in range(0, len(at), 250):
                far = np.linalg.norm(at[i:i + 250, None] - skin[None], axis=-1)
                share = np.exp(-((far - far.min(1, keepdims=True)) / 0.035) ** 2)
                out[i:i + 250] = share @ ways
            return out / (np.linalg.norm(out, axis=1, keepdims=True) + 1e-9)
        for _ in range(4):
            q = np.concatenate([p, p[spans].mean(1), np.array([p[list(f)].mean(0) for f in rings])])
            far, _w = off(q)
            least = 0.0035 + ({"Shirt": 0.010, "Chest": 0.003, "Belt": 0.003}.get(kind, 0) * waist(q[:, 1]))
            need = np.where((far > -0.045) & (far < least) & (q[:, 1] > 0.10), least - far, 0)
            some = need > 1e-5
            if not some.any():
                break
            q, need, more = q[some], np.minimum(need[some], 0.016), np.zeros(len(p))
            q, need = np.concatenate([q, q * flip]), np.concatenate([need, need])
            for i in range(0, len(p), 500):
                away = np.linalg.norm(p[i:i + 500, None] - q[None], axis=-1)
                more[i:i + 500] = (need * ease(0.075, 0.025, away)).max(1)
            even = np.zeros(len(p))
            for i in range(0, len(p), 500):
                share = np.exp(-(np.linalg.norm(p[i:i + 500, None] - p[None], axis=-1) / 0.030) ** 2)
                even[i:i + 500] = share @ more / share.sum(1)
            some = even > 1e-5
            p[some] += way_out(p[some]) * even[some, None]
        piece.points = list(p)

    @staticmethod
    def seat(piece):
        """Clothes were first cut for a fuller body: behind the hips, all of them come in by the same share, so that they keep their order (0.14.10)."""
        if piece.name.split()[0] not in ("Breeches", "Legs", "Shirt", "Belt", "Chest"):
            return
        share = (0.66, 0.68) if piece.name.endswith(" F") else (0.60, 0.62)
        p = np.array(piece.points, float)
        k = np.interp(p[:, 1], (0.60, 0.70, 0.78, 0.84, 0.90, 0.95, 1.00, 1.05, 1.10), (1, 0.88, 0.72, share[1], share[0], share[1], 0.82, 0.95, 1))
        back = np.minimum(p[:, 2] - SPINE, 0)
        p[:, 2] += back * (k - 1)
        piece.points = list(p)

    @staticmethod
    def hang(piece):
        """A man's shirt, coat or breastplate goes straight across his chest and falls straight from it (0.14.9): it does not follow every hollow."""
        from mathutils import Vector
        from mathutils.bvhtree import BVHTree
        p = np.array(piece.points, float)
        tree = BVHTree.FromPolygons([Vector(q) for q in p], [f for f, _ in piece.faces])
        ys, turns = np.linspace(0.90, 1.43, 28), np.radians(np.linspace(-84, 84, 29))
        far = np.zeros((len(ys), len(turns)))
        for i, y in enumerate(ys):
            for k, t in enumerate(turns):
                way = np.array((np.sin(t), 0, np.cos(t)))
                # From just outside the ribs, so as not to meet an arm.
                start = np.array((0, y, SPINE)) + way * min(0.30, 0.215 / max(abs(np.sin(t)), 1e-3))
                hit, _, _, _ = tree.ray_cast(Vector(start), Vector(-way), 0.30)
                far[i, k] = np.linalg.norm(np.array(hit) - (0, y, SPINE)) if hit is not None else np.nan
        for k in range(len(turns)):
            ok = ~np.isnan(far[:, k])
            far[:, k] = np.interp(ys, ys[ok], far[ok, k]) if ok.any() else 0.10

        def across(r):
            out = r.copy()
            for j in range(len(turns)):
                for k in range(j + 2, len(turns)):
                    i = np.arange(j + 1, k)
                    if turns[k] - turns[j] < 2.4:
                        out[i] = np.maximum(out[i], r[j] * r[k] * np.sin(turns[k] - turns[j]) / (r[j] * np.sin(turns[i] - turns[j]) + r[k] * np.sin(turns[k] - turns[i])))
            return out

        def down(r):
            out = r.copy()
            for j in range(len(ys)):
                for k in range(j + 2, len(ys)):
                    i = np.arange(j + 1, k)
                    out[i] = np.maximum(out[i], r[j] + (r[k] - r[j]) * (ys[i] - ys[j]) / (ys[k] - ys[j]))
            return out
        flat = far
        for _ in range(2):
            flat = np.array([across(r) for r in flat])
            flat = np.array([down(r) for r in flat.T]).T
        more = flat - far
        ease = lambda a, b, v: np.clip((v - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((v - a) / (b - a), 0, 1))  # noqa: E731
        x, y, z = p[:, 0], p[:, 1], p[:, 2] - SPINE
        r, t = np.hypot(x, z), np.arctan2(x, z)
        u, v = np.clip((t - turns[0]) / (turns[1] - turns[0]), 0, len(turns) - 1.001), np.clip((y - ys[0]) / (ys[1] - ys[0]), 0, len(ys) - 1.001)
        a, b = u.astype(int), v.astype(int)
        u, v = u - a, v - b
        by = (more[b, a] * (1 - u) + more[b, a + 1] * u) * (1 - v) + (more[b + 1, a] * (1 - u) + more[b + 1, a + 1] * u) * v
        by *= ease(84, 66, np.degrees(np.abs(t))) * ease(0.215, 0.175, np.abs(x)) * ease(0.84, 0.92, y) * ease(1.445, 1.40, y) * ease(0.02, 0.06, z) * 0.92
        p[:, 0] += x / np.maximum(r, 1e-6) * by
        p[:, 2] += z / np.maximum(r, 1e-6) * by
        piece.points = list(p)
        return more.max()

    @staticmethod
    def helmet(piece, heads):
        """Opens a helmet or hood out wherever a head beneath it would come through."""
        middle, clear = np.array((0, 1.665, SPINE + 0.03)), 0.007
        q, p = heads - middle, np.array(piece.points, float) - middle
        far, r = np.linalg.norm(q, axis=1), np.linalg.norm(p, axis=1)
        way, out = q / far[:, None], p / np.maximum(r, 1e-6)[:, None]
        least = np.zeros(len(p))
        for i in range(0, len(p), 400):
            near_ = out[i:i + 400] @ way.T > np.cos(np.radians(7))
            least[i:i + 400] = np.where(near_, far, 0).max(1) + clear
        neck_ = np.clip((p[:, 1] + 0.150) / 0.04, 0, 1)
        r2 = np.where((r < least) & (least > clear), least - np.minimum((least - r) * 0.12, 0.005), r)
        piece.points = list(middle + out * (r + (r2 - r) * neck_)[:, None])

    @staticmethod
    def round_all(belt, under):
        """Lets a sash out until it goes round everything that may be worn beneath it."""
        def places(piece):
            p = np.array(piece.points, float)
            rings = [f for f, _ in piece.faces]
            return np.concatenate([p, np.array([p[list(f)].mean(0) for f in rings]), np.array([(p[f[i]] + p[f[(i + 1) % len(f)]]) / 2 for f in rings for i in range(len(f))])])

        def round_(p):
            x, z = p[:, 0], p[:, 2] - SPINE
            return np.degrees(np.arctan2(x, z)), np.hypot(x, z)
        beneath = np.concatenate([places(b) for b in under])
        beneath = beneath[(beneath[:, 1] > 0.80) & (beneath[:, 1] < 1.10) & (np.abs(beneath[:, 0]) < 0.24)]
        p = np.array(belt.points, float)
        (a, r), (b, far) = round_(p), round_(beneath)
        apart = lambda one, two: np.abs((one - two + 180) % 360 - 180)  # noqa: E731
        strip = p[:, 1] > 0.985
        turns = np.arange(-180, 180, 7.5)
        high = beneath[:, 1] > 0.985
        lift = np.array([max(0.0, far[high & (apart(b, t) < 8)].max(initial=0) + 0.005 - r[strip & (apart(a, t) < 9)].min(initial=1)) for t in turns])
        lift = np.max([np.roll(lift, k) for k in (-1, 0, 1)], 0)
        lift = np.mean([np.roll(lift, k) for k in (-1, 0, 1)], 0)
        more = np.interp(a, np.append(turns, 180), np.append(lift, lift[0]))
        for i in np.where(~strip)[0]:
            near_ = (apart(b, a[i]) < 7) & (np.abs(beneath[:, 1] - p[i, 1]) < 0.02)
            more[i] = max(more[i], far[near_].max(initial=0) + 0.006 - r[i])
        p[:, 0] += p[:, 0] / r * more
        p[:, 2] += (p[:, 2] - SPINE) / r * more
        belt.points = list(p)

    def __call__(self, piece):
        kind, p = piece.name.split()[0], np.array(piece.points, float)
        if kind not in ("Chest", "Shirt", "Sleeves", "Belt", "Wraps", "Legs", "Boots", "Breeches"):
            return
        ease = lambda a, b, v: np.clip((v - a) / (b - a), 0, 1) ** 2 * (3 - 2 * np.clip((v - a) / (b - a), 0, 1))  # noqa: E731
        side, x, y, z, moved = np.sign(p[:, 0]), np.abs(p[:, 0]), p[:, 1], p[:, 2], np.zeros_like(p)
        if kind in ("Legs", "Boots", "Breeches"):
            a, b = x - self.leg_x(y), z - self.leg_z(y)
            by = self.nearer(self.leg, self.y, y, a, b, 0.012) * ease(0.80, 0.66, y) * ease(0.40, 0.50, y)
            moved[:, 0], moved[:, 2] = side * a * by, b * by
        else:
            a, b = y - self.ARM[0], z - self.ARM[1]
            arm = np.maximum(ease(0.22, 0.29, x) * ease(0.42, 0.34, x) * ease(1.18, 1.24, y), ease(0.10, 0.17, x) * ease(1.36, 1.42, y))
            by = self.nearer(self.arm, self.x, x, a, b, 0.012) * arm
            moved[:, 1], moved[:, 2] = a * by, b * by
        # The same for all that goes round the trunk, so that what is under stays under.
        by = self.nearer(self.trunk, self.y, y, x, z - SPINE, 0.013) * ease(0.21, 0.17, x) * ease(1.33, 1.25, y) * ease(0.90, 0.98, y)
        moved[:, 0] += p[:, 0] * by
        moved[:, 2] += (z - SPINE) * by
        piece.points = list(p + moved)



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
    import persons
    from gear import clothes, plate_set
    from armour import everything
    pieces += clothes() + plate_set() + everything()
    pieces += her_pieces(pieces)
    for piece in pieces[3:]:
        print("PEOPLE", piece.name, len(piece.faces), "faces", round(time.time() - began, 1))
    for piece in pieces:
        piece.points = list(proportioned(grown(piece.points), piece.name.endswith(" F") or piece.name.split()[-1] == "5" and piece.name.startswith(("Face", "Hair", "Beard"))))
    # The people themselves (persons.py) already stand as they will in the game.
    ours = {p.name: p for p in persons.bodies()}
    pieces = [ours.get(p.name, p) for p in pieces]
    named = {p.name: p for p in pieces}
    him, her = Snug(named["Body"]), Snug(named["Body F"])
    skins = {False: persons.whole(False), True: persons.whole(True)}
    for piece in pieces:
        (her if piece.name.endswith(" F") else him)(piece)
        Snug.seat(piece)
        Snug.over(piece, skins[piece.name.endswith(" F")])
        if piece.name == "Shirt" or piece.name.startswith("Chest ") and not piece.name.endswith(" F"):
            print("PEOPLE hung", piece.name, round(float(Snug.hang(piece)), 3))
        if piece.name.startswith("Legs 4"):
            # The plates ride clear of the cloth beneath them.
            q = np.array(piece.points, float)
            plates_ = np.array(sorted({v for f, s in piece.faces if s in ("Steel", "Honed", "DarkIron", "Brass") for v in f}))
            out = q[plates_] - np.stack([np.sign(q[plates_, 0]) * 0.102, q[plates_, 1], np.full(len(plates_), SPINE)], 1)
            q[plates_] += out / (np.linalg.norm(out, axis=1, keepdims=True) + 1e-9) * (0.007 * np.clip((q[plates_, 1] - 0.12) / 0.10, 0, 1))[:, None]
            piece.points = list(q)
        if piece.name.startswith("Head "):
            Snug.helmet(piece, persons.crowns(piece.name.endswith(" F")))
    for end in ("", " F"):
        Snug.round_all(named["Belt 0" + end], [named["Shirt" + end]])
        Snug.round_all(named["Belt 1" + end], [named[f"Chest {n}{end}"] for n in range(1, 7)])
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
