"""The five people you can be (0.12.3). One face laid out by its planes, then shaped into each of them.

Heights are in millimetres above 1.6 m while a face is being made. For quick pictures of the heads alone:
blender --background --factory-startup --python faces.py -- picture.png
"""
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from sculpt import *  # noqa: E402,F403
import people as P  # noqa: E402
from build import drawn  # noqa: E402

# ------------------------------------------------------------------ The planes of a face

# Half a face, from brow to throat: each row runs from the middle of the face round to the front of the ear.
ROWS = [
    [(0, 110, 67), (9, 110, 67), (18, 111, 66.5), (27, 112, 64), (38, 112, 58), (49, 110, 47), (58, 108, 33), (67, 107, 12)],       # brow, above
    [(0, 100, 69), (9, 98.5, 70), (17, 97, 69.5), (26, 98.5, 67.5), (38, 100.5, 61), (50, 98, 48.5), (58, 95, 34), (67.5, 96, 12)],  # brow, below
    [(0, 89, 65), (6, 88.5, 62.5), (14.5, 87.5, 53), (24.5, 92, 56), (38, 92.5, 54), (48.5, 88.5, 43.5), (57, 86, 31), (68, 86, 11)],  # hollow over the eye
    [(0, 84, 68), (6.5, 83, 63), (16, 80.8, 49), (25, 85.6, 55.0), (37.5, 85.6, 53.4), (46.5, 82.3, 43), (57, 80, 31), (68.5, 79, 10)],  # upper lid
    [(0, 76, 74), (7, 75, 66), (16, 80.8, 49), (25, 77.4, 53.8), (37.5, 77.6, 52.2), (46.5, 82.3, 43), (57.5, 74, 32), (68, 72, 9)],  # lower lid
    [(0, 68, 81), (7.5, 67, 69), (14, 70, 56), (25, 70.5, 56), (38, 70.5, 53), (50, 71.5, 43.5), (60, 70, 30), (68, 64, 8)],         # cheekbone
    [(0, 59.5, 88.5), (8, 58.5, 77.5), (16, 57.5, 61), (26, 58, 56), (38, 58.5, 51.5), (50.5, 60, 42), (60, 59, 27), (67, 54, 6)],
    [(0, 52, 93), (8.8, 51, 83.5), (18, 50, 65.5), (25.5, 50, 57.5), (36, 50, 51.5), (47.5, 50, 41), (57, 49, 24.5), (65, 44, 4)],   # tip of the nose
    [(0, 45, 80), (8, 43.5, 74.5), (16, 43.5, 64.5), (24, 43, 59), (34, 41, 51), (45.5, 40, 39.5), (55, 37, 22.5), (63, 34, 2)],     # foot of the nose
    [(0, 33, 78.5), (6, 34.2, 78.5), (13.5, 31, 73.5), (23, 28.5, 62.5), (32, 28, 53), (43, 28.5, 39), (53, 29, 21), (62, 29, 0)],  # upper lip
    [(0, 26, 76), (6, 26.6, 76), (14, 25.8, 71), (25, 24.4, 59.5), (32, 21, 52), (41.5, 20.5, 38), (51.5, 21, 19.5), (60.5, 22.5, -2)],      # between the lips
    [(0, 17, 77.5), (6, 17, 77), (13.5, 18.5, 71.5), (22.5, 19, 61), (31, 13.5, 52), (39.5, 12, 37), (49.5, 13.5, 18.5), (59, 16.5, -4)],    # lower lip
    [(0, 9.5, 71.5), (6, 9.5, 71.2), (14, 10, 67), (22, 8, 60), (30.5, 4, 51), (37.5, 3, 36), (47.5, 6, 17), (57.5, 11, -6)],     # hollow over the chin
    [(0, -4, 77.5), (8, -4, 77), (16.5, -4, 71.5), (23.5, -6, 62), (31, -8.5, 50), (35.5, -6.5, 35), (45.5, -2, 15.5), (55.5, 5, -8)],  # chin
    [(0, -16, 74), (8, -16.5, 73), (16, -16.5, 67), (21.5, -16.5, 57), (27, -15.5, 46), (33.5, -13, 32), (42.5, -8, 13), (52.5, -1, -11)],  # edge of the jaw
    [(0, -20, 54), (7, -20, 53), (14, -20, 49), (20.5, -21, 42), (26, -20.5, 34), (32, -18.5, 22), (40, -14.5, 6), (49.5, -8, -15)],     # beneath it
]
BACKS = [107, 97, 88, 80, 72, 63, 54, 44, 34, 24, 14, 4, -4, -11, -18, -25]
ROUND = np.radians([0, 9, 18, 28, 38, 50, 64, 80, 96, 113, 133, 156, 180])
UP = np.radians([72, 53, 37, 19])
BROW, LID, LIP, CHIN, UNDER = 4, 7, 13, 17, 19  # numbers of the rows named above, in the whole grid
SKULL = np.array((0, 97, -30.0))


