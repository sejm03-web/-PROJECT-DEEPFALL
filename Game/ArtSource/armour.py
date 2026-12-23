"""The rest of what DEEPFALL's people wear (0.12.3), made from the same parts as the steel set in gear.py."""
import numpy as np

import faces as F
import gear as G
from gear import J, P, SPINE, around, guide, mirrored, plate, spines, tube, weigh
from sculpt import *  # noqa: F403

RING = np.radians(np.arange(20) * 18.0)


def middle(y):
    return (0, y, SPINE)


def everything():
    return [leather_cap(), mail_coif(), hood(), templar_helm(), jerkin(), mail_shirt(), coat(), templar_plate(), penitents_mail(), gloves(), leather_trousers(), worn_boots()]


# ------------------------------------------------------------------ Shared parts

def skull():
    """The plain head beneath every face, for hats to follow: its points, which way is out, and its crown."""
    grid = F.whole(F.shaped(F.half(), []))
    return grid, F.directions(grid), F.CREST * 0.001 + (0, 1.6, 0)


def belt(piece, y=1.030, over=0.019, surface="Leather", buckle="Brass"):
    p, w = around("coat", 1, [y], RING, middle)
    piece.add(*tube(p[0] + w[0] * over, 0.0125, 4, True, 0.5), surface, weigh=spines)
    piece.add(*stud((0, y, p[0][0][2] + over + 0.008), (0, 0, 1), 0.017, 4), buckle, weigh=spines)


def with_legs(q):
    """Skirts swing part of the way with whichever leg is beneath."""
    made = []
    for x, y, _ in np.asarray(q):
        share = np.clip((0.88 - y) / 0.22, 0, 1) * 0.62
        right = np.clip(0.5 + x / 0.10, 0, 1)
        made.append({k: v for k, v in (("spine_01", 1 - share), ("upperleg_r", share * right), ("upperleg_l", share * (1 - right))) if v > 0.001})
    return made


def skirt(piece, surface, low, spans, trim=None, flare=1.0, over=0.0, top=0.965):
    """Panels hanging from the waist; spans are the angles each one covers, 0 being the front."""
    ys = np.array([top, 0.900, 0.820, (0.820 + low) / 2, low])
    wide = np.array([0.172, 0.200, 0.212, 0.220, 0.228]) + over
    deep = np.array([0.124, 0.146, 0.156, 0.166, 0.176]) + over
    wide[2:] += (flare - 1) * np.array([0.02, 0.05, 0.08])
    for a, b in spans:
        t = np.radians(np.linspace(a, b, max(4, int((b - a) / 16) + 1)))
        wave = 1 + 0.030 * np.sin(t * 9)[None] * np.array([0, 0.2, 0.6, 1, 1.2])[:, None]
        rows = np.stack([np.sin(t)[None] * wide[:, None] * wave, np.repeat(ys[:, None], len(t), 1), SPINE - 0.004 + np.cos(t)[None] * deep[:, None] * wave], -1)
        out = np.broadcast_to(np.stack([np.sin(t), t * 0, np.cos(t)], -1), rows.shape)
        piece.add(*plate(rows, out, 0.0, 0.005), surface, weigh=with_legs)
        if trim:
            piece.add(*tube(np.concatenate([rows[1:, 0], rows[-1, 1:-1], rows[1:, -1][::-1]]), 0.0045, 4), trim, weigh=with_legs)


def throat(piece, surface, rows, thick=0.004, bones=("head", "neck", "spine_04")):
    """Cloth or mail round the neck and out over the shoulders: how high, how wide, how deep before and behind."""
    t = np.radians(np.arange(18) * 20.0)
    made = np.array([[(np.sin(a) * w, y, SPINE + 0.004 + np.cos(a) * (f if np.cos(a) > 0 else b)) for a in t] for y, w, f, b in rows])
    out = made - made.mean(1, keepdims=True)
    out /= np.linalg.norm(out, axis=-1, keepdims=True)
    piece.add(*plate(made, out, 0.0, thick, True), surface, weigh=lambda p: weigh(p, lambda n: n in bones, 1.5))
    return made


