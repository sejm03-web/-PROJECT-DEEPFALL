"""Hair, beards and brows for the heads (0.14.7): solid masses, each built from a few large pieces combed over the skull and coming to points."""
import numpy as np

from sculpt import *  # noqa: F403

MIDDLE = np.array((0, 70, -10.0))
CELL = 1.5


class Scalp:
    """How far out the head is in every direction from its middle, for laying hair on. Millimetres above 1.6 m."""

    def __init__(self, clay):
        a, e = np.meshgrid(np.radians(np.arange(-180, 181, 2.0)), np.radians(np.arange(-88, 90, 2.0)))
        way = np.stack([np.sin(a) * np.cos(e), np.sin(e), np.cos(a) * np.cos(e)], -1)
        self.far = reach(clay, MIDDLE * 0.001 + (0, 1.6, 0), way.reshape(-1, 3), 0.16).reshape(a.shape) * 1000

    def out(self, p):
        q = p - MIDDLE
        return q / np.linalg.norm(q)

    def radius(self, way):
        a, e = np.degrees(np.arctan2(way[0], way[2])), np.degrees(np.arcsin(np.clip(way[1], -1, 1)))
        x, y = np.clip((a + 180) / 2, 0, 179.99), np.clip((e + 88) / 2, 0, 87.99)
        i, j, u, v = int(x), int(y), x % 1, y % 1
        f = self.far
        return (f[j, i] * (1 - u) + f[j, i + 1] * u) * (1 - v) + (f[j + 1, i] * (1 - u) + f[j + 1, i + 1] * u) * v

    def on(self, p, lift=0.0):
        way = self.out(np.asarray(p, float))
        return MIDDLE + way * (self.radius(way) + lift)

    def at(self, round_, up, lift=0.0):
        a, e = np.radians(round_), np.radians(up)
        return self.on(MIDDLE + np.array((np.sin(a) * np.cos(e), np.sin(e), np.cos(a) * np.cos(e))), lift)

    def radii(self, a, e):
        """radius(), for many directions at once. Degrees round and up."""
        x, y = np.clip((a + 180) / 2, 0, 179.99), np.clip((e + 88) / 2, 0, 87.99)
        i, j = x.astype(int), y.astype(int)
        u, v, f = x - i, y - j, self.far
        return (f[j, i] * (1 - u) + f[j, i + 1] * u) * (1 - v) + (f[j + 1, i] * (1 - u) + f[j + 1, i + 1] * u) * v


def grow(scalp, root, flow, long, lift, pieces=5, hang=False):
    """A path from a root, over the head the way flow says. lift is the height above the skin along it."""
    step, p, path = 3.0, np.array(root, float), []
    n = max(int(long / step), pieces)
    for i in range(n + 1):
        t = i / n
        high = np.interp(t, np.linspace(0, 1, len(lift)), lift)
        path.append(scalp.on(p, high) if not hang or t < 0.4 else p)
        out = scalp.out(path[-1])
        way = np.array(flow(path[-1], t), float)
        way = way - out * (way @ out) if not hang or t < 0.35 else way
        p = path[-1] + way / (np.linalg.norm(way) + 1e-9) * (long / n)
        if hang:
            least = scalp.on(p, high)
            if np.linalg.norm(p - MIDDLE) < np.linalg.norm(least - MIDDLE):
                p = least
    keep = np.linspace(0, n, pieces + 1).round().astype(int)
    return np.array(path)[keep]


def mm(p):
    return np.asarray(p, float) * 0.001 + (0, 1.6, 0)


def eased(path, count):
    """The same path as a smooth curve of so many places."""
    p = np.array(path, float)
    q = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]])
    out = []
    for u in np.linspace(0, len(p) - 1, count):
        i = min(int(u), len(p) - 2)
        t = u - i
        a, b, c, d = q[i:i + 4]
        out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    out = np.array(out)
    for _ in range(3):
        out[1:-1] = out[:-2] * 0.25 + out[1:-1] * 0.5 + out[2:] * 0.25
    return out


