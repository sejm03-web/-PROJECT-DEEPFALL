"""Draws the interface's frames (0.19.1): thorned silver rails and corners, the tab bar, slots, bars, buttons, keys and small signs.

Run with Blender's Python:  blender --background --factory-startup --python uiframes.py
Everything is drawn from the shapes below, at twice the size it is shown at on a 1080p screen, and packed into one picture,
Resources/UI/Frames.png, with a table beside it saying where each piece lies. Resources/UI/Board.png is the dark hide behind the menus.
With "-- title" at the end it draws the game's name for the main menu instead, Resources/UI/Title.png.

Sizes are in units: one unit is one pixel at 1080p. Light falls from above and a little to the left, with a faint warm light from below."""
import os
import re
import struct
import sys
import zlib

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "Assets", "_Project", "Resources", "UI")
S = 2       # pixels to a unit
FINE = 4    # samples to a pixel, each way
GAP = 8     # clear pixels round each piece in the packed picture
WIDE = 2048


def rgb(code):
    return np.array([int(code[i:i + 2], 16) / 255 for i in (1, 3, 5)])


# ---------------------------------------------------------------- Shapes: each is a list of outlines, each a list of points

def star(x, y, tall, waist, wide=None):
    c = tall if wide is None else wide
    return [[(x, y - tall), (x + waist, y - waist), (x + c, y), (x + waist, y + waist), (x, y + tall), (x - waist, y + waist), (x - c, y), (x - waist, y - waist)]]


def curve(a, b, c, n=8):
    t = np.linspace(0, 1, n + 1)[1:, None]
    a, b, c = (np.array(p, float) for p in (a, b, c))
    return [tuple(p) for p in (1 - t) ** 2 * a + 2 * (1 - t) * t * b + t * t * c]


def briar(line, start, end, thorns=(), n=18):
    """A branch that thins along a curve, with thorns leaning the way it grows. Each thorn: how far along, which side, how long."""
    p0, p1, p2, p3 = (np.array(p, float) for p in line)

    def at(t):
        u = 1 - t
        return u ** 3 * p0 + 3 * u * u * t * p1 + 3 * u * t * t * p2 + t ** 3 * p3

    def way(t):
        d = at(min(1, t + 0.01)) - at(max(0, t - 0.01))
        return d / (np.linalg.norm(d) or 1)

    left, right = [], []
    for i in range(n + 1):
        t = i / n
        p, k, w = at(t), way(t), (start + (end - start) * t) / 2
        side = np.array((-k[1], k[0])) * w
        left.append(tuple(p + side))
        right.append(tuple(p - side))
    out = [left + right[::-1]]
    for t, sign, long in thorns:
        p, k = at(t), way(t)
        foot, side = k * long * 0.32, np.array((-k[1], k[0])) * sign
        tip = p + side * long + k * long * 0.55
        out.append([tuple(p - foot)] + curve(p - foot, p + side * long * 0.45, tip) + curve(tip, p + side * long * 0.3 + foot, p + foot))
    return out


def path(text):
    """Outlines from a path of straight lines written as SVG writes them."""
    out, at = [], (0.0, 0.0)
    for letter, rest in re.findall(r"([MLHVZ])([^MLHVZ]*)", text):
        numbers = [float(v) for v in re.findall(r"-?\d*\.?\d+", rest)]
        if letter == "M":
            out.append([])
        if letter in "ML":
            for i in range(0, len(numbers), 2):
                at = (numbers[i], numbers[i + 1])
                out[-1].append(at)
        elif letter == "H":
            at = (numbers[0], at[1])
            out[-1].append(at)
        elif letter == "V":
            at = (at[0], numbers[0])
            out[-1].append(at)
    return out


def moved(shape, x=0.0, y=0.0, sx=1.0, sy=1.0):
    return [[(x + px * sx, y + py * sy) for px, py in outline] for outline in shape]


def turned(shape):
    """Across for down: the other half of a corner."""
    return [[(y, x) for x, y in outline] for outline in shape]


