"""Paints the skin of one person's head (0.14.7): one picture for each, laid over the head as a globe, with the eyes, lids and ears along its foot."""
import numpy as np

import bpy
from sculpt import noise

WIDE, TALL, FOOT = 2048, 2048, 448
MIDDLE = np.array((0, 70, -10.0))  # of the globe, in millimetres above 1.6 m
LOW, HIGH = -108.0, 90.0


def globe(p):
    """Where each place on a head is on its picture, 0 to 1 both ways."""
    q = np.asarray(p, float) - MIDDLE
    round_ = np.degrees(np.arctan2(q[..., 0], q[..., 2])) / 360 + 0.5
    up = np.degrees(np.arctan2(q[..., 1], np.hypot(q[..., 0], q[..., 2])))
    v = (FOOT + (np.clip(up, LOW, HIGH) - LOW) / (HIGH - LOW) * (TALL - FOOT - 1)) / TALL
    return np.stack([round_, v], -1)


# The foot of the picture, in pixels: left, bottom, width, height.
EAR, BALL, LID = (16, 16, 400, 416), (448, 16, 416, 416), (896, 16, 512, 200)
LID2 = (896, 232, 512, 200)


def patch(box, a, b):
    return np.stack([(box[0] + a * box[2]) / WIDE, (box[1] + b * box[3]) / TALL], -1)


def rgb(h):
    return np.array([(h >> 16 & 255), (h >> 8 & 255), (h & 255)], float) / 255


