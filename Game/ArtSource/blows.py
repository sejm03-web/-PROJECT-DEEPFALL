"""
Works out how an arm really carries each blow (0.15.1).

The weapon still goes where it always went, as long and as fast. What is solved is everything behind it: trunk, shoulder,
elbow, forearm and wrist, each kept within what a person's joints can do, with the hand locked to the handle. The wrist starts
cocked, the elbow opens as the blow lands, the wrist snaps through last, and it carries on past before it comes back.

    F:/Blender/5.3/python/bin/python.exe blows.py [-- weapon ...]

Reads the way each blow was meant to go from Blows/paths.json; writes Blows/<weapon>.txt, which BlowBaker puts into the game.
"""
import json, math, os, sys, time
from concurrent.futures import ProcessPoolExecutor
os.environ.setdefault("OPENBLAS_NUM_THREADS", "2")
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
UPPER, FORE, PALM = 0.29, 0.287, 0.08
SHOULDER_R, SHOULDER_L = np.array([0.21, 0.017]), np.array([-0.208, -0.017])
NECK = np.array([0.0, -0.29, -0.117])
WIND = [0.2, 0.4, 0.6, 0.8, 1.0]
STRIKE = [i / 8 for i in range(1, 9)]
BACK = [0.08, 0.17, 0.28, 0.42, 0.58, 0.76]
D = math.pi / 180

# How the hand sits on each kind of handle: turned about it (right, left) and slantwise across the palm, in degrees.
LOCK = {"Cutlass": (0, 0, 15), "Dagger": (0, 0, 27), "Club": (-12, 34, 22), "WarHammer": (-12, 34, 22), "Fists": (0, 0, 0)}


def lerp_keys(keys, t):
    return np.interp(t, [k[0] for k in keys], [k[1] for k in keys])


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def basis(yaw, pitch, roll):
    """Unity's Euler angles, as the three directions of the weapon: right, up, along."""
    cy, sy, cp, sp, cr, sr = np.cos(yaw * D), np.sin(yaw * D), np.cos(pitch * D), np.sin(pitch * D), np.cos(roll * D), np.sin(roll * D)
    right = np.stack([cy * cr + sy * sp * sr, cp * sr, -sy * cr + cy * sp * sr], -1)
    up = np.stack([-cy * sr + sy * sp * cr, cp * cr, sy * sr + cy * sp * cr], -1)
    along = np.stack([sy * cp, -sp, cy * cp], -1)
    return right, up, along


def dot(a, b):
    return np.sum(a * b, -1)


