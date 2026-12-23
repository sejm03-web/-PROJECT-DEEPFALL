"""The five people you can be (0.14.7), made from the base in human.py: who they are, their skin, eyes, hair and expressions.

blender --background --factory-startup --python persons.py -- game 1 2 3 4 5
"""
import os
import sys

import bpy
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
from sculpt import Piece, facing_out, noise, write  # noqa: E402
import hairs as W  # noqa: E402
import human as U  # noqa: E402
import people as P  # noqa: E402
import skins as K  # noqa: E402
from human import ease  # noqa: E402

GREY, RED, BLACK, DARK = (0x2f2b28, 0x625c56, 0x9a928a), (0x2c120b, 0x5e2a17, 0x94532f), (0x070606, 0x120f0e, 0x2a2422), (0x0d0806, 0x20140e, 0x46301f)
OLD_LINES = [([(-1, 118), (14, 121), (30, 118), (42, 113)], 1.3, 0.62), ([(-1, 130), (16, 132), (34, 128)], 1.3, 0.55), ([(4, 141), (20, 141), (32, 137)], 1.1, 0.35),
             ([(5, 96), (6.5, 104), (5, 111)], 1.2, 0.65), ([(51, 85), (58, 91), (64, 95)], 1.0, 0.55), ([(52, 82), (60, 83), (67, 83)], 1.0, 0.55), ([(50, 78), (57, 74), (62, 69)], 1.0, 0.45),
             ([(18, 74), (28, 69), (39, 71), (46, 76)], 1.5, 0.55), ([(14, 51), (22, 43), (28, 31), (30, 20)], 1.8, 0.65), ([(40, 60), (47, 48), (48, 34)], 1.8, 0.35)]