class Mass:
    """A solid lump of hair being shaped. Millimetres above 1.6 m."""

    def __init__(self, scalp, low, high):
        self.scalp, self.clay = scalp, Clay(mm(low), mm(high), CELL * 0.001)

    def layer(self, lift, outside):
        """A close layer over the skin: lift is how thick, outside how far past its edge (both from degrees round and up, and place)."""
        _, p = self.clay.points()
        x, y, z = p[0] * 1000, (p[1] - 1.6) * 1000, p[2] * 1000
        q = np.stack([x, y, z], -1) - MIDDLE
        far = np.linalg.norm(q, axis=-1) + 1e-6
        a, e = np.degrees(np.arctan2(q[..., 0], q[..., 2])), np.degrees(np.arcsin(q[..., 1] / far))
        d = far - self.scalp.radii(a, e) - lift(a, e, x, y, z)
        beyond = outside(a, e, x, y, z, far)
        # A rounded edge.
        k = 3.0
        h = np.maximum(k - np.abs(d - beyond), 0) / k
        d = np.maximum(d, beyond) + h * h * k * 0.25
        self.clay.d = np.minimum(self.clay.d, (d * 0.001).astype(np.float32))

    def piece(self, path, wide, thick, blend=1.2, shape=((0, 0.22, 0.62, 1), (0.55, 1.0, 0.82, 0.10)), out=None):
        """One large lock: broad, flattened against the head, and coming to a point."""
        path = eased(path, 26)
        n = len(path)
        size = wide * np.interp(np.linspace(0, 1, n), *shape)
        for i in range(n - 1):
            o = self.scalp.out((path[i] + path[i + 1]) / 2) if out is None else out
            self.clay.add(Limb(mm(path[i]), mm(path[i + 1]), size[i] * 0.001, size[i + 1] * 0.001, o, thick / wide), blend * 0.001)

    def cut(self, at, r, blend=2.0):
        self.clay.cut(Ball(mm(at), np.array(r, float) * 0.001), blend * 0.001)

    def into(self, piece, surface, count, regions=()):
        points, faces = skin(self.clay)
        piece.add(*facets(points, faces, count, regions, "hair"), surface, "head")


# ------------------------------------------------------------------ Hair

def over_the_line(edge):
    return lambda a, e, x, y, z, far: (edge(a) - e) * np.pi / 180 * far


def combed_back(piece, who, scalp, rng):
    """Swept up and back from the brow in broad waves, close at the sides, and down to the collar behind."""
    edge = lambda a: np.interp(np.abs(a), (0, 14, 28, 42, 56, 70, 84, 92, 104, 122, 150, 180), (47, 49, 55, 48, 38, 20, 12, 22, 26, -2, -22, -26))  # noqa: E731
    m = Mass(scalp, (-104, -70, -150), (104, 222, 100))
    m.layer(lambda a, e, x, y, z: np.interp(e, (0, 30, 60, 90), (4.0, 5.0, 8.0, 10.0)), over_the_line(edge))

    def flow(p, t):
        x, y, z = p
        back = np.clip((-z - 35) / 60, 0, 1)
        side = np.clip((abs(x) - 38) / 32, 0, 1)
        return bend + np.sign(x) * (0.12 - 0.35 * back * (1 - side)), -0.05 - 0.50 * side - 1.7 * back, -1.0 + 0.95 * back
    # Sides first, then the crown over them, then the front over that.
    for a, e, long, wide, thick, high in ((74, 24, 92, 12, 5, 5), (66, 34, 104, 13, 6, 6), (56, 45, 118, 14, 7, 8)):
        for s in (1, -1):
            bend = s * 0.04
            m.piece(grow(scalp, scalp.at(s * a, e, 2), flow, long, (2, high, high + 1, high, 3), 8), wide, thick)
    for a, long, wide, high, bend in ((-42, 196, 15, 11, 0.05), (40, 200, 15, 12, -0.02), (-25, 214, 16, 14, 0.10), (23, 216, 16, 14, 0.04), (-9, 226, 16, 17, 0.12), (7, 222, 15, 16, 0.08)):
        m.piece(grow(scalp, scalp.at(a, edge(a) + 1, 1), flow, long, (1.5, high, high, high * 0.75, 8, 7), 12), wide, 9.5, shape=((0, 0.18, 0.75, 1), (0.6, 1.0, 1.0, 0.15)))
    for a, long, wide in ((112, 62, 11), (-114, 60, 11), (130, 74, 13), (-131, 78, 13), (150, 80, 14), (-149, 74, 14), (171, 84, 14), (-168, 78, 14)):
        m.piece(grow(scalp, scalp.at(a, 24, 5), lambda p, t: (-0.10 * np.sign(p[0]), -1, 0.02), long, (6, 9, 10, 9, 7), 7), wide, 7.5)
    m.into(piece, who["hair"], 4200)


