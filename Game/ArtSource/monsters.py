"""DEEPFALL's own monsters (0.12.5): the dead, and the living who prey on you. Run with:

blender --background --factory-startup --python monsters.py -- [picture folder] [names]

Each is sculpted on the same standing figure as our people, then its bones are stretched, thickened and bent into its own
build, taking body, clothes and armour with them.
"""
import copy
import os
import sys
import time

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import people as P  # noqa: E402

sys.modules["__main__"] = P  # what the clothes are cut to fit
from sculpt import *  # noqa: E402,F403
import gear as G  # noqa: E402
import armour as A  # noqa: E402

J, SPINE = P.J, P.SPINE
SIDES = ((-1, "_l"), (1, "_r"))

# ------------------------------------------------------------------ The game's names for the bones

NAMES = {"spine_01": "spine", "spine_02": "spine.001", "spine_03": "spine.002", "spine_04": "spine.003", "neck": "spine.004", "head": "spine.005"}
for _e, _E in (("_l", ".L"), ("_r", ".R")):
    for _a, _b in (("shoulder", "shoulder"), ("upperarm", "upper_arm"), ("forearm", "forearm"), ("hand", "hand"), ("upperleg", "thigh"), ("shin", "shin"), ("foot", "foot"), ("toes", "toe")):
        NAMES[_a + _e] = _b + _E
    for _f in P.FINGERS:
        # The fingers close together.
        NAMES[f"{_f}_01{_e}"], NAMES[f"{_f}_02{_e}"], NAMES[f"{_f}_03{_e}"] = "hand" + _E + ".001", "hand" + _E + ".002", "hand" + _E + ".002"
    for _i in (1, 2, 3):
        NAMES[f"thumb_0{_i}{_e}"] = f"thumb.0{_i}{_E}"


# ------------------------------------------------------------------ Builds

def turn_x(degrees):
    a = np.radians(degrees)
    return np.array(((1, 0, 0), (0, np.cos(a), -np.sin(a)), (0, np.sin(a), np.cos(a))))


def turn_z(degrees):
    a = np.radians(degrees)
    return np.array(((np.cos(a), -np.sin(a), 0), (np.sin(a), np.cos(a), 0), (0, 0, 1)))


def bend(points, weights, joints, made, change):
    """Moves points with their bones: joints are where the bones were, made where they are now, change how each has turned and grown."""
    points = np.asarray(points, float)
    out, total = np.zeros_like(points), np.zeros(len(points))
    names = sorted({n for w in weights for n in w})
    for name in names:
        share = np.array([w.get(name, 0.0) for w in weights])
        here = share > 0
        out[here] += share[here, None] * ((points[here] - joints[name]) @ change[name].T + made[name])
        total[here] += share[here]
    return out / total[:, None]


class Build:
    """How a creature differs from a man: its bones' sizes (across, up, deep) and how far each leans, in degrees."""

    def __init__(self, size=None, lean=None, height=1.0):
        self.size, self.lean, self.height = size or {}, lean or {}, height

    def of(self, name, table, plain):
        for key in (name, name[:-2] if name[-2:] in ("_l", "_r") else name):
            if key in table:
                return table[key]
        if "_0" in name and not name.startswith("spine"):
            return table.get("fingers", self.of("hand" + name[-2:], table, plain))
        return plain

    def joints(self):
        old = {n: P.grown(at) for n, (_, at) in P.JOINTS.items()}
        new, change = {}, {}
        for name, (parent, _) in P.JOINTS.items():
            change[name] = turn_x(self.of(name, self.lean, 0.0)) @ np.diag(self.of(name, self.size, (1.0, 1.0, 1.0)))
            new[name] = old[name].copy() if parent is None else new[parent] + change[parent] @ (old[name] - old[parent])
        return old, new, change

    def shape(self, piece, eyes):
        """Gives the finished points, joints and eyes, standing on the floor at its height."""
        old, new, change = self.joints()
        points = bend(P.grown(piece.points), piece.weights, old, new, change)
        eyes = np.array([new["head"] + change["head"] @ (P.grown(e) - old["head"]) for e in eyes])
        low, high = points[:, 1].min(), points[:, 1].max()
        by = self.height / (high - low) if self.height else 1.0
        # On its own feet, wherever its back carries its head.
        middle = np.array((0, low, (new["foot_l"][2] + new["foot_r"][2]) / 2 + 0.03))
        fit = lambda p: (p - middle) * by  # noqa: E731
        return fit(points), {n: fit(p) for n, p in new.items()}, fit(eyes), by


# ------------------------------------------------------------------ Bodies

def withered(over=-0.010, ribs=1.0, belly=0.0, limb=None, muscle=False, wound=True, cell=0.005):
    """A dead man's body from the neck down: skin over ribs, a sunk belly, and bones showing at every joint."""
    limb = over if limb is None else limb
    c = Clay((-0.86, 0.09, -0.26), (0.86, 1.56, 0.26), cell)
    P.torso(c, over, muscle)
    P.neck(c)
    for s in (-1, 1):
        m = np.array((s, 1, 1))
        P.arm(c, s, limb)
        P.leg(c, s, limb)
        # Joints stand out where the flesh has gone.
        c.add(Ball(J("forearm_r") * m + (0, 0.004, -0.014), (0.026, 0.029, 0.029)), 0.014)
        c.add(Ball(J("shin_r") * m + (0, 0.004, 0.026), (0.034, 0.036, 0.028)), 0.014)
        c.add(Ball(J("upperarm_r") * m + (0, 0.018, 0.004), (0.040, 0.034, 0.038)), 0.020)
        c.add(Limb((s * 0.020, 1.424, SPINE + 0.062), (s * 0.175, 1.432, SPINE + 0.018), 0.0105, 0.0100), 0.010)
    if belly > 0:
        c.add(Ball((0, 1.035, SPINE + 0.060), (0.135, 0.125, 0.075 + belly)), 0.05)
    elif ribs > 0:
        c.cut(Ball((0, 1.070, SPINE + 0.125), (0.105, 0.085, 0.052)), 0.045)
    if ribs > 0:
        smooth = c.copy()
        for i in range(8):
            t = np.radians(np.linspace(158, 16 + i * 5.5, 9))
            y = 1.375 - i * 0.034 - np.sin(np.linspace(0, np.pi, 9)) * 0.012 - np.linspace(0, 0.030, 9)
            starts = np.stack([t * 0, y, t * 0 + SPINE], -1)
            ways = np.stack([np.sin(t), t * 0, np.cos(t)], -1)
            rib = starts + ways * (reach(smooth, starts, ways) - 0.004)[:, None]
            for a, b in zip(rib, rib[1:]):
                for s in (-1, 1):
                    c.add(Limb(a * (s, 1, 1), b * (s, 1, 1), 0.0088 * ribs, 0.0088 * ribs), 0.006)
        c.cut(Limb((0, 1.38, SPINE + 0.112), (0, 1.24, SPINE + 0.118), 0.006, 0.010), 0.02)
    for y in np.arange(0.93, 1.47, 0.043):
        start = np.array(((0, y, SPINE),))
        c.add(Ball((0, y, SPINE - reach(c, start, np.array(((0, 0, -1.0),)))[0] + 0.001), (0.011, 0.015, 0.012)), 0.010)
    holes = []
    if wound:
        # An old wound in the side, right through to the ribs.
        holes = [((0.115, 1.165, SPINE + 0.070), (0.050, 0.070, 0.055)), ((-0.36, 1.415, SPINE), (0.06, 0.026, 0.024)), ((-0.115, 0.70, SPINE + 0.075), (0.028, 0.060, 0.030))]
        for at, r in holes:
            c.cut(Ball(at, r), 0.008)
    P.keep_only(c, P.Below(1, P.NECK + 0.012), P.Below(0, P.CUFF + 0.006), P.Below(1, P.SHOE - 0.008, -1))
    return c, holes


def flesh(points, faces, skin_="DeadSkin", holes=(), rot=0.30, seed=5):
    """Which faces are skin, and which are old wounds and rot."""
    points = np.asarray(points, float)
    middle = np.array([points[list(f)].mean(0) for f in faces])
    # Patches run in blotches, not single facets.
    bad = noise(middle, 0.085, seed) + 0.45 * noise(middle, 0.035, seed + 1) > 1 - rot * 1.6
    for at, r in holes:
        bad |= (((middle - at) / (np.array(r) * 1.12)) ** 2).sum(1) < 1
    return ["Rot" if b else skin_ for b in bad]


def dead_body(piece, clay, holes, skin_="DeadSkin", rot=0.3, seed=5, hands=-0.002, claws=0.014, feet=True, bones=True, limb=-0.010):
    G._GUIDES["own"] = clay
    points, faces = facets(*skin(clay), 900, [(lambda p: np.abs(p[:, 0]) > 0.26, 700), (lambda p: p[:, 1] > 1.0, 1700)])
    piece.add(points, faces, flesh(points, faces, skin_, holes, rot, seed), weigh=P.weigh)
    if holes and bones:
        # The ribs, bare across the wound.
        at, r = np.array(holes[0][0]), np.array(holes[0][1])
        for dy in (0.040, 0.010, -0.020, -0.048):
            arc = [at + (-0.062 + 0.075 * k, dy - 0.012 * k, 0.010 - 0.050 * k * k) for k in np.linspace(0, 1.15, 5)]
            piece.add(*G.tube(arc, 0.0075, 5), "Bone", weigh=G.spines)
    for s, end in SIDES:
        c = P.hands_clay(s, 0.0025)
        _, p = c.points()
        near = np.clip((0.82 - np.abs(p[0])) / 0.05, 0, 1)
        c.d -= (hands + (limb - hands) * near).astype(np.float32)
        points, faces = facets(*skin(c), 620)
        piece.add(points, faces, flesh(points, faces, skin_, (), rot * 0.8, seed + 3), weigh=lambda p, e=end: P.weigh(p, lambda n: n.endswith(e) and ("_0" in n or n.startswith(("hand", "forearm")))))
        if claws:
            for name in P.FINGERS:
                a, b = (p * (s, 1, 1) for p in P.finger(name)[2:])
                way = (b - a) / np.linalg.norm(b - a)
                piece.add(*cone(b - way * 0.007 + (0, 0.002, 0), b + way * claws + (0, -claws * 0.35, 0), P.FINGERS[name][4] * 0.62 + hands * 0.5, 4), "Nail", f"{name}_03{end}")
    if feet:
        c = P.feet_clay(0.0035)
        _, p = c.points()
        c.d -= (limb * np.clip((p[1] - 0.045) / 0.07, 0, 1)).astype(np.float32)
        points, faces = facets(*skin(c), 620)
        piece.add(points, faces, flesh(points, faces, skin_, (), rot, seed + 4), weigh=lambda p: P.weigh(p, lambda n: n.startswith(("shin", "foot", "toes"))))


def cone(a, b, r, sides=5):
    """A claw, tooth or thorn: a point standing on a small base."""
    a, b = np.asarray(a, float), np.asarray(b, float)
    way = (b - a) / np.linalg.norm(b - a)
    u = np.cross(way, (0.21, 0.97, 0.13))
    u /= np.linalg.norm(u)
    v = np.cross(u, way)
    ring = [a + (u * np.cos(t) + v * np.sin(t)) * r for t in np.arange(sides) * 2 * np.pi / sides]
    return facing_out(ring + [b], [(i, (i + 1) % sides, sides) for i in range(sides)] + [tuple(range(sides))], (a * 3 + b) / 4)


def dead_head(piece, skin_="DeadSkin", gape=1.0, wide=1.0, fat=0.0, rot=0.3, seed=9, teeth=1.0, ears=True, bare=False):
    """
    A face the flesh has left: sunk eyes, a nose rotted away and a hanging jaw. gape is how far the mouth falls open;
    bare leaves only the skull. Gives where its eyes are.
    """
    c = Clay((-0.13, 1.47, -0.16), (0.13, 1.82, 0.13), 0.003)
    drop = 0.030 * gape
    c.add(Ball((0, 1.704, -0.032), (0.073, 0.082, 0.094)), 0.01)
    c.add(Ball((0, 1.664, 0.014), (0.053, 0.050, 0.044)), 0.03)
    c.add(Ball((0, 1.635, 0.034), (0.035 * wide, 0.022, 0.034)), 0.014)
    if not bare:
        c.add(Limb((0, 1.42, SPINE - 0.010), (0, 1.60, SPINE + 0.014), 0.050 + fat, 0.045 + fat), 0.03)
        for s in (-1, 1):
            c.add(Limb((s * 0.022, 1.45, SPINE + 0.048), (s * 0.056, 1.60, SPINE + 0.006), 0.0105, 0.0105), 0.008)
    else:
        c.add(Limb((0, 1.46, SPINE - 0.004), (0, 1.63, SPINE + 0.004), 0.024, 0.024), 0.02)
        for y in np.arange(1.475, 1.62, 0.025):
            c.add(Ball((0, y, SPINE - 0.004), (0.031, 0.009, 0.030)), 0.003)
    for s in (-1, 1):
        c.add(Limb((s * 0.010, 1.7005, 0.056), (s * 0.058, 1.709, 0.022), 0.0150, 0.0110), 0.010)          # brow
        c.add(Limb((s * 0.024, 1.659, 0.052), (s * 0.068, 1.668, -0.004), 0.0135, 0.0095), 0.010)         # cheekbone
        hinge, corner = np.array((s * 0.060 * (0.9 + 0.1 * wide), 1.650, -0.012)), np.array((s * 0.051 * wide, 1.606 - drop * 0.35, 0.000))
        c.add(Limb(hinge, corner, 0.0125 + fat * 0.6, 0.0130 + fat), 0.012)
        c.add(Limb(corner, (s * 0.016 * wide, 1.590 - drop, 0.046 - drop * 0.2), 0.0125 + fat, 0.0140 + fat * 0.6), 0.012)
        if fat > 0:
            c.add(Ball((s * 0.046, 1.626, 0.022), (0.026 + fat, 0.030 + fat, 0.028)), 0.02)
        else:
            c.cut(Ball((s * 0.057, 1.637, 0.036), (0.016, 0.021, 0.026)), 0.012)
            c.cut(Ball((s * 0.078, 1.694, 0.004), (0.014, 0.024, 0.028)), 0.016)                               # temple
        c.cut(Ball((s * 0.0295, 1.6815, 0.064), (0.0195, 0.0160, 0.030)), 0.005)
        if ears and not bare:
            c.add(Ball((s * 0.075, 1.668, -0.024), (0.008, 0.021, 0.013)), 0.006)
    c.add(Ball((0, 1.588 - drop, 0.048 - drop * 0.2), (0.022 * wide, 0.014, 0.014)), 0.010)
    c.add(Limb((0, 1.697, 0.054), (0, 1.672, 0.064), 0.0085, 0.0075), 0.006)
    c.cut(Ball((0, 1.654, 0.074), (0.0100, 0.0150, 0.0140)), 0.004)
    mouth = np.array((0, 1.6125 - drop * 0.5, 0.052)), np.array((0.031 * wide, 0.009 + drop * 0.55, 0.046))
    c.cut(Ball(*mouth), 0.004)
    P.keep_only(c, P.Below(1, 1.488, -1))
    points, faces = facets(*skin(c), 420, [(lambda p: (p[:, 2] > 0.0) & (p[:, 1] > 1.54), 1150)])
    surface = flesh(points, faces, skin_, (), rot, seed)
    middle = np.array([np.asarray(points)[list(f)].mean(0) for f in faces])
    for at, r, what in ((mouth[0], mouth[1] * (1.03, 1.05, 1.05), "Rot"), ((0, 1.654, 0.074), (0.0118, 0.0172, 0.0170), "Soot"),
                        ((0.0295, 1.6815, 0.062), (0.0185, 0.0150, 0.0285), "Soot"), ((-0.0295, 1.6815, 0.062), (0.0185, 0.0150, 0.0285), "Soot")):
        inside = (((middle - at) / r) ** 2).sum(1) < 1
        surface = [("Soot" if what == "Soot" or m[2] < 0.040 else what) if i else s for s, i, m in zip(surface, inside, middle)]
    piece.add(points, faces, surface, weigh=lambda p: P.weigh(p, lambda n: n in ("head", "neck", "spine_04")))
    if teeth:
        rng = np.random.default_rng(seed)
        for row, (y, way) in enumerate(((1.6215, -1), (1.6000 - drop, 1))):
            for i, a in enumerate(np.linspace(-1.08, 1.08, 9)):
                if rng.random() < 0.16:
                    continue
                at = np.array((np.sin(a) * 0.0285 * wide, y, 0.028 + np.cos(a) * (0.037 if row == 0 else 0.032) - row * drop * 0.2))
                long = 0.0135 * teeth * rng.uniform(0.7, 1.15) * (1.35 if i in (2, 6) else 1)
                if teeth > 1.4:
                    piece.add(*cone(at + (0, -way * 0.004, 0), at + (rng.uniform(-0.002, 0.002), way * long, 0.001), 0.0043, 4), "Bone", "head")
                else:
                    piece.add(*box(at + (0, way * long * 0.3, 0), (0.0068, long * 1.1, 0.0060), (np.sin(a), 0, np.cos(a))), "Bone", "head")
    return [(-0.0295, 1.6815, 0.0480), (0.0295, 1.6815, 0.0480)]