# ------------------------------------------------------------------ Heads

def leather_cap():
    piece = Piece("Head 1")
    grid, out, crown = skull()
    there = F.mask([2, 2, 2, 3, 3, 4, 5, 6, 11, 12, 12, 12])
    thick = np.full((23, 24), 0.0125)
    piece.add(*F.shell(grid, crown, there, thick), "Leather", "head")
    # Four seams from the crown, and a rolled edge.
    for c in (0, 6, 12, 18):
        last = {0: 2, 6: 5, 12: 12, 18: 5}[c]
        path = [crown + (0, 0.0145, 0)] + [grid[r, c] + out[r, c] * 0.0140 for r in range(0, last + 1)]
        piece.add(*tube(path, 0.0034, 4), "Cord", "head")
    piece.add(*stud(crown + np.array((0, 0.013, 0)), (0, 1, 0), 0.0095, 6), "Brass", "head")
    edge = [grid[2, c % 24] + out[2, c % 24] * 0.0135 for c in range(-3, 4)]
    piece.add(*tube(edge, 0.0058, 4), "Leather", "head")
    # Flaps over the ears, tied under the chin.
    for s in (-1, 1):
        rows = np.array([[(s * (0.083 + 0.004 * np.sin(k * np.pi)), y, -0.052 + k * wide + lean) for k in (0, 0.33, 0.67, 1)] for y, wide, lean in ((1.712, 0.066, 0.0), (1.680, 0.062, 0.004), (1.645, 0.046, 0.014), (1.618, 0.018, 0.028))])
        rows[0, :, 0] *= 0.93
        rows[-1, :, 0] *= 0.93
        ways = np.broadcast_to(np.array((s * 1.0, 0, 0)), rows.shape)
        piece.add(*plate(rows, ways, 0.004, 0.005), "Leather", "head")
        piece.add(*tube([(s * 0.076, 1.620, -0.012), (s * 0.066, 1.592, 0.004), (s * 0.034, 1.575, 0.022), (0, 1.571, 0.028)], 0.0032, 4), "Cord", "head")
    return piece


def close(there, lift, ears=0.019):
    """How far a close covering stands off, with room for the ears."""
    grid, _, _ = skull()
    thick = np.full((23, 24), lift)
    middle_of = (grid[:-1] + np.roll(grid, -1, 1)[:-1]) / 2 if grid.shape[0] > 23 else grid[:23]
    ear = np.array((0.072, 1.672, -0.022))
    for s in (-1, 1):
        near = np.exp(-(np.linalg.norm(middle_of[:23] - ear * (s, 1, 1), axis=-1) / 0.034) ** 2)
        thick[:near.shape[0]] = np.maximum(thick[:near.shape[0]], lift + (ears - lift) * near)
    return thick


def mail_coif():
    piece = Piece("Head 2")
    grid, out, crown = skull()
    rows = min(23, grid.shape[0] - 1)
    there = F.mask([2, 2, 2, 3, 4] + [rows] * 7)
    # Up under the jaw as well, so that only the face is open.
    for c in range(24):
        if min(c, 23 - c) < 5:
            there[19:rows, c] = True
    thick = close(there, 0.0095)
    piece.add(*F.shell(grid, crown, there, thick), "Mail", "head")
    rim = [grid[2, 0], grid[2, 2], grid[3, 4], grid[6, 5], grid[10, 5], grid[14, 5], grid[17, 4], grid[19, 2], grid[19, 0]]
    ways = [out[2, 0], out[2, 2], out[3, 4], out[6, 5], out[10, 5], out[14, 5], out[17, 4], out[19, 2], out[19, 0]]
    for s in (-1, 1):
        piece.add(*tube([(p + w * 0.0095) * (s, 1, 1) for p, w in zip(rim, ways)], 0.0046, 4), "Leather", "head")
    throat(piece, "Mail", ((1.580, 0.074, 0.072, 0.070), (1.530, 0.086, 0.080, 0.086), (1.492, 0.114, 0.092, 0.106), (1.456, 0.160, 0.108, 0.128)))
    return piece


