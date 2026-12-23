"""The heads of the people you can be (0.14.7): sculpted from the skull out as clay, then cut down to planes.

Heights are in millimetres above 1.6 m while a head is being made: x to the side, y up, z to the front.
For quick pictures: blender --background --factory-startup --python heads.py -- picture.png 1 5
For the game:       blender --background --factory-startup --python heads.py -- game 1        (one at a time, or several side by side)
"""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from sculpt import *  # noqa: E402,F403
import people as P  # noqa: E402
import skins as K  # noqa: E402
import hairs as W  # noqa: E402
from build import drawn  # noqa: E402

CELL = 0.0010
EYE = np.array((30.0, 82.0, 32.5))  # the middle of an eyeball
EYE_R = 14.5


def mm(p):
    return np.asarray(p, float) * 0.001 + (0, 1.6, 0)


def angles(p, s):
    """Where a place is from the middle of an eye: degrees outward, degrees up, and how far (millimetres)."""
    q = (np.asarray(p, float) - EYE * (s, 1, 1)) * (s, 1, 1)
    far = np.linalg.norm(q, axis=-1) + 1e-9
    return np.degrees(np.arctan2(q[..., 0], q[..., 2])), np.degrees(np.arcsin(np.clip(q[..., 1] / far, -1, 1))), far


def placed(side, up, far, s):
    a, b = np.radians(side), np.radians(up)
    return EYE * (s, 1, 1) + np.stack([np.sin(a) * np.cos(b) * far * s, np.sin(b) * far, np.cos(a) * np.cos(b) * far], -1)


def edges(who, side, close=0.0, squint=0.0, up_=0.0):
    """How high the upper and lower lids' edges are, in degrees, going across an eye: an almond, its outer corner a little raised."""
    ci, co = who.get("corners", (-50, 57))
    top, bottom = np.array(who.get("open", (17.0, -15.0))) + (up_ * 7.0, up_ * 3.0)
    tilt = who.get("tilt", 3.0)
    t = np.clip((side - ci) / (co - ci), 0, 1)
    level = tilt * (t - 0.5) * 2 - 1.5
    shut = level - 7.5 * np.sin(np.pi * t)
    out = []
    for most, peak, power in ((top, 0.46, 0.66), (bottom, 0.60, 0.80)):
        u = np.where(t < peak, t / peak * 0.5, 0.5 + (t - peak) / (1 - peak) * 0.5)
        edge = level + (most - level) * np.sin(np.pi * u) ** power
        upper = most == top
        out.append(edge + (shut + (0.3 if upper else -0.3) - edge) * np.clip(close + squint * (0.30 if upper else 0.55), 0, 1))
    return out


class Slit:
    """The opening between the lids, for cutting out of the clay."""

    def __init__(self, who, s):
        self.who, self.s = who, s
        middle = mm(EYE * (s, 1, 1))
        self.low, self.high = middle - 0.020, middle + 0.024

    def __call__(self, x, y, z):
        side, up, far = angles((np.stack([x, y, z], -1) - (0, 1.6, 0)) * 1000, self.s)
        top, bottom = edges(self.who, side)
        d = np.maximum(up - top, bottom - up) * np.pi / 180 * far
        ci, co = self.who.get("corners", (-50, 57))
        ends = np.maximum(ci - side, side - co) * np.pi / 180 * far
        return np.maximum(np.maximum(np.maximum(d, ends), EYE_R - 2.5 - far), far - EYE_R - 7) * 0.001


def lidded(p, who, close=0.0, squint=0.0, up_=0.0):
    """Moves the skin round both eyes as the lids close, tighten or lift."""
    p = np.array(p, float)
    for s in (1, -1):
        side, up, far = angles(p, s)
        near = (far < EYE_R + 11) & (np.abs(side) < 75) & (np.sign(p[:, 0]) == s) & (np.abs(up) < 60)
        top, bottom = edges(who, side)
        top2, bottom2 = edges(who, side, close, squint, up_)
        above_ = up > (top + bottom) / 2
        share = np.where(above_, 1 - K.ease(0, 1, (up - top - 2) / 24), 1 - K.ease(0, 1, (bottom - 2 - up) / 20)) * (1 - K.ease(EYE_R + 5, EYE_R + 11, far))
        shift = np.where(above_, top2 - top, bottom2 - bottom) * share
        far2 = np.where(far > EYE_R + 0.6, np.maximum(far, far + (EYE_R + 1.6 - far) * np.clip(np.abs(shift) / 12, 0, 1)), far)
        moved = placed(side, up + shift, far2, s)
        p[near] = moved[near]
    return p


