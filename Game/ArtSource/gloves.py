"""What goes on the players' own hands (0.15.3): leather gloves, steel gauntlets over them, and strips of linen wound round bare forearms.

The gloves are the hands of hands.py drawn out by the thickness of the leather, so they bend and hold just as the hands inside them do.
blender --background --factory-startup --python gloves.py -- shapes leather linen
"""
import functools
import os
import sys

import bpy  # noqa: F401
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import hands as A  # noqa: E402
import handskins as S  # noqa: E402
import people as P  # noqa: E402
from build import SHOULDER  # noqa: E402
from sculpt import Piece, noise, outward, rod, sheet, stud, write  # noqa: E402
from skins import ease, mix, rgb  # noqa: E402

SPINE, WRIST = P.SPINE, P.WRIST
AXIS = np.array((0, 1.385, SPINE - 0.004))
unit = lambda v: v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-12)  # noqa: E731


# ------------------------------------------------------------------ Shapes

def normals(points, rings):
    return S.measures(points, rings)[0]


def on_the_arm(p):
    """The same shares of forearm and hand as the skin beneath has."""
    arm = ease(WRIST[0] + 0.016, WRIST[0] - 0.020, np.asarray(p)[:, 0])
    return [{"forearm": float(a), "hand": float(1 - a)} if 0.002 < a < 0.998 else {"forearm" if a > 0.5 else "hand": 1.0} for a in arm]


class Worn:
    """A piece for both arms, made on the right one."""

    def __init__(self, name, her):
        self.piece, self.her = Piece(name + (" F" if her else "")), her
        self.piece.places, self.piece.shift = [], SHOULDER if her else 0

    def add(self, points, faces, surface, weights, spots=None):
        points = np.asarray(points, float)
        shares = weights if isinstance(weights, list) else [{weights: 1.0}] * len(points)
        for s, end in ((-1, "_l"), (1, "_r")):
            q = points * (s, 1, 1) - ((s * SHOULDER, 0, 0) if self.her else 0)
            named = [{k + end: v for k, v in w.items()} for w in shares]
            self.piece.add(q, [tuple(f) if s > 0 else tuple(f)[::-1] for f in faces], surface, weigh=lambda _, n=named: n)
            self.piece.places += np.asarray(spots).tolist() if spots is not None else [None] * len(points)


@functools.lru_cache(None)
def gloved(her):
    """The hand in its leather: points, faces, places on the picture, shares and how thick it is."""
    bare, rings, uv, share, wrist = A.hand(her)
    n = normals(bare, rings)
    soft = A.smooth(bare, rings, 5)
    inside = ease(0.15, -0.35, n[:, 1])
    fingers = share[:, 2:].sum(1)
    # Thin where it holds things, so that a gloved hand closes as a bare one does.
    thick = 0.0017 * (1 - inside) + 0.0006 * inside
    p = (bare - WRIST) * 1000
    past = p[:, 0] - np.interp(p[:, 2], (-34, -12, 12, 36), (90, 99, 103, 99))
    thick = thick + 0.0008 * ease(17, 12, np.abs(past + 3)) * (1 - inside) * ease(-44, -38, p[:, 2]) * ease(48, 42, p[:, 2])
    lift = np.maximum(((bare - soft) * n).sum(1), 0)
    made = soft + n * (thick + lift)[:, None]
    made = A.smooth(made, rings, 1)
    return made, rings, uv, share, wrist, fingers


class Skin:
    """The surface of something worn or bare, to lay the next thing on."""

    def __init__(self, points, faces):
        self.tree = BVHTree.FromPolygons([Vector(q) for q in points], [tuple(map(int, f)) for f in faces])

    def out(self, start, way, most=0.09):
        hit = self.tree.ray_cast(Vector(start), Vector(way), most)
        return hit[3] if hit[0] is not None else np.nan

    def down(self, x, z):
        hit = self.tree.ray_cast(Vector((x, 1.50, z)), Vector((0, -1, 0)), 0.2)
        return hit[0][1] if hit[0] is not None else np.nan


@functools.lru_cache(None)
def forearm(her):
    """The bare arm from the elbow to the hand."""
    stands, _, _, _ = A.fitted(her)
    points, spots, faces, corners, _ = A.U.base()
    trunk = [faces[i] for i in A.U.islands()["trunk"] if stands[list(faces[i]), 0].min() > 0.50]
    hand, rings, _, _, _ = A.hand(her)
    far = [r for r in rings if hand[r, 0].min() > 0.70]
    return Skin(np.concatenate([stands, hand]), [f for f in trunk if stands[list(f), 0].max() < 0.72] + [tuple(np.array(r) + len(stands)) for r in far])


def rounds(skin, xs, angles):
    """How far the arm's surface is from its middle, at places along it and round it."""
    far = np.array([[skin.out((x, AXIS[1], AXIS[2]), (0, np.cos(a), np.sin(a))) for a in angles] for x in xs])
    seen = np.nanmedian(far)
    return np.where(np.isnan(far), seen, far)


def laid(along, across, size=0.076, shift=0.0):
    """Places on the painted sheet for both faces of a plate: metres along it, and across its band without ever leaving it."""
    along, across = np.broadcast_arrays(np.asarray(along, float), np.asarray(across, float))
    one = np.stack([along + shift, np.clip(0.5 + across / size, 0.01, 0.99)], -1).reshape(-1, 2)
    return np.concatenate([one, one])