def corner():
    a = [(-6, 8), (26, -26), (62, 22), (128, 1)]
    b = [(4, 4), (44, 2), (58, 40), (30, 44)]
    d = [(56, 2), (70, 18), (92, 20), (104, 10)]
    half = (briar(a, 11, 2.5, [(.16, -1, 20), (.34, -1, 16), (.5, 1, 17), (.68, -1, 14), (.84, 1, 8)])
            + briar(b, 5, 1.2, [(.3, -1, 9), (.62, -1, 8)]) + briar(d, 3.5, 1, [(.5, 1, 7)]))
    return half + turned(half) + briar([(2, 2), (-14, -12), (-20, -20), (-34, -34)], 9, .6, [(.45, 1, 11), (.45, -1, 11)]) + star(0, 0, 19, 5)


def small_corner():
    half = path("M0 -2L34 -1.5L40 0L34 2.5L0 3Z") + briar([(3, 3), (16, 4), (20, 14), (12, 18)], 3, 1)
    return half + turned(half) + star(0, 0, 13, 3.5)


def middle():
    side = briar([(8, 0), (22, -9), (34, 7), (58, 0)], 4, .8, [(.3, -1, 8), (.6, 1, 7)])
    return star(0, 0, 17, 5, 11) + side + moved(side, sx=-1)


def tab_end():
    """The thorned end of the tab bar, growing to the left of where it is put."""
    upper = (briar([(6, -18), (-26, -60), (-62, -6), (-120, -10)], 7, 1, [(.2, 1, 14), (.4, -1, 14), (.6, 1, 13), (.8, -1, 9)])
             + briar([(10, -28), (40, -48), (70, -26), (130, -33)], 5, 1, [(.3, -1, 10), (.6, 1, 8)]))
    return upper + moved(upper, sy=-1) + star(-2, 0, 40, 6, 26) + star(-128, 0, 14, 4, 18)


def ring(x, y, w, h, thick):
    """A square rail: an outline and the hole in it, to be filled as one."""
    t = thick
    return [[(x, y), (x + w, y), (x + w, y + h), (x, y + h)], [(x + t, y + t), (x + w - t, y + t), (x + w - t, y + h - t), (x + t, y + h - t)]]


def lozenge(w, h, out=0.0, point=None):
    """A bar pointed at both ends."""
    k = h / 2 if point is None else point
    m = h / 2
    return [[(-out * 1.2, m), (k - out * 0.4, -out), (w - k + out * 0.4, -out), (w + out * 1.2, m), (w - k + out * 0.4, h + out), (k - out * 0.4, h + out)]]


SIGNS = {
    "Heart": "M12 21L3 11V6L7 3L12 7L17 3L21 6V11Z",
    "Bolt": "M14 1L4 13H10L8 23L20 9H13Z",
    "Shield": "M12 1L21 4V12L12 23L3 12V4Z",
    "Boot": "M7 2H15V13L22 17V22H5V13Z",
    "Wind": "M2 8H15L18 4L20 8L17 11H2ZM2 14H12L15 18L12 21L10 18H2Z",
    "Glass": "M5 2H19V5L13 12L19 19V22H5V19L11 12L5 5Z",
    "Ear": "M8 22L5 12L8 4L14 2L20 6V12L15 16L13 22Z",
    "Helm": "M12 1L20 6L21 15L17 23H14V14H19V11H5V14H10V23H7L3 15L4 6Z",
    "Bag": "M8 6V3L10 1H14L16 3V6H21L23 21L20 23H4L1 21L3 6ZM10 6H14V3.5H10Z",
    "Scroll": "M3 2H17L20 5V18H23V21L20 23H7L4 20V7H1V4ZM8 7V9.5H16V7ZM8 12V14.5H16V12Z",
    "Map": "M1 4L8 1L16 4L23 1V20L16 23L8 20L1 23ZM7.4 4V18L9 18.6V4.6Z",
    "Tick": "M1 13L5 9L9.5 13.5L20 2L23.5 5.5L10 21Z",
    "Lock": "M4 11H6V7L9 2H15L18 7V11H20V23H4ZM9 11H15V7.6L13.6 5H10.4L9 7.6ZM11 14.5V19H13V14.5Z",
    "Cog": "M10 1H14L15 5L19 3L21 6L18 9L23 10V14L18 15L21 18L18 21L15 19L14 23H10L9 19L6 21L3 18L6 15L1 14V10L6 9L3 6L6 3L9 5ZM12 8.5L8.5 12L12 15.5L15.5 12Z",
}


