"""Tools for modelling DEEPFALL's own people in code (0.12.3). Run by people.py, inside Blender.

Everything is written in the game's directions: x to the right, y up, z forward, in metres.
Soft things (bodies, cloth) are sculpted as a distance field, given a skin, then cut down to facets.
"""
import bpy
import numpy as np

FAR = 9.0


class Clay:
    """A box of space holding, at each point, the distance to a surface: below nought is inside."""

    def __init__(self, low, high, cell):
        self.low, self.cell = np.array(low, float), cell
        self.size = np.ceil((np.array(high, float) - self.low) / cell).astype(int) + 1
        self.d = np.full(self.size, FAR, np.float32)

    def copy(self):
        other = object.__new__(Clay)
        other.low, other.cell, other.size, other.d = self.low, self.cell, self.size, self.d.copy()
        return other

    def points(self, low=None, high=None):
        a = np.zeros(3, int) if low is None else np.clip(np.floor((np.array(low) - self.low) / self.cell).astype(int), 0, self.size - 1)
        b = self.size if high is None else np.clip(np.ceil((np.array(high) - self.low) / self.cell).astype(int) + 1, a + 1, self.size)
        at = tuple(slice(i, j) for i, j in zip(a, b))
        axes = [self.low[i] + np.arange(a[i], b[i], dtype=np.float32) * self.cell for i in range(3)]
        return at, np.meshgrid(*axes, indexing="ij")

    def add(self, shape, blend=0.02):
        at, p = self.points(shape.low - blend * 2 - 0.03, shape.high + blend * 2 + 0.03)
        self.d[at] = soft_min(self.d[at], shape(*p).astype(np.float32), blend)
        return self

    def cut(self, shape, blend=0.004):
        at, p = self.points(shape.low - blend * 2 - 0.03, shape.high + blend * 2 + 0.03)
        self.d[at] = -soft_min(-self.d[at], shape(*p).astype(np.float32), blend)
        return self


def soft_min(a, b, k):
    if k <= 0:
        return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * 0.25


class Limb:
    """A tapering round limb from one place to another; flat squashes it along one direction."""

    def __init__(self, a, b, ra, rb, flat=None, by=1.0):
        self.a, self.b, self.ra, self.rb = np.array(a, float), np.array(b, float), ra, rb
        self.flat, self.by = None if flat is None else np.array(flat, float) / np.linalg.norm(flat), by
        r = max(ra, rb) * max(1, by)
        self.low, self.high = np.minimum(self.a, self.b) - r, np.maximum(self.a, self.b) + r

    def __call__(self, x, y, z):
        ab = self.b - self.a
        px, py, pz = x - self.a[0], y - self.a[1], z - self.a[2]
        t = np.clip((px * ab[0] + py * ab[1] + pz * ab[2]) / max(ab @ ab, 1e-9), 0, 1)
        qx, qy, qz = px - t * ab[0], py - t * ab[1], pz - t * ab[2]
        if self.flat is not None:
            n = self.flat
            along = (qx * n[0] + qy * n[1] + qz * n[2]) * (1 / self.by - 1)
            qx, qy, qz = qx + along * n[0], qy + along * n[1], qz + along * n[2]
        return (np.sqrt(qx * qx + qy * qy + qz * qz) - (self.ra + (self.rb - self.ra) * t)) * min(1, self.by)


class Ball:
    def __init__(self, at, r, turn=None):
        self.at, self.r = np.array(at, float), np.broadcast_to(np.array(r, float), 3)
        self.turn = turn
        reach = self.r if turn is None else np.full(3, self.r.max())
        self.low, self.high = self.at - reach, self.at + reach

    def __call__(self, x, y, z):
        p = [x - self.at[0], y - self.at[1], z - self.at[2]]
        if self.turn is not None:
            p = [sum(self.turn[j][i] * p[j] for j in range(3)) for i in range(3)]
        k0 = np.sqrt(sum((p[i] / self.r[i]) ** 2 for i in range(3)))
        k1 = np.sqrt(sum((p[i] / self.r[i] ** 2) ** 2 for i in range(3)))
        return np.where(k1 > 1e-6, k0 * (k0 - 1) / np.maximum(k1, 1e-6), -self.r.min())