def hood():
    piece = Piece("Head 3")
    grid, out, crown = skull()
    rows = min(23, grid.shape[0] - 1)
    there = F.mask([1, 1, 2, 3, 4] + [rows] * 7)
    thick = close(there, 0.020, 0.024) + F.ragged(41, -0.002, 0.003)
    fall = np.zeros(grid.shape)
    # Its edge stands forward over the brow and cheeks, and it falls to a point behind.
    for c in range(24):
        side = min(c, 24 - c)
        if side <= 6:
            fall[:20, c, 2] += 0.026 * (1 - side / 7) + 0.012
            fall[:3, c, 1] += 0.004
    fall[1:6, 10:15] += (0, 0.006, -0.018)
    fall[3, 12] += (0, -0.004, -0.024)
    piece.add(*F.shell(grid, crown, there, thick, fall), "Wool", "head")
    edge = [grid[r, c] + fall[r, c] + out[r, c] * 0.020 for r, c in ((1, 0), (1, 1), (2, 2), (3, 3), (4, 4), (7, 5), (11, 5), (15, 5), (18, 5))]
    for s in (-1, 1):
        piece.add(*tube([p * (s, 1, 1) for p in edge], 0.0062, 4), "Wool", "head")
        piece.add(*tube([p * (s, 1, 1) + (0, 0.001, 0.004) for p in edge], 0.0026, 3), "Silver", "head")
    throat(piece, "Wool", ((1.590, 0.086, 0.070, 0.092), (1.535, 0.096, 0.086, 0.100), (1.490, 0.122, 0.100, 0.118), (1.462, 0.158, 0.110, 0.134), (1.430, 0.182, 0.124, 0.146)), 0.005)
    piece.add(*stud((0, 1.500, SPINE + 0.105), (0, 0.2, 1), 0.0135, 6), "Silver", "spine_04")
    piece.add(*stud((0, 1.501, SPINE + 0.112), (0, 0.2, 1), 0.0062, 6), "BlueGem", "spine_04")
    return piece


def templar_helm():
    """A great helm: flat topped, with a cross of gilded brass about the sights."""
    piece = Piece("Head 5")
    cols, z0 = 24, -0.026
    a = np.arange(cols) * 2 * np.pi / cols
    rows = [(1.822, 0.074, 0.088, 0.094), (1.806, 0.092, 0.110, 0.114), (1.752, 0.099, 0.120, 0.124), (1.702, 0.102, 0.125, 0.128), (1.678, 0.103, 0.127, 0.128), (1.640, 0.102, 0.128, 0.124), (1.590, 0.097, 0.124, 0.116), (1.536, 0.092, 0.112, 0.116)]
    outer = np.array([[(np.sin(q) * w, y - (0.016 * max(0, np.cos(q)) if y < 1.55 else 0), z0 + np.cos(q) * (f if np.cos(q) > 0 else b) + (0.008 if np.cos(q) > 0.9 and y < 1.76 else 0)) for q in a] for y, w, f, b in rows])
    ways = outer - np.array([(0, y - 0.003, z0) for y, *_ in rows])[:, None]
    ways /= np.linalg.norm(ways, axis=-1, keepdims=True)
    holes = np.zeros((len(rows) - 1, cols), bool)
    for i in range(cols):
        q = np.cos(a[i] + np.pi / cols)
        holes[3, i] = 0.55 < q < 0.98
    piece.add(*plate(outer, ways, 0.0, 0.005, True, holes), "Steel", "head")
    top = np.concatenate([outer[0], [(0, 1.829, z0)]])
    piece.add(*facing_out(top, [(i, (i + 1) % cols, cols) for i in range(cols)], np.array((0, 1.69, z0))), "Steel", "head")
    piece.add(*tube(outer[1] + ways[1] * 0.002, 0.0056, 4, True), "Brass", "head")
    piece.add(*tube(outer[-1], 0.0052, 4, True), "Brass", "head")
    down = [outer[r][0] + (0, 0, 0.003) for r in range(1, 8)]
    piece.add(*tube(down, 0.0052, 4, flat=2.2, up=(0, 0, 1)), "Brass", "head")
    for r, r2 in ((3, 0.0040), (4, 0.0040)):
        piece.add(*tube([outer[r][i % cols] + ways[r][i % cols] * 0.003 for i in range(-5, 6)], r2, 4), "Brass", "head")
    for i in range(cols):
        if i % 3 == 0 and abs(np.cos(a[i])) < 0.95:
            piece.add(*stud(outer[2][i] + ways[2][i] * 0.001, ways[2][i], 0.0046), "Brass", "head")
    for s in (-1, 1):
        for i in range(3):
            for k in range(3 - i):
                q, y = s * (0.42 + k * 0.17 + i * 0.08), 1.632 - i * 0.016
                piece.add(*stud((np.sin(q) * 0.1015, y, z0 + np.cos(q) * 0.128), (np.sin(q), 0, np.cos(q)), 0.0038, 5), "Soot", "head")
    G.behind_the_sights(piece)
    return piece