# ---------------------------------------------------------------- Filling shapes in, and lighting them

class Sheet:
    """A piece as it is drawn: how much of each pixel is covered. (0, 0) is the piece's own corner, inside its margin."""

    def __init__(self, w, h, mx, my=None):
        self.w, self.h, self.mx, self.my = w, h, mx, mx if my is None else my
        self.wide, self.high = round((w + self.mx * 2) * S), round((h + self.my * 2) * S)
        self.cover = np.zeros((self.high * FINE, self.wide * FINE), bool)

    def _fill(self, outlines):
        k = S * FINE
        rounds = [np.array([((x + self.mx) * k, (y + self.my) * k) for x, y in o]) for o in outlines]
        every = np.concatenate(rounds)
        x0, y0 = np.maximum(np.floor(every.min(0)).astype(int), 0)
        x1, y1 = np.minimum(np.ceil(every.max(0)).astype(int) + 1, (self.cover.shape[1], self.cover.shape[0]))
        if x1 <= x0 or y1 <= y0:
            return (0, 0, 0, 0), None
        inside = np.zeros((y1 - y0, x1 - x0), bool)
        across = np.arange(x0, x1) + 0.5
        for points in rounds:
            for (ax, ay), (bx, by) in zip(points, np.roll(points, -1, 0)):
                if ay == by:
                    continue
                low, high = sorted((ay, by))
                rows = np.arange(max(y0, int(np.ceil(low - 0.5))), min(y1, int(np.ceil(high - 0.5))))
                if len(rows):
                    cut = ax + (rows + 0.5 - ay) * (bx - ax) / (by - ay)
                    inside[rows - y0] ^= across[None, :] > cut[:, None]
        return (x0, y0, x1, y1), inside

    def add(self, shape):
        """Lays each outline over what is there."""
        for outline in shape:
            self.cut([outline])
        return self

    def cut(self, outlines):
        """Lays one shape whose later outlines are holes in the first."""
        (x0, y0, x1, y1), inside = self._fill(outlines)
        if inside is not None:
            self.cover[y0:y1, x0:x1] |= inside
        return self

    def alpha(self):
        return self.cover.reshape(self.high, FINE, self.wide, FINE).mean((1, 3))


def blur(a, units):
    sigma = units * S
    reach = int(sigma * 3) + 1
    k = np.exp(-0.5 * (np.arange(-reach, reach + 1) / sigma) ** 2)
    k /= k.sum()
    for axis in (0, 1):
        a = np.apply_along_axis(lambda line: np.convolve(np.pad(line, reach), k, "valid"), axis, a)
    return a


def grain(high, wide, across, rng, octaves=3):
    """Cloudy noise about a half, with its largest patches this many pixels across."""
    out, weight, total = np.zeros((high, wide)), 1.0, 0.0
    for _ in range(octaves):
        rows, cols = np.arange(high) / across[1], np.arange(wide) / across[0]
        dots = rng.random((int(rows[-1]) + 3, int(cols[-1]) + 3))
        r, c = rows.astype(int), cols.astype(int)
        fr, fc = rows - r, cols - c
        fr, fc = (fr * fr * (3 - 2 * fr))[:, None], (fc * fc * (3 - 2 * fc))[None, :]
        top = dots[r][:, c] * (1 - fc) + dots[r][:, c + 1] * fc
        low = dots[r + 1][:, c] * (1 - fc) + dots[r + 1][:, c + 1] * fc
        out += (top * (1 - fr) + low * fr) * weight
        total += weight
        weight *= 0.5
        across = (across[0] / 2, across[1] / 2)
    return out / total


def light(turn, height):
    a, e = np.radians(turn), np.radians(height)
    return np.array((np.cos(a) * np.cos(e), np.sin(a) * np.cos(e), np.sin(e)))