def half():
    """The plain face: rows of thirteen points from the front of the head to the back, down to under the jaw."""
    rows = []
    for up in UP:
        c = np.cos(up) ** 0.85
        rows.append([(74 * np.sin(a) * c, 97 + 88 * np.sin(up), -30 + (98 if a < 1.57 else 96) * np.cos(a) * c) for a in ROUND])
    for front, y in zip(ROWS, BACKS):
        wide = np.interp(y, (-35, -15, 10, 30, 50, 70, 90, 110), (56, 57, 60, 65, 69.5, 72.5, 74, 73))
        deep = np.interp(y, (-35, -15, 10, 30, 50, 70, 90, 110), (56, 58, 63, 72, 83, 91, 95.5, 95.5))
        rows.append(list(front) + [(wide * np.sin(a), y, -30 + deep * np.cos(a)) for a in ROUND[8:]])
    return np.array(rows, float)


def shaped(rows, changes):
    """Pushes places of a face about: (where, how far round it is felt, which way), the same on both sides."""
    rows = rows.copy()
    for at, r, way in changes:
        rows += np.exp(-(np.linalg.norm(rows - at, axis=-1) / r) ** 2)[..., None] * np.asarray(way, float)
    rows[:, 0, 0] = rows[:, -1, 0] = 0
    return rows


_NECK = {}


def whole(rows, lean=0.0, muscle=True):
    """Both halves in metres, with the neck carried down to meet the body's. 24 points round."""
    left = rows[:, 11:0:-1] * (-1, 1, 1)
    rows = np.concatenate([rows, left], 1)
    # A nose once broken leans.
    rows[..., 0] += lean * np.exp(-(np.linalg.norm(rows - (0, 58, 86), axis=-1) / 17) ** 2)
    grid = rows * 0.001 + (0, 1.6, 0)
    if muscle not in _NECK:
        _NECK[muscle] = []
        c = Clay((-0.2, 1.46, -0.2), (0.2, 1.62, 0.12), 0.003)
        P.torso(c)
        P.neck(c, muscle)
        turn = np.concatenate([ROUND, -ROUND[11:0:-1]])
        # Just proud of the body's neck, and then sharply into it, so that they meet in one clean line.
        for y, proud in ((1.561, 0), (P.NECK, 0.0020), (P.NECK - 0.004, -0.004)):
            start = np.array((0, y, P.SPINE + 0.004))
            way = np.stack([np.sin(turn), np.zeros(24), np.cos(turn)], -1)
            _NECK[muscle].append(start + way * (reach(c, np.tile(start, (24, 1)), way) + proud)[:, None])
    return np.concatenate([grid, np.array(_NECK[muscle])])


def directions(grid):
    """Which way is out, at each point of the grid."""
    round_ = np.roll(grid, -1, 1) - np.roll(grid, 1, 1)
    down = np.gradient(grid, axis=0)
    out = np.cross(down, round_)
    out /= np.linalg.norm(out, axis=-1, keepdims=True) + 1e-12
    middle = np.array((0, 1.66, -0.03))
    return np.where(np.sum(out * (grid - middle), -1, keepdims=True) < 0, -out, out)


