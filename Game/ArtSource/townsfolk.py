"""The seven people of the hideout (0.12.11), each dressed for their trade. Run with:

blender --background --factory-startup --python townsfolk.py -- [picture folder or -] [names]
"""
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
os.environ["DEEPFALL_OUT"] = os.path.join(HERE, "Townsfolk")
from monsters import *  # noqa: E402,F403
import monsters as M  # noqa: E402
import faces as F  # noqa: E402
import build as W  # noqa: E402

HER = F.PEOPLE[5]
FACES = {
    # Hild: freckled and strong-jawed, red hair tied back from the fire.
    11: dict(HER, skin="SkinPale", lips="LipsPale", hair="HairRed", brow=(0.0032, 0.0021, 0.05),
             face=HER["face"] + [((56, -10, -5), 28, (4.5, -1.5, 1)), ((0, 53, 92), 12, (0, -1.5, 2.0)), ((50, 44, 38), 17, (2.0, 0, 1.0))]),
    # Bram: bald, broad and black-bearded, with a nose broken more than once.
    12: dict(skin="SkinOlive", lips="Lips", hair="HairBlack", brow=(0.0060, 0.0036, -0.05), eyes=0,
             face=[((56, -10, -6), 28, (6.0, -1.0, 1)), ((52, 45, 36), 20, (3.5, 0, 2.0)), ((0, 53, 92), 11, (2.0, -1.0, -2.0)), ((0, 72, 79), 9, (-1.5, 0, 3.0)), ((22, 98, 68), 20, (0, -1.5, 3.0)), ((60, 112, 28), 24, (3.0, 0, 0))],
             hairline=None, deep=(0, 0), style="shaven", beard="full", ears=(1.10, 0.5)),
    # Odo: well fed, with a grey moustache and quick eyes.
    13: dict(skin="Skin", lips="Lips", hair="HairGrey", brow=(0.0046, 0.0030, 0.35), eyes=0,
             face=[((48, 42, 42), 22, (5.0, 0, 5.0)), ((52, 8, 10), 26, (6.5, -2.0, 3.0)), ((0, -8, 74), 18, (0, 1.0, 1.5)), ((0, 53, 92), 11, (0, 0, 2.5)), ((9, 52, 83), 9, (2.0, 0, 1.0)), ((31, 76, 53), 8, (0, 0.8, 1.0))],
             hairline=[2, 2, 2, 2, 3, 4, 6, 6, 12, 13, 13, 13], deep=(6, 10), style="side", beard="moustache"),
    # Maud: past sixty, lined and kind.
    14: dict(HER, skin="Skin", lips="LipsPale", hair="HairGrey", brow=(0.0024, 0.0016, 0.1), lashes=False,
             face=HER["face"] + [((48, 44, 40), 17, (-3.0, -1.0, -3.5)), ((50, 10, 20), 16, (1.0, -2.5, 0)), ((0, 33, 78), 10, (0, 0, -1.8)), ((31, 70, 55), 9, (0, -1.0, 1.0))]),
    # Sable: pale and sharp, seldom out of a cellar.
    15: dict(skin="SkinPale", lips="LipsPale", hair="HairBlack", brow=(0.0036, 0.0020, 0.25), eyes=0,
             face=[((48, 45, 40), 19, (-5.0, 0, -4.0)), ((57, -8, -8), 24, (-3.5, 0, 0)), ((0, 53, 92), 11, (0, -2.5, 3.0)), ((56, 68, 34), 13, (1.5, 0.5, 2.0)), ((0, -8, 77), 13, (0, -3, 1.5))],
             hairline=[2, 2, 2, 2, 3, 4, 6, 6, 12, 13, 13, 13], deep=(5, 8), style="side", beard="trimmed"),
    # Vey: grey at the temples, scarred, and unimpressed.
    16: dict(F.PEOPLE[3], hair="HairGrey", scar=True, brow=(0.0044, 0.0028, -0.1),
             face=F.PEOPLE[3]["face"] + [((50, 44, 38), 17, (-2.5, 0, -2.0)), ((57, -10, -8), 25, (2.5, 0, 0)), ((0, 53, 92), 10, (0, -2.0, 3.0))]),
    # Ansel: old and long-faced, with a scholar's beard.
    17: dict(F.PEOPLE[1], skin="SkinPale", lips="LipsPale", brow=(0.0058, 0.0034, 0.2), lean=5,
             face=[((48, 45, 40), 19, (-5.0, 0, -4.0)), ((0, 53, 92), 11, (0, -3.0, 2.0)), ((0, 88, 65), 13, (0, 1.0, 2.0)), ((57, -8, -8), 24, (-3.0, 0, 0)), ((31, 87, 55), 9, (0, -1.0, 0))]),
}
F.PEOPLE.update(FACES)
# Only those who live here are needed.
for _n in (1, 2, 3, 4, 5):
    F.PEOPLE.pop(_n)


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