def shine(facing, toward, power):
    half = toward + np.array((0, 0, 1.0))
    return np.clip(facing @ (half / np.linalg.norm(half)), 0, 1) ** power


def over(under, colour, a):
    """Lays a colour over what is there; both hold colour times cover, then cover."""
    a = np.clip(a, 0, 1)[..., None]
    return under * (1 - a) + np.concatenate([np.broadcast_to(colour, under.shape[:2] + (3,)) * a, a], 2)


def facings(height, steep):
    gy, gx = np.gradient(height)
    n = np.dstack([-gx * S * steep * 2, -gy * S * steep * 2, np.ones_like(gx)])
    return n / np.linalg.norm(n, axis=2, keepdims=True)


def even(sheet, borders):
    """1 where a piece is drawn out to size, so its grain must run evenly there."""
    left, low, right, high = borders
    out = np.zeros((sheet.high, sheet.wide))
    if left + right > 0:
        x = np.arange(sheet.wide)
        out = np.maximum(out, np.clip(1 - np.maximum(left * S - x, x - (sheet.wide - right * S)) / 16, 0, 1)[None, :])
    if low + high > 0:
        y = np.arange(sheet.high)
        out = np.maximum(out, np.clip(1 - np.maximum(high * S - y, y - (sheet.high - low * S)) / 16, 0, 1)[:, None])
    return out


def silver(sheet, borders=(0, 0, 0, 0), under=None, shadow=1.0):
    a = sheet.alpha()
    rng = np.random.default_rng(4)
    cloud = grain(sheet.high, sheet.wide, (11 * S, 11 * S), rng)
    cloud = cloud + (0.5 - cloud) * even(sheet, borders)
    n = facings(blur(a, 1.25) * (0.62 + 0.55 * cloud), 5)
    lit = rgb("#aaa7a6") * (np.clip(n @ light(240, 42), 0, 1) * 1.05 * 0.82)[..., None]
    lit = lit + rgb("#f4eee6") * (shine(n, light(238, 48), 18) * 0.75 * 0.6)[..., None]
    lit = lit + rgb("#c07a3a") * (shine(n, light(60, 22), 9) * 0.5 * 0.38)[..., None]
    out = np.zeros(a.shape + (4,))
    if under is not None:
        out = under(out)
    drop = np.roll(blur(a, 4), 3 * S, 0)
    out = over(out, np.zeros(3), drop * shadow)
    out = over(out, rgb("#060507"), np.clip(blur(a, 0.7) * 2.6, 0, 1))
    return over(out, np.clip(lit, 0, 1), a), rgb("#060507")


def gold(sheet, borders=(0, 0, 0, 0), glow=0.6):
    a = sheet.alpha()
    n = facings(blur(a, 1.1), 4)
    lit = rgb("#e0b04a") * (np.clip(n @ light(240, 48), 0, 1) * 1.15 * 0.9)[..., None]
    lit = lit + rgb("#fff0c0") * (shine(n, light(240, 50), 16) * 0.8 * 0.6)[..., None]
    out = over(np.zeros(a.shape + (4,)), rgb("#e0a030"), blur(a, 7) * glow)
    out = over(out, rgb("#1a1206"), np.clip(blur(a, 0.6) * 1.6, 0, 1) * 0.8)
    return over(out, np.clip(lit, 0, 1), a), rgb("#e0a030")


def spread(sheet):
    """Each pixel's place in units from the piece's corner."""
    y, x = np.mgrid[0:sheet.high, 0:sheet.wide]
    return (x + 0.5) / S - sheet.mx, (y + 0.5) / S - sheet.my


def ramp(t, *stops):
    """A colour, or a strength, between stops."""
    places = [s[0] for s in stops]
    values = np.array([np.atleast_1d(s[1]) for s in stops], float)
    return np.dstack([np.interp(t, places, values[:, i]) for i in range(values.shape[1])])


# ---------------------------------------------------------------- The pieces

PIECES = []