def tidy(points, faces):
    """Points in one place become one, and faces lose any side of no length."""
    points = np.asarray(points, float)
    first, same = {}, []
    for i, p in enumerate(np.round(points, 6)):
        same.append(first.setdefault(tuple(p), i))
    made = []
    for f in faces:
        f = [same[i] for i in f]
        f = [a for a, b in zip(f, f[1:] + f[:1]) if a != b]
        if len(f) > 2:
            made.append(tuple(f))
    return points, made


def head_faces(grid, crown):
    """The skin of the head, open where the eyes are, and which faces are lips."""
    rows, n = grid.shape[:2]
    points = np.concatenate([grid.reshape(-1, 3), [crown]])
    faces, lips = [], []
    for c in range(n):
        faces.append((rows * n, c, (c + 1) % n))
        lips.append(False)
        side = min(c, n - 1 - c)  # the same on both sides
        for r in range(rows - 1):
            if r == LID and 2 <= side <= 4:
                continue
            faces.append((r * n + c, (r + 1) * n + c, (r + 1) * n + (c + 1) % n, r * n + (c + 1) % n))
            lips.append(r in (LIP, LIP + 1) and side <= 2)
    kept = [(f, l) for f, l in zip(faces, lips)]
    points, _ = tidy(points, [])
    made, lip = [], []
    for f, l in kept:
        _, g = tidy(points, [f])
        if g:
            made += g
            lip.append(l)
    # The first faces are at the crown, and should look up.
    a, b, c = points[list(made[0])]
    if np.cross(b - a, c - a)[1] < 0:
        made = [f[::-1] for f in made]
    return points, made, lip


EAR = [(1, 13), (5, 25), (14, 31), (24, 28), (29, 17), (27, 4), (20, -9), (11, -22), (4, -24), (0, -8)]


def ear(s, size=1.0, out=0.42):
    """A folded rim round a hollow, set on the side of the head."""
    n = len(EAR)
    rim = np.array(EAR, float) * size
    middle = np.array((13.0, 6.0)) * size

    def at(flat, lift):
        return np.array([(s * (70.5 + lift + max(u, 0) * out), 73 + v + u * 0.12, -15 - u * 0.92 + v * 0.10) for u, v in flat]) * 0.001 + (0, 1.6, 0)

    rings = [at(middle + (rim - middle) * 0.80, -7), at(rim, 0.5), at(middle + (rim - middle) * 0.93, 3.2), at(middle + (rim - middle) * 0.66, 1.0), at(middle + (rim - middle) * 0.42, -3.5)]
    points = np.concatenate(rings)
    faces = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(4) for i in range(n)] + [tuple(4 * n + i for i in range(n))]
    a, b, c = points[list(faces[-1][:3])]
    if np.cross(b - a, c - a)[0] * s < 0:
        faces = [f[::-1] for f in faces]
    return points, faces


def lock(path, wide, thick, up):
    """A flat, tapering lock of hair along a line of points; up is away from the head."""
    path = np.asarray(path, float)
    points, faces = [], []
    for i, p in enumerate(path):
        way = path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]
        across = np.cross(way, up)
        across /= np.linalg.norm(across) + 1e-12
        lift = np.cross(across, way)
        lift /= np.linalg.norm(lift) + 1e-12
        w, t = np.interp(i / (len(path) - 1), np.linspace(0, 1, len(wide)), wide), np.interp(i / (len(path) - 1), np.linspace(0, 1, len(thick)), thick)
        points += [p - across * w, p + lift * t, p + across * w, p - lift * t * 0.6]
    for i in range(len(path) - 1):
        faces += [(i * 4 + k, i * 4 + (k + 1) % 4, i * 4 + 4 + (k + 1) % 4, i * 4 + 4 + k) for k in range(4)]
    faces += [(3, 2, 1, 0), tuple(len(points) - 4 + k for k in range(4))]
    return outward(np.array(points), faces)