HARD_LINES = [([(5, 96), (6.5, 103), (5, 109)], 1.1, 0.45), ([(18, 74), (28, 70), (39, 72)], 1.4, 0.38), ([(14, 51), (21, 43), (26, 32)], 1.6, 0.42), ([(-1, 121), (16, 124), (32, 120)], 1.2, 0.28)]
PEOPLE = {
    # A grizzled old soldier.
    1: dict(male=1, old=0.55, muscle=0.75, weight=0.5, ideal=0.6, folk={"caucasian": 1},
            face={"chin/chin-width-incr": 0.35, "chin/chin-prominent-incr": 0.3, "head/head-square": 0.35, "nose/nose-hump-incr": 0.3, "cheek/cheek-bones-incr": 0.4, "eyes/eye-height2-incr": 0.4},
            skin="Skin", hair="HairGrey", hairs=GREY, shade=0x4a4744, style="back", beard="long", brow_tall=10.0, brow_wild=1.4, grime=1.0, creases=OLD_LINES, scars=[([(27, 110), (31, 98), (33, 91)], 0.9, -1), ([(36, 70), (40, 59), (39, 48)], 0.9, -1)], iris=(0x71848c, 0x2f3f47), red=0x8f5a4c, rouge=0.55, flush=0.9, socket=0.5, spots=0.10),
    # A red-haired sellsword.
    2: dict(male=1, old=0.12, muscle=0.75, weight=0.5, ideal=0.7, folk={"caucasian": 1},
            face={"head/head-rectangular": 0.3, "chin/chin-width-incr": 0.3, "nose/nose-point-up": 0.2, "mouth/mouth-scale-horiz-incr": 0.2, "cheek/cheek-bones-incr": 0.3},
            skin="SkinPale", hair="HairRed", hairs=RED, shade=0x5a2814, style="rough", beard="goatee", stubble=0.35, brow_tall=8.5, grime=0.9, creases=HARD_LINES[:3], scars=[([(-9, 66), (2, 62), (12, 65)], 0.8, 0)], iris=(0x6c8f6a, 0x2c4230), red=0xa0604f, rouge=0.6, flush=1.0, socket=0.35, freckles=0.22),
    # A tall exile from the south.
    3: dict(male=1, old=0.22, muscle=0.8, weight=0.5, ideal=0.7, folk={"african": 0.85, "caucasian": 0.15},
            face={"head/head-square": 0.2, "cheek/cheek-bones-incr": 0.4, "chin/chin-prominent-incr": 0.3},
            skin="SkinDark", hair="HairBlack", hairs=BLACK, shade=0x120f0e, style="crop", beard="short", brow_tall=8.0, grime=0.8, creases=HARD_LINES, scars=[([(46, 66), (40, 54), (38, 44)], 0.9, -1)], iris=(0x5a3a22, 0x24140a), red=0x6b3a30, rouge=0.5, flush=0.6, socket=0.4),
    # A scarred outcast, shaven and lean.
    4: dict(male=1, old=0.4, muscle=0.7, weight=0.33, ideal=0.5, folk={"caucasian": 0.7, "asian": 0.3},
            face={"cheek/cheek-volume-decr": 0.5, "cheek/cheek-bones-incr": 0.6, "nose/nose-width2-incr": 0.4, "chin/chin-bones-incr": 0.4},
            skin="SkinPale", hair="HairDark", hairs=DARK, shade=0x2c211c, roots=0.50, stubble=0.55, brow_tall=7.0, grime=1.1, creases=HARD_LINES + OLD_LINES[4:7], iris=(0x7f8a8c, 0x30383c), red=0x96594d, rouge=0.5, flush=0.7, socket=0.6,
            scars=[([(20, 116), (25, 103), (30, 93)], 0.8, 1), ([(36, 68), (41, 56), (40, 44), (45, 34)], 0.9, 1)]),
    # A huntress.
    5: dict(male=0, old=0.05, muscle=0.62, weight=0.46, ideal=0.8, folk={"caucasian": 0.65, "african": 0.15, "asian": 0.2},
            face={"cheek/cheek-bones-incr": 0.35, "head/head-oval": 0.3, "chin/chin-prominent-incr": 0.15, "mouth/mouth-lowerlip-volume-incr": 0.2},
            skin="SkinOlive", hair="HairDark", hairs=DARK, shade=0x20140e, style="loose", woman=True, brow_tall=6.2, grime=0.75, creases=[([(18, 74), (28, 70.5), (39, 73)], 1.3, 0.22), ([(5, 97), (6, 103)], 0.9, 0.22)], iris=(0x94683a, 0x3f2612), red=0xa0594c, rouge=0.42, flush=0.75, socket=0.3, lash=0.85, freckles=0.25,
            scars=[([(36, 66), (42, 55), (43, 45)], 0.4, 1)]),
}
MOVES = {
    "Blink": {"eye-{}-closure": 1.0},
    "Strain": {"eyebrows-{}-down": 0.9, "eye-{}-slit": 0.45, "nose-{}-elevation": 0.35, "mouth-compression": 0.40, "mouth-depression": 0.25},
    "Side": {},
    "Up": {"eye-{}-opened-up": 0.35},
}
# The picture: the head as the base lays it out, the throat and top of the chest beside it, and an eyeball. Left, bottom, width, height, in pixels.
SIZE = 2048
HEAD, CHEST, BALL = (4, 2, 1078, 2042), (1100, 8, 940, 440), (1110, 480, 416, 416)
TRESS = (1100, 912, 940, 1128)  # hair: once round the head and a little over, from the throat to the crown
HEAD_AT, CHEST_AT = (0.6405, 0.1485, 0.3540, 0.6705), (0.185, 0.795, 0.385, 0.182)


def onto(box, spots, frame):
    x = (spots[:, 0] - frame[0]) / frame[2] * box[2] + box[0]
    y = (spots[:, 1] - frame[1]) / frame[3] * box[3] + box[1]
    return np.stack([x, y], 1) / SIZE


def cut_out(points):
    """The head's faces, and those of the throat and collar that go with it; and where each corner is in the picture."""
    _, spots, faces, corners, _ = U.base()
    head = U.islands()["head"]
    some = lambda q: q[:, 1].min() > np.where(q[:, 2].mean() > U.SPINE, 1.335, 1.425) and np.abs(q[:, 0]).max() < 0.118  # noqa: E731
    collar = [i for i in U.islands()["trunk"] if some(points[list(faces[i])])]
    laid = {}
    rings, at = [], []
    for box, frame, some in ((HEAD, HEAD_AT, head), (CHEST, CHEST_AT, collar)):
        place = onto(box, spots, frame)
        for i in some:
            ring = []
            for v, c in zip(faces[i], corners[i]):
                key = (v, c)
                if key not in laid:
                    laid[key] = len(at)
                    at.append((v, *place[c]))
                ring.append(laid[key])
            rings.append(tuple(ring))
    at = np.array(at)
    return at[:, 0].astype(int), at[:, 1:], rings