class Joined:
    """Several shapes as one, so that where they meet they do not swell."""

    def __init__(self, parts):
        self.parts = parts
        self.low, self.high = np.min([p.low for p in parts], 0), np.max([p.high for p in parts], 0)

    def __call__(self, x, y, z):
        return np.minimum.reduce([p(x, y, z) for p in self.parts])


class Head:
    """Clay for one head, worked in millimetres and the same on both sides."""

    def __init__(self, cell=CELL):
        self.clay = Clay((-0.092, 1.455, -0.140), (0.092, 1.800, 0.112), cell)

    def ball(self, at, r, blend=8, cut=False, turn=None):
        for s in ((1, -1) if abs(at[0]) > 1e-6 else (1,)):
            t = None
            if turn is not None:
                a = np.radians(np.array(turn) * (1, s, s))
                (cx, cy, cz), (sx, sy, sz) = np.cos(a), np.sin(a)
                t = np.array([[1, 0, 0], [0, cx, -sx], [0, sx, cx]]) @ np.array([[cy, 0, sy], [0, 1, 0], [-sy, 0, cy]]) @ np.array([[cz, -sz, 0], [sz, cz, 0], [0, 0, 1]])
            shape = Ball(mm(np.array(at, float) * (s, 1, 1)), np.array(np.broadcast_to(r, 3), float) * 0.001, t)
            (self.clay.cut if cut else self.clay.add)(shape, blend * 0.001)
        return self

    def line(self, path, radii, blend=8, cut=False, flat=None, by=1.0):
        path = np.array(path, float)
        radii = np.interp(np.linspace(0, 1, len(path)), np.linspace(0, 1, len(np.atleast_1d(radii))), np.atleast_1d(radii))
        for s in ((1, -1) if np.abs(path[:, 0]).max() > 1e-6 else (1,)):
            f = None if flat is None else np.array(flat, float) * (s, 1, 1)
            parts = [Limb(mm(a * (s, 1, 1)), mm(b * (s, 1, 1)), ra * 0.001, rb * 0.001, f, by) for a, b, ra, rb in zip(path, path[1:], radii, radii[1:])]
            (self.clay.cut if cut else self.clay.add)(Joined(parts), blend * 0.001)
        return self


def neck(c, who):
    """Slimmer towards the jaw than the body's own, which it is drawn out to meet lower down."""
    soft = who.get("woman")
    c.add(Limb((0, 1.42, P.SPINE - 0.010), (0, 1.62, P.SPINE + 0.010), 0.046 if soft else 0.055, 0.035 if soft else 0.044), 0.03)
    for s in (-1, 1):
        r_ = 0.010 if soft else 0.0125
        c.add(Limb((s * 0.018, 1.45, P.SPINE + 0.044), (s * (0.031 if soft else 0.041), 1.632, P.SPINE + 0.012), r_, r_), 0.024 if soft else 0.014)
        c.add(Limb((s * 0.024, 1.46, P.SPINE - 0.026), (s * 0.022, 1.62, P.SPINE - 0.020), 0.024 if soft else 0.030, 0.017 if soft else 0.025), 0.03)
    if not soft:
        c.add(Ball((0, 1.548, P.SPINE + 0.052), (0.007, 0.011, 0.007)), 0.020)