def ease(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def hollows(clay, across):
    """At each point of the clay, how much of what is near is solid: a half on the flat, more in a crease."""
    d = np.clip(0.5 - clay.d / clay.cell, 0, 1).astype(np.float32)
    n = max(1, int(round(across * 0.001 / clay.cell / 2)))
    for _ in range(2):
        for axis in range(3):
            c = np.cumsum(np.pad(d, [(n + 1, n) if a == axis else (0, 0) for a in range(3)], "edge"), axis, dtype=np.float64)
            size = d.shape[axis]
            hi = np.take(c, np.arange(2 * n + 1, 2 * n + 1 + size), axis)
            lo = np.take(c, np.arange(0, size), axis)
            d = ((hi - lo) / (2 * n + 1)).astype(np.float32)
    return d


def sample(clay, field, points):
    q = np.clip((points - clay.low) / clay.cell, 0, clay.size - 1.001)
    i = q.astype(int)
    f = q - i
    total = 0
    for c in range(8):
        o = np.array([c & 1, c >> 1 & 1, c >> 2 & 1])
        total = total + field[tuple((i + o).T)] * np.prod(np.where(o, f, 1 - f), -1)
    return total


def lay(points, faces, fields, uv, shape, depth=None, fine=5):
    """Lays a fine skin's own measures out on a picture: the outermost wins where it folds, and gaps are filled from beside them."""
    quads = np.asarray(faces)
    place = uv * (shape[1], shape[0])
    if depth is not None:
        across = np.ptp(place[quads][:, :, 0], axis=1)
        quads = quads[across < shape[1] / 2]
    rows, cols = shape
    t = (np.arange(fine) + 0.5) / fine
    sums, count, most = np.zeros((rows * cols, fields.shape[1])), np.zeros(rows * cols), np.full(rows * cols, -1e9)
    parts = [(np.outer((1 - a), (1 - b)), None) for a, b in ((t, t),)]
    weights = [((1 - a) * (1 - b), a * (1 - b), a * b, (1 - a) * b) for a in t for b in t]
    for keep in ((0, 1) if depth is not None else (1,)):
        for w in weights:
            at = sum(place[quads[:, k]] * w[k] for k in range(4)).astype(int)
            index = np.clip(at[:, 1], 0, rows - 1) * cols + at[:, 0] % cols
            if depth is not None:
                far = sum(depth[quads[:, k]] * w[k] for k in range(4))
                if keep == 0:
                    np.maximum.at(most, index, far)
                    continue
                good = far > most[index] - 3.0
            else:
                good = np.ones(len(index), bool)
            index = index[good]
            count += np.bincount(index, minlength=rows * cols)
            for f in range(fields.shape[1]):
                sums[:, f] += np.bincount(index, sum(fields[quads[good, k], f] * w[k] for k in range(4)), rows * cols)
    return fill(sums.reshape(rows, cols, -1), count.reshape(rows, cols))


def fill(total, count):
    if min(count.shape) <= 1 or (count > 0).all():
        return total / np.maximum(count, 1e-9)[..., None]
    r, c = (count.shape[0] + 1) // 2, (count.shape[1] + 1) // 2
    small, few = np.zeros((r, c, total.shape[2])), np.zeros((r, c))
    for i in (0, 1):
        for j in (0, 1):
            a, b = total[i::2, j::2], count[i::2, j::2]
            has = (b > 0).astype(float)
            small[:a.shape[0], :a.shape[1]] += a / np.maximum(b, 1e-9)[..., None] * has[..., None]
            few[:a.shape[0], :a.shape[1]] += has
    coarse = fill(small, few)
    y, x = np.arange(count.shape[0]) // 2, np.arange(count.shape[1]) // 2
    return np.where((count > 0)[..., None], total / np.maximum(count, 1e-9)[..., None], coarse[y][:, x])


def near(p, at, r):
    """1 at a place, fading with distance: r is how far in each direction. The same on both sides unless it is given a side."""
    q = p.copy()
    q[..., 0] = np.abs(q[..., 0])
    return np.exp(-(((q - at) / np.broadcast_to(np.array(r, float), 3)) ** 2).sum(-1))


def stroke(p, path, wide, side=0):
    """1 along a line of places (as seen from the front), fading over so many millimetres."""
    x = np.abs(p[..., 0]) if side == 0 else p[..., 0] * side
    best = np.full(x.shape, 1e9)
    path = np.array(path, float)
    for i, (a, b) in enumerate(zip(path, path[1:])):
        ab = b - a
        t = np.clip(((x - a[0]) * ab[0] + (p[..., 1] - a[1]) * ab[1]) / (ab @ ab), 0, 1)
        whole = (i + t) / (len(path) - 1)
        thin = np.maximum(np.sin(np.pi * np.clip(whole * 0.86 + 0.07, 0, 1)), 0.2)
        best = np.minimum(best, np.hypot(x - a[0] - ab[0] * t, p[..., 1] - a[1] - ab[1] * t) / thin)
    return np.exp(-(best / wide) ** 2) * (p[..., 2] > 10)


FLESH = {
    "Skin": (0x98755f, 0x7a5945, 0x33231c, 0x96543f), "SkinPale": (0xa8816c, 0x886250, 0x3a2822, 0xa35a45), "SkinDark": (0x573a2a, 0x40291d, 0x170e0a, 0x5c2f21),
    "SkinOlive": (0x8d6b52, 0x6e4f3b, 0x2e1f17, 0x8a4f3a),
}


def paint(number, who, points, settled, faces, clay, ear, path):
    """points and faces are the uncut skin of the head, in metres."""
    clean, worn, dirt, flush = (rgb(c) for c in FLESH[who["skin"]])
    p = (points - (0, 1.6, 0)) * 1000
    quads = np.asarray(faces)
    small, large = sample(clay, hollows(clay, 5), points), sample(clay, hollows(clay, 16), points)
    uv = globe((settled - (0, 1.6, 0)) * 1000)
    uv[:, 1] = (uv[:, 1] * TALL - FOOT) / (TALL - FOOT)
    laid = lay(points, quads, np.column_stack([p, small, large]), uv, (TALL - FOOT, WIDE), np.linalg.norm(p - MIDDLE, axis=1))
    at, small, large = laid[..., :3], laid[..., 3], laid[..., 4]

    head = skin(number, who, at, small, large, clean, worn, dirt, flush)
    page = np.empty((TALL, WIDE, 3))
    page[:] = clean * 0.4 + worn * 0.6
    page[FOOT:] = head

    # The ears, from the side.
    e_points, e_faces, e_clay = ear
    e = (e_points - (0, 1.6, 0)) * 1000
    fold = sample(e_clay, hollows(e_clay, 4), e_points)
    a = lay(e_points, np.asarray(e_faces), np.column_stack([e, fold]), ear_place(e), (EAR[3], EAR[2]), e[:, 0], 5)
    rough = noise(a[..., :3], 5.0, 3) * 0.5 + noise(a[..., :3], 1.6, 4) * 0.5
    tone = (clean * 0.45 + worn * 0.55) * (1 + 0.05 * rough[..., None])
    tone = mix(tone, flush, 0.42)
    tone = mix(tone, dirt, np.clip((a[..., 3] - 0.50) * 3.4, 0, 0.8))
    tone = mix(tone, clean * 1.12, np.clip((0.40 - a[..., 3]) * 2.2, 0, 0.5))
    page[EAR[1]:EAR[1] + EAR[3], EAR[0]:EAR[0] + EAR[2]] = tone

    page[BALL[1]:BALL[1] + BALL[3], BALL[0]:BALL[0] + BALL[2]] = eye(who, BALL[2])
    for box, upper in ((LID, True), (LID2, False)):
        page[box[1]:box[1] + box[3], box[0]:box[0] + box[2]] = lid(who, box, upper, clean, worn, dirt, flush)

    image = bpy.data.images.new(f"face {number}", WIDE, TALL)
    image.pixels[:] = np.concatenate([np.clip(page, 0, 1), np.ones((TALL, WIDE, 1))], -1).astype(np.float32).ravel()
    image.filepath_raw, image.file_format = path, "JPEG"
    image.save(quality=93)
    return image


def ear_place(e):
    return np.stack([np.clip((e[:, 2] + 62) / 80, 0, 1), np.clip((e[:, 1] - 8) / 122, 0, 1)], -1)


def mix(a, b, t):
    t = np.asarray(t)[..., None] if np.ndim(t) else t
    return a + (b - a) * t


def lips(p, who):
    """How far inside the lips a place is: 1 well in, 0 outside."""
    g = who.get
    full, wide, down = g("full", 1.0), g("mouth", 24), g("down", 0.3)
    x = np.abs(p[..., 0])
    t = np.clip(x / wide, 0, 1.2)
    line = g("mouth_y", 19.0) - down * t ** 3 - 0.7 * np.exp(-(x / 4.5) ** 2) + 0.5 * np.exp(-((x - 9) / 6) ** 2)
    bow = np.interp(t, (0, 0.10, 0.24, 0.6, 1, 1.2), (0.84, 0.90, 1.0, 0.74, 0.08, -0.3)) * (5.6 + full * 1.5) * 1.04
    under = np.interp(t, (0, 0.4, 0.8, 1, 1.2), (1.0, 0.93, 0.56, 0.05, -0.3)) * (7.6 + full * 1.6) * 0.98
    d = np.where(p[..., 1] > line, bow - (p[..., 1] - line), under - (line - p[..., 1]))
    return ease(-0.9, 1.3, d) * (p[..., 2] > 40), p[..., 1] - line, t


def brow(p, who):
    """How thickly hair covers each place on a brow: soft at the nose, fuller over the eye, thinning to a point, every hair lying outward."""
    path = np.array(who.get("brow_line", ((11, 96), (26, 101), (41, 102.5), (54, 96))), float)
    u = np.linspace(0, 1, 24)
    path = np.stack([np.interp(u, np.linspace(0, 1, len(path)), path[:, k]) for k in (0, 1)], 1)
    for _ in range(12):
        path[1:-1] = path[:-2] * 0.25 + path[1:-1] * 0.5 + path[2:] * 0.25
    x, y = np.abs(p[..., 0]), p[..., 1]
    best, along, over = np.full(x.shape, 1e9), np.zeros(x.shape), np.zeros(x.shape)
    for i, (a, b) in enumerate(zip(path, path[1:])):
        ab = b - a
        t = np.clip(((x - a[0]) * ab[0] + (y - a[1]) * ab[1]) / (ab @ ab), 0, 1)
        d = np.hypot(x - a[0] - ab[0] * t, y - a[1] - ab[1] * t)
        side = np.sign((y - a[1]) * ab[0] - (x - a[0]) * ab[1])
        nearer = d < best
        best, along, over = np.where(nearer, d, best), np.where(nearer, (i + t) / (len(path) - 1), along), np.where(nearer, d * side, over)
    tall = who.get("brow_tall", 8.0) / 2 * np.interp(along, (0, 0.12, 0.45, 0.75, 1), (0.62, 1.0, 0.95, 0.66, 0.15))
    # Hairs: long thin streaks, upright by the nose and laid over further out.
    lean = np.interp(along, (0, 0.2, 0.6, 1), (1.3, 0.75, 0.35, 0.1)) * who.get("brow_wild", 1.0)
    far = along * 46
    streaks = noise(np.stack([(far - over * 1 / np.maximum(lean, 0.15) * 0.35) / 1.0, over * 0.16, np.zeros_like(x)], -1), 0.85, 77)
    ragged = noise(np.stack([far, over * 0.3, np.zeros_like(x)], -1), 1.6, 78)
    cover = ease(1.15, 0.45, best / np.maximum(tall + ragged * 0.6, 0.3))
    ends = ease(-0.02, 0.32, along + 0.05 * ragged) * ease(1.0, 0.86, along)
    return np.clip(cover * ends * (0.92 + 0.30 * streaks), 0, 1) * (p[..., 2] > 5)


def skin(number, who, p, small, large, clean, worn, dirt, flush, at=None):
    """p: where each place is. at: the same on the head itself, if p has been fitted to where the features are, for hair to follow."""
    g = who.get
    by_shape = g("by_shape")
    at = p if at is None else at
    broad, blotch, fine, pore = noise(p, 34.0, number), noise(p, 9.0, number + 1), noise(p, 2.6, number + 2), noise(p, 0.9, number + 3)
    # Shadow on living skin is warm, never black.
    muddy, dirt = dirt, worn * (0.62, 0.46, 0.40)
    face = ease(5, 35, p[..., 2]) * ease(-30, -8, p[..., 1])
    # The same as the body's own at the neck.
    lie = np.degrees(np.arctan2(p[..., 1] - MIDDLE[1], np.hypot(p[..., 0] - MIDDLE[0], p[..., 2] - MIDDLE[2])))
    tone = mix(clean, worn, np.clip(0.46 - 0.30 * ease(-60, -74, lie) + 0.14 * broad + 0.05 * blotch, 0, 1))
    # Blood near the surface: cheeks, nose, round the eyes. Cooler and yellower across the brow and jaw.
    warm = near(p, (40, 58, 44), (17, 14, 26)) * 0.42 + near(p, (0, 53, 82), (15, 11, 16)) * 0.50 + near(p, (33, 74, 52), (18, 9, 16)) * 0.30 + near(p, (0, 0, 70), (16, 9, 20)) * 0.15
    tone = mix(tone, flush * 1.06, np.clip(warm * g("flush", 1.0) * (0.85 + 0.10 * blotch), 0, 0.8))
    tone = mix(tone, clean * (1.04, 1.03, 0.94), 0.30 * near(p, (0, 124, 62), (46, 20, 40)))
    # Tired shadow in the sockets, and under the cheekbones and jaw.
    socket = near(p, (31, 84, 50), (19, 11, 22)) * 0.34 + near(p, (18, 82, 50), (7, 10, 16)) * 0.34
    tone = mix(tone, worn * (0.74, 0.58, 0.56), np.clip(socket * g("socket", 1.0), 0, 0.7))
    tone = mix(tone, worn * 0.82, 0.30 * near(p, (54, 38, 26), (14, 19, 26)) * (1 + g("gaunt", 0)) * 0.7)
    tone = mix(tone, worn * 0.50, 0.45 * ease(-2, -22, p[..., 1]) * ease(-10, 25, p[..., 2]) * ease(-74, -60, lie))
    # Painted planes: light on what stands out, dark in what folds.
    tone = mix(tone, dirt, np.clip((small - 0.535) * 2.4, 0, 0.45))
    tone = mix(tone, dirt * 1.25, np.clip((large - 0.51) * 1.3, 0, 0.32) * face)
    tone = mix(tone, clean * (1.18, 1.14, 1.10), np.clip((0.470 - small) * 2.2, 0, 0.35) * face)
    tone = mix(tone, clean * 1.20, 0.16 * stroke(p, [(0, 92), (0, 58)], 4.0) + 0.14 * stroke(p, [(38, 66), (56, 73)], 4.5))
    # Lines of age: each a dark cut with light beneath it.
    for path, wide, deep in g("creases", ()):
        tone = mix(tone, dirt, deep * stroke(p, path, wide))
        tone = mix(tone, clean * 1.15, deep * 0.45 * stroke(p + (0, wide * 1.7, 0), path, wide))
    tone = tone * (1 + 0.012 * fine)[..., None]
    spots = ease(0.50, 0.66, noise(p, 3.4, number + 9)) * ease(0.0, 0.5, noise(p, 26, number + 10))
    tone = mix(tone, worn * (0.62, 0.50, 0.42), spots * g("spots", 0.0) * face)
    freckle = ease(0.28, 0.52, noise(p, 1.9, number + 14)) * (near(p, (22, 62, 58), (24, 11, 22)) + 0.5 * near(p, (0, 62, 72), (12, 12, 14)))
    tone = mix(tone, worn * (0.80, 0.62, 0.50), np.clip(freckle, 0, 1) * g("freckles", 0.0))
    # Beard shadow, short hairs, and the roots of the hair.
    x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]
    jaw = np.interp(x, (0, 8, 12, 24, 32, 42, 52, 62), (36, 37, 38, 37, 25, 27, 42, 66))
    grows = ease(jaw + 5, jaw - 5, y + 4 * blotch) * ease(-34, -16, y) * ease(-14, 0, z)
    grows = np.maximum(grows, 0)
    hairs = ease(0.30, 0.62, noise(p * (1, 0.55, 1), 0.75, number + 5))
    shade = rgb(g("shade", 0x2a2523))
    tone = mix(tone, shade * 1.25, grows * g("stubble", 0.0) * (0.42 + (0.25 if by_shape else 0.50) * hairs))
    import hairs as W
    q = at - MIDDLE
    a, e = np.degrees(np.arctan2(q[..., 0], q[..., 2])), np.degrees(np.arctan2(q[..., 1], np.hypot(q[..., 0], q[..., 2])))
    deep, middle, light = (rgb(c) for c in g("hairs", (0x0d0806, 0x20140e, 0x46301f)))

    def grown(lock, along, seed):
        """Hair as many fine strands, some darker and some lighter, gathered into locks."""
        strands = noise(np.stack([lock * 11, along, np.zeros_like(along)], -1), 1.0, seed) * 0.5 + noise(np.stack([lock * 26, along * 1.3, np.zeros_like(along)], -1), 1.0, seed + 1) * 0.5
        bands = noise(np.stack([lock * 2.6, along * 0.5, np.zeros_like(along)], -1), 1.0, seed + 2)
        t = np.clip(0.45 + 0.38 * strands + 0.24 * bands, 0, 1)
        return np.where((t < 0.5)[..., None], mix(deep, middle, t * 2), mix(middle, light, t * 2 - 1)), strands
    style = who.get("style")
    style = {"rough": "crop", "loose": "tied"}.get(style, style)
    if style in ("crop", "tied"):
        colour, strands = grown(W.locks(style, at[..., 0], at[..., 1], at[..., 2]), z / 26, number + 40)
        tone = mix(tone, colour, ease(-2.4, 2.6, e - W.edge_of(style)(a) + 1.6 * strands) * 0.97 * (1 - by_shape["ear"] if by_shape else 1))
    if who.get("beard") in ("short", "long", "goatee"):
        colour, strands = grown(np.degrees(np.arctan2(p[..., 0], z + 10)) / 11, y / 15, number + 50)
        tone = mix(tone, colour, ease(2.6, -2.2, W.short_beard_edge(dict(who, mouth_y=g("mouth_at", g("mouth_y", 19.0))))(at[..., 0], at[..., 1], at[..., 2]) + 1.4 * strands) * 0.95 * (1 - by_shape["ear"] if by_shape else 1))
    back = np.interp(np.degrees(np.arctan2(x, z + 20)), *zip(*g("line", ((0, 150), (30, 148), (48, 128), (62, 100), (80, 78), (95, 60), (120, 42), (180, 34)))))
    root = ease(back - 3, back + 3, y)
    if style not in ("crop", "tied"):
        root = root if not by_shape else ease(-4, 4, e - W.edge_of("crop")(a) + 2.0 * blotch) * (1 - by_shape["ear"]) * (0.75 + 0.35 * hairs)
        tone = mix(tone, shade, root * g("roots", 0.85))
    tone = mix(tone, shade * g("brow_tone", 1.0), brow(p, who) * g("brow_dark", 0.88))
    # Lips.
    inside, high, t = lips(p, who)
    if by_shape:
        inside = by_shape["lip"]
    red = rgb(g("red", 0x74483f))
    lip = mix(red, red * 0.62, np.clip(ease(-1.0, 3.0, high) * 0.75 + 0.25 * t, 0, 1))
    lip = mix(lip, red * 1.35, 0.55 * np.exp(-((high + 5.5) / 2.0) ** 2) * np.clip(1 - t, 0, 1) ** 0.5)
    lip = lip * (1 + 0.0 * fine)[..., None]
    tone = mix(tone, lip, inside * g("rouge", 0.78))
    tone = mix(tone, red * (0.36, 0.28, 0.27), np.exp(-(high / 0.70) ** 2) * ease(1.0, 0.72, t) * (z > 40) * 0.75)
    tone = mix(tone, dirt * 0.9, 0.35 * near(p, (g("mouth", 24) + 1, g("mouth_y", 19.0) - 0.5, 50), (2.6, 1.8, 8)))
    # Nostrils.
    tone = mix(tone, dirt * 0.55, 0.8 * np.clip(near(p, (6.4, g("tip", (0, 50, 82))[1] - 7.6, 68), (3.0, 2.2, 6.5)) * 1.3, 0, 0.95))
    # The lids: a fold above, a line of lashes, and the wet edge.
    import heads as H
    if by_shape:
        up, down, lash = by_shape["up"], by_shape["down"], g("lash", 0.5)
        tone = mix(tone, mix(clean, flush, 0.30), 0.35 * np.exp(-((up - 4.5) / 3.0) ** 2))
        tone = mix(tone, flush, 0.18 * np.exp(-((down - 4) / 3.0) ** 2))
        tone = mix(tone, rgb(0x1a100c), (0.45 + 0.5 * lash) * np.exp(-(up / 1.25) ** 2))
        tone = mix(tone, rgb(0x2a1a14), (0.25 + 0.3 * lash) * np.exp(-(down / 0.9) ** 2))
    for s in () if by_shape else (1, -1):
        side, up, far = H.angles(p, s)
        here = (np.sign(p[..., 0]) == s) & (far < H.EYE_R + 9) & (z > 38)
        ci, co = g("corners", (-50, 57))
        across = ease(ci - 6, ci + 10, side) * ease(co + 10, co - 6, side) * here
        top, bottom = H.edges(who, side)
        tone = mix(tone, mix(clean, flush, 0.30), 0.40 * across * ease(H.EYE_R + 9, H.EYE_R + 4, far) * np.exp(-((up - top - 7) / 5.0) ** 2))
        tone = mix(tone, dirt * 0.85, 0.32 * across * ease(H.EYE_R + 9, H.EYE_R + 4, far) * np.exp(-((up - top - 11) / 2.4) ** 2))
        tone = mix(tone, flush, 0.22 * across * np.exp(-((bottom - 5 - up) / 5.0) ** 2))
        tone = mix(tone, rgb(0x1a100c), g("lash", 0.5) * 0.9 * across * np.exp(-((up - top - 0.8) / 1.7) ** 2))
        tone = mix(tone, rgb(0x2a1a14), g("lash", 0.5) * 0.45 * across * np.exp(-((bottom - 0.8 - up) / 1.3) ** 2))
        tone = mix(tone, rgb(0x8a4f44), 0.8 * across * ease(H.EYE_R + 1.5, H.EYE_R + 0.7, far) * (up < top + 3) * (up > bottom - 3))
    # Dirt and weather.
    muck = ease(0.05, 0.65, noise(p, 21, number + 30) + 0.4 * blotch) * (0.75 + 0.35 * fine)
    tone = mix(tone, muddy * 1.6, muck * g("dirt", 0.05) * (1 - 0.6 * inside))
    for path, wide, side in g("scars", ()):
        tone = mix(tone, flush * (0.92 if by_shape else 1.05), (0.45 if by_shape else 0.75) * stroke(p, path, wide * 2.0, side))
        tone = mix(tone, clean * (1.12 if by_shape else 1.30), (0.55 if by_shape else 0.80) * stroke(p, path, wide, side))
    return tone