def tied_back(piece, who, scalp, rng):
    """Parted in the middle and drawn up to a tail high behind, with a broad lock left to frame each side of the face."""
    edge = lambda a: np.interp(np.abs(a), (0, 16, 32, 48, 62, 76, 88, 98, 112, 130, 180), (48, 47, 42, 33, 23, 14, 18, 22, 6, -12, -18))  # noqa: E731
    m = Mass(scalp, (-106, -160, -196), (106, 236, 104))
    m.layer(lambda a, e, x, y, z: np.interp(e, (0, 30, 60, 90), (4.5, 7.0, 10.0, 12.0)) - 4.5 * np.exp(-(x / 2.6) ** 2) * (z > -40), over_the_line(edge))
    knot = np.array((0, 158, -100.0))

    def flow(p, t):
        aim = knot - p
        return aim / np.linalg.norm(aim)
    for a, e, wide, high in ((84, 16, 12, 7), (68, 24, 14, 9), (52, 36, 16, 11), (34, 47, 17, 13), (104, 16, 12, 6), (122, -2, 12, 6), (142, -10, 13, 6), (163, -14, 13, 6)):
        for s in (1, -1):
            root = scalp.at(s * a, e, 2)
            m.piece(grow(scalp, root, flow, np.linalg.norm(knot - root) * 1.02, (2, high, high + 1, high, high * 0.8), 7), wide, 6.0, shape=((0, 0.25, 0.7, 1), (0.6, 1.0, 0.8, 0.45)))
    # The locks that frame the face: from the parting, out over the temple, and down before the ear.
    for s in (1, -1):
        for start, up, long, wide, thick in ((16, 64, 178, 15, 8.5), (7, 58, 200, 16, 8.0)):
            def falls(p, t, s=s):
                out = np.clip((60 - abs(p[0])) / 22, 0, 1)
                return s * (out - 0.16 * (t > 0.7)), -0.55 * out - (1 - out), -0.22 * out + 0.10 * (1 - out)
            m.piece(grow(scalp, scalp.at(s * start, up, 4), falls, long, (5, 13, 14, 13, 11, 8), 11), wide, thick, shape=((0, 0.2, 0.55, 0.8, 1), (0.6, 1.0, 0.92, 0.55, 0.08)))
    # The knot and its tail, thrown up and over.
    m.clay.add(Ball(mm(knot + (0, 6, -8)), np.array((15, 14, 16)) * 0.001), 0.003)
    for x, side, long, wide in ((0, 0, 1.0, 13), (-9, -10, 0.86, 12), (9, 12, 0.92, 12), (-4, -4, 0.70, 11), (5, 5, 0.62, 11)):
        path = [knot + (x * 0.4, 6, -8), knot + (x, 27, -26), knot + (x * 1.3, 24, -50), knot + (x * 1.4 + side * 0.4, -12, -68 + abs(x)), knot + (x * 1.3 + side * 0.8, -72 * long, -70 + abs(x)), knot + (x + side, -136 * long, -60), knot + (x * 0.4 + side * 1.2, -196 * long, -44)]
        fine = np.linspace(0, 6, 13)
        path = np.stack([np.interp(fine, range(7), np.array(path)[:, k]) for k in range(3)], 1)
        m.piece(path, wide, 9.0, 1.5, ((0, 0.2, 0.6, 1), (0.6, 1.0, 0.85, 0.08)), (0, 0.3, -1))
    m.into(piece, who["hair"], 5200)
    hoop = [mm(knot + (np.cos(t) * 14.5, 9 + np.sin(t) * 13, -11 + np.sin(t) * 6)) for t in np.arange(10) * np.pi / 5]
    piece.add(*rod(hoop, 0.0032, 5, True), "Leather", "head")


# ------------------------------------------------------------------ Beard and brows

