"""Draws the wounds and blood marks (0.17.3): a sheet of 4 by 4 pictures for each kind: fresh blood, long dry, and bone dust.

Row 0 and 1: cut, puncture, bruise, soaked cloth. Row 2: splashes on a floor. Row 3: two runs down a wall, two spatters.
Run: Blender's python blood.py <folder to write to>
"""
import sys, zlib, struct
import numpy as np

CELL = 256
rng = np.random.default_rng(1703)
yy, xx = np.mgrid[0:CELL, 0:CELL]
X = (xx + 0.5) / CELL * 2 - 1
Y = 1 - (yy + 0.5) / CELL * 2          # up is +1


def noise(cells, seed):
    r = np.random.default_rng(seed)
    g = r.random((cells + 1, cells + 1))
    u = (xx + 0.5) / CELL * cells
    v = (yy + 0.5) / CELL * cells
    i, j = u.astype(int), v.astype(int)
    fu, fv = u - i, v - j
    fu, fv = fu * fu * (3 - 2 * fu), fv * fv * (3 - 2 * fv)
    return (g[j, i] * (1 - fu) + g[j, i + 1] * fu) * (1 - fv) + (g[j + 1, i] * (1 - fu) + g[j + 1, i + 1] * fu) * fv


def rough(seed, first=4):
    return (noise(first, seed) + noise(first * 2, seed + 1) * .5 + noise(first * 4, seed + 2) * .25 + noise(first * 8, seed + 3) * .125) / 1.875