class Trunk:
    """A stack of ovals up the body: rows of (height, half width, reach forward, reach back)."""

    def __init__(self, rows, z=0.0, square=2.3):
        self.rows, self.z, self.square = np.array(rows, float), z, square
        w, f, b = self.rows[:, 1].max(), self.rows[:, 2].max(), self.rows[:, 3].max()
        self.low, self.high = np.array([-w, self.rows[0, 0], z - b]), np.array([w, self.rows[-1, 0], z + f])

    def __call__(self, x, y, z):
        ys = self.rows[:, 0]
        w, f, b = (smooth_rows(y, ys, self.rows[:, i]) for i in (1, 2, 3))
        dz = z - self.z
        h = np.where(dz > 0, f, b)
        n = self.square
        around = (np.abs(x / w) ** n + np.abs(dz / h) ** n) ** (1 / n)
        side = (around - 1) * np.minimum(w, h)
        ends = np.maximum(ys[0] - y, y - ys[-1])
        return np.maximum(side, ends)


def smooth_rows(y, ys, vs):
    i = np.clip(np.searchsorted(ys, y) - 1, 0, len(ys) - 2)
    t = np.clip((y - ys[i]) / (ys[i + 1] - ys[i]), 0, 1)
    t = t * t * (3 - 2 * t) * 0.6 + t * 0.4
    return vs[i] + (vs[i + 1] - vs[i]) * t


def skin(clay):
    """Surface nets: one point in each cell the surface passes through, joined up."""
    d = clay.d
    inside = d < 0
    corners = np.zeros(tuple(np.array(d.shape) - 1), int)
    for i in range(8):
        corners += inside[tuple(slice(i >> a & 1, d.shape[a] - 1 + (i >> a & 1)) for a in range(3))]
    cells = np.argwhere((corners > 0) & (corners < 8))
    index = np.full(corners.shape, -1, int)
    index[tuple(cells.T)] = np.arange(len(cells))
    total, count = np.zeros((len(cells), 3)), np.zeros(len(cells))
    for i in range(8):
        for axis in range(3):
            if i >> axis & 1:
                continue
            a = np.array([i & 1, i >> 1 & 1, i >> 2 & 1])
            b = a.copy()
            b[axis] = 1
            da, db = d[tuple((cells + a).T)], d[tuple((cells + b).T)]
            hit = (da < 0) != (db < 0)
            t = da[hit] / (da[hit] - db[hit])
            total[hit] += a + (b - a) * t[:, None]
            count[hit] += 1
    points = clay.low + (cells + total / count[:, None]) * clay.cell
    faces = []
    for axis in range(3):
        u, v = (axis + 1) % 3, (axis + 2) % 3
        lo = [slice(None)] * 3
        hi = [slice(None)] * 3
        lo[axis], hi[axis] = slice(0, -1), slice(1, None)
        a, b = inside[tuple(lo)], inside[tuple(hi)]
        edges = np.argwhere(a != b)
        edges = edges[(edges[:, u] > 0) & (edges[:, v] > 0) & (edges[:, u] < d.shape[u] - 1) & (edges[:, v] < d.shape[v] - 1)]
        du, dv = np.eye(3, dtype=int)[u], np.eye(3, dtype=int)[v]
        quad = np.stack([index[tuple((edges - du * i - dv * j).T)] for i, j in ((1, 1), (0, 1), (0, 0), (1, 0))], 1)
        out = a[tuple(edges.T)]
        faces.append(np.where(out[:, None], quad, quad[:, ::-1]))
    return points, np.concatenate(faces)


def noise(p, size, seed=0):
    """Smooth random numbers from -1 to 1."""
    q = np.asarray(p, float) / size
    i = np.floor(q).astype(int)
    f = q - i
    f = f * f * (3 - 2 * f)
    total = 0
    for c in range(8):
        o = np.array([c & 1, c >> 1 & 1, c >> 2 & 1])
        n = ((i[..., 0] + o[0]) * 374761393 + (i[..., 1] + o[1]) * 668265263 + (i[..., 2] + o[2]) * 1274126177 + seed * 974634777) & 0xFFFFFFFF
        n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF
        value = ((n ^ (n >> 16)) & 0xFFFF) / 32767.5 - 1
        total = total + value * np.prod(np.where(o, f, 1 - f), -1)
    return total