# ------------------------------------------------------------------ Bodies

def jerkin():
    piece = Piece("Chest 1")
    G.arming_coat(piece, "Cloth", 0.860, 0.395, 0.0135)
    skirt(piece, "Cloth", 0.715, ((5, 175), (185, 355)), "Cord")
    belt(piece, 1.040, 0.021)
    # Toggles down the front, a leather collar, and patches on the shoulders.
    for y in (1.12, 1.19, 1.26, 1.33):
        p, w = around("coat", 1, [y], np.radians([-13, 0, 13]), middle)
        piece.add(*tube(p[0] + w[0] * 0.018, 0.0048, 4), "Cord", weigh=spines)
        piece.add(*stud(p[0][2] + w[0][2] * 0.018, w[0][2], 0.0078, 5), "Brass", weigh=spines)
    collar = throat(piece, "Leather", ((1.512, 0.090, 0.086, 0.086), (1.475, 0.100, 0.092, 0.096), (1.440, 0.128, 0.104, 0.114)), 0.005, ("neck", "spine_04"))
    piece.add(*tube(collar[0], 0.0042, 4, True), "Cord", weigh=lambda q: weigh(q, lambda n: n in ("spine_04", "neck"), 1.5))
    t = np.radians(np.linspace(-80, 80, 7))
    patch = np.array([[(x, 1.394 + np.cos(q) * r, SPINE - 0.005 + np.sin(q) * r * 1.05) for q in t] for x, r in ((0.165, 0.086), (0.225, 0.094), (0.290, 0.090), (0.335, 0.087))])
    out = np.broadcast_to(np.stack([t * 0, np.cos(t), np.sin(t)], -1), patch.shape)
    half = lambda q, e: [{"shoulder" + e: 0.4, "upperarm" + e: 0.6}] * len(q)  # noqa: E731
    mirrored(piece, *plate(patch, out, 0.0, 0.005), "Leather", weights=half)
    mirrored(piece, *tube(patch[-1], 0.0040, 4, up=(1, 0, 0)), "Cord", weights=half)
    return piece


def mail(piece, hem, sleeve):
    G.arming_coat(piece, "Mail", hem, sleeve, 0.014, 0.0)


