"""People made from the MakeHuman project's base model (CC0, public domain: www.makehumancommunity.org), shaped into our own (0.14.7).

The base and its shapes are not kept in the project: BASE says where they were downloaded to. Metres, y up, facing +z, +x to the right hand's side
as our own people have it."""
import functools
import gzip
import json
import os

import numpy as np

BASE = os.environ.get("MAKEHUMAN", "F:/Unity/MakeHuman/data")


@functools.lru_cache(None)
def base():
    """Points (decimetres, as made), faces with their group, and where each corner lies on the base's own picture."""
    points, spots, faces, corners, groups, group = [], [], [], [], [], ""
    for line in open(f"{BASE}/3dobjs/base.obj"):
        part = line.split()
        if not part:
            continue
        if part[0] == "v":
            points.append([float(v) for v in part[1:4]])
        elif part[0] == "vt":
            spots.append([float(v) for v in part[1:3]])
        elif part[0] == "g":
            group = part[1]
        elif part[0] == "f":
            both = [c.split("/") for c in part[1:]]
            faces.append(tuple(int(b[0]) - 1 for b in both))
            corners.append(tuple(int(b[1]) - 1 for b in both))
            groups.append(group)
    return np.array(points), np.array(spots), faces, corners, np.array(groups)


@functools.lru_cache(None)
def spans():
    return json.load(open(f"{BASE}/mesh_metadata/basemesh_vertex_groups.json"))


def group(name):
    return np.concatenate([np.arange(a, b + 1) for a, b in spans()[name]])


@functools.lru_cache(None)
def shape(name):
    """One of the base's shapes: which points it moves, and how far."""
    rows = [line.split() for line in gzip.open(f"{BASE}/targets/{name}.target.gz", "rt") if line[:1] not in "#\n"]
    at = np.array([int(r[0]) for r in rows], int)
    return at, np.array([[float(v) for v in r[1:4]] for r in rows]).reshape(-1, 3)


def shaped(who):
    """The whole base in one person's shape. who: male 0-1, old 0-1, muscle and weight 0-1 (a half is usual), folk {name: share}, ideal 0-1, and face {shape: how much}."""
    points = base()[0].copy()

    def move(name, by):
        if abs(by) > 1e-4:
            at, to = shape(name)
            np.add.at(points, at, to * by)

    def between(v, low, mid, high):
        return {low: max(0, 1 - 2 * v), mid: 1 - abs(2 * v - 1), high: max(0, 2 * v - 1)}
    sex = {"male": who["male"], "female": 1 - who["male"]}
    age = {"young": 1 - who["old"], "old": who["old"]}
    muscle, weight = between(who.get("muscle", 0.5), "minmuscle", "averagemuscle", "maxmuscle"), between(who.get("weight", 0.5), "minweight", "averageweight", "maxweight")
    for s, a in sex.items():
        for g, b in age.items():
            for folk, c in who["folk"].items():
                move(f"macrodetails/{folk}-{s}-{g}", a * b * c)
            for m, c in muscle.items():
                for w, d in weight.items():
                    move(f"macrodetails/universal-{s}-{g}-{m}-{w}", a * b * c * d)
                    if a * b * c * d * who.get("ideal", 0) > 0:
                        move(f"macrodetails/proportions/{s}-{g}-{m}-{w}-idealproportions", a * b * c * d * who["ideal"])
    for name, by in who.get("face", {}).items():
        folder, name = name.split("/")
        if folder in ("cheek", "ears", "eyes"):
            move(f"{folder}/l-{name}", by), move(f"{folder}/r-{name}", by)
        else:
            move(f"{folder}/{name}", by)
    return points


def joint(points, name):
    return points[group("joint-" + name)].mean(0)


# ------------------------------------------------------------------ Standing as our people stand

import people as P  # noqa: E402
from build import SHOULDER  # noqa: E402

SPINE = P.SPINE
LOWER = 0.024  # how far heads are set down on the neck: the same as people.proportioned
HIM = dict(male=1, old=0.25, muscle=0.72, weight=0.5, ideal=0.6, folk={"caucasian": 1})
HER = dict(male=0, old=0.05, muscle=0.62, weight=0.46, ideal=0.8, folk={"caucasian": 0.65, "african": 0.15, "asian": 0.2})