def facets(points, faces, count, regions=(), name="part"):
    """
    Cuts a fine skin down to about so many facets. regions are (which points, how many facets) for places that need more
    or fewer than the rest; the count is for what is left over.
    """
    points = np.asarray(points, float)
    faces = [tuple(int(i) for i in f) for f in faces]
    left = np.ones(len(points), bool)
    masks = []
    for which, many in regions:
        mask = which(points) & left
        left &= ~mask
        masks.append((which, many))
    for i, (which, many) in enumerate(masks + [(None, count)]):
        inside = which(points) if which is not None else ~np.any([w(points) for w, _ in masks], 0) if masks else np.ones(len(points), bool)
        for w, _ in masks[:i]:
            inside &= ~w(points) if which is not None else True
        sizes = np.array([len(f) - 2 for f in faces])
        among = sizes[[inside[list(f)].all() for f in faces]].sum()
        if among > many:
            points, faces = collapse(points, faces, 1 - (among - many) / sizes.sum(), inside, name)
    return points, faces


def collapse(points, faces, ratio, inside, name):
    mesh = bpy.data.meshes.new(name)
    # The game's directions are a mirror image of Blender's, so faces are turned over on the way in and out.
    mesh.from_pydata([(p[0], p[2], p[1]) for p in points], [], [f[::-1] for f in faces])
    thing = bpy.data.objects.new(name, mesh)
    bpy.context.scene.collection.objects.link(thing)
    cut = thing.modifiers.new("cut", "DECIMATE")
    cut.ratio = ratio
    cut.use_collapse_triangulate = True
    if not inside.all():
        group = thing.vertex_groups.new(name="here")
        group.add([int(i) for i in np.nonzero(inside)[0]], 1.0, "REPLACE")
        cut.vertex_group = "here"
        cut.vertex_group_factor = 1000.0
    made = thing.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    out = np.array([(v.co.x, v.co.z, v.co.y) for v in made.vertices])
    tris = [tuple(p.vertices)[::-1] for p in made.polygons]
    bpy.data.objects.remove(thing)
    return out, tris


def reach(clay, start, way, most=0.3):
    """How far out the surface is, going from inside in a direction (rows of starts and ways)."""
    start, way = np.broadcast_arrays(np.asarray(start, float), np.asarray(way, float))
    steps = np.arange(0, most, clay.cell * 0.5)
    at = start[..., None, :] + way[..., None, :] * steps[:, None]
    q = np.clip((at - clay.low) / clay.cell, 0, clay.size - 1.001)
    i = q.astype(int)
    f = q - i
    d = 0
    for c in range(8):
        o = np.array([c & 1, c >> 1 & 1, c >> 2 & 1])
        d = d + clay.d[tuple(np.moveaxis(i + o, -1, 0))] * np.prod(np.where(o, f, 1 - f), -1)
    inside = d < 0
    last = np.where(inside.any(-1), len(steps) - 1 - np.argmax(inside[..., ::-1], -1), 0)
    return steps[last]