def scraps_of_hair(piece, surface, seed, count=9, long=0.11):
    """A few last strands, hanging from the sides and back of the head."""
    rng = np.random.default_rng(seed)
    for i in range(count):
        a = np.radians(np.linspace(62, 298, count)[i] + rng.uniform(-9, 9))
        out = np.array((np.sin(a), 0, np.cos(a)))
        top = np.array((0, 1.728, -0.032)) + out * (0.069, 1, 0.088)
        drop = long * rng.uniform(0.6, 1.2)
        path = [top + (0, 0.020, 0) - out * 0.014, top + out * 0.004, top + out * 0.012 - (0, drop * 0.5, 0), top + out * 0.008 - (0, drop, 0)]
        piece.add(*G.tube(path, 0.0085, 4, flat=0.35), surface, "head")


# ------------------------------------------------------------------ What they wear

_CLOTHES = {}


def worn(name):
    """A fresh copy of something our people wear."""
    if not _CLOTHES:
        for made in G.clothes() + A.everything() + G.plate_set():
            _CLOTHES[made.name] = made
    return copy.deepcopy(_CLOTHES[name])


def put(piece, thing, dye=None, torn=None, only=None):
    """Adds something worn. dye swaps its surfaces; torn(middles) says which of its facets have rotted away."""
    points = np.array(thing.points, float)
    middle = np.array([points[list(f)].mean(0) for f, _ in thing.faces])
    gone = np.zeros(len(middle), bool) if torn is None else torn(middle)
    first = len(piece.points)
    piece.points.extend(points.tolist())
    piece.weights.extend(thing.weights)
    for (f, s), g in zip(thing.faces, gone):
        if not g:
            piece.faces.append((tuple(first + i for i in f), (dye or {}).get(s, s)))


def rotted(seed, much, size=0.07, low=None):
    """Holes and tatters, more of them towards the hem."""
    def gone(p):
        n = noise(p * (1, 0.55, 1), size, seed) + 0.4 * noise(p, size * 0.4, seed + 1)
        more = 0 if low is None else np.clip((low - p[:, 1]) / 0.12, 0, 1) * 0.5
        return n + more > 1 - much
    return gone


def strap(piece, path, surface="Leather", wide=0.018, thick=0.006, over=0.008, guide="own", weigh=None):
    """A band lying round the trunk: path gives (height, degrees round from the front)."""
    points, ways = [], []
    for y, a in path:
        p, w = G.around(guide, 1, [y], [np.radians(a)], A.middle)
        points.append(p[0][0] + w[0][0] * over)
        ways.append(w[0][0])
    points, ways = np.array(points), np.array(ways)
    along = np.gradient(points, axis=0)
    across = np.cross(along, ways)
    across /= np.linalg.norm(across, axis=1, keepdims=True)
    rows = np.stack([points - across * wide, points + ways * 0.002, points + across * wide], 0)
    piece.add(*G.plate(rows, np.broadcast_to(ways, rows.shape), 0.0, thick), surface, weigh=weigh or G.spines)


def girdle(piece, y, over=0.010, r=0.011, surface="Leather", buckle="DarkIron", guide="own"):
    """A belt drawn close about the creature's own waist."""
    a = np.radians(np.arange(18) * 20.0)
    p, w = G.around(guide, 1, [y], a, A.middle)
    ring = p[0] + w[0] * over + np.stack([a * 0, 0.010 * np.sin(a + 0.8), a * 0], -1)
    piece.add(*G.tube(ring, r, 5, True, 0.5), surface, weigh=G.spines)
    piece.add(*stud(ring[0] + (0, 0, 0.004), (0, 0, 1), r * 1.6, 4), buckle, weigh=G.spines)


def rag(piece, top, low, turn, wide, surface="Cloth", seed=1, bone=None, sway=0.02, out=None, guide="own"):
    """A hanging strip of cloth at the waist, ragged at the foot."""
    if out is None:
        p, _ = G.around(guide, 1, [top], [np.radians(turn)], A.middle)
        d = p[0][0] - (0, top, SPINE)
        out = np.hypot(d[0] / 1.18, d[2] / 0.86) + 0.024
    rng = np.random.default_rng(seed)
    t = np.radians(turn)
    way = np.array((np.sin(t), 0, np.cos(t)))
    side = np.array((np.cos(t), 0, -np.sin(t)))
    rows = []
    for k in np.linspace(0, 1, 5):
        at = np.array((0, top + (low - top) * k, SPINE)) + way * np.array((1.18, 1, 0.86)) * (out + 0.030 * np.sin(k * 2.2) + sway * k)
        half = wide * (1 - 0.15 * k) * rng.uniform(0.92, 1.08)
        ends = rng.uniform(-0.045, 0.030, 5) if k == 1 else np.zeros(5)
        rows.append([at + side * half * e + way * 0.012 * np.cos(e * 5 + seed) * k + (0, d, 0) for e, d in zip((-1, -0.5, 0, 0.5, 1), ends)])
    rows = np.array(rows)
    piece.add(*G.plate(rows, np.broadcast_to(way, rows.shape), 0.0, 0.004), surface, weigh=A.with_legs)


# ------------------------------------------------------------------ The Hollows

def hollow():
    """An ordinary man, long dead, in what is left of his clothes."""
    piece = Piece("Hollow")
    clay, holes = withered()
    dead_body(piece, clay, holes)
    eyes = dead_head(piece)
    scraps_of_hair(piece, "HairGrey", 3)
    low = rotted(4, 0.34, low=1.02)
    side = lambda p: low(p) | ((((p - (0.13, 1.17, 0.05)) / (0.075, 0.095, 0.10)) ** 2).sum(1) < 1) | ((p[:, 0] < -0.13) & (p[:, 1] > 1.30) & (p[:, 2] > -0.05))  # noqa: E731
    put(piece, worn("Shirt"), {"Linen": "Cloth"}, side)
    put(piece, worn("Sleeves"), {"Linen": "Cloth"}, lambda p: (p[:, 0] < 0) | (p[:, 0] > 0.40) & (noise(p, 0.05, 2) > 0.1))
    put(piece, worn("Breeches"), {"Cloth": "Leather"}, rotted(8, 0.26, low=0.60))
    put(piece, worn("Belt 1"), {"Linen": "Cord"})
    put(piece, worn("Boots 2"), None, lambda p: p[:, 0] > 0)
    return piece, eyes, Build({"upperarm": (1.03, 0.94, 0.94), "forearm": (1.05, 0.94, 0.94)}, {"spine_02": 5, "spine_03": 10, "spine_04": 14, "neck": 26, "head": 6}, 1.80)


def ravenous():
    """Starved to sinew: long arms, long claws and a mouth that never shuts."""
    piece = Piece("RavenousHollow")
    clay, holes = withered(-0.017, 1.1, limb=-0.015, wound=False)
    dead_body(piece, clay, holes, rot=0.36, seed=15, claws=0.034, limb=-0.015, hands=-0.003)
    eyes = dead_head(piece, gape=1.9, wide=1.08, rot=0.45, seed=19, teeth=1.7)
    scraps_of_hair(piece, "HairBlack", 8, 5, 0.17)
    girdle(piece, 0.985, 0.008, 0.010, "Cord", "Bone")
    for turn, wide, low, seed in ((4, 0.075, 0.62, 3), (182, 0.090, 0.58, 4), (78, 0.050, 0.74, 5), (-84, 0.055, 0.70, 6)):
        rag(piece, 0.985, low, turn, wide, "Cloth", seed)
    put(piece, worn("Wraps"), {"Linen": "Cloth"}, lambda p: p[:, 0] > 0)
    build = Build({"upperarm": (1.14, 0.90, 0.90), "forearm": (1.20, 0.90, 0.90), "hand": (1.18, 1.0, 1.0), "spine_01": (0.88, 1, 0.9), "spine_02": (0.84, 1.02, 0.88), "spine_03": (0.92, 1.02, 0.95), "spine_04": (0.94, 1, 0.95),
                   "upperleg": (0.90, 1.02, 0.90), "shin": (0.90, 1.05, 0.90), "foot": (1, 1, 1.12), "neck": (0.85, 1.15, 0.85), "head": (0.94, 1.02, 0.97)},
                  {"spine_01": 10, "spine_02": 26, "spine_03": 42, "spine_04": 54, "neck": 60, "head": 8}, 1.66)
    return piece, eyes, build


def drowned():
    """Swollen and pale with water, hung with weed."""
    piece = Piece("DrownedHollow")
    clay, holes = withered(0.012, 0.0, belly=0.085, limb=0.011, wound=False)
    dead_body(piece, clay, holes, "WetSkin", rot=0.16, seed=25, hands=0.0022, claws=0.008, limb=0.011)
    eyes = dead_head(piece, "WetSkin", gape=0.9, wide=1.12, fat=0.007, rot=0.14, seed=29, teeth=0.8)
    scraps_of_hair(piece, "Weed", 5, 11, 0.20)
    torn = rotted(14, 0.30, low=1.05)
    put(piece, worn("Breeches"), None, rotted(18, 0.20, low=0.62))
    put(piece, worn("Sleeves"), {"Linen": "Wool"}, lambda p: rotted(24, 0.35)(p) | (np.abs(p[:, 0]) > 0.42))
    girdle(piece, 0.955, 0.012, 0.012)
    put(piece, worn("Shirt"), {"Linen": "Wool"}, lambda p: torn(p) | (p[:, 1] < 1.20 + 0.05 * np.sin(p[:, 0] * 40)) | (np.abs(p[:, 0]) < 0.05) & (p[:, 2] > 0))
    # Weed, caught on the shoulders and trailing from the arms.
    rng = np.random.default_rng(6)
    for i in range(17):
        a = rng.uniform(-170, 170)
        y = rng.uniform(1.32, 1.43)
        p, w = G.around("coat", 1, [y], [np.radians(a)], A.middle)
        top, way = p[0][0] + w[0][0] * 0.012, w[0][0]
        drop = rng.uniform(0.22, 0.46)
        path = [top]
        for k in np.linspace(0.2, 1, 5):
            q, v = G.around("own", 1, [y - drop * k], [np.radians(a + 5 * np.sin(k * 6 + i))], A.middle)
            path.append(q[0][0] + v[0][0] * 0.024)
        piece.add(*G.tube(path, rng.uniform(0.011, 0.018), 4, flat=0.25), "Weed", weigh=G.spines)
    for s, end in SIDES:
        for x in np.linspace(0.30, 0.72, 6):
            top = np.array((s * (x + rng.uniform(-0.02, 0.02)), 1.42, SPINE + rng.uniform(-0.03, 0.03)))
            drop = rng.uniform(0.10, 0.22)
            # Along the arm, as that hangs too.
            turn = rng.uniform(0, 6.28)
            off = np.array((0, np.cos(turn), np.sin(turn)))
            path = [np.array((s * (x + drop * k), 1.385, SPINE)) + off * (0.056 + 0.022 * np.sin(k * 3)) for k in (0, 0.33, 0.66, 1)]
            piece.add(*G.tube(path, 0.0170, 4, flat=0.25), "Weed", ("upperarm" if x < 0.5 else "forearm") + end)
    # Shells have made a home on it.
    for i in range(13):
        a, y = rng.uniform(-150, 150), rng.uniform(1.12, 1.40)
        p, w = G.around("torso", 1, [y], [np.radians(a)], A.middle)
        piece.add(*cone(p[0][0] + w[0][0] * 0.010, p[0][0] + w[0][0] * 0.032, rng.uniform(0.012, 0.019), 6), "Bone", weigh=G.spines)
    build = Build({"spine_01": (1.10, 1, 1.12), "spine_02": (1.16, 1, 1.18), "spine_03": (1.10, 1, 1.12), "spine_04": (1.06, 1, 1.06), "neck": (1.20, 0.80, 1.20), "head": (1.06, 1.0, 1.02), "upperleg": (1.10, 0.96, 1.10), "shin": (1.16, 0.96, 1.16)},
                  {"spine_01": -4, "spine_02": -2, "spine_03": 8, "spine_04": 16, "neck": 24, "head": 2}, 1.80)
    return piece, eyes, build