def ease(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


@functools.lru_cache(None)
def islands():
    """The separate parts of the base's own picture, as lists of faces: head, trunk with limbs, hands and feet."""
    _, spots, faces, corners, groups = base()
    parent = np.arange(len(spots))

    def top(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a
    body = np.nonzero(groups == "body")[0]
    for i in body:
        for c in corners[i][1:]:
            parent[top(c)] = top(corners[i][0])
    found = {}
    for i in body:
        found.setdefault(top(corners[i][0]), []).append(i)
    big = sorted(found.values(), key=lambda f: -len(f))
    points = base()[0]
    side = lambda f: points[[v for i in f for v in faces[i]], 1].mean()  # noqa: E731
    small = sorted(big[2:6], key=side)
    return {"head": big[1], "trunk": big[0], "feet": small[0] + small[1], "hands": small[2] + small[3], "sockets": big[7] + big[8]}


@functools.lru_cache(None)
def beside():
    """Which points are joined to which, for smoothing over the skin."""
    a = np.array([(f[i], f[(i + 1) % len(f)]) for f, g in zip(base()[2], base()[4]) if g == "body" for i in range(len(f))])
    return np.concatenate([a, a[:, ::-1]])


def smoothed(values, times):
    pairs, values = beside(), np.array(values, float)
    count = np.maximum(np.bincount(pairs[:, 0], minlength=len(values)), 1)
    flat = values.reshape(len(values), -1)
    for _ in range(times):
        flat = 0.5 * flat + 0.5 * np.stack([np.bincount(pairs[:, 0], flat[pairs[:, 1], k], len(flat)) for k in range(flat.shape[1])], 1) / count[:, None]
    return flat.reshape(values.shape)


def turn(a, b):
    """The turn that takes one direction to another."""
    a, b = a / np.linalg.norm(a), b / np.linalg.norm(b)
    v = np.cross(a, b)
    k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + k + k @ k / (1 + a @ b)


@functools.lru_cache(None)
def standing(her):
    """The shared body of all men, or of all women, set on our own skeleton with its arms out. Also how each place was moved, for heads to join on to."""
    p = shaped(HER if her else HIM) * 0.1
    p[:, 1] -= p[:13380, 1].min()
    k, inward = (1.06, SHOULDER) if her else (1.04, 0.0)
    at = {n: joint(p, n) for n in ("l-shoulder", "l-elbow", "l-hand", "l-upper-leg", "l-knee", "l-ankle")}
    to = {n: P.grown(P.J(n + "_r")) for n in ("upperarm", "forearm", "hand", "upperleg", "shin", "foot")}
    hip, shoulder = at["l-upper-leg"], at["l-shoulder"]

    def trunk(q):
        q = np.asarray(q, float)
        y = np.interp(q[:, 1], (hip[1] - 1, hip[1], shoulder[1], shoulder[1] + 1), (to["upperleg"][1] - k, to["upperleg"][1], 1.385, 1.385 + k))
        z = q[:, 2] * k + np.interp(q[:, 1], (hip[1], shoulder[1]), (to["upperleg"][2] - k * hip[2], to["upperarm"][2] - k * shoulder[2]))
        return np.stack([q[:, 0] * k, y, z], 1)
    out = trunk(p)
    apart = np.zeros((len(p), 2))
    for s in (1, -1):
        m = np.array((s, 1, 1))
        q = p * m
        # Arm.
        A_ = at["l-upper-leg"]
        S, E, H = at["l-shoulder"], at["l-elbow"], at["l-hand"]
        S2, E2, H2 = (to[n] - (inward, 0, 0) for n in ("upperarm", "forearm", "hand"))
        u, v = (E - S) / np.linalg.norm(E - S), (H - E) / np.linalg.norm(H - E)

        def along(q, a, b, a2, b2):
            way, way2 = (b - a) / np.linalg.norm(b - a), (b2 - a2) / np.linalg.norm(b2 - a2)
            t = (q - a) @ way
            r = (q - a - t[:, None] * way) @ turn(way, way2).T
            return a2 + t[:, None] * way2 * np.linalg.norm(b2 - a2) / np.linalg.norm(b - a) + r * k, t
        upper, t = along(q, S, E, S2, E2)
        lower, t2 = along(q, E, H, E2, H2)
        far = np.linalg.norm(q - S - np.maximum(t, 0)[:, None] * u, axis=1)
        arm = np.where(t > 0.16, 1.0 * (q[:, 0] > 0.20 / 1.04 * (0.82 if her else 1)), ease(-0.03, 0.08, t) * ease(0.125, 0.080, far)) * (q[:, 0] > 0.05) * ease(A_[1] + 0.03, A_[1] + 0.09, q[:, 1])
        bent = ease(-0.045, 0.045, (q - E) @ (u + v) / np.linalg.norm(u + v))[:, None]
        limb = upper * (1 - bent) + lower * bent
        # Leg and foot.
        A, K, F = at["l-upper-leg"], at["l-knee"], at["l-ankle"]
        F2 = to["foot"] * (1, 0, 1) + (0, F[1] * k, 0)
        thigh, t = along(q, A, K, to["upperleg"], to["shin"])
        shin, t2 = along(q, K, F, to["shin"], F2)
        bent = ease(-0.05, 0.05, K[1] - q[:, 1])[:, None]
        leg_ = thigh * (1 - bent) + shin * bent
        foot = (q - F) * k + F2
        bent = ease(0.03, -0.01, q[:, 1] - F[1])[:, None]
        leg_ = leg_ * (1 - bent) + foot * bent
        leg = ease(-0.02, 0.13, A[1] - q[:, 1]) * ease(-0.004, 0.02, q[:, 0])
        for kind, share, moved in ((0, arm, limb), (1, leg, leg_)):
            share = smoothed(share, 8)[:, None]
            out += share * (moved * m - trunk(p))
            apart[:, kind] = np.maximum(apart[:, kind], share[:, 0])
    return p, out, trunk


def headed(points, her):
    """How far each place on the head and neck goes with the head, from the shared body's own shape."""
    p = standing(her)[0]
    y = p[:, 1] + (0.125 if her else 0) + np.clip(p[:, 2] - (0.060 if her else 0.072), 0, 0.055) * 1.0
    return ease(1.415, 1.520, y)


# Where heads are painted and given their hair: millimetres above 1.6 m, as the hair was first made, before the last touch on everyone.
FRAME = {False: (np.array((0, 0.082, 0.040)), 0.1015), True: (np.array((0, 0.080, 0.036)), 0.1050)}


def last(q, her):
    """From the painting frame to where a head stands in the game."""
    q = np.asarray(q, float) * 0.001 + (0, 1.6, 0)
    if her:
        q = (q - (0, 1.56, SPINE + 0.015)) * 0.945 + (0, 1.546, SPINE + 0.015)
    middle = np.array((0, 1.530, SPINE + 0.015))
    return middle + (q - middle) * 1.16 - (0, LOWER, 0)


def unlast(p, her):
    middle = np.array((0, 1.530, SPINE + 0.015))
    q = (np.asarray(p, float) + (0, LOWER, 0) - middle) / 1.16 + middle
    if her:
        q = (q - (0, 1.546, SPINE + 0.015)) / 0.945 + (0, 1.56, SPINE + 0.015)
    return (q - (0, 1.6, 0)) * 1000


def person(who):
    """One person's whole base set on our skeleton: the head their own, the body shared. Returns points, and a way to carry any other shape of them there."""
    her = who["male"] < 0.5
    raw = shaped(who) * 0.1
    raw[:, 1] -= raw[:13380, 1].min()
    eye = (joint(raw, "l-eye") + joint(raw, "r-eye")) / 2
    top = raw[[v for i in islands()["head"] for v in base()[2][i]], 1].max()
    place, size = FRAME[her]
    share = headed(raw, her)[:, None]
    body = standing(her)[1]

    def carried(shape_):
        own = last(((shape_ - eye) * (size / (top - eye[1])) + place) * 1000, her)
        return body * (1 - share) + own * share
    return raw, carried, size / (top - eye[1])