def met(points, who):
    """Draws the bottom of a neck out to where the body's own begins."""
    body = Clay((-0.13, 1.40, -0.14), (0.13, 1.60, 0.06), 0.003)
    P.torso(body, 0.0, not who.get("woman"))
    P.neck(body, not who.get("woman"))
    mine = Clay((-0.13, 1.40, -0.14), (0.13, 1.60, 0.06), 0.003)
    neck(mine, who)
    p = np.array(points, float)
    share = np.clip((P.NECK + 0.040 - p[:, 1]) / 0.034, 0, 1)
    share = share * share * (3 - 2 * share)
    which = share > 0
    way = p[which] * (1, 0, 1) - (0, 0, P.SPINE)
    far = np.linalg.norm(way, axis=1)
    way /= far[:, None]
    # Measured all round at even heights, then smoothed, as the clay is coarser than the skin.
    turns, highs = np.radians(np.arange(0, 360, 5.0)), np.arange(P.NECK - 0.012, P.NECK + 0.052, 0.004)
    a, y = np.meshgrid(turns, highs)
    ways = np.stack([np.sin(a), np.zeros_like(a), np.cos(a)], -1).reshape(-1, 3)
    starts = np.stack([np.zeros(a.size), y.ravel(), np.full(a.size, P.SPINE)], 1)
    gap = (reach(body, starts, ways, 0.125) - reach(mine, starts, ways, 0.125)).reshape(a.shape)
    for _ in range(3):
        gap = gap * 0.5 + (np.roll(gap, 1, 1) + np.roll(gap, -1, 1)) * 0.25
        tall = np.pad(gap, ((1, 1), (0, 0)), "edge")
        gap = gap * 0.5 + (tall[:-2] + tall[2:]) * 0.25
    u = (np.degrees(np.arctan2(way[:, 0], way[:, 2])) % 360) / 5
    v = np.clip((p[which, 1] - highs[0]) / 0.004, 0, len(highs) - 1.001)
    i, j = u.astype(int) % 72, v.astype(int)
    u, v, k = u % 1, v - j, (i + 1) % 72
    more = ((gap[j, i] * (1 - u) + gap[j, k] * u) * (1 - v) + (gap[j + 1, i] * (1 - u) + gap[j + 1, k] * u) * v) * share[which]
    # It closes over the top of the body like a collar, and goes under the skin below.
    more += np.interp(p[which, 1], P.NECK + np.array((-0.004, 0.003, 0.009, 0.016, 0.040)), (-0.0045, -0.0010, 0.0016, 0.0020, 0))
    p[which] += way * more[:, None]
    return p


class Form:
    """The whole head as one smooth surface: how wide it is, and how far it comes forward and back, at each height. Millimetres."""

    def __init__(self, rows, soft=4.5):
        # rows: (height, half width, front, back, where it is widest). Above the last, it closes over as a dome.
        rows = np.array(rows, float)
        last, self.top = rows[-1], rows[-1, 0] + 74.0
        u = np.sin(np.linspace(0, np.pi / 2, 60)[1:])
        s = (1 - u ** 2.0) ** 0.5
        dome = np.stack([last[0] + u * 74.0, last[1] * s, last[4] + (last[2] - last[4]) * s, last[4] + (last[3] - last[4]) * s, np.full(len(u), last[4])], 1)
        rows = np.concatenate([rows, dome])
        self.ys = np.arange(rows[0, 0] - 30, self.top + 0.1, 0.5)
        n = int(soft * 4 / 0.5)
        k = np.exp(-(np.arange(-n, n + 1) * 0.5 / soft) ** 2 / 2)
        k /= k.sum()
        raw = [np.interp(self.ys, rows[:, 0], rows[:, i]) for i in (1, 2, 3, 4)]
        share = K.ease(100, 116, self.ys)
        self.w, self.f, self.b, self.c = (np.convolve(np.pad(v, n, "edge"), k, "valid") * (1 - share) + v * share for v in raw)

    def at(self, y):
        return (np.interp(y, self.ys, v) for v in (self.w, self.f, self.b, self.c))

    def front(self, x, y, out=0.0):
        """The place on the face at this side and height, so far out from it."""
        w, f, _, c = self.at(y)
        return np.array((x, y, c + (f - c) * np.sqrt(max(1 - (x / w) ** 2, 0.0)) + out))

    def clay(self, clay, relief):
        _, (x, y, z) = clay.points()
        x, y, z = x * 1000, (y - 1.6) * 1000, z * 1000
        w, f, b, c = self.at(y)
        w = np.maximum(w, 0.4)
        dz = z - c
        k = np.sqrt((x / w) ** 2 + (dz / np.maximum(np.where(dz > 0, f - c, c - b), 0.4)) ** 2) - 1
        steep = np.sqrt(sum(g ** 2 for g in np.gradient(k, clay.cell * 1000)))
        d = np.maximum(np.clip(k / np.maximum(steep, 1e-3), -30, 30), y - self.top)
        d -= relief(np.abs(x), y) * K.ease(-5, 25, z)
        clay.d = np.minimum(clay.d, (d * 0.001).astype(np.float32))


# Height, half width, front, back, where it is widest.
MAN = [(-22, 14, 50, 6, 24), (-16, 27, 59, -8, 14), (-8, 37, 61.5, -22, 6), (4, 46, 60, -36, 0), (19, 54, 61.5, -56, -5), (36, 59.5, 61, -76, -10), (55, 63.5, 58, -94, -14), (78, 66.5, 56, -107, -20),
       (97, 68, 60.5, -112, -25), (105, 68.5, 61, -113, -26)]
