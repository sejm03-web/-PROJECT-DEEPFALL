"""Paints the players' hands (0.15.1): for each person a picture of their skin and one of its relief, and for each build one of how it shines.

Everything is worked out from where a place is on the open right hand, in millimetres from the wrist: x to the fingertips, y out of the back of the hand,
z towards the thumb. So nothing breaks where the picture is cut, and the same hand can be worn harder or softer."""
import functools
from concurrent.futures import ThreadPoolExecutor
import os
import sys

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import hands as A  # noqa: E402
import people as P  # noqa: E402
from sculpt import noise  # noqa: E402
from skins import FLESH, ease, lay, mix, rgb  # noqa: E402

SIZE = int(os.environ.get("HANDS_PICTURE", 2048))
HALF = SIZE // 2
ORDER = ("thumb",) + A.FINGERS
# Each nail: where it starts and ends along the last bone, which way it faces from the top of the finger in degrees, and half its width likewise.
NAILS = {
    False: {"thumb": (15.2, 31.5, 0, 56), "index": (12.6, 28.4, -5, 60), "middle": (12.2, 27.8, -4, 52), "ring": (14.4, 29.6, -16, 50), "pinky": (13.6, 22.2, -6, 50)},
    True: {"thumb": (15.0, 29.5, 0, 58), "index": (12.4, 27.0, 1, 62), "middle": (11.8, 26.0, 1, 54), "ring": (13.8, 27.8, -12, 52), "pinky": (12.6, 20.4, -2, 50)},
}
WAYS = {"thumb": np.array((0.43, 0.50, 0.75))}


def measures(points, rings):
    """Which way each place faces, and how sunk it is among its neighbours close by and further off, in millimetres."""
    out = np.zeros_like(points)
    turned = np.cross(points[rings[:, 2]] - points[rings[:, 0]], points[rings[:, 3]] - points[rings[:, 1]])
    for k in range(4):
        np.add.at(out, rings[:, k], turned)
    out /= np.linalg.norm(out, axis=1, keepdims=True) + 1e-12
    sunk = [((A.smooth(points, rings, n) - points) * out).sum(1) * 1000 for n in (3, 40)]
    return out, sunk


