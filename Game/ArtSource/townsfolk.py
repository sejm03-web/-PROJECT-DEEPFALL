"""The seven people of the hideout (0.12.11), each dressed for their trade. Run with:

blender --background --factory-startup --python townsfolk.py -- [picture folder or -] [names]
"""
import copy
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
os.environ["DEEPFALL_OUT"] = os.path.join(HERE, "Townsfolk")
from monsters import *  # noqa: E402,F403
import monsters as M  # noqa: E402
import human as U  # noqa: E402
import persons as H  # noqa: E402
import build as W  # noqa: E402

WHITE = (0x4a4744, 0x857f77, 0xbab3a8)
# Who they are, for the painters of our own people (persons.py), so that they are made as the players are (0.14.8).
H.PEOPLE.update({
    # Hild: freckled and strong-jawed, red hair tied back from the fire, and soot from it.
    11: dict(male=0, old=0.18, muscle=0.75, weight=0.52, ideal=0.6, folk={"caucasian": 1},
             face={"chin/chin-width-incr": 0.5, "chin/chin-bones-incr": 0.35, "head/head-square": 0.3, "cheek/cheek-bones-incr": 0.35, "nose/nose-hump-incr": 0.15},
             skin="SkinPale", hair="HairRed", hairs=H.RED, shade=0x5a2814, style="loose", woman=True, brow_tall=7.2, grime=1.25, creases=[([(18, 74), (28, 70.5), (39, 73)], 1.3, 0.26), ([(5, 97), (6, 103)], 0.9, 0.26)],
             iris=(0x6f8f7a, 0x2c4236), red=0xa35f4e, rouge=0.5, flush=1.0, socket=0.35, freckles=0.6, lash=0.6, scars=[([(30, 112), (36, 104), (38, 97)], 0.6, -1)]),
    # Bram: bald, broad and black-bearded, with a nose broken more than once.
    12: dict(male=1, old=0.38, muscle=0.9, weight=0.72, ideal=0.4, folk={"caucasian": 1},
             face={"head/head-square": 0.5, "chin/chin-width-incr": 0.5, "nose/nose-width2-incr": 0.6, "nose/nose-hump-incr": 0.5, "eyebrows/eyebrows-trans-down": 0.3},
             skin="SkinOlive", hair="HairBlack", hairs=H.BLACK, shade=0x2a221e, roots=0.35, beard="full", brow_tall=10.0, brow_wild=0.8, grime=0.95, creases=H.HARD_LINES + H.OLD_LINES[4:6], scars=[([(-8, 74), (1, 71), (9, 75)], 0.8, 0)],
             iris=(0x5e4327, 0x26170b), red=0x8d5244, rouge=0.55, flush=0.9, socket=0.45),
    # Odo: well fed, with a grey moustache and quick eyes.
    13: dict(male=1, old=0.5, muscle=0.35, weight=0.95, ideal=0.2, folk={"caucasian": 1},
             face={"head/head-round": 0.5, "cheek/cheek-volume-incr": 0.6, "nose/nose-width2-incr": 0.3, "chin/chin-jaw-drop-incr": 0.2},
             skin="Skin", hair="HairGrey", hairs=H.GREY, shade=0x4a4744, style="crop", beard="moustache", stubble=0.3, brow_tall=8.5, grime=0.6, creases=H.OLD_LINES[3:8],
             iris=(0x6d8794, 0x2c3f4a), red=0x9f5a4a, rouge=0.8, flush=1.3, socket=0.3),
    # Maud: past sixty, lined and kind.
    14: dict(male=0, old=0.85, muscle=0.4, weight=0.55, ideal=0.3, folk={"caucasian": 1},
             face={"cheek/cheek-volume-incr": 0.2, "head/head-oval": 0.3},
             skin="Skin", hair="HairGrey", hairs=WHITE, shade=0x857f77, style="tied", woman=True, brow_tall=5.6, grime=0.55, creases=H.OLD_LINES, iris=(0x7d94a0, 0x3a4c57), red=0x96584c, rouge=0.55, flush=0.9, socket=0.4, lash=0.35),
    # Sable: pale and sharp, seldom out of a cellar.
    15: dict(male=1, old=0.3, muscle=0.45, weight=0.25, ideal=0.5, folk={"caucasian": 0.75, "asian": 0.25},
             face={"cheek/cheek-volume-decr": 0.4, "cheek/cheek-bones-incr": 0.6, "head/head-rectangular": 0.4, "nose/nose-hump-incr": 0.4, "chin/chin-prominent-incr": 0.35},
             skin="SkinPale", hair="HairBlack", hairs=H.BLACK, shade=0x1a1614, beard="short", brow_tall=6.5, grime=0.8, creases=H.HARD_LINES, iris=(0x8fa06a, 0x3c4a24), red=0x8a544c, rouge=0.3, flush=0.4, socket=0.6),
    # Vey: grey at the temples, scarred, and unimpressed.
    16: dict(male=1, old=0.45, muscle=0.8, weight=0.5, ideal=0.7, folk={"african": 0.85, "caucasian": 0.15},
             face={"head/head-rectangular": 0.35, "cheek/cheek-bones-incr": 0.4, "chin/chin-width-incr": 0.4},
             skin="SkinDark", hair="HairGrey", hairs=H.GREY, shade=0x3c3835, style="crop", beard="short", brow_tall=8.5, grime=0.7, creases=H.HARD_LINES + H.OLD_LINES[4:7], iris=(0x5a3a22, 0x24140a), red=0x6b3a30, rouge=0.5, flush=0.6, socket=0.45,
             scars=[([(22, 114), (28, 102), (34, 88), (38, 72)], 1.1, 1), ([(44, 62), (39, 52)], 0.8, -1)]),
    # Ansel: old and long-faced, with a scholar's beard.
    17: dict(male=1, old=0.9, muscle=0.35, weight=0.35, ideal=0.4, folk={"caucasian": 1},
             face={"head/head-rectangular": 0.6, "nose/nose-hump-incr": 0.5, "cheek/cheek-volume-decr": 0.3},
             skin="SkinPale", hair="HairGrey", hairs=WHITE, shade=0x857f77, style="back", beard="long", brow_tall=10.5, brow_wild=1.5, grime=0.5, creases=H.OLD_LINES, iris=(0x7c8f9c, 0x35454f), red=0x8f5a4e, rouge=0.5, flush=0.8, socket=0.55, spots=0.12),
})
HAT = Piece("Head")
# The players' own hands (0.15.4), with every finger free, where the monsters' close as one.
for _e, _E in (("_l", ".L"), ("_r", ".R")):
    for _f in P.FINGERS:
        for _i in (1, 2, 3):
            NAMES[f"{_f}_0{_i}{_e}"] = f"{_f}_0{_i}{_E}"