def person(name, number, dress, build, her=False, hair=True, hands=None):
    """Dresses someone, cut to a woman's shape if need be, and gives them their own head."""
    clothes = Piece(name)
    dress(clothes)
    head = Piece(name)
    bare = man(head, number, True, hair)
    if hands is not False:
        put(clothes, bare)
    # Bare forearms, wherever a sleeve stops short.
    whole_ = [p for p in P.body_pieces() if p.name == "Body"][0]
    put(clothes, whole_, None, lambda p: np.abs(p[:, 0]) < 0.40)
    if her:
        clothes = W.hers(clothes, 0.030)
        clothes.name = name
    put(clothes, head)
    skin_ = FACES[number]["skin"]
    clothes.faces = [(f, skin_ if s == "Skin" else s) for f, s in clothes.faces]
    return clothes, None, build


def apron(piece, surface, bib=1.350, low=0.50, wide=62, over=0.034, ties="Cord", ragged=0.0, seed=1, bib_wide=26, full=0.0):
    """A work apron: a bib on the chest, tied behind the neck and round the waist, and a long skirt before the legs."""
    heights = np.linspace(bib, 1.030, 6)
    grid, ways = [], []
    for y in heights:
        k = (bib - y) / (bib - 1.030)
        half = bib_wide + (wide - bib_wide) * k ** 1.6
        p, w = G.around("coat", 1, [y], np.radians(np.linspace(-half, half, 11)), A.middle)
        grid.append(p[0] + w[0] * over)
        ways.append(w[0])
    piece.add(*G.plate(np.array(grid), np.array(ways), 0.0, 0.006), surface, weigh=G.spines)
    last, k = grid[-1], np.linspace(0, 1, 6)
    rows = []
    for t in k:
        y = 1.030 + (low - 1.030) * t
        row = last.copy()
        row[:, 1] = y
        a = np.linspace(-1, 1, 11)
        row[:, 0] *= 1 + (0.16 + full * 0.5) * t
        row[:, 2] = SPINE + (row[:, 2] - SPINE) * (1 + 0.20 * np.sin(min(t * 2.2, 1.57)) + full * t ** 0.7) + 0.012 * t * np.sin(a * 7 + seed)
        rows.append(row)
    rows = np.array(rows)
    if ragged:
        rows[-1, :, 1] += np.random.default_rng(seed).uniform(0, ragged, 11)
    out = rows - np.array((0, 0, SPINE))
    out[..., 1] = 0
    piece.add(*G.plate(rows, out / np.linalg.norm(out, axis=-1, keepdims=True), 0.0, 0.006), surface, weigh=A.with_legs)
    for side in (0, -1):
        piece.add(*G.tube([g[side] for g in grid], 0.0052, 4), ties, weigh=G.spines)
    for s in (-1, 1):
        strap(piece, [(bib - 0.006, s * (bib_wide - 3)), (1.405, s * 34), (1.450, s * 62), (1.462, s * 110), (1.455, s * 150)], ties if ties != "Cord" else surface, 0.012, 0.005, over - 0.004, "coat")
    girdle(piece, 1.040, over + 0.008, 0.009, ties, "Brass", "coat")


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
        apron(piece, "Leather", 1.345, 0.46, 66, 0.020, "Leather", 0.02, 3)
        G.glove(piece, "Leather", 0.0050, 0.66, 900)
        pouch(piece, 74)
        # Tongs through the belt.
        for d in (0.0, 0.022):
            piece.add(*G.tube([(-0.205 - d, 1.10, 0.010), (-0.212 - d * 0.4, 0.98, 0.018), (-0.222 + d, 0.80, 0.030), (-0.226 + d * 1.2, 0.74, 0.034)], 0.006, 4), "DarkIron", weigh=lambda p: [{"spine_01": 1.0}] * len(p))
    return person("Hild", 11, dress, HerBuild({"upperarm": (1.0, 1.10, 1.10), "forearm": (1.0, 1.06, 1.06), "spine_04": (1.05, 1.0, 1.03)}, {"spine_04": 3, "neck": 4}, 1.76), her=True, hands=False)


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
        put(piece, worn("Wraps"), {"Linen": "Leather"})
    return person("Bram", 12, dress, Build({"spine_01": (1.10, 1, 1.16), "spine_02": (1.12, 1, 1.20), "spine_03": (1.08, 1, 1.10), "upperarm": (1.0, 1.08, 1.08), "neck": (1.08, 0.94, 1.08)}, {"spine_04": 5, "neck": 4}, 1.84))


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
        tricorne(piece, "Leather", "Brass")
    return person("Odo", 13, dress, Build({"spine_01": (1.14, 1, 1.24), "spine_02": (1.16, 1, 1.32), "spine_03": (1.08, 1, 1.14), "upperleg": (1.05, 1, 1.05)}, {"spine_02": -2, "spine_04": 4, "neck": 2}, 1.80))