def finer(points, spots, rings, extra, levels=2):
    """The same skin, smoothly divided, with whatever is known at each point carried along."""
    mesh = bpy.data.meshes.new("fine")
    welded, back = np.unique(points.round(7), axis=0, return_inverse=True)
    back = back.ravel()
    first = np.zeros(len(welded), int)
    first[back] = np.arange(len(points))
    mesh.from_pydata(welded.tolist(), [], [tuple(int(back[i]) for i in r) for r in rings])
    layer = mesh.uv_layers.new(name="at")
    layer.data.foreach_set("uv", np.array([spots[i] for r in rings for i in r]).ravel())
    names = list(extra)
    for n in names:
        mesh.attributes.new(n, "FLOAT", "POINT").data.foreach_set("value", np.asarray(extra[n], float)[first])
    thing = bpy.data.objects.new("fine", mesh)
    bpy.context.scene.collection.objects.link(thing)
    d = thing.modifiers.new("d", "SUBSURF")
    d.levels = levels
    made = thing.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    p, n_ = np.zeros(len(made.vertices) * 3), np.zeros(len(made.vertices) * 3)
    made.vertices.foreach_get("co", p)
    made.vertices.foreach_get("normal", n_)
    loops, uv = np.zeros(len(made.loops), int), np.zeros(len(made.loops) * 2)
    made.loops.foreach_get("vertex_index", loops)
    made.uv_layers["at"].data.foreach_get("uv", uv)
    fields = {}
    for n in names:
        fields[n] = np.zeros(len(made.vertices))
        made.attributes[n].data.foreach_get("value", fields[n])
    bpy.data.objects.remove(thing)
    return p.reshape(-1, 3), n_.reshape(-1, 3), loops.reshape(-1, 4), uv.reshape(-1, 2), fields


def hollow(p, n, quads, times):
    """How far each place lies below what is round it, in millimetres."""
    a = np.concatenate([quads[:, [i, (i + 1) % 4]] for i in range(4)])
    a = np.concatenate([a, a[:, ::-1]])
    count = np.maximum(np.bincount(a[:, 0], minlength=len(p)), 1)[:, None]
    q = p
    for _ in range(times):
        q = 0.4 * q + 0.6 * np.stack([np.bincount(a[:, 0], q[a[:, 1], k], len(p)) for k in range(3)], 1) / count
    return ((q - p) * n).sum(1)


def planes(p, n, count, seed):
    """The head as a carver would block it out: broad facets, smaller round the features. Gives which one each point is on, and which way that faces."""
    rng = np.random.default_rng(seed)
    fine = 1 + 1.3 * np.exp(-((p[:, 1] - 62) / 45) ** 2) * (p[:, 2] > 25)
    some = rng.choice(len(p), min(len(p), 9000), replace=False)
    q, want = p[some], fine[some]
    seeds, far = [int(rng.integers(len(q)))], np.full(len(q), 1e9)
    for _ in range(count - 1):
        far = np.minimum(far, np.linalg.norm(q - q[seeds[-1]], axis=1) * want)
        seeds.append(int(np.argmax(far)))
    from mathutils.kdtree import KDTree
    tree = KDTree(count)
    for i, s in enumerate(seeds):
        tree.insert(q[s], i)
    tree.balance()
    at = np.array([tree.find(v)[1] for v in p])
    way = np.stack([np.bincount(at, n[:, k], count) for k in range(3)], 1)
    return at, way / (np.linalg.norm(way, axis=1, keepdims=True) + 1e-9)