def shell(grid, crown, there, thick, fall=None):
    """Hair or beard as a layer over the head: there marks the squares of the grid it covers, thick is its depth in metres at each point."""
    rows, n = grid.shape[:2]
    out = directions(grid)
    outer = grid + out * thick[..., None]
    if fall is not None:
        outer = outer + fall
    inner = grid - out * 0.002
    points = np.concatenate([outer.reshape(-1, 3), inner.reshape(-1, 3), [crown + (0, thick[0].mean(), 0)], [crown - (0, 0.002, 0)]])
    m, faces, edges = rows * n, [], {}

    def add(f):
        faces.append(f)
        for a, b in zip(f, f[1:] + f[:1]):
            if (b, a) in edges:
                del edges[b, a]
            else:
                edges[a, b] = True

    for c in range(n):
        for r in range(1, rows - 2):
            if there[r, c]:
                continue
            q = (r * n + c, (r + 1) * n + c, (r + 1) * n + (c + 1) % n, r * n + (c + 1) % n)
            left, right = there[r, (c - 1) % n], there[r, (c + 1) % n]
            for ends, on_left, on_right in ((there[r + 1, c], q[:3], q[1:]), (there[r - 1, c], (q[0], q[1], q[3]), (q[0], q[2], q[3]))):
                if ends and left != right:
                    add(on_left if left else on_right)
                    break
        if crown is not None and there[0, c] and there.all(1)[0]:
            add((2 * m, c, (c + 1) % n))
        for r in range(rows - 1):
            if there[r, c]:
                add((r * n + c, (r + 1) * n + c, (r + 1) * n + (c + 1) % n, r * n + (c + 1) % n))
    faces += [(b, a, m + a, m + b) for a, b in edges]
    # It is open beneath, so which way is out is settled by one square of it.
    r, c = np.argwhere(there)[0]
    a, b, d = points[r * n + c], points[(r + 1) * n + c], points[(r + 1) * n + (c + 1) % n]
    if np.dot(np.cross(b - a, d - a), out[r, c]) < 0:
        faces = [f[::-1] for f in faces]
    return tidy(points, faces)


# ------------------------------------------------------------------ The five

def mask(low, high=None):
    """Squares of the grid from the crown (or a row) down to a row, given for each of the twelve columns of half a head."""
    there = np.zeros((23, 24), bool)
    for c in range(24):
        side = min(c, 23 - c)
        there[(high[side] if high else 0):low[side], c] = True
    return there


def ragged(seed, low, high):
    rng = np.random.default_rng(seed)
    return rng.uniform(low, high, (23, 24))