def cloth(points, faces, edge, thick=0.004, fine=0.012):
    """
    Cloth from a solid shape: kept where edge(points) is below nought, with a torn hem where it crosses, then given a thickness.
    """
    points, faces = np.asarray(points, float), [tuple(f) for f in faces]
    for _ in range(2):
        far = edge(points)
        mids, made, extra = {}, [], []
        lengths = lambda f: max(np.linalg.norm(points[f[i]] - points[f[(i + 1) % 3]]) for i in range(3))
        chosen = {i for i, f in enumerate(faces) if np.abs(far[list(f)]).min() < fine and lengths(f) > 0.018}

        def mid(a, b):
            key = (min(a, b), max(a, b))
            if key not in mids:
                mids[key] = len(points) + len(extra)
                extra.append((points[a] + points[b]) / 2)
            return mids[key]

        for i in chosen:
            for k in range(3):
                mid(faces[i][k], faces[i][(k + 1) % 3])
        for f in faces:
            m = [mids.get((min(f[k], f[(k + 1) % 3]), max(f[k], f[(k + 1) % 3]))) for k in range(3)]
            split = [k for k in range(3) if m[k] is not None]
            a, b, c = f
            if len(split) == 3:
                made += [(a, m[0], m[2]), (m[0], b, m[1]), (m[2], m[1], c), (m[0], m[1], m[2])]
            elif not split:
                made.append(f)
            else:
                ring = [q for k in range(3) for q in ((f[k], m[k]) if m[k] is not None else (f[k],))]
                start = next(i for i, q in enumerate(ring) if q in m)
                ring = ring[start:] + ring[:start]
                made += [(ring[0], ring[i], ring[i + 1]) for i in range(1, len(ring) - 1)]
        points, faces = np.concatenate([points, np.array(extra).reshape(-1, 3)]), made
    far = edge(points)
    points, cuts, kept = points.tolist(), {}, []

    def cross(a, b):
        key = (min(a, b), max(a, b))
        if key not in cuts:
            t = far[a] / (far[a] - far[b])
            cuts[key] = len(points)
            points.append([points[a][k] + (points[b][k] - points[a][k]) * t for k in range(3)])
        return cuts[key]

    for f in faces:
        ring = []
        for k in range(3):
            a, b = f[k], f[(k + 1) % 3]
            if far[a] < 0:
                ring.append(a)
            if (far[a] < 0) != (far[b] < 0):
                ring.append(cross(a, b))
        kept += [(ring[0], ring[i], ring[i + 1]) for i in range(1, len(ring) - 1)]
    used = sorted({i for f in kept for i in f})
    place = {k: n for n, k in enumerate(used)}
    points = np.array(points)[used]
    kept = [tuple(place[i] for i in f) for f in kept]
    normals = np.zeros_like(points)
    for f in kept:
        n = np.cross(points[f[1]] - points[f[0]], points[f[2]] - points[f[0]])
        for i in f:
            normals[i] += n
    normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-12)
    n, edges = len(points), {}
    for f in kept:
        for a, b in zip(f, f[1:] + f[:1]):
            if (b, a) in edges:
                del edges[b, a]
            else:
                edges[a, b] = True
    faces = kept + [tuple(n + i for i in f[::-1]) for f in kept] + [(b, a, n + a, n + b) for a, b in edges]
    return np.concatenate([points, points - normals * thick]), faces


def sheet(outer, inner, wrap=False, holes=None):
    """A plate from a grid of outside points and one of inside points, with its rims closed. holes marks squares left out."""
    outer, inner = np.asarray(outer, float), np.asarray(inner, float)
    rows, cols = outer.shape[:2]
    across = cols if wrap else cols - 1
    there = np.ones((rows - 1, across), bool) if holes is None else np.logical_not(holes)
    points = np.concatenate([outer.reshape(-1, 3), inner.reshape(-1, 3)])
    n, faces, edges = rows * cols, [], {}
    for r in range(rows - 1):
        for c in range(across):
            if there[r, c]:
                quad = (r * cols + c, r * cols + (c + 1) % cols, (r + 1) * cols + (c + 1) % cols, (r + 1) * cols + c)
                faces += [quad, tuple(n + i for i in quad[::-1])]
                for a, b in zip(quad, quad[1:] + quad[:1]):
                    if (b, a) in edges:
                        del edges[b, a]
                    else:
                        edges[a, b] = True
    faces += [(b, a, n + a, n + b) for a, b in edges]
    middle = inner.reshape(-1, 3).mean(0)
    a, b, c = (points[i] for i in faces[0][:3])
    return points, faces


def facing(points, faces, inside):
    """Turns a plate the right way out: its first face should look away from this place."""
    a, b, c = (np.asarray(points[i]) for i in faces[0][:3])
    # Clockwise from outside, as the game draws them.
    if np.dot(np.cross(b - a, c - a), a - inside) < 0:
        return points, [f[::-1] for f in faces]
    return points, faces


def rod(path, r, sides=5, closed=False, flat=1.0, up=(0, 1, 0)):
    """A thin bar along a line of points: trim, straps and cord."""
    path = np.asarray(path, float)
    n = len(path)
    points, faces = [], []
    for i in range(n):
        a = path[(i - 1) % n] if closed or i else path[0]
        b = path[(i + 1) % n] if closed or i < n - 1 else path[-1]
        way = (b - a) / max(np.linalg.norm(b - a), 1e-9)
        u = np.cross(way, up)
        u = u / np.linalg.norm(u) if np.linalg.norm(u) > 1e-3 else np.array((1.0, 0, 0))
        v = np.cross(u, way)
        for k in range(sides):
            t = (k + 0.5) * 2 * np.pi / sides
            points.append(path[i] + (u * np.cos(t) * flat + v * np.sin(t)) * r)
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        for k in range(sides):
            m = (k + 1) % sides
            faces.append((i * sides + k, i * sides + m, j * sides + m, j * sides + k))
    if not closed:
        faces += [tuple(range(sides))[::-1], tuple((n - 1) * sides + k for k in range(sides))]
    return points, faces