def gritty(number, who, tone, at, known, small, large, light, edge, keep):
    """The finish of the weapons, on skin: cut in planes, pale where it is worn, and dirt in everything that folds."""
    g = who.get("grime", 1.0)
    x, y, z = np.abs(known[..., 0]), known[..., 1], known[..., 2]
    grey = (tone * (0.3, 0.55, 0.15)).sum(-1, keepdims=True)
    tone = K.mix(tone, grey * (1.10, 0.98, 0.86), 0.30) * 0.90
    above = ease(-62, -20, y)
    soft = 1 - 0.75 * keep
    tone = tone * (1 + (0.46 * (light - 0.50) * soft * (0.35 + 0.65 * above)))[..., None]
    dark = tone * (0.40, 0.33, 0.29)
    # Hollows and folds.
    tone = K.mix(tone, dark, np.clip(ease(0.10, 0.85, small) * 0.62 + ease(0.6, 3.6, large) * 0.42 * (z > 10), 0, 0.8) * (1 - 0.6 * keep))
    # Worn ridges, as on an old blade.
    broken = ease(-0.35, 0.45, noise(at, 5.0, number + 60))
    tone = K.mix(tone, tone * (1.36, 1.32, 1.26), np.clip(ease(-0.12, -0.75, small) * 0.75 + edge * 0.16, 0, 0.7) * broken * soft * above)
    # Dirt: rubbed in from the hair, down the temples and along the jaw, thin over what is wiped; and specks of it.
    lies = 0.35 + 0.65 * np.maximum(np.maximum(ease(112, 142, y) * ease(168, 146, y), ease(46, 68, x) * ease(135, 105, y)), ease(16, -12, y))
    patch = ease(-0.35, 1.05, noise(at * (1, 0.6, 1), 21.0, number + 61) + 0.30 * noise(at * (1, 0.45, 1), 6.0, number + 62) + 0.16 * noise(at, 1.6, number + 68))
    streak = ease(0.15, 0.75, noise(at * (1, 0.22, 1), 3.2, number + 63))
    tone = K.mix(tone, dark * 1.25, np.clip(patch * lies * 0.50 * g + streak * patch * 0.14 * g, 0, 0.55) * (1 - 0.7 * keep) * above)
    speck = ease(0.52, 0.66, noise(at, 1.7, number + 64)) * ease(-0.1, 0.5, noise(at, 14.0, number + 65))
    tone = K.mix(tone, dark, speck * 0.40 * g * (1 - keep) * above)
    for path, wide, side in who.get("scars", ()):
        # An old cut: a raised pale seam in a sore, dark-edged groove.
        cut = lambda w: K.stroke(known, path, wide * w, side) if side else K.stroke(known + (60, 0, 0), [(a_ + 60, b_) for a_, b_ in path], wide * w, 1)  # noqa: E731,B023
        tone = K.mix(tone, tone * (0.74, 0.46, 0.42), 0.75 * cut(2.4) * (1 - keep))
        tone = K.mix(tone, grey * (1.55, 1.28, 1.14), 0.75 * cut(0.9) * (1 - keep))
    # Brush marks.
    brush = noise(at * (0.5, 1.3, 0.5), 2.4, number + 66) * 0.6 + noise(at, 0.9, number + 67) * 0.4
    return tone * (1 + 0.075 * brush * (1 - 0.5 * keep))[..., None]


def rim(points):
    """The edges of the lids: for each eye the points where the skin turns in to the socket."""
    faces = U.base()[2]
    skin_, inside = {v for i in U.islands()["head"] for v in faces[i]}, {v for i in U.islands()["sockets"] for v in faces[i]}
    both = np.array(sorted(skin_ & inside))
    return [both[points[both, 0] * s > 0] for s in (1, -1)]


def lip_share():
    """How far each point belongs to the lips, from the shapes that swell them."""
    share = np.zeros(len(U.base()[0]))
    for name in ("mouth/mouth-upperlip-volume-incr", "mouth/mouth-lowerlip-volume-incr"):
        at, to = U.shape(name)
        far = np.linalg.norm(to, axis=1)
        share[at] = np.maximum(share[at], far / far.max())
    return share