WOMAN = [(-16, 11, 47, 10, 26), (-11, 21, 55, -4, 16), (-3, 31, 57.5, -18, 8), (8, 40.5, 56.5, -34, 1), (22, 49.5, 58, -52, -5), (38, 56, 58, -74, -10), (56, 60.5, 55.5, -92, -14), (78, 63.5, 53.5, -105, -20),
         (97, 65.5, 58, -112, -25), (105, 66.5, 59.5, -113, -26)]


def features(who):
    """What stands out from the smooth form and what sinks into it, in millimetres, at each place seen from the front (x is always positive)."""
    g = lambda name, usual: who.get(name, usual)  # noqa: E731
    soft = who.get("woman")
    m, wide, full = g("mouth_y", 19.0), g("mouth", 24), g("full", 1.0)
    rise, drop = 5.6 + full * 1.5, 7.6 + full * 1.6

    def bump(x, y, cx, cy, rx, ry, turn=0):
        a = np.radians(turn)
        u, v = (x - cx) * np.cos(a) + (y - cy) * np.sin(a), (y - cy) * np.cos(a) - (x - cx) * np.sin(a)
        return np.exp(-(u / rx) ** 2 - (v / ry) ** 2)

    def along(x, y, path, wide_, sizes):
        best, size = np.full(x.shape, 1e9, np.float32), np.zeros(x.shape, np.float32)
        for i, ((ax, ay), (bx, by)) in enumerate(zip(path, path[1:])):
            t = np.clip(((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / ((bx - ax) ** 2 + (by - ay) ** 2), 0, 1)
            d = np.hypot(x - ax - (bx - ax) * t, y - ay - (by - ay) * t)
            size = np.where(d < best, sizes[i] + (sizes[i + 1] - sizes[i]) * t, size)
            best = np.minimum(best, d)
        return size * np.exp(-(best / wide_) ** 2)

    def relief(x, y):
        d = along(x, y, [(0, 97), (12, 97), (28, 101), (44, 99), (56, 90)], 9.0, np.array((1.5, 2.6, 2.8, 2.6, 1.6)) * g("heavy", 1.0))
        d -= bump(x, y, 31, 85, 19, 11, -4) * g("deep", 5.0) + bump(x, y, 16.5, 84, 6.5, 9) * 3.0
        d += bump(x, y, 47, 65, 17, 9, 18) * g("bone", 2.2) + bump(x, y, 36, 46, 17, 17) * g("full_cheek", 1.5)
        d -= bump(x, y, 50, 34, 13, 16) * g("gaunt", 0.0)
        # The mouth's own roundness, the groove above it and the dip below.
        d += bump(x, y, 0, m + 2, 25, 17) * 2.6
        d += (bump(x, y, 4.6, m + 12.5, 2.2, 6) - bump(x, y, 0, m + 13, 2.6, 6.5) * 1.6) * 0.8
        d -= bump(x, y, 0, m - 14.5, 17, 5.0) * 2.6
        d += bump(x, y, 0, -4 if soft else -8, 12 if soft else 17, 9) * g("chin_out", 3.0)
        # Lips: rolled out from the line between them, thinning to the corners.
        t = np.clip(x / wide, 0, 1.3)
        line = m - g("down", 0.3) * t ** 3 - 0.7 * np.exp(-(x / 4.5) ** 2) + 0.5 * np.exp(-((x - 9) / 6) ** 2)
        taper = np.clip(1 - t ** 2.4, 0, 1)
        bow = np.interp(t, (0, 0.10, 0.24, 0.6, 1), (0.84, 0.90, 1.0, 0.74, 0.25))
        u, v = (y - line) / np.maximum(rise * bow, 0.5), (line - y) / np.maximum(drop * np.interp(t, (0, 0.4, 0.8, 1), (1, 0.93, 0.60, 0.3)), 0.5)
        upper = np.where((u > 0) & (u < 1.3), np.sin(np.pi * np.clip(u / 1.3, 0, 1) ** 0.70), 0)
        lower = np.where((v > 0) & (v < 1.2), np.sin(np.pi * np.clip(v / 1.2, 0, 1) ** 0.75), 0)
        d += taper ** 0.7 * (upper * (1.7 + full * 0.8) + lower * (2.4 + full * 1.0))
        d -= np.exp(-((y - line) / 1.0) ** 2) * np.clip(1.05 - t, 0, 0.25) * 4 * 0.45
        d -= bump(x, y, wide + 1.5, m - 0.6, 4.0, 4.0) * 0.8
        # The fold from nose to mouth.
        w = g("wing", 16.5)
        d -= along(x, y, [(w + 2.5, 52), (w + 8, 42), (wide + 7, m + 8), (wide + 8, m - 3)], 3.6, np.array((0.7, 1.0, 0.8, 0.1)) * g("fold", 0.6))
        return d
    return relief


def sculpt(who):
    """One smooth form with its features in relief, then the nose, the neck and room for the eyes. who holds what makes this head theirs."""
    g = lambda name, usual: who.get(name, usual)  # noqa: E731
    soft = who.get("woman")
    h = Head()
    rows = np.array(WOMAN if soft else MAN, float)
    # Only the jaw and cheeks differ from one person to another.
    rows[:, 1] += np.interp(rows[:, 0], (-22, -8, 19, 55, 90), (g("chin", 0), g("chin", 0), g("jaw", 0), g("cheek", 0), 0))
    form = who["form"] = Form(rows)
    form.clay(h.clay, features(who))
    # Under the jaw: up from the chin to the ear.
    _, (x, y, z) = h.clay.points()
    y, z = (y - 1.6) * 1000, z * 1000
    chin_y = -14.0 if soft else -20.0
    under = (chin_y + np.interp(z, (-60, -8, 20, 44, 62), (40, 23, 10, 2, 0)) + np.abs(x * 1000) * 0.08 - y) * 0.88
    h.clay.d = -soft_min(-h.clay.d, (-under * 0.001).astype(np.float32), 0.012)
    neck(h.clay, who)
    thin = 11 if soft else 1
    h.ball((0, 22, -44), (48 - thin, 60, 40 - thin), 26)
    at = form.front
    # The nose: a bridge, sides that slope to the cheeks, tip and wings.
    root, tip, wing, thick = g("root", 59.0), np.array(g("tip", (0, 50, 82)), float), g("wing", 16.5), g("bridge", 5.5)
    middle = (root + tip[2]) / 2 + g("hook", 0)
    h.line([(0, 92, root - thick), (0, 74, middle - thick), (0, tip[1] + 5, tip[2] - 9.5)], (thick, thick + 0.3, 7.6), 9)
    h.line([at(6, 80, -7), (7.5, 64, 55), (wing - 8.5, tip[1] + 1, 60.5)], (5.0, 6.5, 7.5), 9)
    h.ball(tip - (0, 0, 9), g("tip_r", (9.0, 7.8, 9.0)), 6)
    h.ball((wing - 5.4, tip[1] - 2.0, 61.5), (5.2, 6.0, 8.0), 4, False, (0, 18, 0))
    h.line([(0, tip[1] - 6.5, 60), (0, tip[1] - 4.8, tip[2] - 9)], (3.0, 3.4), 3)
    h.ball((6.6, tip[1] - 8.4, 66.5), (3.2, 3.4, 5.6), 2.0, True, (0, 18, 0))
    # Room for the eye and its lids.
    h.ball(EYE, EYE_R + 1.3, 7)
    for s in (1, -1):
        h.clay.cut(Slit(who, s), 0.0008)
    # Cut off level where the body begins.
    P.keep_only(h.clay, P.Below(1, P.NECK - 0.004, -1))
    return h


def eyeball(s, rings=14, sides=18):
    points, faces = P.ball(EYE * (s, 1, 1), EYE_R, rings, sides)
    return points, facing_out(points, faces, EYE * (s, 1, 1))[1]


def ear(who, cell=0.0011):
    """One ear, on its own finer clay: rim, inner fold, bowl and lobe."""
    size, out = who.get("ears", (1.0, 0.42))
    c = Clay((0.052, 1.600, -0.065), (0.112, 1.735, 0.022), cell)

    def at(u, v, w=0.0):
        # u back, v up, w away from the head.
        u, v = u * size, v * size
        return mm((67.5 + w + max(u, 0) * out, 72 + v + u * 0.12, -13 - u * 0.92 + v * 0.10))
    flat = np.array((0.92, 0, out))
    for a, b, ra, rb in (((8, 14), (13, 8), 14, 13), ((9, 2), (9, -8), 11, 8), ((6, -11), (7, -15), 8.5, 8)):
        c.add(Limb(at(*a, -1), at(*b, -1), ra * 0.001 * size, rb * 0.001 * size, flat, 0.20), 0.004)
    rim = [(1, 6, 0), (-1, 15, 1), (5, 26, 1.5), (14, 30, 2), (23, 25, 2), (26, 14, 2), (24, 2, 2), (18, -9, 1.0), (13, -15, 0)]
    c.add(Joined([Limb(at(*a), at(*b), 0.0030 * size, 0.0030 * size) for a, b in zip(W.eased(rim, 30), W.eased(rim, 30)[1:])]), 0.0025)
    fold = [(10, 23, 1), (16, 16, 1.6), (17, 5, 2), (13, -6, 1.6), (8, -11, 1)]
    c.add(Joined([Limb(at(*a), at(*b), 0.0026 * size, 0.0026 * size) for a, b in zip(W.eased(fold, 20), W.eased(fold, 20)[1:])]), 0.003)
    c.add(Limb(at(0, 2, 1), at(1, -6, 1.5), 0.0035 * size, 0.0032 * size), 0.004)
    c.cut(Ball(at(8, 1, 4), np.array((5.5, 9.5, 7.0)) * 0.001 * size), 0.003)
    c.add(Limb(at(4, 8, -5), at(4, -8, -5), 0.007, 0.006), 0.006)
    return c


def mirrored(points, faces):
    return np.asarray(points) * (-1, 1, 1), [f[::-1] for f in faces]


PEOPLE = {
    1: dict(skin="Skin", hair="HairGrey", style="crop", beard="short", brow_tall=9.5, brow_line=((11, 96), (26, 101), (41, 102.5), (54, 96)), heavy=1.0, jaw=1.5, chin=1, root=59, hook=1.5, tip=(0, 49, 83), wing=17, bridge=5.8,
            fold=0.7, full=0.7, mouth=24.5, mouth_y=19, down=1.2, open=(20.0, -20.0), tilt=1.0, corners=(-48, 60), ears=(0.90, 0.26),
            shade=0x4a4744, hairs=(0x2f2b28, 0x625c56, 0x9a928a), socket=0.6, flush=0.9, roots=0.8, iris=(0x6f93a5, 0x2a4350), iris_size=0.46, red=0x8f5a4c, rouge=0.55, lash=0.5, lash_long=1.0,
            creases=[([(3, 121), (20, 123), (38, 119)], 1.2, 0.20), ([(5, 131), (22, 133), (38, 129)], 1.2, 0.14), ([(22, 67), (33, 63.5), (44, 67)], 2.6, 0.13)]),
    5: dict(skin="SkinOlive", hair="HairDark", style="tied", brow_tall=6.2, brow_line=((12, 97), (26, 101), (41, 103.5), (54, 98)), woman=True, heavy=0.35, bone=1.2, deep=3.2, full_cheek=2.2, chin_out=2.4,
            root=55, hook=-0.6, tip=(0, 52, 76.5), tip_r=(7.4, 6.8, 8.0), wing=14.0, bridge=4.6,
            fold=0.0, full=1.5, mouth=22, mouth_y=22, down=0.0, open=(22.0, -20.0), tilt=3.5, corners=(-49, 62), ears=(0.80, 0.22),
            shade=0x20140e, socket=0.4, flush=1.0, roots=0.8, iris=(0x94683a, 0x3f2612), iris_size=0.48, red=0xa0594c, rouge=0.65, lash=0.9, lash_long=2.0,
            creases=[], scars=[([(36, 66), (42, 55), (43, 45)], 0.5, 1)]),
}


def strained(p):
    """The face of someone swinging, or in pain: brows drawn down and in, cheeks up, mouth set. Millimetres."""
    p = np.asarray(p, float)
    side = np.sign(p[:, :1])
    q = p * np.concatenate([side, np.ones((len(p), 2))], 1)
    moved = np.zeros_like(q)
    for at, r_, by in (((10, 98, 60), (15, 11, 24), (-1.8, -3.6, 0.6)), ((40, 102, 46), (17, 11, 24), (-0.8, -1.8, 0)), ((38, 62, 46), (17, 12, 22), (0, 1.9, 0.7)),
                       ((14, 52, 66), (9, 9, 14), (0.7, 1.3, 0)), ((25, 25, 57), (10, 9, 15), (1.6, -0.9, -0.6)), ((0, 25, 74), (16, 6, 12), (0, 0, -0.8))):
        moved += np.exp(-(((q - at) / r_) ** 2).sum(1))[:, None] * by
    moved[:, :1] *= side
    return p + moved * 1.6


def turned(p, middle, side, up):
    """An eyeball turned so many degrees."""
    a, b = np.radians(side), np.radians(up)
    q = np.asarray(p, float) - middle
    q = np.stack([q[:, 0], q[:, 1] * np.cos(b) + q[:, 2] * np.sin(b), q[:, 2] * np.cos(b) - q[:, 1] * np.sin(b)], 1)
    return np.stack([q[:, 0] * np.cos(a) + q[:, 2] * np.sin(a), q[:, 1], q[:, 2] * np.cos(a) - q[:, 0] * np.sin(a)], 1) + middle


MOVES = ("Blink", "Strain", "Side", "Up")


def held(points):
    """Which bones carry each place: the head, handing over to the neck as the body's own does."""
    p = np.asarray(points, float)
    lower = P.weigh(p)
    share = K.ease(1.525, 1.590, p[:, 1] + np.clip(p[:, 2], 0, 0.05) * 1.3)
    out = []
    for w, s in zip(lower, share):
        w = {k: v * (1 - s) for k, v in w.items()}
        w["head"] = w.get("head", 0) + s
        out.append({k: v for k, v in w.items() if v > 0.002})
    return out


def above(points, faces, low):
    """Leaves out what is lower than this."""
    kept = [f for f in faces if points[list(f), 1].min() > low]
    used = np.unique(np.array(kept))
    place = np.full(len(points), -1)
    place[used] = np.arange(len(used))
    return points[used], [tuple(place[list(f)]) for f in kept]


def made(number, folder=None):
    who = PEOPLE[number]
    h = sculpt(who)
    points, faces = skin(h.clay)
    ear_clay = ear(who)
    e_points, e_faces = skin(ear_clay)
    settled = met(points, who)
    image = K.paint(number, who, points, settled, faces, h.clay, (e_points, e_faces, ear_clay), os.path.join(folder or HERE, f"Face_{number}.jpg"))

    back = lambda p: (np.asarray(p) - (0, 1.6, 0)) * 1000  # noqa: E731
    face = lambda p: (p[:, 2] > 0.022) & (p[:, 1] > 1.585) & (p[:, 1] < 1.722)  # noqa: E731
    middle = lambda p: face(p) & (np.abs(p[:, 0]) < 0.050) & (p[:, 2] > 0.045)  # noqa: E731
    points = settled
    # The flat cut at the foot is left open.
    foot = points[:, 1].min() + 0.0006
    faces = [f for f in faces if points[list(f), 1].max() > foot]
    points, faces = facets(*above(points, faces, 0), 700, [(lambda p: np.linalg.norm(np.abs(back(p)) * (1, 1, 1) - EYE, axis=1) < 26, 1700), (lambda p: (p[:, 1] < 1.585) & (p[:, 2] < 0.022), 900), (middle, 1500), (face, 500)])
    piece = Piece(f"Face {number}")
    piece.image, piece.places, piece.moves = image, [], {m: [] for m in MOVES}


    def put(p, f, places, moves=None):
        # What crosses the back of the head is laid on past the edge of the picture.
        p, places = np.asarray(p, float), np.asarray(places, float)
        over = {}
        extra, spots, laid = [], [], []
        for ring in f:
            u = places[list(ring), 0]
            if np.ptp(u) > 0.5:
                ring = tuple(i if places[i, 0] > 0.5 else over.setdefault(i, len(p) + len(over)) for i in ring)
            laid.append(ring)
        for i in over:
            extra.append(p[i])
            spots.append(places[i] + (1, 0))
        piece.add(np.concatenate([p, np.array(extra).reshape(-1, 3)]), laid, "Face", weigh=held)
        piece.places += places.tolist() + [list(q) for q in spots]
        moves = moves or {"Strain": mm(strained(lidded(back(p), who, 0, 0.8))), "Blink": mm(lidded(back(p), who, 1)), "Up": mm(lidded(back(p), who, 0, 0, 1))}
        for m in MOVES:
            to = moves.get(m, p)
            piece.moves[m] += np.concatenate([to, to[list(over)]]).tolist()

    put(points, faces, K.globe((points - (0, 1.6, 0)) * 1000))
    e_points, e_faces = facets(e_points, e_faces, 460)
    spots = K.ear_place((e_points - (0, 1.6, 0)) * 1000)
    spots = K.patch(K.EAR, spots[:, 0], spots[:, 1])
    put(e_points, e_faces, spots)
    put(*mirrored(e_points, e_faces), spots)
    for s in (1, -1):
        p, f = eyeball(s)
        flat = (p - EYE * (s, 1, 1)) / EYE_R
        # Everything behind is hidden: it is drawn in to the edge.
        put(mm(p), f, K.patch(K.BALL, flat[:, 0] * 0.49 + 0.5, flat[:, 1] * 0.49 + 0.5),
            {"Side": mm(turned(p, EYE * (s, 1, 1), 18, 0)), "Up": mm(turned(p, EYE * (s, 1, 1), 0, 13))})
    # A line of lashes along each upper lid, darker and longer on some.
    lash, long = who.get("lash", 0.5), who.get("lash_long", 2.2)
    for s in (1, -1):
        ci, co = who.get("corners", (-50, 57))
        n = 40
        side = np.linspace(ci + 3, co + 1, n)

        def fringe(**how):
            top = edges(who, side, **how)[0]
            jag = np.where(np.arange(n) % 2, 1.0, 0.78) * np.interp(np.linspace(0, 1, n), (0, 0.3, 0.8, 1), (0.35, 0.8, 1.15, 0.9))
            shut = how.get("close", 0)
            return np.concatenate([placed(side, top - 1.2, EYE_R + 0.9, s), placed(side, top + 2.0, EYE_R + 2.15, s), placed(side + 4 * jag, top + (6 - 15 * shut) * jag, EYE_R + 2.1 + long * jag, s)])
        p = fringe()
        f = []
        for i in range(n - 1):
            for a, b in ((0, 1), (1, 2)) if long > 3 else ((0, 1),):
                q = (a * n + i, a * n + i + 1, b * n + i + 1, b * n + i)
                f += [q, q[::-1]]
        piece.add(mm(p), f, "Soot", "head")
        piece.places += [None] * len(p)
        for m, how in (("Blink", dict(close=1.0)), ("Strain", dict(squint=0.8)), ("Up", dict(up_=1.0)), ("Side", {})):
            piece.moves[m] += mm(fringe(**how)).tolist()
    scalp = W.Scalp(h.clay)
    rng = np.random.default_rng(number)
    out = [piece]
    for kind, table, name in (("style", W.STYLES, "Hair"), ("beard", W.BEARDS, "Beard")):
        if who.get(kind):
            grown = Piece(f"{name} {number}")
            table[who[kind]](grown, who, scalp, rng)
            painted(grown, who["hair"], image)
            out.append(grown)
    if who.get("woman"):
        for q in out:
            q.points = drawn(q.points).tolist()
            for m, to in getattr(q, "moves", {}).items():
                q.moves[m] = drawn(to).tolist()
    return out


def painted(piece, surface, image):
    """Hair takes its colour from the same picture as the skin beneath it, so that it fades in at the edges."""
    spots = K.globe((np.array(piece.points) - (0, 1.6, 0)) * 1000)
    piece.image, piece.places = image, [list(q) for q in spots]
    over = {}
    for k, (ring, s) in enumerate(piece.faces):
        if s != surface:
            continue
        if np.ptp(spots[list(ring), 0]) > 0.5:
            for i in ring:
                if spots[i, 0] < 0.5 and i not in over:
                    over[i] = len(piece.points)
                    piece.points.append(piece.points[i])
                    piece.weights.append(piece.weights[i])
                    piece.places.append([spots[i, 0] + 1, spots[i, 1]])
            ring = tuple(over.get(i, i) if spots[i, 0] < 0.5 else i for i in ring)
        piece.faces[k] = (ring, "Face")


def for_the_game(number):
    """Writes one person's head where the game's builder looks for it: Head_1.txt here, and its picture beside the models."""
    pieces = made(number, os.path.join(HERE, "..", "Assets", "_Project", "Models", "People"))
    for piece in pieces:
        her = bool(PEOPLE[number].get("woman"))
        piece.points = list(P.proportioned(P.grown(piece.points), her))
        for move, to in getattr(piece, "moves", {}).items():
            piece.moves[move] = list(P.proportioned(P.grown(to), her))
    write(pieces, {}, os.path.join(HERE, f"Head_{number}.txt"))
    return pieces


if __name__ == "__main__":
    import time
    began = time.time()
    asked = sys.argv[sys.argv.index("--") + 1:]
    for number in map(int, asked[1:]):
        if asked[0] == "game":
            print("FACE", number, [(p.name, len(p.faces)) for p in for_the_game(number)], round(time.time() - began, 1))
            continue
        pieces = made(number, os.path.dirname(asked[0]))
        print("FACE", number, [(p.name, len(p.faces)) for p in pieces], round(time.time() - began, 1))
        if os.environ.get("MOVE"):
            pieces[0].points = pieces[0].moves[os.environ["MOVE"]]
        picture(pieces, [((0, 1.675, -0.01), side, high, wide) for side, high, wide in ((0, 0, 0.27), (35, 4, 0.27), (90, 0, 0.27), (-20, -18, 0.27))] , asked[0].replace(".png", f"_{number}.png"), 700, 4)