def stud(at, out, r, sides=6):
    """A rivet head standing on a surface."""
    out = np.asarray(out, float) / np.linalg.norm(out)
    u = np.cross(out, (0, 1, 0.13))
    u /= np.linalg.norm(u)
    v = np.cross(u, out)
    ring = [np.asarray(at) - out * r * 0.3 + (u * np.cos(t) + v * np.sin(t)) * r for t in np.arange(sides) * 2 * np.pi / sides]
    ring2 = [np.asarray(at) + out * r * 0.45 + (u * np.cos(t) + v * np.sin(t)) * r * 0.62 for t in np.arange(sides) * 2 * np.pi / sides]
    points = ring + ring2
    faces = [(i, (i + 1) % sides, sides + (i + 1) % sides, sides + i) for i in range(sides)] + [tuple(range(sides, 2 * sides))]
    return facing_out(points, faces, np.asarray(at) - out * r)


def facing_out(points, faces, middle):
    """Turns every face of a small round thing away from its middle."""
    points = np.asarray(points, float)
    made = []
    for f in faces:
        a, b, c = points[f[0]], points[f[1]], points[f[2]]
        made.append(f if np.dot(np.cross(b - a, c - a), points[list(f)].mean(0) - middle) > 0 else f[::-1])
    return points, made


def outward(points, faces):
    """Whether a thin tube of faces needs turning is settled by its volume."""
    p = np.asarray(points, float)
    volume = sum(np.dot(p[f[0]], np.cross(p[f[i]], p[f[i + 1]])) for f in faces for i in range(1, len(f) - 1))
    return points, faces if volume > 0 else [f[::-1] for f in faces]


class Piece:
    """A finished part: points, and faces each with the name of its painted surface."""

    def __init__(self, name):
        self.name, self.points, self.faces, self.weights = name, [], [], []

    def add(self, points, faces, surface, bone=None, weigh=None):
        first = len(self.points)
        points = np.asarray(points, float)
        self.points.extend(points.tolist())
        shares = weigh(points) if weigh is not None else [{bone: 1.0}] * len(points)
        self.weights.extend(shares)
        for i, f in enumerate(faces):
            s = surface[i] if isinstance(surface, (list, tuple)) else surface
            self.faces.append((tuple(first + int(k) for k in f), s))
        return self


def write(pieces, joints, path):
    with open(path, "w", newline="\n") as out:
        for name, (parent, at) in joints.items():
            out.write(f"joint {name} {parent or '-'} {at[0]:.5f} {at[1]:.5f} {at[2]:.5f}\n")
        for piece in pieces:
            out.write(f"piece {piece.name.replace(' ', '_')} {getattr(piece, 'shift', 0):.5f}\n")
            for p, w, spot in zip(piece.points, piece.weights, getattr(piece, "places", None) or [None] * len(piece.points)):
                most = sorted(w.items(), key=lambda s: -s[1])[:4]
                total = sum(s for _, s in most)
                out.write("v {:.5f} {:.5f} {:.5f} ".format(*p) + " ".join(f"{b}:{s / total:.3f}" for b, s in most) + (" @{:.5f},{:.5f}".format(*spot) if spot else "") + "\n")
            for name, to in getattr(piece, "moves", {}).items():
                for i, (a, b) in enumerate(zip(piece.points, to)):
                    d = np.subtract(b, a)
                    if np.abs(d).max() > 2e-5:
                        out.write(f"m {name} {i} " + "{:.5f} {:.5f} {:.5f}\n".format(*d))
            for f, s in piece.faces:
                out.write(f"f {s} " + " ".join(map(str, f)) + "\n")


# ------------------------------------------------------------------ Pictures, for checking