def maud():
    def dress(piece):
        put(piece, worn("Shirt"), {"Linen": "Cloth"})
        sleeves(piece, "Cloth", 0.20, 0.60, 0.012)
        robe(piece, "Cloth", ((1.050, 0.172, 0.136, 0.142), (0.90, 0.206, 0.164, 0.176), (0.60, 0.236, 0.200, 0.214), (0.30, 0.262, 0.230, 0.246), (0.09, 0.280, 0.250, 0.268)), folds=12, deep=0.05, ragged=0.02, seed=8)
        G.boot(piece, "Leather", 0.20, 0.010)
        apron(piece, "Linen", 1.330, 0.34, 58, 0.022, "Linen", 0.02, 5, 22, 0.62)
        A.throat(piece, "RedWool", ((1.530, 0.080, 0.072, 0.088), (1.485, 0.112, 0.100, 0.108), (1.445, 0.140, 0.112, 0.128)), 0.006)
        pouch(piece, 68, 0.985, (0.12, 0.10, 0.05))
        flask(piece, -48, 0.985, "GreenGlass", 0.9)
        put(piece, worn("Head 1"), {"Leather": "Linen", "Cord": "Linen", "Brass": "Linen", "DarkIron": "Linen"})
    return person("Maud", 14, dress, HerBuild({"spine_01": (1.08, 1, 1.10), "spine_02": (1.10, 1, 1.10)}, {"spine_03": 5, "spine_04": 9, "neck": 12}, 1.66), her=True)


def alchemist():
    def dress(piece):
        G.arming_coat(piece, "Cloth", 0.92, 0.45, 0.012, 0.0)
        robe(piece, "Cloth", ((1.040, 0.180, 0.142, 0.148), (0.88, 0.212, 0.172, 0.182), (0.60, 0.240, 0.206, 0.218), (0.32, 0.266, 0.234, 0.250), (0.07, 0.288, 0.256, 0.276)), folds=11, deep=0.055, ragged=0.05, seed=4)
        G.boot(piece, "Leather", 0.20, 0.010)
        wide_sleeves(piece, "Cloth", "Brass", 0.20, 0.7)
        apron(piece, "Leather", 1.300, 0.62, 52, 0.026, "Leather", 0.03, 9, 22, 0.50)
        put(piece, worn("Head 3"), {"Wool": "Cloth", "Silver": "Brass", "BlueGem": "GreenGem"})
        for turn, y, glass, size in ((40, 0.985, "GreenGlass", 1.0), (62, 0.980, "AmberGem", 0.85), (-42, 0.985, "BlueGlass", 0.95), (-64, 0.978, "RedGem", 0.8)):
            flask(piece, turn, y, glass, size)
        G.glove(piece, "Leather", 0.0035, 0.70, 800)
    return person("Alchemist", 15, dress, Build({"spine_01": (0.94, 1, 0.94), "spine_02": (0.94, 1, 0.94)}, {"spine_03": 7, "spine_04": 12, "neck": 16}, 1.80), hair=False, hands=False)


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
        put(piece, worn("Wraps"), {"Linen": "Leather"})
    return person("Vey", 16, dress, Build({"spine_04": (1.05, 1, 1.03)}, {"spine_04": -2, "neck": -2}, 1.86))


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
        piece, eyes, build = EVERYONE_HERE[name]()
        points, joints = write_monster(piece, eyes, build)
        print("PEOPLE", name, len(piece.faces), "faces")
        if asked and asked[0] != "-":
            shown, tall, head = standing(piece, points, joints), points[:, 1].max(), joints["head"]
            picture([shown], [((0, tall * 0.5, 0), a, 5, tall * 1.12) for a in (18, 90, 200)] + [((0, head[1] + 0.05, head[2]), 24, 2, 0.62)], os.path.join(asked[0], name + ".png"), 560, 4)
    print("PEOPLE done")