def hulking():
    """A giant of a man in life, bent under his own shoulders."""
    piece = Piece("HulkingHollow")
    clay, holes = withered(0.012, 0.0, limb=0.012, muscle=True, wound=False)
    dead_body(piece, clay, holes, rot=0.24, seed=35, hands=0.003, claws=0.010, feet=False, limb=0.012)
    eyes = dead_head(piece, gape=0.8, wide=1.18, fat=0.002, rot=0.30, seed=39, teeth=1.2)
    put(piece, worn("Breeches"), None, rotted(28, 0.12, low=0.60))
    G.boot(piece, "Leather", 0.30, 0.014)
    girdle(piece, 0.985, 0.014, 0.020)
    girdle(piece, 1.040, 0.010, 0.014)
    for turn, wide, low, seed, what in ((2, 0.090, 0.50, 3, "RedWool"), (180, 0.105, 0.52, 4, "RedWool")):
        rag(piece, 0.995, low, turn, wide, what, seed)
    # A harness of old belts, and an iron collar with the links that held him.
    strap(piece, [(1.440, 40), (1.380, 30), (1.290, 14), (1.190, -10), (1.090, -40), (1.030, -66)], over=0.020, wide=0.026)
    strap(piece, [(1.440, -40), (1.380, -30), (1.290, -14), (1.190, 10), (1.090, 40), (1.030, 66)], over=0.026, wide=0.026)
    strap(piece, [(1.440, 140), (1.360, 154), (1.260, 172), (1.150, 196), (1.040, 224)], over=0.018, wide=0.026)
    strap(piece, [(1.440, -140), (1.360, -154), (1.260, -172), (1.150, -196), (1.040, -224)], over=0.024, wide=0.026)
    p, w = G.around("own", 1, [1.240], [0], A.middle)
    piece.add(*stud(p[0][0] + w[0][0] * 0.034, (0, 0, 1), 0.034, 7), "DarkIron", weigh=G.spines)
    t = np.arange(12) * 2 * np.pi / 12
    ring = np.stack([np.sin(t) * 0.096, 1.505 + np.cos(t) * -0.016, SPINE + 0.008 + np.cos(t) * 0.094], -1)
    piece.add(*G.tube(ring, 0.016, 5, True), "DarkIron", "neck")
    for s, end in SIDES:
        for x, r in ((0.600, 0.066), (0.735, 0.056)):
            t = np.arange(10) * 2 * np.pi / 10
            band = np.stack([np.full(10, s * x), 1.385 + np.cos(t) * r, SPINE - 0.006 + np.sin(t) * r], -1)
            piece.add(*G.tube(band, 0.011, 4, True, up=(1, 0, 0)), "DarkIron", "forearm" + end)
        rows = np.array([[(s * x, 1.385 + np.cos(a) * r, SPINE - 0.006 + np.sin(a) * r) for a in np.arange(10) * 2 * np.pi / 10] for x, r in ((0.600, 0.062), (0.670, 0.060), (0.735, 0.052))])
        out = rows - rows.mean(1, keepdims=True)
        piece.add(*G.plate(rows, out / np.linalg.norm(out, axis=-1, keepdims=True), 0.0, 0.004, True), "Leather", "forearm" + end)
    build = Build({"spine_01": (1.16, 1, 1.18), "spine_02": (1.24, 0.96, 1.25), "spine_03": (1.36, 1, 1.36), "spine_04": (1.44, 1, 1.42), "neck": (1.40, 0.62, 1.35), "head": (0.98, 0.96, 0.98), "shoulder": (1.18, 1.35, 1.35),
                   "upperarm": (1.10, 1.50, 1.45), "forearm": (1.14, 1.55, 1.50), "hand": (1.30, 1.36, 1.36), "upperleg": (1.26, 0.94, 1.26), "shin": (1.24, 0.92, 1.22), "foot": (1.22, 1, 1.15)},
                  {"spine_01": 4, "spine_02": 12, "spine_03": 24, "spine_04": 36, "neck": 58, "head": 4}, 1.98)
    return piece, eyes, build


# ------------------------------------------------------------------ The Brigands

def man(piece, number, beard=True, hair=True, body=None):
    from faces import everyone
    if "Face 1" not in _CLOTHES:
        worn("Shirt")
        for made in everyone():
            _CLOTHES[made.name] = made
    for name in [f"Face {number}"] + ([f"Hair {number}"] if hair else []) + ([f"Beard {number}"] if beard else []):
        if name in _CLOTHES:
            put(piece, worn(name))
    hands = [p for p in P.body_pieces() if p.name == "Hands"][0]
    return hands


def tricorne(piece, cloth_="Leather", trim="Brass"):
    """A three-cornered hat, battered and set low."""
    t = np.arange(24) * 2 * np.pi / 24
    centre = np.array((0, 1.742, -0.030))
    tilt = turn_x(-7) @ turn_z(-3)
    place = lambda rows: (rows @ tilt.T) + centre  # noqa: E731
    crown = np.array([[(np.sin(a) * r, y, np.cos(a) * r * 1.20) for a in t] for y, r in ((-0.016, 0.0885), (0.020, 0.0880), (0.056, 0.080), (0.074, 0.060), (0.080, 0.022))])
    out = crown - np.array((0, 0, 0))
    out = out / np.linalg.norm(out, axis=-1, keepdims=True)
    piece.add(*G.plate(place(crown), out @ tilt.T, 0.0, 0.004, True), cloth_, "head")
    top = place(np.array([(np.sin(a) * 0.022, 0.080, np.cos(a) * 0.026) for a in t]))
    piece.add(*facing_out(top, [tuple(range(24))], centre), cloth_, "head")
    # The brim turns up on three sides, and runs out to a point between them, one of them to the front.
    corner = np.maximum(0, np.cos(t * 3)) ** 1.6
    rows = []
    for k in (0.0, 0.35, 0.70, 1.0):
        r = 0.088 + k * (0.052 + 0.060 * corner)
        r = np.where(corner < 0.3, 0.088 + np.minimum(k, 0.5) * 0.060, r)
        y = -0.016 + k * k * (0.070 * (1 - corner) + 0.012 * corner) + 0.004 * np.sin(t * 5 + 1) * k
        rows.append(np.stack([np.sin(t) * r, y, np.cos(t) * r * 1.12], -1))
    rows = np.array(rows)
    up = np.broadcast_to(np.array((0.0, 1.0, 0.0)), rows.shape)
    piece.add(*G.plate(place(rows), up, 0.0, 0.006, True), cloth_, "head")
    piece.add(*G.tube(place(rows[-1]), 0.0046, 4, True), trim, "head")
    piece.add(*stud(place(np.array((-0.088, 0.034, 0.066))), (-0.8, 0.1, 0.6), 0.016, 6), trim, "head")


def brigand():
    """A deserter turned robber: tricorne, long red coat and crossed belts."""
    piece = Piece("Brigand")
    hands = man(piece, 4)
    tricorne(piece)
    coat = worn("Chest 3")
    put(piece, coat, {"Wool": "RedWool", "Silver": "Brass"}, lambda p: p[:, 1] < 0.86)
    A.skirt(piece, "RedWool", 0.450, ((16, 170), (190, 344)), "Brass", 1.5, 0.006)
    G.trousers(piece, "Cloth", 0.10, 0.009)
    G.boot(piece, "Leather", 0.40, 0.012)
    put(piece, hands, None, lambda p: np.abs(p[:, 0]) < 0.785)
    gloves = Piece("g")
    G.glove(gloves, "Leather", 0.0022, 0.70, 800)
    put(piece, gloves)
    strap(piece, [(1.435, 46), (1.360, 32), (1.270, 12), (1.180, -14), (1.095, -44), (1.045, -70)], over=0.032, wide=0.020, guide="coat")
    strap(piece, [(1.435, 134), (1.340, 150), (1.230, 176), (1.120, 204), (1.045, 232)], over=0.030, wide=0.020, guide="coat")
    # Powder charges on the belt across the chest, a pouch, and a scarf over the mouth.
    for y, a in ((1.345, 28), (1.300, 19), (1.250, 7), (1.205, -6), (1.160, -19)):
        p, w = G.around("coat", 1, [y], [np.radians(a)], A.middle)
        at = p[0][0] + w[0][0] * 0.046
        piece.add(*G.tube([at + (0, 0.018, 0), at - (0, 0.030, 0)], 0.0115, 6), "DarkWood", weigh=G.spines)
        piece.add(*G.tube([at + (0, 0.017, 0), at + (0, 0.026, 0)], 0.0085, 6), "Brass", weigh=G.spines)
    p, w = G.around("coat", 1, [0.985], [np.radians(62)], A.middle)
    piece.add(*box(p[0][0] + w[0][0] * 0.050, (0.085, 0.085, 0.040), w[0][0]), "Leather", "spine_01")
    piece.add(*stud(p[0][0] + w[0][0] * 0.072 - (0, 0.012, 0), w[0][0], 0.010, 4), "Brass", "spine_01")
    scarf(piece, "Cloth")
    # His own hair, tied behind.
    for x, long, r in ((0.0, 0.17, 0.020), (0.018, 0.13, 0.014), (-0.018, 0.14, 0.014)):
        piece.add(*G.tube([(x * 0.6, 1.700, -0.118), (x, 1.655, -0.140), (x * 1.3, 1.640 - long * 0.5, -0.150), (x * 1.1, 1.640 - long, -0.140)], r, 5, flat=0.6), "HairDark", "neck")
    piece.add(*G.tube([(0, 1.668, -0.134), (0, 1.644, -0.144)], 0.027, 6), "RedWool", "neck")
    for s in (-1, 1):
        piece.add(*G.tube([(s * 0.068, 1.735, 0.020), (s * 0.076, 1.690, -0.010), (s * 0.066, 1.672, -0.070), (0, 1.690, -0.122)], 0.017, 4, flat=0.6), "HairDark", "head")
    return piece, None, Build({"upperarm": (1.0, 1.04, 1.04)}, {"spine_04": 4, "neck": 8, "head": 3}, 1.93)


def sleeves(piece, surface, near, far, over=0.009):
    c = Clay((near - 0.05, 1.28, -0.16), (far + 0.05, 1.49, 0.08), 0.005)
    P.arm(c, 1, over)
    folds, _ = G.grid_noise(c, 0.035, 44, (1.0, 0.4, 0.4))
    c.d -= np.maximum(folds, 0) * 0.007
    G.mirrored(piece, *cloth(*facets(*skin(c), 420), lambda q: np.maximum(near - q[:, 0], q[:, 0] - far), 0.004, 0.0), surface, weights=lambda q, e: P.weigh(q, lambda n: n in ("upperarm" + e, "forearm" + e), 1.4))


def box(at, size, way):
    """A small satchel or book standing off the body."""
    way = np.asarray(way, float) / np.linalg.norm(way)
    side = np.cross((0, 1, 0), way)
    side /= np.linalg.norm(side)
    up = np.cross(way, side)
    x, y, z = np.array(size) / 2
    points = np.array([np.asarray(at) + side * a * x * (1 - 0.08 * (c > 0)) + up * b * y * (1 - 0.08 * (c > 0)) + way * c * z for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)])
    return facing_out(points, [(0, 1, 3, 2), (4, 5, 7, 6), (0, 1, 5, 4), (2, 3, 7, 6), (0, 2, 6, 4), (1, 3, 7, 5)], points.mean(0))


def scarf(piece, surface, high=1.650):
    """Cloth tied over the nose and mouth, hanging to a point."""
    a = np.radians(np.linspace(-118, 118, 15))
    grid, _, _ = A.skull()
    rows = []
    for y, off, wide in ((high, 0.004, 1.0), (high - 0.022, 0.010, 1.0), (high - 0.055, 0.008, 1.0), (high - 0.095, 0.006, 0.98), (high - 0.135, -0.010, 1.0)):
        front = np.interp(y, (1.50, 1.56, 1.61, 1.65, 1.66), (0.034, 0.070, 0.083, 0.094, 0.090)) + off
        depth = np.where(np.cos(a) > 0, front + 0.028, 0.075 + 0.028 * 0)
        side = np.interp(y, (1.50, 1.56, 1.61, 1.66), (0.040, 0.056, 0.069, 0.078)) * wide + 0.004
        rows.append(np.stack([np.sin(a) * side, np.full(len(a), y) - 0.020 * np.maximum(0, np.cos(a)) ** 3 * (y < high - 0.1), -0.028 + np.cos(a) * depth * np.where(np.cos(a) > 0, np.abs(np.cos(a)) ** 0.15, 1)], -1))
    rows = np.array(rows)
    out = rows - np.array((0, 0, -0.028)) * (1, 0, 1)
    out[..., 1] = 0
    piece.add(*G.plate(rows, out / np.linalg.norm(out, axis=-1, keepdims=True), 0.0, 0.004), surface, weigh=lambda p: P.weigh(p, lambda n: n in ("head", "neck"), 1.2))


def cutthroat():
    """Hooded and quick, with a masked face and bare knives at the belt."""
    piece = Piece("BrigandCutthroat")
    hands = man(piece, 3, True, False)
    put(piece, worn("Head 3"), {"Wool": "Cloth", "Silver": "Cord", "BlueGem": "Brass"})
    scarf(piece, "RedWool", 1.655)
    put(piece, worn("Chest 1"), {"Cloth": "Leather", "Leather": "Cloth"})
    G.trousers(piece, "Cloth", 0.10, 0.007)
    G.boot(piece, "Leather", 0.34, 0.010)
    put(piece, hands)
    put(piece, worn("Wraps"), {"Linen": "Leather"})
    sleeves(piece, "Cloth", 0.34, 0.625)
    strap(piece, [(1.435, 46), (1.360, 32), (1.270, 12), (1.180, -14), (1.095, -44), (1.045, -70)], over=0.032, wide=0.018, guide="coat")
    strap(piece, [(1.435, 134), (1.340, 150), (1.230, 176), (1.120, 204), (1.045, 232)], over=0.030, wide=0.018, guide="coat")
    for y, a in ((1.330, 25), (1.260, 9), (1.190, -11)):
        p, w = G.around("coat", 1, [y], [np.radians(a)], A.middle)
        at = p[0][0] + w[0][0] * 0.045
        piece.add(*G.tube([at + (0.012, 0.050, 0), at + (0.002, 0.008, 0)], 0.0105, 5), "Cord", weigh=G.spines)
        piece.add(*G.tube([at + (0.002, 0.008, 0), at + (-0.020, -0.080, 0.002)], 0.0165, 4, flat=0.35), "Steel", weigh=G.spines)
    rag(piece, 1.020, 0.70, 30, 0.055, "RedWool", 7, out=0.175)
    build = Build({"spine_01": (0.94, 1, 0.94), "spine_02": (0.92, 1, 0.94), "spine_03": (0.94, 1, 0.96), "spine_04": (0.95, 1, 0.96), "upperleg": (0.94, 1, 0.94), "upperarm": (1.0, 0.94, 0.94)},
                  {"spine_02": 6, "spine_03": 12, "spine_04": 18, "neck": 24, "head": 6}, 1.80)
    return piece, None, build


# ------------------------------------------------------------------ The great foes

def robe(piece, surface, rows, spans=((-180, 180),), folds=9, deep=0.05, ragged=0.0, seed=1, trim=None, thick=0.005, weigh=None, slant=0.0):
    """Heavy cloth hanging in folds: rows of (height, half its width, its depth before and behind)."""
    rng = np.random.default_rng(seed)
    rows = np.array(rows, float)
    k = np.linspace(0, 1, len(rows))
    for a, b in spans:
        whole = b - a >= 359
        t = np.radians(np.linspace(a, b, max(4, int((b - a) / 9) + 1)))
        t = t[:-1] if whole else t
        grid = []
        for j, (y, w, f, r) in enumerate(rows):
            wave = 1 + deep * k[j] ** 0.7 * (np.sin(t * folds + seed) + 0.45 * np.sin(t * folds * 1.7 + seed * 2.3))
            grid.append(np.stack([np.sin(t) * w * wave, np.full(len(t), y) + slant * k[j] * np.sin(t), SPINE + np.cos(t) * np.where(np.cos(t) > 0, f, r) * wave], -1))
        grid = np.array(grid)
        if ragged:
            grid[-1, :, 1] += rng.uniform(0, 1, len(t)) ** 1.5 * ragged
            grid[-1, ::3, 1] += ragged * 0.6
        out = np.broadcast_to(np.stack([np.sin(t), t * 0, np.cos(t)], -1), grid.shape)
        piece.add(*G.plate(grid, out, 0.0, thick, whole), surface, weigh=weigh or hanging)
        if trim:
            piece.add(*G.tube(grid[-1], 0.0062, 4, whole), trim, weigh=weigh or hanging)


def hanging(p):
    """The trunk above the waist, and the legs beneath it."""
    p = np.asarray(p, float)
    return [a if y > 0.93 else b for a, b, y in zip(P.weigh(p, lambda n: n.startswith("spine") or n.startswith("shoulder"), 1.6), A.with_legs(p), p[:, 1])]


