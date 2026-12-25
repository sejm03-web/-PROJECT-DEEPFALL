# The cutlass: "Bare blade", approved by the owner on 25 December 2026. Run by sounds.py, after sounds_combat.py.
# Almost only real steel and real cuts: no thumps, no air made from noise, no voices. The twang is the ring of one real
# sword, struck 43 times by Vehicle and left to sound; every blow, block and draw carries it, so the cutlass has one voice.
# The other weapons are to follow this lead.
WHIP = 'weapwhip_whip whoosh_cs_usc'
LASHES = [1.50, 3.20, 5.40, 7.57, 9.73, 11.71]
CLASH = 'sword-knife-clash-%02d'
RINGS, KNOCKS = [17, 9, 6, 4, 11], [5, 7, 10, 4, 9]         # the ones that sing longest, and the short ones
STEEL_AIR = ['sword.10', 'sword.8', 'sword.5', 'sword.7', 'sword.2']
CUTS = ['apple-cut-01', 'apple-cut-03', 'apple-cut-02']
FLESH = ['thwack-02', 'thwack-05', 'thwack-06', 'thwack-07']


def crest(d, when, w=441):
    """Moved so that its loudest moment comes at this time."""
    e = np.convolve(d ** 2, np.ones(w) / w, 'same')
    k = int(np.argmax(e)) - int(when * R)
    if k <= 0:
        return np.concatenate([np.zeros(-k), d])
    d = d[k:].copy()
    d[:200] *= np.linspace(0, 1, min(200, len(d)))
    return d


def early(d, peak, rise=0.05):
    """Its rush comes as the blade passes, which is about a tenth of a second into the strike."""
    d = crest(d, peak)
    n = int(rise * R)
    d[:n] *= np.linspace(0, 1, n) ** 1.5
    return d


def swell(d, *points):
    """Its loudness drawn as (time, level) points."""
    return d * np.interp(np.arange(len(d)) / R, [p[0] for p in points], [p[1] for p in points])


def lash(i, peak, seconds, by=1.0, low=180, high=5000):
    """Air cut by a real whip, slowed to a blade's pace."""
    d = load(WHIP)[int(LASHES[i % 6] * R):][:int(0.62 * R)]
    return cut(crest(band(deeper(d, by), low, high), peak), seconds, fade=seconds * 0.45)


def ring_of(n, seconds, by=1.0, skip=0.008, low=900, high=9000):
    """What is left in the blade once it has struck: the ring without the knock."""
    d = load(CLASH % n)
    e, w = envelope(d, 110)
    k = int(np.argmax(e)) * w + int(skip * R)
    d = band(deeper(d[k:k + int((seconds * by + 0.05) * R)], by), low, high)[:int(seconds * R)]
    t = np.arange(len(d)) / R
    return d * np.minimum(1, t / 0.004) * np.cos(np.linspace(0, np.pi / 2, len(d))) ** 1.2


def twang(n, seconds, by=1.0, wide=0.007):
    """The same ring against itself, a hair out of tune, so it wavers as a sprung blade does."""
    a, b = ring_of(n, seconds, by), ring_of(n, seconds, by * (1 + wide))
    m = min(len(a), len(b))
    return a[:m] + 0.8 * b[:m]


def sing(n, seconds, by, rise, fall):
    """A ring that comes up with the swing and goes with it."""
    return swell(twang(n, seconds, by), (0, 0), (rise, 1), (fall, 0.6), (seconds - 0.01, 0))


def struck(n, seconds, by=1.0, low=300, high=11000):
    """The whole clash, knock and all."""
    return band(deeper(cut(onset(load(CLASH % n), 0.2), seconds * by), by), low, high)


def creak(n, seconds, by=1.0, high=4200):
    return piece(f'quiver-leather-squeeze-{n:02d}', seconds, by, low=140, high=high)


def along_wood(n, seconds, by, low, high, start):
    """Steel drawn along wood, as in a scabbard."""
    return band(deeper(cut(load(f'sword-table-leg-scrape-{n:02d}'), seconds * by, start, 0.05), by), low, high)