CREST = np.array((0, 97 + 88.5, -30.0))
PEOPLE = {
    # A grizzled old soldier: heavy brow, hooked nose, swept back grey hair and a full beard.
    1: dict(skin="Skin", lips="Lips", hair="HairGrey", brow=(0.0052, 0.0034, 0.0), eyes=0,
            face=[((20, 98, 69), 22, (0, -2.0, 2.8)), ((0, 71, 79), 11, (0, 0, 4.0)), ((0, 52, 93), 10, (0, -2.5, -1)), ((50, 44, 38), 17, (-3.0, 0, -2.5)),
                  ((57, -10, -8), 25, (2.5, 0, 0)), ((30, 70, 55), 9, (0, -1.0, 1.5)), ((31, 87, 55), 9, (0, -1.2, 0.5))],
            hairline=[2, 2, 2, 3, 3, 4, 5, 6, 14, 15, 15, 15], deep=(6, 12), style="back", beard="full"),
    # A red-haired sellsword: square jaw, straight nose, side parting and a great moustache.
    2: dict(skin="SkinPale", lips="LipsPale", hair="HairRed", brow=(0.0050, 0.0030, 0.15), eyes=0,
            face=[((56, -12, -5), 28, (5.0, -2.0, 2)), ((22, -10, 66), 16, (4.0, -2, 1.5)), ((0, -8, 76), 14, (0, -2, 2.5)), ((56, 70, 32), 16, (1.5, 0, 1)), ((0, 88, 65), 12, (0, 0, 2))],
            hairline=[2, 2, 2, 2, 3, 4, 6, 6, 12, 13, 13, 13], deep=(8, 13), style="side", beard="moustache"),
    # A tall exile from the south: high cheekbones, broad nose, full lips, cropped hair and a trimmed beard.
    3: dict(skin="SkinDark", lips="LipsDark", hair="HairBlack", brow=(0.0040, 0.0024, -0.05), eyes=0,
            face=[((17, 48, 66), 11, (4.0, 0, 1.0)), ((0, 53, 92), 10, (0, 0.5, -3)), ((9, 52, 83), 8, (2, 0, 0)), ((54, 69, 38), 16, (2.5, 1.5, 3.0)), ((50, 38, 34), 16, (-2.5, 0, -2)),
                  ((8, 33, 78), 11, (0, 2.0, 2.0)), ((8, 17, 77), 11, (0, -2.2, 2.5)), ((0, 88, 65), 10, (1, 0, -2))],
            hairline=[2, 2, 2, 2, 3, 4, 6, 6, 11, 12, 13, 13], deep=(3.5, 5), style="cropped", beard="trimmed"),
    # An outcast: shaven, gaunt and hollow-eyed, with a broken nose and a scar.
    4: dict(skin="SkinPale", lips="LipsPale", hair="HairDark", brow=(0.0034, 0.0020, 0.1), eyes=0, lean=4.5,
            face=[((48, 45, 40), 19, (-6.0, 0, -5.0)), ((56, 68, 34), 13, (1.0, 0, 2.0)), ((30, 72, 55), 11, (0, -1, -2.5)), ((24, 97, 68), 20, (0, -0.8, 2.5)), ((57, -8, -8), 24, (-3.5, 0, 0)),
                  ((0, 72, 79), 9, (1.5, 0, 3.5)), ((0, -8, 77), 13, (-1, -3, 1)), ((60, 112, 28), 20, (-2.5, 0, -1.5)), ((31, 87.4, 55), 8, (0, -1.6, 0))],
            hairline=None, deep=(0, 0), style="shaven", beard=None, ears=(1.06, 0.62), scar=True),
    # A huntress: finer jaw and nose, larger eyes, dark hair drawn back into a tail.
    5: dict(skin="SkinOlive", lips="Lips", hair="HairDark", brow=(0.0026, 0.0018, 0.0), eyes=1, line=(1.00, 1.02, 1.08, 0.98, 0.40), iris=0.0082,
            face=[((0, -8, 70), 30, (0, 5.0, -1.0)), ((57, 8, -8), 34, (-10.0, 3.0, 2.0)), ((36, -4, 38), 24, (-5.0, 3.0, 0)), ((14, -10, 72), 19, (-4.5, 5.5, -3.0)), ((20, 99, 69), 25, (0, 2.0, -5.0)),
                  ((0, 52, 92), 14, (0, 4.5, -7.0)), ((17, 48, 65), 10, (-4.5, 2, -1.0)), ((0, 72, 79), 12, (-1.5, 0, -5.0)), ((0, 82, 70), 13, (-0.5, 0, -2.5)),
                  ((9, 33, 77), 11, (1.6, -0.5, 1.0)), ((9, 17, 76), 11, (1.6, 0.5, 1.5)), ((52, 67, 40), 15, (-1.0, 2.0, 2.0)), ((62, 60, 25), 24, (-3.5, 0, 0)),
                  ((46, 40, 40), 17, (-2.0, 0, 0.5)), ((31, 87, 55), 9, (0, 2.2, 0)), ((31, 76, 53), 7, (0, -0.2, 0)), ((26, 60, 56), 13, (0, 0, 2.5))],
            hairline=[2, 2, 2, 2, 3, 4, 5, 6, 10, 12, 13, 13], deep=(7, 11), style="tail", beard=None, ears=(0.84, 0.32), woman=True, lashes=True),
}