def paint(number, who, index, spots, rings, q, scalp, path):
    """q: every point of the base in the painting frame."""
    edge = lambda s: q[rim(q)[0 if s > 0 else 1]]  # noqa: E731
    lip = lip_share()
    p, n, quads, uv, extra = finer(q[index], spots, rings, {"lip": lip[index], "ear": U.smoothed(ears(q, scalp), 1)[index]})
    small, large = hollow(p, n, quads, 5), hollow(p, n, quads, 60)
    # The same on both sides, so that they read as bone and not as marks.
    which, way = planes(p * np.where(p[:, :1] < 0, (-1, 1, 1), 1), n * np.where(p[:, :1] < 0, (-1, 1, 1), 1), 150, number)
    sun = np.array((0.0, 0.70, 0.71))
    light = np.clip(way @ sun, -0.2, 1)[which]
    a = np.concatenate([quads[:, [i, (i + 1) % 4]] for i in range(4)])
    turn = a[which[a[:, 0]] != which[a[:, 1]]]
    bend = ((way[which[turn[:, 0]]] - way[which[turn[:, 1]]]) * (p[turn[:, 0]] - p[turn[:, 1]])).sum(1)
    edge_ = np.zeros(len(p))
    np.maximum.at(edge_, turn.ravel(), np.repeat(ease(0.05, 0.40, bend), 2))
    # Their borders are blended, as with a brush.
    b = np.concatenate([a, a[:, ::-1]])
    count = np.maximum(np.bincount(b[:, 0], minlength=len(p)), 1)
    for _ in range(9):
        light = 0.35 * light + 0.65 * np.bincount(b[:, 0], light[b[:, 1]], len(p)) / count
    for _ in range(2):
        edge_ = 0.5 * edge_ + 0.5 * np.bincount(b[:, 0], edge_[b[:, 1]], len(p)) / count
    lid = np.full((len(p), 2), 99.0)
    for s in (1, -1):
        ring = edge(s)
        near_ = np.nonzero((p[:, 0] * s > 0) & (np.linalg.norm(p - ring.mean(0), axis=1) < 40))[0]
        inner, outer = ring[np.argmin(ring[:, 0] * s)], ring[np.argmax(ring[:, 0] * s)]
        level = np.interp(p[near_, 0] * s, (inner[0] * s, outer[0] * s), (inner[1], outer[1]))
        away = np.sqrt(((p[near_, None] - ring[None]) ** 2).sum(-1).min(1))
        upper = p[near_, 1] > level
        lid[near_[upper], 0], lid[near_[~upper], 1] = away[upper], away[~upper]
    # Laid out corner by corner, since one place can be in two parts of the picture.
    order = quads.ravel()
    fields = np.column_stack([p, small, large, extra["lip"], lid, extra["ear"], light, edge_])[order]
    page = K.lay(p[order], np.arange(len(order)).reshape(-1, 4), fields, uv, (SIZE, SIZE), fine=4)
    at, small, large, lip, up, down = page[..., :3], page[..., 3], page[..., 4], page[..., 5], page[..., 6], page[..., 7]
    ear = page[..., 8]
    clean, worn, dirt, flush = (K.rgb(c) for c in K.FLESH[who["skin"]])
    # The painter knows where things are on the first face; this one is laid over it.
    head = np.unique([v for i in U.islands()["head"] for v in U.base()[2][i]])
    h = q[head]
    mid = np.abs(h[:, 0]) < 3
    tip = h[mid & (h[:, 1] > 30) & (h[:, 1] < 75)]
    tip = tip[np.argmax(tip[:, 2])]
    mouth = q[np.argsort(-lip_share())[:60]].mean(0)[1]
    chin = h[mid & (h[:, 2] > 40), 1].min()
    eye = np.abs(q[np.concatenate(rim(q))]).mean(0)
    known = at.copy()
    known[..., 0] *= 30 / eye[0]
    known[..., 1] = np.interp(at[..., 1], (chin - 100, chin, mouth, tip[1], eye[1], eye[1] + 100), (-108, -8, 19, 50, 82, 180))
    known[..., 2] += 82 - tip[2]
    print("PLACES", number, "tip", tip.round(1), "mouth", round(mouth, 1), "chin", round(chin, 1), "eye", eye.round(1), "hollows", np.percentile(small, (2, 50, 98)).round(2), np.percentile(large, (2, 50, 98)).round(2))
    who["mouth_y"] = mouth
    settled = dict(who, mouth_at=mouth, mouth_y=19.0, by_shape=dict(lip=ease(0.30, 0.55, lip), up=up, down=down, ear=ease(0.15, 0.55, ear)))
    tone = K.skin(number, settled, known, 0.5 + np.clip(small, -1, 1) * 0.12, 0.5 + np.clip(large, -4, 4) * 0.018, clean, worn, dirt, flush, at)
    keep = np.maximum(ease(0.25, 0.6, lip), np.maximum(ease(7, 2, up), ease(5, 1.5, down)))
    tone = gritty(number, who, tone, at, known, small, large, page[..., 9], page[..., 10], keep)
    page = np.empty((SIZE, SIZE, 3))
    page[:] = tone
    page[BALL[1]:BALL[1] + BALL[3], BALL[0]:BALL[0] + BALL[2]] = K.eye(who, BALL[2]) * (0.80, 0.77, 0.72)
    page[TRESS[1]:TRESS[1] + TRESS[3], TRESS[0]:TRESS[0] + TRESS[2]] = tresses(number, who)
    image = bpy.data.images.new(f"face {number}", SIZE, SIZE)
    image.pixels[:] = np.concatenate([np.clip(page, 0, 1), np.ones((SIZE, SIZE, 1))], -1).astype(np.float32).ravel()
    image.filepath_raw, image.file_format = path, "JPEG"
    image.save(quality=93)
    return image