def full_beard(piece, who, scalp, rng):
    """Close at the ears, broad along the jaw, and coming to a point under the chin; the moustache sweeps over the corners of the mouth."""
    m = Mass(scalp, (-92, -86, -40), (92, 90, 118))
    top = lambda x: np.interp(np.abs(x), (0, 12, 22, 30, 38, 48, 56, 62, 80), (14, 15, 20, 27, 32, 38, 50, 84, 94))  # noqa: E731
    m.layer(lambda a, e, x, y, z: np.interp(y, (-20, 10, 40, 75), (9.0, 7.5, 5.0, 2.5)),
            lambda a, e, x, y, z, far: np.maximum(np.maximum(y - top(x), -10 - z + 0.9 * np.clip(24 - y, 0, 60)), -20 - y))
    for s in (1, -1):
        for x, y, to, wide, high in ((58, 46, (52, -14), 12, 5), (55, 34, (44, -27), 14, 6), (46, 26, (33, -39), 14, 7), (35, 18, (21, -50), 14, 8)):
            a = scalp.on((s * x, y, 60 - x * 0.75), high * 0.6)
            b = scalp.on((s * (x * 0.55 + to[0] * 0.45), 2, 66 - x * 0.72), high)
            end = np.array((s * to[0], to[1], b[2] + 1 - 0.03 * x))
            path = [a, (a + b) / 2 + scalp.out((a + b) / 2) * 3, b, (b + end) / 2 + (0, 0, 3), end]
            m.piece(path, wide, 8.0, 2.0, ((0, 0.25, 0.7, 1), (0.5, 1.0, 0.95, 0.25)))
    chin = scalp.on((0, 8, 90), 3)
    for x, long, wide in ((-11, 60, 13), (11, 62, 13), (0, 74, 14)):
        m.piece([chin + (x * 0.5, 3, -4), chin + (x, -12, 3), chin + (x, -30, 3), chin + (x * 0.7, -long * 0.75, -1), chin + (x * 0.3, -long, -6)], wide, 11.0, 1.8, ((0, 0.25, 0.7, 1), (0.6, 1.0, 0.9, 0.2)))
    m.cut((0, 24.5, 78), (21.5, 9.2, 30))
    for s in (1, -1):
        path = [scalp.on((s * x, y, 80 - x * 0.5), up) for x, y, up in ((1.5, 38.5, 1.5), (9, 38, 3.5), (18, 34.5, 4.0), (26, 27.5, 4.5), (31, 18, 5.0), (33, 8, 6.0))]
        m.piece(path, 6.6, 5.6, 1.0, ((0, 0.25, 0.6, 1), (0.6, 1.0, 0.95, 0.15)))
    m.into(piece, who["hair"], 3000)


def brows(piece, who, scalp, rng, put):
    """Each a solid wedge: heavy at the nose, rising outward, then turning down to a point."""
    line = np.array(who.get("brow_line", ((10, 97), (25, 101), (41, 103), (54, 97))), float)
    tall, thick = who.get("brow_tall", 9.0), who.get("brow_thick", 4.5)
    n = 13
    for s in (1, -1):
        points = []
        for i in range(n):
            t = i / (n - 1)
            x, y = (np.interp(t, np.linspace(0, 1, len(line)), line[:, k]) for k in (0, 1))
            h = tall * np.interp(t, (0, 0.10, 0.45, 0.75, 1), (0.72, 1.0, 0.92, 0.66, 0.10)) / 2
            d = thick * np.interp(t, (0, 0.10, 0.6, 1), (0.7, 1.0, 0.85, 0.25))
            for up, deep in ((-1, -3.0), (-0.95, 1.0 + d * 0.7), (-0.5, 1.8 + d * 0.9), (0.0, 1.8 + d), (0.55, 1.6 + d * 0.8), (1, 1.0 + d * 0.35), (1, -3.0)):
                points.append(scalp.on((s * x, y + up * h, 62 - 0.012 * x * x), deep))
        faces = [(i * 7 + k, i * 7 + (k + 1) % 7, i * 7 + 7 + (k + 1) % 7, i * 7 + 7 + k) for i in range(n - 1) for k in range(7)]
        faces += [tuple(range(7)), tuple(range(7 * n - 1, 7 * n - 8, -1))]
        p, f = outward(np.array(points), faces)
        put(mm(p), f)


def combed(m, scalp, aim, spread, deep):
    """Cuts shallow furrows between locks, all running the way the hair is drawn. aim gives, for each place, which lock it is in (whole numbers are the furrows)."""
    _, p = m.clay.points()
    x, y, z = p[0] * 1000, (p[1] - 1.6) * 1000, p[2] * 1000
    lock = aim(x, y, z) * spread
    lock = lock + 0.30 * noise(np.stack([lock * 1.0, y * 0.02, z * 0.02], -1), 1.7, 5)
    away = np.abs(lock - np.round(lock))
    m.clay.d += (deep(x, y, z) * np.exp(-(away / 0.17) ** 2) * 0.001).astype(np.float32)