def made(number):
    """A person's head, hair and beard, if they have them."""
    who = PEOPLE[number]
    # The hair and beard follow the head as it was shaped, whatever that was.
    grid = whole(shaped(half(), who["face"]), who.get("lean", 0), not who.get("woman"))
    crown = CREST * 0.001 + (0, 1.6, 0)
    points, faces, lips = head_faces(grid, crown)
    only = lambda p: P.weigh(p, lambda n: n in ("head", "neck", "spine_04"))  # noqa: E731
    head = Piece(f"Face {number}").add(points, faces, [who["lips"] if l else who["skin"] for l in lips], weigh=only)
    size, out = who.get("ears", (1.0, 0.42))
    for s in (-1, 1):
        head.add(*ear(s, size, out), who["skin"], "head")
        for at, r, surface in (((s * 0.0312, 1.6823, 0.0410), 0.0142, "Eye"), ((s * 0.0308, 1.6818, 0.0482), who.get("iris", 0.0076), "Iris")):
            head.add(*facing_out(*P.ball(at, r), np.array(at)), surface, "head")
        wide, thick, arch = who["brow"]
        ridge = grid[BROW + 1, [1, 2, 3, 4, 5] if s > 0 else [23, 22, 21, 20, 19]]
        above = grid[BROW, [1, 2, 3, 4, 5] if s > 0 else [23, 22, 21, 20, 19]]
        line = ridge + (above - ridge) * (np.array(who.get("line", (0.12, 0.30, 0.52, 0.60, 0.30))) + arch * np.array((0, 0.3, 1, 1.2, 0.4)))[:, None]
        line[0, 0] += s * 0.0005
        middle = line[2] - (s * 0.012, 0, 0.05)
        head.add(*lock(line + (0, 0, 0.0006), (wide * 0.75, wide, wide * 0.95, wide * 0.7, wide * 0.18), (thick, thick, thick, thick * 0.8, thick * 0.3), middle * 0 + (s * 0.25, 0.1, 1)), who["hair"], "head")
    if who.get("lashes"):
        for s in (1, -1):
            lid = grid[LID, [2, 3, 4, 5] if s > 0 else [22, 21, 20, 19]] + (0, 0.0004, 0.0008)
            lid[3] += (s * 0.0022, 0.0012, -0.0006)
            head.add(*lock(lid, (0.0005, 0.0013, 0.0015, 0.0004), (0.0010,), np.array((s * 0.2, 0.2, 1))), who["hair"], "head")
    if who.get("scar"):
        place = [grid[5, 4], (grid[6, 4] + grid[6, 5]) / 2]
        cheek = [grid[9, 4], grid[10, 4] * 0.6 + grid[10, 5] * 0.4, grid[11, 4] * 0.5 + grid[11, 5] * 0.5, grid[12, 5]]
        for path in (np.array([grid[4, 3], *place]), np.array(cheek)):
            head.add(*lock(path + (0.0004, 0, 0.0004), (0.0006, 0.0017, 0.0007), (0.0011,), np.array((0.5, 0, 1))), who["lips"], "head")
    pieces = [head]
    if who["hairline"]:
        pieces.append(hair(number, who, grid, crown))
    if who["beard"]:
        pieces.append(beard(number, who, grid, crown))
    if who.get("woman"):
        for piece in pieces:
            piece.points = drawn(piece.points).tolist()
    return pieces


