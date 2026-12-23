"""What DEEPFALL's people wear (0.12.3): ragged clothes, hair, and armour made to fit the body in people.py."""
import sys

import numpy as np

from sculpt import *  # noqa: F403

P = sys.modules["__main__"]
J, SPINE, WRIST, FINGERS, THUMB = P.J, P.SPINE, P.WRIST, P.FINGERS, P.THUMB
Below, keep_only, weigh = P.Below, P.keep_only, P.weigh
SIDES = ((-1, "_l"), (1, "_r"))


def spines(p):
    return weigh(p, lambda n: n.startswith("spine"), 1.6)


def grid_noise(clay, size, seed, stretch=(1, 1, 1)):
    _, p = clay.points()
    return noise(np.stack([a * s for a, s in zip(p, stretch)], -1), size, seed).astype(np.float32), p


def hollow(clay, thick):
    clay.d = np.maximum(clay.d, -(clay.d + thick))
    return clay


_GUIDES = {}


def guide(name):
    """The body alone, a part at a time, for armour to follow."""
    if name not in _GUIDES:
        if name in ("torso", "coat"):
            c = Clay((-0.3, 0.72, -0.26), (0.3, 1.64, 0.2), 0.005)
            P.torso(c, 0, False)
            for s in (-1, 1):
                c.add(Limb((s * 0.098, 0.835, SPINE), (s * 0.1, 0.72, SPINE), 0.098, 0.090), 0.045)
            if name == "coat":
                cloth_top(c, 0.012, 0.3, 0.02)
        elif name == "arm":
            c = Clay((0.2, 1.28, -0.16), (0.86, 1.5, 0.08), 0.004)
            P.arm(c, 1)
        elif name == "leg":
            c = Clay((-0.02, 0.0, -0.2), (0.23, 0.95, 0.16), 0.004)
            P.leg(c, 1)
        elif name == "boot":
            c = boot_clay(0.30, 0.010)
        _GUIDES[name] = c
    return _GUIDES[name]


def around(name, axis, places, angles, middle):
    """Points on a guide's surface round an axis (1 up the body, 0 along an arm), and the ways out from it."""
    angles = np.asarray(angles, float)
    starts = np.array([middle(v) for v in places])[:, None, :]
    if axis == 1:
        ways = np.stack([np.sin(angles), np.zeros_like(angles), np.cos(angles)], -1)
    else:
        ways = np.stack([np.zeros_like(angles), np.cos(angles), np.sin(angles)], -1)
    ways = np.broadcast_to(ways, (len(places), len(angles), 3))
    return starts + ways * reach(guide(name), starts, ways)[..., None], ways


def mirrored(piece, points, faces, surface, bone=None, weights=None):
    """Adds a part for the right side, and its reflection on the left."""
    points = np.asarray(points, float)
    for s, end in SIDES:
        at = points * (s, 1, 1)
        turned = faces if s > 0 else [f[::-1] for f in faces]
        if weights is not None:
            piece.add(at, turned, surface, weigh=lambda p, e=end: weights(p, e))
        else:
            piece.add(at, turned, surface, bone + end)