def edge_of(style):
    """How many degrees up the hair begins, for each direction round the head."""
    rows = {"crop": ((0, 14, 30, 42, 54, 66, 76, 86, 96, 108, 122, 150, 180), (43, 44, 46, 43, 34, 22, 4, -4, 14, 10, -12, -26, -29)),
            "tied": ((0, 16, 32, 46, 58, 68, 78, 88, 98, 112, 130, 180), (45, 45, 42, 35, 25, 13, 6, 7, 14, -2, -17, -22))}[style]
    a, e = np.arange(0, 181, 2.0), None
    e = np.interp(a, *rows)
    for _ in range(14):
        e[1:-1] = e[:-2] * 0.25 + e[1:-1] * 0.5 + e[2:] * 0.25
    return lambda round_: np.interp(np.abs(round_), a, e)


KNOT = np.array((0, 92, -112.0))


def locks(style, x, y, z):
    """Which lock each place on the head belongs to, counted across the way the hair lies."""
    return np.degrees(np.arctan2(x, np.maximum(y - 60, 1))) / 10 if style == "crop" else np.degrees(np.arctan2(x, y - KNOT[1])) / 15


def short_beard_edge(who):
    """Under nought where a trimmed beard grows, over it (in millimetres) where it does not."""
    m_ = who.get("mouth_y", 19.0)
    chin = who.get("beard") == "goatee"

    def beyond(x, y, z):
        x = np.abs(x)
        top = np.interp(x, (0, 14, 22, 28, 34, 44, 54, 60, 66, 80), (m_ - 10, m_ - 9, m_ - 4, m_ + 6, m_ + 7, m_ + 11, m_ + 20, m_ + 38, m_ + 62, m_ + 70))
        jaw = np.maximum(np.maximum(y - top, -19 - z + 0.75 * np.clip(26 - y, 0, 60)), -24 - y)
        if chin:
            jaw = np.maximum(jaw, x - np.interp(y, (-20, 0, m_ - 8, m_ + 4), (15, 20, 24, 33)))
        lip = np.maximum(np.maximum(y - (m_ + 17.0 - x * 0.24), (m_ + 7.8 - 0.0050 * x * x - np.clip(x - 20, 0, 12) * 2.2) - y), x - 31)
        k = 5.0
        both = np.minimum(jaw, np.maximum(lip, 20 - z))
        h = np.maximum(k - np.abs(jaw - lip), 0) / k
        return both - h * h * k * 0.25
    return beyond


def cropped(piece, who, scalp, rng):
    """Short, brushed back from the brow: close at the sides and a little longer on top."""
    m = Mass(scalp, (-104, -70, -150), (104, 222, 100))
    edge = edge_of("crop")
    m.layer(lambda a, e, x, y, z: np.interp(e, (-20, 10, 35, 60, 90), (2.4, 3.2, 5.5, 8.5, 9.0)) * K_ease(-1, 24, e - edge(a)) ** 0.7 - 0.3, over_the_line(edge))
    combed(m, scalp, lambda x, y, z: locks("crop", x, y, z), 1.0, lambda x, y, z: 0.9 * K_ease(125, 160, y) * K_ease(60, 30, z))
    m.into(piece, who["hair"], 2600)


def drawn_back(piece, who, scalp, rng):
    """Combed straight back from the face, close to the head, into a knot low behind."""
    m = Mass(scalp, (-104, -70, -176), (104, 222, 100))
    edge = edge_of("tied")
    m.layer(lambda a, e, x, y, z: np.interp(e, (-20, 30, 60, 90), (4.0, 5.0, 6.5, 7.0)) * K_ease(-1, 18, e - edge(a)) ** 0.7 - 0.3, over_the_line(edge))
    knot = KNOT
    # Every lock runs to the knot, so they are told apart by their direction from it.
    combed(m, scalp, lambda x, y, z: locks("tied", x, y, z), 1.0, lambda x, y, z: 1.0 * K_ease(-122, -60, z) * K_ease(35, 0, z))
    m.clay.add(Ball(mm(knot + (0, 0, -12)), np.array((23, 22, 17)) * 0.001), 0.004)
    for turn in (0.4, 1.7, 3.0, 4.2, 5.4):
        path = [knot + (np.cos(turn + t) * (5 + 15 * t / 2.2), np.sin(turn + t) * (5 + 14 * t / 2.2), -30 + 15 * t / 2.2) for t in np.linspace(0, 2.2, 7)]
        m.piece(path, 7.5, 5.5, 1.0, ((0, 0.3, 0.8, 1), (0.5, 1.0, 1.0, 0.7)), (0, 0, -1))
    m.into(piece, who["hair"], 3600)