def plate(points, ways, thick, wrap=False):
    points, ways = np.asarray(points, float), np.asarray(ways, float)
    made = sheet(points, points - ways * thick, wrap)
    # Turned the right way out, going by most of it.
    a, b, c = (made[0][[f[i] for f in made[1][::2][:len(made[1]) // 4]]] for i in range(3))
    flat = points.reshape(-1, 3)
    first = [f[0] for f in made[1][::2][:len(made[1]) // 4]]
    w = ways.reshape(-1, 3)[[i % len(flat) for i in first]] * np.where(np.array(first) < len(flat), 1, -1)[:, None]
    return made if (np.cross(b - a, c - a) * w).sum() > 0 else (made[0], [f[::-1] for f in made[1]])


def grid(points, ways, wrap=False):
    """One skin of faces over rows of places."""
    rows, cols = points.shape[:2]
    faces = [(r * cols + c, r * cols + (c + 1) % cols, (r + 1) * cols + (c + 1) % cols, (r + 1) * cols + c) for r in range(rows - 1) for c in range(cols if wrap else cols - 1)]
    q, w = points.reshape(-1, 3), ways.reshape(-1, 3)
    f = np.array(faces)
    turned = (np.cross(q[f[:, 2]] - q[f[:, 0]], q[f[:, 3]] - q[f[:, 1]]) * w[f[:, 0]]).sum()
    return q, faces if turned > 0 else [k[::-1] for k in faces]


def the_glove(worn, cut):
    """The hand of a glove: all of it past the place its cuff begins."""
    points, rings, uv, share, wrist, _ = gloved(worn.her)
    kept = np.array([points[r, 0].max() > cut for r in rings])
    rings, uv = rings[kept], uv[kept]
    keys = np.column_stack([rings.ravel(), np.round(uv.reshape(-1, 2) * 20000)]).astype(int)
    lone, back = np.unique(keys, axis=0, return_inverse=True)
    at, faces, spot = lone[:, 0], back.reshape(-1, 4), lone[:, 1:] / 20000
    weights = [{A.NAMES[k]: float(row[k]) for k in np.argsort(-row)[:4] if row[k] > 0.002} for row in share[at]]
    worn.add(points[at], faces.tolist(), "Face", weights, spot * (0.5, 1))


CUFF_FROM, CUFF_TO = 0.770, 0.652


def leather_gloves(her):
    worn = Worn("Hands 2", her)
    the_glove(worn, 0.752)
    turns = np.linspace(0, 2 * np.pi, 29)
    # A turned-out cuff, rolled at its end and drawn in again to the arm, so there is no looking up it.
    rows = [(0.770, 1.2), (0.7665, 3.0), (0.756, 3.6), (0.742, 4.2), (0.724, 5.8), (0.704, 7.8), (0.684, 9.6), (0.666, 11.0), (0.656, 11.8), (0.652, 11.2), (0.652, 9.6), (0.660, 7.6), (0.674, 3.0), (0.684, -2.0)]
    skin = forearm(her)
    xs = np.array([r[0] for r in rows])
    far = rounds(skin, xs, turns[:-1])
    far = np.concatenate([far, far[:, :1]], 1)
    # Leather does not follow every hollow of the arm.
    far = 0.45 * far + 0.55 * far.mean(1, keepdims=True)
    sag = noise(np.stack(np.broadcast_arrays(xs[:, None] * 22, np.cos(turns) * 1.2, np.sin(turns) * 1.2), -1), 1.0, 5) * 0.0016 * ease(0.765, 0.72, xs)[:, None]
    far = far + np.array([r[1] for r in rows])[:, None] * 0.001 + sag
    ways = np.stack(np.broadcast_arrays(0 * xs[:, None], np.cos(turns), np.sin(turns)), -1)
    points = np.stack([np.broadcast_to(xs[:, None], far.shape), AXIS[1] + ways[..., 1] * far, AXIS[2] + ways[..., 2] * far], -1)
    along = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(points, axis=0), axis=-1).mean(1))])
    spots = np.stack(np.broadcast_arrays(0.51 + 0.48 * turns / (2 * np.pi), (0.01 + along[:, None] / 0.180 * 0.48)), -1)
    ways[-4:] *= -1
    q, faces = grid(points[:10], ways[:10])
    q2, inner = grid(points[9:], ways[9:])
    worn.add(q, faces, "Face", on_the_arm(q), spots[:10].reshape(-1, 2))
    worn.add(q2, inner, "Face", on_the_arm(q2), spots[9:].reshape(-1, 2))
    # A strap round the wrist, and its buckle on the back.
    t = np.linspace(0, 2 * np.pi, 25)[:-1]
    x = np.array([0.7605, 0.7588, 0.7492, 0.7475])
    r = rounds(skin, x, t)
    r = 0.45 * r + 0.55 * r.mean(1, keepdims=True) + np.array([0.0040, 0.0058, 0.0062, 0.0046])[:, None]
    w = np.stack(np.broadcast_arrays(0 * x[:, None], np.cos(t), np.sin(t)), -1)
    band = np.stack([np.broadcast_to(x[:, None], r.shape), AXIS[1] + w[..., 1] * r, AXIS[2] + w[..., 2] * r], -1)
    made = plate(band, w, 0.0022, True)
    worn.add(*made, "Leather", on_the_arm(made[0]))
    a = np.radians(24)
    out = np.array((0, np.cos(a), np.sin(a)))
    side = np.array((0, -np.sin(a), np.cos(a)))
    at = np.array((0.7540, AXIS[1], AXIS[2])) + out * (np.interp(a, t, r[1]) + 0.0016)
    frame = [at + np.array((i * 0.0092, 0, 0)) + side * j * 0.0078 for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    made = outward(*rod(np.array(frame), 0.0017, 5, True, up=out))
    worn.add(*made, "Brass", on_the_arm(made[0]))
    made = outward(*rod(np.array([at - side * 0.0078, at + side * 0.0085 + out * 0.0012]), 0.0012, 5, up=out))
    worn.add(*made, "Brass", on_the_arm(made[0]))
    return worn.piece


# ------------------------------------------------------------------ Steel

UP = {"thumb": S.WAYS["thumb"]}


def finger_plates(worn, skin, name):
    """
    A plate over each bone. Behind its joint every plate goes on round the joint and under the one before, so that as the
    finger closes more steel comes out from beneath and the knuckle is never bare.
    """
    line = A.bones()[name]
    span = np.radians(np.array((-74, -50, -25, 0, 25, 50, 74)) if name != "thumb" else np.array((-66, -44, -22, 0, 22, 44, 66)))
    for i in range(3):
        a, b = line[i], line[i + 1]
        long_ = np.linalg.norm(b - a)
        way = (b - a) / long_
        up = UP.get(name, np.array((0, 1.0, 0)))
        up = unit(up - way * (up @ way))
        across = np.cross(way, up)
        ring = np.outer(np.cos(span), up) + np.outer(np.sin(span), across)

        def far(s):
            got = np.array([skin.out(a + way * s, w, 0.03) for w in ring])
            return np.where(np.isnan(got), np.nanmedian(got), got)
        last = i == 2
        first = far(0.0 if i else 0.002)
        # Round the joint: the same reach, turned back about it.
        rows, ways, on = [], [], []
        lap = (-82, -58, -34, -14) if i or name != "thumb" else (-30, -12)
        for angle in np.radians(lap):
            turned = up * np.cos(angle) + way * np.sin(angle)
            rows.append(a + (first + 0.0007)[:, None] * (np.outer(np.cos(span), turned) + np.outer(np.sin(span), across)))
            ways.append(unit(np.outer(np.cos(span), turned) + np.outer(np.sin(span), across)))
            on.append(angle * 0.010)
        tail = long_ + (0.0022 if not last else 0.0)
        stops = (0.0, 0.18, 0.5, 0.82, 1.0) if not last else (0.0, 0.25, 0.6, 0.95)
        for t in stops:
            s = tail * t
            clear = np.interp(t, (0, 0.18, 0.5, 0.82, 1), (0.0008, 0.0012, 0.0014, 0.0019, 0.0024) if not last else (0.0008, 0.0011, 0.0013, 0.0013, 0.0013))
            # A low ridge runs down the middle.
            ridge = np.array((0, 0, 0.0002, 0.0009, 0.0002, 0, 0))
            rows.append(a + way * s + ring * (np.minimum(far(s), first * 1.25) + clear + ridge)[:, None])
            ways.append(ring)
            on.append(s)
        if last:
            # Down over the nail to the fingertip.
            tip = skin.out(a + way * long_ * 0.95, way, 0.03)
            tip = 0.010 if np.isnan(tip) else tip
            base = far(long_ * 0.95)
            for angle, shrink in ((24, 0.98), (48, 0.90), (66, 0.80)):
                g = np.radians(angle)
                rows.append(a + way * (long_ * 0.95 + np.sin(g) * (tip * 0.92)) + ring * ((base * np.cos(g) + 0.0014) * (0.6 + 0.4 * shrink))[:, None])
                ways.append(unit(ring * np.cos(g) + way * np.sin(g)))
                on.append(long_ + g * 0.010)
        made = plate(np.array(rows), np.array(ways), 0.0011)
        # The thumb's root swells and folds as it moves, and its plate gives with the leather it is sewn to.
        bone = f"{name}_0{i + 1}" if i or name != "thumb" else beneath(worn.her, made[0])
        worn.add(*made, "Steel", bone, laid(np.array(on)[:, None], span * 0.0125, shift=0.11 * i + 0.37 * len(name) + 0.05 * ord(name[0])))
        if not last:
            made = outward(*rod(rows[-1] + ring * 0.0001, 0.00085, 4, up=way))
            worn.add(*made, "Silver", f"{name}_0{i + 1}" if i or name != "thumb" else beneath(worn.her, made[0]))


def beneath(her, places):
    """The shares of the leather nearest each place."""
    points, _, _, share, _, _ = gloved(her)
    near = [int(np.argmin(np.linalg.norm(points - q, axis=1))) for q in places]
    return [{A.NAMES[k]: float(share[i][k]) for k in np.argsort(-share[i])[:4] if share[i][k] > 0.002} for i in near]


def gauntlets(her, short=False):
    """short: with a plain close cuff in place of the bell, to go inside the sleeve of a coat."""
    worn = Worn("Hands 1 Short" if short else "Hands 1", her)
    the_glove(worn, 0.735)
    points, rings, _, share, _, _ = gloved(her)
    skin = Skin(points, rings)
    arm = forearm(her)
    # The back of the hand: three plates that lap from the wrist to the knuckles.
    knuckle = {n: A.bones()[n][0] for n in A.FINGERS}
    order = ("pinky", "ring", "middle", "index")
    zs, kx = [knuckle[n][2] for n in order], [knuckle[n][0] for n in order]
    palm = share[:, 2:5].sum(1) < 0.12
    a = np.linspace(-1, 1, 11)

    def across(x):
        near = palm & (np.abs(points[:, 0] - x) < 0.005) & (points[:, 1] > AXIS[1] - 0.004)
        return points[near, 2].min() + 0.0035, points[near, 2].max() - 0.0035

    def row(x_of, clear):
        """One line of places over the back of the hand, a little above the leather."""
        x = np.array([x_of(k) for k in a])
        low, high = across(float(x[5]))
        z = (low + high) / 2 + a * (high - low) / 2
        x = np.array([x_of(k, zz) for k, zz in zip(a, z)])
        y = np.array([skin.down(u, v) for u, v in zip(x, z)])
        y = np.where(np.isnan(y), np.nanmin(y), y)
        # Beaten sheet spans the hollows between the knuckles.
        for _ in range(2):
            y[1:-1] = np.maximum(y[1:-1], (y[:-2] + y[2:]) / 2)
        y = y + 0.0011 * (1 - np.abs(a) ** 3)
        return np.stack([x, y + clear, z], -1)
    front = lambda back: lambda k, z=None: float(np.interp(z if z is not None else np.interp(k, (-1, 1), (zs[0], zs[-1])), zs, kx)) - back  # noqa: E731
    flat = lambda x, bow: lambda k, z=None: x + bow * (1 - k * k)  # noqa: E731
    lames = [
        [(flat(0.800, 0.0), 0.0017), (flat(0.812, 0.002), 0.0020), (flat(0.826, 0.003), 0.0032)],
        [(flat(0.820, 0.002), 0.0014), (flat(0.834, 0.004), 0.0020), (flat(0.849, 0.006), 0.0032)],
        [(flat(0.842, 0.004), 0.0014), (front(0.024), 0.0019), (front(0.012), 0.0023), (front(0.002), 0.0028), (front(-0.0045), 0.0030)],
    ]
    for number, lame in enumerate(lames):
        rows = np.array([row(x, clear) for x, clear in lame])
        ways = np.zeros_like(rows)
        ways[..., 1] = 1
        ways[..., 2] = a * 0.9
        ways = unit(ways)
        # The edges turn down over the sides of the hand.
        side = np.array([[r[0] + (0, -0.0062, -0.0026), *r, r[-1] + (0, -0.0062, 0.0026)] for r in rows])
        turned = np.concatenate([np.tile(unit(np.array((0, 0.2, -1.0))), (len(rows), 1, 1)), ways, np.tile(unit(np.array((0, 0.2, 1.0))), (len(rows), 1, 1))], 1)
        made = plate(side, turned, 0.0013)
        worn.add(*made, "Steel", "hand", laid(side[..., 2] + 0.2 * number, side[..., 0] - side[..., 0].mean(), shift=1.0))
        made = outward(*rod(side[-1] + (0, 0.0002, 0), 0.0011, 4, up=(1, 0, 0)))
        worn.add(*made, "Silver", "hand")
    for n in order:
        x, z = knuckle[n][0] - 0.003, knuckle[n][2]
        made = stud((x, skin.down(x, z) + 0.0042, z), (0.12, 1, 0), 0.0040, 8)
        worn.add(*made, "Brass", "hand")
    # The first of these goes on back round the wrist, beneath the cuff.
    t = np.radians(np.linspace(-66, 66, 9))
    reach_ = rounds(skin, [0.790], t)[0] + 0.0022
    rows, ways = [], []
    for g in np.radians((-62, -40, -20, 0)):
        way = np.stack([np.full(9, np.sin(g)) * np.cos(t), np.cos(t) * np.cos(g), np.sin(t)], -1)
        rows.append(WRIST * (1, 0, 0) + (0, AXIS[1], AXIS[2]) + way * reach_[:, None])
        ways.append(way)
    rows.append(rows[-1] + (0.026, 0.0002, 0))
    ways.append(ways[-1])
    made = plate(np.array(rows), np.array(ways), 0.0012)
    worn.add(*made, "Steel", "hand", laid(t * 0.030, np.array((-24, -16, -8, 0, 26))[:, None] * 0.001, shift=1.8))
    for n in ("thumb",) + A.FINGERS:
        finger_plates(worn, skin, n)
    # A belled cuff, drawn in at the wrist, with a rolled rim and a raised band.
    t = np.linspace(-np.pi, np.pi, 21)
    xs = np.array([0.668, 0.672, 0.680, 0.690, 0.702, 0.716, 0.732, 0.752, 0.764]) if short else np.array([0.574, 0.580, 0.604, 0.634, 0.668, 0.702, 0.730, 0.752, 0.764])
    clear = np.array([5.8, 5.8, 5.8, 5.8, 5.8, 5.9, 6.0, 6.6, 7.0]) * 0.001 if short else np.array([28.5, 27.0, 24.0, 21.5, 19.0, 15.5, 9.6, 6.6, 7.0]) * 0.001
    r = rounds(arm, xs, t)
    r[:, -1] = r[:, 0]
    r = 0.35 * r + 0.65 * r.mean(1, keepdims=True) + clear[:, None]
    w = np.stack(np.broadcast_arrays(0 * xs[:, None], np.cos(t), np.sin(t)), -1)
    bell = np.stack([np.broadcast_to(xs[:, None], r.shape), AXIS[1] + w[..., 1] * r, AXIS[2] + w[..., 2] * r], -1)
    worn.add(*plate(bell, w, 0.0016), "Steel", "forearm", laid(t * 0.05, xs[:, None] - 0.669, 0.205, 2.4))
    for k, thick, metal in ((0, 0.0030, "Silver"), (8, 0.0022, "Silver")):
        worn.add(*outward(*rod(bell[k][:-1], thick, 5, True, up=(1, 0, 0))), metal, "forearm")
    if short:
        return worn.piece
    ends = np.array([bell[2] * 0.3 + bell[3] * 0.7 + w[3] * 0.0004, bell[3] * 0.82 + bell[4] * 0.18 + w[3] * 0.0016, bell[3] * 0.55 + bell[4] * 0.45 + w[3] * 0.0004])
    worn.add(*plate(ends, np.broadcast_to(w[3], ends.shape), 0.0012), "DarkIron", "forearm", laid(t * 0.05, np.array((-1, 0, 1))[:, None] * 0.008))
    for k in range(1, 20, 4):
        worn.add(*stud(ends[1][k] + w[3][k] * 0.0008, w[3][k], 0.0036, 7), "Brass", "forearm")
    return worn.piece


# ------------------------------------------------------------------ Linen

ROWS = 14
WOUND = [(0.7735, -0.0212, 9.35, 0.0300), (0.596, 0.0560, 2.6, 0.0250)]  # where it starts, how far a turn goes, how many, how wide


def turn_of(which, phi):
    """Which row of the picture a turn is on."""
    return int(phi) + (0 if which == 0 else 10)


UNDER = [(0.700, -0.0212, 5.9, 0.0300)]  # with gloves on: from inside the cuff


def wraps(her, name="Wraps", wound=None):
    """One long strip, wound from the wrist to the elbow with each turn half over the last, and back across them."""
    worn, skin = Worn(name, her), forearm(her)
    steps = 20
    for which, (start, pitch, turns, wide) in enumerate(wound or WOUND):
        count = int(turns * steps)
        phi = np.arange(count + 1) / steps
        lean = 0.6 if which == 0 else 2.4
        angle = phi * 2 * np.pi + lean
        middle = start + pitch * phi + 0.0011 * noise(np.stack([phi * 1.7, phi * 0, phi * 0 + which], -1), 1.0, 8)
        # The end is torn to a point and tucked in.
        narrow = np.minimum(1, (turns - phi) / 0.30) ** 0.7 if which == 0 else np.minimum(1, np.minimum((turns - phi) / 0.35, phi / 0.35)) ** 0.7
        places = np.array((-0.02, 0.0, 0.07, 0.45, 0.92, 1.0))
        if which == 0:
            clear = np.array((0.4, 3.1, 3.5, 2.6, 1.5, 0.9)) * 0.001
        else:
            clear = np.array((2.0, 4.5, 4.9, 5.0, 4.7, 2.0)) * 0.001
        rows, ways, spots = [], [], []
        for w, over in zip(places, clear):
            x = middle - np.maximum(w, 0) * wide * narrow - (1 - narrow) * wide * 0.4
            if which == 1:
                x = middle + (0.5 - np.maximum(w, 0)) * wide * narrow
            ragged_ = 0.0007 * noise(np.stack([phi * 9, phi * 0 + w * 3, phi * 0 + which * 5], -1), 1.0, 9) * (abs(w - 0.5) > 0.4)
            way = np.stack([0 * angle, np.cos(angle), np.sin(angle)], -1)
            x = x + ragged_
            far = np.array([skin.out((u, AXIS[1], AXIS[2]), v) for u, v in zip(x, way)])
            far = np.where(np.isnan(far), np.nanmedian(far), far)
            puff = 0.0005 * noise(np.stack([phi * 6, phi * 0 + w * 1.5, phi * 0 + which], -1), 1.0, 10)
            first = (phi < 1) & (which == 0)
            lift = np.where(first & (w > 0.0), over * 0.75, over)
            # Nothing shows beneath the first turn: its edge is drawn down to the skin.
            lift = np.where(first & (w < 0), -0.0015, lift)
            # Drawn tighter up the arm, to go beneath a sleeve.
            tight = 0.85 + 0.15 * ease(0.575, 0.645, x)
            lift = np.where(lift > 0, lift * tight, lift)
            rows.append(np.stack([x, 0 * x + AXIS[1], 0 * x + AXIS[2]], -1) + way * (far + lift + puff * tight * (over > 0.001))[:, None])
            ways.append(way)
            spots.append(np.maximum(w, 0))
        rows, ways = np.array(rows), np.array(ways)
        # Each full turn has its own row of the picture.
        for turn in range(int(np.ceil(turns))):
            here = slice(turn * steps, min((turn + 1) * steps, count) + 1)
            q, faces = grid(rows[:, here], ways[:, here])
            along = phi[here] - turn
            v = np.array(spots)[:, None] * np.ones(len(along))
            u = np.broadcast_to(along, v.shape)
            row = turn_of(which, turn)
            places_ = np.stack([0.004 + u * 0.992, (row + 0.04 + v * 0.92) / ROWS], -1)
            worn.add(q, faces, "Face", on_the_arm(q), places_.reshape(-1, 2))
    return worn.piece


def short_gauntlets(her):
    return gauntlets(her, True)


def under_gloves(her):
    return wraps(her, "Wraps Under", UNDER)


# ------------------------------------------------------------------ Painting

def track(p, path):
    """How far each place is from a line seen from above, in millimetres, and how far along it."""
    path = np.array(path, float)
    for _ in range(3):
        q = np.repeat(path, 2, 0)
        q[1:-1:2] = path[:-1] * 0.75 + path[1:] * 0.25
        q[2::2] = path[:-1] * 0.25 + path[1:] * 0.75
        path = q
    best, along, gone = np.full(p.shape[:-1], 1e9), np.zeros(p.shape[:-1]), 0.0
    for a, b in zip(path, path[1:]):
        ab = b - a
        long_ = np.hypot(*ab)
        if long_ < 1e-6:
            continue
        t = np.clip(((p[..., 0] - a[0]) * ab[0] + (p[..., 2] - a[1]) * ab[1]) / long_ ** 2, 0, 1)
        d = np.hypot(p[..., 0] - a[0] - ab[0] * t, p[..., 2] - a[1] - ab[1] * t)
        closer = d < best
        best, along = np.where(closer, d, best), np.where(closer, gone + t * long_, along)
        gone += long_
    return best, along


def stitches(d, s, every=3.4):
    """Waxed thread along a line: 1 on a stitch. And the holes between them."""
    t = (s / every) % 1
    thread = np.exp(-(d / 0.62) ** 2) * ease(0.0, 0.14, t) * ease(0.78, 0.64, t)
    hole = np.exp(-(d / 0.75) ** 2) * np.exp(-((t - 0.89) / 0.10) ** 2)
    return thread, hole


class Leather:
    """What is where on a glove. Heights are in millimetres."""

    def __init__(self, p, facing=None, round_=None, seed=3):
        self.p, self.seed = p, seed
        nought = np.zeros(p.shape[:-1])
        self.thread, self.hole, self.welt, self.pad, self.fold, self.rub, self.held = (nought.copy() for _ in range(7))
        self.edge = nought.copy()
        if facing is not None:
            self.hand(facing)
        else:
            self.cuff(round_)
        # Leather crumples in long broken lines, and has a grain of its own.
        lines = np.abs(noise(p * (0.55, 1, 1), 11.0, seed + 1) + 0.35 * noise(p, 4.0, seed + 2))
        self.crumple = np.exp(-(lines / 0.075) ** 2) * ease(-0.35, 0.35, noise(p, 17.0, seed + 3)) * (1 - 0.7 * ease(0, 0.5, self.pad))
        self.grain = 1 - np.abs(noise(p, 1.25, seed + 4)) * 0.6 - np.abs(noise(p, 0.7, seed + 5)) * 0.4

    def sew(self, d, s, there, welt=0.0, beside=0.0):
        thread, hole = stitches(np.abs(d) - beside if beside else d, s)
        self.thread = np.maximum(self.thread, thread * there)
        self.hole = np.maximum(self.hole, hole * there)
        if welt:
            self.welt = np.maximum(self.welt, np.exp(-(d / welt) ** 2) * there)

    def hand(self, facing):
        p, seed = self.p, self.seed
        which, past, turn, finger = S.along(p)
        up = facing[..., 1] * (1 - finger) + np.cos(np.radians(turn)) * finger
        back, front = ease(-0.05, 0.4, up), ease(0.05, -0.4, up)
        thumb = which == 0
        # A seam up each side of every finger.
        r = np.array((12.5, 10.4, 10.6, 10.0, 8.8))[which]
        d = (np.abs(turn) - 88) * r * np.pi / 180
        there = np.where(thumb, ease(30, 40, past[..., 0]), ease(20, 27, past[..., 0])) * ease(17, 13, past[..., 2])
        self.sew(d, past[..., 0], there, 1.0, 1.9)
        # Three raised lines down the back, as gloves have always had, and one round the root of the thumb.
        flat = back * (1 - finger)
        for path in ([(80, 25), (62, 20), (30, 11)], [(83, 0), (60, 0), (28, 0)], [(78, -24), (60, -20), (30, -12)]):
            d, s = track(p, path)
            self.sew(d, s, flat, 1.1, 2.0)
        for path, side in (([(8, 14), (30, 15), (52, 24), (70, 42)], back), ([(6, 8), (28, 9), (50, 19), (68, 34), (74, 46)], front)):
            d, s = track(p, path)
            self.sew(d, s, side * (1 - finger * 0.6), 0.9, 1.8)
        # A stitched pad over the knuckles, quilted between them.
        u = p[..., 0] - np.interp(p[..., 2], (-34, -12, 12, 36), (90, 99, 103, 99)) + 3
        box = np.maximum(np.abs(u) - 14, np.abs(p[..., 2] - 1) - 42)
        on = ease(0.5, -0.7, box) * ease(0.15, 0.5, facing[..., 1])
        quilt = np.max([np.exp(-((p[..., 2] - z) / 1.7) ** 2) for z in (-23, 0, 24)], 0)
        self.pad = np.maximum(self.pad, on * (1 - 0.65 * quilt))
        self.edge = np.maximum(self.edge, np.exp(-(box / 0.8) ** 2) * ease(0.15, 0.5, facing[..., 1]))
        self.sew(box + 2.6, np.where(np.abs(u) > 11, p[..., 2], p[..., 0]), on)
        for z in (-23, 0, 24):
            self.sew(p[..., 2] - z, p[..., 0], on * ease(12, 10, np.abs(u)))
        # And another on the palm, where a hilt wears.
        q = np.stack([np.abs(p[..., 0] - 53) - 28, np.abs(p[..., 2] + 9) - 19], -1)
        box = np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - 10
        on = ease(0.5, -0.7, box) * front * (1 - finger)
        self.pad = np.maximum(self.pad, on * 0.6)
        self.edge = np.maximum(self.edge, np.exp(-(box / 0.8) ** 2) * front * (1 - finger))
        self.sew(box + 2.4, np.where(q[..., 0] > q[..., 1], p[..., 2], p[..., 0]), on)
        # It folds where the hand does.
        d2, d3 = past[..., 1], past[..., 2]
        fold = np.maximum(S.wrinkled(d2, turn, p, seed + 20, 6.0, 3.9), S.wrinkled(d3, turn, p, seed + 24, 4.6, 3.0) * 0.8) * finger
        across = lambda at, wide: np.exp(-((at + 1.0 * noise(p, 7.0, seed + 31)) / wide) ** 2) * front * finger * (0.7 + 0.3 * noise(p, 4.0, seed + 32))  # noqa: E731
        fold = np.max([fold, across(d2, 1.1), across(d2 + 3.6, 0.8) * 0.7, across(d3, 0.9), np.where(thumb, 0, across(past[..., 0] - 22, 1.1))], 0)
        lines = np.max([S.line(p, path, wide * 1.6) * deep for path, wide, deep in S.PALM[:3]], 0) * front * (1 - finger)
        bow = p[..., 0] + 3.0 * noise(p, 13.0, seed + 33) + 1.0 * noise(p, 4.0, seed + 34)
        wrist = np.clip(np.cos(2 * np.pi * bow / 7.5), 0, 1) ** 2 * ease(-34, -22, p[..., 0]) * ease(16, 2, p[..., 0]) * (0.65 + 0.5 * noise(p, 9.0, seed + 35))
        self.fold = np.clip(np.max([fold, 0.7 * lines, wrist], 0), 0, 1)
        # Rubbed pale over what stands out, and dark with grease where things are held.
        bone = np.exp(-(d2 / 7) ** 2) * finger * back + 0.8 * np.exp(-(u / 10) ** 2) * back * (1 - finger) + 0.7 * ease(12, 22, d3) * finger
        self.rub = np.clip(bone, 0, 1)
        self.held = np.clip(front * (0.55 + 0.45 * finger), 0, 1)

    def cuff(self, round_):
        """The cuff, laid out flat: millimetres round it and along it from the wrist."""
        s, t = round_
        wide = s.max()
        self.sew(np.abs(s - wide * 0.62), t, np.ones_like(t), 1.2, 2.1)
        hem = 119.0
        self.pad = np.maximum(self.pad, ease(hem - 13.0, hem - 11.8, t))
        self.edge = np.exp(-((t - hem + 12.5) / 0.9) ** 2)
        self.sew(t - (hem - 9.6), s, np.ones_like(t))
        for at in (hem - 21, hem - 24):
            self.welt = np.maximum(self.welt, -0.8 * np.exp(-((t - at) / 0.7) ** 2))
        bow = t + 4.0 * noise(self.p, 16.0, self.seed + 40) + 1.2 * noise(self.p, 5.0, self.seed + 41)
        self.fold = np.clip(np.cos(2 * np.pi * bow / 11), 0, 1) ** 3 * ease(70, 24, t) * np.clip(0.5 + noise(self.p, 14.0, self.seed + 42), 0, 1) * 0.8
        self.rub = ease(hem - 5, hem, t) * ease(hem + 12, hem + 4, t) + 0.35 * np.clip(noise(self.p, 21.0, self.seed + 43), 0, 1)
        self.held = 0.3 * np.ones_like(t)

    def height(self):
        h = 0.55 * self.pad + 0.42 * self.welt + 0.30 * self.thread - 0.40 * self.hole - 0.62 * self.fold - 0.20 * self.crumple - 0.30 * self.edge
        return h + 0.10 * self.grain + 0.12 * noise(self.p, 6.0, self.seed + 44)

    def colour(self, how):
        p, seed = self.p, self.seed
        worn = how["worn"]
        hide, deep, pale = rgb(how["hide"]), rgb(how["deep"]), rgb(how["pale"])
        broad, blotch, fine = noise(p, 34.0, seed + 50), noise(p, 9.0, seed + 51), noise(p, 2.2, seed + 52)
        tone = mix(hide, deep, np.clip(0.36 + 0.24 * broad + 0.16 * blotch + 0.05 * fine, 0, 1))
        tone = mix(tone, deep * (0.72, 0.68, 0.66), self.held * (0.26 + 0.24 * worn) * np.clip(0.8 + 0.4 * blotch, 0, 1))
        tone = mix(tone, hide * 1.10, 0.35 * self.pad)
        tone = tone * (1 + 0.26 * (self.grain - 0.72))[..., None]
        # Scuffs lie across what stands out: broken, and running with the hand.
        scuffed = ease(0.10, 0.55, noise(p * (0.5, 1, 1), 3.4, seed + 53) * 0.6 + noise(p, 1.2, seed + 54) * 0.3 + 0.9 * self.rub + 0.30 * np.clip(self.welt, 0, 1) - 0.38)
        tone = mix(tone, pale, np.clip(scuffed * (0.14 + 0.52 * worn), 0, 0.72))
        dark = deep * (0.34, 0.31, 0.30)
        tone = mix(tone, dark, np.clip(0.62 * self.fold + 0.34 * self.crumple + 0.55 * self.edge + 0.75 * self.hole + 0.5 * np.clip(-self.welt, 0, 1), 0, 0.86))
        tone = mix(tone, pale, np.clip(self.fold * (1 - self.fold) * 4, 0, 1) * 0.13 * (0.4 + worn))
        # Dirt beside every seam, stains and scratches, less the better it is kept.
        muck = ease(0.05, 0.6, noise(p, 15.0, seed + 55) + 0.4 * blotch)
        tone = mix(tone, dark * 1.5, np.clip(muck * 0.36 * worn, 0, 1))
        for k in range(3):
            turned = p @ np.array([[np.cos(k * 1.1), 0, np.sin(k * 1.1)], [0, 1, 0], [-np.sin(k * 1.1), 0, np.cos(k * 1.1)]])
            cut = ease(0.80, 0.90, noise(turned * (0.045, 0.6, 1.35), 1.0, seed + 60 + k)) * ease(0.0, 0.4, noise(p, 12.0, seed + 65 + k))
            tone = mix(tone, pale * 1.05, cut * 0.75 * worn)
        thread = rgb(how["thread"]) * (1 + 0.12 * fine)[..., None]
        tone = mix(tone, thread, np.clip(self.thread * 1.5, 0, 1))
        return np.clip(tone, 0, 1)

    def shine(self):
        return np.clip(0.34 + 0.10 * self.held + 0.06 * self.rub - 0.16 * self.fold - 0.06 * self.crumple + 0.10 * (self.grain - 0.7) - 0.1 * self.thread, 0.05, 0.9)


# Plain, Fine, Superior and Exquisite, as the painted sheet has them.
KEPT = [
    dict(worn=1.0, hide=0x5f4532, deep=0x3b2a20, pale=0x92775b, thread=0x8d7c60),
    dict(worn=0.62, hide=0x613f29, deep=0x3b261a, pale=0x937050, thread=0x988462),
    dict(worn=0.32, hide=0x5b3521, deep=0x351e14, pale=0x8e6341, thread=0xa28c65),
    dict(worn=0.10, hide=0x4f2a1b, deep=0x2c1610, pale=0x885936, thread=0xa98f5c),
]
MODELS = os.path.join(HERE, "..", "Assets", "_Project", "Models", "People")


def in_parts(count, size, work):
    from concurrent.futures import ThreadPoolExecutor
    with ThreadPoolExecutor(10) as pool:
        return np.concatenate(list(pool.map(work, range(0, count, size))))


def relief(make, p, across, up, step=0.16):
    flat = make(p).height()
    slope = np.stack([make(p + np.eye(3)[k] * step).height() - flat for k in range(3)], -1) / step
    n = np.stack([-(slope * across).sum(-1), -(slope * up).sum(-1), np.ones(len(p))], -1)
    return unit(n) * 0.5 + 0.5


def paint_leather():
    """One picture for every glove: the hand on the left half, the cuff on the right."""
    size, half = S.SIZE, S.SIZE // 2
    near, laid = S.spread(False)
    p, facing, _, _, across, up = laid

    def some(i):
        at = slice(i, i + 20000)
        here = Leather(p[at], facing[at])
        return np.column_stack([here.colour(k) for k in KEPT] + [relief(lambda q: Leather(q, facing[at]), p[at], across[at], up[at]), here.shine()])
    page = np.zeros((size, size, 16))
    page[:] = np.concatenate([rgb(k["deep"]) for k in KEPT] + [(0.5, 0.5, 1.0, 0.3)])
    left = page[:, :half]
    left[near] = in_parts(len(p), 20000, some)
    # The cuff is as wide as it is round, and 180 mm of it goes up half the picture.
    v, u = np.mgrid[0:half, 0:half].astype(float)
    t = ((v + 0.5) / size - 0.01) / 0.48 * 180
    turn = ((u + 0.5) / size - 0.01) / 0.48
    wide = 262.0
    s, t = (turn * wide).ravel(), t.ravel()
    r = wide / 2 / np.pi

    def flat(s, t):
        return np.stack([-t, r * np.cos(s / r), r * np.sin(s / r)], -1)

    def cuff(i):
        a, b = s[i:i + 20000], t[i:i + 20000]
        make = lambda da, db: Leather(flat(a + da, b + db), None, (np.append(a + da, wide)[:-1], b + db), 7)  # noqa: E731
        here = make(0, 0)
        step = 0.16
        h = here.height()
        n = np.stack([-(make(step, 0).height() - h) / step, -(make(0, step).height() - h) / step, np.ones(len(a))], -1)
        return np.column_stack([here.colour(k) for k in KEPT] + [unit(n) * 0.5 + 0.5, here.shine()])
    page[:half, half:] = in_parts(len(s), 20000, cuff).reshape(half, half, 16)
    for k in range(4):
        S.save(page[..., k * 3:k * 3 + 3], os.path.join(MODELS, f"Gloves_{k}.jpg"), quality=90)
    S.save(page[..., 12:15], os.path.join(MODELS, "GlovesRelief.jpg"), quality=94)
    shine(page[..., 15], "GlovesShine.png")


def shine(page, name):
    size = page.shape[0] // 2
    small = page.reshape(size, 2, page.shape[1] // 2, 2).mean((1, 3))
    image = bpy.data.images.new("shine", small.shape[1], size, alpha=True)
    image.alpha_mode, image.colorspace_settings.name = "CHANNEL_PACKED", "Non-Color"
    image.pixels[:] = np.stack([small * 0, small * 0, small * 0, small], -1).astype(np.float32).ravel()
    image.filepath_raw, image.file_format = os.path.join(MODELS, name), "PNG"
    image.save()


def paint_linen():
    size = S.SIZE
    v, u = np.mgrid[0:size, 0:size].astype(float)
    v, u = ((v + 0.5) / size * ROWS).ravel(), ((u + 0.5) / size - 0.004).ravel() / 0.992
    row = np.minimum(np.floor(v), ROWS - 1)
    w = (v - row - 0.04) / 0.92
    wide, long_ = 30.0, 215.0
    a, b = u * long_ + row * long_, w * wide

    def cloth(a, b, row):
        # Woven: threads over and under, some thicker than others, pulled awry.
        along = a + 0.5 * noise(np.stack([a, b, row * 9], -1), 14.0, 70)
        over = b + 0.8 * noise(np.stack([a, b, row * 9], -1), 19.0, 71)
        size_ = 1.25
        i, j = np.floor(along / size_), np.floor(over / size_)
        fa, fb = along / size_ - i, over / size_ - j
        first = (i + j) % 2 == 0
        warp = np.sin(np.pi * fb) * np.where(first, 0.55 + 0.45 * np.sin(np.pi * fa), 0.42)
        weft = np.sin(np.pi * fa) * np.where(first, 0.42, 0.55 + 0.45 * np.sin(np.pi * fb))
        thick = 1 + 0.35 * noise(np.stack([a * 0.02, j * 1.7, row * 3], -1), 1.0, 72)
        h = np.maximum(warp * thick, weft) * 0.30
        # Drawn tight, it puckers across; the edges are frayed.
        pucker = noise(np.stack([a * 1.0, b * 0.28, row * 7], -1), 7.0, 73)
        edge = np.minimum(b, wide - b)
        return h + 0.42 * pucker * ease(0, 6, edge) + 0.5 * np.exp(-((edge - 1.1) / 0.9) ** 2), h, pucker, edge

    def some(i):
        at = slice(i, i + 40000)
        x, y, r = a[at], b[at], row[at]
        h, weave, pucker, edge = cloth(x, y, r)
        step = 0.2
        n = np.stack([-(cloth(x + step, y, r)[0] - h) / step, -(cloth(x, y + step, r)[0] - h) / step, np.ones(len(x))], -1)
        turn = x / long_ * 2 * np.pi
        p = np.stack([r * 21 + y, 34 * np.cos(turn), 34 * np.sin(turn)], -1)
        clean, dull, dirt = rgb(0xa99c82), rgb(0x85785f), rgb(0x40342a)
        blotch = noise(p, 21.0, 75) + 0.45 * noise(p, 7.0, 76)
        tone = mix(clean, dull, np.clip(0.45 + 0.45 * blotch, 0, 1))
        tone = tone * (0.66 + 1.30 * weave)[..., None]
        tone = mix(tone, dirt, np.clip(0.20 + 0.34 * ease(0.15, 0.9, noise(p, 28.0, 77) + 0.5 * noise(p, 8.0, 78)) - 0.20 * pucker, 0, 0.62))
        # Tide marks where it has been wet.
        ring = np.abs(noise(p, 26.0, 79) - 0.25)
        tone = mix(tone, rgb(0x5d4630), 0.42 * np.exp(-(ring / 0.030) ** 2) + 0.20 * ease(0.25, 0.4, noise(p, 26.0, 79)))
        # Dark beneath the turn that lies over it, and threads come loose along the torn edge.
        tone = mix(tone, dirt * 0.55, 0.62 * ease(19.0, 24.0, y) * (r < 10) + 0.10 * np.exp(-(edge / 1.0) ** 2))
        loose = ease(0.2, 0.6, noise(np.stack([x * 1.3, y * 0.5, r], -1), 1.0, 80)) * ease(2.2, 0.4, edge)
        tone = mix(tone, clean * 1.12, 0.5 * loose)
        return np.column_stack([np.clip(tone, 0, 1), unit(n) * 0.5 + 0.5])
    page = in_parts(len(a), 40000, some).reshape(size, size, 6)
    S.save(page[..., :3], os.path.join(MODELS, "Wraps.jpg"), quality=90)
    S.save(page[..., 3:], os.path.join(MODELS, "WrapsRelief.jpg"), quality=93)


if __name__ == "__main__" and "--" in sys.argv:
    asked = sys.argv[sys.argv.index("--") + 1:]
    if "shapes" in asked:
        pieces = [make(her) for her in (False, True) for make in (leather_gloves, gauntlets, short_gauntlets, wraps, under_gloves)]
        for piece in pieces:
            print("GLOVES", piece.name, len(piece.points), "points", len(piece.faces), "faces", np.isnan(np.array(piece.points)).sum(), "lost")
        write(pieces, {}, os.path.join(HERE, "Gloves.txt"))
    if "leather" in asked:
        paint_leather()
        print("GLOVES leather painted")
    if "linen" in asked:
        paint_linen()
        print("GLOVES linen painted")