def cloak_weights(p):
    p = np.asarray(p, float)
    made = []
    for q, w in zip(p, hanging(p)):
        # It hangs from the shoulders, and is only brushed by the legs.
        k = float(np.clip((q[1] - 0.55) / 0.75, 0, 1)) * 0.75
        share = {n: v * (1 - k) for n, v in w.items()}
        share["spine_04"] = share.get("spine_04", 0) + k
        made.append(share)
    return made


def horn(piece, path, r, surface="Bone", bone="head", sides=8, ridges=True):
    """A ridged horn running to a point."""
    path = np.array(path, float)
    at = np.linspace(0, len(path) - 1, 15)
    fine = np.stack([np.interp(at, range(len(path)), path[:, i]) for i in range(3)], -1)
    fine[1:-1] = (fine[:-2] + fine[1:-1] * 2 + fine[2:]) / 4
    way = np.gradient(fine, axis=0)
    way /= np.linalg.norm(way, axis=1, keepdims=True)
    u = np.cross(way, (0.31, 0.2, 0.93))
    u /= np.linalg.norm(u, axis=1, keepdims=True)
    v = np.cross(u, way)
    k = np.linspace(0, 1, len(fine))
    size = r * (1 - k ** 1.5 * 0.94) * (1 + (0.09 * (np.arange(len(fine)) % 2) if ridges else 0))
    t = np.arange(sides) * 2 * np.pi / sides
    rings = fine[:, None] + (u[:, None] * np.cos(t)[None, :, None] + v[:, None] * np.sin(t)[None, :, None]) * size[:, None, None]
    out = (rings - fine[:, None]) / size[:, None, None]
    piece.add(*G.plate(rings, out, 0.0, 0.002, True), surface, bone)


def wrapping(piece, near, far, turns, bones, r, surface="Linen", wide=0.020, seed=2, bothsides=SIDES):
    """Strips of grave cloth wound about the arms, a loose end hanging."""
    rng = np.random.default_rng(seed)
    for s, end in bothsides:
        n = turns * 9 + 1
        a = np.linspace(0, turns * 2 * np.pi, n) + rng.uniform(0, 6)
        x = np.linspace(near, far, n) + rng.uniform(-0.006, 0.006, n)
        axis = np.stack([x, np.full(n, 1.385), np.full(n, SPINE - 0.004)], -1)
        ways = np.stack([a * 0, np.cos(a), np.sin(a)], -1)
        size = np.interp(x, (near, far), r) + rng.uniform(0, 0.004, n)
        mid = axis + ways * size[:, None]
        rows = np.stack([mid - (wide, 0, 0), mid + ways * 0.002, mid + (wide, 0, 0)], 0) * (s, 1, 1)
        piece.add(*(lambda p, f: (p, f if s > 0 else [q[::-1] for q in f]))(*G.plate(rows * (s, 1, 1), np.broadcast_to(ways, rows.shape), 0.0, 0.004)[:2]) if False else G.plate(rows if s > 0 else rows[::-1], np.broadcast_to(ways * (s, 1, 1), rows.shape), 0.0, 0.004), surface, weigh=lambda p, e=end: P.weigh(p, lambda m: m in [b + e for b in bones], 1.4))


def grave_warden():
    """What was set to watch over the dead: a towering thing, horned, in rotting grave cloth and old iron."""
    piece = Piece("GraveWarden")
    clay, holes = withered(0.004, 1.15, limb=0.003, muscle=True, wound=False)
    dead_body(piece, clay, holes, rot=0.26, seed=45, hands=0.001, claws=0.024, limb=0.003)
    eyes = dead_head(piece, "Bone", gape=1.0, wide=1.10, rot=0.10, seed=49, teeth=1.5, bare=True)
    for s in (-1, 1):
        horn(piece, [(s * 0.058, 1.728, -0.020), (s * 0.120, 1.758, -0.050), (s * 0.190, 1.752, -0.050), (s * 0.236, 1.790, 0.010), (s * 0.236, 1.862, 0.062), (s * 0.206, 1.930, 0.070)], 0.036)
        horn(piece, [(s * 0.050, 1.755, -0.060), (s * 0.075, 1.810, -0.110), (s * 0.092, 1.850, -0.170)], 0.017)
    # An iron band about the skull.
    t = np.arange(16) * 2 * np.pi / 16
    piece.add(*G.tube(np.stack([np.sin(t) * 0.079, 1.728 + 0.004 * np.cos(t * 3), -0.032 + np.cos(t) * 0.099], -1), 0.0105, 4, True, 0.6), "DarkIron", "head")
    # The shroud: a torn mantle over the shoulders, and long rags from the waist.
    A.throat(piece, "Cloth", ((1.515, 0.088, 0.082, 0.090), (1.470, 0.122, 0.104, 0.116), (1.440, 0.182, 0.126, 0.146), (1.385, 0.236, 0.150, 0.176)), 0.007, ("neck", "spine_04", "shoulder_l", "shoulder_r"))
    robe(piece, "Cloth", ((1.430, 0.190, 0.10, 0.150), (1.30, 0.225, 0.10, 0.190), (1.05, 0.250, 0.10, 0.225), (0.75, 0.275, 0.10, 0.255), (0.45, 0.300, 0.10, 0.285), (0.24, 0.320, 0.10, 0.305)), ((98, 262),), 11, 0.060, 0.20, 7, weigh=cloak_weights)
    robe(piece, "Linen", ((0.990, 0.176, 0.138, 0.142), (0.86, 0.205, 0.166, 0.170), (0.60, 0.222, 0.186, 0.192), (0.34, 0.236, 0.204, 0.214)), ((-34, 30), (146, 214)), 10, 0.050, 0.16, 5)
    robe(piece, "Cloth", ((1.000, 0.182, 0.146, 0.148), (0.86, 0.212, 0.172, 0.176), (0.66, 0.226, 0.190, 0.196), (0.50, 0.236, 0.200, 0.210)), ((22, 92), (-94, -26), (104, 158), (-158, -108)), 12, 0.060, 0.15, 9)
    girdle(piece, 1.000, 0.018, 0.021, "Leather", "DarkIron")
    girdle(piece, 1.055, 0.010, 0.014, "Cord", "Bone")
    wrapping(piece, 0.36, 0.50, 4, ("upperarm", "forearm"), (0.066, 0.058), seed=4)
    wrapping(piece, 0.56, 0.745, 6, ("forearm", "hand"), (0.060, 0.042), seed=6)
    for y, a, b in ((1.285, 0, 26), (1.215, 18, -22), (1.135, -14, 20)):
        strap(piece, [(y + 0.030 * np.sin(np.radians(d) + a), d) for d in range(-180, 181, 24)], "Linen", 0.022, 0.004, 0.006)
    G.pauldrons(piece, "DarkIron", "DarkIron", "Bone")
    # A chain from shoulder to hip, and the skulls of those it has buried.
    path = [(1.420, 42), (1.340, 28), (1.250, 12), (1.150, -8), (1.060, -36), (1.010, -58)]
    ys, turns = np.interp(np.linspace(0, 5, 19), range(6), [p[0] for p in path]), np.interp(np.linspace(0, 5, 19), range(6), [p[1] for p in path])
    for i, (y, d) in enumerate(zip(ys, turns)):
        p, w = G.around("own", 1, [y], [np.radians(d)], A.middle)
        q = np.arange(6) * 2 * np.pi / 6
        side = np.cross(w[0][0], (0.55, 0.83, 0))
        side /= np.linalg.norm(side)
        along = np.cross(side, w[0][0])
        lay = side if i % 2 else (side * 0.5 + w[0][0] * 0.86)
        link = p[0][0] + w[0][0] * 0.021 + np.cos(q)[:, None] * along * 0.021 + np.sin(q)[:, None] * lay * 0.012
        piece.add(*G.tube(link, 0.0050, 4, True), "DarkIron", weigh=G.spines)
    for d, y in ((38, 0.925), (-62, 0.930)):
        small_skull(piece, d, y)
    build = Build({"spine_01": (1.06, 1, 1.08), "spine_02": (1.10, 1, 1.10), "spine_03": (1.20, 1.02, 1.18), "spine_04": (1.26, 1.02, 1.22), "neck": (1.15, 0.80, 1.1), "head": (1.02, 1.0, 1.02), "shoulder": (1.14, 1.15, 1.15),
                   "upperarm": (1.08, 1.18, 1.16), "forearm": (1.12, 1.14, 1.12), "hand": (1.16, 1.16, 1.16), "upperleg": (1.06, 1.05, 1.06), "shin": (1.04, 1.06, 1.04), "foot": (1.1, 1, 1.1)},
                  {"spine_01": 3, "spine_02": 8, "spine_03": 16, "spine_04": 24, "neck": 40, "head": 6}, 2.32)
    return piece, eyes, build


def small_skull(piece, turn, y):
    """A skull hung from the belt."""
    t = np.radians(turn)
    way = np.array((np.sin(t), 0, np.cos(t)))
    at = np.array((0, y, SPINE)) + way * (0.225, 1, 0.185)
    c = Clay((-0.05, -0.07, -0.05), (0.05, 0.05, 0.06), 0.004)
    c.add(Ball((0, 0, 0), (0.030, 0.032, 0.036)), 0.004)
    c.add(Ball((0, -0.024, 0.016), (0.019, 0.022, 0.017)), 0.010)
    for s in (-1, 1):
        c.cut(Ball((s * 0.0125, -0.006, 0.034), (0.0085, 0.0080, 0.013)), 0.002)
    c.cut(Ball((0, -0.020, 0.036), (0.004, 0.006, 0.008)), 0.002)
    points, faces = facets(*skin(c), 130)
    side = np.cross((0, 1, 0), way)
    points = at + points[:, :1] * side + points[:, 1:2] * np.array((0, 1, 0)) + points[:, 2:] * way
    piece.add(points, faces, "Bone", weigh=A.with_legs)
    piece.add(*G.tube([at + (0, 0.030, 0), at + (0, 0.075, 0) - way * 0.02], 0.005, 4), "Cord", weigh=A.with_legs)


def without_rivets(piece, size):
    """Drops loose bits smaller than this: too small to see on something that big, and there are hundreds of them."""
    of = list(range(len(piece.points)))

    def root(i):
        while of[i] != i:
            of[i] = of[of[i]]
            i = of[i]
        return i
    for f, _ in piece.faces:
        for v in f[1:]:
            of[root(v)] = root(f[0])
    roots = np.array([root(i) for i in range(len(of))])
    points = np.asarray(piece.points, float)
    small = {r for r in set(roots.tolist()) if np.ptp(points[roots == r], axis=0).max() < size}
    piece.faces = [(f, s) for f, s in piece.faces if roots[f[0]] not in small]


def barrow_knight():
    """A buried lord's champion: rusted plate over bare bone, and the last of his colours."""
    piece = Piece("BarrowKnight")
    clay, holes = withered(-0.018, 1.2, limb=-0.017, wound=False)
    dead_body(piece, clay, holes, "Bone", rot=0.10, seed=55, hands=-0.0035, claws=0.006, limb=-0.017, feet=False)
    eyes = dead_head(piece, "Bone", gape=0.7, rot=0.05, seed=59, teeth=1.1, bare=True)
    old = {"Wool": "Cloth", "Silver": "DarkIron", "Brass": "DarkIron"}
    # His helm is broken open below the sights.
    put(piece, worn("Head 4"), old, lambda p: (p[:, 2] > 0.015) & (p[:, 1] < 1.668 - 0.25 * np.abs(p[:, 0] + 0.02)) & (p[:, 1] > 1.545) & (np.abs(p[:, 0] + 0.012) < 0.078))
    put(piece, worn("Chest 4"), old, lambda p: (p[:, 0] > 0.36) & (p[:, 1] > 1.2) | (p[:, 1] < 1.0) & (noise(p, 0.05, 3) > 0.35) | (np.linalg.norm((p - (-0.115, 1.17, SPINE + 0.11)) / (0.070, 0.085, 0.09), axis=1) < 1))
    put(piece, worn("Legs 4"), old, lambda p: (np.linalg.norm((p - (0.12, 0.72, SPINE + 0.05)) / (0.10, 0.10, 0.12), axis=1) < 1) | (noise(p, 0.05, 6) > 0.62) & (p[:, 1] < 0.8))
    put(piece, worn("Boots 1"), old)
    put(piece, worn("Hands 1"), {"Leather": "Bone", **old}, lambda p: (p[:, 0] > 0) & (p[:, 0] > 0.70))
    A.skirt(piece, "Mail", 0.700, ((8, 172), (188, 352)), None, 1.0, 0.010)
    robe(piece, "RedWool", ((0.985, 0.196, 0.158, 0.160), (0.86, 0.226, 0.186, 0.190), (0.62, 0.240, 0.204, 0.210), (0.40, 0.250, 0.216, 0.226)), ((-30, 26), (150, 212)), 10, 0.045, 0.15, 3)
    robe(piece, "RedWool", ((1.445, 0.160, 0.10, 0.150), (1.33, 0.205, 0.10, 0.196), (1.05, 0.215, 0.10, 0.225), (0.75, 0.225, 0.10, 0.245), (0.48, 0.240, 0.10, 0.262)), ((112, 256),), 11, 0.055, 0.24, 4, weigh=cloak_weights)
    girdle(piece, 0.995, 0.046, 0.020, "Leather", "DarkIron")
    without_rivets(piece, 0.022)
    return piece, eyes, Build({"spine_04": (1.06, 1, 1.04), "shoulder": (1.06, 1.05, 1.05), "neck": (1, 0.94, 1)}, {"spine_02": 2, "spine_03": 5, "spine_04": 8, "neck": 16, "head": 4}, 2.05)


def mitre(piece):
    t = np.arange(24) * 2 * np.pi / 24
    peak = np.abs(np.cos(t)) ** 1.3
    rows = []
    for k in (0.0, 0.16, 0.45, 0.75, 1.0):
        x = np.sin(t) * 0.086 * (1 + 0.16 * k - 0.10 * k * k * peak)
        z = -0.034 + np.cos(t) * 0.104 * (1 + 0.04 * k - 0.44 * k * k)
        rows.append(np.stack([x * (1 - 0.90 * np.clip((k * peak - 0.55) / 0.45, 0, 1) * peak), 1.716 + k * (0.066 + 0.225 * peak), z], -1))
    rows = np.array(rows)
    out = rows - (0, 0, -0.034)
    out[..., 1] = 0
    out /= np.linalg.norm(out, axis=-1, keepdims=True)
    piece.add(*G.plate(rows, out, 0.0, 0.006, True), "Linen", "head")
    for r in (0, 1):
        piece.add(*G.tube(rows[r] + out[r] * 0.002, 0.0068, 4, True), "Brass", "head")
    piece.add(*G.tube(rows[-1], 0.0060, 4, True), "Brass", "head")
    for c, s in ((0, 1), (12, -1)):
        piece.add(*G.tube(rows[:, c] + (0, 0, s * 0.004), 0.0072, 4), "Brass", "head")
        at = (rows[2, c] + rows[1, c]) / 2 + (0, 0.012, s * 0.010)
        piece.add(*stud(at, (0, 0, s), 0.017, 6), "Brass", "head")
        piece.add(*stud(at + (0, 0, s * 0.008), (0, 0, s), 0.010, 6), "RedGem", "head")
    # Two tails hang behind.
    for s in (-1, 1):
        path = np.array([(s * 0.034, 1.725, -0.142), (s * 0.038, 1.660, -0.160), (s * 0.040, 1.560, -0.168), (s * 0.044, 1.470, -0.180)])
        rows = np.stack([path - (0.017, 0, 0), path + (0.017, 0, 0)], 1)
        piece.add(*G.plate(rows, np.broadcast_to((0, 0, -1.0), rows.shape), 0.0, 0.003), "Linen", weigh=lambda p: P.weigh(p, lambda n: n in ("head", "neck", "spine_04"), 1.4))