def piece(name, sheet, drawn, borders=(0, 0, 0, 0)):
    """borders: how much of each side (left, bottom, right, top), margin included, keeps its shape when drawn out."""
    colours, bare = drawn
    a = colours[..., 3:]
    clear = np.where(a > 1e-4, colours[..., :3] / np.maximum(a, 1e-4), bare)
    PIECES.append((name, np.dstack([np.clip(clear, 0, 1), np.clip(a, 0, 1)]), sheet, borders))


def four(w, h, shape, s=1.0):
    out = []
    for x, y, sx, sy in ((0, 0, s, s), (w, 0, -s, s), (0, h, s, -s), (w, h, -s, -s)):
        out += moved(shape, x, y, sx, sy)
    return out


def frames():
    # The great frame round a menu.
    m, size = 52, 292
    b = (m + 144,) * 4
    sheet = Sheet(size, size, m).cut(ring(-1.5, -1.5, size + 3, size + 3, 3)).cut(ring(8, 8, size - 16, size - 16, 1.6)).add(four(size, size, corner()))
    piece("Board", sheet, silver(sheet, b), b)

    # Thin frames: round panels, and round slots.
    for name, s, m, size, paint in (("Frame", .8, 20, 76, silver), ("SlotFrame", .5, 16, 52, silver), ("SlotGold", .62, 28, 62, gold)):
        b = (m + size / 2 - 2,) * 4
        sheet = Sheet(size, size, m).cut(ring(-1, -1, size + 2, size + 2, 2.5)).add(four(size, size, small_corner(), s))
        piece(name, sheet, paint(sheet, b), b)

    sheet = Sheet(136, 40, 10)
    sheet.add(moved(middle(), 68, 20, 1.15, 1.15))
    piece("Middle", sheet, silver(sheet))
    sheet = Sheet(24, 52, 8).add(star(12, 26, 26, 5, 12))
    piece("Spark", sheet, silver(sheet))
    sheet = Sheet(3, 24, 6, 0).add([[(0, -20), (3, -20), (3, 60), (0, 60)]])
    piece("Upright", sheet, silver(sheet, (0, 8, 0, 8)), (0, 8, 0, 8))

    for name, paint in (("", silver), ("Gold", gold)):
        sheet = Sheet(200, 4, 0, 10 if paint is silver else 18).add([[(0, 2), (200, .4), (200, 3.6)]])
        piece("Taper" + name, sheet, paint(sheet))
        sheet = Sheet(20, 16, 6 if paint is silver else 18).add(star(10, 8, 8, 3, 10))
        piece("Stud" + name, sheet, paint(sheet))

    # The tab bar, with its dark hide behind it.
    h, mx, my, inner = 62, 158, 40, 146
    w = inner * 2 + 4
    sheet = Sheet(w, h, mx, my)
    sheet.cut([[(-4, h / 2), (22, -3), (w - 22, -3), (w + 4, h / 2), (w - 22, h + 3), (22, h + 3)],
               [(0, h / 2), (24, h), (w - 24, h), (w, h / 2), (w - 24, 0), (24, 0)]])
    end = moved(tab_end(), 0, h / 2)
    sheet.add(end).add(moved(end, w, 0, -1))
    hide = Sheet(w, h, mx, my).add(lozenge(w, h, 0, 24)).alpha()
    down = np.clip(spread(sheet)[1] / h, 0, 1)
    fill = ramp(down, (0, rgb("#1c1a1d")), (0.5, rgb("#141316")), (1, rgb("#0c0b0d")))
    b = (mx + inner, 0, mx + inner, 0)
    piece("Tabs", sheet, silver(sheet, b, lambda out: over(out, fill, hide * 0.97)), b)