def step(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def border(a):
    edge = np.maximum(abs(X), abs(Y))
    return a * (1 - step(.86, .97, edge))


def runs(start, count, seed, longest):
    """Thin runs downwards from the lower side of a wound."""
    r = np.random.default_rng(seed)
    a = np.zeros_like(X)
    for _ in range(count):
        x = r.uniform(-start, start)
        length = r.uniform(.35, 1) * longest
        wide = r.uniform(.018, .045)
        wander = x + (noise(5, int(r.integers(1e6))) - .5) * .12
        down = np.clip(-Y / length, 0, 1)
        w = wide * (1 - down * .45) + (abs(down - 1) < .06) * wide * .5
        w = w * np.sqrt(np.clip((length + Y) / .05, 0, 1))
        a = np.maximum(a, step(w + 1e-4, w * .45, abs(X - wander)) * (Y < .05))
    return a


def cut(seed):
    n = rough(seed)
    line = Y - .07 * np.sin(X * 1.7 + seed) - (n - .5) * .20
    half = .040 * np.sqrt(np.clip(1 - (X / .8) ** 2, 0, 1)) * (.3 + n * 1.4)
    d = abs(line) / np.maximum(half, 1e-3)
    gash = step(1.2, .7, d) * (abs(X) < .8)
    lip = step(2.6, 1.0, d) * (abs(X) < .84)
    smear = step(.42, .02, abs(line + .10) - (n - .45) * .55) * step(.95, .5, abs(X)) * .75
    a = np.maximum.reduce([gash, lip * .95, smear, runs(.6, 5, seed, .8) * .9])
    return border(a), .8 + (n - .5) * .5, lip * (.65 + n * .6), gash


def puncture(seed):
    n = rough(seed, 5)
    r = np.hypot(X, Y - .15) + (n - .5) * .16
    hole = step(.17, .11, r)
    lip = step(.30, .19, r)
    smear = step(.62, .2, r + (n - .5) * .5) * .8
    a = np.maximum.reduce([hole, lip, smear, runs(.16, 4, seed, .95) * .95])
    return border(a), .78 + (n - .5) * .5, lip * (.55 + n * .6), hole


def bruise(seed):
    n = rough(seed, 3)
    r = np.hypot(X, Y) + (n - .5) * .9
    blotch = step(.75, .1, r) * .55
    split = step(.05, .015, abs(Y - np.sin(X * 4 + seed) * .09 - (n - .5) * .3)) * step(.42, .25, abs(X))
    fleck = (rough(seed + 40, 12) > .66) * step(.95, .3, np.hypot(X, Y))
    a = np.maximum.reduce([blotch, split, fleck * .8])
    lip = step(.13, .04, abs(Y - np.sin(X * 4 + seed) * .09 - (n - .5) * .3)) * step(.46, .28, abs(X))
    a = np.maximum(a, lip * .9)
    return border(a), .6 + n * .5, lip * .8, split


def soak(seed):
    n = rough(seed, 3)
    r = np.hypot(X * 1.05, (Y - .15) * .85) + (n - .5) * .75
    body = step(.78, .55, r)
    rim = body * step(.45, .62, r)
    a = np.maximum(body * .88, runs(.45, 8, seed, .95) * .85)
    return border(a), .75 + (n - .5) * .4 - rim * .2, 0 * X, 0 * X


def splash(seed):
    r0 = np.random.default_rng(seed)
    angle = np.arctan2(Y, X)
    n = rough(seed, 4)
    wave = sum(np.sin(angle * k + r0.uniform(0, 6.3)) * r0.uniform(.02, .07) * 2.2 / k for k in (1, 2, 3, 5, 9))
    a = step(.03, -.03, np.hypot(X, Y) - .38 - wave - (n - .5) * .42)
    for _ in range(26):
        t = r0.uniform(0, 6.283)
        far = r0.uniform(.5, .88)
        size = r0.uniform(.012, .055) * (1.2 - far)*1.7
        cx, cy = np.cos(t) * far, np.sin(t) * far
        along = (X - cx) * np.cos(t) + (Y - cy) * np.sin(t)
        across = -(X - cx) * np.sin(t) + (Y - cy) * np.cos(t)
        a = np.maximum(a, step(1.15, .8, np.hypot(along / (size * 2.2), across / size)))
    rim = step(.10, 0, abs(np.hypot(X, Y) - .36 - wave - (n - .5) * .42))
    return border(a * .94), .85 + (n - .5) * .5 - rim * .2, 0 * X, 0 * X


def wall(seed):
    n = rough(seed, 4)
    r = np.hypot(X, (Y - .45) * 1.1) + (n - .5) * .5
    top = step(.42, .28, r)
    spray = spatter(seed + 9, .45)[0]
    a = np.maximum.reduce([top, spray, shifted(runs(.32, 8, seed, 1.0), .35)])
    return border(a * .92), .8 + (n - .5) * .5, 0 * X, 0 * X


def shifted(a, up):
    return np.roll(a, -int(up * CELL / 2), axis=0) * (Y > -.93)


def spatter(seed, up=0.0):
    r0 = np.random.default_rng(seed)
    a = np.zeros_like(X)
    for _ in range(60):
        t, far = r0.uniform(0, 6.283), abs(r0.normal(0, .42))
        size = r0.uniform(.012, .06) * max(.3, 1.1 - far)
        cx, cy = np.cos(t) * far, np.sin(t) * far + up
        if max(abs(cx), abs(cy)) < .85:
            a = np.maximum(a, step(1.15, .8, np.hypot(X - cx, (Y - cy) * r0.uniform(.6, 1)) / size))
    return border(a), np.full_like(X, .9), 0 * X, 0 * X


cells = [[cut(11), puncture(21), bruise(31), soak(41)], [cut(57), puncture(62), bruise(73), soak(84)],
         [splash(5), splash(16), splash(27), splash(38)], [wall(7), wall(18), spatter(3), spatter(4)]]
def sheet(layer):
    return np.vstack([np.hstack([np.broadcast_to(c[layer], X.shape) for c in row]) for row in cells])


alpha, shade, flesh, hole = (np.clip(sheet(k), 0, 1.3) for k in range(4))
flesh = np.clip(flesh, 0, 1)

# What is spilt, the torn edge, and how it all looks: the undead's edges are pale and bloodless.
KINDS = {'Wet': ((.30, .014, .013), (.52, .13, .10)), 'Dry': ((.135, .052, .034), (.46, .42, .33)), 'Dust': ((.52, .48, .40), (.52, .48, .40))}


def picture(kind):
    spilt, torn = (np.array(c) for c in KINDS[kind])
    rgb = spilt * shade[..., None]
    rgb = rgb * (1 - flesh[..., None]) + torn * flesh[..., None]
    rgb = rgb * (1 - np.clip(hole, 0, 1)[..., None] * .92)
    return np.dstack([rgb, alpha])


def png(path, data):
    data = (np.clip(data, 0, 1) * 255 + .5).astype(np.uint8)
    h, w, n = data.shape
    raw = b''.join(b'\0' + data[y].tobytes() for y in range(h))
    chunk = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d))
    with open(path, 'wb') as f:
        f.write(b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', w, h, 8, 6 if n == 4 else 2, 0, 0, 0)) + chunk(b'IDAT', zlib.compress(raw, 9)) + chunk(b'IEND', b''))


out = sys.argv[1]
for kind in KINDS:
    png(f'{out}/Blood{kind}.png', picture(kind))
if len(sys.argv) > 2:
    # To look at: fresh on skin, and dry on dark cloth.
    both = [np.array(under) * (1 - alpha[..., None]) + picture(k)[..., :3] * alpha[..., None] for k, under in (('Wet', (.45, .38, .3)), ('Dry', (.1, .1, .1)))]
    png(sys.argv[2], np.hstack(both)[::2, ::2])