def carrion_abbot():
    """The abbey's last master, dead at his altar and still in his vestments."""
    piece = Piece("CarrionAbbot")
    clay, holes = withered(-0.010, 1.0, wound=False)
    dead_body(piece, clay, holes, rot=0.34, seed=65, claws=0.030)
    eyes = dead_head(piece, gape=1.3, wide=0.98, rot=0.34, seed=69, teeth=1.0, ears=False)
    mitre(piece)
    # Under-robe to the floor, vestment over it, and a mantle on the shoulders.
    G.arming_coat(piece, "RedWool", 0.90, 0.60, 0.020, 0.0)
    robe(piece, "Cloth", ((1.010, 0.185, 0.146, 0.150), (0.86, 0.222, 0.184, 0.190), (0.58, 0.256, 0.224, 0.236), (0.28, 0.292, 0.262, 0.284), (0.035, 0.326, 0.296, 0.336)), folds=13, deep=0.055, ragged=0.05, seed=3)
    robe(piece, "RedWool", ((1.040, 0.182, 0.150, 0.152), (0.88, 0.232, 0.196, 0.202), (0.62, 0.266, 0.236, 0.248), (0.34, 0.300, 0.272, 0.290), (0.20, 0.316, 0.288, 0.312)), ((14, 172), (188, 346)), 12, 0.050, 0.07, 6, "Brass")
    A.throat(piece, "Cloth", ((1.585, 0.076, 0.062, 0.088), (1.530, 0.086, 0.076, 0.092), (1.480, 0.118, 0.098, 0.112), (1.450, 0.160, 0.112, 0.132)), 0.006)
    A.throat(piece, "RedWool", ((1.485, 0.122, 0.104, 0.118), (1.450, 0.190, 0.132, 0.150), (1.390, 0.246, 0.160, 0.186), (1.300, 0.272, 0.178, 0.206), (1.230, 0.284, 0.186, 0.216)), 0.007, ("neck", "spine_04", "spine_03", "shoulder_l", "shoulder_r"))
    t = np.radians(np.arange(18) * 20.0)
    piece.add(*G.tube(np.array([(np.sin(a) * 0.286, 1.230, SPINE + 0.004 + np.cos(a) * (0.188 if np.cos(a) > 0 else 0.218)) for a in t]), 0.0066, 4, True), "Brass", weigh=lambda p: P.weigh(p, lambda n: n in ("spine_04", "spine_03", "shoulder_l", "shoulder_r"), 1.5))
    # The stole: two long bands, crossed and fringed at the foot.
    for s in (-1, 1):
        path = np.array([(s * 0.070, 1.475, SPINE + 0.112), (s * 0.082, 1.420, SPINE + 0.150), (s * 0.080, 1.300, SPINE + 0.186), (s * 0.074, 1.200, SPINE + 0.196), (s * 0.070, 1.050, SPINE + 0.196), (s * 0.074, 0.880, SPINE + 0.212), (s * 0.080, 0.620, SPINE + 0.252), (s * 0.084, 0.440, SPINE + 0.276)])
        rows = np.stack([path - (0.030, 0, 0), path + (0, 0, 0.004), path + (0.030, 0, 0)], 1)
        piece.add(*G.plate(rows, np.broadcast_to((0, 0, 1.0), rows.shape), 0.0, 0.004), "Linen", weigh=hanging)
        for x in (-0.030, 0.030):
            piece.add(*G.tube(path + (x, 0, 0.002), 0.0042, 4), "Brass", weigh=hanging)
        for y in (0.52, 1.13):
            z = np.interp(-y, -path[:, 1], path[:, 2])
            for a, b in (((-0.018, 0), (0.018, 0)), ((0, -0.030), (0, 0.022))):
                piece.add(*G.tube([(s * 0.082 + a[0] - (0.012 if y > 1 and s > 0 else 0) * 0, y + a[1], z + 0.007), (s * 0.082 + b[0], y + b[1], z + 0.007)], 0.0058, 4), "Brass", weigh=hanging)
    # Wide sleeves, hanging open at the wrist.
    for s, end in SIDES:
        a = np.arange(16) * 2 * np.pi / 16
        rings = []
        for x, r in ((0.470, 0.074), (0.560, 0.086), (0.650, 0.104), (0.735, 0.128)):
            wave = 1 + 0.05 * np.sin(a * 5 + x * 9) * (x - 0.45) * 4
            rings.append(np.stack([np.full(16, x) - 0.03 * np.cos(a) * (x - 0.47) * 3, 1.385 - 0.010 + np.cos(a) * r * wave, SPINE + np.sin(a) * r * 0.92 * wave], -1))
        rings = np.array(rings) * (s, 1, 1)
        out = np.stack([a * 0, np.cos(a), np.sin(a)], -1)
        if s < 0:
            rings, out = rings[:, ::-1], out[::-1]
        piece.add(*G.plate(rings, np.broadcast_to(out, rings.shape), 0.0, 0.005, True), "RedWool", weigh=lambda p, e=end: P.weigh(p, lambda n: n in ("upperarm" + e, "forearm" + e), 1.5))
        piece.add(*G.tube(rings[-1], 0.0066, 4, True), "Brass", "forearm" + end)
    # A rope at the waist, with the little bell he calls the dead by.
    girdle(piece, 1.045, 0.040, 0.013, "Cord", "Brass", "coat")
    at = np.array((0.205, 0.925, SPINE + 0.130))
    a = np.arange(10) * 2 * np.pi / 10
    bell = np.array([[at + (np.sin(q) * r, y, np.cos(q) * r) for q in a] for y, r in ((0.030, 0.010), (0.022, 0.026), (-0.010, 0.032), (-0.034, 0.041), (-0.042, 0.050))])
    out = np.broadcast_to(np.stack([np.sin(a), a * 0, np.cos(a)], -1), bell.shape)
    piece.add(*G.plate(bell, out, 0.0, 0.004, True), "Brass", weigh=A.with_legs)
    piece.add(*G.tube([at + (0, 0.020, 0), at + (-0.004, 0.120, -0.010)], 0.005, 4), "Cord", weigh=A.with_legs)
    piece.add(*stud(at + (0, -0.044, 0), (0, -1, 0), 0.011, 5), "DarkIron", weigh=A.with_legs)
    build = Build({"spine_02": (1.0, 1.06, 1.0), "spine_03": (1.02, 1.06, 1.0), "upperarm": (1.05, 0.98, 0.98), "forearm": (1.10, 1.0, 1.0), "hand": (1.16, 1.0, 1.0), "upperleg": (1, 1.10, 1), "shin": (1, 1.08, 1), "neck": (0.92, 1.08, 0.92)},
                  {"spine_01": 1, "spine_02": 5, "spine_03": 13, "spine_04": 22, "neck": 32, "head": 5}, 2.62)
    return piece, eyes, build


# ------------------------------------------------------------------ The War Dog

class Hound:
    """
    A beast sculpted as it stands on all fours, then unfolded onto the bones of a man standing with his arms out, which is
    how the game expects to find it: front legs for arms, and its back upright.
    """

    JOINTS = {
        "spine_01": (0, 0.625, -0.02), "spine_02": (0, 0.640, 0.07), "spine_03": (0, 0.645, 0.24), "spine_04": (0, 0.640, 0.40), "neck": (0, 0.665, 0.57), "head": (0, 0.800, 0.735),
        "shoulder_r": (0.040, 0.660, 0.500), "upperarm_r": (0.118, 0.525, 0.535), "forearm_r": (0.128, 0.300, 0.440), "hand_r": (0.122, 0.052, 0.475),
        "upperleg_r": (0.092, 0.595, -0.01), "shin_r": (0.118, 0.368, 0.130), "foot_r": (0.108, 0.175, -0.130), "toes_r": (0.108, 0.035, -0.035),
    }
    RISE = 0.130

    def __init__(self):
        self.at = {}
        for n, p in self.JOINTS.items():
            for m, s in ((n, 1), (n[:-2] + "_l", -1)) if n.endswith("_r") else ((n, 1),):
                self.at[m] = np.array(p, float) * (s, 1, 1)
        for _, end in SIDES:
            for name in P.JOINTS:
                if name.endswith(end) and name not in self.at:
                    i = int(name[-3])
                    self.at[name] = self.at["hand" + end] + (0, -0.010 * i, 0.016 * i)
        self.stance = None

    def lines(self):
        A_ = self.at
        made = {"spine_01": (A_["spine_01"] - (0, 0, 0.10), A_["spine_02"], 0.09), "spine_02": (A_["spine_02"], A_["spine_03"], 0.09), "spine_03": (A_["spine_03"], A_["spine_04"], 0.12),
                "spine_04": (A_["spine_04"], A_["neck"] - (0, 0.04, 0.03), 0.13), "neck": (A_["neck"], A_["head"], 0.075), "head": (A_["head"], A_["head"] + (0, 0, 0.24), 0.07)}
        for _, e in SIDES:
            made["shoulder" + e] = (A_["shoulder" + e], A_["upperarm" + e], 0.06)
            for a, b, r in (("upperarm", "forearm", 0.055), ("forearm", "hand", 0.035), ("upperleg", "shin", 0.075), ("shin", "foot", 0.04), ("foot", "toes", 0.030)):
                made[a + e] = (A_[a + e], A_[b + e], r)
            made["hand" + e] = (A_["hand" + e], A_["hand" + e] + (0, -0.03, 0.05), 0.035)
            made["toes" + e] = (A_["toes" + e], A_["toes" + e] + (0, -0.01, 0.07), 0.035)
        return made

    def weigh(self, names=None, sharp=5.0):
        made = {n: v for n, v in self.lines().items() if names is None or names(n)}

        def give(p):
            p = np.asarray(p, float)
            near = []
            for a, b, r in made.values():
                w = b - a
                t = np.clip(((p - a) @ w) / (w @ w), 0, 1)
                near.append(np.maximum(np.linalg.norm(p - a - t[:, None] * w, axis=1) / r, 0.05))
            near = np.array(near)
            share = (near.min(0) / near) ** sharp
            share[share < 0.06] = 0
            share /= share.sum(0)
            return [{n: float(v) for n, v in zip(made, column) if v > 0} for column in share.T]
        return give

    def shape(self, piece, eyes):
        old, points = self.at, np.asarray(piece.points, float)
        new, change = {}, {n: np.eye(3) for n in old}
        back = turn_x(-88)
        if (back @ np.array((0, 0, 1.0)))[1] < 0:
            back = turn_x(88)
        for n in ("spine_02", "spine_03", "spine_04", "shoulder_l", "shoulder_r"):
            change[n] = back

        def frame(way, front):
            way = way / np.linalg.norm(way)
            front = front - way * (way @ front)
            front /= np.linalg.norm(front)
            return np.stack([way, front, np.cross(way, front)], 1)

        for s, e in SIDES:
            for a, b in (("upperarm", "forearm"), ("forearm", "hand")):
                change[a + e] = frame(np.array((s, 0, 0.0)), np.array((0, 1.0, 0))) @ frame(old[b + e] - old[a + e], np.array((0, 0, 1.0))).T
            down = frame(np.array((s, 0, 0.0)), np.array((0, 1.0, 0))) @ frame(np.array((0, -1.0, 0)), np.array((0, 0, 1.0))).T
            for n in old:
                if n.endswith(e) and (n.startswith("hand") or "_0" in n):
                    change[n] = down
            # The hind legs straighten to carry it higher: it sinks again as it prowls.
            hip, knee, hock = (old[n + e] for n in ("upperleg", "shin", "foot"))
            tall = hip + (0, self.RISE, 0)
            la, lb = np.linalg.norm(knee - hip), np.linalg.norm(hock - knee)
            gap = hock - tall
            d = np.linalg.norm(gap)
            assert d < la + lb, "its hind legs can't reach"
            along = (la * la - lb * lb + d * d) / (2 * d)
            out = np.array((0, 0, 1.0)) - gap * (gap[2] / d / d)
            knee_ = tall + gap / d * along + out / np.linalg.norm(out) * np.sqrt(la * la - along * along)
            fore = np.array((1.0, 0, 0))
            change["upperleg" + e] = frame(knee_ - tall, fore) @ frame(knee - hip, fore).T
            change["shin" + e] = frame(hock - knee_, fore) @ frame(hock - knee, fore).T
        for n, (parent, _) in P.JOINTS.items():
            new[n] = old[n] + (0, self.RISE, 0) if parent is None else new[parent] + change[parent] @ (old[n] - old[parent])
        self.stance = points
        moved = bend(points, piece.weights, old, new, change)
        eyes = np.array([new["head"] + (np.asarray(e) - old["head"]) for e in eyes])
        low = np.array((0, moved[:, 1].min(), 0))
        return moved - low, {n: p - low for n, p in new.items()}, eyes - low, 1.0