def round_and_up(q):
    way = np.asarray(q, float) - W.MIDDLE
    return np.degrees(np.arctan2(way[..., 0], way[..., 2])), np.degrees(np.arctan2(way[..., 1], np.hypot(way[..., 0], way[..., 2])))


def tresses(number, who):
    """Hair and beard as many fine strands lying the way they are combed, some darker and some lighter, gathered into locks."""
    a, e = np.meshgrid(np.linspace(-190, 190, TRESS[2]), np.linspace(-90, 90, TRESS[3]))
    s, c = np.radians(a), np.radians(e)
    p = W.MIDDLE + np.stack([np.sin(s) * np.cos(c), np.sin(c), np.cos(s) * np.cos(c)], -1) * 96
    deep, middle, light = (K.rgb(h) for h in who.get("hairs", DARK))

    def grown(lock, along, seed):
        at = lambda wide, long: np.stack([lock * wide, along * long, np.zeros_like(along)], -1)  # noqa: E731
        t = 0.44 + 0.20 * noise(at(14, 1), 1.0, seed) + 0.17 * noise(at(34, 1.4), 1.0, seed + 1) + 0.20 * noise(at(3.0, 0.5), 1.0, seed + 2)
        t = np.clip(t, 0, 1)[..., None]
        return np.where(t < 0.5, deep + (middle - deep) * t * 2, middle + (light - middle) * (t * 2 - 1))
    # From the crown forwards and down all round for short hair; to the knot for long.
    on_top = grown(W.locks(who.get("style", "crop"), p[..., 0], p[..., 1], p[..., 2]), p[..., 2] / 26, number + 40) if who.get("style") in ("tied", "loose") else grown(a / 11, e / 13, number + 40)
    beard = grown(a / 11 + 0.02 * e, e / 13, number + 50) * 0.92
    share = ease(12, -4, e) * ease(100, 84, np.abs(a))
    return on_top + (beard - on_top) * share[..., None]


def combed(piece, surface, image):
    """Hair takes its colour from its own part of the person's picture."""
    q = (np.array(piece.points) - (0, 1.6, 0)) * 1000
    a, e = round_and_up(q)
    place = lambda a, e: [(TRESS[0] + (a + 190) / 380 * TRESS[2]) / SIZE, (TRESS[1] + (e + 90) / 180 * TRESS[3]) / SIZE]  # noqa: E731
    piece.image, piece.places = image, [place(*w) for w in zip(a, e)]
    over = {}
    for k, (ring, s) in enumerate(piece.faces):
        if s != surface:
            continue
        ring = list(ring)
        if np.ptp(a[ring]) > 180:
            for j, i in enumerate(ring):
                if a[i] < 0:
                    if i not in over:
                        over[i] = len(piece.points)
                        piece.points.append(piece.points[i])
                        piece.weights.append(piece.weights[i])
                        piece.places.append(place(min(a[i] + 360, 190), e[i]))
                    ring[j] = over[i]
        piece.faces[k] = (tuple(ring), "Face")


def ears(q, scalp):
    """Which points belong to the ears: those that stand out from the side of the head."""
    share = np.zeros(len(U.base()[0]))
    for s in "lr":
        at, to = U.shape(f"ears/{s}-ear-scale-incr")
        far = np.linalg.norm(to, axis=1)
        share[at] = far / far.max()
    a, e = round_and_up(q)
    out = np.linalg.norm(q - W.MIDDLE, axis=1) - scalp.radii(a, e)
    return ease(0.0, 0.1, share) * ease(1.0, 3.0, out)