def plate(points, ways, over, thick=0.004, wrap=False, holes=None):
    over = np.asarray(over)
    over = over[..., None] if over.ndim else over
    outer = points + ways * over
    made = sheet(outer, outer - ways * thick, wrap, holes)
    rows, cols = outer.shape[:2]
    first = made[1][0]
    a, b, c = (made[0][i] for i in first[:3])
    way = ways[first[0] // cols, first[0] % cols]
    return made if np.dot(np.cross(b - a, c - a), way) > 0 else (made[0], [f[::-1] for f in made[1]])


def tube(path, r, sides=5, closed=False, flat=1.0, up=(0, 1, 0)):
    return outward(*rod(path, r, sides, closed, flat, up))


# ------------------------------------------------------------------ Rags

def cloth_top(c, over, sleeve, loose=0.0):
    P.torso(c, over, False)
    rows = [(y, w + over + loose * max(0, 1.1 - y) * 0.5, f + over + loose * max(0, 1.1 - y) * 0.4, b + over + loose * max(0, 1.1 - y) * 0.4) for y, w, f, b in P.TORSO[:6]]
    rows = [(0.74, rows[0][1] + 0.07, rows[0][2] + 0.035, rows[0][3] + 0.04)] + [(y, max(w, 0.14), max(f, 0.09), max(b, 0.09)) for y, w, f, b in rows]
    c.add(Trunk(rows, SPINE), 0.03)
    for s in (-1, 1):
        c.add(Limb((s * 0.022, 1.545, SPINE - 0.026), (s * 0.15, 1.432, SPINE - 0.020), 0.030 + over, 0.028 + over), 0.03)
        c.add(Ball((s * 0.257, 1.397, SPINE - 0.005), (0.078 + over, 0.052 + over, 0.054 + over)), 0.03)
        c.add(Limb((s * 0.2, 1.385, SPINE - 0.005), (s * (sleeve + 0.05), 1.380, SPINE - 0.008), 0.054 + over, 0.050 + over * 1.5), 0.04)
        if sleeve > 0.35:
            c.add(Limb((s * 0.30, 1.385, SPINE - 0.005), (s * 0.44, 1.385, SPINE - 0.006), 0.056 + over, 0.052 + over), 0.03)


TORN = np.random.default_rng(1)


def ragged(size, seed, deep, stretch=(1, 0.25, 1)):
    return lambda p: noise(p * stretch, size, seed) * deep


def clothes():
    c = Clay((-0.54, 0.68, -0.26), (0.54, 1.56, 0.20), 0.005)
    cloth_top(c, 0.014, 0.44, 0.05)
    folds, p = grid_noise(c, 0.060, 3, (1.0, 0.30, 1.0))
    sag, _ = grid_noise(c, 0.050, 5, (0.6, 1.0, 1.0))
    # Folds stand out from the body, never into it.
    c.d -= (np.maximum(folds, 0) * 0.016 * np.clip((1.34 - p[1]) / 0.25, 0.15, 1) + np.maximum(sag, 0) * 0.009).astype(np.float32)
    points, faces = facets(*skin(c), 1700)
    hem, cuff, tear = ragged(0.030, 8, 0.030), ragged(0.024, 9, 0.022, (0.25, 1, 1)), ragged(0.02, 10, 0.006, (1, 1, 1))

    def edge(q):
        x, y, z = q.T
        low = 0.815 + hem(q) - y
        out = np.abs(x) - 0.425 - cuff(q)
        neck = 0.094 + tear(q) - np.sqrt((x / 1.05) ** 2 + (z - SPINE - 0.004) ** 2 + (np.maximum(0, 1.475 - y) * 1.6) ** 2)
        slit = np.where(z > 0, 0.020 * np.clip((y - 1.30) / 0.12, -1, 1) + tear(q) * 0.6 - np.abs(x + 0.004), -1)
        holes = [1 - np.sqrt((((q - at) / r) ** 2).sum(1)) for at, r in (((0.12, 1.12, 0.08), (0.032, 0.013, 0.09)), ((-0.13, 0.97, -0.13), (0.016, 0.05, 0.08)), ((-0.32, 1.44, -0.03), (0.03, 0.07, 0.013)))]
        return np.max([low, out, neck, slit] + [h * 0.02 for h in holes], 0)

    points, faces = cloth(points, faces, edge)
    # The sleeves are a part of their own, to show under a breastplate.
    shirt, sleeves = Piece("Shirt"), Piece("Sleeves")
    out = [np.abs(points[list(f), 0]).mean() > 0.225 for f in faces]
    for piece, side in ((shirt, False), (sleeves, True)):
        chosen = [f for f, o in zip(faces, out) if o == side]
        used = sorted({i for f in chosen for i in f})
        place = {k: n for n, k in enumerate(used)}
        piece.add(points[used], [tuple(place[i] for i in f) for f in chosen], "Linen", weigh=lambda p: weigh(p, lambda n: n.startswith(("spine", "shoulder", "upperarm", "forearm")), 1.4))

    c = Clay((-0.28, 0.42, -0.24), (0.28, 1.06, 0.18), 0.005)
    P.torso(c, 0.009, False)
    for s in (-1, 1):
        hip, knee = J("upperleg_r") * (s, 1, 1), J("shin_r") * (s, 1, 1)
        P.leg(c, s, 0.010)
        c.add(Limb(hip, knee, 0.106, 0.084), 0.035)
    folds, p = grid_noise(c, 0.045, 13, (1.0, 0.4, 1.0))
    c.d -= np.maximum(folds, 0) * 0.011
    hem, tear = ragged(0.022, 15, 0.028), ragged(0.02, 16, 0.006, (1, 1, 1))

    def edge(q):
        hole = 1 - np.sqrt((((q - (0.135, 0.62, 0.06)) / (0.022, 0.04, 0.07)) ** 2).sum(1))
        return np.max([0.515 + hem(q) - q[:, 1], q[:, 1] - 1.0, hole * 0.02 + tear(q) * 0.3], 0)

    breeches = Piece("Breeches").add(*cloth(*facets(*skin(c), 1000), edge), "Cloth", weigh=lambda p: weigh(p, lambda n: n.startswith(("spine_01", "spine_02", "upperleg", "shin")), 1.4))
    return [shirt, sleeves, breeches, wraps(), sash("Belt 0", "coat", 0.024), sash("Belt 1", "coat", 0.036)]


def sash(name, over, out):
    """A strip of cloth round the waist, in the player's own colour, knotted at the hip."""
    piece = Piece(name)
    t = np.radians(np.arange(24) * 15.0)
    ys = np.array([1.005, 1.025, 1.050, 1.070])
    p, w = around(over, 1, ys, t, lambda y: (0, y, SPINE))
    p = p + (0, 1, 0) * (np.sin(t + 0.6) * 0.012)[None, :, None]
    bulge = np.array([0.0, 0.006, 0.006, 0.0])[:, None] + noise(np.stack([t * 0.2, t * 0, t * 0], -1), 0.12, 4)[None] * 0.002 + out
    piece.add(*plate(p, w, bulge, 0.004, True), "Linen", weigh=lambda q: weigh(q, lambda n: n.startswith("spine"), 1.6))
    k = 21
    knot = p[1][k] + w[1][k] * (out + 0.008)
    piece.add(*P.ball(knot, 0.021, 5, 7), "Linen", "spine_01")
    side = np.cross((0, 1, 0), w[1][k])
    for sway, long in ((-0.018, 0.20), (0.020, 0.15)):
        rows = [[knot + side * (sway * d * 1.6 + e * (0.016 + 0.014 * d)) + (0, -long * d, 0) + w[1][k] * (0.004 + 0.016 * np.sin(d * 3)) for e in (-1, 0, 1)] for d in np.linspace(0, 1, 5)]
        rows = np.array(rows)
        piece.add(*plate(rows, np.broadcast_to(w[1][k], rows.shape), 0.0, 0.003), "Linen", "spine_01")
    return piece


def wraps():
    """Overlapping turns of torn linen from the wrist most of the way to the elbow."""
    piece = Piece("Wraps")
    rng = np.random.default_rng(12)
    turns, sides = 9, 16
    angles = np.arange(sides) * 2 * np.pi / sides
    start, end = 0.782, 0.575
    step = (end - start) / turns
    for t in range(turns):
        lean, tilt, thick = rng.uniform(0, 6.28), rng.uniform(-0.007, 0.007), rng.uniform(0.0046, 0.0060)
        askew = np.cos(angles + lean) * tilt
        rows = []
        for along, over in ((0.0, thick), (0.3, thick + 0.0006), (1.6, 0.0014)):
            x = start + step * (t + along) + askew + (rng.uniform(-0.0012, 0.0012, sides) if along == 0 else 0)
            ways = np.stack([np.zeros(sides), np.cos(angles), np.sin(angles)], -1)
            starts = np.stack([x, np.full(sides, 1.385), np.full(sides, SPINE - 0.004)], -1)
            rows.append((starts + ways * reach(guide("arm"), starts, ways)[:, None], ways, over))
        points = np.array([r[0] for r in rows])
        ways = np.array([r[1] for r in rows])
        over = np.array([np.full(sides, r[2]) for r in rows])
        made = plate(points, ways, over, 0.004, True)
        mirrored(piece, *made, "Linen", weights=lambda p, e: weigh(p, lambda n: n in ("forearm" + e, "hand" + e)))
    return piece


# ------------------------------------------------------------------ Hair

# ------------------------------------------------------------------ The steel set

def plate_set():
    return [iron_helm(), steel_cuirass(), gauntlets(), greaves(), iron_boots()]


def iron_helm():
    piece = Piece("Head 4")
    middle = np.array((0, 1.690, -0.026))
    cols = 24
    a = np.arange(cols) * 2 * np.pi / cols
    # Rows from the crown down: how high the ring is, its half width, its reach forward and back.
    rows = [(1.822, 0.012, 0.030, 0.030), (1.812, 0.046, 0.064, 0.066), (1.785, 0.076, 0.094, 0.100), (1.745, 0.094, 0.113, 0.120), (1.700, 0.099, 0.119, 0.126),
            (1.674, 0.100, 0.121, 0.127), (1.660, 0.100, 0.124, 0.125), (1.636, 0.096, 0.124, 0.114), (1.600, 0.088, 0.116, 0.100), (1.560, 0.084, 0.104, 0.104), (1.545, 0.092, 0.110, 0.118)]
    outer = np.zeros((len(rows), cols, 3))
    for r, (y, w, f, b) in enumerate(rows):
        x, z = np.sin(a) * w, np.cos(a) * np.where(np.cos(a) > 0, f, b)
        # The face comes to a keel.
        z = z + np.where(np.cos(a) > 0.9, 0.010 * (y < 1.75), 0)
        outer[r] = np.stack([x, np.full(cols, y), z + middle[2]], -1)
    ways = outer - np.array([(0, y - 0.004, middle[2]) for y, *_ in rows])[:, None]
    ways /= np.linalg.norm(ways, axis=-1, keepdims=True)
    holes = np.zeros((len(rows) - 1, cols), bool)
    front = [i for i in range(cols) if np.cos(a[i] + np.pi / cols) > 0.55]
    for i in front:
        holes[4, i] = True                                   # the sights
    middle_two = [i for i in range(cols) if np.cos(a[i] + np.pi / cols) > 0.98]
    for i in middle_two:
        holes[4, i] = False                                  # split by the nasal
    shell = plate(outer, ways, 0.0, 0.005, True, holes)
    crown = outer[0].mean(0) + (0, 0.004, 0)
    piece.add(*shell, "Steel", "head")
    cap = np.concatenate([outer[0], [crown]])
    piece.add(*facing_out(cap, [(i, (i + 1) % cols, cols) for i in range(cols)], middle), "Steel", "head")
    # Fittings: a comb over the crown, a riveted band, and an edge round the sights.
    comb = [outer[r][0] + ways[r][0] * 0.004 for r in (3, 2, 1, 0)] + [crown + (0, 0.004, 0)] + [outer[r][cols // 2] + ways[r][cols // 2] * 0.004 for r in range(5)]
    piece.add(*tube(comb, 0.0085, 4, flat=0.8, up=(1, 0, 0)), "Silver", "head")
    band = outer[4] + ways[4] * 0.0022
    piece.add(*tube(band, 0.0052, 4, True), "Silver", "head")
    for i in range(cols):
        if i % 2 == 0 and np.cos(a[i]) < 0.6:
            piece.add(*stud(outer[4][i] + ways[4][i] * 0.007, ways[4][i], 0.0042), "Brass", "head")
    low = [outer[5][(i) % cols] + ways[5][i % cols] * 0.0018 for i in range(-front.count(0) and -5, 6)]
    piece.add(*tube(low, 0.0036, 4), "Silver", "head")
    piece.add(*tube([(0, y, outer[r][0][2] + 0.002) for r, y in ((4, 1.704), (5, 1.674), (6, 1.660), (7, 1.638))], 0.0062, 4, up=(1, 0, 0)), "Silver", "head")
    piece.add(*tube(outer[-1], 0.0046, 4, True), "Silver", "head")
    # Breaths, punched in the cheeks.
    for s in (-1, 1):
        for i in range(3):
            for k in range(2):
                y = 1.643 - i * 0.014
                t = s * (0.62 + k * 0.17)
                at = np.array((np.sin(t) * 0.0985, y, np.cos(t) * 0.1235 + middle[2]))
                piece.add(*stud(at * (1, 1, 1), (np.sin(t), 0, np.cos(t)), 0.0036, 5), "Soot", "head")
    # Leather at the neck, so no gap shows.
    neck = [[(np.sin(t) * w, y, np.cos(t) * w * 1.05 - 0.045) for t in a] for y, w in ((1.575, 0.075), (1.525, 0.083), (1.485, 0.092))]
    neck = np.array(neck)
    out = neck - neck.mean(1, keepdims=True)
    out /= np.linalg.norm(out, axis=-1, keepdims=True)
    piece.add(*plate(neck, out, 0.0, 0.003, True), "Mail", weigh=lambda p: weigh(p, lambda n: n in ("head", "neck", "spine_04"), 1.5))
    behind_the_sights(piece)
    return piece


def behind_the_sights(piece):
    # The head itself, seen through the sights, is a dark lining but for the eyes.
    lining = Clay((-0.12, 1.55, -0.16), (0.12, 1.81, 0.12), 0.006)
    lining.add(Ball((0, 1.697, -0.030), (0.072, 0.086, 0.094)), 0.02)
    lining.add(Ball((0, 1.630, 0.012), (0.052, 0.058, 0.060)), 0.03)
    piece.add(*facets(*skin(lining), 260), "Soot", "head")
    for s in (-1, 1):
        for at, r, surface in (((s * 0.0305, 1.6828, 0.0560), 0.0128, "Eye"), ((s * 0.0298, 1.6828, 0.0650), 0.0062, "Iris")):
            piece.add(*P.ball(at, r), surface, "head")


def arming_coat(piece, surface, hem=0.80, sleeve=0.565, over=0.012, quilt=1.0):
    """The padded coat worn beneath plate."""
    c = Clay((-0.63, 0.70, -0.25), (0.63, 1.54, 0.19), 0.005)
    cloth_top(c, over, sleeve, 0.02)
    if over > 0.0125:
        # With no plate over it, nothing of the body may show through.
        P.torso(c, 0.008, True)
        for s in (-1, 1):
            P.arm(c, s, 0.008)
    _, p = c.points()
    c.d += (quilt * (np.abs(np.sin(p[0] * np.pi / 0.032)) * -0.0022 * (np.abs(p[0]) < 0.2) + np.abs(np.sin(p[0] * np.pi / 0.026)) * -0.003 * (np.abs(p[0]) >= 0.2))).astype(np.float32)
    c.add(Limb((0, 1.43, SPINE - 0.01), (0, 1.492, SPINE), 0.080, 0.071), 0.02)
    cut = lambda q: np.max([hem - q[:, 1], np.abs(q[:, 0]) - sleeve, q[:, 1] - 1.515], 0)
    piece.add(*cloth(*facets(*skin(c), 1100), cut, 0.006, 0.0), surface, weigh=lambda q: weigh(q, lambda n: n.startswith(("spine", "neck", "shoulder", "upperarm", "forearm")), 1.4))


def steel_cuirass(name="Chest 4", coat="Wool", metal="Steel", trim="Silver", rivet="Brass", cross=False, hoops=True, sleeve=0.565, quilt=1.0):
    piece = Piece(name)
    arming_coat(piece, coat, 0.80, sleeve, 0.012, quilt)
    middle = lambda y: (0, y, SPINE)
    for back in (False, True):
        ys = np.array([1.010, 1.050, 1.120, 1.200, 1.270, 1.330, 1.385])
        half = np.radians([82, 84, 86, 84, 74, 60, 44])
        cols = 13
        t = np.linspace(-1, 1, cols)
        points, ways = np.zeros((len(ys), cols, 3)), np.zeros((len(ys), cols, 3))
        for r, (y, h) in enumerate(zip(ys, half)):
            p, w = around("coat", 1, [y], t * h + (np.pi if back else 0), middle)
            points[r], ways[r] = p[0], w[0]
        keel = np.maximum(0, 1 - np.abs(t) * 4)
        over = 0.0105 + keel * (0.016 if not back else 0.0) * np.array([0.3, 0.5, 0.8, 1, 0.9, 0.6, 0.2])[:, None]
        # A smooth swell instead of every hollow of the body.
        depth = np.einsum("rck,rck->rc", points - (0, 0, SPINE), ways * (1, 0, 1))
        grown = np.pad(depth, 1, "edge")
        least = np.max([grown[a:a + depth.shape[0], b:b + depth.shape[1]] for a in range(3) for b in range(3)], 0) - 0.004
        for _ in range(2):
            depth[1:-1] = depth[1:-1] * 0.5 + (depth[:-2] + depth[2:]) * 0.25
            depth[:, 1:-1] = depth[:, 1:-1] * 0.6 + (depth[:, :-2] + depth[:, 2:]) * 0.2
        depth = np.maximum(depth, least)
        points = np.array([middle(y) for y in ys])[:, None] + ways * depth[..., None]
        piece.add(*plate(points, ways, over, 0.005), metal, weigh=spines)
        outer = points + ways * np.asarray(over)[..., None]
        rim = np.concatenate([outer[0], outer[1:-1, -1], outer[-1][::-1], outer[1:-1, 0][::-1]])
        piece.add(*tube(rim, 0.0056, 4, True), trim, weigh=spines)
        # Raised lines from the keel, and rivets inside the edge.
        if not back and cross:
            piece.add(*tube([outer[k][6] + (0, 0, 0.003) for k in range(1, 7)], 0.0044, 4, flat=4.2, up=(0, 0, 1)), cross, weigh=spines)
            piece.add(*tube([outer[4][k] * 0.5 + outer[3][k] * 0.5 + (0, 0.012, 0.003) for k in range(3, 10)], 0.0044, 4, flat=4.2, up=(0, 0, 1)), cross, weigh=spines)
        elif not back and cross is not None:
            for k in (2, 3, 4):
                for s in (-1, 1):
                    line = [outer[k][6] + (0, 0.004, 0.002), outer[k][6 + s * 1] + (0, 0.018, 0.002), outer[min(k + 1, 6)][6 + s * 3] + ways[k][6 + s * 3] * 0.002]
                    piece.add(*tube(line, 0.0026, 3), trim, weigh=spines)
        for r in range(1, len(ys) - 1):
            for c in (1, cols - 2):
                piece.add(*stud(outer[r][c] + ways[r][c] * 0.001, ways[r][c], 0.0052), rivet, weigh=spines)
    # Straps over the shoulders and at the sides.
    for s in (-1, 1):
        x = s * 0.122
        ways = np.array([(0, np.cos(q), np.sin(q)) for q in np.radians((62, 40, 18, -5, -30, -52, -68))])
        start = np.array((x, 1.36, SPINE))
        over_top = start + ways * (reach(guide("coat"), start, ways) + 0.007)[:, None]
        piece.add(*tube(over_top, 0.0085, 4, flat=2.0, up=(0, 0.3, 1)), "Leather", weigh=spines)
        piece.add(*stud(over_top[1] + ways[1] * 0.009, ways[1], 0.010, 4), rivet, weigh=spines)
        for y in (1.08, 1.17):
            p, w = around("coat", 1, [y], np.radians(np.linspace(72, 108, 5)) * s, middle)
            piece.add(*tube(p[0] + w[0] * 0.019, 0.009, 4, flat=0.4), "Leather", weigh=spines)
    # Hoops over the hips, each under the one above.
    for i, (top, low) in enumerate(((1.022, 0.955), (0.968, 0.900), (0.913, 0.842)) if hoops else ()):
        t = np.radians(np.arange(20) * 18.0)
        p, w = around("coat", 1, [low, top], t, middle)
        p[0] = np.array(middle(low)) + w[0] * np.maximum(np.linalg.norm(p[0] - middle(low), axis=-1), np.linalg.norm(p[1] - middle(top), axis=-1))[:, None]
        over = np.array([[0.020 + i * 0.003] * 20, [0.010 + i * 0.002] * 20])
        # Split at front and back over the legs.
        piece.add(*plate(p, w, over, 0.004, True), metal, weigh=lambda q: weigh(q, lambda n: n.startswith(("spine_01", "spine_02")), 1.6))
        piece.add(*tube(p[0] + w[0] * over[0][:, None], 0.0042, 4, True), trim, weigh=lambda q: weigh(q, lambda n: n.startswith(("spine_01", "spine_02")), 1.6))
    # A belt over the top hoop.
    t = np.radians(np.arange(20) * 18.0)
    p, w = around("coat", 1, [1.030], t, middle)
    piece.add(*tube(p[0] + w[0] * 0.019, 0.0125, 4, True, 0.5), "Leather", weigh=spines)
    piece.add(*stud((0, 1.030, p[0][0][2] + 0.027), (0, 0, 1), 0.017, 4), rivet, weigh=spines)
    # The collar.
    collar = np.array([[(np.sin(t) * w, y, np.cos(t) * w * 1.02 + SPINE + z) for t in np.radians(np.arange(16) * 22.5)] for y, w, z in ((1.418, 0.115, 0.004), (1.450, 0.092, 0.002), (1.498, 0.081, 0.008))])
    out = collar - collar.mean(1, keepdims=True)
    out /= np.linalg.norm(out, axis=-1, keepdims=True)
    piece.add(*plate(collar, out, 0.0, 0.004, True), metal, weigh=lambda q: weigh(q, lambda n: n in ("spine_04", "neck"), 1.5))
    piece.add(*tube(collar[-1], 0.0045, 4, True), trim, weigh=lambda q: weigh(q, lambda n: n in ("spine_04", "neck"), 1.5))
    pauldrons(piece, metal, trim, rivet)
    return piece


def pauldrons(piece, metal="Steel", trim="Silver", rivet="Brass"):
    """Four overlapping lames over each shoulder, from the collar down the arm."""
    lames = ((0.135, 0.218, 0.088, 0.097, "shoulder"), (0.196, 0.272, 0.096, 0.092, "upperarm"), (0.260, 0.320, 0.089, 0.085, "upperarm"), (0.308, 0.365, 0.083, 0.079, "upperarm"))
    t = np.radians(np.linspace(-112, 112, 11))
    for i, (near, far, r0, r1, bone) in enumerate(lames):
        rows = []
        for k, (x, r) in enumerate(((near, r0), ((near + far) / 2, (r0 + r1) / 2 + 0.005), (far, r1 + 0.003))):
            y = 1.390 + (0.008 if x < 0.23 else 0)
            rows.append([(x, y + np.cos(a) * r, SPINE - 0.005 + np.sin(a) * r * 1.06) for a in t])
        rows = np.array(rows)
        out = rows - np.array([(row[:, 0].mean(), 1.385, SPINE - 0.005) for row in rows])[:, None]
        out /= np.linalg.norm(out, axis=-1, keepdims=True)
        # The topmost goes half way with the arm, so that no gap opens when it hangs.
        half = (lambda q, e: [{"shoulder" + e: 0.45, "upperarm" + e: 0.55}] * len(q)) if i == 0 else None
        mirrored(piece, *plate(rows, out, 0.0, 0.004), metal, bone, half)
        mirrored(piece, *tube(rows[-1], 0.0042, 4, up=(1, 0, 0)), trim, bone, half)
        if i:
            for k in (1, 9):
                mirrored(piece, *stud(rows[1][k], out[1][k], 0.0048), rivet, bone)
        if i == 0:
            mirrored(piece, *tube(rows[0], 0.0046, 4, up=(1, 0, 0)), trim, bone, half)


def glove(piece, surface, over=0.0022, cuff=0.70, facet=1100):
    """A glove over the whole hand and wrist."""
    c = Clay((cuff - 0.02, 1.29, -0.14), (1.02, 1.44, 0.10), 0.0024)
    P.arm(c, 1)
    P.hand(c, 1)
    c.d -= over
    keep_only(c, Below(0, cuff, -1))
    points, faces = facets(*skin(c), facet)
    mirrored(piece, points, faces, surface, weights=lambda p, e: weigh(p, lambda n: n.endswith(e) and ("_0" in n or n.startswith(("hand", "forearm")))))


def gauntlets():
    piece = Piece("Hands 1")
    glove(piece, "Leather")
    middle = lambda x: (x, 1.385, SPINE - 0.004)
    t = np.radians(np.arange(14) * 360 / 14)
    # A flared cuff.
    xs = np.array([0.572, 0.600, 0.660, 0.720, 0.768])
    p, w = around("arm", 0, xs, t, middle)
    over = np.array([0.026, 0.018, 0.010, 0.008, 0.0075])[:, None] * np.ones(14)
    mirrored(piece, *plate(p, w, over, 0.0035, True), "Steel", "forearm")
    ends = p + w * over[..., None]
    mirrored(piece, *tube(ends[0], 0.0046, 4, True, up=(1, 0, 0)), "Silver", "forearm")
    mirrored(piece, *tube(ends[3] + w[3] * 0.0012, 0.0036, 4, True, up=(1, 0, 0)), "Silver", "forearm")
    for k in range(0, 14, 2):
        mirrored(piece, *stud(ends[1][k] + w[1][k] * 0.0006, w[1][k], 0.0042), "Brass", "forearm")
    # Lames over the back of the hand.
    a = np.linspace(-1, 1, 7)
    for i, (x0, x1) in enumerate(((0.764, 0.808), (0.800, 0.842), (0.834, 0.886))):
        rows = np.array([[(x + (0.004 * (1 - k * k) if j else 0), 1.385 + h * (1 - 0.50 * k * k) + 0.0062, SPINE + 0.002 + k * wide) for k in a]
                         for j, (x, h, wide) in enumerate(((x0, 0.0245 - i * 0.0012, 0.040 + i * 0.004), (x1, 0.0275 - i * 0.0016, 0.043 + i * 0.004)))])
        out = np.broadcast_to(np.stack([a * 0, 1 - 0.6 * np.abs(a), a * 0.8], -1), rows.shape).copy()
        out /= np.linalg.norm(out, axis=-1, keepdims=True)
        mirrored(piece, *plate(rows, out, 0.0, 0.003), "Steel", "hand")
        mirrored(piece, *tube(rows[-1] + (0, 0.0006, 0), 0.0023, 3, up=(1, 0, 0)), "Silver", "hand")
    # A scale over each bone of each finger, with a knuckle stud.
    for name in list(FINGERS) + ["thumb"]:
        if name == "thumb":
            at, r = [WRIST + q for q in THUMB], (0.0165, 0.0135, 0.0125)
            side = np.array((0.35, 0.75, 0.55))
        else:
            at, r = P.finger(name), [FINGERS[name][4] * k for k in (1.12, 1.04, 0.96)]
            side = np.array((0, 1.0, 0))
        for i in range(3):
            way = at[i + 1] - at[i]
            length = np.linalg.norm(way)
            way /= length
            up = side - way * (side @ way)
            up /= np.linalg.norm(up)
            across = np.cross(way, up)
            angles = np.radians((-78, -40, 0, 40, 78))
            rows = np.array([[at[i] + way * length * d + (up * np.cos(q) + across * np.sin(q)) * (r[i] + 0.0034) * f for q in angles] for d, f in ((-0.10, 1.10), (0.42, 1.03), (0.80 if i < 2 else 1.02, 0.98 if i < 2 else 0.80))])
            out = np.array([[up * np.cos(q) + across * np.sin(q) for q in angles]] * 3)
            mirrored(piece, *plate(rows, out, 0.0, 0.0022), "Steel", f"{name}_0{i + 1}")
        k = at[0] + side / np.linalg.norm(side) * (r[0] * 1.10 + 0.0036)
        if name != "thumb":
            mirrored(piece, *stud(k, side, 0.0048, 5), "Silver", name + "_01")
    return piece


def trousers(piece, surface, low=0.10, over=0.009, seed=21, folded=0.004):
    c = Clay((-0.26, low - 0.05, -0.23), (0.26, 1.06, 0.18), 0.005)
    P.torso(c, over, False)
    for s in (-1, 1):
        P.leg(c, s, over)
    folds, p = grid_noise(c, 0.04, seed, (0.7, 1.0, 0.7))
    c.d += folds * folded
    cut = lambda q: np.maximum(low - q[:, 1], q[:, 1] - 1.01)
    piece.add(*cloth(*facets(*skin(c), 1000), cut, 0.004, 0.0), surface, weigh=lambda q: weigh(q, lambda n: n.startswith(("spine_01", "spine_02", "upperleg", "shin", "foot")), 1.3))


def greaves():
    piece = Piece("Legs 4")
    trousers(piece, "Wool")
    hip, knee, ankle = J("upperleg_r"), J("shin_r"), J("foot_r")

    def middle(y):
        a, b = (hip, knee) if y > knee[1] else (knee, ankle)
        return a + (b - a) * (y - a[1]) / (b[1] - a[1])

    t = np.radians(np.linspace(-98, 118, 11))
    # Thigh.
    ys = np.array([0.530, 0.570, 0.650, 0.725, 0.768])
    p, w = around("leg", 1, ys, t, middle)
    keel = np.maximum(0, 1 - np.abs(np.degrees(t)) / 30) * 0.006
    over = np.array([0.021, 0.020, 0.019, 0.019, 0.023])[:, None] + keel
    mirrored(piece, *plate(p, w, over, 0.004), "Steel", "upperleg")
    ends = p + w * over[..., None]
    mirrored(piece, *tube(ends[-1], 0.0044, 4), "Silver", "upperleg")
    mirrored(piece, *tube(ends[3] + w[3] * 0.001, 0.0028, 3), "Silver", "upperleg")
    for k in (1, 9):
        for r in (1, 2):
            mirrored(piece, *stud(ends[r][k], w[r][k], 0.0048), "Brass", "upperleg")
    # Knee: a cup with a wing on the outside.
    t = np.radians(np.linspace(-92, 104, 11))
    ys = np.array([0.398, 0.428, 0.462, 0.500, 0.535])
    p, w = around("leg", 1, ys, t, middle)
    point = np.maximum(0, 1 - np.abs(np.degrees(t)) / 48)
    over = np.array([0.022, 0.028, 0.030, 0.029, 0.026])[:, None] + point * np.array([0.0, 0.012, 0.020, 0.012, 0.0])[:, None]
    mirrored(piece, *plate(p, w, over, 0.004), "Steel", weights=lambda q, e: [{"upperleg" + e: 0.5, "shin" + e: 0.5}] * len(q))
    ends = p + w * over[..., None]
    mirrored(piece, *tube(ends[0], 0.0036, 4), "Silver", weights=lambda q, e: [{"upperleg" + e: 0.5, "shin" + e: 0.5}] * len(q))
    mirrored(piece, *tube(ends[-1], 0.0036, 4), "Silver", weights=lambda q, e: [{"upperleg" + e: 0.5, "shin" + e: 0.5}] * len(q))
    boss = middle(0.462) + (0.088, 0, 0)
    fan = np.array([[boss + (0.004 * (1 - d), np.sin(q) * 0.038 * d, np.cos(q) * 0.044 * d) for q in np.linspace(0, 2 * np.pi, 9)[:-1]] for d in (0.25, 1.0)])
    out = np.broadcast_to(np.array((1.0, 0, 0)), fan.shape)
    mirrored(piece, *plate(fan, out, 0.0, 0.004, True), "Steel", weights=lambda q, e: [{"upperleg" + e: 0.5, "shin" + e: 0.5}] * len(q))
    mirrored(piece, *stud(boss + (0.004, 0, 0), (1, 0, 0), 0.0135, 8), "Brass", weights=lambda q, e: [{"upperleg" + e: 0.5, "shin" + e: 0.5}] * len(q))
    # Shin.
    t = np.radians(np.linspace(-105, 105, 11))
    ys = np.array([0.128, 0.165, 0.240, 0.330, 0.395])
    p, w = around("leg", 1, ys, t, middle)
    keel = np.maximum(0, 1 - np.abs(np.degrees(t)) / 30) * 0.008
    over = np.array([0.026, 0.021, 0.019, 0.018, 0.019])[:, None] + keel
    mirrored(piece, *plate(p, w, over, 0.004), "Steel", "shin")
    ends = p + w * over[..., None]
    mirrored(piece, *tube(ends[0], 0.0044, 4), "Silver", "shin")
    for y in (0.20, 0.33):
        q, v = around("leg", 1, [y], np.radians(np.linspace(100, 260, 7)), middle)
        mirrored(piece, *tube(q[0] + v[0] * 0.018, 0.0085, 4, flat=0.4), "Leather", "shin")
    return piece


def boot_clay(top, over):
    c = Clay((-0.01, -0.03, -0.17), (0.25, top + 0.05, 0.17), 0.004)
    P.lower_leg(c, 1, 0.0, False)
    ankle, toe = J("foot_r"), J("toes_r")
    c.add(Limb(toe + (0.0, 0.010, -0.01), toe + (0, 0.008, 0.050), 0.041, 0.033, (0, 1, 0), 0.80), 0.02)
    c.add(Limb(ankle + (0, -0.066, -0.026), toe + (0, 0.002, 0), 0.034, 0.036), 0.03)
    c.d -= over
    folds, p = grid_noise(c, 0.04, 31, (0.6, 1.2, 0.6))
    c.d += (folds * 0.004 * np.clip((p[1] - 0.07) / 0.05, 0, 1) * np.clip((0.22 - p[1]) / 0.08, 0, 1)).astype(np.float32)
    c.d = np.maximum(c.d, (0.010 - p[1]).astype(np.float32))
    return c


def boot(piece, surface, top=0.30, over=0.010):
    made = cloth(*facets(*skin(boot_clay(top, over)), 620), lambda q: q[:, 1] - top - 0.012 * np.sin(np.arctan2(q[:, 0] - 0.11, q[:, 2] + 0.04) * 1.0 + 1.6), 0.005, 0.0)
    mirrored(piece, *made, surface, weights=lambda q, e: weigh(q, lambda n: n in ("shin" + e, "foot" + e, "toes" + e)))
    # The sole, with a heel.
    rim = np.array([(0.110, -0.092), (0.150, -0.080), (0.156, -0.030), (0.154, 0.020), (0.166, 0.062), (0.156, 0.112), (0.124, 0.130), (0.094, 0.118), (0.078, 0.070), (0.080, 0.010), (0.074, -0.050), (0.082, -0.084)])
    sole = np.array([[(x, y, z) for x, z in rim] for y in (0.001, 0.016)])
    n = len(rim)
    points = sole.reshape(-1, 3)
    faces = [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)] + [tuple(range(n)), tuple(range(n, 2 * n))]
    mirrored(piece, *facing_out(points, faces, points.mean(0)), "Soot", weights=lambda q, e: weigh(q, lambda k: k in ("foot" + e, "toes" + e)))


def iron_boots():
    piece = Piece("Boots 1")
    boot(piece, "Leather")
    foot, toes = "foot", "toes"
    # An iron cap over the toes and lames over the foot.
    q = np.radians(np.linspace(-96, 96, 11))
    for i, (z0, z1, bone) in enumerate(((0.070, 0.108, toes), (0.036, 0.080, toes), (0.020, 0.050, foot))):
        zs = np.array([z0, (z0 + z1) / 2, z1] + ([0.132, 0.146] if i == 0 else []))
        starts = np.stack([np.full(len(zs), 0.118), np.full(len(zs), 0.028), zs], -1)[:, None]
        ways = np.broadcast_to(np.stack([np.sin(q), np.cos(q), q * 0], -1), (len(zs), len(q), 3))
        rows = starts + ways * reach(guide("boot"), starts, ways)[..., None]
        rows[..., 1] = np.maximum(rows[..., 1], 0.013)
        over = 0.0050 + 0.0012 * (i == 0)
        mirrored(piece, *plate(rows, ways, over, 0.0035), "Steel", bone)
        ends = rows + ways * over
        mirrored(piece, *tube(ends[0], 0.0032, 4, up=(0, 0, 1)), "Silver", bone)
        if i == 0:
            tip = np.concatenate([ends[-1], [(0.118, 0.026, 0.157)]])
            mirrored(piece, *facing_out(tip, [(k, k + 1, 11) for k in range(10)], np.array((0.118, 0.02, 0.05))), "Steel", bone)
    # Straps and buckles.
    for y in (0.150, 0.215, 0.280):
        q = np.arange(12) * 2 * np.pi / 12
        ways = np.stack([np.sin(q), q * 0, np.cos(q)], -1)
        knee, ankle = J("shin_r"), J("foot_r")
        start = ankle + (knee - ankle) * (y - ankle[1]) / (knee[1] - ankle[1])
        ring = start + ways * (reach(guide("leg"), start, ways) + 0.0125)[:, None]
        mirrored(piece, *tube(ring, 0.0085, 4, True, 0.4), "Leather", "shin")
        mirrored(piece, *stud(ring[2] + ways[2] * 0.003, ways[2], 0.0095, 4), "Brass", "shin")
    return piece