def war_dog():
    """A hound bred for war and long dead: hide drawn tight on its ribs, half its flesh gone, still in its iron."""
    piece, build = Piece("TunnelHound"), Hound()
    at = build.at
    c = Clay((-0.27, -0.01, -0.36), (0.27, 0.80, 0.70), 0.005)
    c.add(Ball((0, 0.545, 0.42), (0.122, 0.175, 0.200)), 0.02)                 # the deep chest
    c.add(Ball((0, 0.570, 0.24), (0.108, 0.125, 0.180)), 0.05)
    c.add(Limb((0, 0.615, 0.12), (0, 0.610, -0.06), 0.068, 0.076), 0.05)       # a tucked waist
    c.add(Ball((0, 0.605, -0.07), (0.092, 0.092, 0.105)), 0.04)
    c.add(Limb((0, 0.655, 0.44), (0, 0.690, 0.58), 0.105, 0.080), 0.05)        # withers
    for s, e in SIDES:
        c.add(Limb(at["shoulder" + e] - (0, 0.01, 0), at["upperarm" + e], 0.052, 0.058), 0.03)
        c.add(Limb(at["upperarm" + e], at["forearm" + e], 0.056, 0.035), 0.03)
        c.add(Limb(at["forearm" + e] + (0, 0.022, -0.026), at["forearm" + e], 0.020, 0.024), 0.015)
        c.add(Limb(at["forearm" + e], at["hand" + e], 0.033, 0.022), 0.015)
        c.add(Ball(at["hand" + e] + (0, 0.012, 0), (0.026, 0.024, 0.027)), 0.012)
        c.add(Ball((at["upperleg" + e] + at["shin" + e]) / 2 + (s * 0.004, 0.060, -0.022), (0.050, 0.115, 0.080)), 0.04)
        c.add(Limb(at["upperleg" + e], at["shin" + e], 0.066, 0.040), 0.03)
        c.add(Ball(at["shin" + e] + (0, 0.004, 0.012), (0.032, 0.036, 0.032)), 0.015)
        c.add(Limb(at["shin" + e], at["foot" + e], 0.040, 0.019), 0.02)
        c.add(Ball(at["foot" + e] + (0, 0.008, -0.012), (0.019, 0.026, 0.026)), 0.012)
        c.add(Limb(at["foot" + e], at["toes" + e] + (0, 0.004, 0), 0.020, 0.023), 0.012)
        for foot in (at["hand" + e] + (0, -0.028, 0.024), at["toes" + e] + (0, -0.011, 0.024)):
            c.add(Ball(foot, (0.036, 0.021, 0.036)), 0.014)
            for k in (-1.5, -0.5, 0.5, 1.5):
                c.add(Ball(foot + (k * 0.0185, -0.003, 0.031 - abs(k) * 0.006), (0.0115, 0.0155, 0.020)), 0.005)
    c.cut(Ball((0, 0.440, 0.10), (0.130, 0.080, 0.130)), 0.05)
    smooth = c.copy()
    for i in range(9):
        z = 0.505 - i * 0.041
        t = np.radians(np.linspace(28, 152 - i * 3.5, 10))
        starts = np.stack([t * 0, t * 0 + 0.555, z - np.linspace(0, 0.050, 10)], -1)
        ways = np.stack([np.sin(t), np.cos(t), t * 0], -1)
        rib = starts + ways * (reach(smooth, starts, ways) - 0.003)[:, None]
        for a, b in zip(rib, rib[1:]):
            for s in (-1, 1):
                c.add(Limb(a * (s, 1, 1), b * (s, 1, 1), 0.0095, 0.0095), 0.006)
    # Its left flank is open to the ribs.
    wound, size = np.array((0.105, 0.545, 0.285)), np.array((0.060, 0.085, 0.105))
    c.cut(Ball(wound, size), 0.008)
    holes = [(wound, size), ((-0.120, 0.470, -0.02), (0.040, 0.060, 0.035)), ((-0.095, 0.62, 0.30), (0.05, 0.035, 0.05))]
    points, faces = facets(*skin(c), 3300)
    piece.add(points, faces, mange(points, faces, flesh(points, faces, "DeadSkin", holes, 0.32, 75), 0.50), weigh=build.weigh())
    trunk = lambda n: n.startswith("spine")  # noqa: E731
    for i in range(5):
        z = 0.365 - i * 0.041
        arc = [(0.030 + 0.074 * np.sin(k), 0.645 - 0.170 * (k / 2.6), z - 0.016 * k) for k in np.linspace(0.1, 2.6, 8)]
        piece.add(*G.tube(arc, 0.0085, 5), "Bone", weigh=build.weigh(trunk))
    # Spines of bone down its back, and a rat's tail.
    for i, z in enumerate(np.linspace(0.50, -0.12, 14)):
        start = np.array(((0, 0.62, z),))
        y = 0.62 + reach(c, start, np.array(((0, 1.0, 0),)))[0]
        long = 0.030 + 0.022 * np.sin(np.pi * min(1, i / 7))
        piece.add(*cone((0, y - 0.010, z), (0, y + long, z - 0.022), 0.0135, 5), "Bone", weigh=build.weigh(trunk))
    tail = np.array([(0, 0.630, -0.155), (0, 0.610, -0.235), (0.006, 0.530, -0.300), (0.004, 0.430, -0.335), (-0.006, 0.340, -0.380), (0.004, 0.290, -0.440)])
    for k, (a, b) in enumerate(zip(tail, tail[1:])):
        piece.add(*G.outward(*G.rod([a, (a + b) / 2, b], 0.021 - k * 0.0032, 6)), "Rot" if k == 3 else "DeadSkin", "spine_01")
    # Claws.
    for s, e in SIDES:
        for bone, foot in (("hand", at["hand" + e] + (0, -0.030, 0.024)), ("toes", at["toes" + e] + (0, -0.013, 0.024))):
            for k in (-1.5, -0.5, 0.5, 1.5):
                p = foot + (k * 0.0185, 0.002, 0.044 - abs(k) * 0.006)
                piece.add(*cone(p, p + (k * 0.002, -0.014, 0.026), 0.0062, 4), "Nail", bone + e)
    eyes = hound_head(piece, build)
    hound_iron(piece, build, c)
    return piece, eyes, build


def mange(points, faces, surface, above):
    """A black coat, worn away in patches and gone from beneath."""
    points = np.asarray(points, float)
    middle = np.array([points[list(f)].mean(0) for f in faces])
    coat = noise(middle, 0.075, 23) * 0.5 + (middle[:, 1] - above) * 5 > 0.10
    return ["HairBlack" if c and s != "Rot" else s for c, s in zip(coat, surface)]


def hound_head(piece, build):
    """A long skull with the hide shrunk to it, jaws open, one cheek gone to the teeth."""
    c = Clay((-0.12, 0.58, 0.48), (0.12, 0.96, 1.06), 0.0035)
    c.add(Limb((0, 0.655, 0.530), (0, 0.795, 0.735), 0.096, 0.070), 0.03)
    for s in (-1, 1):
        c.add(Limb((s * 0.050, 0.640, 0.56), (s * 0.040, 0.775, 0.735), 0.020, 0.016), 0.012)
    c.add(Ball((0, 0.830, 0.785), (0.071, 0.060, 0.080)), 0.03)
    c.add(Limb((0, 0.830, 0.835), (0, 0.806, 0.975), 0.049, 0.035), 0.025)
    c.add(Ball((0, 0.812, 1.004), (0.021, 0.017, 0.016)), 0.008)
    drop = 0.030
    for s in (-1, 1):
        c.add(Limb((s * 0.030, 0.866, 0.850), (s * 0.052, 0.858, 0.800), 0.013, 0.011), 0.010)       # brow
        c.add(Limb((s * 0.040, 0.818, 0.860), (s * 0.064, 0.808, 0.775), 0.012, 0.012), 0.010)       # cheekbone
        c.add(Limb((s * 0.052, 0.795, 0.780), (s * 0.034, 0.740, 0.830), 0.020, 0.017), 0.015)       # jaw
        c.add(Limb((s * 0.034, 0.740, 0.830), (s * 0.014, 0.752 - drop, 0.965), 0.015, 0.011), 0.012)
        c.cut(Ball((s * 0.041, 0.843, 0.862), (0.017, 0.013, 0.021)), 0.004)
        c.cut(Ball((s * 0.062, 0.840, 0.800), (0.014, 0.022, 0.030)), 0.012)
        c.cut(Ball((s * 0.009, 0.813, 1.016), (0.0055, 0.0060, 0.0080)), 0.002)
    c.add(Ball((0, 0.750 - drop, 0.972), (0.018, 0.010, 0.014)), 0.008)
    c.cut(Limb((0, 0.768, 0.835), (0, 0.762, 1.03), 0.020, 0.024), 0.005)
    points, faces = facets(*skin(c), 1650)
    points = np.asarray(points)
    surface = flesh(points, faces, "DeadSkin", [((0.055, 0.78, 0.87), (0.035, 0.035, 0.06))], 0.34, 79)
    surface = mange(points, faces, surface, 0.835)
    middle = np.array([points[list(f)].mean(0) for f in faces])
    mouth = (np.abs(middle[:, 0]) < 0.024) & (middle[:, 1] > 0.735) & (middle[:, 1] < 0.792) & (middle[:, 2] > 0.80)
    socket = (((np.abs(middle) - (0.041, 0.843, 0.860)) / (0.0165, 0.0125, 0.020)) ** 2).sum(1) < 1
    nose = (middle[:, 2] > 1.000) & (middle[:, 1] > 0.79)
    surface = ["Soot" if a or n else "Rot" if m else s for s, a, n, m in zip(surface, socket, nose, mouth)]
    skull = lambda n: n in ("neck", "head", "spine_04")  # noqa: E731
    piece.add(points, faces, surface, weigh=build.weigh(lambda n: n in ("neck", "head")))
    rng = np.random.default_rng(6)
    for s in (-1, 1):
        for i, z in enumerate(np.linspace(0.850, 0.992, 9)):
            k = (z - 0.85) / 0.142
            x, long = 0.034 - 0.017 * k, 0.034 if i == 7 else 0.013 + 0.005 * rng.random()
            piece.add(*cone((s * x, 0.797 - 0.008 * k, z), (s * (x + 0.003), 0.797 - 0.008 * k - long, z + 0.003), 0.0058 if i == 7 else 0.0048, 4), "Bone", "head")
            y = 0.762 - (drop + 0.004) * k
            x, z, long = 0.031 - 0.018 * k, z - 0.020, 0.030 if i == 7 else 0.011 + 0.005 * rng.random()
            piece.add(*cone((s * x, y, z), (s * (x + 0.002), y + long, z + 0.003), 0.0055 if i == 7 else 0.0045, 4), "Bone", "head")
        # Ears: one torn short.
        base, tip = np.array((s * 0.046, 0.872, 0.765)), np.array((s * 0.084, 0.960 if s < 0 else 0.925, 0.700))
        out, side = np.array((s * 0.8, 0.2, 0.45)), np.array((-s * 0.25, -0.15, 0.95))
        rows = np.array([[base - side * 0.030, base + out * 0.012, base + side * 0.030], [(base + tip) / 2 - side * 0.022, (base + tip) / 2 + out * 0.006, (base + tip) / 2 + side * 0.020], [tip - side * 0.004, tip, tip + side * 0.004]])
        piece.add(*G.plate(rows, np.broadcast_to(out / np.linalg.norm(out), rows.shape), 0.0, 0.005), "DeadSkin", "head")
    return [(-0.041, 0.843, 0.853), (0.041, 0.843, 0.853)]


def hound_iron(piece, build, body):
    """A spiked collar, plates over its shoulders and back, and the straps that hold them on."""
    trunk = lambda n: n.startswith("spine")  # noqa: E731
    # The collar goes round the neck, square to it.
    way = np.array((0, 0.140, 0.205)) / np.linalg.norm((0, 0.140, 0.205))
    up = np.array((0, way[2], -way[1]))
    middle = np.array((0, 0.712, 0.612))
    t = np.arange(14) * 2 * np.pi / 14
    out = np.stack([np.sin(t)[:, None] * np.array((1.0, 0, 0)) + np.cos(t)[:, None] * up] * 3)
    rows = middle + out * np.array((0.096, 0.100, 0.092))[:, None, None] + np.array((-0.026, 0, 0.026))[:, None, None] * way
    piece.add(*G.plate(rows, out, 0.0, 0.008, True), "DarkIron", "neck")
    for i in range(0, 14, 2):
        p = middle + out[0][i] * 0.098
        piece.add(*cone(p, p + out[0][i] * 0.050 + way * 0.004, 0.0115, 5), "Steel", "neck")
    hang = middle - up * 0.105
    link = np.arange(7) * 2 * np.pi / 7
    for i in range(4):
        side = np.array((1.0, 0, 0)) if i % 2 else np.array((0, 0.2, 1.0))
        ring = hang - np.array((0, 0.030 * i, 0)) + np.sin(link)[:, None] * side * 0.012 + np.cos(link)[:, None] * np.array((0, 0.020, 0))
        piece.add(*G.tube(ring, 0.0052, 4, True), "DarkIron", "neck")
    # Overlapping plates along the back.
    for i, (z, far, wide) in enumerate(((0.500, 62, 0.056), (0.405, 66, 0.056), (0.310, 60, 0.056), (0.215, 54, 0.052))):
        turn = np.radians(np.linspace(-far, far, 9))
        rows, ways = [], []
        for dz, over in ((wide, 0.026), (0.0, 0.020), (-wide, 0.012)):
            starts = np.stack([turn * 0, turn * 0 + 0.560, np.full(9, z + dz)], -1)
            w = np.stack([np.sin(turn), np.cos(turn), turn * 0], -1)
            rows.append(starts + w * (reach(body, starts, w) + over)[:, None])
            ways.append(w)
        rows, ways = np.array(rows), np.array(ways)
        piece.add(*G.plate(rows, ways, 0.0, 0.007), "DarkIron" if i % 2 else "Steel", weigh=build.weigh(trunk))
        piece.add(*G.tube(rows[2] + ways[2] * 0.003, 0.0055, 4), "DarkIron", weigh=build.weigh(trunk))
        for k in (0, 8):
            piece.add(*stud(rows[1][k] * (0.97, 1, 1) + ways[1][k] * 0.004, ways[1][k], 0.009, 5), "Brass", weigh=build.weigh(trunk))
        if i in (0, 2):
            around = np.radians(np.linspace(far, 360 - far, 18))
            starts = np.stack([around * 0, around * 0 + 0.540, np.full(18, z - 0.010)], -1)
            w = np.stack([np.sin(around), np.cos(around), around * 0], -1)
            path = starts + w * (reach(body, starts, w) + 0.007)[:, None]
            band = np.stack([path - (0, 0, 0.014), path + (0, 0, 0.014)])
            piece.add(*G.plate(band, np.stack([w, w]), 0.0, 0.006), "Leather", weigh=build.weigh(trunk))
    # A plate on each shoulder.
    for s, e in SIDES:
        rows, ways = [], []
        for a in np.linspace(-0.9, 0.9, 5):
            row, way_ = [], []
            for b in np.linspace(-0.9, 0.9, 5):
                w = np.array((s * np.cos(a) * np.cos(b), np.sin(a), np.cos(a) * np.sin(b)))
                row.append(build.at["upperarm" + e] + (0, 0.015, -0.005) + w * (0.078, 0.112, 0.090))
                way_.append(w)
            rows.append(row if s > 0 else row[::-1])
            ways.append(way_ if s > 0 else way_[::-1])
        piece.add(*G.plate(np.array(rows), np.array(ways), 0.0, 0.007), "Steel", "upperarm" + e)
        piece.add(*G.tube(np.array(rows)[0], 0.0055, 4), "DarkIron", "upperarm" + e)
        p = build.at["upperarm" + e] + (s * 0.076, 0.020, -0.005)
        piece.add(*cone(p, p + (s * 0.045, 0.014, 0), 0.014, 5), "DarkIron", "upperarm" + e)


EVERYONE = {"Hollow": hollow, "RavenousHollow": ravenous, "DrownedHollow": drowned, "HulkingHollow": hulking, "Brigand": brigand, "BrigandCutthroat": cutthroat,
            "GraveWarden": grave_warden, "BarrowKnight": barrow_knight, "CarrionAbbot": carrion_abbot,
            "TunnelHound": war_dog}

COLOURS.update({"DeadSkin": (0.24, 0.25, 0.19), "WetSkin": (0.36, 0.42, 0.40), "Rot": (0.13, 0.05, 0.04), "Nail": (0.09, 0.08, 0.06), "Weed": (0.05, 0.09, 0.05), "Bone": (0.48, 0.41, 0.29), "DarkWood": (0.07, 0.045, 0.03),
                "Walnut": (0.13, 0.07, 0.04), "Stone": (0.2, 0.2, 0.21), "RedGem": (0.3, 0.02, 0.03), "BlueGem": (0.05, 0.12, 0.3), "Ember": (1, 0.4, 0.08), "GhostCloth": (0.12, 0.42, 0.38), "GhostSkin": (0.25, 0.62, 0.56)})