def short_beard(piece, who, scalp, rng):
    """Trimmed close along the jaw and round the mouth, a little fuller at the chin."""
    m = Mass(scalp, (-92, -70, -40), (92, 100, 112))
    m_, edge = who.get("mouth_y", 19.0), short_beard_edge(who)
    beyond = lambda a, e, x, y, z, far: edge(x, y, z)  # noqa: E731
    m.layer(lambda a, e, x, y, z: -0.3 + K_ease(1.0, -11, edge(x, y, z)) * K_ease(-12, 14, z) ** 0.5 * (2.6 + 4.4 * np.exp(-(x / 24) ** 2 - ((y + 10) / 17) ** 2) + 2.6 * np.exp(-((np.abs(x) - 10) / 13) ** 2 - ((y - m_ - 11) / 7) ** 2)), beyond)
    combed(m, scalp, lambda x, y, z: np.arctan2(x, z + 10) * 57.3 / 11 + 0.5, 1.0, lambda x, y, z: 0.4 * K_ease(-2, -9, edge(x, y, z)))
    m.into(piece, who["hair"], 2200)


def drooping(m, scalp, m_, wide, long):
    """A heavy moustache, parted in the middle and falling past the corners of the mouth."""
    for s in (1, -1):
        path = [scalp.on((s * x, m_ + y, 84 - x * 0.5), up) for x, y, up in ((1.0, 12.5, 1.5), (9, 12.5, 3.2), (18, 9.5, 3.6), (26, 3.0, 3.6), (30, -6 - long * 0.3, 3.6), (30, -10 - long, 3.0))]
        m.piece(path, wide, wide * 0.72, 1.2, ((0, 0.25, 0.6, 1), (0.6, 1.0, 0.95, 0.2)))


def long_beard(piece, who, scalp, rng):
    """Uncut: thick along the jaw, falling from the chin in heavy locks, under a drooping moustache."""
    m = Mass(scalp, (-94, -104, -44), (94, 100, 124))
    m_, edge = who.get("mouth_y", 19.0), short_beard_edge(who)
    m.layer(lambda a, e, x, y, z: -0.3 + K_ease(1.0, -11, edge(x, y, z)) * K_ease(-12, 14, z) ** 0.5 * (4.6 + 6.0 * np.exp(-(x / 30) ** 2 - ((y + 10) / 20) ** 2)), lambda a, e, x, y, z, far: edge(x, y, z))
    for s in (1, -1):
        for x, y, to, wide in ((52, 20, (43, -28), 12), (43, 10, (31, -42), 13), (31, 2, (19, -53), 13)):
            a = scalp.on((s * x, y, 62 - x * 0.75), 3)
            b = scalp.on((s * (x * 0.6 + to[0] * 0.4), -8, 68 - x * 0.72), 5)
            end = np.array((s * to[0], to[1], b[2] - 4))
            m.piece([a, (a + b) / 2 + scalp.out((a + b) / 2) * 2, b, (b + end) / 2 + (0, 0, 2), end], wide + rng.uniform(-1, 1), 8.0, 2.0, ((0, 0.25, 0.7, 1), (0.5, 1.0, 0.95, 0.15)))
    chin = scalp.on((0, -14, 84), 0)
    for x, long, wide in ((-13, 48, 11), (12, 52, 11), (-3, 62, 12), (5, 56, 9)):
        m.piece([chin + (x * 0.5, 4, -5), chin + (x, -8, -1), chin + (x, -20, -1), chin + (x * 0.8, -long * 0.6, -4), chin + (x * 0.5, 12 - long, -10)], wide, 8.0, 1.4, ((0, 0.25, 0.7, 1), (0.6, 1.0, 0.85, 0.12)))
    drooping(m, scalp, m_, 7.5, 8)
    combed(m, scalp, lambda x, y, z: np.arctan2(x, z + 10) * 57.3 / 8 + 0.5, 1.0, lambda x, y, z: 0.9 * K_ease(-2, -9, edge(x, y, z)))
    m.into(piece, who["hair"], 2800)