def ready_made(source, wanted):
    """One piece of what the players wear, as it was written for the game: it already stands as it should."""
    piece, on = Piece(wanted), False
    piece.places = []
    for line in open(os.path.join(HERE, source)):
        k = line.split()
        if k[0] == "piece":
            on = k[1] == wanted.replace(" ", "_")
        elif on and k[0] == "v":
            piece.points.append([float(q) for q in k[1:4]])
            piece.weights.append({n: float(s) for n, s in (w.split(":") for w in k[4:] if w[0] != "@")})
            piece.places.append([float(q) for q in k[-1][1:].split(",")] if k[-1][0] == "@" else None)
        elif on and k[0] == "f":
            piece.faces.append((tuple(int(i) for i in k[2:]), k[1]))
    return piece


class HerBuild(Build):
    """As a man's, but her arms begin closer in."""

    def joints(self):
        was = P.JOINTS
        moved = {}
        for name, (parent, at) in was.items():
            arm = name.startswith(("upperarm", "forearm", "hand")) or "_0" in name and not name.startswith("spine")
            s = -1 if at[0] < 0 else 1
            moved[name] = (parent, (at[0] - s * W.SHOULDER, *at[1:]) if arm else at)
        P.JOINTS = moved
        try:
            return super().joints()
        finally:
            P.JOINTS = was


def fitted(piece, her):
    """Drawn out and set on the bodies our people now have, as everything the players wear is."""
    piece.points = list(P.proportioned(P.grown(piece.points), her))
    return piece