def hair(number, who, grid, crown):
    rng = np.random.default_rng(number)
    low, high = who["deep"]
    thick = ragged(number, low, high) * 0.001
    # Thin at the hairline and nape, so that it grows out of the head.
    line = who["hairline"]
    for c in range(24):
        side = min(c, 24 - c)
        last = max(line[min(side, 11)], line[max(side - 1, 0)])
        thick[last, c] *= 0.45
    fall = np.zeros(grid.shape)
    fall[:7, :, 1] += rng.uniform(-0.002, 0.002, (7, 24))
    # A nape is never cut straight.
    for c in range(8, 17):
        fall[line[min(c, 24 - c, 11)], c, 1] += rng.uniform(-0.009, 0.003)
    if who["style"] == "side":
        fall[1:3, :5, 1] += 0.005
        fall[1:3, 20:, 1] += 0.009
    piece = Piece(f"Hair {number}").add(*shell(grid, crown, mask(line), thick, fall), who["hair"], "head")
    out = directions(grid)

    def strand(cells, lift, wide, deep):
        path = np.array([grid[r, c % 24] + out[r, c % 24] * l * 0.001 for (r, c), l in zip(cells, lift)])
        r, c = cells[len(cells) // 2]
        piece.add(*lock(path, wide, deep, out[r, c % 24]), who["hair"], "head")

    if who["style"] == "back":
        # Combed straight back, and long behind.
        for c, deep in ((-4, 6), (-2, 9), (0, 11), (2, 9), (4, 6)):
            strand([(2, c), (1, c), (0, c * 2 % 24)], (3, 8 + deep * 0.4, 9), (0.007, 0.0135, 0.006), (0.004, 0.006, 0.002))
        for c, long in ((8, 0.6), (9, 0.85), (10, 1.0), (12, 1.1), (14, 1.0), (15, 0.85), (16, 0.6)):
            start = grid[9, c] + out[9, c] * 0.004
            path = [start, grid[13, c] + out[13, c] * 0.013, grid[16, c] + out[16, c] * 0.016 - (0, 0.012, 0), grid[18, c] + out[18, c] * 0.012 - (0, 0.040 * long, 0)]
            piece.add(*lock(path, (0.008, 0.0165, 0.0150, 0.003), (0.005, 0.0075, 0.006, 0.002), out[13, c]), who["hair"], "head")
    elif who["style"] == "side":
        # Parted on one side and falling over the brow.
        for c, d in ((-4, 1), (-2, 2), (0, 2), (2, 2)):
            strand([(1, c - 1), (2, c), (3, c + d)], (12, 14, 4), (0.012, 0.0145, 0.002), (0.005, 0.0075, 0.0015))
        for c, last in ((5, 5), (-5, 5), (9, 12), (11, 13), (13, 13), (15, 12)):
            strand([(2, c), ((2 + last) // 2, c), (last, c)], (10, 13, 5), (0.012, 0.017, 0.003), (0.004, 0.007, 0.0015))
    elif who["style"] == "tail":
        # Parted in the middle and swept to each side, framing the face down to the jaw; the rest is tied behind.
        for s in (1, -1):
            strand([(1, 0), (2, 2 * s), (3, 4 * s), (5, 6 * s), (8, 7 * s), (12, 7 * s), (16, 7 * s), (18, 7 * s)], (9, 12, 11, 9, 9, 10, 10, 7), (0.008, 0.015, 0.017, 0.016, 0.014, 0.013, 0.010, 0.002), (0.004, 0.007, 0.008, 0.008, 0.008, 0.007, 0.005, 0.001))
            strand([(0, 2 * s), (1, 4 * s), (2, 6 * s), (5, 8 * s), (9, 8 * s), (13, 8 * s), (17, 8 * s)], (11, 14, 13, 11, 11, 11, 7), (0.010, 0.018, 0.020, 0.018, 0.016, 0.013, 0.003), (0.004, 0.007, 0.009, 0.009, 0.008, 0.006, 0.001))
            strand([(0, 6 * s), (2, 9 * s), (5, 10 * s), (6, 11 * s)], (12, 14, 14, 8), (0.012, 0.021, 0.019, 0.008), (0.004, 0.007, 0.007, 0.003))
        knot = np.array((0, 1.706, -0.127))
        piece.add(*facing_out(*P.ball(knot, 0.021, 5, 8), knot), who["hair"], "head")
        piece.add(*rod([knot + np.array((0.0165 * np.cos(a), 0.0165 * np.sin(a), -0.012)) for a in np.arange(8) * np.pi / 4], 0.0035, 4, True), "Leather", "head")
        for x in (-0.012, 0, 0.012):
            piece.add(*lock([knot + (x * 0.4, 0, -0.010), knot + (x, -0.006, -0.022), knot + (x * 1.5, -0.050, -0.021), knot + (x * 1.4, -0.105, 0.000), knot + (x * 0.8, -0.165 - x * 0.8, 0.012)], (0.007, 0.012, 0.015, 0.012, 0.002), (0.007, 0.011, 0.012, 0.009, 0.002), (0, 0.2, -1)), who["hair"], "head")
    return piece


def beard(number, who, grid, crown):
    rng = np.random.default_rng(number + 20)
    style = who["beard"]
    depth = {"full": 9.0, "moustache": 6.5, "trimmed": 3.0}[style]
    thick = ragged(number + 30, 0.75, 1.15) * depth * 0.001
    there = np.zeros((23, 24), bool)
    for c in range(24):
        side = min(c, 23 - c)
        lower = 15 if side <= 2 else 13
        if style == "moustache":
            if side <= 1:
                there[15:19, c] = True
        else:
            if side <= 7:
                there[{3: 13, 4: 13, 5: 12, 6: 10, 7: 7}.get(side, lower):20, c] = True
            if side <= 2:
                there[12, c] = True
    # Thin at its edges.
    for r in range(23):
        for c in range(24):
            near = [there[max(r - a, 0), (c - b) % 24] for a in (0, 1) for b in (0, 1)]
            if not all(near):
                thick[r, c] *= 0.25
    fall = np.zeros(grid.shape)
    if style != "trimmed":
        down = np.exp(-(np.linalg.norm(grid - (0, 1.588, 0.066), axis=-1) / 0.030) ** 2)
        fall += down[..., None] * ((0, -0.026, 0.006) if style == "full" else (0, -0.014, 0.004))
    piece = Piece(f"Beard {number}").add(*shell(grid, crown, there, thick, fall), who["hair"], "head")
    if style == "trimmed":
        return piece
    out = directions(grid)
    for s in (1, -1):
        a, b, c, d = (grid[r, k * s % 24] for r, k in ((12, 0), (12, 2), (13, 3), (15 if style == "full" else 16, 4)))
        path = [a * 0.35 + grid[13, 0] * 0.65 + (0, 0, 0.004), b * 0.4 + grid[13, 2 * s % 24] * 0.6 + (0, 0, 0.005), c + (s * 0.002, 0, 0.005), d + (s * 0.004, 0, 0.004)]
        piece.add(*lock(path, (0.0055, 0.0072, 0.0062, 0.0016), (0.0045, 0.0055, 0.0045, 0.0015), (s * 0.4, 0.2, 1)), who["hair"], "head")
    if style == "full":
        for c in (-4, -3, -2, -1, 0, 1, 2, 3, 4):
            root = grid[18, c % 24] + fall[18, c % 24] * 0.55 + out[18, c % 24] * 0.003
            tip = root + (root[0] * -0.25, -0.030 + abs(c) * 0.0035, 0.002) * np.array((1, rng.uniform(0.8, 1.2), 1))
            piece.add(*lock([root + (0, 0.018, -0.002), root, tip], (0.006, 0.0085, 0.002), (0.005, 0.006, 0.0015), (0, 0, 1)), who["hair"], "head")
    return piece


def everyone():
    return [piece for number in PEOPLE for piece in made(number)]


if __name__ == "__main__":
    asked = sys.argv[sys.argv.index("--") + 1:]
    pages = []
    c = Clay((-0.3, 1.2, -0.2), (0.3, 1.56, 0.14), 0.006)
    P.torso(c)
    P.neck(c)
    P.keep_only(c, P.Below(1, P.NECK + 0.004))
    chest = skin(c)
    for number in PEOPLE:
        body = Piece("Body").add(*chest, PEOPLE[number]["skin"], "head")
        pieces = [body] + made(number)
        print("FACE", number, [(p.name, len(p.faces)) for p in pieces[1:]])
        picture(pieces, [((0, 1.675, -0.01), side, high, 0.33) for side, high in ((0, 0), (35, 4), (90, 0), (150, 8))], asked[0] + f".{number}.png", 420)
        shot = bpy.data.images.load(asked[0] + f".{number}.png")
        pages.append(np.array(shot.pixels[:], np.float32).reshape(shot.size[1], shot.size[0], 4))
        bpy.data.images.remove(shot)
        os.remove(asked[0] + f".{number}.png")
    page = np.concatenate(pages[::-1])
    image = bpy.data.images.new("all", page.shape[1], page.shape[0])
    image.pixels[:] = page.ravel()
    image.filepath_raw, image.file_format = asked[0], "PNG"
    image.save()