class Skull(W.Scalp):
    """The shape of a head for laying hair on, from its points and faces."""

    def __init__(self, points, faces):
        from mathutils import Vector
        from mathutils.bvhtree import BVHTree
        tree = BVHTree.FromPolygons([Vector(p) for p in points], [tuple(int(i) for i in f) for f in faces])
        a, e = np.meshgrid(np.radians(np.arange(-180, 181, 2.0)), np.radians(np.arange(-88, 90, 2.0)))
        way = np.stack([np.sin(a) * np.cos(e), np.sin(e), np.cos(a) * np.cos(e)], -1).reshape(-1, 3)
        far = []
        for w in way:
            # From outside in, so that ears and lips count.
            hit = tree.ray_cast(Vector(W.MIDDLE + w * 260), Vector(-w))
            far.append(260 - hit[3] if hit[0] is not None else 0)
        far = np.array(far).reshape(a.shape)
        # Without the ears: whatever stands out over less than twenty degrees or so, at the sides.
        ring = far[:, :-1]
        low = np.min([np.roll(ring, k, 1) for k in range(-6, 7)], 0)
        flat = np.max([np.roll(low, k, 1) for k in range(-6, 7)], 0)
        side = np.abs(np.arange(-180, 180, 2.0))
        ring = np.where((side > 68) & (side < 140), np.minimum(ring, flat), ring)
        far = np.concatenate([ring, ring[:, :1]], 1)
        for _ in range(3):
            far[1:-1, 1:-1] = far[1:-1, 1:-1] * 0.5 + (far[:-2, 1:-1] + far[2:, 1:-1] + far[1:-1, :-2] + far[1:-1, 2:]) * 0.125
        self.far = far


def held(points):
    p = np.asarray(points, float)
    lower = P.weigh(p)
    share = ease(1.500, 1.565, p[:, 1] + np.clip(p[:, 2], 0, 0.05) * 1.3)
    out = []
    for w, s in zip(lower, share):
        w = {k: v * (1 - s) for k, v in w.items()}
        w["head"] = w.get("head", 0) + s
        out.append({k: v for k, v in w.items() if v > 0.002})
    return out


def moved(points, mix):
    """The base, in its own measures, with some expressions added."""
    out = points.copy()
    for name, by in mix.items():
        for side in ("left", "right") if "{}" in name else ("",):
            at, to = U.shape("expression/units/caucasian/" + name.format(side))
            np.add.at(out, at, to * by * 0.1)
    return out


def made(number, folder=None):
    who = PEOPLE[number]
    her = bool(who.get("woman"))
    raw, carried, size = U.person(who)
    stands = carried(raw)
    index, spots, rings = cut_out(U.standing(her)[1])
    # Laid just over the body's own throat and collar, which it hides.
    lift = np.zeros_like(stands)
    for f in U.base()[2]:
        if len(f) == 4 and max(f) < 13380:
            n = np.cross(stands[f[2]] - stands[f[0]], stands[f[3]] - stands[f[1]])
            lift[list(f)] += n
    lift /= np.linalg.norm(lift, axis=1, keepdims=True) + 1e-12
    over = (1 - U.headed(raw, her))[:, None] * 0.0012
    q = U.unlast(stands, her)
    scalp = Skull(q, [U.base()[2][i] for i in U.islands()["head"]])
    image = paint(number, who, index, spots, rings, q, scalp, os.path.join(folder or HERE, f"Face_{number}.jpg"))
    piece = Piece(f"Face {number}")
    placed = stands + lift * over
    piece.add(placed[index], rings, "Face", weigh=held)
    piece.image, piece.places, piece.moves = image, spots.tolist(), {}
    for m, mix in MOVES.items():
        to = carried(moved(raw, mix)) - stands
        piece.moves[m] = (placed + to)[index].tolist()
    for side, s in (("l", 1), ("r", -1)):
        ball = raw[U.group(f"helper-{side}-eye")]
        middle, r = (ball.min(0) + ball.max(0)) / 2, np.ptp(ball[:, 0]) / 2
        middle[2] = ball[:, 2].max() - r * 1.06
        points, faces = P.ball(np.zeros(3), 1.0, 12, 20)
        looks = lambda a, b: points @ np.array([[np.cos(a), 0, -np.sin(a)], [0, 1, 0], [np.sin(a), 0, np.cos(a)]]) @ np.array([[1, 0, 0], [0, np.cos(b), -np.sin(b)], [0, np.sin(b), np.cos(b)]]).T  # noqa: E731
        put = lambda q_: carried_eye(q_ * r + middle, raw, who, size)  # noqa: E731,B023
        front = [f for f in faces if points[list(f), 2].max() > -0.2]
        front = facing_out(points, front, np.zeros(3))[1]
        piece.add(put(points), front, "Face", "head")
        piece.places += [[(BALL[0] + (x * 0.49 + 0.5) * BALL[2]) / SIZE, (BALL[1] + (y * 0.49 + 0.5) * BALL[3]) / SIZE] for x, y, _ in points]
        for m in MOVES:
            a, b = {"Side": (np.radians(18), 0), "Up": (0, np.radians(12))}.get(m, (0, 0))
            piece.moves[m] += put(looks(a, b)).tolist()
    out = [piece]
    rng = np.random.default_rng(number)
    for kind, table, name in (("style", W.STYLES, "Hair"), ("beard", W.BEARDS, "Beard")):
        if who.get(kind):
            grown = Piece(f"{name} {number}")
            table[who[kind]](grown, who, scalp, rng)
            combed(grown, who["hair"], image)
            grown.points = U.last((np.array(grown.points) - (0, 1.6, 0)) * 1000, her).tolist()
            out.append(grown)
    return out


