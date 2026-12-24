"""Sashes, armbands and undersleeves (0.16.1), each laid over the very clothes they are worn with, so that none stands off like a hoop.

They are made last, from the clothes as the game has them (People.txt), and move just as the cloth beneath them does.
blender --background --factory-startup --python sashes.py
"""
import os
import sys

import bpy  # noqa: F401
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from build import SHOULDER  # noqa: E402
from people import ball  # noqa: E402
from sculpt import Piece, noise, sheet, write  # noqa: E402

SPINE, ARM = -0.04, np.array((1.385, -0.045))
BAND = 0.06286  # how wide a band of the painted sheet is, in metres: PaintedSurfaces.BandAcross
SUITS = 7  # with nothing on, and in each of the six pieces for the chest
WAIST, WIDE = 1.100, 0.066


def plate(points, ways, thick, wrap=False):
    return sheet(points, points - ways * thick, wrap, None)


def rolled(piece, rows, ways, thick, shares):
    """Cloth all the way round, laid out by hand so that its folds are shaded and not scored: outside, inside, and both edges."""
    n, sides = rows.shape[:2]
    rows, ways = (np.concatenate([v, v[:, :1]], 1) for v in (rows, np.broadcast_to(ways, rows.shape)))
    along = np.concatenate([np.zeros((n, 1)), np.linalg.norm(np.diff(rows, axis=1), axis=2).cumsum(1)], 1).mean(0)
    down = np.concatenate([[0], np.linalg.norm(np.diff(rows, axis=0), axis=2).mean(1).cumsum()])
    across = np.abs((down / 1.15 / BAND + 1) % 2 - 1)
    spots = np.stack(np.broadcast_arrays(along[None] / 1.15, across[:, None]), -1).reshape(-1, 2)
    w = sides + 1
    points = np.concatenate([rows, rows - ways * thick]).reshape(-1, 3)
    faces = []
    for i in range(sides):
        for k in range(n - 1):
            a = k * w + i
            faces.append((a, a + 1, a + w + 1, a + w))
            a += n * w
            faces.append((a + w, a + w + 1, a + 1, a))
        for k, turn in ((0, 1), (n - 1, -1)):
            a = k * w + i
            faces.append((a + n * w, a + n * w + 1, a + 1, a)[::turn])
    flat = [r[i % sides] for r in shares for i in range(w)]
    piece.places = getattr(piece, "places", [None] * len(piece.points)) + spots.tolist() * 2
    piece.add(points, faces, "Linen", weigh=lambda _: flat + flat)


def clothes():
    """Every piece of People.txt by name: its places, faces and shares."""
    made, now = {}, None
    for line in open(os.path.join(HERE, "People.txt")):
        k = line.split()
        if k[0] == "piece":
            now = made[k[1].replace("_", " ")] = ([], [], [])
        elif k[0] == "v":
            now[0].append([float(v) for v in k[1:4]])
            now[2].append({n: float(s) for n, s in (w.split(":") for w in k[4:] if w[0] != "@")})
        elif k[0] == "f":
            now[1].append(tuple(int(i) for i in k[2:]))
    return made


class Under:
    """What something lies on. Rays come in from outside, and stop at the outermost cloth."""

    def __init__(self, pieces, wanted=lambda p: True):
        self.points, self.faces, self.shares = [], [], []
        for points, faces, shares in pieces:
            first = len(self.points)
            self.faces += [tuple(first + i for i in f) for f in faces if wanted(np.mean([points[i] for i in f], 0))]
            self.points += points
            self.shares += shares
        self.tree = BVHTree.FromPolygons([Vector(p) for p in self.points], self.faces)

    def out(self, middle, way, far=0.40):
        """How far the cloth is from here that way, and its shares; None where there is none."""
        hit, _, face, _ = self.tree.ray_cast(Vector(middle + way * far), Vector(-way), far)
        if hit is None:
            return None, None
        near, whole = {}, 0
        for i in self.faces[face]:
            by = 1 / (0.002 + (Vector(self.points[i]) - hit).length)
            whole += by
            for n, s in self.shares[i].items():
                near[n] = near.get(n, 0) + s * by
        return far - (Vector(middle + way * far) - hit).length, {n: s / whole for n, s in near.items()}