def mail_shirt():
    piece = Piece("Chest 2")
    mail(piece, 0.780, 0.455)
    skirt(piece, "Mail", 0.700, ((8, 172), (188, 352)))
    belt(piece, 1.040, 0.017)
    throat(piece, "Leather", ((1.506, 0.083, 0.078, 0.078), (1.468, 0.091, 0.082, 0.086), (1.436, 0.118, 0.092, 0.104)), 0.005, ("neck", "spine_04"))
    # A strap across the chest, with a buckle.
    ends = [around("coat", 1, [y], [np.radians(a)], middle) for y, a in ((1.420, 52), (1.350, 34), (1.270, 12), (1.190, -14), (1.110, -44), (1.055, -72))]
    piece.add(*tube([p[0][0] + w[0][0] * 0.016 for p, w in ends], 0.0052, 4, flat=2.6, up=(0, 0, 1)), "Leather", weigh=spines)
    p, w = ends[2]
    piece.add(*stud(p[0][0] + w[0][0] * 0.020, w[0][0], 0.0165, 4), "Brass", weigh=spines)
    t = np.radians(np.arange(16) * 22.5)
    ring = np.array([(0.452, 1.385 + np.cos(q) * 0.070, SPINE - 0.006 + np.sin(q) * 0.070) for q in t])
    p, w = around("arm", 0, [0.450], t, lambda x: (x, 1.385, SPINE - 0.006))
    mirrored(piece, *tube(p[0] + w[0] * 0.021, 0.0058, 4, True, up=(1, 0, 0)), "Leather", "upperarm")
    return piece


def coat():
    """A long dark coat with a short cape at the shoulders and silver clasps."""
    piece = Piece("Chest 3")
    G.arming_coat(piece, "Wool", 0.800, 0.690, 0.015, 0.0)
    skirt(piece, "Wool", 0.560, ((14, 172), (188, 346)), "Silver", 1.5)
    belt(piece, 1.045, 0.019, "Leather", "Silver")
    for s in (-1, 1):
        # Lapels, turned back.
        rows = []
        for y, inner, outer in ((1.100, 3, 7), (1.200, 4, 17), (1.300, 5, 27), (1.385, 9, 33), (1.440, 22, 48)):
            p, w = around("coat", 1, [y], np.radians(np.linspace(inner, outer, 4)) * s, middle)
            rows.append((p[0] + w[0] * 0.019, w[0]))
        p, w = np.array([r[0] for r in rows]), np.array([r[1] for r in rows])
        piece.add(*plate(p, w, 0.0, 0.004), "Leather", weigh=spines)
        piece.add(*tube(p[:, -1] + w[:, -1] * 0.001, 0.0026, 3), "Silver", weigh=spines)
    for y in (1.110, 1.175, 1.240):
        p, w = around("coat", 1, [y], np.radians([-10, 0, 10]), middle)
        piece.add(*tube(p[0] + w[0] * 0.025, 0.0040, 4), "Silver", weigh=spines)
        for k in (0, 2):
            piece.add(*stud(p[0][k] + w[0][k] * 0.025, w[0][k], 0.0072, 6), "Silver", weigh=spines)
    throat(piece, "Wool", ((1.530, 0.096, 0.086, 0.090), (1.492, 0.088, 0.082, 0.084), (1.455, 0.106, 0.086, 0.096), (1.430, 0.128, 0.092, 0.110)), 0.005, ("neck", "spine_04"))
    t = np.radians(np.linspace(-105, 105, 9))
    half = lambda q, e: [{"shoulder" + e: 0.35, "upperarm" + e: 0.65}] * len(q)  # noqa: E731
    for i, (near, far, r0, r1) in enumerate(((0.150, 0.300, 0.097, 0.101), (0.150, 0.355, 0.090, 0.095))):
        cape = np.array([[(near + (far - near) * k, 1.392 + np.cos(q) * (r0 + (r1 - r0) * k), SPINE - 0.005 + np.sin(q) * (r0 + (r1 - r0) * k) * 1.08) for q in t] for k in (0, 0.5, 1)])
        out = np.broadcast_to(np.stack([t * 0, np.cos(t), np.sin(t)], -1), cape.shape)
        mirrored(piece, *plate(cape, out, 0.0, 0.004), "Leather" if i == 0 else "Wool", weights=half)
        mirrored(piece, *tube(cape[-1], 0.0034, 4, up=(1, 0, 0)), "Silver", weights=half)
    t = np.radians(np.arange(14) * 360 / 14)
    p, w = around("arm", 0, [0.640, 0.692], t, lambda x: (x, 1.385, SPINE - 0.004))
    over = np.array([[0.022] * 14, [0.027] * 14])
    mirrored(piece, *plate(p, w, over, 0.005, True), "Leather", "forearm")
    mirrored(piece, *tube(p[0] + w[0] * 0.023, 0.0034, 4, True, up=(1, 0, 0)), "Silver", "forearm")
    return piece