def carried_eye(points, raw, who, size):
    her = who["male"] < 0.5
    eye = (U.joint(raw, "l-eye") + U.joint(raw, "r-eye")) / 2
    return U.last(((points - eye) * size + U.FRAME[her][0]) * 1000, her)


def bodies():
    """The shared bodies, bare to the wrist, and their feet: his, then hers."""
    out = []
    faces = U.base()[2]
    for her in (False, True):
        p = U.standing(her)[1].copy()
        # What is always under a shirt and breeches is plain and drawn in a little, so that it never comes through them.
        x, y = np.abs(p[:, 0]), p[:, 1]
        under = ease(0.60, 0.70, y) * ease(1.43, 1.36, y) * ease(0.36, 0.28, x)
        p += (U.smoothed(p, 40) - p) * under[:, None]
        out_ = np.zeros_like(p)
        for f in faces:
            if len(f) == 4 and max(f) < 13380:
                out_[list(f)] += np.cross(p[f[2]] - p[f[0]], p[f[3]] - p[f[1]])
        out_ /= np.linalg.norm(out_, axis=1, keepdims=True) + 1e-12
        # The head brings its own throat and collar.
        throat = ease(1.325, 1.350, y) * ease(0.140, 0.118, x)
        p -= out_ * (np.maximum((0.008 + 0.008 * ease(1.12, 1.20, y) * ease(1.40, 1.34, y) * ease(0.19, 0.15, x)) * under, 0.004 * throat))[:, None]
        high = U.headed(p, her)
        for name, part in (("Body", "trunk"), ("Feet", "feet")):
            some = [faces[i] for i in U.islands()[part] if part == "feet" or high[list(faces[i])].min() < 0.03]
            used = np.unique(np.concatenate([np.array(f) for f in some]))
            place = np.full(len(p), -1)
            place[used] = np.arange(len(used))
            surface = ["Linen" if her and name == "Body" and 1.18 < p[list(f), 1].mean() < 1.335 and np.abs(p[list(f), 0]).max() < 0.20 else "Skin" for f in some]
            shifted = lambda q, i=U.SHOULDER if her else 0: P.weigh(q + np.sign(q[:, :1]) * (1, 0, 0) * i * ease(0.12, 0.17, np.abs(q[:, :1])))  # noqa: E731
            weigh = shifted if name == "Body" else (lambda q: P.weigh(q, lambda n: n.startswith(("shin", "foot", "toes"))))
            out.append(Piece(name + (" F" if her else "")).add(p[used], [tuple(place[list(f)]) for f in some], surface, weigh=weigh))
    return out


def crowns(her):
    """Every man's bare head, or every woman's, as it stands in the game: for fitting helmets."""
    head = np.unique([v for i in U.islands()["head"] for v in U.base()[2][i]])
    out = []
    for who in PEOPLE.values():
        if bool(who.get("woman")) == her:
            raw, carried, _ = U.person(who)
            out.append(carried(raw)[head])
    return np.concatenate(out)


def whole(her):
    """The shared body with its throat and collar, for clothes to be fitted over."""
    out = next(p for p in bodies() if p.name == ("Body F" if her else "Body"))
    stands = U.standing(her)[1]
    index, _, rings = cut_out(stands)
    return out.add(stands[index], rings, "Skin", "neck")


def for_the_game(number):
    pieces = made(number, os.path.join(HERE, "..", "Assets", "_Project", "Models", "People"))
    write(pieces, {}, os.path.join(HERE, f"Head_{number}.txt"))
    return pieces


if __name__ == "__main__":
    import time
    began = time.time()
    asked = sys.argv[sys.argv.index("--") + 1:]
    for number in map(int, asked[1:]):
        print("FACE", number, [(p.name, len(p.faces)) for p in for_the_game(number)], round(time.time() - began, 1))
