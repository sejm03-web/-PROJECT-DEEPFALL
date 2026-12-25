# Drinking a potion, tying a bandage, pressing on a cloth patch, and lighting and throwing a bomb. Approved by the owner on 25 December 2026,
# with the potion's three swallows given their full length. Run last by sounds.py, with sounds_melee.py's tools. Only real recordings.
# Each touch is a sound of its own, played as the hand makes it, so that one cut short falls silent with it.
GULPS = ['swallow-01', 'swallow-04', 'drink_03', 'swallow-03', 'drink_02']
SLOSH = ['bottle-shake-06', 'bottle-shake-09', 'bottle-shake-04', 'bottle-shake-07']
WRAPS = ['cloth_05', 'cloth3', 'cloth_03', 'cloth_06', 'cloth_02']
OUT = ['cloth1', 'cloth2', 'cloth_01']
POPS = ['vial-glass-uncork-01', 'bottle-open-02', 'vial-glass-uncork-01', 'bottle-open-04']
FUSE = 'firesizz-fuse_fuse burning_cs_usc'
two, three, four, each = (lambda i: varied(i, 2, 0.05)), (lambda i: varied(i, 3, 0.06)), (lambda i: varied(i, 4, 0.05)), (lambda i: varied(i, 1, 0.05))
slosh = lambda i, s, low=250, high=6000: piece(of(SLOSH, i), s, 1.05 * four(i), low, high)


def gulp(i):
    """One swallow. Where the loudest of it comes late, it begins nearer to that."""
    by = 1.04 * varied(i, 5, 0.05)
    d = piece(of(GULPS, i), 0.26, by, 110, 4200)
    e, w = envelope(d, 110)
    return cut(early(piece(of(GULPS, i), 0.4, by, 110, 4200), 0.09, 0.03), 0.26 * by) if int(np.argmax(e)) * w > 0.13 * R else d


def fuse(i, seconds):
    """A real fuse, taking hold and then burning steadily."""
    return swell(cut(band(load(FUSE), 500, 9000), seconds, 3.15 + 0.31 * (i % 4), 0.05), (0, 0.25), (0.06, 1), (0.22, 0.7), (seconds, 0.6))


def flame(i, seconds):
    """A real rag of flame taking hold."""
    d = band(load('flame_0'), 90, 5000)
    return swell(cut(d, seconds, max(0.0, len(d) / R - seconds - 0.05) * (0.1, 0.45, 0.8, 0.27)[i % 4], 0.06), (0, 0.2), (0.08, 1), (seconds, 0.7))


using = lambda name, n, level, make: save(name, [lambda i=i: begun(make(i)) for i in range(n)], level)

using('PotionOut', 4, -27, lambda i: mix((piece(of(OUT, i), 0.2, 1.1 * three(i), 150, 4000), -24, 0), (piece('bottle', 0.2, 1.0 * four(i), 200, 6000), -25, 0.08)))
using('PotionCork', 4, -21, lambda i: mix((snap(of(POPS, i), 0.14, 1.08 * two(i), 140, 7000), -17, 0), (piece('bottle-clay-uncork-01', 0.2, each(i), 110, 5000), -20, 0), (slosh(i, 0.18), -28, 0.09)))
using('PotionLift', 4, -28, lambda i: slosh(i + 1, 0.3))
using('PotionSwallow', 6, -22, lambda i: mix((gulp(i), -17, 0), (slosh(i + 2, 0.16, 300, 4500), -28, 0.02)))
# let go: the last of it moves in the glass; then the empty bottle knocks on the floor
using('PotionDropped', 4, -26, lambda i: mix((slosh(i, 0.2), -26, 0), (piece(of(OUT, i + 1), 0.16, 1.1 * three(i), 150, 3500), -28, 0.02)))
using('PotionLands', 4, -29, lambda i: mix((piece(('bfh1_glass_hit_01', 'bfh1_glass_hit_02')[i % 2], 0.16, 1.12 * two(i), 180, 5000), -22, 0), (piece('bottle', 0.16, 1.2 * four(i), 150, 4000), -26, 0)))
using('BandageOut', 4, -25, lambda i: mix((piece(of(OUT, i), 0.26, 1.05 * three(i), 180, 7000), -19, 0), (piece('cloth', 0.24, 1.1, 200, 4000), -23, 0.05)))
using('BandageLaid', 4, -27, lambda i: piece('cloth-heavy', 0.14, 0.95 + 0.04 * i, 130, 3000))
using('BandageWrap', 5, -23, lambda i: swell(mix((piece(of(WRAPS, i), 0.32, 1.05 * four(i), 180, 8000), -18, 0), (piece('cloth', 0.26, 1.0, 250, 4000), -25, 0.04)), (0, 0.5), (0.1, 1), (0.33, 0)))
# drawn tight: the weave creaks, and stops dead
using('BandageTight', 4, -23, lambda i: mix((piece(('clothbelt', 'clothbelt2')[i % 2], 0.24, 1.1 * two(i), 150, 4500), -18, 0), (piece('quiver-leather-squeeze-01', 0.18, 1.1 * four(i), 250, 4500), -24, 0.02), (piece('cloth-heavy', 0.14, 1.0, 130, 2500), -20, 0.12)))
using('BandageTuck', 4, -28, lambda i: piece(of(OUT, i + 1), 0.16, 1.0 * three(i), 250, 5000))
using('ClothPress', 4, -23, lambda i: mix((piece('cloth-heavy', 0.2, 1.15 + 0.04 * i, 110, 2600), -17, 0), (piece('quiver-leather-squeeze-01', 0.2, 1.2 * four(i), 200, 3500), -25, 0.04)))
using('BombOut', 4, -27, lambda i: mix((piece(of(OUT, i), 0.2, 1.15 * three(i), 130, 3500), -22, 0), (piece('bottle', 0.16, 1.25, 150, 3500), -27, 0.06)))
using('FirebombLit', 4, -20, lambda i: mix((piece('match-light-01', 0.3, 1.05 * varied(i, 1, 0.07), 400, 7000), -27, 0), (flame(i, 0.38), -18, 0.03)))
using('GrenadeLit', 4, -20, lambda i: mix((piece('match-light-01', 0.16, 0.95 * varied(i, 1, 0.07), 500, 8000), -26, 0), (fuse(i, 0.42), -17, 0.03)))
using('BombThrown', 5, -20, lambda i: mix((lash(i, 0.1, 0.3, 1.35 * varied(i, 4, 0.06), 140, 3000), -18, 0), (piece('cloth-heavy', 0.24, 1.0 + 0.05 * i, 150, 3000), -21, 0)))