def norm(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def angle_about(a, b, axis):
    return np.arctan2(dot(axis, np.cross(a, b)), dot(a, b)) / D


def flat(v, axis):
    return v - axis * dot(v, axis)[..., None]


class Arm:
    """One arm: where every joint is, for a hand, a swivel of the elbow and a turn of the trunk."""

    def __init__(self, side, hand, thumb, fingers, swivel, twist):
        at = SHOULDER_R if side > 0 else SHOULDER_L
        c, s = np.cos(twist * D), np.sin(twist * D)
        self.home = NECK + np.stack([at[0] * c + at[1] * s, 0 * c, -at[0] * s + at[1] * c], -1)
        self.wrist = hand - fingers * PALM
        self.shoulder = girdle(self.home, self.wrist, side)
        away = self.wrist - self.shoulder
        gap = np.linalg.norm(away, axis=-1)
        self.over = np.maximum(0, gap - (UPPER + FORE) * 0.985)
        far = np.clip(gap, 0.06, (UPPER + FORE) * 0.985)
        way = away / gap[..., None]
        cos = np.clip((UPPER ** 2 + far ** 2 - FORE ** 2) / (2 * UPPER * far), -1, 1)
        sin = np.sqrt(1 - cos * cos)
        hang = norm(flat(np.broadcast_to(np.array([side * 0.6, -1.0, -0.3]), way.shape), way))
        out = np.cross(way, hang)
        to = hang * np.cos(swivel * D)[..., None] + out * np.sin(swivel * D)[..., None]
        self.upper = way * cos[..., None] + to * sin[..., None]
        self.elbow = self.shoulder + self.upper * UPPER
        self.fore = norm(self.shoulder + way * far[..., None] - self.elbow)
        self.opened = 180 - np.arccos(np.clip(dot(self.upper, self.fore), -1, 1)) / D
        back = np.cross(thumb, fingers) * side
        self.flex = np.arctan2(dot(self.fore, back), dot(self.fore, fingers)) / D
        self.aside = np.arcsin(np.clip(dot(self.fore, thumb), -1, 1)) / D
        hinge = np.cross(way, to)
        # Palm up is minus on both sides, palm down plus.
        self.turned = angle_about(flat(hinge * side, self.fore), flat(back, self.fore), self.fore) * side
        # How far the upper arm is rolled in its socket: 0 is the forearm straight ahead with the arm hanging.
        down = np.array([0.0, -1.0, 0.0])
        axis = np.cross(np.broadcast_to(down, self.upper.shape), self.upper)
        cosu = dot(np.broadcast_to(down, self.upper.shape), self.upper)
        ahead = np.broadcast_to(np.array([0.0, 0.0, 1.0]), self.upper.shape)
        zero = ahead * cosu[..., None] + np.cross(axis, ahead) + axis * (dot(axis, ahead) / np.maximum(1 + cosu, 0.05))[..., None]
        self.rolled = angle_about(flat(zero, self.upper), flat(self.fore, self.upper), self.upper) * side
        self.side = side


def girdle(home, wrist, side):
    """The shoulder itself moves: forward with a long reach, and up and in as the hand goes above it. As PlayerFigure.Girdle."""
    away = wrist - home
    gap = np.linalg.norm(away, axis=-1)
    reach = smooth((gap / (UPPER + FORE) - 0.62) / 0.42)
    high = smooth((away[..., 1] - 0.02) / 0.4)
    way = away / np.maximum(gap, 1e-6)[..., None]
    move = way * (0.075 * reach)[..., None]
    move = move + np.stack([-side * 0.025 * high, 0.065 * high, 0 * high], -1)
    return home + move


def over(x, most):
    return np.maximum(0, x - most)


def comfort(a, high, w=1.0):
    """What it costs an arm to be as it is."""
    r = [over(np.abs(a.flex), 42) / 5, over(a.aside, 34) / 3.5, over(-a.aside, 20) / 3.5, over(np.abs(a.turned), 72) / 6, a.turned / 75,
         over(a.opened, 162) / 3, over(62 - a.opened, 0) / 6, a.over / 0.004, over(np.abs(a.rolled), 78) / 8, a.rolled / 110,
         over(a.elbow[..., 1] - a.shoulder[..., 1], 0.02 + high) / 0.05, over(a.shoulder[..., 2] - a.elbow[..., 2], 0.2) / 0.04,
         over(0.03 - a.side * a.elbow[..., 0], 0) / 0.04]
    for share in (0.0, 0.35, 0.7, 1.0):
        spot = a.elbow * (1 - share) + a.wrist * share
        r.append(over(0.27 - np.linalg.norm(spot, axis=-1), 0) / 0.03)
    return [x * w for x in r]


def solve(residual, x, steps=160, least=1e-4):
    """Levenberg-Marquardt, every nudge worked out at once."""
    n = x.size
    damp = 1e-2
    r = residual(x[None])[0]
    cost = r @ r
    quiet = 0
    for _ in range(steps):
        nudge = 1e-4
        J = (residual(x[None] + np.eye(n) * nudge) - r[None]).T / nudge
        A, g = J.T @ J, J.T @ r
        for _ in range(8):
            step = np.linalg.solve(A + damp * np.diag(np.diag(A) + 1e-6), -g)
            fresh = residual((x + step)[None])[0]
            then = fresh @ fresh
            if then < cost:
                break
            damp *= 4
        else:
            break
        gain = (cost - then) / max(cost, 1e-9)
        x, r, cost, damp = x + step, fresh, then, max(damp * 0.3, 1e-7)
        quiet = quiet + 1 if gain < least else 0
        if quiet >= 3:
            break
    return x, cost


# Metres by 10, turns of the weapon in twentieths of 57 degrees, joints by 20 degrees: each worth about the same.
SCALE = np.array([0.1, 0.1, 0.1, 20, 20, 20, 20, 20, 20])
VARS = len(SCALE)
FIND = False


def spun(w):
    """Small turns, as matrices: right-hand rule on Unity's axes, as its quaternions are."""
    angle = np.sqrt(np.sum(w * w, -1) + 1e-16)
    k = w / angle[..., None]
    K = np.zeros(w.shape[:-1] + (3, 3))
    K[..., 0, 1], K[..., 0, 2], K[..., 1, 0], K[..., 1, 2], K[..., 2, 0], K[..., 2, 1] = -k[..., 2], k[..., 1], k[..., 2], -k[..., 0], -k[..., 1], k[..., 0]
    s, c = np.sin(angle)[..., None, None], np.cos(angle)[..., None, None]
    return np.eye(3) + s * K + (1 - c) * (K @ K)


def turned_by(pose):
    return np.stack(basis(pose["yaw"], pose["pitch"], pose["roll"]), -1)


def quaternion(m):
    best = []
    for n in range(4):
        q = np.zeros(4)
        sign = [(1, -1, -1), (-1, 1, -1), (-1, -1, 1), (1, 1, 1)][n]
        q[n] = 0.5 * math.sqrt(max(0.0, 1 + sign[0] * m[0, 0] + sign[1] * m[1, 1] + sign[2] * m[2, 2]))
        best.append(q[n])
    n = int(np.argmax(best))
    f = 0.25 / best[n]
    x, y, z = m[2, 1] - m[1, 2], m[0, 2] - m[2, 0], m[1, 0] - m[0, 1]
    xy, xz, yz = m[0, 1] + m[1, 0], m[0, 2] + m[2, 0], m[1, 2] + m[2, 1]
    return np.array([(best[0], f * xy, f * xz, f * x), (f * xy, best[1], f * yz, f * y), (f * xz, f * yz, best[2], f * z), (f * x, f * y, f * z, best[3])][n])


def slerp(a, b, t):
    """From one way of holding the weapon to another."""
    turn = a.T @ b
    angle = math.acos(max(-1, min(1, (np.trace(turn) - 1) / 2)))
    if angle < 1e-5:
        return a
    axis = np.array([turn[2, 1] - turn[1, 2], turn[0, 2] - turn[2, 0], turn[1, 0] - turn[0, 1]])
    axis = axis / max(np.linalg.norm(axis), 1e-9)
    return a @ spun(axis * angle * t)


class Weapon:
    def __init__(self, name):
        self.name = name
        self.fists = name == "Fists"
        data = json.load(open(os.path.join(HERE, "Blows", "paths.json")))[name]
        self.pivot, self.tip, self.root, self.two = np.array(data["pivot"]), data["tip"], data["root"], data["two"]
        pose = lambda p: dict(p, off=np.array(p["off"]))
        self.idle, self.guard = pose(data["idle"]), pose(data["guard"])
        if self.fists:
            # Up where they can be seen and used, as a boxer's are: elbows down by the ribs, knuckles forward and up.
            self.idle = self.at((0.18, -0.2, 0.41), -14, -28, self.idle["ext"])
            self.guard = self.at((0.11, -0.13, 0.33), -16, -48, self.guard["ext"])
        self.support = self.idle["support"]
        # A punch with the left is the right's in a mirror.
        self.blows = [(b["kind"], tuple(b["seconds"]), pose(b["start"]), pose(b["end"])) for b in data["blows"] if b["kind"] != 4]

    def at(self, hand, yaw, pitch, ext):
        return dict(yaw=yaw, pitch=pitch, roll=0.0, ext=ext, off=np.array(hand) - self.pivot - basis(yaw, pitch, 0.0)[2] * ext, support=0.0)

    def hand(self, p):
        return self.pivot + p["off"] + basis(p["yaw"], p["pitch"], p["roll"])[2] * p["ext"]


def grips(weapon, x, base, lock=None):
    """Both hands on the handle, for a stack of variables (..., VARS), each a small turn from the matching base."""
    v = x * SCALE
    hand = v[..., :3]
    m = base @ spun(v[..., 3:6] * D)
    right, up, along = m[..., 0], m[..., 1], m[..., 2]
    lock = np.array(LOCK[weapon.name], float) if lock is None else lock
    turn_r, turn_l, slant = (lock[..., i, None, None] * D for i in range(3))

    if weapon.fists:
        # Nothing in the hand: it goes the way the fingers do.
        thumb = -right * 0.8 + up * 0.6
        return v, hand, right, up, along, [Arm(1, hand, thumb, along, v[..., 6], v[..., 7])]

    def held(side, turn):
        # Turned about the handle, then laid across the palm.
        fingers = -up * np.cos(turn) + np.cross(along, -up) * np.sin(turn)
        thumb = along * np.cos(slant) - fingers * np.sin(slant)
        return thumb, fingers * np.cos(slant) + along * np.sin(slant)
    arms = [Arm(1, hand, *held(1, turn_r), v[..., 6], v[..., 7])]
    if weapon.two:
        arms.append(Arm(-1, hand + along * weapon.support, *held(-1, turn_l), v[..., 8], v[..., 7]))
    return v, hand, right, up, along, arms


def still(weapon, pose, stray, roll, lean):
    """A pose held still: as near to where it was as an easy arm allows."""
    at = weapon.hand(pose)
    was = turned_by(pose)
    best = None
    for first in ((0, 90, 180, 270) if roll > 60 else (0,)):
        base = (was @ spun(np.array([0, 0, first * D])))[None]

        def residual(x):
            v, hand, right, up, along, arms = grips(weapon, x[:, None], base)
            r = [(hand - at)[..., i] / stray for i in range(3)]
            r += [dot(along, np.cross(was[:, 0], was[:, 2])) / (lean * D), dot(along, was[:, 0]) / (lean * D), v[..., 5] / roll, v[..., 7] / 5, v[..., 8] / 60, v[..., 6] / 60]
            for a in arms:
                r += comfort(a, 0.0)
                r += [(a.flex + 12) / 16, (a.aside - 14) / 12] if not weapon.fists else [a.flex / 6, a.aside / 6, (a.turned - 12) / 20]
                r += [over(np.abs(a.turned), 40) / 9, over(np.abs(a.rolled), 45) / 12]
            return np.stack(r, -1)[:, 0]
        for swivel in (-40, 0, 40):
            x0 = np.array([*at, 0, 0, 0, swivel, 0, -swivel]) / SCALE
            x, cost = solve(residual, x0, 60)
            if best is None or cost < best[1]:
                m = base[0] @ spun(x[3:6] * SCALE[3:6] * D)
                x = x.copy()
                x[3:6] = 0
                best = (x, cost, m)
    return best[0], best[2]


# How far a blow carries on past its end, as a share of it.
CARRY = 0.3
# How far it sinks as it slows, in metres.
SINK = 0.07
REACH = json.load(open(os.path.join(HERE, "Blows", "reach.json")))
# The furthest a hand may turn in a sixtieth of a second, in degrees.
QUICKEST = 25


# What sets a heavy weapon apart: how evenly it gathers speed (0 whips late, 1 steadily), how far it carries on past, how far it
# sinks, how much more the trunk turns behind it, how far its head trails the hands as it is heaved back, and by kind of
# blow: how many degrees further its head falls behind the shoulder, how low it takes the hands once it has landed,
# and how far the right forearm may be turned by then, the upper arm's share with it.
# One the owner has approved is only eased from where it stands, never looked for afresh: keeps.
LIGHT = dict(even=0.0, carry=CARRY, sink=SINK, trunk=1.0, trails=0.0, falls={}, drops={}, turns={}, keeps=False)
HEFT = {"WarHammer": dict(even=0.25, carry=0.36, sink=0.12, trunk=1.18, trails=0.16, falls={9: 48, 3: 22}, drops={9: -0.40, 3: -0.34}, turns={9: 72, 3: 72}, keeps=True)}


def strike(t, even=0.0):
    """How far along its path a blow is. The hand leads and the blade lags behind it at first, then whips through and is
    quickest where it hits, a third quicker than a steady swing would be; it is still moving as it ends."""
    return t * t * ((1 - even) * (-0.542 + 4.184 * t - 2.642 * t * t) + even * (2 - t))


# How fast it is still going as it ends.
SPEED_LEFT = 0.9


def gathered(stage):
    """How far drawn back a weapon is: most of the way early, then hanging there loaded, still creeping back a little."""
    return np.interp(stage, [-1, -0.8, -0.6, -0.4, -0.2, 0], [0, 0.3, 0.7, 0.92, 0.98, 1])


# What each kind of blow asks of the body: trunk, elbow, and the wrist's snap. By time: wind-up below 0, the blow 0 to 1, after it 1 to 2.
CUT = dict(elbow=[(-1, 100), (-0.4, 84), (0, 82), (0.35, 96), (0.75, 144), (1, 150), (1.3, 142), (1.6, 118), (2, 100)],
           aside=[(-1, 10), (-0.4, -12), (0, -16), (0.4, -18), (0.75, 12), (1, 28), (1.3, 28), (2, 12)],
           flex=[(-1, -10), (-0.4, -26), (0, -32), (0.4, -32), (0.75, -10), (1, 5), (1.3, 10), (2, -10)])
STAB = dict(elbow=[(-1, 95), (0, 74), (0.35, 95), (0.85, 152), (1, 156), (1.3, 140), (2, 100)],
            aside=[(-1, 14), (0, 22), (1, 32), (2, 14)], flex=[(-1, -10), (0, -14), (1, -4), (2, -10)])


JAB = dict(elbow=[(-1, 92), (0, 78), (0.35, 98), (0.85, 154), (1, 158), (1.3, 132), (2, 92)],
           turned=[(-1, 12), (0, 0), (0.4, 8), (0.85, 55), (1, 62), (1.4, 30), (2, 12)])
HOOK = dict(elbow=[(-1, 92), (0, 84), (0.6, 96), (1, 108), (1.3, 104), (2, 92)], turned=[(-1, 12), (0, 10), (0.8, 30), (1, 32), (2, 12)])


def manner(weapon, kind, start, end):
    stab = kind in (0, 5, 9) and abs(start["yaw"]) < 30 and abs(start["pitch"]) < 45
    if weapon.fists:
        far = 26 if stab else 34
        trunk = [(-1, 0), (-0.3, far * 0.6), (0, far * 0.7), (0.7, -far * 0.9), (1, -far), (1.4, -far * 0.6), (2, 0)]
        return dict(JAB if stab else HOOK, trunk=trunk, stab=True, aside=[(0, 0)], flex=[(0, 0)])
    if stab:
        trunk = [(-1, 0), (-0.45, 24), (-0.2, 27), (0, 24), (0.5, -13), (0.75, -26), (1, -31), (1.3, -30), (1.6, -18), (2, 0)]
    elif kind in (2, 5):
        trunk = [(-1, 0), (-0.45, -30), (-0.2, -33), (0, -29), (0.55, 19), (0.8, 28), (1, 31), (1.3, 31), (1.6, 19), (2, 0)]
    elif kind in (3, 9):
        trunk = [(-1, 0), (-0.45, 15), (-0.2, 17), (0, 15), (0.55, -11), (0.8, -18), (1, -21), (1.3, -21), (1.6, -13), (2, 0)]
    else:
        trunk = [(-1, 0), (-0.45, 31), (-0.2, 34), (0, 30), (0.55, -20), (0.8, -30), (1, -34), (1.3, -34), (1.6, -21), (2, 0)]
    return dict(STAB if stab else CUT, trunk=trunk, stab=stab)


# A second version of each quick blow: how the hand and the blade stray from the first while drawn back, and after it lands. The
# blow itself is the same in both.
OTHER = {0: ((0.05, 0.07, -0.03), (0, 0.28, 0), (-0.02, -0.09, 0.02), (0, -0.35, 0)),
         2: ((-0.04, -0.05, -0.02), (0, -0.28, 0.1), (0.0, 0.08, -0.03), (0, 0.35, 0)),
         3: ((0.05, 0.04, -0.03), (0.25, 0, -0.2), (-0.05, -0.04, 0.0), (-0.3, -0.1, 0))}


def blow(weapon, kind, length, start, end, rest, first=None, trim=0.0, warm=None):
    way = manner(weapon, kind, start, end)
    heft = HEFT.get(weapon.name, LIGHT)
    way["trunk"] = [(t, q * heft["trunk"]) for t, q in way["trunk"]]
    wind, active, back = length
    rest, held = rest
    when = np.array([-wind * (1 - t) for t in WIND] + [active * t for t in STRIKE] + [active + back * t for t in BACK])
    stage = np.array([t - 1 for t in WIND] + STRIKE + [1 + t for t in BACK])
    n = len(when)
    hits = (stage >= 0) & (stage <= 1)

    def old(t, blade):
        # After it lands it carries on the same way at the speed it had, slowing.
        t = np.asarray(t)
        late = np.maximum(t - 1, 0)
        u = strike(np.clip(t, 0, 1), heft["even"]) + heft["carry"] * (1 - np.exp(-SPEED_LEFT * late * back / (active * heft["carry"])))
        mix = lambda k: start[k] + (end[k] - start[k]) * u
        along = basis(mix("yaw"), mix("pitch"), 0 * u)[2]
        off = start["off"] + (end["off"] - start["off"]) * np.asarray(u)[..., None]
        # Its own weight takes it down as it slows.
        off = off - np.array([0, 1, 0]) * (heft["sink"] * smooth(late / 0.3))[..., None]
        return weapon.pivot + off + along * (mix("ext") + blade)[..., None], along
    tips, points = old(stage, weapon.tip)
    ahead, _ = old(np.clip(stage + 0.02, 0, 1), weapon.tip)
    behind, _ = old(np.clip(stage - 0.02, 0, 1), weapon.tip)
    going = norm(ahead - behind)
    # Free to load and to follow through as an arm would; true to the old path where it does its hitting.
    grown = np.interp(stage, [-0.01, 0, 0.25, 0.8, 1, 1.2, 1.45, 1.6], [0, 0.3, 1, 1, 0.6, 0.45, 0.25, 0])
    # It still reaches as far round at the end, but how high it finishes is the arm's own affair.
    grown = grown[:, None] * np.stack([np.ones(n), np.interp(stage, [0.6, 1], [1, 0.8 if kind in (3, 9) else 0.4 if way["stab"] else 1.1]), np.interp(stage, [0.2, 0.45, 1, 1.1], [1, 1.7, 1.7, 1])], -1)
    edge = np.where((stage >= 0.4) & (stage <= 0.8), 1.0, np.where((stage > 0.8) & hits, 0.25, 0.0))
    edge = edge * (0 if way["stab"] else 1 if weapon.name in ("Cutlass", "Dagger", "WarHammer") else 0.3)
    want = {k: lerp_keys(way[k], stage) for k in ("elbow", "aside", "flex", "trunk")}
    # The hands stay where the player sees them.
    seen = np.where((stage >= 0.2) & (stage <= 1.1), 1.0, 0.0)
    later = 1 - seen
    high = 0.16 if kind in (3, 9) and not way["stab"] else 0.04
    lie = 0.2 if way["stab"] else 0.45
    drop = heft["drops"].get(kind)
    dropped = np.interp(stage, [0.85, 1.05, 1.4, 1.7], [0, 1, 1, 0]) if drop is not None else np.zeros(n)
    low = 0.5 + 0.45 * dropped
    anchor = None
    if first is not None:
        _, kept, right0, up0, along0, _ = grips(weapon, first[0][None], first[1])
        early = np.interp(stage, [-1, -0.55, -0.2, 0], [0, 1, 0.7, 0])[:, None]
        late = np.interp(stage, [1, 1.3, 1.6, 2], [0, 1, 0.8, 0])[:, None]
        stray = [np.array(q, float) for q in OTHER[kind]]
        kept = kept + early * stray[0] + late * stray[2]
        lying = norm(along0 + early * stray[1] + late * stray[3])
        want["trunk"] = want["trunk"] * (1 + 0.18 * (early + late)[:, 0])

    # A sword is thrust from beside the ribs, on its own side all the way, with its point in line with what it is aimed at.
    sword_thrust = way["stab"] and not weapon.fists
    guide = np.stack([np.interp(stage, [-1, -0.45, 0, 0.5, 1, 1.25, 2], q) for q in
                      ([0.32, 0.41, 0.42, 0.39, 0.33, 0.33, 0.32], [-0.24, -0.12, -0.12, -0.17, -0.25, -0.27, -0.24], [0.4, 0.17, 0.12, 0.32, 0.66, 0.66, 0.45])], -1)

    # Time steps, the pose at rest at each end.
    clock = np.concatenate([[-wind], when, [active + back]])
    h0, h1 = np.diff(clock)[:-1], np.diff(clock)[1:]

    # Drawing back is easier than striking, and coming back to rest easier still.
    gently = np.interp(stage, [-1, -0.1, 0, 1.1, 1.3, 2], [0.6, 0.8, 1, 1, 0.35, 0.35])[:, None]

    def bend(q, most):
        """How hard something is pushed about: its second difference in time."""
        return (2 * ((q[..., 2:, :] - q[..., 1:-1, :]) / h1[:, None] - (q[..., 1:-1, :] - q[..., :-2, :]) / h0[:, None]) / (h0 + h1)[:, None]) / (most * gently)

    far = REACH[weapon.name][str(kind)] - trim

    # Quick blows are thrown harder than slow ones.
    brisk = 0.2 / active

    def residual_from(base):
        whole_base = np.concatenate([held[None], base, held[None]])

        def residual(flatx):
            many = flatx.shape[0]
            lock = None
            if FIND:
                lock = np.array(LOCK[weapon.name], float) + flatx[:, -3:] * 20
                flatx = flatx[:, :-3]
            x = flatx.reshape(many, n, VARS)
            ends = np.broadcast_to(rest, (many, 1, VARS))
            v, hand, right, up, along, arms = grips(weapon, np.concatenate([ends, x, ends], 1), whole_base, lock)
            r = [bend(hand, 130 * brisk), bend(along, 420 * brisk), bend(up, 520 * brisk), bend(v[..., 6:7] * D, 420 * brisk), bend(v[..., 7:8] * D, 55 * brisk)]
            if weapon.two:
                r.append(bend(v[..., 8:9] * D, 420 * brisk))
            # The end of it goes in one sweep: it doesn't stop as it lands, or flick on afterwards.
            r.append(bend(hand + along * weapon.tip, 260 * brisk))
            turned = np.sqrt(sum(np.sum(np.diff(q, axis=1) ** 2, -1) for q in (right, up, along)) / 2 + 1e-9) / D / np.diff(clock) / 60
            if sword_thrust:
                r.append((hand[:, 1:-1] - guide) / np.interp(stage, [-1, -0.45, 1, 1.3, 2], [0.3, 0.06, 0.06, 0.1, 0.4])[:, None])
            # Drawn back early, and then held there loaded.
            for i in range(len(WIND) - 1 if first is None else 0):
                share = gathered(stage[i])
                if share > 0.6:
                    apart = (0.05 + 0.5 * (1 - share)) * (2.5 if way["stab"] else 1)
                    r.append((hand[:, i + 1] - (hand[:, 0] + (hand[:, len(WIND)] - hand[:, 0]) * share))[:, None] / (apart * 1.2))
                    if not way["stab"]:
                        # A heavy head is still on its way up when the hands have got there.
                        fall = heft["falls"].get(kind, 0)
                        last = along[:, len(WIND)] if not fall else np.broadcast_to(basis(start["yaw"], start["pitch"] - fall, 0.0)[2], along[:, 0].shape)
                        behind = gathered(stage[i] - heft["trails"])
                        lags = last if not heft["trails"] else norm(along[:, 0] + (last - along[:, 0]) * behind)
                        r.append((along[:, i + 1] - lags)[:, None] / (apart * (5 if not heft["trails"] else 3)))
            if first is not None:
                firm = np.where(hits, 0.004, 0.03)[:, None]
                r += [(hand[:, 1:-1] - kept) / firm, (along[:, 1:-1] - lying) / firm / 4, (up[:, 1:-1] - up0) * hits[:, None] / 0.02]
            # It reaches exactly as far as it always did.
            r.append((np.max((hand + along * weapon.tip)[:, 1:-1, 2] - 9.0 * ~hits, axis=1)[:, None, None] - far) / (0.05 if warm is None and first is None else 0.004))
            r.append(over(turned, QUICKEST * max(1, brisk ** 0.5)) / 2.5)
            inner = slice(1, -1)
            r.append((hand + along * weapon.tip - np.concatenate([tips[:1], tips, tips[-1:]]))[:, inner] * (grown / 0.055))
            # The blade itself lies about as it did, so what is between hand and tip still sweeps the same ground.
            r.append((along[:, inner] - points) * (grown / lie))
            one = [dot(right[:, inner], going) * edge / 0.2, (1 - dot(-up[:, inner], going)) * edge / 0.6, (v[:, inner, 7] - want["trunk"]) / 7]
            # An elbow doesn't fly up past the shoulder.
            one += [over(np.abs(v[:, inner, 6 if j == 0 else 8]), 80) / 12 for j in range(len(arms))]
            h = hand[:, inner]
            deep = np.maximum(h[..., 2], 0.05)
            one += [over(np.abs(h[..., 0]) / deep, 0.85) * seen / 0.15, over(-h[..., 1] / deep, low) * seen / 0.08, over(0.2 - h[..., 2], 0) * seen / 0.05]
            one += [over(-h[..., 1] / np.maximum(deep, 0.3), low) * later / 0.07, over(np.abs(h[..., 0]) - 0.44, 0) / 0.04, over(0.14 - h[..., 2], 0) / 0.04, over(h[..., 1] - 0.3, 0) / 0.05]
            if anchor is not None:
                one += [(h - anchor)[..., q] / 0.05 for q in range(3)]
            if drop is not None:
                one.append(over(h[..., 1] - drop, 0) * dropped / 0.04)
            if not way["stab"] and kind != 3 and kind != 9:
                # A cut across goes below the middle of the view, so the arm never hides what is being struck.
                one.append(over(h[..., 1] / np.maximum(deep, 0.3) + 0.3, 0) * np.interp(stage, [0.1, 0.35, 1.3, 1.6], [0, 1, 1, 0]) / 0.06)
            for i, a in enumerate(arms):
                # A forearm turns back the way it came, never on round.
                r.append(over(np.abs(np.diff(a.turned, axis=-1)), 45) / 7)
                r.append(over(np.abs(np.diff(a.rolled, axis=-1)), 45) / 7)
                for name in ("shoulder", "elbow", "wrist", "fore", "upper", "flex", "aside", "turned", "opened", "over", "rolled"):
                    setattr(a, name, getattr(a, name)[:, inner])
                main = 1.0 if i == 0 else 0.45
                one += comfort(a, high)
                one += [(a.opened - want["elbow"]) / 15 * main, (a.aside - want["aside"]) / (8 if weapon.fists else 15) * main, (a.flex - want["flex"]) / (8 if weapon.fists else 12) * main]
                if weapon.fists:
                    one.append((a.turned - lerp_keys(way["turned"], stage)) / 18)
                elif kind == 5:
                    # A counter ends palm down: the forearm starts to turn back as soon as it has landed.
                    one.append(over(np.abs(a.turned), 45) * np.interp(stage, [1.05, 1.25, 2], [0, 1, 1]) / 4)
                if kind in heft["turns"] and i == 0:
                    # Hanging straight down from a straight arm, a heavy head would wring it.
                    one.append(over(np.abs(a.turned + 0.6 * a.rolled), heft["turns"][kind]) * np.interp(stage, [0.95, 1.15, 2], [0, 1, 1]) / 4)
            for share in (0.15, 0.5, 1.0):
                spot = h + along[:, inner] * weapon.tip * share
                one.append(over(0.3 - np.linalg.norm(spot, axis=-1), 0) / 0.03)
            r.append(np.stack(one, -1))
            if lock is not None:
                # How a hand may sit on a handle: near square to the edge, and a little slantwise.
                r.append((lock - np.array(LOCK[weapon.name], float)) / np.array([25, 25, 3]) * 2)
            return np.concatenate([q.reshape(many, -1) for q in r], 1)
        return residual

    # Start from the old path, and from rest at both ends, going either way round the handle.
    def begin(swivel, spin, late):
        x0, base = np.zeros((n, VARS)), np.zeros((n, 3, 3))
        for i, s in enumerate(stage):
            u = strike(np.clip(s, 0, 1), heft["even"])
            home = 1 - smooth(1 + s) if s < 0 else smooth(s - 1) if s > 1 else 0.0
            p = {k: start[k] + (end[k] - start[k]) * u for k in ("yaw", "pitch", "roll", "ext")}
            off = start["off"] + (end["off"] - start["off"]) * u
            hand = weapon.pivot + off + basis(p["yaw"], p["pitch"], 0.0)[2] * p["ext"]
            p["roll"] += spin * u + late * smooth((min(s, 1) - 0.55) / 0.5)
            base[i] = slerp(turned_by(p), held, home)
            x0[i] = np.array([*(hand * (1 - home) + rest[:3] * SCALE[:3] * home), 0, 0, 0, swivel, want["trunk"][i], -swivel * 0.5]) / SCALE
        return x0, base

    if sword_thrust:
        def begin(swivel, spin, late):
            x0, base = np.zeros((n, VARS)), np.zeros((n, 3, 3))
            for i, s in enumerate(stage):
                home = 1 - smooth((1 + s) * 1.4) if s < 0 else smooth(s - 1) if s > 1 else 0.0
                way_in = tips[i] - guide[i]
                aim = dict(yaw=np.arctan2(way_in[0], way_in[2]) / D, pitch=-np.arcsin(way_in[1] / np.linalg.norm(way_in)) / D, roll=float(spin))
                base[i] = slerp(turned_by(aim), held, home)
                x0[i] = np.array([*(guide[i] * (1 - home) + rest[:3] * SCALE[:3] * home), 0, 0, 0, swivel, want["trunk"][i], 0]) / SCALE
            return x0, base

    best = None
    if first is not None or warm is not None:
        begun, base = warm or first
        x, cost = solve(residual_from(base), begun.ravel(), 80, 1e-3)
        x = x.reshape(n, VARS)
        base = base @ spun(x[:, 3:6] * SCALE[3:6] * D)
        x[:, 3:6] = 0
        return stage, x, base, cost, tips, np.array(LOCK[weapon.name])
    known = standing(weapon.name, kind)
    if known is not None:
        # The blow as it stands is as good a place to start as any.
        at = np.where(stage < 0, STEPS[0] * (stage + 1), STEPS[0] + np.where(stage < 1, STEPS[1] * stage, STEPS[1] + STEPS[2] * (stage - 1)))
        row = known[np.rint(at).astype(int)]
        x0, turn = np.zeros((n, VARS)), np.stack([matrix(q) for q in row[:, 3:7]])
        x0[:, :3], x0[:, 6], x0[:, 7], x0[:, 8] = row[:, :3], row[:, 8], row[:, 7], row[:, 9]
        anchor = row[:, :3] if heft["keeps"] and kind not in heft["turns"] else None
        fresh = begin

        def begin(*how):
            return (x0 / SCALE, turn) if how[0] is None else fresh(*how)
    ways = [(-35, 0, 0), (15, 0, 0), (55, 0, 0), (0, 70, 0), (0, -70, 0)]
    if sword_thrust:
        ways = [(sw, turn, 0) for turn in (-90, -45, 0, 45, 90) for sw in (0, 50)]
    if not way["stab"]:
        # Rolling the forearm over as the blow goes through, either way.
        ways += [(0, 0, 150), (0, 0, -150), (30, 40, 110), (30, -40, -110)]
    if known is not None:
        ways = [(None,)] if heft["keeps"] else ways + [(None,)]
    for begun in ways:
        x, base = begin(*begun)
        shared = np.zeros(3)
        for steps, least in ((60, 3e-3), (60, 2e-3)):
            whole, cost = solve(residual_from(base), np.concatenate([x.ravel(), shared]) if FIND else x.ravel(), steps, least)
            if FIND:
                shared = whole[-3:]
                whole = whole[:-3]
            x = whole.reshape(n, VARS)
            base = base @ spun(x[:, 3:6] * SCALE[3:6] * D)
            x[:, 3:6] = 0
        if best is None or cost < best[1]:
            best = (x, cost, base, shared)
    x, cost, base, shared = best
    return stage, x, base, cost, tips, np.array(LOCK[weapon.name]) + shared * 20


def matrix(q):
    x, y, z, w = q / np.linalg.norm(q)
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def standing(name, kind):
    """The moments of a blow as it was last worked out, or None."""
    rows, reading = [], False
    file = os.path.join(HERE, "Blows", name + ".txt")
    for line in open(file) if os.path.exists(file) else []:
        words = line.split()
        if words[0] == "blow":
            if rows:
                break
            reading = int(words[1]) == kind
        elif reading and words[0] == "at":
            rows.append([float(q) for q in words[1:]])
    return np.array(rows) if len(rows) == sum(STEPS) + 1 else None


def spline(knots, y, at):
    """A smooth curve through every point, still at both ends."""
    n, h = len(knots), np.diff(knots)
    A, r = np.eye(n), np.zeros((n,) + y.shape[1:])
    slope = np.diff(y, axis=0) / h.reshape((-1,) + (1,) * (y.ndim - 1))
    for i in range(1, n - 1):
        A[i, i - 1:i + 2] = h[i], 2 * (h[i - 1] + h[i]), h[i - 1]
        r[i] = 3 * (h[i] * slope[i - 1] + h[i - 1] * slope[i])
    d = np.linalg.solve(A, r.reshape(n, -1)).reshape(r.shape)
    i = np.clip(np.searchsorted(knots, at, side="right") - 1, 0, n - 2)
    shape = (-1,) + (1,) * (y.ndim - 1)
    t, w = ((at - knots[i]) / h[i]).reshape(shape), h[i].reshape(shape)
    return y[i] * (1 + 2 * t) * (1 - t) ** 2 + y[i + 1] * t * t * (3 - 2 * t) + d[i] * w * t * (1 - t) ** 2 + d[i + 1] * w * t * t * (t - 1)


# How many steps each part is kept in: drawing back, the blow, coming back. As BlowBook.
STEPS = (16, 24, 24)


def played(length, x, base, rest):
    """The whole blow, a hundredth of a second or so at a time."""
    wind, active, back = length
    knots = np.array([-wind] + [-wind * (1 - t) for t in WIND] + [active * t for t in STRIKE] + [active + back * t for t in BACK] + [active + back])
    v = np.concatenate([rest[0][None], x, rest[0][None]]) * SCALE
    m = np.concatenate([rest[1][None], base, rest[1][None]])
    at = np.concatenate([np.arange(STEPS[0]) / STEPS[0] * wind - wind, np.arange(STEPS[1]) / STEPS[1] * active, active + np.arange(STEPS[2] + 1) / STEPS[2] * back])
    v, m = spline(knots, v, at), spline(knots, m, at)
    for row, turn in zip(v, m):
        along = norm(turn[:, 2])
        up = norm(turn[:, 1] - along * (turn[:, 1] @ along))
        yield row[:3], np.stack([np.cross(up, along), up, along], -1), row[[7, 6, 8]]


def report(weapon, label, stage, x, base, tips, lock=None):
    v, hand, right, up, along, arms = grips(weapon, x[None], base, None if lock is None else lock[None])
    v, hand, right, up, along = v[0], hand[0], right[0], up[0], along[0]
    for a in arms:
        for name in ("opened", "aside", "flex", "turned", "rolled"):
            setattr(a, name, np.broadcast_to(getattr(a, name), (1, len(stage)))[0])
    yaw, pitch = np.arctan2(along[:, 0], along[:, 2]) / D, -np.arcsin(along[:, 1]) / D
    edge = -up
    tip = hand + along * weapon.tip
    a = arms[0]
    hit = (stage >= 0) & (stage <= 1)
    miss = np.linalg.norm(tip - tips, axis=-1)[hit]
    miss = miss if len(miss) > 2 else np.zeros(3)
    print(f"== {weapon.name} {label}: tip off by {miss[2:].max() * 100:.0f} cm at most, {miss[2:].mean() * 100:.0f} on average; furthest ahead {tip[hit, 2].max():.2f} (was {tips[hit, 2].max():.2f})")
    print("  time  hand              yaw pitch  edge            trunk | elbow side flex turn roll swiv" + (" | left elbow side flex turn roll swiv" if weapon.two else ""))
    for i in range(len(stage)):
        line = f"  {stage[i]:5.2f} ({hand[i, 0]:5.2f},{hand[i, 1]:5.2f},{hand[i, 2]:5.2f}) {yaw[i]:4.0f} {pitch[i]:4.0f} ({edge[i, 0]:4.1f},{edge[i, 1]:4.1f},{edge[i, 2]:4.1f}) {v[i, 7]:4.0f}  |"
        for j, b in enumerate(arms):
            line += f" {b.opened[i]:4.0f} {b.aside[i]:4.0f} {b.flex[i]:4.0f} {b.turned[i]:4.0f} {b.rolled[i]:4.0f} {v[i, 6 if j == 0 else 8]:4.0f} |"
        far = np.linalg.norm(tip[i] - tips[i]) * 100 if hit[i] and len(stage) > 2 else 0
        print(line + f" tip {tip[i, 0]:5.2f} {tip[i, 1]:5.2f} {tip[i, 2]:5.2f} off {far:3.0f}")


NAMES = {0: "Usual", 1: "FromRight", 2: "FromLeft", 3: "Down", 5: "Counter", 9: "Heavy"}


def reached(weapon, length, x, base, idle):
    """How far ahead of the eyes the tip gets during the blow itself."""
    moments = list(played(length, x, base, idle))[STEPS[0]:STEPS[0] + STEPS[1] + 1]
    return max(hand[2] + m[2, 2] * weapon.tip for hand, m, _ in moments)


def solved(job):
    """One blow of one weapon, and its second version if it has one."""
    name, at, idle = job
    weapon = Weapon(name)
    kind, length, start, end = weapon.blows[at]
    trim = 0.0
    stage, x, base, cost, tips, lock = blow(weapon, kind, length, start, end, idle)
    for _ in range(4):
        # An easy arm first, and then its reach brought to what it should be.
        # Between these moments it goes a little further than at any of them.
        off = reached(weapon, length, x, base, idle) - REACH[name][str(kind)]
        if abs(off) < 0.003:
            break
        trim += off
        stage, x, base, cost, tips, lock = blow(weapon, kind, length, start, end, idle, None, trim, (x, base))
    found = [(kind, 0, x, base, cost, tips, lock)]
    if kind in OTHER and not weapon.fists and abs(start["yaw"]) >= 30 or kind == 3:
        _, x2, base2, cost2, _, _ = blow(weapon, kind, length, start, end, idle, (x, base), trim)
        found.append((kind, 1, x2, base2, cost2, tips, lock))
    return stage, length, found


def same_blow(first, second):
    """The second version of a blow with the blow itself exactly as in the first: they differ only before it and after it."""
    begin, end = STEPS[0], STEPS[0] + STEPS[1]
    out = []
    for i, (hand, m, rest) in enumerate(second):
        at = min(max(i, begin), end)
        share = 1 - smooth(abs(i - at) / 7)
        hand, m, rest = [q + share * (f - s) for q, f, s in zip((hand, m, rest), first[at], second[at])]
        along = norm(m[:, 2])
        up = norm(m[:, 1] - along * (m[:, 1] @ along))
        out.append((hand, np.stack([np.cross(up, along), up, along], -1), rest))
    return out


def main():
    """Every blow of the weapons asked for, each on a process of its own."""
    asked = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    names = [n for n in asked if n in LOCK] or list(LOCK)
    # A number or two solves only those kinds, to look at: nothing is written.
    only = [int(n) for n in asked if n.isdigit()]
    clock = time.time()
    with ProcessPoolExecutor(6) as pool:
        for name in names:
            weapon = Weapon(name)
            blade = name in ("Cutlass", "Dagger")
            idle = still(weapon, weapon.idle, 0.03, 14 if blade else 400, 11)
            guard = still(weapon, weapon.guard, 0.04, 20 if blade else 400, 6)
            report(weapon, "at rest, and on guard", np.array([0.0, 1.0]), np.stack([idle[0], guard[0]]), np.stack([idle[1], guard[1]]), np.zeros((2, 3)))
            out = list(pool.map(solved, [(name, i, idle) for i in range(len(weapon.blows)) if not only or weapon.blows[i][0] in only]))
            if only:
                for stage, length, found in out:
                    for kind, version, x, base, cost, tips, lock in found:
                        report(weapon, NAMES[kind] + (" again" if version else "") + f" (cost {cost:.0f})", stage, x, base, tips, lock)
                continue
            with open(os.path.join(HERE, "Blows", name + ".txt"), "w", newline="\n") as f:
                f.write("hold " + " ".join(str(v) for v in LOCK[name]) + "\n")

                def put(tag, hand, m, rest):
                    f.write(tag + " " + " ".join(f"{q:.4f}" for q in (*hand, *quaternion(m), *rest)) + "\n")
                for tag, (x, m) in (("idle", idle), ("guard", guard)):
                    v = x * SCALE
                    put(tag, v[:3], m, v[[7, 6, 8]])
                for stage, length, found in out:
                    for kind, version, x, base, cost, tips, lock in found:
                        report(weapon, NAMES[kind] + (" again" if version else "") + f" (cost {cost:.0f})", stage, x, base, tips, lock)
                        f.write(f"blow {kind} {version}\n")
                        moments = list(played(length, x, base, idle))
                        if version:
                            moments = same_blow(list(played(length, found[0][2], found[0][3], idle)), moments)
                        for hand, m, rest in moments:
                            put("at", hand, m, rest)
            print(f"BLOWS {name} solved in {time.time() - clock:.0f} s")


if __name__ == "__main__":
    main()