def goatee(piece, who, scalp, rng):
    """A drooping moustache and a blunt tuft on the chin; the cheeks are only unshaven."""
    m = Mass(scalp, (-60, -80, 10), (60, 80, 124))
    m_, edge = who.get("mouth_y", 19.0), short_beard_edge(who)
    m.layer(lambda a, e, x, y, z: -0.3 + K_ease(1.0, -8, edge(x, y, z)) * 5.0, lambda a, e, x, y, z, far: edge(x, y, z))
    chin = scalp.on((0, -10, 86), 0)
    for x, long, wide in ((-7, 25, 9), (7, 27, 9), (0, 33, 10)):
        m.piece([chin + (x * 0.6, 5, -4), chin + (x, -4, 0), chin + (x * 0.8, -long * 0.6, -1), chin + (x * 0.4, 6 - long, -5)], wide, 6.5, 1.4, ((0, 0.25, 0.7, 1), (0.6, 1.0, 0.9, 0.3)))
    drooping(m, scalp, m_, 8.0, 12)
    combed(m, scalp, lambda x, y, z: x / 5.0 + 0.5, 1.0, lambda x, y, z: 0.7 * K_ease(-2, -7, edge(x, y, z)))
    m.into(piece, who["hair"], 1800)


def moustache(piece, who, scalp, rng):
    """A full moustache and nothing else."""
    m = Mass(scalp, (-60, -80, 10), (60, 80, 124))
    m.clay.d[:] = 0.02
    drooping(m, scalp, who.get("mouth_y", 19.0), 9.0, 2)
    combed(m, scalp, lambda x, y, z: x / 5.0 + 0.5, 1.0, lambda x, y, z: 0 * x + 0.5)
    m.into(piece, who["hair"], 1100)


def roughly_cropped(piece, who, scalp, rng):
    """Hacked short with a knife: thick uneven locks thrown forward and to one side over the brow."""
    m = Mass(scalp, (-110, -70, -150), (110, 226, 112))
    edge = edge_of("crop")
    m.layer(lambda a, e, x, y, z: np.interp(e, (-20, 10, 35, 60, 90), (3.0, 4.2, 6.0, 7.5, 8.0)) * K_ease(-1, 20, e - edge(a)) ** 0.7 - 0.3, over_the_line(edge))
    r = lambda a, e, up: scalp.at(a, e, up)  # noqa: E731
    for row, (start, long, count) in enumerate(((84, 40, 11), (68, 32, 17), (54, 22, 20))):
        for i in range(count):
            a = (i + 0.5 * (row % 2)) / count * 360 - 180 + rng.uniform(-7, 7)
            front = np.exp(-(a / 70) ** 2)
            fall = long * rng.uniform(0.75, 1.1) * (1 - 0.15 * front)
            path = [r(a + 14 * t * front, start - fall * t, 5.0 + 4.5 * np.sin(np.pi * min(t * 1.05, 1)) * (0.6 + 0.4 * front)) for t in (0, 0.33, 0.66, 1)]
            m.piece(path, rng.uniform(7.5, 11), 5.0, 0.8, ((0, 0.22, 0.62, 1), (0.55, 1.0, 0.82, 0.10)))
    m.into(piece, who["hair"], 3600)


def loosely_tied(piece, who, scalp, rng):
    """Drawn back into a knot, with locks that have worked free at the temples and nape."""
    drawn_back(piece, who, scalp, rng)
    m = Mass(scalp, (-110, -70, -150), (110, 222, 112))
    m.clay.d[:] = 0.02
    for a, e, long, by, wide in ((26, 46, 50, 34, 3.2), (31, 45, 64, 33, 2.6), (44, 36, 40, 22, 2.6), (-24, 46, 60, -38, 3.2), (-38, 41, 46, -26, 2.8)):
        path = [scalp.at(a + by * t, e + 10 - long * t, 3.2 + 3.4 * np.sin(np.pi * t)) for t in (0, 0.25, 0.5, 0.75, 1)]
        m.piece(path, wide, 2.2, 0.5, ((0, 0.22, 0.62, 1), (0.6, 1.0, 0.8, 0.12)))
    m.into(piece, who["hair"], 700)


def K_ease(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


STYLES = {"back": combed_back, "tail": tied_back, "crop": cropped, "tied": drawn_back, "rough": roughly_cropped, "loose": loosely_tied}
BEARDS = {"full": full_beard, "short": short_beard, "long": long_beard, "goatee": goatee, "moustache": moustache}