@functools.lru_cache(None)
def spread(her):
    """The right hand laid out on its half of the picture: for each pixel its place, which way it faces, how sunk it is, and the picture's own directions there."""
    points, rings, uv, _, _ = A.hand(her, 2)
    facing, (small, large) = measures(points, rings)
    q = (points - P.WRIST) * 1000
    # Which way across and up the picture run over the skin.
    a, b, d = uv[:, 1] - uv[:, 0], uv[:, 3] - uv[:, 0], q[rings]
    e, f = d[:, 1] - d[:, 0], d[:, 3] - d[:, 0]
    whole = a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]
    whole = np.where(np.abs(whole) < 1e-12, 1e-12, whole)[:, None]
    across, up = (e * b[:, 1:] - f * a[:, 1:]) / whole, (f * a[:, :1] - e * b[:, :1]) / whole
    unit = lambda v: v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-9)  # noqa: E731
    across, up = unit(across), unit(up)
    corner = np.arange(len(rings) * 4).reshape(-1, 4)
    flat = rings.ravel()
    fields = np.column_stack([q[flat], facing[flat], small[flat], large[flat], np.repeat(across, 4, 0), np.repeat(up, 4, 0)])
    laid = lay(points[flat], corner, fields, uv.reshape(-1, 2), (SIZE // 2, HALF // 2), None, 8)
    # Everything here changes slowly, so it is laid at half size, evened out and drawn out.
    for axis in (0, 1):
        for _ in range(2):
            edge = np.concatenate([np.take(laid, [0], axis), laid, np.take(laid, [-1], axis)], axis)
            n = laid.shape[axis]
            laid = np.take(edge, np.arange(n), axis) * 0.25 + np.take(edge, np.arange(1, n + 1), axis) * 0.5 + np.take(edge, np.arange(2, n + 2), axis) * 0.25
    for axis in (0, 1):
        at = (np.arange(laid.shape[axis] * 2) + 0.5) / 2 - 0.5
        low = np.clip(np.floor(at).astype(int), 0, laid.shape[axis] - 2)
        t = np.clip(at - low, 0, 1).reshape((-1, 1, 1) if axis == 0 else (1, -1, 1))
        laid = np.take(laid, low, axis) * (1 - t) + np.take(laid, low + 1, axis) * t
    # Only what is on the hand, or just beside it, is painted.
    place = (uv.reshape(-1, 4, 2).mean(1) * (HALF, SIZE)).astype(int)
    near = np.zeros((SIZE, HALF), bool)
    near[np.clip(place[:, 1], 0, SIZE - 1), np.clip(place[:, 0], 0, HALF - 1)] = True
    for axis in (0, 1):
        n = 26 * SIZE // 2048 if axis == 0 else 14 * SIZE // 2048
        c = np.cumsum(np.pad(near.astype(int), [(n + 1, n) if a == axis else (0, 0) for a in (0, 1)]), axis)
        size = near.shape[axis]
        near = np.take(c, np.arange(2 * n + 1, 2 * n + 1 + size), axis) - np.take(c, np.arange(size), axis) > 0
    laid = laid[near]
    n = unit(laid[..., 3:6])
    t = unit(laid[..., 8:11] - n * (laid[..., 8:11] * n).sum(-1, keepdims=True))
    b = laid[..., 11:14] - n * (laid[..., 11:14] * n).sum(-1, keepdims=True)
    b = unit(b - t * (b * t).sum(-1, keepdims=True))
    return near, (laid[..., :3], n, laid[..., 6], laid[..., 7], t, b)


def along(p):
    """For each place: the finger it is nearest, millimetres past each of that finger's joints, and degrees round from the top of it. Also how much it is finger and not palm."""
    best = np.full(p.shape[:-1], 1e9)
    which = np.zeros(p.shape[:-1], int)
    past = np.zeros(p.shape[:-1] + (3,))
    round_ = np.zeros(p.shape[:-1])
    lines = A.bones()
    for k, name in enumerate(ORDER):
        line = (lines[name] - P.WRIST) * 1000
        far, here, turn = np.full(best.shape, 1e9), np.zeros(past.shape), np.zeros(best.shape)
        for i in range(3):
            way = line[i + 1] - line[i]
            long_ = np.linalg.norm(way)
            way = way / long_
            s = (p - line[i]) @ way
            off = p - line[i] - np.clip(s, 0, long_ if i < 2 else 1e9)[..., None] * way
            d = np.linalg.norm(off, axis=-1)
            near = d < far
            up = WAYS.get(name, np.array((0, 1.0, 0)))
            up = up - way * (up @ way)
            up = up / np.linalg.norm(up)
            far = np.where(near, d, far)
            turn = np.where(near, np.degrees(np.arctan2(off @ np.cross(way, up), off @ up)), turn)
            here[..., i] = s
        closer = far < best
        best, which, round_ = np.where(closer, far, best), np.where(closer, k, which), np.where(closer, turn, round_)
        past = np.where(closer[..., None], here, past)
    finger = np.where(which == 0, ease(2, 14, past[..., 0]), ease(8, 22, past[..., 0]))
    return which, past, round_, finger


def line(p, path, wide):
    """1 along a line of places seen from above (x, z), thinning to its ends."""
    best = np.full(p.shape[:-1], 1e9)
    path = np.array(path, float)
    # Rounded off, so no line has corners.
    for _ in range(3):
        q = np.repeat(path, 2, 0)
        q[1:-1:2] = path[:-1] * 0.75 + path[1:] * 0.25
        q[2::2] = path[:-1] * 0.25 + path[1:] * 0.75
        path = q
    for i, (a, b) in enumerate(zip(path, path[1:])):
        ab = b - a
        if ab @ ab < 1e-9:
            continue
        t = np.clip(((p[..., 0] - a[0]) * ab[0] + (p[..., 2] - a[1]) * ab[1]) / (ab @ ab), 0, 1)
        whole = (i + t) / (len(path) - 1)
        thin = np.maximum(np.sin(np.pi * np.clip(whole * 0.9 + 0.05, 0, 1)), 0.25)
        best = np.minimum(best, np.hypot(p[..., 0] - a[0] - ab[0] * t, p[..., 2] - a[1] - ab[1] * t) / thin)
    return np.exp(-(best / wide) ** 2)


VEINS = [
    ([(-60, 6), (-20, 2), (6, 8), (30, 20), (56, 23), (84, 25)], 1.5), ([(30, 20), (42, 8), (62, -1), (90, 1)], 1.3), ([(-50, -14), (-8, -12), (18, -16), (44, -23), (88, -23)], 1.4),
    ([(18, -16), (36, -8), (52, -10), (74, -11)], 1.1), ([(42, 8), (50, 14), (56, 23)], 0.9), ([(44, -23), (52, -10)], 0.9), ([(-30, 16), (0, 24), (22, 32)], 1.2),
]
PALM = [([(86, 44), (79, 30), (68, 17), (52, 9), (34, 6), (18, 9), (6, 15)], 1.3, 0.95), ([(85, 43), (77, 27), (70, 9), (61, -9), (50, -25), (42, -32)], 1.2, 0.75),
        ([(74, -46), (78, -32), (84, -15), (89, 1), (97, 12), (106, 17)], 1.2, 0.85), ([(20, -2), (40, -6), (62, -5), (80, -2)], 0.9, 0.28), ([(4, 25), (1, 8), (1, -8), (4, -26)], 1.1, 0.7),
        ([(-5, 23), (-8, 6), (-7, -9), (-4, -24)], 1.0, 0.4), ([(66, 14), (60, 22), (57, 31)], 0.7, 0.30), ([(46, 8), (40, 16), (38, 25)], 0.7, 0.28), ([(58, -12), (66, -22), (70, -31)], 0.7, 0.25),
        ([(30, -20), (44, -25), (56, -34)], 0.7, 0.22), ([(82, -20), (76, -16), (70, -17)], 0.6, 0.25)]
SPAN = [None, (43, 27), (46, 31), (43, 29), (34, 22)]


def cells(p, size, seed):
    """Places scattered about, one to each block of space: how far the nearest is, how far the next, and a number of its own for the nearest."""
    q = p / size
    home = np.floor(q).astype(np.int64)
    near, after, own = (np.full(p.shape[:-1], 9.0) for _ in range(3))
    for step in np.ndindex(3, 3, 3):
        c = home + np.array(step) - 1
        mixed = (c[..., 0] * 73856093 ^ c[..., 1] * 19349663 ^ c[..., 2] * 83492791 ^ (seed + 7) * 2654435) & 0xffffffff
        rolls = []
        for k in range(4):
            mixed = (mixed * 1103515245 + 12345 + k * 7919) & 0xffffffff
            mixed ^= mixed >> 15
            rolls.append((mixed & 0xffff) / 65535)
        d = np.linalg.norm(c + np.stack(rolls[:3], -1) - q, axis=-1)
        closer = d < near
        after = np.where(closer, near, np.minimum(after, d))
        own = np.where(closer, rolls[3], own)
        near = np.where(closer, d, near)
    return near * size, after * size, own


def wrinkled(d, turn, p, seed, reach, apart):
    """Folds across the back of a joint: close together, bowed and broken, dying away from the middle. 0 to 1, 1 in the fold."""
    bow = d + 0.42 * noise(p, 7.5, seed) + 0.14 * noise(p, 1.6, seed + 1) - 0.00042 * turn ** 2 * np.sign(d)
    fold = np.clip(np.cos(2 * np.pi * bow / apart), 0, 1) ** 2
    return fold * np.exp(-(d / reach) ** 2) * ease(78, 48, np.abs(turn)) * (0.70 + 0.35 * noise(p * (0.5, 1, 1), 4.0, seed + 2))


class Hand:
    """One person's hand: what is where on it. p may be moved a little to feel for slopes; which way each place faces stays."""

    def __init__(self, who, her, side, p, facing):
        self.who, self.p, seed = who, p, who.get("seed", 1) * 10 + (3 if side < 0 else 0)
        self.seed = seed
        which, past, turn, finger = along(p)
        self.which, self.past, self.turn, self.finger = which, past, turn, finger
        back = np.where(finger > 0.5, np.cos(np.radians(turn)), facing[..., 1])
        back = facing[..., 1] * (1 - finger) + np.cos(np.radians(turn)) * finger
        self.back, self.front = ease(-0.05, 0.45, back), ease(0.05, -0.45, back)
        thumb = which == 0
        g = who.get
        age = g("age", 0.3)
        # The back of the joints, then the creases beneath them.
        d2, d3 = past[..., 1], past[..., 2]
        self.folds = np.maximum(np.where(thumb, 0, wrinkled(d2, turn, p, seed + 20, 4.6, 2.9)), wrinkled(np.where(thumb, d3, d3), turn, p, seed + 24, 3.4, 1.9) * 0.8) * finger
        self.folds = np.maximum(self.folds, wrinkled(d2, turn, p, seed + 28, 4.6, 2.4) * thumb * 0.7)
        under = lambda d, at, wide: np.exp(-((d - at + 0.8 * noise(p, 7.0, seed + 31) + 0.22 * noise(p, 1.6, seed + 32)) / wide / 1.35) ** 2) * self.front * (0.72 + 0.38 * noise(p, 4.0, seed + 33))  # noqa: E731
        crease = np.maximum(under(d2, 0.6, 0.55), under(d2, -2.6, 0.45) * 0.8) * np.where(thumb, 0.6, 1)
        crease = np.maximum(crease, np.maximum(under(d3, 0.0, 0.5), under(d3, 2.2, 0.35) * 0.35))
        crease = np.maximum(crease, np.where(thumb, 0, under(past[..., 0], 21.5, 0.6)) * ease(16, 20, past[..., 0]))
        self.crease = crease * ease(4, 16, past[..., 0])
        rough = np.stack([noise(p, 9.0, seed + 35), np.zeros(p.shape[:-1]), noise(p, 9.0, seed + 36)], -1) * 1.1
        q = p + rough
        flat = self.front * (1 - finger)
        self.palm = np.max([line(q, path, wide) * deep for path, wide, deep in PALM], 0) * flat
        # Under the skin of the back: cords to each knuckle, and veins between them.
        cords = 0
        for k, name in enumerate(A.FINGERS):
            across = P.FINGERS[name][0] * 1000
            cords = np.maximum(cords, line(p, [(4, across * 0.30 + 2), (40, across * 0.62 + 1), (P.FINGERS[name][1] * 1000 - 4, across)], 2.5))
        self.cords = cords * self.back * (1 - finger) * ease(14, 52, p[..., 0]) * ease(96, 62, p[..., 0])
        self.veins = np.max([line(p + rough * 1.6, path, wide * 1.75) for path, wide in VEINS], 0) * self.back * (1 - finger) * ease(90, 58, p[..., 0])
        # Nails.
        start, end, faces, half = (np.array([A_[i] for A_ in (NAILS[her][n] for n in ORDER)])[which] for i in range(4))
        x = (turn - faces) / half
        bed = start + 2.4 * np.abs(x) ** 2.6
        self.in_nail = np.minimum(np.minimum((d3 - bed) / 0.8, (1 - np.abs(x)) * half * 0.16 / 0.8), (end - d3) / 0.8)
        self.nail = ease(-0.5, 0.5, self.in_nail) * finger
        self.up_nail = np.clip((d3 - start) / (end - start), 0, 1)
        self.nail_x = x
        self.tip = finger * ease(8, 20, d3)
        # The grain of skin: small lozenges on the back, finer along the palm.
        grain = lambda size, s: 1 - np.abs(noise(p * (1.0, 1.0, 0.75), size, s))  # noqa: E731
        self.grain = (grain(1.5, seed + 40) * 0.6 + grain(0.8, seed + 41) * 0.4) * (1 - self.nail)
        self.scar = np.max([line(q * (1, 1, 1), path, wide) * (self.back if on > 0 else self.front) for path, wide, s, on in g("scars", ()) if s == side] + [np.zeros(p.shape[:-1])], 0)
        self.age = age
        # Old burns: skin healed tight and shining over a web of ridges, with no hair or folds left in it.
        burnt = [ease(1.12, 0.80, np.hypot((p[..., 0] - x) / long, (p[..., 2] - z) / wide) + 0.20 * noise(p, 13.0, seed + 60) + 0.08 * noise(p, 4.0, seed + 61))
                 * (self.back if on > 0 else self.front) for x, z, long, wide, s, on in g("burns", ()) if s == side]
        self.burn = np.max(burnt + [np.zeros(p.shape[:-1])], 0) * (1 - self.nail)
        self.web = np.zeros(p.shape[:-1])
        if burnt and self.burn.max() > 0:
            # Stretched towards the wrist, and never the same width twice: drawn skin, not scales.
            warped = p + np.stack([noise(p, 9.0, seed + 62 + k) for k in range(3)], -1) * 4.2 + np.stack([noise(p, 3.0, seed + 72 + k) for k in range(3)], -1) * 0.9
            one, two, _ = cells(warped * (0.42, 1, 1), 6.4, seed + 65)
            self.web = np.exp(-((two - one) / (1.5 + 0.7 * noise(p, 7.0, seed + 68))) ** 2) * self.burn * ease(-0.55, 0.45, noise(p, 11.0, seed + 69))
        self.folds, self.grain = self.folds * (1 - 0.75 * self.burn), self.grain * (1 - 0.8 * self.burn) + 0.62 * 0.8 * self.burn

    def height(self):
        """How far the skin stands out, in millimetres, over the shape it already has."""
        g = self.who.get
        h = -0.25 * self.folds * (0.7 + 0.8 * self.age) - 0.40 * self.crease - 0.42 * self.palm
        h = h + self.cords * g("cords", 0.55) + self.veins * g("veins", 0.35)
        h = h + 0.050 * self.grain * (0.8 + 0.7 * self.age) + 0.05 * noise(self.p, 3.2, self.seed + 44) * (1 - self.nail)
        h = h + 0.10 * np.exp(-((self.in_nail + 0.9) / 0.7) ** 2) * self.finger * ease(1.0, 0.85, self.up_nail)
        return h + 0.10 * self.scar + 0.20 * self.web - 0.10 * self.burn + 0.05 * self.burn * noise(self.p, 5.0, self.seed + 66)

    def colour(self, small, large):
        who, g, p, seed = self.who, self.who.get, self.p, self.seed
        clean, worn, dirt, flush = (rgb(c) for c in FLESH[who["skin"]])
        muddy, dark = dirt, worn * (0.60, 0.45, 0.39)
        broad, blotch, fine = noise(p, 38.0, seed), noise(p, 10.0, seed + 1), noise(p, 2.4, seed + 2)
        tone = mix(clean, worn, np.clip(0.42 + 0.16 * broad + 0.10 * blotch, 0, 1))
        # The palm is paler and pinker; blood shows at the knuckles and fingertips.
        pale = mix(clean, rgb(g("palm", 0xb98873)), g("paler", 0.62))
        tone = mix(tone, pale * (1 + 0.05 * blotch)[..., None], self.front * (0.75 if "paler" not in who else 0.92))
        d1, d2, d3 = (self.past[..., i] for i in range(3))
        thumb = self.which == 0
        knuckle = np.exp(-(d2 / 6.0) ** 2) * self.finger + 0.7 * np.exp(-(d3 / 4.5) ** 2) * self.finger + 0.9 * np.exp(-((d1 - 1) / 8.5) ** 2) * (~thumb) * np.exp(-(np.where(np.abs(self.turn) < 90, self.turn, 90) / 60) ** 2)
        tone = mix(tone, flush, np.clip(knuckle * self.back * g("knuckles", 0.42), 0, 0.65))
        tone = mix(tone, flush * (1.08, 1.0, 0.98), 0.34 * self.tip * (1 - self.nail))
        tone = mix(tone, flush * 1.05, 0.22 * self.front * (np.exp(-((p[..., 0] - 94) / 11) ** 2) * (1 - self.finger) + np.exp(-(((p[..., 0] - 42) / 26) ** 2 + ((p[..., 2] - 34) / 14) ** 2))))
        # Veins lie blue under the back of the hand, and the skin is stretched pale over cord and bone.
        tone = mix(tone, worn * (0.66, 0.74, 0.80), np.clip(self.veins * g("vein_tone", 0.40), 0, 1))
        tone = mix(tone, clean * (1.12, 1.10, 1.06), 0.30 * self.cords)
        # Painted planes: dark in what folds, light on what stands out.
        tone = mix(tone, dark, np.clip((small - 0.02) * 3.4, 0, 0.55) * (1 - self.nail))
        tone = mix(tone, dark, np.clip((large - 0.45) * 0.20, 0, 0.26))
        tone = mix(tone, clean * (1.16, 1.12, 1.08), np.clip((-0.03 - small) * 1.6, 0, 0.20) * (1 - self.nail))
        tone = mix(tone, dark * 0.92, np.clip(self.folds * (0.42 + 0.35 * self.age), 0, 0.75))
        tone = mix(tone, dark * (1.15, 0.95, 0.9), np.clip(0.44 * self.crease + 0.46 * self.palm, 0, 0.6))
        tone = tone * (1 + 0.030 * fine + 0.055 * (self.grain - 0.62))[..., None]
        # Age, sun and old hurts.
        spots = ease(0.36, 0.72, noise(p, 3.4, seed + 9) + 0.12 * noise(p, 1.2, seed + 8)) * ease(-0.1, 0.5, noise(p, 24, seed + 10))
        tone = mix(tone, worn * (0.66, 0.53, 0.44), spots * g("spots", 0.0) * self.back * (1 - self.nail))
        # Freckles: each a small round spot of its own size and strength, thick in some places and thin in others.
        if g("freckles"):
            crowd = 0.55 + 0.45 * ease(-0.4, 0.5, noise(p, 24, seed + 15))
            for size, wide, n in ((3.5, 1.05, 0), (2.4, 0.66, 1)):
                away, _, own = cells(p, size, seed + 14 + n)
                spot = ease(wide * (0.45 + 0.75 * own), wide * (0.45 + 0.75 * own) * 0.45, away) * (own < crowd)
                tone = mix(tone, worn * (0.86, 0.60, 0.40), spot * (0.55 + 0.45 * own) * g("freckles") * self.back * (1 - self.nail) * (1 - 0.45 * self.tip))
        # Weathered: dry and pale along the grain, over the knuckles and between the cords.
        ashen = g("dry", 0.0) * self.back * (1 - self.nail) * np.clip(0.25 + 0.55 * knuckle + 0.35 * blotch + 0.9 * (self.grain - 0.62), 0, 1)
        tone = mix(tone, mix(clean, rgb(0xa89a8c), 0.62), ashen)
        hairs = ease(0.40, 0.66, noise(np.stack([p[..., 0] * 0.16 + p[..., 2] * 0.10, p[..., 1] * 0.5, p[..., 2] * 1.25 - p[..., 0] * 0.3], -1), 1.0, seed + 16))
        there = ease(70, 20, p[..., 0]) * ease(8, -18, p[..., 2]) * (1 - self.finger) + 0.6 * self.finger * np.exp(-((d1 - 28) / 7) ** 2) * (~thumb)
        tone = mix(tone, rgb(g("shade", 0x2a2523)), hairs * there * self.back * g("hair", 0.0) * (1 - self.burn))
        healed = mix(flush * (1.10, 0.98, 0.97), clean * (1.10, 1.04, 1.00), np.clip(0.42 + 0.5 * noise(p, 7.0, seed + 67) + 0.2 * blotch, 0, 1))
        tone = mix(tone, healed, 0.52 * self.burn)
        tone = mix(tone, clean * (1.24, 1.15, 1.10), 0.34 * self.web)
        tone = mix(tone, worn * (0.72, 0.52, 0.45), 0.24 * np.clip(4 * self.burn * (1 - self.burn), 0, 1) + 0.10 * self.burn * (1 - self.web))
        tone = mix(tone, flush * 0.95, np.clip(self.scar * 1.2, 0, 1) * 0.35)
        tone = mix(tone, clean * (1.22, 1.14, 1.10), self.scar ** 2 * 0.70)
        # Nails: a pink bed, a pale moon at its root and a pale rim, with dirt beneath.
        bed = mix(clean, rgb(g("bed", 0xb48676)), 0.66) * 1.06
        bed = mix(bed, clean * 1.34, 0.50 * ease(0.26, 0.10, self.up_nail + 0.16 * self.nail_x ** 2))
        bed = mix(bed, rgb(0xc2b39a), 0.80 * ease(0.83, 0.87, self.up_nail - 0.06 * self.nail_x ** 2 + 0.010 * noise(p, 2, seed + 50)))
        bed = mix(bed, muddy * 1.5, np.clip(0.30 + 0.5 * noise(p, 5, seed + 52), 0, 1) * 0.26 * g("grime", 0.8))
        tone = mix(tone, bed, self.nail)
        rim = np.exp(-(self.in_nail / 0.55) ** 2) * self.finger
        tone = mix(tone, muddy * 1.1, np.clip(rim * (0.42 + 0.42 * ease(0.86, 0.96, self.up_nail)) * g("grime", 0.8), 0, 0.9))
        # Dirt lies in every fold, and is rubbed into the knuckles, the edge of the palm and round the nails.
        muck = ease(0.0, 0.75, noise(p, 19, seed + 30) + 0.45 * blotch + 0.25 * fine)
        rubbed = 0.40 * muck + 0.30 * knuckle * self.back + 0.35 * np.exp(-((self.in_nail + 1.6) / 1.8) ** 2) * self.finger + 0.35 * self.front * ease(-14, -34, p[..., 2])
        tone = mix(tone, muddy * 1.45, np.clip(rubbed * g("grime", 0.8) * (0.55 + 0.30 * self.grain + 0.5 * self.folds), 0, 0.62) * (1 - 0.6 * self.nail))
        return np.clip(tone, 0, 1)

    def shine(self):
        return 0.32 + 0.30 * self.nail + 0.05 * self.tip - 0.10 * np.clip(self.folds + self.crease + self.palm, 0, 1) + 0.04 * self.cords


def save(page, name, kind="JPEG", quality=92):
    image = bpy.data.images.new(name, page.shape[1], page.shape[0])
    image.colorspace_settings.name = "Non-Color" if "Relief" in name or "Shine" in name else "sRGB"
    image.pixels[:] = np.concatenate([np.clip(page, 0, 1), np.ones(page.shape[:2] + (1,))], -1).astype(np.float32).ravel()
    image.filepath_raw, image.file_format = name, kind
    image.save(quality=quality)
    return image


def paint(number, who, her, folder):
    """Both hands of one person: the left on the left of the picture, turned over."""
    near, laid = spread(her)

    def some(part):
        side, i = part
        p, facing, small, large, across, up = (a[i:i + 20000] for a in laid)
        here = Hand(who, her, side, p, facing)
        step = 0.16
        flat = here.height()
        slope = np.stack([Hand(who, her, side, p + np.eye(3)[k] * step, facing).height() - flat for k in range(3)], -1) / step
        t, b = (slope * across).sum(-1), (slope * up).sum(-1)
        n = np.stack([-t, -b, np.ones_like(t)], -1)
        return np.column_stack([here.colour(small, large), n / np.linalg.norm(n, axis=-1, keepdims=True) * 0.5 + 0.5, here.shine()])
    skin, relief, gloss = [], [], []
    clean = rgb(FLESH[who["skin"]][0])
    with ThreadPoolExecutor(10) as pool:
        for side in (-1, 1):
            page = np.empty(near.shape + (7,))
            page[:] = (*clean, 0.5, 0.5, 1, 0.3)
            page[near] = np.concatenate(list(pool.map(some, [(side, i) for i in range(0, len(laid[0]), 20000)])))
            skin.append(page[..., :3]), relief.append(page[..., 3:6]), gloss.append(page[..., 6])
    # The left hand is the right one in a mirror, picture and all.
    skin[0] = skin[0][:, ::-1]
    relief[0] = relief[0][:, ::-1] * (-1, 1, 1) + (1, 0, 0)
    gloss[0] = gloss[0][:, ::-1]
    return (save(np.concatenate(skin, 1), os.path.join(folder, f"Hands_{number}.jpg")), save(np.concatenate(relief, 1), os.path.join(folder, f"HandsRelief_{number}.jpg"), quality=95),
            np.concatenate(gloss, 1))


PEOPLE = {
    # The old soldier: thick veins and cords, spotted, cut across the knuckles long ago.
    1: dict(skin="Skin", age=0.75, veins=0.40, vein_tone=0.28, cords=0.75, knuckles=0.48, spots=0.24, grime=0.95, hair=0.42, shade=0x4a4744, seed=1, palm=0xb58570,
            scars=[([(78, 30), (70, 18), (58, 12)], 0.8, 1, 1), ([(96, -28), (88, -16), (86, -4)], 0.7, -1, 1), ([(60, -30), (66, -8)], 0.9, 1, -1)]),
    # The sellsword: freckled, with ruddy knuckles.
    2: dict(skin="SkinPale", age=0.25, veins=0.34, vein_tone=0.34, cords=0.55, knuckles=0.74, freckles=0.62, grime=0.70, hair=0.30, shade=0x7a4326, seed=2, palm=0xc08f7b,
            scars=[([(90, 6), (80, 14)], 0.7, 1, 1), ([(40, -20), (52, -14)], 0.6, -1, 1)]),
    # The exile: weathered, with paler palms.
    3: dict(skin="SkinDark", age=0.62, veins=0.40, vein_tone=0.30, cords=0.60, knuckles=0.24, grime=0.55, seed=3, palm=0xb8866c, paler=0.86, dry=0.42, spots=0.20, bed=0xac7f6e,
            scars=[([(70, -10), (58, 2)], 0.8, 1, 1), ([(88, 18), (76, 24)], 0.7, -1, 1)]),
    # The outcast: lean and corded, burnt and cut.
    4: dict(skin="SkinPale", age=0.50, veins=0.38, vein_tone=0.28, cords=0.85, knuckles=0.52, grime=1.05, hair=0.20, shade=0x2c211c, seed=4, palm=0xb88874,
            scars=[([(92, 14), (74, 6), (60, 10)], 0.9, -1, 1), ([(64, -26), (50, -12), (42, -16)], 0.9, 1, 1), ([(80, 2), (72, 12)], 0.6, 1, 1)],
            burns=[(34, -14, 50, 27, 1, 1), (86, -24, 34, 15, 1, 1), (20, 8, 40, 24, -1, 1), (70, 22, 26, 13, -1, 1), (30, -30, 40, 14, 1, -1)]),
    # The huntress: smoother and slimmer, hard used all the same.
    5: dict(skin="SkinOlive", age=0.12, veins=0.16, vein_tone=0.20, cords=0.42, knuckles=0.40, freckles=0.12, grime=0.75, seed=5, palm=0xb0806a, bed=0xad8270,
            scars=[([(66, 20), (52, 6)], 0.6, -1, 1), ([(84, -20), (74, -26)], 0.5, 1, 1)]),
    # The people of the hideout who work with bare hands (0.15.4). Bram: broad and hairy, pricked and nicked by his awl.
    12: dict(skin="SkinOlive", age=0.40, veins=0.36, vein_tone=0.26, cords=0.55, knuckles=0.50, grime=1.05, hair=0.60, shade=0x2a221e, seed=12, palm=0xa9785f, dry=0.25,
             scars=[([(96, 30), (90, 22)], 0.6, -1, -1), ([(104, 26), (98, 34)], 0.5, -1, -1), ([(74, 24), (62, 30)], 0.8, -1, 1)]),
    # Odo: soft and well kept, a merchant's.
    13: dict(skin="Skin", age=0.45, veins=0.14, vein_tone=0.18, cords=0.20, knuckles=0.52, grime=0.40, hair=0.20, shade=0x4a4744, seed=13, palm=0xbd8d78, spots=0.08),
    # Maud: past sixty, thin-skinned and spotted, scrubbed clean.
    14: dict(skin="Skin", age=0.95, veins=0.42, vein_tone=0.34, cords=0.62, knuckles=0.55, spots=0.30, grime=0.35, seed=14, palm=0xba8b76, dry=0.30, bed=0xb08a78),
    # Vey: hard and scarred.
    16: dict(skin="SkinDark", age=0.50, veins=0.44, vein_tone=0.30, cords=0.75, knuckles=0.26, grime=0.70, seed=16, palm=0xb8866c, paler=0.84, dry=0.36, bed=0xac7f6e,
             scars=[([(90, 10), (76, -2), (60, 4)], 1.0, 1, 1), ([(82, -24), (66, -14)], 0.8, -1, 1), ([(48, 16), (40, -4)], 0.8, 1, 1)]),
    # Ansel: old, bony and pale.
    17: dict(skin="SkinPale", age=0.98, veins=0.46, vein_tone=0.36, cords=0.80, knuckles=0.50, spots=0.34, grime=0.40, hair=0.12, shade=0x857f77, seed=17, palm=0xb88874),
}
# Those who move into the cave (0.18.7).
PEOPLE.update({
    21: dict(skin="Skin", age=0.15, veins=0.34, vein_tone=0.22, cords=0.45, knuckles=0.35, grime=0.85, seed=21, palm=0xc08e78, dry=0.30, bed=0xb88c7a),
    22: dict(skin="SkinOlive", age=0.40, veins=0.22, vein_tone=0.20, cords=0.42, knuckles=0.42, grime=0.60, seed=22, palm=0xb98a70, dry=0.36, bed=0xb28a76),
    23: dict(skin="SkinPale", age=0.85, veins=0.50, vein_tone=0.34, cords=0.62, knuckles=0.62, spots=0.24, grime=0.70, hair=0.16, shade=0x857f77, seed=23, palm=0xbb8c7a, dry=0.42, bed=0xb18c7c),
    24: dict(skin="SkinDark", age=0.30, veins=0.28, vein_tone=0.18, cords=0.45, knuckles=0.24, grime=0.40, seed=24, palm=0xb8866c, paler=0.84, dry=0.22, bed=0xac7f6e),
    25: dict(skin="Skin", age=0.50, veins=0.36, vein_tone=0.24, cords=0.45, knuckles=0.40, grime=0.50, seed=25, palm=0xc08e78, dry=0.26, bed=0xb88c7a),
    26: dict(skin="SkinPale", age=0.15, veins=0.30, vein_tone=0.28, cords=0.45, knuckles=0.40, grime=0.75, seed=26, palm=0xc3937f, dry=0.20, bed=0xb98f80),
    27: dict(skin="SkinDark", age=0.30, veins=0.42, vein_tone=0.26, cords=0.66, knuckles=0.24, grime=0.65, seed=27, palm=0xb8866c, paler=0.84, dry=0.30, bed=0xac7f6e),
    28: dict(skin="SkinOlive", age=0.95, veins=0.42, vein_tone=0.32, cords=0.60, knuckles=0.52, spots=0.28, grime=0.50, seed=28, palm=0xb58a72, dry=0.32, bed=0xae8a76),
    29: dict(skin="SkinOlive", age=0.55, veins=0.36, vein_tone=0.26, cords=0.68, knuckles=0.36, grime=0.25, seed=29, palm=0xb98a70, dry=0.18, bed=0xb28a76),
})
# Whose hands are the woman's shape.
HERS = (5, 14, 22, 24, 26, 28)


def for_the_game(asked):
    """The two builds' hands as shapes, then the pictures of whoever is asked for."""
    from build import SHOULDER
    from sculpt import Piece, write
    folder = os.path.join(HERE, "..", "Assets", "_Project", "Models", "People")
    if "shapes" in asked:
        pieces = []
        for her in (False, True):
            points, rings, uv, share, _ = A.hand(her)
            # A place that is on two parts of the picture is two places.
            keys = np.column_stack([rings.ravel(), np.round(uv.reshape(-1, 2) * 20000)]).astype(int)
            kept, back = np.unique(keys, axis=0, return_inverse=True)
            at, faces, spot = kept[:, 0], back.reshape(-1, 4), kept[:, 1:] / 20000
            piece = Piece("Hands F" if her else "Hands")
            piece.places = []
            for s, end in ((-1, "_l"), (1, "_r")):
                q = points[at] * (s, 1, 1) - ((s * SHOULDER, 0, 0) if her else 0)
                named = [{A.NAMES[k] + end: float(row[k]) for k in np.argsort(-row)[:4] if row[k] > 0.002} for row in share[at]]
                piece.add(q, faces if s > 0 else faces[:, ::-1], "Face", weigh=lambda _, n=named: n)
                piece.places += np.column_stack([0.5 + s * spot[:, 0] * 0.5, spot[:, 1]]).tolist()
            piece.shift = SHOULDER if her else 0
            pieces.append(piece)
            print("HANDS", piece.name, len(piece.points), "points", len(piece.faces), "faces")
        write(pieces, {}, os.path.join(HERE, "Hands.txt"))
    for number in (int(a) for a in asked if a.isdigit()):
        her = number in HERS
        _, _, shine = paint(number, PEOPLE[number], her, folder)
        if number in (1, 5):
            small = shine.reshape(SIZE // 2, 2, SIZE // 2, 2).mean((1, 3))
            image = bpy.data.images.new("shine", SIZE // 2, SIZE // 2, alpha=True)
            image.alpha_mode, image.colorspace_settings.name = "CHANNEL_PACKED", "Non-Color"
            image.pixels[:] = np.stack([small * 0, small * 0, small * 0, small], -1).astype(np.float32).ravel()
            image.filepath_raw, image.file_format = os.path.join(folder, f"HandsShine{'_F' if her else ''}.png"), "PNG"
            image.save()
        print("HANDS painted", number)


if __name__ == "__main__" and "--" in sys.argv:
    for_the_game(sys.argv[sys.argv.index("--") + 1:])