A = lambda i: RINGS[i % 5]
K = lambda i: KNOCKS[i % 5]
varied = lambda i, n, step: 1 + step * ((i // n) % 3)       # a second time round the recordings, a little deeper

# ---- drawn and put away. The blade leaves the scabbard 0.17 seconds after the sound begins.
save('CutlassDraw', [mix((swell(along_wood((2, 3, 4)[i], 0.22, 1.05, 500, 9000, (0.06, 0.12, 0.09)[i]), (0, 0.2), (0.13, 1), (0.22, 0.4)), -21, 0.05),
                         (early(piece('knife-unsheathe-0' + '243'[i], 0.26, 1.15, 400), 0.17, 0.02), -21, 0), (sing(A(i), 0.5, 1.15, 0.03, 0.2), -25, 0.18)) for i in range(3)], -20)
save('CutlassPutAway', [mix((piece('knife-sheathe-0' + '513'[i], 0.24, 1.15, 300, 9000), -21, 0), (piece('seax-sheathe-02', 0.12, 1.0 + 0.05 * i, 120, 6000, start=0.155), -23, 0.15)) for i in range(3)], -25)

# ---- in the air
save('CutlassSwing', [mix((early(piece(STEEL_AIR[i % 5], 0.42, 1.35 * varied(i, 5, 0.07), 400, 9500), 0.10, 0.03), -19, 0), (lash(i, 0.09, 0.3, 1.0, 400), -25, 0),
                          (sing(A(i), 0.34, 1.15, 0.05, 0.15), -30, 0.05)) for i in range(7)], -20)
save('CutlassSwingHeavy', [mix((early(piece(STEEL_AIR[(i + 1) % 5], 0.55, 1.6, 300, 8500), 0.13, 0.05), -18, 0), (lash(i + 2, 0.11, 0.4, 1.15, 250, 4500), -21, 0),
                               (sing(A(i + 1), 0.5, 1.28, 0.06, 0.2), -27, 0.05)) for i in range(5)], -17.5)
save('CutlassCounter', [mix((early(piece(STEEL_AIR[(i + 2) % 5], 0.45, 1.45, 350, 9000), 0.10, 0.03), -18, 0), (lash(i, 0.085, 0.34, 1.05, 300), -22, 0),
                            (sing(A(i + 2), 0.42, 1.2, 0.05, 0.18), -26, 0.04)) for i in range(4)], -17.5)

# ---- landing: the longer it rings, the more it did
save('CutlassHit', [mix((piece(CUTS[i % 3], 0.16, varied(i, 3, 0.08), 120), -17, 0), (piece(FLESH[i % 4], 0.14, 1.05, 180, 6000), -19, 0), (twang(K(i), 0.32, 1.2), -21, 0.003)) for i in range(7)], -15)


def deep_cut(i):
    return mix((piece(CUTS[(i + 1) % 3], 0.2, 1.15 * varied(i, 3, 0.06), 100), -15, 0), (piece(FLESH[(i + 1) % 4], 0.2, 1.25, 130, 5500), -15, 0), (twang(A(i), 0.5, 1.3), -19, 0.003))


save('CutlassHitHard', [deep_cut(i) for i in range(5)], -13)
save('CutlassKill', [mix((piece(CUTS[i % 3], 0.24, 1.25, 90), -15, 0), (piece(FLESH[(i + 2) % 4], 0.24, 1.35, 100, 5000), -14, 0), (piece('mud_18', 0.24, 1.2 + 0.06 * i, high=4000), -23, 0.1),
                         (twang((17, 9, 6, 11)[i], 0.95, 1.4), -18, 0.003)) for i in range(4)], -13.5)
save('CutlassHitArmour', [mix((struck(A(i + 2), 0.4, 1.35, 250, 9000), -15, 0), (blow(MS, i, 0.25, 1.15, 250, 7000), -17, 0), (twang(A(i + 2), 0.5, 1.35), -21, 0.01)) for i in range(5)], -15)
save('CutlassHitArmourHard', [mix((struck(A(i + 1), 0.5, 1.55, 200, 8500), -15, 0), (blow(MN, i, 0.4, 1.3, 180, 6500), -16, 0), (twang(A(i + 1), 0.65, 1.5), -20, 0.01)) for i in range(4)], -13)
save('CutlassHitBone', [mix((piece(crack[i % 5], 0.18, 1.05, 300, 8000), -17, 0), (piece(bones[i], 0.1, 1.2), -20, 0.01), (twang(K(i), 0.3, 1.2), -21, 0.003)) for i in range(5)], -15)
save('CutlassHitBoneHard', [mix((piece(crack[i % 5], 0.3, 1.25, 180, 7000), -15, 0), (piece(bones[i + 3], 0.12, 1.05), -20, 0.05), (twang(A(i), 0.5, 1.3), -19, 0.003)) for i in range(4)], -13)
save('CutlassHitWood', [mix((piece('bfh1_wood_hit_0' + str(i % 3 + 1), 0.22, 1.05, 150, 6500), -16, 0), (piece('wood-bowl-spoon-0' + str(i + 1), 0.12, 1.5, 250, 5000), -23, 0), (twang(K(i), 0.34, 1.35), -20, 0.003)) for i in range(4)], -15)
save('CutlassHitWall', [mix((struck(A(i), 0.45, 1.25, 300, 9500), -15, 0), (piece('item_stone_0' + str(i + 1), 0.16, 1.0, 300, 8000), -19, 0), (piece('sword-thermos-scrape-0' + str(i + 1), 0.18, 1.2, 600, 8000), -23, 0.03),
                            (twang(A(i), 0.55, 1.25), -21, 0.01)) for i in range(4)], -16)

save('CutlassKillBone', [mix((piece(crack[(i + 2) % 5], 0.36, 1.35, 150, 6500), -14, 0), (piece(bones[i + 1], 0.12, 1.1), -19, 0.04), (piece(bones[i + 5], 0.12, 1.2), -22, 0.13),
                             (twang((17, 9, 6)[i], 0.95, 1.4), -18, 0.003)) for i in range(3)], -13.5)
save('CutlassKillArmour', [mix((struck((9, 17, 11)[i], 0.6, 1.6, 200, 8000), -15, 0), (blow(MN, i + 2, 0.45, 1.35, 160, 6000), -15, 0), (piece('chainmail2', 0.3, 1.1 + 0.08 * i, 200, 6000), -24, 0.1),
                               (twang((9, 17, 11)[i], 0.95, 1.5), -18, 0.005)) for i in range(3)], -13.5)

# ---- on guard: a strong guard rings clear; a tired one rattles, and the hand creaks
save('CutlassGuardUp', [mix((creak((8, 5, 11)[i], 0.14), -29, 0), (twang(K(i), 0.18, 1.18), -30, 0.08)) for i in range(3)], -31)
save('CutlassGuardFails', [mix((creak((12, 13, 9)[i], 0.2), -27, 0), (piece('sword-thermos-scrape-04', 0.22, 1.2 + 0.08 * i, 500, 7000), -28, 0.04)) for i in range(3)], -28)
save('CutlassBlock', [mix((struck(A(i), 0.6, 1.2 * varied(i, 5, 0.05), 250), -15, 0), (blow((SN, SK, NK)[i % 3], i, 0.35, 1.05, 200, 10000), -16, 0), (twang(A(i), 0.7, 1.2 * varied(i, 5, 0.05)), -20, 0.01)) for i in range(7)], -16)
save('CutlassBlockTired', [mix((struck(K(i), 0.16, 1.4, 250, 6500), -15, 0), (struck((14, 15, 29, 20)[i], 0.12, 1.4, high=6000), -19, 0.055), (struck((23, 25, 28, 24)[i], 0.12, 1.45, high=6000), -21, 0.115),
                               (creak((11, 14, 9, 13)[i], 0.2), -27, 0.03)) for i in range(4)], -16)
save('CutlassGuardBreak', [mix((struck((35, 36, 18)[i], 0.6, 1.4, 200), -13, 0), (blow(MN, i, 0.5, 1.1, 150, 8000), -14, 0.006), (piece('sword-thermos-scrape-04', 0.3, 1.3, 400, 7000), -22, 0.06)) for i in range(3)], -13)
# The ring of a perfect block hangs for as long as the counter can be made (CounterRules.Window, 0.8 seconds), then is gone.
save('CutlassPerfectBlock', [mix((struck((17, 9, 11)[i], 0.6, 1.08, 250), -14, 0), (blow(NK, i, 0.4, 0.98, 300), -15, 0),
                                 (swell(twang((17, 9, 11)[i], 0.95, 1.08), (0, 1), (0.6, 0.8), (0.8, 0), (0.95, 0)), -18, 0.01)) for i in range(3)], -14)