def templar_plate():
    piece = G.steel_cuirass("Chest 5", "RedWool", "Steel", "Brass", "Brass", cross="RedWool")
    skirt(piece, "Linen", 0.560, ((-30, 30), (150, 210)), "Brass", 0.9, 0.012, 1.035)
    p, w = around("coat", 1, [0.800], [0], middle)
    z = SPINE - 0.004 + 0.176 + 0.014
    piece.add(*tube([(0, 0.800, z - 0.004), (0, 0.620, z + 0.008)], 0.0042, 4, flat=3.4, up=(0, 0, 1)), "RedWool", weigh=with_legs)
    piece.add(*tube([(-0.050, 0.735, z - 0.006), (0, 0.735, z + 0.002), (0.050, 0.735, z - 0.006)], 0.0042, 4, flat=3.4, up=(0, 0, 1)), "RedWool", weigh=with_legs)
    return piece


def penitents_mail():
    """Black mail under a dark breastplate, bound with chains of gold and set with one red stone."""
    piece = G.steel_cuirass("Chest 6", "Mail", "DarkIron", "Gold", "Gold", cross=None, hoops=False, sleeve=0.565, quilt=0.0)
    skirt(piece, "Mail", 0.640, ((8, 172), (188, 352)), "Gold")
    for s in (-1, 1):
        ends = [around("coat", 1, [y], [np.radians(a * s)], middle) for y, a in ((1.375, 38), (1.320, 24), (1.262, 0), (1.190, -26), (1.110, -52), (1.050, -72))]
        line = [p[0][0] + w[0][0] * (0.028 if abs(i - 2) < 2 else 0.022) for i, (p, w) in enumerate(ends)]
        for a, b in zip(line[:-1], line[1:]):
            for k in np.arange(0, 1, 0.25):
                piece.add(*stud(a + (b - a) * k + (0, 0, 0.004), ends[2][1][0][0], 0.0072 if int(k * 4) % 2 else 0.0056, 6), "Gold", weigh=spines)
    p, w = around("coat", 1, [1.262], [0], middle)
    at = p[0][0] + (0, 0, 0.033)
    piece.add(*stud(at, (0, 0, 1), 0.026, 8), "Gold", weigh=spines)
    piece.add(*stud(at + (0, 0, 0.007), (0, 0, 1), 0.0145, 6), "RedGem", weigh=spines)
    # Thorns along each shoulder.
    for x, y, r in ((0.165, 1.474, 0.026), (0.232, 1.484, 0.034), (0.290, 1.476, 0.028)):
        base = np.array([(x + np.cos(q) * 0.011, y, SPINE - 0.005 + np.sin(q) * 0.011) for q in np.arange(5) * 2 * np.pi / 5] + [(x + 0.008, y + r, SPINE - 0.008)])
        spike = [(i, (i + 1) % 5, 5) for i in range(5)] + [tuple(range(5))]
        mirrored(piece, *facing_out(base, spike, base[:5].mean(0) + (0, 0.004, 0)), "DarkIron", "shoulder" if x < 0.2 else "upperarm")
    return piece


# ------------------------------------------------------------------ Hands, legs and feet

