"""The players' own hands (0.15.1): the hands of the base in human.py, set on our skeleton with their fingers out straight, a man's and a woman's.

Shapes and pictures are made for the game by handskins.py:
blender --background --factory-startup --python handskins.py -- shapes 1 2 3 4 5
"""
import functools
import os
import sys

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import human as U  # noqa: E402
import people as P  # noqa: E402
from build import SHOULDER  # noqa: E402
from human import ease  # noqa: E402

FINGERS = ("index", "middle", "ring", "pinky")
CUFF = 0.690  # how far up the forearm the hand's own skin goes, beneath the wraps
# How far back from the base's own mark each knuckle really is, in metres: it marks where the fingers part, not where they hinge.
BACK = 0.011


def bones():
    """Our own joints for the right hand, each finger as four places from knuckle to tip."""
    made = {n: np.array(P.finger(n)) for n in FINGERS}
    made["thumb"] = np.array([P.WRIST + t for t in P.THUMB])
    return made


@functools.lru_cache(None)
def fitted(her):
    """The base's right hand and wrist as it comes, on the end of our arm: points, faces, a place on the picture for each corner, and its joints."""
    stands = U.standing(her)[1].copy()
    if her:
        stands[:, 0] += np.sign(stands[:, 0]) * SHOULDER
    raw = U.shaped(U.HER if her else U.HIM) * 0.1
    points, spots, faces, corners, _ = U.base()
    right = [i for i in U.islands()["hands"] if raw[list(faces[i]), 0].mean() > 0]
    # The arm has one even stretch from the elbow out, so its joints follow from where the hand went.
    v = np.unique(np.array([f for f in (faces[i] for i in U.islands()["trunk"]) if stands[list(f), 0].min() > 0.64]))
    ones = lambda q: np.column_stack([q, np.ones(len(q))])  # noqa: E731
    by = np.linalg.lstsq(ones(raw[v]), stands[v], rcond=None)[0]
    print("HANDS arm fits within mm", round(float(np.abs(ones(raw[v]) @ by - stands[v]).max() * 1000), 3))
    mine = np.unique(np.array([faces[i] for i in right]))
    stands[mine] = ones(raw[mine]) @ by
    at = lambda name: (ones(U.joint(raw, name)[None]) @ by)[0]  # noqa: E731
    joints = {n: np.array([at(f"l-finger-{k}-{i}") for i in range(1, 5)]) for n, k in (("thumb", 1), ("index", 2), ("middle", 3), ("ring", 4), ("pinky", 5))}
    sleeve = [i for i in U.islands()["trunk"] if stands[list(faces[i]), 0].min() > CUFF]
    return stands, [(faces[i], corners[i]) for i in right], [faces[i] for i in sleeve], joints


def onto(a, b, wide, long_):
    """The turn and stretch that takes one bone to another: long_ along it, wide across."""
    u, w = a / np.linalg.norm(a), b / np.linalg.norm(b)
    return U.turn(u, w) @ (wide * np.eye(3) + (long_ - wide) * np.outer(u, u))


def nearest(q, line):
    """How far each place is from a finger's line, and how far along it is, in bones."""
    best, along = np.full(len(q), 1e9), np.zeros(len(q))
    for i in range(len(line) - 1):
        ab = line[i + 1] - line[i]
        t = (q - line[i]) @ ab / (ab @ ab)
        t_ = np.clip(t, 0, 1)
        d = np.linalg.norm(q - line[i] - t_[:, None] * ab, axis=1)
        closer = d < best
        best, along = np.where(closer, d, best), np.where(closer, i + (np.maximum(t, 0) if i else t if False else np.clip(t, 0, None)), along)
    return best, along


def smooth(values, faces, times, keep=None):
    pairs = np.concatenate([np.stack([faces[:, i], faces[:, (i + 1) % 4]], 1) for i in range(4)])
    pairs = np.concatenate([pairs, pairs[:, ::-1]])
    count = np.maximum(np.bincount(pairs[:, 0], minlength=len(values)), 1)[:, None]
    out = np.array(values, float)
    for _ in range(times):
        near = np.stack([np.bincount(pairs[:, 0], out[pairs[:, 1], k], len(out)) for k in range(out.shape[1])], 1) / count
        out = 0.5 * out + 0.5 * near
    return out