def person(name, number, dress, build, her=False, gloved=False, wound=False):
    """Dresses someone, cut to a woman's shape if need be, and gives them their own head. Returns all their pieces in our own rig, and their build."""
    # Hands in keeping with their height: ours are made large, to be seen holding a weapon (0.14.10).
    build.size.setdefault("hand", (0.90, 0.88, 0.88))
    clothes = Piece("Shirt " + name)
    HAT.__init__("Head")
    APRONS.clear()
    dress(clothes)

    if her:
        clothes, hat = W.hers(clothes, 0.030), W.hers(HAT) if HAT.points else copy.deepcopy(HAT)
    else:
        hat = copy.deepcopy(HAT)
    fitted(clothes, her).name = "Shirt " + name
    P.Snug.over(clothes, H.whole(her))
    if not her:
        P.Snug.hang(clothes)
    for each in APRONS:
        tie_on(clothes, her, **each)
    # Bare forearms, wherever a sleeve stops short: these already stand as they should.
    arms = next(p for p in H.bodies() if p.name == ("Body F" if her else "Body"))
    # Their ends go in under the skin of the hand, as the players' do.
    q = np.array(arms.points)
    thin = 1 - 0.18 * np.clip((np.abs(q[:, 0]) - (0.664 if her else 0.700)) / 0.02, 0, 1)
    q[:, 1], q[:, 2] = 1.385 + (q[:, 1] - 1.385) * thin, -0.04 + (q[:, 2] + 0.04) * thin
    arms.points = q.tolist()
    put(clothes, arms, None, lambda p: np.abs(p[:, 0]) < 0.40)
    extra = []
    if wound:
        # The strips the players wear (0.16.1).
        extra = [ready_made("Gloves.txt", "Wraps")]
        extra[0].name = f"Wraps of {number}"
    hands = ready_made("Gloves.txt", "Hands 2" + " F" * her) if gloved else ready_made("Hands.txt", "Hands" + " F" * her)
    hands.name = ("Gloves of " if gloved else "Hands of ") + str(number)
    head = H.made(number, os.path.join(HERE, "..", "Assets", "_Project", "Models", "People"))
    if hat.points:
        fitted(hat, her)
        q = np.concatenate([np.array(p.points) for p in head if not p.name.startswith("Beard")])
        P.Snug.helmet(hat, q[q[:, 1] > 1.56])
        put(clothes, hat)
    clothes.name = name
    clothes.faces = [(f, H.PEOPLE[number]["skin"] if s == "Skin" else s) for f, s in clothes.faces]
    return [clothes, hands] + extra + head, build


def write_person(pieces, build):
    """Stands them in their own build, and writes them with the monsters' bones. A face takes its expressions along."""
    old, new, change = build.joints()
    shaped = lambda q, w: bend(np.array(q, float), w, old, new, change)  # noqa: E731
    points = [shaped(p.points, p.weights) for p in pieces]
    everything = np.concatenate(points)
    low, high = everything[:, 1].min(), everything[:, 1].max()
    by, middle = build.height / (high - low), np.array((0, low, (new["foot_l"][2] + new["foot_r"][2]) / 2 + 0.03))
    joints = {n: (q - middle) * by for n, q in new.items()}
    was = len(pieces[0].faces)
    seen(pieces[0], points[0])
    print("PEOPLE", pieces[0].name, was, "faces, seen", len(pieces[0].faces))
    keep = {}
    for name, (parent, _) in P.JOINTS.items():
        if NAMES[name] not in keep:
            keep[NAMES[name]] = (NAMES[parent] if parent else None, joints[name])

    done = []
    for piece, q in zip(pieces, points):
        out = Piece(piece.name)
        out.points, out.faces = ((q - middle) * by).tolist(), piece.faces
        for w in piece.weights:
            share = {}
            for n, v in w.items():
                share[NAMES[n]] = share.get(NAMES[n], 0) + v
            out.weights.append(share)
        if hasattr(piece, "places"):
            out.places, out.image = piece.places, getattr(piece, "image", None)
        if hasattr(piece, "moves"):
            out.moves = {m: ((shaped(to, piece.weights) - middle) * by).tolist() for m, to in piece.moves.items()}
        done.append(out)
    path = os.path.join(os.environ["DEEPFALL_OUT"], pieces[0].name + ".txt")
    write(done, keep, path)
    with open(path, "a", newline="\n") as out:
        out.write(f"height {build.height:.5f}\n")
    return done, joints


APRONS = []


def apron(piece, surface, bib=1.375, low=0.50, wide=62, ties="Cord", ragged=0.0, seed=1, bib_wide=44, full=0.0, pocket=True):
    """A work apron. It is tied on last, over whatever its wearer has on by now, once that has been cut to their shape."""
    APRONS.append(dict(before=len(piece.points), surface=surface, bib=bib, low=low, wide=wide, ties=ties, ragged=ragged, seed=seed, bib_wide=bib_wide, full=full, pocket=pocket))


def taut(r, a):
    """Cloth drawn across a hollow does not go down into it: a, the angles round; r, how far out."""
    out = r.copy()
    for j in range(len(a)):
        for k in range(j + 2, len(a)):
            i = np.arange(j + 1, k)
            if a[k] - a[j] < 2.9:
                out[i] = np.maximum(out[i], r[j] * r[k] * np.sin(a[k] - a[j]) / (r[j] * np.sin(a[i] - a[j]) + r[k] * np.sin(a[k] - a[i])))
    return out


def hung(r, y):
    """Cloth held at both ends hangs straight from whatever stands out most."""
    out = r.copy()
    for j in range(len(y)):
        for k in range(j + 2, len(y)):
            i = np.arange(j + 1, k)
            out[i] = np.maximum(out[i], r[j] + (r[k] - r[j]) * (y[i] - y[j]) / (y[k] - y[j]))
    return out