def eye(who, size):
    """An eyeball from in front, a little shaded by the lid above."""
    y, x = np.mgrid[0:size, 0:size] / (size - 1) * 2 - 1
    r, a = np.hypot(x, y), np.arctan2(y, x)
    p = np.stack([x * 14, y * 14, np.zeros_like(x)], -1)
    ring = np.stack([np.cos(a) * 9, np.sin(a) * 9, r * 3], -1)
    white = mix(rgb(0xb9b4aa), rgb(0x94776c), ease(0.50, 1.0, r) * 0.8)
    veins = np.exp(-(noise(p * (0.35, 1, 1), 1.6, 5) / 0.06) ** 2) * ease(0.45, 0.8, r)
    white = mix(white, rgb(0x7a352e), veins * 0.0)
    light, dark = (rgb(c) for c in who.get("iris", (0x6f7f86, 0x2b3a42)))
    big = who.get("iris_size", 0.455)
    fibres = noise(ring, 0.55, 8) * 0.6 + noise(ring, 1.3, 9) * 0.4
    iris = mix(dark, light, np.clip(0.55 + 0.12 * fibres + 0.35 * ease(0.95, 0.35, r / big) - 0.40 * ease(-0.2, 0.9, y / big), 0, 1))
    iris = mix(iris, dark * 0.35, ease(0.80, 1.0, r / big))
    iris = mix(iris, rgb(0x050505), ease(0.44, 0.38, r / big))
    out = mix(white, iris, ease(big + 0.02, big - 0.02, r))
    # A small light in it, so that it never looks dead in the dark.
    out = mix(out, rgb(0xd8d4cc), 0.80 * np.exp(-(np.hypot(x + 0.13, y - 0.15) / 0.055) ** 2))
    return out * (1 - 0.50 * ease(0.02, 0.40, y))[..., None]