def shares(q, lines, faces, times):
    """How much of each place goes with each bone: the wrist, then each finger's three."""
    names = list(lines)
    near = [nearest(q, lines[n]) for n in names]
    far = np.array([n[0] for n in near]).T
    # Each finger's own, counted from the wrist out. The thumb's share fades slowly into the palm, as its muscle does.
    long_ = np.array([nearest(q, np.vstack([P.WRIST + (lines[n][0] - P.WRIST) * 0.15, lines[n]]))[0] for n in names]).T
    others = long_[:, 1:]
    part = np.exp(-(others - others.min(1, keepdims=True)) / 0.0022)
    part /= part.sum(1, keepdims=True)
    slow = np.interp(near[0][1], (0.2, 1.0, 1.4), (0.017, 0.012, 0.005))
    thumb = ease(slow, -slow, far[:, 0] - others.min(1) - 0.004)
    easy = smooth(thumb[:, None], faces, times * 9)[:, 0]
    free = ease(1.5, 1.15, near[0][1])
    thumb = thumb * (1 - free) + easy * free
    part = np.column_stack([thumb, part * (1 - thumb)[:, None]])
    out = np.zeros((len(q), 2 + 3 * len(names)))  # forearm, hand, then fingers
    for f, n in enumerate(names):
        line = lines[n]
        first = (line[1] - line[0]) / np.linalg.norm(line[1] - line[0])
        lengths = np.linalg.norm(np.diff(line, axis=0), axis=1)
        s = (q - line[0]) @ first
        # A joint's skin is shared for about the finger's own thickness either side of it.
        soft = (0.017, 0.0075, 0.0060) if n != "thumb" else (0.020, 0.010, 0.0075)
        starts = ease(-soft[0], soft[0], s)
        along = near[f][1]
        metres = np.where(along < 1, along * lengths[0], np.where(along < 2, lengths[0] + (along - 1) * lengths[1], lengths[0] + lengths[1] + (along - 2) * lengths[2]))
        two = ease(lengths[0] - soft[1], lengths[0] + soft[1], metres)
        three = ease(lengths[0] + lengths[1] - soft[2], lengths[0] + lengths[1] + soft[2], metres)
        out[:, 2 + 3 * f] = part[:, f] * starts * (1 - two)
        out[:, 3 + 3 * f] = part[:, f] * starts * two * (1 - three)
        out[:, 4 + 3 * f] = part[:, f] * starts * three
        out[:, 1] += part[:, f] * (1 - starts)
    arm = ease(P.WRIST[0] + 0.016, P.WRIST[0] - 0.020, q[:, 0])
    out[:, 1:] *= (1 - arm)[:, None]
    out[:, 0] = arm
    out = smooth(out, faces, times)
    return out / out.sum(1, keepdims=True)


NAMES = ["forearm", "hand"] + [f"{n}_0{i}" for n in ("thumb",) + FINGERS for i in (1, 2, 3)]


def divided(points, faces, corners, spots, times):
    """The same skin in finer faces, rounded as it is divided. Returns points, faces, and each corner's place on the picture."""
    mesh = bpy.data.meshes.new("hand")
    mesh.from_pydata(points.tolist(), [], [tuple(map(int, f)) for f in faces])
    layer = mesh.uv_layers.new()
    layer.data.foreach_set("uv", np.asarray(spots[np.asarray(corners).ravel()], np.float32).ravel())
    thing = bpy.data.objects.new("hand", mesh)
    bpy.context.scene.collection.objects.link(thing)
    if times:
        thing.modifiers.new("s", "SUBSURF").levels = times
        thing.modifiers["s"].boundary_smooth = "ALL"
        thing.modifiers["s"].uv_smooth = "PRESERVE_BOUNDARIES"
    shown = thing.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    out = np.empty(len(shown.vertices) * 3, np.float32)
    shown.vertices.foreach_get("co", out)
    rings = np.empty(len(shown.loops), np.int32)
    shown.loops.foreach_get("vertex_index", rings)
    uv = np.empty(len(shown.loops) * 2, np.float32)
    shown.uv_layers.active.data.foreach_get("uv", uv)
    bpy.data.objects.remove(thing)
    return out.reshape(-1, 3).astype(float), rings.reshape(-1, 4), uv.reshape(-1, 4, 2).astype(float)


# The picture: the two hands side by side, and a strip along the top for the wrists.
def places(uv, sleeve, points, rings):
    low, high = np.array((0.5695, 0.0100)), np.array((0.7640, 0.1970))
    out = (uv - low) / (high - low) * (0.98, 0.84) + (0.01, 0.01)
    q = points[rings]
    middle = np.array((0, 1.385, P.SPINE - 0.004))
    a = np.arctan2(q[..., 2] - middle[2], q[..., 1] - middle[1]) / (2 * np.pi) + 0.5
    # No face goes over the join.
    a = np.where((np.ptp(a, 1) > 0.5)[:, None] & (a < 0.5), a + 1, a)
    strip = np.stack([0.02 + a * 0.90, 0.875 + (q[..., 0] - CUFF + 0.03) / (0.86 - CUFF) * 0.12], -1)
    return np.where(sleeve[:, None, None], strip, out)