def bars():
    for h in (26, 20, 14):
        m, w = round(h * .8 + 12), h * 4
        b = (m + h * 1.6, 0, m + h * 1.6, 0)
        sheet = Sheet(w, h, m, round(h * .3 + 10))
        sheet.cut(lozenge(w, h, 2.5) + lozenge(w, h, 0)).add(star(-4, h / 2, h * .75, 3, h * .8)).add(star(w + 4, h / 2, h * .75, 3, h * .8))
        back = Sheet(w, h, sheet.mx, sheet.my).add(lozenge(w, h)).alpha()
        piece(f"Bar{h}", sheet, silver(sheet, b), b)
        plain = np.zeros(back.shape + (4,))
        piece(f"BarBack{h}", sheet, (over(plain, rgb("#0c0b0d"), back * 0.86), rgb("#0c0b0d")), b)
        # White, to be tinted: lit along the top, falling off below.
        sheet = Sheet(w, h, 0).add(lozenge(w, h))
        down = spread(sheet)[1] / h
        tone = np.where(down * h < 2, 1.0, np.interp(down, (0, .6, 1), (.92, .66, .62)))
        piece(f"BarFill{h}", sheet, (over(np.zeros(tone.shape + (4,)), np.repeat(tone[..., None], 3, 2), sheet.alpha()), np.full(3, .7)), (h * 1.6, 0, h * 1.6, 0))


def slots():
    # An empty slot: a dark hollow with a thin rim.
    size, b = 64, 24
    sheet = Sheet(size, size, 0)
    x, y = spread(sheet)
    near = np.minimum(np.minimum(x, size - x), np.minimum(y, size - y))
    tone = ramp(np.clip(near / b, 0, 1), (0, rgb("#0d0c0e")), (.35, rgb("#171518")), (1, rgb("#232024")))
    tone[near < 1.5] = rgb("#4b4744")
    tone[(near >= 1.5) & (near < 2.5)] = rgb("#0a090b")
    piece("Slot", sheet, (np.dstack([tone, np.ones(x.shape)]), rgb("#4b4744")), (b,) * 4)

    # What lies behind an item in its rarity's colour: strongest at the top left. White, to be tinted.
    # The game blends in linear light, where a faint colour shows far more than on a page: the power brings it back.
    way = np.clip((x * np.sin(np.radians(20)) + y * np.cos(np.radians(20))) / (size * 1.28), 0, 1)
    strong = np.interp(way, (0, .55, 1), (.62, .26, .1)) ** 2.2
    piece("Wash", sheet, (over(np.zeros(x.shape + (4,)), np.ones(3), strong), np.ones(3)))

    small = Sheet(16, 16, 0)
    sx, sy = spread(small)
    rim = np.minimum(np.minimum(sx, 16 - sx), np.minimum(sy, 16 - sy))
    piece("Edge", small, (over(np.zeros(sx.shape + (4,)), np.ones(3), (rim < 1.5) * 1.0), np.ones(3)), (6,) * 4)

    pip = Sheet(10, 10, 3).add([[(5, 0), (10, 5), (5, 10), (0, 5)]])
    dark = Sheet(10, 10, 3).add([[(5, -2), (12, 5), (5, 12), (-2, 5)]]).alpha()
    piece("Pip", pip, (over(over(np.zeros(dark.shape + (4,)), np.zeros(3), dark * .8), np.ones(3), pip.alpha()), np.zeros(3)))