COLOURS = {
    "SkinPale": (0.55, 0.42, 0.35), "SkinDark": (0.13, 0.075, 0.05), "SkinOlive": (0.40, 0.28, 0.20), "Lips": (0.30, 0.17, 0.14), "LipsPale": (0.40, 0.22, 0.19), "LipsDark": (0.12, 0.055, 0.045),
    "HairGrey": (0.27, 0.26, 0.25), "HairRed": (0.30, 0.09, 0.03), "HairBlack": (0.018, 0.016, 0.016), "HairDark": (0.05, 0.03, 0.02),
    "Skin": (0.42, 0.33, 0.28), "Linen": (0.45, 0.42, 0.36), "Cloth": (0.17, 0.13, 0.1), "Hair": (0.07, 0.045, 0.03), "Eye": (0.6, 0.58, 0.52), "Iris": (0.03, 0.03, 0.035),
    "Steel": (0.36, 0.38, 0.42), "Honed": (0.6, 0.62, 0.65), "DarkIron": (0.13, 0.14, 0.16), "Brass": (0.45, 0.33, 0.14), "Silver": (0.6, 0.61, 0.64), "Gold": (0.6, 0.4, 0.12),
    "Leather": (0.2, 0.12, 0.07), "Cord": (0.27, 0.2, 0.13), "Mail": (0.22, 0.23, 0.25), "Wool": (0.08, 0.17, 0.18), "RedWool": (0.27, 0.05, 0.05), "Soot": (0.02, 0.02, 0.02),
}


def picture(pieces, shots, path, size=620, columns=4):
    """shots: (looking at, from which side in degrees, from how high, how wide a view)."""
    scene = bpy.context.scene
    for spare in [o for o in scene.objects if o.type in ("MESH", "LIGHT", "CAMERA")]:
        bpy.data.objects.remove(spare)
    scene.render.engine = "BLENDER_WORKBENCH"
    shade = scene.display.shading
    shade.light, shade.color_type, shade.show_cavity, shade.show_shadows = "STUDIO", "MATERIAL", True, True
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.view_settings.view_transform = "Standard"
    scene.world = scene.world or bpy.data.worlds.new("w")
    made = []
    for piece in pieces:
        mesh = bpy.data.meshes.new(piece.name)
        mesh.from_pydata([(p[0], p[2], p[1]) for p in piece.points], [], [f[::-1] for f, _ in piece.faces])
        names = sorted({s for _, s in piece.faces})
        for name in names:
            m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
            m.diffuse_color = (*COLOURS.get(name, (1, 0, 1)), 1)
            if name == "Face":
                # Heads have a picture of their own.
                m = bpy.data.materials.new(name)
                m.use_nodes = True
                shown = m.node_tree.nodes.new("ShaderNodeTexImage")
                shown.image = piece.image
                m.node_tree.nodes.active = shown
                shade.color_type = "TEXTURE"
            mesh.materials.append(m)
        for polygon, (_, s) in zip(mesh.polygons, piece.faces):
            polygon.material_index = names.index(s)
        if hasattr(piece, "places"):
            layer = mesh.uv_layers.new()
            for loop in mesh.loops:
                layer.data[loop.index].uv = piece.places[loop.vertex_index] or (0, 0)
        thing = bpy.data.objects.new(piece.name, mesh)
        scene.collection.objects.link(thing)
        made.append(thing)
    eye = bpy.data.objects.new("eye", bpy.data.cameras.new("eye"))
    eye.data.type = "ORTHO"
    scene.collection.objects.link(eye)
    scene.camera = eye
    from mathutils import Vector
    images = []
    for at, side, high, wide in shots:
        a, h = np.radians(side), np.radians(high)
        way = Vector((np.sin(a) * np.cos(h), np.cos(a) * np.cos(h), np.sin(h)))
        eye.location = Vector((at[0], at[2], at[1])) + way * 4
        eye.rotation_euler = way.to_track_quat("Z", "Y").to_euler()
        eye.data.ortho_scale = wide
        scene.render.filepath = path + ".tmp.png"
        bpy.ops.render.render(write_still=True)
        shot = bpy.data.images.load(path + ".tmp.png")
        images.append(np.array(shot.pixels[:], np.float32).reshape(size, size, 4))
        bpy.data.images.remove(shot)
    while len(images) % columns:
        images.append(np.zeros((size, size, 4), np.float32))
    rows = [np.concatenate(images[i:i + columns], 1) for i in range(0, len(images), columns)]
    page = np.concatenate(rows[::-1], 0)
    page[..., 3] = 1
    out = bpy.data.images.new("page", page.shape[1], page.shape[0])
    out.pixels[:] = page.ravel()
    out.filepath_raw, out.file_format = path, "PNG"
    out.save()
    import os
    os.remove(path + ".tmp.png")
    for thing in made + [eye]:
        bpy.data.objects.remove(thing)