def gloves():
    piece = Piece("Hands 2")
    G.glove(piece, "Leather", 0.0022, 0.72)
    t = np.radians(np.arange(14) * 360 / 14)
    p, w = around("arm", 0, [0.655, 0.690, 0.735, 0.765], t, lambda x: (x, 1.385, SPINE - 0.004))
    over = np.array([0.015, 0.0105, 0.0070, 0.0058])[:, None] * np.ones(14)
    mirrored(piece, *plate(p, w, over, 0.0035, True), "Leather", "forearm")
    mirrored(piece, *tube(p[0] + w[0] * 0.015, 0.0036, 4, True, up=(1, 0, 0)), "Cord", "forearm")
    mirrored(piece, *tube(p[3] + w[3] * 0.0066, 0.0034, 4, True, up=(1, 0, 0)), "Cord", "forearm")
    # A stitched pad over the knuckles.
    a = np.linspace(-1, 1, 6)
    rows = np.array([[(x - 0.004 * k * k, 1.385 + h * (1 - 0.50 * k * k) + 0.0054, SPINE + 0.002 + k * 0.043) for k in a] for x, h in ((0.838, 0.0245), (0.862, 0.0245), (0.884, 0.0225))])
    out = np.broadcast_to(np.stack([a * 0, 1 - 0.6 * np.abs(a), a * 0.8], -1), rows.shape).copy()
    out /= np.linalg.norm(out, axis=-1, keepdims=True)
    mirrored(piece, *plate(rows, out, 0.0, 0.003), "Leather", "hand")
    return piece


def leather_trousers():
    piece = Piece("Legs 1")
    G.trousers(piece, "Leather", 0.10, 0.010, 23, 0.005)
    hip, knee, ankle = J("upperleg_r"), J("shin_r"), J("foot_r")

    def along(y):
        a, b = (hip, knee) if y > knee[1] else (knee, ankle)
        return a + (b - a) * (y - a[1]) / (b[1] - a[1])

    # Laced down the outside, and patched at the knee.
    ys = np.linspace(0.760, 0.540, 8)
    p, w = around("leg", 1, ys, np.radians([80, 96]), along)
    for i in range(7):
        k = i % 2
        mirrored(piece, *tube([p[i][k] + w[i][k] * 0.0135, p[i + 1][1 - k] + w[i + 1][1 - k] * 0.0135], 0.0030, 4), "Cord", "upperleg")
    t = np.radians(np.linspace(-58, 58, 7))
    p, w = around("leg", 1, [0.405, 0.440, 0.480, 0.525], t, along)
    both = lambda q, e: weigh(q, lambda n: n in ("upperleg" + e, "shin" + e), 1.3)  # noqa: E731
    mirrored(piece, *plate(p, w, 0.0165, 0.004), "Leather", weights=both)
    for r in (0, 3):
        mirrored(piece, *tube(p[r] + w[r] * 0.0165, 0.0028, 4), "Cord", weights=both)
    p, w = around("torso", 1, [0.992], RING, middle)
    low = lambda q: weigh(q, lambda n: n.startswith(("spine_01", "spine_02")), 1.6)  # noqa: E731
    piece.add(*tube(p[0] + w[0] * 0.012, 0.0105, 4, True, 0.5), "Leather", weigh=low)
    piece.add(*stud((0, 0.992, p[0][0][2] + 0.018), (0, 0, 1), 0.013, 4), "Brass", weigh=low)
    return piece


def worn_boots():
    piece = Piece("Boots 2")
    G.boot(piece, "Leather", 0.215, 0.0095)
    knee, ankle = J("shin_r"), J("foot_r")
    q = np.arange(12) * 2 * np.pi / 12
    ways = np.stack([np.sin(q), q * 0, np.cos(q)], -1)

    def ring(y, over):
        start = ankle + (knee - ankle) * (y - ankle[1]) / (knee[1] - ankle[1])
        return start + ways * (reach(guide("leg"), start, ways) + over)[:, None]

    # The top turned down, and cord wound round to hold them on.
    top = np.array([ring(0.176, 0.020), ring(0.205, 0.018), ring(0.226, 0.0125)])
    mirrored(piece, *plate(top, np.broadcast_to(ways, top.shape), 0.0, 0.004, True), "Leather", "shin")
    for y, lean in ((0.128, 0.007), (0.150, -0.008), (0.166, 0.006)):
        turn = ring(y, 0.0125)
        turn[:, 1] += np.sin(q) * lean
        mirrored(piece, *tube(turn, 0.0034, 4, True), "Cord", "shin")
    return piece