def tie_on(clothes, her, before, surface, bib, low, wide, ties, ragged, seed, bib_wide, full, pocket):
    """One sheet from the breast to the hem, lying over the chest it is worn on, with its strap and its tapes (0.14.9)."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree

    def moved(q):
        q = np.array(q, float)
        flat = q.reshape(-1, 3)
        return np.array(P.proportioned(P.grown(W.drawn(flat, 0.030) if her else flat), her)).reshape(q.shape)

    under = [f for f, _ in clothes.faces if max(f) < before]
    tree = BVHTree.FromPolygons([Vector(q) for q in clothes.points], under)

    def reach(q):
        """Which way out each place is from the middle, and how far out the clothes come there."""
        q = np.asarray(q, float)
        way = q - np.stack([q[..., 0] * 0, q[..., 1], q[..., 0] * 0 + SPINE], -1)
        r = np.linalg.norm(way, axis=-1)
        way = way / r[..., None]
        out = r.copy()
        for at in np.ndindex(r.shape):
            middle = np.array((0, q[at][1], SPINE))
            hit, _, _, _ = tree.ray_cast(Vector(middle + way[at] * 0.55), Vector(-way[at]), 0.55)
            if hit is not None:
                out[at] = np.linalg.norm(np.array(hit) - middle)
        return way, out, r

    def set_out(q, way, r):
        return np.stack([way[..., 0] * r, q[..., 1], SPINE + way[..., 2] * r], -1)

    cols, tops, downs = 13, 9, 8
    plan = []
    for y in np.linspace(bib, 1.030, tops):
        k = (bib - y) / (bib - 1.030)
        half = bib_wide + (wide - bib_wide) * k ** 2.2
        pts, _ = G.around("coat", 1, [y], np.radians(np.linspace(-half, half, cols)), A.middle)
        plan.append(pts[0])
    a = np.linspace(-1, 1, cols)
    for t in np.linspace(0, 1, downs)[1:]:
        row = plan[tops - 1].copy()
        row[:, 1] = 1.030 + (low - 1.030) * t
        row[:, 0] *= 1 + (0.16 + full * 0.5) * t
        row[:, 2] = SPINE + (row[:, 2] - SPINE) * (1 + 0.20 * np.sin(min(t * 2.2, 1.57)) + full * t ** 0.7) + (0.004 + 0.016 * t) * np.cos(a * 11 + seed)
        plan.append(row)
    plan = np.array(plan)
    if ragged:
        plan[-1, :, 1] += np.random.default_rng(seed).uniform(0, ragged, cols)
    q = moved(plan)
    way, body, drawn_ = reach(q)
    turn = np.arctan2(way[..., 0], way[..., 2])
    # Clear of whatever stands out between one corner of the sheet and the next, too.
    wide_ = np.pad(body, 1, mode="edge")
    r = np.max([wide_[1 + i:1 + i + body.shape[0], 1 + j:1 + j + cols] for i in (-1, 0, 1) for j in (-1, 0, 1)], 0) * 0.65 + body * 0.35 + 0.012
    for _ in range(2):
        r[:tops] = [taut(r[n], turn[n]) for n in range(tops)]
        r[:tops] = np.array([hung(r[:tops, c], -q[:tops, c, 1]) for c in range(cols)]).T
    r[tops:] = np.maximum(r[tops:], drawn_[tops:])
    sheet_ = set_out(q, way, r)
    spine, legs = G.spines(plan[:tops].reshape(-1, 3)), A.with_legs(plan[tops:].reshape(-1, 3))
    held = spine + legs
    clothes.add(*G.plate(sheet_, way, 0.0, 0.005), surface, weigh=lambda _: held + held)
    # A turned hem down each side and along the bib.
    for line, w in ((sheet_[:, 0], held[0::cols]), (sheet_[:, -1], held[cols - 1::cols]), (sheet_[0], held[:cols])):
        path = line + (way[:, 0] if len(line) == len(sheet_) else way[0]) * 0.001
        clothes.add(*G.tube(path, 0.0036, 4), surface, weigh=lambda p, w=w: [w[int(np.argmin(np.linalg.norm(line - at, axis=1)))] for at in p])
    if pocket:
        # A pouch pocket sewn on below the waist, gaping a little.
        c0, n0 = cols // 2, tops
        patch = sheet_[n0:n0 + 3, c0 - 2:c0 + 3].copy() + way[n0:n0 + 3, c0 - 2:c0 + 3] * np.array((0.013, 0.008, 0.005))[:, None, None]
        w = [held[(n0 + i) * cols + c0 - 2 + j] for i in range(3) for j in range(5)]
        clothes.add(*G.plate(patch, way[n0:n0 + 3, c0 - 2:c0 + 3], 0.0, 0.004), surface, weigh=lambda _: w + w)
        clothes.add(*G.tube(patch[0], 0.0042, 4), ties, weigh=lambda p: [w[2]] * len(p))

    # The strap: from each corner of the bib up over the shoulder beside the neck, meeting behind.
    middle = np.array((0, float(moved([(0, 1.36, SPINE)])[0, 1]), SPINE))
    cloth_ = ties if ties != "Cord" else surface
    for s, corner in ((-1, sheet_[0, 1]), (1, sheet_[0, -2])):
        if corner[0] * s < 0:
            corner = corner * (-1, 1, 1)
        first = np.arctan2(corner[1] - middle[1], corner[2] - SPINE)
        turns = np.linspace(first, np.radians(172), 26)
        x = np.interp(turns, (first, np.radians(80), np.radians(110), np.radians(172)), (abs(corner[0]), 0.088, 0.084, 0.006)) * s
        ways = np.stack([turns * 0, np.sin(turns), np.cos(turns)], -1)
        far = np.zeros((3, len(turns)))
        for i, d in enumerate((-0.013, 0.0, 0.013)):
            for k in range(len(turns)):
                hit, _, _, _ = tree.ray_cast(Vector((x[k] + d, *(middle + ways[k] * 0.45)[1:])), Vector(-ways[k]), 0.45)
                far[i, k] = np.linalg.norm((np.array(hit) - middle)[1:]) if hit is not None else 0.08
            far[i] = taut(np.maximum(far[i], np.maximum(np.roll(far[i], 1), np.roll(far[i], -1)) * 0.995), turns)
        far[:, 0] = np.hypot(corner[1] - middle[1], corner[2] - SPINE) - 0.004
        far = np.maximum(far, far.max(0) - 0.006) + 0.005
        rows = np.stack([np.stack([x + d, middle[1] + np.sin(turns) * f, SPINE + np.cos(turns) * f], -1) for d, f in zip((-0.013, 0.0, 0.013), far)])
        w = P.weigh(rows[1], lambda n: n.startswith("spine"), 1.6)
        clothes.add(*G.plate(rows, np.broadcast_to(ways, rows.shape), 0.0, 0.004), cloth_, weigh=lambda _: w * 6)
        clothes.add(*stud(rows[1, 1] + ways[1] * 0.002, ways[1], 0.008, 5), "Brass" if surface == "Leather" else cloth_, weigh=lambda p: [w[1]] * len(p))

    # Its tapes go round the waist and are knotted behind.
    round_ = np.radians(np.arange(28) * 360 / 28 - 180)
    ring = moved(G.around("coat", 1, [1.036], round_, A.middle)[0][0])
    w_, body, _ = reach(ring)
    at = np.arctan2(w_[:, 0], w_[:, 2])
    front = np.interp(at, turn[tops - 1], r[tops - 1], left=0, right=0)
    out = np.maximum(body + 0.005, front + 0.004)
    out = np.maximum(out, (np.roll(out, 1) + np.roll(out, -1)) / 2)
    ring = set_out(ring, w_, out)
    rows = np.stack([ring + (0, 0.012, 0), ring - (0, 0.012, 0)])
    clothes.add(*G.plate(rows, np.stack([w_, w_]), 0.0, 0.005, True), ties if ties != "Cord" else surface, weigh=lambda p: [{"spine_01": 0.6, "spine_02": 0.4}] * len(p))
    back = ring[0]
    knot = [{"spine_01": 1.0}]
    clothes.add(*box(back + (0, 0, -0.010), (0.034, 0.032, 0.020), (0, 0, -1)), ties if ties != "Cord" else surface, weigh=lambda p: knot * len(p))
    for s, long in ((-1, 0.20), (1, 0.16)):
        tail = np.array([back + (s * 0.010, 0, -0.012), back + (s * 0.035, -long * 0.45, -0.024), back + (s * 0.042, -long, -0.030)])
        rows = np.stack([tail - (0.011, 0, 0), tail + (0.011, 0, 0)])
        clothes.add(*G.plate(rows, np.broadcast_to(np.array((0.0, 0.0, -1.0)), rows.shape), 0.0, 0.004), ties if ties != "Cord" else surface, weigh=lambda p: knot * len(p))
    if surface == "Leather":
        clothes.add(*stud(ring[14] + w_[14] * 0.004, w_[14], 0.016, 4), "Brass", weigh=lambda p: knot * len(p))


def wide_sleeves(piece, surface, trim=None, near=0.20, much=1.0):
    for s, end in SIDES:
        a = np.arange(16) * 2 * np.pi / 16
        rings = []
        for x, r in ((near, 0.082), (0.36, 0.074), (0.470, 0.072), (0.560, 0.080), (0.650, 0.080 + 0.020 * much), (0.715, 0.082 + 0.040 * much)):
            wave = 1 + 0.05 * np.sin(a * 5 + x * 9) * max(0, x - 0.40) * 3
            rings.append(np.stack([np.full(16, x) - 0.03 * np.cos(a) * max(0, x - 0.47) * 3, 1.378 + np.cos(a) * r * wave, SPINE + np.sin(a) * r * 0.92 * wave], -1))
        rings = np.array(rings) * (s, 1, 1)
        out = np.stack([a * 0, np.cos(a), np.sin(a)], -1)
        if s < 0:
            rings, out = rings[:, ::-1], out[::-1]
        piece.add(*G.plate(rings, np.broadcast_to(out, rings.shape), 0.0, 0.005, True), surface, weigh=lambda p, e=end: P.weigh(p, lambda n: n in ("upperarm" + e, "forearm" + e, "shoulder" + e), 1.5))
        if trim:
            piece.add(*G.tube(rings[-1], 0.0062, 4, True), trim, "forearm" + end)


def mantle(piece, surface, collar=None):
    A.throat(piece, collar or surface, ((1.575, 0.074, 0.064, 0.086), (1.530, 0.084, 0.074, 0.090), (1.480, 0.116, 0.098, 0.112), (1.450, 0.160, 0.112, 0.132)), 0.006)
    A.throat(piece, surface, ((1.485, 0.122, 0.104, 0.118), (1.450, 0.190, 0.132, 0.150), (1.390, 0.244, 0.158, 0.184), (1.310, 0.266, 0.172, 0.200)), 0.007, ("neck", "spine_04", "spine_03", "shoulder_l", "shoulder_r"))


def pouch(piece, turn, y=0.985, size=(0.085, 0.085, 0.040), surface="Leather", over=0.048):
    p, w = G.around("coat", 1, [y], [np.radians(turn)], A.middle)
    piece.add(*box(p[0][0] + w[0][0] * over, size, w[0][0]), surface, "spine_01")
    piece.add(*stud(p[0][0] + w[0][0] * (over + size[2] * 0.55) - (0, size[1] * 0.15, 0), w[0][0], 0.009, 4), "Brass", "spine_01")


def flask(piece, turn, y, glass, size=1.0, over=0.062):
    """A stoppered bottle hung at the belt."""
    p, w = G.around("coat", 1, [y], [np.radians(turn)], A.middle)
    at, a = p[0][0] + w[0][0] * over, np.arange(8) * np.pi / 4
    rows = np.array([[at + np.array((np.sin(q) * r, h, np.cos(q) * r)) * size for q in a] for h, r in ((0.052, 0.009), (0.030, 0.010), (0.012, 0.028), (-0.018, 0.034), (-0.040, 0.022))])
    piece.add(*G.plate(rows, np.broadcast_to(np.stack([np.sin(a), a * 0, np.cos(a)], -1), rows.shape), 0.0, 0.003, True), glass, "spine_01")
    piece.add(*facing_out(np.array(rows[-1]), [tuple(range(8))], at), glass, "spine_01")
    piece.add(*G.tube([at + (0, 0.046 * size, 0), at + (0, 0.068 * size, 0)], 0.0095 * size, 6), "Cork", "spine_01")
    piece.add(*G.tube([at + (0, 0.050 * size, 0), p[0][0] + w[0][0] * 0.030 + (0, 0.085, 0)], 0.0035, 4), "Cord", "spine_01")


# ------------------------------------------------------------------ The seven

def hild():
    def dress(piece):
        put(piece, worn("Shirt"))
        sleeves(piece, "Linen", 0.20, 0.44, 0.012)
        for s, end in SIDES:
            a = np.arange(12) * np.pi / 6
            piece.add(*G.tube(np.stack([np.full(12, s * 0.445), 1.385 + np.cos(a) * 0.056, SPINE + np.sin(a) * 0.054], -1), 0.0135, 5, True), "Linen", "upperarm" + end)
        G.trousers(piece, "Cloth", 0.10, 0.009)
        G.boot(piece, "Leather", 0.36, 0.011)
        apron(piece, "Leather", 1.385, 0.46, 66, "Leather", 0.02, 3)

        pouch(piece, 74)
        # Tongs through the belt.
        for d in (0.0, 0.022):
            piece.add(*G.tube([(-0.205 - d, 1.10, 0.010), (-0.212 - d * 0.4, 0.98, 0.018), (-0.222 + d, 0.80, 0.030), (-0.226 + d * 1.2, 0.74, 0.034)], 0.006, 4), "DarkIron", weigh=lambda p: [{"spine_01": 1.0}] * len(p))
    return person("Hild", 11, dress, HerBuild({"upperarm": (1.0, 1.10, 1.10), "forearm": (1.0, 1.06, 1.06), "spine_04": (1.05, 1.0, 1.03)}, {"spine_04": 3, "neck": 4}, 1.76), her=True, gloved=True)


def bram():
    def dress(piece):
        G.arming_coat(piece, "Cloth", 0.80, 0.60, 0.016, 1.0)
        G.trousers(piece, "Leather", 0.10, 0.009)
        G.boot(piece, "Leather", 0.40, 0.012)
        guard = Piece("p")
        G.pauldrons(guard, "Steel", "Brass", "Brass")
        middle = np.array([np.array(guard.points)[list(f)].mean(0) for f, _ in guard.faces])
        put(piece, guard, None, lambda p: p[:, 0] < 0)
        strap(piece, [(1.440, 58), (1.380, 36), (1.300, 12), (1.200, -18), (1.110, -48), (1.050, -74)], over=0.036, wide=0.019, guide="coat")
        strap(piece, [(1.440, 122), (1.340, 150), (1.220, 178), (1.110, 208), (1.050, 236)], over=0.034, wide=0.019, guide="coat")
        A.belt(piece, 1.030, 0.030)
        pouch(piece, -58, 0.985, (0.10, 0.09, 0.045))
        # A small hammer in a loop.
        piece.add(*G.tube([(0.218, 1.060, 0.0), (0.232, 0.830, 0.012)], 0.011, 6), "Walnut", "spine_01")
        piece.add(*box(np.array((0.217, 1.075, 0.0)), (0.10, 0.038, 0.038), (1, 0, 0)), "DarkIron", "spine_01")
    return person("Bram", 12, dress, Build({"spine_01": (1.10, 1, 1.16), "spine_02": (1.12, 1, 1.20), "spine_03": (1.08, 1, 1.10), "upperarm": (1.0, 1.08, 1.08), "neck": (1.08, 0.94, 1.08)}, {"spine_04": 5, "neck": 4}, 1.84), wound=True)


def odo():
    def dress(piece):
        put(piece, worn("Chest 3"), {"Silver": "Brass"}, lambda p: p[:, 1] < 0.86)
        A.skirt(piece, "Wool", 0.40, ((16, 170), (190, 344)), "Brass", 1.45, 0.006)
        G.trousers(piece, "Cloth", 0.10, 0.009)
        G.boot(piece, "Leather", 0.34, 0.011)
        A.throat(piece, "RedWool", ((1.560, 0.070, 0.066, 0.084), (1.520, 0.086, 0.082, 0.092), (1.480, 0.094, 0.090, 0.098), (1.455, 0.090, 0.080, 0.094)), 0.007)
        strap(piece, [(1.440, 58), (1.380, 38), (1.290, 14), (1.180, -14), (1.090, -44), (1.000, -76)], over=0.036, wide=0.017, guide="coat")
        strap(piece, [(1.440, 122), (1.330, 152), (1.200, 184), (1.090, 216), (1.000, 246)], over=0.034, wide=0.017, guide="coat")
        pouch(piece, -84, 0.900, (0.21, 0.19, 0.075), over=0.075)
        pouch(piece, 52, 0.985, (0.07, 0.08, 0.045), "Cloth")
        tricorne(HAT, "Leather", "Brass")
    return person("Odo", 13, dress, Build({"spine_01": (1.14, 1, 1.24), "spine_02": (1.16, 1, 1.32), "spine_03": (1.08, 1, 1.14), "upperleg": (1.05, 1, 1.05)}, {"spine_02": -2, "spine_04": 4, "neck": 2}, 1.80))


def maud():
    def dress(piece):
        G.arming_coat(piece, "Cloth", 0.92, 0.45, 0.012, 0.0)
        robe(piece, "Cloth", ((1.050, 0.172, 0.136, 0.142), (0.90, 0.206, 0.164, 0.176), (0.60, 0.236, 0.200, 0.214), (0.30, 0.262, 0.230, 0.246), (0.09, 0.280, 0.250, 0.268)), folds=12, deep=0.05, ragged=0.02, seed=8)
        G.boot(piece, "Leather", 0.20, 0.010)
        apron(piece, "Linen", 1.375, 0.34, 58, "Linen", 0.02, 5, 42, 0.62)
        A.throat(piece, "RedWool", ((1.530, 0.080, 0.072, 0.088), (1.485, 0.112, 0.100, 0.108), (1.445, 0.140, 0.112, 0.128)), 0.006)
        pouch(piece, 68, 0.985, (0.12, 0.10, 0.05))
        flask(piece, -48, 0.985, "GreenGlass", 0.9)
    return person("Maud", 14, dress, HerBuild({"spine_01": (1.08, 1, 1.10), "spine_02": (1.10, 1, 1.10)}, {"spine_03": 5, "spine_04": 9, "neck": 12}, 1.66), her=True)


def alchemist():
    def dress(piece):
        G.arming_coat(piece, "Cloth", 0.92, 0.45, 0.012, 0.0)
        robe(piece, "Cloth", ((1.040, 0.180, 0.142, 0.148), (0.88, 0.212, 0.172, 0.182), (0.60, 0.240, 0.206, 0.218), (0.32, 0.266, 0.234, 0.250), (0.07, 0.288, 0.256, 0.276)), folds=11, deep=0.055, ragged=0.05, seed=4)
        G.boot(piece, "Leather", 0.20, 0.010)
        wide_sleeves(piece, "Cloth", "Brass", 0.20, 0.7)
        apron(piece, "Leather", 1.360, 0.62, 54, "Leather", 0.03, 9, 40, 0.50)
        put(HAT, worn("Head 3"), {"Wool": "Cloth", "Silver": "Brass", "BlueGem": "GreenGem"})
        for turn, y, glass, size in ((40, 0.985, "GreenGlass", 1.0), (62, 0.980, "AmberGem", 0.85), (-42, 0.985, "BlueGlass", 0.95), (-64, 0.978, "RedGem", 0.8)):
            flask(piece, turn, y, glass, size)

    return person("Alchemist", 15, dress, Build({"spine_01": (0.94, 1, 0.94), "spine_02": (0.94, 1, 0.94)}, {"spine_03": 7, "spine_04": 12, "neck": 16}, 1.80), gloved=True)


def vey():
    def dress(piece):
        put(piece, worn("Chest 4"))
        G.trousers(piece, "Cloth", 0.10, 0.009)
        G.greaves_on(piece) if hasattr(G, "greaves_on") else None
        G.boot(piece, "Leather", 0.40, 0.012)
        G.pauldrons(piece, "Steel", "Silver", "Brass")
        # A red sash from shoulder to hip, its ends hanging.
        strap(piece, [(1.440, -58), (1.370, -36), (1.280, -12), (1.180, 16), (1.090, 48), (1.030, 80)], "RedWool", 0.036, 0.006, 0.058, "coat")
        strap(piece, [(1.440, -122), (1.330, -152), (1.200, -184), (1.090, -216), (1.030, -260)], "RedWool", 0.036, 0.006, 0.056, "coat")
        rag(piece, 1.040, 0.66, 82, 0.045, "RedWool", 4, out=0.205)
        rag(piece, 1.040, 0.60, 100, 0.040, "RedWool", 6, out=0.205)
        A.belt(piece, 1.020, 0.040)
    return person("Vey", 16, dress, Build({"spine_04": (1.05, 1, 1.03)}, {"spine_04": -2, "neck": -2}, 1.86), wound=True)


def ansel():
    def dress(piece):
        G.arming_coat(piece, "RedWool", 0.92, 0.45, 0.012, 0.0)
        robe(piece, "RedWool", ((1.040, 0.180, 0.142, 0.148), (0.88, 0.214, 0.174, 0.184), (0.60, 0.244, 0.210, 0.222), (0.32, 0.270, 0.240, 0.256), (0.06, 0.292, 0.262, 0.282)), folds=12, deep=0.05, ragged=0.02, seed=6, trim="Brass")
        G.boot(piece, "Leather", 0.20, 0.010)
        wide_sleeves(piece, "RedWool", "Brass", 0.20, 1.1)
        mantle(piece, "Cloth", "Linen")
        girdle(piece, 1.045, 0.040, 0.012, "Cord", "Brass", "coat")
        # A book on a chain, and a case of pens.
        p, w = G.around("coat", 1, [0.90], [np.radians(56)], A.middle)
        at = p[0][0] + w[0][0] * 0.075
        piece.add(*box(at, (0.125, 0.165, 0.044), w[0][0]), "Paper", weigh=A.with_legs)
        for d in (-0.024, 0.024):
            piece.add(*box(at + w[0][0] * d, (0.140, 0.180, 0.008), w[0][0]), "Leather", weigh=A.with_legs)
        piece.add(*G.tube([at + (0, 0.090, 0), p[0][0] + w[0][0] * 0.045 + (0, 0.145, 0)], 0.005, 4), "Brass", weigh=A.with_legs)
        pouch(piece, -54, 0.975, (0.045, 0.14, 0.035))
    return person("Ansel", 17, dress, Build({"spine_01": (0.95, 1, 0.95), "spine_02": (0.94, 1, 0.94), "spine_04": (0.96, 1, 0.98)}, {"spine_02": 4, "spine_03": 8, "spine_04": 13, "neck": 16}, 1.82))


EVERYONE_HERE = {"Hild": hild, "Bram": bram, "Odo": odo, "Maud": maud, "Alchemist": alchemist, "Vey": vey, "Ansel": ansel}

if __name__ == "__main__" or any(a.endswith("townsfolk.py") for a in sys.argv):
    asked = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for name in asked[1:] or list(EVERYONE_HERE):
        done, joints = write_person(*EVERYONE_HERE[name]())
        print("PEOPLE", name, [(p.name, len(p.faces)) for p in done])
    print("PEOPLE done")