def lid(who, box, upper, clean, worn, dirt, flush):
    """Across: inner corner to outer. Up: from the inside of the rim, back over the ball."""
    b, a = np.mgrid[0:box[3], 0:box[2]] / np.array((box[3] - 1, box[2] - 1)).reshape(2, 1, 1)
    p = np.stack([a * 40, b * 16, np.full_like(a, 7.0 if upper else 3.0)], -1)
    tone = mix(clean, worn, np.clip(0.62 + 0.25 * noise(p, 6, 2), 0, 1))
    tone = mix(tone, flush, 0.34 if upper else 0.42)
    tone = mix(tone, dirt * 1.4, (0.30 if upper else 0.16) * who.get("socket", 1.0) + 0.45 * ease(0.35, 0.8, b))
    tone = mix(tone, clean * 1.10, 0.28 * np.exp(-((b - 0.27) / 0.08) ** 2))
    tone = tone * (1 + 0.05 * noise(p * (0.5, 0.8, 1), 1.0, 6))[..., None]
    # Wet and red at the very edge; dark with lashes above.
    tone = mix(tone, rgb(0x7a4a42), ease(0.17, 0.08, b))
    lashes = who.get("lash", 0.75 if upper else 0.3) * (1 if upper else 0.45)
    return mix(tone, rgb(0x120d0b), lashes * np.exp(-((b - 0.155) / (0.050 if upper else 0.03)) ** 2))