def seen(piece, points, rays=40):
    """Leaves out every face with something close in front of it whichever way you look: skin under clothes, and linings."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    points = np.asarray(points, float)
    tree = BVHTree.FromPolygons([Vector(p) for p in points], [(f[0], f[i], f[i + 1]) for f, _ in piece.faces for i in range(1, len(f) - 1)])
    k = np.arange(rays) + 0.5
    up, turn = 1 - 2 * k / rays, k * 2.399963
    ways = np.stack([np.cos(turn) * np.sqrt(1 - up * up), up, np.sin(turn) * np.sqrt(1 - up * up)], -1)
    kept = set()
    for number, (f, s) in enumerate(piece.faces):
        for i in range(1, len(f) - 1):
            ring = points[[f[0], f[i], f[i + 1]]]
            n = np.cross(ring[1] - ring[0], ring[2] - ring[0])
            size = np.linalg.norm(n)
            if size < 1e-14:
                continue
            n /= size
            start = Vector(ring.mean(0) + n * 0.0008)
            if any(tree.ray_cast(start, Vector(w), 0.45)[0] is None for w in ways[ways @ n > 0.12]):
                kept.add(number)
                break
    # And what lies just inside an opening, which shows as it moves.
    for _ in range(1):
        beside = {v for n in kept for v in piece.faces[n][0]}
        kept |= {n for n, (f, _) in enumerate(piece.faces) if any(v in beside for v in f)}
    piece.faces = [piece.faces[n] for n in sorted(kept)]


def write_monster(piece, eyes, build):
    living = not eyes
    points, joints, eyes, by = build.shape(piece, eyes or [(-0.03, 1.680, 0.040)])
    was = len(piece.faces)
    stance = getattr(build, "stance", None)
    seen(piece, points if stance is None else stance)
    print("PEOPLE", piece.name, was, "faces, seen", len(piece.faces))
    keep = {}
    for name, (parent, _) in P.JOINTS.items():
        short = NAMES[name]
        if short not in keep:
            keep[short] = (NAMES[parent] if parent else None, joints[name])
    for _, end in SIDES:
        E = end[-1].upper()
        for i in (1, 2):
            keep[f"hand.{E}.00{i}"] = (keep[f"hand.{E}.00{i}"][0], (joints[f"middle_0{i}{end}"] + joints[f"ring_0{i}{end}"]) / 2)
    weights = []
    for w in piece.weights:
        share = {}
        for n, v in w.items():
            share[NAMES[n]] = share.get(NAMES[n], 0) + v
        weights.append(share)
    done = Piece(piece.name)
    called = {"WetSkin": "SkinPale", "Weed": "Leaf", "Nail": "Soot"}
    done.points, done.faces, done.weights = points.tolist(), [(f, called.get(t, t)) for f, t in piece.faces], weights
    path = os.path.join(os.environ.get("DEEPFALL_OUT", os.path.join(HERE, "Monsters")), piece.name + ".txt")
    write([done], keep, path)
    with open(path, "a", newline="\n") as out:
        for e in [] if living else eyes:
            out.write("eye {:.5f} {:.5f} {:.5f}\n".format(*e))
        out.write(f"height {points[:, 1].max():.5f}\n")
    return points, joints


# ------------------------------------------------------------------ Things that are not men: made in parts, which the game moves

def splayed_hand(c, at, way, up, size=1.0, spread=30, curl=0.35):
    """A bony hand reaching from a wrist along a way: adds it to the clay and gives where each fingertip is, and its way."""
    at, way, up = np.asarray(at, float), np.asarray(way, float), np.asarray(up, float)
    way = way / np.linalg.norm(way)
    up = up - way * (up @ way)
    up /= np.linalg.norm(up)
    side = np.cross(way, up)
    c.add(Ball(at + way * 0.030 * size, np.array((0.030, 0.030, 0.030)) * size), 0.02 * size)
    tips = []
    for i, a in enumerate(np.radians(np.linspace(-spread, spread, 4)).tolist() + [np.radians(68)]):
        out = way * np.cos(a) + side * np.sin(a)
        p = at + out * 0.040 * size
        r = 0.0105 * size
        for k, long in enumerate((0.052, 0.044, 0.034)):
            bend_ = 0.18 - curl * (k + 0.4) * 1.1
            d = out * np.cos(bend_) + up * np.sin(bend_)
            q = p + d * long * size * (0.8 if i in (0, 4) else 1)
            c.add(Limb(p, q, r, r * 0.86), 0.006 * size)
            c.add(Ball(q, (r * 1.02,) * 3), 0.003 * size)
            p, r = q, r * 0.86
        tips.append((p, d))
    return tips


def nails(piece, tips, long=0.035, r=0.0075, surface="Nail"):
    for p, d in tips:
        piece.add(*cone(p - d * 0.006, p + d * long + (0, -long * 0.25, 0), r, 4), surface)


def crawler_parts():
    """A corpse swollen until its back has split, dragging itself on arms that have grown too long."""
    body = Piece("CrawlerBody")
    c = Clay((-0.56, 0.12, -0.70), (0.56, 1.06, 0.56), 0.0085)
    c.add(Ball((0, 0.60, -0.14), (0.40, 0.335, 0.43)), 0.03)
    c.add(Ball((0.13, 0.70, -0.26), (0.25, 0.24, 0.26)), 0.06)
    c.add(Ball((-0.16, 0.66, -0.05), (0.24, 0.25, 0.26)), 0.06)
    c.add(Ball((0, 0.42, -0.24), (0.33, 0.20, 0.34)), 0.08)
    c.add(Ball((0, 0.53, 0.24), (0.27, 0.185, 0.21)), 0.08)
    c.add(Limb((0, 0.56, 0.32), (0, 0.55, 0.47), 0.085, 0.062), 0.05)
    for s in (-1, 1):
        c.add(Ball((s * 0.235, 0.50, 0.28), (0.10, 0.095, 0.10)), 0.05)
        c.add(Ball((s * 0.31, 0.46, -0.28), (0.10, 0.10, 0.11)), 0.05)
        c.add(Limb((s * 0.04, 0.655, 0.33), (s * 0.21, 0.60, 0.29), 0.022, 0.020), 0.02)
    # The skin is stretched over its old ribs, and split along the spine.
    smooth = c.copy()
    for i in range(6):
        z = 0.24 - i * 0.075
        t = np.radians(np.linspace(20, 118, 10))
        starts = np.stack([t * 0, t * 0 + 0.55, z - np.linspace(0, 0.05, 10)], -1)
        ways = np.stack([np.sin(t), np.cos(t), t * 0], -1)
        rib = starts + ways * (reach(smooth, starts, ways, 0.6) - 0.004)[:, None]
        for a, b in zip(rib, rib[1:]):
            for s in (-1, 1):
                c.add(Limb(a * (s, 1, 1), b * (s, 1, 1), 0.015, 0.015), 0.012)
    split = [((0.03, 0.94, -0.10), (0.050, 0.075, 0.17)), ((-0.01, 0.90, -0.36), (0.045, 0.085, 0.13)), ((0.36, 0.52, -0.06), (0.08, 0.09, 0.08)), ((-0.30, 0.42, 0.10), (0.09, 0.07, 0.09))]
    for at, r in split:
        c.cut(Ball(at, r), 0.014)
    points, faces = facets(*skin(c), 3000)
    body.add(points, faces, flesh(points, faces, "DeadSkin", split, 0.30, 91))
    for i, z in enumerate(np.linspace(0.36, -0.50, 15)):
        start = np.array(((0, 0.62, z),))
        y = 0.62 + reach(smooth, start, np.array(((0, 1.0, 0),)), 0.6)[0]
        body.add(*cone((0, y - 0.050, z), (0.004, y + 0.020 + 0.016 * (i % 2), z - 0.030), 0.024, 5), "Bone")
    for i in range(4):
        z = 0.02 - i * 0.080
        for s in (-1, 1):
            body.add(*G.tube([(s * (0.012 + 0.075 * k), 0.912 + 0.018 * k - 0.075 * k * k, z - 0.012 * k) for k in np.linspace(0, 1.25, 5)], 0.0095, 5), "Bone")
    # What is left of its shirt, and the rope it was hauled in with.
    rng = np.random.default_rng(12)
    for turn, low in ((62, 0.26), (84, 0.20), (106, 0.24), (-70, 0.22), (-92, 0.19), (-114, 0.27), (180, 0.22)):
        t = np.radians(turn)
        way = np.array((np.sin(t), 0, np.cos(t)))
        side = np.array((np.cos(t), 0, -np.sin(t)))
        rows = []
        for k, y in enumerate(np.linspace(0.60, low, 5)):
            half = 0.085 * (1 - 0.10 * k)
            row = []
            for u in (-1, 0, 1):
                start = np.array((0, max(y, 0.42), -0.10)) + side * u * half * 0.6
                row.append(start + way * (reach(smooth, start[None], way[None], 0.7)[0] + 0.012 + 0.012 * rng.random()) + side * u * half * 0.4 + (0, min(0, y - 0.42), 0))
            rows.append(row)
        rows = np.array(rows)
        rows[-1, :, 1] += rng.uniform(0, 0.09, 3)
        body.add(*G.plate(rows, np.broadcast_to(way, rows.shape), 0.0, 0.006), "Cloth")
    t = np.radians(np.linspace(0, 360, 31))[:-1]
    for z, over in ((0.10, 0.008), (-0.44, 0.006)):
        starts = np.stack([t * 0, t * 0 + 0.55, t * 0 + z], -1)
        ways = np.stack([np.sin(t), np.cos(t), t * 0], -1)
        body.add(*G.tube(starts + ways * (reach(smooth, starts, ways, 0.7) + over)[:, None] + np.stack([t * 0, t * 0, 0.02 * np.sin(t * 2)], -1), 0.013, 6, True), "Cord")

    # Its head hangs, jaw loose. The same dead face, at the size of its body.
    head = Piece("CrawlerHead")
    dead_head(head, gape=1.8, wide=1.12, fat=0.004, rot=0.42, seed=95, teeth=1.6)
    p = np.array(head.points) - (0, 1.664, -0.010)
    keep = p[:, 1] > -0.150
    head.faces = [(f, s) for f, s in head.faces if all(keep[v] for v in f)]
    head.points = (p * 1.22).tolist()

    upper = Piece("CrawlerUpper")
    c = Clay((-0.13, -0.13, -0.10), (0.13, 0.13, 0.46), 0.005)
    c.add(Limb((0, 0, 0), (0, 0, 0.14), 0.074, 0.062), 0.02)
    c.add(Limb((0, 0, 0.14), (0, 0, 0.35), 0.056, 0.034), 0.03)
    c.add(Ball((0, 0, 0.36), (0.046, 0.046, 0.046)), 0.02)
    points, faces = facets(*skin(c), 330)
    upper.add(points, faces, flesh(points, faces, "DeadSkin", (), 0.30, 97))

    lower = Piece("CrawlerLower")
    c = Clay((-0.17, -0.10, -0.07), (0.17, 0.24, 0.60), 0.005)
    c.add(Limb((0, 0, 0), (0, 0, 0.17), 0.042, 0.044), 0.02)
    c.add(Limb((0, 0, 0.17), (0, 0, 0.455), 0.038, 0.022), 0.02)
    tips = splayed_hand(c, (0, 0.004, 0.452), (0, 0.93, 0.36), (0, -0.36, 0.93) * np.array((1, 1, -1)), 1.02, 40, 0.30)
    points, faces = facets(*skin(c), 640)
    lower.add(points, faces, flesh(points, faces, "DeadSkin", (), 0.36, 99))
    lower.add(*cone((0, -0.020, 0.020), (0, -0.075, -0.045), 0.020, 5), "Bone")
    for q, d in tips:
        lower.add(*cone(q - d * 0.006, q + d * 0.045 + (0, 0, 0.012), 0.0085, 4), "Nail")
    return [body, head, upper, lower]


def mimic_parts():
    """What lives in the chest: gums and teeth round its rim, a long tongue, and arms folded up inside."""
    rng = np.random.default_rng(5)
    mouth, lid, arms, tell = Piece("MimicMouth"), Piece("MimicLid"), Piece("MimicArms"), Piece("MimicTell")
    rim, front, back, half = 0.42, 0.335, -0.30, 0.50

    def gum(piece, y, zs, seed):
        c = Clay((-0.58, y - 0.08, min(zs) - 0.08), (0.58, y + 0.08, max(zs) + 0.08), 0.0075)
        a, b = zs
        for p, q in (((-half, y, b), (half, y, b)), ((-half, y, a), (-half, y, b)), ((half, y, a), (half, y, b))):
            c.add(Limb(p, q, 0.030, 0.030), 0.02)
        for i in range(22):
            x = rng.uniform(-half, half)
            c.add(Ball((x, y + rng.uniform(-0.004, 0.012), b), (0.034, 0.024, 0.028)), 0.015)
        points, faces = facets(*skin(c), 620)
        piece.add(points, faces, "Rot")

    def tooth(piece, at, way, long, r):
        at, way = np.asarray(at, float), np.asarray(way, float)
        mid = at + way * long * 0.55 + (0, 0, 0.012)
        piece.add(*G.outward(*G.rod([at - way * 0.02, mid], r, 6)), "Bone")
        piece.add(*cone(mid - way * 0.004, at + way * long + (0, 0, -0.012), r * 0.98, 6), "Bone")

    gum(mouth, rim - 0.018, (back + 0.06, front - 0.030), 3)
    gum(lid, 0.030, (0.09, 0.665), 4)
    for i in range(12):
        x = -0.462 + i * 0.084 + rng.uniform(-0.008, 0.008)
        long = (0.165, 0.095, 0.125)[i % 3] * rng.uniform(0.9, 1.1)
        tooth(mouth, (x, rim - 0.010, front - 0.022), (rng.uniform(-0.08, 0.08), 1, 0.06), long, 0.0215)
        x += 0.042
        if i < 11:
            tooth(lid, (x, 0.020, 0.672), (rng.uniform(-0.08, 0.08), -1, 0.04), 0.255 - long, 0.0215)
    for s in (-1, 1):
        for i in range(5):
            tooth(mouth, (s * (half - 0.004), rim - 0.010, 0.22 - i * 0.095), (-s * 0.15, 1, 0), rng.uniform(0.06, 0.10), 0.017)
            tooth(lid, (s * (half - 0.004), 0.020, 0.58 - i * 0.095), (-s * 0.15, -1, 0), rng.uniform(0.05, 0.09), 0.017)
    # The gullet: folds of wet flesh going down into the dark.
    c = Clay((-0.55, 0.14, -0.38), (0.55, 0.50, 0.38), 0.010)
    c.add(Ball((0, 0.27, 0.0), (0.50, 0.110, 0.31)), 0.02)
    for i in range(9):
        z = -0.24 + i * 0.058
        c.add(Limb((-0.40, 0.335 + 0.02 * np.sin(i * 1.9), z), (0.40, 0.335 + 0.02 * np.cos(i * 1.3), z), 0.026, 0.026), 0.02)
    c.cut(Ball((0.02, 0.40, -0.09), (0.17, 0.16, 0.13)), 0.02)
    points, faces = facets(*skin(c), 700)
    points = np.asarray(points)
    middle = np.array([points[list(f)].mean(0) for f in faces])
    mouth.add(points, faces, ["Soot" if (((m - (0.02, 0.38, -0.09)) / (0.165, 0.155, 0.125)) ** 2).sum() < 1.05 else "Rot" for m in middle])
    # The tongue, over the lip and down.
    path = np.array([(0.02, 0.33, -0.08), (0.03, 0.44, 0.08), (0.06, 0.505, 0.24), (0.09, 0.475, 0.385), (0.11, 0.34, 0.455), (0.135, 0.22, 0.450), (0.15, 0.13, 0.480), (0.155, 0.09, 0.545)])
    c = Clay((-0.10, 0.02, -0.16), (0.30, 0.60, 0.62), 0.007)
    at = np.linspace(0, len(path) - 1, 90)
    fine = np.stack([np.interp(at, range(len(path)), path[:, i]) for i in range(3)], -1)
    for i, p in enumerate(fine):
        k = i / 89
        for s in (-1, 1):
            c.add(Ball(p + (s * 0.034 * (1 - k * 0.75), 0, 0), (0.050 * (1 - k * 0.72), 0.026 * (1 - k * 0.45), 0.032 * (1 - k * 0.4))), 0.012)
    points, faces = facets(*skin(c), 640)
    mouth.add(points, faces, "RedWool")
    # Sockets for its eyes, set back among the flesh.
    for x, r, y in ((-0.2, 0.062, rim + 0.050), (0.22, 0.052, rim + 0.058)):
        c = Clay((x - 0.12, y - 0.14, -0.26), (x + 0.12, y + 0.12, 0.0), 0.005)
        c.add(Limb((x, y - 0.12, -0.15), (x, y, -0.145), 0.040, r), 0.02)
        c.cut(Ball((x, y + 0.004, -0.085), (r * 0.80, r * 0.62, 0.062)), 0.004)
        points, faces = facets(*skin(c), 260)
        points = np.asarray(points)
        middle = np.array([points[list(f)].mean(0) for f in faces])
        mouth.add(points, faces, ["Soot" if (((m - (x, y + 0.004, -0.088)) / (r * 0.84, r * 0.66, 0.064)) ** 2).sum() < 1.05 else "DeadSkin" for m in middle])
    # Long arms out over the corners, feeling for whoever opened it.
    for s in (-1, 1):
        c = Clay((-0.95, 0.10, -0.25), (0.95, 0.95, 0.98), 0.0065)
        shoulder, elbow, wrist = np.array((s * 0.30, 0.34, -0.04)), np.array((s * 0.60, 0.70 + 0.05 * s, 0.16)), np.array((s * 0.50, 0.46 + 0.06 * s, 0.56))
        c.add(Limb(shoulder, elbow, 0.042, 0.030), 0.02)
        c.add(Ball(elbow, (0.036, 0.036, 0.036)), 0.02)
        c.add(Limb(elbow, wrist, 0.032, 0.021), 0.02)
        tips = splayed_hand(c, wrist, (-s * 0.25, -0.30, 0.90), (0, 1, 0.3), 1.25, 34, 0.42)
        points, faces = facets(*skin(c), 820)
        arms.add(points, faces, flesh(points, faces, "DeadSkin", (), 0.34, 103))
        nails(arms, tips, 0.045, 0.0095)
    tooth(tell, (0, 0, 0), (0, -1, 0.10), 0.110, 0.0205)
    return [mouth, lid, arms, tell]


def wraith_parts():
    """A mourner long drowned: a skull in a hood, a robe with nothing in it, and hands that are all finger."""
    rng = np.random.default_rng(9)
    robe_, hood_, face, sleeve, hand = Piece("WraithRobe"), Piece("WraithHood"), Piece("WraithFace"), Piece("WraithSleeve"), Piece("WraithHand")

    def shroud(piece, rows, cols, folds, deep, torn, seed, a=-180, b=180, thick=0.004, surface="Linen"):
        rows = np.array(rows, float)
        whole = b - a >= 359
        t = np.radians(np.linspace(a, b, cols + 1))
        t = t[:-1] if whole else t
        k = np.linspace(0, 1, len(rows))
        grid = []
        for j, (y, w, f, back) in enumerate(rows):
            wave = 1 + deep * k[j] * (np.sin(t * folds + seed) + 0.5 * np.sin(t * folds * 1.7 + seed * 3))
            grid.append(np.stack([np.sin(t) * w * wave, np.full(len(t), y), np.cos(t) * np.where(np.cos(t) > 0, f, back) * wave], -1))
        grid = np.array(grid)
        # It ends in long rags.
        rag_ = np.abs(np.sin(t * folds * 0.5 + seed)) ** 0.6 * torn + rng.uniform(0, torn * 0.35, len(t))
        grid[-1, :, 1] += rag_
        grid[-2, :, 1] += rag_ * 0.35
        out = np.broadcast_to(np.stack([np.sin(t), t * 0, np.cos(t)], -1), grid.shape)
        piece.add(*G.plate(grid, out, 0.0, thick, whole), surface)

    shroud(robe_, ((1.50, 0.095, 0.085, 0.095), (1.44, 0.200, 0.115, 0.135), (1.36, 0.255, 0.140, 0.165), (1.18, 0.225, 0.140, 0.160), (0.98, 0.185, 0.125, 0.145), (0.78, 0.225, 0.165, 0.190), (0.52, 0.285, 0.225, 0.270), (0.26, 0.345, 0.285, 0.360), (-0.06, 0.385, 0.330, 0.460)), 48, 9, 0.09, 0.42, 1)
    shroud(robe_, ((1.49, 0.110, 0.100, 0.110), (1.42, 0.225, 0.135, 0.160), (1.32, 0.290, 0.170, 0.200), (1.18, 0.310, 0.190, 0.235), (1.00, 0.320, 0.205, 0.260)), 40, 7, 0.07, 0.20, 5)
    shroud(robe_, ((0.985, 0.195, 0.140, 0.160), (0.80, 0.245, 0.190, 0.215), (0.55, 0.300, 0.245, 0.290), (0.30, 0.350, 0.300, 0.370)), 22, 8, 0.10, 0.26, 8, 40, 320)
    t = np.arange(20) * 2 * np.pi / 20
    robe_.add(*G.tube(np.stack([np.sin(t) * 0.200, 0.985 + 0.008 * np.sin(t * 3), np.cos(t) * np.where(np.cos(t) > 0, 0.140, 0.160)], -1), 0.011, 5, True), "Linen")
    for x, low in ((0.03, 0.55), (-0.01, 0.66)):
        robe_.add(*G.tube([(x, 0.98, 0.150), (x * 1.5, 0.80, 0.205), (x * 2, low, 0.255)], 0.009, 5), "Linen")

    # The hood stands open round its face, and trails behind.
    a = np.radians(np.linspace(-152, 152, 25))
    rows = []
    for z, w, up_, down, lift in ((0.170, 0.128, 0.170, 0.150, 0.000), (0.130, 0.146, 0.192, 0.165, 0.000), (0.040, 0.150, 0.200, 0.175, 0.004), (-0.060, 0.136, 0.180, 0.170, 0.010), (-0.140, 0.096, 0.130, 0.140, 0.020), (-0.210, 0.045, 0.060, 0.080, 0.010), (-0.255, 0.010, 0.014, 0.020, -0.020)):
        jag = 0.010 * np.sin(a * 9) if z > 0.15 else 0
        rows.append(np.stack([np.sin(a) * (w + jag), np.where(np.cos(a) > 0, np.cos(a) * up_, np.cos(a) * down) + lift, np.full(len(a), z) + (0.030 * np.cos(a) if z > 0.1 else 0)], -1))
    rows = np.array(rows)
    out = rows - rows.mean(1, keepdims=True)
    out /= np.linalg.norm(out, axis=-1, keepdims=True)
    hood_.add(*G.plate(rows, out, 0.0, 0.006), "Linen")
    edge = rows[0] + out[0] * 0.002
    hood_.add(*G.tube(edge, 0.009, 5), "Linen")

    dead_head(face, "Bone", gape=2.4, wide=0.94, rot=0.06, seed=111, teeth=1.5, bare=True)
    p = np.array(face.points) - (0, 1.670, -0.020)
    face.faces = [(f, s) for f, s in face.faces if all(p[v][1] > -0.175 for v in f)]
    face.points = (p * (1.02, 1.12, 1.0)).tolist()

    # Its sleeve hangs from the arm along z, down being -y as it reaches out.
    t = np.radians(np.linspace(0, 360, 19))[:-1]
    rows = []
    for z, r, hang in ((0.0, 0.070, 0.0), (0.10, 0.082, 0.01), (0.24, 0.090, 0.05), (0.36, 0.108, 0.13), (0.46, 0.125, 0.23), (0.52, 0.130, 0.33)):
        low = np.clip(-np.cos(t), 0, 1)
        wave = 1 + 0.10 * (z / 0.5) * np.sin(t * 5 + z * 6)
        rows.append(np.stack([np.sin(t) * r * wave, np.cos(t) * r * 0.9 * wave - low * hang, np.full(len(t), z) - low * 0.10 * (z / 0.5)], -1))
    rows = np.array(rows)
    rows[-1, :, 1] += np.clip(-np.cos(t), 0, 1) * np.abs(np.sin(t * 4)) * 0.16
    out = np.broadcast_to(np.stack([np.sin(t), np.cos(t), t * 0], -1), rows.shape)
    sleeve.add(*G.plate(rows, out, 0.0, 0.004, True), "Linen")

    c = Clay((-0.20, -0.20, 0.12), (0.20, 0.16, 0.90), 0.0045)
    for x in (-0.012, 0.012):
        c.add(Limb((x * 1.2, 0, 0.16), (x, 0, 0.50), 0.0135, 0.0115), 0.004)
    c.add(Ball((0, 0, 0.505), (0.024, 0.017, 0.020)), 0.008)
    tips = splayed_hand(c, (0, 0, 0.50), (0, -0.08, 1), (0, 1, 0), 1.35, 24, 0.40)
    points, faces = facets(*skin(c), 720)
    hand.add(points, faces, "Bone")
    nails(hand, tips, 0.040, 0.0085, "Soot")
    return [robe_, hood_, face, sleeve, hand]


def write_parts(kind, make):
    """Parts have no bones of their own: they are written as they lie, under one name."""
    made = make()
    for piece in made:
        if piece.name not in ("WraithRobe", "WraithHood", "WraithSleeve"):
            seen(piece, piece.points)
        piece.faces = [(f, {"Nail": "Soot"}.get(s, s)) for f, s in piece.faces]
        piece.weights = [{"all": 1.0}] * len(piece.points)
        print("PEOPLE", piece.name, len(piece.faces), "faces")
    write(made, {"all": (None, np.zeros(3))}, os.path.join(os.environ.get("DEEPFALL_OUT", os.path.join(HERE, "Monsters")), kind + "Parts.txt"))
    return made


def set_out(made, where):
    """The parts together as the game sets them, for a picture: where gives (name, place, turn, scale) for each."""
    by = {p.name: p for p in made}
    shown = []
    for i, (name, at, turn, size) in enumerate(where):
        p = Piece(f"{name}{i}")
        p.points = (np.asarray(by[name].points, float) * size @ np.asarray(turn).T + at).tolist()
        p.faces = by[name].faces if np.prod(np.broadcast_to(size, 3)) > 0 else [(tuple(f[::-1]), s) for f, s in by[name].faces]
        shown.append(p)
    return shown


def aimed(frm, to, up=(0, 0, 1.0)):
    z = np.asarray(to, float) - frm
    z /= np.linalg.norm(z)
    x = np.cross(up, z)
    x /= np.linalg.norm(x)
    return np.stack([x, np.cross(z, x), z], 1)


def crawler_view(made):
    where = [("CrawlerBody", (0, 0, 0), np.eye(3), 1), ("CrawlerHead", (0, 0.53, 0.53), turn_x(10), 1)]
    for joint, foot in (((-0.23, 0.5, 0.28), (-0.5, 0.02, 0.48)), ((0.23, 0.5, 0.28), (0.5, 0.02, 0.42)), ((-0.32, 0.46, -0.28), (-0.6, 0.02, -0.42)), ((0.32, 0.46, -0.28), (0.6, 0.02, -0.48))):
        joint, foot = np.array(joint), np.array(foot)
        line = foot - joint
        d = np.linalg.norm(line)
        near = (0.36 ** 2 - 0.5 ** 2 + d * d) / (2 * d)
        up = np.array((np.sign(foot[0]) * 0.6, 1, foot[2] * 0.3))
        up -= line * (up @ line) / d / d
        knee = joint + line / d * near + up / np.linalg.norm(up) * np.sqrt(max(0, 0.36 ** 2 - near * near))
        where += [("CrawlerUpper", joint, aimed(joint, knee), 1), ("CrawlerLower", knee, aimed(knee, foot), 1)]
    return set_out(made, where), 0.5, 1.75


def mimic_view(made):
    return set_out(made, [("MimicMouth", (0, 0, 0), np.eye(3), 1), ("MimicLid", (0, 0.42, -0.325), turn_x(-55), 1), ("MimicArms", (0, 0, 0), np.eye(3), 1)]), 0.55, 1.6


def wraith_view(made):
    where = [("WraithRobe", (0, 0.12, 0), np.eye(3), 1), ("WraithHood", (0, 1.74, 0.06), np.eye(3), 1), ("WraithFace", (0, 1.72, 0.10), np.eye(3), 1)]
    for s, a in ((-1, 25), (1, 8)):
        where += [("WraithSleeve", (s * 0.24, 1.48, 0.04), turn_x(a), 1), ("WraithHand", (s * 0.24, 1.48, 0.04), turn_x(a), (s, 1, 1))]
    return set_out(made, where), 1.0, 2.25


PARTS = {"Crawler": (crawler_parts, crawler_view), "Mimic": (mimic_parts, mimic_view), "Wraith": (wraith_parts, wraith_view)}


def standing(piece, points, joints):
    """The same, with its arms let down, for a picture."""
    made, change = {}, {}
    for name, (parent, _) in P.JOINTS.items():
        s = -1 if name.endswith("_l") else 1
        a = 0
        if name.startswith("upperarm"):
            a = -66
        elif name.startswith("forearm"):
            a = -74
        elif name.startswith("hand") or "_0" in name and not name.startswith("spine"):
            a = -84 - (14 * int(name[-3]) if "_0" in name and not name.startswith("thumb") else 0)
        change[name] = turn_x(-22 if name.startswith(("forearm", "hand")) or "_0" in name and not name.startswith("spine") else 0) @ turn_z(s * a)
        made[name] = joints[name].copy() if parent is None else made[parent] + change[parent] @ (joints[name] - joints[parent])
    shown = Piece(piece.name)
    shown.points, shown.faces = bend(points, piece.weights, joints, made, change).tolist(), piece.faces
    return shown


if __name__ == "__main__" or sys.argv[0].endswith("monsters.py") or any(a.endswith("monsters.py") for a in sys.argv):
    began = time.time()
    asked = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    names = asked[1:] or list(EVERYONE) + list(PARTS)
    for name in names:
        if name in PARTS:
            made = write_parts(name, PARTS[name][0])
            if asked and asked[0] != "-":
                shown, middle, wide = PARTS[name][1](made)
                picture(shown, [((0, middle, 0.05), a, 9, wide) for a in (22, 88, 205)] + [((0, middle * 1.35, 0.25), 38, 12, wide * 0.5)], os.path.join(asked[0], name + ".png"), 560, 4)
            continue
        piece, eyes, build = EVERYONE[name]()
        points, joints = write_monster(piece, eyes, build)
        print("PEOPLE", name, len(piece.faces), "faces", round(time.time() - began, 1))
        if asked and asked[0] != "-":
            stance = getattr(build, "stance", None)
            if stance is not None:
                shown = Piece(name)
                shown.points, shown.faces = stance.tolist(), piece.faces
                picture([shown], [((0, 0.45, 0.28), a, 5, 1.55) for a in (38, 88, 215)] + [((0, 0.80, 0.84), 52, 2, 0.55)], os.path.join(asked[0], name + ".png"), 560, 4)
                continue
            shown = standing(piece, points, joints)
            tall = points[:, 1].max()
            head = joints["head"]
            picture([shown], [((0, tall * 0.5, 0), a, 5, tall * 1.12) for a in (18, 90, 200)] + [((0, head[1] + 0.05, head[2]), 24, 2, 0.62)], os.path.join(asked[0], name + ".png"), 560, 4)
    print("PEOPLE done", round(time.time() - began, 1))