def taut(r, a):
    """Drawn tight: straight across every hollow. A ring of distances at even angles all the way round."""
    x, y, n = r * np.sin(a), r * np.cos(a), len(r)
    best = r.copy()
    for i in range(n):
        for d in range(2, n // 2):
            j = (i + d) % n
            for k in range(1, d):
                m = (i + k) % n
                # Where the straight line between the two crosses this way out.
                ux, uy = x[j] - x[i], y[j] - y[i]
                cross = np.sin(a[m]) * uy - np.cos(a[m]) * ux
                if abs(cross) > 1e-9:
                    best[m] = max(best[m], (x[i] * uy - y[i] * ux) / cross)
    return best


def filled(rows):
    """Distances with any missing one taken from its neighbours."""
    rows = np.array([[np.nan if v is None else v for v in r] for r in rows], float)
    for r in rows:
        gone = np.isnan(r)
        r[gone] = np.interp(np.where(gone)[0], np.where(~gone)[0], r[~gone], period=len(r))
    return rows


def ring(piece, under, middles, way_of, sides, folds, seed, clear=0.0045):
    """A strip of cloth all the way round: one row for each of its middles, folded and drawn tight. Gives its rows of places and shares."""
    a = np.arange(sides) * 2 * np.pi / sides
    ways = np.array([way_of(t) for t in a])
    found = [[under.out(m, w) for w in ways] for m in middles]
    # Felt for finely, so that no lace, ring or rivet comes through between.
    fine = [way_of(t) for t in np.arange(sides * 4) * 2 * np.pi / sides / 4]
    m = np.array(middles)
    close = np.concatenate([[m[0]], np.repeat(m[1:-1], 1, 0), [m[-1]]])
    steps = [close[0]] + [q for a_, b_ in zip(close[:-1], close[1:]) for q in ((a_ + b_) / 2, b_)]
    felt = filled([[under.out(q, w)[0] for w in fine] for q in steps])
    felt = np.max([np.roll(felt, k, 1) for k in range(-3, 4)], 0)[:, ::4]
    rows = np.array([felt[max(0, 2 * i - 1):2 * i + 2].max(0) for i in range(len(m))])
    rows = np.array([taut(np.maximum(r, np.maximum(np.roll(r, 1), np.roll(r, -1)) - 0.004), a) for r in rows])
    # Cloth goes evenly from one edge to the other, never down into a step beneath it.
    n = len(rows)
    rows = np.maximum(rows, np.array([np.max([rows[j] - 0.006 * abs(i - j) for j in range(n)], 0) for i in range(n)]))
    across = np.linspace(-1, 1, n)
    up = across[:, None]
    turn = a[None] * folds
    pleat = 0.0026 * np.sin(up * 7.5 + 0.8 * np.sin(turn / folds * 3 + seed) + turn * 0.12) + 0.0012 * np.sin(up * 13 - turn * 0.2 + seed)
    slack = np.array([[noise(np.array([[np.sin(t) * 0.12, u * 0.03, np.cos(t) * 0.12]]), 0.05, seed)[0] for t in a] for u in across]) * 0.0022
    lift = clear + np.maximum(pleat + slack, -0.0022) * (1 - np.abs(up) ** 4) - 0.0022 * np.abs(up) ** 6
    ends = 0.0016 * np.sin(a * 5 + seed) + 0.0010 * np.sin(a * 11 + seed * 2)
    along = np.array(middles[-1]) - np.array(middles[0])
    along /= np.linalg.norm(along)
    points = np.array(middles)[:, None] + ways[None] * (rows + lift)[..., None] + along * (ends * up)[..., None]
    shares = [[f[1] or r[(i + 1) % sides][1] or {} for i, f in enumerate(r)] for r in found]
    spare = next(q for r in shares for q in r if q)
    rolled(piece, points, ways[None], 0.0032, [[s or spare for s in r] for r in shares])
    return points, np.array(ways), shares


def tail(piece, under, start, share, step, ways, long, wide, sideways, seed, middle_of, spread=0.35):
    """An end of the cloth hanging from its knot, lying on whatever is under it."""
    n = 7
    rows, shares, far = [], [], None
    for i in range(n):
        d = i / (n - 1)
        at = start + step * long * d + sideways * (spread * wide * d + 0.004 * np.sin(d * 5 + seed))
        middle, way = middle_of(at)
        r, s = under.out(middle, way)
        beside = [under.out(*middle_of(at + sideways * wide * u + step * v))[0] for u in (-0.55, -0.25, 0.25, 0.55) for v in (-0.012, 0, 0.012)]
        r = max([b for b in beside + [r] if b is not None], default=0)
        reach = np.dot(at - middle, way)
        # It hangs from the knot, and is pushed out where the cloth beneath swells.
        far = reach if far is None else max(far - 0.0035, r + 0.0060)
        share = s or share
        at = middle + way * far
        half = wide * (0.40 + 0.60 * np.sqrt(min(1, d * 2.2 + 0.05))) / 2
        cut = step * (0.010 if i == n - 1 else 0)
        rows.append([at - sideways * half, at + way * 0.0030 * np.sin(d * 9 + seed), at + sideways * half + cut])
        shares.append(share)
    rows = np.array(rows)
    way = np.array([ways] * 3)
    made = plate(rows, np.broadcast_to(way, rows.shape), 0.0028)
    piece.add(*made, "Linen", weigh=lambda _: [s for s in shares for _ in range(3)] * 2)


def sash(made, n, her):
    end = " F" if her else ""
    piece = Cloth(f"Belt {n}{end}")
    worn = [made[("Shirt" if n == 0 else f"Chest {n}") + end], made["Breeches" + end]]
    trunk = Under(worn, lambda p: abs(p[0]) < 0.235 and p[1] < 1.30)
    middles = [np.array((0, WAIST + v * WIDE / 2, SPINE)) for v in np.linspace(-1, 1, 9)]
    way_of = lambda t: np.array((np.sin(t), 0.0, np.cos(t)))  # noqa: E731
    points, ways, shares = ring(piece, trunk, middles, way_of, 48, 2, 3 + n)
    k = 6  # over the left hip, in front
    way, share = ways[k], shares[4][k] or shares[4][k + 1]
    side = np.cross((0, 1, 0), way)
    knot = points[4][k] + way * 0.007
    b, faces = ball(np.zeros(3), 1.0, 6, 9)
    lump = 1 + 0.10 * noise(b, 0.8, 5)[:, None]
    b = knot + (b * lump) @ np.array([side * 0.019, (0, 0.024, 0), way * 0.012])
    piece.add(b, faces, "Linen", weigh=lambda p: [share] * len(p))
    round_ = lambda at: (np.array((0, at[1], SPINE)), np.array((at[0], 0, at[2] - SPINE)) / np.hypot(at[0], at[2] - SPINE))  # noqa: E731
    for sideways, long, wide, seed in ((-1, 0.215, 0.040, 1), (1, 0.155, 0.036, 4)):
        tail(piece, trunk, knot + side * sideways * 0.010 - (0, 0.012, 0), share, np.array((0, -1.0, 0)), way, long, wide, side * sideways, seed, round_)
    return right_way_out(piece, her)


def armband(made, n, her):
    end = " F" if her else ""
    piece = Cloth(f"Band {n}{end}")
    names = ["Body", "Undersleeves"] + (["Sleeves", "Shirt"] if n == 0 else [f"Chest {n}"])
    for s in (-1, 1):
        sleeve = Under([made[name + end] for name in names if name + end in made], lambda p: p[0] * s > 0.20 and p[1] > 1.24)
        x = 0.352 - (SHOULDER if her else 0)
        middles = [np.array((s * (x + v * 0.021), *ARM)) for v in np.linspace(-1, 1, 7)]
        way_of = lambda t: np.array((0.0, np.cos(t), np.sin(t)))  # noqa: E731
        points, ways, shares = ring(piece, sleeve, middles, way_of, 28, 1, 5 + n + s, 0.004)
        k = 2
        way, share = ways[k], shares[3][k] or shares[3][k + 1]
        side = np.cross((1.0, 0, 0), way)
        knot = points[3][k] + way * 0.004
        b, faces = ball(np.zeros(3), 1.0, 5, 8)
        b = knot + b @ np.array([side * 0.012, (0.014, 0, 0), way * 0.008])
        piece.add(b, faces, "Linen", weigh=lambda p, w=share: [w] * len(p))
        round_ = lambda at: (np.array((at[0], *ARM)), np.array((0, *(at[1:] - ARM))) / np.linalg.norm(at[1:] - ARM))  # noqa: E731
        for sideways, long, seed in ((-1, 0.062, 1), (1, 0.046, 4)):
            tail(piece, sleeve, knot + side * sideways * 0.006 + (s * 0.008, 0, 0), share, np.array((s * 1.0, 0, 0)), way, long, 0.020, side * sideways, seed, round_)
    return right_way_out(piece, her)


def undersleeves(made, her):
    """The linen shirt beneath a short sleeve, on past the elbow and in under the wraps, so that no arm is bare there."""
    end = " F" if her else ""
    piece = Cloth("Undersleeves" + end)
    less = SHOULDER if her else 0
    for s in (-1, 1):
        arm = Under([made["Body" + end]], lambda p: p[0] * s > 0.20 and p[1] > 1.24)
        a = np.arange(24) * 2 * np.pi / 24
        ways = np.stack([a * 0, np.cos(a), np.sin(a)], -1)
        rows, shares = [], []
        places = np.concatenate([np.linspace(0.335, 0.44, 5), np.linspace(0.452, 0.600, 14)])
        for x in places:
            middle = np.array((s * (x - less), *ARM))
            found = [arm.out(middle, w) for w in ways]
            r = filled([[f[0] for f in found]])[0]
            r = (r * 2 + np.roll(r, 1) + np.roll(r, -1)) / 4
            # Full at the elbow, gathered in where the linen is wound over it.
            full = 0.0042 + 0.0075 * np.exp(-((x - 0.500) / 0.050) ** 2)
            full = full + (0.0006 - full) * np.clip((x - 0.562) / 0.022, 0, 1)
            crease = np.sin(x * 330 + 1.6 * np.sin(a + 0.7) + 1.1 * np.sin(a * 2 + s)) * 0.45 + np.sin(x * 190 - 2.0 * np.cos(a) + 2) * 0.35
            crease = crease + 0.8 * noise(np.stack([a * 0 + x, np.cos(a) * 0.05, np.sin(a) * 0.05], -1), 0.022, 7)
            rows.append(middle + ways * (np.maximum(r, r.mean() * 0.93) + full * (1 + 0.40 * crease))[:, None])
            shares += [f[1] or found[(i + 1) % 24][1] or {f"forearm_{'r' if s > 0 else 'l'}": 1.0} for i, f in enumerate(found)]
        rows = np.array(rows)
        rolled(piece, rows, ways[None], 0.0022, [shares[i * 24:(i + 1) * 24] for i in range(len(places))])
    return right_way_out(piece, her)


def right_way_out(piece, her):
    """Turns every closed part the right way out, whichever arm it is on."""
    p = np.array(piece.points)
    parent = list(range(len(p)))

    def top(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i
    for f, _ in piece.faces:
        for i in f[1:]:
            parent[top(i)] = top(f[0])
    holds, middle = {}, {}
    for f, _ in piece.faces:
        middle.setdefault(top(f[0]), p[f[0]])
    for f, _ in piece.faces:
        t = top(f[0])
        q = p[list(f)] - middle[t]
        holds[t] = holds.get(t, 0) + sum(np.dot(q[0], np.cross(q[i], q[i + 1])) for i in range(1, len(q) - 1))
    piece.faces = [(f if holds[top(f[0])] > 0 else f[::-1], s) for f, s in piece.faces]
    piece.shift = SHOULDER if her else 0
    return piece


class Cloth(Piece):
    """A piece some of which is laid out by hand."""

    def add(self, points, *rest, **more):
        super().add(points, *rest, **more)
        self.places = getattr(self, "places", [])
        self.places += [None] * (len(self.points) - len(self.places))
        return self


if __name__ == "__main__" or any(a.endswith("sashes.py") for a in sys.argv):
    made, pieces = clothes(), []
    for her in (False, True):
        under = undersleeves(made, her)
        made[under.name] = (under.points, [f for f, _ in under.faces], under.weights)
        pieces.append(under)
        for n in range(SUITS):
            pieces += [sash(made, n, her), armband(made, n, her)]
    for piece in pieces:
        print("SASHES", piece.name, len(piece.points), "points", len(piece.faces), "faces", int(np.isnan(np.array(piece.points)).sum()), "lost")
    write(pieces, {}, os.path.join(HERE, "Sashes.txt"))