def small_things():
    # A button's face, and a key's cap.
    for name, w, h, m, top, low, rim, foot in (("Button", 48, 48, 0, "#2f2b2f", "#161518", "#5a5450", 0), ("Key", 28, 26, 2, "#3f3a3d", "#211f22", "#7d7772", 2)):
        sheet = Sheet(w, h, m)
        x, y = spread(sheet)
        inside = (x >= 0) & (x <= w) & (y >= 0) & (y <= h)
        near = np.minimum(np.minimum(x, w - x), np.minimum(y, h - y))
        tone = ramp(np.clip(y / h, 0, 1), (0, rgb(top)), (1, rgb(low)))
        tone[near < 1] = rgb(rim)
        out = np.zeros(x.shape + (4,))
        if foot:
            out = over(out, rgb("#0b0a0c"), ((x >= 0) & (x <= w) & (y >= foot) & (y <= h + foot)) * 1.0)
        piece(name, sheet, (over(out, tone, inside * 1.0), rgb("#0b0a0c")), (m + 8,) * 4)

    # Soft lights and shadows, white to be tinted.
    sheet = Sheet(64, 64, 0)
    x, y = spread(sheet)
    far = np.hypot(x - 32, y - 32) / 32
    fade = np.clip(1 - far, 0, 1)
    piece("Glow", sheet, (over(np.zeros(x.shape + (4,)), np.ones(3), fade * fade * (3 - 2 * fade)), np.ones(3)))
    sheet = Sheet(96, 8, 0)
    x = spread(sheet)[0] / 96
    piece("Shade", sheet, (over(np.zeros(x.shape + (4,)), np.ones(3), np.interp(x, (0, .55, 1), (1, .82, 0))), np.ones(3)))
    sheet = Sheet(6, 6, 4)
    x, y = spread(sheet)
    far = np.hypot(x - 3, y - 3)
    piece("Dot", sheet, (over(over(np.zeros(x.shape + (4,)), np.zeros(3), np.clip((6 - far) / 4, 0, 1) * .7), np.ones(3), np.clip((3 - far) * S + .5, 0, 1)), np.zeros(3)))

    for name, line in SIGNS.items():
        shape = moved(path(line), 0, 0, 1.25, 1.25)
        for kind, paint in (("", silver), ("Gold", gold)):
            if kind and name not in ("Helm", "Bag", "Scroll", "Map", "Cog", "Tick"):
                continue
            sheet = Sheet(30, 30, 6 if not kind else 14).cut(shape)
            piece(name + kind, sheet, paint(sheet))


# ---------------------------------------------------------------- Saving

def save(name, picture):
    data = np.clip(np.round(picture * 255), 0, 255).astype(np.uint8)
    high, wide = data.shape[:2]
    lines = np.concatenate([np.zeros((high, 1), np.uint8), data.reshape(high, -1)], 1).tobytes()

    def part(kind, body):
        return struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body))

    with open(os.path.join(OUT, name), "wb") as file:
        file.write(b"\x89PNG\r\n\x1a\n" + part(b"IHDR", struct.pack(">IIBBBBB", wide, high, 8, 6, 0, 0, 0)) + part(b"IDAT", zlib.compress(lines, 9)) + part(b"IEND", b""))
    print(f"UI {name}: {wide} x {high}")