@functools.lru_cache(None)
def hand(her, times=1):
    """The right hand, straight on our own bones: points, faces, each corner's place on the picture, shares (see NAMES) and which faces are wrist."""
    stands, mine, sleeve, joints = fitted(her)
    faces = [f for f, _ in mine] + sleeve
    corners = [c for _, c in mine] + [(0, 0, 0, 0)] * len(sleeve)
    used = np.unique(np.array(faces))
    place = np.full(len(stands), -1)
    place[used] = np.arange(len(used))
    points, rings, uv = divided(stands[used], place[np.array(faces)], corners, U.base()[1], times)
    wrist = np.repeat(np.arange(len(faces)) >= len(mine), 4 ** times)
    lines = {}
    for n in ("thumb",) + FINGERS:
        line = joints[n].copy()
        if n == "thumb":
            line[0] = P.WRIST + (0.024, -0.010, 0.020) * np.array((1 if not her else 0.9))
        else:
            line[0] = line[0] - (line[0] - P.WRIST) / np.linalg.norm(line[0] - P.WRIST) * BACK * (0.85 if her else 1)
        lines[n] = line
    share = shares(points, lines, rings, 3 * times)
    # Every bone of the base goes to its own of ours, and the skin with them.
    ours = bones()
    wide = 1.09
    span = lambda a: np.array([a[n][0] for n in FINGERS])  # noqa: E731
    a, b = span(lines), span(ours)
    turned = np.eye(3)
    # The palm: across to our knuckles' own spread, and as long as from our wrist to them.
    size = np.diag([(b[:, 0].mean() - P.WRIST[0]) / (a[:, 0].mean() - P.WRIST[0]), 1.0, min(np.ptp(b[:, 2]) / np.ptp(a[:, 2]), 1.20)])
    shift = np.array((0, (b[:, 1] - a[:, 1]).mean(), b[:, 2].mean() - P.WRIST[2] - ((a[:, 2] - P.WRIST[2]) * size[2, 2]).mean()))
    palm = lambda q: (q - P.WRIST) @ (turned @ size).T + P.WRIST + shift  # noqa: E731
    print("HANDS", "hers" if her else "his", "palm size", np.diag(size).round(3), "shift mm", (shift * 1000).round(1))
    out = share[:, :1] * points + share[:, 1:2] * palm(points)
    thick = 1.04 if her else 1.0
    for f, n in enumerate(("thumb",) + FINGERS):
        for i in range(3):
            from_, to = lines[n][i + 1] - lines[n][i], ours[n][i + 1] - ours[n][i]
            # Our last joints stop short of the fingertip.
            stretch = np.linalg.norm(to) / np.linalg.norm(from_) if i < 2 else 0.93
            made = (points - lines[n][i]) @ onto(from_, to, wide * thick, stretch).T + ours[n][i]
            print("   ", n, i, "stretch", round(stretch, 2)) if times else None
            out += share[:, 2 + 3 * f + i:3 + 3 * f + i] * made
    # The web between thumb and first finger is drawn out smooth, where opening the hand creased it.
    web = np.exp(-(np.linalg.norm(out - P.WRIST - (0.086, -0.012, 0.044), axis=1) / 0.017) ** 2)[:, None]
    out += (smooth(out, rings, 16 * times) - out) * np.clip(web * 1.3, 0, 1)
    return out, rings, places(uv, wrist, out, rings), share, wrist


# ------------------------------------------------------------------ Closing it, for checking

def rolled(angle):
    c, s = np.cos(np.radians(angle)), np.sin(np.radians(angle))
    return np.array([[c, s, 0], [-s, c, 0], [0, 0, 1]])


def closed(points, share, fist=1.0, bends=None, thumb=True):
    """As the game closes it: every joint by its own bend, the thumb over the top."""
    ours = bones()
    turns = {"forearm": (np.eye(3), P.WRIST, P.WRIST), "hand": (np.eye(3), P.WRIST, P.WRIST)}
    for n in FINGERS:
        r, at = np.eye(3), ours[n][0]
        for i in range(3):
            r = r @ rolled((bends or {}).get(n, (78, 78, 78))[i] * fist)
            turns[f"{n}_0{i + 1}"] = (r, ours[n][i], at)
            at = at + r @ (ours[n][i + 1] - ours[n][i])
    at = ours["thumb"][0]
    ways = ((0.42, -0.78, 0.46), (0.84, -0.5, 0.12), (0.97, 0.12, -0.2))
    for i in range(3):
        line = ours["thumb"][i + 1] - ours["thumb"][i]
        r = U.turn(line, np.array(ways[i])) if thumb and fist > 0.5 else np.eye(3)
        turns[f"thumb_0{i + 1}"] = (r, ours["thumb"][i], at)
        at = at + r @ line
    out = np.zeros_like(points)
    for k, n in enumerate(NAMES):
        r, from_, to = turns[n]
        out += share[:, k:k + 1] * ((points - from_) @ r.T + to)
    return out