def pack():
    order = sorted(PIECES, key=lambda p: -p[1].shape[0])
    x = y = GAP
    row, places = 0, []
    for name, picture, sheet, borders in order:
        high, wide = picture.shape[:2]
        if x + wide + GAP > WIDE:
            x, y, row = GAP, y + row + GAP, 0
        places.append((name, picture, sheet, borders, x, y))
        x += wide + GAP
        row = max(row, high)
    tall = 256
    while tall < y + row + GAP:
        tall *= 2
    whole = np.zeros((tall, WIDE, 4))
    table = ["name x y wide high marginX marginY left bottom right top"]
    for name, picture, sheet, borders, x, y in places:
        high, wide = picture.shape[:2]
        # Its edge pixels carry on into the gap, so nothing else shows when it is drawn small.
        around = np.pad(picture, ((GAP // 2,) * 2, (GAP // 2,) * 2, (0, 0)), "edge")
        whole[y - GAP // 2:y + high + GAP // 2, x - GAP // 2:x + wide + GAP // 2] = around
        # Unity measures from the bottom.
        table.append(" ".join(str(v) for v in (name, x, tall - y - high, wide, high, sheet.mx, sheet.my, *(f"{v * S:g}" for v in borders))))
    save("Frames.png", whole)
    with open(os.path.join(OUT, "Pieces.txt"), "w", newline="\n") as file:
        file.write("\n".join(table) + "\n")
    print(f"UI pieces: {len(PIECES)}, down to {y + row} of {tall}")


def hide():
    """The dark hide behind a menu: near black, a little lighter above the middle, with a worn, cloudy grain."""
    wide, high = 1024, 512
    rng = np.random.default_rng(11)
    y, x = np.mgrid[0:high, 0:wide]
    x, y = x / wide, y / high
    tone = ramp(y, (0, rgb("#131214")), (1, rgb("#0c0b0d")))
    far = np.clip(1 - np.hypot((x - .5) / .75, (y - .35) / .85), 0, 1)[..., None]
    tone = tone + (rgb("#2c282a") - tone) * far * .55
    cloud = grain(high, wide, (120, 70), rng, 5)
    marks = np.clip(grain(high, wide, (26, 40), rng, 4) - .52, 0, 1) * 4
    tone = tone * (0.72 + 0.56 * cloud[..., None]) * (1 + 0.16 * marks[..., None])
    save("Board.png", np.dstack([np.clip(tone, 0, 1), np.full((high, wide), .975)]))


def lettering(words, size, wider):
    """Words in the game's title letters, as outlines in units, the first letter's foot at (0, 0). Only inside Blender."""
    import bpy

    font = bpy.data.fonts.load(os.path.join(OUT, "..", "Fonts", "Cinzel.ttf"), check_existing=True)
    text = bpy.data.curves.new("Title", "FONT")
    text.body, text.font, text.size = words, font, 1.0
    text.space_character = wider
    text.fill_mode, text.resolution_u = "NONE", 16
    thing = bpy.data.objects.new("Title", text)
    bpy.context.scene.collection.objects.link(thing)
    mesh = thing.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    beside = {}
    for edge in mesh.edges:
        a, b = edge.vertices
        beside.setdefault(a, []).append(b)
        beside.setdefault(b, []).append(a)
    outlines, seen = [], set()
    for start in beside:
        if start in seen:
            continue
        line, at = [], start
        while at is not None:
            seen.add(at)
            line.append((mesh.vertices[at].co.x, -mesh.vertices[at].co.y))
            at = next((n for n in beside[at] if n not in seen), None)
        outlines.append(line)
    # Letters stand about 0.7 of their size high, whatever the font calls its size: measured, not guessed.
    tall = -min(y for line in outlines for _, y in line)
    scale = size / tall
    return [[(x * scale, y * scale) for x, y in line] for line in outlines]


def engrave(sheet, outlines, bolder):
    """Letters whose strokes may lie over one another: everything that turns one way is filled, and then the rest cut out.
    bolder: how far, in units, every edge is moved out to the side; a quarter of it up and down, so that thin ends stay sharp."""
    def turn(line):
        return sum(ax * by - bx * ay for (ax, ay), (bx, by) in zip(line, line[1:] + line[:1]))

    way = turn(max(outlines, key=lambda line: abs(turn(line))))
    sheet.add([line for line in outlines if turn(line) * way > 0])
    for line in outlines:
        if turn(line) * way < 0:
            (x0, y0, x1, y1), inside = sheet._fill([line])
            sheet.cover[y0:y1, x0:x1] &= ~inside
    thin, reach = sheet.cover, bolder * S * FINE
    for way in np.linspace(0, 2 * np.pi, 32, endpoint=False):
        sheet.cover = sheet.cover | np.roll(thin, (round(np.sin(way) * reach * 0.25), round(np.cos(way) * reach)), (0, 1))
    return sheet


def title():
    """The game's name for the main menu, cut from the same worn silver as the frames (0.19.8)."""
    high = 92.0
    name = lettering("DEEPFALL", high, 1.16)
    small = lettering("PROJECT", 19.0, 1.75)
    left, right = min(x for line in name for x, _ in line), max(x for line in name for x, _ in line)
    small = [[(x + 2, y + 19) for x, y in line] for line in small]
    name = [[(x - left, y + 56 + high) for x, y in line] for line in name]
    sheet = Sheet(round(right - left), 152, 40, 30)
    engrave(sheet, name, 2.0)
    colours, bare = silver(sheet)
    word = Sheet(round(right - left), 152, 40, 30)
    engrave(word, small, 0.3)
    colours = over(colours, rgb("#c9bfb2"), word.alpha())
    a = colours[..., 3:]
    clear = np.where(a > 1e-4, colours[..., :3] / np.maximum(a, 1e-4), bare)
    save("Title.png", np.dstack([np.clip(clear, 0, 1), np.clip(a, 0, 1)]))


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    if "title" in sys.argv:
        title()
        sys.exit()
    frames()
    bars()
    slots()
    small_things()
    pack()
    hide()
